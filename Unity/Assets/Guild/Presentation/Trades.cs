using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

sealed partial class CourtyardWorld
{
    readonly Material Arcane;
    readonly Transform outline;

    static Vector3 StationPoint(Activity task) => task switch
    {
        Activity.RepairLocks => new Vector3(-.93f,0,-4.28f),
        Activity.Lockpicking => new Vector3(-4.85f,0,2.04f),
        Activity.Appraisal => new Vector3(1.1f,0,2.65f),
        Activity.Warding => new Vector3(1.28f,0,-2.35f),
        Activity.Fletching => new Vector3(4.27f,0,-3.82f),
        Activity.Archery => new Vector3(6.68f,0,-4.07f),
        Activity.Freight => new Vector3(-5.12f,0,.02f),
        Activity.HeavyAxe => new Vector3(-4.96f,0,-4.47f),
        _ => throw new System.ArgumentOutOfRangeException(nameof(task))
    };

    static float StationYaw(Activity task) => task switch
    {
        Activity.Lockpicking => -85,
        Activity.Freight => -98,
        Activity.HeavyAxe => -148,
        Activity.Archery => Quaternion.LookRotation(Bullseye-StationPoint(task)).eulerAngles.y,
        Activity.Warding => 107,
        _ => 112
    };

    // The imported straw target leans back 14 degrees. Register the coloured
    // scoring rings and arrow impact against the front face, not its origin.
    static readonly Vector3 TargetBase = new Vector3(11.68f,0,-2.68f);
    static readonly Quaternion TargetAngle = Quaternion.Euler(0,230,0);
    static readonly Vector3 Bullseye = TargetBase + TargetAngle * new Vector3(0,1.30f,.495f);
    void Targets()
    {
        Place("ArcheryTarget",10.32f,-.83f,209,1.05f);
        Place("ArcheryTarget",TargetBase.x,TargetBase.z,230,1.1f);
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
