using System.Collections.Generic;
using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>把六边形格子构建成 3D 六棱柱网格（顶点色烘焙简易光照）。</summary>
    public class HexMeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();
        public readonly List<Color> Colors = new List<Color>();

        static readonly Vector3 LightDir = new Vector3(-0.45f, 0.85f, -0.30f).normalized;

        public void AddCell(HexCell cell, HexMap map)
        {
            Vector3 center = cell.Coordinates.ToWorld(HexMetrics.OuterRadius, cell.TopY);
            Color baseColor = TerrainInfo.TerrainColor(cell.Terrain);

            // 顶面：随高度略微提亮
            float topShade = Mathf.Clamp01(0.92f + cell.Elevation * 0.04f);
            Color topColor = baseColor * topShade;
            topColor.a = 1f;

            int topStart = Vertices.Count;
            Vertices.Add(center);
            Colors.Add(topColor);
            for (int i = 0; i < 6; i++)
            {
                Vertices.Add(center + HexMetrics.Corner(i));
                Colors.Add(topColor);
            }
            for (int i = 0; i < 6; i++)
            {
                Triangles.Add(topStart);
                Triangles.Add(topStart + 1 + i);
                Triangles.Add(topStart + 1 + ((i + 1) % 6));
            }

            // 侧面墙体：邻格更高则跳过（被遮挡），否则从顶面下探到邻格顶面
            for (int edge = 0; edge < 6; edge++)
            {
                int dirIndex = (6 - edge) % 6;
                HexCell neighbor = map.Get(cell.Coordinates.Neighbor(dirIndex));

                float bottom;
                if (neighbor != null)
                {
                    if (neighbor.TopY >= cell.TopY - 0.0005f) continue;
                    bottom = neighbor.TopY;
                }
                else
                {
                    bottom = 0f;
                }
                if (bottom >= cell.TopY - 0.0005f) continue;

                Vector3 a = center + HexMetrics.Corner(edge);
                Vector3 b = center + HexMetrics.Corner((edge + 1) % 6);
                Vector3 aBottom = new Vector3(a.x, bottom, a.z);
                Vector3 bBottom = new Vector3(b.x, bottom, b.z);

                Vector3 outward = (a + b) * 0.5f - center;
                outward.y = 0f;
                if (outward.sqrMagnitude > 0.0001f) outward.Normalize();
                float lambert = Mathf.Max(0f, Vector3.Dot(outward, LightDir));
                Color wallColor = baseColor * (0.55f + 0.35f * lambert);
                wallColor.a = 1f;

                int s = Vertices.Count;
                Vertices.Add(a); Colors.Add(wallColor);
                Vertices.Add(aBottom); Colors.Add(wallColor);
                Vertices.Add(bBottom); Colors.Add(wallColor);
                Vertices.Add(b); Colors.Add(wallColor);

                Triangles.Add(s);
                Triangles.Add(s + 1);
                Triangles.Add(s + 2);
                Triangles.Add(s);
                Triangles.Add(s + 2);
                Triangles.Add(s + 3);
            }
        }
    }
}
