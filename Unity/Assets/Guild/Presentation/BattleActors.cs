using Guild.Simulation;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class CourtyardWorld
{
    internal sealed partial class Clearing
    {
        sealed class Pawn
        {
            public Transform Body;
            public FigureMotion Pose;
            public Vector3 Post;
        }

        Pawn[] pawns;
        Battle match;
        readonly Transform[] sparks = new Transform[11];
        readonly MeshRenderer[] sparkFaces = new MeshRenderer[11];
        Transform arrow, circle;
        Light flash;
        int bearer;
        static readonly string[] Models = { "milos","iva","vuk","mira","tara","bora" };
        static bool Melee(Role role) => role==Role.Rogue || role==Role.Fighter || role==Role.Barbarian;

        void Assemble(Battle fight)
        {
            if (pawns!=null)
            {
                foreach (var old in pawns)
                {
                    old.Body.gameObject.SetActive(false);
                    Object.Destroy(old.Body.gameObject);
                }
            }
            match=fight;
            PlaceCover();
            SetTacticalGrid();
            pawns=new Pawn[match.Units.Count];
            int friends=0, foes=0;
            // Closest two slots go to melee specialists. Keep a distinct lane
            // for the third archer even if the posting drew repeated classes.
            for (int pass=0; pass<2; pass++)
            for (int i=0; i<pawns.Length; i++)
            {
                var unit=match.Units[i];
                if (Melee(unit.Role)!=(pass==0)) continue;
                bool merc=i>=4;
                string id=merc ? Models[(int)unit.Role] : unit.Id;
                var body=new GameObject(unit.Name).transform;
                world.Place(id,0,0,0).SetParent(body,false);
                if (merc) Recolour(body,i);
                var pose=new FigureMotion(body,id,world.paints,merc);
                body.SetParent(glade,false);
                int front=merc ? foes++ : friends++;
                int rear=merc ? pawns.Length-6 : 2;
                float x=front<2 ? 1.93f : 4.37f;
                float z=front<2 ? (front==0 ? -1.49f : 1.49f) :
                    (front-2-(rear-1)*.5f)*(rear==2 ? 3.8f : 2.86f);
                pawns[i]=new Pawn { Body=body,Pose=pose,Post=new Vector3(merc ? x : -x,0,z) };
            }
            bearer=0;
            for (int i=0; i<4; i++) if (match.Hp(i,match.Turns.Count)>0) { bearer=i; break; }
        }

        void Recolour(Transform body,int i)
        {
            // A crimson and soot livery keeps an enemy readable even when its
            // class and equipment match the hero opposite it.
            foreach (var mesh in body.GetComponentsInChildren<MeshRenderer>())
            {
                var colors=mesh.sharedMaterials;
                for (int j=0; j<colors.Length; j++)
                {
                    string tint=colors[j].name switch {
                        "FigAzure" or "FigPine" or "FigPurple" or "FigTeal" or "FigWine" => "FigRed",
                        "FigMoss" or "FigLilac" or "FigLinen" or "FigRed" => "FigCoal",
                        "FigRobin" or "FigJade" or "FigSun" => "YardGold",
                        "FigIron" => "FigSole",
                        "FigBrass" => "FigIron",
                        "FigBlush" or "FigTan" or "FigUmber" => i%3==0 ? "FigUmber" : i%3==1 ? "FigTan" : "FigBlush",
                        _ => null
                    };
                    if (tint!=null) colors[j]=world.paints[tint];
                }
                mesh.sharedMaterials=colors;
            }
        }

        void MakeEffects()
        {
            arrow=new GameObject("Longbow shaft").transform;
            arrow.SetParent(glade,false);
            Post(arrow,"FigOak",Vector3.zero,new Vector3(.03f,.03f,.82f));
            Post(arrow,"FigSilver",Vector3.forward*.38f,new Vector3(.08f,.045f,.16f));
            Post(arrow,"FigLinen",Vector3.back*.35f,new Vector3(.03f,.1f,.16f));
            RealGear.AttachGroup(arrow,"arrow");
            for (int i=0;i<sparks.Length;i++)
            {
                sparks[i]=MakePiece(PrimitiveType.Quad,dawn,Vector3.zero,Vector3.one,glade);
                sparkFaces[i]=sparks[i].GetComponent<MeshRenderer>();
                sparkFaces[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            flash=Lamp(glade,Vector3.zero,Color.white,3,0);
            circle=world.MakeRing();
            circle.SetParent(glade,false);
            var line=circle.GetComponent<LineRenderer>();
            line.widthMultiplier=.048f;
            owned.Add(line.sharedMaterial);
        }

        static float Ease(float from,float to,float t) => SmoothStep(0,1,InverseLerp(from,to,t));
        public Vector3 Position(int index) => pawns[index].Body.position;

        static Vector3 Walk(BattleTurn move,float distance)
        {
            int end=move.Path.Count-1;
            if (distance<=0) return Ground(move.Path[0]);
            if (distance>=end) return Ground(move.Path[end]);
            int tile=FloorToInt(distance);
            return Vector3.Lerp(Ground(move.Path[tile]),Ground(move.Path[tile+1]),distance-tile);
        }

        // Reconstruct headings from the last committed action. Joining mid-turn
        // and reloading sample the same bases as watching the whole journey.
        Vector3 Facing(int i,int step)
        {
            var at=pawns[i].Post;
            Vector3 initial=new Vector3(i<4 ? 1 : -1,0,-at.z*.13f).normalized;
            if (!match.IsHex) return initial;
            for (int j=step-1;j>=0;j--)
            {
                var seen=match.Turns[j];
                if (seen.Actor!=i && (seen.Target!=i || seen.Healing)) continue;
                int other=seen.Actor==i ? seen.Target:seen.Actor;
                if (other==i)
                {
                    int end=seen.Path.Count-1;
                    if (end>0) return (Ground(seen.Path[end])-Ground(seen.Path[end-1])).normalized;
                    continue;
                }
                var direction=Ground(match.Position(other,j+1))-at;
                if (direction.sqrMagnitude>.001f) return direction.normalized;
            }
            return initial;
        }

        static Vector3 Face(Vector3 direction,Vector3 aim,float fade)
        {
            if (aim.sqrMagnitude<.0001f) return direction;
            // Keep a 180 degree turn upright, even when the target is behind.
            return Quaternion.Slerp(Quaternion.LookRotation(direction),Quaternion.LookRotation(aim),fade)*Vector3.forward;
        }

        public void Sample(GuildWeek game, Quaternion view)
        {
            if (!glade.gameObject.activeSelf) glade.gameObject.SetActive(true);
            if (match!=game.Encounter) Assemble(game.Encounter);
            LightField();
            bool entering=game.Phase==TripPhase.Outbound, exiting=game.Phase==TripPhase.Returning;
            float road=game.JourneyProgress;
            int step=game.TurnIndex;
            var turn=game.Phase==TripPhase.Fighting ? match.Turns[step] : null;
            int actor=turn?.Actor ?? -1, target=turn?.Target ?? -1;
            float t=game.TurnProgress;
            int steps=match.IsHex && turn!=null ? turn.Path.Count-1:0;
            float moveUntil=steps<=0 ? 0 : Min(.38f,.16f+.074f*steps);
            float clock=(game.Block-game.DepartureBlock)*Prototype.BlockMs*.001f+game.ElapsedMs*.001f;
            if (match.IsHex)
                for (int i=0; i<pawns.Length; i++)
                    pawns[i].Post=Ground(match.Position(i,Max(0,step)));
            float impact=Ease(.54f,.63f,t)*(1-Ease(.65f,.96f,t));
            for (int i=0; i<pawns.Length; i++)
            {
                var p=pawns[i];
                var unit=match.Units[i];
                var home=p.Post;
                var at=home;
                Vector3 facing=Facing(i,step);
                float gait=0, stride=0, strike=0, stagger=0;
                float down=match.Hp(i,game.CompletedTurns)==0 ? 1 : 0;
                if (entering && i<4)
                {
                    float offset=1-Ease(-.13f,.93f,road);
                    at.x-=offset*7.6f;
                    gait=Clamp01(offset*7);
                    stride=road*7.6f;
                }
                if (exiting && i<4)
                {
                    // Downed party members regain their feet to withdraw. The
                    // combat sheet retains the final HP until the report.
                    down*=1-Ease(.03f,.28f,road);
                    facing=Face(facing,Vector3.left,Ease(.14f,.31f,road));
                    float retreat=Clamp01((road-.26f)/.74f);
                    stride=retreat*(home.x+10);
                    at.x-=stride;
                    gait=Clamp01(retreat*15);
                }
                bool brace=i==actor && actor==target && !turn.Healing;
                bool aid=i==actor && turn.Action=="First aid";
                if (i==actor && match.IsHex)
                {
                    if (steps>0)
                    {
                        float along=Clamp01(t/moveUntil);
                        float traversed=steps*along;
                        at=Walk(turn,traversed);
                        stride=traversed*Spacing;
                        gait=Ease(0,.15f,along)*(1-Ease(.84f,1,along));
                        var direction=Walk(turn,traversed+.19f)-Walk(turn,traversed-.19f);
                        facing=Face(facing,direction,Ease(0,.18f,along));
                    }
                    var aim=actor==target ? Vector3.zero : pawns[target].Post-at;
                    facing=Face(facing,aim,Ease(moveUntil*.76f,moveUntil+.081f,t));
                    if (brace) facing=Face(facing,Facing(i,step+1),Ease(moveUntil,.53f,t));
                    if (!brace && Melee(unit.Role) && !aid)
                        at+=aim.normalized*(unit.Role==Role.Rogue ? .29f : .095f)*Ease(.41f,.55f,t)*(1-Ease(.58f,.82f,t));
                    strike=t<.55f ? .55f*InverseLerp(moveUntil*.74f,.55f,t):t;
                }
                else if (i==actor)
                {
                    strike=t;
                    var toward=pawns[target].Post-home;
                    var aim=toward.sqrMagnitude>.0001f ? toward.normalized : facing;
                    facing=Vector3.Slerp(facing,aim,Ease(0,.2f,t)*(1-Ease(.84f,1,t)));
                    if (Melee(unit.Role))
                    {
                        float close=Ease(0,.43f,t), back=Ease(.61f,1,t);
                        float reach=unit.Role==Role.Rogue ? 1.24f:1.46f;
                        float amount=Max(0,toward.magnitude-reach);
                        // Bend around the front ranks to reach a back line.
                        float advance=close-back;
                        at+=aim*(amount*advance);
                        float lane=Abs(at.x);
                        if (Abs(home.x)>3 || Abs(pawns[target].Post.x)>3)
                        {
                            float around=Ease(1.21f,0,Abs(lane-1.93f));
                            float crossing=home.z+(Sign(at.x)*1.93f-home.x)*aim.z/aim.x;
                            float space=Abs(Abs(crossing)-1.49f);
                            float dodge=Sign(crossing)*(Abs(crossing)>1.49f ? 1 : -1);
                            at.z+=dodge*Max(0,.99f-space)*around*Clamp01(Min(advance,1-advance)*8);
                        }
                        gait=Clamp01(Sin(advance*PI)*2);
                        stride=advance*amount;
                    }
                }
                if (i==target && i!=actor && !turn.Healing)
                {
                    var attackFrom=match.IsHex ? Ground(match.Position(actor,step+1)) : pawns[actor].Post;
                    var away=(home-attackFrom).normalized;
                    facing=Face(facing,-away,Ease(.1f,.42f,t)*(match.IsHex ? 1 : (1-Ease(.79f,.99f,t))));
                    if (turn.Hit)
                    {
                        at+=away*(turn.Critical ? .45f : .21f)*impact;
                        stagger=impact;
                        down*=Ease(.55f,.9f,t);
                    }
                    else at+=Vector3.Cross(away,Vector3.up)*(.52f*Ease(.32f,.54f,t)*(1-Ease(.58f,.91f,t)));
                }
                if (target==i && turn.Rescue) down=1-Ease(.55f,.94f,t);
                p.Body.SetLocalPositionAndRotation(at,Quaternion.LookRotation(facing));
                p.Pose.Duel(unit.Role,clock+i*.136f,stride,gait,strike,stagger,down,brace,aid);
            }
            // Follow the caster to the end of a move before drawing a self-heal.
            // Post otherwise still holds the previous committed position.
            if (actor>=0 && actor==target) pawns[actor].Post=pawns[actor].Body.localPosition;
            float lift=exiting && match.Victory ? Ease(.01f,.27f,road):0;
            Vector3 carried=pawns[bearer].Body.localPosition+new Vector3(0,1.56f,-.53f);
            Vector3 shrine=UsingStudy ? studyLantern : AtHeath ? new Vector3(-6.55f,.02f,5.13f) : Shrine;
            lantern.localPosition=Vector3.Lerp(shrine,carried,lift)+Vector3.up*(Sin(lift*PI)*.85f);
            lantern.localScale=Vector3.one*Lerp(AtHeath ? .63f : 1,.65f,lift);
            halo.localPosition=new Vector3(0,.32f,-.28f);
            halo.localRotation=view;
            halo.localScale=Vector3.one*((AtHeath ? .92f : 1.79f)+.13f*Sin(clock*12));
            lanternLight.intensity=(AtHeath ? 1.5f : 6)+.53f*Sin(clock*11);
            arrow.gameObject.SetActive(false);
            flash.intensity=0;
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            circle.gameObject.SetActive(turn!=null);
            if (turn!=null)
            {
                circle.localPosition=pawns[actor].Body.localPosition+Vector3.up*.028f;
                Trace(turn,t,moveUntil);
                Flourish(turn,t);
                Effects(turn,t,view);
            }
            DisplayInk();
        }

        void Effects(BattleTurn turn,float t,Quaternion view)
        {
            var role=match.Units[turn.Actor].Role;
            if (turn.Actor==turn.Target && !turn.Healing) return;
            bool shot=role==Role.Ranger;
            var tone=turn.Healing ? balm : role==Role.Wizard ? frost : dawn;
            var start=pawns[turn.Actor].Pose.EffectPoint;
            var end=Centre+pawns[turn.Target].Post+Vector3.up*(turn.Rescue ? .78f : 1.18f);
            float release=match.IsHex && turn.Path.Count>1 ? .396f:.29f;
            bool flight=t>=release && t<.55f && !Melee(role) && turn.Action!="First aid";
            float f=InverseLerp(release,.55f,t);
            var point=Vector3.Lerp(start,end,f)+Vector3.up*(Sin(PI*f)*.31f);
            if (flight && shot)
            {
                arrow.gameObject.SetActive(true);
                arrow.SetPositionAndRotation(point,Quaternion.LookRotation(end-start+Vector3.up*(.96f*Cos(PI*f))));
                return;
            }
            if (!flight && (t<.55f || !turn.Hit || t>.88f)) return;
            float decay=Clamp01((t-.55f)/.33f);
            float strength=(turn.Critical ? 1.46f : 1)*(1-decay);
            flash.transform.position=point;
            flash.color=turn.Healing ? new Color(.24f,1,.47f) : role==Role.Wizard ?
                new Color(.28f,.69f,1) : new Color(1,.55f,.15f);
            flash.intensity=4*strength;
            for (int i=0;i<sparks.Length;i++)
            {
                var spark=sparks[i];
                spark.gameObject.SetActive(true);
                sparkFaces[i].sharedMaterial=tone;
                float a=i*2.4f;
                var vector=new Vector3(Cos(a),Sin(a),Sin(1.62f*a));
                float radius=decay*(.61f+.15f*(i%4));
                var pos=flight ? Vector3.Lerp(point,start,Min(.32f,i*.033f)) :
                    end+radius*vector+Vector3.up*(turn.Healing ? radius : -radius*radius*.36f);
                spark.SetPositionAndRotation(i==0 ? point : pos,view*Quaternion.Euler(0,0,i*57+t*176));
                spark.localScale=Vector3.one*(i==0 ? 2.11f : flight ? .63f : .47f)*strength;
            }
        }
    }
}
