using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    void SelectJourneyLevel(int level)
    {
        if (level<1 || level>Game.Heroes[selected].Level) return;
        journeyLevel=level;
        TouchBookmark();
    }

    void LevelTree(Hero hero)
    {
        var skills=Battle.Skills(hero.Role);
        var feats=hero.Perks;
        int level=journeyLevel==0 ? hero.Level : Mathf.Min(hero.Level,journeyLevel);
        Text(71,198,63,21,"LEVEL",12,Sepia,true);
        Text(139,198,171,21,"CLASS POWER",12,Sepia,true);
        Text(341,198,177,21,"FEAT",12,Sepia,true);

        // One seal per earned level. The trunk stops at the newest seal.
        int length=52*(hero.Level-1);
        if (length>0)
        {
            Fill(new Rect(89,246,6,length),PageTrim);
            Fill(new Rect(91,246,2,length),Gold);
        }
        for (int n=1;n<=hero.Level;n++)
        {
            int y=223+52*(n-1);
            bool current=level==n;
            var hit=new Rect(68,y,453,46);
            if (GUI.Button(hit,GUIContent.none,GUIStyle.none)) SelectJourneyLevel(n);
            var branch=new Rect(126,y,395,46);
            if (current || hit.Contains(Event.current.mousePosition)) Fill(branch,current ? Malachite : Wash);
            Border(branch,current ? Ink : PageTrim);
            Fill(new Rect(105,y+22,21,2),PageTrim);
            Diamond(126,y+23,9,Gilt);
            WaxSeal(92,y+23,20,n.ToString());
            Text(139,y,168,46,skills[n+1].Name,16,current ? Paper : Ink,true);
            Fill(new Rect(307,y+22,25,2),current ? Gilt : PageTrim);
            Diamond(318,y+23,8,current ? Gold : Oxblood);
            bool pending=n>1 && n-2>=feats.Count;
            string feat=n==1 ? "—" : pending ? "Awaiting choice" : Perks.Name(feats[n-2]);
            Text(341,y,177,46,feat,15,current ? Gold : pending ? Oxblood : Ink,true);
        }
        if (hero.Level<=3)
        {
            if (Event.current.type==EventType.Repaint)
            {
                if (!riverPlate) riverPlate=GuildEngraving.RiverRoad();
                GUI.DrawTexture(new Rect(68,391,453,87),riverPlate);
            }
            if (hero.Level==1)
                MenuLabel(74,298,441,65,"Future levels will be recorded here as "+hero.Name+" earns them.",16,Fern,true);
        }

        var entry=hero.LevelEntry(level);
        BookHeading(599,"LEVEL "+level+"    /    "+JourneyDate(entry),"How it was earned");
        MenuLabel(603,195,445,61,entry?.Detail ?? "The guild has no record of this level’s origin.",16,Ink,true);
        Rule(599,263,453);
        Text(600,269,451,25,"LEARNED AUTOMATICALLY",13,Oxblood,true);
        if (level==1)
        {
            // Entry to the class grants a basic action, first aid and one power.
            for (int i=0;i<3;i++) ShowLearnedPower(hero,i,300+i*77);
        }
        else
        {
            ShowLearnedPower(hero,level+1,300);
            Rule(599,388,453);
            Text(600,397,183,25,"CLASS FEAT",13,Oxblood,true);
            if (level-2<feats.Count)
            {
                var feat=feats[level-2];
                Text(793,397,259,25,JourneyDate(hero.FeatEntry(level)),14,Sepia,true,TextAnchor.MiddleRight);
                ScriptTitle(599,430,453,36,Perks.Name(feat),23);
                MenuLabel(601,473,449,42,Perks.Description(feat),16,Ink,true);
            }
            else
            {
                ScriptTitle(599,430,453,36,"Awaiting choice",23);
                string hint=Game.Travelling(hero.Id) ? "Choose a feat on the Perks page after the party returns." :
                    "Open Perks to choose the next feat in level order.";
                MenuLabel(601,473,449,49,hint,16,Fern,true);
            }
        }
        if (BookButton(new Rect(599,544,222,38),"Skills & spells")) OpenSkillBook(selected);
        bool ready=HasChoice(hero);
        if (BookButton(new Rect(830,544,222,38),ready ? "Choose in Perks   ›" : "Perks",ready))
            OpenLife(LifePage.Perks);
    }

    void ShowLearnedPower(Hero hero,int index,int y)
    {
        int role=(int)hero.Role;
        var skills=Battle.Skills(hero.Role);
        var power=skills[index];
        if (Event.current.type==EventType.Repaint)
        {
            if (!skillPlates[role]) skillPlates[role]=GuildEngraving.SkillPlate(hero.Role);
            float width=1f/skills.Count;
            GUI.DrawTextureWithTexCoords(new Rect(599,y+1,66,66),skillPlates[role],
                new Rect(index*width,0,width,1));
        }
        Text(676,y,224,26,power.Name,18,Malachite,true);
        string cost=power.Cost==0 ? "Free" : power.Cost==1 ? "1 charge" : power.Cost+" charges";
        Text(901,y,151,26,cost,15,Sepia,true,TextAnchor.MiddleRight);
        Text(676,y+28,375,41,power.Description,15,Ink,false,TextAnchor.UpperLeft,true);
    }
}
