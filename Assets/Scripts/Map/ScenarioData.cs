using System.Collections.Generic;

namespace FSangou11.Map
{
    // 以下均为 JsonUtility 可序列化的数据传输对象（字段名需与 JSON 键一致）。

    [System.Serializable]
    public class ScenarioData
    {
        public string id;
        public string name;
        public string description;
        public string playerFactionId;
        public int width;
        public int height;
        public List<string> terrainRows = new List<string>();
        public List<CityDto> cities = new List<CityDto>();
        public List<SpawnDto> buildings = new List<SpawnDto>();
    }

    [System.Serializable]
    public class CityDto
    {
        public string id;
        public string name;
        public string type;
        public string factionId;
        public int col;
        public int row;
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
        public List<string> generals = new List<string>();
    }

    [System.Serializable]
    public class SpawnDto
    {
        public string id;
        public string name;
        public string type;
        public int col;
        public int row;
    }

    [System.Serializable]
    public class FactionDto
    {
        public string id;
        public string name;
        public string leader;
        public string color;
        public string capital;
        public string description;
    }

    [System.Serializable]
    public class FactionTable
    {
        public List<FactionDto> factions = new List<FactionDto>();
    }
}
