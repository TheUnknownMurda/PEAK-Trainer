using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace PeakTrainer
{
    /// <summary>
    /// Fenêtre du trainer : barre latérale à icônes, en-tête avec recherche globale (Ctrl+F),
    /// pages en cartes, pied de page d'état. Toutes les options viennent du registre <see cref="Options"/>.
    /// </summary>
    internal static class Menu
    {
        private const float BaseW = 880f, BaseH = 600f, HeaderH = 68f, SideW = 204f, FooterH = 34f;

        private static Rect _rect;
        private static bool _placed;
        private static string _page = "home";
        private static string _search = "";
        private static string _itemSearch = "";
        private static Character _itemTarget;
        private static readonly Dictionary<string, Vector2> Scroll = new Dictionary<string, Vector2>();
        private static readonly Vector3?[] Waypoints = new Vector3?[5];
        private static string _lastError;
        private static float _contentW = 600f;

        internal static float Scale => Cfg.UiScale.Value > 0.1f
            ? Cfg.UiScale.Value
            : Mathf.Clamp(Screen.height / 1080f, 0.8f, 2.2f);

        internal static void Toggle()
        {
            State.MenuOpen = !State.MenuOpen;
            if (!State.MenuOpen)
            {
                GUIUtility.keyboardControl = 0;
                State.TypingInMenu = false;
                Hotkeys.Rebinding = null;
                Cfg.SaveIfDirty();
            }
        }

        private static UnityEngine.EventSystems.EventSystem _blockedEventSystem;

        /// <summary>
        /// Un clic dans la fenêtre ne doit pas atteindre les boutons du jeu (menu principal) :
        /// on coupe l'EventSystem de Unity tant que la souris survole la fenêtre.
        /// </summary>
        internal static void UpdateClickBlock()
        {
            bool over = false;
            if (State.MenuOpen && _placed)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null)
                {
                    float s = Scale;
                    var p = mouse.position.ReadValue();
                    over = _rect.Contains(new Vector2(p.x / s, (Screen.height - p.y) / s));
                }
            }
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (over && es != null && es.enabled)
            {
                es.enabled = false;
                _blockedEventSystem = es;
            }
            else if (!over && _blockedEventSystem != null)
            {
                if (_blockedEventSystem) _blockedEventSystem.enabled = true;
                _blockedEventSystem = null;
            }
        }

        internal static void OpenPage(string page)
        {
            _page = page;
            _search = "";
        }

        // ================================================================== Fenêtre

        internal static void Draw()
        {
            if (!State.MenuOpen) return;
            float s = Scale;
            var oldMatrix = GUI.matrix;
            var oldSkin = GUI.skin;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            GUI.skin = Theme.Skin;

            float sw = Screen.width / s, sh = Screen.height / s;
            float w = Mathf.Min(BaseW, sw - 24f), h = Mathf.Min(BaseH, sh - 24f);
            if (!_placed)
            {
                _rect = new Rect((sw - w) / 2f, (sh - h) / 2f, w, h);
                _placed = true;
            }
            _rect.width = w;
            _rect.height = h;
            _rect.x = Mathf.Clamp(_rect.x, 0f, Mathf.Max(0f, sw - w));
            _rect.y = Mathf.Clamp(_rect.y, 0f, Mathf.Max(0f, sh - h));

            for (int i = 1; i <= 6; i++)
            {
                float e = i * 3f;
                Theme.Fill(new Rect(_rect.x - e, _rect.y - e + 4f, _rect.width + e * 2f, _rect.height + e * 2f), new Color(0f, 0f, 0f, 0.06f), 18f + e);
            }
            _rect = GUI.Window(0x5EA5, _rect, DrawWindow, GUIContent.none, GUIStyle.none);

            GUI.skin = oldSkin;
            GUI.matrix = oldMatrix;
        }

        private static void DrawWindow(int id)
        {
            HandleKeys();
            var full = new Rect(0f, 0f, _rect.width, _rect.height);
            Theme.Fill(full, Theme.Bg, 18f);

            var side = new Rect(0f, 0f, SideW, full.height);
            Theme.Fill(side, Theme.Sidebar, 18f);
            Theme.Fill(new Rect(SideW - 24f, 0f, 24f, full.height), Theme.Sidebar);
            Theme.Fill(new Rect(SideW, 0f, 1f, full.height), Theme.Line);
            Theme.Stroke(full, Theme.A(Color.white, 0.07f), 18f, 1f);

            DrawSidebar(side);
            DrawHeader(new Rect(SideW + 1f, 0f, full.width - SideW - 1f, HeaderH));
            DrawContent(new Rect(SideW + 1f, HeaderH, full.width - SideW - 1f, full.height - HeaderH - FooterH));
            DrawFooter(new Rect(SideW + 1f, full.height - FooterH, full.width - SideW - 1f, FooterH));

            GUI.DragWindow(new Rect(0f, 0f, full.width, HeaderH));
        }

        private static void HandleKeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if ((e.control || e.command) && e.keyCode == KeyCode.F)
            {
                GUI.FocusControl("pt_search");
                e.Use();
            }
            else if (e.keyCode == KeyCode.Escape && GUIUtility.keyboardControl != 0)
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }
        }

        // ================================================================== Barre latérale

        private static void DrawSidebar(Rect side)
        {
            var logo = new Rect(18f, 16f, 38f, 38f);
            if (Theme.Logo != null) Theme.Image(logo, Theme.Logo);
            else Theme.FillGradient(logo, 10f);
            GUI.Label(new Rect(64f, 16f, side.width - 70f, 22f), "PEAK Trainer", Theme.Title);
            GUI.Label(new Rect(64f, 37f, side.width - 70f, 18f), "v" + Plugin.Version, Theme.Small);

            float y = 78f;
            foreach (var p in Options.Pages)
            {
                var r = new Rect(10f, y, side.width - 20f, 40f);
                bool active = string.IsNullOrEmpty(_search) && _page == p.Id;
                bool hover = W.Hover(r);
                if (active)
                {
                    Theme.FillGradient(r, 10f, 0.18f);
                    Theme.Fill(new Rect(r.x, r.y + 10f, 3f, r.height - 20f), Theme.Accent, 2f);
                }
                else if (hover) Theme.Fill(r, Theme.A(Color.white, 0.04f), 10f);

                Color c = active ? Color.white : hover ? Theme.Text : Theme.TextDim;
                if (Theme.HasIcons) Theme.Glyph(new Rect(r.x + 10f, r.y, 26f, r.height), p.Icon, active ? Theme.Accent : c, 15);
                Theme.DrawText(new Rect(r.x + (Theme.HasIcons ? 44f : 14f), r.y + 10f, r.width - 50f, 20f), p.Title, active ? Theme.LabelBold : Theme.Label, c);
                if (W.Click(r))
                {
                    OpenPage(p.Id);
                    GUIUtility.keyboardControl = 0;
                }
                y += 44f;
            }

            var hostRect = new Rect(14f, side.height - 52f, side.width - 28f, 36f);
            Theme.Fill(hostRect, Theme.Surface, 10f);
            bool host = G.IsHost;
            Theme.Fill(new Rect(hostRect.x + 12f, hostRect.center.y - 4f, 8f, 8f), host ? Theme.Ok : Theme.Warn, 4f);
            Theme.DrawText(new Rect(hostRect.x + 28f, hostRect.y + 9f, hostRect.width - 30f, 20f),
                host ? "Tu es l'hôte" : "Tu es invité", Theme.Label, Theme.TextDim);
        }

        // ================================================================== En-tête

        private static void DrawHeader(Rect r)
        {
            bool searching = !string.IsNullOrEmpty(_search);
            var page = Options.PageById(_page);
            string title = searching ? "Recherche" : page.Title;
            string desc = searching ? "Résultats dans toutes les pages." : page.Desc;

            float searchW = Mathf.Min(300f, r.width * 0.42f);
            var close = new Rect(r.xMax - 16f - 34f, r.y + 17f, 34f, 34f);
            var search = new Rect(close.x - 12f - searchW, r.y + 16f, searchW, 36f);

            GUI.Label(new Rect(r.x + 24f, r.y + 12f, search.x - r.x - 30f, 28f), title, Theme.H1);
            GUI.Label(new Rect(r.x + 24f, r.y + 40f, search.x - r.x - 30f, 18f), desc, Theme.Desc);

            _search = W.Search(search, _search, "pt_search", "Rechercher une option…  Ctrl+F");
            string focused = GUI.GetNameOfFocusedControl();
            State.TypingInMenu = focused == "pt_search" || focused == "pt_items";

            bool hover = W.Hover(close);
            Theme.Fill(close, hover ? Theme.A(Theme.Danger, 0.25f) : Theme.Surface, 10f);
            if (Theme.HasIcons) Theme.Glyph(close, Theme.IClose, hover ? Theme.Danger : Theme.TextDim, 12);
            else Theme.DrawText(close, "×", Theme.CenterBold, Theme.TextDim);
            if (W.Click(close)) Toggle();
        }

        // ================================================================== Contenu

        private static void DrawContent(Rect content)
        {
            var area = new Rect(content.x + 20f, content.y + 2f, content.width - 28f, content.height - 4f);
            _contentW = area.width - 16f;
            bool searching = !string.IsNullOrEmpty(_search);
            string key = searching ? "search" : _page;

            GUILayout.BeginArea(area);
            Scroll.TryGetValue(key, out var sp);
            sp = GUILayout.BeginScrollView(sp, false, false);
            GUILayout.BeginVertical(GUILayout.Width(_contentW));
            try
            {
                if (searching) PageSearch();
                else
                {
                    switch (_page)
                    {
                        case "home": PageHome(); break;
                        case "survie": PageSurvival(); break;
                        case "move": PageMove(); break;
                        case "items": PageItems(); break;
                        case "world": PageWorld(); break;
                        case "group": PageGroup(); break;
                        case "fun": PageFun(); break;
                        case "view": PageView(); break;
                        case "settings": PageSettings(); break;
                    }
                }
            }
            catch (Exception e)
            {
                if (_lastError != e.Message)
                {
                    _lastError = e.Message;
                    Plugin.Log.LogWarning("Menu : " + e);
                }
            }
            GUILayout.Space(18f);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            Scroll[key] = sp;
            GUILayout.EndArea();
        }

        private static void DrawFooter(Rect r)
        {
            Theme.Fill(new Rect(r.x, r.y, r.width, 1f), Theme.Line);
            string left;
            if (G.InGame)
            {
                int players = G.Players().Count();
                left = $"{players} joueur{(players > 1 ? "s" : "")}  ·  {SafeSegmentName()}";
            }
            else left = "Menu principal";
            GUI.Label(new Rect(r.x + 24f, r.y + 9f, r.width * 0.5f, 18f), left, Theme.Small);

            int active = Features.ActiveCount();
            string right = $"{active} option{(active > 1 ? "s" : "")} active{(active > 1 ? "s" : "")}  ·  [{Cfg.MenuKey.Value}] fermer";
            var size = Theme.Small.CalcSize(new GUIContent(right));
            GUI.Label(new Rect(r.xMax - 20f - size.x, r.y + 9f, size.x + 4f, 18f), right, Theme.Small);
        }

        // ================================================================== Rendu générique

        private static string KeyHint(ConfigEntry<string> k) =>
            k == null || string.IsNullOrEmpty(k.Value) || k.Value == "None" ? null : k.Value;

        private static void RenderSection(string page, string section, string icon = null)
        {
            var opts = Options.In(page, section).ToList();
            if (opts.Count == 0) return;
            W.SectionTitle(section, icon);
            if (opts.All(o => o.Compact)) { RenderCompactGrid(page + "/" + section, opts); return; }
            W.BeginCard(page + "/" + section);
            foreach (var o in opts) RenderOpt(o);
            W.EndCard();
        }

        private static void RenderOpt(Opt o, bool indent = false)
        {
            switch (o.Kind)
            {
                case OptKind.Toggle:
                {
                    bool cur = SafeGet(o);
                    bool nv = W.ToggleRow(o.Id, o.Label, o.Desc, cur, KeyHint(o.Key), o.Host, o.Extra?.Invoke());
                    if (nv != cur) G.Try(() => o.Set(nv));
                    if (o.Child != null && SafeGet(o)) RenderOpt(o.Child, true);
                    break;
                }
                case OptKind.Slider:
                {
                    float cur = o.GetF();
                    float nv = W.SliderRow(o.Id, o.Label, cur, o.Min, o.Max, o.Fmt, o.Desc, indent);
                    if (Mathf.Abs(nv - cur) > 0.0001f) o.SetF(nv);
                    break;
                }
                default:
                {
                    string label = o.Label;
                    string extra = o.Extra?.Invoke();
                    if (!string.IsNullOrEmpty(extra)) label += $"   <color=#{ColorUtility.ToHtmlStringRGB(Theme.Accent)}>{extra}</color>";
                    if (W.ActionRow(label, o.Desc, o.Button, o.Style, KeyHint(o.Key), o.Host, o.Icon)) G.Try(o.Run);
                    break;
                }
            }
        }

        private static bool SafeGet(Opt o)
        {
            try { return o.Get(); }
            catch { return false; }
        }

        private static void RenderCompactGrid(string id, List<Opt> opts)
        {
            W.BeginCard(id);
            GUILayout.Space(10f);
            const int cols = 3;
            float gap = 8f, pad = 12f;
            float cw = (_contentW - pad * 2f - gap * (cols - 1)) / cols;
            for (int i = 0; i < opts.Count; i += cols)
            {
                var row = GUILayoutUtility.GetRect(10f, 36f, GUILayout.ExpandWidth(true));
                for (int j = 0; j < cols && i + j < opts.Count; j++)
                {
                    var o = opts[i + j];
                    var pr = new Rect(row.x + pad + j * (cw + gap), row.y, cw, 34f);
                    bool cur = SafeGet(o);
                    if (W.Pill(pr, o.Label, cur, o.Extra?.Invoke())) G.Try(() => o.Set(!cur));
                }
                GUILayout.Space(6f);
            }
            GUILayout.BeginHorizontal();
            GUILayout.Space(pad);
            if (W.ButtonL("Tout bloquer", Btn.Secondary, null, 0f, 32f)) foreach (var o in opts) o.Set(true);
            GUILayout.Space(gap);
            if (W.ButtonL("Tout débloquer", Btn.Ghost, null, 0f, 32f)) foreach (var o in opts) o.Set(false);
            GUILayout.Space(pad);
            GUILayout.EndHorizontal();
            GUILayout.Space(12f);
            W.EndCard();
        }

        private static void Hint(string text)
        {
            GUILayout.Space(6f);
            GUILayout.Label(text, Theme.Small);
        }

        // ================================================================== Pages

        private static void PageSearch()
        {
            var results = Options.Search(_search);
            if (results.Count == 0)
            {
                GUILayout.Space(30f);
                GUILayout.Label($"Aucune option ne correspond à « {_search} ».", Theme.Label);
                Hint("Essaie un autre mot : vol, faim, brume, objet, caméra…");
                return;
            }
            foreach (var page in Options.Pages)
            {
                var inPage = results.Where(o => o.Page == page.Id).ToList();
                if (inPage.Count == 0) continue;
                W.SectionTitle(page.Title, page.Icon);
                W.BeginCard("search/" + page.Id);
                foreach (var o in inPage) RenderOpt(o);
                W.EndCard();
            }
        }

        private static void PageHome()
        {
            GUILayout.Space(8f);
            var hero = GUILayoutUtility.GetRect(10f, 96f, GUILayout.ExpandWidth(true));
            Theme.FillGradient(hero, 16f, 0.14f);
            Theme.Stroke(hero, Theme.A(Theme.Accent, 0.3f), 16f, 1f);
            var logo = new Rect(hero.x + 20f, hero.y + 18f, 60f, 60f);
            if (Theme.Logo != null) Theme.Image(logo, Theme.Logo);
            GUI.Label(new Rect(logo.xMax + 18f, hero.y + 20f, hero.width - 120f, 28f),
                G.InGame ? "En pleine ascension" : "Prêt pour l'ascension", Theme.H1);
            GUI.Label(new Rect(logo.xMax + 18f, hero.y + 52f, hero.width - 120f, 36f),
                G.InGame ? Hud.Summary() : "Lance une partie : toutes les options deviennent disponibles.", Theme.Desc);

            W.SectionTitle("Raccourcis", Theme.IBolt);
            var tiles = new (string icon, string label, ConfigEntry<string> key, Func<bool> on, Action run, bool action)[]
            {
                (Theme.IBolt, "Endurance ∞", null, () => Cfg.InfiniteStamina.Value, () => Cfg.InfiniteStamina.Value = !Cfg.InfiniteStamina.Value, false),
                (Theme.IShield, "Invincible", Cfg.GodKey, () => Cfg.GodMode.Value, Features.ToggleGod, false),
                (Theme.IPlane, "Vol", Cfg.FlyKey, () => State.Fly, Features.ToggleFly, false),
                (Theme.IGrid, "Noclip", Cfg.NoclipKey, () => State.Noclip, Features.ToggleNoclip, false),
                (Theme.IUp, "Super saut", Cfg.SuperJumpKey, () => false, Features.SuperJump, true),
                (Theme.ITarget, "TP au viseur", Cfg.TeleportKey, () => false, G.TeleportToAim, true),
                (Theme.IHeart, "Soigner", Cfg.HealKey, () => false, () => G.HealSelf(), true),
                (Theme.ICamera, "3e personne", Cfg.ThirdPersonKey, () => State.ThirdPerson, Features.ToggleThirdPerson, false),
            };
            const int cols = 4;
            float gap = 12f;
            float tw = (_contentW - gap * (cols - 1)) / cols;
            for (int i = 0; i < tiles.Length; i += cols)
            {
                var row = GUILayoutUtility.GetRect(10f, 108f, GUILayout.ExpandWidth(true));
                for (int j = 0; j < cols && i + j < tiles.Length; j++)
                {
                    var t = tiles[i + j];
                    var tr = new Rect(row.x + j * (tw + gap), row.y, tw, 104f);
                    string sub = KeyHint(t.key) != null ? "Touche " + t.key.Value : t.action ? "Action" : "Interrupteur";
                    if (W.Tile(tr, t.icon, t.label, sub, t.on(), t.action)) G.Try(t.run);
                }
                GUILayout.Space(gap);
            }

            W.SectionTitle("Préréglages en un clic", Theme.IStar);
            var presets = new (string id, string icon, string title, string desc)[]
            {
                ("balade", Theme.ISun, "Balade tranquille", "Endurance infinie, pas de chute, ni faim ni froid."),
                ("heros", Theme.IShield, "Super-héros", "Invincible, sauts infinis, course et saut boostés."),
                ("chaos", Theme.ISpark, "Chaos total", "Gravité lunaire, turbo, jetpack et pluie d'objets."),
                ("reset", Theme.IPower, "Jeu normal", "Désactive tout et revient au jeu d'origine."),
            };
            float pw = (_contentW - gap) / 2f;
            for (int i = 0; i < presets.Length; i += 2)
            {
                var row = GUILayoutUtility.GetRect(10f, 74f, GUILayout.ExpandWidth(true));
                for (int j = 0; j < 2 && i + j < presets.Length; j++)
                {
                    var p = presets[i + j];
                    var pr = new Rect(row.x + j * (pw + gap), row.y, pw, 70f);
                    bool hover = W.Hover(pr);
                    Theme.Fill(pr, hover ? Theme.Surface2 : Theme.Surface, 14f);
                    var ic = new Rect(pr.x + 14f, pr.y + 15f, 40f, 40f);
                    if (p.id == "reset") Theme.Fill(ic, Theme.A(Theme.Danger, 0.18f), 12f);
                    else Theme.FillGradient(ic, 12f, 0.9f);
                    if (Theme.HasIcons) Theme.Glyph(ic, p.icon, p.id == "reset" ? Theme.Danger : Color.white, 17);
                    GUI.Label(new Rect(ic.xMax + 14f, pr.y + 14f, pr.width - 80f, 20f), p.title, Theme.LabelBold);
                    GUI.Label(new Rect(ic.xMax + 14f, pr.y + 35f, pr.width - 80f, 30f), p.desc, Theme.Desc);
                    if (W.Click(pr)) Features.ApplyPreset(p.id);
                }
                GUILayout.Space(gap);
            }
        }

        private static void PageSurvival()
        {
            if (!G.InGame) Hint("Lance une partie pour utiliser ces options.");
            RenderSection("survie", "Protection", Theme.IShield);
            RenderSection("survie", "Soins", Theme.IHeart);
            RenderSection("survie", "Statuts bloqués", Theme.IDrop);
        }

        private static void PageMove()
        {
            RenderSection("move", "Vol", Theme.IPlane);
            RenderSection("move", "Physique", Theme.ISpeed);
            RenderSection("move", "Propulsion", Theme.IUp);
            RenderSection("move", "Téléportation", Theme.ITarget);

            W.SectionTitle("Points de passage", Theme.IFlag);
            W.BeginCard("waypoints");
            for (int i = 0; i < Waypoints.Length; i++)
            {
                var r = W.Row(48f);
                var wp = Waypoints[i];
                GUI.Label(new Rect(r.x + 16f, r.y + 14f, 120f, 20f), $"Point {i + 1}", Theme.LabelBold);
                GUI.Label(new Rect(r.x + 100f, r.y + 15f, 260f, 20f),
                    wp.HasValue ? $"{wp.Value.x:0} / {wp.Value.y:0} / {wp.Value.z:0}" : "vide", Theme.Mono);
                var go = new Rect(r.xMax - 16f - 80f, r.y + 8f, 80f, 32f);
                var save = new Rect(go.x - 8f - 90f, r.y + 8f, 90f, 32f);
                if (W.Button(save, "Sauver", Btn.Ghost) && G.InGame)
                {
                    Waypoints[i] = G.Me.Center;
                    Toast.Show($"Point {i + 1} sauvegardé");
                }
                if (W.Button(go, "Aller", wp.HasValue ? Btn.Secondary : Btn.Ghost) && wp.HasValue) G.WarpMe(wp.Value + Vector3.up);
            }
            W.EndCard();
        }

        private static void PageItems()
        {
            RenderSection("items", "Options", Theme.IRefresh);
            RenderSection("items", "Actions", Theme.IPackage);
            RenderSection("items", "Pluies", Theme.IDrop);

            var items = G.Items;
            W.SectionTitle($"Catalogue · {items.Count} objets", Theme.IBag);
            W.BeginCard("catalog");
            GUILayout.Space(12f);

            // Destinataire
            var players = G.InGame ? G.Players().ToList() : new List<Character>();
            if (_itemTarget != null && !players.Contains(_itemTarget)) _itemTarget = null;
            var targetsRow = GUILayoutUtility.GetRect(10f, 34f, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(targetsRow.x + 16f, targetsRow.y + 8f, 60f, 20f), "Pour :", Theme.Label);
            float x = targetsRow.x + 70f;
            if (W.Pill(new Rect(x, targetsRow.y, 80f, 32f), "Moi", _itemTarget == null)) _itemTarget = null;
            x += 88f;
            foreach (var c in players)
            {
                if (G.IsMe(c)) continue;
                float pw = Mathf.Min(150f, Theme.Center.CalcSize(new GUIContent(c.characterName)).x + 30f);
                if (x + pw > targetsRow.xMax - 12f) break;
                if (W.Pill(new Rect(x, targetsRow.y, pw, 32f), c.characterName, _itemTarget == c)) _itemTarget = c;
                x += pw + 8f;
            }
            GUILayout.Space(8f);

            var sr = GUILayoutUtility.GetRect(10f, 38f, GUILayout.ExpandWidth(true));
            sr = new Rect(sr.x + 12f, sr.y, sr.width - 24f, sr.height);
            _itemSearch = W.Search(sr, _itemSearch, "pt_items", "Chercher un objet : corde, banane, antidote…");
            GUILayout.Space(8f);

            string q = Options.Norm(_itemSearch);
            int shown = 0;
            foreach (var it in items)
            {
                if (it == null) continue;
                string name = G.ItemName(it);
                if (q.Length > 0 && !Options.Norm(name).Contains(q) && !Options.Norm(it.name).Contains(q)) continue;
                if (++shown > 150) { Hint("   … affine la recherche pour voir la suite."); break; }

                var r = W.Row(44f);
                GUI.Label(new Rect(r.x + 16f, r.y + 12f, r.width - 300f, 20f),
                    $"{name}   <color=#{ColorUtility.ToHtmlStringRGB(Theme.TextFaint)}><size=11>{it.name}</size></color>", Theme.Label);
                float bx = r.xMax - 16f;
                var b5 = new Rect(bx - 48f, r.y + 7f, 48f, 30f);
                var bGround = new Rect(b5.x - 8f - 74f, r.y + 7f, 74f, 30f);
                if (W.Button(b5, "×5", Btn.Ghost)) SpawnSafe(() => G.SpawnFor(_itemTarget, it, 5));
                if (W.Button(bGround, "Au sol", Btn.Ghost)) SpawnSafe(() => G.SpawnFor(_itemTarget, it, 1));
                if (_itemTarget == null)
                {
                    var bHand = new Rect(bGround.x - 8f - 74f, r.y + 7f, 74f, 30f);
                    if (W.Button(bHand, "En main", Btn.Secondary)) SpawnSafe(() => G.SpawnInHand(it));
                }
            }
            GUILayout.Space(6f);
            W.EndCard();
        }

        private static void SpawnSafe(Action a)
        {
            if (!G.InGame) { Toast.Show("Lance une partie d'abord"); return; }
            G.Try(a);
        }

        private static void PageWorld()
        {
            if (!G.IsHost) Hint("Tu n'es pas l'hôte : les options marquées « Hôte » n'agiront que si l'hôte les active.");
            RenderSection("world", "Dangers", Theme.IWarn);

            W.SectionTitle("Heure", Theme.IClock);
            W.BeginCard("time");
            var dn = DayNightManager.instance;
            if (dn == null)
            {
                var r0 = W.Row(46f);
                GUI.Label(new Rect(r0.x + 16f, r0.y + 14f, r0.width - 32f, 20f), "Disponible pendant une partie.", Theme.Desc);
            }
            else
            {
                var r = W.Row(64f);
                GUI.Label(new Rect(r.x + 16f, r.y + 10f, 140f, 34f), FormatTime(dn.timeOfDay), Theme.H1);
                GUI.Label(new Rect(r.x + 16f, r.y + 40f, 140f, 18f), "Jour " + dn.dayCount, Theme.Small);
                var track = new Rect(r.x + 130f, r.y + 30f, r.width - 150f, 4f);
                float t = dn.timeOfDay;
                float nt = W.Slider("timeofday", track, t, 0f, 24f);
                if (Mathf.Abs(nt - t) > 0.01f) SetTime(dn, nt);

                bool fz = W.ToggleRow("freezeTime", "Figer l'heure", "Le soleil (ou la nuit) reste en place.", State.FreezeTime);
                if (fz != State.FreezeTime)
                {
                    State.FreezeTime = fz;
                    State.FrozenTime = dn.timeOfDay;
                }
                var br = W.Row(52f);
                var presets = new (string label, float hour)[] { ("Aube", 6f), ("Midi", 12f), ("Soir", 19f), ("Nuit", 0f) };
                float bw = (br.width - 32f - 8f * 3f) / 4f;
                for (int i = 0; i < presets.Length; i++)
                    if (W.Button(new Rect(br.x + 16f + i * (bw + 8f), br.y + 10f, bw, 32f), presets[i].label, Btn.Ghost))
                        SetTime(dn, presets[i].hour);
            }
            W.EndCard();

            W.SectionTitle("Voyage", Theme.IPin);
            W.BeginCard("travel");
            GUILayout.Space(12f);
            var segs = new[] { Segment.Beach, Segment.Tropics, Segment.Alpine, Segment.Caldera, Segment.TheKiln, Segment.Peak };
            float gap = 8f, pad = 12f;
            float cw = (_contentW - pad * 2f - gap * 2f) / 3f;
            for (int i = 0; i < segs.Length; i += 3)
            {
                var row = GUILayoutUtility.GetRect(10f, 36f, GUILayout.ExpandWidth(true));
                for (int j = 0; j < 3 && i + j < segs.Length; j++)
                {
                    var seg = segs[i + j];
                    if (W.Pill(new Rect(row.x + pad + j * (cw + gap), row.y, cw, 34f), G.SegmentName(seg), false)) G.GoToSegment(seg);
                }
                GUILayout.Space(6f);
            }
            GUILayout.Label(G.IsHost ? "   En tant qu'hôte, tout le groupe est envoyé dans le biome choisi."
                : "   Invité : seulement les zones déjà chargées.", Theme.Small);
            GUILayout.Space(6f);
            W.EndCard();
            GUILayout.Space(10f);

            W.BeginCard("travel2");
            if (W.ActionRow("Aller au feu de camp actuel", "Revenir au dernier campement.", "Y aller"))
            {
                Campfire cf = null;
                G.Try(() => cf = MapHandler.CurrentCampfire);
                if (cf != null) G.WarpMe(cf.transform.position + Vector3.up * 2f);
                else Toast.Show("Aucun feu de camp trouvé");
            }
            var kiosk = Kiosk();
            if (kiosk != null && G.InGame && W.ActionRow("Embarquer maintenant", "Ouvre la carte d'embarquement sans marcher jusqu'au comptoir.", "Embarquer", Btn.Primary, null, false, Theme.IPlane))
            {
                G.Try(() => kiosk.Interact_CastFinished(G.Me));
                Toggle();
            }
            W.EndCard();

            RenderSection("world", "Vitesse du jeu", Theme.IStopwatch);
        }

        private static void PageGroup()
        {
            if (!G.InGame) { Hint("Disponible pendant une partie."); return; }
            RenderSection("group", "Tout le monde", Theme.IPeople);
            W.SectionTitle("Joueurs", Theme.IContact);
            foreach (var c in G.Players())
            {
                bool me = G.IsMe(c);
                W.BeginCard("player/" + c.GetInstanceID());
                var r = W.Row(58f);
                var av = new Rect(r.x + 16f, r.y + 12f, 34f, 34f);
                Theme.FillGradient(av, 17f, me ? 1f : 0.6f);
                string initial = string.IsNullOrEmpty(c.characterName) ? "?" : c.characterName.Substring(0, 1).ToUpperInvariant();
                Theme.DrawText(av, initial, Theme.CenterBold, Color.white);
                GUI.Label(new Rect(av.xMax + 12f, r.y + 11f, 260f, 20f), c.characterName + (me ? "  (toi)" : ""), Theme.LabelBold);
                float dist = Vector3.Distance(G.Me.Center, c.Center);
                GUI.Label(new Rect(av.xMax + 12f, r.y + 31f, 300f, 18f),
                    $"{dist:0} m  ·  statuts {c.refs.afflictions.statusSum * 100f:0} %", Theme.Desc);
                string state = c.data.dead ? "Mort" : c.data.fullyPassedOut || c.data.passedOut ? "KO" : "En forme";
                Color sc = c.data.dead ? Theme.Danger : state == "KO" ? Theme.Warn : Theme.Ok;
                W.Chip(state, r.xMax - 16f, r.center.y, sc);

                GUILayout.BeginHorizontal();
                GUILayout.Space(12f);
                if (!me && W.ButtonL("Aller", Btn.Ghost, null, 0f, 32f)) G.WarpMe(c.Center + Vector3.up);
                if (!me && W.ButtonL("Ramener", Btn.Ghost, null, 0f, 32f)) G.Bring(c, G.InFrontOfMe());
                if (W.ButtonL("Réanimer", Btn.Ghost, null, 0f, 32f))
                {
                    if (!G.NeedsRevive(c)) Toast.Show(c.characterName + " est en vie");
                    else G.Revive(c, c.data.dead ? G.InFrontOfMe() : c.Center + Vector3.up);
                }
                if (W.ButtonL("Soigner", Btn.Ghost, null, 0f, 32f)) G.HealOther(c);
                if (W.ButtonL("Endurance+", Btn.Ghost, null, 0f, 32f)) G.GiveStamina(c);
                if (!me && W.ButtonL("Trébucher", Btn.Ghost, null, 0f, 32f)) G.Trip(c);
                if (W.ButtonL("Objet…", Btn.Secondary, null, 0f, 32f))
                {
                    _itemTarget = me ? null : c;
                    OpenPage("items");
                }
                GUILayout.Space(12f);
                GUILayout.EndHorizontal();
                GUILayout.Space(10f);
                W.EndCard();
                GUILayout.Space(8f);
            }
            Hint("« Ramener » et « Soigner » un autre joueur sont réservés à l'hôte : le jeu refuse sinon.");
        }

        private static void PageFun()
        {
            RenderSection("fun", "Effets", Theme.ISpark);
            RenderSection("fun", "Modes", Theme.IGame);

            W.SectionTitle("Émotes", Theme.IEmoji);
            W.BeginCard("emotes");
            GUILayout.Space(12f);
            var emotes = Features.Emotes();
            if (emotes.Length == 0) GUILayout.Label("   Lance une partie pour voir les émotes.", Theme.Desc);
            float gap = 8f, pad = 12f;
            float cw = (_contentW - pad * 2f - gap * 2f) / 3f;
            for (int i = 0; i < emotes.Length; i += 3)
            {
                var row = GUILayoutUtility.GetRect(10f, 36f, GUILayout.ExpandWidth(true));
                for (int j = 0; j < 3 && i + j < emotes.Length; j++)
                {
                    var e = emotes[i + j];
                    if (W.Pill(new Rect(row.x + pad + j * (cw + gap), row.y, cw, 34f), Features.EmoteName(e), false)) Features.PlayEmote(e);
                }
                GUILayout.Space(6f);
            }
            GUILayout.Space(6f);
            W.EndCard();

            RenderSection("fun", "Mauvaises idées", Theme.IWarn);
        }

        private static void PageView()
        {
            RenderSection("view", "Caméra", Theme.ICamera);
            RenderSection("view", "Infos à l'écran", Theme.IActivity);
            RenderSection("view", "ESP (à travers les murs)", Theme.IEye);
        }

        private static void PageSettings()
        {
            W.SectionTitle("Touches", Theme.IKeyboard);
            W.BeginCard("keys");
            KeyRow("Ouvrir le menu", Cfg.MenuKey);
            KeyRow("Ouvrir le menu (2e touche)", Cfg.MenuKeyAlt);
            KeyRow("Vol", Cfg.FlyKey);
            KeyRow("Noclip", Cfg.NoclipKey);
            KeyRow("Invincible", Cfg.GodKey);
            KeyRow("Téléporter au viseur", Cfg.TeleportKey);
            KeyRow("Soigner", Cfg.HealKey);
            KeyRow("Super saut", Cfg.SuperJumpKey);
            KeyRow("Caméra libre", Cfg.FreecamKey);
            KeyRow("Se réanimer", Cfg.ReviveKey);
            KeyRow("Caméra 3e personne", Cfg.ThirdPersonKey);
            KeyRow("Capture d'écran", Cfg.ScreenshotKey);
            W.EndCard();
            Hint("Clique sur une touche puis appuie sur la nouvelle (Échap = aucune).");

            RenderSection("settings", "Interface", Theme.IPalette);
            RenderSection("settings", "Déblocages", Theme.IUnlock);
            RenderSection("settings", "Divers", Theme.IInfo);

            W.SectionTitle("À propos", Theme.IInfo);
            W.BeginCard("about");
            var r = W.Row(78f);
            if (Theme.Logo != null) Theme.Image(new Rect(r.x + 16f, r.y + 14f, 50f, 50f), Theme.Logo);
            GUI.Label(new Rect(r.x + 80f, r.y + 14f, r.width - 100f, 20f), $"PEAK Trainer {Plugin.Version}", Theme.LabelBold);
            GUI.Label(new Rect(r.x + 80f, r.y + 36f, r.width - 100f, 36f),
                $"Patches : {Patches.Ok} OK{(Patches.Failed > 0 ? $", {Patches.Failed} désactivé(s) (voir LogOutput.log)" : "")}  ·  " +
                $"config : BepInEx/config/{Plugin.Guid}.cfg", Theme.Desc);
            W.EndCard();
        }

        private static void KeyRow(string label, ConfigEntry<string> key)
        {
            var r = W.Row(46f);
            GUI.Label(new Rect(r.x + 16f, r.y + 13f, r.width - 200f, 20f), label, Theme.Label);
            var b = new Rect(r.xMax - 16f - 150f, r.y + 7f, 150f, 32f);
            bool waiting = Hotkeys.Rebinding == key;
            if (W.Button(b, waiting ? "Appuie sur une touche…" : key.Value, waiting ? Btn.Primary : Btn.Secondary)) Hotkeys.Rebinding = key;
        }

        // ================================================================== Divers

        private static AirportCheckInKiosk _kiosk;
        private static float _nextKioskSearch;

        private static AirportCheckInKiosk Kiosk()
        {
            if (_kiosk == null && Time.unscaledTime > _nextKioskSearch)
            {
                _nextKioskSearch = Time.unscaledTime + 2f;
                _kiosk = UnityEngine.Object.FindFirstObjectByType<AirportCheckInKiosk>();
            }
            return _kiosk;
        }

        private static void SetTime(DayNightManager dn, float t)
        {
            dn.setTimeOfDay(t);
            State.FrozenTime = t;
        }

        internal static string FormatTime(float t)
        {
            t = Mathf.Repeat(t, 24f);
            int h = Mathf.FloorToInt(t);
            int m = Mathf.FloorToInt((t - h) * 60f);
            return $"{h:00}:{m:00}";
        }

        internal static string SafeSegmentName()
        {
            try { return MapHandler.Exists ? G.SegmentName(MapHandler.CurrentSegmentNumber) : "Aéroport"; }
            catch { return "?"; }
        }
    }
}
