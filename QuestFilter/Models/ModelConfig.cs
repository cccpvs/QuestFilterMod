//ModelConfig.cs
//Config.json

using System.Text.Json.Serialization;

namespace QuestFilterMod.QuestFilter.Models;

public class LocationQuestConfig
{
    [JsonPropertyName("any")]
    [JsonPropertyOrder(0)]
    public int Any { get; set; } = 0;
    [JsonPropertyOrder(1)]
    public int Bigmap { get; set; } = 0;
    [JsonPropertyOrder(2)]
    public int Factory4Day { get; set; } = 0;
    [JsonPropertyOrder(3)]
    public int Factory4Night { get; set; } = 0;
    [JsonPropertyOrder(4)]
    public int Interchange { get; set; } = 0;
    [JsonPropertyOrder(5)]
    public int Laboratory { get; set; } = 0;
    [JsonPropertyOrder(6)]
    public int Lighthouse { get; set; } = 0;
    [JsonPropertyOrder(7)]
    public int RezervBase { get; set; } = 0;
    [JsonPropertyOrder(8)]
    public int Sandbox { get; set; } = 0;
    [JsonPropertyOrder(9)]
    public int SandboxHigh { get; set; } = 0;
    [JsonPropertyOrder(10)]
    public int Shoreline { get; set; } = 0;
    [JsonPropertyOrder(11)]
    public int TarkovStreets { get; set; } = 0;
    [JsonPropertyOrder(12)]
    public int Woods { get; set; } = 0;
    [JsonPropertyOrder(13)]
    public int Labyrinth { get; set; } = 0;
}


public class RandomBasicConfig
{
    [JsonPropertyName("count")]
    [JsonPropertyOrder(0)]
    public int Count { get; set; } = 5;
    [JsonPropertyName("location")]
    [JsonPropertyOrder(1)]
    public LocationQuestConfig Location { get; set; } = new();
}

public class GenerateRandomQuestsConfig
{
    [JsonPropertyName("enable")]
    [JsonPropertyOrder(0)]
    public bool Enable { get; set; } = false;
    [JsonPropertyName("count")]
    [JsonPropertyOrder(1)]
    public int Count { get; set; } = 3;
}

public class QuestFilterLinkedQuest
{
    [JsonPropertyOrder(0)]
    public bool Enable { get; set; } = false;
    [JsonPropertyOrder(1)]
    public int[] StartQuest { get; set; } = [1, 3];
    [JsonPropertyOrder(2)]
    public int[] QuestFinish { get; set; } = [2, 4];
}


public class QuestFilterModifyBaseQuest
{
    [JsonPropertyOrder(0)]
    public bool Enabled { get; set; } = false;
    [JsonPropertyOrder(1)]
    public string[] Type { get; set; } = [];
    [JsonPropertyOrder(2)]
    public int[] CountCond { get; set; } = [1, 3];
}

public class SkipQuestConfig
{
    [JsonPropertyOrder(0)]
    public string[] Traider { get; set; } = [];
    [JsonPropertyOrder(1)]
    public string[] Types { get; set; } = [];
}


public class ModelConfig
{
    [JsonPropertyOrder(0)]
    public bool Enabled { get; set; } = true;
    [JsonPropertyOrder(1)]
    public string[] TargetTraderIds { get; set; } = [];
    [JsonPropertyOrder(2)]
    public bool ExcludeArenaQuests { get; set; } = true;
    [JsonPropertyOrder(3)]
    public bool Debug { get; set; } = true;
    [JsonPropertyOrder(4)]
    public bool CleanDroppedItems { get; set; } = true;
    [JsonPropertyOrder(5)]
    public string[] QuestTypes { get; set; } = [];
    [JsonPropertyOrder(6)]
    public QuestFilterLinkedQuest LinkedQuest { get; set; } = null;
    [JsonPropertyOrder(7)]
    public QuestFilterModifyBaseQuest ModifyBaseQuest { get; set; } = null;
    [JsonPropertyOrder(8)]
    public SkipQuestConfig SkipQuest { get; set; } = new();
    [JsonPropertyOrder(9)]
    public bool RemoveStandartQuests { get; set; } = false;
    [JsonPropertyOrder(10)]
    public bool RemoveStartConditionsQuest { get; set; } = false;
    [JsonPropertyOrder(11)]
    public string[] RemoveFinishConditionTypes { get; set; } = [];
    [JsonPropertyOrder(12)]
    public bool RemoveRepeatableQuests { get; set; } = false;
    [JsonPropertyOrder(13)]
    public GenerateRandomQuestsConfig GenerateRandomQuests { get; set; } = new();
    [JsonPropertyOrder(14)]
    public RandomBasicConfig RandomBasic { get; set; } = new();
}