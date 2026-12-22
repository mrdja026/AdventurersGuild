using Guild.Simulation;

public sealed partial class GuildBoard
{
    enum OrderPane { Training, Work, Rest, Fallback }
    OrderPane orderPane;
    Activity draftTask, draftFallback;
    (GuildWeek game, string id, int date) draftKey, undoKey;
    bool allDays, choiceMade;
    int OrderCount => allDays ? 7 : 1;
    int OrderSlot(int index) => allDays ? index * 4 + bookSlot % 4 : bookSlot;
    readonly (int date, Activity task, Activity fallback)[] previousOrders =
        new (int, Activity, Activity)[7];
    int undoCount;

    // The weekly template is editable even after a shift has started. Always
    // identify the next occurrence so an old draft cannot roll over silently.
    int OrderDate(int slot)
    {
        int first = Game.Block + (Game.ElapsedMs > 0 ? 1 : 0);
        return first + (slot - first % 28 + 28) % 28;
    }

    (GuildWeek game, string id, int date) OrderKey =>
        (Game, Game.Heroes[selected].Id, OrderDate(bookSlot));

    void ResetDraft()
    {
        if (orderMark == OrderMark.Draft || orderMark == OrderMark.Conflict)
            MarkOrder(chapter == Chapter.Roster && !InCourtyard ? OrderMark.Cancelled : OrderMark.None);
        draftKey = default;
        allDays = choiceMade = false;
        choosingBlock = false;
    }
    bool OrderDraftPending => draftKey == OrderKey && OrderChanged;

    void BeginOrder(int index, int slot, Activity? suggestion = null, bool wholeWeek = false)
    {
        if (chapter==Chapter.Week && bookSlot!=slot) TouchBookmark();
        PickMember(index);
        bookSlot = slot;
        Go(Chapter.Week);
        if (allDays != wholeWeek) draftKey = default;
        EnsureOrder();
        allDays = wholeWeek;
        if (suggestion.HasValue) DraftOrder(suggestion.Value);
    }

    void EnsureOrder()
    {
        if (draftKey == OrderKey) return;
        ReadOrder();
        if (chapter == Chapter.Week) MarkOrder(OrderMark.None);
    }

    void CancelOrder()
    {
        if (OrderDraftPending) StrikeOrder();
        ReadOrder();
        MarkOrder(OrderMark.Cancelled);
    }

    void ReadOrder()
    {
        allDays = choiceMade = false;
        draftKey = OrderKey;
        SelectTask(Game.Plan(draftKey.id, bookSlot));
        draftFallback = Prototype.Pay(draftTask) > 0 ? Game.Fallback(draftKey.id, bookSlot) : Activity.Idle;
    }

    void SelectTask(Activity task)
    {
        draftTask = task;
        orderPane = Prototype.IsTraining(task) ? OrderPane.Training :
            task == Activity.Idle ? OrderPane.Rest : OrderPane.Work;
    }

    void DraftOrder(Activity task)
    {
        choiceMade = true;
        bool changed = draftTask!=task;
        SelectTask(task);
        MarkDraft();
        if (changed) WriteOrder();
    }

    void DraftFallback(Activity task)
    {
        if (Prototype.Pay(draftTask) == 0 || (task != Activity.Idle && !Prototype.IsTraining(task))) return;
        choiceMade = true;
        bool changed = draftFallback!=task;
        draftFallback = task;
        orderPane = OrderPane.Work;
        MarkDraft();
        if (changed) WriteOrder();
    }

    // A mixed column is only a selection until a subject or fallback is chosen.
    bool OrderChanged
    {
        get
        {
            if (!choiceMade) return false;
            for (int i = 0; i < OrderCount; i++)
            {
                int slot = OrderSlot(i);
                if (Game.Plan(draftKey.id, slot) != draftTask ||
                    (Prototype.Pay(draftTask) > 0 && Game.Fallback(draftKey.id, slot) != draftFallback))
                    return true;
            }
            return false;
        }
    }

    int PaidShiftConflict()
    {
        for (int i = 0; i < OrderCount; i++)
        {
            int conflict = Game.WorkConflict(draftKey.id, OrderSlot(i));
            if (conflict >= 0) return conflict;
        }
        return -1;
    }

    int OrderConflict => choiceMade && Prototype.Pay(draftTask) > 0 ? PaidShiftConflict() : -1;

    void ApplyDraft(GuildWeek game)
    {
        var fallback = Prototype.Pay(draftTask) > 0 ? draftFallback : Activity.Idle;
        for (int i = 0; i < OrderCount; i++)
        {
            int slot = OrderSlot(i);
            game.Assign(draftKey.id, slot, draftTask);
            game.SetFallback(draftKey.id, slot, fallback);
        }
    }

