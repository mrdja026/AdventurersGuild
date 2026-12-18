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
    IEnumerator CheckDevTools()
    {
        // This path is reachable only from the dedicated player smoke suite.
        if (!SmokeTest || !SaveDirectory.StartsWith(Path.Combine(Application.temporaryCachePath,"GuildSmoke")+
            Path.DirectorySeparatorChar)) throw new System.InvalidOperationException("Expected an isolated test directory");
        var original=Game;
        var starting=GuildWeek.NewCampaign(142);
        SetCampaign(starting);
        bool valid=!world.Walking(0) || world.Position(0)!=Vector3.zero;
        valid &= SaveCampaign();
        var bytes=File.ReadAllBytes(CampaignPath);
        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F2));
        yield return null;
        yield return null;
        InputSystem.RemoveDevice(keyboard);
        if (leaf!=Leaf.DevTools)
        {
            Debug.LogError("FAIL F2 hotkey");
            Application.Quit(1);
            yield break;
        }
        SelectDevHero(1);
        DevAdvance(7,true);
        valid &= DevActive && Game.Heroes[1].SkillFor(Activity.Restoration)>0 &&
            !SaveCampaign() && bytes.SequenceEqual(File.ReadAllBytes(CampaignPath));
        yield return null;
        ScreenCapture.CaptureScreenshot("F2Training.png");
        yield return null;
        DevClearTraining();
        valid &= Game.Heroes[1].Skill==0;
        DevClearRoster();
        valid &= devEmpty;
        devLevel=5;
        DevFresh(DevPreset.Standard);
        valid &= Game.Heroes[0].Level==5;
        devBattlePage=true;
        yield return null;
        ScreenCapture.CaptureScreenshot("F2Battle.png");
        yield return null;
        DevFight(true);
        valid &= Game.OnQuest && WatchingBattle && Game.Heroes.All(h=>h.Level==5);
        yield return null;
        ToggleDev();
        valid &= !DevCanEdit && !DevCanStart;
        DevDone();
        valid &= starting==Game && Game.Save().SequenceEqual(bytes);
        ToggleDev();
        DevFresh(DevPreset.Random);
        DevClose();
        ShowCourtyard(false);
        OpenSkillBook(1);
        yield return null;
        ScreenCapture.CaptureScreenshot("F2Abilities.png");
        yield return null;
        ToggleDev();
        devCampaignPage=true;
        devBattlePage=false;
        devConfirm=DevAction.Restart;
        ConfirmDevCampaign();
        valid &= !DevActive && Game.StandardStart && File.Exists(CampaignPath+".bak");
        ToggleDev();
        devCampaignPage=true;
        devConfirm=DevAction.Delete;
        yield return null;
        ScreenCapture.CaptureScreenshot("F2Confirm.png");
        yield return null;
        ConfirmDevCampaign();
        valid &= !CanContinue && leaf==Leaf.Title && !inCampaign;
        SetCampaign(original);
        ResumeGame();
        devLevel=1;
        devBattlePage=devCampaignPage=false;
        if (!valid) { Debug.LogError("FAIL isolated playtest session"); Application.Quit(1); yield break; }
        Debug.Log("PASS F2 hotkey, training, clear, level 5 battle, original restored, isolated campaign and file controls");
        yield return null;
    }
}
#endif
