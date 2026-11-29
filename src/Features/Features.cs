using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using Random = UnityEngine.Random;
using ST = CharacterAfflictions.STATUSTYPE;

namespace PeakTrainer
{
    /// <summary>Logique appliquée à chaque frame + actions ponctuelles (boutons / raccourcis).</summary>
    internal static class Features
    {
        internal static Vector3 LastSafePos;

        private static Character _lastMe;
        private static bool _wasInfStam, _wasGod, _wasJumps, _wasNoclip, _wasFreeCam, _wasTimeScale;
        private static float _nextStatusTick, _nextSafeTick, _nextAutoRevive;
        private static readonly Dictionary<CharacterMovement, float> OrigJump = new Dictionary<CharacterMovement, float>();
        private static readonly Dictionary<CharacterClimbing, float> OrigClimb = new Dictionary<CharacterClimbing, float>();
        private static readonly HashSet<string> Reported = new HashSet<string>();
        private static GameObject _torch;

        // ================================================================== Boucles

        internal static void Tick()
        {
            var me = G.Me;
            if (me != _lastMe)
            {
                OnCharacterChanged();
                _lastMe = me;
            }

            Safe("hud", HudAndCamera);
            Safe("timescale", TimeScale);
            if (!G.InGame) return;

            Safe("stamina", () => Stamina(me));
            Safe("god", () => God(me));
            Safe("statuses", () => Statuses(me));
            Safe("jumps", () => Jumps(me));
            Safe("fields", () => MovementFields(me));
            Safe("revive", () => AutoRevive(me));
            Safe("safe", () => TrackSafe(me));
            Safe("noclip", () => Noclip(me));
            Safe("scoutmaster", Scoutmasters);
            Safe("torch", Torch);
        }

        internal static void LateTick()
        {
            if (State.FreezeTime)
            {
                var dn = DayNightManager.instance;
                if (dn != null) dn.timeOfDay = State.FrozenTime;
            }
        }

        internal static void FixedTick()
        {
            if (!G.InGame) return;
            var me = G.Me;
            if (me.data.dead) return;
            if (State.Fly) Safe("fly", () => Fly(me));
            else
            {
                if (Time.time < _boostUntil) Safe("boost", () => Boost(me));
                if (Cfg.Jetpack.Value) Safe("jetpack", () => Jetpack(me));
            }
        }

        private static void OnCharacterChanged()
        {
            _wasInfStam = _wasGod = _wasJumps = _wasNoclip = false;
            OrigJump.Clear();
            OrigClimb.Clear();
            G.History.Clear();
            LastSafePos = Vector3.zero;
        }

        private static void Safe(string key, Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                if (Reported.Add(key)) Plugin.Log.LogWarning($"[{key}] {e}");
            }
        }

        // ================================================================== Joueur

        private static void Stamina(Character me)
        {
            if (Cfg.InfiniteStamina.Value)
            {
                me.infiniteStam = true;
                _wasInfStam = true;
                // Avec infiniteStam, le jeu ne borne plus l'endurance (elle monte à 3000 %) : on la garde au max.
                float max = me.GetMaxStamina();
                if (Mathf.Abs(me.data._stam - max) > 0.001f) me.data._stam = max;
            }
            else if (_wasInfStam)
            {
                me.infiniteStam = false;
                _wasInfStam = false;
                me.ClampStamina();
            }
        }

        private static void God(Character me)
        {
            if (Cfg.GodMode.Value)
            {
                me.data.isInvincible = true;
                _wasGod = true;
            }
            else if (_wasGod)
            {
                me.data.isInvincible = false;
                _wasGod = false;
            }
        }

