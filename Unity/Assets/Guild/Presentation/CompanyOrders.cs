using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class GuildBoard
{
    static bool WeekModifier => Event.current.control || Keyboard.current?.ctrlKey.isPressed == true;
    static readonly string[] OrderDays =
        { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
    static readonly Color OrderLine = new Color32(199, 171, 129, 255);
    readonly Dictionary<string, Texture2D> rosterFigures = new Dictionary<string, Texture2D>();
    GUIStyle orderFace;

    void OrderLabel(Rect bounds, string value, Color tone, bool center = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        orderFace ??= new GUIStyle(GUI.skin.label)
        {
            font = headingFont, fontSize = 15, fontStyle = FontStyle.Bold,
            padding = new RectOffset(), wordWrap = false
        };
        orderFace.normal.textColor = tone;
        orderFace.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(bounds, value, orderFace);
    }

    static string OrderName(Activity task, int slot) =>
        task == Activity.Idle && slot % 4 == 3 ? "Camp" : Prototype.Label(task);

    static string OrderIssue(Shift result) => result.Reason switch
    {
        Change.Expedition => "On expedition",
        Change.Recovery => "Injury recovery",
        Change.Away => "Away at the gate",
        Change.Camp => "Camp tonight",
        Change.Overworked => "Forced rest",
        Change.NoOpening => string.IsNullOrEmpty(result.TakenBy) ? "Closed" : "Filled by " + result.TakenBy,
        _ => ""
    };

    static Color OrderPaper(Activity task) => Prototype.IsTraining(task) ? new Color32(216, 218, 186, 255) :
        Prototype.Pay(task) > 0 ? new Color32(235, 208, 152, 255) : new Color32(243, 227, 192, 255);

    static bool OrderCell(Rect rect, Shift result, bool chosen)
    {
        if (chosen)
        {
            Fill(rect, Oxblood);
            rect = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4);
        }
        return Hit(rect, result.Reason == Change.None ? OrderPaper(result.Actual) : new Color32(239, 199, 161, 255));
    }

    void CompanyDay()
    {
        ForecastOrders();
        var mark = CurrentOrderMark;
        if (mark != OrderMark.None && !rosterShown)
        {
            rosterShown = true;
            markedAt = InkStart;
        }
        int day = bookSlot / 4;
        int date = Game.Block / 4 + (day - Game.Block / 4 % 7 + 7) % 7;
        Fill(new Rect(67, 130, 986, 458), PageTrim);
        PaperPage(new Rect(68, 131, 984, 456));
        Text(87, 138, 380, 19, $"II    /    COMPANY ORDERS     /     WEEK {date / 7 + 1}", 12, Oxblood, true);
        ScriptTitle(86, 156, 359, 33, OrderDays[day] + " at the guild", 24);
        for (int d = 0; d < 7; d++)
            if (BookButton(new Rect(498 + d * 77, 146, 72, 36), Days[d], day == d))
            {
                if (day!=d) TouchBookmark();
                bookSlot = d * 4 + bookSlot % 4;
            }

        Text(89, 190, 178, 24, "ADVENTURER", 13, Sepia, true);
        for (int t = 0; t < 4; t++)
            Text(272 + t * 191, 190, 187, 24, Times[t].ToUpperInvariant(), 13,
                date * 4 + t == Game.Block ? Oxblood : Sepia, true, TextAnchor.MiddleCenter);
        float height = 326f / Game.Heroes.Count;
        bool wholeWeek = WeekModifier;
        int gross = 0;
        for (int i = 0; i < Game.Heroes.Count; i++)
        {
            var hero = Game.Heroes[i];
            float top = 214 + i * height;
            Fill(new Rect(87, top, 946, 1), OrderLine);
            var name = new Rect(87, top + 2, 181, height - 4);
            if (Hit(name, i == selected ? new Color32(230, 210, 166, 255) : OrderPaper(Activity.Idle)))
            {
                PickMember(i);
                Go(Chapter.Heroes);
                return;
            }
            RosterFigure(name, hero);
            if (i == selected && mark != OrderMark.None)
                Fill(new Rect(name.x, name.y, 4, name.height), OrderInk(mark));
            OrderLabel(new Rect(139, name.center.y - 21, 128, 23), hero.Name, Ink);
            bool offer = HasChoice(hero);
            Text(139, name.center.y, 128, 20, hero.Role + (offer ? " · New perk" : ""), 13,
                offer ? Oxblood : Sepia, offer);
            for (int t = 0; t < 4; t++)
            {
                int slot = day * 4 + t;
                int block = date * 4 + t;
                var rect = new Rect(272 + t * 191, top + 2, 187, height - 4);
                if (CompanyCell(rect, hero, i, block, slot, ref gross))
                {
                    BeginOrder(i, slot, wholeWeek: wholeWeek);
                    return;
                }
            }
        }
        Rule(87, 541, 946);
        bool locked = date == Game.Block / 4 && (Game.Block % 4 != 0 || Game.ElapsedMs > 0);
        if (mark != OrderMark.None) RosterReceipt(mark);
        else Text(87, 549, 650, 28, locked ? "Edits to finished or underway shifts apply next week." :
            "Choose a name for the hero’s folio or a block to edit the weekly order.", 15, Fern);
        Text(739, 549, 294, 28, $"Projected gross    {Coins.Format(gross)}", 17, Ink, true, TextAnchor.MiddleRight);
    }

    void RosterFigure(Rect row, Hero hero)
    {
        if (Event.current.type != EventType.Repaint) return;
        // Match original Blender plates by identity, including both possible signings.
        if (!rosterFigures.TryGetValue(hero.Id, out var image))
            rosterFigures[hero.Id] = image = Resources.Load<Texture2D>("Folio/" + hero.Id);
        if (image)
        {
            GUI.DrawTexture(new Rect(row.x + 2, row.y, 44, row.height), image, ScaleMode.ScaleToFit);
            return;
        }
        Diamond(row.x + 24, row.center.y, 26, PageTrim);
        Diamond(row.x + 24, row.center.y, 23, Malachite);
        Text(row.x + 5, row.y, 38, row.height, hero.Name.Substring(0, 1), 16, Paper, true, TextAnchor.MiddleCenter);
    }

    bool CompanyCell(Rect rect, Hero hero, int index, int block, int slot, ref int gross)
    {
        bool complete = block < Game.Block;
        bool underway = block == Game.Block && Game.ElapsedMs > 0;
        var shift = underway ? Game.CurrentShift(hero.Id) : companyShifts[index, slot];
        var task = shift.Actual;
        string note;
        if (complete)
        {
            // An ordinary rest leaves no ledger entry. Exclude incidental purchases
            // and skipped requests recorded alongside the gate attempt.
            task = Activity.Idle;
            note = "Finished";
            for (int j = Game.Ledger.Count - 1; j >= 0 && Game.Ledger[j].Block >= block; j--)
            {
                var e = Game.Ledger[j];
                if (e.HeroId != hero.Id) continue;
                if (e.Activity == Activity.Hire && e.Block > block) { note = "Before hire"; break; }
                if (e.Block==block && (e.Reason==Change.Expedition || e.Reason==Change.Recovery))
                {
                    task=e.Reason==Change.Recovery ? Activity.Idle : Activity.Expedition;
                    note=e.Reason==Change.Recovery ? "Recovery" : "Away";
                    break;
                }
                if (e.Block != block || e.Missed || e.Activity == Activity.Expedition || e.Activity == Activity.Purchase || e.Activity == Activity.Hire) continue;
                task = e.Activity;
                gross += e.Copper;
                if (e.Copper > 0) note += "   " + Coins.Signed(e.Copper);
                if (e.Drills > 0) note = $"{e.Drills} drills  ·  +{e.Skill} skill";
                break;
            }
            if (Hit(rect, new Color32(230, 218, 192, 255))) return true;
        }
        else
        {
            gross += shift.Pay;
            note = underway ? "Underway" : shift.Reason != Change.None ? OrderIssue(shift) :
                shift.Pay > 0 ? Coins.Signed(shift.Pay) : Prototype.IsTraining(task) ?
                hero.SkillFor(task)>=hero.SkillLimit ? "Skill at limit" : $"Est. +{Prototype.Preview(hero, task, shift.Efficiency).skill} skill" :
                slot % 4 == 3 ? "Full recovery" : "Recover";
            if (shift.Efficiency < 100) note += $"   ·   {shift.Efficiency}%";
            if (OrderCell(rect, shift, index == selected && slot == bookSlot)) return true;
        }
        // A late edit can be for next week. Never paint a past result as the new order.
        var mark = index == selected && block == markedOrder.date ? CurrentOrderMark : OrderMark.None;
        bool marked = mark != OrderMark.None;
        if (marked) InkOrder(rect, mark);
        var ink = marked ? Paper : complete || task == Activity.Idle ? Sepia : Prototype.IsTraining(task) ? Malachite : Ink;
        OrderLabel(new Rect(rect.x, rect.center.y - 21, rect.width, 23),
            note == "Before hire" ? "—" : OrderName(task, slot), ink, true);
        Text(rect.x, rect.center.y, rect.width, 21, note, 13,
            marked ? Gold : !complete && shift.Reason != Change.None ? Oxblood : ink, false, TextAnchor.MiddleCenter);
        return false;
    }

    bool OrderMember(float x, string eyebrow)
    {
        var hero = Game.Heroes[selected];
        BookHeading(x, eyebrow, $"{hero.Name}   ·   {hero.Role}");
        int count = Game.Heroes.Count;
        if (BookButton(new Rect(x, 149, 38, 32), "‹")) PickMember((selected + count - 1) % count);
        else if (BookButton(new Rect(x + 415, 149, 38, 32), "›")) PickMember((selected + 1) % count);
        else return false;
        return true;
    }

    void WeekSpread()
    {
        ForecastOrders();
        if (OrderMember(68, "III    /    REPEATS WEEKLY    /    CTRL+CLICK FOR ALL 7 DAYS")) return;
        bool wholeWeek = WeekModifier;
        int slot = WeekGrid(68, 193);
        if (slot >= 0)
        {
            BeginOrder(selected, slot, wholeWeek: wholeWeek);
            return;
        }
        OrderSummary();
        if (chapter == Chapter.Week) OrderChoices();
    }

    int WeekGrid(float x, float y)
    {
        var mark = CurrentOrderMark;
        int conflict = mark == OrderMark.Conflict ? OrderConflict : -1;
        for (int t = 0; t < 4; t++)
            Text(x + 42 + t * 103, y, 101, 21, Times[t], 14,
                t == bookSlot % 4 ? Oxblood : Sepia, true, TextAnchor.MiddleCenter);
        for (int d = 0; d < 7; d++)
        {
            float top = y + 23 + d * 32;
            Text(x, top, 41, 30, Days[d], 14, bookSlot / 4 == d ? Oxblood : Sepia, true);
            for (int t = 0; t < 4; t++)
            {
                int slot = d * 4 + t;
                var result = projected[slot];
                var rect = new Rect(x + 42 + 103 * t, top, 101, 30);
                bool chosen = allDays ? t == bookSlot % 4 : slot == bookSlot;
                if (OrderCell(rect, result, chosen)) return slot;
                bool marked = chosen && mark != OrderMark.None;
                if (marked) InkOrder(rect, mark);
                if (slot == conflict) Border(rect, Oxblood);
                var request = marked ? draftTask : result.Reason==Change.Away || result.Reason==Change.Expedition ||
                    result.Reason==Change.Recovery ? result.Actual : result.Request;
                string label = OrderName(request, slot);
                bool alert = result.Reason != Change.None || result.Efficiency < 100;
                string tag = marked && mark == OrderMark.Conflict ? "" : result.Reason == Change.NoOpening ? "*" :
                    result.Reason == Change.Overworked ? "!" : result.Efficiency < 100 ? $" {result.Efficiency}%" : "";
                if (label.Length + tag.Length > 14)
                    label = label switch
                    {
                        "Guide travelers" => "Guiding", "Bridge patrol" => "Patrol", "Rallying cries" => "Rallying",
                        "Inspect traps" => "Traps", "Copy scrolls" => "Scrolls", _ => label
                    };
                Text(rect.x, top, 101, 30, label + tag, label.Length + tag.Length > 11 ? 12 : 14,
                    marked ? Paper : alert ? Oxblood : result.Request == Activity.Idle ? Sepia : Ink,
                    marked && label.Length + tag.Length < 12, TextAnchor.MiddleCenter);
            }
        }
        return -1;
    }

    string OrderStamp => $"Week {draftKey.date / 28 + 1}    ·    {OrderDays[bookSlot / 4]} {Times[bookSlot % 4].ToLowerInvariant()}";
    static string FatigueLine(Fatigue before, Fatigue after) =>
        $"Body  {before.Body} → {after.Body}      ·      Mind  {before.Mind} → {after.Mind}";

    void OrderSummary()
    {
        bool changed = OrderChanged;
        var shift = projected[bookSlot];
        int conflict = OrderConflict;
        var issue = OrderIssue(shift);
        string name = OrderName(shift.Actual, bookSlot);
        string gain = OrderGain(shift);
        if (shift.Reason == Change.NoOpening) gain = gain == "" ? "0c" : "0c   ·   " + gain;
        string outcome = shift.Reason==Change.Away || shift.Reason==Change.Expedition ? issue :
            (issue == "" ? "" : issue + "   ·   ") + name + (gain == "" ? "" : "   " + gain);
        string next = $"{Times[(bookSlot + 1) % 4]}   ·   {OrderName(followingOrder.Actual, bookSlot + 1)}";
        if (followingOrder.Reason != Change.None) next += "   ·   " + OrderIssue(followingOrder);
        if (followingOrder.Efficiency < 100) next += $" at {followingOrder.Efficiency}%";
        bool awake = bookSlot % 4 == 3 && shift.Actual != Activity.Idle;
        var mark = CurrentOrderMark;
        string scope = allDays ? "All 7 days" : $"Week {draftKey.date / 28 + 1}   ·   {Days[bookSlot / 4]}";
        string subject = allDays && !choiceMade ? "Choose an activity" : OrderName(draftTask, bookSlot);
        OrderRibbon(new Rect(68, 443, 453, 26), mark, $"{scope}   ·   {Times[bookSlot % 4]}   ·   {subject}");
        Fill(new Rect(68, 469, 3, 66), OrderInk(mark));
        if (allDays) outcome = $"{Days[bookSlot / 4]}   ·   {outcome}";
        Text(81, 470, 440, 22, conflict >= 0 ? $"{Days[conflict / 4]} {Times[conflict % 4]} already has a paid shift." : outcome,
            outcome.Length > 45 ? 14 : 16, conflict >= 0 || issue != "" ? Oxblood : Ink, true);
        Text(81, 492, 440, 21, conflict >= 0 ? "Only one paid shift per adventurer each day." :
            FatigueLine(beforeOrder, afterOrder), 15, Fern);
        Text(81, 514, 440, 21, conflict >= 0 ? "Choose another block or replace the existing job." :
            awake ? "No sleep. Extra fatigue carries into tomorrow." : next, 14,
            awake || followingOrder.Efficiency < 100 ? Oxblood : Fern, true);
        if (changed)
        {
            if (BookButton(new Rect(68, 547, 104, 37), "Cancel")) CancelOrder();
            if (conflict < 0)
            {
                if (allDays)
                    MenuLabel(174, 545, 192, 39, "Monday to Sunday", 15, Sepia);
                else
                {
                    var prior = Game.Plan(draftKey.id, bookSlot);
                    bool backup = prior == draftTask;
                    if (backup) prior = Game.Fallback(draftKey.id, bookSlot);
                    MenuLabel(174, 545, 192, 19, backup ? "Previous fallback" : "Replaces", 13, Sepia);
                    OrderLabel(new Rect(174, 563, 192, 21), OrderName(prior, bookSlot), Ink, true);
                }
                if (BookButton(new Rect(368, 547, 153, 37), allDays ? "Seal 7 days" : "Seal order", true)) SealOrder();
            }
            else if (BookButton(new Rect(238, 547, 283, 37), $"Review {Times[conflict % 4]} job"))
                BeginOrder(selected, conflict, allDays ? (Activity?)null : draftTask);
        }
        else if (allDays)
        {
            if (BookButton(new Rect(68, 547, 148, 37), "Cancel")) CancelOrder();
            MenuLabel(220, 547, 301, 37, choiceMade ? "Already set for all 7 days" : "Click one block to select just that day", 14, Fern);
        }
        else
        {
            if (BookButton(new Rect(68, 547, 148, 37), "Day roster")) Go(Chapter.Roster);
            if (mark == OrderMark.Sealed)
            {
                MenuLabel(220,547,98,37,undoCount == 7 ? "7 days sealed" : "Order sealed",15,Malachite);
                PressSeal(337,565,22);
            }
            if (mark == OrderMark.Cancelled || mark == OrderMark.Undone)
                MenuLabel(216, 547, 152, 37, mark == OrderMark.Cancelled ? "Order kept" : "Order restored", 15, Fern);
            if (CanUndoOrder() && BookButton(new Rect(368, 547, 153, 37), undoCount == 7 ? "Undo 7 days" : "Undo order")) UndoOrder();
        }
    }
}
