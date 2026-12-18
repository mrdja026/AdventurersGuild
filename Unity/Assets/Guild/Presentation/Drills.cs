using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class FigureMotion
{
    // Per-figure tools allow several people to perform the same drill at once.
    // Construct them on first use and stow them as soon as the hero walks away.
    Transform buckler, spear, weightL, weightR, writL, writR, appeal, pennantL, pennantR, horn;
    Activity equipped;

    bool DrillPose(Activity task, float seconds)
    {
        if (task != equipped)
        {
            HideDrillTools();
            equipped = task;
        }
        switch (task)
        {
            case Activity.Patrol: Patrol(seconds); break;
            case Activity.Endurance: Circuit(seconds); break;
            case Activity.Mediation:
            case Activity.Persuasion:
            case Activity.CrewLead:
            case Activity.Rallying: Address(task,seconds); break;
            default: return false;
        }
        sword.gear?.Show(false);
        shield.gear?.Show(false);
        return true;
    }

    void HideDrillTools()
    {
        buckler?.gameObject.SetActive(false);
        spear?.gameObject.SetActive(false);
        weightL?.gameObject.SetActive(false);
        weightR?.gameObject.SetActive(false);
        writL?.gameObject.SetActive(false);
        writR?.gameObject.SetActive(false);
        appeal?.gameObject.SetActive(false);
        pennantL?.gameObject.SetActive(false);
        pennantR?.gameObject.SetActive(false);
        horn?.gameObject.SetActive(false);
    }

    Transform DrillTool(string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(root,false);
        return group;
    }

    static void Carry(Transform tool,Vector3 at,Quaternion rotation)
    {
        if (!tool.gameObject.activeSelf) tool.gameObject.SetActive(true);
        tool.SetLocalPositionAndRotation(at,rotation);
    }

    void GuardShield(Vector3 grip,Quaternion rotation)
    {
        if (!buckler)
        {
            buckler = DrillTool("Bridge watch shield");
            void Disc(float z,float diameter,float thickness,string paint) =>
                Prop(buckler,PrimitiveType.Cylinder,paint,new Vector3(0,0,z),
                    new Vector3(diameter,thickness,diameter)).localRotation = Quaternion.Euler(90,0,0);
            Disc(.106f,.694f,.065f,"FigBrass");
            Disc(.144f,.642f,.025f,"FigAzure");
            for (int i=0;i<4;i++)
            {
                Quaternion spin = Quaternion.Euler(0,0,45+90*i);
                Prop(buckler,PrimitiveType.Cube,"FigSun",spin*new Vector3(0,.165f,.16f),
                    new Vector3(.057f,.263f,.016f)).localRotation = spin;
            }
            Prop(buckler,PrimitiveType.Sphere,"FigBrass",new Vector3(0,0,.155f),new Vector3(.24f,.24f,.15f));
        }
        Carry(buckler,grip,rotation);
    }

    // Face the path with the hips, turn the shoulders independently and aim
    // both arms from the rotated sockets. Always attach tools to solved hands.
    void DrillBody(Vector3 shift, Quaternion hips, Quaternion spine, Quaternion gaze)
    {
        pelvis.Set(pelvis.origin+shift,hips);
        chest.Set(chest.origin+shift,spine);
        head.Set(chest.origin+shift+spine*(head.origin-chest.origin),gaze);
        cape?.Set(chest.origin+shift+spine*(cape.origin-chest.origin),spine*Quaternion.Euler(12,0,0));
    }

    Vector3 DrillArm(Limb arm,Vector3 shift,Quaternion spine,Vector3 goal,Quaternion grip)
    {
        Vector3 shoulder = chest.origin+shift+spine*(arm.upper.origin-chest.origin);
        return arm.Reach(shoulder,goal,spine*new Vector3(arm==sword ? side : -side,-1,-.68f),grip);
    }

    void Patrol(float seconds)
    {
        if (!spear)
        {
            spear = DrillTool("Watch spear");
            Prop(spear,PrimitiveType.Cylinder,"YardCedar",Vector3.zero,new Vector3(.055f,1.93f,.055f));
            Prop(spear,PrimitiveType.Cylinder,"FigBrass",Vector3.up*.905f,new Vector3(.08f,.15f,.08f));
            Prop(spear,PrimitiveType.Cube,"FigSilver",Vector3.up*1.06f,new Vector3(.2f,.2f,.042f))
                .localRotation = Quaternion.Euler(0,0,45);
        }
        // Two measured steps, look out over the parapet, then step back.
        // Each foot moves only during its own half of the stride.
        float cycle = Repeat(seconds/2.45f,2);
        float t = Repeat(cycle,1);
        float direction = cycle < 1 ? 1 : -1;
        float a = Smooth(0,.18f,t), b = Smooth(.18f,.36f,t);
        float c = Smooth(.63f,.81f,t), d = Smooth(.81f,1,t);
        float left = direction*.43f*(a-d), right = direction*.43f*(b-c);
        float scan = Smooth(.25f,.49f,t)*(1-Smooth(.55f,.77f,t));
        float stride = left-right;
        var shift = new Vector3(-side*.094f*stride,-.026f-.27f*stride*stride,(left+right)*.5f);
        var spine = Quaternion.Euler(3,side*(21*stride+18*direction*scan),0);
        DrillBody(shift,Quaternion.identity,spine,Quaternion.Euler(3,side*direction*56*scan,0));
        void Step(Limb leg,float z,float lift)
        {
            leg.Reach(leg.upper.origin+shift,leg.end.origin+new Vector3(0,.13f*lift,z),
                Vector3.forward,Quaternion.Euler(13*direction*lift,0,0));
        }
        Step(legL,left,Sin(PI*a)+Sin(PI*d));
        Step(legR,right,Sin(PI*b)+Sin(PI*c));
        var staffAngle = Quaternion.Euler(7+13*stride,0,-side*4);
        var hand = DrillArm(sword,shift,spine,shift+new Vector3(side*.454f,1.2f-.1f*scan,.32f-.3f*stride),staffAngle);
        Carry(spear,hand,staffAngle);
        var angle = Quaternion.Euler(5,-side*(23-16*scan),0);
        GuardShield(DrillArm(shield,shift,spine,shift+new Vector3(-side*.374f,1.15f+.11f*scan,.402f+.19f*stride),angle),angle);
        EffectPoint = root.TransformPoint(hand+staffAngle*Vector3.up*1.2f);
    }

    Transform HandWeight()
    {
        var bar = DrillTool("Banded hand weight");
        Prop(bar,PrimitiveType.Cylinder,"FigHide",Vector3.zero,new Vector3(.054f,.31f,.054f));
        for (int i=-1;i<=1;i+=2)
        {
            var pos = Vector3.up*(i*.147f);
            Prop(bar,PrimitiveType.Cylinder,"FigIron",pos,new Vector3(.195f,.112f,.195f));
            Prop(bar,PrimitiveType.Cylinder,"FigBrass",pos,new Vector3(.201f,.043f,.201f));
        }
        return bar;
    }

    void Circuit(float seconds)
    {
        if (!weightL) { weightL=HandWeight(); weightR=HandWeight(); }
        // Eight quick steps per lap. Pin each supporting boot to a point on
        // its own arc, lifting the free knee high on the way to the next mark.
        float cycle = Repeat(seconds/.66f,4);
        float swing = Sin(2*PI*cycle);
        var face = Quaternion.Euler(0,90*cycle,0);
        var shift = face*new Vector3(-.46f,-.044f+.079f*swing*swing,0);
        var spine = face*Quaternion.Euler(13,side*14*swing,-12);
        DrillBody(shift,face,spine,face*Quaternion.Euler(6,14,-8));
        void Bound(Limb leg,float offset)
        {
            float u = Repeat(cycle+offset+.18f,1)-.18f;
            float air = InverseLerp(.18f,.82f,u);
            float step = cycle-u+SmoothStep(0,1,air);
            float knee = Sin(PI*air);
            var landing = Quaternion.Euler(0,90*step,0);
            var ankle = landing*(leg.end.origin+new Vector3(-.46f,.273f*knee,0));
            leg.Reach(shift+face*leg.upper.origin,ankle,face*Vector3.forward,
                landing*Quaternion.Euler((44-64*air)*knee,0,0));
        }
        Bound(legL,0);
        Bound(legR,.5f);
        void Pump(Limb arm,Transform bar,float sign)
        {
            float push = -sign*swing;
            var grip = face*Quaternion.Euler(13*push,0,side*sign*9);
            var target = shift+face*new Vector3(side*sign*.46f,1.162f-.143f*push,.227f-.204f*push);
            Carry(bar,DrillArm(arm,shift,spine,target,grip),grip);
        }
        Pump(sword,weightL,1);
        Pump(shield,weightR,-1);
        EffectPoint = weightL.position;
    }

    Transform Petition(string ribbon)
    {
        var paper = DrillTool("Sealed petition");
        Prop(paper,PrimitiveType.Cylinder,"FigLinen",Vector3.zero,new Vector3(.125f,.465f,.125f));
        Prop(paper,PrimitiveType.Cylinder,ribbon,Vector3.up*.125f,new Vector3(.14f,.085f,.14f));
        Prop(paper,PrimitiveType.Sphere,"FigBrass",new Vector3(0,.125f,.066f),new Vector3(.074f,.073f,.035f));
        return paper;
    }

    Transform Speech()
    {
        var page = DrillTool("Written appeal");
        Prop(page,PrimitiveType.Cube,"FigLinen",new Vector3(0,.189f,0),new Vector3(.326f,.377f,.018f));
        for (int i=0;i<=1;i++)
            Prop(page,PrimitiveType.Cylinder,"YardLinen",new Vector3(0,i*.378f,0),
                new Vector3(.062f,.37f,.062f)).localRotation = Quaternion.Euler(0,0,90);
        for (int i=0;i<4;i++)
            Prop(page,PrimitiveType.Cube,"YardWalnut",new Vector3(0,.31f-i*.047f,-.01f),
                new Vector3(.227f-i*.018f,.01f,.005f));
        Prop(page,PrimitiveType.Sphere,"FigRed",new Vector3(0,.079f,.016f),new Vector3(.092f,.092f,.028f));
        return page;
    }

    Transform SignalFlag(float sign,string color)
    {
        var flag = DrillTool("Crew signal flag");
        Prop(flag,PrimitiveType.Cylinder,"YardOak",Vector3.up*.147f,new Vector3(.044f,.615f,.044f));
        Prop(flag,PrimitiveType.Sphere,"FigBrass",Vector3.up*.461f,Vector3.one*.068f);
        for (int i=0;i<3;i++)
        {
            var panel = Prop(flag,PrimitiveType.Cube,i==1 ? "FigLinen" : color,
                new Vector3(sign*(.067f+i*.106f),.276f-.008f*i,i==1 ? .023f : .007f),
                new Vector3(.116f,.274f,.019f));
            panel.localRotation = Quaternion.Euler(0,sign*(i==0 ? -19 : i==1 ? 4 : 15),-sign*5);
        }
        return flag;
    }

    Transform WarHorn()
    {
        var bell = DrillTool("Rally horn");
        void Section(float at,float radius,float length,string paint) =>
            Prop(bell,PrimitiveType.Cylinder,paint,new Vector3(0,0,at),
                new Vector3(2*radius,length,2*radius)).localRotation = Quaternion.Euler(90,0,0);
        Section(.13f,.042f,.26f,"FigBrass");
        Section(.045f,.06f,.035f,"FigCopper");
        for (int i=0;i<6;i++)
            Section(.262f+.055f*i,.056f+i*i*.0046f,.062f,i==2 ? "FigCopper" : "FigBrass");
        Section(.563f,.186f,.032f,"FigSun");
        Section(.58f,.161f,.008f,"FigHide");
        Section(.586f,.109f,.006f,"FigSole");
        return bell;
    }

    void Address(Activity task,float seconds)
    {
        Vector3 shift, left, right;
        float lean,twist,nod,look;
        Quaternion lGrip=Quaternion.identity, rGrip=Quaternion.identity;
        float breath = Sin(seconds*3+phase);
        if (task==Activity.Mediation)
        {
            // Compare the two petitions, acknowledging each speaker in turn.
            if (!writL) { writL=Petition("FigRed"); writR=Petition("FigAzure"); }
            float t=Repeat(seconds/1.69f,2);
            float u=Repeat(t,1);
            float listen=Smooth(0,.36f,u)*(1-Smooth(.69f,1,u));
            float favor=t<1 ? listen : -listen;
            shift=new Vector3(.069f*side*favor,-.06f,.036f*listen);
            lean=4+7*listen;
            twist=side*23*favor;
            look=side*45*favor;
            nod=26*(1-listen)+12*Sin(PI*Smooth(.39f,.66f,u));
            left=new Vector3(side*(.19f+.205f*Max(0,favor)),1.22f+.17f*favor,.481f);
            right=new Vector3(-side*(.19f+.205f*Max(0,-favor)),1.22f-.17f*favor,.481f);
            lGrip=Quaternion.Euler(-7,0,side*(16-29*favor));
            rGrip=Quaternion.Euler(-7,0,-side*(16+29*favor));
        }
        else if (task==Activity.Persuasion)
        {
            // Consult the written appeal, hand to heart, then reach to the crowd.
            if (!appeal) appeal=Speech();
            float t=Repeat(seconds/3.14f,1);
            float pledge=Smooth(.04f,.26f,t)*(1-Smooth(.41f,.62f,t));
            float offer=Smooth(.39f,.64f,t)*(1-Smooth(.78f,1,t));
            shift=new Vector3(side*.045f*offer,-.045f-.044f*offer,.08f*offer);
            lean=6-10*pledge+9*offer;
            twist=side*(14-30*offer);
            nod=17-29*pledge-24*offer;
            look=side*(-20+19*pledge+42*offer);
            left=new Vector3(side*(.299f-.24f*pledge+.178f*offer),.975f+.345f*pledge+.476f*offer,.307f+.272f*offer);
            right=new Vector3(-side*(.239f+.181f*offer),1.13f-.107f*offer,.489f-.162f*offer);
            rGrip=Quaternion.Euler(-21,-side*18,-side*6);
        }
        else if (task==Activity.CrewLead)
        {
            if (!pennantL) { pennantL=SignalFlag(side,"FigRed"); pennantR=SignalFlag(-side,"FigRed"); }
            float t=Repeat(seconds/2.8f,1);
            float lower=Smooth(.06f,.27f,t)*(1-Smooth(.3f,.48f,t));
            float heave=Smooth(.3f,.5f,t)*(1-Smooth(.67f,.89f,t));
            shift=new Vector3(0,-.074f-.125f*lower+.046f*heave,.071f*lower);
            lean=9+24*lower-15*heave;
            twist=0;
            look=34*Sin(2*PI*t);
            nod=-.57f*lean;
            left=new Vector3(side*(.683f-.311f*lower-.18f*heave),1.18f-.373f*lower+.588f*heave,.231f+.381f*lower);
            right=new Vector3(-left.x,left.y,left.z);
            float sweep=42-32*heave-24*lower;
            lGrip=Quaternion.Euler(13+63*lower,0,-side*sweep);
            rGrip=Quaternion.Euler(13+63*lower,0,side*sweep);
            Impact=heave;
        }
        else
        {
            if (!horn) horn=WarHorn();
            float t=Repeat(seconds/2.26f,1);
            float blow=Smooth(.06f,.29f,t)*(1-Smooth(.61f,.91f,t));
            float fist=Smooth(.2f,.43f,t)*(1-Smooth(.63f,.96f,t));
            shift=new Vector3(0,-.092f+.061f*blow,0);
            lean=9-18*blow;
            twist=side*14*blow;
            nod=12-32*blow;
            look=side*23*blow;
            lGrip=Quaternion.Euler(53-77*blow,look,0);
            left=new Vector3(side*.377f,1.09f,.357f);
            right=new Vector3(-side*(.37f+.15f*fist),1.056f+.76f*fist,.305f-.183f*fist);
            Impact=blow;
        }

        var spine=Quaternion.Euler(lean,twist,0);
        var gaze=Quaternion.Euler(nod+2*breath,look,0);
        DrillBody(shift,Quaternion.Euler(0,.3f*twist,0),spine,gaze);
        void Plant(Limb leg,float sign) =>
            leg.Reach(leg.upper.origin+shift,leg.end.origin+new Vector3(sign*side*.077f,0,.097f*sign),
                new Vector3(side*sign*.37f,0,1),Quaternion.Euler(0,side*sign*14,0));
        Plant(legL,1);
        Plant(legR,-1);
        var handle = Vector3.forward*.185f;
        if (task==Activity.Rallying)
        {
            var mouth=chest.origin+shift+spine*(head.origin-chest.origin)+gaze*new Vector3(0,.075f,.204f);
            left=Vector3.Lerp(left,mouth+lGrip*handle,Impact);
        }
        var l=DrillArm(sword,shift,spine,left,lGrip);
        var r=DrillArm(shield,shift,spine,right,rGrip);
        EffectPoint=root.TransformPoint(l);
        if (task==Activity.Mediation) { Carry(writL,l,lGrip); Carry(writR,r,rGrip); }
        else if (task==Activity.Persuasion) Carry(appeal,r,rGrip);
        else if (task==Activity.CrewLead) { Carry(pennantL,l,lGrip); Carry(pennantR,r,rGrip); }
        else Carry(horn,l-lGrip*handle,lGrip);
    }
}