        /// <summary>Remet à zéro les statuts bloqués (10 fois/s, poussé au réseau seulement si ça change).</summary>
        private static void Statuses(Character me)
        {
            if (Time.time < _nextStatusTick) return;
            _nextStatusTick = Time.time + 0.1f;

            bool god = Cfg.GodMode.Value;
            var a = me.refs.afflictions;

            if ((god || Cfg.IsBlocked(ST.Thorns) || Cfg.IsBlocked(ST.Arrow))
                && (a.GetCurrentStatus(ST.Thorns) > 0f || a.GetCurrentStatus(ST.Arrow) > 0f))
                G.Try(() => a.RemoveAllThorns());
            if ((god || Cfg.IsBlocked(ST.Web)) && a.isWebbed) G.Try(() => a.ReleaseFromWebs());
            if (god || Cfg.IsBlocked(ST.FlyTrap)) G.Try(() => a.ReleaseFromFlyTrap());

            bool changed = false;
            int n = Math.Min(CharacterAfflictions.NumStatusTypes, Cfg.BlockStatus.Length);
            for (int i = 0; i < n; i++)
            {
                var t = (ST)i;
                if (t == ST.Weight) continue; // géré par le patch UpdateWeight
                if (!god && !Cfg.BlockStatus[i].Value) continue;
                if (a.GetCurrentStatus(t) > 0.0001f)
                {
                    a.SetStatus(t, 0f, false);
                    changed = true;
                }
            }
            if (changed) a.PushStatuses();
        }

        private static void Jumps(Character me)
        {
            if (Cfg.InfiniteJumps.Value)
            {
                if (me.data.extraJumps < 1) me.data.extraJumps = 1;
                _wasJumps = true;
            }
            else if (_wasJumps)
            {
                _wasJumps = false;
                me.data.extraJumps = 0;
                G.Try(() => me.refs.afflictions.UpdateExtraJumps());
            }
        }

        private static void MovementFields(Character me)
        {
            var mv = me.refs.movement;
            if (mv != null)
            {
                if (!OrigJump.TryGetValue(mv, out var oj)) OrigJump[mv] = oj = mv.jumpImpulse;
                mv.jumpImpulse = Cfg.JumpOn.Value ? oj * Cfg.JumpMult.Value : oj;
            }
            var cl = me.refs.climbing;
            if (cl != null)
            {
                if (!OrigClimb.TryGetValue(cl, out var oc)) OrigClimb[cl] = oc = cl.climbSpeed;
                cl.climbSpeed = Cfg.ClimbOn.Value ? oc * Cfg.ClimbSpeedMult.Value : oc;
            }
        }

        private static void AutoRevive(Character me)
        {
            if (!Cfg.AutoRevive.Value || Time.time < _nextAutoRevive) return;
            if (me.data.dead || me.data.fullyPassedOut)
            {
                _nextAutoRevive = Time.time + 3f;
                G.ReviveSelf();
            }
        }

        private static void TrackSafe(Character me)
        {
            if (Time.time < _nextSafeTick) return;
            _nextSafeTick = Time.time + 0.5f;
            if (me.data.isGrounded && !me.data.dead) LastSafePos = me.Center + Vector3.up;
            if (LastSafePos == Vector3.zero) LastSafePos = me.Center + Vector3.up * 2f;
        }

        private static void Noclip(Character me)
        {
            if (State.Noclip == _wasNoclip) return;
            _wasNoclip = State.Noclip;
            me.refs.ragdoll.ToggleCollision(!State.Noclip);
        }

        // ================================================================== Monde / visuel

        private static void Scoutmasters()
        {
            if (!Cfg.NoScoutmaster.Value || !G.IsHost || Scoutmaster.AllScoutmasters == null) return;
            foreach (var sm in Scoutmaster.AllScoutmasters.ToArray())
            {
                if (sm == null || sm.currentTarget == null) continue;
                sm.currentTarget = null;
                G.Try(sm.TeleportFarAway);
            }
        }

        private static void HudAndCamera()
        {
            var gui = GUIManager.instance;
            if (gui != null && gui.hudCanvas != null)
            {
                bool want = !Cfg.HideHud.Value;
                if (gui.hudCanvas.enabled != want) gui.hudCanvas.enabled = want;
            }

            if (State.FreeCam != _wasFreeCam)
            {
                var mcm = MainCameraMovement.Instance;
                if (mcm != null)
                {
                    mcm.isGodCam = State.FreeCam;
                    _wasFreeCam = State.FreeCam;
                }
            }
        }

