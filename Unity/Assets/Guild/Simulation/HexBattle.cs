using System;
using System.Linq;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public sealed partial class BattleTurn
    {
        public bool MovementOnly { get; }
        public string Reason { get; } = "";
        public int Cost { get; }
        public bool Rescue { get; }
        public bool PersonalChoice { get; internal set; }
        public bool SelfWard { get; internal set; }
        public IReadOnlyList<Hex> Path { get; } = Array.Empty<Hex>();
        public IReadOnlyList<Hex> Area { get; } = Array.Empty<Hex>();
        internal int RescueWindow { get; set; }

        internal BattleTurn(int round, int actor, int target, Combatant[] units, int hp,
            bool healed, bool rallied, int edge, int defense, BattleDice dice, SkillInfo skill,
            string reason, Hex[] path, Hex[] area, bool brace, int power)
            : this(round,actor,target,units,hp,healed,rallied,edge,false,dice,
                defense,power,healed && skill.Cost==0,brace)
        {
            MovementOnly=brace;
            Rescue=healed && hp==0;
            Cost=skill.Cost;
            Action=brace ? "Brace" : skill.Name;
            Reason=reason;
            Path=Array.AsReadOnly(path);
            if (area!=null) Area=Array.AsReadOnly(area);
        }
    }

    public sealed partial class Battle
    {
        private Hex[] initial;
        public bool IsHex => initial!=null;
        public Posting Mission { get; private set; }
        public IReadOnlyList<Hex> Cover => IsHex ? HexField.For(Mission).Cover : Array.Empty<Hex>();
        public IReadOnlyList<Hex> Rocks => IsHex ? HexField.For(Mission).Rocks : Array.Empty<Hex>();
        public static IReadOnlyList<SkillInfo> Skills(Role role) => Prototype.Kits[(int)role];

        public Hex Position(int index, int completedTurns)
        {
            if (!IsHex) return default;
            for (int i=Math.Min(completedTurns,Turns.Count)-1; i>=0; i--)
            {
                var turn=Turns[i];
                if (turn.Actor==index) return turn.Path[turn.Path.Count-1];
            }
            return initial[index];
        }

        public int Charges(int index, int completedTurns)
        {
            int charges=Units[index].Charges;
            for (int i=0; i<Math.Min(completedTurns,Turns.Count); i++)
                if (Turns[i].Actor==index) charges-=Turns[i].Cost;
            return charges;
        }

        public bool Downed(int index,int completedTurns) => completedTurns>0 && completedTurns<Turns.Count &&
            (Turns[completedTurns-1].RescueWindow & (1<<index))!=0;

        public static Hero[] Mercenaries(int seed, Posting mission, BalanceRules rules=null)
        {
            var dice=new BattleDice(seed ^ ((int)mission<<21));
            var roster=Prototype.Roster();
            var names=new List<string>(Names);
            var band=new Hero[3+(int)mission];
            for (int i=0; i<band.Length; i++)
            {
                var template=roster[dice.Roll(roster.Length)-1];
                var stats=new int[6];
                for (int j=0;j<stats.Length;j++) stats[j]=template[(Ability)j].Score;
                int name=dice.Roll(names.Count)-1;
                var foe=new Hero("merc"+i,names[name],template.Role,stats);
                names.RemoveAt(name);
                foe.Level=mission==Posting.BrokenWall && i==1 && rules!=null
                    ? rules["enemy"] : Prototype.MercenaryLevel(i);
                foe.Charges=foe.MaxCharges;
                while (foe.ownedPerks.Count<foe.Level-1) foe.ownedPerks.Add(Perks.Draw(foe,seed)[0]);
                band[i]=foe;
            }
            return band;
        }

        public static Battle Resolve(Hero[] party,Priority[] priorities,Stance stance,Retreat retreat,
            int seed,Posting mission,Formation formation)
            => Resolve(party,priorities,stance,retreat,seed,mission,formation,false);

        public static Battle Resolve(Hero[] party,Priority[] priorities,Stance stance,Retreat retreat,
            int seed,Posting mission,Formation formation,bool legacyHex,BalanceRules rules=null)
        {
            if (party==null || party.Length!=4 || priorities==null || priorities.Length!=4)
                throw new ArgumentException("Expected four heroes and their priorities.");
            return new Skirmish(party,priorities,stance,seed,mission,formation,legacyHex,rules).Fight(retreat);
        }

        sealed class Skirmish
        {
            readonly Posting mission;
            readonly bool legacy;
            readonly Priority[] priorities;
            readonly HexField map;
            readonly BattleDice dice;
            readonly Combatant[] units;
            readonly List<BattleTurn> turns=new List<BattleTurn>();
            readonly Hex[] start;
            readonly int[] order, pos, hp, charges, saveUntil, ward, owner;
            readonly bool[] rescued, pinned, hindered;
            readonly int[] frontier, distance, previous;
            int tick, round, actor, reachable;
            int activeGuild=4, activeMercs;

            public Skirmish(Hero[] party,Priority[] priorities,Stance stance,int seed,Posting mission,Formation formation,bool legacy,BalanceRules rules)
            {
                this.mission=mission;
                this.legacy=legacy;
                this.priorities=priorities;
                map=HexField.For(mission);
                dice=new BattleDice(seed ^ 0x57B14831);
                var foes=Mercenaries(seed,mission,rules);
                activeMercs=foes.Length;
                int n=4+foes.Length;
                units=new Combatant[n];
                start=new Hex[n];
                order=new int[n]; pos=new int[n]; hp=new int[n]; charges=new int[n];
                saveUntil=new int[n]; ward=new int[n];
                rescued=new bool[n]; pinned=new bool[n]; hindered=new bool[n];
                owner=new int[map.Tiles.Length];
                frontier=new int[owner.Length]; previous=new int[owner.Length]; distance=new int[owner.Length];
                for (int i=0;i<n;i++)
                {
                    var unit=units[i]=new Combatant(i<4 ? party[i] : foes[i-4],
                        i<4 ? stance : Stance.Balanced,dice.Roll(20),legacy);
                    hp[i]=unit.MaxHp;
                    charges[i]=unit.Charges;
                    order[i]=i;
                }
                Deploy(formation);
                Array.Sort(order,(a,b) =>
                {
                    int diff=units[b].Initiative-units[a].Initiative;
                    if (diff!=0) return diff;
                    diff=units[a].InitiativeDie-units[b].InitiativeDie;
                    return diff!=0 ? diff : a-b;
                });
            }

            static int Rank(Role role) => role switch {
                Role.Fighter=>0, Role.Barbarian=>1, Role.Rogue=>2, Role.Cleric=>3, Role.Ranger=>4, _=>5
            };

            void Deploy(Formation formation)
            {
                var guild=formation switch {
                    Formation.ShieldWall=>new[]{new Hex(-2,0),new Hex(-1,-2),new Hex(-3,2),new Hex(-3,0)},
                    Formation.Spread=>new[]{new Hex(-2,0),new Hex(-1,-3),new Hex(-5,3),new Hex(-4,0)},
                    _=>new[]{new Hex(-2,0),new Hex(-3,0),new Hex(-3,-1),new Hex(-4,1)}
                };
                var band=mission switch {
                    Posting.Crossfire=>new[]{new Hex(0,-3),new Hex(4,-2),new Hex(5,0),new Hex(4,2),new Hex(3,3)},
                    Posting.SplitPatrol=>new[]{new Hex(2,-2),new Hex(2,2),new Hex(4,-2),new Hex(3,2)},
                    _=>new[]{new Hex(2,0),new Hex(4,-3),new Hex(2,2)}
                };
                // Have the front line claim available places first. A blocked
                // preference takes the nearest open tile on its own approach.
                int home=0, away=0;
                for (int rank=0; rank<6; rank++)
                for (int i=0; i<units.Length; i++)
                {
                    if (Rank(units[i].Role)!=rank) continue;
                    Hex preference=i<4 ? guild[home++] : band[away++];
                    int best=int.MaxValue;
                    for (int j=0;j<map.Tiles.Length;j++)
                    {
                        int diff=preference.Distance(map.Tiles[j]);
                        if (owner[j]!=0 || diff>=best) continue;
                        best=diff;
                        pos[i]=j;
                    }
                    owner[pos[i]]=i+1;
                    start[i]=map.Tiles[pos[i]];
                }
            }

            bool Friend(int i) => (actor<4)==(i<4);
            bool Reach(int from, int target, int range) => map.Distance[from,pos[target]]<=range && map.Sight[from,pos[target]];

            // A breadth-first frontier holds every legal endpoint and a shortest
            // path back. A defender ends a rush through its zone of control.
            void Explore()
            {
                int origin=pos[actor];
                int speed=pinned[actor] ? 0 : units[actor].Role==Role.Rogue ? Prototype.RogueSteps : Prototype.Steps;
                pinned[actor]=false;
                for (int j=0;j<distance.Length;j++) distance[j]=-1;
                frontier[0]=origin;
                distance[origin]=0;
                reachable=1;
                for (int i=0;i<reachable;i++)
                {
                    int here=frontier[i];
                    if (distance[here]>=speed) break;
                    if (i!=0 && Guarded(here)) continue;
                    foreach (int next in map.Neighbors[here])
                    {
                        if (owner[next]!=0 || distance[next]>=0) continue;
                        previous[next]=here;
                        distance[next]=distance[here]+1;
                        frontier[reachable++]=next;
                    }
                }
            }

            bool Guarded(int cell)
            {
                foreach (var tile in map.Neighbors[cell])
                {
                    int n=owner[tile]-1;
                    if (n>=0 && hp[n]>0 && !Friend(n) && (units[n].Role==Role.Fighter || ward[n]>0)) return true;
                }
                return false;
            }

            // When there is no legal shot or attack this turn, extend the
            // frontier to find a route around terrain, walking only its
            // reachable prefix. Greedy distance alone can stall at a wall.
            int Approach(int range)
            {
                if (reachable==1) return pos[actor];
                int count=reachable;
                for (int i=0; i<count; i++)
                {
                    int tile=frontier[i];
                    if (i>=reachable)
                    {
                        for (int j=0; j<units.Length; j++)
                        {
                            if (Friend(j) || hp[j]==0 || !Reach(tile,j,range)) continue;
                            while (Array.IndexOf(frontier,tile,0,reachable)<0) tile=previous[tile];
                            return tile;
                        }
                    }
                    foreach (int next in map.Neighbors[tile])
                    {
                        if (owner[next]!=0 || distance[next]>=0) continue;
                        previous[next]=tile;
                        distance[next]=distance[tile]+1;
                        frontier[count++]=next;
                    }
                }
                return pos[actor];
            }

            Hex[] Move(int end)
            {
                var path=new Hex[distance[end]+1];
                int cell=end;
                for (int i=path.Length-1; i>=0; i--)
                {
                    path[i]=map.Tiles[cell];
                    cell=previous[cell];
                }
                owner[pos[actor]]=0;
                owner[end]=actor+1;
                pos[actor]=end;
                return path;
            }

            // Personality can only break an exact tie between attacking positions
            // against the same foe. Neither target priorities nor rescues change.
            int CompanyDistance(int tile,bool healerOnly=false)
            {
                int nearest=int.MaxValue;
                for (int i=0;i<4;i++)
                {
                    if (i==actor || hp[i]<=0) continue;
                    if (healerOnly && (units[i].Role!=Role.Cleric || charges[i]==0)) continue;
                    nearest=Math.Min(nearest,map.Distance[tile,pos[i]]);
                }
                return nearest;
            }

            // A standing policy biases target choice. Rescue takes precedence
            // while the patient still has a seat in this initiative cycle.
            (int target,int end,bool heal,string choice) Plan()
            {
                string choice=null;
                var unit=units[actor];
                int range=Prototype.Range(unit.Role);
                bool medic=unit.Role==Role.Cleric && charges[actor]>0;
                var policy=actor<4 ? priorities[actor] : Priority.Class;
                bool hunt=policy==Priority.Casters ||
                    policy==Priority.Class && (unit.Role==Role.Rogue || unit.Role==Role.Ranger);
                int best=int.MinValue, end=pos[actor], target=-1;
                for (int j=0; j<units.Length; j++)
                {
                    bool ally=Friend(j);
                    if (ally)
                    {
                        if (hp[j]==0 && saveUntil[j]<tick) continue;
                        if (hp[j]>0 && (!medic || hp[j]*2>units[j].MaxHp)) continue;
                    }
                    else if (hp[j]==0) continue;
                    int reach=ally ? medic ? Prototype.SpellReach : 1 : range;
                    int value=ally ? hp[j]==0 ? 300 : 160 : 100-hp[j]+(hunt && units[j].Mental ? 22 : 0);
                    for (int k=0;k<reachable;k++)
                    {
                        int tile=frontier[k];
                        int d=j==actor ? 0 : map.Distance[tile,pos[j]];
                        if (d>reach || !map.Sight[tile,pos[j]]) continue;
                        int score=value-distance[tile];
                        if (range>1)
                        {
                            if (map.Sheltered[tile]) score+=4;
                            if (d==1 && !ally) score-=4;
                        }
                        if (score<best) continue;
                        if (score==best)
                        {
                            if (legacy || actor>=4 || ally || target!=j) continue;
                            int before=CompanyDistance(end), after=CompanyDistance(tile);
                            if (unit.Watchful && before==after)
                            {
                                before=CompanyDistance(end,true);
                                after=CompanyDistance(tile,true);
                            }
                            bool venture=unit.Bold && !unit.Watchful;
                            if (venture ? after<=before : after>=before) continue;
                            choice=venture ? "Broke from the group to strike" :
                                unit.Watchful ? "Kept closer to help this time" : "Stayed near a companion";
                        }
                        else choice=null;
                        target=j;
                        best=score;
                        end=tile;
                    }
                }
                return target<0 ? (-1,Approach(range),false,null) : (target,end,Friend(target),choice);
            }

            bool Nearby(int source,int target)
            {
                for (int j=0;j<units.Length;j++)
                    if (j!=source && hp[j]>0 && (source<4)==(j<4) && Reach(pos[target],j,1)) return true;
                return false;
            }

            int Choose(int target, bool heal, bool flank)
            {
                var unit=units[actor];
                if (heal && (unit.Role!=Role.Cleric || charges[actor]==0)) return 1;
                if (charges[actor]==0 || (!heal && unit.Role==Role.Cleric)) return 0;
                if (!heal && hp[target]<=unit.Modifier+1) return 0;
                // Reserve the costliest power for a fresh foe, a cluster,
                // or a patient who needs urgent help.
                if (unit.Level>=5 && charges[actor]>=Prototype.FifthCost &&
                    (heal || hp[target]*2>units[target].MaxHp || Nearby(target,target))) return 6;
                if (unit.Level>=4 && charges[actor]>=Prototype.FourthCost) return 5;
                if (unit.Level>=3 && charges[actor]>=2) return 4;
                if (unit.Level>=2) return 3;
                if (unit.Role==Role.Rogue && !flank) return 0;
                return 2;
            }

            Hex[] Footprint(int target)
            {
                var area=new List<Hex>{map.Tiles[pos[target]]};
                foreach (int tile in map.Neighbors[pos[target]])
                    if (map.Sight[pos[actor],tile]) area.Add(map.Tiles[tile]);
                return area.ToArray();
            }

            void Act()
            {
                ward[actor]=0;
                Explore();
                var (target,end,heal,choice)=Plan();
                bool brace=target<0;
                if (brace) target=actor;
                Hex[] path=Move(end);
                var unit=units[actor];
                var role=unit.Role;
                bool flank=role==Role.Rogue && !brace && !heal && Nearby(actor,target);
                int skillIndex=brace ? 0 : Choose(target,heal,flank);
                var skill=Skills(role)[skillIndex];
                int power=skill.Level switch
                {
                    5=>Prototype.FifthPower, 4=>Prototype.FourthPower,
                    3=>Prototype.MasterDamage, 2=>Prototype.VeteranDamage, _=>0
                };
                if (!brace)
                    foreach (var perk in unit.Talents)
                        power+=Perks.Power(perk,heal,hp[target]==0,skill.Cost>0,flank,map.Distance[end,pos[target]],
                            hp[actor]*2<=unit.MaxHp,hp[target]*2<=units[target].MaxHp);
                bool burst=role switch
                {
                    Role.Rogue=>skill.Level==5,
                    Role.Ranger=>skill.Level==3 || skill.Level==5,
                    Role.Barbarian=>skill.Level>=3,
                    _=>skill.Level>=2
                };
                bool shelter=map.Sheltered[pos[target]] && map.Distance[end,pos[target]]>1;
                int defense=ward[target]+(shelter ? Prototype.CoverAc : 0);
                int edge=flank || skill.Level>=3 && role==Role.Rogue || skill.Level==5 && role==Role.Wizard ||
                    skillIndex>=2 && (role==Role.Ranger || role==Role.Barbarian) ? 1 : 0;
                if (!heal && !brace && hindered[actor]) { edge--; hindered[actor]=false; }
                bool rallied=actor<4 ? activeGuild>2 : activeMercs*2>units.Length-4;
                string reason=brace ? "Close the gap and guard the lane" :
                    hp[target]==0 ? "Save an ally before the window closes" :
                    heal ? "Protect a wounded companion" :
                    flank ? "An ally opens a flank" :
                    shelter ? "Target behind cover" :
                    ward[target]>0 ? "Challenge a guarded foe" :
                    skillIndex>=3 ? "Break the enemy line" :
                    units[target].Mental ? "Threaten the spellcaster" :
                    skillIndex==2 ? "Press the attack" : "Strike a reachable foe";
                var action=new BattleTurn(round,actor,target,units,hp[target],heal,rallied,edge,defense,dice,
                    skill,choice ?? reason,path,burst ? Footprint(role==Role.Fighter ? actor : target) : null,brace,power)
                    { PersonalChoice=choice!=null };
                turns.Add(action);
                charges[actor]-=action.Cost;
                if (brace) { ward[actor]=Prototype.BraceAc; return; }
                if (role==Role.Fighter && skillIndex>=2)
                {
                    action.SelfWard=true;
                    ward[actor]=Prototype.GuardAc+(unit.Has(Perk.Sentinel) ? Prototype.PerkWard : 0)
                        +(skill.Level>=4 ? Prototype.FortifiedAc : 0);
                    if (burst)
                        for (int i=0;i<units.Length;i++)
                            if (Friend(i) && Reach(end,i,1)) ward[i]=ward[actor];
                }
                if (skill.Level>=4 && (role==Role.Wizard || role==Role.Rogue || role==Role.Barbarian))
                {
                    action.SelfWard=true;
                    ward[actor]=Prototype.WardAc;
                }
                if (action.Rescue)
                {
                    rescued[target]=true;
                    saveUntil[target]=0;
                    if (target<4) activeGuild++; else activeMercs++;
                }
                hp[target]=action.Remaining;
                if (action.Hit && hp[target]==0)
                {
                    if (target<4) activeGuild--; else activeMercs--;
                    if (!rescued[target]) saveUntil[target]=tick+units.Length-1;
                }
                if (!action.Hit) return;
                for (int i=0;i<units.Length;i++)
                {
                    if (hp[i]==0) continue;
                    if (burst && role!=Role.Fighter ? !action.Area.Contains(map.Tiles[pos[i]]) : i!=target) continue;
                    if (Friend(i))
                    {
                        if (burst && role==Role.Cleric)
                        {
                            ward[i]=Prototype.WardAc+(unit.Has(Perk.Shelter) ? Prototype.PerkWard : 0)
                                +(skill.Level==5 ? Prototype.FortifiedAc : 0);
                            if (skill.Level>=4) pinned[i]=hindered[i]=false;
                        }
                    }
                    else
                    {
                        if (role==Role.Wizard && skillIndex>=2 || role==Role.Ranger && skill.Level>=4 ||
                            skill.Level==5) hindered[i]=true;
                        if (skillIndex>=3) pinned[i]=true;
                    }
                }
            }

            public Battle Fight(Retreat rule)
            {
                Battle Finish(bool retreat) => new Battle(units,turns,order,activeMercs==0,retreat)
                    { Mission=mission, initial=start };
                for (round=1;round<=Prototype.HexRounds;round++)
                foreach (int next in order)
                {
                    tick++;
                    if (hp[next]<=0) continue;
                    actor=next;
                    Act();
                    if (activeGuild==0 || activeMercs==0) return Finish(false);
                    int pending=0;
                    for (int i=0;i<units.Length;i++) if (saveUntil[i]>tick) pending|=1<<i;
                    turns[turns.Count-1].RescueWindow=pending;
                    if ((pending & 15)==0 && (rule==Retreat.HalfDown && activeGuild<=2 ||
                        rule==Retreat.LastStanding && activeGuild==1)) return Finish(true);
                }
                return Finish(false);
            }
        }
    }
}
