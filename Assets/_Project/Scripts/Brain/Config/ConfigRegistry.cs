using System;
using System.Collections.Generic;

namespace Guishan.Brain.Config
{
    // ===================================================================
    // 《归山：清河村》大一统配置注册中心
    // 负责持有所有 NPCTemplate 和 WorldPhysicsConfig 的单例注册与查询
    // ===================================================================

    public static class ConfigRegistry
    {
        // 世界物理常数表（全局唯一）
        private static WorldPhysicsConfig worldConfig;
        public static WorldPhysicsConfig World
        {
            get
            {
                if (worldConfig == null)
                {
                    worldConfig = new WorldPhysicsConfig();
                    UnityEngine.Debug.LogWarning("[ConfigRegistry] 未加载 WorldPhysicsConfig，已使用默认值！请从 JSON 加载后调用 LoadWorldConfig。");
                }
                return worldConfig;
            }
        }

        // NPC 模板库（按 npc_type 索引）
        private static readonly Dictionary<string, NPCTemplate> npcTemplates = new Dictionary<string, NPCTemplate>();

        // ---------------------------------------------------------------
        // ▶ 加载接口（供 GameBootstrap 或 Editor 工具在游戏初始化时调用）
        // ---------------------------------------------------------------

        public static void LoadWorldConfig(WorldPhysicsConfig config)
        {
            worldConfig = config;
            UnityEngine.Debug.Log("[ConfigRegistry] 世界物理常数表加载完毕。");
        }

        public static void RegisterNPCTemplate(NPCTemplate template)
        {
            if (template == null || string.IsNullOrEmpty(template.npc_type)) return;
            npcTemplates[template.npc_type] = template;
            UnityEngine.Debug.Log($"[ConfigRegistry] NPC 模板注册成功: {template.npc_type} ({template.display_name})");
        }

        // ---------------------------------------------------------------
        // ▶ 查询接口
        // ---------------------------------------------------------------

        public static NPCTemplate GetNPCTemplate(string npcType)
        {
            if (npcTemplates.TryGetValue(npcType, out var tmpl)) return tmpl;
            UnityEngine.Debug.LogWarning($"[ConfigRegistry] 未找到 NPC 模板类型: {npcType}，返回 null！");
            return null;
        }

        public static bool HasNPCTemplate(string npcType)
        {
            return npcTemplates.ContainsKey(npcType);
        }

        // 策划配置与安全白名单层注册表（M2）
        private static Guishan.Brain.SceneSeed.IDesignConfigRegistry designConfig;
        private static bool designConfigExplicitlyLoaded;

        public static Guishan.Brain.SceneSeed.IDesignConfigRegistry DesignConfig
        {
            get
            {
                if (designConfig == null)
                {
                    designConfig = SceneSeed.PlayBaselineDesignConfig.Create(null);
                    designConfigExplicitlyLoaded = false;
                    UnityEngine.Debug.LogWarning("[ConfigRegistry] 未加载 IDesignConfigRegistry，已使用 PlayBaselineDesignConfig 懒兜底！");
                }
                return designConfig;
            }
        }

        /// <summary>
        /// True only after <see cref="LoadDesignConfig"/>; does not create a lazy default.
        /// </summary>
        public static bool TryGetLoadedDesignConfig(out Guishan.Brain.SceneSeed.IDesignConfigRegistry registry)
        {
            if (designConfigExplicitlyLoaded && designConfig != null)
            {
                registry = designConfig;
                return true;
            }

            registry = null;
            return false;
        }

        public static void LoadDesignConfig(Guishan.Brain.SceneSeed.IDesignConfigRegistry config)
        {
            designConfig = config;
            designConfigExplicitlyLoaded = config != null;
            UnityEngine.Debug.Log("[ConfigRegistry] 策划配置安全注册表加载完毕。");
        }

        // M2 Slice B：配置侧配方表（与 DesignConfig 并列；运行时 Matcher 消费另卡）
        private static Guishan.Brain.SceneSeed.RecipeRegistry recipeRegistry;
        private static bool recipeRegistryExplicitlyLoaded;

        public static Guishan.Brain.SceneSeed.RecipeRegistry Recipes
        {
            get
            {
                if (recipeRegistry == null)
                {
                    recipeRegistry = Guishan.Brain.SceneSeed.RecipeRegistry.CreatePlayBaseline();
                    recipeRegistryExplicitlyLoaded = false;
                    UnityEngine.Debug.LogWarning("[ConfigRegistry] 未加载 RecipeRegistry，已使用 PlayBaseline 配方懒兜底！");
                }
                return recipeRegistry;
            }
        }

        /// <summary>
        /// True only after <see cref="LoadRecipeRegistry"/>; does not create a lazy default.
        /// </summary>
        public static bool TryGetLoadedRecipeRegistry(out Guishan.Brain.SceneSeed.RecipeRegistry registry)
        {
            if (recipeRegistryExplicitlyLoaded && recipeRegistry != null)
            {
                registry = recipeRegistry;
                return true;
            }

            registry = null;
            return false;
        }

        public static void LoadRecipeRegistry(Guishan.Brain.SceneSeed.RecipeRegistry registry)
        {
            recipeRegistry = registry;
            recipeRegistryExplicitlyLoaded = registry != null;
            UnityEngine.Debug.Log("[ConfigRegistry] RecipeRegistry（配置侧）加载完毕。");
        }

        public static void Clear()
        {
            worldConfig = null;
            designConfig = null;
            designConfigExplicitlyLoaded = false;
            recipeRegistry = null;
            recipeRegistryExplicitlyLoaded = false;
            npcTemplates.Clear();
        }
    }
}
