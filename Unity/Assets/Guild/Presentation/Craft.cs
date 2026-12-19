using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class FigureMotion
{
    public const float LidAngle = 51;
    public Quaternion MalletGrip { get; private set; }

    // Impact drives the matching prop, so a pause freezes hands and tools together.
    bool CraftPose(Activity task, float seconds)
    {
        bool repair = task == Activity.RepairLocks, pick = task == Activity.Lockpicking;
        bool inspect = task == Activity.Appraisal, ward = task == Activity.Warding;
        if (!repair && !pick && !inspect && !ward) return false;
        sword.gear?.Show(ward && id=="mira");
        shield.gear?.Show(false);

        float t = Repeat(seconds / (repair ? 1.08f : pick ? 3.15f : inspect ? 3.6f : 2.7f), 1);
        float angle = 2 * PI * t;
        float lift = Smooth(.06f,.45f,t) * (1-Smooth(.45f,.59f,t));
        float hit = Smooth(.45f,.59f,t) * (1-Smooth(.63f,.93f,t));
        float open = Smooth(.52f,.69f,t) * (1-Smooth(.83f,.97f,t));
        float raise = .5f-.5f*Cos(angle);
        float flick = Sin(angle*6)*(1-open);
        float lean, twist, nod, crouch;
        if (repair)
        {
            lean = 12-11*lift+10*hit;
            twist = side*(13*lift-12*hit);
            nod = 28-.6f*lean;
            crouch = .04f+.05f*hit;
            Impact = Smooth(.56f,.59f,t)*(1-Smooth(.59f,.81f,t));
        }
        else if (pick)
        {
            lean = 29-11*open+3*flick;
            twist = side*(6*Sin(angle*3)-9*open);
            nod = 12-20*open;
            crouch = .28f-.17f*open+.013f*flick;
            Impact = open;
        }
        else
        {
            lean = inspect ? 16-21*raise : 9*Sin(angle)-3;
            twist = side*(inspect ? 12*Sin(angle) : 20*Cos(angle));
            nod = inspect ? 12-35*raise : -9*Sin(angle);
            crouch = .06f-.03f*raise;
            Impact = raise;
        }

        var hip = new Vector3(.024f*Sin(angle),-crouch, pick ? -.06f : 0);
        var spine = Quaternion.Euler(lean,twist,0);
        Vector3 Mount(Part part) => chest.origin + hip + spine*(part.origin-chest.origin);
        pelvis.Set(pelvis.origin+hip, Quaternion.identity);
        chest.Set(Mount(chest),spine);
        head.Set(Mount(head),spine*Quaternion.Euler(nod,-twist*.86f,0));
        cape?.Set(Mount(cape),Quaternion.Euler(9+lean*.9f+3*Sin(angle),twist*.6f,0));
        void Plant(Limb leg,float sign)
        {
            var foot = leg.end.origin + new Vector3(sign*.07f,0,sign*.076f);
            leg.Reach(leg.upper.origin+hip,foot,new Vector3(sign*.48f,0,1),
                Quaternion.Euler(0,sign*13,0));
        }
        Plant(legL,side);
        Plant(legR,-side);
        Vector3 Hand(Limb arm, Vector3 target, Quaternion grip) =>
            arm.Reach(Mount(arm.upper),target,new Vector3(arm==sword ? side : -side,-1,-.6f),grip);

        if (repair)
        {
            // Brace the vise, roll the hammer back and drive it flat onto the brass plate.
            var grip = Quaternion.Euler(56-68*lift+34*hit,0,-side*12*lift);
            var wrist = Hand(sword,new Vector3(side*(.085f+.16f*lift),
                1.245f+.23f*lift-.04f*hit,.4f-.08f*lift),grip);
            Hand(shield,new Vector3(-side*.28f,1.015f,.65f),Quaternion.identity);
            EffectPoint = root.TransformPoint(wrist);
            MalletGrip = root.rotation*grip;
        }
        else if (pick)
        {
            // Probe the lock, withdraw the pick, then lift the lid with the free hand.
            var wrist = Hand(sword,new Vector3(side*(.17f+.065f*flick+.22f*open),
                .68f+.094f*Cos(angle*6)+.18f*open,.365f-.14f*open),Quaternion.Euler(0,0,45*flick));
            float a = open*LidAngle*Deg2Rad;
            Hand(shield,new Vector3(-side*.34f,.71f+.69f*Sin(a),1.23f-.69f*Cos(a)),Quaternion.identity);
            EffectPoint = root.TransformPoint(wrist);
        }
        else if (inspect)
        {
            float y = 1.02f+.55f*raise;
            float sweep = Sin(angle*2);
            Hand(sword,new Vector3(side*(.28f+.095f*raise),y+.15f*sweep,.54f),Quaternion.identity);
            Hand(shield,new Vector3(-side*(.28f+.095f*raise),y-.15f*sweep,.54f),Quaternion.identity);
        }
        else
        {
            var staff = Quaternion.Euler(6+21*raise,0,-side*7);
            var hand = Hand(sword,new Vector3(side*.5f,1.21f+.32f*raise,.34f),staff);
            if (id!="mira") wardStaff.Set(hand,staff);
            Hand(shield,new Vector3(-side*(.23f+.25f*Cos(angle)),1.32f+.31f*Sin(angle),
                .46f+.16f*raise),Quaternion.identity);
            EffectPoint = root.TransformPoint(hand+staff*Vector3.up*.9f);
        }
        return true;
    }
}

