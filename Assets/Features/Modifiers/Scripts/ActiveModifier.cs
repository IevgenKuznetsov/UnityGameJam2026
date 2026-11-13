namespace Features.Modifiers
{
    public class ActiveModifier
    {
        public ModifierConfig Config { get; }
        public int RemainingRounds { get; set; }
        public bool IsPermanent => RemainingRounds < 0;

        public ActiveModifier(ModifierConfig config)
        {
            Config = config;
            RemainingRounds = config.Duration <= 0 ? -1 : config.Duration;
        }
    }
}
