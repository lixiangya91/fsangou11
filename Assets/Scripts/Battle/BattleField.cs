using System.Collections.Generic;
using FSangou11.Hex;

namespace FSangou11.Battle
{
    /// <summary>战术战场：从世界地图真实地形中截取一块窗口作为六角棋盘。</summary>
    public class BattleField
    {
        public int Width;
        public int Height;

        readonly Dictionary<HexCoordinates, TerrainType> terrains = new Dictionary<HexCoordinates, TerrainType>();
        readonly List<HexCoordinates> tiles = new List<HexCoordinates>();

        public IList<HexCoordinates> Tiles { get { return tiles; } }

        public static BattleField FromTerrainWindow(HexMap world, HexCoordinates center, int width, int height)
        {
            BattleField field = new BattleField { Width = width, Height = height };

            int centerCol, centerRow;
            center.ToOffset(out centerCol, out centerRow);

            int leftCol = centerCol - width / 2;
            int topRow = centerRow - height / 2;

            for (int fr = 0; fr < height; fr++)
            {
                for (int fc = 0; fc < width; fc++)
                {
                    HexCoordinates c = HexCoordinates.FromOffset(leftCol + fc, topRow + fr);
                    TerrainType t = TerrainType.Plain;
                    if (world != null)
                    {
                        HexCell cell = world.Get(c);
                        if (cell != null) t = cell.Terrain;
                    }
                    field.terrains[c] = t;
                    field.tiles.Add(c);
                }
            }
            return field;
        }

        public bool InBounds(HexCoordinates c)
        {
            return terrains.ContainsKey(c);
        }

        public TerrainType TerrainAt(HexCoordinates c)
        {
            TerrainType t;
            return terrains.TryGetValue(c, out t) ? t : TerrainType.Plain;
        }

        /// <summary>可通行：排除水域、浅滩与山地。</summary>
        public bool Passable(HexCoordinates c)
        {
            if (!InBounds(c)) return false;
            TerrainType t = TerrainAt(c);
            return t != TerrainType.Water && t != TerrainType.Shallow && t != TerrainType.Mountain && t != TerrainType.River;
        }

        public float TerrainDefenseAt(HexCoordinates c)
        {
            return BattleConfig.TerrainDefense(TerrainAt(c));
        }

        /// <summary>攻击方部署带（左侧约 1/3 列）。</summary>
        public bool IsAttackerBand(HexCoordinates c)
        {
            int col, row;
            c.ToOffset(out col, out row);
            return col < Width / 3;
        }

        /// <summary>防守方部署带（右侧约 1/3 列）。</summary>
        public bool IsDefenderBand(HexCoordinates c)
        {
            int col, row;
            c.ToOffset(out col, out row);
            return col >= Width - Width / 3;
        }
    }
}
