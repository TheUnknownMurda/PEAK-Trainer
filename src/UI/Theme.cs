using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PeakTrainer
{
    /// <summary>
    /// Thème "coucher de soleil" : fond bleu nuit, accent orange → rose (couleurs du logo),
    /// coins arrondis dessinés par le shader IMGUI (GUI.DrawTexture avec rayon), police Segoe UI
    /// et icônes Segoe Fluent Icons quand elles sont installées.
    /// </summary>
    internal static class Theme
    {
        // ------------------------------------------------------------------ Palette
        internal static readonly Color Backdrop = Hex("0B0D13");
        internal static readonly Color Bg = Hex("10131B");
        internal static readonly Color Sidebar = Hex("0D1017");
        internal static readonly Color Surface = Hex("171B25");
        internal static readonly Color Surface2 = Hex("1F2430");
        internal static readonly Color Surface3 = Hex("2A3040");
        internal static readonly Color Line = new Color(1f, 1f, 1f, 0.06f);
        internal static readonly Color Text = Hex("EEF1F7");
        internal static readonly Color TextDim = Hex("A0A7B8");
        internal static readonly Color TextFaint = Hex("7A8294");
        internal static readonly Color Accent = Hex("FF8A4C");
        internal static readonly Color Accent2 = Hex("FF5C7A");
        internal static readonly Color Ok = Hex("4ADE80");
        internal static readonly Color Warn = Hex("FBBF24");
        internal static readonly Color Danger = Hex("F26D6D");

        // ------------------------------------------------------------------ Icônes (Segoe Fluent Icons / MDL2)
        internal const string IHome = "", IHeart = "", IWalk = "", IBag = "", IWorld = "",
            IPeople = "", IFun = "", IEye = "", IGear = "", ISearch = "", IClose = "",
            IBolt = "", IShield = "", IPlane = "", IGrid = "", IUp = "", ITarget = "",
            ICamera = "", IStar = "", IPower = "", ISpark = "", IFlag = "", ISun = "",
            IMoon = "", IBug = "", IFire = "", IClock = "", ISpeed = "", IKeyboard = "",
            IPalette = "", IUnlock = "", IInfo = "", IPlay = "", IRefresh = "",
            IStopwatch = "", IDrop = "", IGame = "", ICheck = "", IWarn = "", IPin = "",
            IChevron = "", IContact = "", IPackage = "", IActivity = "", IEmoji = "";

        // ------------------------------------------------------------------ Polices & styles
        internal static Font Ui, UiBold, Icons;
        internal static GUIStyle Title, H1, Label, LabelBold, Desc, Small, Section, ChipText, Icon, Field, Placeholder,
            Center, CenterBold, CenterSmall, EspText, EspShadow, Watermark, WatermarkShadow, Mono;
        internal static GUISkin Skin;
        internal static Texture2D Logo;

        private static int _builtMode = -1;

        internal static bool HasIcons => Icons != null;

        internal static void Init()
        {
            int mode = Cfg.ColorMode.Value;
            if (Skin != null && mode == _builtMode) return;
            _builtMode = mode;

            if (Ui == null)
            {
                var installed = Font.GetOSInstalledFontNames() ?? new string[0];
                Ui = Pick(installed, "Segoe UI");
                UiBold = Pick(installed, "Segoe UI Semibold", "Segoe UI");
                Icons = Pick(installed, "Segoe Fluent Icons", "Segoe MDL2 Assets");
            }

            Title = Make(UiBold, 17, Text);
            H1 = Make(UiBold, 22, Text);
            Label = Make(Ui, 14, Text);
            LabelBold = Make(UiBold, 14, Text);
            Desc = Make(Ui, 12, TextDim);
            Desc.wordWrap = true;
            Small = Make(Ui, 12, TextFaint);
            Small.wordWrap = true;
            Section = Make(UiBold, 11, TextDim);
            ChipText = Make(UiBold, 11, TextDim);
            ChipText.alignment = TextAnchor.MiddleCenter;
            Center = Make(Ui, 13, Text);
            Center.alignment = TextAnchor.MiddleCenter;
            CenterBold = Make(UiBold, 13, Text);
            CenterBold.alignment = TextAnchor.MiddleCenter;
            CenterSmall = Make(Ui, 11, TextDim);
            CenterSmall.alignment = TextAnchor.MiddleCenter;
            Icon = Make(Icons, 16, Text);
            Icon.alignment = TextAnchor.MiddleCenter;
            Mono = Make(Ui, 12, TextDim);
            Placeholder = Make(Ui, 14, TextFaint);
            Placeholder.alignment = TextAnchor.MiddleLeft;
            EspText = Make(UiBold, 13, Color.white);
            EspText.alignment = TextAnchor.MiddleCenter;
            EspShadow = Make(UiBold, 13, new Color(0f, 0f, 0f, 0.85f));
            EspShadow.alignment = TextAnchor.MiddleCenter;
            Watermark = Make(UiBold, 12, new Color(1f, 1f, 1f, 0.85f));
            WatermarkShadow = Make(UiBold, 12, new Color(0f, 0f, 0f, 0.6f));

            BuildSkin();
            if (Logo == null) Logo = LoadLogo();
        }

        private static Font Pick(string[] installed, params string[] names)
        {
            foreach (var n in names)
            {
                if (!installed.Contains(n)) continue;
                try { return Font.CreateDynamicFontFromOSFont(n, 16); }
                catch { }
            }
            return null;
        }

        private static GUIStyle Make(Font f, int size, Color color)
        {
            var s = new GUIStyle
            {
                font = f,
                fontSize = size,
                richText = true,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.UpperLeft,
            };
            s.normal.textColor = color;
            return s;
        }

        /// <summary>Skin dédié (champ de texte transparent, barre de défilement fine) appliqué seulement à nos fenêtres.</summary>
        private static void BuildSkin()
        {
            var b = GUI.skin;
            Skin = ScriptableObject.CreateInstance<GUISkin>();
            Skin.hideFlags = HideFlags.HideAndDontSave;
            Skin.font = Ui != null ? Ui : b.font;
            Skin.label = new GUIStyle(Label);
            Skin.button = new GUIStyle(b.button);
            Skin.box = new GUIStyle(b.box);
            Skin.window = new GUIStyle(GUIStyle.none);
            Skin.scrollView = new GUIStyle(GUIStyle.none);

            Skin.textField = new GUIStyle(b.textField)
            {
                font = Ui,
                fontSize = 14,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
            };
            foreach (var st in new[] { Skin.textField.normal, Skin.textField.hover, Skin.textField.focused, Skin.textField.active,
                         Skin.textField.onNormal, Skin.textField.onHover, Skin.textField.onFocused, Skin.textField.onActive })
            {
                st.background = null;
                st.textColor = Text;
            }
            Field = Skin.textField;

            var thumb = Rounded(Surface3, 8, 4);
            Skin.verticalScrollbar = new GUIStyle(b.verticalScrollbar) { fixedWidth = 8, margin = new RectOffset(4, 2, 2, 2), border = new RectOffset(0, 0, 0, 0) };
            Skin.verticalScrollbar.normal.background = null;
            Skin.verticalScrollbarThumb = new GUIStyle(b.verticalScrollbarThumb) { fixedWidth = 8, border = new RectOffset(4, 4, 4, 4) };
            Skin.verticalScrollbarThumb.normal.background = thumb;
            Skin.verticalScrollbarUpButton = new GUIStyle(GUIStyle.none) { fixedHeight = 0, fixedWidth = 0 };
            Skin.verticalScrollbarDownButton = new GUIStyle(GUIStyle.none) { fixedHeight = 0, fixedWidth = 0 };
            Skin.horizontalScrollbar = new GUIStyle(GUIStyle.none) { fixedHeight = 0 };
            Skin.horizontalScrollbarThumb = new GUIStyle(GUIStyle.none) { fixedHeight = 0 };
            Skin.horizontalScrollbarLeftButton = new GUIStyle(GUIStyle.none);
            Skin.horizontalScrollbarRightButton = new GUIStyle(GUIStyle.none);
            Skin.settings.cursorColor = Accent;
            Skin.settings.selectionColor = new Color(Accent.r, Accent.g, Accent.b, 0.35f);
            Skin.settings.doubleClickSelectsWord = true;
            Skin.settings.tripleClickSelectsLine = true;
        }

        // ------------------------------------------------------------------ Couleurs & dessin

        internal static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        internal static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>
        /// Correction optionnelle des fonds (Réglages) : 0 = aucune (vérifié au pixel près dans le jeu),
        /// 1 = linéaire, 2 = moitié, 3 = linéaire + moitié. Attention : sur un bureau Windows en HDR,
        /// les captures d'écran du bureau sont surexposées ; seule la capture du trainer (F11) est fidèle.
        /// </summary>
        internal static Color Fix(Color c)
        {
            switch (Cfg.ColorMode.Value)
            {
                case 1: { var l = c.linear; return new Color(l.r, l.g, l.b, c.a); }
                case 2: return new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, c.a);
                case 3: { var l = c.linear; return new Color(l.r * 0.5f, l.g * 0.5f, l.b * 0.5f, c.a); }
                default: return c;
            }
        }

        internal static void Fill(Rect r, Color c, float radius = 0f)
        {
            if (Event.current.type != EventType.Repaint || c.a <= 0f) return;
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Fix(c), 0f, radius);
        }

        internal static void Stroke(Rect r, Color c, float radius, float width)
        {
            if (Event.current.type != EventType.Repaint || c.a <= 0f) return;
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Fix(c), width, radius);
        }

        /// <summary>Dégradé horizontal accent → accent2 (barres, pastilles actives).</summary>
        internal static void FillGradient(Rect r, float radius, float alpha = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_gradient == null || _gradientMode != Cfg.ColorMode.Value)
            {
                _gradientMode = Cfg.ColorMode.Value;
                _gradient = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int x = 0; x < 64; x++) _gradient.SetPixel(x, 0, Color.Lerp(Accent, Accent2, x / 63f));
                _gradient.Apply();
            }
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
            GUI.DrawTexture(r, _gradient, ScaleMode.StretchToFill, true, 0f, Fix(new Color(1f, 1f, 1f, alpha)), 0f, radius);
        }

        private static Texture2D _gradient;
        private static int _gradientMode = -1;

        internal static void Glyph(Rect r, string icon, Color color, int size = 16)
        {
            if (Icons == null || string.IsNullOrEmpty(icon)) return;
            Icon.fontSize = size;
            Icon.normal.textColor = color;
            GUI.Label(r, icon, Icon);
        }

        internal static void DrawText(Rect r, string text, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        internal static void Image(Rect r, Texture tex)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true, 0f, Fix(Color.white), 0f, 0f);
        }

        /// <summary>Texture 9-slice arrondie (pour les styles IMGUI qui ont besoin d'une texture).</summary>
        internal static Texture2D Rounded(Color c, int size, int radius)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var fixedColor = Fix(c);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                t.SetPixel(x, y, new Color(fixedColor.r, fixedColor.g, fixedColor.b, fixedColor.a * a));
            }
            t.Apply();
            return t;
        }

        private static Texture2D LoadLogo()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("PeakTrainer.logo.png"))
                {
                    if (s == null) return null;
                    var ms = new MemoryStream();
                    s.CopyTo(ms);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                    tex.LoadImage(ms.ToArray());
                    tex.filterMode = FilterMode.Bilinear;
                    return tex;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Logo introuvable : " + e.Message);
                return null;
            }
        }
    }
}
