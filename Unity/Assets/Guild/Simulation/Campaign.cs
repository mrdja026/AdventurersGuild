using System;
using System.IO;
using System.Security.Cryptography;

namespace Guild.Simulation
{
    // Local prototype format. The fixed roster is recreated from the same
    // fixture, then mutable state is restored without replaying any rewards.
    public sealed partial class GuildWeek
    {
        const int SaveVersion = 8;
        const int LegacyPointsPerRank = 100;

        public byte[] Save()
        {
            if (IsPlaytest || forecasting)
                throw new InvalidOperationException("Only a live campaign can be saved.");
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write("Riverside");
            bool tuned=Rules.Encode()!=BalanceRules.Original.Encode() ||
                tripRules.Encode()!=BalanceRules.Original.Encode() || OpeningCopper!=Prototype.StartingCopper;
            w.Write(tuned ? SaveVersion : 7);
            if (tuned)
            {
                w.Write(Rules.Encode());
                w.Write(tripRules.Encode());
                w.Write(OpeningCopper);
            }
            w.Write(StandardStart);
            w.Write(castSeed.HasValue);
            if (castSeed.HasValue) w.Write(castSeed.Value);
            w.Write(Block);
            w.Write(ElapsedMs);
            w.Write(Copper);
            w.Write(gateAttempted);
            w.Write(Scout ?? "");
            w.Write(returnBlock);
            w.Write(HiredId ?? "");
            w.Write(Heroes.Count);
            foreach (var hero in Heroes)
            {
                var schedule = schedules[hero.Id];
                w.Write(hero.Id);
                w.Write(hero.Earned);
                foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                {
                    w.Write(hero[ability].Score);
                    w.Write(hero[ability].Progress);
                }
                foreach (var subject in Prototype.Trainings)
                {
                    w.Write(hero.SkillFor(subject));
                    w.Write(hero.SessionsFor(subject));
                    w.Write(hero.Equipped(subject));
                }
                w.Write(schedule.LastPaidBlock);
                w.Write((int)schedule.Underway.Request);
                w.Write((int)schedule.Underway.Actual);
                w.Write((int)schedule.Underway.Reason);
                w.Write(schedule.Underway.Efficiency);
                w.Write(schedule.Underway.TakenBy);
                w.Write(hero.Fatigue.Body);
                w.Write(hero.Fatigue.Mind);
                foreach (var fallback in schedule.Fallback) w.Write((int)fallback);
                foreach (var plan in schedule.Plan) w.Write((int)plan);
            }
            w.Write(ledger.Count);
            foreach (var e in ledger)
            {
                w.Write(e.Block);
                w.Write(e.HeroId ?? "");
                w.Write((int)e.Activity);
                w.Write(e.Missed);
                w.Write(e.Copper);
                w.Write(e.Progress);
                w.Write(e.Skill);
                w.Write(e.ScoreBefore);
                w.Write(e.ScoreAfter);
                w.Write(e.Drills);
                w.Write((int)e.PurchaseSubject);
                w.Write((int)e.Request);
                w.Write((int)e.Reason);
                w.Write(e.Efficiency);
                if (e.Activity==Activity.Expedition) w.Write((int)e.ExpeditionAbility);
            }
            w.Write(Camping);
            WriteUpkeep(w);
            WriteCharacters(w);
            WriteTrip(w);
            foreach (var hero in Heroes) hero.WriteDevelopment(w);
            w.Flush();
            using var hash = SHA256.Create();
            w.Write(hash.ComputeHash(stream.GetBuffer(), 0, (int)stream.Length));
            return stream.ToArray();
        }

