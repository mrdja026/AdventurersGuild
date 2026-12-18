using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    // A bookmark of -1 follows the newest record. Historical selections use
    // the underlying chronological index, so time can run while reading.
    int journeyWeek, journeyEvent, journeySubject, journeyLevel, trainingLeaf;
    bool chartRanks;
    bool ReadingJourney => lifePage==LifePage.Journey || lifePage==LifePage.Levels;

    void ResetJourney()
    {
        journeyWeek=journeyEvent=journeySubject=-1;
        journeyLevel=trainingLeaf=0;
        chartRanks=false;
    }

    void JourneySpread(Hero hero)
    {
        bool tree=lifePage==LifePage.Levels;
        BookHeading(68,$"{hero.Name}    /    {hero.Role}    /    LEVEL {hero.Level}",
            tree ? "Level tree" : "Development Journey");
        RosterFigure(new Rect(64,131,50,55),hero);
        if (tree) LevelTree(hero);
        else
        {
            DevelopmentChart(hero);
            JourneyEvents(hero);
            WeeklyTraining(hero);
        }
        if (BookButton(new Rect(68,496,187,36),"‹   Hero sheet")) OpenLife(LifePage.Scores);
        if (BookButton(new Rect(263,496,258,36),tree ? "Development Journey" : "Level tree",true))
            OpenLife(tree ? LifePage.Journey : LifePage.Levels);
        HeroNames();
    }

    void SetChartSubject(bool rank,int index)
    {
        chartRanks=rank;
        int count=rank ? Prototype.Trainings.Count : 6;
        journeySubject=(index+count)%count;
        TouchBookmark();
    }

    void SelectJourneyWeek(int index)
    {
        journeyWeek=index;
        trainingLeaf=0;
        TouchBookmark();
    }

    void DevelopmentChart(Hero hero)
    {
        int initial=(int)Prototype.Focus(hero.Interest);
        if (journeySubject<0) journeySubject=initial;
        if (BookButton(new Rect(68,201,222,34),"Ability scores",!chartRanks) && chartRanks)
            SetChartSubject(false,initial);
        if (BookButton(new Rect(299,201,222,34),"Skill ranks",chartRanks) && !chartRanks)
            SetChartSubject(true,InterestIndex(hero));
        if (BookButton(new Rect(68,243,46,32),"‹")) SetChartSubject(chartRanks,journeySubject-1);
        if (BookButton(new Rect(475,243,46,32),"›")) SetChartSubject(chartRanks,journeySubject+1);
        var subject=chartRanks ? Prototype.Trainings[journeySubject] : Activity.Idle;
        var ability=(Ability)journeySubject;
        ScriptTitle(117,240,355,39,chartRanks ? Prototype.Label(subject) : ability.ToString(),22);

        var weeks=hero.Development;
        if (weeks.Count==0)
        {
            MenuLabel(72,325,445,74,"Weekly bars appear as the guild records progress.",16,Fern,true);
            return;
        }
        const int across=8;
        int selectedWeek=journeyWeek<0 ? weeks.Count-1 : Mathf.Min(journeyWeek,weeks.Count-1);
        int end=weeks.Count-((weeks.Count-1-selectedWeek)/across)*across;
        int first=Mathf.Max(0,end-across);
        int Value(DevelopmentWeek week) => chartRanks ? week.Rank(subject) : week.Score(ability);
        int peak=1;
        for (int i=first;i<end;i++) peak=Mathf.Max(peak,Value(weeks[i]));

        // Draw from a true zero baseline. The figures above each column are
        // earned scores or whole ranks, never projected gains or partial ranks.
        Fill(new Rect(68,408,453,1),PageTrim);
        float column=448f/(end-first);
        for (int i=first;i<end;i++)
        {
            var week=weeks[i];
            int value=Value(week);
            bool current=i==selectedWeek;
            float x=70+(i-first+.5f)*column;
            float top=408f-96f*value/peak;
            var hit=new Rect(x-column*.5f+1,282,column-2,158);
            if (hit.Contains(Event.current.mousePosition)) Border(hit,PageTrim);
            if (GUI.Button(hit,GUIContent.none,GUIStyle.none)) SelectJourneyWeek(i);
            Color ink=current ? Oxblood : Malachite;
            if (value>0)
            {
                float w=Mathf.Min(column*.58f,64);
                Fill(new Rect(x-w*.5f,top,w,408-top),ink);
                Fill(new Rect(x-w*.5f+2,top+2,w-4,2),Gilt);
                if (current) Diamond(x,top+3,8,Gold);
            }
            else Diamond(x,406,5,ink);
            Text(x-26,top-27,52,23,(chartRanks ? "+" : "")+value,16,ink,true,TextAnchor.MiddleCenter);
            string stamp="W"+week.Week;
            Text(x-column*.5f,411,column,25,stamp,stamp.Length>5 ? 12 : 14,ink,current,TextAnchor.MiddleCenter);
            if (current) Fill(new Rect(x-19,436,38,2),ink);
        }
        if (first>0 && BookButton(new Rect(68,448,85,31),"‹   Earlier")) SelectJourneyWeek(first-1);
        MenuLabel(153,448,283,31,"Select a week to see its training.",14,Sepia);
        if (end<weeks.Count && BookButton(new Rect(436,448,85,31),"Later   ›")) SelectJourneyWeek(end);
    }

    static string JourneyDate(Milestone entry) =>
        entry==null || entry.Block<0 ? "Date unrecorded" : QuestDate(entry.Block);

    void JourneyEvents(Hero hero)
    {
        var events=hero.Milestones;
        BookHeading(599,"GUILD RECORDS    /    LATEST FIRST","Milestones");
        if (events.Count==0)
        {
            MenuLabel(611,247,429,63,"The clerk has yet to record a milestone.",16,Sepia,true);
            return;
        }
        const int rows=3;
        int current=journeyEvent<0 ? events.Count-1 : Mathf.Min(journeyEvent,events.Count-1);
        int end=events.Count-((events.Count-1-current)/rows)*rows;
        int first=Mathf.Max(0,end-rows);
        if (end<events.Count && BookButton(new Rect(599,148,84,31),"‹   Newer"))
        {
            journeyEvent=end;
            TouchBookmark();
        }
        if (first>0 && BookButton(new Rect(968,148,84,31),"Older   ›"))
        {
            journeyEvent=first-1;
            TouchBookmark();
        }
        for (int i=end-1;i>=first;i--)
        {
            int y=199+(end-1-i)*36;
            var note=events[i];
            bool chosen=i==current;
            if (Hit(new Rect(599,y,453,33),chosen ? Malachite : Wash))
            {
                journeyEvent=i;
                // A dated entry also turns to that week's practice. Imported
                // milestones have no known date and leave the chart in place.
                if (note.Block>=0 && hero.Development.Count>0)
                {
                    int week=note.Block/GuildWeek.BlocksPerWeek+1;
                    int index=week-hero.Development[0].Week;
                    if ((uint)index<(uint)hero.Development.Count) SelectJourneyWeek(index);
                }
                TouchBookmark();
            }
            Text(610,y,136,33,JourneyDate(note),13,chosen ? Gold : Sepia,true);
            Text(749,y,295,33,note.Title,note.Title.Length>30 ? 14 : 15,chosen ? Paper : Ink,true);
        }
        var item=events[current];
        Fill(new Rect(599,317,3,58),Oxblood);
        Text(613,312,435,68,item.Detail,16,Ink,false,TextAnchor.MiddleLeft,true);
    }

    void WeeklyTraining(Hero hero)
    {
        var weeks=hero.Development;
        Rule(599,387,453);
        if (weeks.Count==0)
        {
            MenuLabel(600,405,451,48,"No verified training weeks yet.",15,Sepia);
            return;
        }
        var week=weeks[journeyWeek<0 ? weeks.Count-1 : Mathf.Min(journeyWeek,weeks.Count-1)];
        ScriptTitle(674,395,303,33,"Training   ·   Week "+week.Week,21);
        int tally=0;
        foreach (var subject in Prototype.Trainings) if (week.Sessions(subject)>0) tally++;
        if (tally==0)
        {
            MenuLabel(610,447,431,52,"No practice sessions recorded this week.",15,Fern,true);
            return;
        }
        const int rows=4;
        trainingLeaf=Mathf.Min(trainingLeaf,(tally-1)/rows);
        if (trainingLeaf>0 && BookButton(new Rect(599,396,49,32),"‹")) trainingLeaf--;
        if (tally>(trainingLeaf+1)*rows && BookButton(new Rect(1003,396,49,32),"›")) trainingLeaf++;
        Text(606,433,163,24,"SUBJECT",13,Oxblood,true);
        MenuLabel(768,433,94,24,"SESSIONS",13,Sepia);
        MenuLabel(862,433,94,24,"DRILLS",13,Sepia);
        MenuLabel(956,433,94,24,"POINTS",13,Sepia);
        int row=-rows*trainingLeaf;
        for (int i=0;i<Prototype.Trainings.Count && row<rows;i++)
        {
            var subject=Prototype.Trainings[i];
            int sessions=week.Sessions(subject);
            if (sessions==0) continue;
            int y=457+31*row;
            row++;
            if (row<=0) continue;
            var r=new Rect(599,y,453,30);
            bool active=chartRanks && journeySubject==i;
            if (active || r.Contains(Event.current.mousePosition)) Fill(r,Wash);
            if (GUI.Button(r,GUIContent.none,GUIStyle.none)) SetChartSubject(true,i);
            Fill(new Rect(599,y,453,1),OrderLine);
            Text(606,y,162,30,Prototype.Label(subject)+"   ›",15,Malachite,true);
            MenuLabel(768,y,94,30,sessions.ToString(),15,Ink);
            MenuLabel(862,y,94,30,week.Drills(subject).ToString(),15,Ink);
            MenuLabel(956,y,94,30,"+"+week.Points(subject),15,Ink);
        }
    }
}
