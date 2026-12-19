using System.Collections.Generic;
using UnityEngine;

sealed partial class CourtyardWorld
{
    readonly System.Random random = new System.Random(42);
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
    static float Shore(float x) => -5+Mathf.Lerp(-10 + .24f*(x+3) + .67f*Mathf.Sin((x+3)*.32f),
        -12.64f+.23f*Mathf.Sin(x),Mathf.SmoothStep(0,1,(x+1.9f)/2.2f));

    static float Trail(float x,float z)
    {
        float lane = Mathf.Abs(x + 2 + Mathf.Sin(-z*.53f)*1.4f);
        if (z < -6) lane = Mathf.Abs(x+3);
        float cross = Mathf.Abs(z-.37f*x+.85f);
        float yard = new Vector2((x-7)*.77f,z+1.6f).magnitude;
        float square = new Vector2(x*.73f,z).magnitude;
        float d = Mathf.Min(lane-1.3f,cross-1.16f);
        d = Mathf.Min(d,Mathf.Max(Mathf.Abs(x-5.6f)-6.1f,Mathf.Abs(z+7.24f)-1.94f));
        d = Mathf.Min(d,new Vector2((x+5.1f)*1.5f,z+.9f).magnitude-3.4f);
        d = Mathf.Min(d,new Vector2(x-.4f,(z+4)*1.9f).magnitude-2.1f);
        d = Mathf.Min(d,new Vector2(x-1,z-2.5f).magnitude-1.25f);
        d = Mathf.Min(d,Mathf.Min(yard-3.15f,square-2.15f));
        return Mathf.Clamp01(.55f - d*.78f + (Mathf.PerlinNoise(x*1.3f,z*1.3f)-.5f)*.85f);
    }

    void Landscape()
    {
        var surface = new Material(Resources.Load<Shader>(Folder+"Meadow"));
        surface.SetTexture("_Grass",Resources.Load<Texture2D>(Folder+"aerial_grass_rock"));
        surface.SetTexture("_Dirt",Resources.Load<Texture2D>(Folder+"rock_path"));
        hasBanks=LoadBanks(surface);
        Grid("Meadow",surface,false);
        if (!hasBanks) Grid("River",surface,true);
        Bridge();
        for (int i=0;i<290;i++)
        {
            float x=Range(-29,29), z=Range(-25,29);
            if (hasBanks && z<-8 && Mathf.Abs(x)<15) continue;
            if (Mathf.Abs(z-Shore(x))<2 || Mathf.Abs(x+3)<2) continue;
            // Keep the view down the lane open, especially on the near bank.
            if (x>-15 && x<16 && z>-17 && z<11) continue;
            string tree = i%8==0 ? "GoldOak" : i%3==0 ? "Oak" : "Fir";
            Place(tree,x,z,Range(0,360),Range(.65f,1.55f));
        }
        Place("GoldOak",-9,5,60,1.13f);
        Place("Oak",2.2f,7.9f,24,.98f);
        Place("Fir",12.75f,6.7f,104,1.24f);
        Place("Oak",14.8f,1.2f,87,1.22f);
        Place("Fir",-12,2.1f,89,1.28f);
        Place("Oak",-13.4f,-5.5f,51,1.15f);
        Place("GoldOak",-10,-9.5f,118,.87f);
        Place("Fir",17.8f,-8.47f,51,1.12f);
        for(int i=0;!hasBanks && i<210;i++)
        {
            float x=Range(-23,23), z=Shore(x)+(i%2==0 ? 1 : -1)*Range(1.35f,2.4f);
            if (Mathf.Abs(x+3)<1.6f) continue;
            Place(i%5==0 ? "Bush":"Rock",x,z,Range(0,360),Range(.25f,.99f),-.24f);
        }
        for (int i=0;i<235;i++)
        {
            float x=Range(-20,20),z=Range(-15,15);
            if (hasBanks && z<-9) continue;
            if (Trail(x,z)>.16f || Mathf.Abs(z-Shore(x))<2) continue;
            if (x>-13 && x<12 && z>-10 && z<9.5f) continue;
            Place(i%2==0?"Bush":"Rock",x,z,Range(0,360),Range(.5f,1.55f),-.2f);
        }
        foreach (var p in new[]{(-7.3f,-1.1f),(1.45f,4.4f),(2.35f,4.55f),(4.45f,5f),
            (10.85f,3.7f),(-8f,-6.8f),(-6.6f,-7.15f),(1f,-10.15f),(3.2f,-10.34f),(12.4f,-.7f)})
        {
            if (hasBanks && p.Item2<-9) continue;
            Place("Rock",p.Item1,p.Item2,Range(0,360),.71f,-.23f);
            Place("Bush",p.Item1+.52f,p.Item2+.28f,Range(0,360),.92f);
        }
        GroundCover();
    }

