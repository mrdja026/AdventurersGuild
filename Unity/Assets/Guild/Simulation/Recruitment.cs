using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    // Reports are snapshots. Training a hire never changes the scout's original assessment.
    public sealed partial class Candidate
    {
        private readonly int[] scores;
        public string Id { get; }
        public string Name { get; internal set; }
        public Role Role { get; }
        public int Cost { get; }
        public string Estimate { get; }
        public string Ambition { get; }
        public string Observation { get; }
        public string Impression => Prototype.Bold(Id)
            ? "She was first through the gap when the line broke."
            : "She looked back for her partner before moving up.";
        public int this[Ability ability] => scores[(int)ability];

        internal Candidate(string id, string name, Role role, int cost, string estimate,
            string ambition, string observation, params int[] scores)
        {
            Id = id;
            Name = name;
            Role = role;
            Cost = cost;
            Estimate = estimate;
            Ambition = ambition;
            Observation = observation;
            this.scores = scores;
        }

        internal Candidate StandardReport() => new Candidate(Id, Name, Role, Cost, Estimate, Ambition, Observation,
            Prototype.StandardScores(Role));
        internal Hero Join(bool standard = false) => new Hero(Id, Name, Role,
            standard ? Prototype.StandardScores(Role) : scores);
    }

    public sealed partial class GuildWeek
    {
        private int returnBlock;
        public string Scout { get; private set; }
        public string HiredId { get; private set; }
        public int BlocksUntilReturn => Math.Max(0, returnBlock - Block);
        IReadOnlyList<Candidate> candidates = Prototype.Riverside;
        public IReadOnlyList<Candidate> Shortlist => Scout != null && BlocksUntilReturn == 0
            ? candidates : Array.Empty<Candidate>();

        public bool SendScout(string recruiterName)
        {
            if (Scout != null) return false;
            foreach (string name in Prototype.RecruiterNames)
            {
                if (name != recruiterName) continue;
                Scout = name;
                // Trips use whole blocks. A dispatch during a shift leaves at the next boundary.
                returnBlock = Block + (ElapsedMs == 0 ? 0 : 1) + Prototype.TripBlocks;
                return true;
            }
            return false;
        }

        public bool Hire(string candidateId)
        {
            if (HiredId != null) return false;
            foreach (var candidate in Shortlist)
            {
                if (candidate.Id != candidateId || !CanAfford(candidate)) continue;
                var hero = candidate.Join(StandardStart);
                AddHero(hero);
                hero.Remember(Block,"Joined the guild at Riverside.");
                HiredId = hero.Id;
                Copper -= candidate.Cost;
                int score = hero[Ability.Strength].Score;
                ledger.Add(new Entry(Block, hero, Activity.Hire, false, -candidate.Cost, 0, 0, score, score));
                return true;
            }
            return false;
        }
    }
}
