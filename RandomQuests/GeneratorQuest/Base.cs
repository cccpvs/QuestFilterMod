//Base.cs

using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace QuestFilterMod.RandomQuests
{
    public partial class Generator
    {
        /// <summary>
        /// Creates a new quest with default properties (name, description, rewards, conditions) and applies custom build logic.
        /// Validates that the quest has a non-empty location after building.
        /// </summary>
        /// <param name="type">Quest type category (used for logging).</param>
        /// <param name="build">Action to customize quest properties after default initialization.</param>
        /// <returns>The created quest, or null if location is empty.</returns>
        private Quest GenerateBaseQuest(string type, Action<Quest, Func<MongoId>> build)
        {
            var idFactory = new Func<MongoId>(() => new MongoId(Guid.NewGuid().ToString("N")[..24]));
            var questId = idFactory();
#if debug

            if (Plugin.Config.Debug)
            {
                _logger.Info($"[QuestFilterMod][GenerateBaseQuest] 🧪 _random test: {ConfigRandom.TraderIds?.RandomItem(_random) ?? "NULL"}");
            }
#endif
            var quest = new Quest
            {
                Id = questId,
                Name = $"{questId} name",
                //QuestName = $"{questId} questName",
                Description = $"{questId} description",
                Note = $"{questId} note",
                TraderId = new MongoId(ConfigRandom.TraderIds.RandomItem(_random)),
                Side = "Pmc",
                Location = "any",
                Image = ConfigRandom.DefaultQuest.Image ?? "/files/quest/icon/default.jpg",
                Type = QuestTypeEnum.PickUp,
                CanShowNotificationsInGame = true,
                Restartable = false,
                RankingModes = [],
                SecretQuest = false,
                Status = 0,
#if DEBUG
                //Update SPT 5
#endif
                FailMessageText = $"{questId} quest_failed",
                IsKey = false,
                InstantComplete = false,
                StartedMessageText = $"{questId} quest_started",
                SuccessMessageText = $"{questId} quest_success",
                DeclinePlayerMessage = "",
                CompletePlayerMessage = "",
                ChangeQuestMessageText = $"{questId} quest_change",
                ProgressSource = "eft",
                GameModes = [],
                ArenaLocations = [],



                Conditions = new QuestConditionTypes
                {
                    AvailableForStart = new(),
                    AvailableForFinish = new(),
                    Fail = new()
                },
                Rewards = new Dictionary<string, List<Reward>>
                {
                    ["Started"] = new(),
                    ["Success"] = new(),
                    ["Fail"] = new()
                }
            };

            quest.InstantComplete = false;
            quest.IsKey = false;
            quest.ProgressSource = "eft";
            quest.AcceptanceAndFinishingSource = "eft";
            quest.AcceptPlayerMessage = $"{questId} accept";
            quest.ChangeQuestMessageText = $"{questId} change";
            quest.CompletePlayerMessage = $"{questId} complete";
            quest.StartedMessageText = $"{questId} started";
            quest.SuccessMessageText = $"{questId} completed";
            quest.FailMessageText = $"{questId} failed";
            quest.GameModes = new();
            quest.RankingModes = new();

            build(quest, idFactory);

#if DEBUG
            if (Plugin.Config.Debug)
            {
                _logger.Info($"[QuestFilterMod][Base] 🧾 AFTER build(): TraderId = {quest.TraderId}, Location = '{quest.Location}'");
                
                // Проверяем есть ли Location в маппинге
                if (!Location.TryGetPascalName(quest.Location, out var pascalName))
                {
                    _logger.Warning($"[QuestFilterMod][Base] ⚠️ Quest '{quest.Id}' has Location='{quest.Location}' but NOT found in IdToPascalName!");
                }
                else
                {
                    _logger.Info($"[QuestFilterMod][Base] ✅ Location resolved: '{quest.Location}' → '{pascalName}'");
                }
            }
#endif
            if (string.IsNullOrEmpty(quest.Location))
            {
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][Base] ❌ Quest {quest.Id} doesn't have Location");
                return null;
            }

            AddRewards(quest);
            CreateAndRegisterQuest(quest);
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestFilterMod][Base] ✅ Quest '{quest.Id}' ({type}) created");

#if DEBUG
            /*
            var json = System.Text.Json.JsonSerializer.Serialize(quest, new System.Text.Json.JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = true
            });

            _logger.Info($"[QuestFilterMod][Base] 📜 Quest '{quest.Id}' ({type}) generated:\n{json}");
            */
#endif

            return quest;
        }
        /// <summary>
        /// Adds all reward types (skill, experience, money, items, trader standing) to the quest.
        /// </summary>
        /// <param name="quest">Quest to add rewards to.</param>
        private void AddRewards(Quest quest)
        {
            AddSkillReward(quest);
            AddExperienceReward(quest);
            AddMoneyReward(quest);
            AddRandomItemRewards(quest);
            AddTraderStandingReward(quest);
        }
    }
}
