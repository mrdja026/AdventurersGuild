using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    static readonly Color Oxblood = new Color32(132,44,31,255);
    static readonly Color Sepia = new Color32(103,74,43,255);
    static readonly Color Gilt = new Color32(201,152,80,255);
    static readonly Color PageTrim = new Color32(165,128,78,255);
    Texture2D parchment, impression, woodcut;
    Font headingFont;
    GUIStyle headingStyle;

    void InitLedgerArt()
    {
        // Seed only the decorative paper. Simulation randomness remains untouched.
        var rng=new System.Random(391);
        const int w=512;
        var pixels=new Color32[w*w];
        for(int y=0;y<w;y++)
        for(int x=0;x<w;x++)
        {
            float value=(Mathf.PerlinNoise(x*.023f,y*.023f)-.5f)*15 +
                (Mathf.PerlinNoise(x*.13f,y*.11f)-.5f)*6+rng.Next(-4,5);
            byte Channel(int v) => (byte)Clamp(RoundToInt(v+value),0,255);
            pixels[y*w+x]=new Color32(Channel(244),Channel(228),Channel(192),255);
        }
        parchment=LedgerTexture("Vellum",w,w,pixels);
        const int d=192;
        pixels=new Color32[d*d];
        for(int y=0;y<d;y++)
        for(int x=0;x<d;x++)
        {
            float u=2f*x/d-1,v=2f*y/d-1;
            float angle=Atan2(v,u);
            float r=Sqrt(u*u+v*v);
            float edge=.92f+.03f*Sin(7*angle)+.022f*Cos(11*angle)+.018f*Sin(3*angle);
            float light=(v-u)*.14f + .29f;
            if (r>.7f) light+=.44f*Sin((r-.77f)/(edge-.7f)*6f);
            if (Abs(r-.64f)<.022f) light+=r<.64f?-.28f:.39f;
            Color wax=Color.Lerp(new Color32(102,22,22,255),new Color32(233,79,34,255),light);
            wax.a=Clamp01((edge-r)*160);
            pixels[y*d+x]=wax;
        }
        impression=LedgerTexture("Stamp",d,d,pixels);
        woodcut=GuildEngraving.Draw();
        tooling=GuildEngraving.Corner();
        chapterMarks=GuildEngraving.Bookmarks();
        InitBinding();
#if UNITY_WEBGL && !UNITY_EDITOR
        // Browsers cannot access the desktop's installed font files.
        headingFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        headingFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Cambria","Times New Roman"},42);
#endif
    }

    static Texture2D LedgerTexture(string label,int w,int h,Color32[] data)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,true) { name=label, wrapMode=TextureWrapMode.Clamp };
        t.SetPixels32(data);
        t.Apply(true,true);
        return t;
    }

    void ReleaseLedgerArt()
    {
        ReleaseBinding();
        if (tooling) Destroy(tooling);
        if (chapterMarks) Destroy(chapterMarks);
        if (woodcut) Destroy(woodcut);
        if (impression) Destroy(impression);
        if (parchment) Destroy(parchment);
        if (headingFont && Application.platform!=RuntimePlatform.WebGLPlayer) Destroy(headingFont);
    }

    void PaperPage(Rect r)
    {
        if (Event.current.type==EventType.Repaint && parchment) GUI.DrawTexture(r,parchment);
    }

    static void Rule(float x,float y,float width)
    {
        Fill(new Rect(x,y,width,1),PageTrim);
        Diamond(x+width/2,y+.5f,6,Sepia);
        Diamond(x+width/2-13,y+.5f,3,PageTrim);
        Diamond(x+width/2+13,y+.5f,3,PageTrim);
    }

    void WaxSeal(float x,float y,float radius,string initial=null)
    {
        if (Event.current.type!=EventType.Repaint || !impression) return;
        var bounds=new Rect(x-radius,y-radius,2*radius,2*radius);
        GUI.DrawTexture(new Rect(bounds.x+1,bounds.y+2,bounds.width,bounds.height),impression,
            ScaleMode.StretchToFill,true,0,new Color(.25f,.07f,.01f,.38f),0,0);
        GUI.DrawTexture(bounds,impression);
        if (initial!=null)
        {
            var field = new Rect(x-radius,y-radius,2*radius,2*radius);
            OrderLabel(field,initial,Gold,true);
            return;
        }
        Diamond(x,y,radius*.72f,new Color32(87,21,19,255));
        Diamond(x,y-1,radius*.60f,new Color32(222,105,56,255));
        Diamond(x,y,radius*.50f,Oxblood);
        Diamond(x,y,radius*.22f,Gold);
    }

    void ScriptTitle(float x,float y,float width,float height,string value,int size)
    {
        if (Event.current.type!=EventType.Repaint) return;
        headingStyle ??= new GUIStyle(GUI.skin.label){
            font=headingFont, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter,
            padding=new RectOffset(), wordWrap=false
        };
        headingStyle.fontSize=size;
        headingStyle.normal.textColor=Ink;
        GUI.Label(new Rect(x,y,width,height),value,headingStyle);
    }

    void MenuLabel(float x,float y,float width,float height,string value,int size,Color tone,bool wrap=false) =>
        Text(x,y,width,height,value,size,tone,false,TextAnchor.MiddleCenter,wrap);

    bool LedgerButton(int y,string label,bool primary=false,bool enabled=true,int x=622,int width=350)
    {
        var r=new Rect(x,y,width,46);
        bool hover=enabled && r.Contains(Event.current.mousePosition);
        Color bg=!enabled?new Color32(220,203,169,255):primary?Pine:hover?new Color32(244,211,159,255):new Color32(236,217,179,255);
        var trim=primary?Gilt:PageTrim;
        Fill(r,bg);
        Fill(new Rect(x,y,width,1),trim);
        Fill(new Rect(x,y+45,width,1),trim);
        Fill(new Rect(x,y,1,46),trim);
        Fill(new Rect(x+width-1,y,1,46),trim);
        if (primary || hover)
        {
            Diamond(x+18,y+23,8,primary?Gold:Oxblood);
            Diamond(x+width-18,y+23,8,primary?Gold:Oxblood);
        }
        if (hover && primary)
        {
            Fill(new Rect(x+6,y+5,width-12,1),Gilt);
            Fill(new Rect(x+6,y+40,width-12,1),Gilt);
        }
        Text(x,y,width,46,label,19,primary?Paper:enabled?Ink:Sepia,true,TextAnchor.MiddleCenter);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    bool BookTab(int y,string number,bool active)
    {
        var r=new Rect(1036,y,active?56:44,57);
        bool click=Hit(r,active?Oxblood:Pine);
        Fill(new Rect(r.xMax-5,r.y+4,1,49),Gilt);
        MenuLabel(r.x,r.y,r.width-4,57,number,18,Paper);
        return click;
    }

    void DrawLedger()
    {
        Fill(new Rect(62,45,1000,591),new Color32(26,18,16,255));
        Fill(new Rect(56,36,1004,592),new Color32(85,47,32,255));
        Fill(new Rect(62,42,992,580),Gilt);
        Fill(new Rect(64,44,988,576),Leather);
        for(int n=5;n>0;n--)
            Fill(new Rect(82-n*2,60+n*2,950+4*n,540),
                n%2==0?new Color32(168,131,83,255):new Color32(217,190,145,255));
        PaperPage(new Rect(82,60,478,540));
        PaperPage(new Rect(560,60,478,540));
        for(int i=0;i<15;i++)
        {
            var shade=Color.Lerp(new Color32(133,92,54,255),new Color32(244,228,192,255),Sqrt(i/15f));
            Fill(new Rect(558-2*i,60,2,540),shade);
            Fill(new Rect(560+2*i,60,2,540),shade);
        }
        for(int i=0;i<11;i++)
        {
            Fill(new Rect(553,94+i*47,14,3),Sepia);
            Fill(new Rect(554,93+i*47,12,2),Gilt);
        }
        foreach (int x in new[]{99,585})
        {
            Fill(new Rect(x,76,436,1),PageTrim);
            Fill(new Rect(x,583,436,1),PageTrim);
            Fill(new Rect(x,76,1,507),PageTrim);
            Fill(new Rect(x+435,76,1,507),PageTrim);
            foreach (int y in new[]{76,583})
            {
                Diamond(x,y,7,Sepia);
                Diamond(x+435,y,7,Sepia);
            }
        }
        if (leaf==Leaf.DevTools) return;
        MenuLabel(120,101,392,20,"T H E    R I V E R S I D E    C H A P T E R",13,Oxblood);
        ScriptTitle(102,127,432,61,"Adventurers’",50);
        ScriptTitle(102,178,432,66,"Guild",61);
        if (Event.current.type==EventType.Repaint)
            GUI.DrawTexture(new Rect(110,243,414,268),woodcut);
        Rule(155,536,322);
        WaxSeal(316,537,39);
        MenuLabel(608,553,379,19,leaf==Leaf.Settings || leaf==Leaf.DisplayCheck ?
            "II     ·     PREFERENCES" : "I     ·     GUILD AFFAIRS",12,Sepia);
    }
}
