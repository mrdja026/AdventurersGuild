using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    public GuildWeek Game { get; private set; } = new GuildWeek();
    private double fractionMs;
    // Watch is a slower feed into the same clock. Neither the path nor the
    // completion of a pose can advance, delay or settle a shift.
    const int WatchDivisor = 3;
    bool watch;
    float stepPreview;
    float TravelRate => watch ? 1f / WatchDivisor : Game.Speed;
    float FrameSeconds => Time.captureFramerate > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
    float MotionDelta => Game.Speed == 0 ? 0 : FrameSeconds * TravelRate;
    private string summary, comparison;
    private (int gold, int strength, int shields, string hire, int wages, int drills, int skill)? previous, openingWeek;

    private void Update()
    {
        if (Game.Speed == 0) return;
        // Carry fractional milliseconds so high refresh rates don't lose time.
        fractionMs += FrameSeconds * 1000.0 / (watch ? WatchDivisor : 1);
        int ms = (int)fractionMs;
        fractionMs -= ms;
        // Stop at the report when watching the trip. Leave the arrival block editable.
        if (recruiting && Game.BlocksUntilReturn > 0 &&
            Game.ElapsedMs + (long)ms * Game.Speed >= Game.BlocksUntilReturn * Prototype.BlockMs)
        {
            while (Game.BlocksUntilReturn > 0) NextBlock();
            return;
        }
        Game.Advance(ms);
        ReviewWeek();
    }

    public void ChangeSpeed(int speed)
    {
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
        recruiting = true;
        return true;
    }

    public bool Hire(string candidateId)
    {
        if (!Game.Hire(candidateId)) return false;
        ChangeSpeed(0);
        SelectHero(Game.Heroes.Count - 1);
        history = Vector2.zero;
        return true;
    }

    public void NextBlock()
    {
        ChangeSpeed(0);
        fractionMs = 0;
        Game.Step();
        ReviewWeek();
        stepPreview = 4.25f;
    }

    public void FinishWeek()
    {
        do NextBlock();
        while (Game.Block % GuildWeek.BlocksPerWeek != 0);
    }

    public void Restart()
    {
        if (openingWeek.HasValue) previous = openingWeek;
        openingWeek = null;
        comparison = summary = null;
        var fresh = new GuildWeek();
        foreach (var hero in fresh.Heroes)
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
                fresh.Assign(hero.Id, slot, Game.Plan(hero.Id, slot));
        Game = fresh;
        watch = false;
        stepPreview = 0;
        SelectHero(0);
        recruiter = null;
        history = Vector2.zero;
        fractionMs = 0;
    }

    // Only compare first weeks. Later weeks start with different heroes' balances.
    private void ReviewWeek()
    {
        if (Game.Block < GuildWeek.BlocksPerWeek || openingWeek.HasValue) return;
        int work = 0, practice = 0, missed = 0, gold = 0, strength = 0, shields = 0;
        string hire = null;
        int wages = 0, drills = 0, skill = 0;
        foreach (var entry in Game.Ledger)
        {
            if (entry.Block >= GuildWeek.BlocksPerWeek) break;
            if (entry.Missed) missed++;
            else if (entry.Gold > 0) work++;
            else if (entry.Skill > 0) practice++;
            gold += entry.Gold;
            if (entry.HeroId == Game.HiredId)
            {
                hire = entry.Name;
                if (entry.Gold > 0) wages += entry.Gold;
                drills += entry.Drills;
                skill += entry.Skill;
            }
            if (entry.HeroId != Prototype.FighterId) continue;
            strength += entry.Progress;
            shields += entry.Skill;
        }
        openingWeek = (gold, strength, shields, hire, wages, drills, skill);
        summary = $"Week 1    /    {gold:+0;-0;0} net gold     {work} paid     {practice} training     {missed} missed";
        if (previous.HasValue)
        {
            var last = previous.Value;
            if (hire != null && last.hire != null)
            {
                string pay = wages == last.wages ? "same pay" : $"{wages - last.wages:+0;-0;0} pay";
                comparison = $"Week 1   {hire} vs {last.hire}   /   {pay}, " +
                    $"{drills - last.drills:+0;-0;0} drills, {skill - last.skill:+0;-0;0} skill   /   Guild {gold - last.gold:+0;-0;0} gold";
                return;
            }
            comparison = $"Week 1 vs last run    /    Guild {gold - last.gold:+0;-0;0} gold     " +
                $"{Prototype.FighterName} {strength - last.strength:+0;-0;0} STR progress, {shields - last.shields:+0;-0;0} shield skill";
        }
        else comparison = "Use Replay plan to compare a different hire or a different Tuesday morning.";
    }
}
