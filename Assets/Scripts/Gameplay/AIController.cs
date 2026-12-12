using System.Collections.Generic;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Gameplay
{
    /// <summary>AI 决策器：基础策略 = 内政发展 + 择机进攻（纯逻辑，确定性）。</summary>
    public class AIController
    {
        const int AttackRange = 4;
        const int MinGarrisonToAttack = 6000;

        readonly GameContext ctx;

        public AIController(GameContext context)
        {
            ctx = context;
        }

        public List<AIAction> PlanTurn(FactionState faction)
        {
            List<AIAction> actions = new List<AIAction>();
            if (faction == null || !faction.IsAlive || ctx == null) return actions;

            List<CityState> cities = ctx.GetCitiesOfFaction(faction.Id);

            // 1) 内政：每城按优先级给空闲武将派活
            for (int i = 0; i < cities.Count; i++)
            {
                PlanDomestic(cities[i], faction, actions);
            }

            // 2) 择机进攻
            for (int i = 0; i < cities.Count; i++)
            {
                PlanAttack(cities[i], faction, actions);
            }

            return actions;
        }

        void PlanDomestic(CityState city, FactionState faction, List<AIAction> actions)
        {
            List<DomesticCommand> ranking = RankDomestic(city);
            if (ranking.Count == 0) return;

            int rank = 0;
            for (int i = 0; i < city.GeneralIds.Count; i++)
            {
                GeneralData g = ctx.Generals.Get(city.GeneralIds[i]);
                if (g == null || g.FactionId != faction.Id) continue;
                if (!string.IsNullOrEmpty(g.AssignedTaskId)) continue;

                DomesticCommand cmd = ranking[Mathf.Min(rank, ranking.Count - 1)];
                rank++;
                actions.Add(new AIAction
                {
                    Kind = MapKind(cmd),
                    CityId = city.Id,
                    GeneralId = g.Id,
                    Command = cmd
                });
            }

            // 登用：有在野武将且资金充裕
            if (city.Gold >= 1000)
            {
                GeneralData candidate = FirstFreeGeneral();
                if (candidate != null)
                {
                    GeneralData g = FindIdleGeneral(city, faction);
                    if (g != null)
                    {
                        actions.Add(new AIAction
                        {
                            Kind = AIActionKind.Recruit,
                            CityId = city.Id,
                            GeneralId = g.Id,
                            Command = DomesticCommand.Recruit,
                            Param = candidate.Id
                        });
                    }
                }
            }
        }

        void PlanAttack(CityState city, FactionState faction, List<AIAction> actions)
        {
            if (city.Troops < MinGarrisonToAttack) return;

            CityState target = FindAttackTarget(city, faction.Id);
            if (target == null) return;

            int reserve = Mathf.Max(2000, city.Troops / 4);
            int commit = city.Troops - reserve;
            if (commit <= 0) return;

            // 需明显兵力优势才进攻
            if (commit < target.Troops * 1.2f + 1000) return;

            GeneralData commander = FindIdleGeneral(city, faction);
            if (commander == null) commander = FindBestCommander(city, faction);

            actions.Add(new AIAction
            {
                Kind = AIActionKind.Attack,
                CityId = city.Id,
                GeneralId = commander != null ? commander.Id : "",
                TargetCityId = target.Id,
                CommitTroops = commit
            });
        }

        List<DomesticCommand> RankDomestic(CityState city)
        {
            List<DomesticCommand> list = new List<DomesticCommand>();
            if (city.LevyCooldown <= 0 && (city.Gold < 800 || city.Food < 2000)) list.Add(DomesticCommand.Levy);
            if (city.Troops < city.MaxTroops * 0.65f) list.Add(DomesticCommand.Conscript);
            if (city.Training < 60) list.Add(DomesticCommand.Train);
            if (city.Order < 55) list.Add(DomesticCommand.Patrol);
            if (city.Agriculture <= city.Commerce) list.Add(DomesticCommand.DevelopFarm);
            else list.Add(DomesticCommand.DevelopCommerce);
            list.Add(DomesticCommand.DevelopFarm);
            list.Add(DomesticCommand.DevelopCommerce);
            list.Add(DomesticCommand.DevelopTech);
            return list;
        }

        static AIActionKind MapKind(DomesticCommand cmd)
        {
            switch (cmd)
            {
                case DomesticCommand.DevelopFarm:
                case DomesticCommand.DevelopCommerce:
                case DomesticCommand.DevelopTech:
                    return AIActionKind.Develop;
                case DomesticCommand.Conscript: return AIActionKind.Conscript;
                case DomesticCommand.Train: return AIActionKind.Train;
                case DomesticCommand.Levy: return AIActionKind.Levy;
                case DomesticCommand.Patrol: return AIActionKind.Patrol;
                case DomesticCommand.Recruit: return AIActionKind.Recruit;
                default: return AIActionKind.Develop;
            }
        }

        GeneralData FindIdleGeneral(CityState city, FactionState faction)
        {
            for (int i = 0; i < city.GeneralIds.Count; i++)
            {
                GeneralData g = ctx.Generals.Get(city.GeneralIds[i]);
                if (g == null || g.FactionId != faction.Id) continue;
                if (string.IsNullOrEmpty(g.AssignedTaskId)) return g;
            }
            return null;
        }

        GeneralData FindBestCommander(CityState city, FactionState faction)
        {
            GeneralData best = null;
            for (int i = 0; i < city.GeneralIds.Count; i++)
            {
                GeneralData g = ctx.Generals.Get(city.GeneralIds[i]);
                if (g == null || g.FactionId != faction.Id) continue;
                if (best == null || g.Overall > best.Overall) best = g;
            }
            return best;
        }

        GeneralData FirstFreeGeneral()
        {
            foreach (GeneralData g in ctx.Generals.All)
            {
                if (string.IsNullOrEmpty(g.FactionId) && string.IsNullOrEmpty(g.CityId)) return g;
            }
            return null;
        }

        CityState FindAttackTarget(CityState from, string attackerFactionId)
        {
            CityState best = null;
            int bestScore = int.MaxValue;
            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState other = ctx.Cities[i];
                if (other.Type != BuildingType.City) continue;
                if (other.FactionId == attackerFactionId) continue;
                if (other.Id == from.Id) continue;
                int dist = HexCoordinates.Distance(from.Coord, other.Coord);
                if (dist > AttackRange) continue;

                int score = other.Troops + dist * 500;
                if (score < bestScore) { bestScore = score; best = other; }
            }
            return best;
        }
    }
}
