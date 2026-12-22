using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard : MonoBehaviour
{
    const int Width = 1120, Height = 660;
    static readonly string[] Days = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
    static readonly string[] Times = { "Morning", "Afternoon", "Evening", "Night" };
    static readonly int[] Rates = { 0, 1, 2, 5, 10 };
    static readonly Color Ink = new Color32(43, 30, 24, 255);
    static readonly Color Pine = new Color32(74, 48, 36, 255);
    static readonly Color Fern = new Color32(103, 67, 45, 255);
    static readonly Color Sage = new Color32(224, 199, 160, 255);
    static readonly Color Paper = new Color32(248, 240, 219, 255);
    static readonly Color Gold = new Color32(245, 201, 113, 255);
    static readonly Color Coral = new Color32(255, 165, 130, 255);
    static readonly Color Rest = new Color32(229, 222, 202, 255);
    static readonly Color Practice = new Color32(161, 209, 189, 255);

    // Physical order, from the first tab to the appendices.
    enum Chapter { Heroes, Roster, Week, Training, Work, Map, Quests, Ledger, Recruit, Market, Orders, Skills }
    Chapter chapter = Chapter.Roster, marketReturn;
    int selected, bookSlot;
    bool confirmReplay, journal;
    string recruiter;
    Vector2 history;
    GUIStyle type;

    bool Editing => !InCourtyard && ((chapter==Chapter.Quests || chapter==Chapter.Skills && skillFromQuest) && (Game.Phase==TripPhase.Ready || Game.Phase==TripPhase.Home) ||
        chapter == Chapter.Week ||
        chapter == Chapter.Market && marketReturn == Chapter.Week);

    void PickMember(int index)
    {
        if (index != selected)
        {
            if (!InCourtyard && !MenuVisible && chapter!=Chapter.Roster) TouchBookmark();
            ResetDraft();
            ResetLifeSelection();
        }
        selected = index;
    }

    bool skillFromQuest;

    void Go(Chapter next)
    {
        lifePage = LifePage.Scores;
        ResetLifeSelection();
        if (next == Chapter.Market && chapter != Chapter.Market) marketReturn = chapter;
        skillFromQuest = next==Chapter.Skills && chapter==Chapter.Quests;
        chapter = next;
        confirmReplay = false;
        if (chapter != Chapter.Week && !(chapter == Chapter.Market && marketReturn == Chapter.Week))
            ResetDraft();
    }

    void OpenMarket(Activity subject)
    {
        marketSubject = subject;
        Go(Chapter.Market);
    }

    void FollowMember()
    {
        ShowCourtyard(true);
        following = true;
        viewSize = 4;
    }

    bool WatchingBattle { get; set; }

    bool DispatchQuest(string[] ids, Priority[] priorities, Stance stance, Retreat retreat,
        Posting mission=Posting.BrokenWall, Formation formation=Formation.ProtectCasters)
    {
        if (!Game.Dispatch(ids,priorities,stance,retreat,mission,formation)) return false;
        forecastSource=null;
        PlayBook(pressVoice, Sound.Stamp1+(stampTake++ % 2), .8f, .12f, BookMotion ? SealContact : 0);
        ChangeSpeed(1);
        Autosave();
        return true;
    }

    void OpenQuests()
    {
        ShowCourtyard(false);
        Go(Chapter.Quests);
    }

    void WatchBattle()
    {
        if (!Game.OnQuest) return;
        ResetTurn();
        WatchingBattle=true;
        following=dragging=false;
    }

    void ExitBattle()
    {
        WatchingBattle=false;
        OpenQuests();
    }

    void AdvanceToDeparture()
    {
        while (Game.Phase==TripPhase.Pending) NextBlock();
        if (Game.OnQuest && !MenuVisible) ChangeSpeed(1);
    }

    void OnGUI()
    {
        if (Game == null || Screen.width == 0 || Screen.height == 0) return;
        type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false };
        if (MenuVisible) { MenuGUI(); return; }
        if (hideControls && (InCourtyard || WatchingBattle) && !credits) return;
        if (WatchingBattle) { DrawBattle(); DevRibbon(); return; }
        if (InCourtyard) { CourtyardHud(); DevRibbon(); return; }
        Fill(new Rect(0, 0, Screen.width, Screen.height), Desk);
        float fit = Mathf.Min((float)Screen.width / Width, (float)Screen.height / Height);
        // Preserve a readable full page when a small display already scales it down.
        float scale = Mathf.Min(fit, Mathf.Max(1, fit * UiScale));
        var origin = new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2);
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
        BookControls();
        PresentSpread(new Rect(34,99,1052,506),ChapterNumber);
        DrawBinding(chapter == Chapter.Roster || chapter == Chapter.Orders);
        switch (chapter)
        {
            case Chapter.Roster: CompanyDay(); break;
            case Chapter.Heroes: HeroSpread(); break;
            case Chapter.Week: WeekSpread(); break;
            case Chapter.Training: Catalogue(true); break;
            case Chapter.Work: Catalogue(false); break;
            case Chapter.Quests: QuestSpread(); break;
            case Chapter.Skills: SkillSpread(); break;
            case Chapter.Map: AtlasSpread(); break;
            case Chapter.Ledger: Accounts(); break;
            case Chapter.Market: MarketPage(Game.Heroes[selected]); break;
            case Chapter.Recruit: Recruitment(); break;
            case Chapter.Orders: OrdersPage(); break;
        }
        GUI.matrix = saved;
        DevRibbon();
    }

    static void Fill(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, color, 0, 0);
    }

    static bool Hit(Rect rect, Color color)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Fill(rect, hover ? Color.Lerp(color, Color.white, 0.22f) : color);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    bool Button(Rect rect, string label, bool accent = false)
    {
        bool clicked = Hit(rect, accent ? Gold : Pine);
        Text(rect.x, rect.y, rect.width, rect.height, label, 16, accent ? Ink : Paper, true, TextAnchor.MiddleCenter);
        return clicked;
    }

    void Text(float x, float y, float width, float height, string value, int size, Color color,
        bool bold = false, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        type.fontSize = size;
        type.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        type.alignment = align;
        type.wordWrap = wrap;
        type.normal.textColor = color;
        GUI.Label(new Rect(x, y, width, height), value, type);
    }
}
