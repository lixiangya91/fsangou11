using System.Collections.Generic;

namespace FSangou11.Battle
{
    /// <summary>战法定义。</summary>
    public class TacticDef
    {
        public string Id;
        public string Name;
        public TacticKind Kind;
        public float Power = 1f;
        public int Range = 1;
        public int AoeRadius = 0;
        public int Cost = 40;
        public int MoraleEffect = 10;
    }

    /// <summary>把现有特技（specialtyId）一一映射为战法，零新增数据。</summary>
    public static class TacticCatalog
    {
        static readonly Dictionary<string, TacticDef> map = new Dictionary<string, TacticDef>();

        static TacticCatalog()
        {
            Reg("yongwu", "勇武·猛攻", TacticKind.Damage, 1.80f, 1, 0, 40);
            Reg("bingxian", "兵仙·神速击", TacticKind.Damage, 1.50f, 1, 0, 50);
            Reg("qiangong", "强攻·破阵", TacticKind.Damage, 1.60f, 1, 0, 45);
            Reg("shuijun", "水战·覆舟", TacticKind.Damage, 1.40f, 1, 0, 40);
            Reg("shenji", "神算·火计", TacticKind.AoeDamage, 1.15f, 2, 1, 55);
            Reg("qishe", "骑射·乱射", TacticKind.RangedDamage, 1.30f, 2, 0, 40);
            Reg("jijiang", "激将·奋击", TacticKind.BuffAttack, 1.35f, 0, 0, 35);
            Reg("shangren", "商才·犒军", TacticKind.BuffAttack, 1.20f, 0, 0, 35);
            Reg("zhihui", "指挥·严阵", TacticKind.BuffDefense, 1.35f, 1, 1, 40);
            Reg("tiebi", "铁壁·死守", TacticKind.BuffDefense, 1.40f, 0, 0, 35);
            Reg("weifeng", "威风·慑敌", TacticKind.MoraleDebuff, 1f, 1, 1, 40).MoraleEffect = 18;
            Reg("jiance", "鉴才·抚恤", TacticKind.Heal, 1f, 1, 0, 40);
            Reg("fumin", "抚民·安众", TacticKind.Heal, 1f, 1, 0, 35);
            Reg("tuntian", "屯田·补给", TacticKind.Heal, 1f, 1, 0, 40);
        }

        static TacticDef Reg(string id, string name, TacticKind kind, float power, int range, int aoe, int cost)
        {
            TacticDef def = new TacticDef
            {
                Id = id,
                Name = name,
                Kind = kind,
                Power = power,
                Range = range,
                AoeRadius = aoe,
                Cost = cost
            };
            map[id] = def;
            return def;
        }

        /// <summary>无对应战法（如 none）时返回 null。</summary>
        public static TacticDef Get(string specialtyId)
        {
            if (string.IsNullOrEmpty(specialtyId)) return null;
            TacticDef def;
            return map.TryGetValue(specialtyId, out def) ? def : null;
        }

        public static bool Has(string specialtyId)
        {
            return Get(specialtyId) != null;
        }
    }
}
