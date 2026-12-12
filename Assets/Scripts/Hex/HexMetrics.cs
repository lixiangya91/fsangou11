using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>六边形几何常量与工具。</summary>
    public static class HexMetrics
    {
        /// <summary>外接圆半径（顶点到中心）。</summary>
        public const float OuterRadius = 1f;

        /// <summary>内切圆半径。</summary>
        public const float InnerRadius = OuterRadius * 0.86602540f;

        /// <summary>每个高度层的垂直距离。</summary>
        public const float ElevationStep = 0.35f;

        /// <summary>Pointy-top 第 index 个顶点（局部坐标，y=0）。</summary>
        public static Vector3 Corner(int index)
        {
            float angle = Mathf.Deg2Rad * (60f * index - 30f);
            return new Vector3(OuterRadius * Mathf.Cos(angle), 0f, OuterRadius * Mathf.Sin(angle));
        }

        public static Vector3 WorldPosition(HexCoordinates c, float y)
        {
            return c.ToWorld(OuterRadius, y);
        }
    }
}
