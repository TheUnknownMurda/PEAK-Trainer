using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using ST = CharacterAfflictions.STATUSTYPE;

namespace PeakTrainer
{
    internal sealed class Page
    {
        public string Id, Title, Icon, Desc;
    }

    internal enum OptKind { Toggle, Slider, Action }

    /// <summary>Une option du menu. Le registre sert à dessiner les pages ET à la recherche.</summary>
    internal sealed class Opt
    {
        public string Id, Page, Section, Label, Desc;
        public OptKind Kind;
        public Func<bool> Get;
        public Action<bool> Set;
        public Func<float> GetF;
        public Action<float> SetF;
        public float Min, Max;
        public string Fmt = "0.0";
        public Action Run;
        public string Button = "Lancer";
        public Btn Style = Btn.Secondary;
        public string Icon;
        public ConfigEntry<string> Key;
        public bool Host;
        public bool Compact;           // affiché en pastille (grille des statuts)
        public Func<string> Extra;     // valeur en direct (ex. 23 %)
        public Opt Child;              // curseur montré sous l'interrupteur quand il est actif
    }

    internal static class Options
    {
        internal static readonly Page[] Pages =
        {
            new Page { Id = "home", Title = "Accueil", Icon = Theme.IHome, Desc = "Raccourcis, préréglages et infos de la partie." },
            new Page { Id = "survie", Title = "Survie", Icon = Theme.IHeart, Desc = "Endurance, invincibilité, soins et statuts." },
            new Page { Id = "move", Title = "Déplacement", Icon = Theme.IWalk, Desc = "Vol, vitesse, sauts, escalade et téléportation." },
            new Page { Id = "items", Title = "Objets", Icon = Theme.IBag, Desc = "Faire apparaître, dupliquer, valises et pluies d'objets." },
            new Page { Id = "world", Title = "Monde", Icon = Theme.IWorld, Desc = "Brume, lave, créatures, heure et biomes." },
            new Page { Id = "group", Title = "Groupe", Icon = Theme.IPeople, Desc = "Aider (ou embêter) les autres grimpeurs." },
            new Page { Id = "fun", Title = "Fun", Icon = Theme.IFun, Desc = "Ballons, émotes, tenues et modes délirants." },
            new Page { Id = "view", Title = "Affichage", Icon = Theme.IEye, Desc = "Caméra, infos à l'écran et ESP." },
            new Page { Id = "settings", Title = "Réglages", Icon = Theme.IGear, Desc = "Touches, interface et déblocages." },
        };

        internal static readonly List<Opt> All = new List<Opt>();

        internal static Page PageById(string id) => Pages.FirstOrDefault(p => p.Id == id) ?? Pages[0];

        internal static IEnumerable<Opt> In(string page, string section) =>
            All.Where(o => o.Page == page && o.Section == section);

        // ------------------------------------------------------------------ Construction

