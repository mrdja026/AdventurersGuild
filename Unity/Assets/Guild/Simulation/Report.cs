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
                if (Activity == Activity.Hire) return $"{stamp} joined the guild   {Coins.Signed(Copper)} (hiring fee)";
                if (Activity == Activity.Purchase) return $"{stamp} bought a {Prototype.Label(PurchaseSubject)} training tool   {Coins.Signed(Copper)}";
                if (Activity == Activity.Upkeep) return $"{stamp} paid wages and upkeep   {Coins.Signed(Copper)}";
                if (Activity == Activity.Repayment) return $"{stamp} repaid arrears   {Coins.Signed(Copper)}";
                if (!Missed && Reason==Change.Expedition) return $"{stamp} on expedition";
                if (!Missed && Reason==Change.Recovery) return $"{stamp} recovering at home";
                if (Activity==Activity.Expedition)
                {
                    if (HeroId!="") return $"{stamp} at the clearing   +{Progress} {ExpeditionAbility}";
                    return Copper>0 ? $"{stamp} recovered the watch lantern   {Coins.Signed(Copper)}" :
                        $"{stamp} returned without the lantern. One day of recovery.";
                }
                if (Missed && Reason==Change.Expedition) return $"{stamp} missed {Prototype.Label(Activity)} (on expedition)";
                if (Missed && Reason==Change.Recovery) return $"{stamp} missed {Prototype.Label(Activity)} (recovering)";
                if (Missed) return $"{stamp} missed {Prototype.Label(Activity)} (late return, no rewards)";
                if (Reason == Change.NoOpening) stamp += $" · {Prototype.Label(Request)} unavailable";
                if (Reason == Change.Overworked) stamp += " · Overworked";
                if (Reason == Change.Camp) stamp += " · End day";
                if (Activity == Activity.Idle) return stamp + (Block % 4 == 3 ? " · Camp" : " · Rest");
                if (Efficiency < 100) stamp += $" · {Efficiency}%";
                string source = Activity == Activity.Gate ? "Gate failed" : Prototype.Label(Activity);
                string gain = Progress > 0 ? $"+{Progress}" : "capped";
                string stat = Prototype.StatLabel(Prototype.Focus(Activity));
                string raised = ScoreBefore == ScoreAfter ? "" : $" ({ScoreBefore} to {ScoreAfter})";
                string reward = Copper > 0 ? $"{Coins.Signed(Copper)}, " : Drills > 0 ? $"{Drills} drills, +{Skill} skill, " : "";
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
                else if (e.Copper > 0 && e.Activity!=Activity.Expedition) work++;
                else if (e.Skill > 0) training++;
            }
            result.AppendLine($"Treasury {Coins.Format(Prototype.StartingCopper)} -> {Coins.Format(Copper)} | Work {work} | Training {training} | Missed {missed}");
            if (Arrears > 0)
                result.AppendLine($"Arrears {Coins.Format(Arrears)} | Wages {Coins.Format(Arrears - UnpaidBills)} | Bills {Coins.Format(UnpaidBills)} | Hiring suspended");
            foreach (var hero in Heroes)
            {
                result.Append(hero.Name);
                foreach (var pair in schedules[hero.Id].OpeningStats)
                {
                    var current = hero[pair.Key];
                    if (current.Score != pair.Value.Score || current.Progress != pair.Value.Progress)
                        result.Append($"  {pair.Key} {Describe(pair.Value)} -> {Describe(current)}");
                }
                foreach (var subject in Prototype.Trainings)
                    if (hero.SkillFor(subject) > 0)
                        result.Append($" | {Prototype.Label(subject)} +{hero.SkillFor(subject)}");
                result.AppendLine($" | Earned {Coins.Format(hero.Earned)} | Paid {Coins.Format(hero.Pocket)} | Owed {Coins.Format(hero.Owed)}");
            }
            return result.ToString();
        }

        private static string Describe(Stat stat) => stat.Score == Stat.Cap ? "20 (+5, capped)" :
            $"{stat.Score} ({stat.Modifier:+0;-0;0}, {stat.Progress}/{stat.Threshold})";
    }
}
