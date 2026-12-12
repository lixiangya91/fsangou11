namespace FSangou11.Characters
{
    /// <summary>武将五维属性（自研近似数值）。</summary>
    [System.Serializable]
    public struct GeneralStats
    {
        public int Lead;      // 统率
        public int War;       // 武力
        public int Intel;     // 智力
        public int Politics;  // 政治
        public int Charm;     // 魅力

        public GeneralStats(int lead, int war, int intel, int politics, int charm)
        {
            Lead = lead;
            War = war;
            Intel = intel;
            Politics = politics;
            Charm = charm;
        }
    }
}
