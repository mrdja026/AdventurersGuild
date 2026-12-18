using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void DevelopmentChecks()
    {
        var game=GuildWeek.NewCampaign(142);
        var hero=game.Heroes[1];
        const Activity task=Activity.Restoration;
        const Ability stat=Ability.Wisdom;
        for (int slot=0;slot<28;slot++) game.Assign(hero.Id,slot,slot%4<3 ? task : Activity.Idle);
        for (int week=0;week<8;week++)
        {
            for (int i=0;i<28;i++) game.Step();
            var record=hero.Development[week];
            var ledger=game.Ledger.Where(e=>e.HeroId==hero.Id && e.Block/28==week && e.Activity==task).ToArray();
            Require(record.Week==week+1 && record.Sessions(task)==21 &&
                record.Drills(task)==ledger.Sum(e=>e.Drills) && record.Points(task)==ledger.Sum(e=>e.Skill),
                "Weekly training reflects actual work");
            Require(record.Score(stat)==(week==7 ? 16 : 15) && record.Rank(task)==hero.TrainedBonus(task),
                "Whole earned values only");
        }
        Require(hero.Milestones.Count(e=>e.Title.Contains("Wisdom"))==1 &&
            hero.Milestones.Any(e=>e.Title.Contains("Healing +1")), "Record ability and rank once");
        var bytes=game.Save();
        var projected=game.Forecast();
        projected.Step();
        Require(game.Save().SequenceEqual(bytes),"Forecast cannot write history");
        game=GuildWeek.Load(bytes);
        Require(game.Save().SequenceEqual(bytes) && game.Heroes[1].Development[0].Score(stat)==15,
            "Weekly history survives resuming");
        var trial=GuildWeek.DevCopy(game);
        Require(trial.ClearDevTraining() && trial.Heroes[1].Development.Count==1 &&
            trial.Heroes[1].Development[0].Rank(task)==0 && game.Save().SequenceEqual(bytes),
            "No stale weekly chart after clearing a test roster");

        game=GuildWeek.NewCampaign(39);
        hero=game.Heroes[0];
        Require(hero.LevelEntry(1).Block==0 && hero.LevelEntry(2)==null,"Tree starts with earned levels");
        while (hero.Level<3)
        {
            while (game.Injured(hero.Id)) game.Step();
            Require(game.Dispatch(game.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding),
                "Dispatch for class history");
            int before=hero.Level;
            game.EndDay();
            Require(hero.LevelEntry(before+1)==null,"No advance knowledge of the trip");
            while (game.OnQuest) game.Step();
            if (hero.Level>before)
            {
                var level=hero.LevelEntry(hero.Level);
                Require(level.Block==game.Block-1 && level.Detail.Contains($"Expedition {game.TripNumber} ") &&
                    level.Detail.Contains("Broken Wall") && level.Detail.Contains("XP") && hero.FeatEntry(hero.Level)==null,
                    "Level origin is a specific return, feat is still open");
            }
        }
        game.EndDay();
        int chosen=game.Block;
        var perk=game.PerkOffers(hero.Id)[0];
        Require(game.ChoosePerk(hero.Id,perk),"Choose delayed level 2 feat");
        hero=GuildWeek.Load(game.Save()).Heroes[0];
        Require(hero.FeatEntry(2).Block==chosen && hero.FeatEntry(2).Title==Perks.Name(perk) &&
            hero.LevelEntry(2).Block<chosen && hero.FeatEntry(3)==null,"Feat choice has its own date and branch");

        // Only the mentor assigned when the shift began can teach this lesson.
        game=GuildWeek.NewCampaign(37);
        for (int i=0;i<28;i++)
        {
            game.Assign("tara",i,Activity.Idle);
            game.Assign("iva",i,i%4==3 ? Activity.Idle : task);
        }
        for (int day=0;day<21;day++) game.EndDay();
        Require(game.AssignMentor("tara","iva"),"Pair a qualified teacher");
        game.Assign("tara",0,task);
        game.Speed=1;
        game.Advance(1);
        Require(game.AssignMentor("tara",""),"Change pairing during an active shift");
        var saved=GuildWeek.Load(game.Save());
        game.Step();
        saved.Step();
        Require(saved.Heroes[4].SkillFor(task)==13 && saved.Save().SequenceEqual(game.Save()),
            "A mid-session reload retains instruction until this shift ends");
    }
}
