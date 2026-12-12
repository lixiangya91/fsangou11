namespace FSangou11.Gameplay
{
    /// <summary>内政指令类型。</summary>
    public enum DomesticCommand
    {
        DevelopFarm,      // 开发农业
        DevelopCommerce,  // 开发商业
        DevelopTech,      // 开发技术
        Patrol,           // 巡查（治安）
        Conscript,        // 征兵
        Train,            // 训练
        Levy,             // 征收
        Recruit           // 登用（在野武将）
    }

    /// <summary>内政指令执行结果。</summary>
    public class DomesticResult
    {
        public bool Ok;
        public string Message = "";
        public int GoldDelta;
        public int FoodDelta;

        public static DomesticResult Fail(string message)
        {
            return new DomesticResult { Ok = false, Message = message };
        }

        public static DomesticResult Success(string message, int goldDelta = 0, int foodDelta = 0)
        {
            return new DomesticResult { Ok = true, Message = message, GoldDelta = goldDelta, FoodDelta = foodDelta };
        }
    }
}
