using System;
using System.IO;
using System.Security.Cryptography;

namespace Guild.Simulation
{
    // Local prototype format. The fixed roster is recreated from the same
    // fixture, then mutable state is restored without replaying any rewards.
    public sealed partial class GuildWeek
    {
        const int SaveVersion = 1;

        public byte[] Save()
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write("Riverside");
            w.Write(SaveVersion);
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
                w.Write((int)schedule.Underway);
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
            }
            WriteUpkeep(w);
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
            Check(r.ReadString() == "Riverside" && r.ReadInt32() == SaveVersion);
            var game = new GuildWeek
            {
                Block = r.ReadInt32(), ElapsedMs = r.ReadInt32(), Copper = r.ReadInt32(),
                gateAttempted = r.ReadBoolean()
            };
            Check(game.Block >= 0 && (uint)game.ElapsedMs < Prototype.BlockMs && game.Copper >= 0);
            string scout = r.ReadString();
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
                    if (candidate.Id == hire) game.AddHero(candidate.Join());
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
                    Check(progress >= current.Progress && (score == Stat.Cap ? progress == 0 : progress < current.Threshold));
                    current.Gain(progress-current.Progress);
                }
                foreach (var subject in Prototype.Trainings)
                {
                    hero.RestorePractice(subject, r.ReadInt32(), r.ReadInt32());
                    if (r.ReadBoolean()) hero.Tools.Add(subject);
                }
                schedule.LastPaidBlock = r.ReadInt32();
                schedule.Underway = (Activity)r.ReadInt32();
                Check(Prototype.CanAssign(schedule.Underway));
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
                game.ledger.Add(new Entry(block,hero,task,r.ReadBoolean(),r.ReadInt32(),r.ReadInt32(),
                    r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32()) { PurchaseSubject=(Activity)r.ReadInt32() });
            }
            game.ReadUpkeep(r);
            Check(stream.Position == size);
            return game; // Resume paused, including when the clock was running at save time.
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
    }
}
