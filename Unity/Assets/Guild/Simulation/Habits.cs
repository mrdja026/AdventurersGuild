using System;
using System.Collections.Generic;
using System.IO;

namespace Guild.Simulation
{
    public static partial class Prototype
    {
        // G74–77 trial. Keep talent (skill per drill) separate from effort.
        public const int LowMorale = -2, HighMorale = 2;
        internal const int MoraleLimit = 4, MissedWageMorale = -1, FavoriteMorale = 1;
        internal const int VictoryMorale = 2, DefeatMorale = -2, RescueMorale = 1;
        internal const int SharedDays = 3;
        const int DiscouragedDrills = 2, MotivationDrills = 2;
        const int AmbitionPercent = 10, InstructionPercent = 15;

        internal static int InitialMorale(Hero h) => h[Ability.Charisma].Modifier > 0 ? HighMorale : 0;

        internal static Activity Favorite(Hero h) => h.Id switch
        {
            FighterId or SteadyId => Activity.Endurance,
            "vuk" => Activity.Investigation,
            "tara" => Activity.Tracking,
            _ => Routine(h.Role).Training
        };

        internal static int BaseMotivation(string id) => id switch
        {
            "mira" or "bora" or ProspectId => -1,
            SteadyId => 1,
            _ => 0
        };

        internal static bool SetsExample(Hero h) => h.Motivation >= 0;

        static int PracticeEffort(Hero h, int session, bool preview)
        {
            int drills = Drills + (preview ? 0 : h.Motivation * MotivationDrills);
            // The prospect has an authored uneven practice history. A learned
            // habit or a temporary test override replaces that routine.
            if (!preview && h.Id == ProspectId && !h.MotivationOverride.HasValue && !h.LearnedHabit)
                drills = ProspectDrills[session % ProspectDrills.Length];
            if (h.Morale <= LowMorale) drills -= DiscouragedDrills;
            return drills;
        }
    }

    public sealed partial class Hero
    {
        public Activity Interest { get; internal set; }
        internal int? MotivationOverride;
        internal int Motivation => MotivationOverride ?? (LearnedHabit ? 0 : Prototype.BaseMotivation(Id));
        internal bool SkilledInstruction;
        public int Morale { get; internal set; }
        public int MoraleBonus => Morale >= Prototype.HighMorale ? Prototype.RallyBonus : 0;
        public string MentorId { get; internal set; } = "";
        internal string PracticePartner = "";
        internal int LastFavoriteDay = -1;
        internal bool LearnedHabit;
        internal readonly Dictionary<string, (int days, int lastDay)> SharedPractice = new();

        internal void AdjustMorale(int delta) =>
            Morale = Math.Max(-Prototype.MoraleLimit, Math.Min(Prototype.MoraleLimit, Morale + delta));

        internal void CopyHabitsTo(Hero target)
        {
            target.Interest = Interest;
            target.MotivationOverride = MotivationOverride;
            target.SkilledInstruction = SkilledInstruction;
            target.Morale = Morale;
            target.MentorId = MentorId;
            target.PracticePartner = PracticePartner;
            target.LastFavoriteDay = LastFavoriteDay;
            target.LearnedHabit = LearnedHabit;
            target.SharedPractice.Clear();
            foreach (var pair in SharedPractice) target.SharedPractice.Add(pair.Key, pair.Value);
        }

        internal void WriteHabits(BinaryWriter w)
        {
            w.Write(Morale);
            w.Write(MentorId);
            w.Write(PracticePartner);
            w.Write(LastFavoriteDay);
            w.Write(LearnedHabit);
            w.Write(SharedPractice.Count);
            foreach (var pair in SharedPractice)
            {
                w.Write(pair.Key);
                w.Write(pair.Value.days);
                w.Write(pair.Value.lastDay);
            }
        }

        internal void ReadHabits(BinaryReader r, Action<bool> check)
        {
            Morale = r.ReadInt32();
            check(Morale >= -Prototype.MoraleLimit && Morale <= Prototype.MoraleLimit);
            MentorId = r.ReadString();
            PracticePartner = r.ReadString();
            LastFavoriteDay = r.ReadInt32();
            LearnedHabit = r.ReadBoolean();
            int count = r.ReadInt32();
            check(count >= 0 && count <= Enum.GetValues(typeof(Role)).Length);
            SharedPractice.Clear();
            for (int i = 0; i < count; i++)
            {
                string id = r.ReadString();
                int days = r.ReadInt32(), last = r.ReadInt32();
                check(!SharedPractice.ContainsKey(id) && days > 0 && days <= Prototype.SharedDays && last >= 0);
                SharedPractice.Add(id, (days, last));
            }
        }
    }

