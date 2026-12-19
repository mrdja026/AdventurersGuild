using Guild.Simulation;
using System.Text.Json;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
void Print(object value) => Console.WriteLine(JsonSerializer.Serialize(value,json));
Dictionary<string,int> Values(BalanceRules profile) => Prototype.Tuning.ToDictionary(o=>o.Key,o=>profile[o.Key]);
if (args[0]=="schema")
{
    Print(Prototype.Tuning.Select(o=>new {o.Key,o.Section,o.Label,o.Value,o.Min,o.Max}));
    return;
}
if (args[0]=="test")
{
    Checks.Run();
    return;
}
var input=Console.In.ReadToEnd();
if (args[0]=="run")
{
    var request=JsonSerializer.Deserialize<Request>(input,json);
    Print(new[]{Trial.Series(request,request.A),Trial.Series(request,request.B)});
    return;
}
if (args[0]=="decode")
{
    Print(Values(BalanceRules.Decode(input)));
    return;
}
var command=JsonSerializer.Deserialize<Command>(input,json);
var rules=new BalanceRules(command.Settings);
if (args[0]=="fixture") Print(GuildWeek.NewCampaign(39,rules).Save());
else if (args[0]=="encode") Print(rules.Encode());
else
{
    var game=GuildWeek.Load(command.Save);
    if (args[0]=="migrate")
    {
        game.Migrate(rules);
        var saved=game.Save();
        if (GuildWeek.Load(saved).Rules.Encode()!=rules.Encode()) throw new InvalidDataException();
        Print(saved);
    }
    else Print(new {settings=Values(game.Rules),game.Block,phase=game.Phase.ToString()});
}

record Command(Dictionary<string,int> Settings,byte[] Save);
record Request(int Seed,int Weeks,int Trials,Plan A,Plan B);
record Plan(Dictionary<string,int> Settings,string Policy,string Posting,string Formation,string Stance,
    int Frequency,int Practices,bool Paid,bool Ranger);

static class Trial
{
    // Stable roster order. A custom rotation can swap the Wizard for the Ranger.
    static void Schedule(GuildWeek game,Plan plan)
    {
        if (plan.Policy is not ("Academy" or "Optimizer" or "Custom")) return;
        bool jobs=plan.Policy=="Optimizer" || plan.Policy=="Custom" && plan.Paid;
        int sessions=plan.Policy=="Academy" ? 3 : plan.Policy=="Optimizer" ? 1 : plan.Practices;
        foreach (var h in game.Heroes)
            for (int slot=0;slot<28;slot++) game.Assign(h.Id,slot,Activity.Idle);
        for (int day=0;day<7;day++)
        {
            var work=Prototype.Works.OrderByDescending(Prototype.Pay)
                .SelectMany(job=>Enumerable.Repeat(job,Prototype.Openings(job,day))).Take(6).ToArray();
            int i=0;
            foreach (var h in game.Heroes)
            {
                int slot=day*4;
                if (jobs) game.Assign(h.Id,slot++,work[i++]);
                for (int s=0;s<sessions;s++) game.Assign(h.Id,slot+s,Prototype.Routine(h.Role).Training);
            }
        }
    }

    public static object Series(Request request, Plan plan)
    {
        var rules=new BalanceRules(plan.Settings);
        var totals=Enumerable.Range(0,request.Weeks).Select(_=>new Dictionary<string,long>()).ToArray();
        var sample=new List<object>();
        Parallel.For(0,request.Trials,new ParallelOptions {MaxDegreeOfParallelism=Math.Clamp(Environment.ProcessorCount/2,1,8)},i=>
        {
            var g=GuildWeek.NewCampaign(request.Seed+i,rules);
            Schedule(g,plan);
            var party=g.Party.ToArray();
            if (plan.Policy=="Custom" && plan.Ranger) party[3]=g.Heroes[4].Id;
            int every=plan.Policy switch { "Adventurer"=>1, "Casual"=>2, "Custom"=>plan.Frequency, _=>0 };
            int finished=0,wins=0,injuries=0,overdue=0,missed=0,lostJobs=0,rests=0,growth=0,bounties=0,cost=0,wages=0;
            for (int week=0;week<request.Weeks;week++)
            {
                if (every>0 && week%every==0)
                    g.Dispatch(party,new Priority[4],Enum.Parse<Stance>(plan.Stance),Retreat.LastStanding,
                        Enum.Parse<Posting>(plan.Posting),Enum.Parse<Formation>(plan.Formation));
                int start=g.Ledger.Count;
                for (int j=0;j<GuildWeek.BlocksPerWeek;j++)
                {
                    g.Step();
                    if (g.Arrears>0) overdue=1;
                    if (g.Block!=g.HomeBlock) continue;
                    finished++;
                    bounties+=g.QuestIncome;
                    if (g.Encounter.Victory) wins++;
                    injuries+=g.Heroes.Count(h=>g.Injured(h.Id));
                    foreach (var h in g.Heroes)
                        while (g.PerkOffers(h.Id) is {Count:>0} offers)
                            if (!g.ChoosePerk(h.Id,offers[0])) throw new InvalidOperationException();
                }
                for (int j=start;j<g.Ledger.Count;j++)
                {
                    var e=g.Ledger[j];
                    growth+=e.Progress;
                    if (e.Reason==Change.Overworked) rests++;
                    if (!e.Missed) continue;
                    missed++;
                    if (Prototype.Pay(e.Request)>0) lostJobs++;
                }
                for (int j=week*7;j<g.Bills.Count;j++)
                {
                    var bill=g.Bills[j];
                    cost+=bill.Total;
                    wages+=bill.Wages+bill.Shares;
                }
                if (i==0) sample.Add(g.Heroes.Select(h=>new {
                    h.Id,h.Name,role=h.Role.ToString(),h.Level,xp=h.Experience,h.Skill,h.Earned,h.Morale,
                    rank=h.TrainedBonus(Prototype.Routine(h.Role).Training),
                    recovery=g.RecoveryBlocks(h.Id),perks=h.Perks.Select(Perks.Name).ToArray(),
                    scores=Enum.GetValues<Ability>().Select(a=>h[a].Score).ToArray(),
                    progress=Enum.GetValues<Ability>().Select(a=>h[a].Progress).ToArray()
                }).ToArray());
                var t=totals[week];
                void Add(string key,int value) => t[key]=t.GetValueOrDefault(key)+value;
                lock(t)
                {
                    Add("cash",g.Copper); Add("work",g.Heroes.Sum(h=>h.Earned)); Add("bounty",bounties);
                    Add("bills",cost); Add("payroll",wages); Add("debt",g.Arrears); Add("overdue",overdue);
                    Add("skill",g.Heroes.Sum(h=>h.Skill)); Add("growth",growth); Add("xp",g.Heroes.Sum(h=>h.Experience));
                    Add("levels",g.Heroes.Sum(h=>h.Level-1)); Add("levelTwo",g.Heroes.Any(h=>h.Level>=2)?1:0);
                    Add("sent",g.TripNumber); Add("finished",finished); Add("wins",wins); Add("injuries",injuries);
                    Add("missed",missed); Add("lostJobs",lostJobs); Add("rests",rests);
                }
            }
        });
        return new {totals,sample};
    }
}
