using System;
using System.Linq;
using Guild.Simulation;

static class EncounterTrials
{
    public static void Print()
    {
        const int count = 10000;
        Console.WriteLine("Standard array starters / Balanced / Class / Protect Casters / retreat with one left");
        foreach (int start in new[] { 1, 50001 })
        foreach (Posting mission in Enum.GetValues(typeof(Posting)))
        {
            int wins = 0, withdrew = 0, wiped = 0, early = 0, saves = 0;
            int turns = 0, away = 0, missed = 0;
            for (int seed = start; seed < start + count; seed++)
            {
                var g = GuildWeek.NewCampaign(seed);
                if (!g.Dispatch(g.Party.ToArray(), new Priority[4], Stance.Balanced,
                    Retreat.LastStanding, mission, Formation.ProtectCasters))
                    throw new InvalidOperationException("Starting party unavailable");
                while (g.Phase == TripPhase.Pending) g.Step();
                var fight = g.Encounter;
                if (fight.Victory) wins++;
                if (fight.Withdrew) withdrew++;
                if (Enumerable.Range(0,4).All(i => fight.Hp(i, fight.Turns.Count) == 0)) wiped++;
                int mira = Enumerable.Range(0,4).Single(i => fight.Units[i].Role == Role.Wizard);
                if (fight.Turns.TakeWhile(t => t.Actor != mira).Any(t => t.Target == mira && t.Remaining == 0)) early++;
                saves += fight.Turns.Count(t => t.Rescue && t.Actor < 4);
                turns += fight.Turns.Count;
                away += g.HomeBlock - g.DepartureBlock;
                while (g.OnQuest) g.Step();
                missed += g.MissedShifts;
            }
            double Mean(int value) => (double)value / count;
            Console.WriteLine($"{mission} {start}–{start+count-1}  wins {Mean(wins):P2}, withdrawn {withdrew}, " +
                $"wiped {wiped}, limit {count-wins-withdrew-wiped}, Wizard down before acting {early}, guild rescues {saves}, " +
                $"mean turns {Mean(turns):F2}, blocks {Mean(away):F2}, missed shifts {Mean(missed):F2}");
        }
    }
}