        internal static void Build()
        {
            All.Clear();

            // ---------------- Survie
            const string sv = "survie";
            Tog(sv, "Protection", "Endurance infinie", "La barre d'endurance ne descend plus.", Cfg.InfiniteStamina);
            Tog(sv, "Protection", "Invincible", "Aucun dégât, ne meurt pas, sauvé s'il tombe dans le vide.", Cfg.GodMode, Cfg.GodKey);
            Tog(sv, "Protection", "Pas de dégâts de chute", "Tomber de haut ne blesse plus.", Cfg.NoFallDamage);
            Tog(sv, "Protection", "Ne trébuche plus", "Plus de chute au sol (ragdoll).", Cfg.NoRagdoll);
            Tog(sv, "Protection", "Réanimation automatique", "Revient à la vie tout seul s'il tombe KO.", Cfg.AutoRevive);
            Act(sv, "Soins", "Soigner tout", "Retire faim, froid, poison, blessures, épines…", "Soigner", () => G.HealSelf(), Cfg.HealKey, Btn.Primary, Theme.IHeart);
            Act(sv, "Soins", "Se réanimer", "Utile quand on est KO ou mort.", "Réanimer", G.ReviveSelf, Cfg.ReviveKey);
            Act(sv, "Soins", "Endurance bonus", "Ajoute une barre jaune de +50 %.", "+50 %", () => G.GiveStamina(G.Me));
            Act(sv, "Soins", "Retirer tous les effets", "Annule les effets d'objets et de champignons.", "Retirer", G.ClearEffects);
            for (int i = 0; i < Cfg.StatusNames.Length; i++)
            {
                int idx = i;
                var o = Tog(sv, "Statuts bloqués", Cfg.StatusNames[i], "Ce statut ne peut plus augmenter.", Cfg.BlockStatus[i]);
                o.Compact = true;
                o.Extra = () => StatusValue(idx);
            }

            // ---------------- Déplacement
            const string mv = "move";
            TogS(mv, "Vol", "Vol", "Saut = monter · Accroupi = descendre · Sprint = turbo.", () => State.Fly, _ => Features.ToggleFly(), Cfg.FlyKey)
                .Child = Sl("Vitesse de vol", Cfg.FlySpeed, 3f, 80f, "0");
            TogS(mv, "Vol", "Noclip", "Vol en traversant les murs et le sol.", () => State.Noclip, _ => Features.ToggleNoclip(), Cfg.NoclipKey);
            Tog(mv, "Physique", "Vitesse de déplacement", "Courir plus vite.", Cfg.SpeedOn).Child = Sl("Multiplicateur", Cfg.SpeedMult, 0.3f, 6f, "0.0x");
            Tog(mv, "Physique", "Hauteur de saut", "Sauter plus haut.", Cfg.JumpOn).Child = Sl("Multiplicateur", Cfg.JumpMult, 0.3f, 6f, "0.0x");
            Tog(mv, "Physique", "Gravité modifiée", "0,16 = gravité lunaire, 1 = normale.", Cfg.GravityOn).Child = Sl("Gravité", Cfg.GravityMult, 0f, 2f, "0.00");
            Tog(mv, "Physique", "Escalade rapide", "Grimper plus vite.", Cfg.ClimbOn).Child = Sl("Multiplicateur", Cfg.ClimbSpeedMult, 1f, 8f, "0.0x");
            Tog(mv, "Physique", "Mode araignée", "Toutes les surfaces s'escaladent, même les plafonds.", Cfg.SpiderClimb);
            Tog(mv, "Physique", "Sauts infinis", "Sauter à nouveau en plein air.", Cfg.InfiniteJumps);
            Tog(mv, "Physique", "Jetpack", "Maintenir Saut en l'air pour s'envoler.", Cfg.Jetpack).Child = Sl("Vitesse de montée", Cfg.JetpackSpeed, 4f, 40f, "0 m/s");
            Act(mv, "Propulsion", "Super saut", "Propulse vers le haut, sans dégâts à l'atterrissage.", "Sauter", Features.SuperJump, Cfg.SuperJumpKey, Btn.Secondary, Theme.IUp);
            AddSlider(mv, "Propulsion", "Puissance du super saut", Cfg.SuperJumpPower, 10f, 80f, "0");
            Act(mv, "Propulsion", "Fusée", "Lance le personnage là où il regarde.", "Décoller", Features.Rocket);
            Act(mv, "Téléportation", "Téléporter au viseur", "Va instantanément là où tu regardes.", "Téléporter", G.TeleportToAim, Cfg.TeleportKey, Btn.Secondary, Theme.ITarget);
            Act(mv, "Téléportation", "Annuler la dernière téléportation", "Revient à la position précédente.", "Annuler", G.UndoWarp);

            // ---------------- Objets
            const string it = "items";
            Tog(it, "Options", "Utilisations infinies", "Cordes, fusées, lanternes… ne s'usent plus.", Cfg.InfiniteUses);
            Tog(it, "Options", "Nourriture jamais consommée", "Manger ou boire sans faire disparaître l'objet.", Cfg.NoConsume);
            Tog(it, "Options", "Sac sans poids", "Le poids du sac ne fatigue plus.", Cfg.NoWeight);
            Act(it, "Actions", "Dupliquer l'objet en main", "Fait apparaître une copie devant toi.", "Dupliquer", G.DuplicateHeld);
            Act(it, "Actions", "Cuire l'objet en main", "Un cran de cuisson à chaque clic (attention aux explosions).", "Cuire", Features.CookHeld, null, Btn.Secondary, Theme.IFire);
            Act(it, "Actions", "Ouvrir les valises proches", "Dans le rayon choisi ci-dessous.", "Ouvrir",
                () => Toast.Show($"{G.OpenLuggage(Cfg.LuggageRadius.Value)} valise(s) ouverte(s)"));
            AddSlider(it, "Actions", "Rayon des valises", Cfg.LuggageRadius, 10f, 300f, "0 m");
            Act(it, "Actions", "Ouvrir toutes les valises", "Partout sur la carte chargée.", "Tout ouvrir",
                () => Toast.Show($"{G.OpenLuggage(0f)} valise(s) ouverte(s)"));
            AddSliderI(it, "Pluies", "Quantité", Cfg.RainCount, 1, 50);
            Act(it, "Pluies", "Pluie d'objets sur moi", "Des objets au hasard tombent du ciel.", "Pleuvoir", () => Features.RandomRain(false));
            Act(it, "Pluies", "Pluie d'objets sur tout le monde", "Au-dessus de chaque joueur.", "Pleuvoir", () => Features.RandomRain(true));
            Act(it, "Pluies", "Pluie de bananes", "Des peaux de banane glissantes partout.", "Glisser !", Features.BananaRain);

            // ---------------- Monde
            const string wd = "world";
            Tog(wd, "Dangers", "Geler la brume", "La brume mortelle ne monte plus (hôte : pour tout le groupe).", Cfg.FreezeFog);
            Tog(wd, "Dangers", "Geler la lave", "La lave du Fourneau reste en place.", Cfg.FreezeLava, null, true);
            Tog(wd, "Dangers", "Créatures figées", "Abeilles, araignées, fourmilions, mandragores, zombies…", Cfg.FreezeCreatures, null, true);
            Tog(wd, "Dangers", "Pas de Scoutmaster", "Le Scoutmaster ne poursuit plus personne.", Cfg.NoScoutmaster, null, true);
            TogS(wd, "Vitesse du jeu", "Modifier la vitesse du temps", "Ralenti ou accéléré. À garder pour le solo.", () => State.TimeScaleOn, v => State.TimeScaleOn = v)
                .Child = new Opt { Kind = OptKind.Slider, Id = "timescale", Label = "Vitesse", GetF = () => State.TimeScale, SetF = v => State.TimeScale = v, Min = 0.1f, Max = 3f, Fmt = "0.00x" };

            // ---------------- Groupe
            const string gp = "group";
            Act(gp, "Tout le monde", "Réanimer tout le monde", "Les joueurs morts reviennent près de toi.", "Réanimer", Features.ReviveAll, null, Btn.Primary, Theme.IHeart);
            Act(gp, "Tout le monde", "Ramener tout le monde", "Téléporte le groupe devant toi.", "Ramener", Features.BringAll, null, Btn.Secondary, null, true);
            Act(gp, "Tout le monde", "Soigner tout le monde", "Retire les statuts de chaque joueur.", "Soigner", Features.HealAll, null, Btn.Secondary, null, true);

            // ---------------- Fun
            const string fn = "fun";
            Act(fn, "Effets", "Attacher un ballon", "Chaque ballon fait un peu plus flotter.", "Ballon", Features.AddBalloon);
            Act(fn, "Effets", "Retirer les ballons", "Éclate tous tes ballons.", "Retirer", Features.PopBalloons);
            Act(fn, "Effets", "Squelette", "Transforme en squelette (et retour).", "Basculer", Features.ToggleSkeleton);
            Act(fn, "Effets", "Tornade", "Une tornade t'emporte.", "Tornade", () => Features.Whirlwind(true));
            Act(fn, "Effets", "Arrêter la tornade", null, "Stop", () => Features.Whirlwind(false));
            Act(fn, "Effets", "Tenue aléatoire", "Remplace ta tenue par une tenue au hasard.", "Changer", Features.RandomOutfit, null, Btn.Secondary, Theme.IPalette);
            TogS(fn, "Modes", "Mode Lune", "Gravité très faible : bonds de géant.", Features.MoonOn, Features.SetMoon);
            TogS(fn, "Modes", "Mode Turbo", "Vitesse x3.", Features.TurboOn, Features.SetTurbo);
            Act(fn, "Mauvaises idées", "Faire le mort", "Tombe au sol quelques secondes.", "Tomber", Features.Ragdoll);
            Act(fn, "Mauvaises idées", "S'évanouir", "KO jusqu'à réanimation.", "S'évanouir", Features.PassOut, null, Btn.Danger);
            Act(fn, "Mauvaises idées", "Mourir", "Désactive d'abord Invincible.", "Mourir", Features.Die, null, Btn.Danger);

            // ---------------- Affichage
            const string vw = "view";
            TogS(vw, "Caméra", "Caméra à la 3e personne", "Voir son personnage de dos.", () => State.ThirdPerson, _ => Features.ToggleThirdPerson(), Cfg.ThirdPersonKey)
                .Child = Sl("Distance", Cfg.ThirdPersonDistance, 1.5f, 8f, "0.0 m");
            Tog(vw, "Caméra", "Champ de vision personnalisé", "Élargir ou resserrer la vue.", Cfg.FovOn).Child = Sl("FOV", Cfg.Fov, 40f, 130f, "0");
            TogS(vw, "Caméra", "Caméra libre", "Survoler la carte (le personnage reste sur place).", () => State.FreeCam, _ => Features.ToggleFreeCam(), Cfg.FreecamKey);
            Tog(vw, "Caméra", "Masquer l'interface du jeu", "Mode cinéma pour les captures.", Cfg.HideHud);
            Tog(vw, "Caméra", "Lampe torche", "Y voir clair la nuit.", Cfg.Torch);
            Tog(vw, "Infos à l'écran", "Panneau d'infos", "Altitude, biome, brume, vitesse et FPS en haut à droite.", Cfg.InfoPanel);
            Tog(vw, "Infos à l'écran", "Rappel de la touche du menu", "Petit texte en haut à gauche.", Cfg.Watermark);
            Act(vw, "Infos à l'écran", "Capture d'écran", "Faite par le jeu, couleurs fidèles même en HDR. Dans Images › PEAK Trainer.",
                "Capturer", Features.TakeScreenshot, Cfg.ScreenshotKey, Btn.Secondary, Theme.ICamera);
            Tog(vw, "ESP (à travers les murs)", "Joueurs", "Nom, état et distance.", Cfg.EspPlayers);
            Tog(vw, "ESP (à travers les murs)", "Objets au sol", null, Cfg.EspItems);
            Tog(vw, "ESP (à travers les murs)", "Valises fermées", null, Cfg.EspLuggage);
            AddSlider(vw, "ESP (à travers les murs)", "Portée", Cfg.EspRange, 10f, 400f, "0 m");

            // ---------------- Réglages
            const string st = "settings";
            AddSlider(st, "Interface", "Taille du menu", Cfg.UiScale, 0f, 2.5f, "0.00", "0 = automatique selon la résolution.");
            Act(st, "Interface", "Couleurs du menu", "Si le menu paraît trop clair ou trop sombre, essaie le mode suivant.", "Mode suivant",
                () => Cfg.ColorMode.Value = (Cfg.ColorMode.Value + 1) % 4, null, Btn.Secondary, Theme.IPalette).Extra = () => "mode " + Cfg.ColorMode.Value;
            Tog(st, "Déblocages", "Tous les cosmétiques", "Local uniquement : rien n'est envoyé à Steam.", Cfg.UnlockCosmetics);
            Tog(st, "Déblocages", "Toutes les ascensions", "Local uniquement : rien n'est envoyé à Steam.", Cfg.UnlockAscents);
            Act(st, "Divers", "Tout désactiver", "Remet toutes les options à zéro.", "Réinitialiser", Features.ResetAll, null, Btn.Danger, Theme.IPower);
        }

