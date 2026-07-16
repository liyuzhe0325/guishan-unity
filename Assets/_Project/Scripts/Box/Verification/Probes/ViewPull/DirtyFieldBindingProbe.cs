using System;
using UnityEngine;
using Guishan.Box;
using Guishan.View;

namespace Guishan.Box.Verification.Probes.ViewPull
{
    /// <summary>
    /// GSHC Phase 3.2 — Test22F logic migrated from BoxVerification.RunViewFieldBindingTest (archaeology unchanged).
    /// </summary>
    public class DirtyFieldBindingProbe : ISliceProbe
    {
        public string ProbeId => "view_pull.dirty_field_binding";

        public ProbeResult Run(SliceProbeContext context)
        {
            try
            {
                RunAssertions(context);
                return ProbeResult.Pass(ProbeId);
            }
            catch (Exception ex)
            {
                return ProbeResult.Fail(ProbeId, ex.Message);
            }
        }

        private static void RunAssertions(SliceProbeContext context)
        {
            WorldGraph viewGraph = context.CreateIsolatedGraph();
            const string actorId = "view_field_actor";

            viewGraph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = actorId,
                NodeType = "Character",
                Category = "character",
                PositionValue = new Vector3(2f, 0f, 3f)
            });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "name", StringValue = "Laotie View Probe" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "state", StringValue = "burning" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "prefab_id", StringValue = "prefab_missing_view_probe" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = actorId, Key = "prefab_path", StringValue = "Assets/Prefabs/MissingViewProbe.prefab" });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "hp", FloatValue = 75f });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "stamina", FloatValue = 40f });
            viewGraph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = actorId, Key = "tag_view_probe" });

            SyncPackage pkg = viewGraph.GetLatestPackage();
            if (pkg == null || pkg.Entities.Count != 1)
            {
                throw new Exception("[Test 22F-1] Character dirty package was not emitted on the default food-slice path.");
            }

            DirtyEntitySnapshot snap = pkg.Entities[0];
            if (snap.EntityId != actorId || snap.NodeType != "Character" || snap.Name != "Laotie View Probe" || snap.State != "burning")
            {
                throw new Exception("[Test 22F-2] Snapshot string fields were not copied from WorldGraph.");
            }
            if (!snap.HasHP || !snap.HasStamina || !Approximately(snap.HP, 75f) || !Approximately(snap.Stamina, 40f))
            {
                throw new Exception("[Test 22F-3] Snapshot HP/Stamina fields were not copied from WorldGraph.");
            }
            if (!snap.Tags.Contains("tag_view_probe") || snap.PrefabId != "prefab_missing_view_probe" || snap.PrefabPath != "Assets/Prefabs/MissingViewProbe.prefab")
            {
                throw new Exception("[Test 22F-4] Snapshot tags or prefab fields were not copied from WorldGraph.");
            }

            GameObject viewGo = new GameObject("ViewFieldBinding_Test");
            var view = viewGo.AddComponent<EntityView>();
            view.ApplySnapshot(snap);

            if (view.CachedSnapshot.EntityId != actorId ||
                view.CachedSnapshot.NodeType != "Character" ||
                view.CachedSnapshot.Name != "Laotie View Probe" ||
                view.CachedSnapshot.State != "burning" ||
                !view.CachedSnapshot.Tags.Contains("tag_view_probe"))
            {
                throw new Exception("[Test 22F-5] EntityView did not cache snapshot identity/state/tag fields.");
            }
            if (!view.CachedSnapshot.HasHP || !view.CachedSnapshot.HasStamina ||
                !Approximately(view.CachedSnapshot.HP, 75f) ||
                !Approximately(view.CachedSnapshot.Stamina, 40f))
            {
                throw new Exception("[Test 22F-6] EntityView did not cache HP/Stamina fields.");
            }
            if (view.HPSlider == null || !view.HPSlider.gameObject.activeSelf || !Approximately(view.HPSlider.value, 0.75f))
            {
                throw new Exception("[Test 22F-7] EntityView HP slider did not reflect the snapshot.");
            }
            if (view.StaminaSlider == null || !view.StaminaSlider.gameObject.activeSelf || !Approximately(view.StaminaSlider.value, 0.4f))
            {
                throw new Exception("[Test 22F-8] EntityView Stamina slider did not reflect the snapshot.");
            }
            if (view.InfoTextMesh == null ||
                !view.InfoTextMesh.text.Contains("Laotie View Probe") ||
                !view.InfoTextMesh.text.Contains("burning"))
            {
                throw new Exception("[Test 22F-9] EntityView info text did not include name and state.");
            }

            string infoTextBeforePositionOnly = view.InfoTextMesh.text;
            float hpBeforePositionOnly = view.HPSlider.value;
            float staminaBeforePositionOnly = view.StaminaSlider.value;

            DirtyEntitySnapshot positionOnly = new DirtyEntitySnapshot
            {
                EntityId = actorId,
                Position = new Vector3(90f, 0f, 90f),
                Version = snap.Version + 1,
                PositionOnly = true,
                NodeType = "Character"
            };
            view.ApplySnapshot(positionOnly);

            if (view.TargetPosition != positionOnly.Position)
            {
                throw new Exception("[Test 22F-10] PositionOnly snapshot did not update TargetPosition.");
            }
            if (view.InfoTextMesh.text != infoTextBeforePositionOnly ||
                !Approximately(view.HPSlider.value, hpBeforePositionOnly) ||
                !Approximately(view.StaminaSlider.value, staminaBeforePositionOnly))
            {
                throw new Exception("[Test 22F-11] PositionOnly snapshot should not overwrite UI text or slider presentation.");
            }

            SyncPackagePool.ReleasePackage(pkg);
            UnityEngine.Object.DestroyImmediate(viewGo);

            WorldGraph locationGraph = context.CreateIsolatedGraph();
            locationGraph.ApplyChange(new WorldChange
            {
                Type = ChangeType.AddNode,
                NodeId = "loc_view_boundary",
                NodeType = "Location",
                Category = "location",
                PositionValue = Vector3.zero
            });
            locationGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "loc_view_boundary", Key = "prefab_id", StringValue = "prefab_hut" });
            locationGraph.ApplyChange(new WorldChange { Type = ChangeType.ModifyStringProp, NodeId = "loc_view_boundary", Key = "prefab_path", StringValue = "Assets/Prefabs/Hut.prefab" });

            SyncPackage locationPkg = locationGraph.GetLatestPackage();
            if (locationPkg != null)
            {
                SyncPackagePool.ReleasePackage(locationPkg);
                throw new Exception("[Test 22F-12] Location should not be emitted by the current dirty View package whitelist.");
            }
        }

        private static bool Approximately(float a, float b)
        {
            return Mathf.Abs(a - b) <= 0.001f;
        }
    }
}
