namespace FSangou11.Map
{
    /// <summary>地图上的建筑/据点类型。</summary>
    public enum BuildingType
    {
        City = 0,      // 城市
        Port = 1,      // 港口
        Pass = 2,      // 关隘
        Base = 3,      // 据点（阵）
        Fort = 4,      // 砦
        Farm = 5,      // 农田
        Market = 6,    // 市场
        Barracks = 7   // 兵营
    }

    public static class BuildingInfo
    {
        public static string DisplayName(BuildingType t)
        {
            switch (t)
            {
                case BuildingType.City: return "城市";
                case BuildingType.Port: return "港口";
                case BuildingType.Pass: return "关隘";
                case BuildingType.Base: return "据点";
                case BuildingType.Fort: return "砦";
                case BuildingType.Farm: return "农田";
                case BuildingType.Market: return "市场";
                case BuildingType.Barracks: return "兵营";
                default: return "建筑";
            }
        }

        public static BuildingType FromString(string s)
        {
            if (string.IsNullOrEmpty(s)) return BuildingType.City;
            switch (s.Trim().ToLowerInvariant())
            {
                case "city": return BuildingType.City;
                case "port": return BuildingType.Port;
                case "pass": return BuildingType.Pass;
                case "base": return BuildingType.Base;
                case "fort": return BuildingType.Fort;
                case "farm": return BuildingType.Farm;
                case "market": return BuildingType.Market;
                case "barracks": return BuildingType.Barracks;
                default: return BuildingType.City;
            }
        }
    }
}
