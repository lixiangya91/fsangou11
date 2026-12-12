using FSangou11.Characters;
using FSangou11.Hex;
using UnityEngine;

namespace FSangou11.Battle
{
    /// <summary>战场上的一个部队（通常由一名武将统率）。</summary>
    public class BattleUnit
    {
        public string Id;
        public string GeneralId;
        public string Name = "无名部队";
        public BattleSide Side;
        public int ArmType = FSangou11.Characters.ArmType.Spear;

        public int Troops;
        public int MaxTroops;
        public int Morale = 80;
        public int TacticPoints;

        public HexCoordinates Tile;
        public bool HasActed;

        public GeneralData General;

        // 临时增益（回合数，EndRound 递减）
        public int AtkBuffTurns;
        public int DefBuffTurns;
        public float AtkBuffMult = 1f;
        public float DefBuffMult = 1f;

        // 由 BattleField 在摆放时写入：所在地形防御加成
        public float FieldTerrainDefense;

        public int InitialTroops;
        public int InitialMorale;

        // 五维（无武将时用默认值）
        public int Leadership { get { return General != null ? General.Stats.Lead : 60; } }
        public int Attack { get { return General != null ? General.Stats.War : 60; } }
        public int Intelligence { get { return General != null ? General.Stats.Intel : 50; } }

        public string SpecialtyId { get { return General != null ? General.SpecialtyId : "none"; } }

        public string ArmGrade()
        {
            if (General == null) return "C";
            return General.ArmGrade(ArmType);
        }

        public bool IsAlive { get { return Troops > 0; } }

        public static BattleUnit Create(string id, GeneralData general, BattleSide side, int troops, int armType)
        {
            BattleUnit unit = new BattleUnit
            {
                Id = id,
                Side = side,
                ArmType = armType,
                Troops = troops,
                MaxTroops = Mathf.Max(troops, 1),
                Morale = 80,
                TacticPoints = 30,
                General = general,
                GeneralId = general != null ? general.Id : ""
            };
            if (general != null) unit.Name = general.Name;
            unit.InitialTroops = unit.Troops;
            unit.InitialMorale = unit.Morale;
            return unit;
        }

        public void ConsumeTroops(int amount)
        {
            Troops = Mathf.Max(0, Troops - Mathf.Max(0, amount));
        }

        public void AddTroops(int amount)
        {
            Troops = Mathf.Clamp(Troops + amount, 0, MaxTroops);
        }
    }
}
