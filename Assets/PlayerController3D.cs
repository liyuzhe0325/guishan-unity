using UnityEngine;

// 1. 强制依赖刚体组件，防止挂载时漏掉
[RequireComponent(typeof(Rigidbody))]
public class PlayerController3D : MonoBehaviour
{
    [Header("移动速度")]
    public float moveSpeed = 5f; // 可以直接在属性面板修改的移动速度

    private Rigidbody rb;        // 存放在游戏运行时的刚体引用
    private Vector3 moveInput;   // 存放键盘输入的移动方向

    // Start 函数在游戏启动的第一帧执行一次，适合做初始化
    private void Start()
    {
        // 自动获取挂载在同一个物体上的 Rigidbody (刚体) 组件
        rb = GetComponent<Rigidbody>();

        // 冻结角色在 X、Y、Z 轴上的物理旋转，防止撞墙时摔倒或滚筒翻滚
        rb.constraints = RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationY |
                         RigidbodyConstraints.FreezeRotationZ;
    }

    // Update 在每一帧都会运行（频率受帧率影响），非常适合用来做“按键检测”
    private void Update()
    {
        // 获取键盘水平和垂直轴的输入（A/D键、W/S键）
        float moveX = Input.GetAxisRaw("Horizontal"); // A/D键
        float moveZ = Input.GetAxisRaw("Vertical");   // W/S键

        // 组合成 3D 地平线上的三维向量，并进行归一化（防止对角线移动速度变快）
        moveInput = new Vector3(moveX, 0f, moveZ).normalized;
    }

    // FixedUpdate 以固定物理时间间隔运行（默认0.02秒），所有控制物理移动的代码都要写在这里
    private void FixedUpdate()
    {
        // 计算我们的目标移动速度
        Vector3 targetVelocity = moveInput * moveSpeed;

        // 修改刚体的速度，但保留当前的 Y 轴重力速度，确保重力正常工作
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
    }
}
