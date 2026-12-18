using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void ProgressionChecks()
    {
        foreach (int level in Enumerable.Range(1,5))
        {
            var g = GuildWeek.DevRoster(DevPreset.Standard, 41, level);
            var h = g.Heroes.Single(x => x.Role == Role.Cleric);
            int allowance = level < 4 ? 2 : 4;
            int skillLimit = level < 5 ? 200 : 300;
            var wisdom = h[Ability.Wisdom];
            Require(h.RemainingIncreases == allowance+1 && h.SkillLimit == skillLimit &&
                wisdom.Score == 15 && h.TrainingCap(Ability.Wisdom) == 15+allowance,
                "Level determines personal training and shared budgets");
            Require(g.BuyTool(h.Id,Activity.Restoration), "Buy healing tool before training");

            void Mornings(Activity task)
            {
                for (int i=0; i<GuildWeek.BlocksPerWeek; i++) g.Assign(h.Id,i,i%4==0 ? task : Activity.Idle);
            }
            Mornings(Activity.Restoration);
            for (int i=0; i<9; i++) g.EndDay();
            Require(h.SkillFor(Activity.Restoration) == 189 && h.TrainedBonus(Activity.Restoration) == 1 &&
                Prototype.Preview(h,Activity.Restoration).skill == (level<5 ? 11 : 21),
                "Clip the tool and the skill preview together");
            g.EndDay();
            Require(h.SkillFor(Activity.Restoration) == (level<5 ? 200 : 210) &&
                h.TrainedBonus(Activity.Restoration) == 2, "Earn the second proficiency point");
            for (int i=10; i<72; i++) g.EndDay();
            var capped = g.Ledger.Last(e=>e.HeroId==h.Id && e.Activity==Activity.Restoration);
            Require(wisdom.Score == 15+allowance && wisdom.Progress == 0 && h.RemainingIncreases == 1 &&
                h.SkillFor(Activity.Restoration) == skillLimit && h.TrainedBonus(Activity.Restoration) == skillLimit/100 &&
                capped.Drills > 0 && capped.Skill == 0 && capped.Progress == 0 &&
                Prototype.Preview(h,Activity.Restoration) == (0,0) && Prototype.Preview(h,Activity.Clinic) == (0,0),
                "Skills and attributes stop independently while the drill report stays accurate");

            // Forecast the last available increase, then let the real week play out.
            Mornings(Activity.Persuasion);
            var copy=g.Forecast();
            for (int day=0; day<32; day++) { g.EndDay(); copy.EndDay(); }
            foreach (var learner in new[] { h, copy.Heroes.Single(x=>x.Id==h.Id) })
                Require(learner[Ability.Charisma].Score == 13 && learner.RemainingIncreases == 0 &&
                    Enum.GetValues<Ability>().All(a=>learner.TrainingCap(a)==learner[a].Score) &&
                    Prototype.Preview(learner,Activity.Archery).progress == 0 &&
                    Prototype.Preview(learner,Activity.Archery).skill > 0,
                    "Real and forecast shared budgets preserve other skills");
            Require(g.Dispatch(g.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding),
                "Dispatch capped apprentice");
            g.EndDay();
            while (g.OnQuest) g.Step();
            Require(g.QuestGrowth(h.Id)==0 && h.Experience>0, "Expedition attempts respect shared budget");
            if (level == 3)
            {
                Require(g.DevPromote(h.Id) && h.Level==4 && h.RemainingIncreases==2 &&
                    h.TrainingCap(Ability.Wisdom)==19 && h.SkillLimit==200,
                    "Fourth level expands rather than resets earned ability increases");
                Require(g.DevPromote(h.Id) && h.Level==5 && h.RemainingIncreases==2 &&
                    h.SkillLimit==300 && h.TrainedBonus(Activity.Restoration)==2,
                    "Fifth level opens the third skill point without granting it");
            }
        }

        var live = new GuildWeek(17,true);
        Require(live.SendScout(Prototype.RecruiterNames[0]),"Send scout for standard roster");
        live.Step();
        live.Step();
        var hire = live.Shortlist[0];
        Require(live.Hire(hire.Id),"Hire standard recruit");
        var restored = GuildWeek.Load(live.Save());
        var standardFighter = GuildWeek.DevRoster(DevPreset.Standard,17).Heroes[0];
        Require(restored.StandardStart && restored.Heroes[0][Ability.Strength].Progress == 10 &&
            Enum.GetValues<Ability>().All(a=>restored.Heroes.Last()[a].Score == hire[a] &&
                hire[a] == standardFighter[a].Score),
            "Fresh campaigns preserve standard starter scores and recruitment reports");

        // A historic save may exceed the new limits. Never claw those points back.
        var prior = new GuildWeek();
        prior.Heroes[0][Ability.Strength].Gain(int.MaxValue);
        prior = GuildWeek.Load(prior.Save());
        var fighter = prior.Heroes[0];
        Require(!prior.StandardStart && fighter[Ability.Strength].Score == 20 &&
            fighter.TrainingCap(Ability.Strength) == 20 && fighter.RemainingIncreases == 0 &&
            prior.AttemptGate() && prior.Ledger.Last().Progress == 0, "Preserve higher prior scores");
    }
}
