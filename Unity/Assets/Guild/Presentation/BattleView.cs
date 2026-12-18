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
        var angle=Quaternion.Euler(33,-3,0);
        SoundDice();
        clearing.Sample(Game,angle);
        Vector3 focusAt=Vector3.zero;
        float zoom=1;
        if (trackAction && Game.Phase==TripPhase.Fighting)
        {
            var current=Game.Encounter.Turns[Game.TurnIndex];
            Vector3 a=clearing.Position(current.Actor), b=clearing.Position(current.Target);
            focusAt=Vector3.Lerp(a,b,.53f)-clearing.Centre;
            zoom=Clamp(.63f+Vector3.Distance(a,b)*.023f,.63f,.92f);
        }
        // Only the camera eases in wall time. Pose, impact and dice come from Game.
        float ease=1-Exp(-FrameSeconds*5.6f);
        battleFocus=Vector3.Lerp(battleFocus,focusAt,ease);
        fieldZoom=Lerp(fieldZoom,zoom,ease);
        var center=clearing.Centre+battleFocus+Vector3.up*.73f;
        lens.orthographic=true;
        lens.orthographicSize=Max(5.32f,7.2f/lens.aspect)*fieldZoom;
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
        // Draw the acting miniature's plate last while passing a front line.
        for (int i=0;i<battle.Units.Count;i++)
            if (active==null || i!=active.Actor) BattlePlate(i,false,w,h,scale);
        if (active!=null)
        {
            BattlePlate(active.Actor,true,w,h,scale);
            if (completed>Game.TurnIndex)
            {
                float t=InverseLerp(.55f,1,Game.TurnProgress);
                Vector2 p=BattlePoint(active.Target,scale,1.43f+.76f*t);
                string value=active.Healing ? "+"+active.Amount : !active.Hit ? "Miss" :
                    active.Critical ? "Critical  −"+active.Amount : "−"+active.Amount;
                Text(p.x-70,p.y+1,140,31,value,22,Umber,true,TextAnchor.MiddleCenter);
                Text(p.x-70,p.y-1,140,31,value,22,active.Healing ? GuildTeal : Gold,true,TextAnchor.MiddleCenter);
            }
        }

        Frame(new Rect(14,14,288,55));
        if (HudButton(new Rect(22,23,136,37),"‹  Quest board")) ExitBattle();
        if (HudButton(new Rect(162,23,132,37),trackAction ? "Wide view" : "Track action",trackAction))
            trackAction=!trackAction;
        Frame(new Rect(w-302,14,288,55));
        if (HudButton(new Rect(w-294,23,79,37),Game.Speed==0 ? "Resume":"Pause",Game.Speed==0))
            ChangeSpeed(Game.Speed==0 ? 1:0);
        if (HudButton(new Rect(w-211,23,71,37),"Slow",watch && Game.Speed>0)) Watch();
        if (HudButton(new Rect(w-136,23,55,37),"1×",!watch && Game.Speed==1)) ChangeSpeed(1);
        if (HudButton(new Rect(w-77,23,55,37),"2×",!watch && Game.Speed==2)) ChangeSpeed(2);

        float mid=w*.5f;
        Frame(new Rect(mid-210,14,420,55));
        Diamond(mid-183,41,11,GuildTeal);
        Diamond(mid+183,41,11,MercRed);
        Text(mid-175,17,350,19,"T H E   S I L E N T   W A T C H",12,Linen,true,TextAnchor.MiddleCenter);
        string phase=active!=null ? "Round "+active.Round : returning ?
            battle.Victory ? "Victory" : battle.Withdrew ? "Withdrawal" : "Defeat" : "Approaching the clearing";
        Text(mid-170,35,340,26,phase,19,Gold,true,TextAnchor.MiddleCenter);

        float y=h-101, x=mid-490;
        Frame(new Rect(x,y,980,87));
        float progress=active!=null ? Game.TurnProgress : Game.JourneyProgress;
        Fill(new Rect(x+9,y+78,962*progress,2),Gold);
        string who=active==null ? returning ? "THE ROAD HOME" : "RIVERSIDE WATCH" : "NOW   ·   "+active.Action.ToUpperInvariant();
        string action=active==null ? returning ? "Returning to the guild" : "Entering the woods" :
            battle.Units[active.Actor].Name+"   ›   "+battle.Units[active.Target].Name;
        Text(x+21,y+10,236,22,who,13,Gold,true);
        Text(x+21,y+31,236,37,action,18,Paper,true);
        Fill(new Rect(x+251,y+13,1,51),Bronze);

        // Keep the last resolved roll readable until the next impact. Never
        // reveal future dice just because the battle has already been seeded.
        if (Event.current.type==EventType.Repaint)
        {
            var matrix=GUI.matrix;
            float turn=BookMotion && active!=null ? InverseLerp(.28f,.55f,progress) : 1;
            float bounce=Sin(PI*turn);
            float size=69-14*bounce;
            var pivot=new Vector2(x+299.5f,y+39.5f-6*bounce);
            if (turn<1) GUIUtility.RotateAroundPivot(360*SmoothStep(0,1,turn),pivot);
            GUI.DrawTexture(new Rect(pivot.x-size*.5f,pivot.y-size*.5f,size,size),battleDie);
            if (bounce<.1f)
                Text(x+265,y+9,69,65,last==null ? "?" : last.Healing ? "+" : last.Die.ToString(),
                    18,Paper,true,TextAnchor.MiddleCenter);
            GUI.matrix=matrix;
        }
        string heading=returning ? battle.Victory ? "The watchman’s lantern is safe" : "The lantern remains in the clearing" :
            last==null ? "Drive off the mercenaries" :
            $"{battle.Units[last.Actor].Name}   ·   {last.Action}   ›   {battle.Units[last.Target].Name}     "+
            (last.Healing ? $"+{last.Amount} HP" : !last.Hit ? "Miss" : (last.Critical?"Critical   ":"Hit   ")+$"−{last.Amount} HP");
        string detail=last==null ? "Recover the lantern and bring it home. The company fights on its own." :
            (last.Healing ? "" : "d20    ")+last.Breakdown;
        Text(x+349,y+11,614,27,heading,18,Gold,true);
        Text(x+349,y+38,614,29,detail,detail.Length>68 ? 13 : 15,Paper);
        GUI.matrix=saved;
    }

    Vector2 BattlePoint(int i,float scale,float height)
    {
        var pixel=lens.WorldToScreenPoint(clearing.Position(i)+Vector3.up*height);
        return new Vector2(pixel.x,Screen.height-pixel.y)/scale;
    }

    void BattlePlate(int index,bool acting,float width,float height,float scale)
    {
        var fight=Game.Encounter;
        var unit=fight.Units[index];
        int hp=fight.Hp(index,Game.CompletedTurns);
        bool returning=Game.Phase==TripPhase.Returning;
        Vector2 p=BattlePoint(index,scale,hp==0 && !(returning && index<4) ? 1.49f:2.26f);
        if (p.x<55 || p.x>width-55 || p.y<96 || p.y>height-99) return;
        var tint=index<4 ? GuildTeal:MercRed;
        float x=p.x-52, y=p.y-29;
        if (acting) Fill(new Rect(x-2,y-2,108,32),Gold);
        Fill(new Rect(x,y,104,28),Umber);
        Text(x+5,y,65,22,unit.Name,14,tint,true);
        string points=Game.Phase==TripPhase.Outbound ? "I "+unit.Initiative : hp+"/"+unit.MaxHp;
        Text(x+65,y,34,22,points,12,Paper,true,TextAnchor.MiddleRight);
        Fill(new Rect(x+4,y+21,96,4),Leather);
        if (hp>0) Fill(new Rect(x+4,y+21,96f*hp/unit.MaxHp,4),tint);
    }
}