        private static void TimeScale()
        {
            if (State.TimeScaleOn)
            {
                Time.timeScale = State.TimeScale;
                _wasTimeScale = true;
            }
            else if (_wasTimeScale)
            {
                Time.timeScale = 1f;
                _wasTimeScale = false;
            }
        }

        private static void Torch()
        {
            if (!Cfg.Torch.Value)
            {
                if (_torch != null) { UnityEngine.Object.Destroy(_torch); _torch = null; }
                return;
            }
            var cam = G.Cam;
            if (cam == null) return;
            if (_torch == null)
            {
                _torch = new GameObject("PeakTrainer_Torch");
                var l = _torch.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 90f;
                l.spotAngle = 70f;
                l.intensity = 6f;
                l.color = new Color(1f, 0.96f, 0.85f);
                l.shadows = LightShadows.None;
            }
            if (_torch.transform.parent != cam.transform)
            {
                _torch.transform.SetParent(cam.transform, false);
                _torch.transform.localPosition = Vector3.zero;
                _torch.transform.localRotation = Quaternion.identity;
            }
        }

        // ================================================================== Physique

        private static void SetVelocity(Character me, Vector3 v)
        {
            foreach (var p in me.refs.ragdoll.partList)
            {
                if (p == null) continue;
                var rb = p.Rig;
                if (rb == null || rb.isKinematic) continue;
                rb.linearVelocity = v;
            }
        }

        private static void Fly(Character me)
        {
            var inp = me.input;
            Vector2 mv = inp != null ? inp.movementInput : Vector2.zero;
            Vector3 dir = me.data.lookDirection * mv.y + me.data.lookDirection_Right * mv.x;
            if (inp != null && inp.jumpIsPressed) dir += Vector3.up;
            if (inp != null && inp.crouchIsPressed) dir += Vector3.down;
            float speed = Cfg.FlySpeed.Value * (inp != null && inp.sprintIsPressed ? 2.5f : 1f);
            SetVelocity(me, dir.sqrMagnitude > 0.0001f ? dir.normalized * speed : Vector3.zero);
            me.data.sinceGrounded = 0f;
            me.data.fallSeconds = 0f;
        }

        /// <summary>
        /// Le jeu freine chaque membre à chaque frame physique (Bodypart.Drag) : une impulsion unique
        /// s'éteint aussitôt. On impose donc la vitesse pendant plusieurs frames, comme pour le vol.
        /// </summary>
        private static void Jetpack(Character me)
        {
            var inp = me.input;
            if (inp == null || !inp.jumpIsPressed || me.data.isGrounded || me.data.isClimbing) return;
            float target = Cfg.JetpackSpeed.Value;
            float step = target * 5f * Time.fixedDeltaTime;
            foreach (var p in me.refs.ragdoll.partList)
            {
                var rb = p != null ? p.Rig : null;
                if (rb == null || rb.isKinematic) continue;
                var v = rb.linearVelocity;
                if (v.y < target) rb.linearVelocity = new Vector3(v.x, Mathf.Min(target, Mathf.Max(v.y, 0f) + step), v.z);
            }
            me.data.sinceGrounded = 0f;
            State.GrantNoFall(2.5f);
        }

        private static Vector3 _boostVel;
        private static float _boostUntil;
        private static bool _boostFull;

        private static void StartBoost(Vector3 velocity, float seconds, bool full)
        {
            _boostVel = velocity;
            _boostFull = full;
            _boostUntil = Time.time + seconds;
        }

        private static void Boost(Character me)
        {
            foreach (var p in me.refs.ragdoll.partList)
            {
                var rb = p != null ? p.Rig : null;
                if (rb == null || rb.isKinematic) continue;
                var v = rb.linearVelocity;
                rb.linearVelocity = _boostFull ? _boostVel : new Vector3(v.x, Mathf.Max(v.y, _boostVel.y), v.z);
            }
            me.data.sinceGrounded = 0f;
            me.data.fallSeconds = 0f;
        }

