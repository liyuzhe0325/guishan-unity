using UnityEngine;

public class CameraFollow3D : MonoBehaviour
{
    [Header("跟随目标")]
    // 摄像机要追踪的 Target (目标)，我们会把 Player 拖到这里
    public Transform target;

    [Header("相机偏移")]
    // 摄像机距离玩家的 Offset (相对偏移量)
    // 默认值：高度 Y 轴上移 8，后退 Z 轴退 10，形成倾斜俯视视角
    public Vector3 offset = new Vector3(0f, 8f, -10f);

    [Header("平滑过渡")]
    // 相机跟随的平滑速度，数值越小越平滑滞后，数值越大跟随越紧凑
    [Range(0.01f, 1f)]
    public float smoothSpeed = 0.125f;

    // LateUpdate (延迟逻辑更新) 保证在玩家移动完后，摄像机再进行跟随，避免画面抖动
    private void LateUpdate()
    {
        // 确保跟随的目标不为空，防止报错
        if (target != null)
        {
            // 1. 计算相机理想中应该到达的 Desired Position (目标位置)
            Vector3 desiredPosition = target.position + offset;

            // 2. 使用 Lerp (插值函数) 让相机从当前位置平滑滑向目标位置
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);

            // 3. 将平滑后的坐标赋值给相机的 Position (位置)
            transform.position = smoothedPosition;

            // 4. 让摄像机转动角度，始终 LookAt (注视) 主角的位置
            transform.LookAt(target);
        }
    }
}
