using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class FigureMotion
{
    // The same two-bone solve as the training yard, sampled directly from the
    // simulated turn. The blade reaches the opponent at 55% of a turn.
    internal void Duel(Role role,float clock,float step,float running,float strike,float recoil,float fallen,bool brace,bool aid)
    {
        bool archer = role==Role.Ranger;
        bool spell = role==Role.Wizard || role==Role.Cleric;
        bool axeSwing = role==Role.Barbarian;
        bool dagger = role==Role.Rogue;
        float cast = Smooth(.01f,.32f,strike)*(1-Smooth(.55f,.89f,strike));
        float windup = Smooth(.22f,.43f,strike)*(1-Smooth(.43f,.55f,strike));
        float lunge = Smooth(.43f,.55f,strike)*(1-Smooth(.6f,.83f,strike));
        float sway = Sin(clock*3+phase);
        float gait = Cos(2*PI*step/Stride)*running;
        float advance = spell || archer ? cast*.04f : lunge*.21f-.08f*windup;
        float crouch = .075f+.024f*sway+.073f*lunge+.12f*recoil+.032f*gait*gait;
        float help=aid ? Smooth(.06f,.48f,strike)*(1-Smooth(.58f,.9f,strike)) : 0;
        float defend=brace ? Smooth(.06f,.4f,strike)*(1-Smooth(.72f,1,strike)) : 0;
        if (brace || aid) lunge=windup=cast=0;
        crouch+=.34f*help+.09f*defend;
        var shift = new Vector3(.034f*gait, -Lerp(crouch,.52f,fallen),advance-.065f*recoil+.13f*help);
        float lean = Lerp(8+3*sway+8*running+29*help+9*defend-17*windup+14*lunge-23*recoil,44,fallen);
        float twist = side*(4*sway+8*gait+(archer ? 28+cast*21 : 16*windup-24*lunge));
        var spine = Quaternion.Euler(lean,twist,3*gait);
        var middle = pelvis.origin+shift+spine*(chest.origin-pelvis.origin);
        Vector3 Mount(Part p) => middle+spine*(p.origin-chest.origin);
        pelvis.Set(pelvis.origin+shift,Quaternion.Euler(0,-8*side*gait,0));
        chest.Set(middle,spine);
        head.Set(Mount(head),Quaternion.Euler(lean*.22f+fallen*49-22*recoil,twist*.11f,0));
        cape?.Set(Mount(cape),Quaternion.Euler(13+Max(0,lean)+running*21,.6f*twist,5*gait));

        void Foot(Limb leg,float sign)
        {
            float u=Repeat(step/Stride+(sign<0?.5f:0),1);
            float lift=Sin(PI*Clamp01(u*2-1))*running;
            float stagger=sign*(archer ? -.15f : .15f);
            float stride=Stride*(u<.5f ? .25f-u : -.25f+.5f*Smooth(.5f,1,u));
            var delta=new Vector3(side*sign*.085f,.163f*lift,Lerp(stagger,stride,running));
            delta=Vector3.Lerp(delta,new Vector3(side*sign*.056f,0,sign>0?.34f:-.29f),fallen);
            leg.Reach(leg.upper.origin+shift,leg.end.origin+delta,new Vector3(sign*side*.23f,0,1),
                Quaternion.Euler(lift*21,side*sign*12,0));
        }
        Foot(legL,1);
        Foot(legR,-1);

        axe?.Show(false);
        shield.gear?.Show(fallen<.75f && help<.24f);
        sword.gear?.Show(fallen<.75f && help<.24f);
        Vector3 a,b;
        Quaternion left=Quaternion.identity,right=Quaternion.identity;
        if (spell)
        {
            var staff = new Vector3(.47f*side,1.09f+.44f*cast,.32f+.21f*lunge);
            var hand = new Vector3(-.34f*side,1.02f+.49f*cast,.42f+.38f*cast);
            var rotation = Quaternion.Euler(10-24*cast+47*lunge,0,-6*side);
            if (role==Role.Wizard) { a=staff; b=hand; left=rotation; }
            else { a=new Vector3(-hand.x,hand.y,hand.z); b=new Vector3(-staff.x,staff.y,staff.z); right=rotation; }
        }
        else if (archer)
        {
            a=new Vector3(.28f*side,1.03f+.47f*cast,.31f-.23f*cast+.21f*lunge);
            b=new Vector3(-.26f*side,1.07f+.41f*cast,.49f+.36f*cast);
            right=Quaternion.Euler(0,-side*10,side*14);
        }
        else if (axeSwing)
        {
            left=Quaternion.Euler(26-45*windup+45*lunge,0,-side*27*windup)
                *Quaternion.Euler(0,90,0)*Quaternion.FromToRotation(new Vector3(.15f*side,1,0),Vector3.up);
            a=new Vector3(.14f*side,1.22f+.46f*windup-.17f*lunge,.45f+.2f*lunge);
            b=a-left*new Vector3(.15f*side,1,0)*.215f;
        }
        else
        {
            a=new Vector3(side*(.41f+.21f*windup-.29f*lunge),1.08f+.46f*windup+.12f*lunge,
                .39f-.42f*windup+.6f*lunge-.17f*gait);
            b=new Vector3(-.34f*side,1.14f+.08f*windup,.48f-.22f*lunge+.15f*gait);
            var blade = dagger ? new Vector3(.83f*side,-.391f,.49f) : id=="milos" ?
                new Vector3(.321f*side,-.509f,.761f) : new Vector3(.367f*side,.91f,.551f);
            var aim = new Vector3(side*(.34f+.29f*windup-.57f*lunge),.71f+.36f*windup-.91f*lunge,
                .72f-.84f*windup+.51f*lunge);
            left=Quaternion.FromToRotation(blade,aim);
            right=Quaternion.Euler(4,side*13,0);
        }
        a=Vector3.Lerp(a,new Vector3(.22f*side,.59f,.97f),help);
        b=Vector3.Lerp(b,new Vector3(-.22f*side,.65f,.87f),help);
        if (!spell)
        {
            b=Vector3.Lerp(b,new Vector3(-.18f*side,1.27f,.66f),defend);
            a=Vector3.Lerp(a,new Vector3(.31f*side,1.15f,.55f),defend);
        }
        a=Vector3.Lerp(a,new Vector3(.38f*side,.36f,.52f),fallen);
        b=Vector3.Lerp(b,new Vector3(-.36f*side,.21f,.69f),fallen);
        var main=sword.Reach(Mount(sword.upper),a,new Vector3(side,archer?.1f:-1,-.85f),left);
        var off=shield.Reach(Mount(shield.upper),b,new Vector3(-side,-1,-.56f),right);
        EffectPoint=root.TransformPoint(archer || role==Role.Wizard ? off : main);
        string clip=running>.1f ? "Run" : brace ? "Block" :
            strike>0 && (role==Role.Barbarian || role==Role.Fighter || role==Role.Rogue) ? "Strike" :
            strike>0 && spell ? "Cast" : null;
        float sample=running>.1f ? Mathf.Repeat(step/Stride,1) : brace ? Mathf.Repeat(clock/1.5f,1) : strike;
        DressRanger(clip,sample,running>.1f ? .35f*running : .18f);
    }
}
