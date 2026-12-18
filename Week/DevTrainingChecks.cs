using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void DevTrainingChecks()
    {
        static (int score,int progress)[] Stats(GuildWeek g) =>
            g.Heroes.SelectMany(h => Enum.GetValues<Ability>().Select(a => (h[a].Score,h[a].Progress))).ToArray();
        static void Empty(GuildWeek g)
        {
            Require(g.Heroes.All(h => h.Skill == 0 &&
                Prototype.Trainings.All(a => h.SkillFor(a) == 0 && h.SessionsFor(a) == 0)) &&
                g.Ledger.All(e => e.Drills == 0 && e.Skill == 0), "Residual practice in test copy");
        }

        var live = Scout();
        Require(live.Hire("rada"), "Hire for training reset");
        live.Assign("rada", 2, Activity.Shields);
        live.Assign("rada", 3, Activity.Shields);
        live.Step();
        live.Speed = 1;
        live.Advance(100);
        var save = live.Save();
        Require(!live.ClearDevTraining() && GuildWeek.DevCopy(live.Forecast()) == null, "Live reset or forecast copy");
        var test = GuildWeek.DevCopy(live);
        Require(test != null && test.IsPlaytest && GuildWeek.DevCopy(test) == null &&
            test.Heroes.Last().Skill > 0 && test.HiredId == "rada" && test.ElapsedMs == live.ElapsedMs &&
            test.Speed == 0 && live.Speed == 1, "Isolated paused test copy");
        bool rejected = false;
        try { test.Save(); } catch (InvalidOperationException) { rejected = true; }
        Require(rejected && test.ClearDevTraining(), "Playtest save or reset guard");
        Empty(test);
        Require(test.Copper == live.Copper && test.Tonight == live.Tonight &&
            test.Ledger.Where(e => e.Copper != 0).Select(e => e.Text)
                .SequenceEqual(live.Ledger.Where(e => e.Copper != 0).Select(e => e.Text)),
            "Clearing practice changed accounts");
        test.Assign("rada", 3, Activity.Idle);
        test.Step();
        Require(test.Heroes.Last().SessionsFor(Activity.Shields) == 1 &&
            test.Ledger.Count(e => e.HeroId == "rada" && e.Drills > 0) == 1 &&
            save.SequenceEqual(live.Save()), "Locked shift, repeat credit or original campaign changed");

        foreach (var preset in Enum.GetValues<DevPreset>())
        {
            var trial = GuildWeek.DevRoster(preset, 71, 3);
            var start = Stats(trial);
            var h = trial.Heroes[0];
            var perk = trial.PerkOffers(h.Id).First();
            Require(trial.ChoosePerk(h.Id, perk), "Test perk choice");
            trial.Step();
            trial.Step();
            var morale = trial.Heroes.Select(hero => hero.Morale).ToArray();
            Require(!Stats(trial).SequenceEqual(start) && trial.ClearDevTraining() &&
                start.SequenceEqual(Stats(trial)) && h.Level == 3 && h.Perks.Contains(perk) &&
                morale.SequenceEqual(trial.Heroes.Select(hero => hero.Morale)), "Preset baseline or character state lost");
            Empty(trial);
            h[Ability.Strength].Gain(1000);
            Require(trial.ClearDevTraining() && start.SequenceEqual(Stats(trial)), "Reset mutated preset baseline");
            Require(trial.Dispatch(trial.Party.ToArray(), new Priority[4], Stance.Balanced, Retreat.LastStanding) &&
                !trial.ClearDevTraining(), "Sealed orders block training resets");
            trial.EndDay();
            Require(trial.OnQuest && !trial.ClearDevTraining(), "Reset during an expedition");
        }
        live.EndDay();
        Require(live.Dispatch(live.Party.ToArray(), new Priority[4], Stance.Balanced, Retreat.LastStanding),
            "Real departure fixture");
        live.EndDay();
        Require(live.OnQuest && GuildWeek.DevCopy(live) == null, "Copied active trip");
    }
}
