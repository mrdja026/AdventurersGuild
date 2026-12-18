using System;
using System.Collections.Generic;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void PerkChecks()
    {
        var catalogue=(Perk[])Enum.GetValues(typeof(Perk));
        var g=new GuildWeek(0);
        Require(g.Heroes.All(h=>g.PerkOffers(h.Id).Count==0),"Perk before level 2");
        // Delay all four choices. Both older offers must remain unchanged
        // when a hero crosses the previous level ceiling before picking.
        bool personal=false;
        for (int trip=0;trip<50 && g.Heroes.Any(h=>h.Level<5);trip++)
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
        Require(personal && g.Heroes.All(h=>h.Level==5),"Level 5 journey and personality ties");
        for (int choice=0;choice<4;choice++)
        {
            var restored=GuildWeek.Load(g.Save());
            foreach (var h in g.Heroes)
            {
                var picks=g.PerkOffers(h.Id);
                Require(picks.Count==3 && picks.Distinct().Count()==3 && !picks.Intersect(h.Perks).Any() &&
                    picks.All(p=>Perks.Class(p)==h.Role && (choice>=2 || (int)p<30)) &&
                    picks.SequenceEqual(restored.PerkOffers(h.Id)),"Class offer or reload");
                if (h.Id=="milos" && choice<2)
                    Require(picks.SequenceEqual(choice==0 ? new[]{Perk.IronHide,Perk.Swordplay,Perk.Sentinel}
                        : new[]{Perk.LastStand,Perk.ShieldSpike,Perk.Sentinel}),"Original v5 offer changed");
                Require(!g.ChoosePerk(h.Id,catalogue.First(p=>!picks.Contains(p))),"Unoffered perk accepted");
                Require(g.ChoosePerk(h.Id,picks[0]) && !g.ChoosePerk(h.Id,picks[0]),"Perk eligibility");
                if (choice<3) Require(g.PerkOffers(h.Id).Intersect(picks).Any(),"Declined perks excluded");
            }
        }
        var saved=GuildWeek.Load(g.Save());
        foreach (var h in g.Heroes)
            Require(h.Perks.Count==4 && saved.PerkOffers(h.Id).Count==0 &&
                saved.Heroes.First(x=>x.Id==h.Id).Perks.SequenceEqual(h.Perks),"Four perks not retained");

        // Compare each perk against an otherwise identical hero. Prior picks
        // are mirrored before continuing to the next level's draw.
        var seen=new HashSet<Perk>();
        for (int seed=0;seed<20 && seen.Count<catalogue.Length;seed++)
        {
            var control=GuildWeek.DevRoster(DevPreset.Founders,seed,5);
            var trial=GuildWeek.DevRoster(DevPreset.Founders,seed,5);
            foreach (var h in control.Heroes)
            for (int choice=0;choice<4;choice++)
            {
                var p=control.PerkOffers(h.Id).OrderBy(k=>seen.Contains(k)).First();
                Require(trial.ChoosePerk(h.Id,p),"Learn comparison perk");
                var learned=trial.Heroes.First(hero=>hero.Id==h.Id);
                if (seen.Add(p)) Require(PerkChangedCombat(control,h,learned),"No combat effect for "+p);
                Require(control.ChoosePerk(h.Id,p),"Match control perk");
            }
        }
        Require(seen.Count==36 && seen.Count==catalogue.Length,"Class pool coverage");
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
