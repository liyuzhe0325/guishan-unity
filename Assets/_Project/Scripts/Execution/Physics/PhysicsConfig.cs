namespace Guishan.Execution
{
    /// <summary>
    /// 物理运动控制与 LOD 降采样策划配置参数
    /// </summary>
    public class PhysicsConfig
    {
        public float MaxSpeed { get; set; } = 3.0f;
        public float Acceleration { get; set; } = 5.0f;
        public float Deceleration { get; set; } = 8.0f;
        public float TurnSpeed { get; set; } = 360.0f;

        // 动画 LOD 参数
        public float Lod0Radius { get; set; } = 10.0f; // 10米内高精度
        public float Lod1Radius { get; set; } = 30.0f; // 30米内半帧率
    }
}
