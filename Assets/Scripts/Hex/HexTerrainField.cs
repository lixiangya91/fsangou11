using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>
    /// 连续地形高度场：把格子地形解算为关于世界 (x,z) 的纯函数。
    /// 相邻格共享的角点由同一 (x,z) 求值 → 高度天然一致、网格无缝；
    /// 山体经核膨胀后取最大值 → 山脊连绵成脉；水面基准恒为海平面、低频起伏只作用于陆地 → 河谷平坦、海岸收束。
    /// </summary>
    public static class HexTerrainField
    {
        public const float ReliefStep = HexCell.ReliefStep;

        // 山体隆起高度（相对台地基准）
        const float MountainHeight = 2.9f;

        // 台地基准核（所在格 + ring1）
        const float BaseFullR = 0.60f;
        const float BaseFadeR = 1.25f;
        // 山体核（所在格 + ring2）：峰顶收窄 + 缓坡外扩 → 山峦尖缓、相邻山体在山脊处自然相连
        const float MountFullR = 0.30f;
        const float MountFadeR = 2.00f;
        // 山脊起伏强度（让连绵山体有高低变化的峰谷，而非均匀台地）
        const float RidgeAmp = 0.50f;

        // 陆地低频起伏幅度（仅陆地生效，海面保持平）
        const float RollAmp = 0.26f;

        /// <summary>台地基准高度：水面为海平面 0，其余按地形层级。</summary>
        public static float CellHeight(TerrainType t, int elevation)
        {
            return TerrainInfo.IsWater(t) ? 0f : elevation * ReliefStep;
        }

        static float MountainExtra(TerrainType t)
        {
            return t == TerrainType.Mountain ? MountainHeight : 0f;
        }

        /// <summary>世界 (x,z) 处的地形表面高度（≥0，海平面为 0）。</summary>
        public static float HeightAt(HexMap map, float x, float z)
        {
            float baseHeight, landFrac;
            BaseAndLand(map, x, z, out baseHeight, out landFrac);
            float h = baseHeight + MountainAt(map, x, z) + RollingNoise(x, z) * landFrac;
            return h > 0f ? h : 0f;
        }

        /// <summary>解析法线（中心差分）：随高度场连续变化 → 相邻块/格之间平滑无缝，无块接缝。</summary>
        public static Vector3 AnalyticNormal(HexMap map, float x, float z)
        {
            float e = HexMetrics.OuterRadius * 0.15f;
            float hL = HeightAt(map, x - e, z);
            float hR = HeightAt(map, x + e, z);
            float hD = HeightAt(map, x, z - e);
            float hU = HeightAt(map, x, z + e);
            Vector3 n = new Vector3(hL - hR, 2f * e, hD - hU);
            return n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
        }

        /// <summary>台地基准高度（所在格+ring1 归一化加权平均，水面按 0 高度计入）与陆地权重占比。</summary>
        static void BaseAndLand(HexMap map, float x, float z, out float baseHeight, out float landFrac)
        {
            HexCoordinates center = HexCoordinates.FromWorld(new Vector3(x, 0f, z), HexMetrics.OuterRadius);
            float wSum = 0f, hSum = 0f, wLand = 0f;
            AccumulateBase(map, center, x, z, ref wSum, ref hSum, ref wLand);
            for (int d = 0; d < 6; d++)
                AccumulateBase(map, center.Neighbor(d), x, z, ref wSum, ref hSum, ref wLand);

            if (wSum > 1e-6f)
            {
                baseHeight = hSum / wSum;
                landFrac = wLand / wSum;
            }
            else
            {
                baseHeight = 0f;
                landFrac = 0f;
            }
        }

        static void AccumulateBase(HexMap map, HexCoordinates coord, float x, float z,
            ref float wSum, ref float hSum, ref float wLand)
        {
            HexCell cell = map.Get(coord);
            if (cell == null) return;
            Vector3 c = coord.ToWorld(HexMetrics.OuterRadius, 0f);
            float dist = new Vector2(x - c.x, z - c.z).magnitude / HexMetrics.OuterRadius;
            float w = Kernel(dist, BaseFullR, BaseFadeR);
            if (w <= 0f) return;

            wSum += w;
            if (!TerrainInfo.IsWater(cell.Terrain))
            {
                hSum += w * CellHeight(cell.Terrain, cell.Elevation);
                wLand += w;   // 水面贡献 0 高度：海岸自然收束
            }
        }

        /// <summary>山体隆起：所在格+ring2 内取 max(核权重 × 山体高度) → 相邻山峰的隆起区重叠，山脊相连成脉。</summary>
        static float MountainAt(HexMap map, float x, float z)
        {
            HexCoordinates center = HexCoordinates.FromWorld(new Vector3(x, 0f, z), HexMetrics.OuterRadius);
            float best = 0f;
            for (int dq = -2; dq <= 2; dq++)
            {
                int lo = Mathf.Max(-2, -dq - 2);
                int hi = Mathf.Min(2, -dq + 2);
                for (int dr = lo; dr <= hi; dr++)
                {
                    HexCell cell = map.Get(center.q + dq, center.r + dr);
                    if (cell == null) continue;
                    float extra = MountainExtra(cell.Terrain);
                    if (extra <= 0f) continue;

                    Vector3 c = cell.Coordinates.ToWorld(HexMetrics.OuterRadius, 0f);
                    float dist = new Vector2(x - c.x, z - c.z).magnitude / HexMetrics.OuterRadius;
                    float m = Kernel(dist, MountFullR, MountFadeR) * extra;
                    if (m > best) best = m;
                }
            }
            // 山脊起伏：让连绵山体呈现高低错落的峰谷而非均匀台地。
            return best * (1f + RidgeNoise(x, z) * RidgeAmp);
        }

        /// <summary>山脊噪声（中频）：沿山体走向制造次级峰谷，使山峦连绵有致。</summary>
        static float RidgeNoise(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.45f + 5.1f, z * 0.45f + 2.3f) - 0.5f;
            n += 0.5f * (Mathf.PerlinNoise(x * 0.85f + 19.7f, z * 0.85f + 13.4f) - 0.5f);
            return n;   // 约 ±0.75
        }

        /// <summary>低频 Perlin 起伏（两个八度）：只作用于陆地，使平原/丘陵连绵起伏而海面保持平坦。</summary>
        static float RollingNoise(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.10f + 3.7f, z * 0.10f + 1.9f) - 0.5f;
            n += 0.5f * (Mathf.PerlinNoise(x * 0.23f + 11.1f, z * 0.23f + 7.3f) - 0.5f);
            return n * RollAmp;   // 约 ±0.15
        }

        /// <summary>平滑核：dist ≤ fullR 为 1，dist ≥ fadeR 为 0，中间 smoothstep。</summary>
        static float Kernel(float dist, float fullR, float fadeR)
        {
            float t = Mathf.Clamp01((fadeR - dist) / (fadeR - fullR));
            return t * t * (3f - 2f * t);
        }
    }
}
