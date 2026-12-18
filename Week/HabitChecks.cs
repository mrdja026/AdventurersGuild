using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void HabitChecks()
    {
        var g = new GuildWeek();
        var mira = g.Heroes.Single(h => h.Id == "mira");
        var tara = g.Heroes.Single(h => h.Id == "tara");
        foreach (var h in new[] { mira, tara }) g.Assign(h.Id, 0, Activity.Calligraphy);
        g.Step();
        int Drills(string id, int block) => g.Ledger.Single(e => e.HeroId == id && e.Block == block).Drills;
        Require(Drills("mira",0) == 6 && Drills("tara",0) == 8 && mira.Morale == 0,
            "Ordinary training shows actual effort");
        g = new GuildWeek();
        mira = g.Heroes.Single(h => h.Id == "mira");
        g.Assign(mira.Id, 0, mira.Interest);
        g.Step();
        Require(Drills("mira",0) == 6 && mira.Skill == 13 && mira[Ability.Intelligence].Progress == 8 &&
            mira.Morale == 1, "Ambition improves learning without changing completed work");
        g.Step();
        Require(mira.Morale == 1, "Morale from a favorite skill only once per day");

        g = new GuildWeek { Speed = 1 };
        foreach (var h in g.Heroes)
            for (int i=0; i<28; i++) g.Assign(h.Id, i, Activity.Idle);
        Require(g.AssignMentor("mira","iva") && !g.AssignMentor("iva","mira") &&
            !g.AssignMentor("tara","tara") && !g.AssignMentor("mira","missing"), "Acyclic formal pairing");
        foreach (int i in new[] {0, 1, 4, 8})
        {
            g.Assign("mira",i,Activity.Calligraphy);
            g.Assign("iva",i,Activity.Calligraphy);
        }
        g.Assign("mira",6,Activity.Calligraphy);
        g.Assign("mira",12,Activity.Calligraphy);
        g.Assign("bora",12,Activity.Calligraphy);
        g.Advance(4 * Prototype.BlockMs + 1);
        Require(g.AssignMentor("mira",""), "Change mentor for future orders");
        g = GuildWeek.Load(g.Save());
        var forecast = g.Forecast();
        for (int i=4; i<=6; i++) { g.Step(); forecast.Step(); }
        Require(Drills("mira",4) == 6 && Drills("mira",6) == 6 &&
            g.Heroes[3].Skill == forecast.Heroes[3].Skill, "Mid-block pairing survives reload, two sessions on one day count once");
        g.AssignMentor("mira","iva");
        g.EndDay();
        g.Step();
        Require(g.AssignMentor("mira","") && g.AssignMentor("bora","mira"), "Pass on a habit");
        g = GuildWeek.Load(g.Save());
        while (g.Block <= 12) g.Step();
        Require(Drills("mira",12) == 8 && Drills("bora",12) == 6,
            "An apprentice keeps the habit. A new pairing gives no instant effort boost");
        while (g.Block < 24) g.Step();
        tara = g.Heroes.Single(h => h.Id == "tara");
        Require(tara.Owed > 0 && tara.Morale == -2 && tara.MoraleBonus == 0, "Missed wages hurt morale");
        g.Assign("tara",24,Activity.Archery);
        g.Step();
        Require(Drills("tara",24) == 6, "Low morale reduces effort");

        bool rescue = false, won = false, lost = false;
        for (int seed=1; seed<=64 && !(rescue && won && lost); seed++)
        {
            g = new GuildWeek(seed);
            g.AssignMentor("mira","iva");
            foreach (int i in new[] {1,4})
            {
                g.Assign("mira",i,Activity.Calligraphy);
                g.Assign("iva",i,Activity.Calligraphy);
            }
            g.EndDay();
            Require(g.Dispatch(g.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding), "Dispatch pair");
            g.EndDay();
            Require(!g.AssignMentor("mira","") && !g.AssignMentor("tara","iva"), "No changes involving away heroes");
            g = GuildWeek.Load(g.Save());
            while (g.Block+1 < g.HomeBlock) g.Step();
            int before = g.Heroes[3].Morale;
            int aid = g.Encounter.Turns.Count(t => t.Rescue && (t.Actor==3 || t.Target==3));
            rescue |= aid > 0;
            won |= g.Encounter.Victory;
            lost |= !g.Encounter.Victory;
            var copy = g.Forecast();
            copy.Step();
            g.Step();
            mira = g.Heroes[3];
            int expected = Math.Clamp(before + (g.Encounter.Victory ? 2 : -2) + aid, -4, 4);
            if (g.Block%4==0 && mira.Owed>0) expected = Math.Max(-4,expected-1);
            Require(mira.Morale == expected && copy.Heroes[3].Morale == expected && !g.Settle(g.Block-1),
                "Morale settles once on return, with personal rescue credit");
            g.AssignMentor("mira","");
            while (g.Injured("mira") || g.Block%4 != 0 || mira.Fatigue.Mind > 0) g.Step();
            g.Assign("mira",g.Block%28,Activity.Calligraphy);
            int effort = mira.Morale <= Prototype.LowMorale ? 6 : 8;
            g.Step();
            Require(Drills("mira",g.Block-1)==effort, "Shared expedition completes the apprenticeship");
        }
        Require(rescue && won && lost, "Exercise both outcomes and a personal rescue");
    }
}
