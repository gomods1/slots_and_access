using System;
using HarmonyLib;
using SlotsAndAccess.Core;
using SlotsAndAccess.Game;
using UnityEngine;

namespace SlotsAndAccess.Patches
{
    /// <summary>What happens in a fight, reported to <see cref="Fight"/> and <see cref="Messages"/>. Hooks only read and report.</summary>
    internal static class FightPatches
    {
        public static void Apply(Harmony h)
        {
            var me = typeof(FightPatches);
            Type[] F(params Type[] t) => t;
            PatchRegistry.TryPatch(h, "GameManager", "SwitchState", me, prefix: nameof(StatePrefix));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "PrintMessageToDisplay", me, postfix: nameof(Printed));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "SpawnTextPopupWorldSpace", me, postfix: nameof(Popped));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "SpawnImagePopupWorldSpace", me, postfix: nameof(Pictured));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "SpawnCoinsInternal", me, prefix: nameof(Coins));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "SpawnCoinsFromAbove", me, prefix: nameof(CoinRain));
            PatchRegistry.TryPatch(h, "UIFeedbackManager", "SpawnChips", me, prefix: nameof(Chips), args: F(typeof(int), typeof(Action)));
            PatchRegistry.TryPatch(h, "TutorialNote", "Activate", me, prefix: nameof(NotePrefix));
            PatchRegistry.TryPatch(h, "SlotSymbol", "Execute", me, prefix: nameof(SymbolPrefix));
            PatchRegistry.TryPatch(h, "PowerUp", "Execute", me, prefix: nameof(PowerPrefix));
            PatchRegistry.TryPatch(h, "Encounter", "Hit", me, prefix: nameof(HitPrefix));
            PatchRegistry.TryPatch(h, "Encounter", "HitAnimation", me, prefix: nameof(HitAnimationPrefix));
            PatchRegistry.TryPatch(h, "Encounter", "Stun", me, postfix: nameof(StunPostfix));
            PatchRegistry.TryPatch(h, "Encounter", "AddPoison", me, prefix: nameof(PoisonPrefix));
            PatchRegistry.TryPatch(h, "HealthManager", "AddHealth", me, prefix: nameof(HealthBefore), postfix: nameof(HealthAfter));
            PatchRegistry.TryPatch(h, "HealthManager", "AddShields", me, prefix: nameof(ShieldBefore), postfix: nameof(ShieldAfter));
            PatchRegistry.TryPatch(h, "HealthManager", "AttackPlayer", me, postfix: nameof(AttackedPostfix));
            PatchRegistry.TryPatch(h, "BonusManager", "AddToBonusPhysical", me, postfix: nameof(BonusPhys));
            PatchRegistry.TryPatch(h, "BonusManager", "AddToBonusMagical", me, postfix: nameof(BonusMag));
            PatchRegistry.TryPatch(h, "BonusManager", "AddToBonusCoins", me, postfix: nameof(BonusCoins));
            PatchRegistry.TryPatch(h, "SkillCheckManager", "PerformSkillCheck", me, prefix: nameof(CheckPrefix));
            PatchRegistry.TryPatch(h, "SkillCheckManager", "CritFeedback", me, postfix: nameof(CritPostfix));
            PatchRegistry.TryPatch(h, "SkillCheckManager", "MegaCritFeedback", me, postfix: nameof(MegaPostfix));
            PatchRegistry.TryPatch(h, "SpinnerWheel", "CurseWheel", me, postfix: nameof(CurseWheelPostfix));
            PatchRegistry.TryPatch(h, "SlotSymbol", "Curse", me, postfix: nameof(CurseSymbolPostfix));
            // Selecting any of these prints its description on the machine's display.
            foreach (var t in new[] { "UpgradeShopOption", "SlotSymbolInventoryIcon", "EquipmentSelectionButton", "LevelSelectButton" })
                PatchRegistry.TryPatch(h, t, "Select", me, prefix: nameof(QuietOn), postfix: nameof(QuietOff));
            PatchRegistry.TryPatch(h, "PowerUpButton", "SelectButton", me, prefix: nameof(QuietOn), postfix: nameof(QuietOff));
            PatchRegistry.TryPatch(h, "ContinueButton", "PrintMessage", me, prefix: nameof(QuietOn), postfix: nameof(QuietOff));
            PatchRegistry.TryPatch(h, "UnlockSpinner", "PrintDescription", me, prefix: nameof(QuietOn), postfix: nameof(QuietOff));
        }

        private static void Safe(Action a) { try { a(); } catch (Exception ex) { Log.Error("Fight hook: " + ex); } }

        public static void StatePrefix(GameState __0) => Safe(() => Fight.Switching(__0));
        public static void QuietOn() => Messages.Quiet++;
        public static void QuietOff() => Messages.Quiet--;

        public static void Printed(string __0) => Safe(() => Messages.Printed(__0));
        public static void Popped(string __1) => Safe(() => Messages.Popped(__1));
        public static void Pictured(Sprite __1) => Safe(() => Messages.Pictured(__1));
        public static void Coins(int __0) => Safe(() => Fight.Coins(__0));
        public static void CoinRain(int __0) => Safe(() => Fight.CoinRain(__0));
        public static void Chips(int __0) => Safe(() => Fight.Chips(__0));
        public static void NotePrefix(TutorialNote __instance) => Safe(() => { if (!__instance.Active) Messages.Note(__instance); });

        /// <summary>A symbol inside a symbol (a mace also grants a bonus) belongs to the outer one's result.</summary>
        public static void SymbolPrefix(SlotSymbol __instance, int __0) => Safe(() => { if (!__instance.IsNested) Fight.SymbolStarts(__instance, __0); });
        public static void PowerPrefix(PowerUp __instance) => Safe(() => Fight.PowerStarts(__instance));

        private static bool _poison;
        /// <summary>Only poison hits without a sound.</summary>
        public static void HitPrefix(bool __2) => _poison = __2;
        public static void HitAnimationPrefix(float __0) => Safe(() => Fight.Hit(__0, _poison));
        public static void StunPostfix() => Safe(Fight.Stunned);
        public static void PoisonPrefix(float __0) => Safe(() => Fight.Poisoned(__0));
        public static void HealthBefore(HealthManager __instance, out float __state) => __state = __instance.CurrentHealth;
        public static void HealthAfter(HealthManager __instance, float __state) => Safe(() => Fight.Healed(__instance.CurrentHealth - __state));
        public static void ShieldBefore(HealthManager __instance, out float __state) => __state = __instance.CurrentShield;
        public static void ShieldAfter(HealthManager __instance, float __state) => Safe(() => Fight.Shielded(__instance.CurrentShield - __state));
        public static void AttackedPostfix() => Safe(Fight.PlayerHit);
        public static void BonusPhys(float __0) => Safe(() => Fight.Bonus(__0, 0f, 0f));
        public static void BonusMag(float __0) => Safe(() => Fight.Bonus(0f, __0, 0f));
        public static void BonusCoins(float __0) => Safe(() => Fight.Bonus(0f, 0f, __0));
        public static void CheckPrefix() => Safe(Fight.CheckStarts);
        public static void CritPostfix() => Safe(() => Fight.CheckCrit(false));
        public static void MegaPostfix() => Safe(() => Fight.CheckCrit(true));
        public static void CurseWheelPostfix(SpinnerWheel __instance) => Safe(() => Fight.Curse(Loc.T("ev_curse_wheel", 1 + VisibleIndex(__instance))));
        public static void CurseSymbolPostfix(SlotSymbol __instance) => Safe(() => Fight.Curse(Loc.T("ev_curse_symbol", G.Name(__instance))));

        /// <summary>The wheel's place among the open ones, from the left.</summary>
        private static int VisibleIndex(SpinnerWheel w)
        {
            int n = 0;
            foreach (var x in Main.SpinnerWheelManager.Wheels) { if (x == w) return n; if (x.Unlocked) n++; }
            return n;
        }
    }
}
