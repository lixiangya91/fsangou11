using System.Collections.Generic;
using FSangou11.Hex;

namespace FSangou11.Battle
{
    /// <summary>一场战术战斗的完整状态。</summary>
    public class BattleState
    {
        public BattleField Field;
        public readonly List<BattleUnit> Units = new List<BattleUnit>();

        public BattleSide ActiveSide = BattleSide.Attacker;
        public int Round = 1;
        public int MaxRounds = BattleConfig.MaxRounds;
        public BattlePhase Phase = BattlePhase.Deploy;
        public BattleVictory Victory = BattleVictory.None;

        public System.Random Rng;

        public BattleState(int seed)
        {
            Rng = new System.Random(seed);
        }

        public float NextRand(float min, float max)
        {
            return min + (float)Rng.NextDouble() * (max - min);
        }

        public BattleUnit UnitAt(HexCoordinates c)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                BattleUnit u = Units[i];
                if (u.IsAlive && u.Tile == c) return u;
            }
            return null;
        }

        public List<BattleUnit> UnitsOf(BattleSide side)
        {
            List<BattleUnit> list = new List<BattleUnit>();
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Side == side && Units[i].IsAlive) list.Add(Units[i]);
            }
            return list;
        }

        public bool SideAlive(BattleSide side)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Side == side && Units[i].IsAlive) return true;
            }
            return false;
        }

        public int AttackRange(BattleUnit u)
        {
            return BattleConfig.AttackRange(u.ArmType);
        }

        /// <summary>BFS 可达格（含自身格，绕开不可通行与占用）。</summary>
        public List<HexCoordinates> Reachable(BattleUnit unit, int range)
        {
            List<HexCoordinates> result = new List<HexCoordinates>();
            HashSet<HexCoordinates> visited = new HashSet<HexCoordinates>();
            Queue<KeyValuePair<HexCoordinates, int>> queue = new Queue<KeyValuePair<HexCoordinates, int>>();

            queue.Enqueue(new KeyValuePair<HexCoordinates, int>(unit.Tile, 0));
            visited.Add(unit.Tile);

            while (queue.Count > 0)
            {
                KeyValuePair<HexCoordinates, int> cur = queue.Dequeue();
                result.Add(cur.Key);
                if (cur.Value >= range) continue;

                for (int d = 0; d < 6; d++)
                {
                    HexCoordinates nb = cur.Key.Neighbor(d);
                    if (visited.Contains(nb)) continue;
                    if (!Field.Passable(nb)) continue;
                    if (UnitAt(nb) != null) continue;
                    visited.Add(nb);
                    queue.Enqueue(new KeyValuePair<HexCoordinates, int>(nb, cur.Value + 1));
                }
            }
            return result;
        }

        public List<BattleUnit> EnemiesInRange(BattleUnit unit, int range)
        {
            List<BattleUnit> list = new List<BattleUnit>();
            for (int i = 0; i < Units.Count; i++)
            {
                BattleUnit other = Units[i];
                if (!other.IsAlive || other.Side == unit.Side) continue;
                if (HexCoordinates.Distance(unit.Tile, other.Tile) <= range) list.Add(other);
            }
            return list;
        }

        public List<BattleUnit> EnemiesWithin(BattleUnit unit, HexCoordinates center, int radius)
        {
            List<BattleUnit> list = new List<BattleUnit>();
            for (int i = 0; i < Units.Count; i++)
            {
                BattleUnit other = Units[i];
                if (!other.IsAlive || other.Side == unit.Side) continue;
                if (HexCoordinates.Distance(center, other.Tile) <= radius) list.Add(other);
            }
            return list;
        }

        /// <summary>目标周围与之接敌的敌方单位数（用于侧翼判定）。</summary>
        public int FlankCount(BattleUnit target)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                BattleUnit u = Units[i];
                if (!u.IsAlive || u.Side == target.Side) continue;
                if (HexCoordinates.Distance(u.Tile, target.Tile) == 1) count++;
            }
            return count;
        }

        public bool CheckVictory()
        {
            BattleVictory v = EvaluateVictory();
            if (v != BattleVictory.None)
            {
                Victory = v;
                Phase = BattlePhase.Resolved;
                return true;
            }
            if (Round > MaxRounds)
            {
                Victory = BattleVictory.DefenderWins; // 攻方久攻不下 → 撤退
                Phase = BattlePhase.Resolved;
                return true;
            }
            return false;
        }

        BattleVictory EvaluateVictory()
        {
            bool atkOk = SideStillFighting(BattleSide.Attacker);
            bool defOk = SideStillFighting(BattleSide.Defender);
            if (atkOk && defOk) return BattleVictory.None;
            if (!atkOk && !defOk) return BattleVictory.DefenderWins;
            return atkOk ? BattleVictory.AttackerWins : BattleVictory.DefenderWins;
        }

        bool SideStillFighting(BattleSide side)
        {
            List<BattleUnit> list = UnitsOf(side);
            if (list.Count == 0) return false;

            int total = 0;
            int initialTotal = 0;
            float moraleSum = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                total += list[i].Troops;
                initialTotal += list[i].InitialTroops;
                moraleSum += list[i].Morale;
            }
            if (initialTotal > 0 && total <= initialTotal * 0.05f) return false;
            if (moraleSum / list.Count <= 20f) return false;
            return true;
        }
    }
}
