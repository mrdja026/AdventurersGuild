using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class FigureMotion
{
    // Per learner so two investigating the same puzzle can work out of phase.
    sealed class FieldKit
    {
        public Transform stand, tool, marker;
        public readonly List<Transform> details = new List<Transform>();
    }
    readonly Dictionary<Activity,FieldKit> kits = new Dictionary<Activity,FieldKit>();
    FieldKit activeKit;
    Activity fieldTask;
    void HideFieldKit()
    {
        if (activeKit==null) return;
        activeKit.stand.gameObject.SetActive(false);
        activeKit=null;
    }

    FieldKit PrepareFieldKit(Activity task)
    {
        Transform Group(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }
        var kit=new FieldKit { stand=Group(root,task.ToString()) };
        kit.tool=Group(kit.stand,"Hand tool");
        kit.marker=Group(kit.stand,"Detail");
        Transform Box(Transform p,string color,float x,float y,float z,float w,float h,float d,float yaw=0)
        {
            var item=Prop(p,PrimitiveType.Cube,color,new Vector3(x,y,z),new Vector3(w,h,d));
            item.localEulerAngles=Vector3.up*yaw;
            return item;
        }
        Transform Disc(Transform p,string color,float x,float y,float z,float diameter,float height) =>
            Prop(p,PrimitiveType.Cylinder,color,new Vector3(x,y,z),new Vector3(diameter,height,diameter));
        var stand=kit.stand;
        var tool=kit.tool;
        if (task==Activity.Guiding)
        {
            // Map case, unfolded vellum and a brass compass with a red needle.
            Box(tool,"FigHide",0,0,0,.48f,.055f,.37f);
            Box(tool,"FigLinen",0,.036f,0,.45f,.018f,.34f);
            Disc(tool,"FigBrass",0,.057f,0,.26f,.03f);
            Disc(tool,"FigCoal",0,.075f,0,.206f,.012f);
            Box(tool,"FigRed",0,.09f,0,.038f,.02f,.19f,36);
            Disc(tool,"FigSun",0,.105f,0,.04f,.028f);
        }
        else if (task==Activity.ScrollCopying || task==Activity.Calligraphy)
        {
            foreach (int s in new[]{-1,1})
            {
                Box(stand,"YardOak",s*.48f,.42f,.73f,.1f,.84f,.53f);
                Box(stand,"FigBrass",s*.48f,.16f,.73f,.12f,.075f,.55f);
            }
            Box(stand,"YardCedar",0,.845f,.73f,1.36f,.1f,.78f);
            Box(stand,"FigPurple",0,.9f,.73f,1.19f,.02f,.67f);
            Box(stand,"FigLinen",0,.92f,.73f,.73f,.02f,.56f);
            foreach (int s in new[]{-1,1})
                Disc(stand,"FigSun",0,.956f,.73f+s*.265f,.076f,.76f).localEulerAngles=Vector3.forward*90;
            Disc(stand,"FigBrass",side*.48f,.96f,.72f,.172f,.1f);
            Disc(stand,"FigCoal",side*.48f,1.02f,.72f,.119f,.04f);
            Disc(tool,"FigBrass",0,.08f,0,.028f,.48f);
            var plume=Prop(tool,PrimitiveType.Sphere,"FigRobin",Vector3.up*.33f,new Vector3(.094f,.38f,.052f));
            plume.localEulerAngles=Vector3.forward*8;
            for(int i=0;i<5;i++)
            {
                bool rune=task==Activity.Calligraphy;
                float a=i*2*PI/5;
                kit.details.Add(Box(stand,rune?"FigPurple":"FigCoal",rune?.13f*Sin(a):0,.936f,
                    rune?.73f+.13f*Cos(a):.89f-i*.079f,rune?.19f:.48f,.011f,.022f,rune?a*Rad2Deg:0));
            }
            Prop(kit.marker,PrimitiveType.Sphere,"FigJade",Vector3.zero,Vector3.one*.085f);
        }
        else
        {
            bool tracking=task==Activity.Tracking;
            if (task==Activity.TrapInspection)
            {
                Box(stand,"FigCoal",0,.045f,.91f,.94f,.08f,.73f);
                Box(kit.marker,"FigCopper",0,0,0,.62f,.065f,.53f);
                for (int s=-1;s<=1;s+=2)
                    for(int i=0;i<4;i++)
                        kit.details.Add(Disc(stand,"FigSun",s*.393f,.12f,.68f+.155f*i,.058f,.18f));
                Disc(tool,"FigIron",0,.05f,0,.036f,.71f);
                Disc(tool,"FigRed",0,-.304f,0,.068f,.043f);
            }
            else
            {
                if (tracking)
                {
                    // A broken, muddy trail with separate toe pads.
                    for (int i=0;i<4;i++)
                    {
                        float x=(i%2==0?-.135f:.135f)+.093f*i-.14f, z=.5f+.276f*i;
                        Disc(stand,"YardWalnut",x,.016f,z,.155f,.021f);
                        for(int j=-1;j<=1;j++)
                            Disc(stand,"YardOak",x+j*.073f,.016f,z+.125f-.018f*Abs(j),.059f,.025f);
                    }
                }
                else
                {
                    Box(stand,"YardOak",0,.042f,.94f,1.19f,.08f,.78f);
                    for(int s=-1;s<=1;s+=2)
                        Disc(stand,"FigBrass",s*.44f,.25f,.92f,.087f,.44f);
                    Box(stand,"FigRed",0,.286f,.92f,.89f,.017f,.023f);
                    Box(stand,"FigIron",0,.123f,.73f,.43f,.1f,.19f);
                    for(int i=0;i<3;i++) Disc(stand,"FigSun",.14f*i-.14f,.18f,.73f,.081f,.027f);
                }
                Disc(tool,"FigHide",0,0,.135f,.052f,.32f).localEulerAngles=Vector3.right*90;
                Disc(tool,"FigBrass",0,0,.39f,.27f,.04f);
                Disc(tool,"FigTeal",0,0,.39f,.222f,.044f);
                Box(tool,"FigLinen",.035f,.025f,.42f,.112f,.008f,.022f,48);
            }
        }
        kits.Add(task,kit);
        return kit;
    }

    bool FieldPose(Activity task,float seconds)
    {
        bool guide=task==Activity.Guiding, track=task==Activity.Tracking, trap=task==Activity.TrapInspection;
        bool writing=task==Activity.ScrollCopying || task==Activity.Calligraphy;
        if (!guide && !track && !trap && !writing && task!=Activity.Investigation) return false;
        sword.gear?.Show(false);
        shield.gear?.Show(false);
        if (!kits.TryGetValue(task,out var kit)) kit=PrepareFieldKit(task);
        if (activeKit!=kit)
        {
            HideFieldKit();
            fieldTask=task;
            activeKit=kit;
            kit.stand.gameObject.SetActive(true);
        }
        float t=Repeat(seconds/(guide?3.7f:writing?3.15f:2.95f),1);
        float a=t*2*PI, sweep=Sin(a), wave=.5f-.5f*Cos(a);
        float point=Smooth(.21f,.47f,t)*(1-Smooth(.71f,.97f,t));
        float dip=Smooth(.03f,.31f,t)*(1-Smooth(.71f,.96f,t));
        float lean=guide?18-23*point:writing?21+3*Cos(a*5):24+21*dip;
        float twist=side*(guide?28*point-9:writing?7*Sin(a*5):16*sweep);
        var shift=new Vector3(.044f*sweep,guide?-.04f:writing?-.075f:-.17f-.27f*dip,guide?0:.04f);
        var back=Quaternion.Euler(lean,twist,0);
        Vector3 Mount(Part p)=>chest.origin+shift+back*(p.origin-chest.origin);
        pelvis.Set(pelvis.origin+shift,Quaternion.Euler(0,twist*.3f,0));
        chest.Set(Mount(chest),back);
        head.Set(Mount(head),back*Quaternion.Euler(guide?18-26*point:writing?18:12,-twist*.58f,0));
        cape?.Set(Mount(cape),Quaternion.Euler(8+lean*.87f,twist*.6f,0));
        void Plant(Limb leg,float sign)
        {
            var step=new Vector3(sign*.105f,0,sign*(writing||guide?.065f:.22f));
            leg.Reach(leg.upper.origin+shift,leg.end.origin+step,new Vector3(sign*.64f,0,1),Quaternion.Euler(0,sign*17,0));
        }
        Plant(legL,side);
        Plant(legR,-side);
        Vector3 Hand(Limb arm,Vector3 goal,Quaternion rotation) =>
            arm.Reach(Mount(arm.upper),goal,new Vector3(arm==sword?side:-side,-1,-.58f),rotation);
        if (guide)
        {
            var grip=Quaternion.Euler(-20+14*point,10,0);
            kit.tool.localPosition=Hand(shield,new Vector3(-side*.23f,1.19f-.19f*point,.48f),grip)+Vector3.up*.06f;
            kit.tool.localRotation=grip;
            Hand(sword,new Vector3(side*(.04f+.54f*point),1.31f+.36f*point+.048f*Sin(a*4),.51f+.22f*point),Quaternion.identity);
        }
        else if (writing)
        {
            float ink=Smooth(.76f,.84f,t)*(1-Smooth(.92f,1,t));
            float pen=Min(1,t/.76f)*5;
            float u=Repeat(pen,1);
            int row=Min(4,(int)pen);
            Vector3 mark=kit.details[row].localPosition;
            mark+=kit.details[row].localRotation*Vector3.right*((u-.5f)*kit.details[row].localScale.x);
            mark.z+=.017f*Sin(a*33);
            var tip=Vector3.Lerp(mark,new Vector3(side*.48f,1.025f,.72f),ink);
            var rot=Quaternion.Euler(-19,0,-side*(18+7*Sin(a*6)));
            kit.tool.localPosition=Hand(sword,tip+rot*Vector3.up*.16f,rot);
            kit.tool.localRotation=rot;
            Hand(shield,new Vector3(-side*.33f,1.01f,.61f+.07f*sweep),Quaternion.identity);
            for(int i=0;i<kit.details.Count;i++)
                kit.details[i].gameObject.SetActive(pen>i+.4f);
            kit.marker.localPosition=tip+Vector3.up*.045f;
            kit.marker.localScale=Vector3.one*(task==Activity.Calligraphy?1.2f+.4f*Sin(a*12):0);
        }
        else
        {
            var grip=Quaternion.Euler(trap?-32:-12+12*sweep,track?22*sweep:0,0);
            float push=Smooth(.36f,.45f,t)*(1-Smooth(.53f,.69f,t));
            float y=trap?.76f-.285f*push:.76f-.35f*dip;
            kit.tool.localPosition=Hand(sword,new Vector3(side*(.145f+.155f*sweep),y,.53f+.11f*wave),grip);
            kit.tool.localRotation=grip;
            Hand(shield,new Vector3(-side*.36f,.81f-.27f*dip,.31f),Quaternion.identity);
            if (trap)
            {
                kit.marker.localPosition=new Vector3(0,.161f-.041f*push,.91f);
                foreach(var pin in kit.details) pin.localScale=new Vector3(.058f,.18f+.52f*push,.058f);
            }
        }
        return true;
    }
}
