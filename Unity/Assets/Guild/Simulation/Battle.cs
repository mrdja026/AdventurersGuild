using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public enum Stance { Balanced, Bold, Cautious }
    public enum Priority { Class, Weakest, Casters }
    public enum Retreat { HalfDown, LastStanding, Never }

    // Fixed integer sequence so the same posting plays identically on Mono and .NET.
    internal sealed class BattleDice
    {
        private uint state;
        internal BattleDice(int seed) => state = unchecked((uint)seed);
        internal int Roll(int sides)
        {
            unchecked
            {
                // SplitMix-style mixer. Use the high half of the scaled product.
                uint n = state += 0x9E3779B9u;
                n = (n ^ (n >> 16)) * 0x85EBCA6Bu;
                n = (n ^ (n >> 13)) * 0xC2B2AE35u;
                n ^= n >> 16;
                return 1 + (int)(((ulong)n * (uint)sides) >> 32);
            }
        }
    }

    public sealed class Combatant
    {
        public string Id { get; }
        public string Name { get; }
        public Role Role { get; }
        public int MaxHp { get; }
        public int Armor { get; }
        public int Initiative { get; }
        public int InitiativeDie { get; }
        public int Level { get; }
        public int Charges { get; }

        internal readonly int Modifier, AttackShift, Morale, Fatigue;
        internal readonly Perk[] Talents;
        internal readonly bool Bold, Watchful;
        internal bool Has(Perk perk) => Array.IndexOf(Talents,perk)>=0;
        internal static int Health(Hero hero) =>
            Math.Max(1, Prototype.Kit(hero.Role).Hp + hero[Ability.Constitution].Modifier);
        internal static int Defense(Hero hero) =>
            Prototype.Kit(hero.Role).Armor + hero[Ability.Dexterity].Modifier;

        internal Combatant(Hero hero, Stance stance, int initiativeDie, bool legacy = true)
        {
            Id = hero.Id;
            Name = hero.Name;
            Role = hero.Role;
            Level = hero.Level;
            Charges = hero.Charges;
            AttackShift = stance == Stance.Bold ? Prototype.StanceShift :
                stance == Stance.Cautious ? -Prototype.StanceShift : 0;
            Talents = legacy || hero.ownedPerks.Count==0 ? Array.Empty<Perk>() : hero.ownedPerks.ToArray();
            Bold = hero.Bold;
            Watchful = hero.Watchful;
            MaxHp = Health(hero) + (Has(Perk.IronHide) || Has(Perk.Endurance) || Has(Perk.Everlight)
                ? Prototype.PerkHealth : 0);
            Armor = Defense(hero) - AttackShift +
                (Has(Perk.HolyMantle) || Has(Perk.Evasion) || Has(Perk.ArcaneShell) || Has(Perk.LeafMail) ||
                    Has(Perk.Bulwark) || Has(Perk.BearHide)
                    ? Prototype.PerkArmor : 0);
            InitiativeDie = initiativeDie;
            Initiative = initiativeDie + hero[Ability.Dexterity].Modifier;
            var ability = Prototype.Kit(Role).Ability;
            Modifier = hero[ability].Modifier;
            Morale = legacy ? (hero[Ability.Charisma].Modifier > 0 ? Prototype.RallyBonus : 0) : Battle.Morale(hero);
            int load = Mental ? hero.Fatigue.Mind : hero.Fatigue.Body;
            Fatigue = load >= Prototype.Exhausted ? -Prototype.ExhaustedPenalty :
                load >= Prototype.Tired ? -Prototype.TiredPenalty : 0;
        }

        internal bool Mental => Role == Role.Wizard || Role == Role.Cleric;
    }

    public sealed partial class BattleTurn
    {
        public int Actor { get; }
        public int Target { get; }
        public int Round { get; }
        public string Action { get; }
        public Ability Ability { get; }
        public int Die { get; }
        public int Modifier { get; }
        public int Proficiency { get; }
        public int Morale { get; }
        public int Fatigue { get; }
        public int StanceBonus { get; }
        public int Total { get; }
        public int Armor { get; }
        public bool Hit { get; }
        public bool Critical { get; }
        public bool Healing { get; }
        public int Amount { get; }
        public int Remaining { get; }
        public string Breakdown { get; }

        static string Sign(int n) => n >= 0 ? "+" + n : n.ToString();

        internal BattleTurn(int round, int actor, int target, Combatant[] units, int hp,
            bool healing, bool rallied, int advantage, bool guarded, BattleDice dice,
            int defenseBonus = 0, int power = 0, bool firstAid = false, bool brace = false)
        {
            Actor = actor;
            Target = target;
            Round = round;
            var source = units[actor];
            var kit = Prototype.Kit(source.Role);
            Action = healing ? "Heal" : kit.Action;
            Ability = kit.Ability;
            Healing = healing;
            if (brace || firstAid)
            {
                Hit = true;
                Amount = firstAid ? Math.Min(units[target].MaxHp, Prototype.FirstAidHp + power) : 0;
                Remaining = hp + Amount;
                Breakdown = firstAid ? $"First aid  +{Amount} HP" : $"Brace  +{Prototype.BraceAc} AC until next turn";
                return;
            }
            Modifier = source.Modifier;
            Fatigue = source.Fatigue;
            string fatigue = Fatigue == 0 ? "" : Fatigue + (source.Mental ? " Mind" : " Body");
            string stat = Sign(Modifier) + " " + Prototype.StatLabel(Ability);
            if (healing)
            {
                // Divine healing is a limited resource and does not roll against armor.
                int roll = dice.Roll(Prototype.HealingDie);
                Hit = true;
                Total = Math.Max(1, roll + Modifier + Fatigue + power);
                Amount = Math.Min(units[target].MaxHp - hp, Total);
                Remaining = hp + Amount;
                string bonus = power > 0 ? Sign(power) : "";
                Breakdown = $"d{Prototype.HealingDie}({roll}){stat}{fatigue}{bonus} = {Total}  ·  +{Amount} HP";
                return;
            }

            Armor = units[target].Armor + defenseBonus;
            Proficiency = Prototype.ProficiencyAt(source.Level);
            Morale = rallied ? source.Morale : 0;
            StanceBonus = source.AttackShift;
            int first = dice.Roll(20);
            Die = first;
            string rollText = first.ToString();
            if (advantage != 0)
            {
                int second = dice.Roll(20);
                Die = advantage > 0 ? Math.Max(first, second) : Math.Min(first, second);
                rollText = (advantage > 0 ? "Adv " : "Dis ") + first + "/" + second;
            }
            Total = Die + Modifier + Proficiency + Morale + Fatigue + StanceBonus;
            Critical = Die == 20;
            Hit = Critical || (Die != 1 && Total >= Armor);
            string morale = Morale == 0 ? "" : Sign(Morale) + " morale";
            string stance = StanceBonus == 0 ? "" : Sign(StanceBonus) + (StanceBonus > 0 ? " Bold" : " Caut");
            string defense = guarded ? "guard AC" : "AC";
            Breakdown = $"{rollText} {stat} +{Proficiency} prof{morale}{fatigue}{stance} = {Total} vs {defense} {Armor}";
            if (Hit)
            {
                int damage = dice.Roll(kit.Die);
                int extra = Critical ? dice.Roll(kit.Die) : 0;
                Amount = Math.Min(hp, Math.Max(1, damage + extra + Modifier + power));
                string damageDice = Critical ? $"2d{kit.Die}({damage},{extra})" : $"d{kit.Die}({damage})";
                Breakdown += $"  {damageDice}{Sign(Modifier)}" + (power > 0 ? Sign(power) : "");
            }
            Remaining = hp - Amount;
        }
    }

    // Resolve once from a departure snapshot. Reading a turn or looking up a
    // past hit point value does not consume any dice or change the party.
    public sealed partial class Battle
    {
        public IReadOnlyList<Combatant> Units { get; }
        public IReadOnlyList<BattleTurn> Turns { get; }
        public IReadOnlyList<int> InitiativeOrder { get; }
        public bool Victory { get; }
        public bool Withdrew { get; }

        private Battle(Combatant[] units, List<BattleTurn> turns, int[] order, bool victory, bool withdrew)
        {
            InitiativeOrder = Array.AsReadOnly(order);
            Units = Array.AsReadOnly(units);
            Turns = turns.AsReadOnly();
            Victory = victory;
            Withdrew = withdrew;
        }

        public int Hp(int index, int completedTurns)
        {
            for (int i = Math.Min(completedTurns, Turns.Count) - 1; i >= 0; i--)
                if (Turns[i].Target == index) return Turns[i].Remaining;
            return Units[index].MaxHp;
        }

        public static int Morale(Hero h) => h.MoraleBonus;

        static int Power(Hero h)
        {
            var kit = Prototype.Kit(h.Role);
            return Combatant.Health(h) + Combatant.Defense(h) - 10 + kit.Die / 2 + h[kit.Ability].Modifier;
        }

        static readonly string[] Names = { "Lord Pea", "Gnasher", "Sir Burp", "Wizbang", "Duke Mud",
            "Muffinax", "Hexley", "Ogretta", "Orcward", "Fizzle" };

        public static Hero[] Mercenaries(int seed)
        {
            var dice = new BattleDice(seed);
            var roster = Prototype.Roster();
            int budget = 0;
            for (int i = 0; i < 4; i++) budget += Power(roster[i]);
            int size = dice.Roll(Prototype.PartySizeDie);
            int count = size == 1 ? 3 : size == Prototype.PartySizeDie ? 5 : 4;
            // Favor comparable groups by composition alone. Never change an
            // individual's stats to make a small or large group fit the budget.
            var candidates = new Hero[count];
            var best = new Hero[count];
            int closest = int.MaxValue;
            for (int draw = 0; draw < Prototype.MercenaryDraws; draw++)
            {
                int power = 0;
                for (int i = 0; i < count; i++)
                {
                    candidates[i] = roster[dice.Roll(roster.Length) - 1];
                    power += Power(candidates[i]);
                }
                int diff = Math.Abs(power - budget);
                if (diff >= closest) continue;
                Array.Copy(candidates, best, count);
                closest = diff;
                if (diff * 100 <= budget * Prototype.BudgetTolerance) break;
            }
            var names = new List<string>(Names);
            var scores = new int[6];
            for (int i = 0; i < count; i++)
            {
                int name = dice.Roll(names.Count) - 1;
                for (int a = 0; a < scores.Length; a++) scores[a] = best[i][(Ability)a].Score;
                best[i] = new Hero("merc" + i, names[name], best[i].Role, scores);
                names.RemoveAt(name);
            }
            return best;
        }

        public static Battle Resolve(Hero[] party, Priority[] priorities, Stance stance, Retreat retreat, int seed)
        {
            if (party == null || party.Length != 4 || priorities == null || priorities.Length != party.Length)
                throw new ArgumentException("Expected four heroes and their priorities.");
            var mercs = Mercenaries(seed);
            var units = new Combatant[party.Length + mercs.Length];
            var hp = new int[units.Length];
            var order = new int[units.Length];
            var heals = new int[units.Length];
            var frost = new bool[units.Length];
            var guardRound = new int[units.Length];
            // Separate stream from the posting. Scouting a class cannot predict its initiative.
            var dice = new BattleDice(seed ^ 0x57B14831);
            for (int i = 0; i < units.Length; i++)
            {
                bool allied = i < party.Length;
                Hero h = allied ? party[i] : mercs[i - party.Length];
                units[i] = new Combatant(h, allied ? stance : Stance.Balanced, dice.Roll(20));
                hp[i] = units[i].MaxHp;
                order[i] = i;
            }
            // Resolve ties by Dexterity and then stable slot. Fallen units skip their turn.
            Array.Sort(order, (a, b) =>
            {
                int diff = units[b].Initiative - units[a].Initiative;
                if (diff != 0) return diff;
                diff = units[a].InitiativeDie - units[b].InitiativeDie;
                return diff != 0 ? diff : a - b;
            });

            int friends = party.Length, enemies = mercs.Length;
            var turns = new List<BattleTurn>();
            bool Wounded(int i) => hp[i] * 2 <= units[i].MaxHp;

            // Compare fractions for healing. Attack orders use absolute hit points.
            int Patient(bool allied)
            {
                int patient = -1;
                for (int i = 0; i < units.Length; i++)
                {
                    if ((i < party.Length) != allied || hp[i] == 0 || !Wounded(i)) continue;
                    if (patient < 0 || hp[i] * units[patient].MaxHp < hp[patient] * units[i].MaxHp)
                        patient = i;
                }
                return patient;
            }

            int ChooseTarget(bool allied, Role role, Priority priority)
            {
                bool casters = priority == Priority.Casters ||
                    (priority == Priority.Class && (role == Role.Rogue || role == Role.Ranger));
                bool front = priority == Priority.Class && (role == Role.Fighter || role == Role.Barbarian);
                bool Preferred(int i) => casters ? units[i].Mental :
                    front && (units[i].Role == Role.Fighter || units[i].Role == Role.Barbarian);
                int target = -1;
                for (int i = 0; i < units.Length; i++)
                {
                    if ((i < party.Length) == allied || hp[i] == 0) continue;
                    if (target < 0 || (Preferred(i) != Preferred(target) ? Preferred(i) : hp[i] < hp[target]))
                        target = i;
                }
                return target;
            }

            for (int round = 1; round <= Prototype.RoundLimit; round++)
            {
                foreach (int actor in order)
                {
                    if (hp[actor] == 0) continue;
                    bool allied = actor < party.Length;
                    var role = units[actor].Role;
                    bool rallied = allied ? friends * 2 > party.Length : enemies * 2 > mercs.Length;
                    int target = role == Role.Cleric && heals[actor] < Prototype.HealingCharges ?
                        Patient(allied) : -1;
                    bool healing = target >= 0;
                    bool guarded = false;
                    int advantage = 0;
                    if (healing) heals[actor]++;
                    else
                    {
                        target = ChooseTarget(allied, role, allied ? priorities[actor] : Priority.Class);
                        // A healthy Fighter can shield one wounded companion per round.
                        if (Wounded(target))
                        {
                            for (int i = 0; i < units.Length; i++)
                            {
                                if ((i < party.Length) == allied || units[i].Role != Role.Fighter ||
                                    Wounded(i) || guardRound[i] == round) continue;
                                guardRound[i] = round;
                                guarded = true;
                                target = i;
                                break;
                            }
                        }
                        // Ambush against weakened targets, or rage when wounded.
                        // A wizard's frost cancels an edge or hinders the next attack.
                        if ((role == Role.Rogue && Wounded(target)) ||
                            (role == Role.Barbarian && Wounded(actor))) advantage++;
                        if (frost[actor]) advantage--;
                        frost[actor] = false;
                    }
                    var turn = new BattleTurn(round, actor, target, units, hp[target], healing, rallied,
                        advantage, guarded, dice);
                    turns.Add(turn);
                    hp[target] = turn.Remaining;
                    if (role == Role.Wizard && turn.Hit) frost[target] = true;
                    if (hp[target] != 0) continue;
                    if (allied) enemies--;
                    else friends--;
                    if (enemies == 0 || friends == 0) return new Battle(units, turns, order, enemies == 0, false);
                    if ((retreat == Retreat.HalfDown && friends * 2 <= party.Length) ||
                        (retreat == Retreat.LastStanding && friends == 1))
                        return new Battle(units, turns, order, false, true);
                }
            }
            // A stalemate fails the objective. It is distinct from a policy retreat.
            return new Battle(units, turns, order, false, false);
        }
    }
}
