using FSangou11.Characters;
using FSangou11.Hex;
using UnityEngine;

namespace FSangou11.Battle
{
    /// <summary>战斗规则引擎（纯逻辑，无 UI）。玩家战术屏与 AI 自动结算共用同一套规则。</summary>
    public class BattleEngine
    {
        public readonly BattleState State;

        public BattleEngine(BattleState state)
        {
            State = state;
        }

        /// <summary>普通攻击 / 单体战法。返回造成的杀伤。</summary>
        public int Attack(BattleUnit attacker, BattleUnit defender, TacticDef tactic)
        {
            if (attacker == null || defender == null) return 0;
            if (!attacker.IsAlive || !defender.IsAlive) return 0;

            int range = tactic != null ? Mathf.Max(1, tactic.Range) : State.AttackRange(attacker);
            if (HexCoordinates.Distance(attacker.Tile, defender.Tile) > range) return 0;

            float tacticMult = tactic != null ? tactic.Power : 1f;
            int flank = State.FlankCount(defender);
            float rand = State.NextRand(0.85f, 1.15f);
            int kills = BattleConfig.ComputeKills(attacker, defender, tacticMult, rand, flank);

            defender.ConsumeTroops(kills);

            int moraleLoss = Mathf.Clamp(Mathf.RoundToInt(kills * 100f / Mathf.Max(1, defender.MaxTroops) * 2f), 1, 15);
            defender.Morale = Mathf.Max(0, defender.Morale - moraleLoss);
            attacker.Morale = Mathf.Min(100, attacker.Morale + 2);

            // 近战反击
            if (defender.IsAlive
                && BattleConfig.CanCounter(defender)
                && BattleConfig.IsMelee(attacker.ArmType)
                && HexCoordinates.Distance(attacker.Tile, defender.Tile) == 1)
            {
                int counter = Mathf.Max(1, Mathf.RoundToInt(kills * 0.5f));
                attacker.ConsumeTroops(counter);
            }

            return kills;
        }

        /// <summary>释放战法。返回是否成功释放。</summary>
        public bool ResolveTactic(BattleUnit unit, TacticDef tactic, HexCoordinates targetTile)
        {
            if (unit == null || tactic == null || !unit.IsAlive) return false;
            if (unit.TacticPoints < tactic.Cost) return false;

            switch (tactic.Kind)
            {
                case TacticKind.Damage:
                case TacticKind.RangedDamage:
                {
                    BattleUnit target = State.UnitAt(targetTile);
                    if (target == null || target.Side == unit.Side) return false;
                    if (HexCoordinates.Distance(unit.Tile, target.Tile) > tactic.Range) return false;
                    Attack(unit, target, tactic);
                    break;
                }
                case TacticKind.AoeDamage:
                {
                    var victims = State.EnemiesWithin(unit, targetTile, Mathf.Max(0, tactic.AoeRadius));
                    if (victims.Count == 0) return false;
                    if (HexCoordinates.Distance(unit.Tile, targetTile) > tactic.Range) return false;
                    for (int i = 0; i < victims.Count; i++) Attack(unit, victims[i], tactic);
                    break;
                }
                case TacticKind.MoraleDebuff:
                {
                    var victims = State.EnemiesWithin(unit, targetTile, Mathf.Max(0, tactic.AoeRadius));
                    if (victims.Count == 0) return false;
                    if (HexCoordinates.Distance(unit.Tile, targetTile) > tactic.Range) return false;
                    for (int i = 0; i < victims.Count; i++)
                    {
                        victims[i].Morale = Mathf.Max(0, victims[i].Morale - tactic.MoraleEffect);
                    }
                    break;
                }
                case TacticKind.BuffAttack:
                {
                    unit.AtkBuffMult = Mathf.Max(unit.AtkBuffMult, tactic.Power);
                    unit.AtkBuffTurns = 2;
                    break;
                }
                case TacticKind.BuffDefense:
                {
                    // 自身及邻近友军
                    unit.DefBuffMult = Mathf.Max(unit.DefBuffMult, tactic.Power);
                    unit.DefBuffTurns = 2;
                    var allies = State.UnitsOf(unit.Side);
                    for (int i = 0; i < allies.Count; i++)
                    {
                        if (allies[i] == unit) continue;
                        if (HexCoordinates.Distance(allies[i].Tile, unit.Tile) <= 1)
                        {
                            allies[i].DefBuffMult = Mathf.Max(allies[i].DefBuffMult, tactic.Power);
                            allies[i].DefBuffTurns = 2;
                        }
                    }
                    break;
                }
                case TacticKind.Heal:
                {
                    int heal = Mathf.RoundToInt(unit.MaxTroops * 0.08f) + 200;
                    unit.AddTroops(heal);
                    unit.Morale = Mathf.Min(100, unit.Morale + 8);
                    break;
                }
                default:
                    return false;
            }

            unit.TacticPoints -= tactic.Cost;
            unit.HasActed = true;
            State.CheckVictory();
            return true;
        }

        /// <summary>移动（目标格需在可达范围内）。</summary>
        public bool MoveUnit(BattleUnit unit, HexCoordinates destination)
        {
            if (unit == null || !unit.IsAlive || unit.HasActed) return false;
            if (State.UnitAt(destination) != null) return false;

            int moveRange = unit.ArmType == ArmType.Cavalry ? 4 : 3;
            var reachable = State.Reachable(unit, moveRange);
            if (!reachable.Contains(destination)) return false;

            unit.Tile = destination;
            unit.FieldTerrainDefense = State.Field.TerrainDefenseAt(destination);
            unit.HasActed = true;
            return true;
        }

        /// <summary>待机（结束该部队行动）。</summary>
        public void Wait(BattleUnit unit)
        {
            if (unit == null) return;
            unit.HasActed = true;
        }

        /// <summary>结束当前阵营行动，切换到另一方；若双方均已行动则进入下一轮。返回是否已分出胜负。</summary>
        public bool EndRound()
        {
            // 恢复气力、递减增益、清除行动标记
            for (int i = 0; i < State.Units.Count; i++)
            {
                BattleUnit u = State.Units[i];
                u.TacticPoints = Mathf.Min(BattleConfig.TacticPointsMax, u.TacticPoints + BattleConfig.TacticPointsPerRound);
                u.HasActed = false;

                if (u.AtkBuffTurns > 0)
                {
                    u.AtkBuffTurns--;
                    if (u.AtkBuffTurns <= 0) { u.AtkBuffMult = 1f; }
                }
                if (u.DefBuffTurns > 0)
                {
                    u.DefBuffTurns--;
                    if (u.DefBuffTurns <= 0) { u.DefBuffMult = 1f; }
                }
            }

            if (State.ActiveSide == BattleSide.Attacker)
            {
                State.ActiveSide = BattleSide.Defender;
            }
            else
            {
                State.ActiveSide = BattleSide.Attacker;
                State.Round++;
            }

            return State.CheckVictory();
        }
    }
}
