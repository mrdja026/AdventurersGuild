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
            ScreenCapture.CaptureScreenshot("Planner.png");
        }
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
            else for (int block = 0; block < Prototype.TripBlocks; block++) NextBlock();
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
}
#endif
