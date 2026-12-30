// FilterService.cs

using QuestFilterMod.QuestFilter.Models;
using QuestFilterMod.RandomQuests;
using QuestFilterMod.RandomQuests.Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace QuestFilterMod.QuestFilter;


public partial class FilterService
{
    private readonly ISptLogger<Plugin> _logger;
    private readonly TemplateTable _templateTable;
    private readonly Generator _randomQuestGenerator;
    private readonly CustomQuestService _customQuestService;
    private readonly HashSet<MongoId> _randomQuestIds = new();

    private QuestConfig ConfigRandom => _randomQuestGenerator?.ConfigRandom;
    /// <summary>
    /// Service for accessing location data (maps, triggers, etc.).
    /// </summary>
    private readonly LocationTable _locationTable;
    /// <summary>
    /// Service for accessing localized strings for items and other game data.
    /// </summary>
    private readonly LocaleTable _localeTable;

    private bool _hasAppliedFilters = false;
    private readonly System.Random _random = new();

    int filter_Deleted = 0;
    int filter_Filter = 0;
    int filter_Random = 0;
    int filter_Reward = 0;
    int filter_Trader = 0;
    int filter_DelStart = 0;
    int filter_DelFinish = 0;
    int filter_Modify = 0;
    int filter_Linked = 0;
    int filter_skip = 0;


    public FilterService(
        ISptLogger<Plugin> logger,
        TemplateTable templateTable,
        Generator randomQuestGenerator,
        CustomQuestService customQuestService,
        LocationTable locationTable,
        LocaleTable localeTable)
    {
        _logger = logger;
        _templateTable = templateTable;
        _randomQuestGenerator = randomQuestGenerator;
        _customQuestService = customQuestService;
        _locationTable = locationTable;
        _localeTable = localeTable;
    }

