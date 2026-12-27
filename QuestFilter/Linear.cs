// LinearQuest.cs

using QuestFilterMod.QuestFilter.Models;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Utils.Json;

namespace QuestFilterMod.QuestFilter
{
    public partial class FilterService
    {
        /// <summary>
        /// Builds and applies a branching quest chain by linking start → finish quests via intermediate conditions.
        /// Each child quest gets a "Quest" start condition referencing its parent(s) with <see cref="QuestStatusEnum.Success"/> status.
        /// </summary>
        /// <param name="selectedQuests">List of selected quests to form the chain from (modified in-place).</param>
        /// <param name="quests">Full quest database dictionary.</param>
        /// <param name="config">Filter configuration containing debug flag.</param>
        /// <param name="startQuest">Number of initial quests that serve as chain starters.</param>
        /// <param name="finishQuestMin">Minimum number of child quests per parent.</param>
        /// <param name="finishQuestMax">Maximum number of child quests per parent.</param>
        private void ApplyBranchingQuestChain(
        List<Quest> selectedQuests,
        Dictionary<MongoId, Quest> quests,
        ModelConfig config,
        int startQuest,
        int finishQuestMin,
        int finishQuestMax)
        {
            var dependencyMap = new Dictionary<MongoId, List<MongoId>>(); 
            var currentQuestIndex = startQuest;
            var idFactory = new Func<MongoId>(() => new MongoId(Guid.NewGuid().ToString("N")[..24]));

            for (int i = 0; i < startQuest; i++)
            {
                var parentQuest = selectedQuests[i];
                var finishQuest = _random.Next(finishQuestMin, finishQuestMax + 1);

                if (config.Debug)
                    _logger.Info($"[QuestFilterMod][LinearQuest] 🎲 Start quest #{i} ('{parentQuest.Name}') opens {finishQuest} quests");

                for (int j = 0; j < finishQuest && currentQuestIndex < selectedQuests.Count; j++)
                {
                    var childQuest = selectedQuests[currentQuestIndex++];
                    if (!dependencyMap.ContainsKey(childQuest.Id))
                        dependencyMap[childQuest.Id] = new List<MongoId>();
                    dependencyMap[childQuest.Id].Add(parentQuest.Id);

                    if (config.Debug)
                        _logger.Info($"[QuestFilterMod][LinearQuest] 🔗 Dependency: '{parentQuest.Name}' → '{childQuest.Name}'");
                }
            }

            while (currentQuestIndex < selectedQuests.Count)
            {
                var parentQuest = selectedQuests[currentQuestIndex - 1];
                var finishQuest = _random.Next(finishQuestMin, finishQuestMax + 1); 

                if (config.Debug)
                    _logger.Info($"[QuestFilterMod][LinearQuest] 🎲 Quest '{parentQuest.Name}' opens {finishQuest} quests");

                for (int j = 0; j < finishQuest && currentQuestIndex < selectedQuests.Count; j++)
                {
                    var childQuest = selectedQuests[currentQuestIndex++];
                    if (!dependencyMap.ContainsKey(childQuest.Id))
                        dependencyMap[childQuest.Id] = new List<MongoId>();
                    dependencyMap[childQuest.Id].Add(parentQuest.Id);

                    if (config.Debug)
                        _logger.Info($"[QuestFilterMod][LinearQuest] 🔗 Dependency: '{parentQuest.Name}' → '{childQuest.Name}'");
                }
            }

            foreach (var quest in selectedQuests)
            {
                if (quest.Conditions == null)
                {
                    quest.Conditions = new QuestConditionTypes
                    {
                        AvailableForFinish = new(),
                        AvailableForStart = new(),
                        Fail = new()
                    };
                }
                else
                {
                    quest.Conditions.AvailableForFinish ??= new();
                    quest.Conditions.AvailableForStart ??= new();
                    quest.Conditions.Fail ??= new();
                }

                quest.Conditions.AvailableForStart.Clear();
                quest.Conditions.Fail = new List<QuestCondition> {};

                if (dependencyMap.TryGetValue(quest.Id, out var parentIds))
                {
                    foreach (var parentId in parentIds)
                    {
                        var parent = quests[parentId];
                        var condition = new QuestCondition
                        {
                            AvailableAfter = 0,
                            ConditionType = "Quest",
                            Dispersion = 0,
                            DynamicLocale = false,
                            GlobalQuestCounterId = "",
                            Id = idFactory(),
                            Index = 0,
                            ParentId = "",
                            Target = new ListOrT<string>(new List<string> { parentId }, (string)null),
                            Status = new HashSet<QuestStatusEnum> { QuestStatusEnum.Success },
                            VisibilityConditions = [],
                            ExtensionData = new Dictionary<string, object>
                            {
                                ["target"] = parentId
                            }
                        };
                        quest.Conditions.AvailableForStart.Add(condition);
                        filter_Linked++;
                    }
                }
            }
        }

        /// <summary>
        /// Resolves the number of start quests and the range for finish quests from config.
        /// Swaps min/max if they are inverted.
        /// </summary>
        /// <param name="config">Linked quest configuration with start quest and finish quest ranges.</param>
        /// <returns>Tuple of (startQuest count, min finish quests, max finish quests).</returns>

        private (int startQuest, int finishMin, int finishMax) ResolveRandomLinkedQuest(QuestFilterLinkedQuest config)
        {
            var startMin = config.StartQuest?.Length > 0 ? config.StartQuest[0] : 1;
            var startMax = config.StartQuest?.Length > 1 ? config.StartQuest[1] : startMin;
            var finishMin = config.QuestFinish?.Length > 0 ? config.QuestFinish[0] : 1;
            var finishMax = config.QuestFinish?.Length > 1 ? config.QuestFinish[1] : finishMin;

            if (startMin > startMax) (startMin, startMax) = (startMax, startMin);
            if (finishMin > finishMax) (finishMin, finishMax) = (finishMax, finishMin);

            var startQuest = _random.Next(startMin, startMax + 1);

            return (startQuest, finishMin, finishMax);
        }
    }
}