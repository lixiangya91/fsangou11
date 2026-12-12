using System.Collections.Generic;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Gameplay
{
    /// <summary>
    /// 内政系统：完整指令集。每名驻扎武将每月可执行 1 条指令（记录在 GeneralData.AssignedTaskId），
    /// 指令效果立即结算；月末由 SettleGeneralTasks 清空任务标记。
    /// </summary>
    public class DomesticSystem : IDomesticSystem
    {
        // 指令耗资
        const int FarmCostGold = 300;
        const int CommerceCostGold = 300;
        const int TechCostGold = 600;
        const int PatrolCostGold = 100;
        const int TrainCostGold = 200;
        const int ConscriptCostGold = 500;
        const int ConscriptCostFood = 800;
        const int RecruitCostGold = 500;
        const int LevyOrderCost = 15;
        const int LevyCooldownMonths = 6;

        readonly GameContext ctx;

        public DomesticSystem(GameContext context)
        {
            ctx = context;
        }

        // ---------------------------------------------------------------- 校验

        public bool CanExecute(GameContext context, CityState city, GeneralData general, DomesticCommand cmd, string param)
        {
            if (city == null || general == null) return false;
            if (city.IsNeutral || city.FactionId != general.FactionId) return false;
            if (city.Type != BuildingType.City) return false;
            if (!string.IsNullOrEmpty(general.AssignedTaskId)) return false; // 本月已行动

            switch (cmd)
            {
                case DomesticCommand.DevelopFarm:
                    return city.Agriculture < 100 && city.Gold >= FarmCostGold;
                case DomesticCommand.DevelopCommerce:
                    return city.Commerce < 100 && city.Gold >= CommerceCostGold;
                case DomesticCommand.DevelopTech:
                    return city.Technology < 100 && city.Gold >= TechCostGold;
                case DomesticCommand.Patrol:
                    return city.Order < 100 && city.Gold >= PatrolCostGold;
                case DomesticCommand.Train:
                    return city.Training < 100 && city.Gold >= TrainCostGold;
                case DomesticCommand.Conscript:
                    return city.Troops < city.MaxTroops && city.Gold >= ConscriptCostGold && city.Food >= ConscriptCostFood;
                case DomesticCommand.Levy:
                    return city.LevyCooldown <= 0;
                case DomesticCommand.Recruit:
                    return city.Gold >= RecruitCostGold && GetCandidate(context, param) != null;
                default:
                    return false;
            }
        }

        // ---------------------------------------------------------------- 执行

        public DomesticResult Execute(GameContext context, CityState city, GeneralData general, DomesticCommand cmd, string param)
        {
            if (!CanExecute(context, city, general, cmd, param))
            {
                return DomesticResult.Fail("无法执行该指令。");
            }

            GeneralStats s = general.Stats;
            DomesticResult result;

            switch (cmd)
            {
                case DomesticCommand.DevelopFarm:
                {
                    city.Gold -= FarmCostGold;
                    int gain = 2 + s.Politics / 25;
                    int before = city.Agriculture;
                    city.Agriculture = Mathf.Clamp(city.Agriculture + gain, 0, 100);
                    result = DomesticResult.Success(string.Format("{0} 开发农业，农业 {1}→{2}。", general.Name, before, city.Agriculture), -FarmCostGold);
                    break;
                }
                case DomesticCommand.DevelopCommerce:
                {
                    city.Gold -= CommerceCostGold;
                    int gain = 2 + s.Politics / 25;
                    int before = city.Commerce;
                    city.Commerce = Mathf.Clamp(city.Commerce + gain, 0, 100);
                    result = DomesticResult.Success(string.Format("{0} 开发商业，商业 {1}→{2}。", general.Name, before, city.Commerce), -CommerceCostGold);
                    break;
                }
                case DomesticCommand.DevelopTech:
                {
                    city.Gold -= TechCostGold;
                    int gain = 1 + s.Intel / 40;
                    int before = city.Technology;
                    city.Technology = Mathf.Clamp(city.Technology + gain, 0, 100);
                    result = DomesticResult.Success(string.Format("{0} 开发技术，技术 {1}→{2}。", general.Name, before, city.Technology), -TechCostGold);
                    break;
                }
                case DomesticCommand.Patrol:
                {
                    city.Gold -= PatrolCostGold;
                    int gain = 3 + s.Charm / 20;
                    int before = city.Order;
                    city.Order = Mathf.Clamp(city.Order + gain, 0, 100);
                    result = DomesticResult.Success(string.Format("{0} 巡查地方，治安 {1}→{2}。", general.Name, before, city.Order), -PatrolCostGold);
                    break;
                }
                case DomesticCommand.Train:
                {
                    city.Gold -= TrainCostGold;
                    int gain = 3 + s.Lead / 20;
                    int before = city.Training;
                    city.Training = Mathf.Clamp(city.Training + gain, 0, 100);
                    result = DomesticResult.Success(string.Format("{0} 操练士卒，训练度 {1}→{2}。", general.Name, before, city.Training), -TrainCostGold);
                    break;
                }
                case DomesticCommand.Conscript:
                {
                    city.Gold -= ConscriptCostGold;
                    city.Food -= ConscriptCostFood;
                    int recruit = 500 + s.Charm * 15;
                    int before = city.Troops;
                    city.Troops = Mathf.Clamp(city.Troops + recruit, 0, city.MaxTroops);
                    city.Order = Mathf.Max(0, city.Order - 5);
                    result = DomesticResult.Success(string.Format("{0} 征兵，兵力 {1}→{2}（治安 -5）。", general.Name, before, city.Troops), -ConscriptCostGold, -ConscriptCostFood);
                    break;
                }
                case DomesticCommand.Levy:
                {
                    int gold = 200 + city.Commerce * 5 + s.Politics;
                    int food = 300 + city.Agriculture * 8;
                    city.Gold += gold;
                    city.Food += food;
                    city.Order = Mathf.Max(0, city.Order - LevyOrderCost);
                    city.LevyCooldown = LevyCooldownMonths;
                    result = DomesticResult.Success(string.Format("{0} 征收，得金 {1}、粮 {2}（治安 -{3}，冷却 {4} 月）。",
                        general.Name, gold, food, LevyOrderCost, LevyCooldownMonths), gold, food);
                    break;
                }
                case DomesticCommand.Recruit:
                {
                    GeneralData target = GetCandidate(context, param);
                    if (target == null)
                    {
                        return DomesticResult.Fail("未找到可登用的在野武将。");
                    }
                    city.Gold -= RecruitCostGold;
                    int roll = Random.Range(0, 100);
                    int chance = s.Charm + (general.SpecialtyId == "jiance" ? 20 : 0) + city.Order / 5;
                    if (roll < chance)
                    {
                        target.FactionId = city.FactionId;
                        target.CityId = city.Id;
                        FactionState faction = context.GetFaction(city.FactionId);
                        if (faction != null && !faction.GeneralIds.Contains(target.Id)) faction.GeneralIds.Add(target.Id);
                        if (!city.GeneralIds.Contains(target.Id)) city.GeneralIds.Add(target.Id);
                        result = DomesticResult.Success(string.Format("{0} 登用 {1} 成功！", general.Name, target.Name), -RecruitCostGold);
                    }
                    else
                    {
                        result = DomesticResult.Fail(string.Format("{0} 登用 {1} 失败（成功率 {2}%）。", general.Name, target.Name, chance));
                        result.GoldDelta = -RecruitCostGold;
                    }
                    break;
                }
                default:
                    return DomesticResult.Fail("未知指令。");
            }

            general.AssignedTaskId = cmd.ToString();
            general.TaskCityId = city.Id;
            return result;
        }

        // ---------------------------------------------------------------- 辅助

        /// <summary>取在野武将（无势力、无驻地）。param 为武将 Id。</summary>
        public GeneralData GetCandidate(GameContext context, string param)
        {
            if (string.IsNullOrEmpty(param)) return null;
            GeneralData g = context.Generals.Get(param);
            if (g == null) return null;
            if (!string.IsNullOrEmpty(g.FactionId)) return null;
            if (!string.IsNullOrEmpty(g.CityId)) return null;
            return g;
        }

        /// <summary>列出当前全部在野武将（供登用界面选择）。</summary>
        public List<GeneralData> GetRecruitCandidates(GameContext context)
        {
            List<GeneralData> list = new List<GeneralData>();
            foreach (GeneralData g in context.Generals.All)
            {
                if (string.IsNullOrEmpty(g.FactionId) && string.IsNullOrEmpty(g.CityId)) list.Add(g);
            }
            return list;
        }

        /// <summary>月度结算：清空本势力武将的本月任务标记。</summary>
        public void SettleGeneralTasks(GameContext context, FactionState faction)
        {
            if (faction == null) return;
            for (int i = 0; i < faction.GeneralIds.Count; i++)
            {
                GeneralData g = context.Generals.Get(faction.GeneralIds[i]);
                if (g == null) continue;
                g.AssignedTaskId = "";
                g.TaskCityId = "";
            }
        }

        // ---------------------------------------------------------------- IDomesticSystem（兼容旧接口）

        public int CollectTax(string cityId)
        {
            if (ctx == null) return 0;
            CityState city = ctx.GetCity(cityId);
            if (city == null) return 0;
            int tax = city.Commerce * 3;
            city.Gold += tax;
            return tax;
        }

        public bool Develop(string cityId, string facility)
        {
            if (ctx == null) return false;
            CityState city = ctx.GetCity(cityId);
            if (city == null) return false;
            switch (facility)
            {
                case "farm": city.Agriculture = Mathf.Clamp(city.Agriculture + 4, 0, 100); return true;
                case "commerce": city.Commerce = Mathf.Clamp(city.Commerce + 4, 0, 100); return true;
                case "tech": city.Technology = Mathf.Clamp(city.Technology + 2, 0, 100); return true;
                default: return false;
            }
        }
    }
}