        private static string StatusValue(int i)
        {
            if (!G.InGame) return null;
            float v = G.Me.refs.afflictions.GetCurrentStatus((ST)i);
            return v > 0.001f ? $"{v * 100f:0} %" : null;
        }

        // ------------------------------------------------------------------ Fabriques

        private static Opt Add(Opt o)
        {
            o.Id = o.Page + "/" + o.Label;
            All.Add(o);
            return o;
        }

        private static Opt Tog(string page, string section, string label, string desc, ConfigEntry<bool> e,
            ConfigEntry<string> key = null, bool host = false) =>
            Add(new Opt { Page = page, Section = section, Label = label, Desc = desc, Kind = OptKind.Toggle,
                Get = () => e.Value, Set = v => e.Value = v, Key = key, Host = host });

        private static Opt TogS(string page, string section, string label, string desc, Func<bool> get, Action<bool> set,
            ConfigEntry<string> key = null, bool host = false) =>
            Add(new Opt { Page = page, Section = section, Label = label, Desc = desc, Kind = OptKind.Toggle,
                Get = get, Set = set, Key = key, Host = host });

        private static Opt Act(string page, string section, string label, string desc, string button, Action run,
            ConfigEntry<string> key = null, Btn style = Btn.Secondary, string icon = null, bool host = false) =>
            Add(new Opt { Page = page, Section = section, Label = label, Desc = desc, Kind = OptKind.Action,
                Button = button, Run = run, Key = key, Style = style, Icon = icon, Host = host });

