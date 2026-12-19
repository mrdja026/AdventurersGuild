using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    static readonly Color Desk = new Color32(32, 20, 20, 255);
    static readonly Color Malachite = new Color32(29, 73, 66, 255);
    static readonly Color Calfskin = new Color32(75, 36, 27, 255);
    static readonly Color Wash = new Color32(234, 212, 173, 255);
    static readonly Chapter[] BookIndex = { Chapter.Heroes, Chapter.Roster, Chapter.Week,
        Chapter.Training, Chapter.Work, Chapter.Map, Chapter.Quests, Chapter.Ledger };
    static readonly string[] ChapterTitles = System.Array.ConvertAll(BookIndex,c=>c.ToString());
    Texture2D tooling, chapterMarks;
    Texture2D cover, sewing, tab, litTab, silk;
    GUIStyle illuminated;

    void InitBinding()
    {
        cover=GuildEngraving.Boards();
        sewing=GuildEngraving.Gutter();
        tab=GuildEngraving.Tab(false,false);
        litTab=GuildEngraving.Tab(false,true);
        silk=GuildEngraving.Tab(true,false);
    }

    void ReleaseBinding()
    {
        ReleaseBookEdges();
        if (cover) Destroy(cover);
        if (sewing) Destroy(sewing);
        if (tab) Destroy(tab);
        if (litTab) Destroy(litTab);
        if (silk) Destroy(silk);
    }

    void BookHeading(float x, string eyebrow, string title)
    {
        MenuLabel(x,130,453,18,eyebrow,12,Oxblood);
        ScriptTitle(x,147,453,38,title,26);
        Rule(x,190,453);
    }

    static void Border(Rect r, Color color)
    {
        Fill(new Rect(r.x,r.y,r.width,1),color);
        Fill(new Rect(r.x,r.yMax-1,r.width,1),color);
        Fill(new Rect(r.x,r.y,1,r.height),color);
        Fill(new Rect(r.xMax-1,r.y,1,r.height),color);
    }

    bool BookButton(Rect r,string label,bool primary=false)
    {
        bool clicked = Hit(r,primary ? Malachite : Wash);
        Border(r,primary ? Ink : PageTrim);
        if (primary && r.height >= 26)
            Border(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),Gilt);
        int size = r.height < 28 ? 13 : r.height < 34 ? 14 : 15;
        Text(r.x+3,r.y,r.width-6,r.height,label,size,primary ? Paper : Ink,true,TextAnchor.MiddleCenter);
        return clicked;
    }

    void BookControls()
    {
        if (Button(new Rect(25,8,115,31),"Courtyard")) ShowCourtyard(true);
        int slot = Game.Block % GuildWeek.BlocksPerWeek;
        Text(154,7,215,33,$"W{Game.Block/28+1}   ·   {Days[slot/4]} {Times[slot%4]}",16,Paper,true);
        Text(349,7,112,33,Coins.Format(Game.Copper),16,Gold,true,TextAnchor.MiddleCenter);
        Fill(new Rect(154,39,296,2),Pine);
        Fill(new Rect(154,39,296f*Game.ElapsedMs/Prototype.BlockMs,2),Gold);
        int recovery=chapter==Chapter.Quests ? Game.RecoveryBlocks(Game.Party[0]) : 0;
        if (recovery>0)
        {
            Text(475,7,305,33,"Time held    ·    Recovery at home",15,Gold,true,TextAnchor.MiddleCenter);
            if (Button(new Rect(786,8,217,31),$"Advance {recovery} block"+(recovery==1?"":"s"),true))
                for (int i=0;i<recovery;i++) NextBlock();
        }
        else if (Editing)
        {
            Text(475,7,510,33,chapter==Chapter.Quests || chapter==Chapter.Skills ? "Time held    ·    Leave quest planning to resume" :
                chapter==Chapter.Market ? "Time held    ·    Return to Week to finish your order" :
                OrderDraftPending ? "Time held    ·    Leaving discards unsealed edits" :
                "Time held    ·    Leave Week to resume",15,Gold,true,TextAnchor.MiddleCenter);
        }
        else
        {
            int x=472;
            foreach (int rate in Rates)
            {
                int w = rate == 0 ? 68 : 39;
                if (Button(new Rect(x,8,w,31),rate==0 ? "Pause" : rate+"×",rate==Game.Speed && (!watch || rate==0)))
                    ChooseSpeed(rate);
                x += w+4;
                if (rate!=0) continue;
                if (Button(new Rect(x,8,68,31),"Watch",watch && Game.Speed!=0)) Watch();
                x += 72;
            }
            if (Button(new Rect(798,8,100,31),"Next block")) NextBlock();
            if (chapter==Chapter.Quests && Game.Phase==TripPhase.Pending)
            {
                if (Button(new Rect(903,8,101,31),"To dawn",true)) AdvanceToDeparture();
            }
            else if (Button(new Rect(903,8,101,31),Game.Camping ? "Dawn" : "End day"))
            {
                if (Game.Camping) NextBlock(); else TurnTo(Leaf.Camp);
            }
        }
        if (Button(new Rect(1010,8,85,31),"Menu")) OpenPause();

        // Bookmarks stay reachable on every page. Keep auxiliary business out of the timetable.
        for (int i=0;i<BookIndex.Length;i++)
        {
            var target=BookIndex[i];
            if (GUI.Button(TabBounds(i),GUIContent.none,GUIStyle.none) && chapter!=target) Go(target);
        }
        if (Button(new Rect(26,625,127,29),Game.Shortlist.Count>0 && Game.HiredId==null ? "Scout report" :
            Game.BlocksUntilReturn>0 ? "Scout · "+Remaining() : "Recruit", chapter==Chapter.Recruit)) Go(Chapter.Recruit);
        if (Button(new Rect(159,625,103,29),"Market", chapter==Chapter.Market)) Go(Chapter.Market);
        if (Button(new Rect(268,625,105,29),"Openings", chapter==Chapter.Orders)) Go(Chapter.Orders);
        Text(388,625,455,29,Warning ?? $"R I V E R S I D E     /     Tonight’s bills   {Coins.Format(Game.Tonight)}",
            14,Warning==null ? Sage : Coral,true,TextAnchor.MiddleCenter);
        if (Button(new Rect(867,625,228,29),Game.Heroes[selected].Name+"    /    Character sheet",chapter==Chapter.Heroes))
            Go(Chapter.Heroes);
    }

    Rect TabBounds(int i)
    {
        bool active=chapter==BookIndex[i];
        return new Rect(54+i*127,active ? 47 : 51,123,active ? 48 : 44);
    }

    void DrawTabs()
    {
        illuminated ??= new GUIStyle(GUI.skin.label) { font=headingFont, fontStyle=FontStyle.Bold,
            alignment=TextAnchor.MiddleCenter, fontSize=17, padding=new RectOffset() };
        for (int i=0;i<BookIndex.Length;i++)
        {
            bool active=chapter==BookIndex[i];
            var r=TabBounds(i);
            bool hover=r.Contains(Event.current.mousePosition);
            GUI.DrawTexture(new Rect(r.x,r.y,r.width,active ? 52 : 36),active ? silk : hover ? litTab : tab);
            GUI.DrawTextureWithTexCoords(new Rect(r.x+8,r.y+7,22,22),chapterMarks,new Rect(i/8f,0,1f/8,1));
            var label=new Rect(r.x+31,r.y,85,36);
            illuminated.fontSize=BookIndex[i]==Chapter.Training ? 15 : 17;
            illuminated.normal.textColor=Ink;
            string name=ChapterTitles[i];
            GUI.Label(new Rect(label.x,label.y+1,label.width,label.height),name,illuminated);
            illuminated.normal.textColor=active || hover ? Paper : new Color32(234,207,158,255);
            GUI.Label(label,name,illuminated);
        }
    }

    void DrawBinding(bool foldout)
    {
        if (Event.current.type!=EventType.Repaint) return;
        PaperPage(new Rect(34,99,526,506));
        PaperPage(new Rect(560,99,526,506));
        GUI.DrawTexture(new Rect(0,82,560,542),cover);
        GUI.DrawTextureWithTexCoords(new Rect(560,82,560,542),cover,new Rect(1,0,-1,1));
        DrawBookEdges();
        if (!foldout) DrawRaisedGutter();
        DrawTabs();
        if (!foldout) GUI.DrawTexture(new Rect(498,99,124,506),sewing);
        for (int side=0;side<(foldout ? 1 : 2);side++)
        {
            float x=side==0 ? 46 : 582, w=foldout ? 1028 : 492;
            Border(new Rect(x,110,w,485),PageTrim);
            Border(new Rect(x-3,107,w+6,491),Gilt);
            for (int i=0;i<4;i++)
            {
                bool right=i%2==1, bottom=i>=2;
                GUI.DrawTextureWithTexCoords(new Rect(right ? x+w-120 : x-8,bottom ? 483 : 102,128,120),
                    tooling,new Rect(right ? 1 : 0,bottom ? 1 : 0,right ? -1 : 1,bottom ? -1 : 1));
            }
            Diamond(x+w/2,110,10,PageTrim);
            Diamond(x+w/2,110,6,Oxblood);
            Diamond(x+w/2,594,8,Sepia);
        }
    }

    sealed partial class GuildEngraving
    {
        // Distance from the nearest edge gives the leather its rolled lip. Pairs
        // of light and dark lines are the recesses on either side of the thread.
        static Color Hide(float edge,float along,float grain,bool red,bool lit)
        {
            float l=.38f+grain+.1f*Sin(along*.04f);
            if (edge<1) return edge<.5f ? Ink : Bronze;
            if (edge<3) l+=.52f-(edge-1)*.3f;
            if (edge>3.5f && edge<5.5f)
            {
                if (along%7<4.5f) return edge<4.5f ? (lit || red ? Gold : Gilt) : Sepia;
                l-=.32f;
            }
            if (edge>6 && edge<7) l+=.32f;
            if (lit) l+=.28f;
            return red ? Color.Lerp(new Color32(80,13,22,255),new Color32(218,65,38,255),l) :
                         Color.Lerp(new Color32(42,19,19,255),new Color32(134,66,35,255),l);
        }

        public static Texture2D Boards()
        {
            // Mirror a single board at the spine. Leave the reading area clear
            // so the original vellum shows through the transparent edge wash.
            var p=new GuildEngraving(1120,1084);
            for (int j=0;j<p.H;j++)
            {
                float y=82+j*.5f+.25f;
                float end=Min(y-99,605-y);
                int width=end<40 ? p.W : 148;
                for (int i=0;i<width;i++)
                {
                    float x=i*.5f+.25f;
                    float side=x-34;
                    float edge=Min(side,end);
                    float grain=p.J(.22f)-.11f;
                    Color tint;
                    if (edge>=0)
                    {
                        float d=edge/40;
                        float age=(1-d)*(1-d)*(.19f+.24f*(1-d)+grain);
                        if (edge<1) age+=.32f;
                        else if (edge<2) age=.02f;
                        tint=new Color(.43f,.19f,.045f,age);
                    }
                    else
                    {
                        // Each leaf in the stack extends a little lower and
                        // further out than the previous one.
                        float depth=Max(-side,y-605);
                        float lip=Min(x-8,Min(y-87,623-y));
                        lip=Min(lip,(x-8+Min(y-87,623-y)-6)*.707f);
                        if (depth>0 && depth<=9 && y>=99+depth*.62f)
                        {
                            float ridge=Repeat(depth+.24f*Sin((side<0 ? y : x)*.11f),2.3f);
                            float light=.93f-.04f*depth+grain-.32f*ridge;
                            tint=Color.Lerp(new Color32(95,48,20,255),new Color32(255,227,161,255),light);
                        }
                        else if (lip<0)
                            tint=new Color(.03f,.01f,.01f,Clamp01(1+lip/8)*.75f);
                        else
                        {
                            tint=Hide(lip,x+y,grain,false,false);
                            float shadow=Clamp01((15+edge)/6)*.68f;
                            tint=Color.Lerp(tint,Color.black,shadow);
                        }
                    }
                    p.pixels[(p.H-j-1)*p.W+i]=tint;
                }
            }
            // Brass corner guards with a stepped inner edge, and domed nails.
            foreach (int sign in new[]{1,-1})
            {
                float y=sign>0 ? 5 : 541;
                void Guard(float d,Color c)
                {
                    float u=8+d,v=y+sign*d;
                    p.Polygon(c,u,v+sign*7,u+7,v,57,v,49,v+sign*5,u+11,v+sign*5,
                        u+8,v+sign*8,u+8,v+sign*37,u,v+sign*47);
                }
                Guard(0,Bronze);
                Guard(1,Gold);
                Guard(2,Gilt);
                for (int n=0;n<3;n++)
                {
                    float u=n==1 ? 41 : 14, v=y+sign*(n==2 ? 30 : n==1 ? 4 : 6);
                    p.Stroke(u,v,u,v,Ink,2.6f);
                    p.Stroke(u,v,u,v,Bronze,2);
                    p.Stroke(u-.5f,v-.5f,u-.5f,v-.5f,Gold,1.4f);
                }
            }
            return LedgerTexture("Sewn calfskin and gilt leaves",p.W,p.H,p.pixels);
        }

        public static Texture2D Gutter()
        {
            var p=new GuildEngraving(248,1012);
            for (int i=0;i<p.W;i++)
            {
                float x=i*.5f+.25f-62,d=Abs(x);
                float shade=.82f*Exp(-d/11)+.17f*Exp(-d/28);
                // The light catches the crown of each leaf, strongest on the left.
                float glow=Clamp01(1-Abs(d-32)/30)*(x<0 ? .39f : .19f);
                Color32 ink=shade>glow ? new Color(.21f,.09f,.04f,shade-glow) :
                    new Color(1,.98f,.85f,glow-shade);
                for (int j=0;j<p.H;j++) p.pixels[j*p.W+i]=ink;
            }
            for (int j=0;j<10;j++)
            {
                int y=36+48*j;
                for (int side=-1;side<=1;side+=2)
                {
                    int x=62+side*8;
                    p.Stroke(x,y-3,x,y+3,Bronze,2.5f);
                    p.Stroke(x,y-3,x,y+3,Ink,1.6f);
                    p.Stroke(54,y+side*3,70,y-side*3,p.pen,1.6f);
                    p.Stroke(54,y+side*3,70,y-side*3,Gilt,1.1f);
                    p.Stroke(54,y+side*3-.5f,70,y-side*3-.5f,Gold,.48f);
                }
            }
            return LedgerTexture("Cross-laced signatures",p.W,p.H,p.pixels);
        }

        public static Texture2D Tab(bool active,bool lit)
        {
            var p=new GuildEngraving(282,active ? 104 : 72);
            for (int j=0;j<p.H;j++)
            for (int i=0;i<p.W;i++)
            {
                float x=i*.5f+.25f,y=j*.5f+.25f;
                float side=Min(x,141-x);
                float edge=Min(Min(side,y),(side+y-7)*.707f);
                if (active) edge=Min(edge,52-y-Abs(x-70.5f)*.18f);
                if (edge<0) continue;
                float grain=p.J(.21f)-.105f+.15f*(1-y/18);
                Color tone=Hide(edge,x+y,grain,active,lit);
                if (active && edge<2) tone=edge<1 ? Bronze : Gold;
                if (!active) tone=Color.Lerp(tone,Color.black,Clamp01((y-28)/10)*.8f);
                p.pixels[(p.H-j-1)*p.W+i]=tone;
            }
            // A recessed field keeps each small gold device legible.
            p.Stroke(23,18,23,18,Ink,14.5f);
            p.Stroke(23,18,23,18,active || lit ? Gold : Bronze,13.8f);
            p.Stroke(23,18,23,18,active ? Malachite : Ink,12.7f);
            if (active)
            {
                p.Polygon(Gold,62,44,70,39,78,44,70,49);
                p.Polygon(Malachite,66,44,70,42,74,44,70,46);
            }
            return LedgerTexture("Chapter tab",p.W,p.H,p.pixels);
        }

        // An illuminated capital at the four corners, reflected on the page.
        public static Texture2D Corner()
        {
            var plate = new GuildEngraving(256,240);
            var red = (Color32)Oxblood;
            var gilt = (Color32)Gilt;
            var dark = (Color32)Sepia;
            for (int axis=0;axis<2;axis++)
            {
                void Line(float a,float b,float c,float d,Color32 color,float weight=.6f)
                {
                    if (axis==0) plate.Stroke(a,b,c,d,color,weight);
                    else plate.Stroke(b,a,d,c,color,weight);
                }
                // A climbing stem with alternating leaves and a curling tendril.
                for (int i=0;i<96;i++)
                {
                    float t=i*.153f;
                    float x=i+16, y=12+4*Mathf.Sin(t);
                    Line(x,y,x+1,12+4*Mathf.Sin(t+.153f),i<60 ? red : dark);
                    if (i%10!=0 || i>80) continue;
                    Color32 leaf=i%30==0 ? red : i%30==10 ? (Color32)Malachite : gilt;
                    for (int k=0;k<10;k++)
                    {
                        float m=k/10f;
                        float off=(i%20==0 ? 1 : -1)*(6*m+3*Mathf.Sin(m*Mathf.PI));
                        Line(x+k,y+off,x+k+1,y+off,leaf,.6f+1.65f*Mathf.Sin(m*Mathf.PI));
                    }
                    Line(x+2,y+(i%20==0 ? 3 : -3),x+7,y+(i%20==0 ? 7 : -7),Gold,.4f);
                }
                float u=27,v=12;
                for (int i=0;i<55;i++)
                {
                    float t=i*.16f, radius=9-i*.15f;
                    float a=27+radius*Mathf.Sin(t), b=20-radius*Mathf.Cos(t);
                    Line(u,v,a,b,dark,.7f);
                    u=a; v=b;
                }
            }
            // Gilded quatrefoil with a cut green centre.
            for (int i=0;i<4;i++)
            {
                float x=11+5*Cos(i*PI/2),y=11+5*Sin(i*PI/2);
                plate.Stroke(x,y,x,y,dark,5);
                plate.Stroke(x,y,x,y,Gold,4.3f);
                plate.Stroke(x,y,x,y,red,3.5f);
            }
            plate.Polygon(gilt,2,11,11,2,20,11,11,20);
            plate.Polygon(Malachite,5,11,11,5,17,11,11,17);
            plate.Stroke(9,10,11,8,Gold,.8f);
            return LedgerTexture("Acanthus",plate.W,plate.H,plate.pixels);
        }

        public static Texture2D Bookmarks()
        {
            var plate = new GuildEngraving(8*64,64);
            int index=0;
            void Draw(params float[] p)
            {
                for (int i=2;i<p.Length;i+=2)
                    plate.Stroke(32*index+p[i-2],p[i-1],32*index+p[i],p[i+1],Gold,.92f);
            }
            // Shield, banners, almanac, crossed blades, hammer, compass, lantern and ledger.
            Draw(16,2,28,7,26,20,16,30,6,20,4,7,16,2,16,29);
            Draw(9,13,23,13,16,20,9,13);
            index++;
            Draw(3,6,29,6); Draw(6,6,6,25,11,21,16,29,21,21,26,25,26,6);
            Draw(11,6,11,21); Draw(21,6,21,21); Draw(16,11,16,16);
            index++;
            Draw(4,7,28,7,28,27,4,27,4,7); Draw(4,13,28,13); Draw(10,3,10,10); Draw(22,3,22,10);
            Draw(12,17,12,24); Draw(20,17,20,24); Draw(8,20,24,20);
            index++;
            Draw(4,4,10,6,23,21,21,23,6,10,4,4); Draw(18,25,25,18); Draw(22,22,28,28);
            Draw(4,28,12,20); Draw(6,18,14,26); Draw(17,13,23,6,28,4,26,10,20,16);
            index++;
            Draw(6,11,12,3,26,14,20,22,6,11); Draw(13,17,4,27,7,30,16,19);
            Draw(15,7,10,14); Draw(22,12,17,19);
            index++;
            Draw(16,1,19,13,31,16,19,19,16,31,13,19,1,16,13,13,16,1);
            Draw(8,11,5,5,11,8); Draw(21,8,27,5,24,11); Draw(24,21,27,27,21,24); Draw(11,24,5,27,8,21);
            index++;
            Draw(8,12,16,5,24,12,8,12,10,26,22,26,24,12);
            Draw(13,7,13,3,19,3,19,7); Draw(7,29,25,29); Draw(16,23,13,20,17,14,19,20,16,23);
            index++;
            Draw(16,9,11,6,2,6,2,24,11,24,16,27,21,24,30,24,30,6,21,6,16,9,16,27);
            for (int i=11;i<23;i+=4) { Draw(6,i,11,i+1); Draw(21,i+1,26,i); }
            return LedgerTexture("Gilded chapter marks",plate.W,plate.H,plate.pixels);
        }
    }
}
