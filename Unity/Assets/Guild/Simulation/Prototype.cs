using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    // G14: illustrative content and tuning only. No answers to GDD section 16.
    public static class Prototype
    {
        public const int BlockMs = 4000, StartingGold = 30, TimberPay = 12, ClinicPay = 8;
        public const int ThresholdFactor = 10, WorkGain = 2, GateGain = 6;
        public const int Drills = 8, SkillPerDrill = 2;
        public const int ChoiceBlock = 4, GateBlock = 5;
        public const string FighterName = "Milos", ClericName = "Iva";
        public const string FighterId = "milos", ClericId = "iva";

        // G20 playtest. A role's job and practice develop the same ability.
        public static (Activity Work, Activity Training, int Pay, Ability Focus) Routine(Role role) => role switch
        {
            Role.Fighter => (Activity.Timber, Activity.Shields, TimberPay, Ability.Strength),
            Role.Cleric => (Activity.Clinic, Activity.Restoration, ClinicPay, Ability.Wisdom),
            Role.Rogue => (Activity.RepairLocks, Activity.Lockpicking, 9, Ability.Dexterity),
            Role.Wizard => (Activity.Appraisal, Activity.Warding, 11, Ability.Intelligence),
            Role.Ranger => (Activity.Fletching, Activity.Archery, 8, Ability.Dexterity),
            Role.Barbarian => (Activity.Freight, Activity.HeavyAxe, 10, Ability.Strength),
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        // G16: one authored shortlist. Fees, timing and practice patterns are for comparison only.
        public const int TripBlocks = 2;
        public const string Destination = "Riverside";
        public static IReadOnlyList<string> RecruiterNames { get; } =
            Array.AsReadOnly(new[] { "Sena", "Oleg" });

        private const string SteadyId = "rada", ProspectId = "dara";
        internal static IReadOnlyList<Candidate> Riverside { get; } = Array.AsReadOnly(new[]
        {
            new Candidate(SteadyId, "Rada", Role.Fighter, 18, "Steady",
                "Earn a place in the town guard.",
                "She finished every yard shift this month. Her shield work was sound, even after a long day.",
                16, 11, 15, 10, 12, 9),
            new Candidate(ProspectId, "Dara", Role.Fighter, 42, "High, limited evidence",
                "Hold the line for a wounded ally.",
                "She learned the shield turn in two tries. I saw her leave early at the next practice.",
                14, 15, 13, 12, 9, 13)
        });

        // Fixed sequence per learner, independent of speed, idle time and other heroes.
        private static readonly int[] ProspectDrills = { 7, 2, 6, 4 };
        internal static (int drills, int rate) Practice(string heroId, int session) => heroId switch
        {
            SteadyId => (9, 1),
            ProspectId => (ProspectDrills[session % ProspectDrills.Length], 3),
            _ => (Drills, SkillPerDrill)
        };

        internal static Hero[] Roster()
        {
            var fighter = new Hero(FighterId, FighterName, Role.Fighter, 15, 12, 14, 9, 10, 11);
            fighter[Ability.Strength].Gain(135);
            return new[] {
                fighter,
                new Hero(ClericId, ClericName, Role.Cleric, 10, 11, 13, 12, 15, 14),
                new Hero("vuk", "Vuk", Role.Rogue, 11, 16, 12, 13, 10, 12),
                new Hero("mira", "Mira", Role.Wizard, 8, 13, 11, 16, 14, 10),
                new Hero("tara", "Tara", Role.Ranger, 12, 15, 13, 11, 14, 9),
                new Hero("bora", "Bora", Role.Barbarian, 16, 12, 15, 9, 11, 10)
            };
        }

        internal static void Seed(GuildWeek guild)
        {
            foreach (var hero in guild.Heroes)
            {
                var routine = Routine(hero.Role);
                guild.Assign(hero.Id, 0, routine.Work);
                guild.Assign(hero.Id, 1, routine.Training);
            }
            // Stagger later shifts. Every class can rest or move either activity.
            void Shifts(Role role, int[] work, int[] training)
            {
                var routine = Routine(role);
                foreach (int slot in work) guild.Assign(role, slot, routine.Work);
                foreach (int slot in training) guild.Assign(role, slot, routine.Training);
            }
            Shifts(Role.Rogue, new[] { 6, 16 }, new[] { 4, 9, 14, 21, 26 });
            Shifts(Role.Wizard, new[] { 5, 13 }, new[] { 2, 10, 17, 22, 24 });
            Shifts(Role.Ranger, new[] { 8, 20 }, new[] { 5, 12, 18, 21, 25 });
            Shifts(Role.Barbarian, new[] { 4, 18 }, new[] { 2, 8, 13, 20, 24 });
            guild.Assign(Role.Fighter, ChoiceBlock, Activity.Timber);
            guild.Assign(Role.Fighter, GateBlock, Activity.Timber);
            guild.Assign(Role.Cleric, 6, Activity.Clinic);
            guild.Assign(Role.Fighter, 8, Activity.Shields);
            guild.Assign(Role.Cleric, 13, Activity.Restoration);
            guild.Assign(Role.Fighter, 16, Activity.Timber);
            guild.Assign(Role.Cleric, 20, Activity.Clinic);
            guild.Assign(Role.Fighter, 25, Activity.Shields);
        }

        public static string Label(Activity a) => a switch
        {
            Activity.Idle => "Rest",
            Activity.Restoration => "Healing",
            Activity.RepairLocks => "Fix locks",
            Activity.HeavyAxe => "Heavy axe",
            _ => a.ToString()
        };

        public static string StatLabel(Ability ability) => ability.ToString().Substring(0, 3).ToUpperInvariant();
    }
}
