using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class GuildBoard
{
    enum Leaf { Closed, Title, Pause, Settings, DisplayCheck, Replace, Leave, Quit, SaveError, Camp, Morning, DevTools }
    Leaf leaf;
    bool inCampaign, allowQuit;
    int menuFrame = -1;
    string notice;
    bool MenuVisible => leaf != Leaf.Closed;
    bool MenuCaptured => MenuVisible || menuFrame == Time.frameCount;

    void InitMenus()
    {
        Application.runInBackground = true;
        inCampaign = SmokeTest;
        if (!SmokeTest) Game=Guild.Simulation.GuildWeek.NewCampaign(devSeed);
        leaf = inCampaign ? Leaf.Closed : Leaf.Title;
        Application.wantsToQuit += CheckClose;
        InitSettings();
        InitLedgerArt();
        InitBookFoley();
        if (!SmokeTest && !Application.isBatchMode) StartCoroutine(PlayScore());
        if (!Application.isBatchMode) StartCoroutine(AnimatePages());
    }

    void OnDestroy()
    {
        Application.wantsToQuit -= CheckClose;
        ReleasePages();
        ReleasePortrait();
        ReleaseAtlas();
        ReleaseQuest();
        DisposeBattleView();
        ReleaseLedgerArt();
    }

    bool CheckClose()
    {
        if (allowQuit || SmokeTest) return true;
        if (leaf == Leaf.DisplayCheck) RevertDisplay();
        TurnTo(Leaf.Quit);
        return false;
    }

    void TurnTo(Leaf next)
    {
        leaf = next;
        dragging = false;
        menuFrame = Time.frameCount;
        notice = null;
    }

    Leaf HomePage => inCampaign ? Leaf.Pause : Leaf.Title;

    void OpenTitle()
    {
        inCampaign = false;
        TurnTo(Leaf.Title);
    }

    void OpenPause()
    {
        inCampaign = true;
        TurnTo(Leaf.Pause);
    }

    void ResumeGame()
    {
        inCampaign = true;
        TurnTo(Leaf.Closed);
    }

    // Menu overlays suspend the game clock without changing the user's chosen
    // play speed, partial block, Watch mode or in-progress walking preview.
    bool MenuInput()
    {
        if (leaf == Leaf.DisplayCheck && Time.realtimeSinceStartup >= revertAt)
            RevertDisplay();

        var keys = Keyboard.current;
        if (keys!=null && (Application.isFocused || SmokeTest) && keys.f2Key.wasPressedThisFrame)
        {
            ToggleDev();
            return true;
        }
        if (Application.isFocused && keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            switch (leaf)
            {
                case Leaf.DevTools: DevClose(); break;
                case Leaf.Closed:
                    if (WatchingBattle || !InCourtyard || credits || hideControls) return false;
                    OpenPause();
                    break;
                case Leaf.Camp:
                case Leaf.Morning:
                case Leaf.Pause: ResumeGame(); break;
                case Leaf.Title: if (!Application.isEditor && Application.platform==RuntimePlatform.WebGLPlayer) break;
                    TurnTo(Leaf.Quit); break;
                case Leaf.DisplayCheck: RevertDisplay(); break;
                default: TurnTo(HomePage); break;
            }
        }
        return MenuCaptured;
    }

    void MenuGUI()
    {
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,new Color(.065f,.052f,.037f,.76f),0,0);
        float scale = Mathf.Min(Screen.width / 1120f, Screen.height / 660f) *
            (leaf==Leaf.DevTools ? Mathf.Min(UiScale,1f) : UiScale);
        var offset = new Vector3((Screen.width - 1120*scale)*.5f,(Screen.height - 660*scale)*.5f);
        GUI.matrix = Matrix4x4.TRS(offset,Quaternion.identity,Vector3.one*scale);
        DrawLedger();
        bool settings = leaf==Leaf.Settings;
        if (settings || leaf==HomePage)
        {
            if (BookTab(149, "I", !settings) && settings) TurnTo(HomePage);
            if (BookTab(218, "II", settings) && !settings) OpenSettings();
            PresentSpread(new Rect(82,60,956,540),settings ? 101 : 100);
        }
        switch (leaf)
        {
            case Leaf.DevTools: DevPanel(); break;
            case Leaf.Title:
            case Leaf.Pause: CampaignPage(); break;
            case Leaf.Settings: SettingsPage(); break;
            case Leaf.Camp: CampPage(); break;
            case Leaf.Morning: MorningPage(); break;
            case Leaf.SaveError: SaveErrorPage(); break;
            default: ConfirmationPage(); break;
        }
        GUI.matrix = previous;
    }

    void Heading(string title, string subtitle)
    {
        ScriptTitle(600,91,395,52,title,36);
        MenuLabel(600,147,395,28,subtitle,15,Sepia);
        Rule(604,187,387);
    }

    void MenuNotice()
    {
        if (!string.IsNullOrEmpty(notice))
            MenuLabel(610,502,375,54,notice,14,Oxblood,true);
    }

    void CampaignPage()
    {
        if (inCampaign)
        {
            int slot=Game.Block % 28;
            Heading(DevActive ? "Playtest paused" : "Guild paused", $"Week {Game.Block/28+1}    ·    {Days[slot/4]} {Times[slot%4]}");
            if (LedgerButton(212,"Resume",true)) ResumeGame();
            if (DevActive)
            {
                if (LedgerButton(269,"End temporary playtest")) DevDone();
            }
            else if (LedgerButton(269,"Save game")) notice = SaveCampaign() ? "Campaign saved." : SaveMessage;
            if (LedgerButton(326,"Settings")) OpenSettings();
            if (LedgerButton(383,"Main menu")) TurnTo(Leaf.Leave);
            if (Application.platform!=RuntimePlatform.WebGLPlayer && LedgerButton(440,"Quit game")) TurnTo(Leaf.Quit);
        }
        else
        {
            bool saved = CanContinue;
            Heading("Guild register", saved ? "One local campaign   ·   Autosave on" : "Start your first guild campaign");
            if (LedgerButton(224,"Continue",saved,saved))
            {
                if (LoadCampaign()) ResumeGame();
                else notice=SaveMessage;
            }
            if (LedgerButton(289,"New game",!saved))
            {
                if (saved) TurnTo(Leaf.Replace);
                else BeginGuild();
            }
            if (LedgerButton(354,"Settings")) OpenSettings();
            if (Application.platform==RuntimePlatform.WebGLPlayer)
                MenuLabel(610,427,375,48,"Saves stay in this browser on this device.",14,Sepia,true);
            else if (LedgerButton(419,"Quit game")) TurnTo(Leaf.Quit);
        }
        MenuNotice();
    }

    void BeginGuild()
    {
        if (NewCampaign()) ResumeGame();
        else notice=SaveMessage;
    }

    void QuitGame()
    {
        allowQuit=true;
        Application.Quit();
    }

    // A full disk must not trap a player in the application. Keep the
    // destructive fallback separate from the ordinary quit confirmation.
    void SaveErrorPage()
    {
        Heading("Could not save", "The campaign is still open");
        MenuLabel(632,211,330,110,SaveMessage+" Quitting now will lose progress since the last save.",18,Ink,true);
        if (LedgerButton(339,"Return to guild",true)) ResumeGame();
        if (LedgerButton(406,"Quit without saving")) QuitGame();
    }

    void ConfirmationPage()
    {
        bool replace=leaf==Leaf.Replace;
        bool display=leaf==Leaf.DisplayCheck;
        bool leave=leaf==Leaf.Leave;
        string title=display ? "Keep display?" : replace ? "Start over?" : leave ? "Main menu?" : "Quit the game?";
        Heading(title, display ? "Display settings" : "Please confirm");
        string detail=display ? $"The previous display will return in {Mathf.Max(0,Mathf.CeilToInt(revertAt-Time.realtimeSinceStartup))} seconds."
            : replace ? "Starting a new guild replaces the current campaign and its autosave."
            : DevActive ? "The temporary test will be discarded. Your real campaign is kept."
            : inCampaign ? "Your campaign will be saved before you leave. Time stands still while the guild is closed."
            : CanContinue ? "Your saved campaign will be available the next time you open the guild."
            : "Close the guild and return to your desktop?";
        MenuLabel(632,218,330,92,detail,18,Ink,true);
        string action=display ? "Keep display" : replace ? "Replace campaign" : DevActive ? "Discard test and leave" : leave ? "Save and return" :
            inCampaign ? "Save and quit" : "Quit game";
        if (LedgerButton(339,action,true))
        {
            if (DevActive && !display) DevDone();
            if (display) KeepSettings();
            else if (replace) BeginGuild();
            else if (inCampaign && !SaveCampaign())
            {
                if (leave) notice=SaveMessage;
                else TurnTo(Leaf.SaveError);
            }
            else if (leave) OpenTitle();
            else QuitGame();
        }
        if (LedgerButton(406,display?"Revert":"Cancel"))
        {
            if (display) RevertDisplay();
            else TurnTo(HomePage);
        }
        MenuNotice();
    }
}
