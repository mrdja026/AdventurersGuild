using System.Collections.Generic;
using UnityEngine;

sealed partial class CourtyardWorld
{
    readonly System.Random random = new System.Random(42);
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
    static float Shore(float x) => Mathf.Lerp(-10 + .24f*(x+3) + .67f*Mathf.Sin((x+3)*.32f),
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
        Grid("Meadow",surface,false);
        Grid("River",surface,true);
        Bridge();
        for (int i=0;i<290;i++)
        {
            float x=Range(-29,29), z=Range(-25,29);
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
        for(int i=0;i<210;i++)
        {
            float x=Range(-23,23), z=Shore(x)+(i%2==0 ? 1 : -1)*Range(1.35f,2.4f);
            if (Mathf.Abs(x+3)<1.6f) continue;
            Place(i%5==0 ? "Bush":"Rock",x,z,Range(0,360),Range(.25f,.99f),-.24f);
        }
        for (int i=0;i<235;i++)
        {
            float x=Range(-20,20),z=Range(-15,15);
            if (Trail(x,z)>.16f || Mathf.Abs(z-Shore(x))<2) continue;
            if (x>-13 && x<12 && z>-10 && z<9.5f) continue;
            Place(i%2==0?"Bush":"Rock",x,z,Range(0,360),Range(.5f,1.55f),-.2f);
        }
        foreach (var p in new[]{(-7.3f,-1.1f),(1.45f,4.4f),(2.35f,4.55f),(4.45f,5f),
            (10.85f,3.7f),(-8f,-6.8f),(-6.6f,-7.15f),(1f,-10.15f),(3.2f,-10.34f),(12.4f,-.7f)})
        {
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
            height += (noise-.5f)*Mathf.Clamp01((Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))-13)*.18f);
            vertices[a]=new Vector3(x,water ? -.21f:height,z);
            tint[a]=water ? new Color(.13f+.61f*bank/2+noise*.2f,0,1) : new Color(Trail(x,z),noise,0);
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
        var colors=new[]{"#779345","#98A745","#596E32","#F2C04C","#F4ECD2","#A095DE"};
        for(int c=0;c<colors.Length;c++)
        {
            var v=new List<Vector3>();
            var t=new List<int>();
            for (int i=0;i<(c<3 ? 2400:330);i++)
            {
                float x=Range(-18,18),z=Range(-13,14);
                if (Mathf.Abs(z-Shore(x))<2 || Trail(x,z)>.2f) continue;
                for(int j=0;j<(c<3 ? 7:4);j++)
                {
                    Vector3 p=new Vector3(x+Range(-.22f,.22f),-.02f,z+Range(-.22f,.22f));
                    Vector3 dir=Quaternion.Euler(0,Range(0,360),0)*Vector3.forward;
                    Vector3 w=Vector3.Cross(dir,Vector3.up)*.028f;
                    Vector3 tip=p+dir*.09f+Vector3.up*Range(.12f,.31f);
                    int a=v.Count;
                    if(c>=3) p=tip-Vector3.up*.045f-dir*.04f;
                    v.Add(p-w);v.Add(tip);v.Add(p+w);
                    t.Add(a);t.Add(a+1);t.Add(a+2);
                }
            }
            ColorUtility.TryParseHtmlString(colors[c],out Color tone);
            var mat=Paint(colors[c],tone);
            mat.SetFloat("_Cull",0);
            Surface("Verge",v.ToArray(),t.ToArray(),mat);
        }
    }

    void Bridge()
    {
        void Beam(string key,float x,float y,float z,float w,float h,float d)
        {
            var plank=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(plank.GetComponent<Collider>());
            plank.transform.SetParent(root,false);
            plank.transform.position=new Vector3(x,y,z);
            plank.transform.localScale=new Vector3(w,h,d);
            plank.GetComponent<Renderer>().sharedMaterial=paints[key];
        }
        for (int i=0;i<22;i++)
            Beam(i%3==0?"YardCedar":"YardPine",-3,-.055f,-13.15f+i*.30f,Range(2.44f,2.6f),.15f,.285f);
        foreach(float x in new[]{-4.15f,-1.85f})
        {
            Beam("YardOak",x,.75f,-10,.12f,.13f,6.5f);
            Beam("YardWalnut",x,-.17f,-10,.23f,.23f,6.5f);
            for(int i=0;i<5;i++) Beam("YardOak",x,0,-13.12f+i*1.56f,.21f,1.94f,.21f);
        }
    }
}
