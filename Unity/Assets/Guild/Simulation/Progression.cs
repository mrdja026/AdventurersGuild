using System;

namespace Guild.Simulation
{
    public static partial class Prototype
    {
        // G87 playtest. Cumulative allowances from the hero's original scores.
        internal const int InitialMaximum = 17, VeteranMaximum = 19;
        // G92–94. An unassisted specialist completes 8, 6 and 4 drills on
        // three successive daytime shifts after a full night of rest.
        const int WeeklySkill = 7 * (8 + 6 + 4) * SkillPerDrill;
        public const int PracticeGain = 8, AbilityThreshold = 168 * PracticeGain;
        public static int SkillThreshold(int rank) => rank switch
        {
            0 => 0, 1 => 3 * WeeklySkill, 2 => 8 * WeeklySkill, 3 => 15 * WeeklySkill,
            _ => throw new ArgumentOutOfRangeException(nameof(rank))
        };
        public static int SkillRank(int points) => points >= SkillThreshold(3) ? 3 :
            points >= SkillThreshold(2) ? 2 : points >= SkillThreshold(1) ? 1 : 0;
        internal static int IncreaseBudget(int level) => level < 4 ? 3 : 5;
        internal static int AbilityAllowance(int level) => level < 4 ? 2 : 4;
        internal static int AbilityMaximum(int level) => level < 4 ? InitialMaximum : VeteranMaximum;
        internal static int ProficiencyAt(int level) => level < 5 ? Proficiency : 3;

        // 2024 class arrays in Strength, Dexterity, Constitution, Intelligence,
        // Wisdom and Charisma order. Random heroes use the same priorities.
        internal static int[] StandardScores(Role role) => role switch
        {
            Role.Fighter   => new[] { 15, 14, 13,  8, 10, 12 },
            Role.Cleric    => new[] { 14,  8, 13, 10, 15, 12 },
            Role.Rogue     => new[] { 12, 15, 13, 14, 10,  8 },
            Role.Wizard    => new[] {  8, 12, 13, 15, 14, 10 },
            Role.Ranger    => new[] { 12, 15, 13,  8, 14, 10 },
            Role.Barbarian => new[] { 15, 13, 14, 10, 12,  8 },
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };
    }

    public sealed partial class Hero
    {
        readonly int[] startingScores;
        public int SkillLimit => Prototype.SkillThreshold(Prototype.ProficiencyAt(Level));
        public int TrainedBonus(Activity subject) => Prototype.SkillRank(Math.Min(SkillLimit, SkillFor(subject)));

        public int RemainingIncreases
        {
            get
            {
                int left = Prototype.IncreaseBudget(Level);
                for (int i = 0; i < stats.Length; i++)
                    left -= stats[i].Score - startingScores[i];
                return Math.Max(0, left);
            }
        }

        public int TrainingCap(Ability ability)
        {
            int current = this[ability].Score;
            int personal = startingScores[(int)ability] + Prototype.AbilityAllowance(Level);
            int maximum = Math.Min(Math.Min(personal, Prototype.AbilityMaximum(Level)), Stat.Cap);
            // Existing saves may already exceed the current level's limits.
            return Math.Max(current, Math.Min(maximum, current + RemainingIncreases));
        }

        internal int AllowedProgress(Ability ability, int amount)
        {
            var stat = this[ability];
            int limit = TrainingCap(ability);
            int room = (limit - stat.Score) * Prototype.AbilityThreshold - stat.Progress;
            return Math.Max(0, Math.Min(room, amount));
        }

        internal int GainAttribute(Ability ability, int amount) =>
            this[ability].Gain(AllowedProgress(ability, amount));

        internal int AllowedSkill(Activity subject, int amount) =>
            Math.Max(0, Math.Min(SkillLimit - SkillFor(subject), amount));
    }
}
