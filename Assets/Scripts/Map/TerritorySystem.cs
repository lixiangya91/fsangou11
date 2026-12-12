using System.Collections.Generic;
using FSangou11.Hex;

namespace FSangou11.Map
{
    /// <summary>势力范围计算：多源 BFS，格子归属最近的城市/据点。</summary>
    public static class TerritorySystem
    {
        public static void ComputeInfluence(HexMap map, IList<CityState> cities, int maxRange)
        {
            if (map == null) return;

            foreach (HexCell cell in map.Cells)
            {
                cell.OwnerFactionId = null;
            }
            if (cities == null) return;

            Dictionary<HexCoordinates, int> distance = new Dictionary<HexCoordinates, int>();
            Queue<HexCoordinates> frontier = new Queue<HexCoordinates>();

            for (int i = 0; i < cities.Count; i++)
            {
                CityState city = cities[i];
                if (string.IsNullOrEmpty(city.FactionId)) continue;
                HexCell cell = map.Get(city.Coord);
                if (cell == null) continue;

                cell.OwnerFactionId = city.FactionId;
                distance[city.Coord] = 0;
                frontier.Enqueue(city.Coord);
            }

            while (frontier.Count > 0)
            {
                HexCoordinates current = frontier.Dequeue();
                int d = distance[current];
                if (d >= maxRange) continue;

                string owner = map.Get(current) != null ? map.Get(current).OwnerFactionId : null;
                if (string.IsNullOrEmpty(owner)) continue;

                for (int dir = 0; dir < 6; dir++)
                {
                    HexCoordinates next = current.Neighbor(dir);
                    if (distance.ContainsKey(next)) continue;

                    HexCell cell = map.Get(next);
                    if (cell == null) continue;
                    if (TerrainInfo.IsWater(cell.Terrain)) continue;

                    distance[next] = d + 1;
                    cell.OwnerFactionId = owner;
                    frontier.Enqueue(next);
                }
            }
        }
    }
}
