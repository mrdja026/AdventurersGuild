using Guild.Simulation;

public sealed partial class GuildBoard
{
    enum OrderPane { Training, Work, Rest, Fallback }
    OrderPane orderPane;
    Activity draftTask, draftFallback;
    (GuildWeek game, string id, int date) draftKey, undoKey;
    Activity undoTask, undoFallback;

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
        choosingBlock = false;
    }
    bool OrderDraftPending => draftKey == OrderKey && OrderChanged;

    void BeginOrder(int index, int slot, Activity? suggestion = null)
    {
        if (chapter==Chapter.Week && bookSlot!=slot) TouchBookmark();
        PickMember(index);
        bookSlot = slot;
        Go(Chapter.Week);
        EnsureOrder();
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
        bool changed = draftTask!=task;
        SelectTask(task);
        MarkDraft();
        if (changed) WriteOrder();
    }

    void DraftFallback(Activity task)
    {
        if (Prototype.Pay(draftTask) == 0 || (task != Activity.Idle && !Prototype.IsTraining(task))) return;
        bool changed = draftFallback!=task;
        draftFallback = task;
        orderPane = OrderPane.Work;
        MarkDraft();
        if (changed) WriteOrder();
    }

    bool OrderChanged => Game.Plan(draftKey.id, bookSlot) != draftTask ||
        (Prototype.Pay(draftTask) > 0 && Game.Fallback(draftKey.id, bookSlot) != draftFallback);

    int OrderConflict => Prototype.Pay(draftTask) > 0 ? Game.WorkConflict(draftKey.id, bookSlot) : -1;

    bool SealOrder()
    {
        if (draftKey != OrderKey || OrderConflict >= 0 || !OrderChanged) return false;
        undoKey = draftKey;
        undoTask = Game.Plan(draftKey.id, bookSlot);
        undoFallback = Game.Fallback(draftKey.id, bookSlot);
        SaveOrder(draftTask, Prototype.Pay(draftTask) > 0 ? draftFallback : Activity.Idle);
        MarkOrder(OrderMark.Sealed);
        StampOrder();
        return true;
    }

    bool UndoOrder()
    {
        if (undoKey != OrderKey || draftKey != undoKey ||
            (Prototype.Pay(undoTask) > 0 && Game.WorkConflict(undoKey.id, bookSlot) >= 0))
            return false;
        SaveOrder(undoTask, undoFallback);
        undoKey = default;
        MarkOrder(OrderMark.Undone);
        StrikeOrder();
        return true;
    }

    void SaveOrder(Activity task, Activity fallback)
    {
        Game.Assign(draftKey.id, bookSlot, task);
        Game.SetFallback(draftKey.id, bookSlot, fallback);
        forecastSource = null;
        ReadOrder();
        Autosave();
    }

    GuildWeek forecastSource;
    (int block, bool underway, int ledger, int count, int hero, int slot, Activity task, Activity fallback) forecastKey;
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
        bool edit = chapter == Chapter.Week && OrderConflict < 0;
        var task = edit ? draftTask : Game.Plan(draftKey.id, bookSlot);
        var fallback = edit ? draftFallback : Game.Fallback(draftKey.id, bookSlot);
        var key = (Game.Block, Game.ElapsedMs > 0, Game.Ledger.Count, Game.Heroes.Count,
            selected, bookSlot, task, fallback);
        if (forecastSource == Game && forecastKey == key) return;
        var trial = Game.Forecast();
        if (task != trial.Plan(draftKey.id, bookSlot))
            trial.Assign(draftKey.id, bookSlot, task);
        trial.SetFallback(draftKey.id, bookSlot, fallback);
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

    // Public previews use nominal drills and the real hero's equipped tools.
    // Forecast() deliberately omits equipment and private practice outcomes.
    string OrderGain(Shift shift)
    {
        var task = shift.Actual;
        if (task == Activity.Idle) return "";
        if (task == Activity.Expedition) return "On expedition";
        if (task == Activity.Gate) return "Away at the gate";
        var gains = Prototype.Preview(Game.Heroes[selected], task, shift.Efficiency);
        var ability = Prototype.Focus(task);
        var stat = orderHero[ability];
        string label = Prototype.StatLabel(ability);
        int gain = stat.Score == Stat.Cap - 1 ?
            System.Math.Min(gains.progress, stat.Threshold - stat.Progress) : gains.progress;
        string statGain = stat.Score == Stat.Cap ? $"{label} max" : $"+{gain} {label}";
        string reward = shift.Pay > 0 ? Coins.Signed(shift.Pay) : $"Est. +{gains.skill} skill";
        return $"{reward}   ·   {statGain}";
    }
}
