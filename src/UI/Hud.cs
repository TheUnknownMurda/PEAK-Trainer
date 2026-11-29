using System.Linq;
using UnityEngine;

namespace PeakTrainer
{
    /// <summary>Panneau d'infos (haut droite) et rappel de touche (haut gauche).</summary>
    internal static class Hud
    {
        private static float _fps, _fpsTimer;
        private static int _frames;

        internal static void Tick()
        {
            _frames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer < 0.5f) return;
            _fps = _frames / _fpsTimer;
            _frames = 0;
            _fpsTimer = 0f;
        }

        internal static string FogText()
        {
            if (Cfg.FreezeFog.Value) return "gelée";
            var fog = OrbFogHandler.Instance;
            if (fog == null) return "—";
            if (fog.isMoving) return "monte !";
            if (fog.hasArrived) return "arrêtée";
            float left = Mathf.Max(0f, fog.maxWaitTime - fog.currentWaitTime);
            return $"dans {(int)(left / 60f)}:{(int)(left % 60f):00}";
        }

        internal static float Altitude => G.InGame ? G.Me.Center.y : 0f;

        internal static string Summary() =>
            $"{Menu.SafeSegmentName()}  ·  altitude {Altitude:0} m  ·  brume {FogText()}";

        internal static void Draw(float scale)
        {
            if (!Cfg.InfoPanel.Value || !G.InGame || State.MenuOpen) return;
            var me = G.Me;
            var lines = new (string icon, string label, string value)[]
            {
                (Theme.IPin, "Biome", Menu.SafeSegmentName()),
                (Theme.IUp, "Altitude", $"{Altitude:0} m"),
                (Theme.IWarn, "Brume", FogText()),
                (Theme.ISpeed, "Vitesse", $"{me.data.avarageVelocity.magnitude * 3.6f:0} km/h"),
                (Theme.IPeople, "En vie", $"{G.Players().Count(c => !c.data.dead)}/{G.Players().Count()}"),
                (Theme.IActivity, "FPS", $"{_fps:0}"),
            };
            float w = 210f, lh = 24f;
            float h = 16f + lines.Length * lh;
            var r = new Rect(Screen.width / scale - 16f - w, 16f, w, h);
            Theme.Fill(r, Theme.A(Theme.Bg, 0.82f), 14f);
            Theme.Stroke(r, Theme.A(Color.white, 0.07f), 14f, 1f);
            float y = r.y + 8f;
            foreach (var l in lines)
            {
                if (Theme.HasIcons) Theme.Glyph(new Rect(r.x + 10f, y, 20f, lh), l.icon, Theme.Accent, 12);
                GUI.Label(new Rect(r.x + 36f, y + 3f, 80f, 18f), l.label, Theme.Desc);
                var size = Theme.LabelBold.CalcSize(new GUIContent(l.value));
                GUI.Label(new Rect(r.xMax - 12f - size.x, y + 2f, size.x + 2f, 20f), l.value, Theme.LabelBold);
                y += lh;
            }
        }

        /// <summary>Petite pastille "PEAK Trainer · [Inser]" sous le numéro de version du jeu.</summary>
        internal static void DrawWatermark(float scale)
        {
            if (!Cfg.Watermark.Value || State.MenuOpen) return;
            string text = $"PEAK Trainer  ·  {Cfg.MenuKey.Value}";
            int active = Features.ActiveCount();
            if (active > 0) text += $"  ·  {active} active{(active > 1 ? "s" : "")}";
            var size = Theme.Watermark.CalcSize(new GUIContent(text));
            var r = new Rect(10f, 34f, size.x + 40f, 24f);
            Theme.Fill(r, Theme.A(Theme.Bg, 0.6f), 12f);
            if (Theme.Logo != null) Theme.Image(new Rect(r.x + 5f, r.y + 3f, 18f, 18f), Theme.Logo);
            GUI.Label(new Rect(r.x + 29f, r.y + 4f, size.x + 4f, 18f), text, Theme.Watermark);
        }
    }
}
