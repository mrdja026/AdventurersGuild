using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    const float SealContact = .16f;
    enum OrderMark { None, Draft, Conflict, Sealed, Cancelled, Undone }
    OrderMark orderMark;
    (GuildWeek game, string id, int date) markedOrder;
    float markedAt;
    bool rosterShown;

    void MarkDraft() => MarkOrder(OrderConflict >= 0 ? OrderMark.Conflict :
        OrderChanged ? OrderMark.Draft : OrderMark.None);

    void MarkOrder(OrderMark mark)
    {
        orderMark = mark;
        markedOrder = draftKey;
        markedAt = InkStart;
        rosterShown = false;
    }

    OrderMark CurrentOrderMark
    {
        get
        {
            if (chapter == Chapter.Week) return markedOrder == OrderKey ? orderMark : OrderMark.None;
            // The clock resumes on return. A just-sealed shift can already
            // be underway, so show its effective date even after rollover.
            if (chapter != Chapter.Roster || InCourtyard || markedOrder.game != Game ||
                markedOrder.date / 4 < Game.Block / 4 ||
                markedOrder.id != Game.Heroes[selected].Id || markedOrder.date % 28 != bookSlot ||
                orderMark == OrderMark.Draft || orderMark == OrderMark.Conflict ||
                rosterShown && BookTime - markedAt > 5f) return OrderMark.None;
            return orderMark;
        }
    }

    static Color OrderInk(OrderMark mark) => mark switch
    {
        OrderMark.Draft => new Color32(54, 60, 99, 255),
        OrderMark.Conflict => Oxblood,
        OrderMark.Sealed => Malachite,
        OrderMark.Undone => new Color32(61, 66, 74, 255),
        _ => Pine
    };

    float MarkAge => BookMotion ? Mathf.Max(0, BookTime - markedAt) : 10f;

    // Letters remain readable from the first frame. Ink spreads beneath
    // them, trailed by a glint along the gilded edge.
    void InkOrder(Rect r, OrderMark mark)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color tone = OrderInk(mark);
        float age = mark == OrderMark.None ? 10f : MarkAge;
        if (age < .4f)
        {
            Fill(r, Calfskin);
            for (int i = 0; i < 16; i++)
            {
                float crest = Mathf.Sin(i * Mathf.PI / 15) + .16f * Mathf.Sin(i * 1.7f);
                float spread = Mathf.SmoothStep(0, 1, (age + .022f * crest) / .36f);
                if (spread > 0)
                    Fill(new Rect(r.x, r.y + i * r.height / 16, r.width * spread, r.height / 16), tone);
            }
        }
        else Fill(r, tone);
        var edge = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
        Border(edge, Gilt);
        if (age >= .95f) return;
        float tip = Mathf.SmoothStep(0, 1, age / .95f);
        float shine = Mathf.Sin(tip * Mathf.PI);
        float width = edge.width * .18f * shine;
        float x = edge.x + tip * (edge.width - width);
        Fill(new Rect(x, edge.yMax - 1, width, 1), Paper);
        Diamond(x + width, edge.yMax - 1, 4 * shine, Gold);
    }

    void OrderRibbon(Rect r, OrderMark mark, string detail)
    {
        if (Event.current.type != EventType.Repaint) return;
        string label = mark == OrderMark.None ? "ON FILE" : mark.ToString().ToUpperInvariant();
        InkOrder(r, mark);
        Text(r.x, r.y, 102, r.height, label, 13, Gold, true, TextAnchor.MiddleCenter);
        Diamond(r.x + 102, r.center.y, 5, Gold);
        type.fontSize = 14;
        float width = type.CalcSize(new GUIContent(detail)).x;
        int size = Mathf.Clamp(Mathf.FloorToInt(14 * (r.width - 116) / width), 12, 14);
        Text(r.x + 109, r.y, r.width - 116, r.height, detail, size, Paper, true, TextAnchor.MiddleCenter);
    }

    void PressSeal(float x, float y, float radius)
    {
        if (Event.current.type != EventType.Repaint) return;
        float drop = 1f - Mathf.SmoothStep(0, 1, MarkAge / SealContact);
        float impact = Mathf.Clamp01((MarkAge - SealContact) / .38f);
        float rebound = Mathf.Sin(impact * Mathf.PI * 2) * (1f - impact);
        // The pressed wax carries the adventurer's initial.
        WaxSeal(x, y - 4 * drop, radius * (1 + .38f * drop - .15f * rebound),
            Game.Heroes[selected].Name.Substring(0,1));
        if (impact <= 0 || impact >= 1) return;
        for (int i = 0; i < 8; i++)
        {
            float angle = (i + .5f) * Mathf.PI / 4;
            float reach = radius * (1 + impact * .32f);
            Diamond(x + reach * Mathf.Cos(angle), y + reach * Mathf.Sin(angle),
                4 * Mathf.Sin(impact * Mathf.PI), Gilt);
        }
    }

    void RosterReceipt(OrderMark mark)
    {
        var hero = Game.Heroes[selected];
        var task = Game.Plan(hero.Id, bookSlot);
        string detail = $"{hero.Name}  ·  W{markedOrder.date / 28 + 1} {Days[bookSlot / 4]} {Times[bookSlot % 4]}  ·  " +
            (mark == OrderMark.Cancelled ? "Kept " : mark == OrderMark.Undone ? "Restored " : "") + OrderName(task, bookSlot);
        if (Prototype.Pay(task) > 0)
            detail += ", else " + OrderName(Game.Fallback(hero.Id, bookSlot), bookSlot);
        if (mark == OrderMark.Sealed) PressSeal(104, 563, 16);
        OrderRibbon(new Rect(128, 547, 605, 32), mark, detail);
    }
}
