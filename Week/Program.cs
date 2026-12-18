using System;
using System.Linq;
using Guild.Simulation;

if (args.Length == 1 && args[0] == "balance")
{
    Balance.Print();
    return;
}

if (args.Length == 1 && args[0] == "test")
{
    Checks.Run();
    return;
}

Console.WriteLine("RIVER GUILD  /  Prototype values  /  One week at 10x");
GuildWeek Run(Activity tuesday)
{
    var game = new GuildWeek { Speed = 10 };
    game.Assign(Prototype.FighterId, Prototype.ChoiceBlock, tuesday);
    game.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs / game.Speed);
    Console.WriteLine($"\nTuesday morning - {tuesday}");
    Console.WriteLine(game.Report());
    return game;
}
var work = Run(Activity.Timber);
var train = Run(Activity.Shields);
int Growth(GuildWeek g) => g.Ledger.Where(e => e.HeroId == Prototype.FighterId).Sum(e => e.Progress);
Console.WriteLine($"Choosing Shields costs {work.Gold - train.Gold} gold for " +
    $"+{Growth(train) - Growth(work)} Strength progress and +{train.Heroes[0].Skill - work.Heroes[0].Skill} shield skill.");

Console.WriteLine($"\n{Prototype.Destination}  /  One timber shift and two shield practices per hire");
for (int i = 0; i < 2; i++)
{
    var guild = new GuildWeek();
    guild.SendScout(Prototype.RecruiterNames[i]);
    while (guild.BlocksUntilReturn > 0) guild.Step();
    var offer = guild.Shortlist[i];
    Console.WriteLine($"\n{guild.Scout} on {offer.Name} | Potential: {offer.Estimate} | Ambition: {offer.Ambition}");
    Console.WriteLine(offer.Observation);
    if (!guild.Hire(offer.Id)) throw new InvalidOperationException("Opening shifts must fund either hire.");
    guild.Assign(offer.Id, guild.Block, Activity.Timber);
    guild.Assign(offer.Id, guild.Block + 1, Activity.Shields);
    guild.Assign(offer.Id, guild.Block + 2, Activity.Shields);
    while (guild.Block < GuildWeek.BlocksPerWeek) guild.Step();
    foreach (var entry in guild.Ledger.Where(e => e.HeroId == offer.Id)) Console.WriteLine(entry.Text);
    var hero = guild.Heroes.Single(h => h.Id == offer.Id);
    Console.WriteLine($"Week 1 | Guild {guild.Gold} gold | {hero.Name} earned {hero.Earned} gold | Shields {hero.Skill}");
}
