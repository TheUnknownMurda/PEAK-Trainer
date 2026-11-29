using System.Collections.Generic;
using UnityEngine;

namespace PeakTrainer
{
    /// <summary>Notifications en pastilles, en bas au centre.</summary>
    internal static class Toast
    {
        private struct Entry
        {
            public string Text;
            public float Start, Until;
        }

        private static readonly List<Entry> Entries = new List<Entry>();

        /// <param name="delay">Décalage d'apparition (ex. pour ne pas figurer dans une capture d'écran).</param>
        internal static void Show(string text, float seconds = 2.6f, float delay = 0f)
        {
            float start = Time.unscaledTime + delay;
            Entries.Add(new Entry { Text = text, Start = start, Until = start + seconds });
            if (Entries.Count > 4) Entries.RemoveAt(0);
        }

        /// <summary>À appeler avec GUI.matrix déjà mis à l'échelle <paramref name="scale"/>.</summary>
        internal static void Draw(float scale)
        {
            Entries.RemoveAll(e => e.Until < Time.unscaledTime);
            if (Entries.Count == 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            float y = h - 130f;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                var e = Entries[i];
                if (e.Start > Time.unscaledTime) continue;
                var size = Theme.LabelBold.CalcSize(new GUIContent(e.Text));
                float t = Mathf.Clamp01((Time.unscaledTime - e.Start) / 0.15f);
                var r = new Rect((w - size.x - 48f) / 2f, y - 38f + (1f - t) * 10f, size.x + 48f, 38f);
                Theme.Fill(r, Theme.A(Theme.Bg, 0.92f), 19f);
                Theme.Stroke(r, Theme.A(Theme.Accent, 0.45f), 19f, 1f);
                Theme.FillGradient(new Rect(r.x + 14f, r.center.y - 4f, 8f, 8f), 4f);
                GUI.Label(new Rect(r.x + 30f, r.y + 9f, size.x + 4f, 20f), e.Text, Theme.LabelBold);
                y -= 46f;
            }
        }
    }
}
