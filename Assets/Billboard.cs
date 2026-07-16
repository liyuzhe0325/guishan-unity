using UnityEngine;

public class Billboard : MonoBehaviour
{
    // 用于存放主摄像机的 Transform (变换组件) 引用
    private Transform mainCameraTransform;

    // Start (初始化函数) 在游戏开始的第一帧执行一次
    private void Start()
    {
        // 自动寻找场景中 Tag (标签) 为 "MainCamera" 的主摄像机
        if (Camera.main != null)
        {
            // 拿到摄像机的 Transform (变换组件)
            mainCameraTransform = Camera.main.transform;
        }
    }

    // LateUpdate (延迟逻辑更新) 在每帧所有 Update 函数执行完毕后执行
    private void LateUpdate()
    {
        // 确保找到了摄像机，防止空引用报错
        if (mainCameraTransform != null)
        {
            // 让物体的 Rotation (旋转角度) 与主摄像机的前方向 (Forward) 和上方向 (Up) 保持平行一致
            transform.rotation = Quaternion.LookRotation(mainCameraTransform.forward, mainCameraTransform.up);
        }
    }
}
