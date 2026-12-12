using System.Collections.Generic;

namespace FSangou11.Hex
{
    /// <summary>从剧本的地形字符网格生成 HexMap。</summary>
    public static class HexMapGenerator
    {
        public static HexMap Generate(List<string> rows, int width, int height)
        {
            HexMap map = new HexMap { Width = width, Height = height };
            int rowCount = rows != null ? rows.Count : 0;
            for (int row = 0; row < rowCount && row < height; row++)
            {
                string line = rows[row];
                for (int col = 0; col < width; col++)
                {
                    char ch = (line != null && col < line.Length) ? line[col] : '.';
                    TerrainType terrain = TerrainInfo.FromChar(ch);
                    HexCell cell = new HexCell
                    {
                        Coordinates = HexCoordinates.FromOffset(col, row),
                        Terrain = terrain,
                        Elevation = TerrainInfo.DefaultElevation(terrain)
                    };
                    cell.RecalculateTopY();
                    map.Add(cell);
                }
            }
            return map;
        }
    }
}
