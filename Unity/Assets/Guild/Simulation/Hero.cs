using System;

namespace Guild.Simulation
{
    public enum Role { Fighter, Cleric, Rogue, Wizard, Ranger, Barbarian }
    public enum Ability { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma }

    public sealed class Stat
    {
        public const int Cap = 20;
        public int Score { get; private set; }
        public int Progress { get; private set; }
        public int Threshold => Score == Cap ? 0 : Score * Prototype.ThresholdFactor;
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

    public sealed class Hero
    {
        private readonly Stat[] stats;
        public string Id { get; }
        public string Name { get; }
        public Role Role { get; }
        public int Skill { get; internal set; }
        public int Earned { get; internal set; }
        internal int TrainingSessions { get; set; }
        public Stat this[Ability ability] => stats[(int)ability];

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
        }
    }
}
