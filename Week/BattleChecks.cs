using System;
using System.Linq;
using Guild.Simulation;

public static class BattleChecks
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        Initiative();
        RollMath();
        Orders();
        Mercenaries();
    }

    static void Initiative()
    {
        var party = new GuildWeek().Heroes.Take(4).ToArray();
        var priorities = new Priority[4];
        for (int seed = 0; seed < 32; seed++)
        {
            var battle = Battle.Resolve(party, priorities, Stance.Balanced, Retreat.Never, seed);
            var lineup = party.Concat(Battle.Mercenaries(seed)).ToArray();
            var hp = battle.Units.Select(u => u.MaxHp).ToArray();
            int round = 0, previous = 0, completed = 0;
            var acted = new bool[lineup.Length];
            for (int i = 0; i < lineup.Length; i++)
            {
                var unit = battle.Units[i];
                Require(unit.Id == lineup[i].Id && unit.Role == lineup[i].Role &&
                    unit.InitiativeDie >= 1 && unit.InitiativeDie <= 20 &&
                    unit.Initiative == unit.InitiativeDie + lineup[i][Ability.Dexterity].Modifier,
                    "Preview lineup or initiative changed");
            }
            foreach (var turn in battle.Turns)
            {
                if (round != turn.Round)
                {
                    Require(turn.Round == ++round, "Skipped a round");
                    Array.Clear(acted, 0, acted.Length);
                    previous = int.MaxValue;
                }
                int actor = turn.Actor, target = turn.Target;
                Require(!acted[actor] && previous >= battle.Units[actor].Initiative, "Out of initiative order");
                acted[actor] = true;
                previous = battle.Units[actor].Initiative;
                Require(hp[actor] > 0 && hp[target] > 0, "Incapacitated unit involved");
                Require((actor < 4) == (target < 4) == turn.Healing, "Friendly fire or hostile healing");
                Require(battle.Hp(target, completed) == hp[target], "Future hit visible early");
                hp[target] += turn.Healing ? turn.Amount : -turn.Amount;
                Require(turn.Remaining == hp[target] && hp[target] >= 0 &&
                    hp[target] <= battle.Units[target].MaxHp &&
                    battle.Hp(target, ++completed) == hp[target], "Turn applied incorrectly");
            }
            Require(battle.Victory == hp.Skip(4).All(n => n == 0), "Victory needs the clearing secured");
        }
    }

    static void RollMath()
    {
        var g = new GuildWeek();
        g.Step();
        g.Step(); // Body strain for Milos, Mind strain for Iva.
        var party = g.Heroes.Take(4).ToArray();
        bool healed = false, crit = false, miss = false, tie = false, rallied = false;
        bool physical = false, mental = false;
        for (int seed = 0; seed < 64; seed++)
        {
            var battle = Battle.Resolve(party, new Priority[4], Stance.Bold, Retreat.Never, seed);
            foreach (var t in battle.Turns)
            {
                Require(t.Breakdown.Length <= 87 && t.Fatigue <= 0 && t.Amount >= 0, "Invalid roll display");
                if (t.Healing)
                {
                    Require(t.Hit && t.Die == 0 && t.Amount > 0 && t.Amount <= t.Total, "Invalid healing");
                    healed = true;
                    continue;
                }
                Require(t.Die >= 1 && t.Die <= 20 && t.Armor == battle.Units[t.Target].Armor &&
                    t.Total == t.Die + t.Modifier + t.Proficiency + t.Morale + t.Fatigue + t.StanceBonus,
                    "Attack arithmetic");
                Require(t.Critical == (t.Die == 20) && t.Hit == (t.Die == 20 || t.Die > 1 && t.Total >= t.Armor)
                    && t.Hit == (t.Amount > 0), "Natural result or tie mishandled");
                if (t.Critical) Require(t.Breakdown.Contains("2d"), "Critical must roll two damage dice");
                crit |= t.Critical;
                miss |= t.Die == 1;
                tie |= t.Total == t.Armor;
                rallied |= t.Morale > 0;
                if (t.Actor >= 4) continue;
                Require(t.Modifier == party[t.Actor][t.Ability].Modifier && t.StanceBonus > 0, "Hero bonuses");
                physical |= t.Actor == 0 && t.Fatigue < 0 && t.Breakdown.Contains("Body");
                mental |= t.Actor == 1 && t.Fatigue < 0 && t.Breakdown.Contains("Mind");
            }
        }
        Require(healed && crit && miss && tie && rallied && physical && mental, "Missing combat coverage");
    }

    static void Orders()
    {
        var party = new GuildWeek().Heroes.Take(4).ToArray();
        var priorities = new Priority[4];
        bool priorityChangedTarget = false, withdrew = false;
        for (int seed = 0; seed < 32; seed++)
        {
            Battle Fight(Retreat rule) => Battle.Resolve(party, priorities, Stance.Cautious, rule, seed);
            string[] Log(Battle b) => b.Turns.Select(t =>
                $"{t.Round}/{t.Actor}/{t.Target}/{t.Action}/{t.Breakdown}/{t.Remaining}").ToArray();
            var original = Fight(Retreat.Never);
            var log = Log(original);
            Require(!original.Withdrew && log.SequenceEqual(Log(Fight(Retreat.Never))), "Seeded replay");
            foreach (var rule in new[] { Retreat.HalfDown, Retreat.LastStanding })
            {
                var shorter = Fight(rule);
                Require(Log(shorter).SequenceEqual(log.Take(shorter.Turns.Count)), "Retreat changed earlier rolls");
                if (!shorter.Withdrew) continue;
                withdrew = true;
                int active = Enumerable.Range(0, 4).Count(i => shorter.Hp(i, shorter.Turns.Count) > 0);
                Require(!shorter.Victory && active == (rule == Retreat.HalfDown ? 2 : 1), "Retreat timing");
            }
            priorities[0] = Priority.Casters;
            var casterOrder = Fight(Retreat.Never);
            priorityChangedTarget |= original.Turns.FirstOrDefault(t => t.Actor == 0)?.Target !=
                casterOrder.Turns.FirstOrDefault(t => t.Actor == 0)?.Target;
            Require(log.SequenceEqual(Log(original)), "Future policies changed a resolved encounter");
            priorities[0] = Priority.Class;
        }
        Require(withdrew && priorityChangedTarget, "Policies never affected decisions");
    }

    static void Mercenaries()
    {
        var heroes = new GuildWeek().Heroes;
        bool duplicates = false;
        int[] counts = new int[6];
        for (int seed = 0; seed < 128; seed++)
        {
            var foes = Battle.Mercenaries(seed);
            Require(foes.Length >= 3 && foes.Length <= 5 && foes.Select(h => h.Id).Distinct().Count() == foes.Length &&
                foes.Select(h => h.Name).Distinct().Count() == foes.Length, "Mercenary band identity");
            counts[foes.Length]++;
            duplicates |= foes.Select(h => h.Role).Distinct().Count() < foes.Length;
            foreach (var foe in foes)
            {
                var profile = heroes.First(h => h.Role == foe.Role);
                foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                    Require(foe[ability].Score == profile[ability].Score, "Mercenary stat adjustment");
            }
        }
        Require(duplicates && counts[3] > 0 && counts[5] > 0 && counts[4] > counts[3] + counts[5],
            "Need diverse bands centered on four");
    }
}
