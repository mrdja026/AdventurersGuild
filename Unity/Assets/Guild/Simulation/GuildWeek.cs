using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum Activity { Idle, Timber, Shields, Clinic, Restoration, Gate }

    public sealed partial class Entry
    {
        public int Block { get; }
        public Role Role { get; }
        public Activity Activity { get; }
        public bool Missed { get; }
        public int Gold { get; }
        public int Progress { get; }
        public int Skill { get; }
        public int ScoreBefore { get; }
        public int ScoreAfter { get; }

        internal Entry(int block, Role role, Activity activity, bool missed,
            int gold, int progress, int skill, int scoreBefore, int scoreAfter)
        {
            Block = block;
            Role = role;
            Activity = activity;
            Missed = missed;
            Gold = gold;
            Progress = progress;
            Skill = skill;
            ScoreBefore = scoreBefore;
            ScoreAfter = scoreAfter;
        }
    }

    public sealed partial class GuildWeek
    {
        public const int BlocksPerWeek = 7 * 4;
        private readonly Activity[,] plan;
        private readonly Activity[] underway;
        private readonly List<Entry> ledger = new List<Entry>();
        private int speed;
        private bool gateAttempted;

        public IReadOnlyList<Hero> Heroes { get; }
        public IReadOnlyList<Entry> Ledger { get; }
        public int ActiveSlots => 4;
        public int Recruiters => 2;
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
            Heroes = Array.AsReadOnly(Prototype.Roster());
            Ledger = ledger.AsReadOnly();
            plan = new Activity[Heroes.Count, BlocksPerWeek];
            underway = new Activity[Heroes.Count];
            Prototype.Seed(this);
        }

        public Activity Plan(Role role, int slot) => plan[(int)role, slot];

        public void Assign(Role role, int slot, Activity activity)
        {
            if ((uint)slot >= BlocksPerWeek) throw new ArgumentOutOfRangeException(nameof(slot));
            if ((uint)role >= Heroes.Count) throw new ArgumentOutOfRangeException(nameof(role));
            bool fighter = role == Role.Fighter && (activity == Activity.Timber || activity == Activity.Shields);
            bool cleric = role == Role.Cleric && (activity == Activity.Clinic || activity == Activity.Restoration);
            if (!fighter && !cleric && activity != Activity.Idle)
                throw new ArgumentException("Unavailable assignment for this role.", nameof(activity));
            plan[(int)role, slot] = activity;
        }

        private Activity Scheduled(Role role) =>
            ElapsedMs == 0 ? Plan(role, Block % BlocksPerWeek) : underway[(int)role];

        private bool Away(Role role) => role == Role.Fighter && Block == Prototype.GateBlock;
        public Activity Current(Role role) => Away(role) ? Activity.Gate : Scheduled(role);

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
                for (int i = 0; i < Heroes.Count; i++)
                    underway[i] = Plan((Role)i, Block % BlocksPerWeek);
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
                var activity = Scheduled(hero.Role);
                if (activity != Activity.Idle) Resolve(hero, activity, Away(hero.Role));
            }
            Block++;
            ElapsedMs = 0;
            return true;
        }

        public bool AttemptGate()
        {
            if (gateAttempted) return false;
            gateAttempted = true;
            Resolve(Heroes[(int)Role.Fighter], Activity.Gate, false);
            return true;
        }

        private void Resolve(Hero hero, Activity activity, bool missed)
        {
            var stat = hero[hero.Role == Role.Fighter ? Ability.Strength : Ability.Wisdom];
            int before = stat.Score;
            int pay = 0, progress = 0, skill = 0;
            if (!missed)
            {
                bool training = activity == Activity.Shields || activity == Activity.Restoration;
                pay = activity == Activity.Timber ? Prototype.TimberPay :
                    activity == Activity.Clinic ? Prototype.ClinicPay : 0;
                skill = training ? Prototype.Drills * Prototype.SkillPerDrill : 0;
                progress = stat.Gain(training ? Prototype.Drills :
                    activity == Activity.Gate ? Prototype.GateGain : Prototype.WorkGain);
                Gold += pay;
                hero.Skill += skill;
            }
            ledger.Add(new Entry(Block, hero.Role, activity, missed, pay, progress, skill, before, stat.Score));
        }
    }
}
