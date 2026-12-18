using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GuildBoard
{
    CourtyardWorld world;
    void Awake() => world = new CourtyardWorld(transform);
}

// All locations are a presentation of the existing clock. No new work or travel rules.
sealed partial class CourtyardWorld
{
    const string Folder = "Courtyard/";
    readonly Transform root;
    readonly Dictionary<string,Material> paints = new Dictionary<string,Material>();
    readonly Dictionary<string,GameObject> models = new Dictionary<string,GameObject>();
    readonly Material paint = Resources.Load<Material>(Folder+"Paint");
    readonly Dictionary<string,Transform> actors = new Dictionary<string,Transform>();
    readonly List<Transform> roster = new List<Transform>();
    readonly Transform ring;

    public CourtyardWorld(Transform parent)
    {
        root = new GameObject("River guild").transform;
        root.SetParent(parent,false);
        var sun = Object.FindFirstObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(43, 54, 0);
        sun.color = new Color(1,.91f,.77f);
        sun.intensity = 2.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .85f;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.76f,.83f,.96f);
        RenderSettings.ambientEquatorColor = new Color(.65f,.63f,.62f);
        RenderSettings.ambientGroundColor = new Color(.49f,.42f,.38f);
        foreach (string row in Resources.Load<TextAsset>(Folder+"Paints").text.Split('\n'))
        {
            var pair = row.Trim().Split(' ');
            if (pair.Length == 2 && ColorUtility.TryParseHtmlString(pair[1], out var tint))
                Paint(pair[0],tint);
        }
        Landscape();
        Place("Hall",-3,5.8f,180);
        Place("Clinic",7.4f,6.8f,202);
        Place("Timber",-10,-1.1f,141);
        Place("well",-2.8f,-3.6f,166);
        Place("chest",-5.9f,2.6f,163);
        Place("crate",-6.9f,2.3f,171);
        Place("Barrel",-6.6f,1.5f,185);
        Place("Barrel",4.8f,4.1f,176);
        Place("crate",5.6f,4.1f,220);
        Place("Barrel",-8.3f,-3.25f,164);
        Place("Axe",-7.6f,-3.1f,176,1.1f);
        Place("crate",-9.25f,-3.55f,136);
        for (int i=0; i<2; i++) Place("Palisade",8.75f+2.03f*i,1.78f,180,.82f);
        Place("swordWall",3.6f,1.36f,-7);
        Place("sheildWall",5.1f,1.33f,0);
        Place("spearRack",9.8f,1.08f,180);
        Place("ArcheryTarget",10.25f,-1.05f,198,1.1f);
        Place("ArcheryTarget",11.85f,-2.6f,203);
        Place("Dummy",5.1f,-.23f,182,1.12f);
        Place("Dummy",7.6f,-.33f,192,1.12f);
        Place("Barrel",3.05f,.78f,175);
        Place("crate",3.38f,.04f,192);
        ring = MakeRing();
    }

    Material Paint(string name, Color color)
    {
        if (paints.TryGetValue(name,out var shared)) return shared;
        var mat = new Material(paint) { name = name };
        mat.SetColor("_BaseColor",color);
        if (name == "FigSilver" || name == "FigIron" || name == "FigBrass")
        {
            mat.SetFloat("_Metallic",.32f);
            mat.SetFloat("_Smoothness",.48f);
        }
        if (name.StartsWith("Prop_"))
        {
            var tex = Resources.Load<Texture2D>(Folder+"Props/"+name.Substring(5));
            if (!tex) Debug.LogError($"Missing yard texture {name}");
            mat.SetTexture("_BaseMap",tex);
        }
        paints.Add(name,mat);
        return mat;
    }

    Transform Place(string name,float x,float z,float yaw,float scale=1,float y=0)
    {
        if (!models.TryGetValue(name,out var asset))
        {
            asset = Resources.Load<GameObject>(Folder+name);
            models.Add(name,asset);
        }
        var instance = Object.Instantiate(asset,new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),root);
        instance.transform.localScale *= scale;
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i=0;i<materials.Length;i++)
            {
                string key = materials[i].name;
                if (!paints.ContainsKey(key) && !key.StartsWith("Prop_"))
                    Debug.LogWarning("Unmapped courtyard paint "+key);
                materials[i] = Paint(key,Color.white);
            }
            renderer.sharedMaterials = materials;
        }
        return instance.transform;
    }

    Transform MakeRing()
    {
        var go = new GameObject("Selected guild member");
        go.transform.SetParent(root,false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.alignment = LineAlignment.TransformZ;
        line.transform.rotation = Quaternion.Euler(90,0,0);
        line.positionCount = 64;
        line.widthMultiplier = .105f;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.sharedMaterial = new Material(Resources.Load<Shader>(Folder+"Selection"));
        for (int i=0;i<64;i++)
        {
            float a=i*Mathf.PI/32;
            line.SetPosition(i,new Vector3(.76f*Mathf.Cos(a),.76f*Mathf.Sin(a),0));
        }
        return go.transform;
    }

    static readonly Vector3[] Resting =
    {
        new Vector3(-3.5f,0,.2f),new Vector3(2.25f,0,3.35f),new Vector3(-1,0,-3.45f),
        new Vector3(1.4f,0,1.4f),new Vector3(8.4f,0,-3.6f),new Vector3(-4.7f,0,-2.6f),
        new Vector3(.5f,0,-1.2f)
    };

    public void Tick(GuildWeek game,int selected)
    {
        if (roster.Count > game.Heroes.Count + game.Recruiters)
        {
            foreach (var actor in actors.Values) actor.gameObject.SetActive(false);
        }
        roster.Clear();
        for (int i=0;i<game.Heroes.Count;i++)
        {
            var hero=game.Heroes[i];
            bool hire=hero.Id==game.HiredId;
            var pos=Resting[i];
            float angle= i==4 ? 42 : 132 + i*12;
            switch(game.Current(hero.Id))
            {
                case Activity.Timber: pos=new Vector3(hire ? -8.65f : -6.45f,0,hire ? -5.15f : -3.45f); angle=126; break;
                case Activity.Clinic: pos=new Vector3(6.62f,0,2.85f); angle=190; break;
                case Activity.Restoration: pos=new Vector3(6,0,2.4f); angle=145; break;
                case Activity.Shields: pos=new Vector3(hire ? 7.6f : 5.1f,0,-2.05f); angle=0; break;
                case Activity.Gate: pos=new Vector3(-3,0,-11.5f); angle=180; break;
            }
            Actor(hero.Id,pos,angle);
        }
        for(int i=0;i<game.Recruiters;i++)
        {
            string scout=Prototype.RecruiterNames[i];
            bool away=game.Scout==scout && game.BlocksUntilReturn>0 && game.BlocksUntilReturn<=Prototype.TripBlocks;
            var pos=away ? new Vector3(-3,0,-9.35f) : new Vector3(-1.4f+i*1.65f,0,.35f);
            Actor(scout.ToLowerInvariant(),pos,away ? 180 : 130+i*86);
        }
        ring.position=Position(selected)+Vector3.up*.045f;
    }

    void Actor(string id,Vector3 point,float yaw)
    {
        if (!actors.TryGetValue(id,out var actor))
        {
            actor=Place(id,point.x,point.z,yaw);
            actors.Add(id,actor);
        }
        actor.gameObject.SetActive(true);
        actor.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
        roster.Add(actor);
    }

    public Vector3 Position(int index) => roster[index].position;

    public int Pick(Ray ray)
    {
        int hit=-1;
        float best=float.PositiveInfinity;
        for(int i=0;i<roster.Count;i++)
        {
            var box=new Bounds(Position(i)+Vector3.up,new Vector3(1.12f,2.1f,1.12f));
            if (box.IntersectRay(ray,out float d) && d<best) { best=d; hit=i; }
        }
        return hit;
    }
}
