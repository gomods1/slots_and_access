using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess
{
    [BepInPlugin(Guid, "Slots and Access", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "gomsen.slotsanddaggers.access";
        public const string Version = "0.1.0";

        internal static Plugin Instance;
        internal static string Dir;
        internal static Harmony Harmony;

        private void Awake()
        {
            Instance = this;
            Dir = Path.GetDirectoryName(Info.Location);
            ModConfig.Init(Config);
            Log.Init(Logger, Dir);
            Log.Info("Slots and Access " + Version + " starting.");
            BuildCheck.Run();
            Loc.Init();
            Buffers.Init();
            Say.Init(Dir);
            Harmony = new Harmony(Guid);
            Patches.PatchRegistry.ApplyAll(Harmony);

            var go = new GameObject("SlotsAndAccess");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Controller>();
        }
    }

    /// <summary>Checks the game assembly against the build this mod was verified on, and says so if it differs.</summary>
    internal static class BuildCheck
    {
        // Assembly-CSharp.dll of Steam build 24712744 (game 1.0.20, Unity 6000.2.6f2), SHA-256 0D8A160384A81AF5...
        private const long KnownSize = 538112;
        public static bool Known = true;

        public static void Run()
        {
            try
            {
                long size = new FileInfo(typeof(GameManager).Assembly.Location).Length;
                Known = size == KnownSize && !ModConfig.DevUnknownBuild;
                Log.Info("Game assembly: " + size + " bytes" + (Known ? " (the verified build)." : " (NOT the verified build)."));
            }
            catch (Exception ex) { Log.Warn("Build check failed: " + ex.Message); }
        }
    }
}
