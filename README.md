# PEAK Trainer

![Menu du trainer](docs/menu.jpg)

Menu de mods en jeu pour **PEAK**. Appuie sur **Inser** (ou **F1**) pour l'ouvrir.

## Installer (pour tout le monde)

1. Télécharge l'installateur **`PEAK-Trainer-Setup-….exe`** dans la [dernière version](../../releases/latest).
2. Lance-le et clique sur **Suivant** : le dossier de PEAK est trouvé tout seul.
3. Lance PEAK (raccourci **PEAK Trainer** du Bureau ou Steam), puis appuie sur **Inser**.

L'installateur ajoute aussi BepInEx (le chargeur de mods) s'il manque.
Désinstaller : Paramètres Windows › Applications › PEAK Trainer.

> Windows SmartScreen peut afficher « Windows a protégé votre ordinateur » : l'installateur n'est pas
> signé. Clique sur **Informations complémentaires › Exécuter quand même**.

**Avec r2modman** : télécharge `PEAK_Trainer-….zip` dans la même version, puis
*Paramètres › Importer un mod local*. Le script `Lancer PEAK avec mods.ps1` lance le jeu avec le
profil r2modman `Default` (pratique en raccourci sur le Bureau).

![Installateur](docs/installateur.jpg)

## Ce qu'il y a dans le menu

| Page | Contenu |
|---|---|
| **Accueil** | 8 tuiles de raccourcis, préréglages en un clic (Balade tranquille, Super-héros, Chaos total, Jeu normal), infos de la partie |
| **Survie** | Endurance infinie, invincible, pas de dégâts de chute, ne trébuche plus, réanimation auto, soins, blocage des 15 statuts (valeur en direct) |
| **Déplacement** | Vol, noclip, vitesse, saut, gravité, escalade rapide, mode araignée, sauts infinis, jetpack, super saut, fusée, TP au viseur, 5 points de passage |
| **Objets** | Catalogue des 194 objets avec recherche, pour toi ou un autre joueur ; utilisations infinies (lanternes comprises), nourriture jamais consommée, sac sans poids, dupliquer, cuire l'objet en main, valises, pluies d'objets |
| **Monde** | Brume gelée, lave gelée, créatures figées, pas de Scoutmaster, heure du jour, voyage entre biomes, embarquer depuis l'aéroport, vitesse du jeu |
| **Groupe** | Chaque joueur : aller, ramener, réanimer, soigner, endurance, trébucher, lui donner un objet |
| **Fun** | Toutes les émotes du jeu, ballons, squelette, tornade, tenue aléatoire, mode Lune, mode Turbo |
| **Affichage** | Caméra 3e personne, panneau d'infos (altitude, biome, compte à rebours de la brume, vitesse, FPS), capture d'écran, FOV, caméra libre, mode cinéma, lampe torche, ESP |
| **Réglages** | Touches, taille du menu, couleurs, déblocages locaux (cosmétiques, ascensions), tout désactiver |

**Ctrl+F** cherche dans toutes les options (les accents sont ignorés).

![Page Survie](docs/survie.jpg)

![Caméra 3e personne et panneau d'infos](docs/troisieme-personne.jpg)

## Raccourcis (modifiables dans Réglages)

| Touche | Action | Touche | Action |
|---|---|---|---|
| Inser / F1 | Menu | F7 | Caméra libre |
| F2 | Vol | F8 | Se réanimer |
| F3 | Invincible | F9 | Noclip |
| F4 | TP au viseur | F10 | Caméra 3e personne |
| F5 | Soigner | F11 | Capture d'écran |
| F6 | Super saut | | |

**Écran HDR** : les captures d'écran de Windows (Impr. écran, outil Capture) ressortent surexposées quand
le bureau est en HDR. **F11** fait la capture depuis le jeu, avec les vraies couleurs : elle est enregistrée
dans *Images › PEAK Trainer*. Les images de cette page ont été prises ainsi.

## Multijoueur

Chaque joueur contrôle son personnage : tout ce qui te concerne marche partout. Le jeu vérifie l'hôte
pour certaines actions, marquées **Hôte** dans le menu : ramener ou soigner un autre joueur, changer
de biome pour le groupe, lave et créatures figées, pas de Scoutmaster. Réanimer marche pour tout le monde.

## Développement

```powershell
.\build.ps1              # compile, installe dans r2modman, fabrique dist\ (installateur + paquet)
.\build.ps1 -NoInstall   # sans toucher au profil r2modman
```

À relancer après chaque mise à jour de PEAK. Si une mise à jour casse une fonction, seule celle-ci est
désactivée et c'est noté dans `BepInEx\LogOutput.log`.

Prérequis : PEAK installé via Steam, BepInExPack_PEAK dans un profil r2modman (`Default` par défaut,
modifiable avec `-Profile`), SDK .NET 8+, et Inno Setup 6 pour l'installateur. Le code du jeu n'est pas
dans ce dépôt : `build.ps1` le lit dans ton installation de PEAK et génère `lib/` localement.

```
assets/            logo (PNG, ICO) et images de l'installateur — tools/Logo/make-logo.ps1 les régénère
docs/              captures d'écran du README (faites avec F11)
installer/         script Inno Setup, guide et mentions des composants tiers
packaging/         README du paquet r2modman / Thunderstore
src/               le plugin
  Plugin.cs, Cfg.cs, G.cs, Patches.cs, Hotkeys.cs, TrainerCore.cs
  Features/        logique par frame et actions
  UI/              Theme (couleurs, polices, icônes), W (composants), Options (registre + recherche),
                   Menu (fenêtre), Hud (panneau d'infos), Esp, Toast
tools/Publicizer/  rend publics les membres du jeu pour compiler contre son code interne
Lancer PEAK avec mods.ps1   lance PEAK avec le profil r2modman « Default »
```

## Licence

Code sous licence [MIT](LICENSE). L'installateur redistribue BepInEx, UnityDoorstop, HarmonyX, MonoMod
et Mono.Cecil, chacun sous sa propre licence (voir [installer/THIRD-PARTY-NOTICES.txt](installer/THIRD-PARTY-NOTICES.txt)).
PEAK est un jeu de Landfall et Aggro Crab ; ce projet n'est ni affilié ni approuvé par eux.
