using UnityEngine;

namespace CNC.DigitalTwin
{
    /// <summary>场景建造、连廊碰撞面和漫游复位共用的通道尺寸及位置。</summary>
    public static class TransferPassage
    {
        public const float StartZ = 315.6f, EndZ = 346.4f;
        public const float CenterX = 58f, Width = 21.2f;
        public static readonly Vector3 Start = new Vector3(CenterX, 1.1f, StartZ);
        public static readonly Vector3 End = new Vector3(CenterX, 3.8f, EndZ);
        public static Vector3 SafetyCenter => new Vector3(38.7f, End.y - 2.02f, (EndZ + 473.2f) * .5f);
        public static Vector3 SafetySize => new Vector3(120f, 4f, 473.2f - EndZ);

        public static bool OnBridge(Vector3 p) =>
            Mathf.Abs(p.x - CenterX) <= Width * .5f + .55f && p.z >= StartZ - 1 && p.z <= EndZ + 1;

        public static float Height(float z) =>
            Mathf.Lerp(Start.y, End.y, Mathf.InverseLerp(StartZ, EndZ, z));
    }
}
