using System;
using System.Collections.Generic;
using System.IO;

namespace Guild.Simulation
{
    // A week stores earned values and the work done in that week. Never
    // reconstruct earlier bars from today's scores or the current schedule.
    public sealed class DevelopmentWeek
    {
        readonly int[] scores=new int[6];
        readonly Dictionary<Activity,(int rank,int sessions,int drills,int points)> lessons=new();
        public int Week { get; }
        public int Score(Ability ability) => scores[(int)ability];
        public int Rank(Activity subject) => lessons[subject].rank;
        public int Sessions(Activity subject) => lessons[subject].sessions;
        public int Drills(Activity subject) => lessons[subject].drills;
        public int Points(Activity subject) => lessons[subject].points;

        internal DevelopmentWeek(int week,Hero hero)
        {
            Week=week;
            for (int i=0;i<scores.Length;i++) scores[i]=hero[(Ability)i].Score;
            foreach (var task in Prototype.Trainings) lessons[task]=(hero.TrainedBonus(task),0,0,0);
        }

        internal void Update(Hero hero,int block,Ability ability,Activity task,int drills,int points)
        {
            int i=(int)ability, now=hero[ability].Score;
            if (scores[i]!=now)
            {
                hero.Note(block,$"{ability} rose to {now}",$"{Prototype.Label(task)} raised {ability} from {scores[i]} to {now}.");
                scores[i]=now;
            }
            if (!Prototype.IsTraining(task)) return;
            var old=lessons[task];
            int rank=hero.TrainedBonus(task);
            if (old.rank!=rank)
                hero.Note(block,$"{Prototype.Label(task)} +{rank}",$"Earned proficiency +{rank} after {hero.SessionsFor(task)} practice sessions.");
            lessons[task]=(rank,old.sessions+1,old.drills+drills,old.points+points);
        }

        internal void Write(BinaryWriter w)
        {
            w.Write(Week);
            foreach (int score in scores) w.Write((byte)score);
            foreach (var task in Prototype.Trainings)
            {
                var item=lessons[task];
                w.Write((byte)item.rank);
                w.Write((byte)item.sessions);
                if (item.sessions==0) continue;
                w.Write(item.drills);
                w.Write(item.points);
            }
        }

        internal DevelopmentWeek(BinaryReader r,Action<bool> check)
        {
            Week=r.ReadInt32();
            for (int i=0;i<scores.Length;i++)
            {
                scores[i]=r.ReadByte();
                check(scores[i]>=1 && scores[i]<=Stat.Cap);
            }
            foreach (var task in Prototype.Trainings)
            {
                int rank=r.ReadByte(), sessions=r.ReadByte();
                int drills=sessions==0 ? 0 : r.ReadInt32(), points=sessions==0 ? 0 : r.ReadInt32();
                check(rank<=3 && sessions<=GuildWeek.BlocksPerWeek && drills>=0 && points>=0);
                lessons[task]=(rank,sessions,drills,points);
            }
        }
    }

    public sealed class Milestone
    {
        public int Block { get; }
        public int Level { get; }
        public bool IsFeat { get; }
        public string Title { get; }
        public string Detail { get; }

        internal Milestone(int block,string title,string detail,int level,bool feat)
        {
            Block=block;
            Title=title;
            Detail=detail;
            Level=level;
            IsFeat=feat;
        }
    }

    public sealed partial class Hero
    {
        readonly List<DevelopmentWeek> weeks=new();
        readonly List<Milestone> events=new();
        public IReadOnlyList<DevelopmentWeek> Development => weeks.AsReadOnly();
        public IReadOnlyList<Milestone> Milestones => events.AsReadOnly();
        public Milestone LevelEntry(int level) => events.Find(e=>e.Level==level && !e.IsFeat);
        public Milestone FeatEntry(int level) => events.Find(e=>e.Level==level && e.IsFeat);

        internal void Note(int block,string title,string detail,int level=0,bool feat=false) =>
            events.Add(new Milestone(block,title,detail,level,feat));

        internal DevelopmentWeek WeekAt(int block)
        {
            int week=block/GuildWeek.BlocksPerWeek+1;
            if (weeks.Count==0 || weeks[weeks.Count-1].Week!=week)
                weeks.Add(new DevelopmentWeek(week,this));
            return weeks[weeks.Count-1];
        }

