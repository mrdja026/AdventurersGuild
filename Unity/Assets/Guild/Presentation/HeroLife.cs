using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    enum LifePage { Scores, Chronicle, Mentors, Perks, Journey, Levels }
    LifePage lifePage;
    int chroniclePage;
    int mentorSubject;
    Perk? proposedPerk;
    Texture2D riverPlate;

    void ResetLifeSelection()
    {
        proposedPerk=null;
        chroniclePage=0;
        mentorSubject=-1;
        ResetJourney();
    }

    void OpenLife(LifePage page)
    {
        if (lifePage==page) return;
        if (lifePage!=LifePage.Scores && page!=LifePage.Scores) TouchBookmark();
        lifePage=page;
        showDrill=false;
        ResetLifeSelection();
    }

    bool FollowLifeLink(string id)
    {
        for (int i=0;i<Game.Heroes.Count;i++)
            if (Game.Heroes[i].Id==id)
            {
                PickMember(i);
                Go(Chapter.Heroes);
                OpenLife(LifePage.Chronicle);
                return true;
            }
        return false;
    }

    // Only draw the three offers on the page where they can be reviewed.
    bool HasChoice(Hero hero) => hero.Perks.Count<hero.Level-1 && !Game.Travelling(hero.Id);

    bool SealPerk(Perk perk)
    {
        if (!Game.ChoosePerk(Game.Heroes[selected].Id,perk)) return false;
        proposedPerk=null;
        PlayBook(pressVoice,Sound.Stamp1+(stampTake++ % 2),.8f,.12f);
        Autosave();
        return true;
    }

    bool PairMentor(string id)
    {
        if (!Game.AssignMentor(Game.Heroes[selected].Id,id)) return false;
        forecastSource=null;
        PlayBook(penVoice,Sound.Quill1+(penTake++ % 3),.52f);
        Autosave();
        return true;
    }

    void HeroNames()
    {
        Fill(new Rect(68,545,453,1),PageTrim);
        float width=453f/Game.Heroes.Count;
        for (int i=0;i<Game.Heroes.Count;i++)
        {
            var hero=Game.Heroes[i];
            var r=new Rect(69+i*width,552,width-2,34);
            bool active=i==selected;
            bool click=active || r.Contains(Event.current.mousePosition)
                ? Hit(r,active ? Oxblood : Sage)
                : GUI.Button(r,GUIContent.none,GUIStyle.none);
            int size=hero.Name.Length<7 ? 16 : width<70 ? 12 : 14;
            Text(r.x,r.y,r.width,r.height,hero.Name,size,active ? Paper : Ink,true,TextAnchor.MiddleCenter);
            if (HasChoice(hero)) Diamond(r.center.x,550,8,active ? Gold : Oxblood);
            if (click) PickMember(i);
        }
    }

    void LifeSpread(Hero hero)
    {
        DrawPortrait(new Rect(63,198,215,215),hero,Activity.Idle);
        Text(286,205,235,22,"PERSONAL INTEREST",13,Oxblood,true);
        if (BookButton(new Rect(286,231,235,34),Prototype.Label(hero.Interest)+"   ›",true))
            BrowseSubject(hero.Interest);
        Text(286,269,235,42,"Learns more from each drill in this subject.",15,Ink,false,TextAnchor.UpperLeft,true);
        Rule(286,316,235);
        bool low=hero.Morale<=Prototype.LowMorale;
        string mood=low ? "Low" : hero.MoraleBonus>0 ? "High" : "Steady";
        Text(286,327,235,24,"Morale   ·   "+mood,17,low ? Oxblood : Malachite,true);
        string effect=low ? "Fewer drills. Ordinary rolls." : hero.MoraleBonus>0 ?
            $"+{hero.MoraleBonus} on rolls while most allies stand." : "Ordinary effort and rolls.";
        Text(286,355,235,47,effect,15,Ink,false,TextAnchor.UpperLeft,true);

        Rule(68,419,453);
        if (!string.IsNullOrEmpty(hero.FriendId))
        {
            if (BookButton(new Rect(68,434,222,37),"Friend  ·  "+Member(hero.FriendId).Name+"  ›"))
                FollowLifeLink(hero.FriendId);
        }
        else MenuLabel(68,434,222,37,"No friendships recorded",14,Fern);
        if (!string.IsNullOrEmpty(hero.MentorId))
        {
            if (BookButton(new Rect(299,434,222,37),"Mentor  ·  "+Member(hero.MentorId).Name+"  ›"))
                FollowLifeLink(hero.MentorId);
        }
        else if (BookButton(new Rect(299,434,222,37),"Find a mentor")) OpenLife(LifePage.Mentors);
        if (BookButton(new Rect(68,488,222,39),"‹   Ability scores")) OpenLife(LifePage.Scores);
        if (BookButton(new Rect(299,488,222,39),"Open weekly plan",true)) Go(Chapter.Week);

        if (BookButton(new Rect(599,134,147,36),"Chronicle",lifePage==LifePage.Chronicle))
            OpenLife(LifePage.Chronicle);
        if (BookButton(new Rect(752,134,147,36),"Mentorship",lifePage==LifePage.Mentors))
            OpenLife(LifePage.Mentors);
        if (BookButton(new Rect(905,134,147,36),HasChoice(hero) ? "New perk" : "Perks",lifePage==LifePage.Perks))
            OpenLife(LifePage.Perks);

        switch (lifePage)
        {
            case LifePage.Chronicle: LifeHistory(hero); break;
            case LifePage.Mentors: MentorList(hero); break;
            case LifePage.Perks: ClassPerks(hero); break;
        }
    }

    void LifeHistory(Hero hero)
    {
        if (Event.current.type==EventType.Repaint)
        {
            if (!riverPlate) riverPlate=GuildEngraving.RiverRoad();
            GUI.DrawTexture(new Rect(599,181,453,87),riverPlate);
        }
        const int perPage=3;
        var notes=hero.Chronicle;
        int lastPage=Mathf.Max(0,(notes.Count-1)/perPage);
        chroniclePage=Mathf.Clamp(chroniclePage,0,lastPage);
        if (notes.Count==0)
            MenuLabel(613,325,425,99,"The first page awaits "+hero.Name+"’s story.",17,Sepia,true);
        for (int row=0;row<perPage;row++)
        {
            int i=notes.Count-1-chroniclePage*perPage-row;
            if (i<0) break;
            var note=notes[i];
            int y=278+88*row;
            Diamond(610,y+15,11,Gilt);
            Diamond(610,y+15,6,Oxblood);
            Text(627,y,270,30,QuestDate(note.Block),14,Oxblood,true);
            if (!string.IsNullOrEmpty(note.OtherId))
            {
                var companion=Member(note.OtherId);
                if (BookButton(new Rect(908,y,144,29),companion.Name+"   ›"))
                {
                    FollowLifeLink(companion.Id);
                    return;
                }
            }
            Text(627,y+32,420,45,note.Text,16,Ink,false,TextAnchor.UpperLeft,true);
            Fill(new Rect(599,y+81,453,1),OrderLine);
        }
        if (chroniclePage>0 && BookButton(new Rect(599,549,125,35),"‹   Newer"))
        {
            chroniclePage--;
            TouchBookmark();
        }
        MenuLabel(728,549,194,35,$"Leaf   {chroniclePage+1}   of   {lastPage+1}",15,Sepia);
        if (chroniclePage<lastPage && BookButton(new Rect(927,549,125,35),"Older   ›"))
        {
            chroniclePage++;
            TouchBookmark();
        }
    }

    static int InterestIndex(Hero hero)
    {
        for (int i=0;i<Prototype.Trainings.Count;i++)
            if (Prototype.Trainings[i]==hero.Interest) return i;
        return 0;
    }

    void MentorList(Hero apprentice)
    {
        var subjects=Prototype.Trainings;
        if (mentorSubject<0) mentorSubject=InterestIndex(apprentice);
        var subject=subjects[mentorSubject];
        int rank=apprentice.TrainedBonus(subject);
        ScriptTitle(599,180,453,38,"A mentor for "+apprentice.Name,24);
        MenuLabel(599,218,453,50,
            "A mentor one rank ahead can teach during shared practice. Other pairings can still build good habits.",15,Ink,true);
        int y=274;
        bool locked=Game.Travelling(apprentice.Id) || Game.Travelling(apprentice.MentorId);
        foreach (var hero in Game.Heroes)
        {
            if (hero==apprentice) continue;
            bool active=apprentice.MentorId==hero.Id;
            Fill(new Rect(599,y,453,1),OrderLine);
            RosterFigure(new Rect(599,y+1,43,41),hero);
            OrderLabel(new Rect(651,y,110,43),hero.Name,Ink);
            int teacher=hero.TrainedBonus(subject);
            string tag=teacher>rank ? "Can teach" : teacher==rank ? "Same rank" : "Lower rank";
            Text(760,y,145,43,$"+{teacher}   ·   {tag}",14,teacher>rank ? Malachite : Sepia,teacher>rank);
            string id=active ? "" : hero.Id;
            if (Game.CanAssignMentor(apprentice.Id,id))
            {
                string action=active ? "End pairing" : "Pair";
                if (BookButton(new Rect(911,y+5,141,33),action,active))
                {
                    PairMentor(id);
                    return;
                }
            }
            else MenuLabel(911,y+5,141,33,Game.Travelling(hero.Id) ? "Away" :
                locked ? "On hold" : "Apprentice",14,Fern);
            y+=44;
        }
        Rule(599,542,453);
        int step=BookButton(new Rect(599,549,45,35),"‹") ? -1 :
            BookButton(new Rect(1007,549,45,35),"›") ? 1 : 0;
        if (step!=0)
        {
            mentorSubject=(mentorSubject+step+subjects.Count)%subjects.Count;
            TouchBookmark();
        }
        MenuLabel(646,549,359,36,$"Compare  ·  {apprentice.Name}  ·  {Prototype.Label(subject)} +{rank}",15,Malachite);
    }

    void ClassPerks(Hero hero)
    {
        var offers=Game.PerkOffers(hero.Id);
        var owned=hero.Perks;
        bool choosing=offers.Count>0;
        var list=choosing ? offers : owned;
        ScriptTitle(599,183,453,36,choosing ? $"Choose a level {owned.Count+2} perk" : hero.Role+" perks",23);
        string guidance=choosing ? "Pick one permanent specialty. Class powers unlock separately." :
            Game.Travelling(hero.Id) ? "Perk choices are available at home." :
            hero.Level<Prototype.MaxLevel ? $"Next choice at level {hero.Level+1}." : "All level choices recorded.";
        MenuLabel(599,221,453,27,guidance,15,Fern);
        Rule(599,254,453);
        if (list.Count==0)
        {
            WaxSeal(825,349,43,hero.Name.Substring(0,1));
            MenuLabel(621,414,409,86,
                "Each level offers three random class perks. The ones you pass over may appear again.",17,Ink,true);
        }
        for (int i=0;i<list.Count;i++)
        {
            var perk=list[i];
            int stride=choosing ? 78 : 68;
            int y=265+stride*i;
            var r=new Rect(600,y,451,stride-6);
            bool chosen=choosing && proposedPerk==perk;
            if (choosing && Hit(r,chosen ? Malachite : Wash))
            {
                proposedPerk=perk;
                TouchBookmark();
            }
            Border(r,chosen ? Ink : PageTrim);
            if (!choosing) WaxSeal(636,r.center.y,21,(i+2).ToString());
            else
            {
                Diamond(636,y+36,27,chosen ? Gold : PageTrim);
                Diamond(636,y+36,22,chosen ? Oxblood : Paper);
                if (chosen) Diamond(636,y+36,9,Gold);
            }
            Text(675,r.center.y-28,368,26,Perks.Name(perk),18,chosen ? Gold : Ink,true);
            Text(675,r.center.y-2,368,31,Perks.Description(perk),15,chosen ? Paper : Fern);
        }
        if (choosing)
        {
            if (owned.Count>0)
            {
                string learned="Learned";
                foreach (var perk in owned) learned+="  ·  "+Perks.Name(perk);
                MenuLabel(599,494,453,40,learned,14,Fern,true);
            }
            if (proposedPerk.HasValue)
            {
                var pick=proposedPerk.Value;
                if (LedgerButton(537,"Seal   ·   "+Perks.Name(pick),true,x:651)) SealPerk(pick);
            }
            else MenuLabel(599,540,453,39,"Select a perk above to review and seal it.",15,Oxblood);
        }
        else if (BookButton(new Rect(599,543,453,39),"View skills & spells")) OpenSkillBook(selected);
    }

    // A small riverside woodcut. The blank sky and gaps between the strokes
    // let the existing vellum show through, as on the notice and atlas.
    sealed partial class GuildEngraving
    {
        public static Texture2D RiverRoad()
        {
            var p=new GuildEngraving(906,174);
            p.DrawBridge();
            return LedgerTexture("The bridge at Riverside",p.W,p.H,p.pixels);
        }

        void DrawBridge()
        {
            var pine=new Color32(47,85,70,244);
            var river=new Color32(65,125,122,184);
            for (int i=-15;i<=15;i++)
            {
                float r=Mathf.Sqrt(225-i*i);
                Stroke(271-r,24+i,271+r,24+i,Gold,.6f);
            }
            for (int i=0;i<7;i++)
            {
                float x=162+J(68),y=10+J(13);
                Outline(pen,x-4,y-2,x,y,x+4,y-3);
            }
            for (int x=8;x<444;x++)
            {
                float y=35+6*Mathf.Sin(x*.064f)+4*Mathf.Sin(x*.13f)+J(3);
                Stroke(x,y,x,59,paper);
                if (x%3==0) Stroke(x,y,x-6,y+12,distant,.52f);
            }
            for (int i=0;i<105;i++) Fir(15+J(423),53+J(6),12+J(15),distant);
            for (int i=0;i<160;i++)
            {
                float x=14+J(410), y=58+J(22);
                Stroke(x,y,x+4+J(15),y-.6f,river,.55f);
            }
            // Weathered arches, a crenellated gate and its pennant.
            for (int i=0;i<5;i++)
            {
                int x=115+45*i;
                Polygon(shadow,x-1,67,x-1,44,x+45,44,x+45,67,x+41,67,x+38,56,
                    x+30,51,x+15,51,x+7,56,x+4,67);
                Outline(pen,x-1,41,x+45,41);
                for (int k=0;k<5;k++) Stroke(x+k*10,41,x+k*10,44,pen);
            }
            Polygon(paper,109,57,109,22,116,22,116,26,124,26,124,22,131,22,131,57);
            Polygon(roof,104,23,120,7,136,23);
            Window(120,42);
            Stroke(120,7,120,4,pen);
            Polygon(roof,120,4,144,6,137,9,144,13,120,11);
            for (int side=0;side<2;side++)
            for (int i=0;i<24;i++)
            {
                float x=17+J(87);
                Fir(side==0 ? x : 453-x,65+J(13),24+J(29),pine);
            }
            Fir(29,79,70,pen);
            Fir(421,79,68,pen);
            Outline(ochre,3,3,450,3,450,84,3,84,3,3);
            foreach (int x in new[]{5,448})
            foreach (int y in new[]{5,82}) Polygon(roof,x-5,y,x,y-5,x+5,y,x,y+5);
        }
    }
}
