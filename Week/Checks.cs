using System;
using System.Linq;
using Guild.Simulation;

static class Checks
{
    public static void Run()
    {
        foreach (Action test in new Action[] {
            OpeningRoster, PaidShifts, GrowthAndGate, CapAndSkills,
            LateReturn, MidBlockEdit, InvalidAssignments, ClockAndPrivacy, MixedSpeeds, TuesdayChoice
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
        Require(g.Gold == 50 && g.Heroes[0].Skill == 0, "Finish the original timber shift");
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
        g.Step();
        Require(g.Gold == 50, "Rejected edits preserve Monday work");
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
}
