using System.Collections.Generic;

namespace Guild.Simulation
{
    public sealed partial class Hero
    {
        internal readonly HashSet<Activity> Tools = new HashSet<Activity>();
        public bool Equipped(Activity subject) => Tools.Contains(subject);
        public int ToolBonus(Activity subject) => Equipped(subject) ? Prototype.ToolGain : 0;
    }

    public sealed partial class Entry
    {
        public Activity PurchaseSubject { get; internal set; }
    }

    public sealed partial class GuildWeek
    {
        public int Spendable => System.Math.Max(0, Copper - Arrears - Tonight);

        public bool BuyTool(string heroId, Activity subject)
        {
            var hero = ScheduleFor(heroId).Hero;
            int price = Prototype.ToolPrice(subject);
            if (price <= 0 || price > Spendable || !hero.Tools.Add(subject)) return false;
            Copper -= price;
            ledger.Add(new Entry(Block,hero,Activity.Purchase,false,-price,0,0,0,0) { PurchaseSubject = subject });
            return true;
        }
    }

    public static partial class Prototype
    {
        public const int ToolGain = 1;
        public static int ToolPrice(Activity subject) => subject switch
        {
            Activity.Shields or Activity.HeavyAxe or Activity.Warding => 25,
            Activity.Persuasion or Activity.Tracking or Activity.Calligraphy => 12,
            _ => IsTraining(subject) ? 18 : 0
        };
    }
}