        private static Opt Sl(string label, ConfigEntry<float> e, float min, float max, string fmt) =>
            new Opt { Kind = OptKind.Slider, Id = "sl/" + e.Definition.Key, Label = label, GetF = () => e.Value,
                SetF = v => e.Value = v, Min = min, Max = max, Fmt = fmt };

        private static Opt AddSlider(string page, string section, string label, ConfigEntry<float> e, float min, float max, string fmt, string desc = null)
        {
            var o = Sl(label, e, min, max, fmt);
            o.Page = page;
            o.Section = section;
            o.Desc = desc;
            All.Add(o);
            return o;
        }

        private static Opt AddSliderI(string page, string section, string label, ConfigEntry<int> e, int min, int max)
        {
            var o = new Opt { Kind = OptKind.Slider, Id = "sl/" + e.Definition.Key, Page = page, Section = section, Label = label,
                GetF = () => e.Value, SetF = v => e.Value = Mathf.RoundToInt(v), Min = min, Max = max, Fmt = "0" };
            All.Add(o);
            return o;
        }

        // ------------------------------------------------------------------ Recherche

        internal static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (var c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }

        internal static List<Opt> Search(string query)
        {
            var words = Norm(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return new List<Opt>();
            return All.Where(o =>
            {
                string hay = Norm(o.Label + " " + o.Desc + " " + o.Section + " " + PageById(o.Page).Title);
                return words.All(w => hay.Contains(w));
            }).ToList();
        }
    }
}
