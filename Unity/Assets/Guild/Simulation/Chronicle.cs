using System;
using System.Collections.Generic;
using System.IO;

namespace Guild.Simulation
{
    public static partial class Prototype
    {
        internal const int MemoryLimit=16, RescuesToAdapt=2;
        internal static bool Bold(string id) => id=="milos" || id=="bora" || id=="vuk" || id=="dara";
    }

    public sealed class MemoryEntry
    {
        public int Block { get; }
        public string Text { get; }
        public string OtherId { get; }

        internal MemoryEntry(int block,string text,string otherId)
        {
            Block=block;
            Text=text;
            OtherId=otherId;
        }
    }

    public sealed partial class Hero
    {
        readonly List<MemoryEntry> memories=new List<MemoryEntry>();
        int timesSaved;
        internal bool Bold => Prototype.Bold(Id);
        internal bool Watchful => timesSaved>=Prototype.RescuesToAdapt;
        public string FriendId { get; internal set; }="";
        public IReadOnlyList<MemoryEntry> Chronicle => memories.AsReadOnly();

        internal void Remember(int block,string text,string otherId="")
        {
            if (memories.Count==Prototype.MemoryLimit) memories.RemoveAt(0);
            memories.Add(new MemoryEntry(block,text,otherId));
        }

        internal void SavedBy(Hero ally,int block)
        {
            bool wasWatchful=Watchful;
            if (!wasWatchful) timesSaved++;
            if (!wasWatchful && Watchful)
                Remember(block,"Learned to keep help within reach after repeated falls.",ally.Id);
            else Remember(block,ally.Name+" brought me back into the fight.",ally.Id);

            // A first friendship is a reciprocal link only. It never affects a roll.
            if (FriendId.Length==0 && ally.FriendId.Length==0)
            {
                FriendId=ally.Id;
                ally.FriendId=Id;
            }
        }

        internal void CopyCombatTraits(Hero target)
        {
            target.Morale=Morale;
            target.timesSaved=timesSaved;
            target.ownedPerks.AddRange(ownedPerks);
        }

        internal void WriteCombatTraits(BinaryWriter w,bool snapshot=true)
        {
            if (snapshot) w.Write(Morale);
            w.Write(timesSaved);
            w.Write(ownedPerks.Count);
            foreach (var perk in ownedPerks) w.Write((int)perk);
        }

        internal void ReadCombatTraits(BinaryReader r,Action<bool> check,bool snapshot=true)
        {
            if (snapshot) Morale=r.ReadInt32();
            check(Morale>=-Prototype.MoraleLimit && Morale<=Prototype.MoraleLimit);
            timesSaved=r.ReadInt32();
            check((uint)timesSaved<=Prototype.RescuesToAdapt);
            int count=r.ReadInt32();
            check((uint)count<Prototype.MaxLevel);
            for (int i=0;i<count;i++)
            {
                var perk=(Perk)r.ReadInt32();
                check(Enum.IsDefined(typeof(Perk),perk) && Simulation.Perks.Class(perk)==Role && !ownedPerks.Contains(perk));
                ownedPerks.Add(perk);
            }
        }

        internal void ReadMemories(BinaryReader r,Action<bool> check,Func<string,bool> validLink,int today)
        {
            memories.Clear();
            FriendId=r.ReadString();
            check(validLink(FriendId));
            int count=r.ReadInt32(), previous=0;
            check((uint)count<=Prototype.MemoryLimit);
            for (int i=0;i<count;i++)
            {
                int date=r.ReadInt32();
                string text=r.ReadString(), other=r.ReadString();
                check(date>=previous && date<=today && text.Length>0 && validLink(other));
                Remember(date,text,other);
                previous=date;
            }
        }
    }

    public sealed partial class GuildWeek
    {
        // Only settlement publishes the party's story. Browsing a battle, advancing
        // a planner forecast or restoring the departure snapshot cannot award it.
        void RecordJourney()
        {
            string place=Mission==Posting.BrokenWall ? "Broken Wall" :
                Mission==Posting.SplitPatrol ? "Split Patrol" : "Crossfire";
            var people=Array.ConvertAll(party,id=>ScheduleFor(id).Hero);
            var noted=new bool[people.Length];
            foreach (var turn in Encounter.Turns)
            {
                if (turn.Actor>=people.Length) continue;
                var actor=people[turn.Actor];
                if (turn.Rescue && turn.Target<people.Length)
                {
                    var patient=people[turn.Target];
                    patient.SavedBy(actor,Block);
                    actor.Remember(Block,"Helped "+patient.Name+" back to their feet at "+place+".",patient.Id);
                }
                if (!noted[turn.Actor] && turn.PersonalChoice)
                {
                    actor.Remember(Block,turn.Reason+" against "+Encounter.Units[turn.Target].Name+" at "+place+".");
                    noted[turn.Actor]=true;
                }
            }
            for (int i=0;i<people.Length;i++)
            {
                var h=people[i];
                if (h.Level>snapshot[i].Level)
                    h.Remember(Block,$"Reached level {h.Level} at {place}.");
                else if (TripNumber==1 || !noted[i])
                    h.Remember(Block,Encounter.Victory ? "Returned the lantern from "+place+"." :
                        (Encounter.Withdrew ? "Withdrew from " : "Lost the fight at ")+place+".");
            }
        }

        void WriteCharacters(BinaryWriter w)
        {
            w.Write(perkSeed);
            foreach (var h in Heroes)
            {
                h.WriteHabits(w);
                h.WriteCombatTraits(w,false);
                w.Write(h.FriendId);
                w.Write(h.Chronicle.Count);
                foreach (var m in h.Chronicle)
                {
                    w.Write(m.Block);
                    w.Write(m.Text);
                    w.Write(m.OtherId);
                }
            }
        }

        void ReadCharacters(BinaryReader r,Action<bool> check)
        {
            perkSeed=r.ReadInt32();
            foreach (var h in Heroes)
            {
                h.ReadHabits(r,check);
                h.ReadCombatTraits(r,check,false);
                h.ReadMemories(r,check,id=>id=="" || id!=h.Id && schedules.ContainsKey(id),Block);
            }
            foreach (var h in Heroes)
                check(h.FriendId=="" || ScheduleFor(h.FriendId).Hero.FriendId==h.Id);
            check(ValidMentors());
        }
    }
}
