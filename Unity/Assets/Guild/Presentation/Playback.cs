using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    public GuildWeek Game { get; private set; } = new GuildWeek();
    private double fractionMs;
    private string summary, comparison;
    private (int gold, int strength, int shields)? previous, openingWeek;

    private void Update()
    {
        if (Game.Speed == 0) return;
        // Carry fractional milliseconds so high refresh rates don't lose time.
        fractionMs += Time.unscaledDeltaTime * 1000.0;
        int ms = (int)fractionMs;
        fractionMs -= ms;
        Game.Advance(ms);
        ReviewWeek();
    }

    public void ChangeSpeed(int speed) => Game.Speed = speed;

    public void NextBlock()
    {
        ChangeSpeed(0);
        fractionMs = 0;
        Game.Step();
        ReviewWeek();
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
        foreach (var hero in Game.Heroes)
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
                fresh.Assign(hero.Role, slot, Game.Plan(hero.Role, slot));
        Game = fresh;
        fractionMs = 0;
    }

    // Only compare first weeks. Later weeks start with different heroes' balances.
    private void ReviewWeek()
    {
        if (Game.Block < GuildWeek.BlocksPerWeek || openingWeek.HasValue) return;
        int work = 0, practice = 0, missed = 0, gold = 0, strength = 0, shields = 0;
        foreach (var entry in Game.Ledger)
        {
            if (entry.Block >= GuildWeek.BlocksPerWeek) break;
            if (entry.Missed) missed++;
            else if (entry.Gold > 0) work++;
            else if (entry.Skill > 0) practice++;
            gold += entry.Gold;
            if (entry.Role != Role.Fighter) continue;
            strength += entry.Progress;
            shields += entry.Skill;
        }
        openingWeek = (gold, strength, shields);
        summary = $"Week 1    /    +{gold} gold     {work} paid     {practice} training     {missed} missed";
        if (previous.HasValue)
        {
            var last = previous.Value;
            comparison = $"Week 1 vs last run    /    {gold - last.gold:+0;-0;0} gold, " +
                $"{strength - last.strength:+0;-0;0} STR progress, {shields - last.shields:+0;-0;0} shield skill";
        }
        else comparison = "Try Replay plan, change Tuesday morning, then Finish week to compare.";
    }
}
