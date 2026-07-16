using System;
using System.Collections.Generic;
using UnityEngine;
using Guishan.Box;
using Guishan.Shared;
using Guishan.Brain.Translation;
using Guishan.View.PrefabBinding;

namespace Guishan.Brain.SceneSeed
{
    public static class SceneSeedValidatorTests
    {
        /// <summary>GSHC Play 窄探针：hut 场景 + PlayBaseline SSOT 校验装填（不跑 P0 全量负例卷）。</summary>
        public static void RunGshcProbe()
        {
            SetupPrefabRegistry();
            TestSuccessHutScene();
            // GSHC-E3: PlayBaseline SSOT validate+load in default narrow probe
            TestPlayBaselineSeedValidates();
        }

        /// <summary>常青 PlayBaseline SSOT 校验+装填（域探针可共用；默认 Play 经 RunGshcProbe 已覆盖）。</summary>
        public static void RunBaselineValidateProbe()
        {
            SetupPrefabRegistry();
            TestPlayBaselineSeedValidates();
        }

        /// <summary>
        /// M2 Slice A Play 窄探针：仅海关包 + 脏 tag 拦载（不跑 SceneSeed P0 全卷）。
        /// </summary>
        public static void RunM2SliceAProbe()
        {
            SetupPrefabRegistry();
            TestM2PlayBaselineCustomsPackAndDirtyTag();
            // 试卷 Clear 了海关；恢复默认 Play 包，避免正门依赖懒兜底语义。
            Guishan.Brain.Config.ConfigRegistry.LoadDesignConfig(PlayBaselineDesignConfig.Create(null));
        }

        /// <summary>
        /// GSHC Phase 2 负例剖面：P0 校验 fail-loud / V-xx 场景子集（不进默认 Play）。
        /// </summary>
        public static void RunM5F2BaselineDataProbe()
        {
            SetupPrefabRegistry();
            TestM5F2PlayBaselineEquipmentData();
        }

        public static void RunSeedNegativeProbe()
        {
            Debug.Log("<color=cyan>====== GSHC seed_load_negative profile (Phase 2) =====</color>");
            try
            {
                SetupPrefabRegistry();
                TestCanPickupForbidden();
                TestBedWithoutComfort();
                TestNpcWithoutHp();
                TestEdgePointerInvalidNode();
                TestPrefabIdMismatch();
                TestDeprecatedSleepable();
                TestHeldByInitialEdgeWarning();
                TestMissingZCoordinateWarning();
                TestValidatorErrorLoaderFail();
                TestConnectedToStructureError();
                TestLocatedInStructureError();
                TestConflictingPossessionRelations();
                TestForbiddenFieldsInJson();
                TestStateWhitelist();
                TestTemplateResolutionAndRules();
                Debug.Log("<color=green>====== [SUCCESS] seed_load_negative profile passed =====</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"<color=red>====== [ERROR] seed_load_negative failed: {ex.Message} =====</color>\n{ex.StackTrace}");
                throw;
            }
        }

        public static void RunTests()
        {
            Debug.Log("<color=cyan>====== 开始执行 SceneSeed P0 校验与装填单元测试 (DEC-066) =====</color>");

            try
            {
                SetupPrefabRegistry();
                TestSuccessHutScene();
                TestStructureMapping();
                TestCanPickupForbidden();
                TestBedWithoutComfort();
                TestNpcWithoutHp();
                TestEdgePointerInvalidNode();
                TestPrefabIdMismatch();
                TestDeprecatedSleepable();
                TestHeldByInitialEdgeWarning();
                TestMissingZCoordinateWarning();
                TestValidatorErrorLoaderFail();
                TestConnectedToStructureError();
                TestLocatedInStructureError();
                TestConflictingPossessionRelations();
                TestForbiddenFieldsInJson();
                TestStateWhitelist();
                TestTemplateResolutionAndRules();
                TestDesignConfigRegistry();
                TestExpandNodesStructureMapping();
                TestFlywheelPreviewStructureMapping();
                TestPlayBaselineSeedValidates();
                TestM5F2PlayBaselineEquipmentData();
                TestM2PlayBaselineCustomsPackAndDirtyTag();
                TestM2RecipeRegistryLookup();
                TestHeadlessInitialization();

                Debug.Log("<color=green>====== [SUCCESS] 所有 SceneSeed P0 单元测试均成功通过！ =====</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"<color=red>====== [ERROR] SceneSeed P0 单元测试失败: {ex.Message} =====</color>\n{ex.StackTrace}");
                throw;
            }
        }

        private static void SetupPrefabRegistry()
        {
            PrefabRegistry.Clear();
            PrefabRegistry.Register("prefab_laotie", "Assets/Prefabs/Laotie.prefab");
            PrefabRegistry.Register("prefab_bread", "Assets/Prefabs/Bread.prefab");
            PrefabRegistry.Register("prefab_bed", "Assets/Prefabs/Bed.prefab");
            PrefabRegistry.Register("prefab_hut", "Assets/Prefabs/Hut.prefab");
            PrefabRegistry.Register("prefab_field", "Assets/Prefabs/Field.prefab");
            PrefabRegistry.Register("prefab_fireplace", "Assets/Prefabs/Fireplace.prefab");
            PrefabRegistry.Register("prefab_awang", "Assets/Prefabs/Awang.prefab");
            PrefabRegistry.Register("prefab_player", "Assets/Prefabs/Player.prefab");
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception($"[AssertFailed] {message}");
            }
        }

        private static void AssertFalse(bool condition, string message)
        {
            if (condition)
            {
                throw new Exception($"[AssertFailed] {message}");
            }
        }

        private static void TestSuccessHutScene()
        {
            Debug.Log("[Test] Running TestSuccessHutScene...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""hut_scene"",
                ""seed_value"": 42,
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut_interior"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut"",
                        ""position"": { ""x"": 15.0, ""y"": 0.0, ""z"": 0.0 }
                    },
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    },
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""tags"": [""tag_bed""],
                        ""numeric_props"": { ""comfort"": 5.0 },
                        ""prefab_id"": ""prefab_bed""
                    },
                    {
                        ""node_id"": ""bread_001"",
                        ""node_type"": ""Item"",
                        ""tags"": [""tag_food"", ""tag_consumable"", ""tag_pickable""],
                        ""numeric_props"": { ""nutrition"": 10.0 },
                        ""prefab_id"": ""prefab_bread""
                    },
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""position"": { ""x"": 15.0, ""y"": 0.0, ""z"": 0.0 },
                        ""prefab_id"": ""prefab_laotie""
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""house_hut"",
                        ""to"": ""loc_hut_interior"",
                        ""relation"": ""contains"",
                        ""category"": ""spatial""
                    },
                    {
                        ""from"": ""bed_001"",
                        ""to"": ""loc_hut_interior"",
                        ""relation"": ""located_in"",
                        ""category"": ""spatial""
                    },
                    {
                        ""from"": ""bread_001"",
                        ""to"": ""loc_hut_interior"",
                        ""relation"": ""located_in"",
                        ""category"": ""spatial""
                    },
                    {
                        ""from"": ""npc_laotie"",
                        ""to"": ""loc_hut_interior"",
                        ""relation"": ""located_in"",
                        ""category"": ""spatial""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            if (!report.is_valid)
            {
                var errors = report.issues != null
                    ? string.Join("; ", report.issues.FindAll(i => i.is_error).ConvertAll(i => $"{i.code}: {i.message}"))
                    : "(no error detail)";
                AssertTrue(false, $"Valid scene seed should pass validation. Errors: {errors}");
            }

            var graph = new WorldGraph();
            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, asset, out var loadRes);
            AssertTrue(loaded && loadRes.Success, "Loader should load valid asset successfully.");

