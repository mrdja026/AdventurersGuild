using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GuildBoard
{
    CourtyardWorld world;
    void Awake()
    {
        world = new CourtyardWorld(transform);
        InitCampaignFiles();
        InitMenus();
    }
}

// All locations are a presentation of the existing clock. No new work or travel rules.
sealed partial class CourtyardWorld
{
    const string Folder = "Courtyard/";
    readonly Transform root;
    readonly Dictionary<string,Material> paints = new Dictionary<string,Material>();
    readonly Dictionary<string,GameObject> models = new Dictionary<string,GameObject>();
    readonly Material paint = Resources.Load<Material>(Folder+"Paint");
    readonly Dictionary<string,Walker> actors = new Dictionary<string,Walker>(System.StringComparer.OrdinalIgnoreCase);
    readonly List<Walker> roster = new List<Walker>();
    GuildWeek displayed;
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
        BuildHearth();
        notices=BuildNoticeBoard();
        if (RiversideArchitecture.Lodge==null) Place("Hall",-3,5.8f,180);
        Place("Clinic",7.4f,6.8f,202);
        Place("Timber",-10,-1.1f,141);
        Place("well",-2.8f,-3.6f,166);
        DressYardProp(Place("crate",-7.4f,2.3f,171),"crate");
        Place("Barrel",-7.2f,1.5f,185);
        Place("Barrel",4.8f,4.1f,176);
        DressYardProp(Place("crate",5.35f,4.2f,220),"crate");
        Place("Barrel",-8.65f,-2.85f,164);
        Place("Axe",-9.5f,-2.95f,176,1.1f);
        DressYardProp(Place("crate",-9.25f,-3.55f,136),"crate");
        for (int i=0; i<2; i++) Place("Palisade",8.75f+2.03f*i,1.78f,180,.82f);
        DressYardProp(Place("swordWall",3.6f,1.36f,-7),"swordWall");
        DressYardProp(Place("sheildWall",5.1f,1.33f,0),"sheildWall");
        DressYardProp(Place("spearRack",9.8f,1.08f,180),"spearRack");
        Targets();
        Arcane = SpellLight();
        OpenYard();
        Place("Barrel",3.05f,.78f,175);
        DressYardProp(Place("crate",3.38f,.04f,192),"crate");
        ring = MakeRing();
        outline = MakeOutline();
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
            if (name=="Prop_swordWall" || name=="Prop_sheildWall")
                mat.SetColor("_BaseColor",new Color(.86f,.54f,.34f));
            if (name=="Prop_crate")
                mat.SetColor("_BaseColor",new Color(.60f,.54f,.46f));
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
        YardLook.Replace(instance.transform,name);
        if (name=="well") DetailedWell(instance.transform);
        if (name=="Rock" || name=="Bush") DetailedNature(instance.transform,name);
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
        new Vector3(-3.5f,0,.2f),new Vector3(3.3f,0,3.36f),new Vector3(-.66f,0,-.91f),
        new Vector3(-.7f,0,2.42f),new Vector3(8.66f,0,-3.55f),new Vector3(-5.76f,0,-1.93f),
        new Vector3(-2.05f,0,2.41f)
    };

    public void Tick(GuildWeek game,int selected,float elapsed,float realSeconds)
    {
        bool reset = displayed != game;
        if (reset)
        {
            displayed = game;
            foreach (var actor in actors.Values) actor.Root.gameObject.SetActive(false);
        }
        bool night = game.Block%4==3;
        LightYard(game.Block%4,elapsed);
        roster.Clear();
        occupied.Clear();
        terrace=0;
        activeStations.Clear();
        for (int i=0;i<game.Heroes.Count;i++)
        {
            var hero=game.Heroes[i];
            var pos=Resting[i];
            float angle= i==4 ? 42 : 132 + i*12;
            var task = game.Current(hero.Id);
            Workshop workshop=null;
            if (task==Activity.Gate) { pos=new Vector3(-3.45f,RiversideArchitecture.DeckHeight(-16.5f),-16.5f); angle=180; }
            else if (task!=Activity.Idle && task!=Activity.Expedition) workshop=Seat(task,out pos,out angle);
            var actor = Actor(hero.Id);
            if (task==Activity.Expedition)
            {
                actor.Root.gameObject.SetActive(false);
                continue;
            }
            bool camp=night && task==Activity.Idle;
            if (camp)
            {
                pos=CampSeats[i];
                angle=Quaternion.LookRotation(hearth.position-pos).eulerAngles.y;
            }
            actor.Move(pos,angle,task,elapsed,realSeconds,hero.Fatigue,camp);
            if (workshop==null) continue;
            activeStations.Add(workshop);
            if (!actor.Walking) workshop.Perform(actor);
            else workshop.Reset();
        }
        foreach (var seat in previousStations)
            if (!activeStations.Contains(seat)) seat.Vacate();
        previousStations.Clear();
        previousStations.AddRange(activeStations);
        for(int i=0;i<game.Recruiters;i++)
        {
            string scout=Prototype.RecruiterNames[i];
            bool away=game.Scout==scout && game.BlocksUntilReturn>0 && game.BlocksUntilReturn<=Prototype.TripBlocks;
            var pos=away ? new Vector3(-2.55f,RiversideArchitecture.DeckHeight(-14.35f),-14.35f) : new Vector3(-1.4f+i*1.65f,0,.35f);
            if (!away && night) pos=new Vector3(.15f+i*1.22f,0,.32f);
            Actor(i==0 ? "sena" : "oleg").Move(pos,away ? 180 : 130+i*86,Activity.Idle,elapsed,realSeconds);
        }
        bool home=roster[selected].Root.gameObject.activeSelf;
        ring.gameObject.SetActive(home);
        outline.gameObject.SetActive(home);
        ring.position=Position(selected)+Vector3.up*.045f;
        outline.position=Position(selected)+Vector3.up*1.07f;
    }

    Walker Actor(string id)
    {
        if (!actors.TryGetValue(id,out var actor))
        {
            var pivot = new GameObject(id).transform;
            pivot.SetParent(root,false);
            string model = id.ToLowerInvariant();
            Place(model,0,0,0).SetParent(pivot,false);
            if (model != "sena" && model != "oleg") Equip(pivot,model);
            actor = new Walker(pivot,model,roster.Count,paints);
            actors.Add(id,actor);
        }
        roster.Add(actor);
        return actor;
    }

    public Vector3 Position(int index) => roster[index].Root.position;

    // Preserve the grip pivot and FBX bind rotation when sharing equipment.
    readonly Dictionary<string,Transform> equipment = new Dictionary<string,Transform>();
    void Equip(Transform pivot,string model)
    {
        void Borrow(string owner,string mesh,string name)
        {
            if (owner==model) return;
            string key = owner+"_"+mesh;
            if (!equipment.TryGetValue(key,out var template))
            {
                var donor = Place(owner,0,0,0);
                donor.gameObject.SetActive(false);
                foreach (var renderer in donor.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer.name==key) template=renderer.transform;
                template.SetParent(root,true);
                template.gameObject.SetActive(false);
                Object.Destroy(donor.gameObject);
                equipment.Add(key,template);
            }
            Object.Instantiate(template,pivot,false).name=model+"_"+name;
        }
        if (model!="rada" && model!="dara") Borrow("milos","ChopAxe","BorrowedAxe");
        Borrow("bora","GearL","HeavyAxe");
        Borrow("iva","GearR","HealStaff");
        Borrow("mira","GearL","WardStaff");
    }
    public bool Walking(int index) => roster[index].Walking;
#if UNITY_STANDALONE && !UNITY_EDITOR
    public Vector3 Joint(int index,string name) => roster[index].Root.Find(name).position;
    public bool Visible(int index) => roster[index].Root.gameObject.activeInHierarchy;
#endif

    public int Pick(Ray ray)
    {
        int hit=-1;
        float best=float.PositiveInfinity;
        for(int i=0;i<roster.Count;i++)
        {
            if (!roster[i].Root.gameObject.activeSelf) continue;
            var box=new Bounds(Position(i)+Vector3.up,new Vector3(1.12f,2.1f,1.12f));
            if (!box.IntersectRay(ray)) continue;
            // A closer figure's bounding box can cover the chest of the next
            // one in this view. Prefer the silhouette centred under the cursor.
            float d=Vector3.Cross(ray.direction,box.center-ray.origin).sqrMagnitude;
            if (d<best) { best=d; hit=i; }
        }
        return hit;
    }
}
