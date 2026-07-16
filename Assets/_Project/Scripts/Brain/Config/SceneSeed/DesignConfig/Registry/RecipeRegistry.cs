using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    /// <summary>
    /// M2 Slice B：配置侧交互配方定义（非 Execution 运行时 Matcher）。
    /// </summary>
    public sealed class RecipeDefinition
    {
        public RecipeDefinition(string recipeId, string actionId, string note = null)
        {
            if (string.IsNullOrEmpty(recipeId))
                throw new ArgumentException("recipeId is required.", nameof(recipeId));
            if (string.IsNullOrEmpty(actionId))
                throw new ArgumentException("actionId is required.", nameof(actionId));

            RecipeId = recipeId;
            ActionId = actionId;
            Note = note ?? string.Empty;
        }

        public string RecipeId { get; }
        public string ActionId { get; }
        public string Note { get; }
    }

    /// <summary>
    /// 配置侧配方登记表。Lookup / Require；未登记 key fail-loud。
    /// 不得与 RecipeMatcher 语义混写 — 运行时消费另卡。
    /// </summary>
    public sealed class RecipeRegistry
    {
        public const string BaselineConsumeFoodRecipeId = "recipe_baseline_consume_food";
        public const string BaselinePickupItemRecipeId = "recipe_baseline_pickup_item";
        public const string BaselineDropItemRecipeId = "recipe_baseline_drop_item";
        public const string BaselineUseOnEquipRecipeId = "recipe_baseline_use_on_equip_self";

        private readonly Dictionary<string, RecipeDefinition> recipes =
            new Dictionary<string, RecipeDefinition>(StringComparer.Ordinal);

        public int Count => recipes.Count;

        public void Register(RecipeDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            recipes[definition.RecipeId] = definition;
            Debug.Log($"[RecipeRegistry] registered recipe_id={definition.RecipeId} action_id={definition.ActionId}");
        }

        public void Register(string recipeId, string actionId, string note = null)
        {
            Register(new RecipeDefinition(recipeId, actionId, note));
        }

        public bool TryGet(string recipeId, out RecipeDefinition definition)
        {
            if (string.IsNullOrEmpty(recipeId))
            {
                definition = null;
                return false;
            }

            return recipes.TryGetValue(recipeId, out definition);
        }

        public bool Contains(string recipeId)
        {
            return !string.IsNullOrEmpty(recipeId) && recipes.ContainsKey(recipeId);
        }

        /// <summary>Lookup alias — same as TryGet.</summary>
        public bool Lookup(string recipeId, out RecipeDefinition definition)
        {
            return TryGet(recipeId, out definition);
        }

        /// <summary>Fail-loud：未登记则打 Error 并抛。</summary>
        public RecipeDefinition Require(string recipeId)
        {
            if (TryGet(recipeId, out var definition))
                return definition;

            string message = $"[RecipeRegistry] FAIL-LOUD: recipe_id not registered: '{recipeId}'";
            Debug.LogError(message);
            throw new KeyNotFoundException(message);
        }

        public void Clear()
        {
            recipes.Clear();
        }

        /// <summary>PlayBaseline 配置侧最小包：至少 1 条 consume/食物配方。</summary>
        public static RecipeRegistry CreatePlayBaseline()
        {
            var registry = new RecipeRegistry();
            registry.Register(
                BaselineConsumeFoodRecipeId,
                "consume",
                "PlayBaseline food consume");
            registry.Register(
                BaselinePickupItemRecipeId,
                "pickup",
                "PlayBaseline item pickup");
            registry.Register(
                BaselineDropItemRecipeId,
                "drop",
                "PlayBaseline item drop");
            registry.Register(
                BaselineUseOnEquipRecipeId,
                "use_on",
                "PlayBaseline equip-self use_on");
            return registry;
        }
    }
}
