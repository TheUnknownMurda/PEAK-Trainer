using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PeakTrainer
{
    /// <summary>Accès au jeu : personnage local, joueurs, téléportation, objets, réseau.</summary>
    internal static class G
    {
        internal static Character Me => Character.localCharacter;

        internal static bool InGame
        {
            get
            {
                var me = Character.localCharacter;
                return me != null && me.data != null && me.refs != null && me.refs.afflictions != null;
            }
        }

        /// <summary>Hôte de la partie (ou solo hors-ligne).</summary>
        internal static bool IsHost => PhotonNetwork.OfflineMode || !PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient;

        /// <summary>Vrai seulement pour NOTRE personnage (pas les bots/Scoutmaster possédés par l'hôte).</summary>
        internal static bool IsMe(Character c) => c != null && c == Character.localCharacter;

        internal static IEnumerable<Character> Players()
        {
            var list = Character.AllCharacters;
            if (list == null) yield break;
            foreach (var c in list.ToArray())
                if (c != null && c.data != null && c.refs != null && c.IsPlayerControlled)
                    yield return c;
        }

        internal static Camera Cam
        {
            get
            {
                var mc = MainCamera.instance;
                if (mc != null && mc.cam != null) return mc.cam;
                return Camera.main;
            }
        }

        // ------------------------------------------------------------------ Téléportation

        internal static readonly List<Vector3> History = new List<Vector3>();

        internal static void WarpMe(Vector3 pos, bool remember = true)
        {
            var me = Me;
            if (me == null) return;
            if (remember)
            {
                History.Add(me.Center);
                if (History.Count > 25) History.RemoveAt(0);
            }
            State.GrantNoFall(5f);
            me.WarpPlayer(pos, true);
        }

        internal static void UndoWarp()
        {
            if (History.Count == 0) { Toast.Show("Aucune position précédente"); return; }
            var p = History[History.Count - 1];
            History.RemoveAt(History.Count - 1);
            WarpMe(p, false);
        }

        internal static bool AimHit(out RaycastHit hit, float max = 2000f)
        {
            hit = default;
            var cam = Cam;
            if (cam == null) return false;
            var t = cam.transform;
            var hits = Physics.RaycastAll(t.position, t.forward, max, ~0, QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return false;
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            var me = Me;
            foreach (var h in hits)
            {
                if (h.distance < 0.6f) continue;
                if (CharacterRagdoll.TryGetCharacterFromCollider(h.collider, out var c) && c == me) continue;
                // L'objet tenu en main est juste devant la caméra : on l'ignore.
                if (Item.TryGetItemFromCollider(h.collider, out var item) && item != null
                    && (item.itemState != ItemState.Ground || item.holderCharacter == me)) continue;
                hit = h;
                return true;
            }
            return false;
        }

        internal static void TeleportToAim()
        {
            if (!InGame) return;
            if (AimHit(out var hit))
            {
                WarpMe(hit.point + hit.normal * 0.6f + Vector3.up * 1.2f);
                Toast.Show($"Téléporté ({hit.distance:0} m)");
            }
            else Toast.Show("Rien dans le viseur");
        }

        // ------------------------------------------------------------------ Vie / statuts

        internal static bool NeedsRevive(Character c) =>
            c != null && c.data != null && (c.data.dead || c.data.fullyPassedOut || c.data.passedOut);

        /// <summary>RPC sans vérification d'expéditeur : fonctionne aussi quand on n'est pas l'hôte.</summary>
        internal static void Revive(Character c, Vector3 pos)
        {
            if (c == null || c.refs == null || c.refs.view == null) return;
            c.refs.view.RPC("RPCA_ReviveAtPosition", RpcTarget.All, pos, false, -1);
        }

        internal static void ReviveSelf()
        {
            var me = Me;
            if (me == null) return;
            if (!NeedsRevive(me)) { Toast.Show("Tu es déjà en vie"); return; }
            Vector3 pos = me.data.dead ? me.LastLivingPosition : me.Center;
            if (pos == Vector3.zero) pos = me.Center;
            Revive(me, pos + Vector3.up * 1.5f);
            Toast.Show("Réanimé !");
        }

        internal static void HealSelf(bool quiet = false)
        {
            var me = Me;
            if (me == null) return;
            var a = me.refs.afflictions;
            Try(() => a.ClearAllStatus(false, false));
            Try(() => a.ClearPoisonAfflictions());
            Try(() => a.RemoveAllThorns());
            Try(() => a.ReleaseFromWebs());
            Try(() => a.ReleaseFromFlyTrap());
            Try(() => me.UnStick());
            Try(() => me.AddStamina(1f));
            if (!quiet) Toast.Show("Soigné !");
        }

        internal static void ClearEffects()
        {
            var me = Me;
            if (me == null) return;
            Try(() => me.refs.afflictions.ClearAllAfflictions());
            Toast.Show("Effets retirés");
        }

        /// <summary>Hôte uniquement : RPC_ApplyStatusesFromFloatArray n'accepte que le MasterClient.</summary>
        internal static void HealOther(Character c)
        {
            if (c == null) return;
            if (IsMe(c)) { HealSelf(); return; }
            if (!IsHost) { Toast.Show("Soigner un autre joueur : hôte uniquement"); return; }
            var a = c.refs.afflictions;
            int n = CharacterAfflictions.NumStatusTypes;
            var arr = new float[n];
            for (int i = 0; i < n; i++) arr[i] = -a.GetCurrentStatus((CharacterAfflictions.STATUSTYPE)i);
            a.photonView.RPC("RPC_ApplyStatusesFromFloatArray", c.refs.view.Owner, (object)arr);
        }

        internal static void GiveStamina(Character c)
        {
            if (c == null || c.refs?.view == null) return;
            if (IsMe(c)) { c.AddExtraStamina(0.5f); return; }
            c.refs.view.RPC("MoraleBoost", c.refs.view.Owner, 0.5f, 1);
        }

        internal static void Trip(Character c, float seconds = 2.5f)
        {
            if (c == null || c.refs?.view == null) return;
            c.refs.view.RPC("RPCA_Fall", RpcTarget.All, seconds, 0f);
        }

        /// <summary>Hôte uniquement : WarpPlayerRPC est refusé si l'expéditeur n'est pas le MasterClient.</summary>
        internal static void Bring(Character c, Vector3 pos)
        {
            if (c == null || c.refs?.view == null) return;
            if (IsMe(c)) { WarpMe(pos); return; }
            if (!IsHost) { Toast.Show("Ramener un joueur : hôte uniquement"); return; }
            c.refs.view.RPC("WarpPlayerRPC", RpcTarget.All, pos, true);
        }

        internal static Vector3 InFrontOfMe(float dist = 1.6f)
        {
            var me = Me;
            if (me == null) return Vector3.zero;
            var f = me.data.lookDirection_Flat;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            return me.Center + f.normalized * dist + Vector3.up * 0.5f;
        }

        // ------------------------------------------------------------------ Objets

        private static List<Item> _items;
        private static readonly Dictionary<Item, string> _names = new Dictionary<Item, string>();

        internal static List<Item> Items
        {
            get
            {
                if (_items == null || _items.Count == 0) LoadItems();
                return _items;
            }
        }

        private static void LoadItems()
        {
            try
            {
                var db = ItemDatabase.Instance;
                _items = db.Objects.Where(i => i != null)
                    .GroupBy(i => i.name).Select(g => g.First())
                    .OrderBy(ItemName, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Liste des objets indisponible : " + e.Message);
                _items = new List<Item>();
            }
        }

        internal static string ItemName(Item i)
        {
            if (i == null) return "?";
            if (_names.TryGetValue(i, out var n)) return n;
            string name = null;
            try { name = i.GetItemName(); } catch { }
            if (string.IsNullOrWhiteSpace(name)) name = i.UIData?.itemName;
            if (string.IsNullOrWhiteSpace(name)) name = i.name;
            _names[i] = name;
            return name;
        }

        internal static void SpawnInHand(Item prefab)
        {
            var me = Me;
            if (me == null || prefab == null) return;
            ItemDatabase.Add(prefab, me.Center + me.data.lookDirection * 1.2f);
        }

        internal static void SpawnAt(Item prefab, Vector3 pos)
        {
            if (prefab == null) return;
            PhotonNetwork.InstantiateItemRoom(prefab.name, pos, Random.rotation, false);
        }

        /// <summary>Fait apparaître un objet pour un joueur (null = moi) : à ses pieds, ou en petite pluie si count > 1.</summary>
        internal static void SpawnFor(Character target, Item prefab, int count)
        {
            if (prefab == null || !InGame) return;
            var who = target == null || IsMe(target) ? Me : target;
            if (count > 1)
            {
                ItemRain(prefab, count, who.Center, 2.5f, 3f);
            }
            else
            {
                var f = who.data.lookDirection_Flat;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                SpawnAt(prefab, who.Center + f.normalized * 1.3f + Vector3.up * 0.6f);
            }
            if (!IsMe(who)) Toast.Show($"{ItemName(prefab)} → {who.characterName}");
        }

        internal static void DuplicateHeld()
        {
            var me = Me;
            var held = me != null ? me.data.currentItem : null;
            if (held == null) { Toast.Show("Tu ne tiens rien"); return; }
            if (!ItemDatabase.TryGetItem(held.itemID, out var prefab) || prefab == null) { Toast.Show("Objet introuvable"); return; }
            SpawnAt(prefab, InFrontOfMe());
            Toast.Show("Dupliqué : " + ItemName(prefab));
        }

        internal static void ItemRain(Item only, int count, Vector3 center, float radius = 7f, float height = 9f)
        {
            var items = Items;
            if (items.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var p = only != null ? only : items[Random.Range(0, items.Count)];
                var off = Random.insideUnitCircle * radius;
                SpawnAt(p, center + new Vector3(off.x, height + Random.Range(0f, 5f), off.y));
            }
        }

        internal static Item FindItem(Func<Item, bool> pred) => Items.FirstOrDefault(pred);

        internal static int OpenLuggage(float radius)
        {
            var me = Me;
            if (me == null || Luggage.ALL_LUGGAGE == null) return 0;
            int n = 0;
            foreach (var l in Luggage.ALL_LUGGAGE.ToArray())
            {
                if (l == null || l.IsOpen) continue;
                if (radius > 0f && Vector3.Distance(l.Center(), me.Center) > radius) continue;
                try { l.Interact_CastFinished(me); n++; }
                catch (Exception e) { Plugin.Log.LogDebug("Valise : " + e.Message); }
            }
            return n;
        }

        // ------------------------------------------------------------------ Carte

        internal static void GoToSegment(Segment s)
        {
            if (!InGame) return;
            if (IsHost)
            {
                MapHandler.JumpToSegment(s);
                Toast.Show("Groupe envoyé : " + SegmentName(s));
                return;
            }
            var mh = MapHandler.Instance;
            var segs = mh != null ? mh.segments : null;
            int i = (int)s;
            if (segs != null && i < segs.Length && segs[i] != null && segs[i].segmentCampfire != null
                && segs[i].segmentCampfire.activeInHierarchy)
            {
                WarpMe(segs[i].segmentCampfire.transform.position + Vector3.up * 2f);
                Toast.Show("Téléporté : " + SegmentName(s));
            }
            else Toast.Show("Zone pas encore chargée : seul l'hôte peut y aller");
        }

        internal static string SegmentName(Segment s)
        {
            switch (s)
            {
                case Segment.Beach: return "Plage";
                case Segment.Tropics: return "Tropiques";
                case Segment.Alpine: return "Alpin";
                case Segment.Caldera: return "Caldeira";
                case Segment.TheKiln: return "Le Fourneau";
                case Segment.Peak: return "Sommet";
                default: return s.ToString();
            }
        }

        // ------------------------------------------------------------------ Divers

        internal static void Try(Action a)
        {
            try { a(); }
            catch (Exception e) { Plugin.Log.LogDebug(e.Message); }
        }
    }
}
