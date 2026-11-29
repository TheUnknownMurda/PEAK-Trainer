using System.Collections.Generic;
using UnityEngine;

namespace PeakTrainer
{
    internal enum Btn { Primary, Secondary, Danger, Ghost }

    /// <summary>Composants de l'interface (interrupteurs, curseurs, boutons, cartes, tuiles, pastilles).</summary>
    internal static class W
    {
        private static readonly Dictionary<string, float> Anim = new Dictionary<string, float>();
        private static readonly Dictionary<string, Rect> CardRects = new Dictionary<string, Rect>();
        private static readonly Stack<string> Cards = new Stack<string>();
        private static bool _firstRowInCard;

        internal static bool Hover(Rect r) => r.Contains(Event.current.mousePosition);

        internal static bool Click(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

        /// <summary>Valeur animée (0→1) propre à un identifiant.</summary>
        internal static float Animate(string id, float target, float speed = 9f)
        {
            if (!Anim.TryGetValue(id, out var v)) v = target;
            if (Event.current.type == EventType.Repaint) v = Mathf.MoveTowards(v, target, Time.unscaledDeltaTime * speed);
            Anim[id] = v;
            return v;
        }

        // ------------------------------------------------------------------ Mise en page

        internal static void SectionTitle(string title, string icon = null)
        {
            GUILayout.Space(14f);
            var r = GUILayoutUtility.GetRect(10f, 18f, GUILayout.ExpandWidth(true));
            float x = r.x + 4f;
            if (icon != null && Theme.HasIcons)
            {
                Theme.Glyph(new Rect(x, r.y, 16f, 18f), icon, Theme.TextFaint, 12);
                x += 18f;
            }
            GUI.Label(new Rect(x, r.y + 1f, r.width, 18f), title.ToUpperInvariant(), Theme.Section);
            GUILayout.Space(4f);
        }

        /// <summary>Carte arrondie : le fond est dessiné avec le rectangle mesuré à la frame précédente.</summary>
        internal static void BeginCard(string id)
        {
            if (CardRects.TryGetValue(id, out var cr)) Theme.Fill(cr, Theme.Surface, 12f);
            GUILayout.BeginVertical();
            Cards.Push(id);
            _firstRowInCard = true;
        }

        internal static void EndCard()
        {
            GUILayout.EndVertical();
            var id = Cards.Pop();
            if (Event.current.type == EventType.Repaint) CardRects[id] = GUILayoutUtility.GetLastRect();
        }

        /// <summary>Réserve une ligne dans la carte courante et trace le séparateur.</summary>
        internal static Rect Row(float height)
        {
            var r = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            if (!_firstRowInCard) Theme.Fill(new Rect(r.x + 14f, r.y, r.width - 28f, 1f), Theme.Line);
            _firstRowInCard = false;
            return r;
        }

        // ------------------------------------------------------------------ Éléments de base

        internal static void Switch(Rect r, bool on, string id)
        {
            float t = Animate("sw" + id, on ? 1f : 0f);
            if (t > 0.01f) Theme.FillGradient(r, r.height / 2f, t);
            if (t < 0.99f) Theme.Fill(r, Theme.A(Theme.Surface3, 1f - t), r.height / 2f);
            float k = r.height - 6f;
            var knob = new Rect(Mathf.Lerp(r.x + 3f, r.xMax - 3f - k, t), r.y + 3f, k, k);
            Theme.Fill(knob, Color.white, k / 2f);
        }

        /// <summary>Petite étiquette (touche, "Hôte", valeur). Renvoie le x de son bord gauche.</summary>
        internal static float Chip(string text, float right, float centerY, Color? tint = null)
        {
            if (string.IsNullOrEmpty(text)) return right;
            var size = Theme.ChipText.CalcSize(new GUIContent(text));
            var r = new Rect(right - size.x - 14f, centerY - 10f, size.x + 14f, 20f);
            var c = tint ?? Theme.TextDim;
            Theme.Fill(r, Theme.A(c, 0.14f), 6f);
            Theme.DrawText(r, text, Theme.ChipText, c);
            return r.x - 6f;
        }

        internal static bool Button(Rect r, string text, Btn kind = Btn.Secondary, string icon = null)
        {
            bool hover = Hover(r);
            switch (kind)
            {
                case Btn.Primary:
                    Theme.FillGradient(r, 9f, hover ? 1f : 0.9f);
                    break;
                case Btn.Danger:
                    Theme.Fill(r, Theme.A(Theme.Danger, hover ? 0.32f : 0.2f), 9f);
                    break;
                case Btn.Ghost:
                    if (hover) Theme.Fill(r, Theme.A(Color.white, 0.05f), 9f);
                    break;
                default:
                    Theme.Fill(r, hover ? Theme.Surface3 : Theme.Surface2, 9f);
                    break;
            }
            Color tc = kind == Btn.Primary ? Color.white : kind == Btn.Danger ? Theme.Danger : Theme.Text;
            var content = new GUIContent(text);
            var size = Theme.CenterBold.CalcSize(content);
            float iconW = icon != null && Theme.HasIcons ? 20f : 0f;
            float total = size.x + iconW;
            float x = r.x + (r.width - total) / 2f;
            if (iconW > 0f) Theme.Glyph(new Rect(x, r.y, 16f, r.height), icon, tc, 13);
            Theme.DrawText(new Rect(x + iconW, r.y, size.x + 2f, r.height), text, Theme.CenterBold, tc);
            return Click(r);
        }

        /// <summary>Bouton dans la mise en page automatique.</summary>
        internal static bool ButtonL(string text, Btn kind = Btn.Secondary, string icon = null, float width = 0f, float height = 34f)
        {
            var r = width > 0f
                ? GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height))
                : GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true), GUILayout.Height(height));
            return Button(r, text, kind, icon);
        }

        // ------------------------------------------------------------------ Lignes d'options

        internal static bool ToggleRow(string id, string label, string desc, bool on, string key = null, bool host = false, string extra = null)
        {
            float h = string.IsNullOrEmpty(desc) ? 46f : 60f;
            var r = Row(h);
            if (Hover(r)) Theme.Fill(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, r.height - 4f), Theme.A(Color.white, 0.025f), 9f);

            var sw = new Rect(r.xMax - 16f - 44f, r.y + (h - 24f) / 2f, 44f, 24f);
            float chipX = sw.x - 10f;
            chipX = Chip(extra, chipX, r.center.y, Theme.Warn);
            chipX = Chip(key, chipX, r.center.y);
            if (host) chipX = Chip("Hôte", chipX, r.center.y, Theme.Accent);

            float textW = chipX - r.x - 20f;
            DrawLabels(r, label, desc, h, textW);
            Switch(sw, on, id);
            if (Click(r)) on = !on;
            return on;
        }

        internal static bool ActionRow(string label, string desc, string button, Btn kind = Btn.Secondary, string key = null, bool host = false, string icon = null)
        {
            float h = string.IsNullOrEmpty(desc) ? 46f : 60f;
            var r = Row(h);
            var size = Theme.CenterBold.CalcSize(new GUIContent(button));
            float bw = Mathf.Max(96f, size.x + (icon != null ? 44f : 28f));
            var br = new Rect(r.xMax - 16f - bw, r.y + (h - 32f) / 2f, bw, 32f);
            float chipX = br.x - 10f;
            chipX = Chip(key, chipX, r.center.y);
            if (host) chipX = Chip("Hôte", chipX, r.center.y, Theme.Accent);
            DrawLabels(r, label, desc, h, chipX - r.x - 20f);
            return Button(br, button, kind, icon);
        }

        internal static float SliderRow(string id, string label, float value, float min, float max, string format, string desc = null, bool indent = false)
        {
            float h = 56f;
            var r = Row(h);
            float x0 = r.x + (indent ? 34f : 16f);
            GUI.Label(new Rect(x0, r.y + 8f, r.width - 140f, 20f), label, indent ? Theme.Label : Theme.LabelBold);
            Chip(value.ToString(format), r.xMax - 16f, r.y + 18f, Theme.Accent);
            var track = new Rect(x0, r.y + 38f, r.xMax - 16f - x0, 4f);
            return Slider(id, track, value, min, max);
        }

        /// <summary>Curseur dessiné à la main (piste, remplissage dégradé, poignée ronde).</summary>
        internal static float Slider(string id, Rect track, float value, float min, float max)
        {
            int cid = GUIUtility.GetControlID(id.GetHashCode(), FocusType.Passive, track);
            var hit = new Rect(track.x - 8f, track.y - 12f, track.width + 16f, track.height + 24f);
            var e = Event.current;
            switch (e.GetTypeForControl(cid))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && hit.Contains(e.mousePosition))
                    {
                        GUIUtility.hotControl = cid;
                        value = ValueAt(track, e.mousePosition.x, min, max);
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == cid)
                    {
                        value = ValueAt(track, e.mousePosition.x, min, max);
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == cid)
                    {
                        GUIUtility.hotControl = 0;
                        e.Use();
                    }
                    break;
            }
            float t = Mathf.InverseLerp(min, max, value);
            Theme.Fill(track, Theme.Surface3, 2f);
            if (t > 0f) Theme.FillGradient(new Rect(track.x, track.y, track.width * t, track.height), 2f);
            bool active = GUIUtility.hotControl == cid || hit.Contains(e.mousePosition);
            float k = active ? 18f : 16f;
            var knob = new Rect(track.x + track.width * t - k / 2f, track.center.y - k / 2f, k, k);
            Theme.Fill(knob, Color.white, k / 2f);
            return value;
        }

        private static float ValueAt(Rect track, float x, float min, float max) =>
            Mathf.Lerp(min, max, Mathf.Clamp01((x - track.x) / Mathf.Max(1f, track.width)));

        private static void DrawLabels(Rect r, string label, string desc, float h, float width)
        {
            float y = string.IsNullOrEmpty(desc) ? r.y + (h - 20f) / 2f : r.y + 10f;
            GUI.Label(new Rect(r.x + 16f, y, width, 20f), label, Theme.LabelBold);
            if (!string.IsNullOrEmpty(desc))
                GUI.Label(new Rect(r.x + 16f, y + 21f, width, 18f), desc, Theme.Desc);
        }

        // ------------------------------------------------------------------ Tuiles & pastilles

        /// <summary>Grande tuile (page d'accueil). Renvoie vrai si cliquée.</summary>
        internal static bool Tile(Rect r, string icon, string label, string sub, bool on, bool action)
        {
            bool hover = Hover(r);
            if (on)
            {
                Theme.FillGradient(r, 14f, 0.22f);
                Theme.Stroke(r, Theme.A(Theme.Accent, 0.75f), 14f, 1.5f);
            }
            else Theme.Fill(r, hover ? Theme.Surface2 : Theme.Surface, 14f);

            var iconBox = new Rect(r.x + 14f, r.y + 14f, 34f, 34f);
            Theme.Fill(iconBox, on ? Theme.A(Theme.Accent, 0.22f) : Theme.Surface3, 10f);
            if (Theme.HasIcons) Theme.Glyph(iconBox, icon, on ? Theme.Accent : Theme.Text, 17);
            else Theme.DrawText(iconBox, label.Substring(0, 1), Theme.CenterBold, Theme.Text);

            string state = action ? "▶" : on ? "ON" : "OFF";
            var stateRect = new Rect(r.xMax - 50f, r.y + 18f, 36f, 20f);
            Theme.Fill(stateRect, on ? Theme.A(Theme.Ok, 0.18f) : Theme.A(Color.white, 0.06f), 6f);
            Theme.DrawText(stateRect, state, Theme.ChipText, on ? Theme.Ok : Theme.TextDim);

            GUI.Label(new Rect(r.x + 14f, r.yMax - 44f, r.width - 20f, 20f), label, Theme.LabelBold);
            GUI.Label(new Rect(r.x + 14f, r.yMax - 24f, r.width - 20f, 18f), sub, Theme.Small);
            return Click(r);
        }

        /// <summary>Pastille cliquable compacte (statuts, cibles, biomes).</summary>
        internal static bool Pill(Rect r, string text, bool on, string extra = null)
        {
            bool hover = Hover(r);
            if (on)
            {
                Theme.FillGradient(r, 9f, 0.25f);
                Theme.Stroke(r, Theme.A(Theme.Accent, 0.7f), 9f, 1.2f);
            }
            else Theme.Fill(r, hover ? Theme.Surface3 : Theme.Surface2, 9f);
            var tr = new Rect(r.x + 12f, r.y, r.width - 24f, r.height);
            Theme.DrawText(tr, text, Theme.Center, on ? Color.white : Theme.Text);
            if (!string.IsNullOrEmpty(extra))
                Theme.DrawText(new Rect(r.xMax - 46f, r.y, 40f, r.height), extra, Theme.CenterSmall, Theme.Warn);
            return Click(r);
        }

        /// <summary>Champ de saisie arrondi avec icône et texte indicatif.</summary>
        internal static string Search(Rect r, string value, string controlName, string placeholder)
        {
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            Theme.Fill(r, focused ? Theme.Surface2 : Theme.Surface, 10f);
            if (focused) Theme.Stroke(r, Theme.A(Theme.Accent, 0.7f), 10f, 1.2f);
            if (Theme.HasIcons) Theme.Glyph(new Rect(r.x + 8f, r.y, 22f, r.height), Theme.ISearch, Theme.TextDim, 13);
            var fr = new Rect(r.x + 34f, r.y + 2f, r.width - 64f, r.height - 4f);
            GUI.SetNextControlName(controlName);
            value = GUI.TextField(fr, value ?? "", Theme.Field);
            if (string.IsNullOrEmpty(value) && !focused) GUI.Label(fr, placeholder, Theme.Placeholder);
            if (!string.IsNullOrEmpty(value))
            {
                var clear = new Rect(r.xMax - 28f, r.y + (r.height - 20f) / 2f, 20f, 20f);
                if (Theme.HasIcons) Theme.Glyph(clear, Theme.IClose, Theme.TextDim, 10);
                else GUI.Label(clear, "x", Theme.Center);
                if (Click(clear)) { value = ""; GUIUtility.keyboardControl = 0; }
            }
            return value;
        }
    }
}
