using System.Collections.Generic;
using FSangou11.Core;
using FSangou11.Map;

namespace FSangou11.Gameplay
{
    /// <summary>
    /// 回合管理：逐势力阶段状态机（1 Round = 1 月）。
    /// 每个存活势力依次进入自己的阶段：结算经济 → 发布 FactionPhaseStarted → 玩家操作或 AI 代打 → CompleteCurrentPhase。
    /// 本轮全部势力走完后推进年月（Publish TurnEnded / MonthAdvanced），开启下一月。
    /// 不自递归，由外层协程（SceneFlowController）驱动。
    /// </summary>
    public class TurnManager
    {
        readonly GameContext context;
        readonly List<FactionState> pending = new List<FactionState>();
        readonly HashSet<string> eliminatedIds = new HashSet<string>();

        FactionState current;

        public TurnManager(GameContext context)
        {
            this.context = context;
            Economy = new EconomySystem(context);
            Domestic = new DomesticSystem(context);
        }

        public EconomySystem Economy { get; private set; }
        public DomesticSystem Domestic { get; private set; }

        public FactionState CurrentFaction { get { return current; } }

        public bool IsPlayerPhase { get { return current != null && current.IsPlayer; } }

        /// <summary>本月尚未行动的势力数量（用于 UI 显示）。</summary>
        public int PendingCount { get { return pending.Count; } }

        /// <summary>开始当前回合（新游戏为第 1 月；读档后沿用存档年月）。</summary>
        public void Begin()
        {
            if (context == null) return;
            eliminatedIds.Clear();
            FillPending();
            StartNextPhase();
        }

        void FillPending()
        {
            pending.Clear();
            for (int i = 0; i < context.Factions.Count; i++)
            {
                FactionState faction = context.Factions[i];
                if (faction.IsAlive && !eliminatedIds.Contains(faction.Id)) pending.Add(faction);
            }
        }

        void StartNextPhase()
        {
            if (pending.Count == 0)
            {
                current = null;
                return;
            }

            current = pending[0];
            pending.RemoveAt(0);

            // 势力阶段开始：经济结算 + 清空上月任务
            Economy.SettleMonth(current, Domestic);
            GameEventBus.Publish(GameEvents.FactionPhaseStarted, current);
        }

        /// <summary>当前势力阶段结束（玩家点「结束回合」或 AI 执行完）。</summary>
        public void CompleteCurrentPhase()
        {
            if (current == null) return;

            GameEventBus.Publish(GameEvents.FactionPhaseEnded, current);
            CheckEliminations();
            PrunePending();

            if (pending.Count == 0)
            {
                AdvanceMonth();
                FillPending();
                if (pending.Count == 0)
                {
                    current = null;
                    return;
                }
            }

            StartNextPhase();
        }

        void PrunePending()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (!pending[i].IsAlive) pending.RemoveAt(i);
            }
        }

        void AdvanceMonth()
        {
            context.TurnNumber++;
            context.Month++;
            if (context.Month > 12)
            {
                context.Month = 1;
                context.Year++;
            }
            GameEventBus.Publish(GameEvents.TurnEnded, context.TurnNumber);
            GameEventBus.Publish(GameEvents.MonthAdvanced, context.TurnNumber);
        }

        void CheckEliminations()
        {
            for (int i = 0; i < context.Factions.Count; i++)
            {
                FactionState faction = context.Factions[i];
                if (!faction.IsAlive && !eliminatedIds.Contains(faction.Id))
                {
                    eliminatedIds.Add(faction.Id);
                    GameEventBus.Publish(GameEvents.FactionEliminated, faction);
                }
            }
        }
    }
}
