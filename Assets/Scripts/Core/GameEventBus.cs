using System;
using System.Collections.Generic;

namespace FSangou11.Core
{
    /// <summary>轻量全局事件总线（字符串事件名 + object 负载）。</summary>
    public static class GameEventBus
    {
        static readonly Dictionary<string, Action<object>> handlers = new Dictionary<string, Action<object>>();

        public static void Subscribe(string eventName, Action<object> handler)
        {
            if (string.IsNullOrEmpty(eventName) || handler == null) return;
            Action<object> existing;
            if (handlers.TryGetValue(eventName, out existing))
            {
                handlers[eventName] = existing + handler;
            }
            else
            {
                handlers[eventName] = handler;
            }
        }

        public static void Unsubscribe(string eventName, Action<object> handler)
        {
            if (string.IsNullOrEmpty(eventName) || handler == null) return;
            Action<object> existing;
            if (handlers.TryGetValue(eventName, out existing))
            {
                Action<object> updated = existing - handler;
                if (updated == null) handlers.Remove(eventName);
                else handlers[eventName] = updated;
            }
        }

        public static void Publish(string eventName, object payload = null)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            Action<object> existing;
            if (handlers.TryGetValue(eventName, out existing) && existing != null)
            {
                existing.Invoke(payload);
            }
        }

        /// <summary>场景切换时清理，避免悬挂的旧订阅。</summary>
        public static void Clear()
        {
            handlers.Clear();
        }
    }

    public static class GameEvents
    {
        public const string TurnEnded = "turn.ended";
        public const string CitySelected = "city.selected";
        public const string FactionChanged = "faction.changed";

        // 逐势力回合状态机
        public const string FactionPhaseStarted = "faction.phase.started";
        public const string FactionPhaseEnded = "faction.phase.ended";
        public const string FactionEliminated = "faction.eliminated";
        public const string MonthAdvanced = "month.advanced";

        // 战斗
        public const string BattleReport = "battle.report";
        public const string BattleRequested = "battle.requested";
    }
}
