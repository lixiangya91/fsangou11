using System.Collections.Generic;
using FSangou11.Hex;

namespace FSangou11.Map
{
    /// <summary>城市 / 据点的运行时状态。</summary>
    public class CityState
    {
        public string Id;
        public string Name;
        public BuildingType Type = BuildingType.City;
        public HexCoordinates Coord;
        public string FactionId;

        public int Gold = 1000;
        public int Food = 5000;
        public int Troops = 5000;
        public int MaxTroops = 30000;
        public int Morale = 70;
        public int Durability = 4000;
        public int MaxDurability = 4000;

        // 城市开发度（0..100）
        public int Agriculture = 50;   // 农业
        public int Commerce = 50;      // 商业
        public int Technology = 30;    // 技术
        public int Order = 60;         // 治安 / 民心
        public int Training = 0;       // 训练度（0..100，战斗攻防加成）

        public int LevyCooldown;       // 征收冷却（剩余月数）

        public readonly List<string> GeneralIds = new List<string>();

        public bool IsNeutral { get { return string.IsNullOrEmpty(FactionId); } }
    }
}
