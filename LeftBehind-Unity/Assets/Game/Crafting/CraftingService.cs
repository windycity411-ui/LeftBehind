using System;
using System.Collections.Generic;
using LeftBehind.Core;
using LeftBehind.Skills;

namespace LeftBehind.Crafting
{
    public sealed class RecipeDef
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string SkillId;
        public readonly int Difficulty;
        public readonly ItemStack[] Inputs;
        public readonly string OutputItemId;
        public readonly int OutputCount;
        public readonly string FailItemId;
        public readonly int FailCount;

        public RecipeDef(string id, string displayName, string skillId, int difficulty,
            ItemStack[] inputs, string outputItemId, int outputCount,
            string failItemId = null, int failCount = 0)
        {
            Id = id;
            DisplayName = displayName;
            SkillId = skillId;
            Difficulty = difficulty;
            Inputs = inputs ?? Array.Empty<ItemStack>();
            OutputItemId = outputItemId;
            OutputCount = outputCount;
            FailItemId = failItemId;
            FailCount = failCount;
        }

        public bool IsWorkbenchCraft => Id != null && Id.StartsWith("Craft", StringComparison.Ordinal);
        public bool IsCooking => string.Equals(SkillId, "Cooking", StringComparison.Ordinal) && !IsWorkbenchCraft;
    }

    public static class RecipeCatalog
    {
        // Canonical P6.5 DT_Recipes.csv definitions (8 recipes).
        private static readonly Dictionary<string, RecipeDef> Recipes =
            new Dictionary<string, RecipeDef>(StringComparer.Ordinal)
            {
                {
                    "CookedRice",
                    new RecipeDef("CookedRice", "밥", "Cooking", 2,
                        new[] { new ItemStack("Rice", 1) }, "CookedRice", 1, "BurntRice", 1)
                },
                {
                    "NoodleSoup",
                    new RecipeDef("NoodleSoup", "라면국", "Cooking", 1,
                        new[] { new ItemStack("InstantNoodles", 1) }, "NoodleSoup", 1)
                },
                {
                    "VeggieSoup",
                    new RecipeDef("VeggieSoup", "채소국", "Cooking", 3,
                        new[] { new ItemStack("Vegetables", 1), new ItemStack("Rice", 1) }, "VeggieSoup", 1, "BurntRice", 1)
                },
                {
                    "CraftPlank",
                    new RecipeDef("CraftPlank", "나무판자", "Welding", 1,
                        new[] { new ItemStack("ScrapWood", 2) }, "WoodPlank", 2)
                },
                {
                    "CraftPlankBatch",
                    new RecipeDef("CraftPlankBatch", "나무판자 묶음", "Welding", 2,
                        new[] { new ItemStack("ScrapWood", 4) }, "WoodPlank", 5)
                },
                {
                    "CraftSeeds",
                    new RecipeDef("CraftSeeds", "채소 씨앗 선별", "Farming", 2,
                        new[] { new ItemStack("Vegetables", 2) }, "VegetableSeeds", 3)
                },
                {
                    "CraftRiceSeeds",
                    new RecipeDef("CraftRiceSeeds", "볍씨 선별", "Farming", 2,
                        new[] { new ItemStack("Rice", 1) }, "RiceSeeds", 3)
                },
                {
                    "VeggieStew",
                    new RecipeDef("VeggieStew", "채소찜", "Cooking", 1,
                        new[] { new ItemStack("Vegetables", 3) }, "VeggieStew", 1)
                }
            };

        public static bool TryGet(string recipeId, out RecipeDef recipe)
        {
            if (recipeId != null && Recipes.TryGetValue(recipeId, out recipe))
                return true;
            recipe = null;
            return false;
        }

        public static IEnumerable<RecipeDef> All => Recipes.Values;
    }

    public sealed class CraftingService
    {
        public bool TryBuildCosts(RecipeDef recipe, out Dictionary<string, int> costs)
        {
            costs = new Dictionary<string, int>(StringComparer.Ordinal);
            if (recipe == null || recipe.Inputs.Length == 0 ||
                string.IsNullOrEmpty(recipe.OutputItemId) || recipe.OutputCount <= 0)
            {
                return false;
            }

            for (int i = 0; i < recipe.Inputs.Length; ++i)
            {
                ItemStack input = recipe.Inputs[i];
                if (string.IsNullOrEmpty(input.itemId) || input.count <= 0 || input.count > 10000)
                    return false;

                costs.TryGetValue(input.itemId, out int current);
                if (current > 10000 - input.count)
                    return false;

                costs[input.itemId] = current + input.count;
            }
            return true;
        }

        public bool HasIngredients(RecipeDef recipe, IInventory inventory)
        {
            if (inventory == null || !TryBuildCosts(recipe, out var costs))
                return false;

            foreach (var pair in costs)
            {
                if (inventory.Count(Container.Bag, pair.Key) < pair.Value)
                    return false;
            }
            return true;
        }

        public bool TryCraft(string recipeId, IInventory inventory, SkillService skills,
            SkillStage requiredStage, out bool craftedSuccess, out string outputItemId, out int outputCount)
        {
            craftedSuccess = false;
            outputItemId = null;
            outputCount = 0;

            if (!RecipeCatalog.TryGet(recipeId, out var recipe) || !recipe.IsWorkbenchCraft)
                return false;

            return Execute(recipe, inventory, skills, requiredStage, out craftedSuccess, out outputItemId, out outputCount);
        }

        public bool TryCook(string recipeId, IInventory inventory, SkillService skills,
            out bool cookedSuccess, out string outputItemId, out int outputCount)
        {
            cookedSuccess = false;
            outputItemId = null;
            outputCount = 0;

            if (!RecipeCatalog.TryGet(recipeId, out var recipe) || !recipe.IsCooking)
                return false;

            return Execute(recipe, inventory, skills, SkillStage.Studied, out cookedSuccess, out outputItemId, out outputCount);
        }

        private bool Execute(RecipeDef recipe, IInventory inventory, SkillService skills,
            SkillStage requiredStage, out bool attemptSuccess, out string outputItemId, out int outputCount)
        {
            attemptSuccess = false;
            outputItemId = null;
            outputCount = 0;

            if (inventory == null || skills == null || !TryBuildCosts(recipe, out var costs))
                return false;

            SkillStage stage = skills.GetStage(recipe.SkillId);
            if (stage == SkillStage.Unknown || stage < requiredStage)
                return false;

            foreach (var pair in costs)
            {
                if (inventory.Count(Container.Bag, pair.Key) < pair.Value)
                    return false;
            }

            InventoryState invBefore = inventory.Capture();
            SkillProgress[] skillsBefore = skills.Capture();

            bool success = skills.AttemptSkill(recipe.SkillId, recipe.Difficulty, out bool couldTry, out _);
            if (!couldTry)
                return false;

            foreach (var pair in costs)
            {
                int consume = success ? pair.Value : Math.Max(1, pair.Value / 2);
                if (!inventory.TryRemove(Container.Bag, pair.Key, consume))
                {
                    inventory.TryRestore(invBefore);
                    skills.TryRestore(skillsBefore);
                    return false;
                }
            }

            string outId = success ? recipe.OutputItemId : recipe.FailItemId;
            int outQty = success ? recipe.OutputCount : recipe.FailCount;
            if (!string.IsNullOrEmpty(outId) && outQty > 0 && inventory.Add(Container.Bag, outId, outQty) != outQty)
            {
                inventory.TryRestore(invBefore);
                skills.TryRestore(skillsBefore);
                return false;
            }

            attemptSuccess = success;
            outputItemId = outId;
            outputCount = outQty;
            return true;
        }
    }
}
