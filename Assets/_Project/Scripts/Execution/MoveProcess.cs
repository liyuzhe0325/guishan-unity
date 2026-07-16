using System;
using UnityEngine;
using Guishan.Box;

namespace Guishan.Execution
{
    public class MoveProcess : ActionProcessBase
    {
        private readonly WorldGraph _graph;
        private readonly ActionRequest _req;
        private Vector3 _targetPos;
        private Vector3 _currentPos;
        private float _speed = 5.0f; // 5.0米每秒

        public override bool IsLongRunning => true;

        public MoveProcess(ActionRequest req, WorldGraph graph)
            : base("move_to", req.actor_id, req.target_id, req.trace_id)
        {
            _graph = graph;
            _req = req;
        }

        public MoveProcess(string actorId, string targetId, string traceId, WorldGraph graph)
            : base("move_to", actorId, targetId, traceId)
        {
            _graph = graph;
            _req = null;
        }

        protected override void OnStartCore()
        {
            var actorNode = _graph.GetNode(ActorId);

            if (actorNode == null)
            {
                OnComplete(false, "invalid_nodes");
                return;
            }

            // 获取起始坐标 (包括 z 坐标)
            float ax = actorNode.GetNumericProp("x", actorNode.Position.x);
            float ay = actorNode.GetNumericProp("y", actorNode.Position.y);
            float az = actorNode.GetNumericProp("z", actorNode.Position.z);
            _currentPos = new Vector3(ax, ay, az);

            // 判断是否为坐标模式：TargetId 为空、无效，或者是哨兵 "_ground"
            bool isGroundMode = string.IsNullOrEmpty(TargetId) || TargetId == "_ground";
            GraphNode targetNode = null;
            if (!isGroundMode)
            {
                targetNode = _graph.GetNode(TargetId);
                if (targetNode == null)
                {
                    isGroundMode = true;
                }
            }

            if (isGroundMode)
            {
                // 坐标模式：从 _req.numeric_args 获取坐标
                if (_req != null && _req.numeric_args != null &&
                    _req.numeric_args.TryGetValue("x", out float tx) &&
                    _req.numeric_args.TryGetValue("y", out float ty))
                {
                    float tz = _req.numeric_args.TryGetValue("z", out float tempZ) ? tempZ : 0f;
                    _targetPos = new Vector3(tx, ty, tz);
                }
                else
                {
                    OnComplete(false, "invalid_nodes");
                    return;
                }
            }
            else
            {
                // 节点模式：从 targetNode 获取坐标
                float tx = targetNode.GetNumericProp("x", targetNode.Position.x);
                float ty = targetNode.GetNumericProp("y", targetNode.Position.y);
                float tz = targetNode.GetNumericProp("z", targetNode.Position.z);
                _targetPos = new Vector3(tx, ty, tz);
            }

            Debug.Log($"[MoveProcess] Start moving {ActorId} from {_currentPos} to {_targetPos} (GroundMode: {isGroundMode}).");
        }

        protected override void OnTickCore(float deltaTime)
        {
            float dist = Vector3.Distance(_currentPos, _targetPos);
            if (dist <= 0.1f)
            {
                OnComplete(true, "reached");
                return;
            }

            Vector3 oldPos = _currentPos;

            // 移动插值
            float moveStep = _speed * deltaTime;
            if (moveStep >= dist)
            {
                _currentPos = _targetPos;
            }
            else
            {
                _currentPos += (_targetPos - _currentPos).normalized * moveStep;
            }

            // 移动坐标回写走 StateProjector (TC-007)
            StateSync.StateProjector.Instance.ApplyEventToCache(_graph, new StateSync.NPCBehaviorEvent
            {
                Type = StateSync.NPCEventType.Move,
                NpcId = ActorId,
                StartPos = oldPos,
                EndPos = _currentPos
            });
        }

        protected override void OnCompleteCore(bool success, string reason)
        {
            if (success)
            {
                // ForceSnap to ensure exact target coordinates alignment on arrival (TC-007 ForceSnap / Point 3 Z)
                StateSync.StateProjector.Instance.ForceSnap(ActorId, _targetPos, _graph);
                Debug.Log($"[MoveProcess] Successfully arrived at destination {TargetId}.");
            }
            else
            {
                Debug.LogWarning($"[MoveProcess] Failed to move: {reason}.");
            }
        }
    }
}
