using Guild.Simulation;

static class Checks
{
    public static void Run()
    {
        void Assert(bool ok) { if (!ok) throw new InvalidDataException("Parity check failed"); }
        var original=new GuildWeek();
        for (int i=0;i<28;i++) original.Step();
        Assert(original.Copper==186 && original.Heroes.Sum(h=>h.Skill)==416);
        var baseline=GuildWeek.NewCampaign(39);
        var explicitRules=GuildWeek.NewCampaign(39,BalanceRules.Decode(BalanceRules.Original.Encode()));
        var variant=new BalanceRules(new Dictionary<string,int>{{"cash",123},{"enemy",1},{"turn",3000},
            {"share",35},{"winXp",110},{"wall",125},{"learning",200}});
        var other=GuildWeek.NewCampaign(39,variant);
        Assert(other.Copper==123 && other.Company(Posting.BrokenWall)[1].Level==1);
        Assert(other.Forecast().Rules==variant && baseline.Company(Posting.BrokenWall)[1].Level==2);
        foreach(var game in new[]{baseline,explicitRules,other})
            Assert(game.Dispatch(game.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding));
        for (int j=0;j<100;j++)
        {
            baseline.Step(); explicitRules.Step(); other.Step();
            if (j==6)
            {
                other=GuildWeek.Load(other.Save());
                try { other.Migrate(BalanceRules.Original); Assert(false); } catch (InvalidOperationException) {}
            }
        }
        Assert(baseline.Save().SequenceEqual(explicitRules.Save()));
        Assert(baseline.Save()[10]==7 && other.Save()[10]==8);
        int home=other.HomeBlock;
        other.Migrate(BalanceRules.Original);
        var restored=GuildWeek.Load(other.Save());
        Assert(restored.HomeBlock==home && restored.OpeningCopper==123 && restored.Rules["share"]==20);
        Assert(restored.Copper==other.Copper && restored.Encounter.Victory==other.Encounter.Victory);
        Console.WriteLine("PASS original week, standard parity, isolation, forecast, v7/v8, migration and replay");
    }
}