    /// <summary>
    /// Applies quest filtering, selection, generation, and modification logic to the in-memory quest database.
    /// The operation is **idempotent**: filters are applied only once per server session.
    /// All changes are made directly to the quest collection returned by <see cref="DatabaseService.GetQuests"/>.
    /// </summary>
    /// <param name="Config">Configuration object that defines filtering rules, selection constraints, and feature flags (e.g., random quest generation, linked quest chains, base quest modifications).</param>
    /// 
    /// <remarks>
    /// <para>
    /// This method executes the following high-level pipeline:
    /// </para>
    /// <list type="number">
    /// <item><description>Filters out quests not matching the configured <see cref="ModelConfig.QuestTypes"/> or excluded by <see cref="ModelConfig.SkipQuest"/> rules.</description></item>
    /// <item><description>Selects a subset of quests according to per-location quotas and global count limits (see <see cref="SelectQuests"/>).</description></item>
    /// <item><description>If <see cref="ModelConfig.RemoveStandartQuests"/> is enabled, removes *all* quests *not* in the selected pool from the database.</description></item>
    /// <item><description>Applies in-place modifications (e.g., rewards, location overrides) to selected quests, if configured via <see cref="ModelConfig.ModifyBaseQuest"/>.</description></item>
    /// <item><description>Generates new random quests (via <see cref="Generator.GenerateSingleQuest"/>) up to <see cref="ModelConfig.GenerateRandomQuests.Count"/>, merging them into both the database and the active quest pool.</description></item>
    /// <item><description>If <see cref="ModelConfig.LinkedQuest.Enable"/> is true, constructs a multi-stage branching quest chain and links its stages together.</description></item>
    /// <item><description>Ensures all selected/generated quests are registered in the quest database, even if they were previously removed or not present.</description></item>
    /// </list>
    /// 
    /// <para>
    /// <strong>Key behaviors & guarantees:</strong>
    /// </para>
    /// <list type="bullet">
    /// <item><description><strong>One-time only:</strong> If called multiple times within the same session, subsequent invocations are no-ops (unless the filter state is reset).</description></item>
    /// <item><description><strong>Non-destructive to skipped quests:</strong> Quests excluded by <see cref="ModelConfig.SkipQuest"/> are *not* removed from the DB — they are preserved and re-added at the end.</description></item>
    /// <item><description><strong>Random quest IDs are tracked:</strong> Generated quests' IDs are stored in <see cref="_randomQuestIds"/> for potential future validation or analytics.</description></item>
    /// <item><description><strong>Safe fallbacks:</strong> Missing or malformed location IDs are handled gracefully with fallbacks and debug logging (see <see cref="GetNormalizedLocationKey"/>).</description></item>
    /// <item><description><strong>Debug-first:</strong> When <see cref="Plugin.Config.Debug"/> is enabled, emits detailed logs per filtering step (e.g., "Picked 3 quests from group 'factory_day'").</description></item>
    /// </list>
    /// 
    /// <para>
    /// <strong>Side effects:</strong>
    /// </para>
    /// <list type="bullet">
    /// <item><description>Modifies the <em>in-memory</em> quest dictionary obtained from <see cref="DatabaseService.GetQuests"/>.</description></item>
    /// <item><description>Updates internal counters for filtering statistics (<see cref="filter_Deleted"/>, <see cref="filter_Filter"/>, <see cref="filter_Random"/>, etc.).</description></item>
    /// <item><description>Logs summary metrics (total quests, deleted, random, skipped, etc.) to the SPTARKOV logger.</description></item>
    /// </list>
    /// </remarks>
    /// 
    /// <example>
    /// <code>
    /// // Example workflow:
    /// // 1. Load all quests → 500 quests
    /// // 2. Filter by type & skip rules → 420 quests remain
    /// // 3. Select 30 quests (e.g., 10 for "factory_day", 5 for "any", + 15 random)
    /// // 4. Remove 400 unselected standard quests (if RemoveStandartQuests=true)
    /// // 5. Modify selected quests' rewards (e.g., increase $ prize)
    /// // 6. Generate 5 additional random quests → 35 total in pool
    /// // 7. Link quest 123 → 456 → 789 as a chain
    /// // 8. Final DB: all selected + generated quests, plus preserved skipped quests
    /// </code>
    /// </example>
    public void ApplyFilters(ModelConfig Config)
    {

        if (_hasAppliedFilters)
        {
            if (Plugin.Config.Debug)
                _logger.Info("[QuestFilterMod][FilterService] Filters have already been applied. We skip reprocessing.");
            return;
        }
        _hasAppliedFilters = true;

        if (!Config.Enabled) return;

        _randomQuestIds.Clear();

        var quests = _templateTable.Quests;
        if (quests == null || quests.Count == 0)
        {
            if (Plugin.Config.Debug)
                _logger.Info("[QuestFilterMod][FilterService] There are no quests in the database.");
            return;
        }
        var random = new Random();

        var allowedTypes = GetAllowedTypes(Config);

        var skippedQuests = new List<Quest>();
        var filteredQuests = new List<Quest>();
        var arenaQuestIds = new List<MongoId>();

        var shouldCheckSkip = Config.SkipQuest != null &&
                              (Config.SkipQuest.Traider.Any() || Config.SkipQuest.Types.Any());

        foreach (var q in quests.Values)
        {
            // Сначала проверяем арены — они могут иметь любой тип
            if (ShouldExcludeByProgressSource(q, Config))
            {
                arenaQuestIds.Add(q.Id);
#if DEBUG
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][FilterService] ✅ ArenaQuest: '{q.Name}' ProgressSource='{q.ProgressSource}'");
#endif
                continue;
            }

            if (!allowedTypes.Contains(q.Type))
            {
#if DEBUG
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][FilterService] ❌ Quest '{q.Name}' type='{q.Type}' NOT in allowedTypes — skipped");
#endif
                continue;
            }