        // ================================================================== Actions

        internal static void ToggleFly()
        {
            State.Fly = !State.Fly;
            if (!State.Fly)
            {
                State.Noclip = false;
                State.GrantNoFall(8f); // on retombe : pas de mort à l'atterrissage
            }
            Toast.Show(State.Fly ? "Vol activé (Saut = monter, Accroupi = descendre)" : "Vol désactivé");
        }

        internal static void ToggleNoclip()
        {
            State.Noclip = !State.Noclip;
            if (State.Noclip) State.Fly = true;
            else State.GrantNoFall(8f);
            Toast.Show(State.Noclip ? "Noclip activé" : "Noclip désactivé (le vol reste actif)");
        }

        internal static void ToggleGod()
        {
            Cfg.GodMode.Value = !Cfg.GodMode.Value;
            Toast.Show(Cfg.GodMode.Value ? "Invincible activé" : "Invincible désactivé");
        }

        internal static void ToggleFreeCam()
        {
            State.FreeCam = !State.FreeCam;
            Toast.Show(State.FreeCam ? "Caméra libre (ZQSD/WASD + souris)" : "Caméra normale");
        }

        internal static void SuperJump()
        {
            if (!G.InGame || State.Fly) return;
            StartBoost(Vector3.up * Cfg.SuperJumpPower.Value, 0.5f, false);
            State.GrantNoFall(10f);
        }

        internal static void Rocket()
        {
            if (!G.InGame || State.Fly) return;
            StartBoost(G.Me.data.lookDirection.normalized * 45f + Vector3.up * 8f, 0.55f, true);
            State.GrantNoFall(12f);
            Toast.Show("Fusée !");
        }

        internal static void AddBalloon()
        {
            if (!G.InGame) return;
            var b = G.Me.refs.balloons;
            int colors = b.balloonColors != null && b.balloonColors.Length > 0 ? b.balloonColors.Length : 1;
            b.TieNewBalloon(Random.Range(0, colors));
        }

        internal static void PopBalloons()
        {
            if (!G.InGame) return;
            var b = G.Me.refs.balloons;
            if (b.tiedBalloons == null) return;
            foreach (var tb in b.tiedBalloons.ToArray())
                if (tb != null) G.Try(() => b.RemoveBalloon(tb));
        }

        internal static void ToggleSkeleton()
        {
            if (!G.InGame) return;
            var d = G.Me.data;
            d.SetSkeleton(!d.isSkeleton);
        }

        internal static void Whirlwind(bool on)
        {
            if (!G.InGame) return;
            var a = G.Me.refs.afflictions;
            if (on) a.StartWhirlwind(); else a.StopWhirlwind();
        }

        internal static void Ragdoll()
        {
            if (!G.InGame) return;
            if (Cfg.NoRagdoll.Value) { Toast.Show("Désactive d'abord « Ne trébuche plus »"); return; }
            G.Me.Fall(3f, 0f);
        }

        internal static void PassOut()
        {
            if (!G.InGame) return;
            if (Cfg.GodMode.Value) { Toast.Show("Désactive d'abord « Invincible »"); return; }
            G.Me.refs.view.RPC("RPCA_PassOut", RpcTarget.All);
        }

        internal static void Die()
        {
            if (!G.InGame) return;
            if (Cfg.GodMode.Value) { Toast.Show("Désactive d'abord « Invincible »"); return; }
            G.Me.DieInstantly();
        }

