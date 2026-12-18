using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static string BattleTrace(Battle b)
    {
        return string.Join("|",b.Turns.Select(t =>
            $"{t.Actor}>{t.Target}:{t.Action} {t.Breakdown} {t.Reason} " +
            string.Join(" ",t.Path.Select(h=>$"{h.Q},{h.R}"))));
    }

    static void FormationContinuity()
    {
        foreach (Posting mission in Enum.GetValues(typeof(Posting)))
        foreach (Formation formation in Enum.GetValues(typeof(Formation)))
        {
            var g=new GuildWeek(73);
            var ids=g.Party.ToArray();
            if (formation==Formation.Spread) ids[1]=g.Heroes[4].Id;
            if (formation==Formation.ShieldWall) ids[2]=g.Heroes[5].Id;
            var posted=g.Company(mission).Select(h=>h.Name).ToArray();
            Require(posted.Length==3+(int)mission && g.Dispatch(ids,new Priority[4],Stance.Balanced,
                Retreat.LastStanding,mission,formation),"Unable to post variant");
            g=GuildWeek.Load(g.Save());
            Require(g.Mission==mission && g.Formation==formation && !g.LegacyTrip,"Pending policies changed");
            g.EndDay();
            var fight=g.Encounter;
            Require(fight.IsHex && fight.Units.Skip(4).Select(u=>u.Name).SequenceEqual(posted),"Notice changed");
            string expected=BattleTrace(fight);
            Require(fight.Turns.Any(t=>t.Path.Count>1),"No hex movement");
            int ms=(g.HomeBlock-g.Block)*Prototype.BlockMs;
            var fast=GuildWeek.Load(g.Save());
            fast.Speed=10;
            fast.Advance(ms/10);
            g.Speed=1;
            g.Advance(ms/2);
            g=GuildWeek.Load(g.Save());
            Require(BattleTrace(g.Encounter)==expected,"Reload changed routes, reasons or dice");
            g.Speed=1;
            g.Advance(ms-ms/2);
            Require(g.Phase==TripPhase.Home && fast.Save().SequenceEqual(g.Save()),"Fast-forward settlement mismatch");
            Require(g.QuestIncome==(fight.Victory ? g.Bounty(mission) : 0),"Incorrect bounty");
            for (int i=0;i<ids.Length;i++)
            {
                var h=g.Heroes.First(hero=>hero.Id==ids[i]);
                Require(h.Experience==g.QuestXp(h.Id) && h.Experience>0 &&
                    h.Charges==fight.Charges(i,fight.Turns.Count),"Resource settlement");
            }
            Require(g.Heroes.Where(h=>!ids.Contains(h.Id)).All(h=>h.Experience==0),"Unpaid spectator growth");
            var after=GuildWeek.Load(g.Save());
            Require(after.Save().SequenceEqual(g.Save()),"Report recalculated rewards");
        }
    }

    static void CampResources()
    {
        var g=new GuildWeek(168);
        var ids=g.Party.ToArray();
        bool spent=false, nightWork=false;
        // Even a run of 32 defeats earns the 800 XP needed for level 5.
        for (int trip=0;trip<32;trip++)
        {
            while (g.Injured(ids[0])) g.Step();
            g.EndDay();
            Require(g.Heroes.All(h=>h.Charges==h.MaxCharges),"Camp must restore abilities");
            Require(g.Dispatch(ids,new Priority[4],Stance.Balanced,Retreat.LastStanding),"Repeat contract");
            g.EndDay();
            while (g.OnQuest) g.Step();
            var h=g.Heroes.FirstOrDefault(hero=>hero.Charges<hero.MaxCharges);
            spent |= h!=null;
            if (h!=null && !g.Injured(h.Id))
            {
                while (g.Block%4!=3) g.Step();
                int uses=h.Charges;
                g.Assign(h.Id,g.Block%28,Activity.Warding);
                if (g.Current(h.Id)==Activity.Warding)
                {
                    g.Step();
                    Require(h.Charges==uses,"Working through the night restored powers");
                    nightWork=true;
                }
            }
            g=GuildWeek.Load(g.Save());
            int xp=g.Heroes[0].Experience;
            int expected=xp>=800 ? 5 : xp>=500 ? 4 : xp>=275 ? 3 : xp>=100 ? 2 : 1;
            Require(xp>0 && BattleTrace(g.Encounter).Length>0 &&
                g.Heroes.Take(4).All(hero=>hero.Level==expected && hero.MaxCharges==expected+1),
                "Campaign progress or earned ability charges lost");
        }
        Require(spent && nightWork && g.Heroes.Take(4).All(h=>h.Level==5) &&
            g.Heroes.Skip(4).All(h=>h.Level==1),"Development and recovery");
    }
}
