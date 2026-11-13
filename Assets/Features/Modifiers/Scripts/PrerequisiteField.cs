namespace Features.Modifiers
{
    public enum PrerequisiteField
    {
        // Lifetime stats (for Persistent / Random)
        TotalMatchWins,
        TotalMatchLosses,
        CurrentWinStreak,
        CurrentLoseStreak,
        BlessUsedTotal,
        CurseUsedTotal,
        RerollUsedTotal,
        KickUsedTotal,

        // Match / Round stats (for Dynamic)
        BlessUsed,
        CurseUsed,
        RerollUsed,
        KickUsed,
        RoundsPlayed,
        PlayerLuckyRolls,
        PlayerHealth,
        EnemyHealth,
        PlayerLuck,
        EnemyLuck,
        RoundNumber,
        PlayerRolledLucky,
        EnemyRolledLucky
    }
}
