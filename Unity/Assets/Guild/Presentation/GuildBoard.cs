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

    int selected, page;
    bool confirmReplay;
    int pickerSlot = -1;
    bool showSkills;
    bool recruiting;
    string recruiter;
    Vector2 history;
    GUIStyle type;

    void SelectHero(int index)
    {
        selected = index;
        recruiting = false;
        pickerSlot = -1;
    }

    bool choosingFallback;
    void OpenPicker(int slot) { pickerSlot = slot; choosingFallback = false; }

    void ChooseActivity(Activity activity)
    {
        if (Prototype.Pay(activity) > 0 && Game.WorkConflict(Game.Heroes[selected].Id, pickerSlot) >= 0) return;
        forecastSource = null;
        if (choosingFallback)
        {
            Game.SetFallback(Game.Heroes[selected].Id, pickerSlot, activity);
            choosingFallback = false;
            Autosave();
            return;
        }
        Game.Assign(Game.Heroes[selected].Id, pickerSlot, activity);
        Autosave();
        pickerSlot = -1;
    }

    void OnGUI()
    {
        if (Game == null || Screen.width == 0 || Screen.height == 0) return;
        type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false };
        if (MenuVisible) { MenuGUI(); return; }
        if (InCourtyard)
        {
            CourtyardHud();
            return;
        }
        Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
        float scale = Mathf.Min((float)Screen.width / Width, (float)Screen.height / Height) * UiScale;
        var origin = new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2);
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
        Header();
        Roster();
        var hero = Game.Heroes[selected];
        Attributes(hero);
        if (page == 1) TreasuryPage();
        else if (page == 2) MarketPage(hero);
        else if (page == 3) OrdersPage();
        else if (pickerSlot >= 0) ActivityPicker(hero);
        else
        {
            if (recruiting) Recruitment();
            else Planner(hero);
            if (!recruiting || Game.Shortlist.Count == 0) Ledger();
        }
        GUI.matrix = saved;
    }

    void Header()
    {
        int slot = Game.Block % 28;
        if (Button(new Rect(20, 9, 232, 37), "Courtyard   (Esc)", true)) ShowCourtyard(true);
        Text(21, 48, 258, 23, $"Week {Game.Block / 28 + 1}   /   {Days[slot / 4]} {Times[slot % 4]}", 17, Sage);
        Text(262, 11, 119, 30, Coins.Format(Game.Copper), 19, Gold, true);
        Text(262, 44, 122, 23, $"{Coins.Signed(Game.Copper - Prototype.StartingCopper)} net", 14, Sage);
        int x = 386;
        foreach (int rate in Rates)
        {
            int w = rate == 0 ? 66 : 43;
            if (Button(new Rect(x, 9, w, 37), rate == 0 ? "Pause" : rate + "×", rate == Game.Speed && (rate == 0 || !watch)))
                ChangeSpeed(rate);
            x += w + 4;
            if (rate == 0)
            {
                if (Button(new Rect(x, 9, 66, 37), "Watch", watch && Game.Speed != 0)) Watch();
                x += 70;
            }
        }
        if (Button(new Rect(726, 9, 112, 37), "Next block")) NextBlock();
        if (Button(new Rect(845, 9, 128, 37), "Finish week")) FinishWeek();
        if (Button(new Rect(980, 9, 120, 37), "Replay plan")) confirmReplay = !confirmReplay;
        if (confirmReplay)
        {
            Text(386, 48, 503, 25, "Keep original plans and erase hires, tools, money and progress?", 15, Coral);
            if (Button(new Rect(898, 48, 100, 25), "Reset", true)) { Restart(); SetPage(0); }
            if (Button(new Rect(1002, 48, 98, 25), "Cancel")) confirmReplay = false;
        }
        else
        {
            if (Button(new Rect(386,48,94,25), Game.Camping ? "Dawn" : "End day",true))
            {
                if (Game.Camping) NextBlock(); else TurnTo(Leaf.Camp);
            }
            Text(488, 48, 202, 25, Warning ?? $"Tonight   {Coins.Format(Game.Tonight)}", 12, Warning == null ? Sage : Coral, true);
            if (Button(new Rect(690, 48, 94, 25), "Plan", page == 0 && !recruiting)) SetPage(0);
            if (Button(new Rect(788, 48, 109, 25), "Treasury", page == 1)) SetPage(1);
            if (Button(new Rect(901, 48, 103, 25), "Market", page == 2)) SetPage(2);
            if (Button(new Rect(1008, 48, 92, 25), "Menu")) OpenPause();
        }
        Fill(new Rect(20, 75, 1080, 4), Pine);
        Fill(new Rect(20, 75, 1080f * Game.ElapsedMs / Prototype.BlockMs, 4), Gold);
    }

    void Roster()
    {
        Fill(new Rect(20, 92, 256, 270), Pine);
        Text(34, 98, 220, 22, $"ACTIVE PARTY    {Game.ActiveSlots} / {Game.ActiveSlots}", 14, Gold, true);
        for (int i = 0; i < Game.Heroes.Count; i++)
        {
            var hero = Game.Heroes[i];
            int y = 120 + 25 * i;
            if (i == Game.ActiveSlots) Text(34, y + 2, 200, 22, "RESERVES", 14, Gold, true);
            if (i >= Game.ActiveSlots) y += 23;
            var rect = new Rect(27, y, 242, 25);
            if (Hit(rect, i == selected ? Gold : Pine)) SelectHero(i);
            Text(35, y, 106, 25, hero.Name, 17, i == selected ? Ink : Paper, true);
            Text(141, y, 118, 25, hero.Role.ToString(), 16, i == selected ? Ink : Sage, false, TextAnchor.MiddleRight);
        }
        string label = recruiting ? "Back to weekly plan" :
            Game.HiredId != null ? "View scouting report" :
            Game.Scout == null ? $"Recruit   /   {Game.Recruiters} scouts ready" :
            Game.Shortlist.Count > 0 ? "Compare candidates" :
            $"{Game.Scout} scouting   /   {Remaining()}";
        var button = new Rect(27, 322, 242, 33);
        if (Hit(button, recruiting || Game.HiredId != null ? Practice : Gold))
        {
            page = 0;
            recruiting = !recruiting;
            pickerSlot = -1;
        }
        Text(button.x, button.y, button.width, button.height, label, 16, Ink, true, TextAnchor.MiddleCenter);
    }

    void Attributes(Hero hero)
    {
        Fill(new Rect(20, 374, 256, 266), Pine);
        Text(34, 384, 225, 26, hero.Name, 21, Paper, true);
        Text(125, 385, 135, 25, $"{Coins.Format(hero.Earned)} gross", 15, Sage, false, TextAnchor.MiddleRight);
        if (Button(new Rect(29, 413, 116, 27), "Attributes", !showSkills)) showSkills = false;
        if (Button(new Rect(150, 413, 116, 27), "Skills", showSkills)) showSkills = true;
        if (showSkills)
        {
            int line = 0;
            foreach (var practice in Prototype.Trainings)
            {
                int y = 445 + line++ * 16;
                bool specialty = Prototype.Specialist(practice) == hero.Role;
                var color = specialty ? Gold : Paper;
                Text(34, y, 148, 16, Prototype.Label(practice), 14, color, specialty);
                Text(179, y, 34, 16, Prototype.StatLabel(Prototype.Focus(practice)), 13, Sage);
                Text(211, y, 49, 16, hero.SkillFor(practice).ToString(), 14, color, true, TextAnchor.MiddleRight);
            }
            return;
        }
        Activity current = Game.Current(hero.Id);
        Text(34, 443, 48, 19, "STAT", 12, Sage, true);
        Text(86, 443, 48, 19, "SCORE", 12, Sage, true);
        Text(140, 443, 38, 19, "MOD", 12, Sage, true);
        Text(181, 443, 79, 19, "PROGRESS", 12, Sage, true, TextAnchor.MiddleRight);
        for (int i = 0; i < 6; i++)
        {
            var ability = (Ability)i;
            var stat = hero[ability];
            int y = 465 + 28 * i;
            bool developing = current != Activity.Idle && Prototype.Focus(current) == ability;
            Text(34, y, 52, 24, Prototype.StatLabel(ability), 16, developing ? Gold : Sage, true);
            Text(92, y, 42, 24, stat.Score.ToString(), 17, Paper, true);
            Text(145, y, 40, 24, stat.Modifier.ToString("+0;-0;0"), 16, Paper);
            bool full = stat.Score == Stat.Cap;
            string progress = full ? "MAX" : $"{stat.Progress}/{stat.Threshold}";
            Text(180, y, 80, 24, progress, 15, Paper, false, TextAnchor.MiddleRight);
            Fill(new Rect(189, y + 23, 71, 2), Fern);
            Fill(new Rect(189, y + 23, full ? 71 : 71f * stat.Progress / stat.Threshold, 2), Gold);
        }
    }

    void Planner(Hero hero)
    {
        int current = Game.Block % 28;
        Forecast(hero);
        PaperPage(new Rect(292, 92, 808, 356));
        WaxSeal(321, 117, 16);
        Text(347, 102, 429, 30, $"{hero.Name}  /  Weekly plan", 23, Ink, true);
        Text(701, 104, 379, 26, $"Now   ·   {Outcome(Game.CurrentShift(hero.Id),current)}", 15, Fern, true, TextAnchor.MiddleRight);
        var fatigue = hero.Fatigue;
        Text(311,133,550,23,$"Body  {fatigue.Body}  {Fatigue.Condition(fatigue.Body)}     /     Mind  {fatigue.Mind}  {Fatigue.Condition(fatigue.Mind)}",16,Fern,true);
        if (Button(new Rect(887,133,191,25),"Riverside orders")) SetPage(3);
        for (int day = 0; day < 7; day++)
            Text(412 + 96 * day, 163, 91, 28, Days[day], 16, Ink, day == current / 4, TextAnchor.MiddleCenter);
        for (int part = 0; part < 4; part++)
            Text(311, 194 + 46 * part, 96, 41, Times[part], 17, Ink, part == current % 4);

        bool gateWeek = hero.Id == Prototype.FighterId && Game.Block <= Prototype.GateBlock;
        string note = gateWeek
            ? "Week 1   /   Away at the gate on Tuesday afternoon. That block will be skipped."
            : comparison ?? (Game.ElapsedMs > 0 ? "The current block has started. Changes to it take effect next week."
                : "The outlined block is next. Click Next block to see the result in the ledger.");
        int pay = 0, work = 0, practice = 0;
        for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
        {
            var rect = new Rect(412 + 96 * (slot / 4), 194 + 46 * (slot % 4), 91, 41);
            var task = Game.Plan(hero.Id, slot);
            var result = projected[slot];
            Color tint = Rest;
            if (Prototype.IsTraining(result.Actual))
            {
                tint = Practice;
                practice++;
            }
            else if (result.Pay > 0)
            {
                tint = Gold;
                work++;
                pay += result.Pay;
            }
            string flag = result.Reason != Change.None ? result.Reason switch
            {
                Change.NoOpening => "Fallback", Change.Away => "Away", Change.Camp => "Camp", _ => "Too tired"
            } : slot%4==3 && task!=Activity.Idle ? "No sleep" :
                result.Efficiency<100 ? result.Efficiency+"%" : "";
            if (flag!="") tint=Coral;
            if (slot == current) Fill(new Rect(rect.x - 3, rect.y - 3, 97, 47), Ink);
            if (Hit(rect, tint)) OpenPicker(slot);
            if (rect.Contains(Event.current.mousePosition))
                note = $"W{dates[slot]/28+1} {Days[slot/4]} {Times[slot%4]}   /   {Outcome(result,slot)}   /   Body {beforeShift[slot].Body}   Mind {beforeShift[slot].Mind}";
            var label = slot%4==3 && task==Activity.Idle ? "Camp" : Prototype.Label(task);
            int size = label.Length>12 ? 11 : label.Length>9 ? 12 : 15;
            Text(rect.x,rect.y,rect.width,flag=="" ? 41 : 22,label,size,Ink,task!=Activity.Idle,TextAnchor.MiddleCenter);
            if (flag!="") Text(rect.x,rect.y+20,rect.width,18,flag,12,Ink,true,TextAnchor.MiddleCenter);
        }
        Fill(new Rect(312, 390, 13, 13), Gold);
        Text(333, 384, 106, 25, $"{work} work", 16, Ink, true);
        Fill(new Rect(449, 390, 13, 13), Practice);
        Text(470, 384, 122, 25, $"{practice} training", 16, Ink, true);
        Fill(new Rect(602, 390, 13, 13), Rest);
        Text(623, 384, 103, 25, $"{GuildWeek.BlocksPerWeek - work - practice - (gateWeek ? 1 : 0)} rest", 16, Ink, true);
        Text(727, 384, 355, 25, $"{Coins.Format(pay)} projected gross", 16, Ink, true, TextAnchor.MiddleRight);
        Text(311, 413, 771, 24, note, 14, Fern);
    }

    void Ledger()
    {
        Fill(new Rect(292, 461, 808, 179), Pine);
        Text(311, 471, 255, 28, "Guild ledger", 21, Paper, true);
        Text(505, 474, 574, 23, summary ?? "Prototype values    /    Newest first", 15, Sage, false, TextAnchor.MiddleRight);
        if (Game.Ledger.Count == 0)
        {
            Text(311, 518, 764, 26, Game.Scout == null ? "Find a new Fighter" : $"{Game.Scout} is scouting", 18, Gold, true);
            Text(311, 548, 764, 25, Game.Scout == null ? "Choose Recruit to send a scout, compare two Fighters and sign one for the guild." :
                "Advance time with Next block or choose a speed above. The shortlist will wait for you.", 17, Paper);
            Text(311, 581, 764, 25, "Try two Tuesdays with Milos. Finish a week, replay with Shields on Tuesday morning, then compare.", 16, Sage);
            return;
        }
        // Keep a full opening shift visible together.
        const int row = 20;
        int count = Game.Ledger.Count;
        history = GUI.BeginScrollView(new Rect(311, 506, 772, 120), history, new Rect(0, 0, 750, count * row));
        int first = Mathf.Max(0, (int)(history.y / row));
        for (int i = first; i < count && i < first + 7; i++)
        {
            var entry = Game.Ledger[count - i - 1];
            bool debit = entry.Reason != Change.None || entry.Missed || entry.Copper < 0;
            Fill(new Rect(1, i * row + 3, 4, 14), debit ? Coral : entry.Copper > 0 ? Gold : Sage);
            bool own = entry.HeroId == Game.Heroes[selected].Id;
            Text(15, i * row, 735, row, entry.Text, entry.Text.Length>80 ? 12 : 14, debit ? Coral : own ? Gold : Paper, own);
        }
        GUI.EndScrollView();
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
