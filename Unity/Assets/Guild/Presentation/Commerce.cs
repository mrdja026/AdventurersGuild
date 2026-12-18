using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    string Warning => saveFailed ? "Save failed. Retry from Menu." :
        Game.Arrears > 0 ? $"Overdue   {Coins.Format(Game.Arrears)}   ·   Hiring blocked" :
        Game.Copper < Game.Tonight ? $"Tonight’s shortfall   {Coins.Format(Game.Tonight-Game.Copper)}" :
        recovered ? "Recovered previous save" : null;

    static (string seller, string tool) Stock(Activity subject) => subject switch
    {
        Activity.Shields => ("Buckle · Armourer", "Weighted buckler"),
        Activity.Restoration => ("Mossy · Apothecary", "Bandage kit"),
        Activity.Lockpicking => ("Latch · Locksmith", "Cutaway lock"),
        Activity.Warding => ("Inkblot · Scrivener", "Rune stencil"),
        Activity.Archery => ("Fletch · Fletcher", "Blunt arrows"),
        Activity.HeavyAxe => ("Anvil · Toolsmith", "Blunted axe"),
        Activity.Endurance => ("Tangle · Leatherworker", "Weighted pack"),
        Activity.Persuasion => ("Tankard · Innkeeper", "Barter cards"),
        Activity.Investigation => ("Flint · Stonemason", "Fault samples"),
        Activity.Calligraphy => ("Inkblot · Scrivener", "Reed pens"),
        Activity.Tracking => ("Tangle · Leatherworker", "Soft-soled boots"),
        Activity.Rallying => ("Tankard · Innkeeper", "Muster horn"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(subject))
    };

    Activity marketSubject = Activity.Shields;

    void MarketPage(Hero hero)
    {
        BookHeading(68,"RIVERSIDE    /    OUTFITTERS","Market stalls");
        int y=201;
        foreach (var subject in Prototype.Trainings)
        {
            var (seller, tool) = Stock(subject);
            bool active=marketSubject==subject;
            if (Hit(new Rect(68,y,453,30),active ? Malachite : Wash)) marketSubject=subject;
            Text(77,y,198,30,seller,14,active ? Paper : Ink,true);
            Text(275,y,167,30,tool,15,active ? Paper : Ink);
            Text(436,y,77,30,hero.Equipped(subject) ? "Owned" : Coins.Format(Prototype.ToolPrice(subject)),
                14,active ? Gold : Fern,true,TextAnchor.MiddleRight);
            y+=32;
        }
        var item=Stock(marketSubject);
        int cost=Prototype.ToolPrice(marketSubject);
        BookHeading(599,item.seller,item.tool);
        WaxSeal(825,242,33);
        ScriptTitle(599,282,453,37,hero.Name+"   ·   "+hero.Role,23);
        MenuLabel(610,321,431,49,$"+{Prototype.ToolGain} skill each time {hero.Name} completes {Prototype.Label(marketSubject)} training.",17,Ink,true);
        Rule(620,388,411);
        MenuLabel(599,402,453,31,$"Price   {Coins.Format(cost)}      /      Free to spend   {Coins.Format(Game.Spendable)}",17,Ink);
        MenuLabel(599,438,453,24,"Tonight’s bills are already set aside.",15,Fern);
        if (hero.Equipped(marketSubject) || cost>Game.Spendable)
            MenuLabel(599,480,453,40,hero.Equipped(marketSubject) ? "Equipped by "+hero.Name :
                $"Need {Coins.Format(cost-Game.Spendable)} more",18,Oxblood);
        else if (BookButton(new Rect(599,480,453,40),"Buy for "+hero.Name,true) && Game.BuyTool(hero.Id,marketSubject))
        {
            forecastSource=null;
            Autosave();
        }
        if (BookButton(new Rect(599,547,453,37),"Return to "+marketReturn)) Go(marketReturn);
    }

    void Accounts()
    {
        BookHeading(68,$"VII    /    PURSE   {Coins.Format(Game.Copper)}    /    FREE   {Coins.Format(Game.Spendable)}","Guild treasury");
        var due = Game.DueToday;
        bool previousNight = Game.Bills.Count > 0;
        var last = previousNight ? Game.Bills[Game.Bills.Count - 1] : default;
        int y=202;
        void Row(string name,string previousAmount,string amount,bool bold=false)
        {
            Text(74,y,185,28,name,16,Ink,bold);
            Text(260,y,127,28,previousAmount,16,Fern,bold,TextAnchor.MiddleRight);
            Text(390,y,126,28,amount,16,Ink,bold,TextAnchor.MiddleRight);
            y+=31;
        }
        void Bill(string name,int past,int now,bool bold=false) =>
            Row(name,previousNight ? Coins.Format(past) : "—",Coins.Format(now),bold);
        Row("COSTS", "Last night", "Tonight", true);
        Bill("Daily wages", last.Wages, due.Wages);
        Bill("Work shares", last.Shares, due.Shares);
        Bill("Meals", last.Meals, due.Meals);
        Bill("Lodging", last.Lodging, due.Lodging);
        Bill("Gear repairs", last.Repairs, due.Repairs);
        Bill("Guildhall", last.Hall, due.Hall);
        Rule(68,y-2,453);
        Bill("Total due", last.Total, due.Total, true);
        MenuLabel(68,457,453,32,$"Overdue   {Coins.Format(Game.Arrears)}    ·    Suppliers   {Coins.Format(Game.UnpaidBills)}    ·    Wages   {Coins.Format(Game.Arrears-Game.UnpaidBills)}",15,Game.Arrears>0 ? Oxblood : Ink);
        MenuLabel(68,493,453,35,Game.Arrears>0 ? "New income clears wages first. Hiring is suspended." :
            $"Hiring budget   {Coins.Format(Game.AvailableCopper)}    ·    {Prototype.CopperPerSilver}c = 1s    ·    {Prototype.CopperPerGold/Prototype.CopperPerSilver}s = 1g",15,Fern);
        if (BookButton(new Rect(68,546,220,39),"Payroll",!journal)) journal=false;
        if (BookButton(new Rect(296,546,225,39),"Journal",journal)) journal=true;

        if (journal) JournalPage();
        else
        {
            BookHeading(599,"HOUSEHOLD    /    WEEK "+(Game.Block/28+1),"Payroll");
            y=202;
            void Payroll(string name, string paid, string unpaid, string today)
            {
                Text(602,y,110,30,name,15,Ink,true);
                Text(713,y,112,30,paid,15,Ink,false,TextAnchor.MiddleRight);
                Text(835,y,94,30,unpaid,15,Oxblood,false,TextAnchor.MiddleRight);
                Text(935,y,110,30,today,15,Ink,false,TextAnchor.MiddleRight);
                y+=32;
            }
            Payroll("HERO","Paid to date","Overdue","Tonight");
            foreach (var h in Game.Heroes) Payroll(h.Name,Coins.Format(h.Pocket),Coins.Format(h.Owed),Coins.Format(h.PayDue));
            Rule(599,y,453);
            MenuLabel(599,y+5,453,51,$"Each member earns {Coins.Format(Prototype.DailyWage)} daily and {Prototype.SharePercent}% of their shift, rounded up to whole copper.",15,Fern,true);
        }
        if (confirmReplay)
        {
            Fill(new Rect(595,463,460,125),Wash);
            MenuLabel(606,469,439,66,"Replay the original six plans? This erases hires, gear, money and progress.",17,Oxblood,true);
            if (BookButton(new Rect(599,546,217,39),"Cancel",true)) confirmReplay=false;
            if (BookButton(new Rect(825,546,227,39),"Reset campaign")) Restart();
        }
        else
        {
            if (BookButton(new Rect(599,546,217,39),"Replay plan")) confirmReplay=true;
            if (BookButton(new Rect(825,546,227,39),"Finish week",true)) FinishWeek();
        }
    }

    void JournalPage()
    {
        BookHeading(599,"CHRONICLE    /    LATEST FIRST","Guild journal");
        const int row=45;
        int count=Game.Ledger.Count;
        if (count==0) MenuLabel(599,274,453,55,"The first results arrive when the block ends.",16,Fern,true);
        history=GUI.BeginScrollView(new Rect(599,199,453,259),history,new Rect(0,0,428,count*row));
        int first=Mathf.Max(0,(int)(history.y/row));
        for (int i=first;i<count && i<first+7;i++)
        {
            var entry=Game.Ledger[count-i-1];
            bool issue=entry.Reason!=Change.None || entry.Missed;
            Fill(new Rect(0,i*row+4,3,36),issue ? Oxblood : entry.Copper>0 ? Gilt : PageTrim);
            Text(11,i*row,413,row,entry.Text,14,issue ? Oxblood : Ink,issue,TextAnchor.MiddleLeft,true);
            if (issue && GUI.Button(new Rect(0,i*row,428,row),GUIContent.none,GUIStyle.none))
                for (int j=0;j<Game.Heroes.Count;j++)
                    if (Game.Heroes[j].Id==entry.HeroId) BeginOrder(j,entry.Block%28);
        }
        GUI.EndScrollView();
        Rule(599,466,453);
        MenuLabel(599,471,453,26,summary ?? "Choose a red entry to revisit the weekly order.",14,Ink);
        MenuLabel(599,494,453,47,comparison ?? $"Guild net since opening    {Coins.Signed(Game.Copper-Prototype.StartingCopper)}",14,Fern,true);
    }
}
