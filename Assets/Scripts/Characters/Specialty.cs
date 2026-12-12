using System.Collections.Generic;

namespace FSangou11.Characters
{
    /// <summary>兵科适性（S/A/B/C）。</summary>
    public static class ArmType
    {
        public const int Spear = 0;    // 枪
        public const int Halberd = 1;  // 戟
        public const int Crossbow = 2; // 弩
        public const int Cavalry = 3;  // 骑
        public const int Siege = 4;    // 兵器
        public const int Navy = 5;     // 水军

        public static readonly string[] Names = { "枪", "戟", "弩", "骑", "兵器", "水军" };

        public static string Name(int arm)
        {
            if (arm < 0 || arm >= Names.Length) return "?";
            return Names[arm];
        }
    }

    public class SkillInfo
    {
        public string Id;
        public string Name;
        public string Description;

        public SkillInfo(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }
    }

    /// <summary>特技目录（自研命名的占位特技）。</summary>
    public static class SkillCatalog
    {
        static readonly Dictionary<string, SkillInfo> skills = new Dictionary<string, SkillInfo>();

        static SkillCatalog()
        {
            Register("none", "无", "没有特技。");
            Register("bingxian", "兵仙", "行军与野战时部队战力提升。");
            Register("tiebi", "铁壁", "守城时防御大幅提升。");
            Register("shenji", "神算", "使用计略成功率提升。");
            Register("jijiang", "激将", "近战攻击时提升己方士气。");
            Register("qiangong", "强攻", "攻城器械威力提升。");
            Register("shuijun", "水战", "水军作战能力提升。");
            Register("qishe", "骑射", "骑兵远程与机动能力提升。");
            Register("jiance", "鉴才", "内政与人才登用成功率提升。");
            Register("fumin", "抚民", "所在城市民忠恢复更快。");
            Register("shangren", "商才", "所在城市资金收入增加。");
            Register("tuntian", "屯田", "所在城市兵粮产出增加。");
            Register("weifeng", "威风", "范围内敌军士气下降。");
            Register("yongwu", "勇武", "单挑时武力提升。");
            Register("zhihui", "指挥", "统率范围内友军攻防提升。");
        }

        static void Register(string id, string name, string description)
        {
            skills[id] = new SkillInfo(id, name, description);
        }

        public static SkillInfo Get(string id)
        {
            SkillInfo info;
            if (!string.IsNullOrEmpty(id) && skills.TryGetValue(id, out info)) return info;
            return skills["none"];
        }

        public static IEnumerable<SkillInfo> All { get { return skills.Values; } }
    }
}