        public static GuildWeek Load(byte[] bytes)
        {
            void Check(bool valid)
            {
                if (!valid) throw new InvalidDataException("Invalid or incompatible campaign.");
            }
            Check(bytes != null && bytes.Length > 32);
            int size = bytes.Length - 32;
            using var hash = SHA256.Create();
            var digest = hash.ComputeHash(bytes, 0, size);
            for (int i = 0; i < digest.Length; i++) Check(bytes[size+i] == digest[i]);
            using var stream = new MemoryStream(bytes, 0, size, false);
            using var r = new BinaryReader(stream);
            Check(r.ReadString() == "Riverside");
            int version = r.ReadInt32();
            Check(version >= 1 && version <= SaveVersion);
            var rules=version>=8 ? BalanceRules.Decode(r.ReadString()) : BalanceRules.Original;
            var sealedRules=version>=8 ? BalanceRules.Decode(r.ReadString()) : BalanceRules.Original;
            int opening=version>=8 ? r.ReadInt32() : Prototype.StartingCopper;
            Check(opening>=0);
            bool standard=version>=6 && r.ReadBoolean();
            int? names=version>=6 && r.ReadBoolean() ? r.ReadInt32() : (int?)null;
            var game = new GuildWeek(1,standard)
            {
                Block = r.ReadInt32(), ElapsedMs = r.ReadInt32(), Copper = r.ReadInt32(),
                gateAttempted = r.ReadBoolean()
            };
            game.Migrate(rules);
            game.tripRules=sealedRules;
            game.OpeningCopper=opening;
            if (names.HasValue) game.RenameCast(names.Value);
            Check(game.Block >= 0 && (uint)game.ElapsedMs < Prototype.BlockMs && game.Copper >= 0);
            string scout = r.ReadString();
            if (version<6 && scout=="Sena") scout=Prototype.RecruiterNames[0];
            if (version<6 && scout=="Oleg") scout=Prototype.RecruiterNames[1];
            if (scout.Length > 0)
            {
                Check(game.SendScout(scout));
                game.returnBlock = r.ReadInt32();
            }
            else Check(r.ReadInt32() == 0);
            string hire = r.ReadString();
            if (hire.Length > 0)
            {
                foreach (var candidate in game.Shortlist)
                    if (candidate.Id == hire) game.AddHero(candidate.Join(standard));
                Check(game.schedules.ContainsKey(hire) && game.Heroes.Count == Prototype.Roster().Length+1);
                game.HiredId = hire;
            }
            Check(r.ReadInt32() == game.Heroes.Count);
            foreach (var hero in game.Heroes)
            {
                Check(hero.Id == r.ReadString());
                var schedule = game.schedules[hero.Id];
                hero.Earned = r.ReadInt32();
                foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                {
                    var current = hero[ability];
                    int score = r.ReadInt32(), progress = r.ReadInt32();
                    Check(score >= current.Score && score <= Stat.Cap);
                    while (current.Score < score) current.Gain(current.Threshold - current.Progress);
                    Check(progress>=0 && (score==Stat.Cap ? progress==0 :
                        progress < (version<7 ? score*10 : current.Threshold)));
                    // G97: discard fractional gains only on the first upgrade.
                    if (version>=7) current.Gain(progress);
                }
                foreach (var subject in Prototype.Trainings)
                {
                    int points=r.ReadInt32(), sessions=r.ReadInt32();
                    Check(points>=0 && sessions>=0);
                    if (version<7)
                        points=Prototype.SkillThreshold(Math.Min(3,points/LegacyPointsPerRank));
                    hero.RestorePractice(subject,points,sessions);
                    if (r.ReadBoolean()) hero.Tools.Add(subject);
                }
                schedule.LastPaidBlock = r.ReadInt32();
                var order = (Activity)r.ReadInt32();
                Check(Prototype.CanAssign(order));
                if (version == 1)
                {
                    // Honor jobs already in progress at the old rate. Begin with fresh heroes.
                    bool away = game.Away(hero.Id);
                    schedule.Underway = new Shift(order, away ? Activity.Gate : order,
                        away ? Change.Away : Change.None, 100);
                }
                else
                {
                    var actual = (Activity)r.ReadInt32();
                    var reason = (Change)r.ReadInt32();
                    int efficiency = r.ReadInt32();
                    Check((Prototype.CanAssign(actual) || actual == Activity.Gate || actual == Activity.Expedition) &&
                        Enum.IsDefined(typeof(Change), reason) && efficiency > 0 && efficiency <= 100);
                    schedule.Underway = new Shift(order, actual, reason, efficiency, r.ReadString());
                    int body = r.ReadInt32(), mind = r.ReadInt32();
                    Check(body >= 0 && mind >= 0);
                    hero.Fatigue = new Fatigue(body, mind);
                    for (int i=0; i<BlocksPerWeek; i++)
                    {
                        var fallback = (Activity)r.ReadInt32();
                        Check(fallback == Activity.Idle || Prototype.IsTraining(fallback));
                        schedule.Fallback[i] = fallback;
                    }
                }
                for (int i=0; i<BlocksPerWeek; i++)
                {
                    var task = (Activity)r.ReadInt32();
                    Check(Prototype.CanAssign(task));
                    schedule.Plan[i] = task;
                }
            }
            int count = r.ReadInt32();
            Check(count >= 0 && count < size/16);
            for (int i=0; i<count; i++)
            {
                int block = r.ReadInt32();
                var id = r.ReadString();
                var hero = id.Length == 0 ? null : game.ScheduleFor(id).Hero;
                var task = (Activity)r.ReadInt32();
                var entry = new Entry(block,hero,task,r.ReadBoolean(),r.ReadInt32(),r.ReadInt32(),
                    r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32()) { PurchaseSubject=(Activity)r.ReadInt32() };
                if (version >= 2)
                {
                    entry.Request = (Activity)r.ReadInt32();
                    entry.Reason = (Change)r.ReadInt32();
                    entry.Efficiency = r.ReadInt32();
                }
                if (task==Activity.Expedition) entry.ExpeditionAbility=(Ability)r.ReadInt32();
                game.ledger.Add(entry);
                if (version<5 && task==Activity.Hire && hero!=null)
                    hero.Remember(block,"Joined the guild at Riverside.");
            }
            game.Camping = version >= 2 && r.ReadBoolean();
            Check(!game.Camping || game.Block % 4 == 3);
            game.ReadUpkeep(r);
            if (version>=5) game.ReadCharacters(r,Check);
            if (version>=3) game.ReadTrip(r,Check,version);
            if (version<5) game.perkSeed=game.noticeSeed;
            foreach (var h in game.Heroes)
            {
                Check(h.Perks.Count<h.Level);
                if (version>=7) h.ReadDevelopment(r,game.Block,Check);
                else
                {
                    // Pre-v6 practice was uncapped. At most the unlocked ranks
                    // carry over, even for a veteran with thousands of points.
                    h.LimitImportedSkills();
                    h.ImportHistory(game.Block);
                }
            }
            Check(stream.Position == size);
            return game; // Resume paused, including when the clock was running at save time.
        }

