//ModelConfig.cs

using System.Text.Json.Serialization;

namespace QuestFilterMod.RandomQuests.Models
{
    /// <summary>
    /// Configuration for a specific location with its target zones.
    /// </summary>
    public class LocationConfig
    {
        public string Id { get; set; } = "";
        /// <summary>
        /// List of target zone IDs for this location.
        /// </summary>
        public List<string> Targets { get; set; } = new();
    }
    /// <summary>
    /// Default quest appearance settings (e.g., icon image path).
    /// </summary>
    public class DefaultQuestConfig
    {
        /// <summary>
        /// Path to the quest icon image.
        /// </summary>
        public string Image { get; set; } = "";
    }
    /// <summary>
    /// Configuration for experience rewards with min/max/step values.
    /// </summary>
    public class ExperienceRange
    {
        /// <summary>
        /// If true, uses unknown/random experience values.
        /// </summary>
        public bool Unknown { get; set; } = false;
        /// <summary>
        /// Minimum experience reward.
        /// </summary>
        public int Min { get; set; } = 1000;
        /// <summary>
        /// Maximum experience reward.
        /// </summary>
        public int Max { get; set; } = 5000;
        /// <summary>
        /// Step increment for experience values.
        /// </summary>
        public int Step { get; set; } = 100;
    }
    /// <summary>
    /// Configuration for money rewards with currency type and amount range.
    /// </summary>
    public class MoneyRewardConfig
    {
        /// <summary>
        /// Whether money rewards are enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;
        /// <summary>
        /// Item template ID for the currency (default: rouble).
        /// </summary>
        public string Tpl { get; set; } = "5449016a4bdc2d6f028b456f";
        /// <summary>
        /// Minimum amount.
        /// </summary>
        public int Min { get; set; } = 50000;
        /// <summary>
        /// Maximum amount.
        /// </summary>
        public int Max { get; set; } = 100000;
        /// <summary>
        /// Step increment for amount values.
        /// </summary>
        public int Step { get; set; } = 10000;
    }
    /// <summary>
    /// Configuration for item rewards with count, price, and parent weight filters.
    /// </summary>
    public class RewardItemsConfig
    {
        /// <summary>
        /// Whether item rewards are enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;
        /// <summary>
        /// If true, uses unknown/random item values.
        /// </summary>
        public bool Unknown { get; set; } = false;
        /// <summary>
        /// Range for the number of items to reward.
        /// </summary>
        public CountRange Count { get; set; } = new();
        /// <summary>
        /// Price range filter for eligible items.
        /// </summary>
        public PriceRange PriceRange { get; set; } = new();
        /// <summary>
        /// Parent category weights for item selection.
        /// </summary>
        [JsonPropertyName("Parents")]
        public ParentWeight[] Parents { get; set; } = Array.Empty<ParentWeight>();
    }
    /// <summary>
    /// Parent category weight for item selection.
    /// </summary>
    public class ParentWeight
    {
        /// <summary>
        /// Parent category ID.
        /// </summary>
        [JsonPropertyName("Id")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Weight for this parent category (higher = more likely to be selected).
        /// </summary>
        [JsonPropertyName("Weight")]
        public int Weight { get; set; } = 1;

        /// <summary>
        /// Optional comment describing this parent category.
        /// </summary>
        [JsonPropertyName("Comment")]
        public string Comment { get; set; } = "";
    }
    /// <summary>
    /// Price range filter for item rewards.
    /// </summary>
    public class PriceRange
    {
        /// <summary>
        /// Minimum item price.
        /// </summary>
        [JsonPropertyName("Min")]
        public int Min { get; set; } = 10000;
        /// <summary>
        /// Maximum item price.
        /// </summary>
        [JsonPropertyName("Max")]
        public int Max { get; set; } = 100000;
    }


    /// <summary>
    /// Configuration for skill rewards.
    /// </summary>
    public class SkillReward
    {
        /// <summary>
        /// Whether skill rewards are enabled.
        /// </summary>
        public bool Enabled { get; set; } = false;
        /// <summary>
        /// If true, uses unknown/random skill values.
        /// </summary>
        public bool Unknown { get; set; } = false;
        /// <summary>
        /// Number of skills to reward.
        /// </summary>
        public int Count { get; set; } = 1;
        /// <summary>
        /// Skill value to award.
        /// </summary>
        public int Value { get; set; } = 100;
        /// <summary>
        /// Array of skill IDs to reward.
        /// </summary>
        public string[] Skill { get; set; } = [];
    }

    /// <summary>
    /// Configuration for trader standing rewards.
    /// </summary>
    public class TraderStandingRewardConfig
    {
        /// <summary>
        /// Whether trader standing rewards are enabled.
        /// </summary>
        public bool Enabled { get; set; } = false;
        /// <summary>
        /// If true, uses unknown/random standing values.
        /// </summary>
        public bool Unknown { get; set; } = false;
        /// <summary>
        /// Minimum standing change.
        /// </summary>
        public float Min { get; set; } = 0.01f;
        /// <summary>
        /// Maximum standing change.
        /// </summary>
        public float Max { get; set; } = 0.03f;
    }

