using System.Collections.Generic;
using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>
    /// 把六边形格子构建成连续曲面网格（顶点色 = 纯净反照率 + 世界空间细节 UV）。
    /// 顶点高度取自 HexTerrainField 连续高度场 → 相邻格共享角点高度一致、网格无缝；
    /// 曲面本身连续，故不再生成侧壁，仅在地图边界补向下裙边以给出地面厚度。
    /// 明暗完全交由受光管线（方向光 + 阴影 + 法线贴图）实时计算，不再烘焙光照。
    /// </summary>
    public class HexMeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector2> Uvs = new List<Vector2>();

        // 世界坐标 -> UV 的缩放：越小纹理重复越大。
        const float UvScale = 0.16f;

        // 水面深浅：近岸浅（青绿松石）、远岸深（深湖蓝）。
        static readonly Color WaterDeep = new Color(0.12f, 0.38f, 0.68f);
        static readonly Color WaterShallow = new Color(0.55f, 0.85f, 0.90f);

        public void AddCell(HexCell cell, HexMap map)
        {
            Vector3 center = cell.Coordinates.ToWorld(HexMetrics.OuterRadius, 0f);
            float centerY = HexTerrainField.HeightAt(map, center.x, center.z);

            Color ownBase = CellColor(map, cell);
            float ownAlpha = TerrainInfo.WaterHighlight(cell.Terrain);

            int topStart = Vertices.Count;
            AddVertex(new Vector3(center.x, centerY, center.z), ownBase, ownAlpha);

            // 6 个角点：与共享该角点的相邻两格做颜色平均，使相邻地块之间平滑过渡、消除硬边。
            for (int i = 0; i < 6; i++)
            {
                Vector3 corner = center + HexMetrics.Corner(i);
                corner.y = HexTerrainField.HeightAt(map, corner.x, corner.z);

                int dirA = ((7 - i) % 6 + 6) % 6;
                int dirB = ((6 - i) % 6 + 6) % 6;
                HexCell a = map != null ? map.Get(cell.Coordinates.Neighbor(dirA)) : null;
                HexCell b = map != null ? map.Get(cell.Coordinates.Neighbor(dirB)) : null;

                Color blend = ownBase;
                float alpha = ownAlpha;
                int count = 1;
                if (a != null) { blend += CellColor(map, a); alpha += TerrainInfo.WaterHighlight(a.Terrain); count++; }
                if (b != null) { blend += CellColor(map, b); alpha += TerrainInfo.WaterHighlight(b.Terrain); count++; }
                blend /= count;
                alpha /= count;

                AddVertex(corner, blend, alpha);
            }
            for (int i = 0; i < 6; i++)
            {
                Triangles.Add(topStart);
                Triangles.Add(topStart + 1 + i);
                Triangles.Add(topStart + 1 + ((i + 1) % 6));
            }

            // 地图边界（无邻格）：补一小段向下裙边，给出地面厚度，避免低角度看穿。
            for (int edge = 0; edge < 6; edge++)
            {
                int dirIndex = (6 - edge) % 6;
                if (map != null && map.Get(cell.Coordinates.Neighbor(dirIndex)) != null) continue;

                Vector3 a = center + HexMetrics.Corner(edge);
                Vector3 b = center + HexMetrics.Corner((edge + 1) % 6);
                a.y = HexTerrainField.HeightAt(map, a.x, a.z);
                b.y = HexTerrainField.HeightAt(map, b.x, b.z);
                float bottom = 0f;

                Color skirt = ownBase * 0.55f;
                skirt.a = 0f;
                int s = Vertices.Count;
                Vertices.Add(a); Colors.Add(skirt); Uvs.Add(WorldUv(a));
                Vertices.Add(new Vector3(a.x, bottom, a.z)); Colors.Add(skirt); Uvs.Add(WorldUv(a));
                Vertices.Add(new Vector3(b.x, bottom, b.z)); Colors.Add(skirt); Uvs.Add(WorldUv(b));
                Vertices.Add(b); Colors.Add(skirt); Uvs.Add(WorldUv(b));

                Triangles.Add(s); Triangles.Add(s + 1); Triangles.Add(s + 2);
                Triangles.Add(s); Triangles.Add(s + 2); Triangles.Add(s + 3);
            }
        }

        void AddVertex(Vector3 p, Color baseColor, float alpha)
        {
            // 顶点色只写纯净反照率（生物群系基色 / 水面深浅色），alpha 复用为「水面高光遮罩」。
            Color c = baseColor;
            c.a = alpha;
            Vertices.Add(p);
            Colors.Add(c);
            Uvs.Add(WorldUv(p));
        }

        static Vector2 WorldUv(Vector3 world)
        {
            return new Vector2(world.x * UvScale, world.z * UvScale);
        }

        /// <summary>顶点基色：水面按近岸程度在深/浅花青间插值，陆地用生物群系淡彩。</summary>
        static Color CellColor(HexMap map, HexCell cell)
        {
            if (TerrainInfo.IsWater(cell.Terrain))
            {
                int landN = 0;
                for (int d = 0; d < 6; d++)
                {
                    HexCell n = map != null ? map.Get(cell.Coordinates.Neighbor(d)) : null;
                    if (n != null && !TerrainInfo.IsWater(n.Terrain)) landN++;
                }
                return Color.Lerp(WaterDeep, WaterShallow, landN / 6f);
            }
            return TerrainInfo.TerrainColor(cell.Terrain);
        }
    }
}
