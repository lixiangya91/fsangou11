using System.Collections.Generic;
using FSangou11.Battle;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Gameplay
{
    /// <summary>战斗的发起参数。</summary>
    public class BattleRequest
    {
        public string AttackerFactionId;
        public string AttackerCityId;
        public string DefenderFactionId;
        public string TargetCityId;
        public string CommanderGeneralId;
        public int CommitTroops;
        public bool PlayerInitiated;
    }

    /// <summary>战斗的最终结果（唯一落地口 ApplyOutcome 的输入）。</summary>
    public class BattleOutcome
    {
        public bool AttackerWins;
        public bool CityCaptured;
        public int AttackerCommitted;
        public int AttackerLosses;
        public int DefenderLosses;
        public int Rounds;
        public string Summary = "";
    }

    /// <summary>
    /// 战斗协调器：构建战场、驱动战术/自动结算，并作为唯一的战果落地口。
    /// 玩家战术屏与 AI 自动结算都经 ApplyOutcome 修改世界状态，确保数值不分叉。
    /// </summary>
    public class BattleCoordinator
    {
        readonly GameContext ctx;

        public BattleCoordinator(GameContext context)
        {
            ctx = context;
        }

        public BattleRequest BuildRequest(CityState from, CityState target, GeneralData commander, int commitTroops, bool playerInitiated)
        {
            return new BattleRequest
            {
                AttackerFactionId = from != null ? from.FactionId : null,
                AttackerCityId = from != null ? from.Id : null,
                DefenderFactionId = target != null ? target.FactionId : null,
                TargetCityId = target != null ? target.Id : null,
                CommanderGeneralId = commander != null ? commander.Id : "",
                CommitTroops = Mathf.Max(0, commitTroops),
                PlayerInitiated = playerInitiated
            };
        }

        // ---------------------------------------------------------------- 战场构建

        public BattleState CreateState(BattleRequest req)
        {
            if (req == null || ctx == null) return null;
            CityState target = ctx.GetCity(req.TargetCityId);
            CityState from = ctx.GetCity(req.AttackerCityId);
            if (target == null) return null;

            BattleState state = new BattleState(ComputeSeed(req));
            state.Field = BattleField.FromTerrainWindow(ctx.Map, target.Coord, BattleConfig.FieldWidth, BattleConfig.FieldHeight);

            List<BattleUnit> attackers = BuildUnits(req.AttackerFactionId, from, Mathf.Max(1, req.CommitTroops), BattleSide.Attacker, req.CommanderGeneralId);
            List<BattleUnit> defenders = BuildUnits(req.DefenderFactionId, target, Mathf.Max(1, target.Troops), BattleSide.Defender, null);

            Deploy(state, attackers, BattleSide.Attacker);
            Deploy(state, defenders, BattleSide.Defender);

            state.ActiveSide = BattleSide.Attacker;
            state.Phase = BattlePhase.Acting;
            state.CheckVictory();
            return state;
        }

        /// <summary>创建玩家可手动指挥的战场。</summary>
        public BattleState CreateTacticalState(BattleRequest req, BattleSide playerSide)
        {
            BattleState state = CreateState(req);
            if (state != null) state.ActiveSide = BattleSide.Attacker;
            return state;
        }

        public List<BattleUnit> BuildUnits(string factionId, CityState city, int troops, BattleSide side, string commanderId)
        {
            List<BattleUnit> units = new List<BattleUnit>();
            List<GeneralData> gens = new List<GeneralData>();

            if (city != null)
            {
                if (!string.IsNullOrEmpty(commanderId))
                {
                    GeneralData commander = ctx.Generals.Get(commanderId);
                    if (commander != null) gens.Add(commander);
                }
                for (int i = 0; i < city.GeneralIds.Count && gens.Count < 3; i++)
                {
                    GeneralData g = ctx.Generals.Get(city.GeneralIds[i]);
                    if (g == null || gens.Contains(g)) continue;
                    gens.Add(g);
                }
            }

            string prefix = side == BattleSide.Attacker ? "atk" : "def";

            if (gens.Count == 0)
            {
                units.Add(BattleUnit.Create(prefix + "0", null, side, Mathf.Max(1, troops), ArmType.Spear));
                return units;
            }

            int per = Mathf.Max(1, troops / gens.Count);
            for (int i = 0; i < gens.Count; i++)
            {
                int t = (i == gens.Count - 1) ? Mathf.Max(1, troops - per * (gens.Count - 1)) : per;
                units.Add(BattleUnit.Create(prefix + i, gens[i], side, t, BestArm(gens[i])));
            }
            return units;
        }

        void Deploy(BattleState state, List<BattleUnit> units, BattleSide side)
        {
            List<HexCoordinates> candidates = new List<HexCoordinates>();
            for (int i = 0; i < state.Field.Tiles.Count; i++)
            {
                HexCoordinates c = state.Field.Tiles[i];
                if (!state.Field.Passable(c)) continue;
                bool inBand = side == BattleSide.Attacker ? state.Field.IsAttackerBand(c) : state.Field.IsDefenderBand(c);
                if (inBand) candidates.Add(c);
            }

            // 部署带内无可用格时，退化为全场地任意可通行格
            if (candidates.Count == 0)
            {
                for (int i = 0; i < state.Field.Tiles.Count; i++)
                {
                    HexCoordinates c = state.Field.Tiles[i];
                    if (state.Field.Passable(c)) candidates.Add(c);
                }
            }

            candidates.Sort((a, b) =>
            {
                int ac, ar, bc, br;
                a.ToOffset(out ac, out ar);
                b.ToOffset(out bc, out br);
                if (ar != br) return ar.CompareTo(br);
                return ac.CompareTo(bc);
            });

            int n = units.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = 0;
                if (candidates.Count > 1 && n > 1) idx = (int)((long)i * (candidates.Count - 1) / (n - 1));
                idx = Mathf.Clamp(idx, 0, candidates.Count - 1);

                while (state.UnitAt(candidates[idx]) != null && idx + 1 < candidates.Count) idx++;
                PlaceUnit(state, units[i], candidates[idx]);
            }
        }

        void PlaceUnit(BattleState state, BattleUnit unit, HexCoordinates c)
        {
            unit.Tile = c;
            unit.FieldTerrainDefense = state.Field.TerrainDefenseAt(c);
            state.Units.Add(unit);
        }

        int BestArm(GeneralData g)
        {
            int best = ArmType.Spear;
            int bestRank = -1;
            for (int a = 0; a < 6; a++)
            {
                int rank = GradeRank(g.ArmGrade(a));
                if (rank > bestRank) { bestRank = rank; best = a; }
            }
            return best;
        }

        static int GradeRank(string grade)
        {
            switch (grade)
            {
                case "S": return 4;
                case "A": return 3;
                case "B": return 2;
                case "C": return 1;
                default: return 0;
            }
        }

        static int ComputeSeed(BattleRequest req)
        {
            unchecked
            {
                int seed = 17;
                seed = seed * 31 + (req.TargetCityId != null ? req.TargetCityId.GetHashCode() : 0);
                seed = seed * 31 + (req.AttackerCityId != null ? req.AttackerCityId.GetHashCode() : 0);
                seed = seed * 31 + req.CommitTroops;
                return seed;
            }
        }

        // ---------------------------------------------------------------- 结算

        public BattleOutcome AutoResolve(BattleRequest req)
        {
            BattleState state = CreateState(req);
            if (state == null) return new BattleOutcome { Summary = "无法创建战场。" };
            BattleAutoResolver.Resolve(state);
            return BuildOutcome(req, state);
        }

        public BattleOutcome BuildOutcome(BattleRequest req, BattleState state)
        {
            BattleOutcome o = new BattleOutcome
            {
                AttackerCommitted = SumInitial(state, BattleSide.Attacker),
                AttackerLosses = SumLosses(state, BattleSide.Attacker),
                DefenderLosses = SumLosses(state, BattleSide.Defender),
                Rounds = state.Round,
                AttackerWins = state.Victory == BattleVictory.AttackerWins
            };
            o.CityCaptured = o.AttackerWins;
            o.Summary = BuildReport(req, o);
            return o;
        }

        static int SumInitial(BattleState state, BattleSide side)
        {
            int total = 0;
            for (int i = 0; i < state.Units.Count; i++)
            {
                if (state.Units[i].Side == side) total += state.Units[i].InitialTroops;
            }
            return total;
        }

        static int SumLosses(BattleState state, BattleSide side)
        {
            int total = 0;
            for (int i = 0; i < state.Units.Count; i++)
            {
                BattleUnit u = state.Units[i];
                if (u.Side == side) total += Mathf.Max(0, u.InitialTroops - u.Troops);
            }
            return total;
        }

        /// <summary>唯一战果落地口。</summary>
        public void ApplyOutcome(BattleRequest req, BattleOutcome o)
        {
            if (req == null || o == null) return;
            CityState from = ctx.GetCity(req.AttackerCityId);
            CityState target = ctx.GetCity(req.TargetCityId);
            if (target == null) return;

            // 攻方损耗从出发城扣除
            if (from != null) from.Troops = Mathf.Max(0, from.Troops - o.AttackerLosses);

            if (o.AttackerWins)
            {
                int survivors = Mathf.Max(1, o.AttackerCommitted - o.AttackerLosses);
                target.Troops = Mathf.Min(survivors, target.MaxTroops);
                target.Morale = Mathf.Max(30, target.Morale - 25);
                target.Durability = Mathf.Max(0, target.Durability - Mathf.RoundToInt(target.MaxDurability * 0.30f));

                ctx.TransferCity(target.Id, req.AttackerFactionId);

                // 主将入驻新城
                if (!string.IsNullOrEmpty(req.CommanderGeneralId))
                {
                    GeneralData commander = ctx.Generals.Get(req.CommanderGeneralId);
                    if (commander != null)
                    {
                        CityState oldCity = ctx.GetCity(commander.CityId);
                        if (oldCity != null) oldCity.GeneralIds.Remove(commander.Id);
                        commander.CityId = target.Id;
                        if (!target.GeneralIds.Contains(commander.Id)) target.GeneralIds.Add(commander.Id);
                    }
                }
            }
            else
            {
                target.Troops = Mathf.Max(0, target.Troops - o.DefenderLosses);
                target.Morale = Mathf.Max(30, target.Morale - 5);
                target.Durability = Mathf.Max(0, target.Durability - Mathf.RoundToInt(target.MaxDurability * 0.10f));
            }

            GameEventBus.Publish(GameEvents.BattleReport, o);
        }

        public string BuildReport(BattleRequest req, BattleOutcome o)
        {
            CityState from = ctx.GetCity(req.AttackerCityId);
            CityState target = ctx.GetCity(req.TargetCityId);
            string attacker = from != null ? from.Name : "攻方";
            string defender = target != null ? target.Name : "守方";

            string headline = o.AttackerWins
                ? string.Format("{0} 攻陷 {1}！", attacker, defender)
                : string.Format("{0} 击退 {1} 的进攻。", defender, attacker);

            return string.Format(
                "{0}\n交战回合：{1}\n攻方投入：{2}　攻方损失：{3}\n守方损失：{4}\n{5}",
                headline, o.Rounds, o.AttackerCommitted, o.AttackerLosses, o.DefenderLosses,
                o.AttackerWins ? "城池易主。" : "守军守住城池。");
        }
    }
}
