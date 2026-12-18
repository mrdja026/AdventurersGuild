using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    bool devEditorPage;
    Ability devAbility;
    int devEditTab, devLowerLevel;
    static readonly string[] EditTabs={"Scores","Skills","Feats","Traits"};
    static readonly string[] DriveLabels={"Low","Steady","High"};
    static readonly Perk[] AllFeats=(Perk[])System.Enum.GetValues(typeof(Perk));

    bool OpenDevEditor()
    {
        var subject=devSubject;
        if (!CopyForTest() || !Game.IsPlaytest) return false;
        devSubject=subject;
        devAbility=Prototype.Focus(subject);
        devEditorPage=true;
        devCampaignPage=devBattlePage=false;
        devLowerLevel=0;
        devConfirm=DevAction.None;
        devStatus="";
        return true;
    }

    void EditedHero(bool changed)
    {
        if (!changed) return;
        devReport=devStatus="";
        forecastSource=null;
        lastPractice=default;
        lastDrills=0;
        ResetLifeSelection();
    }

    void DevEditor(Hero h)
    {
        RosterFigure(new Rect(599,127,53,44),h);
        Text(653,128,239,40,h.Name+"   ·   "+h.Role,17,Ink,true);
        Text(881,128,122,40,"Level "+h.Level,17,Oxblood,true,TextAnchor.MiddleRight);
        for (int i=0;i<EditTabs.Length;i++)
            if (TrialButton(601+i*102,173,96,EditTabs[i],true,devEditTab==i))
            {
                devEditTab=i;
                devLowerLevel=0;
            }
        switch (devEditTab)
        {
            case 0: EditScores(h); break;
            case 1: EditSkills(h); break;
            case 2: EditFeats(h); break;
            case 3: EditTraits(h); break;
        }
        Rule(601,524,402);
        MenuLabel(602,529,400,47,devEditTab==3 ?
            "Motivation is visible only in this trial. Pairings apply to future practice and expeditions." :
            "Trial only. Editing scores, levels, skills or feats starts a new Journey for this hero.",14,Oxblood,true);
    }

    // Reuse the field manual's illustrated class plates beside the relevant
    // practice and level. Each row has a separate icon for the six abilities.
    void EditorIcon(int x,int y,int size,Role role,int row)
    {
        if (Event.current.type!=EventType.Repaint) return;
        int index=(int)role;
        if (!skillPlates[index]) skillPlates[index]=GuildEngraving.SkillPlate(role);
        float width=1f/Battle.Skills(role).Count;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),skillPlates[index],new Rect(row*width,0,width,1));
    }

    void EditScores(Hero h)
    {
        Text(601,216,95,33,"Class level",15,Ink,true);
        for (int i=1;i<=Prototype.MaxLevel;i++)
            if (TrialButton(701+(i-1)*61,216,57,i.ToString(),true,i==h.Level))
            {
                devLowerLevel=i<h.Level ? i : 0;
                if (i>h.Level) EditedHero(Game.DevSetLevel(h.Id,i));
                return;
            }
        if (devLowerLevel>0)
        {
            ScriptTitle(601,285,402,42,"Lower to level "+devLowerLevel+"?",23);
            MenuLabel(620,334,364,78,"This removes later feats and powers, lowers XP and trims skill and ability gains to the new limits.",16,Ink,true);
            if (TrialButton(601,436,196,"Cancel",true)) devLowerLevel=0;
            if (TrialButton(803,436,200,"Lower level",true,true))
            {
                EditedHero(Game.DevSetLevel(h.Id,devLowerLevel));
                devLowerLevel=0;
            }
            return;
        }
        for (int i=0;i<6;i++)
        {
            int x=601+i%3*136,y=260+i/3*49;
            var ability=(Ability)i;
            bool active=ability==devAbility;
            var r=new Rect(x,y,130,44);
            if (Hit(r,active ? Malachite : Wash)) devAbility=ability;
            Border(r,active ? Pine : OrderLine);
            var icon=ability switch
            {
                Ability.Strength=>Role.Barbarian, Ability.Dexterity=>Role.Rogue,
                Ability.Constitution=>Role.Fighter, Ability.Intelligence=>Role.Wizard,
                Ability.Wisdom=>Role.Cleric, _=>Role.Ranger
            };
            EditorIcon(x+2,y+3,38,icon,2);
            Text(x+44,y,44,44,Prototype.StatLabel(ability),14,active ? Paper : Sepia,true);
            Text(x+88,y,33,44,h[ability].Score.ToString(),19,active ? Gold : Ink,true,TextAnchor.MiddleRight);
        }
        int floor=h.OpeningScore(devAbility), ceiling=h.TrainingCap(devAbility);
        var stat=h[devAbility];
        var score=stat.Score;
        if (TrialButton(601,363,45,"−",score>floor)) EditedHero(Game.DevSetScore(h.Id,devAbility,score-1));
        if (TrialButton(958,363,45,"+",score<ceiling)) EditedHero(Game.DevSetScore(h.Id,devAbility,score+1));
        MenuLabel(648,363,308,33,$"{devAbility}   ·   {floor} to {ceiling}   ·   {h.RemainingIncreases} left",15,Ink);
        if (score>=ceiling)
        {
            MenuLabel(611,408,382,91,"At the current training limit. Lower the score or raise the hero’s level to edit progress.",15,Sepia,true);
            return;
        }
        MenuLabel(601,400,402,26,$"Progress toward {score+1}   ·   {stat.Progress} / {stat.Threshold}",15,Fern);
        int updated=EditPoints(432,stat.Progress,stat.Threshold-1);
        if (updated!=stat.Progress) EditedHero(Game.DevSetScore(h.Id,devAbility,score,updated));
    }

    // Click the rail to jump to any region, then adjust exact points.
    int EditPoints(int y,int value,int maximum,bool skill=false)
    {
        var rail=new Rect(605,y,394,20);
        int next=value;
        if (GUI.Button(rail,GUIContent.none,GUIStyle.none))
            next=Mathf.RoundToInt(maximum*Mathf.InverseLerp(rail.x,rail.xMax,Event.current.mousePosition.x));
        SkillMeter(605,y+8,394,value,maximum);
        if (skill)
            for (int rank=1;rank<3 && Prototype.SkillThreshold(rank)<maximum;rank++)
                Fill(new Rect(605+394*Prototype.SkillThreshold(rank)/maximum,y+6,2,8),Oxblood);
        Diamond(605+394f*value/maximum,y+10,11,Oxblood);
        for (int i=0;i<6;i++)
        {
            int delta=i switch {0=>-100,1=>-10,2=>-1,3=>1,4=>10,_=>100};
            if (TrialButton(601+68*i,y+30,62,delta.ToString("+0;-0;0"),delta<0 ? value>0 : value<maximum))
                next=Mathf.Clamp(value+delta,0,maximum);
        }
        return next;
    }

    void EditSkills(Hero h)
    {
        if (TrialButton(601,223,45,"‹",true)) CycleDevSubject(-1);
        if (TrialButton(958,223,45,"›",true)) CycleDevSubject(1);
        var subject=devSubject;
        var specialist=Prototype.Specialist(subject);
        EditorIcon(655,215,50,specialist,2);
        Text(716,215,235,25,Prototype.Label(subject),17,Ink,true);
        Text(716,240,235,25,specialist+"   ·   "+Prototype.Focus(subject),14,Sepia);
        Rule(601,275,402);
        var rank=h.TrainedBonus(subject);
        int points=h.SkillFor(subject);
        Text(601,290,107,33,"Proficiency",15,Ink,true);
        for (int i=0;i<=3;i++)
        {
            int threshold=Prototype.SkillThreshold(i);
            if (TrialButton(717+i*73,290,67,"+"+i,threshold<=h.SkillLimit,rank==i))
                EditedHero(Game.DevSetTraining(h.Id,subject,threshold));
        }
        MenuLabel(601,337,402,27,$"{points} / {h.SkillLimit} skill points",17,Ink);
        MenuLabel(601,367,402,25,points>=h.SkillLimit ? "At the current level’s limit" :
            $"+{rank+1} at {Prototype.SkillThreshold(rank+1)} points",15,Fern);
        int next=EditPoints(398,points,h.SkillLimit,true);
        if (next!=points) EditedHero(Game.DevSetTraining(h.Id,subject,next));
        MenuLabel(601,471,402,38,"Click the bar or set an exact rank. Use Training to run seven days with this subject.",14,Sepia,true);
    }

    void EditFeats(Hero h)
    {
        var taken=h.Perks;
        int limit=h.Level-1;
        EditorIcon(601,211,34,h.Role,h.Level+1);
        Text(642,212,251,32,Battle.Skills(h.Role)[h.Level+1].Name+"   ·   automatic",14,Ink,true);
        Text(881,212,122,32,$"{taken.Count} / {limit} feats",15,Oxblood,true,TextAnchor.MiddleRight);
        int y=251;
        foreach (var feat in AllFeats)
        {
            if (Perks.Class(feat)!=h.Role) continue;
            bool owned=false;
            foreach (var choice in taken) if (choice==feat) owned=true;
            if (TrialButton(601,y,139,Perks.Name(feat),owned || taken.Count<limit,owned))
            {
                EditedHero(Game.DevToggleFeat(h.Id,feat));
                return;
            }
            Text(750,y-3,253,39,Perks.Description(feat),14,Ink,false,TextAnchor.MiddleLeft,true);
            y+=40;
        }
        MenuLabel(601,490,402,26,limit==0 ? "The first feat unlocks at level 2." :
            "Select a feat to add it or remove it.",14,Sepia);
    }

    void EditTraits(Hero h)
    {
        Text(601,218,150,33,"Morale",15,Ink,true);
        if (TrialButton(766,218,39,"−",h.Morale > -GuildWeek.DevMoraleLimit))
            EditedHero(Game.DevSetMorale(h.Id,h.Morale-1));
        if (TrialButton(964,218,39,"+",h.Morale<GuildWeek.DevMoraleLimit))
            EditedHero(Game.DevSetMorale(h.Id,h.Morale+1));
        string mood=h.Morale>=Prototype.HighMorale ? "High" : h.Morale<=Prototype.LowMorale ? "Low" : "Steady";
        MenuLabel(807,218,155,33,$"{mood}   {h.Morale:+0;-0;0}",16,Fern);
        int tier=Game.DevMotivation(h.Id).Value;
        Text(601,261,402,29,"Motivation   ·   "+DriveLabels[tier+1],15,Ink,true);
        for (int i=0;i<4;i++)
        {
            bool auto=!Game.DevFixedMotivation(h.Id);
            if (TrialButton(601+102*i,292,96,i==0 ? "Auto" : DriveLabels[i-1],true,auto ? i==0 : i==tier+2))
                EditedHero(Game.DevSetMotivation(h.Id,i==0 ? (int?)null : i-2));
        }
        Text(601,341,115,33,"Ambition",15,Ink,true);
        EditorIcon(751,338,39,Prototype.Specialist(h.Interest),2);
        MenuLabel(790,341,164,33,Prototype.Label(h.Interest),15,Ink);
        if (TrialButton(707,341,39,"‹",true)) ChangeInterest(h,-1);
        if (TrialButton(964,341,39,"›",true)) ChangeInterest(h,1);
        Rule(601,390,402);
        Text(601,408,102,33,"Mentor",15,Ink,true);
        if (TrialButton(707,408,39,"‹",true)) ChangeMentor(h,-1);
        if (TrialButton(964,408,39,"›",true)) ChangeMentor(h,1);
        var mentor=h.MentorId=="" ? null : Member(h.MentorId);
        if (mentor!=null) RosterFigure(new Rect(747,400,59,50),mentor);
        MenuLabel(801,408,154,33,mentor?.Name ?? "No mentor",16,Ink);
        string comparison=mentor==null ? "Choose a mentor and schedule the same practice for both heroes." :
            $"{Prototype.Label(devSubject)}   ·   {h.Name} +{h.TrainedBonus(devSubject)}    /    {mentor.Name} +{mentor.TrainedBonus(devSubject)}";
        MenuLabel(609,455,386,50,comparison,15,Fern,true);
    }

    void ChangeInterest(Hero h,int direction)
    {
        var subjects=Prototype.Trainings;
        for (int i=0;i<subjects.Count;i++)
            if (subjects[i]==h.Interest)
            {
                EditedHero(Game.DevSetAmbition(h.Id,subjects[(i+subjects.Count+direction)%subjects.Count]));
                return;
            }
    }

    void ChangeMentor(Hero h,int direction)
    {
        var people=Game.Heroes;
        int index=0;
        while (index<people.Count && people[index].Id!=h.MentorId) index++;
        for (int i=0;i<people.Count;i++)
        {
            index=(index+people.Count+1+direction)%(people.Count+1);
            string id=index==people.Count ? "" : people[index].Id;
            if (!Game.CanAssignMentor(h.Id,id)) continue;
            EditedHero(Game.DevSetMentor(h.Id,id));
            return;
        }
    }
}
