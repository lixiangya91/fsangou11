using System.Collections.Generic;

namespace FSangou11.Hex
{
    /// <summary>六边形地图：以 Axial 坐标索引的格子集合。</summary>
    public class HexMap
    {
        public int Width;
        public int Height;

        readonly Dictionary<int, HexCell> cells = new Dictionary<int, HexCell>();

        static int Key(int q, int r)
        {
            // q,r 取值范围有限，做偏移避免负数键冲突
            return (q + 512) * 1024 + (r + 512);
        }

        public ICollection<HexCell> Cells { get { return cells.Values; } }
        public int Count { get { return cells.Count; } }

        public void Add(HexCell cell)
        {
            cells[Key(cell.Coordinates.q, cell.Coordinates.r)] = cell;
        }

        public HexCell Get(HexCoordinates c)
        {
            return Get(c.q, c.r);
        }

        public HexCell Get(int q, int r)
        {
            HexCell value;
            return cells.TryGetValue(Key(q, r), out value) ? value : null;
        }

        public bool Contains(HexCoordinates c)
        {
            return cells.ContainsKey(Key(c.q, c.r));
        }
    }
}
