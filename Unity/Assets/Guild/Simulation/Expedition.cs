using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum TripPhase { Ready, Pending, Outbound, Fighting, Returning, Home }

    public static partial class Prototype
    {
        // G54 playtest. The board quotes an estimate, never the outcome of unseen dice.
        public const int QuestReward = 95, QuestBlocks = 9, TurnMs = 1250;
        public const int QuestGain = 6, QuestStrain = 5, RoadMs = BlockMs;
        public const int RecoveryDay = 4;
    }

    public sealed partial class GuildWeek
    {
        int noticeSeed, expeditionSeed, departure, arrival;
        bool projectedTrip;
        string[] party;
        Hero[] snapshot;
        IReadOnlyList<Hero> opponents;
        readonly Dictionary<string, Priority> policies = new Dictionary<string, Priority>();
        readonly Dictionary<string, int> healBy = new Dictionary<string, int>();
        readonly Dictionary<string, int> growth = new Dictionary<string, int>();

        public IReadOnlyList<string> Party { get; private set; }
        public IReadOnlyList<Hero> Mercenaries => opponents ??= Array.AsReadOnly(Battle.Mercenaries(noticeSeed));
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
        int Duration => Encounter.Turns.Count*Prototype.TurnMs;
        public TripPhase Phase => TripNumber==0 ? TripPhase.Ready :
            Block<departure ? TripPhase.Pending : Block>=arrival ? TripPhase.Home :
            projectedTrip || CombatMs<0 ? TripPhase.Outbound : CombatMs<Duration ? TripPhase.Fighting : TripPhase.Returning;
        public int TurnIndex => projectedTrip ? -1 : !OnQuest ? Encounter?.Turns.Count ?? -1 :
            CombatMs<0 ? -1 : Math.Min(Encounter.Turns.Count, CombatMs/Prototype.TurnMs);
        public float TurnProgress => Phase==TripPhase.Fighting ? (CombatMs%Prototype.TurnMs)/(float)Prototype.TurnMs : 0;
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

        public bool Dispatch(string[] ids,Priority[] priorities,Stance stance,Retreat retreat)
        {
            if (DispatchIssue(ids)!="" || priorities==null || priorities.Length!=ActiveSlots ||
                !Enum.IsDefined(typeof(Stance),stance) || !Enum.IsDefined(typeof(Retreat),retreat) ||
                Array.Exists(priorities,p=>!Enum.IsDefined(typeof(Priority),p))) return false;
            SetLineup((string[])ids.Clone());
            for (int i=0;i<party.Length;i++) policies[party[i]]=priorities[i];
            PartyStance=stance;
            PartyRetreat=retreat;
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
                return new Hero(id,h.Name,h.Role,scores) { Fatigue=h.Fatigue };
            });
            ResolveJourney();
        }

        void ResolveJourney()
        {
            Encounter=Battle.Resolve(snapshot, Array.ConvertAll(party,Policy), PartyStance, PartyRetreat, expeditionSeed);
            // Finish the walk home on a shift boundary. Settlement precedes the new shifts.
            arrival=departure+(2*Prototype.RoadMs+Duration+Prototype.BlockMs-1)/Prototype.BlockMs;
        }

        void ReturnHome()
        {
            if (projectedTrip) return;
            QuestIncome=Encounter.Victory ? Prototype.QuestReward : 0;
            Copper+=QuestIncome;
            ledger.Add(new Entry(Block,null,Activity.Expedition,false,QuestIncome,0,0,0,0));
            for (int i=0;i<party.Length;i++)
            {
                string id=party[i];
                var hero=ScheduleFor(id).Hero;
                if (!Encounter.Victory) healBy[id]=arrival+Prototype.RecoveryDay;
                hero.Fatigue=new Fatigue(hero.Fatigue.Body+Prototype.QuestStrain,hero.Fatigue.Mind+Prototype.QuestStrain);
                // A meaningful attempt earns development once even on a loss.
                foreach (var turn in Encounter.Turns)
                    if (turn.Actor==i)
                    {
                        var stat=hero[turn.Ability];
                        int before=stat.Score;
                        int gain=stat.Gain(Prototype.QuestGain);
                        growth[id]=gain;
                        ledger.Add(new Entry(Block,hero,Activity.Expedition,false,0,gain,0,before,stat.Score)
                            { ExpeditionAbility=turn.Ability });
                        break;
                    }
            }
            noticeSeed=unchecked(expeditionSeed*1664525+1013904223);
            opponents=null;
        }

        // A forecast must not leak a future defeat via recovery blocks or roll
        // the battle during every weekly edit. Use only the public estimate until
        // the result is known. The homeward leg has a definite return date.
        void CopyJourney(GuildWeek copy)
        {
            copy.SetLineup((string[])party.Clone());
            copy.TripNumber=TripNumber;
            copy.PartyStance=PartyStance;
            copy.PartyRetreat=PartyRetreat;
            copy.departure=departure;
            copy.arrival=arrival;
            copy.noticeSeed=noticeSeed;
            copy.expeditionSeed=expeditionSeed;
            if (Phase==TripPhase.Pending || Phase==TripPhase.Outbound || Phase==TripPhase.Fighting)
            {
                copy.projectedTrip=true;
                copy.arrival=Math.Max(Block+1,departure+Prototype.QuestBlocks);
            }
            else copy.Encounter=Encounter;
            foreach (var p in policies) copy.policies.Add(p.Key,p.Value);
            foreach (var p in healBy) copy.healBy.Add(p.Key,p.Value);
        }
    }

    public sealed partial class Entry
    {
        public Ability ExpeditionAbility { get; internal set; }
    }
}
