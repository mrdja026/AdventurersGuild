using Guild.Simulation;
using UnityEngine;

sealed partial class CourtyardWorld
{
    internal Transform Piece(PrimitiveType shape, string paintKey, Vector3 position, Vector3 size, Transform parent) =>
        MakePiece(shape,paints[paintKey],position,size,parent);

    internal static Transform MakePiece(PrimitiveType shape,Material material,Vector3 position,Vector3 size,Transform parent)
    {
        var go = GameObject.CreatePrimitive(shape);
        Object.Destroy(go.GetComponent<Collider>());
        var piece = go.transform;
        piece.SetParent(parent,false);
        piece.localPosition = position;
        if (shape == PrimitiveType.Cylinder) size.y *= .5f;
        piece.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return piece;
    }

    internal Transform Dummy(Transform anchor)
    {
        var dummy=Place("Dummy",0,0,0,1.12f);
        dummy.SetParent(anchor,false);
        dummy.localPosition=Vector3.forward*1.09f;
        dummy.localRotation=Quaternion.Euler(0,180,0);
        return dummy;
    }
}

// Each occupied station owns its tools. A second learner never moves the first one's props.
sealed partial class Workshop
{
    readonly CourtyardWorld world;
    readonly Transform root;
    readonly Material Arcane;
    readonly Vector3 bullseye;
    readonly Activity task;
    readonly bool portable;
    Transform dummy, pestle;
    Vector3 bowl;
    readonly Transform[] fragments = new Transform[8], sparks = new Transform[9];

    public Workshop(CourtyardWorld world,Transform root,Activity task,Material arcane,Vector3 target,bool portable)
    {
        this.world=world;
        this.root=root;
        this.task=task;
        this.portable=portable;
        Arcane=arcane;
        bullseye=target;
        switch(task)
        {
            case Activity.Appraisal: case Activity.Warding:
            case Activity.Lockpicking: case Activity.RepairLocks:
                CraftStations(task);
                break;
            case Activity.Archery: case Activity.Fletching:
            case Activity.Freight: case Activity.HeavyAxe:
                RangeStations(task);
                break;
            default: Workstations(); break;
        }
        Reset();
    }

    public void Display(bool visible)
    {
        if (root.gameObject.activeSelf!=visible) root.gameObject.SetActive(visible);
    }

    public void Vacate()
    {
        if (portable) Display(false);
        else Reset();
    }

    Transform Piece(PrimitiveType shape,string key,Vector3 point,Vector3 size,Transform parent) =>
        world.Piece(shape,key,point,size,parent);

