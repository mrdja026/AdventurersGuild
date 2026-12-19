using System;
using System.IO;
using System.Linq;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    GuildWeek liveGuild;
    bool liveInCampaign, devEmpty;
    Leaf devOrigin;
    int devLevel=1, devHero, devSeed=39;
    Posting devPosting;
    Activity devSubject=Activity.Restoration;
    string devReport="", devStatus="";
    bool DevActive => liveGuild!=null;
    bool DevCanStart => devEmpty || (!Game.OnQuest && Game.Phase!=TripPhase.Pending);
    bool DevCanEdit => !devEmpty && DevCanStart;

    void DevRibbon()
    {
        if (!DevActive || Event.current.type!=EventType.Repaint) return;
        float y=InCourtyard || WatchingBattle ? Screen.height*.17f : Screen.height*.48f;
        Fill(new Rect(0,y,31,62),Oxblood);
        MenuLabel(0,y+2,31,26,"F2",14,Gold);
        MenuLabel(0,y+28,31,28,"Test",12,Paper);
    }

    void ToggleDev()
    {
        if (leaf==Leaf.DevTools) { DevClose(); return; }
        if (leaf!=Leaf.Title && leaf!=Leaf.Pause && leaf!=Leaf.Closed) return;
        devOrigin=leaf;
        devCampaignPage=devEditorPage=false;
        devConfirm=DevAction.None;
        devStatus=DevCanEdit ? "" : "Orders sealed. Return home before changing the roster.";
        if (!DevActive) SelectDevHero(selected);
        else if ((uint)devHero>=(uint)Game.Heroes.Count) SelectDevHero(0);
        TurnTo(Leaf.DevTools);
    }

    void DevClose()
    {
        if (devEmpty) { DevDone(); return; }
        devConfirm=DevAction.None;
        if (DevActive)
        {
            if (!WatchingBattle && devHero<Game.Heroes.Count) PickMember(devHero);
            ResumeGame();
        }
        else TurnTo(devOrigin);
    }

    void SelectDevHero(int index)
    {
        devHero=Mathf.Clamp(index,0,Game.Heroes.Count-1);
        devSubject=Game.Heroes[devHero].Interest;
        devAbility=Prototype.Focus(devSubject);
        devLowerLevel=0;
        devReport="";
    }

    int DevRangerIndex()
    {
        // Display names are randomized. The founder's model ID stays fixed.
        for (int i=0;i<Game.Heroes.Count;i++)
            if (Game.Heroes[i].Id=="tara") return i;
        return -1;
    }

    void DevRangerForm(int mode)
    {
        if (leaf!=Leaf.DevTools || devEmpty || devConfirm!=DevAction.None ||
            (uint)mode>2 || (mode!=0 && !RangerLook.Available)) return;
        int ranger=DevRangerIndex();
        // Only an existing trial can change appearance during a sealed expedition.
        if (ranger<0 || (!DevActive && !CopyForTest())) return;
        RangerLook.Mode=mode;
        SelectDevHero(ranger);
        if (!WatchingBattle)
        {
            ShowCourtyard(false);
            Go(Chapter.Heroes);
        }
        devStatus=WatchingBattle ? "Press F2 to resume the battle." :
            "Press F2 to see "+Game.Heroes[ranger].Name+" on the Heroes page.";
    }

    void CycleDevSubject(int direction)
    {
        var subjects=Prototype.Trainings;
        int i=0;
        while (i<subjects.Count && subjects[i]!=devSubject) i++;
        devSubject=subjects[(i+subjects.Count+direction)%subjects.Count];
        devReport="";
    }

    void RollDevSeed()
    {
        devSeed=(Guid.NewGuid().GetHashCode()&int.MaxValue)%1000000;
        devStatus="New seed for the next roster or random battle.";
    }

    void UseDevGuild(GuildWeek test)
    {
        if (!DevActive)
        {
            liveGuild=Game;
            liveInCampaign=inCampaign;
        }
        devEmpty=false;
        inCampaign=true;
        SetCampaign(test);
        forecastSource=null;
        lastPractice=default;
        lastDrills=0;
        SelectDevHero(devHero);
    }

    void DevDone()
    {
        if (!DevActive) return;
        RangerLook.Mode=1;
        var original=liveGuild;
        liveGuild=null;
        devEmpty=false;
        devConfirm=DevAction.None;
        devReport=devStatus="";
        devCampaignPage=devBattlePage=devEditorPage=false;
        forecastSource=null;
        SetCampaign(original);
        if (liveInCampaign) ResumeGame();
        else OpenTitle();
    }

    void DevFresh(DevPreset preset)
    {
        if (!DevCanStart) return;
        UseDevGuild(GuildWeek.DevRoster(preset,devSeed,devLevel));
        devStatus="Fresh test roster. F2 resumes this trial.";
    }

    bool CopyForTest()
    {
        if (!DevCanEdit) return false;
        if (DevActive) return true;
        var copy=GuildWeek.DevCopy(Game);
        if (copy==null) return false;
        UseDevGuild(copy);
        return true;
    }

    void DevClearRoster()
    {
        if (!DevCanEdit) return;
        UseDevGuild(GuildWeek.DevRoster(DevPreset.Standard,devSeed));
        // The empty roll lives only in the modal. Never present an empty
        // company to the courtyard, planner or expedition simulation.
        devEmpty=true;
        devReport="";
        devStatus="Test roster cleared. Pick a new company or return.";
    }

    void DevClearTraining()
    {
        if (!CopyForTest() || !Game.ClearDevTraining()) return;
        forecastSource=null;
        lastPractice=default;
        lastDrills=0;
        previous=openingWeek=null;
        summary=comparison=null;
        devReport="";
        devStatus="Practice and attributes reset. Levels, perks and plans kept.";
    }

    void DevPromote()
    {
        if (!CopyForTest()) return;
        var hero=Game.Heroes[devHero];
        if (!Game.DevPromote(hero.Id)) return;
        forecastSource=null;
        devStatus=$"{hero.Name} reached level {hero.Level}. Open Heroes to pick a perk.";
        devReport="";
    }

    void DevAdvance(int days,bool repeat)
    {
        var subject=devSubject;
        if (!CopyForTest()) return;
        devSubject=subject;
        var h=Game.Heroes[devHero];
        var ability=Prototype.Focus(subject);
        var stat=h[ability];
        int before=stat.Score, prior=stat.Progress, skill=h.SkillFor(subject), start=Game.Ledger.Count;
        if (!Game.DevAdvance(h.Id,days,repeat ? subject : Activity.Idle)) return;
        int drills=0,sessions=0;
        for (int i=start;i<Game.Ledger.Count;i++)
        {
            var e=Game.Ledger[i];
            if (e.HeroId==h.Id && e.Activity==subject && e.Drills>0) { drills+=e.Drills; sessions++; }
        }
        devReport=$"{sessions} sessions   ·   {drills} drills   ·   Skill {skill} to {h.SkillFor(subject)}\n"+
            $"{ability} {before} to {stat.Score}   ·   Progress {prior} to {stat.Progress}";
        devStatus=repeat ? "Practised by day and rested at night. Weekly plan restored." :
            $"Advanced {days} day{(days==1?"":"s")} for the whole guild using the weekly plan.";
        forecastSource=null;
        bookSlot=Game.Block%GuildWeek.BlocksPerWeek;
        ReviewWeek();
    }

    void DevFight(bool random)
    {
        if (!DevCanStart) return;
        if (random) DevFresh(DevPreset.Random);
        if (!CopyForTest()) return;
        if (!Game.DevBattle(devPosting))
        {
            devStatus=Game.DispatchIssue(Game.Party.ToArray());
            return;
        }
        forecastSource=null;
        devStatus=devReport="";
        ResumeGame();
        OpenQuests();
        WatchBattle();
    }

    enum DevAction { None, Restart, Delete }
    DevAction devConfirm;

    void DevCampaignPanel()
    {
        const int x=601,w=402;
        ScriptTitle(x,151,w,46,"Campaign files",27);
        MenuLabel(x,201,w,50,"These actions affect your real campaign, including while a trial is open.",16,Oxblood,true);
        Rule(x,261,w);
        if (devConfirm==DevAction.None)
        {
            MenuLabel(x,276,w,49,"Start over with a level 1 guild, standard scores and new names. Keeps the last save as a backup.",15,Fern,true);
            if (BookButton(new Rect(x,332,w,41),"Clear campaign")) devConfirm=DevAction.Restart;
            MenuLabel(x,393,w,49,"Remove the campaign, its backup and any unfinished save. Settings stay intact.",15,Fern,true);
            if (BookButton(new Rect(x,450,w,41),"Delete saves")) devConfirm=DevAction.Delete;
        }
        else
        {
            bool deleting=devConfirm==DevAction.Delete;
            ScriptTitle(x,280,w,43,deleting ? "Delete all guild saves?" : "Replace the guild?",23);
            MenuLabel(x,336,w,81,deleting ?
                "This permanently erases this guild’s local save files, discards unsaved progress and returns to the title." :
                "The current campaign and unsaved changes will be replaced by a new guild. Any trial will end.",16,Ink,true);
            if (BookButton(new Rect(x,443,146,46),"Cancel",true)) devConfirm=DevAction.None;
            if (BookButton(new Rect(x+154,443,248,46),deleting ? "Permanently delete" : "Replace campaign"))
                ConfirmDevCampaign();
        }
        MenuLabel(x,512,w,50,devStatus,14,Oxblood,true);
    }

    void ConfirmDevCampaign()
    {
        var action=devConfirm;
        devConfirm=DevAction.None;
        if (action==DevAction.None) return;
        if (action==DevAction.Delete)
        {
            try
            {
                if (Directory.Exists(SaveDirectory))
                    foreach (var suffix in new[]{".tmp",".bak",""})
                        File.Delete(CampaignPath+suffix);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                devStatus="Could not remove every save. Check file access and retry.";
                return;
            }
            RangerLook.Mode=1;
            liveGuild=null;
            devEmpty=false;
            recovered=saveFailed=false;
            SetCampaign(GuildWeek.NewCampaign(devSeed));
            OpenTitle();
        }
        else
        {
            if (DevActive) DevDone();
            if (NewCampaign()) ResumeGame();
            else { TurnTo(Leaf.DevTools); devStatus=SaveMessage; }
        }
    }
}
