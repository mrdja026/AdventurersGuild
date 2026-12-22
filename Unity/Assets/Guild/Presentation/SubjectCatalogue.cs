using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    Activity trainingSubject, workSubject;
    bool choosingBlock;

    void BrowseSubject(Activity task)
    {
        choosingBlock = false;
        if (Prototype.IsTraining(task))
        {
            if (chapter==Chapter.Training && trainingSubject!=task) TouchBookmark();
            trainingSubject = task;
            Go(Chapter.Training);
        }
        else if (Prototype.Pay(task) > 0)
        {
            if (chapter==Chapter.Work && workSubject!=task) TouchBookmark();
            workSubject = task;
            Go(Chapter.Work);
        }
    }

    void SelectPane(OrderPane pane)
    {
        if (orderPane!=pane) TouchBookmark();
        orderPane = pane;
    }

    void OrderChoices()
    {
        bool fallback = orderPane == OrderPane.Fallback;
        if (BookButton(new Rect(599, 134, 148, 37), "Training", orderPane == OrderPane.Training))
            SelectPane(OrderPane.Training);
        if (BookButton(new Rect(751, 134, 148, 37), "Work", orderPane == OrderPane.Work || fallback))
            SelectPane(OrderPane.Work);
        if (BookButton(new Rect(903, 134, 148, 37), "Rest", orderPane == OrderPane.Rest))
            DraftOrder(Activity.Idle);
        if (orderPane == OrderPane.Rest)
        {
            RestChoices();
            return;
        }
        fallback = orderPane == OrderPane.Fallback;
        bool training = orderPane != OrderPane.Work;
        var chosen = fallback ? draftFallback : draftTask;
        var pick = SubjectList(599, 204, 26, training, chosen, fallback);
        if (pick.HasValue)
        {
            if (fallback) DraftFallback(pick.Value);
            else DraftOrder(pick.Value);
            return;
        }
        if (fallback)
        {
            if (BookButton(new Rect(599, 546, 203, 37), "Back to work")) SelectPane(OrderPane.Work);
            if (BookButton(new Rect(811, 546, 240, 37), "Rest if unavailable", chosen == Activity.Idle))
                DraftFallback(Activity.Idle);
        }
        else if (!training && Prototype.Pay(chosen) > 0)
        {
            Text(599, 546, 209, 37, "If full or closed", 16, Fern, true);
            bool changed = Game.Fallback(draftKey.id, bookSlot) != draftFallback;
            if (BookButton(new Rect(811, 546, 240, 37), OrderName(draftFallback, bookSlot) + "   ›", changed))
                SelectPane(OrderPane.Fallback);
        }
        else if (training && Prototype.IsTraining(chosen))
        {
            bool owned = Game.Heroes[selected].Equipped(chosen);
            Text(599, 536, 305, 23, Stock(chosen).tool, 16, Ink, true);
            Text(599, 559, 305, 22, owned ? $"Equipped   ·   +{Prototype.ToolGain} skill included" :
                $"Adds {Prototype.ToolGain} skill per practice", 14, Fern);
            if (BookButton(new Rect(908, 546, 143, 37), "Market")) OpenMarket(chosen);
        }
        else
        {
            string prompt = training ? "Choose a subject to preview the practice." :
                "Choose a job to set its fallback.";
            int conflict = PaidShiftConflict();
            if (!training && conflict >= 0) prompt = $"One paid shift per day. Check {Days[conflict / 4]} {Times[conflict % 4].ToLowerInvariant()}.";
            Text(599, 541, 452, 39, prompt, 15, Fern, true, TextAnchor.MiddleCenter);
        }
    }

    void RestChoices()
    {
        bool night = bookSlot % 4 == 3;
        ScriptTitle(599, 190, 453, 40, night ? "Night at camp" : "A spell of rest", 25);
        if (Event.current.type == EventType.Repaint && woodcut)
            GUI.DrawTexture(new Rect(673, 237, 305, 197), woodcut, ScaleMode.ScaleToFit);
        Rule(627, 449, 397);
        MenuLabel(599, 461, 453, 49, night ? "A full night at camp clears both kinds of fatigue." :
            "Rest eases Body and Mind. Constitution can improve physical recovery.", 16, Ink, true);
        MenuLabel(599, 521, 453, 24, $"Tired at {Prototype.Tired}     ·     Exhausted at {Prototype.Exhausted}     ·     Forced rest at {Prototype.ForcedRest}", 14, Fern);
        MenuLabel(599, 550, 453, 26, "Rest earns no pay or practice gains.", 14, Oxblood);
    }

    Activity? SubjectList(float x, float y, int height, bool training, Activity chosen, bool fallback = false)
    {
        var hero = Game.Heroes[selected];
        string heading = fallback ? "IF FULL OR CLOSED" : training ? "PRACTICE" : "JOB";
        Text(x + 4, y - 26, 154, 25, heading, 12, Oxblood, true);
        Text(x + 161, y - 26, 113, 25, training ? "ABILITY" : "SPONSOR", 12, Sepia, true);
        Text(x + 261, y - 26, 70, 25, training ? "SKILL" : "POSTED", 12, Sepia, true, TextAnchor.MiddleRight);
        Text(x + 335, y - 26, 109, 25, training ? "EST. GAIN" : "PAY", 12, Sepia, true, TextAnchor.MiddleRight);
        var entries = training ? Prototype.Trainings : Prototype.Works;
        bool shiftLimit = !training && PaidShiftConflict() >= 0;
        var mark = CurrentOrderMark;
        int row = 0;
        for (int group = 0; group < 2; group++)
        foreach (var task in entries)
        {
            bool specialty = Prototype.Specialist(task) == hero.Role;
            if (specialty != (group == 0)) continue;
            var rect = new Rect(x, y + height * row++, 453, height);
            bool active = chosen == task;
            bool hover = rect.Contains(Event.current.mousePosition);
            if (active && mark != OrderMark.None) InkOrder(rect, mark);
            else if (active || hover) Fill(rect, active ? Malachite : OrderPaper(task));
            else Fill(new Rect(x, rect.yMax - 1, rect.width, 1), OrderLine);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) return task;
            var result = options[(int)task];
            var tone = active ? Paper : Ink;
            var muted = active ? Paper : Sepia;
            if (specialty) Diamond(x + 9, rect.center.y, 7, active ? Gold : Oxblood);
            string middle = training ? Prototype.Focus(task).ToString() : Prototype.Sponsor(task);
            string count = training ? hero.SkillFor(task).ToString() : Prototype.Openings(task, draftKey.date / 4).ToString();
            string reward = result.Reason != Change.None ? OrderIssue(result) :
                !training ? Coins.Format(result.Pay) : orderHero.SkillFor(task)>=orderHero.SkillLimit ? "At limit" :
                $"+{Prototype.Preview(orderHero, task, result.Efficiency).skill}";
            if (shiftLimit) reward = "Shift limit";
            OrderLabel(new Rect(x + 20, rect.y, 140, height), Prototype.Label(task), tone);
            Text(x + 161, rect.y, 111, height, middle, 14, muted);
            Text(x + 263, rect.y, 68, height, count, 14, muted, false, TextAnchor.MiddleRight);
            Text(x + 334, rect.y, 110, height, reward, reward.Length > 8 ? 13 : 15,
                active ? Gold : result.Reason == Change.None ? Malachite : Oxblood, true, TextAnchor.MiddleRight);
        }
        Diamond(x + 8, y + height * row + 10, 6, Oxblood);
        Text(x + 20, y + height * row, 190, 21, $"{hero.Role} specialty", 13, Sepia, true);
        if (training) Text(x + 210, y + height * row, 234, 21, "Interest   ·   "+Prototype.Label(hero.Interest),
            13, Malachite, true, TextAnchor.MiddleRight);
        return null;
    }

    void Catalogue(bool training)
    {
        ForecastOrders();
        var hero = Game.Heroes[selected];
        if (trainingSubject == Activity.Idle) trainingSubject = Prototype.Routine(hero.Role).Training;
        if (workSubject == Activity.Idle) workSubject = Prototype.Routine(hero.Role).Work;
        var task = training ? trainingSubject : workSubject;
        BookHeading(68, training ? "IV    /    THE TRAINING YARD" : "V    /    RIVERSIDE", training ? "Practice subjects" : "Paid work");
        var pick = SubjectList(68, 221, 28, training, task);
        if (pick.HasValue)
        {
            BrowseSubject(pick.Value);
            return;
        }
        if (OrderMember(599, "SELECTED ADVENTURER")) return;
        if (choosingBlock)
        {
            bool wholeWeek = WeekModifier;
            int slot = WeekGrid(599, 213);
            if (slot >= 0)
            {
                choosingBlock = false;
                if (wholeWeek) BeginOrder(selected, slot, task, true);
                else bookSlot = slot;
                return;
            }
            MenuLabel(599, 467, 453, 46, "Pick a block to preview or Ctrl+click to review all 7 days.", 15, Fern);
            if (BookButton(new Rect(599, 547, 453, 37), "Keep current block")) choosingBlock = false;
            return;
        }
        string match = hero.Interest == task ? "     ·     Personal interest" : "";
        MenuLabel(599, 201, 453, 19, $"{Prototype.Specialist(task)} specialty     ·     {Prototype.Focus(task)}{match}", 15, Oxblood);
        ScriptTitle(599, 221, 453, 39, Prototype.Label(task), 27);
        if (training) TrainingDetail(hero, task);
        else WorkDetail(task);
        if (chapter != (training ? Chapter.Training : Chapter.Work)) return;
        CatalogueOutcome(hero, task);
        if (BookButton(new Rect(599, 547, 201, 37), "Change block")) choosingBlock = true;
        if (BookButton(new Rect(806, 547, 246, 37), "Review in week   ›", true))
            BeginOrder(selected, bookSlot, task);
    }

    // The ledger is append-only. Revisit its tail only after another session
    // of this subject, or when browsing a different hero or subject.
    (Hero hero, Activity task, int sessions) lastPractice;
    int lastDrills;

    static void SkillMeter(int x,int y,int width,int skill,int limit)
    {
        Fill(new Rect(x,y,width,4),Sage);
        if (skill>0) Fill(new Rect(x,y,width*Mathf.Clamp01((float)skill/limit),4),Malachite);
    }

    void TrainingDetail(Hero hero, Activity task)
    {
        int skill = hero.SkillFor(task);
        string focus = Prototype.StatLabel(Prototype.Focus(task));
        DrawPortrait(new Rect(762, 253, 126, 126), hero, trainingSubject);
        int rank=hero.TrainedBonus(task);
        bool capped=skill>=hero.SkillLimit;
        int next=capped ? hero.SkillLimit : Prototype.SkillThreshold(rank+1);
        MenuLabel(603, 268, 159, 22, capped ? "Skill at limit" : $"Points toward +{rank+1}", 15, Sepia);
        ScriptTitle(603, 290, 159, 32, $"{skill} / {next}", 20);
        int start=capped ? 0 : Prototype.SkillThreshold(rank);
        SkillMeter(621,320,123,skill-start,next-start);
        MenuLabel(603,325,159,22,$"Proficiency +{hero.TrainedBonus(task)}",14,Malachite);
        int sessions=hero.SessionsFor(task);
        if (sessions>0 && lastPractice!=(hero,task,sessions))
        {
            lastPractice=(hero,task,sessions);
            lastDrills=0;
            for (int i=Game.Ledger.Count-1;i>=0;i--)
            {
                var e=Game.Ledger[i];
                if (e.HeroId!=hero.Id || e.Activity!=task || e.Drills==0) continue;
                lastDrills=e.Drills;
                break;
            }
        }
        if (sessions>0 && lastDrills>0)
            MenuLabel(603,346,159,24,$"Last time · {lastDrills} drills",14,Malachite);
        var stat=hero[Prototype.Focus(task)];
        int limit=hero.TrainingCap(Prototype.Focus(task));
        MenuLabel(889, 268, 159, 22, "Ability score", 15, Sepia);
        ScriptTitle(889, 290, 159, 32, $"{focus}   {stat.Score}", 21);
        MenuLabel(889,323,159,22,$"Training limit {limit}",14,stat.Score>=limit ? Oxblood : Malachite);
        MenuLabel(889,346,159,24,stat.Score>=limit ? "At limit" : $"{stat.Progress} / {stat.Threshold} progress",14,Sepia);
        var (seller, tool) = Stock(task);
        bool owned = hero.Equipped(task);
        Text(605, 381, 298, 23, $"{tool}    ·    +{Prototype.ToolGain} skill", 16, Ink, true);
        Text(605, 405, 298, 22, seller, 14, Fern);
        if (BookButton(new Rect(903, 386, 148, 35), owned ? "Equipped" : "Market   ›")) OpenMarket(task);
    }

    void WorkDetail(Activity task)
    {
        MenuLabel(599, 262, 453, 23, $"{Prototype.Sponsor(task)}    ·    {Coins.Format(Prototype.Pay(task))} at full strength", 16, Fern);
        int week = draftKey.date / 28;
        MenuLabel(599, 295, 453, 23, $"Posted openings     /     Week {week + 1}", 15, Oxblood);
        for (int d = 0; d < 7; d++)
        {
            int count = Prototype.Openings(task, week * 7 + d);
            int x = 601 + 65 * d;
            bool active = bookSlot / 4 == d;
            Fill(new Rect(x, 324, 59, 54), active ? Malachite : OrderPaper(task));
            MenuLabel(x, 327, 59, 21, Days[d], 14, active ? Paper : Fern);
            Text(x, 348, 59, 27, count == 0 ? "—" : count.ToString(), 17, active ? Gold : Ink, true, TextAnchor.MiddleCenter);
        }
        Text(601, 386, 296, 44, "Earlier shifts take priority, then specialists. One paid shift per day.", 14, Fern, false, TextAnchor.MiddleLeft, true);
        if (BookButton(new Rect(903, 389, 148, 35), "All orders   ›")) Go(Chapter.Orders);
    }

    void CatalogueOutcome(Hero hero, Activity task)
    {
        int conflict = Prototype.Pay(task) > 0 ? Game.WorkConflict(hero.Id, bookSlot) : -1;
        var result = options[(int)task];
        string status = OrderIssue(result);
        string detail = status == "" ? OrderGain(result) : status;
        var after = beforeOrder.After(result.Actual, bookSlot % 4 == 3, orderHero[Ability.Constitution].Modifier);
        string effect = FatigueLine(beforeOrder, after);
        if (conflict >= 0)
        {
            detail = $"{Times[conflict % 4]} has a paid shift.";
            effect = "Change the block or review the existing job.";
        }
        else if (result.Reason == Change.NoOpening)
        {
            detail += "    ·    " + OrderName(result.Actual, bookSlot);
            effect = "Choose a fallback in the weekly plan.";
        }
        else if (bookSlot % 4 == 3 && result.Actual != Activity.Idle) effect += "    ·    No sleep";
        Fill(new Rect(599, 449, 3, 80), Oxblood);
        Text(613, 447, 439, 22, OrderStamp, 14, Oxblood, true);
        Text(613, 470, 439, 29, detail, 18, Ink, true);
        Text(613, 500, 439, 27, effect, 15, Fern);
    }
}