sealed partial class Workshop
{
    Transform mallet, lockpick, lid, jewel, wardSeal, riverStaff;
    readonly Transform[] spell = new Transform[11], filings = new Transform[5];

    static Transform CraftGroup(Transform parent, string name, Vector3 point)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent,false);
        item.localPosition = point;
        return item;
    }

    void CraftStations(Activity task)
    {
        // Station origins coincide with the character's planted feet.
        Transform At() => CraftGroup(root,task.ToString(),Vector3.zero);
        Transform Block(Transform parent,string key,float x,float y,float z,float w,float h,float d) =>
            Piece(PrimitiveType.Cube,key,new Vector3(x,y,z),new Vector3(w,h,d),parent);
        void Tier(Transform parent,string key,float y,float radius,float height) =>
            Piece(PrimitiveType.Cylinder,key,new Vector3(0,y,.86f),new Vector3(2*radius,height,2*radius),parent);

        if (task==Activity.RepairLocks)
        {
            var bench = At();
            BraceBench(bench,.84f,.54f,.17f);
            foreach (float x in new[]{-.54f,.54f})
            {
                Block(bench,"YardOak",x,.39f,.84f,.145f,.78f,.45f);
                Block(bench,"FigIron",x,.14f,.84f,.16f,.11f,.465f);
            }
            Block(bench,"YardCedar",0,.82f,.84f,1.48f,.12f,.73f);
            BenchFasteners(bench,.886f,.84f,.68f,.30f);
            StationArt.Bench(bench,.84f,1.66f,.88f,.77f);
            StationArt.Fit(bench,"Lantern",new Vector3(.51f,1.12f,.82f),new Vector3(.19f,.44f,.19f));
            Block(bench,"FigLeather",0,.89f,.84f,1.3f,.02f,.67f);
            Block(bench,"FigCoal",0,.94f,.8f,.64f,.10f,.44f);
            Block(bench,"FigBrass",0,1.02f,.8f,.43f,.08f,.31f);
            Block(bench,"FigSole",0,1.061f,.8f,.063f,.008f,.15f);
            foreach (float x in new[]{-.12f,.12f})
                Block(bench,"FigSilver",x,1.025f,1.025f,.055f,.06f,.23f);
            Block(bench,"FigSilver",0,1.025f,1.14f,.29f,.06f,.055f);
            for (int i=0;i<3;i++)
            {
                Block(bench,"FigSilver",-.55f+i*.095f,.92f,.85f,.043f,.04f,.35f);
                Block(bench,"FigHide",-.55f+i*.095f,.92f,.655f,.068f,.068f,.16f);
            }
            mallet = CraftGroup(root,"Locksmith hammer",Vector3.zero);
            Block(mallet,"FigOak",0,.145f,0,.057f,.54f,.057f);
            Block(mallet,"FigIron",0,.4f,0,.145f,.144f,.29f);
            Block(mallet,"FigBrass",0,.4f,0,.155f,.155f,.075f);
            for (int i=0;i<filings.Length;i++)
                filings[i] = Piece(PrimitiveType.Cube,"FigSun",Vector3.zero,Vector3.zero,bench);
        }
        if (task==Activity.Lockpicking)
        {
            var box = At();
            Block(box,"YardWalnut",0,.16f,.9f,1.08f,.32f,.51f);
            for (int row=0;row<4;row++)
                Block(box,"YardCedar",0,.352f+row*.102f,.9f,1.22f,.098f,.66f);
            Block(box,"YardIron",0,.711f,.9f,1.17f,.012f,.61f);
            for (int i=0;i<9;i++)
                Piece(PrimitiveType.Cylinder,i%2==0?"FigSun":"FigBrass",
                    new Vector3(.41f*Sin(i*2.4f),.719f+i*.002f,.9f+.175f*Cos(i*2.4f)),
                    new Vector3(.205f,.02f,.205f),box);
            lid = CraftGroup(box,"Hinged lid",new Vector3(0,.71f,1.23f));
            Block(lid,"YardWalnut",0,.105f,-.33f,1.22f,.21f,.66f);
            Block(lid,"FigLeather",0,.23f,-.33f,1.22f,.08f,.48f);
            foreach (float x in new[]{-.47f,.47f})
            {
                Block(box,"FigBrass",x,.505f,.9f,.095f,.41f,.686f);
                Block(lid,"FigBrass",x,.143f,-.33f,.095f,.286f,.686f);
                foreach (float y in new[]{.37f,.5f,.63f})
                    Piece(PrimitiveType.Sphere,"YardIron",new Vector3(x,y,.551f),Vector3.one*.042f,box);
            }
            // Hinge pins stay at the lid pivot during the lock animation.
            foreach(float x in new[]{-.47f,.47f})
            {
                var pin=Piece(PrimitiveType.Cylinder,"FigIron",new Vector3(x,.71f,1.23f),
                    new Vector3(.065f,.14f,.065f),box);
                pin.localRotation=Quaternion.Euler(0,0,90);
            }
            Block(box,"FigBrass",0,.612f,.55f,.235f,.196f,.052f);
            Block(box,"FigSole",0,.62f,.519f,.046f,.105f,.014f);
            StationArt.Fit(box,"Lock",new Vector3(0,.605f,.495f),new Vector3(.22f,.28f,.11f));
            lockpick = Piece(PrimitiveType.Cylinder,"FigSilver",Vector3.zero,Vector3.zero,box);
        }
        if (task==Activity.Appraisal)
        {
            var stand = At();
            Tier(stand,"YardStone",.085f,.46f,.17f);
            Tier(stand,"FigBrass",.185f,.38f,.045f);
            Tier(stand,"YardFlint",.475f,.27f,.54f);
            for (int j=0;j<12;j++)
            {
                float a=j*PI/6;
                Piece(PrimitiveType.Cylinder,"YardStone",new Vector3(.264f*Sin(a),.47f,.86f+.264f*Cos(a)),
                    new Vector3(.061f,.53f,.061f),stand);
            }
            StationArt.Fit(stand,"Plinth",new Vector3(0,.38f,.86f),new Vector3(.77f,.76f,.77f),0,true);
            Tier(stand,"FigBrass",.77f,.38f,.055f);
            Tier(stand,"YardFlint",.85f,.47f,.12f);
            Tier(stand,"FigBrass",.911f,.414f,.021f);
            Tier(stand,"FigCoal",.922f,.38f,.012f);
            for (int i=0;i<12;i++)
            {
                float a=i*PI/6;
                Block(stand,i%3==0 ? "FigSun" : "FigBrass",.32f*Sin(a),.93f,.86f+.32f*Cos(a),
                    .021f,.009f,i%3==0 ? .10f : .052f).localRotation=Quaternion.Euler(0,30*i,0);
            }
            jewel = CraftGroup(stand,"Celestial relic",Vector3.zero);
            var quartz=Piece(PrimitiveType.Cube,"FigTeal",Vector3.zero,Vector3.one,jewel);
            quartz.name="Cut beryl";
            quartz.GetComponent<MeshFilter>().sharedMesh=Gem();
            foreach (int s in new[]{-1,1})
                Block(jewel,"FigBrass",0,.26f*s,0,.125f,.125f,.125f).localRotation = Quaternion.Euler(35,0,45);
            StationArt.Fit(jewel,"Crystal",Vector3.zero,new Vector3(.56f,.68f,.56f),0,true);
        }
        if (task==Activity.Warding)
        {
            var dais = At();
            if (portable) Tier(dais,"YardFlint",.046f,.72f,.092f);
            wardSeal = CraftGroup(dais,"Eightfold ward",new Vector3(-.88f,1.24f,.98f));
            var glow=new Material(Resources.Load<Shader>("Courtyard/Selection"));
            glow.SetFloat("_Ward",1);
            for (int i=0;i<6;i++)
            {
                var orbit=CraftGroup(wardSeal,"Ward thread",Vector3.zero).gameObject.AddComponent<LineRenderer>();
                orbit.useWorldSpace=false;
                orbit.loop=true;
                orbit.sharedMaterial=glow;
                orbit.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                orbit.startColor=orbit.endColor=i%2==0 ? new Color(.34f,1,.94f) : new Color(1,.89f,.58f);
                orbit.widthMultiplier=i==0 ? .019f : .009f;
                orbit.positionCount=96;
                for (int j=0;j<96;j++)
                {
                    float a=j*PI/48;
                    float r=i==0 ? .69f : .60f+.13f*Cos(3*a+i*1.35f);
                    orbit.SetPosition(j,new Vector3(r*Cos(a),r*Sin(a),.09f*Sin(i+4*a)));
                }
            }
        }
        if (task==Activity.Appraisal || task==Activity.Warding)
        {
            for (int i=0;i<spell.Length;i++)
            {
                spell[i] = Piece(PrimitiveType.Quad,"FigLilac",Vector3.zero,Vector3.zero,root);
                spell[i].rotation = Quaternion.Euler(39,-23,0);
                var renderer = spell[i].GetComponent<Renderer>();
                if (task==Activity.Warding)
                {
                    if (i==0)
                    {
                        renderer.sharedMaterial=new Material(Arcane);
                        renderer.sharedMaterial.SetColor("_ColorRGBA",new Color(.17f,.91f,1,.65f));
                    }
                    else renderer.sharedMaterial=spell[0].GetComponent<Renderer>().sharedMaterial;
                }
                else renderer.sharedMaterial = Arcane;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    static Mesh beryl;
    static Mesh Gem()
    {
        if (beryl) return beryl;
        var points=new System.Collections.Generic.List<Vector3>();
        var triangles=new System.Collections.Generic.List<int>();
        Vector3 Ring(int k,float y) => new Vector3(.19f*Sin(k*PI/4),y,.19f*Cos(k*PI/4));
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            int start=points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
        }
        for (int k=0;k<8;k++)
        {
            var a=Ring(k,-.07f); var b=Ring(k+1,-.07f);
            var c=Ring(k,.07f); var d=Ring(k+1,.07f);
            Face(a,b,c); Face(b,d,c);
            Face(c,d,Vector3.up*.26f); Face(b,a,Vector3.down*.26f);
        }
        beryl=new Mesh {name="Beryl facets"};
        beryl.SetVertices(points);
        beryl.SetTriangles(triangles,0);
        beryl.RecalculateNormals();
        return beryl;
    }

    void CraftReset(Activity task)
    {
        if (task==Activity.Lockpicking)
        {
            lid.localRotation = Quaternion.identity;
            lockpick.localScale = Vector3.zero;
        }
        if (task==Activity.RepairLocks)
        {
            mallet.localScale = Vector3.zero;
            foreach (var chip in filings) chip.localScale = Vector3.zero;
        }
        if (task==Activity.Appraisal)
        {
            jewel.localPosition = new Vector3(0,1.29f,.86f);
            jewel.localRotation = Quaternion.identity;
        }
        if (task==Activity.Warding) wardSeal.localScale = Vector3.zero;
        if (riverStaff) riverStaff.localScale=Vector3.zero;
        if (jewel || wardSeal) foreach (var spark in spell) spark.localScale = Vector3.zero;
    }

    void CraftEffects(Walker actor, Activity task)
    {
        float t = actor.Seconds, pulse = actor.Motion.Impact;
        var wrist = actor.Motion.EffectPoint;
        if (task == Activity.RepairLocks)
        {
            mallet.localScale = Vector3.one;
            mallet.SetPositionAndRotation(wrist,actor.Motion.MalletGrip);
            for (int i=0;i<filings.Length;i++)
            {
                float a = i*2.4f;
                var chip = filings[i];
                chip.localPosition = new Vector3(0,1.08f,.8f) +
                    new Vector3(.31f*Sin(a),.28f+.13f*Cos(a),.19f*Cos(a))*(1-pulse);
                chip.localScale = new Vector3(.035f,.095f,.035f)*pulse;
                chip.localRotation = Quaternion.Euler(0,0,i*64+pulse*94);
            }
        }
        else if (task == Activity.Lockpicking)
        {
            lid.localRotation = Quaternion.Euler(FigureMotion.LidAngle*pulse,0,0);
            var lockFace = actor.Root.TransformPoint(0,.62f,.51f);
            lockpick.position = (wrist+lockFace)*.5f;
            lockpick.up = lockFace-wrist;
            lockpick.localScale = new Vector3(.032f,(wrist-lockFace).magnitude*.5f,.032f)*(1-SmoothStep(0,1,pulse));
        }
        else if (task == Activity.Appraisal || task == Activity.Warding)
        {
            bool inspect = task == Activity.Appraisal;
            if (inspect)
            {
                jewel.localPosition += Vector3.up*(pulse*.56f);
                jewel.localRotation = Quaternion.Euler(10*Sin(3*t),t*118,0);
            }
            else
            {
                bool study=actor.Motion.Practice(root,ref riverStaff,t);
                if (study)
                {
                    pulse=actor.Motion.Impact;
                    wrist=riverStaff.TransformPoint(0,1.86f,0);
                }
                wardSeal.localScale = Vector3.one*(study ? pulse : .45f+.55f*pulse);
                wardSeal.rotation = actor.Root.rotation*Quaternion.Euler(0,-37,t*48);
            }
            var center = inspect ? jewel.position : wardSeal.position;
            for (int i=0;i<spell.Length;i++)
            {
                float a = t*2.6f+i*PI*.25f;
                float r = inspect ? .43f : .65f;
                var orbit = inspect ? new Vector3(Cos(a),.38f*Sin(a*2),Sin(a)) :
                    Quaternion.Inverse(actor.Root.rotation)*wardSeal.rotation*new Vector3(Cos(a),Sin(a),0)*wardSeal.localScale.x;
                spell[i].position = center + actor.Root.rotation * (orbit*r);
                float size = .27f+.17f*Sin(t*6+i*1.5f);
                if (i==0 || i==1)
                {
                    spell[i].position = i==0 ? center : inspect ? center+Vector3.up*.33f : wrist;
                    size = inspect ? (i==0 ? 1.85f : .8f) : (i==0 ? .6f : .43f);
                }
                if (!inspect && i!=1) size*=pulse;
                spell[i].localScale = Vector3.one*(size*(.48f+.52f*pulse));
            }
        }
    }
}
