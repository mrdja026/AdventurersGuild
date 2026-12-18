using Guild.Simulation;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class CourtyardWorld
{
    internal sealed partial class Clearing
    {
        // Axial hex centres, in metres. Adjacent miniatures stand within a
        // sword's reach. Elevation is cosmetic and never feeds back into play.
        const float Spacing=1.56f, Radius=Spacing*.57735027f;
        static Vector3 Ground(Hex h) => new Vector3(h.Q+.5f*h.R,0,h.R*.8660254f)*Spacing;
        static readonly Color GoldLine=new Color(1,.63f,.12f,1);
        static readonly Color MintLine=new Color(.12f,.96f,.72f,1);
        static readonly Color RubyLine=new Color(1,.21f,.085f,1);
        static readonly Color IceLine=new Color(.12f,.61f,1,1);
        static readonly Color ShadowLine=new Color(.77f,.29f,1,1);
        Transform barriers;
        Mesh ink;
        readonly List<Vector3> vertices = new List<Vector3>(2600);
        readonly List<int> tris = new List<int>(4100);
        readonly List<Color> colors = new List<Color>(2600);
        static readonly Vector3[] HexCorners = new Vector3[7];

        void MakeFieldInk()
        {
            // One dynamic additive mesh for all movement, areas and magical
            // glyphs. Default white texture, vertex alpha controls the fade.
            var pigment=new Material(Resources.Load<Shader>(Folder+"Arcane"));
            pigment.SetColor("_ColorRGBA",Color.white);
            pigment.SetFloat("_EmissionScaler",1);
            var surface=new GameObject("Trails and wards",typeof(MeshFilter),typeof(MeshRenderer));
            surface.transform.SetParent(glade,false);
            var renderer=surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=pigment;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ink=new Mesh { name="Clearing highlights" };
            ink.MarkDynamic();
            surface.GetComponent<MeshFilter>().sharedMesh=ink;
            owned.Add(ink);
            owned.Add(pigment);
            for (int i=0;i<=6;i++)
                HexCorners[i]=Quaternion.Euler(0,i*60,0)*Vector3.forward;
        }

        void PlaceCover()
        {
            if (barriers)
            {
                barriers.gameObject.SetActive(false);
                Object.Destroy(barriers.gameObject);
            }
            if (!match.IsHex) return;
            barriers=new GameObject("Obstacles").transform;
            barriers.SetParent(glade,false);
            void Rock(Vector3 p,float size,float yaw)
            {
                var rock=world.Place("Rock",p.x,p.z,yaw,size,-.13f);
                rock.SetParent(barriers,false);
                rock.localScale=Vector3.Scale(rock.localScale,new Vector3(.89f,1.44f,.89f));
            }
            foreach (var rock in match.Rocks)
            {
                var p=Ground(rock);
                Rock(p,.85f,95*rock.Q+63*rock.R);
                Rock(p+new Vector3(.41f,0,-.32f),.47f,60);
            }
            foreach (var cell in match.Cover)
            {
                Vector3 p=Ground(cell);
                if (match.Mission==Posting.Crossfire)
                {
                    var log=world.Piece(PrimitiveType.Cylinder,"YardWalnut",p+Vector3.up*.31f,
                        new Vector3(.69f,Spacing+.01f,.69f),barriers);
                    log.localRotation=Quaternion.Euler(0,0,90);
                    if (cell.Q!=0)
                    {
                        var cut=world.Piece(PrimitiveType.Cylinder,"YardEndgrain",
                            p+new Vector3(Sign(cell.Q)*Spacing*.5f,.31f,0),new Vector3(.55f,.045f,.55f),barriers);
                        cut.localRotation=log.localRotation;
                    }
                    Post(barriers,"YardOak",p+new Vector3(.19f,.61f,.12f),new Vector3(.2f,.6f,.17f))
                        .localRotation=Quaternion.Euler(28,0,-42);
                }
                else if (match.Mission==Posting.SplitPatrol)
                {
                    world.Place("crate",p.x,p.z,21,.82f).SetParent(barriers,false);
                    world.Place("Barrel",p.x+.52f,p.z+.27f,0,.61f).SetParent(barriers,false);
                }
                else
                {
                    // Broken masonry, with a ragged cap course.
                    float direction=cell.R>0 ? -1:1;
                    var turn=Quaternion.Euler(0,direction*23,0);
                    for (int i=0;i<5;i++)
                    {
                        var stone=Post(barriers,i==4 ? "YardChalk" : i%2==0 ? "YardFlint" : "YardStone",
                            p+turn*new Vector3(.023f*(i%3),.15f+.29f*(i/2),i==4 ? .14f : i%2==0 ? -.34f : .34f),
                            new Vector3(i==4?.71f:.64f,.28f,.665f));
                        stone.localRotation=turn*Quaternion.Euler(i==4 ? 5:0,4*i-11,0);
                    }
                    Rock(p+turn*new Vector3(-.34f,0,-.24f),.39f,5);
                    Rock(p+turn*new Vector3(.39f,0,.26f),.31f,27);
                }
            }
        }

        void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i=0;i<4;i++) colors.Add(tint);
            tris.Add(k); tris.Add(k+1); tris.Add(k+2);
            tris.Add(k); tris.Add(k+2); tris.Add(k+3);
        }
        void Line(Vector3 a,Vector3 b,float width,Color tint)
        {
            var edge=Vector3.Cross((b-a).normalized,Vector3.up)*width*.5f;
            Strip(a-edge,a+edge,b+edge,b-edge,tint);
        }
        void Tile(Vector3 p,float radius,float thickness,Color hue,float opacity)
        {
            if (opacity<=0) return;
            p.y+=.039f;
            hue.a=opacity;
            for (int i=0;i<6;i++)
            {
                var a=HexCorners[i]; var b=HexCorners[i+1];
                Strip(p+a*radius,p+b*radius,p+b*(radius-thickness),p+a*(radius-thickness),hue);
            }
        }
        void Trace(BattleTurn turn,float t,float moveUntil)
        {
            if (!match.IsHex) return;
            float lift=Ease(0,.09f,t);
            float fade=lift*(1-Ease(moveUntil,moveUntil+.19f,t));
            if (turn.Path.Count>1 && fade>0)
            {
                for (int r=-3;r<=3;r++)
                for (int q=-6;q<=6;q++)
                    if (Abs(q+.5f*r)<=5)
                        Tile(Ground(new Hex(q,r)),Radius*.98f,.013f,GoldLine,.135f*fade);
                Color pathColor=turn.Actor<4 ? MintLine : RubyLine;
                for (int i=0;i<turn.Path.Count;i++)
                {
                    var p=Ground(turn.Path[i]);
                    Tile(p,Radius*.87f,.045f,pathColor,.79f*fade);
                    Tile(p,Radius*.79f,Radius*.79f,pathColor,.105f*fade);
                    if (i==0) continue;
                    var prev=Ground(turn.Path[i-1]);
                    var heading=(p-prev).normalized;
                    var wing=Vector3.Cross(heading,Vector3.up)*.16f;
                    var tip=(p+prev)*.5f+Vector3.up*.056f+heading*.13f;
                    Line(tip,tip+wing-heading*.26f,.067f,GoldLine*fade);
                    Line(tip,tip-wing-heading*.26f,.067f,GoldLine*fade);
                }
            }
            foreach (var rock in match.Rocks) Tile(Ground(rock),Radius*.9f,.039f,GoldLine,.36f*fade);
            foreach (var cover in match.Cover)
                Tile(Ground(cover),Radius*.94f,.041f,GoldLine,lift*(1-Ease(.54f,.86f,t))*.73f);
            float spell=Ease(.18f,.42f,t)*(1-Ease(.61f,.96f,t));
            var hue=SkillColor(turn);
            foreach (var hex in turn.Area)
            {
                Tile(Ground(hex),Radius*.93f,.052f,hue,.86f*spell);
                Tile(Ground(hex),Radius*.87f,Radius*.87f,hue,.18f*spell);
            }
        }

        void DisplayInk()
        {
            ink.Clear();
            if (vertices.Count==0) return;
            ink.SetVertices(vertices);
            ink.SetColors(colors);
            ink.SetTriangles(tris,0);
            vertices.Clear();
            tris.Clear();
            colors.Clear();
        }
    }
}
