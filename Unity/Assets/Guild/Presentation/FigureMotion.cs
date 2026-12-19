using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

// Sample in character space (+Z forward, metres). No events, accumulated time
// or simulation writes. A paused frame can be sampled repeatedly without drift.
sealed partial class FigureMotion
{
    public Fatigue Strain;
    public bool Resting, Camping;
    Transform stool;
    public float Impact { get; private set; }
    public Vector3 EffectPoint { get; private set; }

    // Preserve any FBX axis conversion on the mesh, separate from pose rotation.
    sealed class Part
    {
        readonly Transform mesh;
        readonly Quaternion bind;
        public Transform Node => mesh;
        public Quaternion Turn => mesh.localRotation * Quaternion.Inverse(bind);
        public readonly Vector3 origin;

        public Part(Transform root, Transform part)
        {
            mesh = part;
            mesh.SetParent(root, true);
            origin = mesh.localPosition;
            bind = mesh.localRotation;
        }

        public void Show(bool visible)
        {
            if (mesh.gameObject.activeSelf != visible) mesh.gameObject.SetActive(visible);
        }

        public void Set(Vector3 position, Quaternion rotation) =>
            mesh.SetLocalPositionAndRotation(position, rotation * bind);
    }

    sealed class Limb
    {
        public readonly Part upper, lower, end, gear;
        readonly Vector3 first, second;
        readonly float a, b;

        public Limb(Part upper, Part lower, Part end, Part gear = null)
        {
            this.upper = upper;
            this.lower = lower;
            this.end = end;
            this.gear = gear;
            first = lower.origin - upper.origin;
            second = end.origin - lower.origin;
            a = first.magnitude;
            b = second.magnitude;
        }

        // Solve the triangle from the requested wrist/ankle position and the
        // preferred bend direction. Clamp reach so the joints stay connected.
        public Vector3 Reach(Vector3 start, Vector3 target, Vector3 bend, Quaternion rotation)
        {
            Vector3 axis = (target - start).normalized;
            float d = Clamp(Vector3.Distance(start, target), Abs(a-b)+.001f, a+b);
            float along = (a*a - b*b + d*d)/(2*d);
            Vector3 normal = Vector3.ProjectOnPlane(bend, axis).normalized;
            Vector3 joint = start + axis*along + normal*Sqrt(Max(0, a*a-along*along));
            Vector3 tip = start + axis*d;
            upper.Set(start, Quaternion.FromToRotation(first, joint-start));
            lower.Set(joint, Quaternion.FromToRotation(second, tip-joint));
            end.Set(tip, rotation);
            gear?.Set(tip, rotation);
            return tip;
        }

        public void Swing(Vector3 shoulder, Quaternion swing, Quaternion grip)
        {
            upper.Set(shoulder, swing);
            lower.Set(shoulder + swing*first, swing);
            Vector3 hand = shoulder + swing*(first+second);
            end.Set(hand, grip);
            gear?.Set(hand, grip);
        }
    }

    readonly Transform root;
    readonly Dictionary<string,Material> paints;
    Transform Prop(Transform parent,PrimitiveType shape,string key,Vector3 localPosition,Vector3 size) =>
        CourtyardWorld.MakePiece(shape,paints[key],localPosition,size,parent);
    readonly string id;
    readonly Part pelvis, chest, head, cape, axe, healStaff, wardStaff, heavyAxe;
    readonly bool fighter;
    readonly Limb sword, shield, legL, legR;
    readonly float side, phase;
    const float Stride = 1.30f;

