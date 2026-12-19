using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class FigureMotion
{
    // The bow, shaft and crate follow the solved hands, even at the limit of reach.
    public Vector3 OffHand { get; private set; }
    public float RangePhase { get; private set; }
    // String position at the end of the release, before the bow arm lowers.
    public Vector3 ReleasePoint => root.TransformPoint(-side*.145f,1.536f,.691f);

    bool RangePose(Activity task, float seconds)
    {
        bool shooting = task == Activity.Archery, carving = task == Activity.Fletching;
        bool lifting = task == Activity.Freight, swinging = task == Activity.HeavyAxe;
        if (!shooting && !carving && !lifting && !swinging) return false;
        shield.gear?.Show(false);
        sword.gear?.Show(swinging && id=="bora");
        float t = RangePhase = Repeat(seconds / (shooting ? 2.2f : carving ? 2.6f : lifting ? 2.45f : 1.75f), 1);
        float lean, twist, nod;
        Vector3 shift, left, right;
        Quaternion grip = Quaternion.identity;
        if (shooting)
        {
            float aim = Smooth(.08f,.42f,t)*(1-Smooth(.75f,.98f,t));
            float pull = Smooth(.18f,.48f,t);
            float snap = Smooth(.58f,.64f,t)*(1-Smooth(.67f,.96f,t));
            shift = new Vector3(0,-.05f,.026f*aim);
            lean = 6-8*aim;
            twist = side*(29+23*aim);
            nod = 16-17*aim;
            right = new Vector3(-side*.145f,1.1f+.345f*aim,.57f+.33f*aim+.035f*snap);
            left = new Vector3(side*(-.145f+.49f*snap),right.y+.091f+.04f*snap,
                right.z-.235f-.455f*pull*(1-Smooth(.67f,.96f,t))-.16f*snap);
            // After release the draw hand follows through past the cheek.
            left.z = Max(.02f,left.z);
            Impact = pull*(1-Smooth(.58f,.62f,t));
        }
        else if (carving)
        {
            float check = Smooth(.56f,.74f,t)*(1-Smooth(.86f,1,t));
            float shave = .5f-.5f*Cos(10*PI*Min(t,.6f));
            shift = new Vector3(0,-.052f,.016f);
            lean = 19-22*check+5*shave;
            twist = side*(11*shave-6);
            nod = 22-17*check;
            right = new Vector3(-side*.19f,1.02f+.41f*check,.655f-.19f*check);
            left = right + new Vector3(side*(.33f+.21f*shave),.066f-.032f*shave-.05f*check,-.05f);
            Impact = check;
        }
        else if (lifting)
        {
            // Sit back under the load, drive with the legs and lower it slowly.
            float lift = Smooth(.17f,.52f,t)*(1-Smooth(.63f,.97f,t));
            float rise = Smooth(.12f,.47f,t)*(1-Smooth(.62f,.94f,t));
            shift = new Vector3(0,-.28f+.245f*rise,.06f*(1-rise));
            lean = 36-42*lift;
            twist = 0;
            nod = 3-11*Sin(t*PI);
            left = new Vector3(side*.365f,.56f+.66f*lift,.69f-.235f*lift);
            right = new Vector3(-left.x,left.y,left.z);
        }
        else
        {
            float raise = Smooth(.02f,.38f,t)*(1-Smooth(.41f,.58f,t));
            float hit = Smooth(.41f,.58f,t)*(1-Smooth(.65f,.97f,t));
            Impact = Smooth(.55f,.58f,t)*(1-Smooth(.58f,.73f,t));
            shift = new Vector3(0,-.065f-.09f*hit,.09f*hit);
            lean = 4-11*raise+29*hit;
            twist = side*(10*raise-19*hit);
            nod = 12-.65f*lean;
            // Turn the model's broad blade edge-on to the practice post.
            grip = Quaternion.Euler(35-45*raise+27*hit,0,-side*39*raise)
                 * Quaternion.Euler(0,90,0)
                 * Quaternion.FromToRotation(new Vector3(.15f*side,1,0),Vector3.up);
            left = new Vector3(side*(.19f-.045f*raise-.18f*hit),1.27f+.47f*raise-.26f*hit,.45f-.067f*raise+.14f*hit);
            right = left-grip*new Vector3(.15f*side,1,0)*.215f;
        }

        Quaternion spine = Quaternion.Euler(lean,twist,0);
        Vector3 middle = chest.origin + shift;
        Vector3 Mount(Part part) => middle + spine*(part.origin-chest.origin);
        pelvis.Set(pelvis.origin+shift,Quaternion.Euler(0,.32f*twist,0));
        chest.Set(middle,spine);
        head.Set(Mount(head),Quaternion.Euler(lean+nod,.08f*twist,0));
        if (cape != null) cape.Set(Mount(cape),Quaternion.Euler(9+Max(0,lean),.68f*twist,0));
        void Brace(Limb leg, float sign)
        {
            float stagger = shooting ? -.16f : swinging ? .15f : 0;
            Vector3 offset = new Vector3(sign*side*(lifting || swinging ? .11f : .046f),0,sign*stagger);
            leg.Reach(leg.upper.origin+shift,leg.end.origin+offset,
                new Vector3(sign*side*(lifting ? .85f : .28f),0,1),Quaternion.Euler(0,sign*side*13,0));
        }
        Brace(legL,1);
        Brace(legR,-1);
        var pole = shooting ? new Vector3(side,.17f,-1) : new Vector3(side,-1,-.55f);
        EffectPoint = root.TransformPoint(sword.Reach(Mount(sword.upper),left,pole,grip));
        if (swinging && id!="bora") heavyAxe.Set(root.InverseTransformPoint(EffectPoint),grip);
        OffHand = root.TransformPoint(shield.Reach(Mount(shield.upper),right,new Vector3(-side,-1,-.45f),grip));
        return true;
    }
}