        internal void BeginHistory(int block,string origin)
        {
            weeks.Clear();
            events.Clear();
            WeekAt(block);
            for (int level=1;level<=Level;level++)
            {
                string title=$"Level {level} · {Role}";
                Note(block,title,origin,level);
                if (level>1 && level<=ownedPerks.Count+1)
                    NoteFeat(block,level);
            }
        }

        // Older editions kept the most recent 16 dated memories. Recover
        // only exact matches to their known wording. Never use the date of
        // a subsequent trip or a delayed perk choice as the level date.
        internal void ImportHistory(int block)
        {
            weeks.Clear();
            events.Clear();
            WeekAt(block);
            for (int level=1;level<=Level;level++)
            {
                var entry=memories.Find(m=>level==1
                    ? m.Text=="Signed the founding roll of the guild." || m.Text=="Joined the guild at Riverside."
                    : m.Text==$"Reached level {level} at Broken Wall." ||
                      m.Text==$"Reached level {level} at Split Patrol." ||
                      m.Text==$"Reached level {level} at Crossfire.");
                Note(entry?.Block ?? -1,$"Level {level} · {Role}",
                    entry?.Text ?? "Already earned when the new journal began. Original date unknown.",level);
                if (level<2 || level>ownedPerks.Count+1) continue;
                string name=Simulation.Perks.Name(ownedPerks[level-2]);
                var choice=memories.Find(m=>m.Text==$"Learned {name} at level {level}.");
                NoteFeat(choice?.Block ?? -1,level);
            }
            events.Sort((a,b)=>a.Block!=b.Block ? a.Block.CompareTo(b.Block) :
                a.Level!=b.Level ? a.Level.CompareTo(b.Level) : a.IsFeat.CompareTo(b.IsFeat));
        }

        internal void NoteFeat(int block,int level)
        {
            var perk=ownedPerks[level-2];
            Note(block,Simulation.Perks.Name(perk),$"Level {level} feat. {Simulation.Perks.Description(perk)}",level,true);
        }

        internal void WriteDevelopment(BinaryWriter w)
        {
            w.Write(SkilledInstruction);
            w.Write(weeks.Count);
            foreach (var week in weeks) week.Write(w);
            w.Write(events.Count);
            foreach (var e in events)
            {
                w.Write(e.Block);
                w.Write((byte)e.Level);
                w.Write(e.IsFeat);
                w.Write(e.Title);
                w.Write(e.Detail);
            }
        }

        internal void ReadDevelopment(BinaryReader r,int block,Action<bool> check)
        {
            SkilledInstruction=r.ReadBoolean();
            weeks.Clear();
            events.Clear();
            int count=r.ReadInt32(), current=block/GuildWeek.BlocksPerWeek+1;
            check(count>0 && count<=current);
            for (int i=0;i<count;i++)
            {
                var week=new DevelopmentWeek(r,check);
                check(week.Week==current-count+i+1);
                weeks.Add(week);
            }
            count=r.ReadInt32();
            check(count>=1 && count<=r.BaseStream.Length/8);
            int previous=-1;
            for (int i=0;i<count;i++)
            {
                int when=r.ReadInt32(), level=r.ReadByte();
                bool feat=r.ReadBoolean();
                string title=r.ReadString(), detail=r.ReadString();
                check(when>=previous && when<=block && level<=Level && (!feat || level>=2) && title.Length>0);
                Note(when,title,detail,level,feat);
                previous=when;
            }
        }
    }

    public sealed partial class GuildWeek
    {
        public void ResetJourney(Hero hero)
        {
            if (!IsPlaytest || OnQuest || Phase==TripPhase.Pending || !heroes.Contains(hero)) return;
            hero.BeginHistory(Block,"Starting values for this temporary trial.");
        }

        void RecordExpedition(Hero hero,int priorLevel,int award)
        {
            string place=Mission==Posting.BrokenWall ? "Broken Wall" :
                Mission==Posting.SplitPatrol ? "Split Patrol" : "Crossfire";
            string result=Encounter.Victory ? "Victory" : Encounter.Withdrew ? "Withdrawal" : "Defeat";
            string detail=$"Expedition {TripNumber} · {place}. {result}. Gained {award} XP, reaching {hero.Experience} XP.";
            if (hero.Level==priorLevel) hero.Note(Block,place,detail);
            for (int level=priorLevel+1;level<=hero.Level;level++)
            {
                string power=Battle.Skills(hero.Role)[level+1].Name;
                hero.Note(Block,$"Level {level} · {place}",detail+" Learned "+power+".",level);
            }
        }
    }
}
