//Delivery.cs

using QuestFilterMod.RandomQuests.Models;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace QuestFilterMod.RandomQuests
{
    public partial class Generator
    {
        /// <summary>
        /// Generates a Delivery quest that requires leaving an item at a specific location.
        /// </summary>
        /// <returns>A populated Quest, or null if no valid deployment points are available.</returns>
        private Quest GenerateDeliveryQuest()
        {
            return GenerateDeployQuest(
                questType: "Delivery",
                config: ConfigRandom.DeliveryQuest,
                conditionType: "LeaveItemAtLocation"
            );
        }
        /// <summary>
        /// Generates a Beacon quest that requires placing a beacon at a specific location.
        /// </summary>
        /// <returns>A populated Quest, or null if no valid deployment points are available.</returns>
        private Quest GenerateBeaconQuest()
        {
            return GenerateDeployQuest(
                questType: "Delivery",
                config: ConfigRandom.BeaconQuest,
                conditionType: "PlaceBeacon"
            );
        }
        /// <summary>
        /// Generates a deploy quest (Delivery or Beacon) by selecting a random item and deployment point from allowed locations.
        /// Tracks used deployment points to avoid duplicates.
        /// </summary>
        /// <param name="questType">Quest type category ("Delivery" or "Beacon").</param>
        /// <param name="config">Deployment quest configuration with locations, items, and plant time.</param>
        /// <param name="conditionType">Condition type: "LeaveItemAtLocation" for Delivery or "PlaceBeacon" for Beacon.</param>
        /// <returns>A populated Quest of type <see cref="QuestTypeEnum.Discover"/>, or null if no valid deployment points are available.</returns>
        private Quest GenerateDeployQuest(string questType, DeployQuestConfig config, string conditionType)
        {
            if (!config.Locations.Any()) return null;

            var allowed = Location.GetAllowedLocations(ConfigRandom).ToList();
            var allPoints = new List<(LocationConfig Config, string Target)>();

            foreach (var (pascalName, locationId) in allowed)
            {
                if (config.Locations.TryGetValue(pascalName, out var locConfig))
                {
                    foreach (var target in locConfig.Targets.Where(t => !string.IsNullOrEmpty(t)))
                    {
                        allPoints.Add((locConfig, target));
                    }
                }
            }

            if (!allPoints.Any()) return null;

            var itemTplList = config.ItemPlant.Any()
                ? config.ItemPlant  
                : new List<string> { GetRandomSpecialItem()?.ToString() ?? "" };

            var validItems = itemTplList.Where(t => !string.IsNullOrEmpty(t)).ToList();
            if (!validItems.Any())
            {
#if DEBUG
                if (Plugin.Config.Debug)
                    _logger?.Info($"[QuestFilterMod][{questType}QuestGenerator] No valid items in ItemPlant or special items — skipping.");
#endif
                return null;
            }
            var randomItemTpl = validItems.OrderBy(_ => _random.Next()).First();


            if (string.IsNullOrEmpty(randomItemTpl))
            {
                if (Plugin.Config.Debug)
                    _logger?.Info($"[QuestFilterMod][{questType}QuestGenerator] No valid items to deploy — skipping.");
                return null;
            }

            foreach (var (loc, targetPoint) in allPoints.OrderBy(_ => _random.Next()))
            {
                var itemTpl = randomItemTpl;
                var key = new QuestKey(loc.Id, targetPoint, "", questType);

#if DEBUG
                if(Plugin.Config.Debug)
                    _logger?.Info($"[QuestFilterMod][{questType}QuestGenerator] Attempting to use QuestKey: {key}");
#endif

                if (!_tracker.TryUse(key)) continue;

#if DEBUG
                if (Plugin.Config.Debug)
                    _logger?.Info($"[QuestFilterMod][{questType}QuestGenerator] QuestKey: {loc.Id}, {targetPoint}, {itemTpl}, \"{questType}\"");
#endif

                return GenerateBaseQuest(questType, (q, idFactory) =>
                {
                    q.Location = loc.Id;
                    q.Type = QuestTypeEnum.Discover;

                    if (!Location.TryGetPascalName(loc.Id, out var pascalName))
                        return;


                    if (config.StartItem) 
                        AddQuestStartedItemReward(q, itemTpl, 1, idFactory);

                    q.Conditions.AvailableForFinish = new List<QuestCondition>
                    {
                        ConditionDeployItem(itemTpl, targetPoint, config.PlantTime, 0, conditionType,pascalName, idFactory)
                    };

#if DEBUG
                    /*
                    q.Conditions.AvailableForStart = new List<QuestCondition>
                    {
                        ConditionRequiredLevel(1, 0, idFactory)
                    };
                    */
#endif
                });
            }
            return null;
        }
    }
}
