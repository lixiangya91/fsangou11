using System.Collections.Generic;
using UnityEngine;

namespace FSangou11.Map
{
    /// <summary>势力的运行时状态。</summary>
    public class FactionState
    {
        public string Id;
        public string Name;
        public string LeaderGeneralId;
        public string CapitalCityId;
        public string Description;
        public Color Color = Color.white;
        public bool IsPlayer;

        public readonly List<string> CityIds = new List<string>();
        public readonly List<string> GeneralIds = new List<string>();

        public bool IsAlive { get { return CityIds.Count > 0; } }
    }
}
