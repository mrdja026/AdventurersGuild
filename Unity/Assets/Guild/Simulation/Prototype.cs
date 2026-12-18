using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    // G14: illustrative content and tuning only. No answers to GDD section 16.
    public static partial class Prototype
    {
        public const int BlockMs = 4000, StartingCopper = 80, TimberPay = 8, ClinicPay = 20;
        public const int DailyWage = 1, Meal = 1, Lodging = 1, Repair = 1, Hall = 1, SharePercent = 20;
        // Round a worker's fractional copper in their favour.
        public static int WorkShare(int gross) => (int)(((long)gross * SharePercent + 99) / 100);
        public const int CopperPerSilver = 10, SilverPerGold = 10, CopperPerGold = CopperPerSilver * SilverPerGold;
        public const int ThresholdFactor = 10, WorkGain = 2, GateGain = 6;
        public const int Drills = 8, SkillPerDrill = 2;
        public const int ChoiceBlock = 4, GateBlock = 5;
        public const string FighterName = "Milos", ClericName = "Iva";
        public const string FighterId = "milos", ClericId = "iva";

        // G23 playtest. Specialties affect growth. Every hero gets the same wage for a job.
        private const int OtherWorkGain = 1, OtherSkillPercent = 75;
        private static readonly (Role Specialist, Activity Work, Activity Training, int Pay, Ability Focus)[] Subjects =
        {
            (Role.Fighter, Activity.Timber, Activity.Shields, TimberPay, Ability.Strength),
            (Role.Cleric, Activity.Clinic, Activity.Restoration, ClinicPay, Ability.Wisdom),
            (Role.Rogue, Activity.RepairLocks, Activity.Lockpicking, 11, Ability.Dexterity),
            (Role.Wizard, Activity.Appraisal, Activity.Warding, 16, Ability.Intelligence),
            (Role.Ranger, Activity.Fletching, Activity.Archery, 6, Ability.Dexterity),
            (Role.Barbarian, Activity.Freight, Activity.HeavyAxe, 5, Ability.Strength),
            (Role.Fighter, Activity.Patrol, Activity.Endurance, 12, Ability.Constitution),
            (Role.Cleric, Activity.Mediation, Activity.Persuasion, 13, Ability.Charisma),
            (Role.Rogue, Activity.TrapInspection, Activity.Investigation, 18, Ability.Intelligence),
            (Role.Wizard, Activity.ScrollCopying, Activity.Calligraphy, 9, Ability.Dexterity),
            (Role.Ranger, Activity.Guiding, Activity.Tracking, 10, Ability.Wisdom),
            (Role.Barbarian, Activity.CrewLead, Activity.Rallying, 14, Ability.Charisma)
        };

        public static IReadOnlyList<Activity> Works { get; } =
            Array.AsReadOnly(Array.ConvertAll(Subjects, s => s.Work));
        public static IReadOnlyList<Activity> Trainings { get; } =
            Array.AsReadOnly(Array.ConvertAll(Subjects, s => s.Training));

        // The first pair for each role seeds the original comparison week.
        public static (Activity Work, Activity Training, int Pay, Ability Focus) Routine(Role role)
        {
            foreach (var s in Subjects)
                if (s.Specialist == role) return (s.Work, s.Training, s.Pay, s.Focus);
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        private static readonly Dictionary<Activity, (Role specialist, Ability focus, int pay, bool training)> Activities =
            new Dictionary<Activity, (Role, Ability, int, bool)>();

        static Prototype()
        {
            foreach (var s in Subjects)
            {
                Activities.Add(s.Work, (s.Specialist, s.Focus, s.Pay, false));
                Activities.Add(s.Training, (s.Specialist, s.Focus, 0, true));
            }
        }

        internal static bool CanAssign(Activity activity) => activity == Activity.Idle || Activities.ContainsKey(activity);
        public static Role Specialist(Activity activity) => Activities[activity].specialist;
        public static Ability Focus(Activity activity) =>
            activity == Activity.Gate ? Ability.Strength : Activities[activity].focus;
        public static bool IsTraining(Activity activity) =>
            Activities.TryGetValue(activity, out var a) && a.training;
        public static int Pay(Activity activity) =>
            Activities.TryGetValue(activity, out var a) ? a.pay : 0;

        // G16: one authored shortlist. Fees, timing and practice patterns are for comparison only.
        public const int TripBlocks = 2;
        public const string Destination = "Riverside";
        public static IReadOnlyList<string> RecruiterNames { get; } =
            Array.AsReadOnly(new[] { "Sena", "Oleg" });

        private const string SteadyId = "rada", ProspectId = "dara";
        internal static IReadOnlyList<Candidate> Riverside { get; } = Array.AsReadOnly(new[]
        {
            new Candidate(SteadyId, "Rada", Role.Fighter, CopperPerGold, "Steady",
                "Earn a place in the town guard.",
                "She finished every yard shift this month. Her shield work was sound, even after a long day.",
                16, 11, 15, 10, 12, 9),
            new Candidate(ProspectId, "Dara", Role.Fighter, 150, "High, limited evidence",
                "Hold the line for a wounded ally.",
                "She learned the shield turn in two tries. I saw her leave early at the next practice.",
                14, 15, 13, 12, 9, 13)
        });

        // Fixed sequence per learner and subject, independent of speed and other heroes.
        private static readonly int[] ProspectDrills = { 7, 2, 6, 4 };
        private static (int drills, int rate) Practice(string heroId, int session) => heroId switch
        {
            SteadyId => (9, 1),
            ProspectId => (ProspectDrills[session % ProspectDrills.Length], 3),
            _ => (Drills, SkillPerDrill)
        };

        // Show nominal gains before the cap without revealing a recruit's next drill count.
        public static (int progress, int skill) Preview(Hero hero, Activity activity) =>
            Gains(hero, activity, preview: true);

        internal static (int progress, int skill) Gains(Hero hero, Activity activity, bool preview = false)
        {
            if (activity == Activity.Idle) return (0, 0);
            if (activity == Activity.Gate) return (GateGain, 0);
            var subject = Activities[activity];
            bool specialist = hero.Role == subject.specialist;
            if (!subject.training) return (specialist ? WorkGain : OtherWorkGain, 0);
            var (drills, rate) = preview ? (Drills, SkillPerDrill) : Practice(hero.Id, hero.SessionsFor(activity));
            int skill = drills * rate;
            if (!specialist) skill = skill * OtherSkillPercent / 100;
            return (drills, skill + hero.ToolBonus(activity));
        }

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
            // Stagger later shifts.
            void Shifts(Role role, int[] work, int[] training)
            {
                var routine = Routine(role);
                foreach (int slot in work) guild.Assign(role, slot, routine.Work);
                foreach (int slot in training) guild.Assign(role, slot, routine.Training);
            }
            Shifts(Role.Rogue, new[] { 6, 13, 16, 20, 25 }, new[] { 4, 9, 14, 21, 26 });
            Shifts(Role.Wizard, new[] { 5, 8, 13, 16, 25 }, new[] { 2, 10, 17, 22, 24 });
            Shifts(Role.Ranger, new[] { 8, 17, 20, 24 }, new[] { 5, 12, 18, 21, 25 });
            Shifts(Role.Barbarian, new[] { 4, 18 }, new[] { 2, 8, 13, 20, 24 });
            Shifts(Role.Fighter, new[] { ChoiceBlock, 16, 21 }, new[] { GateBlock, 8, 25 });
            Shifts(Role.Cleric, new[] { 6, 9, 12, 20, 24 }, new[] { 13 });
        }

        public static string Label(Activity a) => a switch
        {
            Activity.Idle => "Rest",
            Activity.Restoration => "Healing",
            Activity.RepairLocks => "Fix locks",
            Activity.HeavyAxe => "Heavy axe",
            Activity.Patrol => "Bridge patrol",
            Activity.TrapInspection => "Inspect traps",
            Activity.ScrollCopying => "Copy scrolls",
            Activity.Guiding => "Guide travelers",
            Activity.CrewLead => "Lead crew",
            Activity.Rallying => "Rallying cries",
            _ => a.ToString()
        };

        public static string StatLabel(Ability ability) => ability.ToString().Substring(0, 3).ToUpperInvariant();
    }
}
