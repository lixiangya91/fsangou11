namespace FSangou11.Characters
{
    /// <summary>武将在运行时的数据。</summary>
    public class GeneralData
    {
        public string Id;
        public string Name;         // 姓名
        public string Courtesy;     // 字
        public string FactionId;
        public string CityId;
        public string PortraitKey;  // 立绘占位 key
        public string Bio;          // 列传

        public GeneralStats Stats;
        public string SpecialtyId = "none";
        public string[] ArmsGrades = { "C", "C", "C", "C", "C", "C" };

        public int Level = 1;
        public int Exp;

        // 本月内政任务（可存档）；为空表示本月空闲
        public string AssignedTaskId = "";
        public string TaskCityId = "";

        public string ArmGrade(int arm)
        {
            if (ArmsGrades == null || arm < 0 || arm >= ArmsGrades.Length) return "C";
            return ArmsGrades[arm];
        }

        public int Overall
        {
            get
            {
                return UnityEngine.Mathf.RoundToInt(
                    (Stats.Lead + Stats.War + Stats.Intel + Stats.Politics + Stats.Charm) / 5f);
            }
        }

        public SkillInfo Specialty { get { return SkillCatalog.Get(SpecialtyId); } }
    }
}
