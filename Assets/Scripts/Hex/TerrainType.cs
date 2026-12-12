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
        Wasteland = 9   // 荒地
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
                default: return "未知";
            }
        }

        /// <summary>地形基准色（0~1）。</summary>
        public static Color TerrainColor(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Plain: return new Color(0.545f, 0.675f, 0.353f);
                case TerrainType.Grassland: return new Color(0.616f, 0.718f, 0.376f);
                case TerrainType.Forest: return new Color(0.239f, 0.451f, 0.239f);
                case TerrainType.Hill: return new Color(0.549f, 0.521f, 0.302f);
                case TerrainType.Mountain: return new Color(0.451f, 0.420f, 0.400f);
                case TerrainType.Desert: return new Color(0.820f, 0.741f, 0.502f);
                case TerrainType.Marsh: return new Color(0.400f, 0.518f, 0.435f);
                case TerrainType.Shallow: return new Color(0.451f, 0.616f, 0.702f);
                case TerrainType.Water: return new Color(0.196f, 0.376f, 0.616f);
                case TerrainType.Wasteland: return new Color(0.502f, 0.451f, 0.353f);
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

        /// <summary>地貌基准高度（水域低于海平面）。</summary>
        public static float BaseHeight(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Water: return -0.30f;
                case TerrainType.Shallow: return -0.14f;
                case TerrainType.Marsh: return -0.03f;
                default: return 0f;
            }
        }

        public static bool IsWater(TerrainType t)
        {
            return t == TerrainType.Water || t == TerrainType.Shallow;
        }
    }
}
