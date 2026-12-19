using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    CourtyardWorld.Clearing clearing;
    Texture2D battleDie;
    bool trackAction;
    Vector3 battleFocus;
    float fieldZoom=1;
    readonly System.Collections.Generic.List<Rect> plates=new System.Collections.Generic.List<Rect>(12);
    static readonly Color GuildTeal=new Color32(119,225,194,255);
    static readonly Color MercRed=new Color32(255,147,111,255);

    void UpdateBattleView()
    {
        if (!WatchingBattle || !Game.OnQuest)
        {
            clearing?.Hide();
            battleFocus=Vector3.zero;
            fieldZoom=1;
            return;
        }
        if (!lens) return;
        if (clearing==null)
        {
            clearing=new CourtyardWorld.Clearing(world);
            battleDie=GuildEngraving.TwentySidedDie();
        }
        bool tactical=Game.Encounter!=null && Game.Encounter.IsHex;
        // Track action pans and zooms along the Blender projection plane.
        var angle=Quaternion.Euler(tactical ? Atan2(25,18.81f)*Rad2Deg : 42,
            tactical ? 0 : -4,0);
        SoundDice();
        clearing.Sample(Game,angle);
        Vector3 focusAt=Vector3.zero;
        float zoom=1;
        if (trackAction && Game.Phase==TripPhase.Fighting)
        {
            var current=Game.Encounter.Turns[Game.TurnIndex];
            Vector3 a=clearing.Position(current.Actor), b=clearing.Position(current.Target);
            focusAt=Vector3.Lerp(a,b,.53f)-clearing.Centre;
            var separation=Quaternion.Inverse(angle)*(b-a);
            zoom=Clamp((Abs(separation.y)*.55f+1.76f)/4.44f,.63f,.98f);
            zoom=Max(zoom,(Abs(separation.x)*.55f+1.3f)/(lens.aspect*6.05f));
        }
        // Only the camera eases in wall time. Pose, impact and dice come from Game.
        float ease=1-Exp(-FrameSeconds*5.6f);
        battleFocus=Vector3.Lerp(battleFocus,focusAt,ease);
        fieldZoom=Lerp(fieldZoom,zoom,ease);
        float wide=InverseLerp(.65f,1,fieldZoom);
        var center=clearing.Centre+battleFocus+Vector3.up*1.13f;
        if (tactical) center+=new Vector3(0,-1.13f,.81f)*wide;
        lens.orthographic=true;
        lens.orthographicSize=Max(tactical ? 6.48f : 6.05f,9.42f/lens.aspect)*fieldZoom;
        // Blender's ortho scale measures full width. Protect the top and
        // bottom ranks from the HUD when the window is wider than 16:10.
        if (tactical) lens.orthographicSize=Lerp(lens.orthographicSize,
            Max(6.75f,10.8f/lens.aspect)*fieldZoom,wide);
        lens.transform.SetPositionAndRotation(center-angle*Vector3.forward*25,angle);
    }

    void DisposeBattleView()
    {
        clearing?.Dispose();
        if (battleDie) Destroy(battleDie);
    }

    void DrawBattle()
    {
        if (!Game.OnQuest || clearing==null || !lens) return;
        var battle=Game.Encounter;
        int completed=Game.CompletedTurns;
        var active=Game.Phase==TripPhase.Fighting ? battle.Turns[Game.TurnIndex] : null;
        var last=completed>0 ? battle.Turns[completed-1] : null;
        bool returning=Game.Phase==TripPhase.Returning;
        var saved=GUI.matrix;
        float scale=HudScale, w=Screen.width/scale, h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        plates.Clear();
        // Draw the acting miniature's plate last while passing a front line.
        for (int i=0;i<battle.Units.Count;i++)
            if (active==null || i!=active.Actor) BattlePlate(i,false,w,h,scale);
        if (active!=null)
        {
            BattlePlate(active.Actor,true,w,h,scale);
            if (completed>Game.TurnIndex && (active.Healing || active.Die>0))
            {
                float t=InverseLerp(.55f,1,Game.TurnProgress);
                Vector2 p=BattlePoint(active.Target,scale,2.33f+.45f*t);
                string value=active.Rescue ? "Rescued" : active.Healing ? "+"+active.Amount : !active.Hit ? "Miss" :
                    active.Critical ? "Critical  −"+active.Amount : "−"+active.Amount;
                float radius=9+value.Length*5.7f;
                p.x=Clamp(p.x,radius+2,w-radius-2);
                p.y=Clamp(p.y,83,h-125);
                Fill(new Rect(p.x-radius,p.y-13,2*radius,26),Umber);
                Text(p.x-radius,p.y-13,radius*2,26,value,18,active.Healing ? GuildTeal : Gold,true,TextAnchor.MiddleCenter);
            }
        }

        Frame(new Rect(14,14,288,55));
        if (HudButton(new Rect(22,23,136,37),"‹  Quest board")) ExitBattle();
        if (HudButton(new Rect(162,23,132,37),trackAction ? "Wide view" : "Track action",trackAction))
            trackAction=!trackAction;
        Frame(new Rect(w-302,14,288,55));
        if (HudButton(new Rect(w-294,23,79,37),Game.Speed==0 ? "Resume":"Pause",Game.Speed==0))
            ChooseSpeed(Game.Speed==0 ? 1:0);
        if (HudButton(new Rect(w-211,23,71,37),"Slow",watch && Game.Speed>0)) Watch();
        if (HudButton(new Rect(w-136,23,55,37),"1×",!watch && Game.Speed==1)) ChangeSpeed(1);
        if (HudButton(new Rect(w-77,23,55,37),"2×",!watch && Game.Speed==2)) ChangeSpeed(2);

        float mid=w*.5f;
        Frame(new Rect(mid-210,14,420,55));
        Diamond(mid-183,41,11,GuildTeal);
        Diamond(mid+183,41,11,MercRed);
        string site=!battle.IsHex ? "The Silent Watch" : battle.Mission switch
        {
            Posting.SplitPatrol => "Split Patrol",
            Posting.Crossfire => "Crossfire",
            _ => "Broken Wall"
        };
        Text(mid-175,17,350,19,site.ToUpperInvariant()+(battle.IsHex ? "    /    THE SILENT WATCH" : ""),12,Linen,true,TextAnchor.MiddleCenter);
        string phase=active!=null ? "Round "+active.Round : returning ?
            battle.Victory ? "Victory" : battle.Withdrew ? "Withdrawal" : "Defeat" : "Approaching the clearing";
        Text(mid-170,35,340,26,phase,19,Gold,true,TextAnchor.MiddleCenter);

        float y=h-106, x=mid-490;
        Frame(new Rect(x,y,980,94));
        float progress=active!=null ? Game.TurnProgress : Game.JourneyProgress;
        Fill(new Rect(x+9,y+85,962*progress,2),Gold);
        string who=active==null ? returning ? "THE ROAD HOME" : "RIVERSIDE WATCH" : "NOW   ·   "+active.Action.ToUpperInvariant();
        string action=active==null ? returning ? "Returning to the guild" : "Entering the woods" :
            battle.Units[active.Actor].Name+(active.Actor==active.Target ? "" : "   ›   "+battle.Units[active.Target].Name);
        Text(x+18,y+6,230,20,who,13,Gold,true);
        Text(x+18,y+26,230,27,action,18,Paper,true);
        string note=returning ? "The road to Riverside" : "Total initiative on each plate";
        if (active!=null)
        {
            var unit=battle.Units[active.Actor];
            int charges=battle.Charges(active.Actor,completed);
            note=unit.Role+"   ·   Lv "+unit.Level+"   ·   "+charges+(charges==1 ? " charge" : " charges");
        }
        Text(x+18,y+53,230,24,note,14,Linen);
        Fill(new Rect(x+251,y+13,1,61),Bronze);

        // Keep the last resolved roll readable until the next impact. Never
        // reveal future dice just because the battle has already been seeded.
        if (Event.current.type==EventType.Repaint)
        {
            var matrix=GUI.matrix;
            float turn=BookMotion && active!=null && active.Die>0 ? InverseLerp(.28f,.55f,progress) : 1;
            float bounce=Sin(PI*turn);
            float size=69-14*bounce;
            var pivot=new Vector2(x+299.5f,y+39.5f-6*bounce);
            if (turn<1) GUIUtility.RotateAroundPivot(360*SmoothStep(0,1,turn),pivot);
            GUI.DrawTexture(new Rect(pivot.x-size*.5f,pivot.y-size*.5f,size,size),battleDie);
            if (bounce<.1f)
                Text(x+265,y+9,69,65,last==null ? "?" : last.Healing ? "+" : last.Die==0 ? "•" : last.Die.ToString(),
                    18,Paper,true,TextAnchor.MiddleCenter);
            GUI.matrix=matrix;
        }
        string heading=returning ? battle.Victory ? "The watchman’s lantern is safe" : "The lantern remains in the clearing" :
            last==null ? "Drive off the mercenaries" :
            $"{battle.Units[last.Actor].Name}   ·   {last.Action}"+
            (last.Actor==last.Target ? "" : "   ›   "+battle.Units[last.Target].Name)+"     "+
            (last.Rescue ? $"Rescued   +{last.Amount} HP" : last.Healing ? $"+{last.Amount} HP" :
                last.Die==0 ? "" : !last.Hit ? "Miss" : (last.Critical?"Critical   ":"Hit   ")+$"−{last.Amount} HP");
        string detail=last==null ? "Recover the lantern and bring it home. The company fights on its own." :
            (last.Die==0 ? "" : "d20    ")+last.Breakdown;
        string explanation=last==null || !battle.IsHex ? "Guild in green    ·    Mercenaries in red" :
            last.Reason+(last.Cost>0 ? $"    ·    {last.Cost} spent" : "");
        Text(x+349,y+7,614,25,heading,17,Gold,true);
        int fontSize=detail.Length>75 ? 12 : detail.Length>62 ? 14 : 15;
        Text(x+349,y+31,614,24,detail,fontSize,Paper);
        Text(x+349,y+55,614,23,explanation,14,Linen);
        GUI.matrix=saved;
    }

    Vector2 BattlePoint(int i,float scale,float height)
    {
        var pixel=lens.WorldToScreenPoint(clearing.Position(i)+Vector3.up*height);
        return new Vector2(pixel.x,Screen.height-pixel.y)/scale;
    }

    void BattlePlate(int index,bool acting,float width,float height,float scale)
    {
        if (Event.current.type!=EventType.Repaint) return;
        var fight=Game.Encounter;
        var unit=fight.Units[index];
        int hp=fight.Hp(index,Game.CompletedTurns);
        bool waiting=fight.Downed(index,Game.CompletedTurns);
        bool approaching=Game.Phase==TripPhase.Outbound;
        // Nudge plates clear of the next rank's faces in close formations.
        Vector2 p=BattlePoint(index,scale,0);
        if (p.x<43 || p.x>width-43 || p.y<61 || p.y>height-111) return;
        var tint=index<4 ? GuildTeal:MercRed;
        float shift=0;
        for (int i=0;i<fight.Units.Count;i++)
        {
            if (i==index) continue;
            Vector2 other=BattlePoint(i,scale,1.7f);
            var diff=p-other;
            if (Abs(diff.x)>58 || Abs(diff.y+13)>28) continue;
            shift+=Sign(diff.x)*Min(26,58-Abs(diff.x))*Clamp01((28-Abs(diff.y+13))*.09f);
        }
        for (int i=0;i<fight.Units.Count && shift!=0;i++)
        {
            if (i==index) continue;
            var diff=BattlePoint(i,scale,0)-p;
            if (Abs(diff.y)<26 && diff.x*shift>0)
                shift=Sign(shift)*Min(Abs(shift),Max(0,(Abs(diff.x)-90)*.5f));
        }
        p.x=Clamp(p.x+Clamp(shift,-26,26),45,width-45);
        float x=p.x-43, y=Min(height-134,p.y+2);
        // Offset names when a fighter walks behind the next rank. Keep the
        // closest clear spot without moving the character or its ground ring.
        float best=float.PositiveInfinity;
        var plate=new Rect(x,y,86,23);
        for (int row=-1;row<=2;row++)
        for (int col=-4;col<=4;col++)
        {
            var trial=new Rect(x+col*12,y+row*28,86,23);
            float cost=Abs(col)*12+Abs(row)*36+(row<0 ? 10:0);
            if (cost>=best || trial.x<2 || trial.xMax>width-2 || trial.y<71 || trial.yMax>height-108) continue;
            bool clear=true;
            foreach (var placed in plates)
                if (placed.Overlaps(trial)) { clear=false; break; }
            if (!clear) continue;
            best=cost;
            plate=trial;
        }
        x=plate.x;
        y=plate.y;
        plates.Add(new Rect(x-3,y-3,92,29));
        if (acting || waiting) Fill(new Rect(x-1.5f,y-1.5f,89,26),acting ? Gold : GuildTeal);
        Fill(new Rect(x,y,86,23),Umber);
        Text(x+5,y,57,18,unit.Name,13,hp==0 && !waiting ? Linen : tint,true);
        string points=approaching ? unit.Initiative.ToString() : waiting ? "Aid" : hp==0 ? "Out" : hp.ToString();
        Text(x+55,y,27,18,points,12,waiting ? GuildTeal : Paper,true,TextAnchor.MiddleRight);
        Fill(new Rect(x+4,y+18,78,3),Leather);
        if (hp>0) Fill(new Rect(x+4,y+18,78f*hp/unit.MaxHp,3),tint);
    }
}
