using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum Activity
    {
        Idle, Timber, Shields, Clinic, Restoration, Gate, Hire,
        RepairLocks, Lockpicking, Appraisal, Warding, Fletching, Archery, Freight, HeavyAxe,
        Patrol, Endurance, Mediation, Persuasion, TrapInspection, Investigation,
        ScrollCopying, Calligraphy, Guiding, Tracking, CrewLead, Rallying,
        Upkeep, Repayment, Purchase, Expedition
    }

    public sealed partial class Entry
    {
        public int Block { get; }
        public string HeroId { get; }
        public string Name { get; }
        public Role Role { get; }
        public Activity Activity { get; }
        public bool Missed { get; }
        public int Copper { get; }
        public int Progress { get; }
        public int Skill { get; }
        public int Drills { get; }
        public int ScoreBefore { get; }
        public int ScoreAfter { get; }

        internal Entry(int block, Hero hero, Activity activity, bool missed,
            int copper, int progress, int skill, int scoreBefore, int scoreAfter, int drills = 0)
        {
            Block = block;
            HeroId = hero?.Id ?? "";
            Name = hero?.Name ?? "Guild";
            Role = hero?.Role ?? default;
            Activity = activity;
            Missed = missed;
            Copper = copper;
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
            public int LastPaidBlock = -1;
            public readonly Activity[] Fallback = new Activity[BlocksPerWeek];
            public Shift Underway = new Shift(Activity.Idle, Activity.Idle, Change.None, 100); // A mid-block signing starts idle.
            public readonly Dictionary<Ability, Stat> OpeningStats = new Dictionary<Ability, Stat>();

            public Schedule(Hero hero)
            {
                Hero = hero;
                foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                {
                    var stat = hero[ability];
                    OpeningStats.Add(ability, new Stat(stat.Score, stat.Progress));
                }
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
        public int Copper { get; private set; } = Prototype.StartingCopper;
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

        public bool StandardStart { get; }
        public GuildWeek(int questSeed = 1) : this(questSeed, false) { }

        public GuildWeek(int questSeed, bool standard)
        {
            StandardStart = standard;
            if (standard)
                candidates = new List<Candidate>(Prototype.Riverside).ConvertAll(c => c.StandardReport()).AsReadOnly();
            Heroes = heroes.AsReadOnly();
            Ledger = ledger.AsReadOnly();
            Bills = bills.AsReadOnly();
            foreach (var hero in Prototype.Roster(standard))
            {
                AddHero(hero);
                hero.Remember(0,"Signed the founding roll of the guild.");
            }
            Prototype.Seed(this);
            noticeSeed=questSeed;
            perkSeed=questSeed;
            arrival=-1;
            SetLineup(heroes.GetRange(0,ActiveSlots).ConvertAll(h=>h.Id).ToArray());
        }

        private void AddHero(Hero hero)
        {
            hero.Rules=Rules;
            schedules.Add(hero.Id, new Schedule(hero));
            heroes.Add(hero);
            if (!forecasting)
                hero.BeginHistory(Block,Block==0 ? "Signed the founding roll of the guild." : "Joined the guild at Riverside.");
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
            if (!Prototype.CanAssign(activity))
                throw new ArgumentException("Choose paid work, training or rest.", nameof(activity));
            if (Prototype.Pay(activity)>0 && WorkConflict(heroId,slot)>=0)
                throw new InvalidOperationException("Only one paid shift per adventurer per day.");
            schedule.Plan[slot] = activity;
        }

        // Return the blocking weekly slot. Editing a template cannot undo a
        // settled shift or cancel a paid job that has already started.
        public int WorkConflict(string heroId, int slot)
        {
            if ((uint)slot >= BlocksPerWeek) throw new ArgumentOutOfRangeException(nameof(slot));
            var schedule = ScheduleFor(heroId);
            int dayStart = slot / 4 * 4;
            for (int i = dayStart; i < dayStart + 4; i++)
                if (i != slot && Prototype.Pay(schedule.Plan[i]) > 0) return i;
            int now = Block % BlocksPerWeek;
            if (now / 4 != slot / 4 || slot < now || (slot == now && ElapsedMs > 0)) return -1;
            if (schedule.LastPaidBlock >= Block - Block % 4) return schedule.LastPaidBlock % BlocksPerWeek;
            if (ElapsedMs > 0 && !Away(heroId) && Prototype.Pay(schedule.Underway.Actual) > 0) return now;
            return -1;
        }

        private bool Away(string heroId) => Travelling(heroId) ||
            (TripNumber==0 && heroId==Prototype.FighterId && Block==Prototype.GateBlock);
        public Activity Current(string heroId) => CurrentShift(heroId).Actual;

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
            if (elapsed > 0 && ElapsedMs == 0) LockOrders();
            ElapsedMs = (int)elapsed;
        }

        public void Step() => Settle(Block);

        public bool Settle(int absoluteBlock)
        {
            // Only the next dated occurrence can complete. The template repeats, the date never does.
            if (absoluteBlock != Block) return false;
            CompleteBlock();
            return true;
        }

        private void LockOrders()
        {
            foreach (var s in schedules.Values)
                s.Underway = Decide(s, s.Plan[Block % BlocksPerWeek]);
            LockPracticePartners();
        }

        private void CompleteBlock()
        {
            if (ElapsedMs == 0) LockOrders();
            if (Block == Prototype.GateBlock && TripNumber==0) AttemptGate();
            foreach (var hero in Heroes)
            {
                var shift = schedules[hero.Id].Underway;
                if (shift.Reason==Change.Expedition || shift.Reason==Change.Recovery)
                {
                    if (shift.Request!=Activity.Idle)
                    {
                        Resolve(hero,shift.Request,true,shift);
                        if (shift.Reason==Change.Expedition) MissedShifts++;
                    }
                    else ledger.Add(new Entry(Block,hero,shift.Actual,false,0,0,0,0,0)
                        { Reason=shift.Reason, Request=Activity.Idle });
                    if (shift.Reason==Change.Recovery)
                    {
                        hero.Fatigue=hero.Fatigue.After(Activity.Idle,Block%4==3,hero[Ability.Constitution].Modifier);
                        if (Block%4==3) hero.Charges=hero.MaxCharges;
                    }
                    continue;
                }
                if (shift.Reason == Change.Away)
                {
                    if (shift.Request != Activity.Idle) Resolve(hero, shift.Request, true, shift);
                    continue;
                }
                if (shift.Actual != Activity.Idle || shift.Reason != Change.None)
                    Resolve(hero, shift.Actual, false, shift);
                if (Block%4==3 && shift.Actual==Activity.Idle) hero.Charges=hero.MaxCharges;
                hero.Fatigue = hero.Fatigue.After(shift.Actual, Block % 4 == 3, hero[Ability.Constitution].Modifier);
            }
            if (Block+1==arrival) ReturnHome();
            SettleUpkeep();
            Camping = false;
            Block++;
            if (!forecasting && Block%BlocksPerWeek==0)
                foreach (var hero in Heroes) hero.WeekAt(Block);
            ElapsedMs = 0;
            if (TripNumber>0 && Block==departure) Depart();
        }

        public bool AttemptGate()
        {
            if (gateAttempted || TripNumber>0) return false;
            gateAttempted = true;
            Resolve(schedules[Prototype.FighterId].Hero, Activity.Gate, false, new Shift(Activity.Gate, Activity.Gate, Change.None, 100));
            return true;
        }

        private void Resolve(Hero hero, Activity activity, bool missed, Shift shift)
        {
            var ability = Prototype.Focus(activity == Activity.Idle ? shift.Request : activity);
            var stat = hero[ability];
            int before = stat.Score;
            int pay = 0, progress = 0, skill = 0, drills = 0;
            if (!missed && activity != Activity.Idle)
            {
                pay = shift.Pay;
                var gains = Prototype.Gains(hero, activity, shift.Efficiency);
                if (Prototype.IsTraining(activity))
                {
                    drills = gains.drills;
                    skill = gains.skill;
                    hero.RecordPractice(activity, skill);
                    FinishPractice(hero, activity);
                }
                progress = hero.GainAttribute(ability, gains.progress);
                if (!forecasting) hero.WeekAt(Block).Update(hero,Block,ability,activity,drills,skill);
                if (!forecasting && stat.Score>before && activity==hero.Interest)
                    hero.Remember(Block,$"{Prototype.Label(activity)} practice raised {Prototype.Focus(activity)} to {stat.Score}.");
                if (pay > 0) schedules[hero.Id].LastPaidBlock = Block;
                Copper += pay;
                hero.Earned += pay;
                hero.TodayGross += pay;
            }
            ledger.Add(new Entry(Block, hero, activity, missed, pay, progress, skill, before, stat.Score, drills)
            { Request = shift.Request, Reason = shift.Reason, Efficiency = shift.Efficiency });
        }
    }
}
