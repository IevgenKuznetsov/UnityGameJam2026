namespace Features.GameUI
{
    public class PlayerSkillChoice
    {
        public bool IsCompare;
        public int SkillIndex;

        public static PlayerSkillChoice Compare() => new() { IsCompare = true, SkillIndex = -1 };
        public static PlayerSkillChoice Skill(int index) => new() { IsCompare = false, SkillIndex = index };
    }
}
