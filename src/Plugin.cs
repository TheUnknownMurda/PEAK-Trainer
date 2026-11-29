using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

// Mono n'applique pas les contrôles d'accès, mais on déclare quand même l'attribut :
// il permet d'appeler les membres internes/privés du jeu exposés par l'assembly publicisée.
[assembly: System.Runtime.CompilerServices.IgnoresAccessChecksTo("Assembly-CSharp")]

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    internal sealed class IgnoresAccessChecksToAttribute : Attribute
    {
        public IgnoresAccessChecksToAttribute(string assemblyName) { AssemblyName = assemblyName; }
        public string AssemblyName { get; }
    }
}

namespace PeakTrainer
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.peaktrainer.mod";
        public const string Name = "PEAK Trainer";
        public const string Version = "2.0.0";

        internal static ManualLogSource Log;
        internal static Harmony Harmony;

        private void Awake()
        {
            Log = Logger;
            Cfg.Init(Config);
            Options.Build();

            Harmony = new Harmony(Guid);
            Patches.ApplyAll(Harmony);

            // Objet dédié et persistant : indépendant du GameObject BepInEx.
            var go = new GameObject("PeakTrainer");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<TrainerCore>();

            Log.LogInfo($"{Name} {Version} chargé. Ouvrir le menu : {Cfg.MenuKey.Value} / {Cfg.MenuKeyAlt.Value}");
        }
    }
}
