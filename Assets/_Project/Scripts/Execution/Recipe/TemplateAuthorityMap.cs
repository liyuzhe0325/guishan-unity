using System;
using System.Collections.Generic;
using Guishan.Brain.HybridEngine;

namespace Guishan.Execution.Recipe
{
    /// <summary>
    /// C3：ItemTemplate id → 模板权威分类（正式权威映射表，非第二户口）。
    /// Spawner.ActiveEntities 不是产品箱 SSOT。
    /// </summary>
    public enum TemplateAuthority
    {
        FormalDesignOrSeed = 0,
        LegacyHybridOnly = 1,
        Unmapped = 2
    }

    public sealed class TemplateAuthorityEntry
    {
        public TemplateAuthorityEntry(
            string itemTemplateId,
            TemplateAuthority authority,
            string formalTemplateId = null,
            string notes = null,
            bool canMaterialize = false)
        {
            ItemTemplateId = itemTemplateId;
            Authority = authority;
            FormalTemplateId = formalTemplateId;
            Notes = notes;
            CanMaterialize = canMaterialize;
        }

        public string ItemTemplateId { get; private set; }
        public TemplateAuthority Authority { get; private set; }
        public string FormalTemplateId { get; private set; }
        public string Notes { get; private set; }
        public bool CanMaterialize { get; private set; }
    }

    /// <summary>
    /// 映射表属正式权威层（Recipe），不是 Hybrid 第二户口。
    /// DesignConfig 当前无 iron_* / oak_tree / rubble 对应项 → 默认全标 LegacyHybridOnly；
    /// 白名单 materialize 经 C8 与 DesignConfig 合流（iron_ingot → FormalDesignOrSeed）。
    /// </summary>
    public static class TemplateAuthorityMap
    {
        public const string MaterializeWhitelistId = "iron_ingot";

        private static readonly Dictionary<string, TemplateAuthorityEntry> Entries =
            new Dictionary<string, TemplateAuthorityEntry>(StringComparer.OrdinalIgnoreCase);

        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;

            ItemTemplateRegistry.Initialize();

            Register(new TemplateAuthorityEntry(
                "iron_sword",
                TemplateAuthority.LegacyHybridOnly,
                notes: "No DesignConfig ObjectTemplate match; Hybrid-only weapon seed."));

            Register(new TemplateAuthorityEntry(
                "iron_ore",
                TemplateAuthority.LegacyHybridOnly,
                notes: "No DesignConfig match; Hybrid mineral + depletion_loot."));

            Register(new TemplateAuthorityEntry(
                "oak_tree",
                TemplateAuthority.LegacyHybridOnly,
                notes: "No DesignConfig match; Hybrid vegetation seed."));

            Register(new TemplateAuthorityEntry(
                "iron_ingot",
                TemplateAuthority.FormalDesignOrSeed,
                formalTemplateId: "iron_ingot",
                notes: "C8 DesignConfig formal merge; materialize whitelist.",
                canMaterialize: true));

            Register(new TemplateAuthorityEntry(
                "rubble_remains",
                TemplateAuthority.LegacyHybridOnly,
                notes: "No DesignConfig match; Hybrid waste residue."));

            _initialized = true;
        }

        public static TemplateAuthority Resolve(string itemTemplateId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(itemTemplateId))
                return TemplateAuthority.Unmapped;

            if (Entries.TryGetValue(itemTemplateId, out TemplateAuthorityEntry entry))
                return entry.Authority;

            return TemplateAuthority.Unmapped;
        }

        public static bool TryGetEntry(string itemTemplateId, out TemplateAuthorityEntry entry)
        {
            EnsureInitialized();
            entry = null;
            if (string.IsNullOrEmpty(itemTemplateId))
                return false;
            return Entries.TryGetValue(itemTemplateId, out entry);
        }

        public static bool IsLegacyOnly(string itemTemplateId)
        {
            return Resolve(itemTemplateId) == TemplateAuthority.LegacyHybridOnly;
        }

        public static bool CanMaterialize(string itemTemplateId)
        {
            EnsureInitialized();
            if (!TryGetEntry(itemTemplateId, out TemplateAuthorityEntry entry))
                return false;
            return entry.CanMaterialize;
        }

        public static IReadOnlyCollection<string> GetMappedTemplateIds()
        {
            EnsureInitialized();
            return Entries.Keys;
        }

        private static void Register(TemplateAuthorityEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.ItemTemplateId))
                return;
            Entries[entry.ItemTemplateId] = entry;
        }
    }
}
