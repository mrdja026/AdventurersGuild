using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

sealed partial class CourtyardWorld
{
    readonly Material Arcane;
    readonly Transform outline;

    static Vector3 StationPoint(Activity task) => task switch
    {
        Activity.Timber => new Vector3(-6.45f,0,-3.45f),
        Activity.Clinic => new Vector3(6.62f,0,2.85f),
        Activity.Restoration => new Vector3(6.1f,0,1.48f),
        Activity.Shields => new Vector3(5.1f,0,-1.4f),
        Activity.Patrol => new Vector3(-3,RiversideArchitecture.DeckHeight(-12.96f),-12.96f),
        Activity.Endurance => new Vector3(-2.9f,0,-5.98f),
        Activity.Mediation => new Vector3(-3.22f,0,1.87f),
        Activity.Persuasion => new Vector3(-2.14f,0,-1.26f),
        Activity.TrapInspection => new Vector3(3.4f,0,-1.73f),
        Activity.Investigation => new Vector3(4.52f,0,-5.82f),
        Activity.ScrollCopying => new Vector3(.31f,0,-5.83f),
        Activity.Calligraphy => new Vector3(2.4f,0,-5.71f),
        Activity.Guiding => new Vector3(-1.23f,0,-5.88f),
        Activity.Tracking => new Vector3(9.85f,0,-4.56f),
        Activity.CrewLead => new Vector3(-4.46f,0,-1.51f),
        Activity.Rallying => new Vector3(6.39f,0,-2.39f),
        Activity.RepairLocks => new Vector3(-.93f,0,-4.28f),
        Activity.Lockpicking => new Vector3(-4.85f,0,2.04f),
        Activity.Appraisal => new Vector3(1.1f,0,2.65f),
        Activity.Warding => new Vector3(1.55f,0,-10.66f),
        Activity.Fletching => new Vector3(4.27f,0,-3.82f),
        Activity.Archery => new Vector3(6.68f,0,-4.07f),
        Activity.Freight => new Vector3(-5.12f,0,.02f),
        Activity.HeavyAxe => new Vector3(-4.96f,0,-4.47f),
        _ => throw new System.ArgumentOutOfRangeException(nameof(task))
    };

    static float StationYaw(Activity task) => task switch
    {
        Activity.Shields => 58,
        Activity.Timber => -110,
        Activity.Clinic => 68,
        Activity.Restoration => 145,
        Activity.Patrol => 180,
        Activity.Endurance => 154,
        Activity.ScrollCopying or Activity.Calligraphy => 161,
        Activity.TrapInspection => 169,
        Activity.Investigation => 159,
        Activity.Tracking => 149,
        Activity.Guiding => 136,
        Activity.CrewLead => 162,
        Activity.Mediation => 158,
        Activity.Rallying => 188,
        Activity.Lockpicking => -85,
        Activity.Freight => -98,
        Activity.HeavyAxe => -148,
        Activity.Archery => Quaternion.LookRotation(Bullseye-StationPoint(task)).eulerAngles.y,
        Activity.Warding => 0,
        _ => 112
    };

    // Two permanent cutting blocks and shield dummies. Other duplicate
    // assignments use individual portable stations on the river terrace.
    readonly Dictionary<(Activity,int),Workshop> workshops = new Dictionary<(Activity,int),Workshop>();
    readonly Dictionary<Activity,int> occupied = new Dictionary<Activity,int>();
    readonly List<Workshop> previousStations = new List<Workshop>();
    readonly List<Workshop> activeStations = new List<Workshop>();
    int terrace;

    static bool Twin(Activity task) => task==Activity.Shields || task==Activity.Timber;
    static Vector3 Second(Activity task) => task==Activity.Shields
        ? new Vector3(7.6f,0,-1.4f) : new Vector3(-8.65f,0,-5.15f);

