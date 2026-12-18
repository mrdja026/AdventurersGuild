using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    // A read-only appendix reached from the hero sheet or the unsigned notice.
    // Browsing here changes neither the selected hero nor the standing orders.
    int skillIndex;
    Texture2D skillCompass;
    readonly Texture2D[] skillPlates = new Texture2D[6];

    void OpenSkillBook(int heroIndex)
    {
        skillIndex = Mathf.Clamp(heroIndex,0,Game.Heroes.Count-1);
        Go(Chapter.Skills);
    }

    void CloseSkillBook() => Go(skillFromQuest ? Chapter.Quests : Chapter.Heroes);

    int RemainingUses(Hero h)
    {
        if (Game.OnQuest && !Game.LegacyTrip)
            for (int i = 0; i < Game.Party.Count; i++)
                if (Game.Party[i] == h.Id) return Game.Encounter.Charges(i,Game.CompletedTurns);
        return h.Charges;
    }

    void SkillSpread()
    {
        var hero = Game.Heroes[skillIndex];
        int charges = RemainingUses(hero);
        BookHeading(68,"THE FIELD MANUAL",hero.Name+"   ·   "+hero.Role);
        if (Event.current.type == EventType.Repaint)
        {
            if (!skillCompass) skillCompass = EngraveCompass();
            GUI.DrawTexture(new Rect(68,198,242,242),skillCompass);
            if (!rosterFigures.TryGetValue(hero.Id,out var figure))
                rosterFigures[hero.Id] = figure = Resources.Load<Texture2D>("Folio/"+hero.Id);
            if (figure) GUI.DrawTexture(new Rect(83,209,210,213),figure,ScaleMode.ScaleToFit);
        }

        int level = hero.Level;
        int next = Prototype.LevelThreshold(level);
        ScriptTitle(311,210,202,36,"Level "+level,25);
        MenuLabel(311,247,202,22,next > 0 ? $"{hero.Experience} / {next} XP" : $"{hero.Experience} XP   ·   Max level",15,Fern);
        Fill(new Rect(323,276,178,5),Sage);
        Fill(new Rect(323,276,next > 0 ? 178f*hero.Experience/next : 178,5),Malachite);
        Rule(318,304,190);
        ScriptTitle(311,318,202,32,"Charges",21);
        for (int i = 0; i < hero.MaxCharges; i++)
        {
            float x = 412+(i-(hero.MaxCharges-1)*.5f)*32;
            Diamond(x,373,25,Sepia);
            Diamond(x,373,21,Gold);
            Diamond(x,373,17,i < charges ? Malachite : Wash);
            if (i < charges) Diamond(x,370,5,Paper);
        }
        MenuLabel(311,390,202,26,$"{charges} of {hero.MaxCharges} remaining",15,charges > 0 ? Ink : Oxblood);
        Rule(68,441,453);
        MenuLabel(68,443,453,20,"A full night at camp restores spent charges.",15,Fern);
        MenuLabel(68,463,453,20,Game.LegacyTrip && Game.OnQuest ?
            "These skills apply from the next posting." : "Heroes choose how and when to use their skills.",14,Fern);

        float width = 453f/Game.Heroes.Count;
        for (int i = 0; i < Game.Heroes.Count; i++)
        {
            string title=Game.Heroes[i].Name;
            var r=new Rect(69+i*width,491,width-2,33);
            bool active=i==skillIndex;
            bool clicked=Hit(r,active ? Malachite : Wash);
            Border(r,active ? Ink : PageTrim);
            int size=title.Length>=7 && width<70 ? 12 : 14;
            Text(r.x,r.y,r.width,r.height,title,size,active ? Paper : Ink,true,TextAnchor.MiddleCenter);
            if (clicked && !active)
            {
                skillIndex = i;
                TouchBookmark();
            }
        }
        if (BookButton(new Rect(83,538,424,39),skillFromQuest ? "Return to quests" : "Return to hero sheet"))
            CloseSkillBook();

        var skills = Battle.Skills(hero.Role);
        BookHeading(599,"LEARNED AUTOMATICALLY","Skills & spells");
        int role = (int)hero.Role;
        if (!skillPlates[role] && Event.current.type == EventType.Repaint)
            skillPlates[role] = GuildEngraving.SkillPlate(hero.Role);
        for (int i = 0; i < skills.Count; i++)
        {
            var skill = skills[i];
            int y = 194+i*56;
            bool unlocked = level >= skill.Level;
            var available = unlocked && charges >= skill.Cost;
            if (Event.current.type == EventType.Repaint)
            {
                var prior = GUI.color;
                if (!unlocked) GUI.color = new Color(1,1,1,.52f);
                float widthFraction=1f/skills.Count;
                GUI.DrawTextureWithTexCoords(new Rect(599,y+3,49,49),skillPlates[role],
                    new Rect(i*widthFraction,0,widthFraction,1));
                GUI.color = prior;
            }
            OrderLabel(new Rect(655,y,205,22),skill.Name,unlocked ? Ink : Sepia);
            string uses = skill.Cost == 0 ? (i == 1 ? "Free" : "Unlimited") :
                skill.Cost == 1 ? "1 charge" : $"{skill.Cost} charges";
            string badge = !unlocked ? $"Level {skill.Level}   ·   {uses}" :
                available ? uses : "Spent   ·   "+uses;
            Text(863,y,186,22,badge,14,available ? Malachite : Oxblood,true,TextAnchor.MiddleRight);
            Text(655,y+22,395,33,skill.Description,14,unlocked ? Ink : Sepia,false,TextAnchor.UpperLeft,true);
            Fill(new Rect(599,y+54,453,1),OrderLine);
        }
    }

    // Each entry gets a miniature copper engraving and its own rank marks.
    // The plate follows the class kit's rows in the simulation catalogue.
    sealed partial class GuildEngraving
    {
        public static Texture2D SkillPlate(Role role)
        {
            int count=Battle.Skills(role).Count;
            var p = new GuildEngraving(112*count,112);
            for (int i = 0; i < count; i++) p.Emblem(role,i);
            return LedgerTexture(role+" field manual",p.W,p.H,p.pixels);
        }

        void Emblem(Role role, int row)
        {
            float x = row*56+28;
            var jade = new Color32(72,128,108,255);
            var blue = new Color32(96,139,162,255);
            var brass = new Color32(228,175,89,255);
            Polygon(row>=5 ? (Color32)Malachite : brass,x,2,x+22,15,x+22,41,x,54,x-22,41,x-22,15);
            Polygon(paper,x,5,x+19,16,x+19,40,x,51,x-19,40,x-19,16);
            if (row==5) Polygon(brass,x,1,x+5,6,x,11,x-5,6);
            if (row==6) Polygon(brass,x-7,10,x-9,2,x-3,6,x,1,x+3,6,x+9,2,x+7,10);
            if (row == 1)
            {
                // Folded linen and a bandage pin.
                Polygon(shadow,x-15,28,x+5,12,x+14,23,x-5,41);
                Polygon(paper,x-4,12,x+15,31,x+5,41,x-15,22);
                for (int i=0;i<3;i++) Stroke(x-11+i*3,22+i*3,x-3+i*3,15+i*3,ochre,.44f);
                Polygon(roof,x+3,28,x+8,31,x+3,35,x-1,31);
                return;
            }
            for (int i = 1; i < row; i++)
            {
                float a = x+6*(i-row*.5f);
                Polygon(roof,a,40,a+2.5f,43,a,46,a-2.5f,43);
            }
            switch (role)
            {
                case Role.Fighter when row > 0:
                    Polygon(jade,x-13,16,x,12,x+13,16,x+10,30,x,39,x-10,30);
                    Outline(brass,x-10,19,x,16,x+10,19,x+8,28,x,35,x-8,28,x-10,19);
                    Stroke(x,18,x,32,paper,1);
                    Stroke(x-7,23,x+7,23,paper,1);
                    break;
                case Role.Fighter:
                case Role.Rogue:
                    if (role==Role.Rogue && row>0) Outline(roof,x-10,28,x-12,18,x-8,13);
                    Polygon(blue,x-8,29,x+6,14,x+14,12,x+11,21,x-4,33);
                    Stroke(x-5,31,x+12,14,paper,.6f);
                    Stroke(x-6,31,x-13,38,pen,2.1f);
                    Stroke(x-11,26,x,37,pen,2.2f);
                    Stroke(x-11,26,x,37,brass,1.1f);
                    break;
                case Role.Wizard when row == 2:
                    Polygon(blue,x-12,34,x-8,24,x+14,12,x+2,34,x-9,38);
                    Outline(paper,x-9,36,x+9,18,x-7,27);
                    Stroke(x-14,28,x-12,21,ochre,1);
                    Stroke(x-6,20,x+2,15,ochre,1);
                    break;
                case Role.Wizard when row == 3:
                    for (int i=-1; i<=1; i++)
                    {
                        float u=x+i*9, y=11+Abs(i)*6;
                        Polygon(blue,u-5,30,u,y,u+5,30,u,38);
                        Stroke(u,y+5,u,33,paper,.8f);
                    }
                    break;
                case Role.Cleric when row == 2:
                    Polygon(jade,x-5,11,x+5,11,x+5,20,x+14,20,x+14,29,x+5,29,x+5,38,
                        x-5,38,x-5,29,x-14,29,x-14,20,x-5,20);
                    Polygon(brass,x-4,25,x,19,x+4,25,x,31);
                    break;
                case Role.Wizard:
                case Role.Cleric:
                    bool ice = role == Role.Wizard;
                    for (int i=0; i<6; i++)
                    {
                        float c=Cos(i*PI/3), s=Sin(i*PI/3);
                        Stroke(x,25,x+14*c,25+14*s,ice ? blue : ochre,1.4f);
                        if (row == 4) Stroke(x+17*c,25+17*s,x+17*c,25+17*s,ochre,1.4f);
                        if (!ice) continue;
                        Outline(blue,x+12*c+3*s,25+12*s-3*c,x+8*c,25+8*s,x+12*c-3*s,25+12*s+3*c);
                    }
                    Polygon(ice ? blue : brass,x-8,25,x,15,x+8,25,x,35);
                    Outline(paper,x,20,x,30);
                    Outline(paper,x-4,25,x+4,25);
                    break;
                case Role.Ranger:
                    Outline(ochre,x-11,11,x,14,x+6,25,x,36,x-11,39);
                    Outline(pen,x-11,11,x-14,25,x-11,39);
                    Stroke(x-16,25,x+12,25,pen,1);
                    Polygon(jade,x+4,21,x+15,25,x+4,29);
                    break;
                case Role.Barbarian:
                    Stroke(x-10,37,x+9,13,pen,2.3f);
                    Stroke(x-10,37,x+9,13,ochre,1.1f);
                    Polygon(shadow,x-12,15,x-4,11,x+16,25,x+13,34,x+5,32,x+4,25,x-2,20);
                    Outline(paper,x+14,26,x+12,32,x+6,31);
                    break;
            }
        }
    }
}
