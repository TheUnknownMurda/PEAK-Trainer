using System;
using BepInEx.Configuration;

namespace PeakTrainer
{
    /// <summary>Tous les réglages persistants (BepInEx/config/com.peaktrainer.mod.cfg).</summary>
    internal static class Cfg
    {
        internal static ConfigFile File;

        // --- Touches (noms de touches du Input System : Insert, F1..F12, Home, Delete, PageUp...) ---
        internal static ConfigEntry<string> MenuKey, MenuKeyAlt, FlyKey, NoclipKey, GodKey, TeleportKey,
            HealKey, SuperJumpKey, FreecamKey, ReviveKey, ThirdPersonKey, ScreenshotKey;

        // --- Joueur ---
        internal static ConfigEntry<bool> InfiniteStamina, GodMode, NoFallDamage, NoRagdoll, AutoRevive, InfiniteJumps;
        internal static ConfigEntry<bool>[] BlockStatus;

        // --- Mouvement ---
        internal static ConfigEntry<bool> SpeedOn, JumpOn, GravityOn, ClimbOn, SpiderClimb, Jetpack;
        internal static ConfigEntry<float> SpeedMult, JumpMult, GravityMult, ClimbSpeedMult, FlySpeed, JetpackSpeed, SuperJumpPower;

        // --- Objets ---
        internal static ConfigEntry<bool> InfiniteUses, NoConsume, NoWeight;
        internal static ConfigEntry<int> RainCount;
        internal static ConfigEntry<float> LuggageRadius;

        // --- Monde ---
        internal static ConfigEntry<bool> FreezeFog, NoScoutmaster, FreezeLava, FreezeCreatures;

        // --- Visuel ---
        internal static ConfigEntry<bool> EspPlayers, EspItems, EspLuggage, FovOn, HideHud, Torch, Watermark, InfoPanel;
        internal static ConfigEntry<float> Fov, EspRange, UiScale, ThirdPersonDistance;

        // --- Déblocages (locaux) ---
        internal static ConfigEntry<bool> UnlockCosmetics, UnlockAscents;

        // --- Rendu des couleurs du menu (dépend du pipeline graphique du jeu) ---
        internal static ConfigEntry<int> ColorMode;

        internal static readonly string[] StatusNames =
        {
            "Blessures", "Faim", "Froid", "Poison", "Crabe", "Malédiction", "Somnolence", "Poids",
            "Chaleur", "Épines", "Spores", "Toile", "Flèches", "Pétrification", "Plante carnivore",
        };

        private static bool _dirty;

        /// <summary>Les sliders changent la config à chaque frame : on sauvegarde au plus toutes les 3 s.</summary>
        internal static void SaveIfDirty()
        {
            if (!_dirty || File == null) return;
            _dirty = false;
            try { File.Save(); }
            catch (Exception e) { Plugin.Log.LogWarning("Sauvegarde de la config impossible : " + e.Message); }
        }

