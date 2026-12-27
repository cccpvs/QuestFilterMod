//Reward.cs

using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace QuestFilterMod.RandomQuests
{
    public partial class Generator
    {
        /// <summary>
        /// Retrieves or creates a reward list for the specified status.
        /// </summary>
        /// <param name="quest">Quest to get rewards for.</param>
        /// <param name="status">Reward status ("Started", "Success", or "Fail").</param>
        /// <returns>The reward list for the given status.</returns>
        private List<Reward> GetOrCreateRewardList(Quest quest, string status)
        {
            if (quest.Rewards == null)
                quest.Rewards = new Dictionary<string, List<Reward>>();

            return quest.Rewards.TryGetValue(status, out var list)
                ? list
                : (quest.Rewards[status] = new List<Reward>());
        }
        /// <summary>
        /// Adds an experience reward to the quest's "Success" rewards.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        private void AddExperienceReward(Quest quest)
        {
            var range = ConfigRandom.ExperienceRewardRange;
            int exp = _random.Next(range.Min / range.Step, (range.Max / range.Step) + 1) * range.Step;

            GetOrCreateRewardList(quest, "Success").Add(new Reward
            {
                Id = new MongoId(Guid.NewGuid().ToString("N")[..24]),
                Type = RewardType.Experience,
                Value = exp,
                FindInRaid = false,
                IsEncoded = false,
                IsHidden = false,
                Unknown = ConfigRandom.ExperienceRewardRange.Unknown
            });
        }
        /// <summary>
        /// Adds a money reward to the quest's "Success" rewards.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        private void AddMoneyReward(Quest quest)
        {
            if (!ConfigRandom.RewardMoney.Enabled || string.IsNullOrEmpty(ConfigRandom.RewardMoney.Tpl)) return;

            int amount = GenerateRandomAmount(ConfigRandom.RewardMoney.Min, ConfigRandom.RewardMoney.Max, ConfigRandom.RewardMoney.Step);

            // Apply combo quest money multiplier if set
            if (quest.ExtensionData?.TryGetValue("moneyMultiplier", out var multObj) == true &&
                multObj is int multiplier && multiplier > 1)
            {
                amount *= multiplier;
                if (Plugin.Config.Debug)
                    _logger.Info($"[QuestFilterMod][Reward] Combo money multiplier x{multiplier}: {amount} RUB");
            }

            AddItemReward(quest, ConfigRandom.RewardMoney.Tpl, amount, "RUB");
        }
        /// <summary>
        /// Adds random item rewards to the quest's "Success" rewards, filtered by price range and parent category weights.
        /// </summary>
        /// <param name="quest">Quest to add the rewards to.</param>
        private void AddRandomItemRewards(Quest quest)
        {
            if (!ConfigRandom.RewardItems.Enabled || !ConfigRandom.RewardItems.Parents.Any()) return;

            var prices = _templateTable.Prices;
            var itemsPool = _templateTable.Items;

            if (prices == null || !prices.Any() || !itemsPool.Any())
            {
                if (Plugin.Config.Debug)
                    _logger.Error("[QuestFilterMod][Reward] ❌ Failed to load data from the database.");
                return;
            }

            int minPrice = ConfigRandom.RewardItems.PriceRange.Min;
            int maxPrice = ConfigRandom.RewardItems.PriceRange.Max;

            if (minPrice < 0) minPrice = 0;
            if (maxPrice < minPrice) maxPrice = minPrice;

            var weightedParents = ConfigRandom.RewardItems.Parents
                .Where(p => p.Weight > 0 && !string.IsNullOrEmpty(p.Id))
                .ToList();

            if (!weightedParents.Any())
            {
                if (Plugin.Config.Debug)
                    _logger.Error("[QuestFilterMod][Reward] ❌ No active weight parents > 0.");
                return;
            }

            var parentIds = weightedParents.Select(p => new { Id = new MongoId(p.Id), p.Weight }).ToList();

            var validItemsByParent = new Dictionary<MongoId, List<MongoId>>();

            foreach (var kvp in prices)
            {
                var tplId = kvp.Key;
                if (!itemsPool.TryGetValue(tplId, out var template)) continue;

                double price = kvp.Value;
                if (price < minPrice || price > maxPrice) continue;

                var parentId = template.Parent;
                if (!parentIds.Any(p => p.Id == parentId)) continue;

                if (!validItemsByParent.ContainsKey(parentId))
                    validItemsByParent[parentId] = new List<MongoId>();

                validItemsByParent[parentId].Add(tplId);
            }

            var nonEmptyParents = parentIds
                .Where(p => validItemsByParent.ContainsKey(p.Id) && validItemsByParent[p.Id].Any())
                .ToList();

            if (!nonEmptyParents.Any())
            {
#if DEBUG
                if (Plugin.Config.Debug)
                    _logger.Error("[QuestFilterMod][Reward] ❌ There are no matching items by price or category.");
#endif
                return;
            }
#if DEBUG
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestFilterMod][Reward] Found {nonEmptyParents.Count} categories with matching items.");
#endif

            int count = _random.Next(ConfigRandom.RewardItems.Count.Min, ConfigRandom.RewardItems.Count.Max + 1);
            var usedTpls = new HashSet<string>();

            for (int i = 0; i < count; i++)
            {
                var selectedParent = nonEmptyParents.WeightedRandomItem(_random, p => p.Weight);
                var itemsInCategory = validItemsByParent[selectedParent.Id];

                if (!itemsInCategory.Any()) continue;

                MongoId selectedId;
                string selectedTpl;
                int attempts = 0;
                do
                {
                    selectedId = itemsInCategory[_random.Next(itemsInCategory.Count)];
                    selectedTpl = selectedId.ToString();
                    attempts++;
                    if (attempts > 100) break;
                } while (usedTpls.Contains(selectedTpl));

                if (attempts > 100) break;
                usedTpls.Add(selectedTpl);

                string name = "Unknown Item";
                if (itemsPool.TryGetValue(selectedId, out var item) && !string.IsNullOrEmpty(item.Name))
                {
                    name = item.Name;
                }

                AddItemReward(quest, selectedTpl, 1, name);
            }
        }
        /// <summary>
        /// Selects a random special item from the configured delivery item list.
        /// </summary>
        /// <returns>A MongoId of the selected item, or null if no items are available.</returns>
        private MongoId? GetRandomSpecialItem()
        {
            var allowedTpls = ConfigRandom.DeliveryQuest.ItemPlant;
            if (!allowedTpls.Any())
            {
                _logger?.Info("[QuestFilterMod][Reward] 📌 The ItemPlant list is empty!");
                return null;
            }

            var items = _templateTable.Items;

            var candidates = items
                .Where(kvp => allowedTpls.Contains(kvp.Key))
                .Select(kvp => kvp.Key)
                .ToList();

            var missingTpls = allowedTpls
                .Where(tpl => !items.ContainsKey(tpl))
                .ToList();

            if (missingTpls.Any())
            {
                _logger?.Info($"[QuestFilterMod][Reward] ⚠️ Not in the TPL database (from the config): {string.Join(", ", missingTpls)}");
            }

            if (!candidates.Any())
            {
                _logger?.Info($"[QuestFilterMod][Reward] ❌ No items found from {allowedTpls.Count} TPL.");
                return null;
            }

            if (Plugin.Config.Debug)
                _logger?.Debug($"[QuestFilterMod][Reward] ✔️ Found {candidates.Count} items from {allowedTpls.Count} TPL.");

            return new MongoId(candidates[_random.Next(candidates.Count)]);
        }
        /// <summary>
        /// Adds a trader standing reward to the quest's "Success" rewards.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        private void AddTraderStandingReward(Quest quest)
        {
            if (!ConfigRandom.RewardTraderStanding.Enabled)
                return;

            float value = (float)_random.NextDouble() *
                          (ConfigRandom.RewardTraderStanding.Max - ConfigRandom.RewardTraderStanding.Min) +
                          ConfigRandom.RewardTraderStanding.Min;

            GetOrCreateRewardList(quest, "Success").Add(new Reward
            {
                Id = new MongoId(Guid.NewGuid().ToString("N")[..24]),
                Type = RewardType.TraderStanding,
                Target = quest.TraderId,
                Value = (float)Math.Round(value, 3),
                FindInRaid = false,
                IsEncoded = false,
                IsHidden = false,
                Unknown = ConfigRandom.RewardTraderStanding.Unknown,
                GameMode = new HashSet<string> { "regular", "pve" },
                AvailableInGameEditions = new HashSet<string>()
            });
        }
        /// <summary>
        /// Generates a random amount within a range, respecting the specified step.
        /// </summary>
        /// <param name="min">Minimum value.</param>
        /// <param name="max">Maximum value.</param>
        /// <param name="step">Step increment.</param>
        /// <returns>A random value aligned to the step.</returns>
        private int GenerateRandomAmount(int min, int max, int step)
        {
            int range = (max - min) / step;
            return min + _random.Next(range + 1) * step;
        }
        /// <summary>
        /// Adds an item reward to the quest's specified reward status.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        /// <param name="tpl">Item template ID.</param>
        /// <param name="count">Number of items.</param>
        /// <param name="name">Display name for the item.</param>
        /// <param name="rewardType">Reward status ("Started", "Success", or "Fail").</param>
        private void AddItemReward(Quest quest, string tpl, int count, string name = "Item", string rewardType = "Success")
        {
            string itemId = Guid.NewGuid().ToString("N")[..24];
            var gameItem = (Item)Activator.CreateInstance(typeof(Item), nonPublic: true)!;

            gameItem.Id = new MongoId(itemId);
            gameItem.Template = new MongoId(tpl);
            gameItem.Upd = new Upd()
            {
                StackObjectsCount = count,

            };

            var reward = new Reward
            {
                Id = new MongoId(Guid.NewGuid().ToString("N")[..24]),
                Type = RewardType.Item,
                Target = new MongoId(itemId),
                Value = count,
                FindInRaid = true,
                IsEncoded = false,
                IsHidden = false,
                Unknown = ConfigRandom.RewardItems.Unknown,
                GameMode = new HashSet<string> { "regular", "pve" },
                AvailableInGameEditions = new HashSet<string>(),
                Items = new List<Item> { gameItem }
            };

            GetOrCreateRewardList(quest, "Success").Add(reward);
        }
        /// <summary>
        /// Adds skill rewards to the quest's "Success" rewards.
        /// </summary>
        /// <param name="quest">Quest to add the rewards to.</param>
        private void AddSkillReward(Quest quest)
        {
            if (!ConfigRandom.RewardSkills.Enabled)
                return;

            if (ConfigRandom.RewardSkills.Skill == null || !ConfigRandom.RewardSkills.Skill.Any())
            {
                _logger.Error("[QuestFilterMod][Reward] ❌ Skill list is empty or null!");
                return;
            }

            int count = ConfigRandom.RewardSkills.Count;
            int value = ConfigRandom.RewardSkills.Value;
            string[] skillList = ConfigRandom.RewardSkills.Skill;

            for (int i = 0; i < count; i++)
            {
                string skillName = skillList[_random.Next(skillList.Length)];
                GetOrCreateRewardList(quest, "Success").Add(new Reward
                {
                    Id = new MongoId(Guid.NewGuid().ToString("N")[..24]),
                    Type = RewardType.Skill,
                    Target = skillName,
                    Value = value,
                    FindInRaid = false,
                    IsEncoded = false,
                    IsHidden = false,
                    Unknown = ConfigRandom.RewardSkills.Unknown,
                    GameMode = new HashSet<string> { "regular", "pve" },
                    AvailableInGameEditions = new HashSet<string>()
                });
            }
        }
        /// <summary>
        /// Adds an item reward to the quest's "Started" rewards.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        /// <param name="itemTpl">Item template ID.</param>
        /// <param name="count">Number of items.</param>
        /// <param name="idFactory">Function to generate unique item ID.</param>
        private void AddQuestStartedItemReward(Quest quest, string itemTpl, int count, Func<MongoId> idFactory)
        {
            var itemId = idFactory();
            var idItems = itemId;

            var item = new Item
            {
                Id = idItems,
                Template = itemTpl,
                Upd = new Upd { 
                    StackObjectsCount = count,
                    SpawnedInSession = true,
                    OriginalStackObjectsCount = count,
                    SptPresetId = itemId,
                }
            };

            GetOrCreateRewardList(quest, "Started").Add(new Reward
            {
                Id = itemId,
                Type = RewardType.Item,
                Target = idItems,
                Value = count,
                FindInRaid = true,
                IsEncoded = false,
                IsHidden = false,
                Unknown = false,
                GameMode = new HashSet<string> { "regular", "pve" },
                AvailableInGameEditions = new HashSet<string>(),
                Items = new List<Item> { item }
            });
        }
        /// <summary>
        /// Adds a preset weapon reward (with full loadout) to the quest's "Started" rewards.
        /// Falls back to a basic item reward if no matching preset is found.
        /// </summary>
        /// <param name="quest">Quest to add the reward to.</param>
        /// <param name="baseWeaponId">Base weapon template ID to find a matching preset.</param>
        /// <param name="count">Number of items.</param>
        /// <param name="idFactory">Function to generate unique item IDs.</param>
        private void AddQuestStartedPresetReward(Quest quest, string baseWeaponId, int count, Func<MongoId> idFactory)
        {
            var baseTpl = new MongoId(baseWeaponId);
            var itemPresets = _globalTable.ItemPresets;
            

            var matchingPreset = itemPresets.Values
                .Where(p =>
                    p.Encyclopedia.HasValue &&
                    p.Encyclopedia.Value == baseTpl &&
                    p.Items.Count > 0
                )
                .FirstOrDefault();

            if (matchingPreset == null)
            {
#if DEBUG
                if (Plugin.Config.Debug)
                    _logger.Error($"[QuestReward] ❌ No preset found for '{baseWeaponId}'.");
#endif
                AddQuestStartedItemReward(quest, baseWeaponId, count, idFactory);
                return;
            }
#if DEBUG
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestReward] ✅ Found preset '{matchingPreset.Id}' with {matchingPreset.Items.Count} items.");
#endif
            var oldToNewIdMap = new Dictionary<MongoId, MongoId>();
            var newItems = new List<Item>();

            foreach (var srcItem in matchingPreset.Items)
            {
                var newId = idFactory();
                oldToNewIdMap[srcItem.Id] = newId;

                Upd newItemUpd = null;
                if (srcItem.Id == matchingPreset.Parent)
                {
                    newItemUpd = new Upd
                    {
                        StackObjectsCount = srcItem.Upd?.StackObjectsCount ?? count,
                        SpawnedInSession = srcItem.Upd?.SpawnedInSession ?? true,
                        OriginalStackObjectsCount = srcItem.Upd?.OriginalStackObjectsCount ?? count,
                        FireMode = srcItem.Upd?.FireMode ?? new UpdFireMode { FireMode = "single" }
                    };
                }

                string parentIdValue = srcItem.ParentId;
                if (!string.IsNullOrEmpty(srcItem.ParentId))
                {
                    var parentMongoId = new MongoId(srcItem.ParentId);
                    if (oldToNewIdMap.TryGetValue(parentMongoId, out var newParentId))
                    {
                        parentIdValue = newParentId.ToString();
                    }
                }

                var newItem = new Item
                {
                    Id = newId,
                    Template = srcItem.Template,
                    Upd = newItemUpd,
                    ParentId = parentIdValue,
                    SlotId = srcItem.SlotId
                };

                newItems.Add(newItem);
            }

            var rootSrcItem = matchingPreset.Items.First(i => i.Id == matchingPreset.Parent);
            var finalRootId = oldToNewIdMap[rootSrcItem.Id];

            GetOrCreateRewardList(quest, "Started").Add(new Reward
            {
                Id = finalRootId,
                Type = RewardType.Item,
                Target = finalRootId,
                Value = count,
                FindInRaid = true,
                Items = newItems
            });
#if DEBUG
            if (Plugin.Config.Debug)
                _logger.Info($"[QuestReward] ✅ Added preset reward (rootId={finalRootId}, {newItems.Count} items).");
#endif
        }
    }
}
