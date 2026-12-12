using System.Collections.Generic;
using System.IO;
using FSangou11.Characters;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Core
{
    /// <summary>存档中的单个城市状态（仅 City 类型据点）。</summary>
    [System.Serializable]
    public class CitySaveDto
    {
        public string id;
        public string factionId;
        public int gold;
        public int food;
        public int troops;
        public int maxTroops;
        public int morale;
        public int durability;
        public int maxDurability;
        public int agriculture;
        public int commerce;
        public int technology;
        public int order;
        public int training;
        public int levyCooldown;
    }

    /// <summary>存档中的单个武将状态。</summary>
    [System.Serializable]
    public class GeneralSaveDto
    {
        public string id;
        public string factionId;
        public string cityId;
        public int level;
        public int exp;
        public string assignedTaskId = "";
        public string taskCityId = "";
    }

    /// <summary>全状态存档数据（JsonUtility 可序列化）。</summary>
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;
        public string scenarioResource;
        public string playerFactionId;
        public int turnNumber;
        public int year;
        public int month;

        public List<CitySaveDto> cities = new List<CitySaveDto>();
        public List<GeneralSaveDto> generals = new List<GeneralSaveDto>();
    }

    /// <summary>存档系统：全状态 JSON 存取（城市 / 武将 / 势力归属 / 时间）。</summary>
    public static class SaveSystem
    {
        public static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, "fsangou11_save.json"); }
        }

        public static bool HasSave()
        {
            return File.Exists(SavePath);
        }

        public static bool Save(SaveData data)
        {
            if (data == null) return false;
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[SaveSystem] 保存失败: " + e.Message);
                return false;
            }
        }

        public static SaveData Load()
        {
            if (!HasSave()) return null;
            try
            {
                string json = File.ReadAllText(SavePath);
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[SaveSystem] 读取失败: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (HasSave()) File.Delete(SavePath);
        }

        // ------------------------------------------------------------ 采集 / 应用

        /// <summary>把当前游戏上下文采集为存档数据。</summary>
        public static SaveData Capture(GameContext ctx)
        {
            SaveData data = new SaveData();
            if (ctx == null) return data;

            data.scenarioResource = ctx.ScenarioResource;
            data.playerFactionId = ctx.PlayerFactionId;
            data.turnNumber = ctx.TurnNumber;
            data.year = ctx.Year;
            data.month = ctx.Month;

            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState city = ctx.Cities[i];
                if (city == null || city.Type != BuildingType.City) continue;

                data.cities.Add(new CitySaveDto
                {
                    id = city.Id,
                    factionId = city.FactionId,
                    gold = city.Gold,
                    food = city.Food,
                    troops = city.Troops,
                    maxTroops = city.MaxTroops,
                    morale = city.Morale,
                    durability = city.Durability,
                    maxDurability = city.MaxDurability,
                    agriculture = city.Agriculture,
                    commerce = city.Commerce,
                    technology = city.Technology,
                    order = city.Order,
                    training = city.Training,
                    levyCooldown = city.LevyCooldown
                });
            }

            foreach (GeneralData g in ctx.Generals.All)
            {
                if (g == null) continue;
                data.generals.Add(new GeneralSaveDto
                {
                    id = g.Id,
                    factionId = g.FactionId,
                    cityId = g.CityId,
                    level = g.Level,
                    exp = g.Exp,
                    assignedTaskId = g.AssignedTaskId,
                    taskCityId = g.TaskCityId
                });
            }

            return data;
        }

        /// <summary>把存档数据应用到游戏上下文（会先用存档的剧本重新初始化，再覆盖状态）。</summary>
        public static bool Apply(GameContext ctx, SaveData data)
        {
            if (ctx == null || data == null) return false;

            if (!string.IsNullOrEmpty(data.scenarioResource)) ctx.ScenarioResource = data.scenarioResource;
            ctx.Initialize();
            if (!ctx.IsReady) return false;

            // 城市标量状态与归属
            for (int i = 0; i < data.cities.Count; i++)
            {
                CitySaveDto dto = data.cities[i];
                if (dto == null) continue;
                CityState city = ctx.GetCity(dto.id);
                if (city == null) continue;

                city.FactionId = string.IsNullOrEmpty(dto.factionId) ? null : dto.factionId;
                city.Gold = dto.gold;
                city.Food = dto.food;
                city.Troops = dto.troops;
                city.MaxTroops = dto.maxTroops > 0 ? dto.maxTroops : city.MaxTroops;
                city.Morale = dto.morale;
                city.Durability = dto.durability;
                city.MaxDurability = dto.maxDurability > 0 ? dto.maxDurability : city.MaxDurability;
                city.Agriculture = dto.agriculture;
                city.Commerce = dto.commerce;
                city.Technology = dto.technology;
                city.Order = dto.order;
                city.Training = dto.training;
                city.LevyCooldown = dto.levyCooldown;
                city.GeneralIds.Clear();
            }

            // 武将状态
            for (int i = 0; i < data.generals.Count; i++)
            {
                GeneralSaveDto dto = data.generals[i];
                if (dto == null) continue;
                GeneralData g = ctx.Generals.Get(dto.id);
                if (g == null) continue;

                g.FactionId = string.IsNullOrEmpty(dto.factionId) ? null : dto.factionId;
                g.CityId = string.IsNullOrEmpty(dto.cityId) ? null : dto.cityId;
                g.Level = dto.level > 0 ? dto.level : 1;
                g.Exp = dto.exp;
                g.AssignedTaskId = string.IsNullOrEmpty(dto.assignedTaskId) ? "" : dto.assignedTaskId;
                g.TaskCityId = string.IsNullOrEmpty(dto.taskCityId) ? "" : dto.taskCityId;
            }

            // 依据武将/城市归属重建势力名册
            for (int i = 0; i < ctx.Factions.Count; i++)
            {
                ctx.Factions[i].CityIds.Clear();
                ctx.Factions[i].GeneralIds.Clear();
            }
            foreach (GeneralData g in ctx.Generals.All)
            {
                if (g == null) continue;
                FactionState f = ctx.GetFaction(g.FactionId);
                if (f != null && !f.GeneralIds.Contains(g.Id)) f.GeneralIds.Add(g.Id);
                if (string.IsNullOrEmpty(g.CityId)) continue;
                CityState city = ctx.GetCity(g.CityId);
                if (city != null && !city.GeneralIds.Contains(g.Id)) city.GeneralIds.Add(g.Id);
            }
            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState city = ctx.Cities[i];
                if (city.Type != BuildingType.City || city.IsNeutral) continue;
                FactionState f = ctx.GetFaction(city.FactionId);
                if (f != null && !f.CityIds.Contains(city.Id)) f.CityIds.Add(city.Id);
            }

            ctx.PlayerFactionId = data.playerFactionId;
            ctx.TurnNumber = data.turnNumber > 0 ? data.turnNumber : 1;
            ctx.Year = data.year > 0 ? data.year : ctx.Year;
            ctx.Month = data.month >= 1 && data.month <= 12 ? data.month : 1;

            for (int i = 0; i < ctx.Factions.Count; i++)
            {
                ctx.Factions[i].IsPlayer = ctx.Factions[i].Id == ctx.PlayerFactionId;
            }

            ctx.RebuildTerritory();
            Debug.Log("[SaveSystem] 存档已载入：" + ctx.Cities.Count + " 城 / " + ctx.Generals.Count + " 武将。");
            return true;
        }
    }
}