    /// <summary>
    /// Range configuration for integer values.
    /// </summary>
    public class CountRange
    {
        /// <summary>
        /// Minimum value.
        /// </summary>
        public int Min { get; set; } = 1;
        /// <summary>
        /// Maximum value.
        /// </summary>
        public int Max { get; set; } = 3;
    }

 
    /// <summary>
    /// Configuration for quest generation types and allowed locations.
    /// </summary>
    public class QuestGenerationConfig
    {
        /// <summary>
        /// Flags controlling which quest types are enabled.
        /// </summary>
        public QuestTypeFlags Types { get; set; } = new();
        /// <summary>
        /// Dictionary of allowed locations (key: location name, value: enabled).
        /// </summary>
        public Dictionary<string, bool> AllowedLocations { get; set; } = new();
    }

    /// <summary>
    /// Flags controlling which random quest types are enabled.
    /// </summary>
    public class QuestTypeFlags
    {
        /// <summary>
        /// Enable exploration quests.
        /// </summary>
        public bool Exploration { get; set; } = true;
        /// <summary>
        /// Enable delivery quests.
        /// </summary>
        public bool Delivery { get; set; } = true;
        /// <summary>
        /// Enable beacon quests.
        /// </summary>
        public bool Beacon { get; set; } = true;
        /// <summary>
        /// Enable kill quests.
        /// </summary>
        public bool Kills { get; set; } = true;
        /// <summary>
        /// Enable transfer quests.
        /// </summary>
        public bool Transfer { get; set; } = true;
        /// <summary>
        /// Enable combo quests (multi-type).
        /// </summary>
        public bool Combo { get; set; } = false;
    }

    /// <summary>
    /// Configuration for exploration quests including survival requirements and target locations.
    /// </summary>
    public class ExplorationQuestConfig
    {
        /// <summary>
        /// If true, requires the player to survive the raid to complete the quest.
        /// </summary>
        public bool Survive { get; set; } = true;
        /// <summary>
        /// Dictionary of locations with their target zones.
        /// </summary>
        public Dictionary<string, LocationConfig> Locations { get; set; } = new();
    }

    /// <summary>
    /// Base configuration for deploy quests (Delivery and Beacon).
    /// </summary>
    public class DeployQuestBaseConfig
    {
        /// <summary>
        /// If true, rewards the deployed item at quest start.
        /// </summary>
        [JsonPropertyOrder(0)]
        public bool StartItem { get; set; } = true;
        /// <summary>
        /// Time limit for planting the item (in seconds).
        /// </summary>
        [JsonPropertyOrder(1)]
        public int PlantTime { get; set; } = 30000;
        /// <summary>
        /// Dictionary of locations with their target deployment zones.
        /// </summary>
        [JsonPropertyOrder(3)]
        public Dictionary<string, LocationConfig> Locations { get; set; } = new();
    }
    /// <summary>
    /// Configuration for deploy quests with item templates.
    /// </summary>
    public class DeployQuestConfig : DeployQuestBaseConfig
    {
        /// <summary>
        /// List of item templates that can be deployed.
        /// </summary>
        [JsonPropertyOrder(2)]
        public List<string> ItemPlant { get; set; } = new();
    }
    /// <summary>
    /// Configuration for kill quests including target types, time windows, and weapon restrictions.
    /// </summary>
    public class KillQuestConfig
    {
        /// <summary>
        /// Minimum number of kills required.
        /// </summary>
        public int MinKills { get; set; } = 5;
        /// <summary>
        /// Maximum number of kills required.
        /// </summary>
        public int MaxKills { get; set; } = 15;
        /// <summary>
        /// Array of target types (e.g., "Any", "Usec", "Bear", "Savage", boss names).
        /// </summary>
        public string[] Target { get; set; } = ["Any"];
        /// <summary>
        /// Time of day constraints for kills.
        /// </summary>
        public TimeOfDayConfig TimeDay { get; set; } = new();
        /// <summary>
        /// Weapon restrictions and reward settings.
        /// </summary>
        public WeaponsConfig Weapons { get; set; } = new();
    }

    /// <summary>
    /// Configuration for time of day constraints.
    /// </summary>
    public class TimeOfDayConfig
    {
        /// <summary>
        /// Whether time of day restrictions are enabled.
        /// </summary>
        public bool Enable { get; set; } = false;
        /// <summary>
        /// [StartHour, EndHour] — if [0, 0], uses random start.
        /// </summary>
        public int[] Minimal { get; set; } = [0, 0];
        /// <summary>
        /// Interval in hours for random time window generation.
        /// </summary>
        public int Interval { get; set; } = 4;    
    }
    /// <summary>
    /// Configuration for weapon restrictions and rewards.
    /// </summary>
    public class WeaponsConfig
    {
        /// <summary>
        /// Whether weapon restrictions are enabled.
        /// </summary>
        public bool Enable { get; set; } = false;
        /// <summary>
        /// List of allowed weapon template IDs.
        /// </summary>
        public List<string> Ids { get; set; } = new();
        /// <summary>
        /// If true, rewards the weapon at quest start.
        /// </summary>
        public bool Started { get; set; } = false;
    }

