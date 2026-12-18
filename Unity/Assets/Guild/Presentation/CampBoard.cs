using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    void OrdersPage()
    {
        int week=Game.Block/28;
        PaperPage(new Rect(292,92,808,548));
        ScriptTitle(310,102,540,44,"Riverside orders",29);
        if (Button(new Rect(909,110,170,34),"Weekly plan",true)) SetPage(0);
        Text(312,152,765,26,"Daily openings shared by all four blocks. Earlier shifts first, then specialists.",16,Fern);
        Fill(new Rect(311,188,770,32),Pine);
        Text(324,188,360,32,$"WEEK {week+1}      /      SPONSOR                   PAY",14,Gold,true);
        for (int d=0;d<7;d++) Text(651+d*61,188,60,32,Days[d],14,Paper,true,TextAnchor.MiddleCenter);
        int y=220;
        foreach (var job in Prototype.Works)
        {
            if ((y-220)%56==0) Fill(new Rect(311,y,770,28),Rest);
            Text(324,y,145,28,Prototype.Label(job),15,Ink,true);
            Text(473,y,100,28,Prototype.Sponsor(job),15,Fern);
            Text(562,y,76,28,Coins.Format(Prototype.Pay(job)),15,Ink,true,TextAnchor.MiddleRight);
            for (int d=0;d<7;d++)
            {
                int n=Prototype.Openings(job,week*7+d);
                if (d==Game.Block/4%7) Fill(new Rect(651+d*61,y,60,28),Gold);
                Text(651+d*61,y,60,28,n==0 ? "—" : n.ToString(),15,Ink,n>0,TextAnchor.MiddleCenter);
            }
            y+=28;
        }
        Rule(313,564,765);
        Text(318,574,757,24,"Next week   /   Scroll copying moves from " +
            (week%2==0 ? "Thursday to Friday. The barge is late." : "Friday back to Thursday."),16,Ink,true);
        Text(318,600,757,22,"Select a shift in the weekly plan to check priority or set a fallback.",15,Fern);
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
            Activity task = started ? Game.Current(h.Id) : Game.Plan(h.Id, night);
            if (task != Activity.Idle) orders += (orders == "" ? "" : "   ·   ") + h.Name + " / " + Prototype.Label(task);
        }
        string help = started ? "Night orders already underway will finish. Only those resting recover fully." :
            "Finish today's daytime orders and replace tonight's orders with camp. Your weekly plan stays intact.";
        MenuLabel(608,191,379,67,help,16,Sepia,true);
        MenuLabel(608,264,379,88,orders == "" ? "Everyone can rest tonight." : orders,15,Oxblood,true);
        if (LedgerButton(359,started ? "Finish the night" : "Go to camp",true)) StartCamp();
        if (LedgerButton(413,"Back")) ResumeGame();
        if (Game.Bills.Count > 0 && LedgerButton(467,"Last morning report")) TurnTo(Leaf.Morning);
    }

    void MorningPage()
    {
        int day = Game.Bills.Count - 1;
        var bill = Game.Bills[day];
        int work=0, skills=0, gross=0, forced=0, unavailable=0, nights=0;
        for (int i=Game.Ledger.Count-1; i>=0; i--)
        {
            var entry=Game.Ledger[i];
            if (entry.Block/4 > day) continue;
            if (entry.Block/4 < day) break;
            if (entry.Copper>0) { work++; gross+=entry.Copper; }
            skills+=entry.Skill;
            if (entry.Reason==Change.Overworked) forced++;
            if (entry.Reason==Change.NoOpening) unavailable++;
            if (entry.Block%4==3 && (entry.Copper>0 || entry.Drills>0)) nights++;
        }
        Heading("Morning report", $"Week {day/7+1}    ·    {Days[day%7]} accounts");
        string Count(int n,string label) => n+" "+label+(n==1 ? "" : "s");
        MenuLabel(608,204,379,32,$"{Count(work,"paid shift")}    ·    {skills} skill gained",18,Ink);
        MenuLabel(608,243,379,28,$"Earnings    {Coins.Format(gross)}     /     Costs    {Coins.Format(bill.Total)}",16,Sepia);
        MenuLabel(608,279,379,28,$"Operating net    {Coins.Signed(gross-bill.Total)}",17,Oxblood);
        Rule(630,319,335);
        MenuLabel(608,332,379,26,$"{Count(unavailable,"unavailable job")}    ·    {Count(forced,"forced rest")}",15,Sepia);
        MenuLabel(608,366,379,28,nights==0 ? "Everyone rested at camp." : $"{nights} worked or trained through the night.",16,Ink);
        if (LedgerButton(414,"Return",true)) ResumeGame();
        if (LedgerButton(468,"Review weekly plan")) { ResumeGame(); ShowCourtyard(false); }
        if (saveFailed) MenuLabel(608,520,379,24,"Save failed. Retry from Menu.",14,Oxblood);
    }

    // Cache only until a boundary, edit or roster change. Forecast the next
    // editable occurrence of each slot, including the next week after a late edit.
    GuildWeek forecastSource;
    int forecastStart, forecastHero, forecastCount, forecastPicker;
    readonly Shift[] projected = new Shift[GuildWeek.BlocksPerWeek];
    readonly Fatigue[] beforeShift = new Fatigue[GuildWeek.BlocksPerWeek];
    readonly Shift[] options = new Shift[(int)Activity.Purchase + 1];
    readonly int[] dates = new int[GuildWeek.BlocksPerWeek];

    void Forecast(Hero hero)
    {
        int start = Game.Block + (Game.ElapsedMs>0 ? 1 : 0);
        if (forecastSource == Game && forecastStart == start && forecastHero == selected &&
            forecastCount == Game.Heroes.Count && forecastPicker == pickerSlot) return;
        forecastSource = Game;
        forecastStart = start;
        forecastHero = selected;
        forecastCount = Game.Heroes.Count;
        forecastPicker = pickerSlot;
        var trial = Game.Forecast();
        if (trial.ElapsedMs>0) trial.Step();
        for (int i=0;i<GuildWeek.BlocksPerWeek;i++)
        {
            int slot=trial.Block%GuildWeek.BlocksPerWeek;
            dates[slot]=trial.Block;
            beforeShift[slot]=trial.Heroes[selected].Fatigue;
            projected[slot]=trial.CurrentShift(hero.Id);
            if (slot==pickerSlot)
            {
                foreach (var task in Prototype.Works) options[(int)task]=trial.PreviewChoice(hero.Id,task);
                foreach (var task in Prototype.Trainings) options[(int)task]=trial.PreviewChoice(hero.Id,task);
                options[0]=trial.PreviewChoice(hero.Id,Activity.Idle);
            }
            trial.Step();
        }
    }

    static string Outcome(Shift s, int slot)
    {
        string actual = s.Actual==Activity.Idle && slot%4==3 ? "Camp" : Prototype.Label(s.Actual);
        if (s.Reason==Change.Away) return "Away at the gate";
        if (s.Reason==Change.Overworked) return "Overworked · " + actual;
        if (s.Reason==Change.Camp) return "Camp tonight";
        if (s.Reason==Change.NoOpening)
            return (s.TakenBy=="" ? "No orders" : "Taken by " + s.TakenBy) + " · " + actual;
        return actual + (s.Pay>0 ? " " + Coins.Signed(s.Pay) : "") +
            (s.Efficiency<100 ? $" · {s.Efficiency}%" : "");
    }
}
