using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard : MonoBehaviour
{
    const int Width = 1120, Height = 660;
    static readonly string[] Days = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
    static readonly string[] Times = { "Morning", "Afternoon", "Evening", "Night" };
    static readonly int[] Rates = { 0, 1, 2, 5, 10 };
    static readonly Color Ink = new Color32(17, 40, 37, 255);
    static readonly Color Pine = new Color32(30, 60, 54, 255);
    static readonly Color Fern = new Color32(58, 99, 85, 255);
    static readonly Color Sage = new Color32(179, 209, 192, 255);
    static readonly Color Paper = new Color32(248, 240, 219, 255);
    static readonly Color Gold = new Color32(245, 201, 113, 255);
    static readonly Color Coral = new Color32(255, 165, 130, 255);
    static readonly Color Rest = new Color32(229, 222, 202, 255);
    static readonly Color Practice = new Color32(161, 209, 189, 255);

    int selected;
    bool recruiting;
    string recruiter;
    Vector2 history;
    GUIStyle type;

    void SelectHero(int index)
    {
        selected = index;
        recruiting = false;
    }

    static Activity NextChoice(Role role, Activity current)
    {
        bool fighter = role == Role.Fighter;
        if (current == Activity.Idle) return fighter ? Activity.Timber : Activity.Clinic;
        if (current == Activity.Timber || current == Activity.Clinic)
            return fighter ? Activity.Shields : Activity.Restoration;
        return Activity.Idle;
    }

    public void Cycle(int slot)
    {
        var hero = Game.Heroes[selected];
        if (hero.Role == Role.Fighter || hero.Role == Role.Cleric)
            Game.Assign(hero.Id, slot, NextChoice(hero.Role, Game.Plan(hero.Id, slot)));
    }

    void OnGUI()
    {
        if (Game == null || Screen.width == 0 || Screen.height == 0) return;
        type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false };
        if (InCourtyard)
        {
            CourtyardHud();
            return;
        }
        Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
        float scale = Mathf.Min((float)Screen.width / Width, (float)Screen.height / Height);
        var origin = new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2);
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
        Header();
        Roster();
        var hero = Game.Heroes[selected];
        Attributes(hero);
        if (recruiting) Recruitment();
        else Planner(hero);
        if (!recruiting || Game.Shortlist.Count == 0) Ledger();
        GUI.matrix = saved;
    }

    void Header()
    {
        int slot = Game.Block % 28;
        if (Button(new Rect(20, 9, 232, 37), "Courtyard   (Esc)", true)) ShowCourtyard(true);
        Text(21, 48, 258, 23, $"Week {Game.Block / 28 + 1}   /   {Days[slot / 4]} {Times[slot % 4]}", 17, Sage);
        Text(277, 11, 130, 30, $"{Game.Gold} gold", 23, Gold, true);
        Text(278, 42, 132, 23, $"{Game.Gold - Prototype.StartingGold:+0;-0;0} net", 16, Sage);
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
        if (Button(new Rect(980, 9, 120, 37), "Replay plan")) Restart();
        Text(420, 49, 680, 21, "Prototype values     /     Replay resets scouting, hires, gold and growth. The original six keep their plans.",
            14, Sage, false, TextAnchor.MiddleRight);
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
        if (Hit(button, recruiting || Game.HiredId != null ? Practice : Gold)) recruiting = !recruiting;
        Text(button.x, button.y, button.width, button.height, label, 16, Ink, true, TextAnchor.MiddleCenter);
    }

    void Attributes(Hero hero)
    {
        Fill(new Rect(20, 374, 256, 266), Pine);
        Text(34, 384, 225, 26, hero.Name, 21, Paper, true);
        Text(125, 385, 135, 25, $"{hero.Earned} gold earned", 15, Sage, false, TextAnchor.MiddleRight);
        string skill = hero.Role == Role.Fighter ? $"Shields   {hero.Skill} pts" :
            hero.Role == Role.Cleric ? $"Restoration   {hero.Skill} pts" : "No drills assigned";
        Text(34, 411, 226, 23, skill, 16, Gold);
        Text(34, 443, 48, 19, "STAT", 12, Sage, true);
        Text(86, 443, 48, 19, "SCORE", 12, Sage, true);
        Text(140, 443, 38, 19, "MOD", 12, Sage, true);
        Text(181, 443, 79, 19, "PROGRESS", 12, Sage, true, TextAnchor.MiddleRight);
        for (int i = 0; i < 6; i++)
        {
            var ability = (Ability)i;
            var stat = hero[ability];
            int y = 465 + 28 * i;
            Text(34, y, 52, 24, ability.ToString().Substring(0, 3).ToUpperInvariant(), 16, Sage, true);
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
        var role = hero.Role;
        bool fighter = role == Role.Fighter;
        bool editable = fighter || role == Role.Cleric;
        int current = Game.Block % 28;
        Fill(new Rect(292, 92, 808, 356), Paper);
        Text(311, 102, 465, 30, $"{hero.Name}  /  Weekly plan", 23, Ink, true);
        Text(777, 104, 303, 26, $"Now   ·   {Prototype.Label(Game.Current(hero.Id))}", 17, Fern, true, TextAnchor.MiddleRight);
        string hint = editable ? "Click a block to switch between paid work, training and rest. The plan repeats each week."
            : "Choose a Fighter or Cleric to schedule work and training in this prototype.";
        if (hero.Id == Game.HiredId)
            hint = "Choose a free block. Click once for Timber, twice for Shields, three times for Rest. Repeat weekly.";
        Text(311, 133, 770, 23, hint, 16, Fern);
        for (int day = 0; day < 7; day++)
            Text(412 + 96 * day, 163, 91, 28, Days[day], 16, Ink, day == current / 4, TextAnchor.MiddleCenter);
        for (int part = 0; part < 4; part++)
            Text(311, 194 + 46 * part, 96, 41, Times[part], 17, Ink, part == current % 4);

        bool gateWeek = hero.Id == Prototype.FighterId && Game.Block <= Prototype.GateBlock;
        string note = gateWeek
            ? "Week 1   /   Away at the gate on Tuesday afternoon. That block will be skipped."
            : comparison ?? (Game.ElapsedMs > 0 ? "The current block has started. Changes to it take effect next week."
                : "The outlined block is next. Click Next block to see the result in the ledger.");
        for (int slot = 0; slot < 28; slot++)
        {
            var rect = new Rect(412 + 96 * (slot / 4), 194 + 46 * (slot % 4), 91, 41);
            var task = Game.Plan(hero.Id, slot);
            Color tint = task == Activity.Idle ? Rest :
                task == Activity.Timber || task == Activity.Clinic ? Gold : Practice;
            if (slot == current) Fill(new Rect(rect.x - 3, rect.y - 3, 97, 47), Ink);
            if (editable)
            {
                if (Hit(rect, tint)) Cycle(slot);
                if (rect.Contains(Event.current.mousePosition))
                {
                    bool nextWeek = slot < current || (slot == current && Game.ElapsedMs > 0);
                    var choice = NextChoice(role, task);
                    note = $"{Days[slot / 4]} {Times[slot % 4]}   /   Click for {Prototype.Label(choice)}" +
                        (nextWeek ? " starting next week." : ".");
                }
            }
            else Fill(rect, tint);
            bool away = gateWeek && slot == Prototype.GateBlock;
            Text(rect.x, rect.y, rect.width, away ? 23 : 41, Prototype.Label(task), 16, Ink, task != Activity.Idle, TextAnchor.MiddleCenter);
            if (away) Text(rect.x, rect.y + 21, rect.width, 18, "AWAY", 13, Ink, true, TextAnchor.MiddleCenter);
        }
        if (editable)
        {
            var ability = fighter ? Ability.Strength : Ability.Wisdom;
            string stat = fighter ? "STR" : "WIS";
            string gain = hero[ability].Score == Stat.Cap ? $"{stat} at cap" : $"+{Prototype.WorkGain} {stat} progress";
            string drill = hero[ability].Score == Stat.Cap ? $"{stat} at cap" : $"+{Prototype.Drills} {stat} progress";
            int pay = fighter ? Prototype.TimberPay : Prototype.ClinicPay;
            string job = fighter ? "Timber" : "Clinic";
            string practice = fighter ? "Shields" : "Healing";
            Fill(new Rect(312, 390, 13, 13), Gold);
            Text(333, 384, 335, 25, $"{job}   +{pay} gold, {gain}", 16, Ink, true);
            Fill(new Rect(673, 390, 13, 13), Practice);
            string training = hero.Id == Game.HiredId ? "Shields   See drills and gains in the ledger" :
                $"{practice}   +{Prototype.Drills * Prototype.SkillPerDrill} skill, {drill}";
            Text(694, 384, 393, 25, training, 16, Ink, true);
        }
        Text(311, 413, 771, 24, note, 16, Fern);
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
        const int row = 30;
        int count = Game.Ledger.Count;
        history = GUI.BeginScrollView(new Rect(311, 506, 772, 120), history, new Rect(0, 0, 750, count * row));
        int first = Mathf.Max(0, (int)(history.y / row));
        for (int i = first; i < count && i < first + 5; i++)
        {
            var entry = Game.Ledger[count - i - 1];
            bool debit = entry.Missed || entry.Gold < 0;
            Fill(new Rect(1, i * row + 6, 4, 18), debit ? Coral : entry.Gold > 0 ? Gold : Sage);
            Text(15, i * row, 735, row, entry.Text, 16, debit ? Coral : Paper);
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
