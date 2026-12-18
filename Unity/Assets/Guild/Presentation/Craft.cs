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
    Transform mallet, lockpick, lid, jewel, wardSeal;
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
            foreach (float x in new[]{-.54f,.54f})
            {
                Block(bench,"YardOak",x,.39f,.84f,.145f,.78f,.45f);
                Block(bench,"FigIron",x,.14f,.84f,.16f,.11f,.465f);
            }
            Block(bench,"YardCedar",0,.82f,.84f,1.48f,.12f,.73f);
            Block(bench,"YardSea",0,.89f,.84f,1.3f,.02f,.67f);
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
            Block(box,"FigWine",0,.505f,.9f,1.22f,.41f,.66f);
            Block(box,"YardIron",0,.711f,.9f,1.17f,.012f,.61f);
            for (int i=0;i<9;i++)
                Piece(PrimitiveType.Cylinder,i%2==0?"FigSun":"FigBrass",
                    new Vector3(.41f*Sin(i*2.4f),.719f+i*.002f,.9f+.175f*Cos(i*2.4f)),
                    new Vector3(.205f,.02f,.205f),box);
            lid = CraftGroup(box,"Hinged lid",new Vector3(0,.71f,1.23f));
            Block(lid,"FigWine",0,.105f,-.33f,1.22f,.21f,.66f);
            Block(lid,"FigLeather",0,.23f,-.33f,1.22f,.08f,.48f);
            foreach (float x in new[]{-.47f,.47f})
            {
                Block(box,"FigBrass",x,.505f,.9f,.095f,.41f,.686f);
                Block(lid,"FigBrass",x,.143f,-.33f,.095f,.286f,.686f);
            }
            Block(box,"FigBrass",0,.612f,.55f,.235f,.196f,.052f);
            Block(box,"FigSole",0,.62f,.519f,.046f,.105f,.014f);
            lockpick = Piece(PrimitiveType.Cylinder,"FigSilver",Vector3.zero,Vector3.zero,box);
        }
        if (task==Activity.Appraisal)
        {
            var stand = At();
            Tier(stand,"FigCoal",.085f,.46f,.17f);
            Tier(stand,"FigBrass",.185f,.38f,.045f);
            Tier(stand,"FigPurple",.475f,.27f,.54f);
            Tier(stand,"FigBrass",.77f,.38f,.055f);
            Tier(stand,"FigCoal",.85f,.47f,.12f);
            Tier(stand,"FigSun",.918f,.39f,.025f);
            jewel = CraftGroup(stand,"Celestial relic",Vector3.zero);
            Block(jewel,"FigTeal",0,0,0,.34f,.34f,.34f).localRotation = Quaternion.Euler(35,0,45);
            Block(jewel,"FigJade",0,0,0,.31f,.31f,.31f).localRotation = Quaternion.Euler(35,45,45);
            foreach (int s in new[]{-1,1})
                Block(jewel,"FigBrass",0,.26f*s,0,.125f,.125f,.125f).localRotation = Quaternion.Euler(35,0,45);
        }
        if (task==Activity.Warding)
        {
            var dais = At();
            Tier(dais,"YardFlint",.046f,.72f,.092f);
            Tier(dais,"FigBrass",.103f,.66f,.027f);
            Tier(dais,"FigPurple",.125f,.61f,.025f);
            for (int i=0;i<8;i++)
            {
                float a = i*PI/4;
                Block(dais,"FigSun",.46f*Sin(a),.143f,.86f+.46f*Cos(a),.058f,.018f,.17f)
                    .localRotation = Quaternion.Euler(0,45*i,0);
            }
            wardSeal = CraftGroup(dais,"Eightfold ward",new Vector3(0,1.48f,.99f));
            // Two interlocking squares and an outer ring carrying eight gold stones.
            for (int i=0;i<8;i++)
            {
                var ray = CraftGroup(wardSeal,"Spoke",Vector3.zero);
                ray.localRotation = Quaternion.Euler(0,0,45*i);
                Block(ray,"FigLilac",0,.374f,0,.78f,.035f,.036f);
                Block(ray,"FigSun",0,.66f,0,.108f,.108f,.108f).localRotation = Quaternion.Euler(0,0,45);
                for (int j=0;j<3;j++)
                {
                    var rot = Quaternion.Euler(0,0,7.5f+15*j);
                    Piece(PrimitiveType.Cube,"FigLinen",rot*Vector3.up*.65f,
                        new Vector3(.177f,.028f,.032f),ray).localRotation = rot;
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
                renderer.sharedMaterial = Arcane;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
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
                wardSeal.localScale = Vector3.one*(.45f+.55f*pulse);
                // Tilt the ward into the fixed isometric view, away from the caster.
                wardSeal.rotation = Quaternion.Euler(26,-23-28*Sign(actor.Root.forward.x),t*48);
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
                    size = i==0 ? 1.85f : .8f;
                }
                spell[i].localScale = Vector3.one*(size*(.48f+.52f*pulse));
            }
        }
    }
}
