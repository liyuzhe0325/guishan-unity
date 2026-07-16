using System;
using System.Reflection;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    public class ConsumeRoutePlaySmoke : MonoBehaviour
    {
        public bool RunOnStart = true;

        private bool _hasRun;
        private string _status = "PENDING";

        private void Start()
        {
            if (RunOnStart)
            {
                RunSmoke();
            }
        }

        [ContextMenu("Run Consume Route Smoke")]
        public void RunSmoke()
        {
            if (_hasRun) return;
            _hasRun = true;
            _status = "RUNNING";
            Debug.LogWarning("[ConsumeRoutePlaySmoke][START] Running Scheduler -> ConsumeProcess smoke.");

            try
            {
                ExecuteConsumeRoute();
                _status = "PASS";
                Debug.LogWarning("[ConsumeRoutePlaySmoke][PASS] Scheduler -> ConsumeProcess -> Atomic consume succeeded.");
            }
            catch (Exception ex)
            {
                _status = "FAIL";
                Debug.LogError($"[ConsumeRoutePlaySmoke][FAIL] {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        private void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = _status == "PASS" ? Color.green : (_status == "FAIL" ? Color.red : Color.yellow);
            GUI.Label(new Rect(16, 16, 720, 40), $"CONSUME SMOKE: {_status}", style);
        }

        private static void ExecuteConsumeRoute()
        {
            WorldGraph graph = new WorldGraph();
            string actorId = "play_smoke_consumer";
            string foodId = "play_smoke_bread";
            ActionScheduler scheduler = CreateIsolatedScheduler();
            scheduler.Initialize(graph);

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = actorId, StringValue = "Character" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "x", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "y", FloatValue = 0f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = actorId, Key = "hunger", FloatValue = 70f });

            graph.ApplyChange(new WorldChange { Type = ChangeType.AddNode, NodeId = foodId, StringValue = "Item" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.AddTag, NodeId = foodId, Key = "tag_food" });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = foodId, Key = "nutrition", FloatValue = 40f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = foodId, Key = "hp", FloatValue = 10f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = foodId, Key = "amount", FloatValue = 1f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = foodId, Key = "x", FloatValue = 0.5f });
            graph.ApplyChange(new WorldChange { Type = ChangeType.ModifyNumericProp, NodeId = foodId, Key = "y", FloatValue = 0f });

            var request = new ActionRequest("consume", actorId, foodId, "play_smoke", Time.time);
            scheduler.EnqueueRequest(request);
            scheduler.Tick(0.1f);

            if (scheduler.PendingQueue.Count != 0)
            {
                throw new Exception("Consume request remained in pending queue.");
            }

            if (scheduler.ActiveProcesses.Count != 0)
            {
                throw new Exception("ConsumeProcess did not finalize.");
            }

            var actor = graph.GetNode(actorId);
            var food = graph.GetNode(foodId);
            float hunger = actor.GetNumericProp("hunger");
            float hungerSatisfied = actor.GetNumericProp("hunger_satisfied");
            float foodHp = food.GetNumericProp("hp");
            float foodAmount = food.GetNumericProp("amount");

            if (Mathf.Abs(hunger - 30f) > 0.001f)
            {
                throw new Exception($"Expected hunger=30 after consume, got {hunger}.");
            }

            if (Mathf.Abs(hungerSatisfied - 1f) > 0.001f)
            {
                throw new Exception("Expected hunger_satisfied=1 after consume.");
            }

            if (foodHp != 0f || foodAmount != 0f || !food.HasTag("consumed"))
            {
                throw new Exception("Food was not marked consumed by Scheduler route.");
            }
        }

        private static ActionScheduler CreateIsolatedScheduler()
        {
            var constructor = typeof(ActionScheduler).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);

            if (constructor == null)
            {
                throw new Exception("ActionScheduler private constructor was not found.");
            }

            return (ActionScheduler)constructor.Invoke(null);
        }
    }
}
