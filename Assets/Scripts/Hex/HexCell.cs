namespace FSangou11.Hex
{
    /// <summary>单个六边形格子的数据模型。</summary>
    public class HexCell
    {
        public HexCoordinates Coordinates;
        public TerrainType Terrain = TerrainType.Plain;
        public int Elevation;

        /// <summary>河流/道路用 6 位表示，每一位对应一个方向（与 HexCoordinates.Directions 同序）。</summary>
        public int RiverBits;
        public int RoadBits;

        /// <summary>所属势力 Id（无归属为 null）。</summary>
        public string OwnerFactionId;

        /// <summary>关联建筑/城市 Id（无则 null）。</summary>
        public string BuildingId;

        /// <summary>渲染用顶面高度（世界 Y）。</summary>
        public float TopY;

        public void RecalculateTopY()
        {
            TopY = TerrainInfo.BaseHeight(Terrain) + Elevation * HexMetrics.ElevationStep;
        }

        public bool HasRiver(int dir)
        {
            return (RiverBits & (1 << dir)) != 0;
        }

        public void SetRiver(int dir, bool value)
        {
            if (value) RiverBits |= (1 << dir);
            else RiverBits &= ~(1 << dir);
        }

        public bool HasRoad(int dir)
        {
            return (RoadBits & (1 << dir)) != 0;
        }

        public void SetRoad(int dir, bool value)
        {
            if (value) RoadBits |= (1 << dir);
            else RoadBits &= ~(1 << dir);
        }
    }
}
