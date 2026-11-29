using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PeakTrainer
{
    /// <summary>Raccourcis clavier (Input System) + réassignation depuis le menu.</summary>
    internal static class Hotkeys
    {
        private static readonly Dictionary<ConfigEntry<string>, KeyValuePair<string, Key>> Cache =
            new Dictionary<ConfigEntry<string>, KeyValuePair<string, Key>>();

        /// <summary>Touche en cours de réassignation (null = aucune).</summary>
        internal static ConfigEntry<string> Rebinding;

        private static Key Get(ConfigEntry<string> e)
        {
            if (!Cache.TryGetValue(e, out var c) || c.Key != e.Value)
            {
                if (!Enum.TryParse(e.Value, true, out Key k)) k = Key.None;
                c = new KeyValuePair<string, Key>(e.Value, k);
                Cache[e] = c;
            }
            return c.Value;
        }

        internal static bool Down(ConfigEntry<string> e)
        {
            var k = Get(e);
            var kb = Keyboard.current;
            if (k == Key.None || kb == null) return false;
            try { return kb[k].wasPressedThisFrame; }
            catch { return false; }
        }

        internal static void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (Rebinding != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.wasPressedThisFrame) continue;
                    Rebinding.Value = key.keyCode == Key.Escape ? "None" : key.keyCode.ToString();
                    Rebinding = null;
                    break;
                }
                return;
            }

            if (Down(Cfg.MenuKey) || Down(Cfg.MenuKeyAlt)) Menu.Toggle();
            if (State.TypingInMenu) return;

            if (Down(Cfg.FlyKey)) Features.ToggleFly();
            if (Down(Cfg.NoclipKey)) Features.ToggleNoclip();
            if (Down(Cfg.GodKey)) Features.ToggleGod();
            if (Down(Cfg.TeleportKey)) G.TeleportToAim();
            if (Down(Cfg.HealKey)) G.HealSelf();
            if (Down(Cfg.SuperJumpKey)) Features.SuperJump();
            if (Down(Cfg.FreecamKey)) Features.ToggleFreeCam();
            if (Down(Cfg.ReviveKey)) G.ReviveSelf();
            if (Down(Cfg.ThirdPersonKey)) Features.ToggleThirdPerson();
            if (Down(Cfg.ScreenshotKey)) Features.TakeScreenshot();
        }
    }
}
