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
        HexEncounters();
        AdvancedEncounters();
    }

    static void AdvancedEncounters()
    {
        foreach (Role role in Enum.GetValues(typeof(Role)))
        {
            var skills=Battle.Skills(role);
            Require(skills.Count==7 && skills.Skip(2).Select(s=>s.Level).SequenceEqual(new[]{1,2,3,4,5}) &&
                skills.Select(s=>s.Name).Distinct().Count()==7,"Automatic class catalogue "+role);
        }
        for (int level=4;level<=5;level++)
        {
            var roster=GuildWeek.DevRoster(DevPreset.Standard,0,level).Heroes;
            var used=new bool[roster.Count];
            for (int seed=0;seed<48;seed++)
            {
                var party=Enumerable.Range(0,4).Select(i=>roster[(i+seed)%6]).ToArray();
                var battle=Battle.Resolve(party,new Priority[4],Stance.Balanced,Retreat.Never,
                    seed,Posting.Crossfire,Formation.ProtectCasters);
                for (int n=0;n<battle.Turns.Count;n++)
                {
                    var t=battle.Turns[n];
                    var u=battle.Units[t.Actor];
                    if (t.MovementOnly) continue;
                    var skill=Battle.Skills(u.Role).Single(s=>s.Name==t.Action);
                    Require(skill.Level<=u.Level && skill.Cost==t.Cost && battle.Charges(t.Actor,n+1)>=0,
                        "Advanced power eligibility or cost");
                    if (!t.Healing)
                        Require(t.Proficiency==(u.Level>=5 ? 3 : 2) &&
                            t.Total==t.Die+t.Modifier+t.Proficiency+t.Morale+t.Fatigue+t.StanceBonus,
                            "Advanced attack proficiency");
                    if (skill.Level!=level) continue;
                    Require(t.Cost==(level==4 ? 2 : 3) && t.Healing==(u.Role==Role.Cleric) &&
                        t.SelfWard==(u.Role!=Role.Cleric && u.Role!=Role.Ranger),"Power type or self ward");
                    bool burst=level==5 || (u.Role!=Role.Ranger && u.Role!=Role.Rogue);
                    Require((t.Area.Count>0)==burst,"Advanced area footprint");
                    if (t.Hit) used[(int)u.Role]=true;
                }
            }
            Require(used.All(x=>x),"Missing successful class power at level "+level);
        }
    }

    static void HexEncounters()
    {
        var roster=new GuildWeek().Heroes;
        bool aid=false, magic=false, burst=false, covered=false, moved=false;
        foreach (Posting mission in Enum.GetValues(typeof(Posting)))
        foreach (Formation formation in Enum.GetValues(typeof(Formation)))
        for (int seed=0; seed<12; seed++)
        {
            var party=Enumerable.Range(0,4).Select(i=>roster[(i+seed)%6]).ToArray();
            var b=Battle.Resolve(party,new Priority[4],Stance.Balanced,Retreat.LastStanding,seed,mission,formation);
            var preview=Battle.Mercenaries(seed,mission);
            Require(b.IsHex && b.Mission==mission && b.Units.Count==7+(int)mission &&
                b.Units.Skip(4).Select(u=>(u.Name,u.Level,u.Role)).SequenceEqual(preview.Select(h=>(h.Name,h.Level,h.Role))),
                "The signed notice must fix the opposing band");
            var cells=Enumerable.Range(0,b.Units.Count).Select(i=>b.Position(i,0)).ToArray();
            var saved=new bool[cells.Length];
            Require(cells.Distinct().Count()==cells.Length,"Deployment overlap");
            for (int n=0; n<b.Turns.Count; n++)
            {
                var t=b.Turns[n];
                int actor=t.Actor, target=t.Target;
                var unit=b.Units[actor];
                var destination=t.Path.Last();
                Require(t.Path.First()==cells[actor] && destination==b.Position(actor,n+1) &&
                    t.Path.Count<=(unit.Role==Role.Rogue ? 4 : 3),"Illegal move length");
                for (int k=0;k<t.Path.Count;k++)
                {
                    var tile=t.Path[k];
                    Require(Math.Abs(tile.R)<=3 && Math.Abs(tile.Q*2+tile.R)<=10 &&
                        !b.Cover.Contains(tile) && !b.Rocks.Contains(tile) &&
                        (k==0 || t.Path[k-1].Distance(tile)==1 && !cells.Contains(tile)),"Blocked or non-adjacent path");
                }
                moved|=destination!=cells[actor];
                cells[actor]=destination;
                Require(t.Reason.Length>0 && t.Reason.Length<=52 && t.Breakdown.Length<=87,"Journal row");
                Require(b.Charges(actor,n+1)>=0 && b.Charges(actor,n)-b.Charges(actor,n+1)==t.Cost,
                    "Resource charged twice or overspent");
                if (t.MovementOnly) continue;
                Require(Battle.Skills(unit.Role).Any(s=>s.Name==t.Action && s.Level<=unit.Level && s.Cost==t.Cost),
                    "Unlearned action or wrong resource cost");
                int reach=t.Action=="First aid" ? 1 : unit.Role switch
                {
                    Role.Wizard or Role.Cleric=>4, Role.Ranger=>5, _=>1
                };
                int d=destination.Distance(cells[target]);
                Require(d<=reach && b.Hp(actor,n)>0,"Illegal target range or actor");
                foreach (var rock in b.Rocks)
                for (int step=1;step<d;step++)
                {
                    // A center-line shot must never pass through a rock.
                    Require(destination.Q*(d-step)+cells[target].Q*step!=rock.Q*d ||
                        destination.R*(d-step)+cells[target].R*step!=rock.R*d,"Solid rock ignored");
                }
                Require(t.Area.All(tile=>tile.Distance(cells[target])<=1 || tile.Distance(destination)<=1),
                    "Spell area missed its anchor");
                burst|=t.Area.Count>0;
                if (d>1 && !t.Healing && b.Cover.Any(tile=>tile.Distance(cells[target])==1))
                {
                    Require(t.Armor>b.Units[target].Armor,"Cover did not protect target");
                    covered=true;
                }
                if (!t.Rescue) { Require(b.Hp(target,n)>0,"Target out of fight"); continue; }
                Require(!saved[target] && b.Downed(target,n) && t.Healing && b.Hp(target,n)==0 &&
                    b.Hp(target,n+1)>0 && !b.Downed(target,n+1),"Missed rescue window or repeated rescue");
                saved[target]=true;
                aid|=t.Action=="First aid";
                magic|=t.Cost>0;
            }
        }
        Require(aid && magic && burst && covered && moved,"Insufficient hex encounter coverage");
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