    Workshop Bench(Activity task,int seat,Vector3 point,float yaw)
    {
        if (workshops.TryGetValue((task,seat),out var bench)) return bench;
        var anchor = new GameObject(Prototype.Label(task)+" "+seat).transform;
        anchor.SetParent(root,false);
        anchor.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
        bench=new Workshop(this,anchor,task,Arcane,Bullseye,seat>=2);
        workshops.Add((task,seat),bench);
        return bench;
    }

    void OpenYard()
    {
        paints.Add("Remedy",new Material(Resources.Load<Shader>(Folder+"Remedy")));
        foreach (Role role in System.Enum.GetValues(typeof(Role)))
        {
            var routine=Prototype.Routine(role);
            var work=routine.Work;
            var subject=routine.Training;
            Bench(work,0,StationPoint(work),StationYaw(work));
            Bench(subject,0,StationPoint(subject),StationYaw(subject));
        }
        foreach (var task in new[]{Activity.Timber,Activity.Shields})
            Bench(task,1,Second(task),StationYaw(task));
    }

    Workshop Seat(Activity task,out Vector3 point,out float yaw)
    {
        occupied.TryGetValue(task,out int count);
        occupied[task]=count+1;
        if (count==0 || (count==1 && Twin(task)))
        {
            point=count==0 ? StationPoint(task) : Second(task);
            yaw=StationYaw(task);
            workshops.TryGetValue((task,count),out var station);
            return station;
        }
        int place=terrace++;
        point=new Vector3(place==5 ? 13.48f : 11.26f-2.22f*place,0,-8.12f);
        yaw=task==Activity.Archery ? Quaternion.LookRotation(Bullseye-point).eulerAngles.y : 155;
        if (!workshops.ContainsKey((task,0))) return null;
        var extra=Bench(task,place+2,point,yaw);
        extra.Display(true);
        return extra;
    }

    // The imported straw target leans back 14 degrees. Keep the impact on
    // its textured centre and reserve the painted discs for the fallback.
    static readonly Vector3 TargetBase = new Vector3(11.68f,0,-2.68f);
    static readonly Quaternion TargetAngle = Quaternion.Euler(0,230,0);
    static readonly Vector3 Bullseye = TargetBase + TargetAngle * new Vector3(0,1.30f,.495f);
    void Targets()
    {
        Place("ArcheryTarget",10.32f,-.83f,209,1.05f);
        var target=Place("ArcheryTarget",TargetBase.x,TargetBase.z,230,1.1f);
        if (target.Find("Detailed ArcheryTarget")) return;
        var rot = TargetAngle * Quaternion.Euler(76,0,0);
        for (int i=0;i<3;i++)
        {
            float size = .79f-.29f*i;
            var band = Piece(PrimitiveType.Cylinder,i==1?"FigLinen":"FigRed",
                Bullseye + rot*Vector3.up*(i*.008f), new Vector3(size,.012f,size),root);
            band.rotation = rot;
        }
    }

    Material SpellLight()
    {
        var mat = new Material(Resources.Load<Shader>(Folder+"Arcane"));
        var texture = new Texture2D(96,96,TextureFormat.RGBA32,true,true);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<96;y++)
            for (int x=0;x<96;x++)
            {
                float u=Mathf.Abs((x-47.5f)/48), v=Mathf.Abs((y-47.5f)/48);
                float halo=Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(u*u+v*v)),2.7f);
                float ray=Mathf.Clamp01(1-18*Mathf.Min(u,v)-1.35f*Mathf.Max(u,v));
                texture.SetPixel(x,y,new Color(1,.72f+.28f*ray,1,Mathf.Clamp01(halo+.8f*ray)));
            }
        texture.Apply(true,true);
        mat.SetTexture("_DiffuseTex1",texture);
        return mat;
    }

    Transform MakeOutline()
    {
        var quad=Piece(PrimitiveType.Quad,"FigSun",Vector3.zero,new Vector3(2.5f,3.14f,1),root);
        quad.name="Selected hero ink";
        quad.rotation=Quaternion.Euler(39,-23,0);
        var renderer=quad.GetComponent<Renderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.sharedMaterial=new Material(Resources.Load<Shader>(Folder+"HeroInk"));
        return quad;
    }
}
