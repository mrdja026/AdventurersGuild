using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    public static void DevRosterChecks()
    {
        var baseline = new GuildWeek(39);
        var abilities = Enum.GetValues<Ability>();
        var standard = new[]
        {
            new[] { 15,14,13, 8,10,12 }, new[] { 14, 8,13,10,15,12 },
            new[] { 12,15,13,14,10, 8 }, new[] {  8,12,13,15,14,10 },
            new[] { 12,15,13, 8,14,10 }, new[] { 15,13,14,10,12, 8 }
        };
        var xp = new[] { 0,100,275,500,800 };
        foreach (var preset in Enum.GetValues<DevPreset>())
        foreach (int level in Enumerable.Range(1,5))
        {
            var game = GuildWeek.DevRoster(preset,39,level);
            Require(game.IsPlaytest && game.Block == 0 && game.Ledger.Count == 0 &&
                game.Heroes.Count == 6 && game.Party.Distinct().Count() == 4 &&
                game.DispatchIssue(game.Party.ToArray()) == "", "Playable isolated test guild");
            if (preset != DevPreset.Random)
                Require(game.Party.SequenceEqual(baseline.Party), "Stable founding lineup");
            for (int i=0; i<game.Heroes.Count; i++)
            {
                var h = game.Heroes[i];
                var original = baseline.Heroes[i];
                Require(h.Id == original.Id && h.Role == original.Role &&
                    Enumerable.Range(0,28).All(slot => game.Plan(h.Id,slot) == baseline.Plan(h.Id,slot)),
                    "Keep each miniature and its schedule");
                var scores = abilities.Select(a => h[a].Score).ToArray();
                var ranked = abilities.OrderByDescending(a => standard[i][(int)a]).Select(a => h[a].Score);
                if (preset == DevPreset.Founders)
                    Require(abilities.All(a => h[a].Score == original[a].Score &&
                        h[a].Progress == original[a].Progress), "Exact founder stats");
                else
                    Require(abilities.All(a => h[a].Progress == 0) && (preset == DevPreset.Standard
                        ? scores.SequenceEqual(standard[i])
                        : scores.All(s => s >= 3 && s <= 17) && ranked.SequenceEqual(scores.OrderByDescending(s => s))),
                        "Fresh abilities follow class aptitudes");
                Require(h.Level == level && h.Experience == xp[level-1] && h.MaxCharges == level+1 &&
                    h.Charges == h.MaxCharges && h.Perks.Count == 0, "Rested with choices pending");
                for (int pick=1; pick<level; pick++)
                {
                    var offers = game.PerkOffers(h.Id);
                    Require(offers.Distinct().Count() == 3 && offers.All(p => Perks.Class(p) == h.Role &&
                        !h.Perks.Contains(p)) && game.ChoosePerk(h.Id,offers[0]), "Choose a real class specialization");
                }
                Require(game.PerkOffers(h.Id).Count == 0, "All earned choices settled");
            }
            game.Step();
            Require(game.Heroes.All(h => h.Earned > 0 && game.Ledger.Any(e => e.HeroId == h.Id &&
                e.Name == h.Name)), "Schedules use the displayed heroes");
        }

        var rolls = Enumerable.Range(-8,16).Select(seed => GuildWeek.DevRoster(DevPreset.Random,seed)).ToArray();
        Require(rolls.All(g => g.Heroes.Select(h => h.Name).Distinct().Count() == 6) &&
            rolls.SelectMany(g => g.Party).Distinct().Count() == 6 &&
            rolls.Select(g => g.Heroes[0].Name).Distinct().Count() > 1 &&
            rolls.Select(g => g.Heroes[0][Ability.Strength].Score).Distinct().Count() > 1,
            "Seeds vary names, scores and active adventurers");
        var repeat = GuildWeek.DevRoster(DevPreset.Random,-8,5);
        Require(repeat.Party.SequenceEqual(rolls[0].Party) && rolls[0].Heroes.Select((h,i) =>
            h.Name == repeat.Heroes[i].Name && abilities.All(a => h[a].Score == repeat.Heroes[i][a].Score)).All(v => v),
            "Changing level preserves the rolled roster");
        Require(!baseline.IsPlaytest && baseline.Block == 0 && baseline.Heroes.All(h => h.Earned == 0),
            "Live guild unchanged by test play");
    }
}
