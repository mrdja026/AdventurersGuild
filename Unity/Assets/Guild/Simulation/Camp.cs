using System;

namespace Guild.Simulation
{
    public readonly struct Fatigue
    {
        public int Body { get; }
        public int Mind { get; }
        public bool NeedsRest => Math.Max(Body, Mind) >= Prototype.ForcedRest;
        public static string Condition(int n) => n >= Prototype.ForcedRest ? "Overworked" :
            n >= Prototype.Exhausted ? "Exhausted" : n >= Prototype.Tired ? "Tired" : "Fresh";

        internal Fatigue(int body, int mind) { Body = body; Mind = mind; }

        public int Efficiency(Activity task)
        {
            if (task == Activity.Idle || task == Activity.Expedition || task == Activity.Gate) return 100;
            int load = Prototype.Physical(task) ? Math.Max(Body, Mind/2) : Math.Max(Mind, Body/2);
            return load >= Prototype.Exhausted ? Prototype.ExhaustedPercent :
                load >= Prototype.Tired ? Prototype.TiredPercent : 100;
        }

        public Fatigue After(Activity task, bool night, int constitutionModifier)
        {
            if (task == Activity.Gate || task == Activity.Expedition) return this;
            if (task == Activity.Idle)
            {
                int extra = Math.Min(Prototype.MaxConBonus, Math.Max(0, constitutionModifier));
                return night ? default : new Fatigue(Math.Max(0, Body-Prototype.DayRecovery-extra),
                    Math.Max(0, Mind-Prototype.DayRecovery));
            }
            int loss = night ? Prototype.LostSleep : 0;
            bool practice = Prototype.IsTraining(task);
            int main = practice ? Prototype.PracticeLoad : Prototype.JobLoad;
            int other = practice ? Prototype.PracticeSecondary : Prototype.JobSecondary;
            bool physical = Prototype.Physical(task);
            return new Fatigue(Body + loss + (physical ? main : other), Mind + loss + (physical ? other : main));
        }
    }

    public sealed partial class Hero
    {
        public Fatigue Fatigue { get; internal set; }
    }

    public enum Change { None, Away, Overworked, NoOpening, Camp, Expedition, Recovery }

    public readonly struct Shift
    {
        public Activity Request { get; }
        public Activity Actual { get; }
        public Change Reason { get; }
        public int Efficiency { get; }
        public int Pay => Prototype.Pay(Actual) * Efficiency / 100;
        public string TakenBy { get; }

        internal Shift(Activity request, Activity actual, Change reason, int efficiency, string takenBy = "")
        {
            Request = request;
            Actual = actual;
            Reason = reason;
            Efficiency = efficiency;
            TakenBy = takenBy;
        }
    }

    public sealed partial class Entry
    {
        public Change Reason { get; internal set; }
        public Activity Request { get; internal set; }
        public int Efficiency { get; internal set; } = 100;
    }

    public sealed partial class GuildWeek
    {
        // Keep a bounded copy. Wage arrears now affect effort, which can
        // eventually affect Constitution and which shifts a hero can work.
        public GuildWeek Forecast()
        {
            var copy = new GuildWeek(1, StandardStart) { Block = Block, ElapsedMs = ElapsedMs, gateAttempted = gateAttempted,
                Camping = Camping, forecasting = true, Copper = Copper, UnpaidBills = UnpaidBills };
            copy.schedules.Clear();
            copy.heroes.Clear();
            foreach (var hero in Heroes)
            {
                var from = schedules[hero.Id];
                var scores = new int[6];
                for (int i = 0; i < scores.Length; i++) scores[i] = from.OpeningStats[(Ability)i].Score;
                var h = new Hero(hero.Id, hero.Name, hero.Role, scores) { Fatigue = hero.Fatigue, Level=hero.Level, Charges=hero.Charges, Experience=hero.Experience };
                hero.CopyHabitsTo(h);
                hero.CopyCombatTraits(h);
                h.Tools.UnionWith(hero.Tools);
                h.Owed = hero.Owed;
                h.TodayGross = hero.TodayGross;
                h.CopyScoresFrom(hero);
                foreach (var subject in Prototype.Trainings)
                    h.RestorePractice(subject, hero.SkillFor(subject), hero.SessionsFor(subject));
                copy.AddHero(h);
                var to = copy.schedules[h.Id];
                foreach (var stat in from.OpeningStats)
                    to.OpeningStats[stat.Key] = new Stat(stat.Value.Score, stat.Value.Progress);
                from.Plan.CopyTo(to.Plan, 0);
                from.Fallback.CopyTo(to.Fallback, 0);
                to.Underway = from.Underway;
            }
            int first = ledger.Count;
            while (first > 0 && ledger[first-1].Block/4 == Block/4) first--;
            copy.ledger.AddRange(ledger.GetRange(first, ledger.Count-first));
            CopyJourney(copy);
            return copy;
        }

