using System;
using System.Linq;
using Guild.Simulation;

// Re-run the same policy comparisons after changes to the prototype fixture.
// Let the real guild settle pay, absences and progress in every case.
static class Balance
{
    public static void Print()
    {
        Console.WriteLine("Week 1, original roster. Offer balances are alternatives at scout return.");
        Console.WriteLine("Week totals assume no hire. Skill is the sum of practice gains.");
        Run("Default plan", (hero, slot, plan) => plan);
        Run("Only Milos works first", (hero, slot, plan) =>
            slot == 0 && hero.Id != Prototype.FighterId ? Prototype.Routine(hero.Role).Training : plan);
        Run("Work instead of rest", (hero, slot, plan) =>
            plan == Activity.Idle ? Prototype.Routine(hero.Role).Work : plan);
        Run("Train instead of rest", (hero, slot, plan) =>
            plan == Activity.Idle ? Prototype.Routine(hero.Role).Training : plan);
        Run("All work", (hero, slot, plan) => Prototype.Routine(hero.Role).Work);
        Run("All training", (hero, slot, plan) => Prototype.Routine(hero.Role).Training);
    }

    static void Run(string label, Func<Hero, int, Activity, Activity> choose)
    {
        var game = new GuildWeek();
        foreach (var hero in game.Heroes)
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
                game.Assign(hero.Id, slot, choose(hero, slot, game.Plan(hero.Id, slot)));
        game.SendScout(Prototype.RecruiterNames[0]);
        while (game.BlocksUntilReturn > 0) game.Step();
        string Offer(Candidate candidate)
        {
            int left = game.Gold - candidate.Cost;
            return candidate.Name + (left >= 0 ? $" leaves {left}" : $" short by {-left}");
        }
        string offers = string.Join(", ", game.Shortlist.Select(Offer));
        Console.WriteLine($"{label,-23}  Report {game.Gold,3} gold   {offers}");
        while (game.Block < GuildWeek.BlocksPerWeek) game.Step();
        Console.WriteLine($"   Week {game.Gold,5} gold   {game.Ledger.Count(e => e.Gold > 0),3} paid" +
            $"   {game.Ledger.Count(e => e.Drills > 0),3} practice   {game.Ledger.Sum(e => e.Skill),4} skill");
    }
}
