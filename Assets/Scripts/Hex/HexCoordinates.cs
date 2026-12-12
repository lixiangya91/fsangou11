using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>六边形坐标：Axial(q,r) 表示，Cube 用于距离/取整。Pointy-top（尖顶朝上）。</summary>
    [System.Serializable]
    public struct HexCoordinates : System.IEquatable<HexCoordinates>
    {
        public int q;
        public int r;

        public HexCoordinates(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public int S { get { return -q - r; } }

        /// <summary>方向数组（Axial）：E, NE, NW, W, SW, SE。</summary>
        public static readonly HexCoordinates[] Directions =
        {
            new HexCoordinates(1, 0),
            new HexCoordinates(1, -1),
            new HexCoordinates(0, -1),
            new HexCoordinates(-1, 0),
            new HexCoordinates(-1, 1),
            new HexCoordinates(0, 1)
        };

        public HexCoordinates Neighbor(int dir)
        {
            HexCoordinates d = Directions[((dir % 6) + 6) % 6];
            return new HexCoordinates(q + d.q, r + d.r);
        }

        /// <summary>Offset(odd-r) 行列 → Axial。</summary>
        public static HexCoordinates FromOffset(int col, int row)
        {
            int q = col - (row - (row & 1)) / 2;
            return new HexCoordinates(q, row);
        }

        /// <summary>Axial → Offset(odd-r) 行列。</summary>
        public void ToOffset(out int col, out int row)
        {
            row = r;
            col = q + (r - (r & 1)) / 2;
        }

        /// <summary>世界坐标(XZ 平面) → Axial（含取整）。</summary>
        public static HexCoordinates FromWorld(Vector3 position, float size)
        {
            float x = position.x / size;
            float z = position.z / size;
            float fq = (Mathf.Sqrt(3f) / 3f) * x - (1f / 3f) * z;
            float fr = (2f / 3f) * z;
            return Round(fq, fr);
        }

        /// <summary>Axial → 世界坐标（XZ 平面，y 可指定）。</summary>
        public Vector3 ToWorld(float size, float y)
        {
            float x = size * (Mathf.Sqrt(3f) * q + (Mathf.Sqrt(3f) / 2f) * r);
            float z = size * 1.5f * r;
            return new Vector3(x, y, z);
        }

        public static HexCoordinates Round(float q, float r)
        {
            float s = -q - r;
            int rq = Mathf.RoundToInt(q);
            int rr = Mathf.RoundToInt(r);
            int rs = Mathf.RoundToInt(s);

            float dq = Mathf.Abs(rq - q);
            float dr = Mathf.Abs(rr - r);
            float ds = Mathf.Abs(rs - s);

            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;

            return new HexCoordinates(rq, rr);
        }

        public static int Distance(HexCoordinates a, HexCoordinates b)
        {
            return (Mathf.Abs(a.q - b.q) + Mathf.Abs(a.q + a.r - b.q - b.r) + Mathf.Abs(a.r - b.r)) / 2;
        }

        public int DistanceTo(HexCoordinates other)
        {
            return Distance(this, other);
        }

        public override string ToString()
        {
            return "(" + q + "," + r + ")";
        }

        public bool Equals(HexCoordinates other)
        {
            return q == other.q && r == other.r;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoordinates && Equals((HexCoordinates)obj);
        }

        public override int GetHashCode()
        {
            return (q * 397) ^ r;
        }

        public static bool operator ==(HexCoordinates a, HexCoordinates b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(HexCoordinates a, HexCoordinates b)
        {
            return !a.Equals(b);
        }
    }
}
