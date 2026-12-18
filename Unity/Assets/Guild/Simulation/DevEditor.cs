using System;
using System.Linq;

namespace Guild.Simulation
{
    public sealed partial class GuildWeek
    {
        // The editor only accepts members of the disposable company. Check
        // again on every change, including while a dawn departure is pending.
        Hero EditableHero(string id) => IsPlaytest && !OnQuest && Phase!=TripPhase.Pending &&
            id!=null && schedules.TryGetValue(id,out var s) ? s.Hero : null;

        public int? DevMotivation(string id) => EditableHero(id)?.Motivation;
        public bool DevFixedMotivation(string id) => EditableHero(id)?.MotivationOverride!=null;
        public static int DevMoraleLimit => Prototype.MoraleLimit;

        public bool DevSetLevel(string id,int level)
        {
            var h=EditableHero(id);
            if (h==null || level<1 || level>Prototype.MaxLevel || level==h.Level) return false;
            h.EditLevel(level);
            ResetJourney(h);
            return true;
        }

        public bool DevSetScore(string id,Ability ability,int score,int progress=0)
        {
            var h=EditableHero(id);
            if (h==null || !Enum.IsDefined(typeof(Ability),ability) || score<h.OpeningScore(ability) ||
                score>h.TrainingCap(ability) || progress<0 || progress>=Prototype.AbilityThreshold ||
                (score==h.TrainingCap(ability) && progress>0)) return false;
            if (score==h[ability].Score && progress==h[ability].Progress) return false;
            h.EditScore(ability,score,progress);
            ResetJourney(h);
            return true;
        }

        public bool DevSetTraining(string id,Activity subject,int points)
        {
            var h=EditableHero(id);
            if (h==null || !Prototype.IsTraining(subject) || points<0 || points>h.SkillLimit ||
                h.SkillFor(subject)==points) return false;
            h.EditTraining(subject,points);
            ResetJourney(h);
            return true;
        }

        public bool DevToggleFeat(string id,Perk perk)
        {
            var h=EditableHero(id);
            if (h==null || !Enum.IsDefined(typeof(Perk),perk) || Perks.Class(perk)!=h.Role) return false;
            if (!h.ownedPerks.Remove(perk))
            {
                if (h.ownedPerks.Count>=h.Level-1) return false;
                h.ownedPerks.Add(perk);
            }
            ResetJourney(h);
            return true;
        }

        public bool DevSetMorale(string id,int morale)
        {
            var h=EditableHero(id);
            if (h==null || morale < -Prototype.MoraleLimit || morale>Prototype.MoraleLimit) return false;
            h.Morale=morale;
            return true;
        }

        public bool DevSetMotivation(string id,int? motivation)
        {
            var h=EditableHero(id);
            if (h==null || motivation < -1 || motivation>1) return false;
            h.MotivationOverride=motivation;
            return true;
        }

        public bool DevSetAmbition(string id,Activity interest)
        {
            var h=EditableHero(id);
            if (h==null || !Prototype.IsTraining(interest)) return false;
            h.Interest=interest;
            return true;
        }

        public bool DevSetMentor(string id,string mentorId) =>
            EditableHero(id)!=null && AssignMentor(id,mentorId);
    }

    public sealed partial class Hero
    {
        public int OpeningScore(Ability ability) => startingScores[(int)ability];

        internal void EditTraining(Activity subject,int points)
        {
            Skill+=points-SkillFor(subject);
            practice[subject]=(points,SessionsFor(subject));
        }

        internal void EditScore(Ability ability,int score,int progress)
        {
            stats[(int)ability]=new Stat(score,progress);
            DiscardCappedProgress();
        }

        void DiscardCappedProgress()
        {
            for (int i=0;i<stats.Length;i++)
                if (stats[i].Progress>0 && stats[i].Score>=TrainingCap((Ability)i))
                    stats[i]=new Stat(stats[i].Score);
        }

        internal void EditLevel(int level)
        {
            bool lower=level<Level;
            Level=level;
            Experience=Prototype.LevelThreshold(level-1);
            Charges=MaxCharges;
            if (!lower) return;

            // On demotion keep the earliest chosen feats and prioritize
            // the hero's strongest opening scores when the budget shrinks.
            if (ownedPerks.Count>=level) ownedPerks.RemoveRange(level-1,ownedPerks.Count-level+1);
            foreach (var subject in Prototype.Trainings)
                if (SkillFor(subject)>SkillLimit) EditTraining(subject,SkillLimit);
            int left=Prototype.IncreaseBudget(level);
            foreach (int i in Enumerable.Range(0,stats.Length).OrderByDescending(i=>startingScores[i]))
            {
                int limit=Math.Min(startingScores[i]+Math.Min(left,Prototype.AbilityAllowance(level)),
                    Prototype.AbilityMaximum(level));
                limit=Math.Max(startingScores[i],limit);
                if (stats[i].Score>limit) stats[i]=new Stat(limit);
                left-=stats[i].Score-startingScores[i];
            }
            DiscardCappedProgress();
        }
    }
}