sealed partial class Workshop
{
    Transform crateLoad, practicePost, shaft, knife, longbow;
    readonly Transform[] bowParts = new Transform[14];
    readonly Transform[] chips = new Transform[6];

    void RangeStations(Activity task)
    {
        Transform Group(string label)
        {
            Transform g = new GameObject(label).transform;
            g.SetParent(root,false);
            g.SetPositionAndRotation(root.position,root.rotation);
            return g;
        }
        const PrimitiveType box = PrimitiveType.Cube, rod = PrimitiveType.Cylinder;
        if (task==Activity.Fletching)
        {
            var bench = Group("Fletcher's bench");
            BraceBench(bench,.78f,.56f,.22f);
            foreach (int i in new[]{-1,1})
            {
                foreach (float z in new[]{.56f,1f})
                    Piece(box,"YardOak",new Vector3(i*.56f,.42f,z),new Vector3(.11f,.84f,.11f),bench);
                Piece(box,"YardPine",new Vector3(0,.85f,.78f+i*.16f),new Vector3(1.44f,.10f,.31f),bench);
                Piece(box,"YardWalnut",new Vector3(i*.4f,.936f,.68f),new Vector3(.075f,.072f,.25f),bench);
            }
            BenchFasteners(bench,.906f,.78f,.65f,.29f);
            StationArt.Bench(bench,.78f,1.62f,.90f,.69f);
            Piece(box,"FigPine",new Vector3(0,.91f,.955f),new Vector3(1.23f,.021f,.26f),bench);
            for (int j=0;j<3;j++)
            {
                float z = .88f+.078f*j;
                Piece(rod,"FigFlax",new Vector3(0,.956f,z),new Vector3(.023f,.95f,.023f),bench)
                    .localRotation=Quaternion.Euler(0,0,90);
                for (int vane=0;vane<3;vane++)
                    Piece(box,"FigLinen",new Vector3(.36f,.956f,z),new Vector3(.146f,.055f,.005f),bench)
                        .localRotation=Quaternion.Euler(60*vane,0,0);
                Piece(box,"FigIron",new Vector3(-.47f,.956f,z),Vector3.one*.062f,bench).localEulerAngles = new Vector3(0,45,0);
            }
            knife = Group("Feather knife");
            Piece(rod,"FigHide",Vector3.up*.054f,new Vector3(.05f,.19f,.05f),knife);
            Piece(box,"FigSilver",new Vector3(0,-.06f,.04f),new Vector3(.022f,.087f,.14f),knife);
            RealGear.AttachGroup(knife,"knife");
        }
        if (task==Activity.Archery || task==Activity.Fletching)
        {
            shaft = Group("Flight arrow");
            Piece(rod,"FigSun",Vector3.forward*.45f,new Vector3(.036f,.9f,.036f),shaft).localEulerAngles = new Vector3(90,0,0);
            Piece(box,"FigIron",Vector3.forward*.9f,new Vector3(.085f,.04f,.085f),shaft).localEulerAngles = new Vector3(0,45,0);
            for (int j=0;j<3;j++)
            {
                var q = Quaternion.Euler(0,0,j*120);
                Piece(box,j==0?"FigLinen":"FigRed",q*new Vector3(0,.032f,.115f),
                    new Vector3(.019f,.072f,.16f),shaft).localRotation = q*Quaternion.Euler(14,0,0);
            }
            RealGear.AttachGroup(shaft,"arrow");
        }
        if (task==Activity.Archery)
        {
            longbow = Group("Yew bow");
            for (int i=0;i<bowParts.Length;i++)
                bowParts[i] = Piece(rod,i>=12?"FigLinen":i==5 || i==6?"FigBrass":"FigOak",
                    Vector3.zero,Vector3.one,longbow);
        }
        if (task==Activity.Freight)
        {
            var pallet = Group("Freight pallet");
            for (int j=-1;j<=1;j++)
            {
                Piece(box,"YardWalnut",new Vector3(j*.36f,.135f,.69f),new Vector3(.16f,.27f,.6f),pallet);
                Piece(box,"YardPine",new Vector3(0,.3f,.69f+j*.222f),new Vector3(.99f,.06f,.214f),pallet);
            }
            crateLoad = Group("Guild cargo");
            if (StationArt.Fit(crateLoad,"Crate",Vector3.zero,new Vector3(.72f,.46f,.46f))) return;
            for (int plank=0;plank<5;plank++)
                Piece(box,"YardCedar",new Vector3((plank-2)*.137f,0,0),new Vector3(.133f,.44f,.44f),crateLoad);
            foreach (int i in new[]{-1,1})
            {
                Piece(box,"FigBrass",new Vector3(i*.238f,0,0),new Vector3(.064f,.46f,.462f),crateLoad);
                Piece(box,"YardWalnut",new Vector3(0,i*.174f,0),new Vector3(.71f,.075f,.45f),crateLoad);
                Piece(box,"FigIron",new Vector3(i*.35f,0,0),new Vector3(.055f,.08f,.24f),crateLoad);
                Piece(box,"FigSun",new Vector3(0,0,i*.225f),new Vector3(.135f,.135f,.02f),crateLoad)
                    .localEulerAngles = new Vector3(0,0,45);
            }
        }
        if (task==Activity.HeavyAxe)
        {
            practicePost = Group("Banded practice post");
            practicePost.position += practicePost.forward*1.23f;
            Piece(rod,"YardOak",Vector3.up*.52f,new Vector3(.47f,1.04f,.47f),practicePost);
            Piece(rod,"YardEndgrain",Vector3.up*1.045f,new Vector3(.46f,.014f,.46f),practicePost);
            foreach (float y in new[]{.13f,.82f})
                Piece(rod,"FigIron",Vector3.up*y,new Vector3(.5f,.094f,.5f),practicePost);
            foreach (int i in new[]{-1,1})
                Piece(box,"FigRed",Vector3.up*1.056f,new Vector3(.052f,.01f,.36f),practicePost)
                    .localEulerAngles = new Vector3(0,i*45,0);
            for (int j=0;j<chips.Length;j++)
                chips[j] = Piece(box,j%2==0?"FigSun":"YardEndgrain",Vector3.zero,Vector3.zero,root);
        }
    }

