//Clear.cs

using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace QuestFilterMod.RepeatableQuestCleaner
{

    /// <summary>
    /// Utility class for managing and clearing repeatable quest templates and samples.
    /// Used primarily in DEBUG builds for testing and initialization.
    /// </summary>
    public class Clear
    {
        private readonly ISptLogger<Plugin> _logger;
        private readonly TemplateTable _templateTable;
        private RepeatableQuestDatabase _questDatabase;

        public Clear(
            ISptLogger<Plugin> logger,
            TemplateTable databaseService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _templateTable = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
        }
        /// <summary>
        /// Sets the repeatable quest database instance and initializes it if in DEBUG mode.
        /// </summary>
        /// <param name="database">The repeatable quest database to manage.</param>
        public void SetQuestDatabase(RepeatableQuestDatabase database)
        {
            _questDatabase = database ?? throw new ArgumentNullException(nameof(database));
#if DEBUG
            EnsureInitializedDatabase();

            ClearAllTemplates();
#endif
        }
#if DEBUG
        /// <summary>
        /// Ensures the quest database is initialized with default templates if not already set.
        /// </summary>
        /// <returns>The initialized quest database.</returns>
        public RepeatableQuestDatabase EnsureInitializedDatabase()
        {
            _questDatabase ??= new RepeatableQuestDatabase
            {
                Samples = new List<SampleQuests>(),
                Templates = new RepeatableTemplates()
            };
            _questDatabase.Templates ??= new RepeatableTemplates();
            _questDatabase.Templates.Elimination ??= CreateQuestTemplate(QuestTypeEnum.Elimination);
            _questDatabase.Templates.Completion ??= CreateQuestTemplate(QuestTypeEnum.Completion);
            _questDatabase.Templates.Exploration ??= CreateQuestTemplate(QuestTypeEnum.Exploration);
            _questDatabase.Templates.Pickup ??= CreateQuestTemplate(QuestTypeEnum.PickUp);


            return _questDatabase;
        }
#endif
#if DEBUG
        /// <summary>
        /// Gets the current repeatable quest database instance.
        /// </summary>
        /// <returns>The quest database, or null if not set.</returns>
        public RepeatableQuestDatabase GetQuestDatabase() => _questDatabase;
        /// <summary>
        /// Clears all sample quests from the database.
        /// </summary>
        public void ClearAllQuests()
        {
            var db = EnsureInitializedDatabase(); 

            var count = db.Samples?.Count ?? 0;
            db.Samples?.Clear();

            if (count > 0 && Plugin.Config.Debug)
                _logger.Info($"[QuestFilterMod][ClearRepetableQuest] Removed {count} quests from Samples.");
        }
#endif
#if DEBUG
        /// <summary>
        /// Clears and replaces all repeatable quest templates with fresh placeholders.
        /// </summary>
        public void ClearAllTemplates()
        {
            _questDatabase ??= new RepeatableQuestDatabase();
            _questDatabase.Templates ??= new RepeatableTemplates();

            _questDatabase.Templates.Elimination = CreateQuestTemplate(QuestTypeEnum.Elimination);
            _questDatabase.Templates.Completion = CreateQuestTemplate(QuestTypeEnum.Completion);
            _questDatabase.Templates.Exploration = CreateQuestTemplate(QuestTypeEnum.Exploration);
            _questDatabase.Templates.Pickup = CreateQuestTemplate(QuestTypeEnum.PickUp);

            _questDatabase.Templates.ExtensionData?.Clear();

            if (Plugin.Config.Debug)
                _logger.Info("[QuestFilterMod][ClearRepetableQuest] Replaced all repeatable quest templates.");
        }
#endif
#if DEBUG
        /// <summary>
        /// Creates a placeholder quest template for the specified type.
        /// </summary>
        /// <param name="type">Quest type for the template.</param>
        /// <returns>A new RepeatableQuest with default placeholder values.</returns>
        private static RepeatableQuest CreateQuestTemplate(QuestTypeEnum type)
        {
            return new RepeatableQuest
            {
                Id = new MongoId(),
                Type = type,
                Name = $"Placeholder {type}",
                Description = "Placeholder",
                Location = "factory4_day",
                Image = "placeholder_icon.png",
                Side = "Usec",
                TraderId = "579dc57fd2720b3c368b45ee",
                Status = 0,
                Conditions = new QuestConditionTypes
                {
                    Started = new List<QuestCondition>(),
                    AvailableForFinish = new List<QuestCondition>(),
                    AvailableForStart = new List<QuestCondition>(),
                    Success = new List<QuestCondition>(),
                    Fail = new List<QuestCondition>()
                },
                ChangeCost = new List<ChangeCost>(),
                CanShowNotificationsInGame = false,
                Restartable = false,
                ChangeStandingCost = 0,
                SptRepatableGroupName = null,

#if DEBUG
                //Update SPT 5
#endif
                FailMessageText = $"quest_failed",
                IsKey = false,
                InstantComplete = false,
                StartedMessageText = $"quest_started",
                SuccessMessageText = $"quest_success",
                DeclinePlayerMessage = "",
                CompletePlayerMessage = "",
                ChangeQuestMessageText = $"quest_change",
                ProgressSource = "eft",
                GameModes = [],
                ArenaLocations = [],
                Note = "note",
                SecretQuest = false,
                RankingModes = []
            };
        }
#endif
    }
}