    void Grid(string label,Material mat,bool water)
    {
        const int n=320;
        int rows=water ? 24 : n;
        var vertices=new Vector3[(n+1)*(rows+1)];
        var tint=new Color[vertices.Length];
        var faces=new int[6*n*rows];
        int k=0;
        for(int j=0;j<=rows;j++)
        for(int i=0;i<=n;i++)
        {
            int a=j*(n+1)+i;
            float x=80f*i/n-40;
            float z=water ? Shore(x)+6f*j/rows-3 : 72f*j/rows-36;
            float bank=Mathf.Abs(z-Shore(x));
            float noise=Mathf.PerlinNoise(x*.31f+4,z*.29f+6);
            float height=Mathf.Lerp(-.8f,0,Mathf.SmoothStep(0,1,(bank-1.05f)/1.1f));
            if (hasBanks) height=-Mathf.SmoothStep(0,2,(-z-8.25f)/.45f);
            height += (noise-.5f)*Mathf.Clamp01((Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))-13)*.18f);
            vertices[a]=new Vector3(x,water ? -.21f:height,z);
            tint[a]=water ? new Color(.13f+.61f*bank/2+noise*.2f,0,1) : new Color(Trail(x,z),noise,0);
            if (hasBanks && z<-7.25f)
            {
                // Continue the imported footpath onto the level training yard.
                float fade=Mathf.SmoothStep(0,1,(-7.25f-z)/.95f);
                float trail=1-Mathf.SmoothStep(0,1,(Mathf.Abs(x-2.17f)-.41f)*2);
                tint[a]=Color.Lerp(tint[a],new Color(trail,.59f,0),fade);
            }
            if (i==n || j==rows) continue;
            int b=a+n+1;
            faces[k++]=a;faces[k++]=b;faces[k++]=b+1;
            faces[k++]=a;faces[k++]=b+1;faces[k++]=a+1;
        }
        Surface(label,vertices,faces,mat,tint);
    }

    void Surface(string label,Vector3[] verts,int[] faces,Material material,Color[] colors=null)
    {
        var mesh=new Mesh { name=label, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
            vertices=verts,triangles=faces };
        if (colors!=null) mesh.colors=colors;
        mesh.RecalculateNormals();
        var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(root,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=material;
    }

    void GroundCover()
    {
        // One mesh per pigment for the small grass and wildflowers along path edges.
        var colors=new[]{"#657D3E","#81944C","#506B35"};
        for(int c=0;c<colors.Length;c++)
        {
            var v=new List<Vector3>();
            var t=new List<int>();
            for (int i=0;i<3100;i++)
            {
                float x=Range(-18,18),z=Range(-13,14);
                if (hasBanks && z<-9.35f) continue;
                if (Mathf.Abs(z-Shore(x))<2 || Trail(x,z)>.2f) continue;
                // Keep plants out from under the lodge landing and steps.
                if (x>-7.4f && x<1.4f && z>2.2f && z<8f) continue;
                if (Mathf.Abs(x+10)<3.5f && Mathf.Abs(z+1.1f)<2.4f) continue;
                for(int j=0;j<7;j++)
                {
                    Vector3 p=new Vector3(x+Range(-.22f,.22f),-.02f,z+Range(-.22f,.22f));
                    Vector3 dir=Quaternion.Euler(0,Range(0,360),0)*Vector3.forward;
                    Blade(v,t,p,dir,Range(.13f,.32f),Range(.012f,.025f));
                }
            }
            ColorUtility.TryParseHtmlString(colors[c],out Color tone);
            var mat=Paint(colors[c],tone);
            mat.SetFloat("_Cull",0);
            Surface("Verge",v.ToArray(),t.ToArray(),mat);
        }
        if (!hasBanks) RiverPlants();
        FlowerVerge();
        FernUnderstory();
    }

    static void Blade(List<Vector3> v,List<int> t,Vector3 p,Vector3 dir,float height,float width)
    {
        var side=Vector3.Cross(dir,Vector3.up)*width;
        var mid=p+Vector3.up*(height*.56f)+dir*(height*.13f);
        var tip=p+Vector3.up*height+dir*(height*.42f);
        int a=v.Count;
        v.Add(p-side);v.Add(p+side);v.Add(mid-side*.6f);v.Add(mid+side*.6f);v.Add(tip);
        t.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3,a+2,a+4,a+3});
    }

    void RiverPlants()
    {
        // Batched blades and seed heads, concentrated at the banks without
        // putting geometry across the bridge or its approaches.
        for(int kind=0;kind<3;kind++)
        {
            var v=new List<Vector3>(); var t=new List<int>();
            int count=kind==2 ? 2800 : 6000;
            for(int i=0;i<count;i++)
            {
                float x=Range(-20,20), bank=Range(1.9f,3.6f);
                float z=Shore(x)+(i%2==0 ? bank : -bank);
                if(Mathf.Abs(x+3)<2.05f || Trail(x,z)>.2f) continue;
                float y=Mathf.Lerp(-.8f,0,Mathf.SmoothStep(0,1,(bank-1.05f)/1.1f));
                var p=new Vector3(x,y-.015f,z);
                float a=Range(0,Mathf.PI*2), height=kind==2?Range(.48f,.85f):Range(.18f,.58f);
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Blade(v,t,p,dir,height,kind==2?.012f:Range(.012f,.024f));
            }
            string hex=kind==0?"#556D37":kind==1?"#85964D":"#727F43";
            ColorUtility.TryParseHtmlString(hex,out Color tone);
            var material=Paint("River plants "+kind,tone); material.SetFloat("_Cull",0);
            Surface("Riverbank reeds",v.ToArray(),t.ToArray(),material);
        }
    }

    void FlowerVerge()
    {
        // Small five-petalled heads sit above separate green stems; grouped
        // meshes keep the extra detail inexpensive.
        string[] colors={"#E9E4CA","#D5AD57","#9E8DB6"};
        for(int c=0;c<colors.Length;c++)
        {
            var petals=new List<Vector3>(); var faces=new List<int>();
            var stems=new List<Vector3>(); var stemFaces=new List<int>();
            for(int cluster=0;cluster<260;cluster++)
            {
                float x=Range(-16,16),z=Range(-12,12);
                if (hasBanks && z<-9.35f) continue;
                if(Trail(x,z)>.12f || Mathf.Abs(z-Shore(x))<2.1f ||
                    (x>-7.4f && x<1.4f && z>2.2f && z<8f) ||
                    (Mathf.Abs(x+10)<3.5f && Mathf.Abs(z+1.1f)<2.4f)) continue;
                for(int flower=0;flower<4;flower++)
                {
                    var p=new Vector3(x+Range(-.17f,.17f),-.01f,z+Range(-.17f,.17f));
                    float h=Range(.15f,.32f),angle=Range(0,Mathf.PI*2);
                    var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Blade(stems,stemFaces,p,direction,h,.008f);
                    var center=p+Vector3.up*h+direction*(h*.42f);
                    float r=Range(.025f,.045f);
                    for(int petal=0;petal<5;petal++)
                    {
                        float a=petal*Mathf.PI*2/5;
                        var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var side=new Vector3(-outward.z,0,outward.x)*r*.38f;
                        int k=petals.Count;
                        petals.Add(center);petals.Add(center+outward*r*.55f+side);
                        petals.Add(center+outward*r*1.3f);petals.Add(center+outward*r*.55f-side);
                        faces.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                    }
                }
            }
            ColorUtility.TryParseHtmlString(colors[c],out Color tint);
            var mat=Paint("Flower "+c,tint);mat.SetFloat("_Cull",0);
            var green=Paint("Flower stems",new Color(.29f,.39f,.17f));green.SetFloat("_Cull",0);
            Surface("Wildflowers",petals.ToArray(),faces.ToArray(),mat);
            Surface("Flower stems",stems.ToArray(),stemFaces.ToArray(),green);
        }
    }

    void FernUnderstory()
    {
        for(int variant=0;variant<2;variant++)
        {
            var vertices=new List<Vector3>(); var faces=new List<int>();
            for(int i=0;i<200;i++)
            {
                float x=Range(-13,13),z=Range(-12,12);
                if (hasBanks && z<-9.35f) continue;
                if(Trail(x,z)>.08f || Mathf.Abs(z-Shore(x))<2.2f ||
                    (x>-7.4f && x<1.4f && z>2.2f && z<8f) ||
                    (Mathf.Abs(x+10)<3.5f && Mathf.Abs(z+1.1f)<2.4f)) continue;
                // Small, low clusters keep sightlines open in the working yard.
                var origin=new Vector3(x,.015f,z);
                float size=Range(.25f,.53f);
                for(int frond=0;frond<8;frond++)
                {
                    float angle=frond*Mathf.PI/4+Range(-.17f,.17f);
                    var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var across=new Vector3(-dir.z,0,dir.x);
                    for(int leaf=1;leaf<=5;leaf++)
                    {
                        float u=leaf/6f;
                        var center=origin+dir*(size*u)+Vector3.up*(size*(.42f*u-.24f*u*u));
                        float length=size*.24f*(1-u*.65f);
                        for(int side=-1;side<=1;side+=2)
                        {
                            var tip=center+across*(side*length)+dir*(length*.25f);
                            int k=vertices.Count;
                            vertices.Add(center);vertices.Add((center+tip)*.5f+dir*length*.22f);
                            vertices.Add(tip);vertices.Add((center+tip)*.5f-dir*length*.22f);
                            faces.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                        }
                    }
                }
            }
            var mat=Paint("Fern understory "+variant,variant==0?new Color(.26f,.35f,.15f):new Color(.34f,.41f,.19f));
            mat.SetFloat("_Cull",0);
            Surface("Fern understory",vertices.ToArray(),faces.ToArray(),mat);
        }
    }

    void Bridge()
    {
        PrepareYardDetails();
        if (RiversideArchitecture.Place(root))
        {
            // Preserve the landscape seed across the two bridge variants.
            for(int i=0;i<22;i++) Range(2.44f,2.6f);
            return;
        }
        void Beam(string key,float x,float y,float z,float w,float h,float d)
        {
            var plank=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(plank.GetComponent<Collider>());
            plank.transform.SetParent(root,false);
            plank.transform.position=new Vector3(x,y,z-5);
            plank.transform.localScale=new Vector3(w,h,d);
            plank.GetComponent<Renderer>().sharedMaterial=key=="YardFlint" ? stoneDetail : woodDetail;
        }
        for (int i=0;i<22;i++)
            Beam(i%3==0?"YardCedar":"YardPine",-3,-.055f,-13.15f+i*.30f,Range(2.44f,2.6f),.15f,.285f);
        foreach(float x in new[]{-4.15f,-1.85f})
        {
            Beam("YardOak",x,.75f,-10,.12f,.13f,6.5f);
            Beam("YardOak",x,.36f,-10,.07f,.09f,6.5f);
            Beam("YardWalnut",x,-.17f,-10,.23f,.23f,6.5f);
            for(int i=0;i<5;i++) Beam("YardOak",x,0,-13.12f+i*1.56f,.21f,1.94f,.21f);
            foreach(float z in new[]{-13.12f,-6.88f})
                Beam("YardFlint",x,-.10f,z,.43f,.24f,.48f);
        }
        var iron=paints["YardIron"];
        var glow=new Material(paint) {name="Lantern amber"};
        glow.SetColor("_BaseColor",new Color(1f,.58f,.22f));
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor",new Color(1f,.35f,.07f)*1.2f);
        void Fixture(PrimitiveType shape,Vector3 p,Vector3 size,Material material)
        {
            var part=GameObject.CreatePrimitive(shape);
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(root,false); part.transform.localPosition=p-Vector3.forward*5;
            part.transform.localScale=size; part.GetComponent<Renderer>().sharedMaterial=material;
        }
        foreach(var point in new[]{new Vector3(-4.15f,1.04f,-13.12f),new Vector3(-1.85f,1.04f,-6.88f)})
        {
            Fixture(PrimitiveType.Cube,point+Vector3.up*.21f,new Vector3(.19f,.34f,.19f),glow);
            Fixture(PrimitiveType.Cube,point+Vector3.up*.035f,new Vector3(.25f,.05f,.25f),iron);
            Fixture(PrimitiveType.Cube,point+Vector3.up*.405f,new Vector3(.27f,.06f,.27f),iron);
            foreach(float dx in new[]{-.105f,.105f}) foreach(float dz in new[]{-.105f,.105f})
                Fixture(PrimitiveType.Cube,point+new Vector3(dx,.21f,dz),new Vector3(.025f,.35f,.025f),iron);
        }
    }
}
