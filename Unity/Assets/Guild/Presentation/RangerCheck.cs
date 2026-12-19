#if UNITY_STANDALONE && !UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class GuildBoard
{
    // Standalone player only. The caller must run on an isolated desktop with
    // -guildSmoke -guildScreens -guildRanger and a fresh capture directory.
    IEnumerator CheckRanger()
    {
        if (!SmokeTest || Application.isBatchMode ||
            !System.Environment.GetCommandLineArgs().Contains("-guildScreens") ||
            !SaveDirectory.StartsWith(Path.Combine(Application.temporaryCachePath,"GuildSmoke")+Path.DirectorySeparatorChar) ||
            !RangerLook.Available)
        {
            Debug.LogError("FAIL ranger test needs isolated graphical player and local assets");
            Application.Quit(1);
            yield break;
        }
        while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        currentOptions.reduceMotion=true;
        var campaign=new GuildWeek(39);
        SetCampaign(campaign);
        bool valid=SaveCampaign() && RangerLook.Mode==1;
        var saved=campaign.Save();
        var end=new WaitForEndOfFrame();
        var labels=new[]{"Original","Ranger","Kaede"};
        var vertexCounts=new int[3];
        IEnumerator Capture(string view,int mode,string actor=null)
        {
            // Allow LateUpdate to sample the new appearance after the menu
            // closes and the portrait camera to complete a full render.
            yield return null;
            yield return null;
            if (view=="Archery")
            {
                // Capture the same full-draw hold on all three models (RangePose).
                float until=Time.realtimeSinceStartup+3;
                while (Time.realtimeSinceStartup<until &&
                    Mathf.Abs(Mathf.Repeat(Time.unscaledTime/2.2f,1)-.53f)>.045f)
                    yield return null;
            }
            yield return end;
            string name=labels[mode]+view;
            if (actor!=null)
            {
                var subject=GameObject.Find(actor);
                var skins=subject ? subject.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Where(r=>r.enabled && !r.forceRenderingOff && r.sharedMesh).ToArray() : null;
                bool ok=subject && RangerLook.Mode==mode && skins.Length==(mode==0 ? 0 : 1);
                if (ok && mode!=0)
                {
                    int count=skins[0].sharedMesh.vertexCount;
                    if (vertexCounts[mode]==0) vertexCounts[mode]=count;
                    ok=skins[0].bones.Length>0 && count>1000 && skins[0].isVisible && count==vertexCounts[mode];
                }
                if (!ok) Debug.LogError($"FAIL {name} actor {actor}, mode {RangerLook.Mode}, skins {skins?.Length}");
                valid &= ok;
            }
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(name+".png",frame.EncodeToPNG());
            Destroy(frame);
        }

        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F2));
        yield return null;
        yield return null;
        InputSystem.RemoveDevice(keyboard);
        foreach (int mode in new[]{1,2,0})
        {
            if (mode!=1) ToggleDev();
            valid &= leaf==Leaf.DevTools;
            DevRangerForm(mode);
            valid &= DevActive && RangerLook.Mode==mode && !SaveCampaign();
            yield return Capture("Panel",mode);
            DevClose();
            valid &= Game.Heroes[selected].Id=="tara";
            yield return Capture("Portrait",mode,"tara portrait");
            BrowseSubject(Activity.Archery);
            yield return Capture("Archery",mode,"tara portrait");
            valid &= portrait!=null && portrait.Pose==Activity.Archery;
            FollowMember();
            viewSize=2.85f;
            yield return Capture("Yard",mode,"tara");
        }

        // Include Tara explicitly. The default four-person team omits her.
        var party=new[]{"tara","milos","iva","mira"};
        if (!DevActive || !Game.Dispatch(party,new Priority[4],Stance.Balanced,Retreat.LastStanding,Posting.Crossfire))
        {
            Debug.LogError("FAIL ranger playtest dispatch");
            Application.Quit(1);
            yield break;
        }
        Game.EndDay();
        ChangeSpeed(1);
        Game.Advance(Prototype.RoadMs);
        var turns=Game.Encounter.Turns;
        int turn=turns.ToList().FindIndex(t=>t.Actor==0);
        valid &= turn>=0;
        Game.Advance((Mathf.Max(0,turn)*100+49)*Prototype.TurnMs/100);
        ChangeSpeed(0);
        OpenQuests();
        WatchBattle();
        foreach (int mode in new[]{0,1,2})
        {
            ToggleDev();
            DevRangerForm(mode);
            DevClose();
            valid &= WatchingBattle && Game.TurnIndex==turn;
            yield return Capture("Battle",mode,Game.Encounter.Units[0].Name);
        }
        ToggleDev();
        DevDone();
        valid &= vertexCounts[1]!=vertexCounts[2] && !DevActive && Game==campaign && !WatchingBattle && saved.SequenceEqual(Game.Save()) &&
            File.Exists(CampaignPath) && saved.SequenceEqual(File.ReadAllBytes(CampaignPath));
        yield return Capture("Return",1,"tara");
        if (valid) Debug.Log("PASS ranger F2, three forms, portrait, Archery, courtyard, battle and campaign restore");
        else Debug.LogError("FAIL ranger playtest");
        Application.Quit(valid ? 0 : 1);
    }
}
#endif
