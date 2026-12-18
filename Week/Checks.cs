using System;
using System.Linq;
using Guild.Simulation;

static class Checks
{
    public static void Run()
    {
        foreach (Action test in new Action[] {
            OpeningRoster, PaidShifts, WholeGuild, ChangeRoutines, GrowthAndGate, CapAndSkills,
            LateReturn, MidBlockEdit, InvalidAssignments, ClockAndPrivacy, MixedSpeeds, TuesdayChoice,
            ScoutTiming, OneSigning, IndependentFighters, MidBlockHire, TrainingTradeoff
        })
        {
            test();
            Console.WriteLine($"PASS  {test.Method.Name}");
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void OpeningRoster()
    {
        var g = new GuildWeek();
        Require(g.ActiveSlots == 4 && g.Recruiters == 2, "Party and recruiters");
        Require(g.Heroes.Select(h => h.Role).SequenceEqual(new[] {
            Role.Fighter, Role.Cleric, Role.Rogue, Role.Wizard, Role.Ranger, Role.Barbarian
        }), "Starting party followed by reserves");
        var stats = g.Heroes.SelectMany(h => Enum.GetValues<Ability>().Select(a => h[a])).ToArray();
        Require(stats.Length == 36 && stats.All(s => s.Score >= 1 && s.Score <= 20), "Six scores per hero");
    }

    static void PaidShifts()
    {
        var g = new GuildWeek();
        // Exercise the original two-job example independently of the new workers.
        foreach (var hero in g.Heroes.Skip(2))
            g.Assign(hero.Id, 0, Activity.Idle);
        var wisdom = g.Heroes[1][Ability.Wisdom];
        int initialWisdom = wisdom.Score, initialProgress = wisdom.Progress;
        Require(g.Gold == 30, "Opening balance");
        g.Step();
        Require(g.Gold == 50 && g.Ledger.Single(e => e.Activity == Activity.Timber).Gold == 12
            && g.Ledger.Single(e => e.Activity == Activity.Clinic).Gold == 8, "Monday wages");
        var first = g.Report();
        Require(!g.Settle(0) && g.Gold == 50 && g.Report() == first, "Duplicate settlement");
        g.Step();
        var practice = g.Ledger.Single(e => e.Activity == Activity.Restoration);
        int gained = wisdom.Progress - initialProgress;
        for (int score = initialWisdom; score < wisdom.Score; score++) gained += 10 * score;
        Require(practice.Progress > 2 && practice.Skill > 0 && g.Heroes[1].Skill == practice.Skill
            && gained == 2 + practice.Progress && g.Gold == 50, "Restoration improves skill and Wisdom without pay");
    }

    static void WholeGuild()
    {
        var g = new GuildWeek();
        var week = new[] {
            (Role.Fighter, Activity.Timber, Activity.Shields, 12, Ability.Strength),
            (Role.Cleric, Activity.Clinic, Activity.Restoration, 8, Ability.Wisdom),
            (Role.Rogue, Activity.RepairLocks, Activity.Lockpicking, 9, Ability.Dexterity),
            (Role.Wizard, Activity.Appraisal, Activity.Warding, 11, Ability.Intelligence),
            (Role.Ranger, Activity.Fletching, Activity.Archery, 8, Ability.Dexterity),
            (Role.Barbarian, Activity.Freight, Activity.HeavyAxe, 10, Ability.Strength)
        };
        g.Step();
        Require(g.Gold == 88 && g.Ledger.Count == 6 && !g.Settle(0), "Six opening shifts settle once");
        g.Step();
        Require(g.Gold == 88 && g.Ledger.Count == 12, "No double pay during afternoon training");
        string report = g.Report();
        foreach (var (role, job, practice, pay, focus) in week)
        {
            var hero = g.Heroes.Single(h => h.Role == role);
            var work = g.Ledger.Single(e => e.Block == 0 && e.HeroId == hero.Id);
            var drill = g.Ledger.Single(e => e.Block == 1 && e.HeroId == hero.Id);
            Require(work.Activity == job && work.Gold == pay && hero.Earned == pay &&
                work.Progress == 2 && work.Skill == 0 && work.Drills == 0, $"{role} pay and progress");
            Require(drill.Activity == practice && drill.Gold == 0 && drill.Progress == 8 &&
                drill.Drills == 8 && drill.Skill == 16 && hero.Skill == drill.Skill, $"{role} practice");
            Require(hero[focus].Progress == (role == Role.Fighter ? 145 : 10) &&
                Enum.GetValues<Ability>().Where(a => a != focus).All(a => hero[a].Progress == 0),
                $"{role} improves only {focus}");
            Require(work.Text.Contains(Prototype.StatLabel(focus)) && drill.Text.Contains(Prototype.StatLabel(focus)) &&
                report.Contains($"{hero.Name}  {focus}") && report.Contains($"{Prototype.Label(practice)} +16"),
                $"{role} report and ledger show the actual gains");
        }
    }

    static void ChangeRoutines()
    {
        var g = new GuildWeek { Speed = 2 };
        foreach (var hero in g.Heroes)
        {
            var routine = Prototype.Routine(hero.Role);
            foreach (var activity in Enum.GetValues<Activity>())
            {
                if (activity == Activity.Idle || activity == routine.Work || activity == routine.Training) continue;
                try { g.Assign(hero.Id, 0, activity); }
                catch (ArgumentException) { continue; }
                throw new InvalidOperationException($"{hero.Role} accepted {activity}");
            }
            g.Assign(hero.Id, 1, Activity.Idle);
        }
        g.Advance(1);
        foreach (var hero in g.Heroes)
        {
            var routine = Prototype.Routine(hero.Role);
            g.Assign(hero.Id, 0, routine.Training);
            Require(g.Current(hero.Id) == routine.Work, $"{hero.Role} finishes a running shift");
        }
        g.Advance(Prototype.BlockMs - 1);
        Require(g.Gold == 88 && g.Ledger.Count == 6 && g.Heroes.All(h => h.Skill == 0),
            "All six can rest and receive no practice credit");
        g.Advance((GuildWeek.BlocksPerWeek - 1) * Prototype.BlockMs / 2);
        var monday = g.Ledger.Where(e => e.Block == GuildWeek.BlocksPerWeek).ToArray();
        Require(monday.Length == 6 && monday.All(e => e.Activity == Prototype.Routine(e.Role).Training &&
            e.Gold == 0 && e.Skill > 0), "Edited assignments repeat next Monday");
    }

    static void GrowthAndGate()
    {
        var g = new GuildWeek();
        g.Assign(Role.Fighter, 0, Activity.Shields);
        g.Assign(Role.Fighter, 1, Activity.Timber);
        var s = g.Heroes[0][Ability.Strength];
        Require(s.Score == 15 && s.Progress == 135 && s.Modifier == 2, "Opening Strength");
        g.Step();
        Require(s.Progress == 143, "Eight drills");
        g.Step();
        Require(s.Progress == 145, "Two from work");
        Require(g.AttemptGate() && !g.GateOpen && s.Score == 16 && s.Progress == 1
            && s.Threshold == 160 && s.Modifier == 3, "Failure grants six and carries one");
        Require(!g.AttemptGate() && !g.GateOpen && s.Progress == 1, "No gate farming");
    }

    static void CapAndSkills()
    {
        Require(new Stat(9).Modifier == -1, "Floor negative odd modifier");
        var high = new Stat(19, 189);
        Require(high.Gain(int.MaxValue) == 1 && high.Score == 20 && high.Modifier == 5
            && high.Progress == 0 && high.Gain(8) == 0, "Clip excess at 20");
        var g = new GuildWeek();
        var hero = g.Heroes[0];
        hero[Ability.Strength].Gain(int.MaxValue);
        g.Assign(Role.Fighter, 0, Activity.Shields);
        g.Step();
        var drill = g.Ledger.Single(e => e.Activity == Activity.Shields);
        Require(drill.Progress == 0 && drill.Skill > 0 && hero.Skill == drill.Skill, "Skill after cap");
    }

    static void LateReturn()
    {
        var g = new GuildWeek();
        g.Assign(Role.Fighter, 6, Activity.Timber);
        for (int i = 0; i < 34; i++) g.Step();
        Entry Shift(int block) => g.Ledger.Single(e => e.Block == block && e.Activity == Activity.Timber);
        var missed = Shift(5);
        Require(missed.Missed && missed.Gold == 0 && missed.Progress == 0 && missed.Skill == 0,
            "No rewards for late return");
        Require(Shift(6).Gold == 12 && Shift(33).Gold == 12 && g.Plan(Role.Fighter, 5) == Activity.Timber,
            "Resume that evening and repeat the original shift next week");
        Require(g.Ledger.Count(e => e.Activity == Activity.Gate) == 1, "One scripted challenge");
    }

    static void MidBlockEdit()
    {
        var g = new GuildWeek { Speed = 1 };
        g.Advance(1);
        g.Assign(Role.Fighter, 0, Activity.Shields);
        Require(g.Current(Role.Fighter) == Activity.Timber && g.Plan(Role.Fighter, 0) == Activity.Shields,
            "Editing a running shift changes only its future occurrences");
        g.Advance(Prototype.BlockMs - 1);
        Require(g.Gold == 88 && g.Heroes[0].Skill == 0, "Finish the original timber shift");
        g.Advance(28 * Prototype.BlockMs);
        var next = g.Ledger.Single(e => e.Block == 28 && e.Role == Role.Fighter);
        Require(next.Activity == Activity.Shields && next.Skill > 0 && next.Gold == 0,
            "Apply the new plan next Monday");
    }

    static void InvalidAssignments()
    {
        var g = new GuildWeek();
        void Reject(Role role, int slot, Activity activity)
        {
            try { g.Assign(role, slot, activity); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException($"Accepted {role} / {slot} / {activity}");
        }
        Reject(Role.Fighter, -1, Activity.Timber);
        Reject(Role.Cleric, 28, Activity.Clinic);
        Reject(Role.Cleric, 0, Activity.Shields);
        Reject(Role.Fighter, 0, Activity.Clinic);
        Reject(Role.Fighter, 0, Activity.Gate);
        Reject(Role.Fighter, 0, Activity.Hire);
        g.Step();
        Require(g.Gold == 88, "Rejected edits preserve Monday work");
    }

    static (int, Role, Activity, bool, int, int, int) Key(Entry e) =>
        (e.Block, e.Role, e.Activity, e.Missed, e.Gold, e.Progress, e.Skill);

    static void ClockAndPrivacy()
    {
        var manual = new GuildWeek();
        for (int i = 0; i < 28; i++) manual.Step();
        Require(manual.Gold == 30 + manual.Ledger.Sum(e => e.Gold), "Reconcile ledger");
        Require(!manual.Report().Contains("determination", StringComparison.OrdinalIgnoreCase),
            "Keep motivation private");
        foreach (int speed in new[] { 1, 2, 5, 10 })
        {
            var g = new GuildWeek { Speed = speed };
            int first = Prototype.BlockMs / speed - 1;
            g.Advance(first);
            g.Speed = 0;
            g.Advance(28 * Prototype.BlockMs);
            Require(g.Block == 0 && g.ElapsedMs == first * speed && g.Gold == 30, $"Pause at {speed}x");
            g.Speed = speed;
            int duration = (28 * Prototype.BlockMs + speed - 1) / speed;
            g.Advance(duration - first);
            Require(g.Block == 28 && g.ElapsedMs == duration * speed - 28 * Prototype.BlockMs
                && g.Report() == manual.Report()
                && g.Ledger.Select(Key).SequenceEqual(manual.Ledger.Select(Key)),
                $"One long frame matches individual steps at {speed}x");
        }
    }

    static void MixedSpeeds()
    {
        var manual = new GuildWeek();
        for (int i = 0; i < 29; i++) manual.Step();
        var g = new GuildWeek { Speed = 1 };
        g.Advance(28 * Prototype.BlockMs - 3);
        g.Speed = 10;
        g.Advance(1);
        Require(g.Block == 28 && g.ElapsedMs == 7, "Sunday night rolls into Monday at 10x");
        g.Speed = 2;
        g.Advance(1);
        g.Speed = 1;
        g.Advance(Prototype.BlockMs - 9);
        Require(g.Block == 29 && g.ElapsedMs == 0 && g.Gold == manual.Gold
            && g.Ledger.Select(Key).SequenceEqual(manual.Ledger.Select(Key)),
            "Settle next Monday once after speed changes");
    }

    static void TuesdayChoice()
    {
        var work = new GuildWeek();
        var train = new GuildWeek();
        train.Assign(Role.Fighter, 4, Activity.Shields);
        for (int i = 0; i < 28; i++) { work.Step(); train.Step(); }
        int StrengthGain(GuildWeek g) => g.Ledger.Where(e => e.Role == Role.Fighter).Sum(e => e.Progress);
        Require(work.Gold - train.Gold == 12 && StrengthGain(train) - StrengthGain(work) == 6
            && train.Heroes[0].Skill > work.Heroes[0].Skill, "Tuesday trade-off");
    }

    static GuildWeek Scout(bool skipJobs = false)
    {
        var g = new GuildWeek();
        if (skipJobs)
            foreach (var hero in g.Heroes)
                for (int slot = 0; slot < Prototype.TripBlocks; slot++)
                    g.Assign(hero.Id, slot, Activity.Idle);
        Require(g.SendScout(Prototype.RecruiterNames[0]), "Dispatch first recruiter");
        for (int i = 0; i < Prototype.TripBlocks; i++) g.Step();
        Require(g.Shortlist.Count >= 2 && g.BlocksUntilReturn == 0, "Report arrives on time");
        return g;
    }

    static void ScoutTiming()
    {
        var g = new GuildWeek { Speed = 10 };
        g.Advance((GuildWeek.BlocksPerWeek - 1) * Prototype.BlockMs / g.Speed + 1);
        string scout = Prototype.RecruiterNames[1];
        Require(!g.SendScout("unknown") && g.SendScout(scout) && !g.SendScout(Prototype.RecruiterNames[0])
            && g.Scout == scout, "One selected recruiter per trip");
        g.Step();
        g.Speed = 0;
        g.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs);
        Require(g.BlocksUntilReturn == Prototype.TripBlocks && g.Shortlist.Count == 0,
            "Partial Sunday block and pause do not count toward the trip");
        g.Speed = 10;
        g.Advance(Prototype.TripBlocks * Prototype.BlockMs / g.Speed - 1);
        Require(g.BlocksUntilReturn == 1 && g.Shortlist.Count == 0 && !g.Hire(Scout().Shortlist[0].Id),
            "Cannot see or sign anyone before the last boundary");
        g.Advance(1);
        Require(g.BlocksUntilReturn == 0 && !g.SendScout(scout) && g.Shortlist.Count >= 2,
            "Crossing the return boundary unlocks one report");
        Require(g.Shortlist.Select(c => c.Id).Distinct().Count() == g.Shortlist.Count &&
            g.Shortlist.Select(c => c.Name).Distinct().Count() == g.Shortlist.Count, "Distinct candidates");
        foreach (var c in g.Shortlist)
            foreach (var field in new[] { c.Ambition, c.Estimate, c.Observation })
                Require(!string.IsNullOrWhiteSpace(field) && !field.Contains("determination", StringComparison.OrdinalIgnoreCase),
                    "Reports contain public observations, ambitions and estimates");
    }

    static void OneSigning()
    {
        var g = Scout(skipJobs: true);
        var steady = g.Shortlist.OrderBy(c => c.Cost).First();
        var talent = g.Shortlist.OrderBy(c => c.Cost).Last();
        Require(steady.Estimate != talent.Estimate && steady.Ambition != talent.Ambition &&
            steady.Observation != talent.Observation && Enum.GetValues<Ability>().Any(a => steady[a] != talent[a]),
            "Recruiters describe two distinct prospects");
        int before = g.Gold;
        var initial = g.Report();
        Require(talent.Cost > before && !g.Hire(talent.Id) && !g.Hire("unknown")
            && g.HiredId == null && g.Heroes.Count == 6 && g.Gold == before && g.Report() == initial,
            "Invalid or unaffordable signing leaves the guild unchanged");
        Require(g.Hire(steady.Id) && g.HiredId == steady.Id && !g.Hire(steady.Id), "Sign once");
        var hero = g.Heroes.Single(h => h.Id == steady.Id);
        var fee = g.Ledger.Single(e => e.Activity == Activity.Hire);
        Require(steady.Cost > 0 && fee.HeroId == hero.Id && fee.Gold == -steady.Cost &&
            g.Gold == before - steady.Cost && hero.Earned == 0, "One fee, no wages on arrival");
        Require(hero.Name == steady.Name && hero.Role == steady.Role && g.ActiveSlots == 4 &&
            Enum.GetValues<Ability>().All(a => hero[a].Score == steady[a]), "Identity and scores survive signing");
        for (int slot = g.Block; slot < GuildWeek.BlocksPerWeek; slot++) g.Assign(hero.Id, slot, Activity.Timber);
        while (g.Block < GuildWeek.BlocksPerWeek) g.Step();
        Require(g.Gold >= talent.Cost && !g.Hire(talent.Id) && g.Heroes.Count == 7 && !g.SendScout(g.Scout),
            "Second offer stays closed even when affordable");
    }

    static void IndependentFighters()
    {
        var g = Scout();
        var c = g.Shortlist.First();
        Require(g.Hire(c.Id), "Hire second fighter");
        var recruit = g.Heroes.Single(h => h.Id == c.Id);
        var milos = g.Heroes.Single(h => h.Id == Prototype.FighterId);
        int practice = Prototype.ChoiceBlock, work = Prototype.GateBlock;
        g.Assign(c.Id, practice, Activity.Shields);
        g.Assign(c.Id, work, Activity.Timber);
        Require(g.Plan(milos.Id, practice) == Activity.Timber && g.Plan(c.Id, practice) == Activity.Shields,
            "Two plans for one class");
        int skill = milos.Skill;
        while (g.Block <= work) g.Step();
        var training = g.Ledger.Single(e => e.HeroId == c.Id && e.Activity == Activity.Shields);
        Require(milos.Skill == skill && recruit.Skill == training.Skill && training.Skill > 0 &&
            recruit[Ability.Strength].Progress == training.Progress + Prototype.WorkGain,
            "Training and work develop only the participant");
        Require(g.Ledger.Single(e => e.Activity == Activity.Gate).HeroId == milos.Id &&
            g.Ledger.Single(e => e.Missed).HeroId == milos.Id && recruit.Earned == Prototype.TimberPay,
            "Only Milos was away");
        while (g.Block <= work + GuildWeek.BlocksPerWeek) g.Step();
        Require(recruit.Earned == 2 * Prototype.TimberPay && g.Gold == Prototype.StartingGold + g.Ledger.Sum(e => e.Gold)
            && g.Ledger.Where(e => e.HeroId == c.Id).All(e => e.Text.Contains(c.Name)),
            "Individual wages repeat and reconcile with the fee and guild total");
    }

    static void MidBlockHire()
    {
        var g = Scout();
        int slot = g.Block;
        g.Speed = 1;
        g.Advance(1);
        string id = g.Shortlist[0].Id;
        Require(g.Hire(id), "Sign while a shift is running");
        g.Assign(id, slot, Activity.Timber);
        Require(g.Current(id) == Activity.Idle, "No retroactive assignment");
        g.Step();
        Require(g.Ledger.Where(e => e.HeroId == id).All(e => e.Activity == Activity.Hire), "No partial wages");
        g.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs);
        Require(g.Ledger.Single(e => e.HeroId == id && e.Activity == Activity.Timber).Gold == Prototype.TimberPay,
            "Next occurrence earns full wages");
    }

    static void TrainingTradeoff()
    {
        (int skill, int drills)[] Sessions(bool expensive, int speed)
        {
            var g = Scout();
            var offers = g.Shortlist.OrderBy(c => c.Cost);
            string id = (expensive ? offers.Last() : offers.First()).Id;
            Require(g.Hire(id), "Opening jobs fund either offer");
            for (int i = 0; i < 6; i++) g.Assign(id, g.Block + i, Activity.Shields);
            g.Speed = speed;
            g.Advance(6 * Prototype.BlockMs / speed);
            var training = g.Ledger.Where(e => e.HeroId == id && e.Activity == Activity.Shields).ToArray();
            Require(training.Length == 6 && training.All(e => e.Drills > 0 && e.Progress == e.Drills && e.Skill > 0)
                && !g.Report().Contains("determination", StringComparison.OrdinalIgnoreCase),
                "Observable completed drills and gains only");
            return training.Select(e => (e.Skill, e.Drills)).ToArray();
        }
        var steady = Sessions(false, 1);
        var talent = Sessions(true, 1);
        Require(steady.Distinct().Count() == 1 && talent.Select(s => s.skill).Distinct().Count() > 1
            && talent.Max(s => s.skill) > steady[0].skill && talent.Sum(s => s.drills) < steady.Sum(s => s.drills),
            "The prospect trades consistent drill volume for higher skill upside");
        Require(talent.SequenceEqual(Sessions(true, 10)), "Practice outcomes independent of speed");
    }
}
