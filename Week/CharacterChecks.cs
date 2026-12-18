using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void CharacterContinuity()
    {
        var game=new GuildWeek(39);
        Require(game.AssignMentor("mira","iva"),"Pair at home");
        bool linked=false, adapted=false, acted=false;
        for (int trip=0;trip<10;trip++)
        {
            while (game.Injured("milos")) game.Step();
            Require(game.Dispatch(game.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding),
                "Start character trip");
            game.EndDay();
            var original=game.Heroes.Select(h=>h.Chronicle.Count).ToArray();
            var trace=BattleTrace(game.Encounter);
            var trial=game.Forecast();
            while (trial.OnQuest) trial.Step();
            game=GuildWeek.Load(game.Save());
            Require(game.Heroes.Select(h=>h.Chronicle.Count).SequenceEqual(original) &&
                BattleTrace(game.Encounter)==trace,"Trip stories must wait until return");
            while (game.OnQuest) game.Step();
            foreach (var hero in game.Heroes)
            {
                if (hero.FriendId!="")
                {
                    var other=game.Heroes.Single(h=>h.Id==hero.FriendId);
                    Require(other.FriendId==hero.Id && other!=hero,"Reciprocal friend note");
                    linked=true;
                }
                var notes=hero.Chronicle;
                Require(notes.All(n=>n.Block<=game.Block && !n.Text.Contains("determination",StringComparison.OrdinalIgnoreCase)
                    && (n.OtherId=="" || game.Heroes.Any(h=>h.Id==n.OtherId && h!=hero))),"Dated, private, live links");
                Require(notes.Select(n=>n.Block).SequenceEqual(notes.Select(n=>n.Block).OrderBy(x=>x)),"Chronology");
                adapted |= notes.Any(n=>n.Text.Contains("repeated falls") && n.OtherId!="");
                if (game.PerkOffers(hero.Id).Count==3)
                    Require(game.ChoosePerk(hero.Id,game.PerkOffers(hero.Id)[0]),"Select at home");
            }
            foreach (var t in game.Encounter.Turns.Where(t=>t.PersonalChoice))
            {
                var h=game.Heroes[t.Actor];
                if (t.Reason.Contains("this time")) acted=true;
                Require(h.Chronicle.Any(n=>n.Block==game.Block-1 && n.Text.StartsWith(t.Reason)),
                    "Journal records a real personality choice");
            }
            var bytes=game.Save();
            game=GuildWeek.Load(bytes);
            Require(game.Save().SequenceEqual(bytes) && BattleTrace(game.Encounter)==trace,
                "Later perks and habits must not rewrite the battle report");
        }
        // The next mission may have no equally good positions. Vary the
        // opposing lineup without changing the returned heroes or their habits.
        var veterans=game.Heroes.Take(4).ToArray();
        for (int seed=1;!acted && seed<=64;seed++)
        {
            var battle=Battle.Resolve(veterans,new Priority[4],Stance.Balanced,Retreat.LastStanding,
                seed,Posting.SplitPatrol,Formation.Spread);
            acted=battle.Turns.Any(t=>t.PersonalChoice && t.Reason.Contains("this time"));
        }
        Require(linked && adapted && acted,$"Friendship {linked}, learned caution {adapted}, applied it {acted}");
    }
}
