using System;
using System.Collections.Generic;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void PerkChecks()
    {
        var seen=new HashSet<Perk>();
        var catalogue=(Perk[])Enum.GetValues(typeof(Perk));
        bool personal=false;
        for (int seed=0;seed<20 && seen.Count<catalogue.Length;seed++)
        {
            var g=new GuildWeek(seed);
            Require(g.Heroes.All(h=>g.PerkOffers(h.Id).Count==0),"Perk before level 2");
            // Accumulate both choices before opening the book. Use actual
            // expeditions so this tests the packaged public API too.
            for (int trip=0;trip<16 && g.Heroes.Any(h=>h.Level<3);trip++)
            {
                while (g.Heroes.Any(h=>g.Injured(h.Id))) g.Step();
                var ids=g.Heroes.OrderBy(h=>h.Experience).Take(4).Select(h=>h.Id).ToArray();
                Require(g.Dispatch(ids,new Priority[4],Stance.Balanced,Retreat.Never,Posting.Crossfire),
                    "Perk training trip");
                g.EndDay();
                Require(g.OnQuest && ids.All(id=>g.PerkOffers(id).Count==0),"Picks available while travelling");
                personal|=g.Encounter.Turns.Any(t=>t.PersonalChoice && t.Actor<4 && !t.Healing && !t.MovementOnly);
                while (g.OnQuest) g.Step();
            }
            g.EndDay();
            var bytes=g.Save();
            foreach (var h in g.Heroes)
            {
                var picks=g.PerkOffers(h.Id);
                Require(h.Level==3 && picks.Count==3 && picks.Distinct().Count()==3 &&
                    picks.All(p=>Perks.Class(p)==h.Role) &&
                    picks.SequenceEqual(GuildWeek.Load(bytes).PerkOffers(h.Id)),"Class offer or reload");
                Require(!g.ChoosePerk(h.Id,catalogue.First(p=>!picks.Contains(p))),"Unoffered perk accepted");
                foreach (var p in picks)
                {
                    if (!seen.Add(p)) continue;
                    var trial=GuildWeek.Load(bytes);
                    Require(trial.ChoosePerk(h.Id,p) && !trial.ChoosePerk(h.Id,p),"Perk eligibility");
                    var second=trial.PerkOffers(h.Id);
                    Require(second.Count==3 && second.Distinct().Count()==3 && !second.Contains(p) &&
                        second.All(k=>Perks.Class(k)==h.Role) && second.Intersect(picks).Any(),
                        "Owned or declined perk filtering");
                    var learned=trial.Heroes.First(hero=>hero.Id==h.Id);
                    Require(PerkChangedCombat(g,h,learned),"No combat effect for "+p);
                    Require(trial.ChoosePerk(h.Id,second[0]) && trial.PerkOffers(h.Id).Count==0 &&
                        GuildWeek.Load(trial.Save()).Heroes.First(hero=>hero.Id==h.Id).Perks.SequenceEqual(new[]{p,second[0]}),
                        "Second perk not retained");
                }
            }
        }
        Require(seen.Count==catalogue.Length && personal,"Class pool coverage and personality ties");
    }

    static bool PerkChangedCombat(GuildWeek g,Hero original,Hero learned)
    {
        var party=g.Heroes.Where(h=>h!=original).Take(3).Append(original).ToArray();
        Battle Fight(Hero member,int seed)
        {
            party[3]=member;
            return Battle.Resolve(party,new Priority[4],Stance.Balanced,Retreat.Never,
                seed,Posting.Crossfire,Formation.ProtectCasters);
        }
        for (int seed=0;seed<256;seed++)
        {
            var a=Fight(original,seed);
            var b=Fight(learned,seed);
            if (a.Units[3].Armor!=b.Units[3].Armor || a.Units[3].MaxHp!=b.Units[3].MaxHp ||
                BattleTrace(a)!=BattleTrace(b)) return true;
        }
        return false;
    }
}
