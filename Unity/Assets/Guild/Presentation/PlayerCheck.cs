#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    // Opt-in integration check against the real scene, player assemblies and board controls.
    void Start()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-guildSmoke") >= 0)
            StartCoroutine(CheckRecruitment());
    }

    IEnumerator CheckRecruitment()
    {
        // Batch players do not present frames or signal splash completion.
        bool capture = !Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildScreens") >= 0;
        if (capture)
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (!UnityEngine.Rendering.SplashScreen.isFinished && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot("Courtyard.png");
            yield return null;
        }
        yield return null;
        var camera = Camera.main;
        bool CanPick(int index)
        {
            var target = world.Position(index) + Vector3.up;
            return world.Pick(camera.ScreenPointToRay(camera.WorldToScreenPoint(target))) == index;
        }
        if (!InCourtyard || !camera.orthographic)
        {
            Debug.LogError("FAIL courtyard camera or selection");
            Application.Quit(1);
            yield break;
        }
        for (int index = 0; index < Game.Heroes.Count + Game.Recruiters; index++)
            if (!CanPick(index))
            {
                Debug.LogError($"FAIL opening selection {index}");
                Application.Quit(1);
                yield break;
            }
        if (capture)
        {
            credits = true;
            ScreenCapture.CaptureScreenshot("Credits.png");
            yield return null;
            credits = false;
        }
        if (capture && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildFilm") >= 0)
            yield return Film();

        // Sample the actual presentation clock separately from settlement.
        Vector3 startPoint = world.Position(0);
        Vector3 Joint(string name) => world.Joint(0,name);
        Vector3 axe = Joint("milos_ChopAxe");
        world.Tick(Game,0,.82f,.82f);
        if (Vector3.Distance(axe,Joint("milos_ChopAxe")) < .15f || Game.Gold != Prototype.StartingGold)
        {
            Debug.LogError("FAIL woodcutting motion");
            Application.Quit(1);
            yield break;
        }
        NextBlock();
        ChangeSpeed(0);
        world.Tick(Game,0,.53f,1.59f);
        Vector3 midway = world.Position(0);
        Vector3 boot = Joint("milos_FootL");
        world.Tick(Game,0,0,1);
        if (!world.Walking(0) || !CanPick(0) || Vector3.Distance(startPoint,midway)<1 ||
            world.Position(0)!=midway || boot!=Joint("milos_FootL"))
        {
            Debug.LogError("FAIL route or pause");
            Application.Quit(1);
            yield break;
        }
        world.Tick(Game,0,.06f,.18f);
        if (Vector3.Distance(boot-midway,Joint("milos_FootL")-world.Position(0))<.05f)
        {
            Debug.LogError("FAIL stationary legs");
            Application.Quit(1);
            yield break;
        }
        for (int i=0;i<20;i++) world.Tick(Game,0,.1f,.3f);
        if (world.Walking(0) || Vector3.Distance(world.Position(0),new Vector3(5.1f,0,-1.4f))>.01f ||
            Game.Block!=1 || Game.Gold!=50 || !CanPick(0))
        {
            Debug.LogError("FAIL training arrival or settlement");
            Application.Quit(1);
            yield break;
        }
        Debug.Log("PASS articulated work, travel, pause and arrival");
        Restart();
        yield return null;
        ShowCourtyard(false);
        if (capture) ScreenCapture.CaptureScreenshot("Planner.png");
        for (int i = 0; i < 2; i++)
        {
            yield return null;
            if (capture && i == 0)
            {
                recruiting = true;
                ScreenCapture.CaptureScreenshot("Dispatch.png");
                yield return null;
            }
            if (Game.Heroes.Count != 6 || Game.Gold != Prototype.StartingGold ||
                !SendScout(Prototype.RecruiterNames[i])) break;
            if (i == 0)
            {
                ChangeSpeed(10);
                float start = Time.realtimeSinceStartup;
                while (Game.Speed > 0 && Time.realtimeSinceStartup - start < 10) yield return null;
                if (Game.Speed != 0 || Game.ElapsedMs != 0 || Game.Block != Prototype.TripBlocks) break;
            }
            else for (int block = 0; block < Prototype.TripBlocks; block++)
            {
                NextBlock();
                if (block != 0) continue;
                ShowCourtyard(true);
                viewSize = 5;
                focus = new Vector3(6,1,-1);
                ChangeSpeed(0);
                world.Tick(Game,0,3,3);
                if (capture) ScreenCapture.CaptureScreenshot("Training.png");
                yield return null;
                if (!CanPick(0) || !CanPick(1))
                {
                    Debug.LogError("FAIL training selection");
                    Application.Quit(1);
                    yield break;
                }
                focus = Vector3.up;
                viewSize = DefaultSize;
                OpenRecruitment();
            }
            if (Game.Shortlist.Count != 2) break;
            if (capture && i == 0) ScreenCapture.CaptureScreenshot("Shortlist.png");
            var offer = Game.Shortlist[i];
            int gold = Game.Gold;
            yield return null;
            if (!Hire(offer.Id) || Game.Gold != gold - offer.Cost) break;
            int slot = Game.Block;
            Cycle(slot);
            Cycle(slot + 1);
            Cycle(slot + 1);
            Cycle(slot + 2);
            Cycle(slot + 2);
            NextBlock();
            NextBlock();
            NextBlock();
            if (capture && i == 1) ScreenCapture.CaptureScreenshot("Hire.png");
            yield return null;
            var recruit = Game.Heroes[selected];
            ShowCourtyard(true);
            if (capture && i == 1) ScreenCapture.CaptureScreenshot("Joined.png");
            yield return null;
            if (world.Position(selected) == world.Position(0) || !CanPick(selected)) break;
            ShowCourtyard(false);
            if (recruit.Id != offer.Id || recruit.Earned != Prototype.TimberPay || recruit.Skill <= 0 ||
                Game.Plan(Prototype.FighterId, slot) != Activity.Idle) break;
            Debug.Log($"Player check {recruit.Name} earned {recruit.Earned}, shields {recruit.Skill}");
            FinishWeek();
            if (capture && i == 1) ScreenCapture.CaptureScreenshot("Comparison.png");
            yield return null;
            Restart();
            if (i == 1 && Game.Heroes.Count == 6 && Game.Scout == null && selected == 0)
            {
                Debug.Log("PASS Guild recruitment player check");
                Application.Quit(0);
                yield break;
            }
        }
        Debug.LogError("FAIL Guild recruitment player check");
        Application.Quit(1);
    }

    IEnumerator Film()
    {
        const int fps = 24;
        Time.captureFramerate = fps;
        var end = new WaitForEndOfFrame();
        var directory = System.IO.Path.Combine(Application.dataPath,"Walkthrough");
        System.IO.Directory.CreateDirectory(directory);
        Watch();
        following = true;
        viewSize = 4;
        for (int frame=0;frame<fps*24;frame++)
        {
            if (frame==fps*4) SelectHero(1);
            if (frame==fps*8) SelectHero(0);
            if (frame==fps*22) SelectHero(1);
            yield return end;
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,$"frame{frame:D4}.jpg"), shot.EncodeToJPG(95));
            Destroy(shot);
        }
        Time.captureFramerate = 0;
        viewSize = DefaultSize;
        following = false;
        focus = Vector3.up;
        Restart();
        yield return null;
        yield return null;
    }
}
#endif
