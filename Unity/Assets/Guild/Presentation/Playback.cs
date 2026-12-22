using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    public GuildWeek Game { get; private set; } = new GuildWeek();
    private double fractionMs;
    // Watch is a slower feed into the same clock. Neither the path nor the
    // completion of a pose can advance, delay or settle a shift.
    const int WatchDivisor = 3;
    bool watch, playerPaused;
    float stepPreview;
    float TravelRate => watch ? 1f / WatchDivisor : Game.Speed;
    float FrameSeconds => Time.captureFramerate > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
    float MotionDelta => Game.Speed == 0 || Editing ? 0 : FrameSeconds * TravelRate;
    private string summary, comparison;
    private (int copper, int progress, int skills, string hire, int wages, int drills, int hireSkill)? previous, openingWeek;

    private void Update()
    {
        if (MenuInput() || Editing || Game.Speed == 0) return;
        // Carry fractional milliseconds so high refresh rates don't lose time.
        fractionMs += FrameSeconds * 1000.0 / (watch ? WatchDivisor : 1);
        int ms = (int)fractionMs;
        fractionMs -= ms;
        if (Game.Camping && Game.ElapsedMs + (long)ms * Game.Speed >= Prototype.BlockMs)
        {
            NextBlock();
            return;
        }
        // Stop at the report when watching the trip. Leave the arrival block editable.
        if (!Game.Camping && !InCourtyard && chapter == Chapter.Recruit && Game.BlocksUntilReturn > 0 &&
            Game.ElapsedMs + (long)ms * Game.Speed >= Game.BlocksUntilReturn * Prototype.BlockMs)
        {
            while (Game.BlocksUntilReturn > 0) NextBlock();
            return;
        }
        int day=Game.Block/4;
        bool away=Game.OnQuest;
        Game.Advance(ms);
        if (Game.Block/4!=day || away!=Game.OnQuest) Autosave();
        ReviewWeek();
    }

    // A stopped clock after loading, hiring or stepping is not a pause request.
    void ChooseSpeed(int speed)
    {
        ChangeSpeed(speed);
        playerPaused = speed == 0;
    }

    public void ChangeSpeed(int speed)
    {
        playerPaused = false;
        Game.Speed = speed;
        if (speed > 0) watch = false;
        stepPreview = 0;
    }

    void Watch()
    {
        ChangeSpeed(1);
        watch = true;
    }

    public bool SendScout(string recruiterName)
    {
        if (!Game.SendScout(recruiterName)) return false;
        Go(Chapter.Recruit);
        Autosave();
        return true;
    }

    public bool Hire(string candidateId)
    {
        if (!Game.Hire(candidateId)) return false;
        ChangeSpeed(0);
        PickMember(Game.Heroes.Count - 1);
        bookSlot = Game.Block % GuildWeek.BlocksPerWeek;
        Go(Chapter.Heroes);
        Autosave();
        history = Vector2.zero;
        return true;
    }

    public void NextBlock()
    {
        ChangeSpeed(0);
        fractionMs = 0;
        bool camp = Game.Camping;
        bool away=Game.OnQuest;
        Game.Step();
        ReviewWeek();
        stepPreview = 4.25f;
        if (Game.Block%4==0 || away!=Game.OnQuest) Autosave();
        if (camp)
        {
            // The report pauses LateUpdate, but the yard remains visible behind it.
            // Refresh the scene at dawn so departing heroes do not stay in place.
            world.Tick(Game,selected,0,0);
            TurnTo(Leaf.Morning);
        }
    }

    public void FinishWeek()
    {
        if (Game.Camping) { NextBlock(); return; }
        do NextBlock();
        while (Game.Block % GuildWeek.BlocksPerWeek != 0);
    }

    public void Restart()
    {
        if (openingWeek.HasValue) previous = openingWeek;
        openingWeek = null;
        comparison = summary = null;
        int seed=System.Guid.NewGuid().GetHashCode();
        var fresh = DevActive ? GuildWeek.DevRoster(DevPreset.Standard,seed) :
            Game.StandardStart ? GuildWeek.NewCampaign(seed,Game.Rules) : new GuildWeek(seed);
        // Clear seeded jobs before copying a plan with a different shift on the same day.
        foreach (var hero in fresh.Heroes)
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
                fresh.Assign(hero.Id, slot, Activity.Idle);
        foreach (var hero in fresh.Heroes)
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
            {
                fresh.Assign(hero.Id, slot, Game.Plan(hero.Id, slot));
                fresh.SetFallback(hero.Id, slot, Game.Fallback(hero.Id, slot));
            }
        Game = fresh;
        Autosave();
        watch = false;
        stepPreview = 0;
        PickMember(0);
        bookSlot = 0;
        Go(Chapter.Roster);
        recruiter = null;
        history = Vector2.zero;
        fractionMs = 0;
    }

    // Only compare first weeks. Later weeks start with different heroes' balances.
    private void ReviewWeek()
    {
        if (Game.Block < GuildWeek.BlocksPerWeek || openingWeek.HasValue) return;
        int work = 0, practice = 0, missed = 0, copper = 0, progress = 0, skills = 0;
        string hire = null;
        int wages = 0, drills = 0, skill = 0;
        foreach (var entry in Game.Ledger)
        {
            if (entry.Block >= GuildWeek.BlocksPerWeek) break;
            if (entry.Missed) missed++;
            else if (entry.Copper > 0 && entry.Activity!=Activity.Expedition) work++;
            else if (entry.Skill > 0) practice++;
            copper += entry.Copper;
            if (Game.HiredId != null && entry.HeroId == Game.HiredId)
            {
                hire = entry.Name;
                if (entry.Copper > 0) wages += entry.Copper;
                drills += entry.Drills;
                skill += entry.Skill;
            }
            progress += entry.Progress;
            skills += entry.Skill;
        }
        openingWeek = (copper, progress, skills, hire, wages, drills, skill);
        summary = $"Week 1    /    {Coins.Signed(copper)} net     {work} paid     {practice} training     {missed} missed";
        if (previous.HasValue)
        {
            var last = previous.Value;
            if (hire != null && last.hire != null)
            {
                string pay = wages == last.wages ? "same pay" : $"{Coins.Signed(wages-last.wages)} pay";
                comparison = $"Week 1   {hire} vs {last.hire}   /   {pay}, " +
                    $"{drills - last.drills:+0;-0;0} drills, {skill - last.hireSkill:+0;-0;0} skill   /   Guild {Coins.Signed(copper-last.copper)}";
                return;
            }
            comparison = $"Week 1 vs last run    /    Guild {Coins.Signed(copper-last.copper)}     " +
                $"{progress - last.progress:+0;-0;0} stat progress, {skills - last.skills:+0;-0;0} total skill";
        }
        else comparison = "Use Replay plan to compare a different hire or try a new training schedule.";
    }
}
