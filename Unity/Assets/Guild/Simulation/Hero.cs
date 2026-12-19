using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum Role { Fighter, Cleric, Rogue, Wizard, Ranger, Barbarian }
    public enum Ability { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma }

    public sealed class Stat
    {
        public const int Cap = 20;
        public int Score { get; private set; }
        public int Progress { get; private set; }
        public int Threshold => Score == Cap ? 0 : Prototype.AbilityThreshold;
        // Divide the positive score first so odd scores below ten round down.
        public int Modifier => Score / 2 - 5;

        public Stat(int score, int progress = 0)
        {
            if (score < 1 || score > Cap) throw new ArgumentOutOfRangeException(nameof(score));
            Score = score;
            if (progress < 0 || (progress > 0 && progress >= Threshold))
                throw new ArgumentOutOfRangeException(nameof(progress));
            Progress = progress;
        }

        // Credit only the portion the ledger can actually apply, even for a huge grant.
        public int Gain(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int remaining = amount;
            while (remaining > 0 && Score < Cap)
            {
                int applied = Math.Min(Threshold - Progress, remaining);
                Progress += applied;
                remaining -= applied;
                if (Progress == Threshold)
                {
                    Score++;
                    Progress = 0;
                }
            }
            return amount - remaining;
        }
    }

    public sealed partial class Hero
    {
        private readonly Stat[] stats;
        public string Id { get; }
        public string Name { get; internal set; }
        public Role Role { get; }
        private readonly Dictionary<Activity, (int skill, int sessions)> practice =
            new Dictionary<Activity, (int skill, int sessions)>();
        public int Skill { get; private set; }
        public int Earned { get; internal set; }
        public int Pocket { get; internal set; }
        public int Owed { get; internal set; }
        internal int TodayGross { get; set; }
        public int PayDue => Prototype.DailyWage + Prototype.WorkShare(TodayGross,Rules["share"]);
        public Stat this[Ability ability] => stats[(int)ability];
        public int SkillFor(Activity subject) => practice.TryGetValue(subject, out var p) ? p.skill : 0;
        public int SessionsFor(Activity subject) => practice.TryGetValue(subject, out var p) ? p.sessions : 0;

        internal void CopyScoresFrom(Hero hero)
        {
            for (int i = 0; i < stats.Length; i++)
                stats[i] = new Stat(hero.stats[i].Score,hero.stats[i].Progress);
            foreach (var item in hero.practice) practice.Add(item.Key, item.Value);
            Skill = hero.Skill;
        }

        internal void RecordPractice(Activity subject, int skill)
        {
            practice.TryGetValue(subject, out var previous);
            practice[subject] = (previous.skill + skill, previous.sessions + 1);
            Skill += skill;
        }

        public Hero(string id, string name, Role role, params int[] scores)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A hero needs an ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A hero needs a name.", nameof(name));
            if (!Enum.IsDefined(typeof(Role), role)) throw new ArgumentOutOfRangeException(nameof(role));
            if (scores == null || scores.Length != Enum.GetValues(typeof(Ability)).Length)
                throw new ArgumentException("Supply one score per ability in enum order.", nameof(scores));
            Id = id;
            Name = name;
            Role = role;
            stats = Array.ConvertAll(scores, score => new Stat(score));
            startingScores = (int[])scores.Clone();
            Morale = Prototype.InitialMorale(this);
            Interest = Prototype.Favorite(this);
        }
    }
}
