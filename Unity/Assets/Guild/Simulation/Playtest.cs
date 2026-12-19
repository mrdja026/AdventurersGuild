using System;
using System.Linq;

namespace Guild.Simulation
{
    public sealed partial class GuildWeek
    {
        // Stable IDs continue to select the miniature and its animation rig.
        // Names use their own stream so a new joke never changes a battle roll.
        int? castSeed;
        internal void RenameCast(int seed)
        {
            castSeed=seed;
            var dice=new BattleDice(seed ^ 0x172B);
            string[] names={
                "Fizzwick","Boggle","Nimblet","Grumble","Pipkin","Muffrax","Thimble","Wyrmlet",
                "Snorripe","Hexabel","Twiggle","Wobbin","Glimp","Pudding","Snoot","Bramble",
                "Wizzle","Crumpet","Fangwen","Pickle","Bumbles","Gobblin","Spork","Fumble",
                "Skaldor","Rumble","Moondip","Waffryn","Doompea","Puffin","Sootkin","Quibble"
            };
            int left=names.Length;
            string Next()
            {
                int index=dice.Roll(left)-1;
                string name=names[index];
                names[index]=names[--left];
                return name;
            }
            foreach (var h in heroes) h.Name=Next();
            candidates=Array.AsReadOnly(candidates.Select(c=>c.Named(Next())).ToArray());
        }

        public static GuildWeek NewCampaign(int seed, BalanceRules rules = null)
        {
            var game=new GuildWeek(seed,true);
            game.Migrate(rules ?? BalanceRules.Original);
            game.Copper=game.OpeningCopper=game.Rules["cash"];
            game.RenameCast(seed);
            return game;
        }

        public bool DevPromote(string id)
        {
            if (!IsPlaytest || OnQuest || Phase==TripPhase.Pending || !schedules.TryGetValue(id,out var s)) return false;
            var h=s.Hero;
            if (h.Level>=Prototype.MaxLevel) return false;
            h.GainExperience(Prototype.LevelThreshold(h.Level)-h.Experience);
            h.Note(Block,$"Level {h.Level} · {h.Role}","Promoted for this temporary trial.",h.Level);
            h.Charges=h.MaxCharges;
            return true;
        }

        // Repeat uses the real clock, fatigue, rest, mentors and payroll. Only
        // the selected hero's test orders change, and only for this interval.
        public bool DevAdvance(string id,int days,Activity subject=Activity.Idle)
        {
            if (!IsPlaytest || OnQuest || Phase==TripPhase.Pending || (days!=1 && days!=7)
                || !schedules.TryGetValue(id,out var s) ||
                (subject!=Activity.Idle && !Prototype.IsTraining(subject))) return false;
            for (int i=0;i<days*4;i++)
            {
                int slot=Block%BlocksPerWeek;
                var old=s.Plan[slot];
                if (subject!=Activity.Idle)
                    s.Plan[slot]=slot%4==3 ? Activity.Idle : subject;
                try { Step(); }
                finally { s.Plan[slot]=old; }
            }
            return true;
        }

        public bool DevBattle(Posting posting)
        {
            if (!IsPlaytest || !Enum.IsDefined(typeof(Posting),posting) || DispatchIssue(party)!="") return false;
            foreach (var id in party)
            {
                var offers=PerkOffers(id);
                while (offers.Count>0)
                {
                    if (!ChoosePerk(id,offers[0])) return false;
                    offers=PerkOffers(id);
                }
            }
            if (!Dispatch(party,Array.ConvertAll(party,Policy),PartyStance,PartyRetreat,posting,Formation)) return false;
            EndDay();
            // Reach the first initiative turn without spending any combat time.
            Speed=1;
            Advance(Prototype.RoadMs);
            return Phase==TripPhase.Fighting;
        }
    }

    public sealed partial class Candidate
    {
        internal Candidate Named(string name)
        {
            var report=(Candidate)MemberwiseClone();
            report.Name=name;
            return report;
        }
    }
}