            if (shouldCheckSkip && ShouldSkipQuest(q, Config.SkipQuest))
                skippedQuests.Add(q);
            else
                filteredQuests.Add(q);
        }

        filter_skip = shouldCheckSkip ? skippedQuests.Count : 0;

        if (Plugin.Config.Debug && skippedQuests.Count > 0)
            _logger.Info($"[QuestFilterMod][FilterService] ✅ Excluded {skippedQuests.Count} quests from filtering (SkipQuest rules).");

        // Удаляем арены сразу, если ExcludeArenaQuests = true — всегда, независимо от настроек
        if (Config.ExcludeArenaQuests && arenaQuestIds.Count > 0)
        {
            var arenaIds = new HashSet<MongoId>(arenaQuestIds);
            foreach (var id in arenaIds)
            {
                if (quests.ContainsKey(id))
                    quests.Remove(id);
            }
            filter_Deleted += arenaIds.Count;
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestFilterMod][FilterService] Removed {arenaIds.Count} arena quests from DB (ExcludeArenaQuests = true)");
        }

        var OriginalQuestList = SelectQuests(filteredQuests, Config, random);

        // Проверяем, активен ли RandomBasic (count > 0 или хотя бы одна локация > 0)
        // Но только если QuestTypes не пустой — иначе нет базы для выбора
        var locationProps = Config.RandomBasic.Location.GetType().GetProperties();
        bool hasLocationFilters = locationProps
            .Select(p => p.GetValue(Config.RandomBasic.Location))
            .Any(v => v is int count && count > 0);
        bool isRandomBasicActive = hasLocationFilters || Config.RandomBasic.Count > 0;

        // Если QuestTypes пустой — RandomBasic не применяется, нет квестов для выбора
        if (isRandomBasicActive && (Config.QuestTypes == null || Config.QuestTypes.Length == 0))
        {
            isRandomBasicActive = false;
            if (Plugin.Config.Debug)
                _logger.Info("[QuestFilterMod][FilterService] QuestTypes is empty — RandomBasic is skipped");
        }

        if (isRandomBasicActive)
        {
            // RandomBasic активен — фильтруем и удаляем все квесты, не попавшие в выборку,
            // независимо от значения RemoveStandartQuests
            // Арены уже удалены выше (строки 187-199), их не нужно учитывать повторно
            var selectedIds = OriginalQuestList.Select(q => q.Id).ToHashSet();
            var skippedIds = skippedQuests.Select(q => q.Id).ToHashSet();

            var toRemoveIds = quests.Keys
                    .Where(id => !selectedIds.Contains(id) && !skippedIds.Contains(id))
                    .ToHashSet();

            if (toRemoveIds.Count > 0)
            {
                foreach (var id in toRemoveIds)
                    quests.Remove(id);

                filter_Deleted += toRemoveIds.Count;
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][FilterService] Removed {toRemoveIds.Count} quests from DB (RandomBasic filter applied)");
            }
        }
        else if (Config.RemoveStandartQuests)
        {
            // RemoveStandartQuests = true, RandomBasic не задан
            // Удаляем все квесты, не прошедшие фильтрацию по типам
            // Арены уже удалены выше, их не нужно учитывать повторно
            var filteredIds = filteredQuests.Select(q => q.Id).ToHashSet();
            var skippedIds = skippedQuests.Select(q => q.Id).ToHashSet();

            var toRemoveIds = quests.Keys
                    .Where(id => !filteredIds.Contains(id) && !skippedIds.Contains(id))
                    .ToHashSet();

            if (toRemoveIds.Count > 0)
            {
                foreach (var id in toRemoveIds)
                    quests.Remove(id);

                filter_Deleted += toRemoveIds.Count;
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][FilterService] Removed {toRemoveIds.Count} quests from DB (RemoveStandartQuests, RandomBasic inactive)");
            }
        }
        else
        {
            // RemoveStandartQuests = false и RandomBasic не задан
            // Стандартные квесты сохраняются, арены уже удалены выше (строки 187-199)
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestFilterMod][FilterService] RemoveStandartQuests = false, RandomBasic inactive → all standard quests preserved");
        }
        if (Config.ModifyBaseQuest.Enabled == true && OriginalQuestList.Count > 0)
        {
            _logger.Warning($"Modification of basic quests [{OriginalQuestList.Count}]. Wait...");
            _logger.Warning($"-----------------------------------------------------------------------------");
        }


        if (OriginalQuestList.Any())
            ModifyQuests(OriginalQuestList, Config, random);

        if (Config.GenerateRandomQuests.Enable && Config.GenerateRandomQuests.Count > 0)
        {

            _logger.Warning($"Generating Random Quest [{Config.GenerateRandomQuests.Count}]. Wait...");
            _logger.Warning($"-----------------------------------------------------------------------------");
            _randomQuestGenerator.ResetTracker();

            var generatedCount = 0;
            var generatedQuests = new List<Quest>();

            for (int i = 0; i < Config.GenerateRandomQuests.Count; i++)
            {
                var randomQuest = _randomQuestGenerator.GenerateSingleQuest();

                if (_randomQuestGenerator.HasExhaustedAllOptions)
                {
                    if (Plugin.Config.Debug)
                        _logger.Info("[QuestFilterMod][FilterService] 🛑 Quest generator exhausted all options — stopping further attempts.");
                    break;
                }

                if (randomQuest != null)
                {
                    generatedQuests.Add(randomQuest);
                    generatedCount++;

                    if (!quests.ContainsKey(randomQuest.Id))
                    {
                        quests[randomQuest.Id] = randomQuest;
                    }

                    _randomQuestIds.Add(randomQuest.Id);

                    if (Plugin.Config.Debug)
                    {
                        var locationName = Location.TryGetPascalName(randomQuest.Location, out var pascalName)
                        ? pascalName.ToLowerInvariant()
                        : "unknown";
                        
                        if (locationName == "unknown")
                        {
                            _logger.Warning($"[QuestFilterMod][FilterService] ⚠️ Quest '{randomQuest.Name}' has Location='{randomQuest.Location}' but NOT found in IdToPascalName!");
                            _logger.Warning($"[QuestFilterMod][FilterService]   Total locations in map: {Location.IdToPascalName.Count}");
                        }
                        
                        _logger.Success($"[QuestFilterMod][FilterService] Quest generated: '{randomQuest.Name}' (ID: {randomQuest.Id}, location: {locationName})");
                    }
                }

            }
            OriginalQuestList.AddRange(generatedQuests);
            filter_Random = generatedCount;
#if DEBUG
            /*if (Plugin.Config.Debug)
                _logger.Success($"[QuestFilterMod][FilterService] Done: Generated {generatedCount} random quests.");*/
#endif
        }

        if (Config.LinkedQuest.Enable == true)
        {
            _logger.Warning($"Linked Quest [{OriginalQuestList.Count}]. Wait...");
            _logger.Warning($"-----------------------------------------------------------------------------");
            var (startQuest, finishMin, finishMax) = ResolveRandomLinkedQuest(Config.LinkedQuest);
            ApplyBranchingQuestChain(OriginalQuestList, quests, Config, startQuest, finishMin, finishMax);
            //_logger.Warning($"selectedQuests={selectedQuests.Count}, quests={quests.Count}");
        }

        filter_Filter = OriginalQuestList.Count;


        _logger.Warning($"{"AllBase",-7}|{"Deleted",-7}|{"Traider",-7}|{"Start",-7}|{"Finish",-7}|{"Modify",-7}|{"Linked",-7}|{"Random",-7}|{"Filter",-7}|{"Skip",-7}");
        _logger.Warning($"-----------------------------------------------------------------------------");
        _logger.Warning($"{quests.Count,-7}|{filter_Deleted,-7}|{filter_Trader,-7}|{filter_DelStart,-7}|{filter_DelFinish,-7}|{filter_Modify,-7}|{filter_Linked,-7}|{filter_Random,-7}|{filter_Filter,-7}|{filter_skip,-7}");


        foreach (var q in skippedQuests)
        {
            if (!quests.ContainsKey(q.Id))
                quests[q.Id] = q;
        }


        var tables = _templateTable;
        foreach (var quest in OriginalQuestList)
        {
            if (quest.Rewards == null)
                quest.Rewards = new Dictionary<string, List<Reward>>();

            foreach (var status in new[] { "Started", "Success", "Fail" })
            {
                if (!quest.Rewards.ContainsKey(status))
                    quest.Rewards[status] = new List<Reward>();
            }

            //if (!quests.ContainsKey(quest.Id))
                quests[quest.Id] = quest;
        }
    }

    /// <summary>
    /// Returns the set of quest types that are allowed based on configuration, parsed and validated as QuestTypeEnum.
    /// </summary>
    /// <param name="config">Configuration containing list of allowed quest type names.</param>
    /// <returns>HashSet of valid QuestTypeEnum values.</returns>

    private HashSet<QuestTypeEnum> GetAllowedTypes(ModelConfig config)
    {
        return config.QuestTypes
            .Select(type => Enum.TryParse<QuestTypeEnum>(type, true, out var val) ? val : (QuestTypeEnum?)null)
            .Where(t => t.HasValue)
            .Select(t => t.GetValueOrDefault())
            .ToHashSet();
    }

    /// <summary>
    /// Selects a subset of quests according to location-based and global count constraints.
    /// Groups quests by normalized location (including special "any"), applies per-location quotas, and fills remaining slots randomly if needed.
    /// </summary>
    /// <param name="allQuests">List of all eligible quests (filtered by type and progress source).</param>
    /// <param name="Config">Configuration object specifying quest selection rules (count, location quotas).</param>
    /// <param name="random">Random instance used for shuffling.</param>
    /// <returns>List of selected quests, including base and optionally random quests.</returns>

    private List<Quest> SelectQuests(List<Quest> allQuests, ModelConfig Config, Random random)
    {
        var selected = new List<Quest>();

        var tables = _templateTable.Quests;
        var locationDict = _locationTable?.GetDictionary()
            ?? throw new InvalidOperationException("Failed to load location data. Check your database service.");


        var normalizedLocationKeyMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var kvp in locationDict)
        {
            var pascalName = kvp.Key;
            var normalized = pascalName.ToLowerInvariant();

            normalizedLocationKeyMap[pascalName] = normalized;
            normalizedLocationKeyMap[normalized] = normalized;

            var mappedKey = _locationTable.GetMappedKey(pascalName);
            if (!string.IsNullOrEmpty(mappedKey) && !normalizedLocationKeyMap.ContainsKey(mappedKey))
            {
                normalizedLocationKeyMap[mappedKey.ToLowerInvariant()] = normalized;
            }
        }

        normalizedLocationKeyMap["any"] = "any";


        var grouped = allQuests
            .GroupBy(q =>
            {
                if (string.IsNullOrWhiteSpace(q.Location))
                    return "unknown";

                var normalized = GetNormalizedLocationKey(q.Location);
                if (!string.IsNullOrEmpty(normalized))
                    return normalized;


                if (string.Equals(q.Location, "any", StringComparison.OrdinalIgnoreCase))
                    return "any";

                return "unknown";
            })
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var locationProps = Config.RandomBasic.Location.GetType().GetProperties();
        bool hasLocationFilters = locationProps
            .Select(p => p.GetValue(Config.RandomBasic.Location))
            .Any(v => v is int count && count > 0);

        if (!hasLocationFilters && Config.RandomBasic.Count == 0)
        {
            if (Config.GenerateRandomQuests.Enable && Config.GenerateRandomQuests.Count > 0)
            {
                if (Config.Debug)
                    _logger.Info("[QuestFilterMod][FilterService] Random quests + standard quests mode: both types will be included");

                return new List<Quest>(allQuests);
            }

            if (Config.Debug)
                _logger.Info($"[QuestFilterMod][FilterService] 'All quests' mode: left {allQuests.Count} quests by type");

            return new List<Quest>(allQuests);
        }

        foreach (var prop in locationProps)
        {
            var value = prop.GetValue(Config.RandomBasic.Location);
            if (value is not int count || count <= 0) continue;

            string locationKey = prop.Name.ToLowerInvariant();
            AddFromGroup(grouped, locationKey, count, selected, random, Config.Debug);
        }

        if (Config.RandomBasic.Count > 0 && selected.Count < Config.RandomBasic.Count)
        {
            var remaining = Config.RandomBasic.Count - selected.Count;
            var alreadySelectedIds = selected.Select(q => q.Id).ToHashSet();
            // Исключаем "unknown" квесты — у них не найдена локация
            var available = allQuests
                .Where(q => !alreadySelectedIds.Contains(q.Id) && !q.Location.Equals("unknown", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var extra = available.OrderBy(_ => random.Next()).Take(remaining).ToList();
            selected.AddRange(extra);

            if (Config.Debug)
                _logger.Info($"[QuestFilterMod][FilterService] Added {extra.Count} quests to achieve total={Config.RandomBasic.Count}");

            // Предупреждение о неизвестных локациях
            if (grouped.TryGetValue("unknown", out var unknownList) && unknownList.Count > 0)
            {
                var unknownIds = unknownList.Select(q => $"{q.Id}('{q.Name}')").Take(10).ToList();
                var unknownMsg = string.Join(", ", unknownIds);
                if (unknownList.Count > 10)
                    unknownMsg += $", ... и ещё {unknownList.Count - 10}";
                _logger.Warning($"[QuestFilterMod][FilterService] ⚠️ {unknownList.Count} quests have unknown location (not selected): {unknownMsg}");
            }
        }
        return selected;
    }

    /// <summary>
    /// Normalizes a raw location ID into its canonical key using the new LocationTable.
    /// Handles aliases, mapped keys, and direct lookups against location database.
    /// </summary>
    /// <param name="locationId">Raw location identifier from quest.</param>
    /// <returns>Normalized location key (lowercase Pascal name), or null if not found.</returns>
    private string GetNormalizedLocationKey(string locationId)
    {
        if (string.Equals(locationId, "any", StringComparison.OrdinalIgnoreCase))
        {
            return "any";
        }

        var locationDict = _locationTable?.GetDictionary();

        if (locationDict == null || locationDict.Count == 0)
        {
            _logger.Error($"[QuestFilterMod][FilterService] ❌ Location dictionary is empty!");
            return null;
        }

        // 1. Try via standard SPT helper
        if (Location.TryGetPascalName(locationId, out var pascalName))
        {
            return pascalName.ToLowerInvariant();
        }

        // 2. Try via mapping from LocationTable
        var mappedKey = _locationTable.GetMappedKey(locationId);
        if (!string.IsNullOrEmpty(mappedKey))
        {
            // If mapping returned a PascalName, use it directly
            if (Location.TryGetPascalName(mappedKey, out var pascal2))
            {
                return pascal2.ToLowerInvariant();
            }
            // If mapping returned the ID itself, skip and do manual search
            if (mappedKey != locationId)
            {
                return mappedKey.ToLowerInvariant();
            }
        }

        // 3. Fallback: manual search by location ID in location objects
        foreach (var loc in locationDict)
        {
            var locObj = loc.Value;
            if (locObj?.Base == null) continue;

            // Check IdField (MongoId)
            if (locObj.Base.IdField.ToString() == locationId)
            {
                return loc.Key.ToLowerInvariant();
            }

            // Check Id property
            if (locObj.Base.Id == locationId)
            {
                return loc.Key.ToLowerInvariant();
            }
        }

        // 4. Fallback: search by any alias/ID field in location
        foreach (var loc in locationDict)
        {
            var locObj = loc.Value;
            if (locObj?.Base == null) continue;

            // Check all possible ID fields
            var baseId = locObj.Base.IdField.ToString();
            if (baseId == locationId)
            {
                return loc.Key.ToLowerInvariant();
            }

            var baseIdStr = locObj.Base.Id;
            if (baseIdStr == locationId)
            {
                return loc.Key.ToLowerInvariant();
            }
        }

        if (Plugin.Config.Debug)
            _logger.Warning($"[QuestFilterMod][FilterService] ⚠️ Could not find location for ID '{locationId}'");
        return null;
    }

    /// <summary>
    /// Adds up to `count` quests from a specific location group (or "any") to the selected list, avoiding duplicates.
    /// </summary>
    /// <param name="groups">Dictionary mapping normalized location keys to lists of quests.</param>
    /// <param name="key">Location group key (e.g., "factory_day", "any").</param>
    /// <param name="count">Maximum number of quests to pick.</param>
    /// <param name="selected">Output list to append selected quests to.</param>
    /// <param name="random">Random instance used for selection shuffling.</param>
    /// <param name="debug">If true, emits debug logs.</param>

    private void AddFromGroup(
            Dictionary<string, List<Quest>> groups,
            string key,
            int count,
            List<Quest> selected,
            Random random,
            bool debug)
    {
        if (count <= 0) return;

        var alreadySelectedIds = selected.Select(s => s.Id).ToHashSet();

        if (string.Equals(key, "any", StringComparison.OrdinalIgnoreCase))
        {
            if (!groups.TryGetValue("any", out var anyList) || anyList.Count == 0)
            {
                if (debug)
                    _logger.Info("[QuestFilterMod][FilterService] ❌ No quests with Location='any' in DB");
                return;
            }

            var availableQuests = anyList.Where(q => !alreadySelectedIds.Contains(q.Id)).ToList();

            if (availableQuests.Count == 0)
            {
                if (debug)
                    _logger.Info("[QuestFilterMod][FilterService] ⚠️ All 'any' quests already selected");
                return;
            }

            var picked = availableQuests.OrderBy(_ => random.Next()).Take(count).ToList();
            selected.AddRange(picked);

            if (debug)
                _logger.Info($"[QuestFilterMod][FilterService] 🌍 Picked {picked.Count} quests from group 'any' (Location='any')");
            return;
        }

        if (!groups.TryGetValue(key, out var list))
        {
            if (debug)
                _logger.Info($"[QuestFilterMod][FilterService] ❌ No group found for '{key}' (key not in groups)");
            return;
        }

        var availableQuestsForLoc = list.Where(q => !alreadySelectedIds.Contains(q.Id)).ToList();

        if (availableQuestsForLoc.Count == 0)
        {
            if (debug)
                _logger.Info($"[QuestFilterMod][FilterService] ⚠️ No available quests in group '{key}' (all already selected)");
            return;
        }

        var pickedQuests = availableQuestsForLoc.OrderBy(_ => random.Next()).Take(count).ToList();
        selected.AddRange(pickedQuests);

        if (debug)
            _logger.Info($"[QuestFilterMod][FilterService] 📦 {pickedQuests.Count} quests for '{key}'");
    }
}