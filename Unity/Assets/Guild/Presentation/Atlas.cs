using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    Texture2D atlasPlate;
    int atlasPlace = 2;

    // The plate and its cartouches share the same 453 by 360 drawing space.
    // A job's workplace may differ from its sponsor's shop.
    static readonly (string name, int x, int y, int width, string note, Activity[] work, Activity[] tools)[] Places =
    {
        ("Guildhall", 106, 98, 103, "The bell above the yard marks each change of watch. At night the company gathers by the hearth.",
            System.Array.Empty<Activity>(), System.Array.Empty<Activity>()),
        ("Market Green", 237, 155, 130, "Mossy tends the clinic beside Tankard’s inn. Under the eaves, Inkblot dries the ink on her freight manifests.",
            new[] { Activity.Clinic, Activity.Appraisal, Activity.Mediation, Activity.ScrollCopying },
            new[] { Activity.Restoration, Activity.Warding, Activity.Calligraphy, Activity.Persuasion, Activity.Rallying }),
        ("The Landing", 139, 330, 119, "Barges nudge the pilings. Flint needs strong backs to unload the stone before the tide turns.",
            new[] { Activity.Freight, Activity.CrewLead }, new[] { Activity.Investigation }),
        ("Timber Yard", 84, 203, 119, "The sawyers float pine logs down to the bend. Anvil sharpens splitting wedges for the morning crew.",
            new[] { Activity.Timber }, new[] { Activity.HeavyAxe }),
        ("Bridgehead", 368, 225, 115, "Buckle keeps the carts off the cracked span. Latch checks the locks and traps in the gatehouse.",
            new[] { Activity.RepairLocks, Activity.Patrol, Activity.TrapInspection },
            new[] { Activity.Shields, Activity.Lockpicking, Activity.Endurance, Activity.Tracking }),
        ("Forest Road", 363, 72, 119, "A trail winds past Fletch’s workshop and into the pines. Tangle hires guides for the northbound caravans.",
            new[] { Activity.Fletching, Activity.Guiding }, new[] { Activity.Archery })
    };

    void ReleaseAtlas()
    {
        if (atlasPlate) Destroy(atlasPlate);
    }

    void OpenAtlas(Activity task)
    {
        atlasPlace = 0;
        for (int i = 1; i < Places.Length; i++)
        {
            if (System.Array.IndexOf(Places[i].work, task) < 0 &&
                System.Array.IndexOf(Places[i].tools, task) < 0) continue;
            atlasPlace = i;
            break;
        }
        Go(Chapter.Map);
    }

    void AtlasSpread()
    {
        BookHeading(68, "VI    /    ATLAS OF THE CROSSING", "Riverside");
        if (Event.current.type == EventType.Repaint)
        {
            if (!atlasPlate) atlasPlate = GuildEngraving.DrawAtlas();
            GUI.DrawTexture(new Rect(68, 196, 453, 360), atlasPlate);
        }
        for (int i = 0; i < Places.Length; i++)
        {
            var p = Places[i];
            int x = 68 + p.x, y = 196 + p.y;
            var plaque = new Rect(x - p.width / 2, y - 14, p.width, 28);
            // Both the building and the name open its page.
            var target = new Rect(plaque.x, y - 58, p.width, 72);
            if (GUI.Button(target, GUIContent.none, GUIStyle.none))
            {
                atlasPlace = i;
                choosingBlock = false;
            }
            bool active = atlasPlace == i;
            bool hover = target.Contains(Event.current.mousePosition);
            Fill(new Rect(plaque.x+1, plaque.y+2, p.width, 28), Sepia);
            Fill(plaque, active ? Gold : Sepia);
            Fill(new Rect(plaque.x+1, plaque.y+1, p.width-2, 26), active ? Oxblood : hover ? Gold : Paper);
            Diamond(plaque.x, y, 7, active ? Gold : Sepia);
            Diamond(plaque.xMax, y, 7, active ? Gold : Sepia);
            Text(plaque.x, plaque.y, p.width, 28, p.name, 15, active ? Paper : Ink, true, TextAnchor.MiddleCenter);
        }
        MenuLabel(68, 558, 453, 28, "Choose a place to read its notices.", 15, Sepia);

        var place = Places[atlasPlace];
        int date = OrderDate(bookSlot);
        if (OrderMember(599, $"WEEK {date/28+1}    /    {OrderDays[bookSlot/4]} {Times[bookSlot%4]}")) return;
        if (choosingBlock)
        {
            ForecastOrders();
            int slot = WeekGrid(599, 213);
            if (slot >= 0) { bookSlot = slot; choosingBlock = false; }
            MenuLabel(599, 467, 453, 46, $"Pick a block to see postings at {place.name}.", 15, Fern);
            if (BookButton(new Rect(599, 547, 453, 37), "Keep current block")) choosingBlock = false;
            return;
        }
        ScriptTitle(599, 193, 453, 33, place.name, 24);
        Text(599, 226, 453, 42, place.note, 16, Sepia, false, TextAnchor.MiddleLeft, true);
        if (place.work.Length == 0)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(639, 272, 373, 242), woodcut);
            Rule(599, 523, 453);
            if (BookButton(new Rect(599, 543, 145, 37), "Roster", true)) Go(Chapter.Roster);
            if (BookButton(new Rect(753, 543, 145, 37), "Training")) Go(Chapter.Training);
            if (BookButton(new Rect(907, 543, 145, 37), "Recruitment")) Go(Chapter.Recruit);
            return;
        }

        Text(599, 273, 140, 20, "LOCAL WORK", 13, Oxblood, true);
        Text(741, 273, 86, 20, "SPONSOR", 13, Oxblood, true);
        Text(825, 273, 56, 20, "PAY", 13, Oxblood, true, TextAnchor.MiddleRight);
        Text(891, 273, 69, 20, "POSTED", 13, Oxblood, true, TextAnchor.MiddleCenter);
        Fill(new Rect(599, 295, 453, 1), PageTrim);
        int yRow = 296;
        foreach (var job in place.work)
        {
            int supply = Prototype.Openings(job, date/4);
            Text(599, yRow, 139, 34, Prototype.Label(job), 16, Ink, true);
            Text(741, yRow, 82, 34, Prototype.Sponsor(job), 15, Fern);
            Text(825, yRow, 56, 34, Coins.Format(Prototype.Pay(job)), 15, Ink, true, TextAnchor.MiddleRight);
            Text(891, yRow, 69, 34, supply == 0 ? "Closed" : supply.ToString(), 15,
                supply == 0 ? Oxblood : Ink, true, TextAnchor.MiddleCenter);
            if (BookButton(new Rect(969, yRow+3, 83, 28), "Review ›")) BeginOrder(selected, bookSlot, job);
            yRow += 34;
            Fill(new Rect(599, yRow, 453, 1), PageTrim);
        }
        if (place.work.Length <= 2)
            Text(599, yRow+7, 453, 42, "All four shifts share the day’s postings. Review a shift to see who gets the work.", 15,
                Sepia, false, TextAnchor.MiddleLeft, true);
        Rule(599, 432, 453);
        Text(599, 436, 453, 20, "LOCAL SHOPS", 13, Oxblood, true);
        for (int i = 0; i < place.tools.Length; i++)
        {
            var subject = place.tools[i];
            var (seller, tool) = Stock(subject);
            if (place.tools.Length == 1)
            {
                Text(599, 458, 453, 27, seller, 17, Ink, true);
                Text(599, 485, 453, 23, $"{tool}    /    {Prototype.Label(subject)}", 16, Sepia);
                if (BookButton(new Rect(599, 514, 222, 33), "Visit shop ›")) OpenMarket(subject);
            }
            else
            {
                string name = seller.Split('·')[0].Trim();
                var r = new Rect(599 + i%2*231, 458 + i/2*32, 222, 29);
                if (BookButton(r, $"{name} · {tool}")) OpenMarket(subject);
            }
        }
        if (BookButton(new Rect(599, 556, 222, 30), "Change block")) choosingBlock = true;
        if (BookButton(new Rect(830, 556, 222, 30), "Work calendar", true)) Go(Chapter.Orders);
    }
}
