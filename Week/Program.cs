using System;
using System.Linq;
using Guild.Simulation;

if (args.Length == 1 && args[0] == "test")
{
    Checks.Run();
    return;
}

Console.WriteLine("RIVER GUILD  /  Prototype values  /  One week at 10x");
GuildWeek Run(Activity tuesday)
{
    var game = new GuildWeek { Speed = 10 };
    game.Assign(Role.Fighter, Prototype.ChoiceBlock, tuesday);
    game.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs / game.Speed);
    Console.WriteLine($"\nTuesday morning - {tuesday}");
    Console.WriteLine(game.Report());
    return game;
}
var work = Run(Activity.Timber);
var train = Run(Activity.Shields);
int Growth(GuildWeek g) => g.Ledger.Where(e => e.Role == Role.Fighter).Sum(e => e.Progress);
Console.WriteLine($"Choosing Shields costs {work.Gold - train.Gold} gold for " +
    $"+{Growth(train) - Growth(work)} Strength progress and +{train.Heroes[0].Skill - work.Heroes[0].Skill} shield skill.");