        // Store the original party and seed, even in the report. Their stats
        // at home may have changed since the battle. Reading never pays again.
        void WriteTrip(BinaryWriter w)
        {
            w.Write(noticeSeed);
            w.Write(TripNumber);
            if (TripNumber==0) return;
            w.Write(LegacyTrip);
            w.Write(originalHexRules);
            w.Write((int)Mission);
            w.Write((int)Formation);
            w.Write(expeditionSeed);
            w.Write(departure);
            w.Write((int)PartyStance);
            w.Write((int)PartyRetreat);
            w.Write(QuestIncome);
            w.Write(MissedShifts);
            foreach (var h in Heroes)
            {
                w.Write((int)Policy(h.Id));
                w.Write(RecoveryBlocks(h.Id));
                w.Write(QuestGrowth(h.Id));
                w.Write(h.Experience);
                w.Write(h.Charges);
                w.Write(QuestXp(h.Id));
            }
            foreach (string id in party) w.Write(id);
            if (snapshot==null) return;
            foreach (var h in snapshot)
            {
                w.Write(h.Level);
                w.Write(h.Charges);
                for (int i=0;i<6;i++) w.Write(h[(Ability)i].Score);
                w.Write(h.Fatigue.Body);
                w.Write(h.Fatigue.Mind);
                h.WriteCombatTraits(w);
            }
        }

