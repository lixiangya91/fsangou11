using FSangou11.Hex;
using UnityEngine;

namespace FSangou11.Battle
{
    /// <summary>战斗全部数值公式与常量的集中处。逻辑层与 UI 层共用，确保数值不分叉。</summary>
    public static class BattleConfig
    {
        public const int FieldWidth = 14;
        public const int FieldHeight = 10;
        public const int MaxRounds = 20;

        public const int TacticPointsPerRound = 12;
        public const int TacticPointsMax = 100;

        /// <summary>兵科适性系数。</summary>
        public static float ArmFactor(string grade)
        {
            switch (grade)
            {
                case "S": return 1.30f;
                case "A": return 1.15f;
                case "B": return 1.00f;
                case "C": return 0.85f;
                default: return 1.00f;
            }
        }

        public static float TroopFactor(int troops)
        {
            return Mathf.Clamp(0.35f + troops / 12000f, 0.35f, 3.0f);
        }

        public static float MoraleFactor(BattleUnit unit)
        {
            return 0.55f + unit.Morale / 222.2f;
        }

        /// <summary>地形防御加成。</summary>
        public static float TerrainDefense(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Plain: return 0f;
                case TerrainType.Grassland: return 0.05f;
                case TerrainType.Forest: return 0.15f;
                case TerrainType.Hill: return 0.25f;
                case TerrainType.Mountain: return 0.40f;
                case TerrainType.Marsh: return 0.10f;
                case TerrainType.Wasteland: return 0.05f;
                case TerrainType.Desert: return 0.05f;
                default: return 0f;
            }
        }

        public static float Offense(BattleUnit unit, float tacticMult)
        {
            float arm = ArmFactor(unit.ArmGrade());
            float baseOff = (unit.Attack * 0.6f + unit.Leadership * 0.4f) * arm * TroopFactor(unit.Troops);
            return baseOff * tacticMult * unit.AtkBuffMult;
        }

        public static float Defense(BattleUnit unit)
        {
            float arm = ArmFactor(unit.ArmGrade());
            float baseDef = (unit.Leadership * 0.7f + unit.Intelligence * 0.3f) * arm * TroopFactor(unit.Troops);
            float terrain = 1f + unit.FieldTerrainDefense;
            return baseDef * terrain * unit.DefBuffMult;
        }

        /// <summary>攻击方 → 守方的基础杀伤。</summary>
        public static int ComputeKills(BattleUnit attacker, BattleUnit defender, float tacticMult, float randFactor, int flankCount)
        {
            float offense = Offense(attacker, tacticMult);
            float defense = Mathf.Max(1f, Defense(defender));
            float ratio = offense / defense;
            float kills = defender.Troops * 0.06f * ratio * MoraleFactor(attacker) * randFactor;
            if (flankCount >= 2) kills *= 1.20f;
            return Mathf.Max(1, Mathf.RoundToInt(kills));
        }

        /// <summary>近战反击伤害（弩/弓不反击）。</summary>
        public static bool CanCounter(BattleUnit defender)
        {
            return defender.ArmType != FSangou11.Characters.ArmType.Crossbow
                && defender.ArmType != FSangou11.Characters.ArmType.Navy;
        }

        public static int AttackRange(int armType)
        {
            return armType == FSangou11.Characters.ArmType.Crossbow ? 2 : 1;
        }

        /// <summary>是否近战（可反击 / 被反击判定）。</summary>
        public static bool IsMelee(int armType)
        {
            return armType != FSangou11.Characters.ArmType.Crossbow;
        }
    }
}
