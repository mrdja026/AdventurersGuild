using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    // G14: illustrative content and tuning only. No answers to GDD section 16.
    public static partial class Prototype
    {
        // G36–37 playtest.
        public const int Tired = 5, Exhausted = 8, ForcedRest = 12;
        public const int TiredPercent = 75, ExhaustedPercent = 50;
        public const int DayRecovery = 5, MaxConBonus = 2, LostSleep = 3;
        public const int JobLoad = 4, JobSecondary = 1, PracticeLoad = 5, PracticeSecondary = 2;
        public static int Openings(Activity work, int day)
        {
            if (Pay(work) == 0 || day < 0) throw new ArgumentOutOfRangeException();
            var pattern = Subjects[Activities[work].index].openings;
            if (work == Activity.ScrollCopying && day / 7 % 2 == 1) pattern = "0100100";
            return pattern[day % 7] - '0';
        }
        public static string Sponsor(Activity job) => Subjects[Activities[job].index].sponsor;
        public static bool Physical(Activity task) => Subjects[Activities[task].index].physical;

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

        // G54–56. Trial equipment, encounter pacing and threat estimates. Both
        // sides use the same class kit, ability modifiers and attack rules.
        internal const int MercenaryDraws = 24, BudgetTolerance = 12, PartySizeDie = 6;
        internal const int RoundLimit = 10, HealingCharges = 2, HealingDie = 8;
        internal const int Proficiency = 2, StanceShift = 1, RallyBonus = 1;
        internal const int TiredPenalty = 1, ExhaustedPenalty = 2;
        internal static (string Action, Ability Ability, int Hp, int Armor, int Die) Kit(Role role) => role switch
        {
            Role.Fighter   => ("Longsword",  Ability.Strength,     12, 15,  8),
            Role.Cleric    => ("Sun bolt",   Ability.Wisdom,       10, 15,  6),
            Role.Rogue     => ("Dagger",     Ability.Dexterity,    10, 11,  6),
            Role.Wizard    => ("Frost bolt", Ability.Intelligence,  8, 11, 10),
            Role.Ranger    => ("Longbow",    Ability.Dexterity,    12, 12,  8),
            Role.Barbarian => ("Greataxe",   Ability.Strength,     14, 13, 12),
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        // G23 playtest. Specialties affect growth. Every hero gets the same wage for a job.
        private const int OtherWorkGain = 1, OtherSkillPercent = 75;
        // Each openings digit represents a day of funded shifts, Monday first.
        private static readonly (Role Specialist, Activity Work, Activity Training, int Pay, Ability Focus,
            string sponsor, string openings, bool physical)[] Subjects =
        {
            (Role.Fighter, Activity.Timber, Activity.Shields, TimberPay, Ability.Strength, "Anvil", "3333333", true),
            (Role.Cleric, Activity.Clinic, Activity.Restoration, ClinicPay, Ability.Wisdom, "Mossy", "1111011", false),
            (Role.Rogue, Activity.RepairLocks, Activity.Lockpicking, 11, Ability.Dexterity, "Latch", "1101111", false),
            (Role.Wizard, Activity.Appraisal, Activity.Warding, 16, Ability.Intelligence, "Inkblot", "1111101", false),
            (Role.Ranger, Activity.Fletching, Activity.Archery, 6, Ability.Dexterity, "Fletch", "1111111", true),
            (Role.Barbarian, Activity.Freight, Activity.HeavyAxe, 5, Ability.Strength, "Flint", "3333333", true),
            (Role.Fighter, Activity.Patrol, Activity.Endurance, 12, Ability.Constitution, "Buckle", "1000100", true),
            (Role.Cleric, Activity.Mediation, Activity.Persuasion, 13, Ability.Charisma, "Tankard", "0010000", false),
            (Role.Rogue, Activity.TrapInspection, Activity.Investigation, 18, Ability.Intelligence, "Latch", "0000010", false),
            (Role.Wizard, Activity.ScrollCopying, Activity.Calligraphy, 9, Ability.Dexterity, "Inkblot", "0101000", false),
            (Role.Ranger, Activity.Guiding, Activity.Tracking, 10, Ability.Wisdom, "Tangle", "0010001", false),
            (Role.Barbarian, Activity.CrewLead, Activity.Rallying, 14, Ability.Charisma, "Flint", "0000100", false)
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

        private static readonly Dictionary<Activity, (Role specialist, Ability focus, int pay, bool training, int index)> Activities =
            new Dictionary<Activity, (Role, Ability, int, bool, int)>();

        static Prototype()
        {
            for (int i = 0; i < Subjects.Length; i++)
            {
                var s = Subjects[i];
                Activities.Add(s.Work, (s.Specialist, s.Focus, s.Pay, false, i));
                Activities.Add(s.Training, (s.Specialist, s.Focus, 0, true, i));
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
            Array.AsReadOnly(new[] { "Quillbit", "Sir Snoop" });

        private const string SteadyId = "rada", ProspectId = "dara";
        internal static IReadOnlyList<Candidate> Riverside { get; } = Array.AsReadOnly(new[]
        {
            new Candidate(SteadyId, "Rada", Role.Fighter, CopperPerGold, "Steady",
                "Improve endurance for the town guard.",
                "She finished every yard shift this month. Her shield work was sound, even after a long day.",
                16, 11, 15, 10, 12, 9),
            new Candidate(ProspectId, "Dara", Role.Fighter, 150, "High, limited evidence",
                "Master shield drills to protect a wounded ally.",
                "She learned the shield turn in two tries. I saw her leave early at the next practice.",
                14, 15, 13, 12, 9, 13)
        });

        // Fixed sequence per learner and subject, independent of speed and other heroes.
        private static readonly int[] ProspectDrills = { 7, 2, 6, 4 };
        private static (int drills, int rate) Practice(string heroId, int session) => heroId switch
        {
            SteadyId => (9, 1),
            ProspectId => (ProspectDrills[session % ProspectDrills.Length], 3),
            "mira" or "bora" => (Drills - 2, SkillPerDrill),
            _ => (Drills, SkillPerDrill)
        };

        // Estimate without revealing the learner's next drill count. Real and
        // projected work both stop at the same personal and shared limits.
        public static (int progress, int skill) Preview(Hero hero, Activity activity, int? efficiency = null)
        {
            if (activity == Activity.Idle) return (0,0);
            var gains = Gains(hero, activity, efficiency ?? hero.Fatigue.Efficiency(activity), preview: true);
            return (hero.AllowedProgress(Focus(activity), gains.progress), gains.skill);
        }

        internal static (int progress, int skill) Gains(Hero hero, Activity activity, int efficiency = 100, bool preview = false)
        {
            if (activity == Activity.Idle) return (0, 0);
            if (activity == Activity.Gate) return (GateGain, 0);
            var subject = Activities[activity];
            bool specialist = hero.Role == subject.specialist;
            if (!subject.training) return (specialist ? WorkGain : OtherWorkGain, 0);
            var (drills, rate) = preview ? (Drills, SkillPerDrill) : Practice(hero.Id, hero.SessionsFor(activity));
            drills = PracticeEffort(hero, activity, drills, preview);
            drills = Math.Max(1, drills * efficiency / 100);
            int skill = drills * rate;
            if (!specialist) skill = skill * OtherSkillPercent / 100;
            return (drills, hero.AllowedSkill(activity, skill + hero.ToolBonus(activity)));
        }

        internal static Hero[] Roster(bool standard = false)
        {
            var fighter = new Hero(FighterId, FighterName, Role.Fighter, 15, 12, 14, 9, 10, 11);
            fighter[Ability.Strength].Gain(135);
            var founders = new[] {
                fighter,
                new Hero(ClericId, ClericName, Role.Cleric, 10, 11, 13, 12, 15, 14),
                new Hero("vuk", "Vuk", Role.Rogue, 11, 16, 12, 13, 10, 12),
                new Hero("mira", "Mira", Role.Wizard, 8, 13, 11, 16, 14, 10),
                new Hero("tara", "Tara", Role.Ranger, 12, 15, 13, 11, 14, 9),
                new Hero("bora", "Bora", Role.Barbarian, 16, 12, 15, 9, 11, 10)
            };
            return standard ? Array.ConvertAll(founders, h => new Hero(h.Id,h.Name,h.Role,StandardScores(h.Role))) : founders;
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
