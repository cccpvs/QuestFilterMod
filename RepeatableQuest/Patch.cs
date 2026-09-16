//Patch.cs

using HarmonyLib;
using SPTarkov.Server.Core.Controllers;
using QuestFilterMod.RepeatableQuestCleaner;

namespace QuestFilterMod.Patch
{
    /// <summary>
    /// Harmony patch that intercepts the retrieval of repeatable quests from the controller.
    /// Clears the result list to prevent the game from loading default repeatable quests,
    /// allowing the mod to inject its own generated quests instead.
    /// </summary>
    [HarmonyPatch(typeof(RepeatableQuestController), nameof(RepeatableQuestController.GetClientRepeatableQuests))]
    public class Patch
    {
        /// <summary>
        /// Reference to the quest cleaner used for managing repeatable quest templates.
        /// </summary>
        private static Clear _cleaner;

        /// <summary>
        /// Injects the cleaner instance set up during mod initialization.
        /// </summary>
        /// <param name="cleaner">The Clear instance for managing repeatable quests.</param>
        public static void Setup(Clear cleaner) => _cleaner = cleaner;

        /// <summary>
        /// Prefix method that clears the result list and prevents the original controller from executing.
        /// </summary>
        /// <param name="__result">Output parameter containing the list of repeatable quests.</param>
        /// <returns>Always false to skip the original method.</returns>
        public static bool Prefix(ref global::System.Collections.Generic.List<SPTarkov.Server.Core.Models.Eft.Common.Tables.PmcDataRepeatableQuest> __result)
        {
            __result = new();
            return false;
        }
    }
}