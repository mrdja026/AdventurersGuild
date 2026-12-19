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
        Mesh groundLines;
        GameObject grid;

        // The grid is part of the ground. Keep the animated path and spell
        // effects separate so that pausing never erases the playable cells.
        void SetTacticalGrid()
        {
            if (grid) grid.SetActive(match.IsHex);
            if (!match.IsHex) return;
            if (!grid)
            {
                grid=new GameObject("Tactical grid",typeof(MeshFilter),typeof(MeshRenderer));
                grid.transform.SetParent(glade,false);
                groundLines=new Mesh { name="Hex inlay" };
                grid.GetComponent<MeshFilter>().sharedMesh=groundLines;
                var surface=grid.GetComponent<MeshRenderer>();
                var material=new Material(Resources.Load<Shader>(Folder+"HexInlay"));
                surface.sharedMaterial=material;
                surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                owned.Add(groundLines);
                owned.Add(material);
            }
            var points=new List<Vector3>();
            grid.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Study",AtHeath ? 1:0);
            var details=new List<Vector3>();
            var faces=new List<int>();
            var blocked=new HashSet<Hex>(match.Cover);
            blocked.UnionWith(match.Rocks);
            for (int r=-3;r<=3;r++)
            for (int q=-6;q<=6;q++)
            {
                if (Abs(2*q+r)>10) continue;
                var cell=new Hex(q,r);
                Vector3 center=Ground(cell)+Vector3.up*(UsingStudy ? .032f : .014f);
                int first=points.Count;
                float mark=blocked.Contains(cell) ? 1 : 0;
                for (int j=0;j<6;j++)
                {
                    Vector3 v=HexCorners[j]*Radius;
                    points.Add(center+v);
                    details.Add(new Vector3(v.x,v.z,mark));
                    if (j<2) continue;
                    faces.Add(first);
                    faces.Add(first+j-1);
                    faces.Add(first+j);
                }
            }
            groundLines.Clear();
            groundLines.SetVertices(points);
            groundLines.SetUVs(0,details);
            groundLines.SetTriangles(faces,0);
        }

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
            bool church=match.IsHex && ChurchScenery.Ready;
            foreach (var item in oldBackdrop) item.SetActive(!church);
            groundRenderer.sharedMaterial=church ? churchGround : woodlandGround;
            groundRenderer.GetComponent<MeshFilter>().sharedMesh=rollingTerrain;
            if (barriers)
            {
                barriers.gameObject.SetActive(false);
                Object.Destroy(barriers.gameObject);
            }
            if (!match.IsHex) return;
            barriers=new GameObject("Obstacles").transform;
            barriers.SetParent(glade,false);
            if (PlaceStudy()) return;
            void Flint(Vector3 p,float size,float yaw,float width,float height,float depth)
            {
                var stone=ChurchScenery.Place(barriers,4,"Churchyard stone",p,yaw,size);
                if (stone) stone.localScale=Vector3.Scale(stone.localScale,new Vector3(width,height,depth));
            }
            void Votive(Vector3 p)
            {
                world.Piece(PrimitiveType.Cylinder,"YardChalk",p+Vector3.up*.055f,
                    new Vector3(.075f,.055f,.075f),barriers);
                var flame=MakePiece(PrimitiveType.Sphere,dawn,p+Vector3.up*.16f,
                    new Vector3(.045f,.10f,.045f),barriers);
                flame.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                Lamp(barriers,p+Vector3.up*.2f,new Color(1,.57f,.24f),1.15f,match.Mission==Posting.Crossfire ? .08f : .6f);
            }
            if (match.Mission==Posting.Crossfire && ChurchScenery.PlaceCrossfire(barriers))
            {
                foreach (var item in oldBackdrop) item.SetActive(false);
                groundRenderer.sharedMaterial=ChurchScenery.Heath;
                groundRenderer.GetComponent<MeshFilter>().sharedMesh=levelTerrain;
                Votive(new Vector3(-.43f,0,-.41f));
                Votive(new Vector3(-.54f,0,-.29f));
                Votive(new Vector3(.46f,0,-.43f));
                Votive(new Vector3(-1.91f,0,-.32f));
                Votive(new Vector3(1.89f,0,-.32f));
                Lamp(barriers,new Vector3(5.8f,1.2f,5.15f),new Color(1,.58f,.26f),4,1.4f);
                return;
            }
            if (church)
            {
                for (int i=0;i<9;i++) ChurchScenery.PlaceDetail(barriers,i);
                Flint(new Vector3(0,-.02f,Shrine.z),1.05f,22,1.4f,.86f,1.3f);
                // Fit the scan into the battle camera while keeping its
                // nearest edge beyond the northernmost playable row.
                float chapelX=match.Mission==Posting.SplitPatrol ? 4.55f : -4.55f;
                ChurchScenery.Place(barriers,0,"Churchyard chapel",new Vector3(chapelX,-.05f,6.6f),180,.3f);
                if (match.Mission==Posting.BrokenWall)
                {
                    ChurchScenery.Wall(barriers,new Vector3(4.55f,0,5.51f),-5,11,842);
                    ChurchScenery.Wall(barriers,new Vector3(-9.34f,0,-.36f),88,7,387);
                }
                else if (match.Mission==Posting.SplitPatrol)
                {
                    // Two sections of stockade leave the watch light visible.
                    foreach (float x in new[]{-6.7f,-4.6f,-2.5f,7.65f})
                    {
                        var fence=world.Place("Palisade",x,5.85f,180+x*1.6f,.86f);
                        fence.SetParent(barriers,false);
                    }
                }
                // Dressing stays outside the legal board and never contributes
                // colliders, cover, or routes to the battle simulation.
                for (int side=-1;side<=1;side+=2)
                {
                    int variation=(int)match.Mission;
                    ChurchScenery.Place(barriers,1+(variation%3),"Churchyard perimeter grave",new Vector3(side*9.1f,0,4.5f),side*(14+variation*7),1.15f);
                    ChurchScenery.Place(barriers,1+((variation+1)%3),"Churchyard perimeter grave",new Vector3(side*9.55f,0,1.8f-variation*.35f),side*-12,1.05f);
                    ChurchScenery.Place(barriers,1+((variation+2)%3),"Churchyard perimeter grave",new Vector3(side*9.1f,0,-3.5f),side*9,1.1f);
                    Flint(new Vector3(side*9.65f,0,-5.2f),.9f,side*67,1.55f,.62f,1.35f);
                    Flint(new Vector3(side*8.8f,0,5.9f),1f,side*48,1.35f,.65f,1.2f);
                    Flint(new Vector3(side*(9.2f+variation*.18f),0,-4.5f),.44f,side*23,1.4f,.53f,1.15f);
                    Votive(new Vector3(side*8.65f,0,4.2f));
                }
            }
            void Rock(Vector3 p,float size,float yaw)
            {
                if (church)
                {
                    Flint(p,size/.85f,yaw,1.35f,.72f,1.2f);
                    return;
                }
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
                if (church)
                {
                    if (match.Mission==Posting.BrokenWall)
                    {
                        ChurchScenery.Wall(barriers,p,cell.R*24,2,41+cell.R);
                        Flint(p+new Vector3(.18f,0,-.32f),.41f,71,1.35f,.57f,1.1f);
                    }
                    else
                    {
                        int variant=1+Abs(cell.Q)%3;
                        ChurchScenery.Place(barriers,variant,"Churchyard grave",p,cell.Q*9);
                        if (cell.Q==0) Votive(p+new Vector3(.37f,0,-.28f));
                    }
                    continue;
                }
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
            bool study=AtHeath;
            float outer=study ? .368f : .42f, inner=study ? .312f : .376f;
            for (int unit=0;unit<pawns.Length;unit++)
            {
                Vector3 foot=pawns[unit].Body.localPosition+Vector3.up*.026f;
                var team=unit<4 ? MintLine : RubyLine;
                team.a=unit==turn.Actor ? .87f : study ? .79f : .46f;
                const int sides=32;
                Vector3 a=Vector3.right;
                for (int j=1;j<=sides;j++)
                {
                    float radians=j*(2*PI/sides);
                    var b=new Vector3(Cos(radians),0,Sin(radians));
                    Strip(foot+a*outer,foot+b*outer,foot+b*inner,foot+a*inner,team);
                    a=b;
                }
            }
            float lift=Ease(0,.09f,t);
            float fade=lift*(1-Ease(moveUntil,moveUntil+.19f,t));
            if (turn.Path.Count>1 && fade>0)
            {
                Color pathColor=turn.Actor<4 ? MintLine : RubyLine;
                for (int i=0;i<turn.Path.Count;i++)
                {
                    var p=Ground(turn.Path[i]);
                    Tile(p,Radius*.87f,.045f,pathColor,.79f*fade);
                    Tile(p,Radius*.79f,Radius*.79f,pathColor,.105f*fade);
                    if (i==0) continue;
                    var prev=Ground(turn.Path[i-1]);
                    var heading=(p-prev).normalized;
                    var wing=Vector3.Cross(heading,Vector3.up)*.19f;
                    var tip=(p+prev)*.5f+Vector3.up*.068f+heading*.19f;
                    Line(tip-heading*.58f,tip,.054f,pathColor*fade);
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
