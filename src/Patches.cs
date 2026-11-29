using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using ST = CharacterAfflictions.STATUSTYPE;

namespace PeakTrainer
{
    /// <summary>
    /// Patches Harmony. Chaque classe est appliquée séparément : si une mise à jour du jeu
    /// casse une méthode, seule la fonction concernée est désactivée (voir LogOutput.log).
    /// </summary>
    internal static class Patches
    {
        internal static int Ok, Failed;

        internal static void ApplyAll(Harmony harmony)
        {
            foreach (var t in typeof(Patches).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(t).Patch();
                    Ok++;
                }
                catch (Exception e)
                {
                    Failed++;
                    Plugin.Log.LogWarning($"Patch {t.Name} désactivé : {e.GetBaseException().Message}");
                }
            }
            PatchCreatures(harmony);
            Plugin.Log.LogInfo($"Patches appliqués : {Ok} OK, {Failed} en échec");
        }

        /// <summary>Créatures figées : on coupe Update/FixedUpdate/LateUpdate des IA connues (celles qui existent).</summary>
        private static void PatchCreatures(Harmony harmony)
        {
            var prefix = new HarmonyMethod(typeof(Patches).GetMethod(nameof(FreezeCreaturePrefix), BindingFlags.NonPublic | BindingFlags.Static));
            int patched = 0;
            foreach (var typeName in new[] { "BeeSwarm", "Spider", "Antlion", "Mandrake", "MushroomZombie", "TumbleWeed" })
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null) continue;
                foreach (var m in new[] { "Update", "FixedUpdate", "LateUpdate" })
                {
                    var method = type.GetMethod(m, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                        null, Type.EmptyTypes, null);
                    if (method == null) continue;
                    try { harmony.Patch(method, prefix); patched++; }
                    catch (Exception e) { Plugin.Log.LogWarning($"Créature {typeName}.{m} : {e.GetBaseException().Message}"); }
                }
            }
            if (patched > 0) Ok++; else Failed++;
        }

        private static bool FreezeCreaturePrefix() => !Cfg.FreezeCreatures.Value;

        private static bool NoFall => Cfg.NoFallDamage.Value || Cfg.GodMode.Value || State.Fly || State.TempNoFall;

        // ================================================================== Statuts / vie

        [HarmonyPatch(typeof(CharacterAfflictions), nameof(CharacterAfflictions.AddStatus))]
        private static class AddStatusPatch
        {
            private static bool Prefix(CharacterAfflictions __instance, ST statusType, float amount, ref bool __result)
            {
                if (amount <= 0f || !G.IsMe(__instance.character)) return true;
                if (Cfg.GodMode.Value || Cfg.IsBlocked(statusType))
                {
                    __result = false;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(CharacterAfflictions), nameof(CharacterAfflictions.UpdateWeight))]
        private static class UpdateWeightPatch
        {
            private static bool Prefix(CharacterAfflictions __instance)
            {
                if (!G.IsMe(__instance.character)) return true;
                if (!(Cfg.NoWeight.Value || Cfg.GodMode.Value || Cfg.IsBlocked(ST.Weight))) return true;
                if (__instance.GetCurrentStatus(ST.Weight) > 0f) __instance.SetStatus(ST.Weight, 0f, true);
                return false;
            }
        }

        [HarmonyPatch(typeof(CharacterMovement), nameof(CharacterMovement.CheckFallDamage))]
        private static class FallDamageMovementPatch
        {
            private static bool Prefix(CharacterMovement __instance) => !(NoFall && G.IsMe(__instance.character));
        }

        [HarmonyPatch(typeof(CharacterClimbing), nameof(CharacterClimbing.CheckFallDamage))]
        private static class FallDamageClimbingPatch
        {
            private static bool Prefix(CharacterClimbing __instance) => !(NoFall && G.IsMe(__instance.character));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Fall))]
        private static class FallPatch
        {
            private static bool Prefix(Character __instance) => !((Cfg.NoRagdoll.Value || State.Fly) && G.IsMe(__instance));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPCA_Fall))]
        private static class RpcFallPatch
        {
            private static bool Prefix(Character __instance) => !((Cfg.NoRagdoll.Value || State.Fly) && G.IsMe(__instance));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.DieInstantly))]
        private static class DieInstantlyPatch
        {
            private static bool Prefix(Character __instance) => !(Cfg.GodMode.Value && G.IsMe(__instance));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPCA_Die))]
        private static class RpcDiePatch
        {
            private static bool Prefix(Character __instance) => !(Cfg.GodMode.Value && G.IsMe(__instance));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPCA_PassOut))]
        private static class RpcPassOutPatch
        {
            private static bool Prefix(Character __instance) => !(Cfg.GodMode.Value && G.IsMe(__instance));
        }

        [HarmonyPatch(typeof(Character), nameof(Character.PassOutInstantly))]
        private static class PassOutInstantlyPatch
        {
            private static bool Prefix(Character __instance) => !(Cfg.GodMode.Value && G.IsMe(__instance));
        }

        /// <summary>En mode invincible, tomber dans le vide renvoie au dernier sol touché.</summary>
        [HarmonyPatch(typeof(Peak.KillPlane), "OnCollisionStay")]
        private static class KillPlanePatch
        {
            private static float _last;

            private static bool Prefix(Collision other)
            {
                if (!Cfg.GodMode.Value || other == null || other.collider == null) return true;
                if (!CharacterRagdoll.TryGetCharacterFromCollider(other.collider, out var c) || !G.IsMe(c)) return true;
                if (Time.time - _last > 2f)
                {
                    _last = Time.time;
                    G.WarpMe(Features.LastSafePos, false);
                    Toast.Show("Sauvé du vide !");
                }
                return false;
            }
        }

        // ================================================================== Mouvement

        [HarmonyPatch(typeof(CharacterMovement), nameof(CharacterMovement.GetMovementForce))]
        private static class MovementForcePatch
        {
            private static void Postfix(CharacterMovement __instance, ref float __result)
            {
                if (Cfg.SpeedOn.Value && G.IsMe(__instance.character)) __result *= Cfg.SpeedMult.Value;
            }
        }

        [HarmonyPatch(typeof(CharacterMovement), nameof(CharacterMovement.GetGravityForce))]
        private static class GravityPatch
        {
            private static void Postfix(CharacterMovement __instance, ref Vector3 __result)
            {
                if (!G.IsMe(__instance.character)) return;
                if (State.Fly) __result = Vector3.zero;
                else if (Cfg.GravityOn.Value) __result *= Cfg.GravityMult.Value;
            }
        }

        [HarmonyPatch(typeof(CharacterClimbing), nameof(CharacterClimbing.AcceptableGrabAngle))]
        private static class GrabAnglePatch
        {
            private static void Postfix(CharacterClimbing __instance, ref bool __result)
            {
                if (Cfg.SpiderClimb.Value && G.IsMe(__instance.character)) __result = true;
            }
        }

        // ================================================================== Objets

        [HarmonyPatch(typeof(Action_ReduceUses), nameof(Action_ReduceUses.RunAction))]
        private static class ReduceUsesPatch
        {
            private static bool Prefix(Action_ReduceUses __instance) => !(Cfg.InfiniteUses.Value && G.IsMe(__instance.character));
        }

        [HarmonyPatch(typeof(Action_Consume), nameof(Action_Consume.RunAction))]
        private static class ConsumePatch
        {
            private static bool Prefix(Action_Consume __instance) => !(Cfg.NoConsume.Value && G.IsMe(__instance.character));
        }

        // ================================================================== Monde

        [HarmonyPatch(typeof(OrbFogHandler), nameof(OrbFogHandler.Move))]
        private static class FogMovePatch
        {
            private static bool Prefix() => !Cfg.FreezeFog.Value;
        }

        [HarmonyPatch(typeof(OrbFogHandler), nameof(OrbFogHandler.WaitToMove))]
        private static class FogWaitPatch
        {
            private static bool Prefix() => !Cfg.FreezeFog.Value;
        }

        /// <summary>Client non-hôte : garde sa brume locale gelée (la brume ne lui fait donc plus de dégâts).</summary>
        [HarmonyPatch(typeof(OrbFogHandler), nameof(OrbFogHandler.RPCA_SyncFog))]
        private static class FogSyncPatch
        {
            private static bool Prefix() => !(Cfg.FreezeFog.Value && !G.IsHost);
        }

        [HarmonyPatch(typeof(DayNightManager), nameof(DayNightManager.RPCA_SyncTime))]
        private static class TimeSyncPatch
        {
            private static bool Prefix() => !State.FreezeTime;
        }

        [HarmonyPatch(typeof(LavaRising), nameof(LavaRising.Update))]
        private static class LavaUpdatePatch
        {
            private static bool Prefix() => !Cfg.FreezeLava.Value;
        }

        [HarmonyPatch(typeof(LavaRising), nameof(LavaRising.RPC_SyncLava))]
        private static class LavaSyncPatch
        {
            private static bool Prefix() => !(Cfg.FreezeLava.Value && !G.IsHost);
        }

        [HarmonyPatch(typeof(Lantern), nameof(Lantern.UpdateFuel))]
        private static class LanternFuelPatch
        {
            private static bool Prefix(Lantern __instance) =>
                !(Cfg.InfiniteUses.Value && __instance.item != null && G.IsMe(__instance.item.holderCharacter));
        }

        [HarmonyPatch(typeof(Scoutmaster), nameof(Scoutmaster.SetCurrentTarget))]
        private static class ScoutmasterTargetPatch
        {
            private static bool Prefix(Character setCurrentTarget) => !(Cfg.NoScoutmaster.Value && setCurrentTarget != null);
        }

        // ================================================================== Visuel

        [HarmonyPatch(typeof(MainCameraMovement), nameof(MainCameraMovement.GetFov))]
        private static class FovPatch
        {
            private static void Postfix(ref float __result)
            {
                if (Cfg.FovOn.Value) __result = Cfg.Fov.Value;
            }
        }

        /// <summary>Caméra 3e personne : on recule la caméra derrière la tête, sans traverser les murs.</summary>
        [HarmonyPatch(typeof(MainCameraMovement), nameof(MainCameraMovement.CharacterCam))]
        private static class ThirdPersonPatch
        {
            private static void Postfix(MainCameraMovement __instance)
            {
                if (!State.ThirdPerson || __instance.isGodCam) return;
                var me = Character.localCharacter;
                if (me == null || me.data == null || me.data.dead) return;
                var t = __instance.transform;
                Vector3 pivot = me.Head + Vector3.up * 0.35f;
                Vector3 dir = -t.forward;
                float dist = Cfg.ThirdPersonDistance.Value;
                foreach (var h in Physics.SphereCastAll(pivot, 0.22f, dir, dist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.distance <= 0f) continue;
                    if (CharacterRagdoll.TryGetCharacterFromCollider(h.collider, out var c) && c == me) continue;
                    if (Item.TryGetItemFromCollider(h.collider, out var item) && item != null && item.itemState != ItemState.Ground) continue;
                    dist = Mathf.Min(dist, Mathf.Max(0.4f, h.distance - 0.15f));
                }
                t.position = pivot + dir * dist + t.right * 0.35f;
            }
        }

        /// <summary>En 3e personne, le jeu doit afficher le corps du joueur local (normalement caché).</summary>
        [HarmonyPatch(typeof(HideTheBody), nameof(HideTheBody.Update))]
        private static class ShowBodyPatch
        {
            private static bool Prefix(HideTheBody __instance)
            {
                if (!State.ThirdPerson || __instance.character == null || !G.IsMe(__instance.character)) return true;
                if (!__instance.isShowing) __instance.Toggle(true);
                return false;
            }
        }

        /// <summary>La GodCam du jeu floute l'écran : on retire le flou quand on l'utilise comme caméra libre.</summary>
        [HarmonyPatch(typeof(MainCameraMovement), nameof(MainCameraMovement.LateUpdate))]
        private static class FreecamBlurPatch
        {
            private static void Postfix(MainCameraMovement __instance)
            {
                if (!State.FreeCam || !__instance.isGodCam) return;
                var gui = GUIManager.instance;
                if (gui != null && gui.blurVolume != null) gui.blurVolume.weight = 0f;
            }
        }

        // ================================================================== Déblocages (locaux)

        [HarmonyPatch(typeof(CustomizationOption), nameof(CustomizationOption.IsLocked), MethodType.Getter)]
        private static class CosmeticsPatch
        {
            private static void Postfix(ref bool __result)
            {
                if (Cfg.UnlockCosmetics.Value) __result = false;
            }
        }

        [HarmonyPatch(typeof(AchievementManager), nameof(AchievementManager.GetMaxAscent))]
        private static class AscentsPatch
        {
            private static void Postfix(ref int __result)
            {
                if (Cfg.UnlockAscents.Value) __result = Math.Max(__result, Ascents.MAX_ASCENT);
            }
        }

        // ================================================================== Menu ouvert : bloque les contrôles du jeu

        [HarmonyPatch(typeof(Character), nameof(Character.CanDoInput))]
        private static class CanDoInputPatch
        {
            private static void Postfix(ref bool __result)
            {
                if (State.MenuOpen) __result = false;
            }
        }

        [HarmonyPatch(typeof(CharacterMovement), nameof(CharacterMovement.CanMoveCamera))]
        private static class CanMoveCameraPatch
        {
            private static void Postfix(ref bool __result)
            {
                if (State.MenuOpen) __result = false;
            }
        }

        [HarmonyPatch(typeof(CharacterInput), nameof(CharacterInput.Sample))]
        private static class InputSamplePatch
        {
            private static void Postfix(CharacterInput __instance)
            {
                if (!State.MenuOpen) return;
                __instance.ResetInput();
                __instance.scrollInput = 0f;
                __instance.pingWasPressed = false;
                __instance.selectSlotForwardWasPressed = false;
                __instance.selectSlotBackwardWasPressed = false;
                __instance.unselectSlotWasPressed = false;
                __instance.selectBackpackWasPressed = false;
                __instance.scrollBackwardWasPressed = false;
                __instance.scrollForwardWasPressed = false;
                __instance.scrollBackwardIsPressed = false;
                __instance.scrollForwardIsPressed = false;
            }
        }

        [HarmonyPatch(typeof(CursorHandler), nameof(CursorHandler.Update))]
        private static class CursorPatch
        {
            private static void Postfix()
            {
                if (!State.MenuOpen) return;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