    void RangeReset(Activity task)
    {
        if (task==Activity.Freight) crateLoad.localPosition = new Vector3(0,.56f,.69f);
        if (task==Activity.HeavyAxe)
        {
            practicePost.localRotation = Quaternion.identity;
            foreach (var chip in chips) chip.localScale = Vector3.zero;
        }
        if (shaft) shaft.localScale = Vector3.zero;
        if (longbow) longbow.localScale = Vector3.zero;
        if (knife) knife.localScale = Vector3.zero;
    }

    void RangeEffects(Walker actor, Activity task)
    {
        var pose = actor.Motion;
        float t = pose.RangePhase;
        Vector3 left = pose.EffectPoint, right = pose.OffHand;
        if (task == Activity.Freight)
            crateLoad.position = .5f*(left+right);
        else if (task == Activity.HeavyAxe)
        {
            practicePost.localRotation *= Quaternion.Euler(3*pose.Impact,0,0);
            float age = (t-.58f)*1.75f;
            if (age<0 || age>.46f) return;
            for (int j=0;j<chips.Length;j++)
            {
                float a = j*2.4f;
                var chip = chips[j];
                chip.position = practicePost.position + Vector3.up*1.05f
                    + new Vector3(Sin(a)*1.6f,1.6f+.28f*j-5*age,Cos(a)*1.6f)*age;
                chip.rotation = Quaternion.Euler(a*70,age*360,j*89+age*670);
                chip.localScale = new Vector3(.04f,.04f,.15f)*(1-age/.46f);
            }
        }
        else if (task == Activity.Fletching)
        {
            knife.localScale = shaft.localScale = Vector3.one;
            Vector3 line = Vector3.ProjectOnPlane(right-left,Vector3.up).normalized;
            shaft.SetPositionAndRotation(right-line*.67f,Quaternion.LookRotation(line)
                * Quaternion.Euler(0,0,720*t));
            knife.SetPositionAndRotation(left,actor.Root.rotation*Quaternion.Euler(-12,0,-34*pose.Impact));
        }
        else if (task == Activity.Archery)
        {
            // Flex both limbs with the draw and snap the string back on release.
            longbow.localScale = shaft.localScale = Vector3.one;
            longbow.SetPositionAndRotation(right,actor.Root.rotation);
            Vector3 nock = t < .58f ? left : right + longbow.rotation*new Vector3(0,.091f,-.235f-.455f*pose.Impact);
            Vector3 Tip(float u) => new Vector3(.17f*u,(.755f-.05f*pose.Impact)*u,-(.235f+.105f*pose.Impact)*u*u);
            for (int i=0;i<bowParts.Length;i++)
            {
                var segment = bowParts[i];
                Vector3 a = Tip(i<12 ? i/6f-1 : i==12 ? -1 : 1);
                Vector3 b = i<12 ? Tip((i+1)/6f-1) : longbow.InverseTransformPoint(nock);
                segment.localPosition = .5f*(a+b);
                segment.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
                float thickness = i<12 ? .057f : .016f;
                segment.localScale = new Vector3(thickness,(b-a).magnitude*.51f,thickness);
            }
            float flight = Clamp01((t-.62f)/.142f);
            // The shaft pivots around the nock. Offset the landing point by
            // its length along the final tangent so the tip hits the bullseye.
            Vector3 start = t<.62f ? nock : pose.ReleasePoint;
            Vector3 arc = Vector3.up*.34f;
            Vector3 end = bullseye-(bullseye-start-arc).normalized*.94f;
            Vector3 path = Vector3.Lerp(start,end,flight)+arc*(flight*(1-flight));
            Vector3 direction = end-start+arc*(1-2*flight);
            shaft.SetPositionAndRotation(path,Quaternion.LookRotation(direction));
        }
    }
}
