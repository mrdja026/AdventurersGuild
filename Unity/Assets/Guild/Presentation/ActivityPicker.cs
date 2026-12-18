using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    string EffectiveWeek(Hero hero, int slot)
    {
        if (hero.Id == Prototype.FighterId && slot == Prototype.GateBlock && Game.Block <= Prototype.GateBlock)
            return "Away. Starts next week.";
        int current = Game.Block % GuildWeek.BlocksPerWeek;
        return slot < current || slot == current && Game.ElapsedMs > 0
            ? "Changes start next week." : "Changes start this week.";
    }

    static string StatGain(Hero hero, Activity task, int amount)
    {
        var ability = Prototype.Focus(task);
        var stat = hero[ability];
        string label = Prototype.StatLabel(ability);
        if (stat.Score == Stat.Cap) return $"{label} max";
        if (stat.Score == Stat.Cap - 1) amount = Mathf.Min(amount, stat.Threshold - stat.Progress);
        return $"+{amount} {label}";
    }

    static string DescribeChoice(Hero hero, Activity task)
    {
        if (task == Activity.Idle) return "Rest";
        var gains = Prototype.Preview(hero, task);
        string reward = Prototype.IsTraining(task) ? $"typically +{gains.skill} skill" : Coins.Signed(Prototype.Pay(task));
        return $"{Prototype.Label(task)}   {reward}, {StatGain(hero, task, gains.progress)}";
    }

    void ActivityPicker(Hero hero)
    {
        int slot = pickerSlot;
        var planned = Game.Plan(hero.Id, slot);
        PaperPage(new Rect(292, 92, 808, 548));
        Text(310, 103, 560, 31, $"{hero.Name}   /   {Days[slot / 4]} {Times[slot % 4]}", 23, Ink, true);
        Text(311, 136, 762, 23, $"Planned    {DescribeChoice(hero, planned)}   ·   {EffectiveWeek(hero, slot)}", 15, Fern);
        var restButton = new Rect(844, 103, 128, 34);
        Activity? hoveredTask = restButton.Contains(Event.current.mousePosition) ? Activity.Idle : (Activity?)null;
        if (Button(restButton, "Set rest", planned == Activity.Idle))
        {
            ChooseActivity(Activity.Idle);
            return;
        }
        if (Button(new Rect(980, 103, 104, 34), "Cancel"))
        {
            pickerSlot = -1;
            return;
        }

        Fill(new Rect(308, 170, 104, 31), Pine);
        Text(308, 170, 104, 31, "SPECIALIST", 13, Paper, true, TextAnchor.MiddleCenter);
        Fill(new Rect(417, 170, 310, 31), Gold);
        Text(427, 170, 137, 31, "PAID WORK", 14, Ink, true);
        Text(567, 170, 65, 31, "PAY", 13, Ink, true, TextAnchor.MiddleRight);
        Text(634, 170, 82, 31, "STAT", 13, Ink, true, TextAnchor.MiddleRight);
        Fill(new Rect(732, 170, 352, 31), Practice);
        Text(742, 170, 133, 31, "TRAINING", 14, Ink, true);
        Text(878, 170, 111, 31, "SKILL + GAIN", 13, Ink, true, TextAnchor.MiddleRight);
        Text(991, 170, 82, 31, "PROGRESS", 13, Ink, true, TextAnchor.MiddleRight);

        for (int i = 0; i < Prototype.Works.Count; i++)
        {
            int y = 205 + i * 31;
            var work = Prototype.Works[i];
            var practice = Prototype.Trainings[i];
            var role = Prototype.Specialist(work);
            bool specialist = hero.Role == role;
            Fill(new Rect(308, y, 104, 28), specialist ? Gold : Rest);
            Text(308, y, 104, 28, role.ToString(), 15, specialist ? Ink : Fern, specialist, TextAnchor.MiddleCenter);
            if (Choice(hero, work, new Rect(417, y, 310, 28), planned, specialist, ref hoveredTask) ||
                Choice(hero, practice, new Rect(732, y, 352, 28), planned, specialist, ref hoveredTask)) return;
        }

        Fill(new Rect(292, 581, 808, 59), Pine);
        int conflict = Game.WorkConflict(hero.Id, slot);
        Text(310, 586, 774, 22, conflict >= 0 ? $"One paid shift per day. {Times[conflict % 4]} is already booked or worked. Choose training or rest." : $"Choose any activity. {hero.Role} specialties give extra stat progress at work and extra skill in training.", 15, Gold, true);
        string preview = "Training estimates include equipped tools. The ledger shows actual gains for each skill.";
        if (hoveredTask.HasValue && hoveredTask.Value != planned)
        {
            var task = hoveredTask.Value;
            int delta = Prototype.Pay(task) - Prototype.Pay(planned);
            string pay = delta == 0 ? "Same pay" : $"{Coins.Signed(delta)} per shift";
            preview = $"{DescribeChoice(hero, task)}    /    {pay} compared with {Prototype.Label(planned)}";
        }
        Text(310, 609, 774, 22, preview, 15, Paper);
    }

    bool Choice(Hero hero, Activity task, Rect rect, Activity planned, bool specialist, ref Activity? hoveredTask)
    {
        bool training = Prototype.IsTraining(task);
        bool locked = !training && Game.WorkConflict(hero.Id, pickerSlot) >= 0;
        bool hover = !locked && rect.Contains(Event.current.mousePosition);
        if (hover) hoveredTask = task;
        bool current = task == planned;
        // Keep the saved choice visible while another row is under the pointer.
        Color tone = training ? Practice : Gold;
        Color background = Color.Lerp(Paper, tone, specialist ? .54f : .18f);
        if (locked) Fill(rect, Rest);
        else if (Hit(rect, current ? Pine : hover ? tone : background))
        {
            ChooseActivity(task);
            return true;
        }
        var gains = Prototype.Preview(hero, task);
        string reward = training ? $"{hero.SkillFor(task)}   +{gains.skill}" : Coins.Signed(Prototype.Pay(task));
        Text(rect.x + 10, rect.y, 135, rect.height, Prototype.Label(task), 16, current ? Paper : locked ? Fern : Ink, true);
        Text(rect.xMax - 194, rect.y, 99, rect.height, reward, 15, current ? tone : Ink, true, TextAnchor.MiddleRight);
        Text(rect.xMax - 85, rect.y, 74, rect.height, StatGain(hero, task, gains.progress), 15,
            current ? Paper : Fern, specialist, TextAnchor.MiddleRight);
        return false;
    }
}