        internal static void Init(ConfigFile file)
        {
            File = file;
            file.SaveOnConfigSet = false;
            file.SettingChanged += (_, __) => _dirty = true;

            MenuKey = file.Bind("Touches", "Menu", "Insert", "Ouvre/ferme le menu.");
            MenuKeyAlt = file.Bind("Touches", "MenuAlternatif", "F1", "Deuxième touche pour le menu (claviers sans Inser).");
            FlyKey = file.Bind("Touches", "Vol", "F2", "Active/désactive le vol.");
            GodKey = file.Bind("Touches", "Invincible", "F3", "Active/désactive le mode invincible.");
            TeleportKey = file.Bind("Touches", "TeleportViseur", "F4", "Téléporte là où tu regardes.");
            HealKey = file.Bind("Touches", "Soigner", "F5", "Soigne tous les statuts.");
            SuperJumpKey = file.Bind("Touches", "SuperSaut", "F6", "Propulse vers le haut.");
            FreecamKey = file.Bind("Touches", "CameraLibre", "F7", "Caméra libre (GodCam du jeu).");
            ReviveKey = file.Bind("Touches", "SeReanimer", "F8", "Se réanimer.");
            NoclipKey = file.Bind("Touches", "Noclip", "F9", "Vol + traverser les murs.");
            ThirdPersonKey = file.Bind("Touches", "TroisiemePersonne", "F10", "Caméra à la 3e personne.");
            ScreenshotKey = file.Bind("Touches", "Capture", "F11", "Capture d'écran faite par le jeu (Images > PEAK Trainer).");

            InfiniteStamina = file.Bind("Joueur", "EnduranceInfinie", false, "");
            GodMode = file.Bind("Joueur", "Invincible", false, "");
            NoFallDamage = file.Bind("Joueur", "PasDeDegatsDeChute", false, "");
            NoRagdoll = file.Bind("Joueur", "PasDeChute", false, "Empêche de tomber / ragdoll.");
            AutoRevive = file.Bind("Joueur", "AutoReanimation", false, "");
            InfiniteJumps = file.Bind("Joueur", "SautsInfinis", false, "Sauter en l'air à l'infini.");

            int n = StatusNames.Length;
            BlockStatus = new ConfigEntry<bool>[n];
            for (int i = 0; i < n; i++)
            {
                var type = (CharacterAfflictions.STATUSTYPE)i;
                BlockStatus[i] = file.Bind("Statuts", "Bloquer_" + type, false, "Bloque le statut " + StatusNames[i]);
            }

            SpeedOn = file.Bind("Mouvement", "VitesseActive", false, "");
            SpeedMult = file.Bind("Mouvement", "Vitesse", 2f, "");
            JumpOn = file.Bind("Mouvement", "SautActif", false, "");
            JumpMult = file.Bind("Mouvement", "Saut", 2f, "");
            GravityOn = file.Bind("Mouvement", "GraviteActive", false, "");
            GravityMult = file.Bind("Mouvement", "Gravite", 0.35f, "");
            ClimbOn = file.Bind("Mouvement", "EscaladeActive", false, "");
            ClimbSpeedMult = file.Bind("Mouvement", "VitesseEscalade", 2.5f, "");
            SpiderClimb = file.Bind("Mouvement", "GrimperPartout", false, "Mode araignée : toutes les surfaces sont escaladables.");
            Jetpack = file.Bind("Mouvement", "Jetpack", false, "Maintenir Saut en l'air pour monter.");
            FlySpeed = file.Bind("Mouvement", "VitesseVol", 14f, "");
            JetpackSpeed = file.Bind("Mouvement", "VitesseJetpack", 12f, "Vitesse de montée du jetpack (m/s).");
            SuperJumpPower = file.Bind("Mouvement", "PuissanceSuperSaut", 30f, "");

            InfiniteUses = file.Bind("Objets", "UtilisationsInfinies", false, "Cordes, fusées, etc. ne s'usent plus.");
            NoConsume = file.Bind("Objets", "NonConsommes", false, "La nourriture / potions ne disparaissent pas.");
            NoWeight = file.Bind("Objets", "SansPoids", false, "Le sac ne pèse plus rien.");
            RainCount = file.Bind("Objets", "QuantitePluie", 12, "");
            LuggageRadius = file.Bind("Objets", "RayonValises", 60f, "");

            FreezeFog = file.Bind("Monde", "GelerBrume", false, "");
            NoScoutmaster = file.Bind("Monde", "PasDeScoutmaster", false, "");
            FreezeLava = file.Bind("Monde", "GelerLave", false, "La lave du Fourneau ne monte plus.");
            FreezeCreatures = file.Bind("Monde", "CreaturesFigees", false, "Abeilles, araignées, fourmilions, mandragores, zombies…");

            EspPlayers = file.Bind("Visuel", "ESPJoueurs", false, "");
            EspItems = file.Bind("Visuel", "ESPObjets", false, "");
            EspLuggage = file.Bind("Visuel", "ESPValises", false, "");
            EspRange = file.Bind("Visuel", "PorteeESP", 80f, "");
            FovOn = file.Bind("Visuel", "FOVActif", false, "");
            Fov = file.Bind("Visuel", "FOV", 90f, "");
            HideHud = file.Bind("Visuel", "MasquerHUD", false, "");
            Torch = file.Bind("Visuel", "LampeTorche", false, "");
            Watermark = file.Bind("Visuel", "Filigrane", true, "Petit rappel de la touche du menu en haut à gauche.");
            InfoPanel = file.Bind("Visuel", "PanneauInfos", false, "Altitude, biome, brume, vitesse, FPS en haut à droite.");
            ThirdPersonDistance = file.Bind("Visuel", "DistanceTroisiemePersonne", 3.5f, "");
            UiScale = file.Bind("Visuel", "EchelleMenu", 0f, "0 = automatique selon la résolution.");
            // Nouvelle clé (l'ancienne « ModeCouleurs » valait 2 par erreur en 2.0.0 : le menu était deux fois trop sombre).
            ColorMode = file.Bind("Visuel", "CorrectionCouleurs", 0, "Correction des couleurs du menu (0 = aucune, recommandé ; 1 à 3 = essais si le menu paraît trop clair).");

            UnlockCosmetics = file.Bind("Deblocages", "TousLesCosmetiques", false, "Local uniquement, rien n'est envoyé à Steam.");
            UnlockAscents = file.Bind("Deblocages", "ToutesLesAscensions", false, "Local uniquement, rien n'est envoyé à Steam.");
        }

        internal static bool IsBlocked(CharacterAfflictions.STATUSTYPE t)
        {
            int i = (int)t;
            return i >= 0 && i < BlockStatus.Length && BlockStatus[i].Value;
        }
    }

    /// <summary>États temporaires (non sauvegardés).</summary>
    internal static class State
    {
        internal static bool MenuOpen;
        internal static bool Fly;
        internal static bool Noclip;
        internal static bool FreeCam;
        internal static bool ThirdPerson;
        internal static bool FreezeTime;
        internal static float FrozenTime = 12f;
        internal static bool TimeScaleOn;
        internal static float TimeScale = 1f;
        internal static float NoFallUntil;      // super saut / fusée : pas de dégâts de chute pendant quelques secondes
        internal static bool TypingInMenu;

        internal static bool TempNoFall => UnityEngine.Time.time < NoFallUntil;

        internal static void GrantNoFall(float seconds)
        {
            NoFallUntil = Math.Max(NoFallUntil, UnityEngine.Time.time + seconds);
        }
    }
}
