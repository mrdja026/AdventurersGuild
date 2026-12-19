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
    // Runs only on an isolated smoke desktop and uses an isolated campaign.
    IEnumerator CheckCast()
    {
        if (!SmokeTest || Application.isBatchMode ||
            !System.Environment.GetCommandLineArgs().Contains("-guildScreens") ||
            !SaveDirectory.StartsWith(Path.Combine(Application.temporaryCachePath,"GuildSmoke")+Path.DirectorySeparatorChar))
        {
            Debug.LogError("FAIL cast test needs an isolated graphical player");
            Application.Quit(1);
            yield break;
        }
        while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        currentOptions.reduceMotion=true;
        var campaign=new GuildWeek(39);
        SetCampaign(campaign);
        bool valid=SaveCampaign() && RangerLook.Mode==1;
        var rotations=new Quaternion[15];
        foreach (string rig in new[]{"Viking","Rogue","Wizard"})
        foreach (string clip in new[]{"Walk","Run","Strike","Block","Cast"})
        {
            bool first=BlenderMotion.Sample(rig,clip,0,rotations,out var start);
            bool last=BlenderMotion.Sample(rig,clip,1,rotations,out var finish);
            if (!first || !last || float.IsNaN(start.y) || float.IsNaN(finish.y))
                Debug.LogError("FAIL Blender motion "+rig+" "+clip);
            valid &= first && last && !float.IsNaN(start.y) && !float.IsNaN(finish.y);
        }
        var saved=campaign.Save();
        var end=new WaitForEndOfFrame();
        bool review=System.Environment.GetCommandLineArgs().Contains("-guildEnvironment");
        IEnumerator PressViewKeys(params Key[] keys)
        {
            var device=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(device,new KeyboardState(keys));
            yield return null;
            yield return end;
            InputSystem.QueueStateEvent(device,new KeyboardState());
            yield return null;
            yield return end;
            InputSystem.RemoveDevice(device);
        }
        void VerifyView(bool ok,string name)
        {
            valid &= ok;
            if (ok) Debug.Log("PASS "+name);
            else Debug.LogError("FAIL "+name);
        }
        IEnumerator Photograph(string name)
        {
            yield return null;
            yield return null;
            yield return end;
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(name+".png",image.EncodeToPNG());
            Destroy(image);
        }
        if (review)
        {
            yield return Photograph("Riverside");
            valid &= YardAdditions.Ready && GameObject.Find("Detailed Timber") && GameObject.Find("Detailed Clinic");
            double startTime=Time.realtimeSinceStartupAsDouble;
            for (int sample=0;sample<30;sample++) yield return null;
            Debug.Log($"Yard 30-frame sample, paused player: {(Time.realtimeSinceStartupAsDouble-startTime)*1000/30:F1} ms/frame");
            bool loaded=GameObject.Find("Riverside study") && GameObject.Find("Crossed Keys") &&
                GameObject.Find("Guild crossing") && GameObject.Find("Silver current") && GameObject.Find("Bench");
            if (!loaded) Debug.LogError("FAIL Riverside geometry or station kit");
            valid &= loaded;
            focus=new Vector3(-3,.4f,-14.5f);
            viewSize=4.75f;
            yield return Photograph("Riverbank");
            focus=new Vector3(5.5f,.7f,-.4f);
            viewSize=4.4f;
            yield return Photograph("TrainingRacks");
            focus=new Vector3(.45f,.65f,-5.75f);
            viewSize=4f;
            yield return Photograph("Benches");
            var practice=new GuildWeek(39);
            practice.Assign("mira",0,Activity.Warding);
            SetCampaign(practice);
            yield return null;
            world.Tick(practice,selected,67f/24,67f/24);
            yield return end;
            var viewBefore=lens.transform.position;
            yield return PressViewKeys(Key.R);
            VerifyView(lens.orthographic && lens.transform.position==viewBefore && !hideControls &&
                GameObject.Find("Riverside staff") && GameObject.Find("Riverside postings"),"R leaves the training view unchanged");
            yield return PressViewKeys(Key.Home);
            VerifyView(!hideControls && lens.orthographic &&
                world.PointsAtBoard(lens.ScreenPointToRay(lens.WorldToScreenPoint(world.NoticeTop-Vector3.up))),"Home restores playable board");
            SetCampaign(campaign);
        }
        bool CheckSkin(string actor,string label,bool expected=true)
        {
            var subject=GameObject.Find(actor);
            var skins=subject ? subject.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(r=>r.enabled && !r.forceRenderingOff && r.sharedMesh).ToArray() : null;
            bool ok=subject && skins.Length==(expected ? 1 : 0);
            if (ok && expected)
                ok=skins[0].bones.Length>0 && skins[0].sharedMesh.vertexCount>1000 && skins[0].isVisible;
            if (!ok) Debug.LogError($"FAIL cast {label} actor {actor}, skins {skins?.Length}");
            return ok;
        }
        IEnumerator Capture(string name,string actor,bool expected=true)
        {
            yield return null;
            yield return null;
            yield return end;
            valid &= CheckSkin(actor,name,expected);
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(name+".png",frame.EncodeToPNG());
            Destroy(frame);
        }
        // Each founder starts on their class-specific job in the first block.
        for (int i=0;i<campaign.Heroes.Count;i++)
        {
            var hero=campaign.Heroes[i];
            PickMember(i);
            FollowMember();
            viewSize=2.85f;
            yield return Capture(hero.Id+"Work",hero.Id);
            ShowCourtyard(false);
            Go(Chapter.Heroes);
            yield return Capture(hero.Id+"Portrait",hero.Id+" portrait");
            if (i==0)
            {
                bool environment=GameObject.Find("Detailed Hall") && bookEdges && raisedGutter && bookEdgeMaterial;
                if (!environment) Debug.LogError("FAIL yard lodge or physical ledger");
                valid &= environment;
            }
            if (hero.Id!="tara")
            {
                var equipment=GameObject.Find(hero.Id+" portrait")
                    .GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Fitted equipment");
                if (equipment==0) Debug.LogError("FAIL fitted equipment "+hero.Id);
                valid &= equipment>0;
            }
            BrowseSubject(Prototype.Routine(hero.Role).Training);
            yield return Capture(hero.Id+"Training",hero.Id+" portrait");
            valid &= portrait!=null && portrait.Pose==Prototype.Routine(hero.Role).Training;
        }
        // F2 controls are tested as actual state changes and must not write the campaign.
        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F2));
        yield return null;
        yield return null;
        InputSystem.RemoveDevice(keyboard);
        foreach (int mode in new[]{0,2,1})
        {
            valid &= leaf==Leaf.DevTools;
            DevRangerForm(mode);
            valid &= DevActive && RangerLook.Mode==mode && !SaveCampaign();
            DevClose();
            yield return Capture("TaraForm"+mode,"tara portrait",mode!=0);
            if (mode!=1) ToggleDev();
        }
        ToggleDev();
        DevDone();
        valid &= !DevActive && Game==campaign && RangerLook.Mode==1 && saved.SequenceEqual(Game.Save()) &&
            File.Exists(CampaignPath) && saved.SequenceEqual(File.ReadAllBytes(CampaignPath));
        if (review)
        {
            var night=new GuildWeek(39);
            for (int block=0;block<3;block++) night.Step();
            SetCampaign(night);
            focus=new Vector3(-3,.6f,1.35f);
            viewSize=3.7f;
            yield return Photograph("Hearth");
            valid &= GameObject.Find("Detailed Campfire")!=null;
        }
        var missions=review
            ? new[]{Posting.Crossfire,Posting.Crossfire,Posting.BrokenWall,Posting.SplitPatrol}
            : new[]{Posting.Crossfire,Posting.Crossfire};
        for (int scenario=0;scenario<missions.Length;scenario++)
        {
            var mission=missions[scenario];
            var party=scenario==1 ? new[]{"tara","bora","milos","iva"} : new[]{"milos","iva","vuk","mira"};
            var battle=new GuildWeek(39);
            SetCampaign(battle);
            if (!Game.Dispatch(party,new Priority[4],Stance.Balanced,Retreat.LastStanding,mission))
            {
                Debug.LogError("FAIL cast dispatch "+string.Join(",",party));
                valid=false;
                break;
            }
            Game.EndDay();
            ChangeSpeed(1);
            Game.Advance(Prototype.RoadMs);
            ChangeSpeed(0);
            OpenQuests();
            WatchBattle();
            yield return null;
            yield return null;
            yield return end;
            var grid=GameObject.Find("Tactical grid");
            bool scenery=Game.Encounter.Mission==mission && grid &&
                grid.GetComponent<MeshFilter>().sharedMesh.vertexCount==73*6 &&
                grid.GetComponent<MeshRenderer>().isVisible &&
                GameObject.Find("Cycles "+mission) &&
                GameObject.Find("Cycles "+mission).GetComponent<MeshRenderer>().isVisible;
            if (!scenery) Debug.LogError("FAIL environment or grid "+mission);
            valid &= scenery;
            for (int i=0;i<party.Length;i++)
                valid &= CheckSkin(Game.Encounter.Units[i].Name,"battle "+party[i]);
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            string shot=scenario<2 ? "Battle"+party[0] : mission.ToString();
            File.WriteAllBytes(shot+".png",frame.EncodeToPNG());
            Destroy(frame);
            if (review && scenario!=1)
            {
                int move=0;
                // Prefer a longer guild route so the arrows have room to show.
                int best=0;
                for (int i=0;i<Game.Encounter.Turns.Count;i++)
                {
                    var turn=Game.Encounter.Turns[i];
                    if (turn.Path.Count<2) continue;
                    int score=turn.Path.Count+(turn.Actor<4 ? 2 : 0);
                    if (score<=best) continue;
                    best=score;
                    move=i;
                    if (score>=5) break;
                }
                if (best==0)
                {
                    valid=false;
                    Debug.LogError("FAIL no movement "+mission);
                }
                else
                {
                    ChangeSpeed(1);
                    Game.Advance(Prototype.TurnMs*move+158);
                    ChangeSpeed(0);
                    valid &= Game.TurnIndex==move && Game.Phase==TripPhase.Fighting;
                    yield return Photograph(mission+"Move");
                    yield return PressViewKeys(Key.F3);
                    VerifyView(hideControls && WatchingBattle,"F3 battle view");
                    yield return Photograph(mission+"Clean");
                    yield return PressViewKeys(Key.F3);
                    VerifyView(!hideControls && WatchingBattle,"F3 restores battle controls");
                    var projection=lens.transform.rotation;
                    var size=lens.orthographicSize;
                    trackAction=true;
                    yield return new WaitForSecondsRealtime(.7f);
                    yield return Photograph(mission+"Track");
                    VerifyView(lens.orthographic && lens.orthographicSize<size &&
                        lens.transform.rotation==projection && grid.GetComponent<MeshRenderer>().isVisible,
                        mission+" tracks action at the Blender angle");
                    trackAction=false;
                }
            }
            ExitBattle();
            yield return null;
            yield return end;
        }
        if (valid) Debug.Log("PASS cast courtyard jobs, portraits, training, battle, F2 forms and campaign restore");
        else Debug.LogError("FAIL cast player check");
        Application.Quit(valid ? 0 : 1);
    }
}
#endif
