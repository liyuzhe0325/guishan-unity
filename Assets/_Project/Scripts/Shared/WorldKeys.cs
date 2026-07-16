namespace Guishan.Shared
{
    public static class WorldKeys
    {
        // ===== 标签（Tags） =====
        public static class Tags
        {
            public const string Fire = "fire";
            public const string Metallic = "metallic";
            public const string Wooden = "wooden";
            public const string Crop = "crop";
            public const string Arable = "arable";
            public const string Karma = "karma";
            public const string Loop = "loop";
            public const string Soul = "soul";
            public const string Gui = "gui";      // 诡异（暂保留，后续设计）
            public const string Seal = "seal";
            public const string Clue = "clue";
            public const string Curse = "curse";
            public const string Lightning = "lightning_strike";
        }

        // ===== 属性名（Numeric/Props） =====
        public static class Props
        {
            // 火
            public const string HeatSource = "heat_source";
            public const string FuelDuration = "fuel_duration";
            public const string LightRadius = "light_radius";
            public const string SpreadChance = "spread_chance";
            public const string WindAcceleration = "wind_acceleration";
            public const string ExtinguishResistance = "extinguish_resistance";

            // 水
            public const string Moisture = "moisture";
            public const string RainIntensity = "rain_intensity";
            public const string SnowDepth = "snow_depth";
            public const string WaterQuality = "water_quality";

            // 金
            public const string ConductiveFactor = "conductive_factor";
            public const string MetalHardness = "metal_hardness";
            public const string RustRate = "rust_rate";
            public const string Durability = "durability";
            public const string CondensationRate = "condensation_rate";

            // 木
            public const string WoodHardness = "wood_hardness";
            public const string WaterConsumption = "water_consumption";
            public const string NutrientConsumption = "nutrient_consumption";
            public const string WiltProgress = "wilt_progress";
            public const string GrowthStage = "growth_stage";

            // 土
            public const string Nutrients = "nutrients";
            public const string Corruption = "corruption";
            public const string OreSpawnProgress = "ore_spawn_progress";

            // 风
            public const string WindForce = "wind_force";
            public const string WindAngle = "wind_angle";
            public const string WindChillFactor = "wind_chill_factor";
            public const string ElevationWindModifier = "elevation_wind_modifier";
            public const string WindGust = "wind_gust";

            // 温度
            public const string Temperature = "temperature";
            public const string TempResistance = "temp_resistance";

            // 阴阳
            public const string YinYangBalance = "yin_yang_balance";
            public const string YangGrowthRate = "yang_growth_rate";
            public const string YinGrowthRate = "yin_growth_rate";
            public const string MiasmaSpawnThreshold = "miasma_spawn_threshold";
            public const string YangBurnRate = "yang_burn_rate";
            public const string ShichenYinYangOffset = "shichen_yin_yang_offset";

            // 雷
            public const string LightningType = "lightning_type";
            public const string PurificationPower = "purification_power";
            public const string ChainPotential = "chain_potential";
            public const string LightningIntensity = "lightning_intensity";
            public const string ParalysisDuration = "paralysis_duration";

            // 业力
            public const string ResonanceWeights = "resonance_weights";
            public const string ResonanceColor = "resonance_color";
            public const string EchoStrength = "echo_strength";
            public const string AttachmentPoint = "attachment_point";
            public const string DecayRate = "decay_rate";
            public const string ContagionRadius = "contagion_radius";

            // 轮回
            public const string BreathCount = "breath_count";
            public const string MembraneThickness = "membrane_thickness";
            public const string SoulFuel = "soul_fuel";
            public const string StressCracks = "stress_cracks";
            public const string AnchorPoint = "anchor_point";
            public const string DilationFactor = "dilation_factor";

            // 灵魂
            public const string FlameIntensity = "flame_intensity";
            public const string BurnedCount = "burned_count";
            public const string MemoryFragments = "memory_fragments";
            public const string AttachmentBonds = "attachment_bonds";
            public const string LiberationProgress = "liberation_progress";
            public const string SoulState = "state";

            // 通用
            public const string State = "state";
            public const string OwnerId = "owner_id";
        }

        // ===== 状态枚举值 =====
        public static class States
        {
            // 灵魂状态
            public const string SoulAnchored = "anchored";
            public const string SoulWorn = "worn";
            public const string SoulScarred = "scarred";
            public const string SoulLiberated = "liberated";
            public const string SoulDissolved = "dissolved";

            // 轮回状态
            public const string LoopActive = "active";
            public const string LoopEnding = "ending";
            public const string LoopReset = "reset";
            public const string LoopBroken = "broken";

            // 水质
            public const string WaterPure = "pure";
            public const string WaterDirty = "dirty";
            public const string WaterPoisoned = "poisoned";
            public const string WaterHoly = "holy";

            // 雷质
            public const string LightningYang = "yang";
            public const string LightningYin = "yin";
            public const string LightningPurple = "purple_divine";

            // 业力颜色
            public const string KarmaNeutral = "neutral";
            public const string KarmaBlood = "blood";
            public const string KarmaGold = "gold";
            public const string KarmaShadow = "shadow";
            public const string KarmaMist = "mist";
            public const string KarmaRoot = "root";
            public const string KarmaVoid = "void";
        }
    }
}
