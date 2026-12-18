using System;

namespace Guild.Simulation
{
    public enum Posting { BrokenWall, SplitPatrol, Crossfire }
    public enum Formation { ProtectCasters, ShieldWall, Spread }

    public static partial class Prototype
    {
        // Trial progression for the opening tier. Experience totals are cumulative.
        public const int MaxLevel=5, StartingCharges=2;
        public static int LevelThreshold(int level) => level switch
        {
            1 => 100, 2 => 275, 3 => 500, 4 => 800, _ => 0
        };
        internal static int ExperienceFor(Posting mission,bool won) =>
            won ? 60+25*(int)mission : 25+10*(int)mission;
        internal static int RewardFor(Posting mission) => QuestReward+50*(int)mission;
        internal static int ExpectedBlocks(Posting mission) => mission switch
        {
            Posting.SplitPatrol => QuestBlocks+3, Posting.Crossfire => QuestBlocks+4, _ => QuestBlocks
        };
    }

    public sealed partial class Hero
    {
        public int Level { get; internal set; }=1;
        public int Experience { get; internal set; }
        public int MaxCharges => Prototype.StartingCharges+Level-1;
        public int Charges { get; internal set; }=Prototype.StartingCharges;

        internal void GainExperience(int amount)
        {
            Experience+=amount;
            while (Level<Prototype.MaxLevel && Experience>=Prototype.LevelThreshold(Level)) Level++;
        }
    }
}