        void ReadTrip(BinaryReader r,Action<bool> check,int version)
        {
            noticeSeed=r.ReadInt32();
            TripNumber=r.ReadInt32();
            check(TripNumber>=0);
            if (TripNumber==0) return;
            // A sealed version 3 expedition keeps its original opponents, dice
            // and duration. The next signed posting uses the hex rules.
            LegacyTrip=version==3 || r.ReadBoolean();
            originalHexRules=version>=5 ? r.ReadBoolean() : version==4 && !LegacyTrip;
            check(!(originalHexRules && LegacyTrip));
            if (version>=4)
            {
                Mission=(Posting)r.ReadInt32();
                Formation=(Formation)r.ReadInt32();
                check(Enum.IsDefined(typeof(Posting),Mission) && Enum.IsDefined(typeof(Formation),Formation));
            }
            expeditionSeed=r.ReadInt32();
            departure=r.ReadInt32();
            check(departure>0 && departure%4==0 && departure<=NextDepartureBlock);
            PartyStance=(Stance)r.ReadInt32();
            PartyRetreat=(Retreat)r.ReadInt32();
            check(Enum.IsDefined(typeof(Stance),PartyStance) && Enum.IsDefined(typeof(Retreat),PartyRetreat));
            QuestIncome=r.ReadInt32();
            MissedShifts=r.ReadInt32();
            foreach (var hero in Heroes)
            {
                var p=(Priority)r.ReadInt32();
                int recovery=r.ReadInt32();
                check(Enum.IsDefined(typeof(Priority),p) && (uint)recovery<=Prototype.RecoveryDay);
                policies[hero.Id]=p;
                if (recovery>0) healBy[hero.Id]=Block+recovery;
                growth[hero.Id]=r.ReadInt32();
                if (version>=4)
                {
                    int experience=r.ReadInt32();
                    check(experience>=0);
                    hero.GainExperience(experience);
                    hero.Charges=r.ReadInt32();
                    earnedXp[hero.Id]=r.ReadInt32();
                    check((uint)hero.Charges<=hero.MaxCharges && (uint)earnedXp[hero.Id]<=experience);
                }
            }
            for (int i=0;i<party.Length;i++)
            {
                party[i]=r.ReadString();
                check(schedules.ContainsKey(party[i]) && Array.IndexOf(party,party[i])==i);
            }
            if (Block<departure) return;
            snapshot=Array.ConvertAll(party,id=>
            {
                var h=ScheduleFor(id).Hero;
                int level=version>=4 ? r.ReadInt32() : 1;
                int charges=version>=4 ? r.ReadInt32() : Prototype.StartingCharges;
                check(level>=1 && level<=Prototype.MaxLevel && (uint)charges<=Prototype.StartingCharges+level-1);
                var scores=new int[6];
                for (int i=0;i<6;i++) scores[i]=r.ReadInt32();
                var hero=new Hero(id,h.Name,h.Role,scores){ Level=level, Charges=charges, Fatigue=new Fatigue(r.ReadInt32(),r.ReadInt32()) };
                if (version>=5) hero.ReadCombatTraits(r,check);
                check(hero.Perks.Count<level);
                return hero;
            });
            ResolveJourney();
        }
    }

    public sealed partial class Hero
    {
        internal void RestorePractice(Activity subject,int points,int sessions)
        {
            if (sessions==0) return;
            practice.Add(subject,(points,sessions));
            Skill+=points;
        }

        internal void LimitImportedSkills()
        {
            foreach (var task in Prototype.Trainings)
            {
                if (!practice.TryGetValue(task,out var old) || old.skill<=SkillLimit) continue;
                Skill-=old.skill-SkillLimit;
                practice[task]=(SkillLimit,old.sessions);
            }
        }
    }
}