    bool SealOrder()
    {
        if (draftKey != OrderKey || OrderConflict >= 0 || !OrderChanged) return false;
        undoKey = draftKey;
        undoCount = OrderCount;
        for (int i = 0; i < undoCount; i++)
        {
            int slot = OrderSlot(i);
            previousOrders[i] = (OrderDate(slot), Game.Plan(draftKey.id, slot), Game.Fallback(draftKey.id, slot));
        }
        ApplyDraft(Game);
        SaveOrder();
        MarkOrder(OrderMark.Sealed);
        StampOrder();
        return true;
    }

    bool CanUndoOrder()
    {
        if (undoKey != OrderKey || draftKey != undoKey) return false;
        for (int i = 0; i < undoCount; i++)
        {
            var prior = previousOrders[i];
            int slot = prior.date % GuildWeek.BlocksPerWeek;
            if (OrderDate(slot) != prior.date ||
                (Prototype.Pay(prior.task) > 0 && Game.WorkConflict(undoKey.id, slot) >= 0)) return false;
        }
        return true;
    }

    bool UndoOrder()
    {
        if (!CanUndoOrder()) return false;
        for (int i = 0; i < undoCount; i++)
        {
            var prior = previousOrders[i];
            int slot = prior.date % GuildWeek.BlocksPerWeek;
            Game.Assign(undoKey.id, slot, prior.task);
            Game.SetFallback(undoKey.id, slot, prior.fallback);
        }
        SaveOrder();
        undoKey = default;
        MarkOrder(OrderMark.Undone);
        StrikeOrder();
        return true;
    }

    void SaveOrder()
    {
        forecastSource = null;
        ReadOrder();
        Autosave();
    }

    GuildWeek forecastSource;
    (int block, bool underway, int ledger, int count, int hero, int slot, Activity task, Activity fallback, int edits) forecastKey;
    Shift[,] companyShifts;
    readonly Shift[] projected = new Shift[GuildWeek.BlocksPerWeek];
    readonly Shift[] options = new Shift[(int)Activity.Purchase + 1];
    Fatigue beforeOrder, afterOrder;
    Hero orderHero;
    Shift followingOrder;

    // Cache a single sweep across the editable week. Include the draft only
    // on the Week spread. Other chapters show sealed orders until committed.
    void ForecastOrders()
    {
        EnsureOrder();
        bool edit = chapter == Chapter.Week && OrderChanged && OrderConflict < 0;
        var key = (Game.Block, Game.ElapsedMs > 0, Game.Ledger.Count, Game.Heroes.Count,
            selected, bookSlot, draftTask, draftFallback, edit ? OrderCount : 0);
        if (forecastSource == Game && forecastKey == key) return;
        var trial = Game.Forecast();
        if (edit) ApplyDraft(trial);
        if (trial.ElapsedMs > 0) trial.Step();
        if (companyShifts == null || companyShifts.GetLength(0) != Game.Heroes.Count)
            companyShifts = new Shift[Game.Heroes.Count, GuildWeek.BlocksPerWeek];
        for (int i = 0; i < GuildWeek.BlocksPerWeek; i++)
        {
            int slot = trial.Block % GuildWeek.BlocksPerWeek;
            for (int j = 0; j < trial.Heroes.Count; j++)
                companyShifts[j, slot] = trial.CurrentShift(trial.Heroes[j].Id);
            projected[slot] = companyShifts[selected, slot];
            if (slot == bookSlot)
            {
                // Retain the public scores before this block for cap-aware previews.
                orderHero = trial.Forecast().Heroes[selected];
                beforeOrder = orderHero.Fatigue;
                foreach (var work in Prototype.Works) options[(int)work] = trial.PreviewChoice(draftKey.id, work);
                foreach (var practice in Prototype.Trainings) options[(int)practice] = trial.PreviewChoice(draftKey.id, practice);
                options[0] = trial.PreviewChoice(draftKey.id, Activity.Idle);
            }
            trial.Step();
            if (slot == bookSlot)
            {
                afterOrder = trial.Heroes[selected].Fatigue;
                followingOrder = trial.CurrentShift(draftKey.id);
            }
        }
        forecastSource = Game;
        forecastKey = key;
    }

    // Use nominal drills to keep effort private, and the scores forecast for
    // this particular block so earlier gains can bring a limit into play.
    string OrderGain(Shift shift)
    {
        var task = shift.Actual;
        if (task == Activity.Idle) return "";
        if (task == Activity.Expedition) return "On expedition";
        if (task == Activity.Gate) return "Away at the gate";
        var gains = Prototype.Preview(orderHero, task, shift.Efficiency);
        var ability = Prototype.Focus(task);
        var stat = orderHero[ability];
        string label = Prototype.StatLabel(ability);
        int limit = orderHero.TrainingCap(ability);
        string statGain = stat.Score >= limit ? $"{label} at limit" : $"+{gains.progress} {label}";
        string reward = shift.Pay > 0 ? Coins.Signed(shift.Pay) :
            orderHero.SkillFor(task)>=orderHero.SkillLimit ? "Skill at limit" : $"Est. +{gains.skill} skill";
        return $"{reward}   ·   {statGain}";
    }
}
