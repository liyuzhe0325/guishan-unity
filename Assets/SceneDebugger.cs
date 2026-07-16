using UnityEngine;

public class SceneDebugger : MonoBehaviour
{
    private void Start()
    {
        // 寻找场景中所有的 3D 碰撞体
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);

        Debug.Log($"<color=cyan>[场景调试] 场景中一共发现了 {colliders.Length} 个物理碰撞体：</color>");

        foreach (var col in colliders)
        {
            // 打印每个碰撞体的名字、类型、坐标以及它的物理大小范围 (Bounds)
            Debug.Log($"【物体名称】: {col.gameObject.name} | 【碰撞体类型】: {col.GetType().Name} | 【位置】: {col.transform.position} | 【物理尺寸范围】: {col.bounds.size}");
        }
    }
}
