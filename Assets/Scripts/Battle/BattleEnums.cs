namespace FSangou11.Battle
{
    /// <summary>战斗阵营。</summary>
    public enum BattleSide
    {
        Attacker = 0,
        Defender = 1
    }

    /// <summary>战斗阶段。</summary>
    public enum BattlePhase
    {
        Deploy = 0,
        Acting = 1,
        Resolved = 2
    }

    /// <summary>胜负判定。</summary>
    public enum BattleVictory
    {
        None = 0,
        AttackerWins = 1,
        DefenderWins = 2
    }

    /// <summary>战法类型。</summary>
    public enum TacticKind
    {
        Damage = 0,        // 单体伤害
        AoeDamage = 1,     // 范围伤害
        RangedDamage = 2,  // 远程伤害
        MoraleDebuff = 3,  // 士气打击
        BuffAttack = 4,    // 攻击强化
        BuffDefense = 5,   // 防御强化
        Heal = 6           // 恢复兵力
    }
}