    public FigureMotion(Transform root, string id, Dictionary<string,Material> paints,bool mercenary=false)
    {
        this.paints = paints;
        this.root = root;
        this.id = id;
        canTransform = !mercenary && id=="tara";
        var parts = new Dictionary<string, Part>();
        foreach (var item in root.GetComponentsInChildren<MeshRenderer>(true))
            if (item.name.StartsWith(id + "_"))
                parts.Add(item.name.Substring(id.Length+1), new Part(root, item.transform));
        pelvis = parts["Pelvis"];
        chest = parts["Chest"];
        head = parts["Head"];
        parts.TryGetValue("Cape", out cape);
        fighter = parts.TryGetValue("ChopAxe", out axe);
        if (!fighter) parts.TryGetValue("BorrowedAxe", out axe);
        parts.TryGetValue("HealStaff",out healStaff);
        parts.TryGetValue("WardStaff",out wardStaff);
        parts.TryGetValue("HeavyAxe",out heavyAxe);
        Limb Arm(string s) => new Limb(parts["Arm"+s], parts["Forearm"+s], parts["Hand"+s],
            parts.TryGetValue("Gear"+s, out var gear) ? gear : null);
        Limb Leg(string s) => new Limb(parts["Thigh"+s], parts["Shin"+s], parts["Foot"+s]);
        sword = Arm("L");
        shield = Arm("R");
        legL = Leg("L");
        legR = Leg("R");
        side = Sign(sword.upper.origin.x);
        phase = (id[0]*13 + id[1]*7) % 37 * .17f;
    }

    static float Smooth(float from, float to, float t) =>
        SmoothStep(0, 1, InverseLerp(from, to, t));

    public void Pose(Activity task, float seconds, float distance, float walkWeight)
    {
        PoseParts(task,seconds,distance,walkWeight);
        string clip = walkWeight>.1f ? "Walk" :
            task==Activity.Shields ? "Block" :
            task==Activity.Warding || task==Activity.Restoration ? "Cast" : null;
        float sample = walkWeight>.1f ? distance/Stride : seconds/(task==Activity.Shields ? 1.18f : 1.83f);
        DressRanger(clip,Mathf.Repeat(sample,1),walkWeight>.1f ? .35f*walkWeight : .18f);
    }

