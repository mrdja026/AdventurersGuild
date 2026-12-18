using System.Collections.Generic;

namespace Guild.Simulation
{
    public sealed partial class GuildWeek
    {
        public bool IsPlaytest { get; private set; }

        // Copy a live campaign through the same boundary as Continue. This
        // separates heroes, orders, bills, histories and even locked shifts.
        public static GuildWeek DevCopy(GuildWeek original)
        {
            if (original == null || original.IsPlaytest || original.forecasting || original.OnQuest)
                return null;
            var copy = Load(original.Save());
            copy.IsPlaytest = true;
            return copy;
        }

        public bool ClearDevTraining()
        {
            if (!IsPlaytest || OnQuest || Phase==TripPhase.Pending) return false;
            foreach (var schedule in schedules.Values)
            {
                schedule.Hero.ClearPractice(schedule.OpeningStats);
                ResetJourney(schedule.Hero);
            }

            // Drop completed practice from the test reports. Keep paid shifts
            // (including today's claimed openings), missed orders and receipts.
            ledger.RemoveAll(entry => entry.Drills > 0);
            return true;
        }
    }

    public sealed partial class Hero
    {
        internal void ClearPractice(Dictionary<Ability, Stat> opening)
        {
            practice.Clear();
            Skill = 0;
            foreach (var pair in opening)
                stats[(int)pair.Key] = new Stat(pair.Value.Score, pair.Value.Progress);
        }
    }
}
