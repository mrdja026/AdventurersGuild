using System;
using System.Linq;
using Guild.Simulation;

// Re-run the same policy comparisons after changes to the prototype fixture.
// Let the real guild settle pay, absences and progress in every case.
static class Balance
{
    public static void Print()
    {
        Console.WriteLine("Week 1, original roster. Offer balances reserve nightly upkeep and are alternatives at scout return.");
        Console.WriteLine("Week totals assume no hire. Skill is the sum of practice gains.");
        Run("Default plan", (hero, slot, plan) => plan);
        Run("Six timber shifts first", (hero, slot, plan) => slot == 0 ? Activity.Timber : plan);
        Run("Only Milos works first", (hero, slot, plan) =>
            slot == 0 && hero.Id != Prototype.FighterId ? Prototype.Routine(hero.Role).Training : plan);
        Run("Train instead of rest", (hero, slot, plan) =>
            plan == Activity.Idle ? Prototype.Routine(hero.Role).Training : plan);
        Run("Train but camp nightly", (hero, slot, plan) =>
            slot % 4 != 3 && plan == Activity.Idle ? Prototype.Routine(hero.Role).Training : plan);
        Run("Best posted + camp", (hero, slot, plan) => slot % 4 == 0 ?
            Prototype.Works.SelectMany(job => Enumerable.Repeat(job, Prototype.Openings(job,slot/4)))
                .OrderByDescending(Prototype.Pay).ElementAt((int)hero.Role) :
            slot % 4 == 1 ? Prototype.Routine(hero.Role).Training : Activity.Idle);
        Run("Daily specialties", (hero, slot, plan) =>
            slot % 4 == 0 ? Prototype.Routine(hero.Role).Work : Prototype.Routine(hero.Role).Training);
        Run("Daily clinic", (hero, slot, plan) =>
            slot % 4 == 0 ? Activity.Clinic : Prototype.Routine(hero.Role).Training);
        Run("Daily timber", (hero, slot, plan) =>
            slot % 4 == 0 ? Activity.Timber : Prototype.Routine(hero.Role).Training);
        Run("All training", (hero, slot, plan) => Prototype.Routine(hero.Role).Training);
    }

    static void Run(string label, Func<Hero, int, Activity, Activity> choose)
    {
        var game = new GuildWeek();
        foreach (var hero in game.Heroes)
        {
            var slots = Enumerable.Range(0, GuildWeek.BlocksPerWeek)
                .Select(slot => choose(hero, slot, game.Plan(hero.Id, slot))).ToArray();
            for (int slot = 0; slot < slots.Length; slot++) game.Assign(hero.Id, slot, Activity.Idle);
            for (int slot = 0; slot < slots.Length; slot++) game.Assign(hero.Id, slot, slots[slot]);
        }
        game.SendScout(Prototype.RecruiterNames[0]);
        while (game.BlocksUntilReturn > 0) game.Step();
        string Offer(Candidate candidate)
        {
            int left = game.AvailableCopper - candidate.Cost;
            return candidate.Name + (left >= 0 ? $" leaves {Coins.Format(left)}" : $" short by {Coins.Format(-left)}");
        }
        string offers = string.Join(", ", game.Shortlist.Select(Offer));
        Console.WriteLine($"{label,-23}  Report {Coins.Format(game.Copper),9}   {offers}");
        foreach (var candidate in game.Shortlist.OrderBy(c => c.Cost))
        {
            while (game.Block < GuildWeek.BlocksPerWeek && !game.CanAfford(candidate)) game.Step();
            Console.WriteLine("   " + candidate.Name + (!game.CanAfford(candidate) ? " out of reach" :
                $" available after block {game.Block} (day {(game.Block - 1) / 4 + 1})"));
        }
        while (game.Block < GuildWeek.BlocksPerWeek) game.Step();
        Console.WriteLine($"   Week {Coins.Format(game.Copper),9}   {game.Ledger.Count(e => e.Copper > 0),3} paid" +
            $"   {Coins.Format(game.Arrears)} overdue   {Coins.Format(game.Bills.Sum(b => b.Total))} costs" +
            $"   {game.Ledger.Count(e => e.Drills > 0),3} practice   {game.Ledger.Sum(e => e.Skill),4} skill" +
            $"   {game.Ledger.Count(e => e.Reason == Change.Overworked)} forced rests   {game.Ledger.Count(e => e.Reason == Change.NoOpening)} unavailable");
    }
}
