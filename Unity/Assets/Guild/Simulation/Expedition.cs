using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum TripPhase { Ready, Pending, Outbound, Fighting, Returning, Home }

    public static partial class Prototype
    {
        // G54 playtest. The board quotes an estimate, never the outcome of unseen dice.
        public const int QuestReward = 95, QuestBlocks = 15, TurnMs = 1550, LegacyTurnMs = 1250;
        public const int QuestGain = 6, QuestStrain = 5, RoadMs = BlockMs;
        public const int RecoveryDay = 4;
    }

    public sealed partial class GuildWeek
    {
        int noticeSeed, expeditionSeed, departure, arrival;
        bool projectedTrip;
        bool originalHexRules;
        string[] party;
        Hero[] snapshot;
        readonly IReadOnlyList<Hero>[] opponents=new IReadOnlyList<Hero>[3];
        readonly Dictionary<string, int> earnedXp=new Dictionary<string,int>();
        public bool LegacyTrip { get; private set; }
        public Posting Mission { get; private set; }
        public Formation Formation { get; private set; }
        public int QuestXp(string id) => earnedXp.TryGetValue(id,out var xp) ? xp : 0;
        public int Bounty(Posting mission) => Rules[mission==Posting.BrokenWall ? "wall" :
            mission==Posting.SplitPatrol ? "patrol" : "crossfire"];
        public int Estimate(Posting mission) => Prototype.ExpectedBlocks(mission);
        public IReadOnlyList<Hero> Company(Posting mission) =>
            opponents[(int)mission] ??= Array.AsReadOnly(Battle.Mercenaries(noticeSeed,mission,Rules));
        readonly Dictionary<string, Priority> policies = new Dictionary<string, Priority>();
        readonly Dictionary<string, int> healBy = new Dictionary<string, int>();
        readonly Dictionary<string, int> growth = new Dictionary<string, int>();

        public IReadOnlyList<string> Party { get; private set; }
        public IReadOnlyList<Hero> Mercenaries => LegacyTrip && Phase!=TripPhase.Home ?
            Array.AsReadOnly(Battle.Mercenaries(noticeSeed)) : Company(Mission);
        public Stance PartyStance { get; private set; }
        public Retreat PartyRetreat { get; private set; } = Retreat.LastStanding;
        public Priority Policy(string id) => policies.TryGetValue(id, out var p) ? p : Priority.Class;
        public int RecoveryBlocks(string id) => healBy.TryGetValue(id, out int date) ? Math.Max(0,date-Block) : 0;
        public bool Injured(string id) => RecoveryBlocks(id)>0;
        public int QuestGrowth(string id) => growth.TryGetValue(id,out int gain) ? gain : 0;
        public int QuestIncome { get; private set; }
        public int MissedShifts { get; private set; }
        public int TripNumber { get; private set; }
        public Battle Encounter { get; private set; }
        public int NextDepartureBlock => Block - Block%4 + 4;
        public int DepartureBlock => TripNumber==0 ? NextDepartureBlock : departure;
        public int HomeBlock => arrival;
        public bool OnQuest => TripNumber>0 && Block>=departure && Block<arrival;
        public bool Travelling(string id) => OnQuest && Array.IndexOf(party,id)>=0;
        int SinceDawn => (Block-departure)*Prototype.BlockMs + ElapsedMs;
        int CombatMs => SinceDawn - Prototype.RoadMs;
        int ActionMs => LegacyTrip ? Prototype.LegacyTurnMs : tripRules["turn"];
        int Duration => Encounter.Turns.Count*ActionMs;
        public TripPhase Phase => TripNumber==0 ? TripPhase.Ready :
            Block<departure ? TripPhase.Pending : Block>=arrival ? TripPhase.Home :
            projectedTrip || CombatMs<0 ? TripPhase.Outbound : CombatMs<Duration ? TripPhase.Fighting : TripPhase.Returning;
        public int TurnIndex => projectedTrip ? -1 : !OnQuest ? Encounter?.Turns.Count ?? -1 :
            CombatMs<0 ? -1 : Math.Min(Encounter.Turns.Count, CombatMs/ActionMs);
        public float TurnProgress => Phase==TripPhase.Fighting ? (CombatMs%ActionMs)/(float)ActionMs : 0;
        public int CompletedTurns => Math.Max(0,TurnIndex) + (TurnProgress>=.55f ? 1 : 0);
        public float JourneyProgress => Phase==TripPhase.Outbound ? SinceDawn/(float)Prototype.RoadMs :
            Phase==TripPhase.Returning ? (CombatMs-Duration)/(float)((arrival-departure)*Prototype.BlockMs-Prototype.RoadMs-Duration) : 0;

        void SetLineup(string[] ids)
        {
            party=ids;
            Party=Array.AsReadOnly(party);
        }

        public string DispatchIssue(string[] ids)
        {
            if (OnQuest || Phase==TripPhase.Pending) return "A company is already committed.";
            if (ids==null || ids.Length!=ActiveSlots) return "Choose four heroes.";
            for (int i=0;i<ids.Length;i++)
            {
                if (ids[i]==null || !schedules.TryGetValue(ids[i],out var s)) return "Choose a guild member.";
                if (Array.IndexOf(ids,ids[i])!=i) return "Choose four different heroes.";
                if (Injured(ids[i])) return s.Hero.Name+" is recovering.";
            }
            return "";
        }

        public bool Dispatch(string[] ids,Priority[] priorities,Stance stance,Retreat retreat,
            Posting mission=Posting.BrokenWall,Formation formation=Formation.ProtectCasters)
        {
            if (DispatchIssue(ids)!="" || priorities==null || priorities.Length!=ActiveSlots ||
                !Enum.IsDefined(typeof(Posting),mission) || !Enum.IsDefined(typeof(Formation),formation) ||
                !Enum.IsDefined(typeof(Stance),stance) || !Enum.IsDefined(typeof(Retreat),retreat) ||
                Array.Exists(priorities,p=>!Enum.IsDefined(typeof(Priority),p))) return false;
            SetLineup((string[])ids.Clone());
            for (int i=0;i<party.Length;i++) policies[party[i]]=priorities[i];
            LegacyTrip=false;
            originalHexRules=false;
            Mission=mission;
            Formation=formation;
            earnedXp.Clear();
            PartyStance=stance;
            PartyRetreat=retreat;
            tripRules=Rules;
            TripNumber++;
            departure=NextDepartureBlock;
            arrival=-1;
            expeditionSeed=noticeSeed;
            Encounter=null;
            snapshot=null;
            growth.Clear();
            QuestIncome=MissedShifts=0;
            return true;
        }

        // The clock owns all phase transitions. Snapshot after the last night shift
        // so a changed stat, skipped night or camp at home affects the real roll.
        void Depart()
        {
            if (projectedTrip) return;
            snapshot=Array.ConvertAll(party,id=>
            {
                var h=ScheduleFor(id).Hero;
                var scores=new int[6];
                for (int i=0;i<scores.Length;i++) scores[i]=h[(Ability)i].Score;
                var copy=new Hero(id,h.Name,h.Role,scores) { Fatigue=h.Fatigue, Level=h.Level, Charges=h.Charges };
                if (!LegacyTrip && !originalHexRules) h.CopyCombatTraits(copy);
                return copy;
            });
            ResolveJourney();
        }

        void ResolveJourney()
        {
            var orders=Array.ConvertAll(party,Policy);
            Encounter=LegacyTrip ? Battle.Resolve(snapshot,orders,PartyStance,PartyRetreat,expeditionSeed) :
                Battle.Resolve(snapshot,orders,PartyStance,PartyRetreat,expeditionSeed,Mission,Formation,originalHexRules,tripRules);
            // Finish the walk home on a shift boundary. Settlement precedes the new shifts.
            arrival=departure+(2*Prototype.RoadMs+Duration+Prototype.BlockMs-1)/Prototype.BlockMs;
        }

        void ReturnHome()
        {
            if (projectedTrip) return;
            QuestIncome=Encounter.Victory ? Bounty(Mission) : 0;
            Copper+=QuestIncome;
            ledger.Add(new Entry(Block,null,Activity.Expedition,false,QuestIncome,0,0,0,0));
            for (int i=0;i<party.Length;i++)
            {
                string id=party[i];
                var hero=ScheduleFor(id).Hero;
                if (!Encounter.Victory) healBy[id]=arrival+Prototype.RecoveryDay;
                hero.Fatigue=new Fatigue(hero.Fatigue.Body+Prototype.QuestStrain,hero.Fatigue.Mind+Prototype.QuestStrain);
                if (!LegacyTrip)
                {
                    hero.Charges=Encounter.Charges(i,Encounter.Turns.Count);
                    int award=Mission==Posting.BrokenWall ? Rules[Encounter.Victory ? "winXp" : "lossXp"] :
                        Prototype.ExperienceFor(Mission,Encounter.Victory);
                    int priorLevel=hero.Level;
                    hero.GainExperience(award);
                    if (!forecasting) RecordExpedition(hero,priorLevel,award);
                    earnedXp[id]=award;
                }
                // A meaningful attempt earns development once even on a loss.
                foreach (var turn in Encounter.Turns)
                    if (turn.Actor==i && !turn.MovementOnly)
                    {
                        var stat=hero[turn.Ability];
                        int before=stat.Score;
                        int gain=hero.GainAttribute(turn.Ability,Prototype.QuestGain);
                        if (!forecasting)
                            hero.WeekAt(Block).Update(hero,Block,turn.Ability,Activity.Expedition,0,0);
                        growth[id]=gain;
                        ledger.Add(new Entry(Block,hero,Activity.Expedition,false,0,gain,0,before,stat.Score)
                            { ExpeditionAbility=turn.Ability });
                        break;
                    }
            }
            if (!LegacyTrip && !originalHexRules)
            {
                if (!forecasting) RecordJourney();
                ExpeditionHabits();
            }
            noticeSeed=unchecked(expeditionSeed*1664525+1013904223);
            Array.Clear(opponents,0,opponents.Length);
        }

        // A forecast must not leak a future defeat via recovery blocks or roll
        // the battle during every weekly edit. Use only the public estimate until
        // the result is known. The homeward leg has a definite return date.
        void CopyJourney(GuildWeek copy)
        {
            copy.SetLineup((string[])party.Clone());
            copy.TripNumber=TripNumber;
            copy.LegacyTrip=LegacyTrip;
            copy.originalHexRules=originalHexRules;
            copy.perkSeed=perkSeed;
            copy.Formation=Formation;
            copy.Mission=Mission;
            copy.PartyStance=PartyStance;
            copy.PartyRetreat=PartyRetreat;
            copy.departure=departure;
            copy.arrival=arrival;
            copy.noticeSeed=noticeSeed;
            copy.expeditionSeed=expeditionSeed;
            if (Phase==TripPhase.Pending || Phase==TripPhase.Outbound || Phase==TripPhase.Fighting)
            {
                copy.projectedTrip=true;
                copy.arrival=Math.Max(Block+1,departure+Estimate(Mission));
            }
            else
            {
                copy.Encounter=Encounter;
                copy.snapshot=snapshot;
            }
            foreach (var p in policies) copy.policies.Add(p.Key,p.Value);
            foreach (var p in healBy) copy.healBy.Add(p.Key,p.Value);
        }
    }

    public sealed partial class Entry
    {
        public Ability ExpeditionAbility { get; internal set; }
    }
}
