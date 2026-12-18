using System;
using System.Linq;

namespace Guild.Simulation
{
    public enum DevPreset { Founders, Standard, Random }

    public static partial class Prototype
    {
        // G86. Playtest fixtures only.
        const int AbilityDice = 4, AbilityDie = 6;

        static int RollAbility(BattleDice dice)
        {
            int total = 0, lowest = AbilityDie;
            for (int i = 0; i < AbilityDice; i++)
            {
                int die = dice.Roll(AbilityDie);
                total += die;
                lowest = Math.Min(lowest, die);
            }
            return Math.Min(InitialMaximum, total - lowest);
        }

        internal static Hero RandomHero(Hero founder, BattleDice dice)
        {
            var scores = StandardScores(founder.Role);
            var order = Enumerable.Range(0, scores.Length).OrderByDescending(i => scores[i]).ToArray();
            var rolls = new int[scores.Length];
            for (int i = 0; i < rolls.Length; i++) rolls[i] = RollAbility(dice);
            Array.Sort(rolls);
            for (int i = 0; i < rolls.Length; i++) scores[order[i]] = rolls[rolls.Length-1-i];
            var hero = new Hero(founder.Id, founder.Name, founder.Role, scores);
            foreach (var entry in founder.Chronicle) hero.Remember(entry.Block, entry.Text, entry.OtherId);
            return hero;
        }
    }

    public sealed partial class GuildWeek
    {
        public static GuildWeek DevRoster(DevPreset preset, int seed, int level = 1)
        {
            if (!Enum.IsDefined(typeof(DevPreset), preset)) throw new ArgumentOutOfRangeException(nameof(preset));
            if (level < 1 || level > Prototype.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));

            var game = new GuildWeek(seed, preset != DevPreset.Founders) { IsPlaytest = true };
            if (preset == DevPreset.Random)
            {
                var dice = new BattleDice(seed);
                var founders = game.heroes.ToArray();
                game.heroes.Clear();
                game.schedules.Clear();
                foreach (var founder in founders) game.AddHero(Prototype.RandomHero(founder, dice));
                Prototype.Seed(game);
                var ids = game.heroes.Select(h => h.Id).ToArray();
                for (int i = ids.Length-1; i > 0; i--)
                {
                    int other = dice.Roll(i+1)-1;
                    (ids[i], ids[other]) = (ids[other], ids[i]);
                }
                game.SetLineup(ids.Take(game.ActiveSlots).ToArray());
            }

            // Offer the real class picks at home. No artificial expedition,
            // injury, wage, or clock changes are required to reach a test level.
            if (level > 1)
                foreach (var hero in game.heroes)
                {
                    hero.GainExperience(Prototype.LevelThreshold(level-1));
                    hero.Charges = hero.MaxCharges;
                }
            game.RenameCast(seed);
            foreach (var hero in game.heroes) game.ResetJourney(hero);
            return game;
        }
    }
}
