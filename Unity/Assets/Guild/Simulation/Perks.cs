using System;
using System.Collections.Generic;
using System.Linq;

namespace Guild.Simulation
{
    // Persist the pick, not the position it occupied on the page.
    public enum Perk
    {
        IronHide, Sentinel, ShieldSpike, LastStand, Swordplay,
        SunBrand, Mercy, Restoration, HolyMantle, Shelter,
        Backstab, Evasion, QuickKnife, LastWord, NightBlade,
        ArcaneShell, DeepFreeze, ColdSnap, Frostbite, LongWinter,
        Farsight, Broadhead, LeafMail, Quarry, FieldDressing,
        Endurance, Fury, Cleave, SkullSplit, GreatSwing,
        Bulwark, Everlight, OpeningCut, Shatter, QuickDraw, BearHide
    }

    public static partial class Prototype
    {
        // G79–82, G87. The third pick opens the extended pool.
        internal const int EarlierPicks=2;
        internal const int PerkChoices=3, PerkHealth=3, PerkArmor=1, PerkWard=1;
        internal const int PerkPower=1, SituationalPower=2, RescuePower=3, FarShot=4;
        internal static readonly (Role role,string name,string description)[] PerkBook =
        {
            (Role.Fighter,"Iron hide",$"+{PerkHealth} maximum HP."),
            (Role.Fighter,"Sentinel",$"+{PerkWard} AC to guards from shield powers."),
            (Role.Fighter,"Shield spike",$"+{PerkPower} damage with shield powers."),
            (Role.Fighter,"Last stand",$"+{SituationalPower} damage at half HP or less."),
            (Role.Fighter,"Swordplay",$"+{SituationalPower} damage with basic sword strikes."),
            (Role.Cleric,"Sun brand",$"+{SituationalPower} damage with Sun bolt."),
            (Role.Cleric,"Mercy",$"+{RescuePower} HP when rescuing a fallen ally."),
            (Role.Cleric,"Restoration",$"+{PerkPower} HP from healing spells."),
            (Role.Cleric,"Holy mantle",$"+{PerkArmor} armor class."),
            (Role.Cleric,"Shelter",$"+{PerkWard} AC to wards from healing spells."),
            (Role.Rogue,"Backstab",$"+{SituationalPower} damage when flanking."),
            (Role.Rogue,"Evasion",$"+{PerkArmor} armor class."),
            (Role.Rogue,"Quick knife",$"+{SituationalPower} damage with basic dagger strikes."),
            (Role.Rogue,"Last word",$"+{SituationalPower} damage to foes at half HP or less."),
            (Role.Rogue,"Night blade",$"+{PerkPower} damage with charged attacks."),
            (Role.Wizard,"Arcane shell",$"+{PerkArmor} armor class."),
            (Role.Wizard,"Deep freeze",$"+{PerkPower} damage with charged spells."),
            (Role.Wizard,"Cold snap",$"+{SituationalPower} damage with Frost bolt."),
            (Role.Wizard,"Frostbite",$"+{SituationalPower} damage against adjacent foes."),
            (Role.Wizard,"Long winter",$"+{SituationalPower} damage at {FarShot} or more hexes."),
            (Role.Ranger,"Farsight",$"+{SituationalPower} damage at {FarShot} or more hexes."),
            (Role.Ranger,"Broadhead",$"+{PerkPower} damage with charged shots."),
            (Role.Ranger,"Leaf mail",$"+{PerkArmor} armor class."),
            (Role.Ranger,"Quarry",$"+{SituationalPower} damage to foes at half HP or less."),
            (Role.Ranger,"Field dressing",$"+{RescuePower} HP when rescuing a fallen ally."),
            (Role.Barbarian,"Endurance",$"+{PerkHealth} maximum HP."),
            (Role.Barbarian,"Fury",$"+{SituationalPower} damage at half HP or less."),
            (Role.Barbarian,"Cleave",$"+{SituationalPower} damage to foes above half HP."),
            (Role.Barbarian,"Skull split",$"+{PerkPower} damage with charged attacks."),
            (Role.Barbarian,"Great swing",$"+{SituationalPower} damage with basic axe strikes."),
            (Role.Fighter,"Bulwark",$"+{PerkArmor} armor class."),
            (Role.Cleric,"Everlight",$"+{PerkHealth} maximum HP."),
            (Role.Rogue,"Opening cut",$"+{SituationalPower} damage to foes above half HP."),
            (Role.Wizard,"Shatter",$"+{SituationalPower} damage to foes at half HP or less."),
            (Role.Ranger,"Quick draw",$"+{SituationalPower} damage with basic bow shots."),
            (Role.Barbarian,"Bear hide",$"+{PerkArmor} armor class.")
        };
    }

