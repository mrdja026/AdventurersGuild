using UnityEngine;

sealed partial class CourtyardWorld
{
    // Replace only the yard's static display props. Existing transforms and
    // footprints are retained so work locations and walking routes stay put.
    void DressYardProp(Transform holder,string kind)
    {
        var original=holder.GetComponentsInChildren<MeshRenderer>(true);
        bool found=false;
        var bounds=new Bounds();
        foreach (var renderer in original)
        {
            var filter=renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            var b=filter.sharedMesh.bounds;
            var matrix=holder.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
            for (int i=0;i<8;i++)
            {
                var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                var p=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,sign));
                if (!found) { bounds=new Bounds(p,Vector3.zero); found=true; }
                else bounds.Encapsulate(p);
            }
        }
        if (!found || bounds.size.x<.01f || bounds.size.y<.01f || bounds.size.z<.01f) return;
        if (kind=="crate" && StationArt.Fit(holder,"Crate",bounds.center,bounds.size,0,true)) return;
        var detail=new GameObject("Weathered "+kind).transform;
        detail.SetParent(holder,false);
        detail.localPosition=bounds.min;
        detail.localScale=bounds.size;
        Transform Part(PrimitiveType shape,string paint,float x,float y,float z,float w,float h,float d) =>
            Piece(shape,paint,new Vector3(x,y,z),new Vector3(w,h,d),detail);
        void Beam(string paint,float x,float y,float z,float w,float h,float d) =>
            Part(PrimitiveType.Cube,paint,x,y,z,w,h,d).GetComponent<MeshFilter>().sharedMesh=WorkshopMeshes.Chamfer();
        bool Hang(float x,bool shield) => RealGear.Display(holder,
            bounds.min+Vector3.Scale(bounds.size,new Vector3(x,.52f,.32f)),shield,
            bounds.size.x*(shield ? .37f : .19f),bounds.size.y*(shield ? .64f : .82f));
        if (kind=="crate")
        {
            for (int i=0;i<5;i++)
            {
                float k=.102f+i*.199f;
                Beam(i%2==0?"YardOak":"YardCedar",k,.5f,.5f,.192f,.98f,.96f);
            }
            for (int side=0;side<2;side++)
            {
                float z=side==0?.01f:.99f;
                for(int j=0;j<2;j++)
                    Beam("YardWalnut",.5f,.13f+j*.74f,z,.98f,.085f,.035f);
                for(int j=0;j<2;j++)
                {
                    float x=.1f+j*.8f;
                    Beam("FigIron",x,.5f,z,.045f,.96f,.025f);
                    for(int n=0;n<2;n++) Part(PrimitiveType.Sphere,"FigIron",x,.14f+n*.72f,z,.04f,.04f,.04f);
                }
            }
        }
        else
        {
            // A timber stand with independent iron fittings and equipment,
            // seen from both sides instead of a painted display panel.
            for(int side=-1;side<=1;side+=2)
            {
                float x=.5f+side*.43f;
                Beam("YardWalnut",x,.49f,.51f,.095f,.95f,.17f);
                Beam("YardOak",x,.035f,.51f,.15f,.07f,.83f);
                Beam("FigIron",x,.78f,.41f,.105f,.055f,.19f);
            }
            Beam("YardOak",.5f,.73f,.51f,.93f,.08f,.13f);
            Beam("YardOak",.5f,.28f,.51f,.93f,.075f,.13f);
            if (kind=="swordWall")
            {
                for(int i=0;i<4;i++)
                {
                    float x=.20f+i*.20f, z=.40f+(i%2)*.19f;
                    if (Hang(x,false)) continue;
                    Beam("FigSilver",x,.48f,z,.032f,.53f,.035f);
                    Beam("FigIron",x,.77f,z,.13f,.025f,.065f);
                    Beam("YardWalnut",x,.84f,z,.027f,.13f,.035f);
                    Part(PrimitiveType.Sphere,"FigIron",x,.91f,z,.047f,.04f,.045f);
                }
            }
            else if (kind=="sheildWall")
            {
                for(int i=0;i<2;i++)
                {
                    float x=.30f+i*.40f;
                    if (Hang(x,true)) continue;
                    var disc=Part(PrimitiveType.Cylinder,"YardOak",x,.52f,.36f,.25f,.065f,.34f);
                    disc.localRotation=Quaternion.Euler(90,0,0);
                    var rim=Part(PrimitiveType.Cylinder,"FigIron",x,.52f,.32f,.09f,.035f,.12f);
                    rim.localRotation=Quaternion.Euler(90,0,0);
                    Beam("FigIron",x,.52f,.31f,.025f,.31f,.025f);
                }
            }
            else
            {
                for(int i=0;i<6;i++)
                {
                    float x=.2f+i*.12f, z=.38f+(i%2)*.24f;
                    var shaft=Part(PrimitiveType.Cylinder,"YardWalnut",x,.51f,z,.025f,.91f,.025f);
                    float tilt=(i-2.5f)*1.5f;
                    shaft.localRotation=Quaternion.Euler(0,0,tilt);
                    Part(PrimitiveType.Sphere,"FigSilver",x-.45f*Mathf.Sin(tilt*Mathf.Deg2Rad),.96f,z,.045f,.115f,.045f);
                }
            }
        }
        foreach(var renderer in original) renderer.enabled=false;
    }
}
