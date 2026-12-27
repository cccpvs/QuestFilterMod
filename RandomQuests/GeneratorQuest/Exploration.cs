//Exploration.cs

using QuestFilterMod.RandomQuests.Models;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace QuestFilterMod.RandomQuests
{
    public partial class Generator
    {
        /// <summary>
        /// Generates an exploration quest that requires visiting a specific zone on a map.
        /// Optionally includes a survival condition if <see cref="ExplorationQuestConfig.Survive"/> is enabled.
        /// </summary>
        /// <returns>A populated Quest of type <see cref="QuestTypeEnum.Discover"/>, or null if no valid exploration points are available.</returns>
        private Quest GenerateExplorationQuest()
        {
            var allowed = Location.GetAllowedLocations(ConfigRandom).ToList();

            var allPoints = new List<(LocationConfig Config, string Target)>();

            foreach (var (pascalName, locationId) in allowed)
            {
                if (ConfigRandom.ExplorationQuest.Locations.TryGetValue(pascalName, out var config))
                {
                    foreach (var target in config.Targets)
                    {
                        allPoints.Add((config, target));
                    }
                }
            }

            if (!allPoints.Any()) return null;

            foreach (var (loc, target) in allPoints.OrderBy(_ => _random.Next()))
            {
                var key = new QuestKey(loc.Id, target, "__EXPLORATION__", "Exploration");
                if (!_tracker.TryUse(key)) continue;

                return GenerateBaseQuest("Exploration", (q, idFactory) =>
                {
                    q.Location = loc.Id;
                    q.Type = QuestTypeEnum.Discover;

                    if (!Location.TryGetPascalName(loc.Id, out var pascalName))
                        return;

                    q.Conditions.Fail = new List<QuestCondition> {};
                    if (ConfigRandom.ExplorationQuest.Survive)
                    {
                        q.Conditions.AvailableForFinish = new List<QuestCondition>
                        {
                            CounterCreator(
                                idFactory,
                                "Exploration",
                                1,0,
                                true, false,
                                ConditionVisitPlace(target, pascalName, idFactory)),
                            CounterCreator(
                                idFactory,
                                "Completion",
                                1,1,
                                true, false,
                                ConditionSurvivedExit(idFactory),
                                ConditionLocation(pascalName, idFactory))
                        };
                       
                    }
                    else {
                        q.Conditions.AvailableForFinish = new List<QuestCondition>
                        {
                            CounterCreator(
                                idFactory,
                                "Exploration",
                                1,0,
                                false, false,
                                ConditionVisitPlace(target, pascalName, idFactory))
                        };

                    }

                });
            }

            return null;
        }
    }
}
