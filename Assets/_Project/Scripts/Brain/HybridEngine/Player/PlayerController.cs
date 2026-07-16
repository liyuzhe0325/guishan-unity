using UnityEngine;
using Guishan.Box;
using Guishan.Execution.StateSync;

namespace Guishan.Brain.HybridEngine.Player
{
    /// <summary>
    /// 玩家 Avatar 控制器：控制移动并实时同步到底层 HybridEntity 及箱层 WorldGraph
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("移动参数")]
        public float MoveSpeed = 5.0f;

        // LOCK: EL-009 · Legacy WASD dual-drive off by default
        // 开锁级: short_card（须先输入仲裁）
        // 账本: docs/how-to/workflow/engineering-locks-ledger.md#el-009
        // 禁止: 无仲裁直接改 true / 删 BL-009
        [Header("Legacy/Debug Keyboard Input")]
        public bool EnableLegacyKeyboardInput = false;

        private HybridEntity playerEntity;
        private WorldGraph worldGraph;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void Initialize(HybridEntity entity, WorldGraph graph)
        {
            playerEntity = entity;
            worldGraph = graph;
            // 初始时，使 GameObject 的位置与实体的初始位置对齐
            if (playerEntity != null)
            {
                transform.position = playerEntity.GetPosition();
            }
        }

        private void Update()
        {
            if (playerEntity == null || worldGraph == null) return;
            if (!EnableLegacyKeyboardInput) return;

            // 1. 读取 WASD / 类似物理键盘输入
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");

            if (Mathf.Abs(horizontal) > 0.01f || Mathf.Abs(vertical) > 0.01f)
            {
                Vector3 moveDir = new Vector3(horizontal, 0f, vertical).normalized;
                Vector3 newPos = transform.position + moveDir * MoveSpeed * Time.deltaTime;

                MoveTo(newPos);
            }
        }

        /// <summary>
        /// 物理位移的核心方法：将当前位置同步更新给脑层实体和箱层图数据库
        /// </summary>
        public void MoveTo(Vector3 newPos)
        {
            Vector3 oldPos = transform.position;
            transform.position = newPos;

            if (playerEntity != null)
            {
                playerEntity.SetPosition(newPos);
                Guishan.Brain.HybridEngine.Spatial.SpatialHashGrid.Instance.UpdateEntityPosition(playerEntity, oldPos, newPos);
            }

            if (worldGraph != null && worldGraph.NodeExists("player"))
            {
                StateProjector.Instance.ForceSnap("player", newPos, worldGraph);
            }
        }

        /// <summary>
        /// 提供给沙盒测试用例的模拟位移接口
        /// </summary>
        public void SimulateMove(Vector3 targetPos)
        {
            MoveTo(targetPos);
        }
    }
}
