using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum Activity { Idle, Timber, Shields, Clinic, Restoration, Gate, Hire }

    public sealed partial class Entry
    {
        public int Block { get; }
        public string HeroId { get; }
        public string Name { get; }
        public Role Role { get; }
        public Activity Activity { get; }
        public bool Missed { get; }
        public int Gold { get; }
        public int Progress { get; }
        public int Skill { get; }
        public int Drills { get; }
        public int ScoreBefore { get; }
        public int ScoreAfter { get; }

        internal Entry(int block, Hero hero, Activity activity, bool missed,
            int gold, int progress, int skill, int scoreBefore, int scoreAfter, int drills = 0)
        {
            Block = block;
            HeroId = hero.Id;
            Name = hero.Name;
            Role = hero.Role;
            Activity = activity;
            Missed = missed;
            Gold = gold;
            Progress = progress;
            Skill = skill;
            Drills = drills;
            ScoreBefore = scoreBefore;
            ScoreAfter = scoreAfter;
        }
    }

    public sealed partial class GuildWeek
    {
        public const int BlocksPerWeek = 7 * 4;
        private sealed class Schedule
        {
            public readonly Hero Hero;
            public readonly Activity[] Plan = new Activity[BlocksPerWeek];
            public Activity Underway; // A mid-block signing starts idle.
            public readonly Stat OpeningStat;

            public Schedule(Hero hero)
            {
                Hero = hero;
                var stat = hero[Focus(hero)];
                OpeningStat = new Stat(stat.Score, stat.Progress);
            }
        }

        private readonly List<Hero> heroes = new List<Hero>();
        private readonly Dictionary<string, Schedule> schedules = new Dictionary<string, Schedule>();
        private readonly List<Entry> ledger = new List<Entry>();
        private int speed;
        private bool gateAttempted;

        public IReadOnlyList<Hero> Heroes { get; }
        public IReadOnlyList<Entry> Ledger { get; }
        public int ActiveSlots => 4;
        public int Recruiters => Prototype.RecruiterNames.Count;
        public int Gold { get; private set; } = Prototype.StartingGold;
        public int Block { get; private set; }
        public int ElapsedMs { get; private set; }
        public bool GateOpen => false; // Scripted failure, even after the score increases.
        public int Speed
        {
            get => speed;
            set
            {
                if (value != 0 && value != 1 && value != 2 && value != 5 && value != 10)
                    throw new ArgumentOutOfRangeException(nameof(value));
                speed = value;
            }
        }

        public GuildWeek()
        {
            Heroes = heroes.AsReadOnly();
            Ledger = ledger.AsReadOnly();
            foreach (var hero in Prototype.Roster()) AddHero(hero);
            Prototype.Seed(this);
        }

        private void AddHero(Hero hero)
        {
            schedules.Add(hero.Id, new Schedule(hero));
            heroes.Add(hero);
        }

        private Schedule ScheduleFor(string heroId)
        {
            if (!schedules.TryGetValue(heroId, out var schedule))
                throw new ArgumentException("No such guild member.", nameof(heroId));
            return schedule;
        }

        // The original week demo addresses the starting hero of each class.
        private string Starter(Role role)
        {
            if (!Enum.IsDefined(typeof(Role), role)) throw new ArgumentOutOfRangeException(nameof(role));
            return heroes.Find(hero => hero.Role == role).Id;
        }

        public Activity Plan(Role role, int slot) => Plan(Starter(role), slot);
        public void Assign(Role role, int slot, Activity activity) => Assign(Starter(role), slot, activity);
        public Activity Current(Role role) => Current(Starter(role));

        public Activity Plan(string heroId, int slot)
        {
            if ((uint)slot >= BlocksPerWeek) throw new ArgumentOutOfRangeException(nameof(slot));
            return ScheduleFor(heroId).Plan[slot];
        }

        public void Assign(string heroId, int slot, Activity activity)
        {
            if ((uint)slot >= BlocksPerWeek) throw new ArgumentOutOfRangeException(nameof(slot));
            var schedule = ScheduleFor(heroId);
            var role = schedule.Hero.Role;
            bool fighter = role == Role.Fighter && (activity == Activity.Timber || activity == Activity.Shields);
            bool cleric = role == Role.Cleric && (activity == Activity.Clinic || activity == Activity.Restoration);
            if (!fighter && !cleric && activity != Activity.Idle)
                throw new ArgumentException("Unavailable assignment for this role.", nameof(activity));
            schedule.Plan[slot] = activity;
        }

        private Activity Scheduled(Schedule schedule) =>
            ElapsedMs == 0 ? schedule.Plan[Block % BlocksPerWeek] : schedule.Underway;

        private bool Away(string heroId) => heroId == Prototype.FighterId && Block == Prototype.GateBlock;
        public Activity Current(string heroId) => Away(heroId) ? Activity.Gate : Scheduled(ScheduleFor(heroId));

        public void Advance(int milliseconds)
        {
            if (milliseconds < 0) throw new ArgumentOutOfRangeException(nameof(milliseconds));
            if (milliseconds == 0 || Speed == 0) return;
            long elapsed = ElapsedMs + (long)milliseconds * Speed;
            while (elapsed >= Prototype.BlockMs)
            {
                Step();
                elapsed -= Prototype.BlockMs;
            }
            // Once a block starts, edits to its template apply to the next occurrence.
            if (elapsed > 0 && ElapsedMs == 0)
                foreach (var schedule in schedules.Values)
                    schedule.Underway = schedule.Plan[Block % BlocksPerWeek];
            ElapsedMs = (int)elapsed;
        }

        public void Step() => Settle(Block);

        public bool Settle(int absoluteBlock)
        {
            // Only the next dated occurrence can complete. The template repeats, the date never does.
            if (absoluteBlock != Block) return false;
            if (Block == Prototype.GateBlock) AttemptGate();
            foreach (var hero in Heroes)
            {
                var activity = Scheduled(schedules[hero.Id]);
                if (activity != Activity.Idle) Resolve(hero, activity, Away(hero.Id));
            }
            Block++;
            ElapsedMs = 0;
            return true;
        }

        public bool AttemptGate()
        {
            if (gateAttempted) return false;
            gateAttempted = true;
            Resolve(schedules[Prototype.FighterId].Hero, Activity.Gate, false);
            return true;
        }

        private static Ability Focus(Hero hero) =>
            hero.Role == Role.Fighter ? Ability.Strength : Ability.Wisdom;

        private void Resolve(Hero hero, Activity activity, bool missed)
        {
            var stat = hero[Focus(hero)];
            int before = stat.Score;
            int pay = 0, progress = 0, skill = 0, drills = 0;
            if (!missed)
            {
                bool training = activity == Activity.Shields || activity == Activity.Restoration;
                pay = activity == Activity.Timber ? Prototype.TimberPay :
                    activity == Activity.Clinic ? Prototype.ClinicPay : 0;
                if (training)
                {
                    var practice = Prototype.Practice(hero.Id, hero.TrainingSessions++);
                    drills = practice.drills;
                    skill = drills * practice.rate;
                }
                progress = stat.Gain(training ? drills :
                    activity == Activity.Gate ? Prototype.GateGain : Prototype.WorkGain);
                Gold += pay;
                hero.Earned += pay;
                hero.Skill += skill;
            }
            ledger.Add(new Entry(Block, hero, activity, missed, pay, progress, skill, before, stat.Score, drills));
        }
    }
}
