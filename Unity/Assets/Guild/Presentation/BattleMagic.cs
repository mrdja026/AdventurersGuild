using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class CourtyardWorld
{
    internal sealed partial class Clearing
    {
        Color SkillColor(BattleTurn turn)
        {
            if (turn.Healing) return MintLine;
            return match.Units[turn.Actor].Role switch
            {
                Role.Wizard => IceLine,
                Role.Rogue => ShadowLine,
                Role.Barbarian => RubyLine,
                Role.Ranger => MintLine,
                _ => GoldLine
            };
        }

        // One ribbon between successive samples of an expanding ward or sweep.
        void Sweep(Vector3 origin,Quaternion basis,float start,float length,float radius,float width,Color tint)
        {
            var v=origin+basis*new Vector3(Cos(start),0,Sin(start))*radius;
            for (int j=1;j<=26;j++)
            {
                float a=start+length*j/26f;
                var next=origin+basis*new Vector3(Cos(a),0,Sin(a))*radius;
                Vector3 edge=basis*Vector3.up*width;
                Strip(v,next,next+edge,v+edge,tint);
                v=next;
            }
        }

        void Flourish(BattleTurn turn,float t)
        {
            var role=match.Units[turn.Actor].Role;
            var source=pawns[turn.Actor].Body;
            var at=source.localPosition;
            var target=pawns[turn.Target].Post;
            var hue=SkillColor(turn);
            float wind=Ease(.18f,.49f,t)*(1-Ease(.53f,.68f,t));
            float burst=Ease(.55f,.63f,t)*(1-Ease(.73f,.98f,t));
            float after=InverseLerp(.55f,1,t);
            bool defense=turn.Actor==turn.Target && !turn.Healing;
            bool powered=turn.Cost>0;
            if (defense || turn.SelfWard)
            {
                float guard=Ease(.25f,.44f,t)*(1-Ease(.77f,1,t));
                var face=at+source.forward*.52f+Vector3.up;
                var ward=defense ? GoldLine : hue;
                Sweep(face,source.localRotation*Quaternion.Euler(90,0,0),0,2*PI,.57f,.065f,ward*guard);
                Tile(at,.7f,.06f,ward,guard);
                if (defense) return;
            }
            if (turn.Healing)
            {
                if (burst<=0) return;
                // The lifted cross distinguishes a rescue from a restorative.
                float height=turn.Rescue ? .8f+after*1.49f : 1.43f+.92f*after;
                var center=target+new Vector3(0,height,-.42f);
                Vector3 x=Vector3.right*.31f*burst, y=Vector3.up*.35f*burst;
                Strip(center-x-y*.22f,center+x-y*.22f,center+x+y*.22f,center-x+y*.22f,MintLine);
                Strip(center-y-x*.22f,center-y+x*.22f,center+y+x*.22f,center+y-x*.22f,MintLine);
                for (int k=0;k<3;k++)
                    Sweep(target+Vector3.up*(.15f+after*(.95f+k*.37f)),Quaternion.identity,
                        after*PI+k*2,PI*1.41f,.66f-k*.05f,.052f,MintLine*burst);
            }
            else if (Melee(role))
            {
                // The axe descends overhead. A rogue crosses the opposing
                // shoulder with two blades. The fighter cuts on a diagonal.
                int blades=role==Role.Rogue ? 2 : 1;
                float slash=Ease(.405f,.535f,t)*(1-Ease(.56f,.734f,t));
                for (int k=0;k<blades && slash>0;k++)
                {
                    float tilt=role==Role.Barbarian ? 86 : k==0 ? 42 : -42;
                    var plane=source.localRotation*Quaternion.Euler(0,0,tilt);
                    float swing=InverseLerp(.405f,.66f,t)*1.46f;
                    var bladeHue=powered ? hue : Color.white;
                    Sweep(at+Vector3.up*1.14f,plane,.37f+swing,1.34f,role==Role.Rogue ? .97f : 1.29f,
                        (powered ? .104f:.052f)*slash,bladeHue*slash);
                }
                if (powered && role==Role.Barbarian)
                    Sweep(at+Vector3.up*(.25f+.72f*wind),Quaternion.identity,t*7,5.1f,.66f,.14f,RubyLine*wind);
            }
            else if (powered)
            {
                // Spell circles at the wrist, or the ranger's aiming reticle.
                var hand=source.InverseTransformPoint(pawns[turn.Actor].Pose.EffectPoint);
                var point=source.localRotation*hand+at;
                if (role==Role.Ranger) point=target+Vector3.up;
                Sweep(point,source.localRotation*Quaternion.Euler(90,0,0),t*6,PI*1.72f,.46f,.05f,hue*wind);
            }
            if (burst<=0 || !turn.Hit) return;
            if (powered)
            {
                Tile(target,.19f+.58f*after,.062f,hue,burst);
                if (role==Role.Wizard || turn.Action=="Cut pursuit" || turn.Action=="Pinning shot" ||
                    turn.Action=="Snare shot" || turn.Action=="Thorn volley")
                {
                    for (int i=0;i<6;i++)
                    {
                        var spoke=HexCorners[i];
                        var basePoint=target+spoke*.57f;
                        var tip=basePoint+spoke*.1f+Vector3.up*(.65f+.2f*(i%2))*burst;
                        var edge=Vector3.Cross(Vector3.up,spoke)*.145f;
                        Strip(basePoint-edge,basePoint+edge,tip,tip,hue*burst);
                        Strip(basePoint+spoke*.13f,basePoint-edge,tip,tip,Color.white*(.42f*burst));
                    }
                }
            }
            foreach (var hex in turn.Area)
            {
                var p=Ground(hex);
                if (role==Role.Ranger)
                {
                    var tip=p+Vector3.up*Max(0,1.32f-after*3);
                    var tail=tip+Vector3.up*.86f+Vector3.right*.45f;
                    Strip(tip,tail,tail+Vector3.right*.058f,tip+Vector3.right*.058f,hue*burst);
                }
                else
                {
                    float h=role==Role.Barbarian ? .085f : .11f+after*.91f;
                    Sweep(p+Vector3.up*h,Quaternion.identity,t*8,PI*1.56f,.68f,.082f,hue*burst);
                }
            }
        }
    }
}
