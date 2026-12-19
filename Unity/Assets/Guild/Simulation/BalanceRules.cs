using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Guild.Simulation
{
    // The lab exports this same fixture to OpenAPI clients. No mutable global settings.
    public static partial class Prototype
    {
        public static readonly IReadOnlyList<(string Key,string Section,string Label,int Value,int Min,int Max)> Tuning =
            Array.AsReadOnly(new[] {
                ("cash","Economy","Opening copper",StartingCopper,0,2000),
                ("share","Economy","Worker share (%)",SharePercent,0,100),
                ("practice","Training","Attribute points / practice",PracticeGain,1,32),
                ("learning","Training","Skill gain (%)",100,25,400),
                ("winXp","Progression","Wall victory XP",ExperienceFor(Posting.BrokenWall,true),1,200),
                ("lossXp","Progression","Wall defeat XP",ExperienceFor(Posting.BrokenWall,false),0,150),
                ("enemy","Combat","Wall second mercenary level",MercenaryLevel(1),1,5),
                ("wall","Expeditions","Broken Wall bounty (c)",RewardFor(Posting.BrokenWall),0,500),
                ("patrol","Expeditions","Split Patrol bounty (c)",RewardFor(Posting.SplitPatrol),0,500),
                ("crossfire","Expeditions","Crossfire bounty (c)",RewardFor(Posting.Crossfire),0,500),
                ("ambition","Personality","Interest bonus (%)",AmbitionPercent,0,100),
                ("defeat","Personality","Morale after loss (change)",DefeatMorale,-4,0),
                ("turn","Time","Time per combat turn (ms)",TurnMs,500,4000)
            });
    }

    public sealed class BalanceRules
    {
        public static readonly BalanceRules Original = new BalanceRules(new Dictionary<string,int>());
        readonly Dictionary<string,int> values = new Dictionary<string,int>();
        public int this[string key] => values[key];
        public BalanceRules(IDictionary<string,int> overrides)
        {
            foreach (var option in Prototype.Tuning)
            {
                int n = overrides.TryGetValue(option.Key,out var v) ? v : option.Value;
                if (n < option.Min || n > option.Max) throw new ArgumentOutOfRangeException(option.Key);
                values.Add(option.Key,n);
            }
            if (overrides.Keys.Any(k=>!values.ContainsKey(k))) throw new ArgumentException("Unknown tuning key.");
        }

        // Compact versioned interchange for the Unity player and the campaign header.
        public string Encode() => "1|" + string.Join("|", Prototype.Tuning.Select(
            o=>o.Key+"="+values[o.Key].ToString(CultureInfo.InvariantCulture)));

        public static BalanceRules Decode(string text)
        {
            var parts=text.Trim().Split('|');
            if (parts[0]!="1" || parts.Length!=Prototype.Tuning.Count+1)
                throw new InvalidDataException("Unsupported balance profile.");
            var settings=new Dictionary<string,int>();
            foreach (var item in parts.Skip(1))
            {
                var pair=item.Split('=');
                if (pair.Length!=2) throw new InvalidDataException("Invalid balance profile.");
                settings.Add(pair[0],int.Parse(pair[1],CultureInfo.InvariantCulture));
            }
            return new BalanceRules(settings);
        }
    }

    public sealed partial class Hero
    {
        internal BalanceRules Rules = BalanceRules.Original;
    }

    public sealed partial class GuildWeek
    {
        public BalanceRules Rules { get; private set; } = BalanceRules.Original;
        // Replay a settled encounter under the rules in force at dispatch.
        BalanceRules tripRules = BalanceRules.Original;
        public int OpeningCopper { get; private set; } = Prototype.StartingCopper;

        public void Migrate(BalanceRules rules)
        {
            if (OnQuest || Phase==TripPhase.Pending)
                throw new InvalidOperationException("Wait for the company to return before migration.");
            Rules=rules ?? throw new ArgumentNullException(nameof(rules));
            foreach (var h in Heroes) h.Rules=Rules;
            Array.Clear(opponents,0,opponents.Length);
        }
    }
}
