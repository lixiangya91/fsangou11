using System.Collections.Generic;
using FSangou11.Characters;
using FSangou11.Hex;

namespace FSangou11.Battle
{
    /// <summary>单位级 AI：靠近目标 → 攻击相邻 → 够气力释放战法。玩家战术屏的敌方也由它驱动。</summary>
    public class BattleAiDriver
    {
        readonly BattleState state;
        readonly BattleEngine engine;

        public BattleAiDriver(BattleState state, BattleEngine engine)
        {
            this.state = state;
            this.engine = engine;
        }

        /// <summary>让当前阵营所有未行动单位行动。返回是否有单位行动过。</summary>
        public bool ActSide()
        {
            bool acted = false;
            List<BattleUnit> units = state.UnitsOf(state.ActiveSide);
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit u = units[i];
                if (u.HasActed || !u.IsAlive) continue;
                TakeAction(u);
                acted = true;
                if (state.CheckVictory()) return true;
            }
            return acted;
        }

        void TakeAction(BattleUnit u)
        {
            BattleUnit target = NearestEnemy(u);
            if (target == null)
            {
                engine.Wait(u);
                return;
            }

            TacticDef tactic = TacticCatalog.Get(u.SpecialtyId);
            bool canTactic = tactic != null && u.TacticPoints >= tactic.Cost;
            int range = state.AttackRange(u);
            int dist = HexCoordinates.Distance(u.Tile, target.Tile);

            // 1) 进攻型战法可用且在射程内
            if (canTactic && IsOffensive(tactic.Kind) && dist <= tactic.Range)
            {
                if (engine.ResolveTactic(u, tactic, target.Tile)) return;
            }

            // 2) 普通攻击
            if (dist <= range)
            {
                engine.Attack(u, target, null);
                u.HasActed = true;
                state.CheckVictory();
                return;
            }

            // 3) 未接敌时的增益 / 治疗战法
            if (canTactic && !IsOffensive(tactic.Kind))
            {
                if (engine.ResolveTactic(u, tactic, u.Tile)) return;
            }

            // 4) 向目标靠近
            HexCoordinates dest = BestMoveToward(u, target);
            if (dest != u.Tile) engine.MoveUnit(u, dest);

            dist = HexCoordinates.Distance(u.Tile, target.Tile);
            if (dist <= range)
            {
                engine.Attack(u, target, null);
                u.HasActed = true;
            }
            else
            {
                engine.Wait(u);
            }
            state.CheckVictory();
        }

        static bool IsOffensive(TacticKind kind)
        {
            return kind == TacticKind.Damage || kind == TacticKind.AoeDamage
                || kind == TacticKind.RangedDamage || kind == TacticKind.MoraleDebuff;
        }

        BattleUnit NearestEnemy(BattleUnit u)
        {
            BattleUnit best = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < state.Units.Count; i++)
            {
                BattleUnit other = state.Units[i];
                if (!other.IsAlive || other.Side == u.Side) continue;
                int d = HexCoordinates.Distance(u.Tile, other.Tile);
                if (d < bestDist) { bestDist = d; best = other; }
            }
            return best;
        }

        HexCoordinates BestMoveToward(BattleUnit u, BattleUnit target)
        {
            int moveRange = u.ArmType == ArmType.Cavalry ? 4 : 3;
            List<HexCoordinates> reachable = state.Reachable(u, moveRange);
            HexCoordinates best = u.Tile;
            int bestDist = HexCoordinates.Distance(u.Tile, target.Tile);
            for (int i = 0; i < reachable.Count; i++)
            {
                int d = HexCoordinates.Distance(reachable[i], target.Tile);
                if (d < bestDist) { bestDist = d; best = reachable[i]; }
            }
            return best;
        }
    }
}
