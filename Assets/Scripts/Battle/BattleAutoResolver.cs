namespace FSangou11.Battle
{
    /// <summary>用 BattleAiDriver 无头跑完 BattleEngine，得到确定性的战果。</summary>
    public static class BattleAutoResolver
    {
        public static void Resolve(BattleState state)
        {
            BattleEngine engine = new BattleEngine(state);
            BattleAiDriver driver = new BattleAiDriver(state, engine);
            state.Phase = BattlePhase.Acting;

            int guard = 0;
            while (state.Phase != BattlePhase.Resolved && guard++ < 2000)
            {
                if (!driver.ActSide())
                {
                    if (engine.EndRound()) break;
                }
            }

            if (state.Phase != BattlePhase.Resolved) state.CheckVictory();
        }
    }
}