        public Shift PreviewChoice(string id, Activity task) => Decide(ScheduleFor(id), task);

        public Activity Fallback(string id, int slot) => ScheduleFor(id).Fallback[slot];

        public void SetFallback(string id, int slot, Activity task)
        {
            if ((uint)slot >= BlocksPerWeek || (task != Activity.Idle && !Prototype.IsTraining(task)))
                throw new ArgumentOutOfRangeException();
            ScheduleFor(id).Fallback[slot] = task;
        }

        public Shift CurrentShift(string id)
        {
            var s = ScheduleFor(id);
            return ElapsedMs == 0 ? Decide(s, s.Plan[Block % BlocksPerWeek]) : s.Underway;
        }

        // Evaluate contenders against the same pre-block state, before anyone earns or tires.
        private Shift Decide(Schedule s, Activity task)
        {
            var hero = s.Hero;
            if (Travelling(hero.Id)) return new Shift(task,Activity.Expedition,Change.Expedition,100);
            if (Injured(hero.Id)) return new Shift(task,Activity.Idle,Change.Recovery,100);
            if (Away(hero.Id)) return new Shift(task, Activity.Gate, Change.Away, 100);
            if (Camping && task != Activity.Idle) return new Shift(task, Activity.Idle, Change.Camp, 100);
            if (hero.Fatigue.NeedsRest && task != Activity.Idle)
                return new Shift(task, Activity.Idle, Change.Overworked, 100);
            if (Prototype.Pay(task) > 0)
            {
                int left = Prototype.Openings(task, Block / 4);
                string taken = "";
                for (int i = ledger.Count-1; i >= 0 && ledger[i].Block/4 == Block/4; i--)
                {
                    var e = ledger[i];
                    if (e.Activity == task && e.Copper > 0) { left--; taken = e.Name; }
                }
                var role = Prototype.Specialist(task);
                bool hasVacancy = left > 0;
                bool Ahead(Hero a, Hero b) => (a.Role == role) != (b.Role == role)
                    ? a.Role == role : string.CompareOrdinal(a.Id, b.Id) < 0;
                Hero leader = null;
                foreach (var other in heroes)
                {
                    if (other == hero || Away(other.Id) || Injured(other.Id) || other.Fatigue.NeedsRest ||
                        Plan(other.Id, Block % BlocksPerWeek) != task) continue;
                    if (!Ahead(other, hero)) continue;
                    left--;
                    if (leader == null || Ahead(other, leader)) leader = other;
                }
                if (left <= 0)
                {
                    if (hasVacancy && leader != null) taken = leader.Name;
                    var fallback = s.Fallback[Block % BlocksPerWeek];
                    return new Shift(task, fallback, Change.NoOpening, hero.Fatigue.Efficiency(fallback), taken);
                }
            }
            return new Shift(task, task, Change.None, hero.Fatigue.Efficiency(task));
        }

        public bool Camping { get; private set; }

        // A one-night override. A night shift already underway remains locked.
        public void BeginCamp()
        {
            Speed = 0;
            while (Block % 4 != 3) Step();
            Camping = true;
        }

        public void EndDay()
        {
            BeginCamp();
            Step();
        }
    }
}
