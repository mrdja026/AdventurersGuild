using System;
using System.Collections;
using System.IO;
using System.Linq;
using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    bool showPaper;
    int frame=-1;
    int[] beats;
    bool matte;
    Light fill, edge;
    const int Rate=24;
    float Span(int a,int b) => Clamp01((frame-a)/(float)(b-a));

    void LateUpdate()
    {
        if (matte) return;
        NormalCamera();
        if (lens) lens.nearClipPlane=.2f;
        if (frame<0 || showPaper || !lens) return;
        void Take(Vector3 center,float size,float pitch,float yaw)
        {
            var q=Quaternion.Euler(pitch,yaw,0);
            lens.orthographicSize=size;
            bool close=frame>=636 && frame<792;
            if(close) { lens.orthographic=false; lens.fieldOfView=20; }
            float distance=close ? size/Tan(Deg2Rad*10) : 36;
            if(close || frame>=948 && frame<1008 || frame>=480 && frame<531)
                lens.nearClipPlane=distance-(close ? 1.52f : frame>=948 ? 2.9f : 2.2f);
            lens.transform.SetPositionAndRotation(center-q*Vector3.forward*distance,q);
        }
        world.RemoveRing();
        float p;
        if (frame<84)
        {
            p=Span(0,84);
            Take(Vector3.Lerp(new Vector3(-2.65f,.4f,-12),new Vector3(-.8f,1.1f,-2.4f),p*(2-p)),
                 6.3f+3*p,37+4*p,-36+14*p);
        }
        else if(frame<336)
        {
            p=Span(276,336);
            Take(world.Position(3)+new Vector3(0,1.25f,.52f),2.08f-.54f*p,27-8*p,-69-22*p);
        }
        else if(frame<384)
        {
            p=Span(336,384);
            Take(world.Position(0)+new Vector3(.46f,1,.2f),1.78f+.28f*p,23+11*p,-16-19*p);
        }
        else if(frame<531)
        {
            p=Span(480,531);
            Take(world.Position(0)+new Vector3(-.55f,1,-.16f),2.08f-.47f*p,33,-31+9*p);
        }
        else if(frame<576)
        {
            p=Span(531,576);
            Take(world.Position(3)+new Vector3(.22f,1.1f,-.43f),1.72f+.27f*p,20+12*p,-34+22*p);
        }
        else if(frame<792)
        {
            p=Span(636,792);
            float spin=SmoothStep(0,1,Span(638,728));
            Vector3 at=world.OnBridge(4,-3,-15,157+360*spin,0,frame/24f);
            Take(at+Vector3.up*1.04f+Vector3.left*.72f,1.48f-.18f*Sin(PI*p),11,-5+14*p);
            fill.intensity=7.5f+17*Exp(-Pow((frame-696)/9f,2));
            edge.intensity=10+25*Exp(-Pow((frame-696)/9f,2));
        }
        else if(frame<1008)
        {
            p=Span(948,1008);
            float z=-12.05f-4.55f*p;
            for(int j=0;j<4;j++)
                world.OnBridge(new[]{0,1,4,3}[j],-3.0f+(j%2==0 ? -.53f:.53f),z+1.62f*(j/2),
                    180,1+4.55f*p+.21f*j,frame/24f);
            Take(new Vector3(-3,1.2f,z+.78f),2.87f+.75f*p,26+10*p,-44-19*p);
        }
        else if(clearing!=null && WatchingBattle)
        {
            if(frame<1068)
            {
                p=Span(1008,1068);
                Take(clearing.Centre+new Vector3(-2f*(1-p),0,.8f),5.25f+1.11f*p,Atan2(25,18.81f)*Rad2Deg,0);
            }
            else if (Game.Phase==TripPhase.Fighting)
            {
                var turn=Game.Encounter.Turns[Game.TurnIndex];
                var a=clearing.Position(turn.Actor);
                var b=clearing.Position(turn.Target);
                float hit=SmoothStep(0,1,Game.TurnProgress);
                var centre=Vector3.Lerp(a,b,.29f+.32f*hit)+Vector3.up*.91f;
                var q=Quaternion.Euler(Atan2(25,18.81f)*Rad2Deg,0,0);
                var sep=Quaternion.Inverse(q)*(b-a);
                float size=Max(2.08f,Abs(sep.y)*.57f+1.18f,Abs(sep.x)*.37f+.84f);
                if(frame>=1200) size=Lerp(size,1.43f,Span(1200,1248));
                Take(centre,size,Atan2(25,18.81f)*Rad2Deg,0);
            }
        }
    }
    void LogTurns()
    {
        var turns=Game.Encounter.Turns;
        for(int i=0;i<turns.Count;i++)
        {
            var a=turns[i];
            Debug.Log($"TURN {i} actor {a.Actor} target {a.Target} move {a.Path.Count} hit {a.Hit} dmg {a.Amount} crit {a.Critical}");
        }
        beats=new[]{2,5,10,14};
    }
    void Require(bool ok,string eventName)
    {
        if(!ok) throw new InvalidOperationException("FAIL "+eventName);
        Debug.Log($"CUE {frame} {eventName} {Game.Block} {Game.Phase}");
    }
    IEnumerator Start()
    {
        if(!SmokeTest || Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-dawn"))
        { allowQuit=true; Application.Quit(1);yield break; }
        while(!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        var end=new WaitForEndOfFrame();
        bool film=Environment.GetCommandLineArgs().Contains("-film");
        var path=Path.GetFullPath("frames");
        Directory.CreateDirectory(path);
        Time.captureFramerate=Rate;
        currentOptions.reduceMotion=false;
        var schedule=new GuildWeek(39);
        schedule.Assign("mira",0,Activity.Idle);
        schedule.Assign("milos",0,Activity.Idle);
        SetCampaign(schedule);
        Watch();
        for(frame=0;frame<1248;frame++)
        {
            try
            {
                switch(frame)
                {
                    case 84: ChangeSpeed(0); SetCampaign(new GuildWeek(39)); ShowCourtyard(false); OpenAtlas(Activity.Freight); break;
                    case 113: Go(Chapter.Roster); break;
                    case 145: PickMember(3); Go(Chapter.Heroes); break;
                    case 171: BrowseSubject(Activity.Warding); break;
                    case 209: Game.Assign("mira",0,Activity.Idle); BeginOrder(3,0); SelectPane(OrderPane.Training); break;
                    case 228: DraftOrder(Activity.Warding); break;
                    case 249: Require(SealOrder(),"ward order"); break;
                    case 276:
                        var yard=GuildWeek.Load(Game.Save());
                        yard.Assign("milos",0,Activity.Shields);
                        SetCampaign(yard);
                        world.Tick(Game,3,1.08f,1.08f);
                        Watch();break;
                    case 384:
                        var shifts=new GuildWeek(39);
                        shifts.Assign("milos",0,Activity.Idle);
                        SetCampaign(shifts); ShowCourtyard(false); BrowseSubject(Activity.Timber);break;
                    case 414: BeginOrder(0,0); SelectPane(OrderPane.Work); break;
                    case 433: DraftOrder(Activity.Timber); break;
                    case 454: Require(SealOrder(),"timber order"); break;
                    case 480: SetCampaign(GuildWeek.Load(Game.Save())); Watch();break;
                    case 576: ChangeSpeed(0); PickMember(4); ShowCourtyard(false); Go(Chapter.Heroes);break;
                    case 599: ToggleDev();break;
                    case 624: DevRangerForm(2); Require(RangerLook.Mode==2 && DevActive,"Kaede selected");break;
                    case 636:
                        DevClose(); ShowCourtyard(true); RangerLook.Mode=1;
                        Light Lamp(string name,Vector3 pos,Color color)
                        {
                            var l=new GameObject(name).AddComponent<Light>();
                            l.transform.position=pos;
                            l.type=LightType.Point;l.range=4.1f;l.color=color;
                            return l;
                        }
                        fill=Lamp("Bridge key",new Vector3(-4.42f,2.56f,-16.84f),new Color(1,.8f,.6f));
                        edge=Lamp("Bridge rim",new Vector3(-1.68f,2.21f,-14.15f),new Color(.31f,.78f,1));
                        break;
                    case 696: RangerLook.Mode=2; Require(RangerLook.Available,"transmog");break;
                    case 792: fill.enabled=edge.enabled=false;OpenQuests();break;
                    case 809: questPosting=Posting.Crossfire;break;
                    case 833: swapSlot=2;break;
                    case 857: questIds[2]="tara";swapSlot=-1;questRetreat=Retreat.LastStanding;break;
                    case 912: Require(SealQuest(),"sealed for dawn");ChangeSpeed(0); break;
                    case 948: AdvanceToDeparture();Require(Game.Phase==TripPhase.Outbound,"depart");ChangeSpeed(0);ShowCourtyard(true);break;
                    case 1008: OpenQuests();WatchBattle();ChangeSpeed(1);Game.Advance(1500);ChangeSpeed(0);LogTurns();break;
                }
                showPaper=frame>=84 && frame<276 || frame>=384 && frame<480 || frame>=576 && frame<636 || frame>=792 && frame<948;
                if (frame>=1008)
                {
                    int time;
                    if(frame<1068) time=1500+(frame-1008)*2500/60;
                    else
                    {
                        int n=frame<1112 ? 0 : frame<1156 ? 1 : frame<1200 ? 2 : 3;
                        float f=n<3 ? (frame-1068-44*n)/44f : (frame-1200)/62f;
                        time=Prototype.RoadMs+RoundToInt((beats[n]+f)*Prototype.TurnMs);
                    }
                    int now=(Game.Block-Game.DepartureBlock)*Prototype.BlockMs+Game.ElapsedMs;
                    if(time>now) { ChangeSpeed(1);Game.Advance(time-now);ChangeSpeed(0); }
                }
                if(Game.Speed>0) NormalPlayback();
            }
            catch(Exception e) {Debug.LogError(e);Application.Quit(1);yield break;}
            yield return end;
            if(frame%12==0) Debug.Log($"FRAME {frame} {chapter} {turning} {Game.Phase} {Game.TurnIndex} {Game.TurnProgress:F2}");
            if(!film && frame%12!=0 && frame!=119 && frame!=1247) continue;
            var capture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(path,$"f{frame:D4}.jpg"),capture.EncodeToJPG(97));
            Destroy(capture);
            if(frame>=636 && frame<792)
            {
                // Isolate the actual posed rig for a shallow focus pass in the cut.
                matte=true;
                var oldMask=lens.cullingMask;
                var oldColor=lens.backgroundColor;
                var flags=lens.clearFlags;
                var parts=GameObject.Find("tara").GetComponentsInChildren<Renderer>(true);
                int[] layers=parts.Select(r=>r.gameObject.layer).ToArray();
                foreach(var r in parts) r.gameObject.layer=29;
                lens.cullingMask=1<<29;
                lens.clearFlags=CameraClearFlags.SolidColor;
                lens.backgroundColor=Color.magenta;
                yield return end;
                var isolate=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(path,$"m{frame:D4}.jpg"),isolate.EncodeToJPG(98));
                Destroy(isolate);
                for(int j=0;j<parts.Length;j++) parts[j].gameObject.layer=layers[j];
                lens.cullingMask=oldMask;lens.clearFlags=flags;lens.backgroundColor=oldColor;
                matte=false;
            }
        }
        Debug.Log("DAWN COMPLETE");
        Application.Quit(0);
    }
}
sealed partial class CourtyardWorld
{
    public void RemoveRing()
    {
        ring.gameObject.SetActive(false);
        outline.gameObject.SetActive(false);
    }
    public Vector3 OnBridge(int index,float x,float z,float yaw,float distance,float sec)
    {
        var actor=roster[index];
        var at=new Vector3(x,RiversideArchitecture.DeckHeight(z),z);
        actor.Root.gameObject.SetActive(true);
        actor.Root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        actor.Motion.Camping=actor.Motion.Resting=false;
        actor.Motion.Pose(Activity.Idle,sec,distance,distance>0 ? 1 : 0);
        return at;
    }
}
