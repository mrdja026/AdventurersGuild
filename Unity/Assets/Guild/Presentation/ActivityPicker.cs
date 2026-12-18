using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    static string StatGain(Hero hero, Activity task, int amount)
    {
        var ability = Prototype.Focus(task);
        var stat = hero[ability];
        string label = Prototype.StatLabel(ability);
        if (stat.Score == Stat.Cap) return $"{label} max";
        if (stat.Score == Stat.Cap - 1) amount = Mathf.Min(amount, stat.Threshold - stat.Progress);
        return $"+{amount} {label}";
    }

    void ActivityPicker(Hero hero)
    {
        Forecast(hero);
        int slot = pickerSlot;
        var planned = Game.Plan(hero.Id, slot);
        PaperPage(new Rect(292, 92, 808, 548));
        Text(310, 103, 560, 31, $"{hero.Name}   /   {Days[slot / 4]} {Times[slot % 4]}", 23, Ink, true);
        var f=beforeShift[slot];
        Text(311,136,540,23,choosingFallback ? "Choose a training subject or Rest when a job is unavailable." :
            $"Week {dates[slot]/28+1}   ·   Body {f.Body}   Mind {f.Mind}   /   {Outcome(projected[slot],slot)}",14,Fern,true);
        if (Button(new Rect(836,139,248,25),choosingFallback ? "Back to assignments" :
            "Fallback  /  "+Prototype.Label(Game.Fallback(hero.Id,slot)),choosingFallback)) choosingFallback=!choosingFallback;
        var restButton = new Rect(844, 103, 128, 34);
        Activity? hoveredTask = restButton.Contains(Event.current.mousePosition) ? Activity.Idle : (Activity?)null;
        if (Button(restButton, slot%4==3 ? "Camp" : "Set rest", planned == Activity.Idle))
        {
            ChooseActivity(Activity.Idle);
            return;
        }
        if (Button(new Rect(980, 103, 104, 34), "Cancel"))
        {
            if (choosingFallback) choosingFallback=false;
            else pickerSlot = -1;
            return;
        }

        Fill(new Rect(308, 170, 104, 31), Pine);
        Text(308, 170, 104, 31, "SPECIALIST", 13, Paper, true, TextAnchor.MiddleCenter);
        Fill(new Rect(417, 170, 310, 31), Gold);
        Text(427, 170, 137, 31, "WORK / SLOTS", 14, Ink, true);
        Text(567, 170, 65, 31, "PAY", 13, Ink, true, TextAnchor.MiddleRight);
        Text(634, 170, 82, 31, "STAT", 13, Ink, true, TextAnchor.MiddleRight);
        Fill(new Rect(732, 170, 352, 31), Practice);
        Text(742, 170, 133, 31, "TRAINING", 14, Ink, true);
        Text(878, 170, 111, 31, "SKILL", 13, Ink, true, TextAnchor.MiddleRight);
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
        Activity pick=hoveredTask ?? planned;
        var result=options[(int)pick];
        var next=f.After(result.Actual,slot%4==3,hero[Ability.Constitution].Modifier);
        string sponsor=Prototype.Pay(pick)>0 ? Prototype.Sponsor(pick)+"   /   " : "";
        string warning=choosingFallback ? "A fallback uses this subject only if the job is unavailable. Exhaustion always forces rest." :
            conflict>=0 && Prototype.Pay(pick)>0 ? $"One paid shift a day. {Times[conflict%4]} is already booked or worked." :
            slot%4==3 && result.Actual!=Activity.Idle ? "No sleep. Fatigue carries into tomorrow with extra strain." :
            pick==Activity.Idle ? (slot%4==3 ? "Sleep at camp to clear both kinds of fatigue." : "Rest recovers Body and Mind. Constitution improves physical recovery.") :
            $"Tired at {Prototype.Tired}   ·   Exhausted at {Prototype.Exhausted}   ·   Automatic rest at {Prototype.ForcedRest}   /   One paid shift a day";
        Text(310,585,770,22,warning,14,Gold,true);
        Text(310,609,770,22,$"{sponsor}{Outcome(result,slot)}   /   Body {f.Body} to {next.Body}    Mind {f.Mind} to {next.Mind}",15,Paper);
    }

    bool Choice(Hero hero, Activity task, Rect rect, Activity planned, bool specialist, ref Activity? hoveredTask)
    {
        bool training = Prototype.IsTraining(task);
        bool locked = !training && (choosingFallback || Game.WorkConflict(hero.Id, pickerSlot) >= 0);
        bool hover = !locked && rect.Contains(Event.current.mousePosition);
        if (hover) hoveredTask = task;
        bool current = task == (choosingFallback ? Game.Fallback(hero.Id,pickerSlot) : planned);
        // Keep the saved choice visible while another row is under the pointer.
        Color tone = training ? Practice : Gold;
        Color background = Color.Lerp(Paper, tone, specialist ? .54f : .18f);
        if (locked) Fill(rect, Rest);
        else if (Hit(rect, current ? Pine : hover ? tone : background))
        {
            ChooseActivity(task);
            return true;
        }
        var result=options[(int)task];
        var gains=Prototype.Preview(hero,task,result.Efficiency);
        bool diverted=result.Reason!=Change.None && !choosingFallback;
        string reward=locked ? "—" : diverted ? result.Reason==Change.NoOpening ? (result.TakenBy=="" ? "Closed" : "Full") : "—" :
            training ? $"{hero.SkillFor(task)}   +{gains.skill}" : Coins.Signed(result.Pay);
        string name=Prototype.Label(task);
        if (!training) name+=$"  ·  {Prototype.Openings(task,dates[pickerSlot]/4)}";
        Text(rect.x+8,rect.y,151,rect.height,name,name.Length>14 ? 13 : 15,current ? Paper : locked ? Fern : Ink,true);
        Text(rect.xMax-158,rect.y,65,rect.height,reward,14,current ? tone : Ink,true,TextAnchor.MiddleRight);
        Text(rect.xMax-86,rect.y,76,rect.height,diverted || locked ? "" : StatGain(hero,task,gains.progress),14,
            current ? Paper : Fern,specialist,TextAnchor.MiddleRight);
        return false;
    }
}