        internal static Item BananaPeel()
        {
            return G.FindItem(i => i.GetComponent<global::BananaPeel>() != null)
                   ?? G.FindItem(i => i.name.IndexOf("peel", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal static void BananaRain()
        {
            var peel = BananaPeel();
            if (peel == null) { Toast.Show("Peau de banane introuvable"); return; }
            int per = Math.Max(3, Cfg.RainCount.Value / 2);
            foreach (var c in G.Players()) G.ItemRain(peel, per, c.Center, 5f, 6f);
            Toast.Show("Pluie de bananes !");
        }

        internal static void RandomRain(bool everyone)
        {
            if (!G.InGame) return;
            if (everyone) foreach (var c in G.Players()) G.ItemRain(null, Cfg.RainCount.Value, c.Center);
            else G.ItemRain(null, Cfg.RainCount.Value, G.Me.Center);
            Toast.Show("Pluie d'objets !");
        }

        // ================================================================== Nouveautés 2.0

        /// <summary>
        /// Capture faite par le jeu (tampon d'image de Unity) : couleurs fidèles, même quand Windows est en HDR
        /// (les captures du bureau, elles, ressortent délavées ou « flashées »). Le menu ouvert est inclus.
        /// </summary>
        internal static void TakeScreenshot()
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "PEAK Trainer");
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, $"PEAK_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png");
                ScreenCapture.CaptureScreenshot(file);
                Plugin.Log.LogInfo("Capture : " + file);
                Toast.Show("Capture enregistrée dans Images › PEAK Trainer", 2.6f, 0.25f);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Capture impossible : " + e.Message);
                Toast.Show("Capture impossible");
            }
        }

        internal static void ToggleThirdPerson()
        {
            State.ThirdPerson = !State.ThirdPerson;
            Toast.Show(State.ThirdPerson ? "Caméra 3e personne" : "Caméra 1re personne");
        }

        internal static void CookHeld()
        {
            if (!G.InGame) return;
            var held = G.Me.data.currentItem;
            var cooking = held != null ? held.cooking : null;
            if (cooking == null || !cooking.canBeCooked) { Toast.Show("Cet objet ne se cuisine pas"); return; }
            cooking.FinishCooking();
            Toast.Show("Cuisson : " + G.ItemName(held));
        }

        internal static void RandomOutfit()
        {
            if (!G.InGame) return;
            G.Me.refs.customization.RandomizeCosmetics();
            Toast.Show("Nouvelle tenue !");
        }

        private static EmoteWheelData[] _emotes = new EmoteWheelData[0];
        private static float _nextEmoteScan;

        internal static EmoteWheelData[] Emotes()
        {
            if (_emotes.Length == 0 && Time.unscaledTime > _nextEmoteScan)
            {
                _nextEmoteScan = Time.unscaledTime + 3f;
                _emotes = Resources.FindObjectsOfTypeAll<EmoteWheelData>()
                    .Where(e => e != null && !string.IsNullOrEmpty(e.anim))
                    .GroupBy(e => e.anim).Select(g => g.First())
                    .OrderBy(EmoteName, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            return _emotes;
        }

        internal static string EmoteName(EmoteWheelData e)
        {
            string name = null;
            try { name = LocalizedText.GetText(e.emoteName, false); } catch { }
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith("LOC", StringComparison.Ordinal)) name = e.emoteName;
            if (string.IsNullOrWhiteSpace(name)) name = e.anim;
            return name.Length > 1 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : name;
        }

        internal static void PlayEmote(EmoteWheelData e)
        {
            if (!G.InGame || e == null) return;
            G.Me.refs.animations.PlayEmote(e.anim);
        }

        internal static bool MoonOn() => Cfg.GravityOn.Value && Cfg.GravityMult.Value <= 0.3f;

        internal static void SetMoon(bool on)
        {
            Cfg.GravityOn.Value = on;
            if (on) Cfg.GravityMult.Value = 0.16f;
        }

        internal static bool TurboOn() => Cfg.SpeedOn.Value && Cfg.SpeedMult.Value >= 2.5f;

        internal static void SetTurbo(bool on)
        {
            Cfg.SpeedOn.Value = on;
            if (on) Cfg.SpeedMult.Value = 3f;
        }

        internal static void ReviveAll()
        {
            if (!G.InGame) return;
            int n = 0;
            foreach (var c in G.Players())
                if (G.NeedsRevive(c)) { G.Revive(c, c.data.dead ? G.InFrontOfMe() : c.Center + Vector3.up); n++; }
            Toast.Show(n > 0 ? $"{n} joueur(s) réanimé(s)" : "Tout le monde est en vie");
        }

        internal static void BringAll()
        {
            if (!G.InGame) return;
            if (!G.IsHost) { Toast.Show("Réservé à l'hôte"); return; }
            foreach (var c in G.Players()) if (!G.IsMe(c)) G.Bring(c, G.InFrontOfMe(2.5f));
        }

        internal static void HealAll()
        {
            if (!G.InGame) return;
            if (!G.IsHost) { Toast.Show("Réservé à l'hôte"); return; }
            foreach (var c in G.Players()) G.HealOther(c);
            Toast.Show("Groupe soigné");
        }

        private static IEnumerable<BepInEx.Configuration.ConfigEntry<bool>> Toggles()
        {
            yield return Cfg.InfiniteStamina; yield return Cfg.GodMode; yield return Cfg.NoFallDamage;
            yield return Cfg.NoRagdoll; yield return Cfg.AutoRevive; yield return Cfg.InfiniteJumps;
            yield return Cfg.SpeedOn; yield return Cfg.JumpOn; yield return Cfg.GravityOn; yield return Cfg.ClimbOn;
            yield return Cfg.SpiderClimb; yield return Cfg.Jetpack; yield return Cfg.InfiniteUses; yield return Cfg.NoConsume;
            yield return Cfg.NoWeight; yield return Cfg.FreezeFog; yield return Cfg.NoScoutmaster; yield return Cfg.FreezeLava;
            yield return Cfg.FreezeCreatures; yield return Cfg.EspPlayers; yield return Cfg.EspItems; yield return Cfg.EspLuggage;
            yield return Cfg.FovOn; yield return Cfg.HideHud; yield return Cfg.Torch; yield return Cfg.InfoPanel;
            foreach (var e in Cfg.BlockStatus) yield return e;
        }

        internal static int ActiveCount()
        {
            int n = Toggles().Count(e => e.Value);
            if (State.Fly) n++;
            if (State.FreeCam) n++;
            if (State.ThirdPerson) n++;
            if (State.FreezeTime) n++;
            if (State.TimeScaleOn) n++;
            return n;
        }

        internal static void ResetAll() => ResetAll(false);

        internal static void ResetAll(bool quiet)
        {
            foreach (var e in Toggles()) e.Value = false;
            State.Fly = State.Noclip = State.FreeCam = State.ThirdPerson = State.FreezeTime = State.TimeScaleOn = false;
            if (!quiet) Toast.Show("Tout est désactivé");
        }

        internal static void ApplyPreset(string id)
        {
            ResetAll(true);
            switch (id)
            {
                case "balade":
                    Cfg.InfiniteStamina.Value = true;
                    Cfg.NoFallDamage.Value = true;
                    foreach (var t in new[] { ST.Hunger, ST.Cold, ST.Hot, ST.Drowsy }) Cfg.BlockStatus[(int)t].Value = true;
                    Toast.Show("Préréglage : Balade tranquille");
                    break;
                case "heros":
                    Cfg.GodMode.Value = true;
                    Cfg.InfiniteStamina.Value = true;
                    Cfg.NoRagdoll.Value = true;
                    Cfg.InfiniteJumps.Value = true;
                    Cfg.SpeedOn.Value = true; Cfg.SpeedMult.Value = 1.8f;
                    Cfg.JumpOn.Value = true; Cfg.JumpMult.Value = 1.8f;
                    Toast.Show($"Préréglage : Super-héros (vol : {Cfg.FlyKey.Value})");
                    break;
                case "chaos":
                    SetMoon(true);
                    SetTurbo(true);
                    Cfg.Jetpack.Value = true;
                    Cfg.InfiniteJumps.Value = true;
                    Cfg.NoFallDamage.Value = true;
                    if (G.InGame) RandomRain(true);
                    Toast.Show("Préréglage : Chaos total");
                    break;
                default:
                    Toast.Show("Retour au jeu normal");
                    break;
            }
        }
    }
}
