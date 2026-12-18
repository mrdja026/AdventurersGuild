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
                bool fighter = Role == Role.Fighter;
                string name = fighter ? Prototype.FighterName : Prototype.ClericName;
                string stamp = $"W{Block / 28 + 1} {Days[Block / 4 % 7]} {Times[Block % 4]}  {name}";
                if (Missed) return $"{stamp} missed {Prototype.Label(Activity)} (late return, no rewards)";
                string source = Activity == Activity.Gate ? "Gate failed" : Prototype.Label(Activity);
                string gain = Progress > 0 ? $"+{Progress}" : "capped";
                string stat = fighter ? "STR" : "WIS";
                string raised = ScoreBefore == ScoreAfter ? "" : $" ({ScoreBefore} to {ScoreAfter})";
                string reward = Gold > 0 ? $"+{Gold} gold, " : Skill > 0 ? $"+{Skill} skill, " : "";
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
            var opening = Prototype.Roster();
            foreach (var role in new[] { Role.Fighter, Role.Cleric })
            {
                var ability = role == Role.Fighter ? Ability.Strength : Ability.Wisdom;
                var hero = Heroes[(int)role];
                string skill = role == Role.Fighter ? "Shields" : "Restoration";
                result.AppendLine($"{hero.Name}  {ability} {Describe(opening[(int)role][ability])} -> {Describe(hero[ability])} | {skill} +{hero.Skill}");
            }
            return result.ToString();
        }

        private static string Describe(Stat stat) => stat.Score == Stat.Cap ? "20 (+5, capped)" :
            $"{stat.Score} ({stat.Modifier:+0;-0;0}, {stat.Progress}/{stat.Threshold})";
    }
}
