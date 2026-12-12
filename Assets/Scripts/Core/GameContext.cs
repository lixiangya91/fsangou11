using System.Collections.Generic;
using FSangou11.Characters;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;

namespace FSangou11.Core
{
    /// <summary>全局游戏上下文：剧本、地图、势力、城市、武将。</summary>
    public class GameContext
    {
        public static GameContext Instance { get; private set; }

        public ScenarioData Scenario;
        public HexMap Map;
        public readonly List<FactionState> Factions = new List<FactionState>();
        public readonly List<CityState> Cities = new List<CityState>();
        public GeneralDatabase Generals = new GeneralDatabase();

        public string PlayerFactionId;
        /// <summary>由「选择势力」界面指定的玩家势力；为空时采用剧本默认值。</summary>
        public string ForcedPlayerFactionId;
        public int TurnNumber = 1;
        public int Month = 1;
        public int Year = 200;

        /// <summary>当前剧本资源路径（存档需要）。默认加载全国剧本，缺失时回退精简剧本。</summary>
        public string ScenarioResource = "Data/scenario_full";

        public bool IsReady { get; private set; }

        public static GameContext EnsureCreated()
        {
            if (Instance == null) Instance = new GameContext();
            return Instance;
        }

        public void Initialize()
        {
            Factions.Clear();
            Cities.Clear();
            IsReady = false;

            TurnNumber = 1;
            Month = 1;
            Year = 200;

            Scenario = ScenarioLoader.LoadJson<ScenarioData>(ScenarioResource);
            if (Scenario == null)
            {
                Debug.LogWarning("[GameContext] 未找到剧本 " + ScenarioResource + "，回退到 Data/scenario_reduced。");
                ScenarioResource = "Data/scenario_reduced";
                Scenario = ScenarioLoader.LoadJson<ScenarioData>(ScenarioResource);
            }
            if (Scenario == null)
            {
                Debug.LogError("[GameContext] 剧本数据缺失，无法初始化。");
                return;
            }

            Map = HexMapGenerator.Generate(Scenario.terrainRows, Scenario.width, Scenario.height);

            FactionTable factionTable = ScenarioLoader.LoadJson<FactionTable>("Data/factions");
            BuildFactions(factionTable);

            BuildCities();

            GeneralTable generalTable = ScenarioLoader.LoadJson<GeneralTable>("Data/generals");
            Generals = GeneralDatabase.Build(generalTable);

            LinkGenerals();

            TerritorySystem.ComputeInfluence(Map, Cities, 4);

            PlayerFactionId = string.IsNullOrEmpty(ForcedPlayerFactionId) ? Scenario.playerFactionId : ForcedPlayerFactionId;
            for (int i = 0; i < Factions.Count; i++)
            {
                Factions[i].IsPlayer = Factions[i].Id == PlayerFactionId;
            }

            IsReady = true;
            Debug.Log(string.Format("[GameContext] 剧本《{0}》载入完成 → 地图 {1} 格 / 势力 {2} / 城市 {3} / 武将 {4}",
                Scenario.name, Map.Count, Factions.Count, Cities.Count, Generals.Count));
        }

        void BuildFactions(FactionTable table)
        {
            if (table == null || table.factions == null) return;
            for (int i = 0; i < table.factions.Count; i++)
            {
                FactionDto dto = table.factions[i];
                if (dto == null) continue;

                FactionState faction = new FactionState
                {
                    Id = dto.id,
                    Name = dto.name,
                    LeaderGeneralId = dto.leader,
                    CapitalCityId = dto.capital,
                    Description = dto.description,
                    Color = ScenarioLoader.ParseColor(dto.color, Color.gray)
                };
                Factions.Add(faction);
            }
        }

