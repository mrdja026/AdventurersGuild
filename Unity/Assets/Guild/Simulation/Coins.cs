using System;

namespace Guild.Simulation
{
    // Single copper balance. Denominations are only a way of displaying it.
    public static class Coins
    {
        public static string Signed(int copper) => (copper > 0 ? "+" : "") + Format(copper);
        public static string Format(int copper)
        {
            long value = Math.Abs((long)copper);
            long g = value / Prototype.CopperPerGold;
            long s = value % Prototype.CopperPerGold / Prototype.CopperPerSilver;
            long c = value % Prototype.CopperPerSilver;
            string text = g > 0 ? g + "g" : "";
            if (s > 0) text += (text.Length > 0 ? " " : "") + s + "s";
            if (c > 0 || value == 0) text += (text.Length > 0 ? " " : "") + c + "c";
            return (copper < 0 ? "-" : "") + text;
        }
    }
}
