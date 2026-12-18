using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static GuildWeek PartyAtDawn(int seed)
    {
        var g=new GuildWeek(seed);
        Require(g.Dispatch(g.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding),"Dispatch");
        for (int i=0;i<4;i++) g.Step();
        Require(g.Phase==TripPhase.Outbound && g.Block==4,"Departure");
        return g;
    }

    static void DawnParty()
    {
        var g=new GuildWeek(-714);
        var line=g.Party.ToArray();
        string reserve=g.Heroes[4].Id;
        line[0]=line[1];
        var policy=new[]{Priority.Casters,Priority.Weakest,Priority.Class,Priority.Class};
        Require(!g.Dispatch(line,policy,Stance.Cautious,Retreat.Never),"Duplicate IDs");
        line[0]=reserve;
        g.Speed=1;
        g.Advance(500);
        Require(g.Dispatch(line,policy,Stance.Cautious,Retreat.Never),"Swap");
        policy[0]=Priority.Class;
        line[0]="milos";
        var copy=GuildWeek.Load(g.Save());
        Require(copy.Phase==TripPhase.Pending && copy.Party[0]==reserve && copy.Policy(reserve)==Priority.Casters &&
            copy.PartyStance==Stance.Cautious && copy.PartyRetreat==Retreat.Never,"Orders survive load and array edits");
        copy.EndDay();
        Require(copy.Phase==TripPhase.Outbound && copy.Travelling(reserve) && !copy.Travelling("milos") &&
            copy.Encounter.Units[0].Id==reserve,"Dawn after camp");
        Require(copy.Mercenaries.Select(h=>h.Name).SequenceEqual(copy.Encounter.Units.Skip(4).Select(u=>u.Name)),
            "Posted mercenaries changed");
        Require(!copy.Dispatch(line,policy,Stance.Bold,Retreat.HalfDown),"Orders locked");
        copy.Step();
        Require(copy.Current("milos")==copy.Plan("milos",5) && copy.Current(reserve)==Activity.Expedition,
            "Home member follows schedule without gate demo");
        copy.Step();
        Require(copy.Ledger.Any(e=>e.Block==4 && e.HeroId=="milos" && e.Copper>0) &&
                copy.Ledger.Any(e=>e.Block==5 && e.HeroId=="milos" && e.Skill>0),"Reserve swap preserved work");
    }

    static void BattleContinuity()
    {
        var g=PartyAtDawn(39);
        var other=GuildWeek.Load(g.Save());
        g.Speed=1;
        other.Speed=10;
        int duration=(g.HomeBlock-g.Block)*Prototype.BlockMs;
        other.Advance(duration/10);
        int elapsed=0;
        while (g.OnQuest)
        {
            int advance=Math.Min(713,duration-elapsed);
            Require(advance>0,"Exceeded scheduled trip");
            elapsed+=advance;
            g.Advance(advance);
            var bytes=g.Save();
            var restored=GuildWeek.Load(bytes);
            Require(restored.Phase==g.Phase && restored.TurnIndex==g.TurnIndex && restored.CompletedTurns==g.CompletedTurns &&
                restored.Encounter.Turns.Select(t=>t.Breakdown).SequenceEqual(g.Encounter.Turns.Select(t=>t.Breakdown)),
                "Reload changed combat");
            if (g.OnQuest)
            {
                var trial=g.Forecast();
                while (trial.OnQuest) trial.Step();
                for (int j=0;j<g.Encounter.Units.Count;j++) g.Encounter.Hp(j,g.CompletedTurns);
                Require(bytes.SequenceEqual(g.Save()) && g.QuestIncome==0,"Early settlement or viewing side effect");
            }
            g=restored;
            g.Speed=1;
        }
        Require(g.Save().SequenceEqual(other.Save()),"Watching and reloading vs unattended 10x");
    }

    static void ExpeditionOutcomes()
    {
        bool won=false, lost=false;
        for (int seed=1;seed<=60 && !(won && lost);seed++)
        {
            var g=PartyAtDawn(seed);
            var projection=g.Forecast();
            Require(projection.Encounter==null && projection.HomeBlock==g.DepartureBlock+Prototype.QuestBlocks,
                "Planner revealed private combat results");
            while (projection.OnQuest) projection.Step();
            Require(!projection.Injured(g.Party[0]) && projection.QuestIncome==0,"Preview settled an unknown result");
            int home=g.HomeBlock;
            while (g.OnQuest) g.Step();
            Require(g.Block==home && g.Phase==TripPhase.Home && g.MissedShifts>0 &&
                !g.Ledger.Any(e=>e.Activity==Activity.Gate),"Actual trip replaces the gate");
            Require(g.Ledger.Where(e=>e.Missed).All(e=>e.Copper==0 && e.Skill==0 && e.Progress==0) &&
                g.Copper==Prototype.StartingCopper+g.Ledger.Sum(e=>e.Copper),"Missed pay or cash mismatch");
            Require(g.Party.Sum(g.QuestGrowth)>0,"Attempts grant growth");
            var id=g.Party[0];
            if (g.Encounter.Victory)
            {
                won=true;
                Require(g.QuestIncome==Prototype.QuestReward && !g.Injured(id),"Victory");
            }
            else
            {
                lost=true;
                Require(g.QuestIncome==0 && g.RecoveryBlocks(id)==4,"Defeat");
                for (int i=0;i<4;i++)
                {
                    g=GuildWeek.Load(g.Save());
                    Require(g.DispatchIssue(g.Party.ToArray())!="" && g.CurrentShift(id).Reason==Change.Recovery,
                        "Recovering member unavailable");
                    g.Step();
                }
            }
            g=GuildWeek.Load(g.Save());
            Require(!g.Injured(id) && g.DispatchIssue(g.Party.ToArray())=="" && !g.Settle(home-1),"Ready for next posting");
            Require(g.Ledger.Count(e=>e.Activity==Activity.Expedition && e.HeroId=="")==1,"Duplicate return");
        }
        Require(won && lost,"Both outcomes reachable");
    }
}
