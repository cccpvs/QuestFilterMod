//Modify.cs

using QuestFilterMod.QuestFilter.Models;
using QuestFilterMod.RandomQuests;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace QuestFilterMod.QuestFilter
{
    public partial class FilterService
    {
        /// <summary>
        /// Applies in-place modifications to selected quests: ensures reward statuses, modifies trader, removes start/finish conditions, and adds random conditions.
        /// Skips modification for random-generated quests (tracked via <see cref="FilterService._randomQuestIds"/>).
        /// </summary>
        /// <param name="OriginalQuestList">List of selected quests to modify.</param>
        /// <param name="config">Filter configuration controlling which modifications to apply.</param>
        /// <param name="random">Random instance for condition generation.</param>
        private void ModifyQuests(List<Quest> OriginalQuestList, ModelConfig config, Random random)
        {
            var selectedIds = OriginalQuestList.Select(q => q.Id).ToHashSet();
            if (OriginalQuestList.Any() && OriginalQuestList.All(q => _randomQuestIds.Contains(q.Id)))
            {
                if (Plugin.Config.Debug)
                    _logger.Info("[QuestFilterMod][Modify] Skip filter application: all quests are random-generated.");
                return;
            }

            foreach (var q in OriginalQuestList)
            {

                if (!_randomQuestIds.Contains(q.Id))
                {
                    EnsureRewardStatuses(q);
                    ModifyQuestTrader(q, config, random);
                    RemoveStartConditions(q, config);
                    RemoveFinishConditions(q, config.RemoveFinishConditionTypes.ToList());
                    AddRandomFinishConditions(q, config, random);
                }
                else if (Plugin.Config.Debug)
                {
                    _logger.Info($"[QuestFilterMod][Modify] Skip modification: quest '{q.Name}' is random-generated.");
                }
            }
#if DEBUG
            if (Plugin.Config.Debug)
            {
                var locationStats = new Dictionary<string, int>();
                foreach (var quest in OriginalQuestList)
                {
                    string locKey = Location.TryGetPascalName(quest.Location, out var pascalName)
                        ? pascalName.ToLowerInvariant()
                        : "unknown";
                    locationStats[locKey] = locationStats.GetValueOrDefault(locKey, 0) + 1;
                }

                foreach (var kvp in locationStats) {

                    if (Plugin.Config.Debug)
                        _logger.Info($"[QuestFilterMod][Modify]  • {kvp.Key}: {kvp.Value} quests");

                }

            }
#endif
        }
    }
}