    void Workstations()
    {
        const PrimitiveType round = PrimitiveType.Cylinder, block = PrimitiveType.Cube;
        if (task==Activity.Shields) dummy=world.Dummy(root);
        if (task==Activity.Timber)
        {
            var stump = CraftGroup(root,"Splitting block",Vector3.forward*1.04f);
            Piece(round,"YardOak",new Vector3(0,.2f,0),new Vector3(.72f,.4f,.72f),stump);
            Piece(round,"YardEndgrain",new Vector3(0,.4f,0),new Vector3(.68f,.015f,.68f),stump);
            for (int j=0;j<9;j++)
            {
                var twist = Quaternion.Euler(0,40*j,0);
                var bark = Piece(block,j%3==0?"YardWalnut":"YardCedar",twist*new Vector3(0,.19f,.345f),
                    new Vector3(.16f,.38f,.068f),stump);
                bark.localRotation = twist;
            }
            Piece(round,"YardPine",new Vector3(0,.52f,0),new Vector3(.3f,.24f,.3f),stump);
            Piece(round,"YardSand",new Vector3(0,.64f,0),new Vector3(.28f,.012f,.28f),stump);
            Piece(block,"YardWalnut",new Vector3(0,.647f,0),new Vector3(.013f,.005f,.25f),stump);
        }
        if (task==Activity.Timber || task==Activity.Shields)
            for (int j=0;j<8;j++)
                fragments[j] = Piece(block,j%2==0?"YardEndgrain":"YardLinen",Vector3.zero,Vector3.zero,root);
        if (task==Activity.Clinic)
        {
            var table = CraftGroup(root,"Apothecary",Vector3.forward*.82f);
            bowl = table.TransformPoint(0,1.005f,-.08f);
            foreach (float x in new[]{-.6f,.6f})
                foreach (float z in new[]{-.19f,.19f})
                    Piece(block,"YardOak",new Vector3(x,.43f,z),new Vector3(.1f,.86f,.1f),table);
            for (int i=-1;i<=1;i++)
                Piece(block,i==0?"YardCedar":"YardPine",new Vector3(0,.85f,i*.19f),new Vector3(1.46f,.10f,.184f),table);
            Piece(block,"YardLinen",new Vector3(0,.91f,0),new Vector3(.68f,.02f,.56f),table);
            Piece(round,"YardFlint",new Vector3(0,.988f,-.08f),new Vector3(.38f,.15f,.38f),table);
            Piece(round,"YardLeaf3",new Vector3(0,1.065f,-.08f),new Vector3(.32f,.012f,.32f),table);
            foreach (float x in new[]{-.52f,.5f})
            {
                var pos = new Vector3(x,1.02f,.04f);
                string glass = x<0?"FigTeal":"FigWine";
                Piece(PrimitiveType.Sphere,glass,pos,new Vector3(.21f,.25f,.21f),table);
                Piece(round,glass,pos+Vector3.up*.13f,new Vector3(.1f,.14f,.1f),table);
                Piece(round,"YardGold",pos+Vector3.up*.2f,new Vector3(.115f,.05f,.115f),table);
            }
            pestle = Piece(round,"YardChalk",Vector3.zero,new Vector3(.078f,.3f,.078f),root);
        }
        if (task!=Activity.Clinic && task!=Activity.Restoration) return;
        for (int j=0;j<sparks.Length;j++)
        {
            sparks[j] = Piece(PrimitiveType.Quad,"Remedy",Vector3.zero,Vector3.zero,root);
            sparks[j].rotation = Quaternion.Euler(39,-23,0);
            sparks[j].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public void Reset()
    {
        CraftReset(task);
        RangeReset(task);
        if (dummy) dummy.localRotation=Quaternion.Euler(0,180,0);
        if (fragments[0]) foreach(var chip in fragments) chip.localScale=Vector3.zero;
        if (pestle)
        {
            pestle.position = bowl + Vector3.up*.175f;
            pestle.rotation = Quaternion.Euler(0,0,24);
        }
        if (sparks[0]) foreach (var spark in sparks) spark.localScale = Vector3.zero;
    }

    public void Perform(Walker actor)
    {
        Reset();
        Effects(actor,task);
        CraftEffects(actor,task);
        RangeEffects(actor,task);
    }

    void Effects(Walker actor,Activity task)
    {
        float pulse = actor.Motion.Impact;
        Vector3 tip = actor.Motion.EffectPoint;
        float seconds = actor.Seconds;
        if (task == Activity.Shields)
            dummy.localRotation = Quaternion.Euler(-6*pulse,180+4*pulse,0);
        if (task == Activity.Timber || task == Activity.Shields)
        {
            bool wood = task==Activity.Timber;
            float age = Mathf.Repeat(seconds,wood ? 1.48f : 1.18f) - (wood ? .82f : .655f);
            if (age<0 || age>.48f) return;
            Vector3 source = actor.Root.TransformPoint(0,wood ? .64f : 1.16f,wood ? 1.04f : .89f);
            for (int j=0;j<8;j++)
            {
                var chip = fragments[j];
                float a = j*2.4f;
                var velocity = new Vector3(Mathf.Sin(a)*1.65f,1.35f+.42f*(j%4),Mathf.Cos(a)*1.2f);
                chip.position = source + velocity*age - Vector3.up*(5*age*age);
                chip.rotation = Quaternion.Euler(a*37+age*470,a*92+age*180,a*31);
                chip.localScale = new Vector3(.045f,.035f,.13f)*(wood ? 1 : .65f)*(1-age/.48f);
            }
        }
        if (task == Activity.Clinic)
        {
            pestle.position = bowl + (tip - bowl)*.68f;
            pestle.up = (tip - bowl).normalized;
        }
        if (task != Activity.Restoration && task != Activity.Clinic) return;
        bool casting = task == Activity.Restoration;
        for (int j=0;j<sparks.Length;j++)
        {
            float a = seconds*2+j*2.4f;
            float t = Mathf.Repeat(j*.37f+seconds*.71f,1);
            float r = casting ? .37f : .14f;
            var spark = sparks[j];
            spark.position = tip + new Vector3(Mathf.Sin(a)*r,t*.72f,Mathf.Cos(a)*r);
            float size = Mathf.Sin(Mathf.PI*t)*(casting ? .34f : .19f);
            if (j==0) { spark.position = tip; size = casting ? 1.48f : .46f; }
            spark.localScale = Vector3.one*(size*(.2f+.8f*pulse));
        }
    }
}
