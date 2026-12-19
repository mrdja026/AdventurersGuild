using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    bool devBattlePage, devCampaignPage;

    // All mutating controls delegate to the playtest session. The ledger can
    // still be browsed when a party is away, including during a live fight.
    bool TrialButton(int x,int y,int width,string title,bool enabled,bool primary=false)
    {
        var rect=new Rect(x,y,width,33);
        if (enabled) return BookButton(rect,title,primary);
        Border(rect,OrderLine);
        MenuLabel(x,y,width,33,title,14,PageTrim);
        return false;
    }

    void DevPanel()
    {
        // Keep permanent campaign confirmation isolated from the test controls.
        bool enabled=GUI.enabled;
        if (devConfirm!=DevAction.None) GUI.enabled=false;
        TrialControls();
        GUI.enabled=enabled;
        if (leaf!=Leaf.DevTools) return;
        TrialPages();
    }

    void TrialControls()
    {
        WaxSeal(145,110,22,"F2");
        ScriptTitle(176,85,288,44,"Playtest roster",28);
        MenuLabel(115,132,402,22,"Roster and battle trials use a temporary copy.",15,Malachite);
        Rule(115,159,402);

        Text(116,166,143,33,"New roster level",15,Ink,true);
        int width=257/Prototype.MaxLevel;
        for (int level=1;level<=Prototype.MaxLevel;level++)
            if (TrialButton(262+(level-1)*width,166,width-4,level.ToString(),DevCanStart,level==devLevel))
                devLevel=level;

        if (TrialButton(115,206,126,"Founders",DevCanStart)) DevFresh(DevPreset.Founders);
        if (TrialButton(247,206,138,"Standard array",DevCanStart,true)) DevFresh(DevPreset.Standard);
        if (TrialButton(391,206,126,"Random heroes",DevCanStart)) DevFresh(DevPreset.Random);
        TrialRoster();

        Text(116,483,168,33,"Seed   "+devSeed,15,Fern,true);
        if (TrialButton(286,483,96,"New seed",DevCanStart)) RollDevSeed();
        if (TrialButton(388,483,129,"Clear roster",DevCanStart && !devEmpty)) DevClearRoster();
        Rule(115,524,402);
        if (TrialButton(115,534,194,DevActive ? "Resume trial   ·   F2" : "Close   ·   F2",!devEmpty,true))
        {
            DevClose();
            return;
        }
        if (TrialButton(315,534,202,"Return to campaign",DevActive))
            DevDone();
    }

    void TrialPages()
    {
        if (TrialButton(601,91,96,"Training",true,!devBattlePage && !devCampaignPage && !devEditorPage))
        {
            devBattlePage=devCampaignPage=devEditorPage=false;
            devConfirm=DevAction.None;
        }
        if (TrialButton(703,91,96,"Editor",DevCanEdit,devEditorPage)) OpenDevEditor();
        if (TrialButton(805,91,96,"Battle",true,devBattlePage))
        {
            devBattlePage=true;
            devCampaignPage=devEditorPage=false;
            devConfirm=DevAction.None;
        }
        if (TrialButton(907,91,96,"Campaign",true,devCampaignPage))
        {
            devCampaignPage=true;
            devBattlePage=devEditorPage=false;
        }
        if (devCampaignPage)
        {
            DevCampaignPanel();
            return;
        }
        if (devBattlePage) TrialBattle();
        else if (devEmpty || (uint)devHero>=(uint)Game.Heroes.Count)
        {
            ScriptTitle(601,268,402,46,"No hero selected",23);
            MenuLabel(617,320,370,56,"Choose a roster on the left to compare training progress.",16,Sepia,true);
        }
        else if (devEditorPage && DevCanEdit && Game.IsPlaytest)
        {
            DevEditor(Game.Heroes[devHero]);
            return;
        }
        else TrialTraining(Game.Heroes[devHero]);

        Rule(601,524,402);
        string hint=devBattlePage ? "Reroll the seed to try a different company." :
            "Select a hero on the left to inspect their training.";
        MenuLabel(602,529,400,47,string.IsNullOrEmpty(devStatus) ? hint : devStatus,15,Oxblood,true);
    }

    void TrialRoster()
    {
        if (devEmpty)
        {
            ScriptTitle(115,289,402,47,"The roll is empty",23);
            MenuLabel(127,341,378,57,"Choose Founders, Standard array or Random heroes to fill the six places.",16,Sepia,true);
            return;
        }
        Text(118,242,102,22,"HERO",12,Oxblood,true);
        Text(228,242,78,22,"CLASS",12,Sepia,true);
        MenuLabel(303,242,28,22,"LV",12,Sepia);
        for (int a=0;a<6;a++)
            MenuLabel(331+31*a,242,31,22,Prototype.StatLabel((Ability)a),12,Sepia);

        // Keep the form selector clear of the seventh row after a Riverside hire.
        int step=Game.Heroes.Count>6 ? 25 : 30;
        int height=step-1;
        for (int i=0;i<Game.Heroes.Count;i++)
        {
            var hero=Game.Heroes[i];
            bool active=i==devHero;
            int y=265+step*i;
            var row=new Rect(115,y,402,height);
            if (Hit(row,active ? Malachite : Wash)) SelectDevHero(i);
            RosterFigure(new Rect(109,y,42,height),hero);
            Text(147,y,80,height,hero.Name,14,active ? Paper : Ink,true);
            Text(228,y,76,height,hero.Role.ToString(),13,active ? Paper : Sepia);
            MenuLabel(303,y,28,height,hero.Level.ToString(),14,active ? Gold : Oxblood);
            for (int a=0;a<6;a++)
                MenuLabel(331+31*a,y,31,height,hero[(Ability)a].Score.ToString(),14,active ? Paper : Ink);
        }

        int ranger=DevRangerIndex();
        if (ranger<0) return;
        bool available=RangerLook.Available;
        bool enabled=DevActive || DevCanEdit;
        Text(116,447,143,33,available ? "Form · "+Game.Heroes[ranger].Name : "Forms unavailable",14,Fern,true);
        if (TrialButton(262,447,81,"Original",enabled,RangerLook.Mode==0)) DevRangerForm(0);
        if (TrialButton(349,447,81,"Ranger",enabled && available,RangerLook.Mode==1)) DevRangerForm(1);
        if (TrialButton(436,447,81,"Kaede",enabled && available,RangerLook.Mode==2)) DevRangerForm(2);
    }

    void TrialTraining(Hero hero)
    {
        Text(601,132,204,34,$"{hero.Name}   ·   Lv {hero.Level}",18,Ink,true);
        string remaining=hero.RemainingIncreases==1 ? "1 ability increase left" :
            hero.RemainingIncreases+" ability increases left";
        Text(805,132,198,34,remaining,15,hero.RemainingIncreases==0 ? Oxblood : Sepia,true,TextAnchor.MiddleRight);
        if (TrialButton(601,172,43,"‹",DevCanEdit)) CycleDevSubject(-1);
        if (TrialButton(960,172,43,"›",DevCanEdit)) CycleDevSubject(1);
        var focus=Prototype.Focus(devSubject);
        MenuLabel(646,166,312,21,$"{Prototype.Label(devSubject)}   ·   {Prototype.StatLabel(focus)}",16,Ink);
        int skill=hero.SkillFor(devSubject);
        int rank=hero.TrainedBonus(devSubject);
        int next=skill>=hero.SkillLimit ? hero.SkillLimit : Prototype.SkillThreshold(rank+1);
        MenuLabel(646,186,312,21,$"{skill} / {next} points   ·   Proficiency +{rank}",
            14,skill>=hero.SkillLimit ? Oxblood : Malachite);
        int start=skill>=hero.SkillLimit ? 0 : Prototype.SkillThreshold(rank);
        SkillMeter(689,206,226,skill-start,next-start);

        for (int i=0;i<6;i++)
        {
            var ability=(Ability)i;
            var stat=hero[ability];
            int limit=hero.TrainingCap(ability);
            int x=601+i%3*136, y=214+i/3*62;
            var box=new Rect(x,y,130,57);
            if (ability==focus) Fill(box,Wash);
            Border(box,ability==focus ? Oxblood : OrderLine);
            Text(x+6,y+1,69,25,Prototype.StatLabel(ability)+"  "+stat.Score,15,Ink,true);
            Text(x+71,y+1,53,25,"Limit "+limit,13,Sepia,false,TextAnchor.MiddleRight);
            bool capped=stat.Score>=limit;
            Fill(new Rect(x+6,y+27,118,4),Sage);
            float fraction=capped ? 1 : (float)stat.Progress/stat.Threshold;
            Fill(new Rect(x+6,y+27,118*fraction,4),capped ? Oxblood : Malachite);
            MenuLabel(x,y+33,130,22,capped ? "At training limit" : $"{stat.Progress} / {stat.Threshold}",14,capped ? Oxblood : Malachite);
        }
        MenuLabel(601,339,402,59,string.IsNullOrEmpty(devReport) ?
            "Advance the weekly plan or repeat the selected practice to compare drills, skill and score gains." : devReport,14,Ink,true);

        if (TrialButton(601,403,113,"Plan 1 day",DevCanEdit)) DevAdvance(1,false);
        if (TrialButton(720,403,118,"Plan 7 days",DevCanEdit)) DevAdvance(7,false);
        if (TrialButton(844,403,159,"Practice 7 days",DevCanEdit,true)) DevAdvance(7,true);
        if (TrialButton(601,445,195,"Raise one level",DevCanEdit && hero.Level<Prototype.MaxLevel)) DevPromote();
        if (TrialButton(802,445,201,"Clear all training",DevCanEdit)) DevClearTraining();
        MenuLabel(610,481,384,39,"Clearing restores opening scores and removes all practice gains for every hero.",14,Sepia,true);
    }

    void TrialBattle()
    {
        if (Event.current.type==EventType.Repaint)
        {
            if (!questPlate) questPlate=GuildEngraving.DrawQuest();
            GUI.DrawTexture(new Rect(601,142,402,130),questPlate);
        }
        MenuLabel(601,278,402,24,"THE SILENT WATCH",13,Oxblood);
        for (int i=0;i<3;i++)
        {
            var option=(Posting)i;
            if (TrialButton(601+i*136,309,130,PostingName(option),DevCanStart,devPosting==option))
                devPosting=option;
        }
        MenuLabel(606,349,392,56,"A random party draws four of six freshly rolled heroes at the selected level. Pending perks are picked automatically.",14,Ink,true);
        if (TrialButton(601,414,402,"Battle with random heroes",DevCanStart,true))
        {
            DevFight(true);
            return;
        }
        if (TrialButton(601,454,402,"Battle with current party",DevCanEdit))
        {
            DevFight(false);
            return;
        }
        MenuLabel(601,491,402,27,"Watch the heroes fight on their own.",14,Sepia);
    }
}
