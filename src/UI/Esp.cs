using System.Collections.Generic;
using UnityEngine;

namespace PeakTrainer
{
    /// <summary>Affiche joueurs, objets et valises à travers les murs.</summary>
    internal static class Esp
    {
        private struct Mark
        {
            public Character Char;
            public Vector3 Pos;
            public string Text;
            public Color Color;
        }

        private static readonly List<Mark> Marks = new List<Mark>();
        private static float _nextScan;

        private static readonly Color PlayerColor = new Color(0.45f, 0.85f, 1f);
        private static readonly Color DownColor = new Color(1f, 0.8f, 0.25f);
        private static readonly Color DeadColor = new Color(1f, 0.35f, 0.35f);
        private static readonly Color ItemColor = new Color(0.95f, 0.95f, 0.6f);
        private static readonly Color LuggageColor = new Color(0.75f, 0.55f, 1f);

        internal static bool Any => Cfg.EspPlayers.Value || Cfg.EspItems.Value || Cfg.EspLuggage.Value;

        internal static void Scan()
        {
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 0.25f;
            Marks.Clear();
            if (!Any || !G.InGame) return;

            var me = G.Me;
            Vector3 origin = me.Center;
            float range = Cfg.EspRange.Value;

            if (Cfg.EspPlayers.Value)
                foreach (var c in G.Players())
                    if (!G.IsMe(c)) Marks.Add(new Mark { Char = c });

            if (Cfg.EspItems.Value && Item.ALL_ACTIVE_ITEMS != null)
            {
                foreach (var it in Item.ALL_ACTIVE_ITEMS)
                {
                    if (it == null || it.itemState != ItemState.Ground) continue;
                    var p = it.Center();
                    if (Vector3.Distance(p, origin) > range) continue;
                    Marks.Add(new Mark { Pos = p, Text = G.ItemName(it), Color = ItemColor });
                    if (Marks.Count > 250) break;
                }
            }

            if (Cfg.EspLuggage.Value && Luggage.ALL_LUGGAGE != null)
            {
                foreach (var l in Luggage.ALL_LUGGAGE)
                {
                    if (l == null || l.IsOpen) continue;
                    var p = l.Center();
                    if (Vector3.Distance(p, origin) > range * 2f) continue;
                    string name = null;
                    try { name = l.GetName(); } catch { }
                    if (string.IsNullOrWhiteSpace(name)) name = string.IsNullOrEmpty(l.displayName) ? "Valise" : l.displayName;
                    Marks.Add(new Mark { Pos = p, Text = name, Color = LuggageColor });
                }
            }
        }

        /// <summary>Coordonnées écran natives : seule la taille du texte suit l'échelle de l'interface.</summary>
        internal static void Draw(float scale)
        {
            if (Event.current.type != EventType.Repaint || Marks.Count == 0 || !G.InGame) return;
            var cam = G.Cam;
            if (cam == null) return;
            Vector3 origin = G.Me.Center;
            int size = Mathf.RoundToInt(13f * scale);
            if (Theme.EspText.fontSize != size) Theme.EspText.fontSize = Theme.EspShadow.fontSize = size;

            foreach (var m in Marks)
            {
                Vector3 world;
                string text;
                Color color;
                if (m.Char != null)
                {
                    if (m.Char.data == null) continue;
                    world = m.Char.Head + Vector3.up * 0.6f;
                    string state = m.Char.data.dead ? " (mort)" : m.Char.data.fullyPassedOut || m.Char.data.passedOut ? " (KO)" : "";
                    text = m.Char.characterName + state;
                    color = m.Char.data.dead ? DeadColor : state.Length > 0 ? DownColor : PlayerColor;
                }
                else
                {
                    world = m.Pos;
                    text = m.Text;
                    color = m.Color;
                }

                var sp = cam.WorldToScreenPoint(world);
                if (sp.z <= 0f) continue;
                float dist = Vector3.Distance(origin, world);
                var content = new GUIContent($"{text}  {dist:0} m");
                var dim = Theme.EspText.CalcSize(content);
                var r = new Rect(sp.x - dim.x / 2f, Screen.height - sp.y - dim.y / 2f, dim.x, dim.y);
                GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), content, Theme.EspShadow);
                Theme.EspText.normal.textColor = color;
                GUI.Label(r, content, Theme.EspText);
            }
        }
    }
}
