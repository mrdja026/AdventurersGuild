using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    string Warning => saveFailed ? "Save failed. Retry from Menu." :
        Game.Arrears > 0 ? $"Overdue   {Coins.Format(Game.Arrears)}   ·   Hiring blocked" :
        Game.Copper < Game.Tonight ? $"Tonight’s shortfall   {Coins.Format(Game.Tonight-Game.Copper)}" :
        recovered ? "Recovered previous save" : null;

    void SetPage(int next)
    {
        page = next;
        recruiting = confirmReplay = false;
        pickerSlot = -1;
    }

    static (string seller, string tool) Stock(Activity subject) => subject switch
    {
        Activity.Shields => ("Branka · Armourer", "Weighted buckler"),
        Activity.Restoration => ("Vesna · Apothecary", "Bandage kit"),
        Activity.Lockpicking => ("Luka · Locksmith", "Cutaway lock"),
        Activity.Warding => ("Lenka · Scrivener", "Rune stencil"),
        Activity.Archery => ("Radomir · Fletcher", "Blunt arrows"),
        Activity.HeavyAxe => ("Ognjen · Toolsmith", "Blunted axe"),
        Activity.Endurance => ("Anka · Leatherworker", "Weighted pack"),
        Activity.Persuasion => ("Neda · Innkeeper", "Barter cards"),
        Activity.Investigation => ("Petar · Stonemason", "Fault samples"),
        Activity.Calligraphy => ("Lenka · Scrivener", "Reed pens"),
        Activity.Tracking => ("Anka · Leatherworker", "Soft-soled boots"),
        Activity.Rallying => ("Neda · Innkeeper", "Muster horn"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(subject))
    };

    void MarketPage(Hero hero)
    {
        PaperPage(new Rect(292, 92, 808, 548));
        ScriptTitle(312, 103, 768, 39, "Riverside Market", 29);
        WaxSeal(1042, 132, 26);
        Text(316, 146, 770, 25, $"Buying for {hero.Name}    ·    Each tool adds +{Prototype.ToolGain} skill whenever {hero.Name} completes that training.", 16, Ink, true);
        Rule(316, 178, 758);
        Text(320, 185, 220, 24, "TRADER", 13, Fern, true);
        Text(522, 185, 165, 24, "PERSONAL TOOL", 13, Fern, true);
        Text(695, 185, 175, 24, "TRAINING", 13, Fern, true);
        Text(848, 185, 90, 24, "PRICE", 13, Fern, true, TextAnchor.MiddleRight);
        int y = 211;
        foreach (var subject in Prototype.Trainings)
        {
            var (seller, tool) = Stock(subject);
            int cost = Prototype.ToolPrice(subject);
            bool owned = hero.Equipped(subject);
            if (owned || Prototype.Specialist(subject) == hero.Role)
                Fill(new Rect(313, y, 763, 29), owned ? Practice : Gold);
            Text(320, y, 201, 29, seller, 16, Ink, true);
            Text(522, y, 172, 29, tool, 16, Ink);
            Text(695, y, 162, 29, Prototype.Label(subject), 16, Ink);
            Text(848, y, 90, 29, Coins.Format(cost), 16, Ink, true, TextAnchor.MiddleRight);
            if (owned || cost > Game.Spendable)
                Text(949, y, 124, 29, owned ? "Equipped" : "Short funds", 15, Fern, true, TextAnchor.MiddleCenter);
            else if (Button(new Rect(949, y+1, 124, 27), "Buy") && Game.BuyTool(hero.Id, subject))
                Autosave();
            y += 31;
        }
        Fill(new Rect(292, 590, 808, 50), Pine);
        Text(311, 590, 768, 50, $"Free to spend   {Coins.Format(Game.Spendable)}    ·    Tonight’s bills reserved    ·    Gold rows mark class specialties", 16, Paper, true);
    }

    void TreasuryPage()
    {
        PaperPage(new Rect(292, 92, 808, 548));
        ScriptTitle(315, 101, 762, 38, "Guild Treasury", 29);
        Text(315, 144, 762, 24, $"Cash   {Coins.Format(Game.Copper)}      /      Free   {Coins.Format(Game.Spendable)}      /      Overdue   {Coins.Format(Game.Arrears)}      /      {Prototype.CopperPerSilver}c = 1s     {Prototype.CopperPerGold / Prototype.CopperPerSilver}s = 1g", 17, Ink, true, TextAnchor.MiddleCenter);
        Rule(316, 178, 758);
        var due = Game.DueToday;
        bool previousNight = Game.Bills.Count > 0;
        var last = previousNight ? Game.Bills[Game.Bills.Count - 1] : default;
        int y = 190;
        void Row(string name, string previousAmount, string amount, bool bold = false)
        {
            Text(316, y, 163, 29, name, 15, Ink, bold);
            Text(461, y, 94, 29, previousAmount, 15, Fern, bold, TextAnchor.MiddleRight);
            Text(560, y, 86, 29, amount, 15, Ink, bold, TextAnchor.MiddleRight);
            y += 33;
        }
        void Bill(string name, int past, int now, bool bold = false) =>
            Row(name, previousNight ? Coins.Format(past) : "—", Coins.Format(now), bold);
        Row("COSTS", "Last night", "Tonight", true);
        Bill("Daily wages", last.Wages, due.Wages);
        Bill("Work shares", last.Shares, due.Shares);
        Bill("Meals", last.Meals, due.Meals);
        Bill("Lodging", last.Lodging, due.Lodging);
        Bill("Gear repairs", last.Repairs, due.Repairs);
        Bill("Guildhall", last.Hall, due.Hall);
        Rule(316, y, 330);
        Bill("Total due", last.Total, due.Total, true);
        Fill(new Rect(666, 193, 1, 260), PageTrim);
        y = 190;
        void Payroll(string name, string paid, string unpaid, string today, bool bold = false)
        {
            Text(688, y, 110, 29, name, 15, Ink, true);
            Text(788, y, 100, 29, paid, 15, Ink, bold, TextAnchor.MiddleRight);
            Text(889, y, 89, 29, unpaid, 15, Oxblood, bold, TextAnchor.MiddleRight);
            Text(980, y, 94, 29, today, 15, Ink, bold, TextAnchor.MiddleRight);
            y += 33;
        }
        Payroll("PAYROLL", "Paid to date", "Overdue", "Tonight", true);
        foreach (var h in Game.Heroes) Payroll(h.Name, Coins.Format(h.Pocket), Coins.Format(h.Owed), Coins.Format(h.PayDue));
        Rule(316, 468, 758);
        Text(316, 480, 766, 25, $"Each member earns {Coins.Format(Prototype.DailyWage)} daily plus {Prototype.SharePercent}% of their own shift, rounded up to whole copper.", 16, Ink, true);
        Text(316, 512, 766, 25, "Tonight includes completed shifts. Meals and lodging apply even on days off. Each job adds repairs.", 15, Fern);
        Text(316, 544, 766, 25, $"Unpaid suppliers   {Coins.Format(Game.UnpaidBills)}     ·     Unpaid wages   {Coins.Format(Game.Arrears - Game.UnpaidBills)}     ·     New income clears wages first.", 16, Ink);
        Fill(new Rect(292, 585, 808, 55), Game.Arrears > 0 ? Oxblood : Pine);
        Text(315, 585, 761, 55, Game.Arrears > 0 ? "Hiring suspended until overdue wages and bills are paid." :
            $"Hiring budget   {Coins.Format(Game.AvailableCopper)}    ·    Reserves tonight’s costs including board and pay for one recruit.", 16, Paper, true);
    }
}
