using System;
using System.Linq;
using Guild.Simulation;

if (args.Length == 1 && args[0] == "balance")
{
    Balance.Print();
    return;
}

if (args.Length == 1 && args[0] == "encounters")
{
    EncounterTrials.Print();
    return;
}

if (args.Length == 1 && args[0] == "test")
{
    Checks.Run();
    return;
}

Console.WriteLine($"RIVER GUILD  /  Prototype week  /  Start {Coins.Format(Prototype.StartingCopper)}");
GuildWeek Run(Activity tuesday)
{
    var game = new GuildWeek { Speed = 10 };
    game.Assign(Prototype.FighterId, Prototype.ChoiceBlock, tuesday);
    game.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs / game.Speed);
    Console.WriteLine($"Tuesday {tuesday,-8}  Sunday balance {Coins.Format(game.Copper)} | Gross {Coins.Format(game.Heroes.Sum(h => h.Earned))} | Wages and shares {Coins.Format(game.Heroes.Sum(h => h.Pocket))} | Bills {Coins.Format(game.Bills.Sum(b => b.Meals + b.Lodging + b.Repairs + b.Hall))}");
    if (args.Contains("report")) Console.WriteLine(game.Report());
    return game;
}
var work = Run(Activity.Timber);
var train = Run(Activity.Shields);
int Growth(GuildWeek g) => g.Ledger.Where(e => e.HeroId == Prototype.FighterId &&
    Prototype.Focus(e.Activity) == Ability.Strength).Sum(e => e.Progress);
Console.WriteLine($"Choosing Shields costs {Coins.Format(work.Copper - train.Copper)} for " +
    $"+{Growth(train) - Growth(work)} Strength progress and +{train.Heroes[0].SkillFor(Activity.Shields) - work.Heroes[0].SkillFor(Activity.Shields)} shield skill.");

Console.WriteLine($"\n{Prototype.Destination}  /  One timber shift and two shield practices per hire");
for (int i = 0; i < 2; i++)
{
    var guild = new GuildWeek();
    guild.SendScout(Prototype.RecruiterNames[i]);
    while (guild.BlocksUntilReturn > 0) guild.Step();
    var offer = guild.Shortlist[i];
    while (!guild.CanAfford(offer) && guild.Block < GuildWeek.BlocksPerWeek) guild.Step();
    if (guild.Block + 2 >= GuildWeek.BlocksPerWeek)
    {
        Console.WriteLine($"{offer.Name} needs {Coins.Format(offer.Cost)}. No time left for the three assignments.");
        continue;
    }
    if (!guild.Hire(offer.Id)) throw new InvalidOperationException($"Could not sign {offer.Name}.");
    Console.WriteLine(guild.Ledger.Last().Text + $"   Balance {Coins.Format(guild.Copper)}");
    guild.Assign(offer.Id, guild.Block, Activity.Timber);
    guild.Assign(offer.Id, guild.Block + 1, Activity.Shields);
    guild.Assign(offer.Id, guild.Block + 2, Activity.Shields);
    while (guild.Block < GuildWeek.BlocksPerWeek) guild.Step();
    var hero = guild.Heroes.Single(h => h.Id == offer.Id);
    Console.WriteLine($"Sunday   Guild {Coins.Format(guild.Copper)} | {hero.Name} brought in {Coins.Format(hero.Earned)}, kept {Coins.Format(hero.Pocket)} | Shields {hero.SkillFor(Activity.Shields)}");
}
