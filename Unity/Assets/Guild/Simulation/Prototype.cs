namespace Guild.Simulation
{
    // G14: illustrative content and tuning only. No answers to GDD section 16.
    public static class Prototype
    {
        public const int BlockMs = 4000, StartingGold = 30, TimberPay = 12, ClinicPay = 8;
        public const int ThresholdFactor = 10, WorkGain = 2, GateGain = 6;
        public const int Drills = 8, SkillPerDrill = 2;
        public const int ChoiceBlock = 4, GateBlock = 5;
        public const string FighterName = "Milos", ClericName = "Iva";

        internal static Hero[] Roster()
        {
            var fighter = new Hero(FighterName, Role.Fighter, 15, 12, 14, 9, 10, 11);
            fighter[Ability.Strength].Gain(135);
            return new[] {
                fighter,
                new Hero(ClericName, Role.Cleric, 10, 11, 13, 12, 15, 14),
                new Hero("Vuk", Role.Rogue, 11, 16, 12, 13, 10, 12),
                new Hero("Mira", Role.Wizard, 8, 13, 11, 16, 14, 10),
                new Hero("Tara", Role.Ranger, 12, 15, 13, 11, 14, 9),
                new Hero("Bora", Role.Barbarian, 16, 12, 15, 9, 11, 10)
            };
        }

        internal static void Seed(GuildWeek guild)
        {
            guild.Assign(Role.Fighter, 0, Activity.Timber);
            guild.Assign(Role.Cleric, 0, Activity.Clinic);
            guild.Assign(Role.Fighter, 1, Activity.Shields);
            guild.Assign(Role.Cleric, 1, Activity.Restoration);
            guild.Assign(Role.Fighter, ChoiceBlock, Activity.Timber);
            guild.Assign(Role.Fighter, GateBlock, Activity.Timber);
            guild.Assign(Role.Cleric, 6, Activity.Clinic);
            guild.Assign(Role.Fighter, 8, Activity.Shields);
            guild.Assign(Role.Cleric, 13, Activity.Restoration);
            guild.Assign(Role.Fighter, 16, Activity.Timber);
            guild.Assign(Role.Cleric, 20, Activity.Clinic);
            guild.Assign(Role.Fighter, 25, Activity.Shields);
        }

        public static string Label(Activity a) => a switch
        {
            Activity.Idle => "Rest",
            Activity.Restoration => "Healing",
            _ => a.ToString()
        };
    }
}