    public sealed partial class GuildWeek
    {
        bool forecasting;

        bool ValidPair(string apprenticeId, string mentorId)
        {
            for (int i = 0; mentorId != ""; i++)
            {
                if (i >= heroes.Count || mentorId == apprenticeId ||
                    !schedules.TryGetValue(mentorId, out var s)) return false;
                mentorId = s.Hero.MentorId;
            }
            return true;
        }

        internal bool ValidMentors()
        {
            foreach (var h in heroes)
            {
                if (!ValidPair(h.Id, h.MentorId) || h.LastFavoriteDay < -1 || h.LastFavoriteDay > Block/4) return false;
                if (h.PracticePartner != "" &&
                    (h.PracticePartner == h.Id || !schedules.ContainsKey(h.PracticePartner))) return false;
                foreach (var pair in h.SharedPractice)
                    if (pair.Key == h.Id || !schedules.ContainsKey(pair.Key) || pair.Value.lastDay > Block/4) return false;
            }
            return true;
        }

        public bool CanAssignMentor(string apprenticeId, string mentorId) =>
            apprenticeId != null && mentorId != null && schedules.TryGetValue(apprenticeId, out var s) &&
            !Travelling(apprenticeId) && !Travelling(s.Hero.MentorId) && !Travelling(mentorId) &&
            ValidPair(apprenticeId, mentorId);

        public bool AssignMentor(string apprenticeId, string mentorId)
        {
            if (!CanAssignMentor(apprenticeId, mentorId)) return false;
            schedules[apprenticeId].Hero.MentorId = mentorId;
            return true;
        }

        // Resolve partners from the locked actual shifts, including fallbacks.
        // Editing a pairing during a block never changes the work underway.
        void LockPracticePartners()
        {
            foreach (var h in heroes)
            {
                var task = schedules[h.Id].Underway.Actual;
                h.PracticePartner = "";
                h.SkilledInstruction = false;
                if (h.MentorId == "" || !Prototype.IsTraining(task)) continue;
                var mentor = schedules[h.MentorId];
                if (mentor.Underway.Actual != task) continue;
                // Lock both effects before anyone earns this block's rank.
                h.SkilledInstruction = mentor.Hero.TrainedBonus(task) > h.TrainedBonus(task);
                if (Prototype.SetsExample(mentor.Hero)) h.PracticePartner = h.MentorId;
            }
        }

        void FinishPractice(Hero h, Activity task)
        {
            if (task == h.Interest && h.LastFavoriteDay != Block/4)
            {
                h.LastFavoriteDay = Block/4;
                h.AdjustMorale(Prototype.FavoriteMorale);
            }
            if (h.PracticePartner != "") LearnFrom(h, h.PracticePartner);
            h.PracticePartner = "";
            h.SkilledInstruction = false;
        }

        void LearnFrom(Hero learner, string mentorId)
        {
            if (Prototype.SetsExample(learner)) return;
            int day = Block/4;
            if (learner.SharedPractice.TryGetValue(mentorId, out var previous) && previous.lastDay == day) return;
            int days = previous.days + 1;
            learner.SharedPractice[mentorId] = (days, day);
            if (days < Prototype.SharedDays) return;
            learner.LearnedHabit = true;
            if (forecasting) return;
            var mentor = schedules[mentorId].Hero;
            learner.Remember(Block, $"Kept up the routine learned from {mentor.Name}.", mentorId);
            mentor.Remember(Block, $"{learner.Name} took my lessons to heart.", learner.Id);
        }

        void ExpeditionHabits()
        {
            // A whole trip is one shared challenge. Decide who sets an example
            // before any returning apprentice graduates, regardless of slot order.
            var mentors = Array.ConvertAll(party, id => Prototype.SetsExample(schedules[id].Hero));
            for (int i = 0; i < party.Length; i++)
            {
                var h = schedules[party[i]].Hero;
                int delta = Encounter.Victory ? Prototype.VictoryMorale : Prototype.DefeatMorale;
                foreach (var t in Encounter.Turns)
                    if (t.Rescue && (t.Actor == i || t.Target == i)) delta += Prototype.RescueMorale;
                h.AdjustMorale(delta);
                int mentor = Array.IndexOf(party, h.MentorId);
                if (mentor >= 0 && mentors[mentor]) LearnFrom(h, h.MentorId);
            }
        }
    }
}
