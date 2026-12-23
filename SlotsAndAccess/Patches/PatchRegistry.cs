using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SlotsAndAccess.Core;

namespace SlotsAndAccess.Patches
{
    /// <summary>
    /// Every Harmony patch goes through <see cref="TryPatch"/>: looked up by name, installed fail-soft, logged.
    /// A missing target disables one feature, never the mod. Verified targets are listed in PATCH_TARGETS.md.
    /// </summary>
    internal static class PatchRegistry
    {
        public static int Ok, Failed;

        public static void ApplyAll(Harmony h)
        {
            foreach (var t in typeof(PatchRegistry).Assembly.GetTypes())
            {
                var m = t.GetMethod("Apply", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Harmony) }, null);
                if (m == null || t == typeof(PatchRegistry)) continue;
                try { m.Invoke(null, new object[] { h }); }
                catch (Exception ex) { Log.Error("Patch group " + t.Name + " threw: " + ex); }
            }
            Log.Info("Patches: " + Ok + " applied, " + Failed + " failed.");
        }

        /// <summary>Patch typeName.methodName (optionally by parameter types) with prefix/postfix from the given class.</summary>
        public static bool TryPatch(Harmony h, string typeName, string methodName, Type patchClass,
            string prefix = null, string postfix = null, Type[] args = null)
        {
            try
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null) { Fail(typeName + " not found"); return false; }
                var target = args == null ? AccessTools.Method(type, methodName) : AccessTools.Method(type, methodName, args);
                if (target == null) { Fail(typeName + "." + methodName + " not found"); return false; }
                HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(AccessTools.Method(patchClass, prefix));
                HarmonyMethod post = postfix == null ? null : new HarmonyMethod(AccessTools.Method(patchClass, postfix));
                h.Patch(target, pre, post);
                Ok++;
                Log.Debug("Patched " + typeName + "." + methodName);
                return true;
            }
            catch (Exception ex)
            {
                Fail(typeName + "." + methodName + ": " + ex.Message);
                return false;
            }
        }

        private static void Fail(string msg)
        {
            Failed++;
            Log.Error("Patch failed: " + msg);
        }
    }
}
