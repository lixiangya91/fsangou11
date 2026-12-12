using System.Collections.Generic;
using FSangou11.Core;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Gameplay
{
    /// <summary>
    /// 经济系统：每个势力回合开始时，对其所属城市结算收入、军粮消耗、治安与民心变化。
    /// 结算末尾清空该势力武将的本月内政任务标记。
    /// </summary>
    public class EconomySystem
    {
        readonly GameContext ctx;

        public EconomySystem(GameContext context)
        {
            ctx = context;
        }

        public void SettleMonth(FactionState faction, DomesticSystem domestic)
        {
            if (faction == null || ctx == null) return;

            List<CityState> cities = ctx.GetCitiesOfFaction(faction.Id);
            for (int i = 0; i < cities.Count; i++)
            {
                CityState city = cities[i];
                float moraleRate = city.Morale / 100f;

                int gold = Mathf.RoundToInt(city.Commerce * 0.35f * moraleRate);
                int food = Mathf.RoundToInt(city.Agriculture * 0.6f * moraleRate);
                city.Gold += gold;
                city.Food += food;

                // 驻军军粮消耗；缺粮则民心下降
                int upkeep = Mathf.RoundToInt(city.Troops * 0.02f);
                if (upkeep > 0)
                {
                    if (city.Food >= upkeep) city.Food -= upkeep;
                    else { city.Food = 0; city.Morale = Mathf.Max(0, city.Morale - 3); }
                }

                // 治安自然衰减 + 民心随治安变化
                city.Order = Mathf.Max(0, city.Order - 1);
                if (city.Order >= 70) city.Morale = Mathf.Min(100, city.Morale + 1);
                else if (city.Order < 30) city.Morale = Mathf.Max(0, city.Morale - 1);

                if (city.LevyCooldown > 0) city.LevyCooldown--;
            }

            if (domestic != null) domestic.SettleGeneralTasks(ctx, faction);
        }
    }
}