        void BuildCities()
        {
            if (Scenario.cities == null) return;
            for (int i = 0; i < Scenario.cities.Count; i++)
            {
                CityDto dto = Scenario.cities[i];
                if (dto == null) continue;

                CityState city = new CityState
                {
                    Id = dto.id,
                    Name = dto.name,
                    Type = BuildingInfo.FromString(dto.type),
                    Coord = HexCoordinates.FromOffset(dto.col, dto.row),
                    FactionId = string.IsNullOrEmpty(dto.factionId) ? null : dto.factionId,
                    Gold = dto.gold,
                    Food = dto.food,
                    Troops = dto.troops,
                    MaxTroops = dto.maxTroops > 0 ? dto.maxTroops : 30000,
                    Morale = dto.morale,
                    Durability = dto.durability,
                    MaxDurability = dto.maxDurability > 0 ? dto.maxDurability : dto.durability,
                    Agriculture = dto.agriculture > 0 ? dto.agriculture : 50,
                    Commerce = dto.commerce > 0 ? dto.commerce : 50,
                    Technology = dto.technology > 0 ? dto.technology : 30,
                    Order = dto.order > 0 ? dto.order : 60
                };

                if (dto.generals != null) city.GeneralIds.AddRange(dto.generals);
                Cities.Add(city);

                HexCell cell = Map.Get(city.Coord);
                if (cell != null) cell.BuildingId = city.Id;

                FactionState faction = GetFaction(city.FactionId);
                if (faction != null && city.Type == BuildingType.City) faction.CityIds.Add(city.Id);
            }

            // 关隘 / 港口 / 据点等建筑（中立），同样作为地图对象与可点击目标
            if (Scenario.buildings != null)
            {
                for (int i = 0; i < Scenario.buildings.Count; i++)
                {
                    SpawnDto dto = Scenario.buildings[i];
                    if (dto == null) continue;

                    CityState building = new CityState
                    {
                        Id = dto.id,
                        Name = dto.name,
                        Type = BuildingInfo.FromString(dto.type),
                        Coord = HexCoordinates.FromOffset(dto.col, dto.row),
                        FactionId = null,
                        Gold = 0,
                        Food = 0,
                        Troops = 0,
                        MaxTroops = 0,
                        Morale = 0,
                        Durability = 2000,
                        MaxDurability = 2000
                    };
                    Cities.Add(building);

                    HexCell builtCell = Map.Get(building.Coord);
                    if (builtCell != null) builtCell.BuildingId = building.Id;
                }
            }
        }

        void LinkGenerals()
        {
            foreach (GeneralData general in Generals.All)
            {
                FactionState faction = GetFaction(general.FactionId);
                if (faction != null) faction.GeneralIds.Add(general.Id);

                if (string.IsNullOrEmpty(general.CityId)) continue;
                CityState city = GetCity(general.CityId);
                if (city != null && !city.GeneralIds.Contains(general.Id))
                {
                    city.GeneralIds.Add(general.Id);
                }
            }
        }

        public FactionState GetFaction(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Factions.Count; i++)
            {
                if (Factions[i].Id == id) return Factions[i];
            }
            return null;
        }

        public CityState GetCity(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Cities.Count; i++)
            {
                if (Cities[i].Id == id) return Cities[i];
            }
            return null;
        }

        public CityState GetCityAt(HexCoordinates coord)
        {
            for (int i = 0; i < Cities.Count; i++)
            {
                if (Cities[i].Coord == coord) return Cities[i];
            }
            return null;
        }

        public Color FactionColor(string factionId)
        {
            FactionState faction = GetFaction(factionId);
            return faction != null ? faction.Color : new Color(0.62f, 0.62f, 0.62f);
        }

        /// <summary>取某势力所属的城市（仅 City 类型；关隘/港口不计入势力城市列表）。</summary>
        public List<CityState> GetCitiesOfFaction(string factionId)
        {
            List<CityState> result = new List<CityState>();
            if (string.IsNullOrEmpty(factionId)) return result;
            for (int i = 0; i < Cities.Count; i++)
            {
                CityState city = Cities[i];
                if (city.Type == BuildingType.City && city.FactionId == factionId) result.Add(city);
            }
            return result;
        }

        /// <summary>转移城市归属：维护双方 CityIds、变更驻守武将归属，并重算势力范围。newFactionId 传空表示变为中立。</summary>
        public bool TransferCity(string cityId, string newFactionId)
        {
            CityState city = GetCity(cityId);
            if (city == null) return false;

            string target = string.IsNullOrEmpty(newFactionId) ? null : newFactionId;
            if (city.FactionId == target) return true;

            FactionState oldFaction = GetFaction(city.FactionId);
            if (oldFaction != null) oldFaction.CityIds.Remove(cityId);

            city.FactionId = target;

            FactionState newFaction = GetFaction(city.FactionId);
            if (newFaction != null && city.Type == BuildingType.City && !newFaction.CityIds.Contains(cityId))
            {
                newFaction.CityIds.Add(cityId);
            }

            // 驻守武将随城易主
            for (int i = 0; i < city.GeneralIds.Count; i++)
            {
                GeneralData g = Generals.Get(city.GeneralIds[i]);
                if (g == null) continue;
                FactionState gOld = GetFaction(g.FactionId);
                if (gOld != null) gOld.GeneralIds.Remove(g.Id);
                g.FactionId = city.FactionId;
                if (newFaction != null && !newFaction.GeneralIds.Contains(g.Id)) newFaction.GeneralIds.Add(g.Id);
            }

            RebuildTerritory();
            return true;
        }

        public void RebuildTerritory()
        {
            if (Map != null) TerritorySystem.ComputeInfluence(Map, Cities, 4);
        }

        public FactionState PlayerFaction { get { return GetFaction(PlayerFactionId); } }
    }
}
