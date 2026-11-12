namespace Features.GameLogic
{
    public static class MatchConstants
    {
        // Lucky number range — 2 dice per side, faces 1–6, so possible sums are 2–12.
        // Unity Random.Range(int,int) is max-exclusive, so (Min, Max+1) gives [2,12].
        public const int LuckyNumberMin = 2;
        public const int LuckyNumberMax = 12;

        // Dice count per side
        public const int DicePerSide = 2;

        // Special face numeric values (used in roll sum calculation)
        public const int SkullFaceValue = 1;
        public const int HeartFaceValue = 6;
        public const int LuckFaceValue = 4;

        // Outcome deltas
        public const int WinLuckCost = -1;
        public const int LoseLuckGain = 1;
        public const int LoseHpCost = -1;
        public const int LuckyTieLuckGain = 2;
        public const int NormalTieHpCost = -1;
        public const int NormalTieLuckGain = 1;

        // Special face immediate effects
        public const int SkullDamage = 1;
        public const int HeartHeal = 1;

        // Placeholder delays (ms)
        public const int EnemyConsiderDelayMs = 1200;
        public const int EnemySkillDelayMs = 1000;
        public const int PlayerSkillDelayMs = 1000;
        public const int RoundOutcomeDelayMs = 1500;
    }
}
