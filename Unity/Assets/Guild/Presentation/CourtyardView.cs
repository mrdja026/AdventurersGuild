using Guild.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class GuildBoard
{
    static readonly Color Umber = new Color32(36, 29, 26, 255);
    static readonly Color Bronze = new Color32(157, 116, 64, 255);
    static readonly Color Leather = new Color32(69, 52, 40, 255);
    static readonly Color Linen = new Color32(223, 207, 175, 255);
    static readonly Quaternion ViewAngle = Quaternion.Euler(39, -23, 0);
    const float DefaultSize = 9.8f;
    Vector3 focus = Vector3.up;
    float viewSize = DefaultSize;
    Camera lens;
    bool following, dragging, credits;
    bool hideControls;
    int lastSpeed = 1;
    int hovered = -1;
    bool overNotice;
    string assetCredits;
    Vector2 creditsScroll;
    public bool InCourtyard { get; private set; } = true;

    public void ShowCourtyard(bool show)
    {
        WatchingBattle=false;
        hideControls=false;
        ResetTurn();
        InCourtyard = show;
        dragging = credits = false;
        bookSlot = Game.Block % GuildWeek.BlocksPerWeek;
        Go(Chapter.Roster);
    }

    void OpenRecruitment()
    {
        ShowCourtyard(false);
        Go(Chapter.Recruit);
    }

    void LateUpdate()
    {
        TickPortrait();
        if (MenuCaptured) return;
        float preview = Mathf.Min(stepPreview, FrameSeconds);
        stepPreview -= preview;
        world.Tick(Game, selected, MotionDelta + preview, FrameSeconds);
        if (!lens) lens = Camera.main;
        if (!lens || Screen.height == 0 || Screen.width == 0) return;
        hovered = -1;
        overNotice=false;
        var keys=Keyboard.current;
        if ((Application.isFocused || SmokeTest) && keys!=null && !credits && (WatchingBattle || InCourtyard))
        {
            if (keys.f3Key.wasPressedThisFrame) hideControls=!hideControls;
            if (!WatchingBattle && keys.homeKey.wasPressedThisFrame)
            {
                hideControls=following=dragging=false;
                focus=Vector3.up;
                viewSize=DefaultSize;
            }
        }
        bool leaveBattle=WatchingBattle && (!Game.OnQuest || (Application.isFocused && keys!=null &&
            (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame)));
        if (leaveBattle) ExitBattle();
        UpdateBattleView();
        if (WatchingBattle) return;
        if (!leaveBattle && Application.isFocused) ReadControls();
        if (Game.Travelling(Game.Heroes[selected].Id)) following=false;
        if (following) focus = world.Position(selected) + Vector3.up;
        focus.x = Mathf.Clamp(focus.x, -10, 10);
        focus.z = Mathf.Clamp(focus.z, -22, 8);
        lens.orthographic = true;
        lens.orthographicSize = viewSize;
        lens.transform.SetPositionAndRotation(focus - ViewAngle * Vector3.forward * 40, ViewAngle);
    }

    void ReadControls()
    {
        var keys = Keyboard.current;
        if (keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            if (credits) credits = false;
            else if (hideControls) hideControls=false;
            else if (!InCourtyard && chapter == Chapter.Skills) CloseSkillBook();
            else if (!InCourtyard && chapter == Chapter.Market) Go(marketReturn);
            else if (!InCourtyard && chapter == Chapter.Week && (allDays || OrderDraftPending)) CancelOrder();
            else if (!InCourtyard) ShowCourtyard(true);
            else following = false;
            return;
        }
        if (credits) return;
        if (keys != null && keys.tabKey.wasPressedThisFrame)
        {
            ShowCourtyard(!InCourtyard);
            return;
        }
        if (!InCourtyard)
        {
            if (keys == null) return;
            if (keys.enterKey.wasPressedThisFrame && chapter == Chapter.Week && !turning) SealOrder();
            for (int i = 0; i < Game.Heroes.Count; i++)
                if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) PickMember(i);
            return;
        }
        if (Game.Speed > 0) lastSpeed = Game.Speed;
        Vector2 pan = Vector2.zero;
        if (keys != null)
        {
            if (keys.spaceKey.wasPressedThisFrame)
            {
                if (Game.Speed == 0 && watch) Watch();
                else ChooseSpeed(Game.Speed == 0 ? lastSpeed : 0);
            }
            if (keys.fKey.wasPressedThisFrame) following = !following;
            for (int i=0;i<Game.Heroes.Count;i++)
                if (keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)
                {
                    PickMember(i);
                    following=true;
                    viewSize=4;
                }
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) pan.x--;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) pan.x++;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) pan.y++;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) pan.y--;
            pan = pan.normalized * CameraSpeed * (viewSize * Time.unscaledDeltaTime);
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            var pixel = mouse.position.ReadValue();
            var pointer = new Vector2(pixel.x, Screen.height - pixel.y) / HudScale;
            var panels = HudPanels();
            bool overHud = !hideControls && (panels.day.Contains(pointer) || panels.clock.Contains(pointer) ||
                panels.hero.Contains(pointer) || panels.actions.Contains(pointer) || panels.hints.Contains(pointer) || QuestDoor(panels.actions).Contains(pointer));
            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
                dragging = !overHud;
            if (!mouse.rightButton.isPressed && !mouse.middleButton.isPressed) dragging = false;
            if (dragging)
                pan -= mouse.delta.ReadValue() * MouseSensitivity * (2 * viewSize / Screen.height);
            else if (!overHud)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0)
                    viewSize = Mathf.Clamp(viewSize * Mathf.Pow(scroll > 0 ? .9f : 1.111111f, MouseSensitivity), 2.8f, 13);
                var ray=lens.ScreenPointToRay(pixel);
                hovered = world.Pick(ray);
                overNotice=hovered<0 && world.PointsAtBoard(ray);
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (overNotice) { OpenQuests(); return; }
                    int index = hovered;
                    if (index >= 0 && index < Game.Heroes.Count)
                    {
                        PickMember(index);
                        if (mouse.clickCount.ReadValue() >= 2)
                        {
                            ShowCourtyard(false);
                            Go(Chapter.Heroes);
                        }
                    }
                    else if (index >= Game.Heroes.Count && index < Game.Heroes.Count + Game.Recruiters)
                    {
                        recruiter = Prototype.RecruiterNames[index - Game.Heroes.Count];
                        OpenRecruitment();
                    }
                }
            }
        }
        if (pan == Vector2.zero) return;
        following = false;
        // Project the camera's screen axes onto the ground plane.
        focus += ViewAngle * Vector3.right * pan.x +
            Vector3.ProjectOnPlane(ViewAngle * Vector3.up, Vector3.up).normalized *
            (pan.y / Mathf.Sin(ViewAngle.eulerAngles.x * Mathf.Deg2Rad));
    }

    float HudScale => UiScale * Mathf.Min(Screen.width / 1120f, Screen.height / 720f);

    (Rect day, Rect clock, Rect hero, Rect actions, Rect hints) HudPanels()
    {
        float w = Screen.width / HudScale, h = Screen.height / HudScale;
        return (new Rect(16, 16, 410, 55), new Rect(w - 583, 16, 567, 55),
            new Rect(16, h - 106, 308, 90), new Rect(w - 342, h - 76, 326, 60),
            new Rect(w / 2 - 210, h - 51, 420, 35));
    }

    static void Diamond(float x, float y, float size, Color color)
    {
        var saved = GUI.matrix;
        GUI.matrix = saved * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.Euler(0, 0, 45), Vector3.one);
        Fill(new Rect(-size / 2, -size / 2, size, size), color);
        GUI.matrix = saved;
    }

    static void Frame(Rect rect)
    {
        Fill(rect, Umber);
        Fill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), Bronze);
        Fill(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), Umber);
        Diamond(rect.x + 3, rect.y + 3, 5, Gold);
        Diamond(rect.xMax - 3, rect.yMax - 3, 5, Gold);
    }

    bool HudButton(Rect r, string label, bool active = false)
    {
        bool clicked = Hit(r, active ? Gold : Leather);
        Text(r.x, r.y, r.width, r.height, label, 16, active ? Umber : Paper, true, TextAnchor.MiddleCenter);
        return clicked;
    }

    static Rect QuestDoor(Rect actions) => new Rect(actions.x,actions.y-49,actions.width,44);

    void CourtyardHud()
    {
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(Vector3.one * HudScale);
        var (day, clock, hero, actions, hints) = HudPanels();
        if (overNotice && !credits)
        {
            var point = lens.WorldToScreenPoint(world.NoticeTop);
            float left=point.x/HudScale-71, top=(Screen.height-point.y)/HudScale-25;
            Frame(new Rect(left,top,142,31));
            Text(left,top,142,31,"Quest board",15,Gold,true,TextAnchor.MiddleCenter);
        }
        if (hovered >= 0 && !credits)
        {
            var point = lens.WorldToScreenPoint(world.Position(hovered) + Vector3.up * 2.25f);
            string name = hovered < Game.Heroes.Count
                ? $"{Game.Heroes[hovered].Name}  ·  {Game.Heroes[hovered].Role}"
                : $"{Prototype.RecruiterNames[hovered - Game.Heroes.Count]}  ·  Recruiter";
            var tag = new Rect(Mathf.Clamp(point.x / HudScale - 84, 8, Screen.width / HudScale - 176),
                Mathf.Clamp((Screen.height - point.y) / HudScale - 30, 75, Screen.height / HudScale - 120), 168, 30);
            Fill(tag, Umber);
            Text(tag.x, tag.y, tag.width, tag.height, name, 15, Paper, true, TextAnchor.MiddleCenter);
        }
        Frame(day);
        Diamond(day.x + 30, day.center.y, 23, Bronze);
        Diamond(day.x + 30, day.center.y, 19, Umber);
        Diamond(day.x + 30, day.center.y, 10, Gold);
        int slot = Game.Block % GuildWeek.BlocksPerWeek;
        Text(day.x + 55, day.y + 6, 160, 17, $"WEEK {Game.Block / GuildWeek.BlocksPerWeek + 1}", 12, Linen, true);
        Text(day.x + 55, day.y + 22, 170, 26, $"{Days[slot / 4]}  ·  {Times[slot % 4]}", 18, Paper, true);
        Fill(new Rect(day.x + 215, day.y + 12, 1, 31), Bronze);
        Text(day.x + 216, day.y, 100, day.height, Coins.Format(Game.Copper), 17, Gold, true, TextAnchor.MiddleCenter);

        if (HudButton(new Rect(day.x + 322, day.y + 9, 79, 35), "Menu")) OpenPause();
        if (Warning != null)
        {
            Fill(new Rect(day.x, 73, 410, 29), Oxblood);
            Text(day.x + 12, 73, 390, 29, Warning, 16, Paper, true);
        }
        Frame(clock);
        float x = clock.x + 9;
        foreach (int rate in Rates)
        {
            float width = rate == 0 ? 75 : 45;
            if (HudButton(new Rect(x, clock.y + 9, width, 35),
                rate == 0 ? Game.Speed == 0 ? "Paused" : "Pause" : rate + "×", Game.Speed == rate && (rate == 0 || !watch)))
                ChooseSpeed(rate);
            x += width + 4;
            if (rate == 0)
            {
                if (HudButton(new Rect(x, clock.y + 9, 76, 35), "Watch", watch && Game.Speed > 0)) Watch();
                x += 80;
            }
        }
        if (HudButton(new Rect(x, clock.y + 9, 96, 35), "Next block")) NextBlock();
        if (HudButton(new Rect(x+100,clock.y+9,94,35),Game.Camping ? "Dawn" : "End day",Game.Camping))
        {
            if (Game.Camping) NextBlock(); else TurnTo(Leaf.Camp);
        }
        Fill(new Rect(clock.x + 9, clock.y + 46, (clock.width - 18) * Game.ElapsedMs / Prototype.BlockMs, 2), Gold);

        Frame(hero);
        var member = Game.Heroes[selected];
        Text(hero.x + 16, hero.y + 7, 189, 28, $"{member.Name}   ·   {member.Role}", 19, Paper, true);
        var order=Game.CurrentShift(member.Id);
        string duty = slot%4==3 && order.Actual==Activity.Idle ? "Camp" : Prototype.Label(order.Actual);
        var f=member.Fatigue;
        Text(hero.x+16,hero.y+58,282,24,$"Body {f.Body} {Fatigue.Condition(f.Body)}   ·   Mind {f.Mind} {Fatigue.Condition(f.Mind)}",13,
            f.NeedsRest ? Coral : Linen,true);
        string detail = Game.Travelling(member.Id) ? "On expedition" : world.Walking(selected) ? $"Walking to {duty.ToLowerInvariant()}" : $"{duty}   /   {Coins.Format(member.Earned)}";
        if (!world.Walking(selected) && (order.Reason!=Change.None || order.Efficiency<100))
            detail=Outcome(order,slot);
        Text(hero.x+16,hero.y+33,191,25,detail,detail.Length>23 ? 12 : 15,Gold);
        if (HudButton(new Rect(hero.x + 208, hero.y + 15, 89, 38), Game.Travelling(member.Id) ? "Watch" : following ? "Following" : "Follow", following))
        {
            if (Game.Travelling(member.Id)) WatchBattle();
            else following = !following;
        }
        if (GUI.Button(new Rect(hero.x+8, hero.y+6, 194, 47), GUIContent.none, GUIStyle.none))
        {
            ShowCourtyard(false);
            Go(Chapter.Heroes);
        }
        Diamond(hero.x+193,hero.y+21,6,Gold);
        var door=QuestDoor(actions);
        Frame(door);
        string posting=Game.Phase switch
        {
            TripPhase.Pending => "Quest board   ·   Leaves at dawn",
            TripPhase.Home => "Quest board   ·   Return report",
            TripPhase.Ready => "Quest board   ·   The Silent Watch",
            _ => "Watch party   ·   "+Game.Phase
        };
        if (HudButton(new Rect(door.x+6,door.y+6,door.width-12,32),posting,Game.OnQuest))
        {
            OpenQuests();
            if (Game.OnQuest) WatchBattle();
        }
        Frame(actions);
        if (HudButton(new Rect(actions.x + 9, actions.y + 9, 108, 42), "Guild book")) ShowCourtyard(false);
        if (HudButton(new Rect(actions.x + 121, actions.y + 9, 61, 42), "Map"))
        {
            ShowCourtyard(false);
            Go(Chapter.Map);
        }
        bool ready = Game.Shortlist.Count > 0 && Game.HiredId == null;
        string label = ready ? "View shortlist" : Game.HiredId != null ? "Scout report" :
            Game.Scout != null ? $"Scout · {Remaining()}" : "Recruit";
        if (HudButton(new Rect(actions.x + 186, actions.y + 9, 131, 42), label, ready)) OpenRecruitment();

        Fill(hints, Umber);
        Text(hints.x + 8, hints.y, 344, hints.height,
            $"1–{Game.Heroes.Count} Follow   WASD   Wheel   F3 HUD   Home Reset", 13, Linen);
        if (Hit(new Rect(hints.xMax - 67, hints.y, 67, hints.height), Leather)) credits = true;
        Text(hints.xMax - 67, hints.y, 67, hints.height, "Credits", 13, Gold, true, TextAnchor.MiddleCenter);
        if (credits) DrawCredits();
        GUI.matrix = saved;
    }

    void DrawCredits()
    {
        assetCredits ??= Resources.Load<TextAsset>("Courtyard/Credits")?.text ?? "Adventurers’ Guild";
        var panel = new Rect(Screen.width / HudScale / 2 - 430, Screen.height / HudScale / 2 - 245, 860, 490);
        Frame(panel);
        Text(panel.x + 24, panel.y + 12, 500, 40, "Courtyard credits", 22, Gold, true);
        if (HudButton(new Rect(panel.xMax - 125, panel.y + 12, 110, 36), "Close (Esc)")) credits = false;
        type.fontSize = 16;
        type.fontStyle = FontStyle.Normal;
        type.wordWrap = true;
        float height = type.CalcHeight(new GUIContent(assetCredits), 787);
        creditsScroll = GUI.BeginScrollView(new Rect(panel.x + 24, panel.y + 65, 812, 400), creditsScroll,
            new Rect(0, 0, 787, height));
        Text(0, 0, 787, height, assetCredits, 16, Paper, false, TextAnchor.UpperLeft, true);
        GUI.EndScrollView();
    }
}
