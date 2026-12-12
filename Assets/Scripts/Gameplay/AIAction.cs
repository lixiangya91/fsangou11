namespace FSangou11.Gameplay
{
    /// <summary>AI 行为种类。</summary>
    public enum AIActionKind
    {
        Develop,
        Conscript,
        Train,
        Levy,
        Patrol,
        Recruit,
        Attack
    }

    /// <summary>AI 的一条行动指令。</summary>
    public class AIAction
    {
        public AIActionKind Kind;
        public string CityId;
        public string GeneralId;

        // 内政
        public DomesticCommand Command;
        public string Param = "";

        // 军事
        public string TargetCityId;
        public int CommitTroops;
    }
}
