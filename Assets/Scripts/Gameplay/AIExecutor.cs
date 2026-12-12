using System.Collections;
using System.Collections.Generic;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Gameplay
{
    /// <summary>AI 行动执行器：以协程逐条施加 AIAction，并附带节奏延迟以便观察。</summary>
    public class AIExecutor
    {
        readonly GameContext ctx;
        readonly TurnManager turnManager;
        readonly BattleCoordinator battles;
        readonly AIController controller;

        public AIExecutor(GameContext context, TurnManager turnManager, BattleCoordinator battles)
        {
            ctx = context;
            this.turnManager = turnManager;
            this.battles = battles;
            controller = new AIController(context);
        }

        public IEnumerator RunFactionTurn(FactionState faction)
        {
            if (faction == null) yield break;

            List<AIAction> actions = controller.PlanTurn(faction);
            for (int i = 0; i < actions.Count; i++)
            {
                Execute(actions[i], faction);
                yield return new WaitForSeconds(0.12f);
            }
        }

        void Execute(AIAction action, FactionState faction)
        {
            if (action == null) return;

            if (action.Kind == AIActionKind.Attack)
            {
                CityState from = ctx.GetCity(action.CityId);
                CityState target = ctx.GetCity(action.TargetCityId);
                if (from == null || target == null) return;
                if (from.FactionId != faction.Id) return;
                if (target.FactionId == faction.Id) return;

                GeneralData commander = string.IsNullOrEmpty(action.GeneralId) ? null : ctx.Generals.Get(action.GeneralId);
                BattleRequest request = battles.BuildRequest(from, target, commander, action.CommitTroops, false);
                BattleOutcome outcome = battles.AutoResolve(request);
                battles.ApplyOutcome(request, outcome);
                return;
            }

            CityState city = ctx.GetCity(action.CityId);
            GeneralData general = string.IsNullOrEmpty(action.GeneralId) ? null : ctx.Generals.Get(action.GeneralId);
            if (city == null || general == null) return;

            turnManager.Domestic.Execute(ctx, city, general, action.Command, action.Param);
        }
    }
}
