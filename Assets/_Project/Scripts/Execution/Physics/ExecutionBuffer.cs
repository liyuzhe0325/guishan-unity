using System.Collections.Generic;

namespace Guishan.Execution
{
    public class PhysicsCommand
    {
        public string CommandId { get; set; }
        public ActionType Type { get; set; }
        public string TargetId { get; set; }
        public UnityEngine.Vector2 Position { get; set; }
    }

    /// <summary>
    /// 执行指令缓冲器
    /// 提供 FIFO 指令预缓冲，并对多行动进行并行动作冲突判定与优先级仲裁
    /// </summary>
    public class ExecutionBuffer
    {
        private readonly Queue<PhysicsCommand> commandQueue = new Queue<PhysicsCommand>();

        public int Count => commandQueue.Count;

        public void Enqueue(PhysicsCommand cmd)
        {
            if (cmd == null) return;

            // 🌟 动作冲突检测与仲裁
            if (cmd.Type == ActionType.Attack)
            {
                // 攻击拥有最高强制排除权，清空队列中的所有普通移动指令，确保立刻出招
                ClearMoveCommands();
            }

            commandQueue.Enqueue(cmd);
        }

        public PhysicsCommand Dequeue()
        {
            if (commandQueue.Count > 0)
            {
                return commandQueue.Dequeue();
            }
            return null;
        }

        public PhysicsCommand Peek()
        {
            if (commandQueue.Count > 0)
            {
                return commandQueue.Peek();
            }
            return null;
        }

        public void Clear()
        {
            commandQueue.Clear();
        }

        private void ClearMoveCommands()
        {
            if (commandQueue.Count == 0) return;

            List<PhysicsCommand> kept = new List<PhysicsCommand>();
            foreach (var cmd in commandQueue)
            {
                if (cmd.Type != ActionType.Move)
                {
                    kept.Add(cmd);
                }
            }

            commandQueue.Clear();
            foreach (var cmd in kept)
            {
                commandQueue.Enqueue(cmd);
            }
        }
    }
}
