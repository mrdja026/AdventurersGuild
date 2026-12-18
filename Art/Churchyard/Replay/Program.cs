using Guild.Simulation;
using System.Text.Json;

// Run from the repository root with dotnet run --project Art/Churchyard/Replay.
// This opening round gives every starter full movement and needs no downed poses.
const int seed = 79;
var party = new GuildWeek().Heroes.Take(4).ToArray();
var battle = Battle.Resolve(party, new Priority[4], Stance.Balanced, Retreat.LastStanding,
    seed, Posting.Crossfire, Formation.ProtectCasters);
var round = battle.Turns.TakeWhile(t => t.Round == 1).ToArray();
var participants = Enumerable.Range(0, battle.Units.Count);
if (round.Length != 9 || !round.Select(t => t.Actor).Order().SequenceEqual(participants) ||
    Enumerable.Range(1, round.Length).Any(n => participants.Any(i => battle.Hp(i, n) <= 0)))
    throw new InvalidOperationException("Review the churchyard choreography after changes to combat.");

var units = battle.Units.Select((u, i) => new
{
    name = u.Name, role = u.Role.ToString(), start = Cell(battle.Position(i, 0))
});
var turns = round.Select(t => new
{
    actor = t.Actor, target = t.Target, path = t.Path.Select(Cell), action = t.Action
});
var json = JsonSerializer.Serialize(new { seed, units, turns });
File.WriteAllText("Unity/Logs/Churchyard/Replay/moves.json", json);
var actions = round.Select((t, i) => new
{
    actor = t.Actor, target = t.Target, action = t.Action, brace = t.MovementOnly,
    hit = t.Hit, heal = t.Healing, critical = t.Critical, amount = t.Amount,
    before = battle.Hp(t.Target, i), after = battle.Hp(t.Target, i+1),
    max = battle.Units[t.Target].MaxHp, text = t.Breakdown
});
var combat = JsonSerializer.Serialize(new { seed, units, turns, actions });
File.WriteAllText("Unity/Logs/Churchyard/Replay/round.json", combat);
Console.WriteLine(combat);

static int[] Cell(Hex h) => new[] {h.Q, h.R};
