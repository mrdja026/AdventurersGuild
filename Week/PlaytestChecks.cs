using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void PlaytestChecks()
    {
        var live=GuildWeek.NewCampaign(86);
        Require(live.StandardStart && live.Heroes[1][Ability.Wisdom].Score==15 &&
            live.Heroes[1][Ability.Strength].Score==14,"Standard-array cleric");
        Require(live.SendScout(Prototype.RecruiterNames[0]),"Scout");
        live.Step(); live.Step();
        Require(live.Heroes.Select(h=>h.Name).Concat(live.Shortlist.Select(c=>c.Name)).Distinct().Count()==8,
            "Distinct fantasy names");
        var hire=live.Shortlist[0];
        Require(live.Hire(hire.Id) && live.Heroes.Last().Name==hire.Name,"Preserve named hire");
        var bytes=live.Save();
        var test=GuildWeek.DevCopy(live);
        Require(test.Heroes.Select(h=>h.Name).SequenceEqual(live.Heroes.Select(h=>h.Name)) &&
            GuildWeek.Load(bytes).Save().SequenceEqual(bytes),"Campaign names and v6 roundtrip");
        Require(!live.DevAdvance("iva",7) && !live.DevPromote("iva") && !live.DevBattle(Posting.BrokenWall),
            "Live playtest operations forbidden");
        var previous=Enumerable.Range(0,28).Select(i=>test.Plan("iva",i)).ToArray();
        Require(test.DevAdvance("iva",7,Activity.Restoration) && test.Block==30 &&
            Enumerable.Range(0,28).Select(i=>test.Plan("iva",i)).SequenceEqual(previous),"Repeat, then restore plan");
        Require(test.Heroes[1].SkillFor(Activity.Restoration)>0,"Real healing practice");
        for (int i=2;i<=5;i++) Require(test.DevPromote("iva") && test.Heroes[1].Level==i,"Promotion");
        Require(!test.DevPromote("iva") && test.DevBattle(Posting.SplitPatrol) && test.TurnIndex==0 &&
            test.Heroes[1].Perks.Count==4,"Quick start, earned picks and first turn");
        Require(!test.DevPromote("mira") && !test.DevAdvance("iva",1) && !test.DevBattle(Posting.Crossfire),
            "No live intervention");
        Require(live.Save().SequenceEqual(bytes),"Campaign unchanged");
        foreach (Posting mission in Enum.GetValues<Posting>())
        {
            var a=GuildWeek.DevRoster(DevPreset.Random,42,5);
            var b=GuildWeek.DevRoster(DevPreset.Random,42,5);
            Require(a.DevBattle(mission) && b.DevBattle(mission) &&
                BattleTrace(a.Encounter)==BattleTrace(b.Encounter),"Reproducible test fight");
        }
    }
}
