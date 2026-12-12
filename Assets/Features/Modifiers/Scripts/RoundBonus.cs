namespace Features.Modifiers
{
    public class RoundBonus
    {
        public RoundBonusTrigger Trigger { get; }
        public RoundBonusStat Stat { get; }
        public int Delta { get; }

        public RoundBonus(RoundBonusTrigger trigger, RoundBonusStat stat, int delta)
        {
            Trigger = trigger;
            Stat = stat;
            Delta = delta;
        }
    }
}
