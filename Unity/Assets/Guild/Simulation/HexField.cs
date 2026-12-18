using System;
using System.Collections.Generic;

namespace Guild.Simulation
{
    public readonly struct Hex : IEquatable<Hex>
    {
        public int Q { get; }
        public int R { get; }
        public Hex(int q, int r) { Q=q; R=r; }
        public bool Equals(Hex other) => Q==other.Q && R==other.R;
        public override bool Equals(object obj) => obj is Hex hex && Equals(hex);
        public override int GetHashCode() => Q*31 + R;
        public static bool operator ==(Hex a, Hex b) => a.Equals(b);
        public static bool operator !=(Hex a, Hex b) => !a.Equals(b);
        public int Distance(Hex other)
        {
            int q=Q-other.Q, r=R-other.R;
            return (Math.Abs(q)+Math.Abs(r)+Math.Abs(q+r))/2;
        }
    }

    public readonly struct SkillInfo
    {
        public string Name { get; }
        public string Description { get; }
        public int Level { get; }
        public int Cost { get; }
        internal SkillInfo(string name, string description, int level, int cost)
        {
            Name=name; Description=description; Level=level; Cost=cost;
        }
    }

    public static partial class Prototype
    {
        internal const int FirstAidHp=4, BraceAc=2, CoverAc=2, WardAc=2, GuardAc=2;
        internal const int Steps=2, RogueSteps=3, SpellReach=4, BowReach=5, HexRounds=14;
        internal const int VeteranDamage=2, MasterDamage=4;
        internal const int FourthPower=5, FifthPower=6, FourthCost=2, FifthCost=3;
        internal const int FortifiedAc=1;
        internal static int MercenaryLevel(int i) => i==1 ? 2 : 1;
        internal static int Range(Role role) => role == Role.Ranger ? BowReach :
            role == Role.Wizard || role == Role.Cleric ? SpellReach : 1;

        // The index in each kit is the action selected by the same AI on both sides.
        internal static readonly IReadOnlyList<SkillInfo>[] Kits =
        {
            KitList(Role.Fighter, "Shield bash","Brace behind the shield while striking.",
                "Hold the line","Root a foe on a hit and guard adjacent allies.",
                "Bastion","Guard the line and ward nearby allies while attacking.",
                "Shield lock","Pin a foe and fortify nearby allies’ guard.",
                "King's guard","Fortify allies and hinder the foe’s next attack."),
            KitList(Role.Cleric, "Heal","Restore a wounded or fallen ally within sight.",
                "Sanctuary","Heal and ward companions around the patient.",
                "Radiance","A stronger heal and a circle of protection.",
                "Dawn bell","Heal and lift nearby pins and hindrances.",
                "Holy refuge","Heal, cleanse and fortify nearby wards."),
            KitList(Role.Rogue, "Flank","Strike with advantage beside an ally.",
                "Cut pursuit","Pin a foe on a hit. Seek an open flank.",
                "Shadow strike","A powerful ambush with advantage.",
                "Smoke veil","Strike with advantage and gain a ward.",
                "Nightfall","Ward yourself and blind foes around the mark."),
            KitList(Role.Wizard, "Ice lance","Hinder the target’s next attack on a hit.",
                "Binding frost","On a hit, pin foes around the target.",
                "Blizzard","A heavier blast that pins and hinders nearby foes.",
                "Ice mirror","Ward yourself and freeze a cluster of foes.",
                "Whiteout","Cast a ward and freeze foes with advantage."),
            KitList(Role.Ranger, "Marked shot","Aim with advantage at an exposed threat.",
                "Pinning shot","On a hit, stop the target’s next move.",
                "Hail of arrows","Pin enemies around the point of impact on a hit.",
                "Snare shot","Pin one foe and hinder their next attack.",
                "Thorn volley","Pin and hinder foes around the target."),
            KitList(Role.Barbarian, "Rage","Gain advantage on a fierce axe strike.",
                "Break through","A crushing hit pins a foe blocking the way.",
                "Earthshaker","Stagger enemies around the point of impact on a hit.",
                "Iron roar","Gain a ward and pin foes around the impact.",
                "War quake","Ward yourself, pin and daze nearby foes.")
        };