    void PoseParts(Activity task, float seconds, float distance, float walkWeight)
    {
        bool sitting = Resting && Camping;
        if (sitting && !stool)
        {
            stool=Prop(root,PrimitiveType.Cylinder,"YardCedar",new Vector3(0,.21f,-.12f),new Vector3(.55f,.42f,.55f));
            Prop(stool,PrimitiveType.Cylinder,"YardEndgrain",new Vector3(0,1,0),new Vector3(1.04f,.07f,1.04f));
            StationArt.Fit(stool,"Cask",Vector3.zero,new Vector3(1,2,1),0,true);
        }
        if (stool) stool.gameObject.SetActive(sitting);
        float walk = Clamp01(walkWeight);
        if (walk > .1f) task = Activity.Idle;
        bool chop = task == Activity.Timber;
        bool bash = task == Activity.Shields;
        bool clinic = task == Activity.Clinic;
        bool cast = task == Activity.Restoration;
        bool guard = task == Activity.Gate;
        axe?.Show(chop);
        healStaff?.Show(cast);
        wardStaff?.Show(task==Activity.Warding);
        heavyAxe?.Show(task==Activity.HeavyAxe);
        if (activeKit!=null && fieldTask!=task) HideFieldKit();
        Impact = 0;
        EffectPoint = root.position;
        if (DrillPose(task,seconds) || FieldPose(task,seconds) || CraftPose(task,seconds) || RangePose(task,seconds)) return;
        bool relax = Resting && id!="sena" && id!="oleg";
        bool carryGear = !relax && !chop && !clinic && (!bash || fighter) && (!cast || id=="iva");
        sword.gear?.Show(carryGear);
        shield.gear?.Show(carryGear);

        float cycle = Repeat(distance / Stride, 1);
        float stride = Cos(2*PI*cycle)*walk;
        float sway = Sin(2*PI*cycle)*walk;
        float breath = Sin(seconds*2.24f + phase);
        float look = Sin(seconds*1.12f + phase);
        // Stay low during double support, rise as the free leg passes.
        var shift = new Vector3(.026f*side*sway, -.013f-.077f*stride*stride-.01f*walk, 0);
        float lean = 6*walk + 1.8f*breath;
        float twist = 10*side*stride + 3*look;
        float nod = 2*breath, glance = (guard ? 43 : 12)*look;
        float strike = 0, draw = 0, channel = 0;
        if (chop || bash)
        {
            float t = Repeat(seconds / (chop ? 1.48f : 1.18f), 1);
            // A prolonged windup, fast blow, brief hold and slower recovery.
            draw = Smooth(.02f,.38f,t) * (1-Smooth(.39f,.555f,t));
            strike = Smooth(.39f,.555f,t) * (1-Smooth(.62f,.94f,t));
            Impact = Smooth(.526f,.555f,t) * (1-Smooth(.555f,.72f,t));
            shift += new Vector3(0,-.04f-.065f*strike, .13f*strike-.036f*draw);
            lean = 7-12*draw+(chop ? 25 : 13)*strike;
            twist = side*(chop ? -10*draw : 29*strike-23*draw);
            nod = (chop ? 21 : -4)-lean*.7f;
            glance = -twist;
        }
        else if (clinic)
        {
            channel = 2*PI*seconds / 1.07f;
            lean = 22+5*Sin(channel);
            shift.y -= .04f;
            twist = 8*Cos(channel);
            nod = 19;
            Impact = Pow(Max(0, Sin(channel)), 3);
        }
        else if (cast)
        {
            channel = .5f-.5f*Cos(2*PI*seconds / 1.83f);
            lean = 6-14*channel;
            twist = side*12*channel;
            nod = 18-40*channel;
            Impact = channel*channel;
        }

        float stretch = .5f-.5f*Cos(seconds*1.52f+phase);
        bool weary = Strain.Body>=Prototype.Tired;
        bool thinking = Strain.Mind>=Prototype.Tired && Strain.Mind>=Strain.Body;
        if (relax)
        {
            if (sitting) shift += new Vector3(0,-.39f,-.12f);
            if (weary) breath = Sin(seconds*3.85f+phase);
            lean = (sitting ? 14 : weary ? 19 : 3) + (weary ? 6 : 3)*breath;
            shift.y += .025f*breath;
            nod = thinking ? 16*stretch : weary ? 10 : 3*breath;
            glance = 8*look;
        }
        else if (walk>0 && weary) { lean+=9*walk; nod+=6*walk; }
        Quaternion spine = Quaternion.Euler(lean, twist, 3*sway);
        Vector3 chestPos = chest.origin + shift + Vector3.up*(.009f*breath);
        Vector3 Mount(Part part) => chestPos + spine*(part.origin-chest.origin);
        pelvis.Set(pelvis.origin+shift, Quaternion.Euler(0,-7*side*stride,0));
        chest.Set(chestPos,spine);
        head.Set(Mount(head),spine*Quaternion.Euler(nod,glance,0));
        if (cape != null)
            cape.Set(Mount(cape),Quaternion.Euler(12*walk+4*stride+6+Max(0,lean)*.85f+breath, twist*.55f, sway*5));

        void Step(Limb leg, float u, float sign)
        {
            float swing = Clamp01(2*u-1);
            float lift = Sin(PI*swing);
            float z = u <= .5f ? .25f-u : -.25f + .5f*SmoothStep(0,1,swing);
            Vector3 offset = new Vector3(sign*side*(chop || bash ? .075f : 0),
                .153f*lift*walk, Stride*z*walk - sign*(bash ? .18f : chop ? .08f : 0));
            float tilt = (26-47*swing)*lift*walk;
            if (sitting) offset+=new Vector3(.072f*sign*side,0,.35f);
            leg.Reach(leg.upper.origin+shift, leg.end.origin+offset, Vector3.forward, Quaternion.Euler(tilt,0,0));
        }
        Step(legL, cycle, 1);
        Step(legR, Repeat(cycle+.5f,1), -1);

        Vector3 Reach(Limb arm, Vector3 point, Quaternion grip)
        {
            var pole = new Vector3(arm == sword ? side : -side,-1,-.65f);
            return arm.Reach(Mount(arm.upper), point, pole, grip);
        }

        if (relax)
        {
            // The knees carry the weight on a stool. Standing figures stretch
            // their shoulders, catch their breath or rub a temple.
            Vector3 hand = new Vector3(.32f*side,sitting ? .65f : .89f,sitting ? .37f : .28f);
            var left=hand;
            var right=new Vector3(-hand.x,hand.y,hand.z);
            if (thinking)
                left=Vector3.Lerp(hand,Mount(head)+new Vector3(.25f*side,.07f+.025f*breath,.12f),Smooth(.12f,.7f,stretch));
            else if (sitting)
            {
                left+=new Vector3(-.13f*side,.16f,.26f)*stretch;
                if (weary) left.y+=.05f*breath;
                right+=new Vector3(.13f*side,.16f,.26f)*stretch;
            }
            else if (!weary)
            {
                left=Vector3.Lerp(hand,new Vector3(.54f*side,1.95f,.16f),stretch);
                right=Vector3.Lerp(right,new Vector3(-.54f*side,1.95f,.16f),stretch);
            }
            else left.y+=.08f*breath;
            Reach(sword,left,Quaternion.identity);
            Reach(shield,right,Quaternion.identity);
        }
        else if (chop)
        {
            Quaternion swing = Quaternion.Euler(41-62*draw+49*strike, 0, 0);
            Vector3 center = new Vector3(0,1.18f+.54f*draw-.34f*strike, .51f-.17f*draw+.03f*strike);
            Vector3 grip = swing*Vector3.up*.094f;
            Vector3 top = Reach(sword, center+grip, swing);
            Vector3 bottom = Reach(shield, center-grip, swing);
            Vector3 middle = (top+bottom)*.5f;
            axe.Set(middle, swing);
            EffectPoint = root.TransformPoint(middle+swing*new Vector3(0,.50f,.20f));
        }
        else if (bash)
        {
            // Keep the blade clear of the shield and turn the boss square to the dummy.
            Reach(sword, new Vector3(.57f*side,1.1f+.22f*draw,.33f-.24f*strike),
                Quaternion.Euler(id=="milos" ? -59 : 8,side*15,0));
            var block = Quaternion.Euler(7,side*22,0);
            var punch = Reach(shield,new Vector3(-side*(.34f-.21f*strike),1.17f+.09f*draw,
                .49f-.14f*draw+.25f*strike),block);
            if (!fighter) GuardShield(punch,block);
            EffectPoint = root.TransformPoint(punch+Vector3.forward*.19f);
        }
        else if (clinic)
        {
            // Brace the bowl with one hand, rotate the other to grind herbs.
            Reach(shield,new Vector3(-side*.21f,1.02f,.69f),Quaternion.identity);
            var wrist = Reach(sword,new Vector3(side*(.08f+.12f*Cos(channel)),
                1.13f-.084f*Sin(channel),.69f+.08f*Sin(channel)),Quaternion.Euler(0,20*Cos(channel),0));
            EffectPoint = root.TransformPoint(wrist);
        }
        else if (cast)
        {
            Reach(sword,new Vector3(side*.33f,1.21f+.13f*channel,.46f),Quaternion.Euler(-20,0,0));
            Quaternion staff = Quaternion.Euler(8+15*channel,0,-side*6);
            var hand = Reach(shield,new Vector3(-side*.45f,1.23f+.41f*channel,.38f+.07f*channel),staff);
            if (id!="iva") healStaff.Set(hand,staff);
            EffectPoint = root.TransformPoint(hand+staff*Vector3.up*.81f);
        }
        else
        {
            // Keep the scout's shared scroll and long staffs steady while striding.
            float swing = id=="sena" ? 0 : stride*21;
            float carry = guard ? 20 : 0;
            void CarryStaff(Limb arm, float swingSign)
            {
                // Keep the ferrule planted during idle breathing. Lift it clear of
                // the ground during each pass of the trailing foot.
                var grip = arm.end.origin + new Vector3(0, .008f+.1f*walk, -.10f*stride*swingSign);
                Reach(arm,grip,Quaternion.Euler(9*walk-6*stride*swingSign,0,0));
            }
            if (id=="mira" || id=="oleg") CarryStaff(sword,1);
            else sword.Swing(Mount(sword.upper),spine*Quaternion.Euler(swing-carry,0,0),
                spine*Quaternion.Euler(.64f*swing-carry,0,0));
            if (id=="iva") CarryStaff(shield,-1);
            else shield.Swing(Mount(shield.upper),spine*Quaternion.Euler(-swing-carry,0,0),
                spine*Quaternion.Euler(-.64f*swing,0,0));
        }
    }
}
