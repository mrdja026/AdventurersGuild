using System.Collections.Generic;
using UnityEngine;

sealed partial class CourtyardWorld
{
    Mesh yardRock, yardBush;
    Material stoneDetail, woodDetail, plantDetail;

    void PrepareYardDetails()
    {
        if (stoneDetail) return;
        stoneDetail=new Material(Resources.Load<Shader>(Folder+"ChurchyardFlint")) {name="Weathered stone"};
        woodDetail=new Material(paint) {name="Aged timber"};
        const int size=256;
        var wood=new Texture2D(size,size,TextureFormat.RGB24,true) {name="Timber grain",anisoLevel=4};
        var pix=new Color32[size*size];
        for (int y=0;y<size;y++)
        for (int x=0;x<size;x++)
        {
            float knot=Mathf.Exp(-((x-73)*(x-73)*.0036f+(y-158)*(y-158)*.00046f));
            float ring=x+8*Mathf.PerlinNoise(x*.022f,y*.012f)+16*knot;
            float age=Mathf.PerlinNoise(x*.053f,y*.021f);
            float cut=Mathf.Pow(.5f+.5f*Mathf.Sin(ring*.88f),6);
            float g=.58f+.36f*age+.39f*Mathf.PerlinNoise(ring*.37f,y*.019f)-.18f*cut-.26f*knot;
            pix[y*size+x]=new Color(g*.44f,g*.32f,g*.215f);
        }
        wood.SetPixels32(pix); wood.Apply(true,true);
        woodDetail.SetTexture("_BaseMap",wood);
        plantDetail=new Material(paint) {name="Yard foliage"};
        plantDetail.SetColor("_BaseColor",new Color(.23f,.32f,.14f));
        plantDetail.SetFloat("_Cull",0);
    }

    void DetailedWell(Transform rootWell)
    {
        PrepareYardDetails();
        foreach(var r in rootWell.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
        Transform Part(PrimitiveType shape,Vector3 p,Vector3 size,Material material)
        {
            var o=GameObject.CreatePrimitive(shape);
            Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(rootWell,false);
            o.transform.localPosition=p;
            o.transform.localScale=size;
            o.GetComponent<MeshRenderer>().sharedMaterial=material;
            return o.transform;
        }
        // Ring of individually offset weathered stones, a dark open centre,
        // timber uprights and a pitched shingle roof.
        var dark=new Material(paint) {name="Well water"};
        dark.SetColor("_BaseColor",new Color(.055f,.105f,.095f));
        Part(PrimitiveType.Cylinder,new Vector3(0,.30f,0),new Vector3(1.1f,.025f,1.1f),dark);
        // Back the joints with a second ring while keeping the well opening hollow.
        for(int i=0;i<24;i++)
        {
            float a=i*Mathf.PI*2/24;
            var joint=Part(PrimitiveType.Cube,new Vector3(.48f*Mathf.Cos(a),.405f,.48f*Mathf.Sin(a)),
                new Vector3(.14f,.75f,.11f),paints["FigCoal"]);
            joint.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
        }
        for(int row=0;row<4;row++)
        for(int i=0;i<12;i++)
        {
            float a=(i+.5f*(row%2))*Mathf.PI*2/12;
            float radius=.53f+.012f*Mathf.Sin(i*4.8f+row*2.3f);
            var b=Part(PrimitiveType.Cube,new Vector3(radius*Mathf.Cos(a),.12f+row*.19f,radius*Mathf.Sin(a)),
                new Vector3(.302f,.173f,.22f),stoneDetail);
            b.GetComponent<MeshFilter>().sharedMesh=WorkshopMeshes.Chamfer();
            b.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
        }
        foreach(int side in new[]{-1,1})
        {
            Part(PrimitiveType.Cube,new Vector3(side*.64f,1.06f,0),new Vector3(.16f,1.62f,.16f),woodDetail);
            for(int i=0;i<7;i++)
            {
                var tile=Part(PrimitiveType.Cube,new Vector3((i-3)*.20f,1.81f,side*.24f),
                    new Vector3(.195f,.075f,.59f),woodDetail);
                tile.localRotation=Quaternion.Euler(side*28,0,0);
            }
        }
        Part(PrimitiveType.Cube,new Vector3(0,1.95f,0),new Vector3(1.48f,.10f,.11f),woodDetail);
        Part(PrimitiveType.Cylinder,new Vector3(0,1.23f,0),new Vector3(.14f,.38f,.14f),woodDetail).localRotation=Quaternion.Euler(0,0,90);
        Part(PrimitiveType.Cylinder,new Vector3(0,.93f,0),new Vector3(.018f,.20f,.018f),paints["YardLinen"]);
        Part(PrimitiveType.Cylinder,new Vector3(0,.69f,0),new Vector3(.19f,.13f,.19f),woodDetail);
    }

    void DetailedNature(Transform holder,string type)
    {
        PrepareYardDetails();
        if (type=="Rock" && !yardRock) yardRock=MakeRock();
        if (type=="Bush" && !yardBush) yardBush=MakeBush();
        foreach(var r in holder.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
        var go=new GameObject("Weathered "+type,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(holder,false);
        go.GetComponent<MeshFilter>().sharedMesh=type=="Rock"?yardRock:yardBush;
        go.GetComponent<MeshRenderer>().sharedMaterial=type=="Rock"?stoneDetail:plantDetail;
    }

    static Mesh MakeRock()
    {
        const int rings=12, sides=20;
        var vertices=new Vector3[(rings+1)*(sides+1)];
        var uv=new Vector2[vertices.Length];
        var tri=new List<int>();
        for(int j=0;j<=rings;j++)
        for(int i=0;i<=sides;i++)
        {
            float a=i*2*Mathf.PI/sides, b=j*Mathf.PI/rings;
            float n=.84f+.25f*Mathf.PerlinNoise(i*.47f,j*.63f);
            int k=j*(sides+1)+i;
            vertices[k]=new Vector3(Mathf.Sin(b)*Mathf.Cos(a)*n*.55f,
                (Mathf.Cos(b)+.7f)*n*.39f,Mathf.Sin(b)*Mathf.Sin(a)*n*.46f);
            uv[k]=new Vector2(i/(float)sides,j/(float)rings);
            if(i<sides && j<rings) {int q=k+sides+1;tri.AddRange(new[]{k,k+1,q,k+1,q+1,q});}
        }
        var mesh=new Mesh {name="Weathered rock",vertices=vertices,uv=uv,triangles=tri.ToArray()};
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }

    static Mesh MakeBush()
    {
        var v=new List<Vector3>(); var tri=new List<int>(); var rng=new System.Random(351);
        float Next()=> (float)rng.NextDouble();
        for(int i=0;i<350;i++)
        {
            float a=Next()*Mathf.PI*2, h=.12f+Next()*.84f;
            float radius=(.25f+Next()*.28f)*Mathf.Sin(Mathf.PI*h);
            var p=new Vector3(Mathf.Cos(a)*radius,h,Mathf.Sin(a)*radius);
            var across=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.035f+Next()*.035f);
            var up=new Vector3(-Mathf.Sin(a)*.025f,.10f+Next()*.10f,Mathf.Cos(a)*.025f);
            int k=v.Count; v.Add(p-across); v.Add(p+up); v.Add(p+across); v.Add(p-up*.25f);
            tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        var mesh=new Mesh {name="Individual shrub leaves",vertices=v.ToArray(),triangles=tri.ToArray()};
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
}
