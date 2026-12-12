using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>地形类型（参考《三国志11》地形，六边形化）。</summary>
    public enum TerrainType
    {
        Plain = 0,      // 平地
        Grassland = 1,  // 草原
        Forest = 2,     // 森林
        Hill = 3,       // 丘陵
        Mountain = 4,   // 山地
        Desert = 5,     // 砂漠
        Marsh = 6,      // 湿地
        Shallow = 7,    // 浅滩
        Water = 8,      // 水域
        Wasteland = 9,  // 荒地
        River = 10      // 河流
    }

    /// <summary>地形元数据：字符映射、显示名、颜色、高度。</summary>
    public static class TerrainInfo
    {
        public static TerrainType FromChar(char c)
        {
            switch (c)
            {
                case '.': return TerrainType.Plain;
                case ',': return TerrainType.Grassland;
                case 'f': return TerrainType.Forest;
                case 'h': return TerrainType.Hill;
                case '^': return TerrainType.Mountain;
                case 'd': return TerrainType.Desert;
                case 'w': return TerrainType.Marsh;
                case '-': return TerrainType.Shallow;
                case '~': return TerrainType.Water;
                case 'x': return TerrainType.Wasteland;
                case 'r': return TerrainType.River;
                default: return TerrainType.Plain;
            }
        }

        public static string DisplayName(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Plain: return "平地";
                case TerrainType.Grassland: return "草原";
                case TerrainType.Forest: return "森林";
                case TerrainType.Hill: return "丘陵";
                case TerrainType.Mountain: return "山地";
                case TerrainType.Desert: return "砂漠";
                case TerrainType.Marsh: return "湿地";
                case TerrainType.Shallow: return "浅滩";
                case TerrainType.Water: return "水域";
                case TerrainType.Wasteland: return "荒地";
                case TerrainType.River: return "河流";
                default: return "未知";
            }
        }

        /// <summary>地形基准色（0~1）。全 3D 半写实彩色插画：饱和明快，绿/蓝/褐分明。</summary>
        public static Color TerrainColor(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Plain: return new Color(0.45f, 0.73f, 0.34f);   // 明亮草绿
                case TerrainType.Grassland: return new Color(0.33f, 0.67f, 0.25f); // 饱和青绿
                case TerrainType.Forest: return new Color(0.18f, 0.45f, 0.18f);    // 深绿
                case TerrainType.Hill: return new Color(0.60f, 0.49f, 0.29f);      // 褐
                case TerrainType.Mountain: return new Color(0.56f, 0.48f, 0.40f);  // 岩石褐灰
                case TerrainType.Desert: return new Color(0.91f, 0.79f, 0.49f);    // 金黄
                case TerrainType.Marsh: return new Color(0.42f, 0.60f, 0.44f);     // 苔绿
                case TerrainType.Shallow: return new Color(0.55f, 0.82f, 0.88f);   // 浅青蓝
                case TerrainType.Water: return new Color(0.25f, 0.55f, 0.80f);     // 湖蓝
                case TerrainType.Wasteland: return new Color(0.70f, 0.60f, 0.44f); // 黄褐
                case TerrainType.River: return new Color(0.16f, 0.43f, 0.74f);     // 深蓝
                default: return Color.gray;
            }
        }

        /// <summary>默认高度层（0=低地，3=高峰）。</summary>
        public static int DefaultElevation(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Forest: return 1;
                case TerrainType.Hill: return 2;
                case TerrainType.Mountain: return 3;
                default: return 0;
            }
        }

        public static bool IsWater(TerrainType t)
        {
            return t == TerrainType.Water || t == TerrainType.Shallow || t == TerrainType.River;
        }

        /// <summary>水面高光强度（写入顶点 alpha，作为着色器滚动高光的遮罩）。</summary>
        public static float WaterHighlight(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.River: return 1.00f;
                case TerrainType.Water: return 0.45f;
                case TerrainType.Shallow: return 0.22f;
                default: return 0f;
            }
        }
    }
}
