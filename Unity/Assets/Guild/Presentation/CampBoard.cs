using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    void OrdersPage()
    {
        int week=Game.Block/28;
        ScriptTitle(75,131,970,38,$"Riverside openings    ·    Week {week+1}",26);
        MenuLabel(68,169,984,24,"Daily openings cover all four blocks. Earlier shifts take priority, then specialists. Choose a job to see details.",15,Fern);
        Fill(new Rect(68,201,984,31),Malachite);
        Text(83,201,202,31,"WORK",14,Paper,true);
        Text(290,201,118,31,"SPONSOR",14,Paper,true);
        Text(408,201,73,31,"PAY",14,Paper,true,TextAnchor.MiddleRight);
        for (int d=0;d<7;d++) Text(511+d*77,201,77,31,Days[d],14,Paper,true,TextAnchor.MiddleCenter);
        int y=233;
        foreach (var job in Prototype.Works)
        {
            if (Hit(new Rect(68,y,984,25),y%2==0 ? Wash : OrderPaper(Activity.Idle))) BrowseSubject(job);
            Text(83,y,202,25,Prototype.Label(job),15,Ink,true);
            Text(290,y,118,25,Prototype.Sponsor(job),15,Fern);
            Text(408,y,73,25,Coins.Format(Prototype.Pay(job)),15,Ink,true,TextAnchor.MiddleRight);
            for (int d=0;d<7;d++)
            {
                int n=Prototype.Openings(job,week*7+d);
                if (d==Game.Block/4%7) Fill(new Rect(511+d*77,y,77,25),Gold);
                Text(511+d*77,y,77,25,n==0 ? "—" : n.ToString(),15,Ink,n>0,TextAnchor.MiddleCenter);
            }
            y+=25;
        }
        Rule(68,539,984);
        Text(72,549,763,33,"Next week   /   Scroll copying moves from " +
            (week%2==0 ? "Thursday to Friday. The barge is late." : "Friday back to Thursday."),16,Ink,true);
        if (BookButton(new Rect(853,548,199,35),"Riverside map",true)) Go(Chapter.Map);
    }

    void StartCamp()
    {
        forecastSource=null;
        Game.BeginCamp();
        fractionMs = 0;
        ShowCourtyard(true);
        ResumeGame();
        ChangeSpeed(1);
        Autosave();
    }

    void CampPage()
    {
        bool started = Game.Block % 4 == 3 && Game.ElapsedMs > 0;
        Heading("End day", $"{Days[Game.Block/4%7]}    ·    Return to the guildhall");
        string orders = "";
        int night = Game.Block / 4 % 7 * 4 + 3;
        foreach (var h in Game.Heroes)
        {
            if (Game.Travelling(h.Id)) continue;
            Activity task = started ? Game.Current(h.Id) : Game.Plan(h.Id, night);
            if (task != Activity.Idle) orders += (orders == "" ? "" : "   ·   ") + h.Name + " / " + Prototype.Label(task);
        }
        string help = started ? "Night orders already underway will finish. Only those resting recover fully." :
            "Finish today's daytime orders and replace tonight's orders with camp. Your weekly plan stays intact.";
        MenuLabel(608,191,379,67,help,16,Sepia,true);
        MenuLabel(608,264,379,88,orders == "" ? Game.OnQuest ? "The party stays on expedition. Those home can rest." : "Everyone can rest tonight." : orders,15,Oxblood,true);
        if (LedgerButton(359,started ? "Finish the night" : "Go to camp",true)) StartCamp();
        if (LedgerButton(413,"Back")) ResumeGame();
        if (Game.Bills.Count > 0 && LedgerButton(467,"Last morning report")) TurnTo(Leaf.Morning);
    }

    void MorningPage()
    {
        int day = Game.Bills.Count - 1;
        var bill = Game.Bills[day];
        int work=0, skills=0, gross=0, forced=0, unavailable=0, nights=0, travelling=0;
        for (int i=Game.Ledger.Count-1; i>=0; i--)
        {
            var entry=Game.Ledger[i];
            if (entry.Block/4 > day) continue;
            if (entry.Block/4 < day) break;
            if (entry.Copper>0) { if (entry.Activity!=Activity.Expedition) work++; gross+=entry.Copper; }
            skills+=entry.Skill;
            if (entry.Block%4==3 && entry.Reason==Change.Expedition) travelling++;
            if (entry.Reason==Change.Overworked) forced++;
            if (entry.Reason==Change.NoOpening) unavailable++;
            if (entry.Block%4==3 && entry.Activity!=Activity.Expedition && (entry.Copper>0 || entry.Drills>0)) nights++;
        }
        Heading("Morning report", $"Week {day/7+1}    ·    {Days[day%7]} accounts");
        string Count(int n,string label) => n+" "+label+(n==1 ? "" : "s");
        MenuLabel(608,204,379,32,$"{Count(work,"paid shift")}    ·    {skills} skill gained",18,Ink);
        MenuLabel(608,243,379,28,$"Earnings    {Coins.Format(gross)}     /     Costs    {Coins.Format(bill.Total)}",16,Sepia);
        MenuLabel(608,279,379,28,$"Operating net    {Coins.Signed(gross-bill.Total)}",17,Oxblood);
        Rule(630,319,335);
        MenuLabel(608,332,379,26,$"{Count(unavailable,"unavailable job")}    ·    {Count(forced,"forced rest")}",15,Sepia);
        MenuLabel(608,366,379,28,travelling>0 ? $"{travelling} on expedition. {nights} worked or trained." :
            nights==0 ? "Everyone rested at camp." : $"{nights} worked or trained through the night.",16,Ink);
        if (LedgerButton(414,"Return",true)) ResumeGame();
        if (LedgerButton(468,"Review daily roster")) { ResumeGame(); ShowCourtyard(false); }
        if (saveFailed) MenuLabel(608,520,379,24,"Save failed. Retry from Menu.",14,Oxblood);
    }

    static string Outcome(Shift s, int slot)
    {
        string actual = s.Actual==Activity.Idle && slot%4==3 ? "Camp" : Prototype.Label(s.Actual);
        if (s.Reason==Change.Expedition) return "On expedition";
        if (s.Reason==Change.Recovery) return "Injury recovery";
        if (s.Reason==Change.Away) return "Away at the gate";
        if (s.Reason==Change.Overworked) return "Overworked · " + actual;
        if (s.Reason==Change.Camp) return "Camp tonight";
        if (s.Reason==Change.NoOpening)
            return (s.TakenBy=="" ? "No orders" : "Taken by " + s.TakenBy) + " · " + actual;
        return actual + (s.Pay>0 ? " " + Coins.Signed(s.Pay) : "") +
            (s.Efficiency<100 ? $" · {s.Efficiency}%" : "");
    }
}