            // Verify character loading
            var laotie = graph.GetNode("npc_laotie");
            AssertTrue(laotie != null, "Laotie should be in graph.");
            AssertTrue(laotie.NodeType == "Character", "Laotie node type mismatch.");
            AssertTrue(laotie.GetNumericProp("hp") == 100f, "Laotie hp mismatch.");

            // Verify bread loading as Item
            var bread = graph.GetNode("bread_001");
            AssertTrue(bread != null, "Bread should be in graph.");
            AssertTrue(bread.NodeType == "Item", "Bread should be Item node type.");

            Debug.Log("✔ [Test] TestSuccessHutScene Passed.");
        }

        private static void TestStructureMapping()
        {
            Debug.Log("[Test] Running TestStructureMapping...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""struct_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    },
                    {
                        ""node_id"": ""loc_hut_interior"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""house_hut"",
                        ""to"": ""loc_hut_interior"",
                        ""relation"": ""contains""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertTrue(report.is_valid, "Structure validation failed.");

            var graph = new WorldGraph();
            bool loaded = SceneSeedLoader.Load(graph, asset, out var loadRes);
            AssertTrue(loaded, "Loader failed to load structure.");

            var hutNode = graph.GetNode("house_hut");
            AssertTrue(hutNode != null, "Hut node should be loaded.");
            AssertTrue(hutNode.NodeType == "Object", "Structure NodeType must be mapped to Object.");
            AssertTrue(hutNode.HasTag("tag_structure"), "Structure must automatically get tag_structure.");

            Debug.Log("✔ [Test] TestStructureMapping Passed.");
        }

        private static void TestCanPickupForbidden()
        {
            Debug.Log("[Test] Running TestCanPickupForbidden...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""bread_001"",
                        ""node_type"": ""Item"",
                        ""tags"": [""can_pickup""],
                        ""prefab_id"": ""prefab_bread""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on can_* tags (forbidden ability tag).");
            bool foundForbiddenTag = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-10" && issue.is_error) foundForbiddenTag = true;
            }
            AssertTrue(foundForbiddenTag, "Validation issue missing V-10 forbidden-tag error.");

            Debug.Log("✔ [Test] TestCanPickupForbidden Passed.");
        }

        private static void TestBedWithoutComfort()
        {
            Debug.Log("[Test] Running TestBedWithoutComfort...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""tags"": [""tag_bed""],
                        ""prefab_id"": ""prefab_bed""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on tag_bed missing comfort (V-12).");
            bool foundV12 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-12" && issue.is_error) foundV12 = true;
            }
            AssertTrue(foundV12, "Validation issue missing comfort error V-12.");

            Debug.Log("✔ [Test] TestBedWithoutComfort Passed.");
        }

        private static void TestNpcWithoutHp()
        {
            Debug.Log("[Test] Running TestNpcWithoutHp...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""prefab_id"": ""prefab_laotie"",
                        ""string_props"": { ""loc_id"": ""loc_hut"" }
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on Character missing hp (V-09).");
            bool foundV09 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-09") foundV09 = true;
            }
            AssertTrue(foundV09, "Validation issue missing V-09 error.");

            Debug.Log("✔ [Test] TestNpcWithoutHp Passed.");
        }

        private static void TestEdgePointerInvalidNode()
        {
            Debug.Log("[Test] Running TestEdgePointerInvalidNode...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""prefab_id"": ""prefab_laotie"",
                        ""string_props"": { ""loc_id"": ""loc_hut"" }
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""npc_laotie"",
                        ""to"": ""loc_nonexistent"",
                        ""relation"": ""located_in""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on edge pointed to invalid node (V-02).");
            bool foundV02 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-02") foundV02 = true;
            }
            AssertTrue(foundV02, "Validation issue missing V-02 error.");

            Debug.Log("✔ [Test] TestEdgePointerInvalidNode Passed.");
        }

        private static void TestPrefabIdMismatch()
        {
            Debug.Log("[Test] Running TestPrefabIdMismatch...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""prefab_id"": ""prefab_wrong_id_invalid"",
                        ""string_props"": { ""loc_id"": ""loc_hut"" }
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on invalid prefab resolution (V-08).");
            bool foundV08 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-08" && issue.is_error && issue.message.Contains("unregistered"))
                    foundV08 = true;
            }
            AssertTrue(foundV08, "Validation issue missing V-08 error.");

            Debug.Log("✔ [Test] TestPrefabIdMismatch Passed.");
        }

        private static void TestDeprecatedSleepable()
        {
            Debug.Log("[Test] Running TestDeprecatedSleepable...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""tags"": [""tag_sleepable""],
                        ""prefab_id"": ""prefab_bed""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            bool foundV17 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-17" && !issue.is_error) foundV17 = true;
            }
            AssertTrue(foundV17, "Deprecated sleepable warning V-17 should be reported.");

            Debug.Log("✔ [Test] TestDeprecatedSleepable Passed.");
        }

        private static void TestHeldByInitialEdgeWarning()
        {
            Debug.Log("[Test] Running TestHeldByInitialEdgeWarning...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""prefab_id"": ""prefab_laotie"",
                        ""string_props"": { ""loc_id"": ""loc_hut"" }
                    },
                    {
                        ""node_id"": ""bread_001"",
                        ""node_type"": ""Item"",
                        ""prefab_id"": ""prefab_bread""
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""bread_001"",
                        ""to"": ""npc_laotie"",
                        ""relation"": ""held_by""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            bool foundV16 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-16" && !issue.is_error) foundV16 = true;
            }
            AssertTrue(foundV16, "Initial held_by edge warning V-16 should be reported.");

            Debug.Log("✔ [Test] TestHeldByInitialEdgeWarning Passed.");
        }

        private static void TestMissingZCoordinateWarning()
        {
            Debug.Log("[Test] Running TestMissingZCoordinateWarning...");

            string json = @"{
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut"",
                        ""position"": { ""x"": 12.0, ""y"": 4.0 }
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertTrue(report.is_valid, "Scene should still be valid even if Z is missing.");
            bool foundV07 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-07" && !issue.is_error) foundV07 = true;
            }
            AssertTrue(foundV07, "Missing Z coordinate warning V-07 should be reported.");

            var enode = SceneSeedValidator.ExpandNodes(asset)["loc_hut"];
            AssertTrue(enode.position.z == 0f, "Missing Z coordinate should default to 0f.");

            Debug.Log("✔ [Test] TestMissingZCoordinateWarning Passed.");
        }

        private static void TestValidatorErrorLoaderFail()
        {
            Debug.Log("[Test] Running TestValidatorErrorLoaderFail...");

            var graph = new WorldGraph();
            // Add a sentinel node first
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "sentinel_node", StringValue = "Object" });
            AssertTrue(graph.GetNode("sentinel_node") != null, "Sentinel node should be created.");

            // Malformed structure missing Location
            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""invalid_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertFalse(report.is_valid, "Should fail validator.");

            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, asset, out var loadRes);
            AssertFalse(loaded, "Loader must not apply changes when there is validator errors.");
            AssertTrue(loadRes.NodesWritten == 0, "No nodes should be written on error.");
            AssertTrue(graph.GetNode("sentinel_node") != null, "Graph must not be Cleared if validation fails.");

            Debug.Log("✔ [Test] TestValidatorErrorLoaderFail Passed.");
        }

        private static void TestConnectedToStructureError()
        {
            Debug.Log("[Test] Running TestConnectedToStructureError...");

            string json = @"{
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    },
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""loc_hut"",
                        ""to"": ""house_hut"",
                        ""relation"": ""connected_to""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "connected_to targeting non-Location should fail (V-19).");
            bool foundV19 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-19") foundV19 = true;
            }
            AssertTrue(foundV19, "Validation issue missing V-19 error.");

            Debug.Log("✔ [Test] TestConnectedToStructureError Passed.");
        }

        private static void TestLocatedInStructureError()
        {
            Debug.Log("[Test] Running TestLocatedInStructureError...");

            string json = @"{
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""prefab_id"": ""prefab_laotie""
                    },
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""npc_laotie"",
                        ""to"": ""house_hut"",
                        ""relation"": ""located_in""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "located_in targeting non-Location should fail (V-20).");
            bool foundV20 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-20") foundV20 = true;
            }
            AssertTrue(foundV20, "Validation issue missing V-20 error.");

            Debug.Log("✔ [Test] TestLocatedInStructureError Passed.");
        }

        private static void TestConflictingPossessionRelations()
        {
            Debug.Log("[Test] Running TestConflictingPossessionRelations...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_scene"",
                ""nodes"": [
                    {
                        ""node_id"": ""bread_001"",
                        ""node_type"": ""Item"",
                        ""tags"": [""tag_food""],
                        ""prefab_id"": ""prefab_bread""
                    },
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""prefab_id"": ""prefab_laotie"",
                        ""string_props"": { ""loc_id"": ""loc_hut"" }
                    }
                ],
                ""edges"": [
                    {
                        ""from"": ""bread_001"",
                        ""to"": ""npc_laotie"",
                        ""relation"": ""held_by""
                    },
                    {
                        ""from"": ""bread_001"",
                        ""to"": ""loc_hut"",
                        ""relation"": ""located_in""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out _);
            AssertFalse(report.is_valid, "Should fail on conflicting possession (V-13).");
            bool foundV13 = false;
            foreach (var issue in report.issues)
            {
                if (issue.code == "V-13") foundV13 = true;
            }
            AssertTrue(foundV13, "Validation issue missing V-13 error.");

            Debug.Log("✔ [Test] TestConflictingPossessionRelations Passed.");
        }

        private static void TestForbiddenFieldsInJson()
        {
            Debug.Log("[Test] Running TestForbiddenFieldsInJson...");

            string jsonWithPayload = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_payload"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""Payload"": { ""val"": 1.0 },
                        ""prefab_id"": ""prefab_hut""
                    }
                ]
            }";

            var r1 = SceneSeedValidator.Validate(jsonWithPayload, out _);
            AssertFalse(r1.is_valid, "Should fail when Payload exists in JSON.");

            string jsonWithCsharp = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_csharp"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""csharp_code"": ""Console.WriteLine();"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ]
            }";

            var r2 = SceneSeedValidator.Validate(jsonWithCsharp, out _);
            AssertFalse(r2.is_valid, "Should fail when csharp_code exists in JSON.");

            string jsonWithCode = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_code"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""code"": ""return 0;"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ]
            }";

            var r3 = SceneSeedValidator.Validate(jsonWithCode, out _);
            AssertFalse(r3.is_valid, "Should fail when code exists in JSON.");

            Debug.Log("✔ [Test] TestForbiddenFieldsInJson Passed.");
        }

        private static void TestStateWhitelist()
        {
            Debug.Log("[Test] Running TestStateWhitelist...");

            // available is in whitelist
            string jsonOk = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""valid_state"",
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""tags"": [""tag_bed""],
                        ""numeric_props"": { ""comfort"": 5.0 },
                        ""string_props"": { ""state"": ""available"" },
                        ""prefab_id"": ""prefab_bed""
                    }
                ]
            }";

            var r1 = SceneSeedValidator.Validate(jsonOk, out _);
            AssertTrue(r1.is_valid, "State 'available' should be allowed.");

            // purified is NOT in whitelist
            string jsonErr = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""invalid_state"",
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""tags"": [""tag_bed""],
                        ""numeric_props"": { ""comfort"": 5.0 },
                        ""string_props"": { ""state"": ""purified"" },
                        ""prefab_id"": ""prefab_bed""
                    }
                ]
            }";

            var r2 = SceneSeedValidator.Validate(jsonErr, out _);
            AssertFalse(r2.is_valid, "State 'purified' should be forbidden.");

            Debug.Log("✔ [Test] TestStateWhitelist Passed.");
        }

        private static void TestTemplateResolutionAndRules()
        {
            Debug.Log("[Test] Running TestTemplateResolutionAndRules...");

            // Test case 1: Missing template_id in registry -> V-21 Error
            string jsonV21 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_v21"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""template_id"": ""non_existent_tpl"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ]
            }";
            var repV21 = SceneSeedValidator.Validate(jsonV21, out _);
            AssertFalse(repV21.is_valid, "Should fail when template_id is missing from registry.");
            bool hasV21Error = false;
            foreach (var issue in repV21.issues)
            {
                if (issue.code == "V-21" && issue.is_error) hasV21Error = true;
            }
            AssertTrue(hasV21Error, "V-21 should be an error when template_id is unregistered.");

            // Test case 2: Explicit node/template type mismatch -> V-22 Error
            string jsonV22 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_v22"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Location"",
                        ""template_id"": ""tpl_char""
                    }
                ]
            }";
            var repV22 = SceneSeedValidator.Validate(jsonV22, out _);
            AssertFalse(repV22.is_valid, "Should fail when node type and template type mismatch.");
            bool hasV22Error = false;
            foreach (var issue in repV22.issues)
            {
                if (issue.code == "V-22" && issue.is_error) hasV22Error = true;
            }
            AssertTrue(hasV22Error, "V-22 should be reported for node type mismatch.");

            // Test case 3: Node inherits template type when node type is absent
            string jsonInheritType = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_inherit"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""template_id"": ""tpl_char"",
                        ""numeric_props"": { ""hp"": 100.0 }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""npc_laotie"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repInherit = SceneSeedValidator.Validate(jsonInheritType, out var assetInherit);
            AssertTrue(repInherit.is_valid, "Valid inheritance json should pass.");
            var expanded = SceneSeedValidator.ExpandNodes(assetInherit);
            AssertTrue(expanded.ContainsKey("npc_laotie"), "Should contain npc_laotie");
            AssertTrue(expanded["npc_laotie"].node_type == "Character", "Node type should be inherited from template.");

            // Test case 4: Merge priority: template hp=100 -> node hp=120 -> override hp=150 -> final hp=150
            string jsonMergePriority = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_merge"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie"",
                        ""numeric_props"": { ""hp"": 100.0 }
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""numeric_props"": { ""hp"": 120.0 },
                        ""overrides"": {
                            ""numeric_props"": { ""hp"": 150.0 }
                        }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""npc_laotie"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repMerge = SceneSeedValidator.Validate(jsonMergePriority, out var assetMerge);
            AssertTrue(repMerge.is_valid, "Valid merge json should pass.");
            var expandedMerge = SceneSeedValidator.ExpandNodes(assetMerge);
            AssertTrue(expandedMerge["npc_laotie"].numeric_props["hp"] == 150f, "hp should be overridden to 150.");

            // Test case 5: Tags merge by union
            string jsonTagsUnion = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_tags"",
                ""object_templates"": [
                    {
                        ""template_id"": ""tpl_bed"",
                        ""prefab_id"": ""prefab_bed"",
                        ""tags"": [""tag_bed""]
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Object"",
                        ""template_id"": ""tpl_bed"",
                        ""tags"": [""tag_furniture""],
                        ""numeric_props"": { ""comfort"": 10.0 },
                        ""overrides"": {
                            ""add_tags"": [""tag_usable""]
                        }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""bed_001"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repTags = SceneSeedValidator.Validate(jsonTagsUnion, out var assetTags);
            AssertTrue(repTags.is_valid, "Tags union json should pass.");
            var expandedTags = SceneSeedValidator.ExpandNodes(assetTags);
            var finalTags = expandedTags["bed_001"].tags;
            AssertTrue(finalTags.Contains("tag_bed"), "Should contain template tag.");
            AssertTrue(finalTags.Contains("tag_furniture"), "Should contain node tag.");
            AssertTrue(finalTags.Contains("tag_usable"), "Should contain override tag.");

            // Test case 6: Missing z becomes 0
            string jsonMissingZ = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_z"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut"",
                        ""position"": { ""x"": 1.0, ""y"": 2.0 }
                    }
                ]
            }";
            var repZ = SceneSeedValidator.Validate(jsonMissingZ, out var assetZ);
            AssertTrue(repZ.is_valid, "Missing z should only raise a warning, not failure.");
            var expandedZ = SceneSeedValidator.ExpandNodes(assetZ);
            AssertTrue(expandedZ["loc_hut"].position.z == 0f, "Missing z should default to 0.");

            // Test case 7: Explicit z remains explicit, including override z=0.5
            string jsonExplicitZ = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_z2"",
                ""nodes"": [
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut"",
                        ""position"": { ""x"": 1.0, ""y"": 2.0, ""z"": 0.3 },
                        ""overrides"": {
                            ""numeric_props"": { ""z"": 0.5 }
                        }
                    }
                ]
            }";
            var repExplicitZ = SceneSeedValidator.Validate(jsonExplicitZ, out var assetExplicitZ);
            AssertTrue(repExplicitZ.is_valid, "Explicit z overrides should pass.");
            var expandedExplicitZ = SceneSeedValidator.ExpandNodes(assetExplicitZ);
            AssertTrue(expandedExplicitZ["loc_hut"].position.z == 0.5f, "Override z should be 0.5f.");

            // Test case 8: Structure authoring loads as Object + tag_structure
            // Test case 9: Runtime graph contains no NodeType.Structure
            string jsonStructure = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_struct"",
                ""nodes"": [
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""prefab_id"": ""prefab_hut""
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""house_hut"", ""to"": ""loc_hut"", ""relation"": ""contains"" }
                ]
            }";
            var repStruct = SceneSeedValidator.Validate(jsonStructure, out var assetStruct);
            AssertTrue(repStruct.is_valid, "Structure should pass validation.");
            var graph = new WorldGraph();
            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, assetStruct, out _);
            AssertTrue(loaded, "Loader should load structure successfully.");
            var nodeInGraph = graph.GetNode("house_hut");
            AssertTrue(nodeInGraph != null, "house_hut should be in graph.");
            AssertTrue(nodeInGraph.NodeType == "Object", "Structure type must be converted to Object in runtime graph.");
            AssertTrue(nodeInGraph.HasTag("tag_structure"), "Structure should get tag_structure.");

            foreach (var node in graph.GetAllNodes())
            {
                AssertFalse(node.NodeType == "Structure", "Runtime graph must not contain NodeType.Structure.");
            }

            // Test case 10: Validation failure does not Clear existing graph
            graph.Clear();
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "persistent_node", StringValue = "Object" });
            AssertTrue(graph.GetNode("persistent_node") != null, "Precondition failed: persistent_node should exist.");
            bool loadedFail = SceneSeedLoader.FullReplaceLoad(graph, jsonV21, out _);
            AssertFalse(loadedFail, "Should not load invalid seed.");
            AssertTrue(graph.GetNode("persistent_node") != null, "Graph should not be cleared on validation failure.");

            // Test case 11: template_id does not leak into final GraphNode string props
            string jsonTemplateIdLeak = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_leak"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""position"": { ""x"": 1.0, ""y"": 2.0, ""z"": 0.0 }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""npc_laotie"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repLeak = SceneSeedValidator.Validate(jsonTemplateIdLeak, out var assetLeak);
            AssertTrue(repLeak.is_valid, "Valid template seed should pass validation.");
            graph.Clear();
            bool loadedLeak = SceneSeedLoader.FullReplaceLoad(graph, assetLeak, out _);
            AssertTrue(loadedLeak, "Loader should pass.");
            var laotieNode = graph.GetNode("npc_laotie");
            AssertTrue(laotieNode != null, "Laotie must exist.");
            AssertFalse(laotieNode.GetStringProp("template_id", null) != null, "template_id string prop must not exist in final graph node.");

            // Test case 12: template_id does not leak through node.string_props, template.string_props, or overrides.string_props
            string jsonLeakProps = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_leak_props"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie"",
                        ""string_props"": { ""template_id"": ""leak_template_val"" }
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""numeric_props"": { ""hp"": 100.0 },
                        ""string_props"": { ""template_id"": ""leak_node_val"" },
                        ""position"": { ""x"": 1.0, ""y"": 2.0, ""z"": 0.0 },
                        ""overrides"": {
                            ""string_props"": { ""template_id"": ""leak_override_val"" }
                        }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""npc_laotie"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repLeakProps = SceneSeedValidator.Validate(jsonLeakProps, out var assetLeakProps);
            AssertTrue(repLeakProps.is_valid, "Valid leak props seed should pass validation.");
            graph.Clear();
            bool loadedLeakProps = SceneSeedLoader.FullReplaceLoad(graph, assetLeakProps, out _);
            AssertTrue(loadedLeakProps, "Loader should pass.");
            var laotieNode2 = graph.GetNode("npc_laotie");
            AssertTrue(laotieNode2 != null, "Laotie must exist.");
            AssertFalse(laotieNode2.GetStringProp("template_id", null) != null, "template_id must not leak into final GraphNode string props via any path.");

            // Test case 13: Template position inheritance
            string jsonTemplatePos = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_tpl_pos"",
                ""character_templates"": [
                    {
                        ""template_id"": ""tpl_char"",
                        ""prefab_id"": ""prefab_laotie"",
                        ""position"": { ""x"": 10.0, ""y"": 20.0, ""z"": 30.0 }
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""npc_laotie_1"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char""
                    },
                    {
                        ""node_id"": ""npc_laotie_2"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""position"": { ""x"": 1.0, ""y"": 2.0 }
                    },
                    {
                        ""node_id"": ""npc_laotie_3"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""position"": { ""x"": 1.0, ""y"": 2.0, ""z"": 3.0 }
                    },
                    {
                        ""node_id"": ""npc_laotie_4"",
                        ""node_type"": ""Character"",
                        ""template_id"": ""tpl_char"",
                        ""position"": { ""x"": 1.0, ""y"": 2.0, ""z"": 3.0 },
                        ""overrides"": {
                            ""numeric_props"": { ""z"": 4.0 }
                        }
                    },
                    {
                        ""node_id"": ""loc_hut"",
                        ""node_type"": ""Location"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""edges"": [
                    { ""from"": ""npc_laotie_1"", ""to"": ""loc_hut"", ""relation"": ""located_in"" },
                    { ""from"": ""npc_laotie_2"", ""to"": ""loc_hut"", ""relation"": ""located_in"" },
                    { ""from"": ""npc_laotie_3"", ""to"": ""loc_hut"", ""relation"": ""located_in"" },
                    { ""from"": ""npc_laotie_4"", ""to"": ""loc_hut"", ""relation"": ""located_in"" }
                ]
            }";
            var repTemplatePos = SceneSeedValidator.Validate(jsonTemplatePos, out var assetTemplatePos);
            AssertTrue(repTemplatePos.is_valid, "Valid template position seed should pass validation.");
            var expandedTemplatePos = SceneSeedValidator.ExpandNodes(assetTemplatePos);

            var p1 = expandedTemplatePos["npc_laotie_1"].position;
            AssertTrue(p1.x == 10f && p1.y == 20f && p1.z == 30f, "npc_laotie_1 position inheritance failed.");

            var p2 = expandedTemplatePos["npc_laotie_2"].position;
            AssertTrue(p2.x == 1f && p2.y == 2f && p2.z == 30f, "npc_laotie_2 position inheritance failed, missing z should not be covered with 0.");

            var p3 = expandedTemplatePos["npc_laotie_3"].position;
            AssertTrue(p3.x == 1f && p3.y == 2f && p3.z == 3f, "npc_laotie_3 position override failed.");

            var p4 = expandedTemplatePos["npc_laotie_4"].position;
            AssertTrue(p4.x == 1f && p4.y == 2f && p4.z == 4f, "npc_laotie_4 override failed.");

            // Test case 14: object_template + node_type Item/Resource must trigger V-22 Error
            string jsonV22Item = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_v22_item"",
                ""object_templates"": [
                    {
                        ""template_id"": ""tpl_bed"",
                        ""prefab_id"": ""prefab_bed""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""bed_001"",
                        ""node_type"": ""Item"",
                        ""template_id"": ""tpl_bed""
                    }
                ]
            }";
            var repV22Item = SceneSeedValidator.Validate(jsonV22Item, out _);
            AssertFalse(repV22Item.is_valid, "Should fail when ObjectTemplate is referenced by Item node_type.");
            bool hasV22ItemError = false;
            foreach (var issue in repV22Item.issues)
            {
                if (issue.code == "V-22" && issue.is_error) hasV22ItemError = true;
            }
            AssertTrue(hasV22ItemError, "V-22 should be reported when ObjectTemplate is referenced by Item node_type.");

            string jsonV22Resource = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""test_v22_res"",
                ""object_templates"": [
                    {
                        ""template_id"": ""tpl_wood"",
                        ""prefab_id"": ""prefab_wood""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""wood_001"",
                        ""node_type"": ""Resource"",
                        ""template_id"": ""tpl_wood""
                    }
                ]
            }";
            var repV22Res = SceneSeedValidator.Validate(jsonV22Resource, out _);
            AssertFalse(repV22Res.is_valid, "Should fail when ObjectTemplate is referenced by Resource node_type.");
            bool hasV22ResError = false;
            foreach (var issue in repV22Res.issues)
            {
                if (issue.code == "V-22" && issue.is_error) hasV22ResError = true;
            }
            AssertTrue(hasV22ResError, "V-22 should be reported when ObjectTemplate is referenced by Resource node_type.");

            Debug.Log("✔ [Test] TestTemplateResolutionAndRules Passed.");
        }

        private static void TestDesignConfigRegistry()
        {
            Debug.Log("[Test] Running TestDesignConfigRegistry...");

            // Construct registry
            var whitelist = new List<string> { "tag_pickable", "tag_consumable", "tag_bed", "tag_weapon", "tag_furniture" };
            var tags = new TagRegistry(whitelist);

            var propDefs = new List<PropDefinition>
            {
                new PropDefinition { Key = "hp", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Character" }, NumericMin = 0f, NumericMax = 150f, IsRequired = true },
                new PropDefinition { Key = "durability", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "Object" }, NumericMin = 0f, NumericMax = 100f },
                new PropDefinition { Key = "name", Kind = PropKind.String, AllowedNodeTypes = new List<string> { "Character", "Object", "Location" } },
                new PropDefinition { Key = "x", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } },
                new PropDefinition { Key = "y", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } },
                new PropDefinition { Key = "z", Kind = PropKind.Numeric, AllowedNodeTypes = new List<string> { "All" } }
            };
            var schema = new SchemaRegistry(propDefs);

            var characterTemplate = new CharacterTemplate
            {
                template_id = "tpl_char",
                prefab_id = "prefab_laotie",
                numeric_props = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { { "hp", 100f } }
            };
            var objectTemplate = new ObjectTemplate
            {
                template_id = "tpl_obj",
                prefab_id = "prefab_bread",
                tags = new List<string> { "tag_pickable" }
            };
            var structureTemplate = new StructureTemplate
            {
                template_id = "tpl_struct",
                prefab_id = "prefab_hut",
                tags = new List<string> { "tag_furniture" }
            };

            var templates = new List<TemplateBase> { characterTemplate, objectTemplate, structureTemplate };
            var templateReg = new TemplateRegistry(templates);

            var registry = new DesignConfigRegistry(tags, schema, templateReg);

            // T1: can_fly tag -> V-10 Error
            string jsonT1 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t1"",
                ""nodes"": [
                    { ""node_id"": ""char1"", ""node_type"": ""Character"", ""prefab_id"": ""prefab_laotie"", ""tags"": [""can_fly""], ""numeric_props"": { ""hp"": 100.0 } }
                ]
            }";
            var repT1 = SceneSeedValidator.Validate(jsonT1, registry, out _);
            AssertFalse(repT1.is_valid, "can_fly tag should be forbidden.");
            bool hasV10 = false;
            foreach (var issue in repT1.issues) { if (issue.code == "V-10" && issue.is_error) hasV10 = true; }
            AssertTrue(hasV10, "Should report V-10 Error for forbidden tag.");

            // T2: indoor legacy tag -> V-11 passes
            string jsonT2 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t2"",
                ""nodes"": [
                    { ""node_id"": ""loc1"", ""node_type"": ""Location"", ""prefab_id"": ""prefab_hut"", ""tags"": [""indoor""] }
                ]
            }";
            var repT2 = SceneSeedValidator.Validate(jsonT2, registry, out _);
            AssertTrue(repT2.is_valid, "Legacy tag indoor should pass validation.");

            // T3: unknown tag tag_mithril -> V-11 Error
            string jsonT3 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t3"",
                ""nodes"": [
                    { ""node_id"": ""loc1"", ""node_type"": ""Location"", ""prefab_id"": ""prefab_hut"", ""tags"": [""tag_mithril""] }
                ]
            }";
            var repT3 = SceneSeedValidator.Validate(jsonT3, registry, out _);
            AssertFalse(repT3.is_valid, "Unregistered tag tag_mithril should fail validation.");
            bool hasV11 = false;
            foreach (var issue in repT3.issues) { if (issue.code == "V-11" && issue.is_error) hasV11 = true; }
            AssertTrue(hasV11, "Should report V-11 Error for unregistered tag.");

            // T4: numeric prop key magic_power not registered -> V-24 Error
            string jsonT4 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t4"",
                ""nodes"": [
                    { ""node_id"": ""loc1"", ""node_type"": ""Location"", ""prefab_id"": ""prefab_hut"", ""numeric_props"": { ""magic_power"": 100.0 } }
                ]
            }";
            var repT4 = SceneSeedValidator.Validate(jsonT4, registry, out _);
            AssertFalse(repT4.is_valid, "Unregistered property key magic_power should fail validation.");
            bool hasV24 = false;
            foreach (var issue in repT4.issues) { if (issue.code == "V-24" && issue.is_error) hasV24 = true; }
            AssertTrue(hasV24, "Should report V-24 Error for unregistered key.");

            // T5: hp=200 but schema max=150 -> V-26 Error
            string jsonT5 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t5"",
                ""nodes"": [
                    { ""node_id"": ""char1"", ""node_type"": ""Character"", ""prefab_id"": ""prefab_laotie"", ""numeric_props"": { ""hp"": 200.0 } }
                ]
            }";
            var repT5 = SceneSeedValidator.Validate(jsonT5, registry, out _);
            AssertFalse(repT5.is_valid, "Property value out of bounds should fail validation.");
            bool hasV26 = false;
            foreach (var issue in repT5.issues) { if (issue.code == "V-26" && issue.is_error) hasV26 = true; }
            AssertTrue(hasV26, "Should report V-26 Error for value out of bounds.");

            // T6: unknown template_id -> V-21 Error
            string jsonT6 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t6"",
                ""nodes"": [
                    { ""node_id"": ""char1"", ""node_type"": ""Character"", ""template_id"": ""unknown_tpl"" }
                ]
            }";
            var repT6 = SceneSeedValidator.Validate(jsonT6, registry, out _);
            AssertFalse(repT6.is_valid, "Unknown template_id should fail validation.");
            bool hasV21 = false;
            foreach (var issue in repT6.issues) { if (issue.code == "V-21" && issue.is_error) hasV21 = true; }
            AssertTrue(hasV21, "Should report V-21 Error for unknown template.");

            // T7: node type Character, template type Object -> V-22 Error
            string jsonT7 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t7"",
                ""nodes"": [
                    { ""node_id"": ""char1"", ""node_type"": ""Character"", ""template_id"": ""tpl_obj"", ""numeric_props"": { ""hp"": 100.0 } }
                ]
            }";
            var repT7 = SceneSeedValidator.Validate(jsonT7, registry, out _);
            AssertFalse(repT7.is_valid, "Mismatched node-template type should fail validation.");
            bool hasV22 = false;
            foreach (var issue in repT7.issues) { if (issue.code == "V-22" && issue.is_error) hasV22 = true; }
            AssertTrue(hasV22, "Should report V-22 Error for type mismatch.");

            // T8: StructureTemplate -> expanded type Object + tag_structure
            string jsonT8 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t8"",
                ""nodes"": [
                    { ""node_id"": ""hut1"", ""node_type"": ""Structure"", ""template_id"": ""tpl_struct"" },
                    { ""node_id"": ""loc1"", ""node_type"": ""Location"", ""prefab_id"": ""prefab_hut"" }
                ],
                ""edges"": [
                    { ""from"": ""hut1"", ""to"": ""loc1"", ""relation"": ""contains"" }
                ]
            }";
            var repT8 = SceneSeedValidator.Validate(jsonT8, registry, out var assetT8);
            AssertTrue(repT8.is_valid, "Structure validation should pass.");
            var expanded = registry.Templates.Merge("tpl_struct", assetT8.nodes[0]);
            AssertTrue(expanded.node_type == "Object", "Structure type must be converted to Object.");
            AssertTrue(expanded.tags.Contains("tag_structure"), "Structure should get tag_structure.");

            // T9: valid seed load succeeds
            var graph = new WorldGraph();
            string jsonT9 = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""t9"",
                ""nodes"": [
                    { ""node_id"": ""char1"", ""node_type"": ""Character"", ""template_id"": ""tpl_char"" },
                    { ""node_id"": ""loc1"", ""node_type"": ""Location"", ""prefab_id"": ""prefab_hut"" }
                ],
                ""edges"": [
                    { ""from"": ""char1"", ""to"": ""loc1"", ""relation"": ""located_in"" }
                ]
            }";
            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, jsonT9, registry, out var lr);
            AssertTrue(loaded, "Load should succeed for valid seed.");
            AssertTrue(graph.GetNode("char1") != null, "char1 node should be written to graph.");

            // T10: validation failure -> graph NOT cleared
            graph.Clear();
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "persistent_node", StringValue = "Object" });
            bool loadedFail = SceneSeedLoader.FullReplaceLoad(graph, jsonT6, registry, out _);
            AssertFalse(loadedFail, "Load should fail for invalid seed.");
            AssertTrue(graph.GetNode("persistent_node") != null, "Previous graph data must be preserved on validation failure.");

            Debug.Log("✔ [Test] TestDesignConfigRegistry Passed.");
        }

        private static void TestExpandNodesStructureMapping()
        {
            Debug.Log("[Test] Running TestExpandNodesStructureMapping...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""struct_scene"",
                ""structure_templates"": [
                    {
                        ""template_id"": ""tpl_hut"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""template_id"": ""tpl_hut""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertTrue(report.is_valid, "Structure validation failed.");

            // Directly call SceneSeedValidator.ExpandNodes(asset)
            var expanded = SceneSeedValidator.ExpandNodes(asset);
            AssertTrue(expanded.ContainsKey("house_hut"), "house_hut should exist in expanded nodes.");

            var node = expanded["house_hut"];
            AssertTrue(node.node_type == "Object", $"Expanded Structure node_type must be Object, got '{node.node_type}'.");
            AssertTrue(node.tags.Contains("tag_structure"), "Expanded Structure tags must contain 'tag_structure'.");

            Debug.Log("✔ [Test] TestExpandNodesStructureMapping Passed.");
        }

        private static void TestFlywheelPreviewStructureMapping()
        {
            Debug.Log("[Test] Running TestFlywheelPreviewStructureMapping...");

            string json = @"{
                ""schema_version"": ""1.0"",
                ""scene_id"": ""struct_scene"",
                ""structure_templates"": [
                    {
                        ""template_id"": ""tpl_hut"",
                        ""prefab_id"": ""prefab_hut""
                    }
                ],
                ""nodes"": [
                    {
                        ""node_id"": ""house_hut"",
                        ""node_type"": ""Structure"",
                        ""template_id"": ""tpl_hut""
                    }
                ]
            }";

            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertTrue(report.is_valid, "Structure validation failed.");

            // Generate preview report
            string preview = FlywheelPreviewGenerator.GeneratePreview(asset, report);

            // The preview should show "类型: Object" and have "tag_structure" tag, and should NOT contain "类型: Structure"
            AssertTrue(preview.Contains("类型: Object"), "Preview should output '类型: Object'.");
            AssertTrue(preview.Contains("tag_structure"), "Preview should list 'tag_structure' capability tag.");
            AssertFalse(preview.Contains("类型: Structure"), "Preview should NOT output '类型: Structure'.");

            Debug.Log("✔ [Test] TestFlywheelPreviewStructureMapping Passed.");
        }

        private static void TestPlayBaselineSeedValidates()
        {
            Debug.Log("[Test] Running TestPlayBaselineSeedValidates...");

            string json = PlayBaselineSeedSource.GetBaselineJson();
            var report = SceneSeedValidator.Validate(json, out var asset);

            if (!report.is_valid)
            {
                string errors = "";
                foreach (var issue in report.issues)
                {
                    errors += $"[{issue.code}] {issue.message}; ";
                }
                AssertTrue(report.is_valid, $"Play baseline seed validation failed: {errors}");
            }

            var graph = new WorldGraph();
            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, asset, out var loadRes);
            AssertTrue(loaded && loadRes.Success, "FullReplaceLoad of play baseline seed must succeed.");

            // Confirm key baseline nodes are loaded correctly
            AssertTrue(graph.GetNode("player") != null, "Player node should exist in graph.");
            AssertTrue(graph.GetNode("npc_awang") != null, "npc_awang node should exist in graph.");
            AssertTrue(graph.GetNode("bread") != null, "bread node should exist in graph.");

            Debug.Log("✔ [Test] TestPlayBaselineSeedValidates Passed.");
        }

        private static void TestM5F2PlayBaselineEquipmentData()
        {
            Debug.Log("[Test] Running TestM5F2PlayBaselineEquipmentData...");

            string json = PlayBaselineSeedSource.GetBaselineJson();
            var report = SceneSeedValidator.Validate(json, out var asset);
            AssertTrue(report.is_valid && asset != null, "PlayBaseline JSON must validate before M5 F2 data checks.");

            var graph = new WorldGraph();
            bool loaded = SceneSeedLoader.FullReplaceLoad(graph, asset, out var loadRes);
            AssertTrue(loaded && loadRes.Success, "PlayBaseline must load before M5 F2 data checks.");

            var player = graph.GetNode("player");
            var charm = graph.GetNode("charm");
            AssertTrue(player != null, "M5 F2 baseline requires player node.");
            AssertTrue(charm != null, "M5 F2 baseline requires charm node.");
            AssertTrue(player.GetNumericProp("carry_capacity", 0f) >= 1f, "M5 F2 baseline player carry_capacity must allow pickup.");
            AssertTrue(string.IsNullOrEmpty(player.GetStringProp("equipped_item", "")), "M5 F2 baseline must start with empty equipped_item.");
            AssertTrue(charm.HasTag("tag_pickable"), "M5 F2 baseline charm must be tag_pickable.");
            AssertTrue(charm.HasTag("tag_equippable"), "M5 F2 baseline charm must be tag_equippable.");
            AssertTrue(string.IsNullOrEmpty(charm.GetStringProp("holder_id", "")), "M5 F2 baseline charm must not start held.");
            AssertTrue(graph.GetInEdges("player", "held_by").Count == 0, "M5 F2 baseline player must not start holding an item.");

            bool charmLocated = false;
            foreach (var edge in graph.GetOutEdges("charm", "located_in"))
            {
                if (edge.ToId == "loc_field")
                {
                    charmLocated = true;
                    break;
                }
            }
            AssertTrue(charmLocated, "M5 F2 baseline charm must start located_in loc_field.");

            var chest = graph.GetNode("chest");
            AssertTrue(chest != null, "M5 F3 baseline requires chest node.");
            AssertTrue(chest.HasTag("tag_container"), "M5 F3 baseline chest must be tag_container.");
            AssertTrue(!chest.HasTag("tag_pickable"), "M5 F3 baseline chest must not be tag_pickable.");

            Debug.Log("[m5_f2.baseline_data] SUCCESS");
            Debug.Log("✔ [Test] TestM5F2PlayBaselineEquipmentData Passed.");
        }

        private static void TestM2PlayBaselineCustomsPackAndDirtyTag()
        {
            Debug.Log("[Test] Running TestM2PlayBaselineCustomsPackAndDirtyTag...");

            Guishan.Brain.Config.ConfigRegistry.Clear();
            var pack = PlayBaselineDesignConfig.Create(null);
            Guishan.Brain.Config.ConfigRegistry.LoadDesignConfig(pack);

            AssertTrue(
                Guishan.Brain.Config.ConfigRegistry.TryGetLoadedDesignConfig(out var loaded),
                "TryGetLoadedDesignConfig must succeed after LoadDesignConfig.");
            AssertTrue(ReferenceEquals(loaded, pack), "Loaded customs should be the PlayBaseline pack instance.");

            string json = PlayBaselineSeedSource.GetBaselineJson();
            var registry = SceneSeedLoader.ResolveRegistry(null);
            var report = SceneSeedValidator.Validate(json, registry, out var asset);
            AssertTrue(report.is_valid && asset != null, "PlayBaseline JSON must validate against PlayBaselineDesignConfig pack.");

            var graph = new WorldGraph();
            bool loadedOk = SceneSeedLoader.FullReplaceLoad(graph, json, out var loadRes);
            AssertTrue(loadedOk && loadRes.Success, "Loader default path must succeed with explicitly loaded M2 pack.");
            AssertTrue(graph.GetNode("bread") != null, "bread must be written when customs pack allows Baseline tags.");

            string dirtyJson = json.Replace("\"tag_food\"", "\"tag_not_in_whitelist_zzz\"");
            AssertTrue(dirtyJson.Contains("tag_not_in_whitelist_zzz"), "Dirty tag injection must modify JSON.");

            Guishan.Brain.Config.ConfigRegistry.Clear();
            Guishan.Brain.Config.ConfigRegistry.LoadDesignConfig(PlayBaselineDesignConfig.Create(null));
            var dirtyGraph = new WorldGraph();
            dirtyGraph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "keep_me", StringValue = "Location" });
            bool dirtyLoad = SceneSeedLoader.FullReplaceLoad(dirtyGraph, dirtyJson, out var dirtyRes);
            AssertFalse(dirtyLoad || dirtyRes.Success, "Dirty unknown tag must fail Load.");
            AssertTrue(dirtyGraph.GetNode("keep_me") != null, "Failed load must not clear pre-existing graph via success path.");
            AssertTrue(dirtyGraph.GetNode("bread") == null, "Failed load must not write baseline bread node.");

            Guishan.Brain.Config.ConfigRegistry.Clear();
            Debug.Log("✔ [Test] TestM2PlayBaselineCustomsPackAndDirtyTag Passed.");
        }

        /// <summary>
        /// M2 Slice B：配置侧 RecipeRegistry Lookup + 未登记 fail-loud。
        /// L1-static only — 不挂 SliceProbeRunner；runtime_semantics = PENDING。
        /// </summary>
        private static void TestM2RecipeRegistryLookup()
        {
            Debug.Log("[Test] Running TestM2RecipeRegistryLookup...");

            Guishan.Brain.Config.ConfigRegistry.Clear();
            var pack = RecipeRegistry.CreatePlayBaseline();
            Guishan.Brain.Config.ConfigRegistry.LoadRecipeRegistry(pack);

            AssertTrue(
                Guishan.Brain.Config.ConfigRegistry.TryGetLoadedRecipeRegistry(out var loaded),
                "TryGetLoadedRecipeRegistry must succeed after LoadRecipeRegistry.");
            AssertTrue(ReferenceEquals(loaded, pack), "Loaded recipes should be the PlayBaseline pack instance.");

            AssertTrue(
                pack.Lookup(RecipeRegistry.BaselineConsumeFoodRecipeId, out var def),
                "Baseline consume-food recipe must Lookup.");
            AssertTrue(def != null && def.ActionId == "consume", "Baseline recipe action_id must be consume.");

            RecipeDefinition required = pack.Require(RecipeRegistry.BaselineConsumeFoodRecipeId);
            AssertTrue(required.RecipeId == RecipeRegistry.BaselineConsumeFoodRecipeId, "Require must return Baseline id.");

            bool threw = false;
            try
            {
                pack.Require("recipe_not_registered_zzz");
            }
            catch (KeyNotFoundException)
            {
                threw = true;
            }

            AssertTrue(threw, "Unregistered recipe_id must fail-loud via Require KeyNotFoundException.");

            Guishan.Brain.Config.ConfigRegistry.Clear();
            Debug.Log("✔ [Test] TestM2RecipeRegistryLookup Passed.");
        }

        private static void TestHeadlessInitialization()
        {
            Debug.Log("[Test] Running TestHeadlessInitialization...");

            var graph = new WorldGraph();

            // Initialize Scheduler, Router & OrderBoard with graph
            Guishan.Execution.ActionScheduler.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerOrderBoard.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerOrderBoard.Instance.SetControlledActor("player");
            Guishan.Brain.Translation.PlayerCommandRouter.Instance.Initialize(graph);
            Guishan.Brain.Translation.PlayerCommandRouter.Instance.PlayerId = "player";

            // Add player node to graph to prevent player_not_found error
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = "player", StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "hp", FloatValue = 100f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = "player", Key = "z", FloatValue = 0f });

            // Create a GroundClick InputSignal
            var signal = new InputSignal
            {
                Type = SignalType.ClickType,
                Key = "GroundClick",
                Parameters = new Dictionary<string, string>
                {
                    { "x", "5.0" },
                    { "y", "5.0" },
                    { "z", "0.0" }
                }
            };

            // Call RouteClick and verify it queues a move_to action
            string rejectReason;
            bool routed = Guishan.Brain.Translation.PlayerCommandRouter.Instance.RouteClick(signal, out rejectReason);
            AssertTrue(routed, $"Should successfully route GroundClick, but rejected: {rejectReason}");
            AssertTrue(Guishan.Execution.ActionScheduler.Instance.PendingQueue.Count > 0, "Move action request must be enqueued in pending queue.");

            // Clear pending queues for safety
            Guishan.Execution.ActionScheduler.Instance.Clear();

            Debug.Log("✔ [Test] TestHeadlessInitialization Passed.");
        }
    }
}
