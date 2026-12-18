using System.Text;

namespace Guild.Simulation
{
    public sealed partial class Entry
    {
        private static readonly string[] Days = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        private static readonly string[] Times = { "AM", "PM", "Eve", "Night" };

        public string Text
        {
            get
            {
                string stamp = $"W{Block / GuildWeek.BlocksPerWeek + 1} {Days[Block / 4 % 7]} {Times[Block % 4]}  {Name}";
                if (Activity == Activity.Hire) return $"{stamp} joined the guild   {Gold} gold (hiring fee)";
                if (Missed) return $"{stamp} missed {Prototype.Label(Activity)} (late return, no rewards)";
                string source = Activity == Activity.Gate ? "Gate failed" : Prototype.Label(Activity);
                string gain = Progress > 0 ? $"+{Progress}" : "capped";
                string stat = Role == Role.Fighter ? "STR" : "WIS";
                string raised = ScoreBefore == ScoreAfter ? "" : $" ({ScoreBefore} to {ScoreAfter})";
                string reward = Gold > 0 ? $"+{Gold} gold, " : Drills > 0 ? $"{Drills} drills, +{Skill} skill, " : "";
                return $"{stamp} - {source}   {reward}{stat} {gain}{raised}";
            }
        }
    }

    public sealed partial class GuildWeek
    {
        public string Report()
        {
            var result = new StringBuilder();
            int work = 0, training = 0, missed = 0;
            foreach (var e in Ledger)
            {
                result.AppendLine(e.Text);
                if (e.Missed) missed++;
                else if (e.Gold > 0) work++;
                else if (e.Skill > 0) training++;
            }
            result.AppendLine($"Gold {Prototype.StartingGold} -> {Gold} | Work {work} | Training {training} | Missed {missed}");
            foreach (var hero in Heroes)
            {
                if (hero.Role != Role.Fighter && hero.Role != Role.Cleric) continue;
                var ability = Focus(hero);
                var opening = schedules[hero.Id].OpeningStat;
                string skill = hero.Role == Role.Fighter ? "Shields" : "Restoration";
                result.AppendLine($"{hero.Name}  {ability} {Describe(opening)} -> {Describe(hero[ability])} | {skill} +{hero.Skill} | Earned {hero.Earned} gold");
            }
            return result.ToString();
        }

        private static string Describe(Stat stat) => stat.Score == Stat.Cap ? "20 (+5, capped)" :
            $"{stat.Score} ({stat.Modifier:+0;-0;0}, {stat.Progress}/{stat.Threshold})";
    }
}