    /// <summary>
    /// Configuration for transfer (handover) quests.
    /// </summary>
    public class TransferQuestConfig
    {
        /// <summary>
        /// [MinCount, MaxCount] — number of items to transfer.
        /// </summary>
        [JsonPropertyOrder(0)]
        public int[] ItemCount { get; set; } = [1, 5];
        /// <summary>
        /// [MinConditions, MaxConditions] — number of transfer conditions.
        /// </summary>
        [JsonPropertyOrder(1)]
        public int[] Condition { get; set; } = [1, 5];
        /// <summary>
        /// List of item template IDs that can be transferred.
        /// </summary>
        [JsonPropertyOrder(2)]
        public List<string> ItemIds { get; set; } = new();
    }

    /// <summary>
    /// Configuration for combo quests (multi-type with multiple conditions).
    /// </summary>
    public class ComboQuestConfig
    {
        /// <summary>
        /// Array of condition types to combine (e.g., "Exploration", "Kills").
        /// </summary>
        [JsonPropertyOrder(0)]
        public string[] Type { get; set; } = ["Exploration", "Kills"];
        /// <summary>
        /// [MinConditions, MaxConditions] — number of conditions in the combo.
        /// </summary>
        [JsonPropertyOrder(1)]
        public int[] Conditions { get; set; } = [2, 4];
        /// <summary>
        /// If true, fixes the quest to a specific location.
        /// </summary>
        [JsonPropertyOrder(2)]
        public bool Location { get; set; } = true;
        /// <summary>
        /// Multiplier for money reward (e.g., 2 = double money for combo quests with multiple tasks).
        /// </summary>
        [JsonPropertyOrder(3)]
        public int MoneyMult { get; set; } = 1;
    }

    /// <summary>
    /// Configuration for a single quest zone with location, target, and weight.
    /// </summary>
    public class ZoneConfig
    {
        /// <summary>
        /// Location ID for this zone.
        /// </summary>
        public string Location { get; set; } = "";
        /// <summary>
        /// Target zone identifier.
        /// </summary>
        public string Target { get; set; } = "";
        /// <summary>
        /// Weight for selection probability (higher = more likely).
        /// </summary>
        public int Weight { get; set; } = 1;
    }
    /// <summary>
    /// Main configuration class for random quest generation, containing all sub-configurations.
    /// </summary>
    public class QuestConfig
    {
        /// <summary>
        /// Quest generation type flags and allowed locations.
        /// </summary>
        [JsonPropertyOrder(0)]
        public QuestGenerationConfig QuestGeneration { get; set; } = new();
        /// <summary>
        /// Exploration quest settings.
        /// </summary>
        [JsonPropertyOrder(1)]
        public ExplorationQuestConfig ExplorationQuest { get; set; } = new();
        /// <summary>
        /// Delivery quest configuration.
        /// </summary>
        [JsonPropertyOrder(2)]
        public DeployQuestConfig DeliveryQuest { get; set; } = new();
        /// <summary>
        /// Beacon quest configuration.
        /// </summary>
        [JsonPropertyOrder(3)]
        public DeployQuestConfig BeaconQuest { get; set; } = new();
        /// <summary>
        /// Kill quest configuration.
        /// </summary>
        [JsonPropertyOrder(4)]
        public KillQuestConfig KillQuest { get; set; } = new();
        /// <summary>
        /// Transfer quest configuration.
        /// </summary>
        [JsonPropertyOrder(5)]
        public TransferQuestConfig TransferQuest { get; set; } = new();
        /// <summary>
        /// Combo quest configuration.
        /// </summary>
        [JsonPropertyOrder(6)]
        public ComboQuestConfig ComboQuest { get; set; } = new();
        /// <summary>
        /// Money reward configuration.
        /// </summary>
        [JsonPropertyOrder(7)]
        public MoneyRewardConfig RewardMoney { get; set; } = new();
        /// <summary>
        /// Item reward configuration.
        /// </summary>
        [JsonPropertyOrder(8)]
        public RewardItemsConfig RewardItems { get; set; } = new();
        /// <summary>
        /// Default quest appearance settings.
        /// </summary>
        [JsonPropertyOrder(9)]
        public DefaultQuestConfig DefaultQuest { get; set; } = new();
        /// <summary>
        /// Trader standing reward configuration.
        /// </summary>
        [JsonPropertyOrder(10)]
        public TraderStandingRewardConfig RewardTraderStanding { get; set; } = new();
        /// <summary>
        /// Experience reward range configuration.
        /// </summary>
        [JsonPropertyOrder(11)]
        public ExperienceRange ExperienceRewardRange { get; set; } = new();
        /// <summary>
        /// Skill reward configuration.
        /// </summary>
        [JsonPropertyOrder(12)]
        public SkillReward RewardSkills { get; set; } = new();
        /// <summary>
        /// List of allowed trader IDs for quest assignment.
        /// </summary>
        [JsonPropertyOrder(13)]
        public List<string> TraderIds { get; set; } = new();
    }
}