    public static class Perks
    {
        public static Role Class(Perk perk) => Prototype.PerkBook[(int)perk].role;
        public static string Name(Perk perk) => Prototype.PerkBook[(int)perk].name;
        public static string Description(Perk perk) => Prototype.PerkBook[(int)perk].description;

        // A separate stream per campaign, hero and pick. Viewing, delaying or
        // reloading a choice cannot consume dice or affect anyone else's offer.
        internal static Perk[] Draw(Hero hero,int seed)
        {
            if (hero.ownedPerks.Count>=hero.Level-1) return Array.Empty<Perk>();
            foreach (char c in hero.Id) seed=unchecked((seed^c)*16777619);
            var dice=new BattleDice(seed^hero.ownedPerks.Count);
            var pool=new List<Perk>();
            // Key off the number chosen, even with several levels pending.
            // The first two draws must match the original v5 saves exactly.
            int end=hero.ownedPerks.Count<Prototype.EarlierPicks ? (int)Perk.Bulwark : Prototype.PerkBook.Length;
            for (int i=0;i<end;i++)
                if (Class((Perk)i)==hero.Role && !hero.ownedPerks.Contains((Perk)i)) pool.Add((Perk)i);
            var offers=new Perk[Prototype.PerkChoices];
            for (int i=0;i<offers.Length;i++)
            {
                int index=dice.Roll(pool.Count)-1;
                offers[i]=pool[index];
                pool.RemoveAt(index);
            }
            return offers;
        }

        internal static int Power(Perk perk, bool healing, bool rescue, bool charged,
            bool flank, int range, bool wounded, bool targetWounded)
        {
            if (healing)
            {
                if (rescue && (perk==Perk.Mercy || perk==Perk.FieldDressing)) return Prototype.RescuePower;
                return charged && perk==Perk.Restoration ? Prototype.PerkPower : 0;
            }
            switch (perk)
            {
                case Perk.ShieldSpike: case Perk.NightBlade: case Perk.DeepFreeze:
                case Perk.Broadhead: case Perk.SkullSplit:
                    return charged ? Prototype.PerkPower : 0;
                case Perk.Swordplay: case Perk.SunBrand: case Perk.QuickKnife:
                case Perk.ColdSnap: case Perk.GreatSwing: case Perk.QuickDraw:
                    return charged ? 0 : Prototype.SituationalPower;
                case Perk.Fury: case Perk.LastStand: return wounded ? Prototype.SituationalPower : 0;
                case Perk.LastWord: case Perk.Quarry: case Perk.Shatter: return targetWounded ? Prototype.SituationalPower : 0;
                case Perk.Cleave: case Perk.OpeningCut: return targetWounded ? 0 : Prototype.SituationalPower;
                case Perk.Farsight: case Perk.LongWinter: return range>=Prototype.FarShot ? Prototype.SituationalPower : 0;
                case Perk.Frostbite: return range==1 ? Prototype.SituationalPower : 0;
                case Perk.Backstab: return flank ? Prototype.SituationalPower : 0;
                default: return 0;
            }
        }
    }

    public sealed partial class Hero
    {
        internal readonly List<Perk> ownedPerks=new List<Perk>();
        public IReadOnlyList<Perk> Perks => ownedPerks.AsReadOnly();
    }

    public sealed partial class GuildWeek
    {
        internal int perkSeed;

        public IReadOnlyList<Perk> PerkOffers(string id) =>
            id!=null && schedules.TryGetValue(id,out var s) && !Travelling(id)
                ? Perks.Draw(s.Hero,perkSeed) : Array.Empty<Perk>();

        public bool ChoosePerk(string id,Perk perk)
        {
            if (!PerkOffers(id).Contains(perk)) return false;
            var hero=ScheduleFor(id).Hero;
            hero.ownedPerks.Add(perk);
            hero.NoteFeat(Block,hero.ownedPerks.Count+1);
            hero.Remember(Block,$"Learned {Perks.Name(perk)} at level {hero.ownedPerks.Count+1}.");
            return true;
        }
    }
}
