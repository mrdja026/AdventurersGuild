using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void EditorChecks()
    {
        const string id="milos";
        const Activity task=Activity.Shields;
        static void Locked(GuildWeek session)
        {
            Require(session.DevMotivation(id)==null && !session.DevSetMotivation(id,1) &&
                !session.DevSetMorale(id,4) && !session.DevSetMentor(id,"iva") &&
                !session.DevSetLevel(id,4) && !session.DevSetTraining(id,task,7) &&
                !session.DevSetAmbition(id,Activity.Archery) && !session.DevToggleFeat(id,Perk.IronHide) &&
                !session.DevSetScore(id,Ability.Strength,16),"Editor must stay locked");
        }

        var live=GuildWeek.NewCampaign(92);
        var save=live.Save();
        Locked(live);
        var g=GuildWeek.DevCopy(live);
        var h=g.Heroes.Single(hero=>hero.Id==id);
        Require(!g.DevSetLevel(id,0) && !g.DevSetLevel(id,6) && !g.DevSetLevel(null,2) &&
            !g.DevSetTraining(id,Activity.Clinic,100) && !g.DevSetTraining(id,task,-1) &&
            !g.DevSetTraining(id,task,h.SkillLimit+1) && !g.DevToggleFeat(id,Perk.Sentinel) &&
            !g.DevSetScore(id,Ability.Strength,14) && !g.DevSetScore(id,Ability.Strength,18) &&
            !g.DevSetScore(id,Ability.Strength,17,1) &&
            !g.DevSetScore(id,Ability.Strength,15,Prototype.AbilityThreshold),"Editor accepted an illegal value");
        Require(g.DevSetScore(id,Ability.Strength,16,Prototype.AbilityThreshold-1) &&
            g.DevSetTraining(id,task,Prototype.SkillThreshold(1)-1) && h.SessionsFor(task)==0 &&
            g.Forecast().Heroes[0].Skill==h.Skill,"Test points must not fabricate practice");
        Require(g.DevSetMorale(id,4) && !g.DevSetMorale(id,5) && g.DevSetAmbition(id,task) &&
            !g.DevSetAmbition(id,Activity.Idle) && g.DevSetMentor(id,"iva") && !g.DevSetMentor("iva",id) &&
            !g.DevSetMentor(id,id) && !g.DevSetMentor(id,"unknown") &&
            !g.DevSetMotivation(id,2) && g.DevSetMotivation(id,1) && g.DevFixedMotivation(id) &&
            g.DevMotivation(id)==1,"Trial context or circular pairing");
        // The founder misses one of 21 orders at the scripted gate.
        Require(g.DevAdvance(id,7,task) && h.TrainedBonus(task)>=1 && h[Ability.Strength].Score==17 &&
            h.SessionsFor(task)==20 && h.Development.Sum(w=>w.Sessions(task))==20,"Edited values in the week trial");
        Require(g.DevSetMentor(id,"") && g.DevSetMotivation(id,null) && !g.DevFixedMotivation(id) &&
            h.Development.Sum(w=>w.Sessions(task))==20,"Trait changes erased completed weeks");
        Require(g.DevSetLevel(id,5) && h.Experience==Prototype.LevelThreshold(4) &&
            h.Charges==h.MaxCharges && g.DevSetScore(id,Ability.Strength,19) &&
            g.DevSetScore(id,Ability.Dexterity,15) && h.RemainingIncreases==0 &&
            !g.DevSetScore(id,Ability.Charisma,13) && g.DevSetTraining(id,task,h.SkillLimit) &&
            h.TrainedBonus(task)==3 && !g.DevToggleFeat(id,Perk.Mercy) &&
            !g.DevToggleFeat(id,(Perk)999),"Level, class or shared upgrade budget");
        foreach (var perk in new[]{Perk.Bulwark,Perk.IronHide,Perk.Sentinel,Perk.LastStand})
            Require(g.DevToggleFeat(id,perk),"Manual class feat");
        Require(!g.DevToggleFeat(id,Perk.ShieldSpike) && g.DevToggleFeat(id,Perk.Sentinel) &&
            g.DevToggleFeat(id,Perk.ShieldSpike) && h.Perks.Distinct().Count()==4 &&
            h.Milestones.Count(e=>e.IsFeat)==4,"Replacing a chosen feat");
        Require(g.DevSetLevel(id,1) && h.Experience==0 && h.Perks.Count==0 && h.Milestones.Count==1 &&
            h.TrainedBonus(task)==2 && h.SkillFor(task)==h.SkillLimit && h.Skill==h.SkillLimit &&
            h[Ability.Strength].Score==17 && h.RemainingIncreases==0 &&
            h.Development.Count==1 && h.Development[0].Rank(task)==2,"Demotion and refreshed history");
        Require(g.Dispatch(g.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.Never),"Editor departure");
        Locked(g);
        g.EndDay();
        Require(g.OnQuest,"Editor departure at dawn");
        Locked(g);
        Require(save.SequenceEqual(live.Save()),"Playtest editor changed the original guild");
    }
}