        static IReadOnlyList<SkillInfo> KitList(Role role, string early, string effect,
            string veteran, string effect2, string master, string effect3,
            string fourth, string effect4, string fifth, string effect5) =>
            Array.AsReadOnly(new[] {
                new SkillInfo(Kit(role).Action, Range(role)==1 ? "Strike a foe on an adjacent hex." :
                    $"Attack within {Range(role)} hexes along a clear line.", 1, 0),
                new SkillInfo("First aid", "Rescue a fallen neighbor once per patient per battle.",1,0),
                new SkillInfo(early,effect,1,1), new SkillInfo(veteran,effect2,2,1),
                new SkillInfo(master,effect3,3,2), new SkillInfo(fourth,effect4,4,FourthCost),
                new SkillInfo(fifth,effect5,5,FifthCost)
            });
    }

    // Static geometry shared across encounters. Positions and paths use compact
    // cell indices internally. Only axial coordinates enter the public timeline.
    internal sealed class HexField
    {
        public readonly Hex[] Tiles;
        public readonly int[][] Neighbors;
        public readonly int[,] Distance;
        public readonly bool[,] Sight;
        public readonly bool[] Sheltered;
        public readonly IReadOnlyList<Hex> Cover, Rocks;
        public readonly Dictionary<Hex,int> Index = new Dictionary<Hex,int>();

        static readonly HexField[] Maps = {
            new HexField(new[]{new Hex(-2,-1),new Hex(-3,1)}, new[]{new Hex(0,-2),new Hex(0,2)}),
            new HexField(new[]{new Hex(-1,-2),new Hex(0,2)}, new[]{new Hex(1,-1),new Hex(-1,1)}),
            new HexField(new[]{new Hex(-1,0),new Hex(0,0),new Hex(1,0)}, new[]{new Hex(-2,-2),new Hex(2,2)})
        };
        public static HexField For(Posting mission) => Maps[(int)mission];

        HexField(Hex[] cover, Hex[] rocks)
        {
            Cover=Array.AsReadOnly(cover);
            Rocks=Array.AsReadOnly(rocks);
            var tiles = new List<Hex>();
            for (int r=-3; r<=3; r++)
            for (int q=-6; q<=6; q++)
            {
                var hex = new Hex(q,r);
                if (Math.Abs(q*2+r)>10 || Array.IndexOf(cover,hex)>=0 || Array.IndexOf(rocks,hex)>=0) continue;
                Index.Add(hex, tiles.Count);
                tiles.Add(hex);
            }
            Tiles=tiles.ToArray();
            int count=Tiles.Length;
            Neighbors=new int[count][];
            Distance=new int[count,count];
            Sight=new bool[count,count];
            Sheltered=new bool[count];
            for (int i=0; i<count; i++)
            {
                foreach (var h in cover) if (Tiles[i].Distance(h)==1) Sheltered[i]=true;
                var neighbors = new List<int>();
                for (int j=0; j<count; j++)
                {
                    int d = Distance[i,j] = Tiles[i].Distance(Tiles[j]);
                    if (d==1) neighbors.Add(j);
                    Sight[i,j]=Clear(Tiles[i],Tiles[j],d,rocks);
                }
                Neighbors[i]=neighbors.ToArray();
            }
        }

        // At each step along the center line, test the nearest hex in cube
        // coordinates. At an exact edge, either touched rock blocks the ray.
        static bool Clear(Hex a, Hex b, int distance, Hex[] rocks)
        {
            for (int i=1; i<distance; i++)
            foreach (var rock in rocks)
            {
                int q=(a.Q-rock.Q)*(distance-i)+(b.Q-rock.Q)*i;
                int r=(a.R-rock.R)*(distance-i)+(b.R-rock.R)*i;
                if (Math.Max(Math.Abs(2*q+r),Math.Max(Math.Abs(q+2*r),Math.Abs(q-r)))<=distance)
                    return false;
            }
            return true;
        }
    }
}
