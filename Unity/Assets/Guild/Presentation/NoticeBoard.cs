using UnityEngine;

sealed partial class CourtyardWorld
{
    readonly Transform notices;
    public Vector3 NoticeTop => notices.TransformPoint(0,2.55f,0);

    public bool PointsAtBoard(Ray ray)
    {
        var local=new Ray(notices.InverseTransformPoint(ray.origin),notices.InverseTransformDirection(ray.direction));
        return new Bounds(new Vector3(0,1.4f,0),new Vector3(2.05f,1.82f,.38f)).IntersectRay(local);
    }

    Transform BuildNoticeBoard()
    {
        var stand=new GameObject("Riverside postings").transform;
        stand.SetParent(root,false);
        stand.SetPositionAndRotation(new Vector3(.47f,0,-8.51f),Quaternion.Euler(0,-12,0));
        Transform Wood(string key,float x,float y,float z,float w,float h,float depth) =>
            Piece(PrimitiveType.Cube,key,new Vector3(x,y,z),new Vector3(w,h,depth),stand);
        for (int side=-1;side<=1;side+=2)
        {
            Wood("YardStone",side*.84f,.16f,0,.33f,.32f,.34f);
            Wood("YardWalnut",side*.84f,1,0,.15f,1.97f,.19f);
            Wood("FigBrass",side*.84f,.62f,0,.17f,.11f,.21f);
            var cap=Wood("YardSea",side*.5f,2.05f,0,1.14f,.16f,.58f);
            cap.localEulerAngles=new Vector3(0,0,-side*14);
            var trim=Wood("YardOak",side*.5f,2.05f,-.31f,1.14f,.13f,.08f);
            trim.localRotation=cap.localRotation;
        }
        for (int i=0;i<5;i++)
            Wood(i%2==0?"YardCedar":"YardOak",0,.84f+.23f*i,0,1.61f,.222f,.105f);
        Wood("YardWalnut",0,.71f,0,1.94f,.1f,.26f);
        Wood("FigBrass",0,2.18f,-.34f,.24f,.24f,.09f).localEulerAngles=Vector3.forward*45;
        // Pinned parchment, ink rules and a pendant seal on the central writ.
        for (int i=-1;i<=1;i++)
        {
            float x=.48f*i,y=1.36f+.07f*i;
            float size=i==0 ? .54f : .36f;
            var paper=Wood(i==0?"YardLinen":"YardSand",x,y,-.09f,size,size*1.44f,.045f);
            paper.localEulerAngles=Vector3.forward*(i*8);
            Piece(PrimitiveType.Sphere,"FigBrass",new Vector3(x,y+size*.59f,-.135f),Vector3.one*.079f,stand);
            for (int line=0;line<3;line++)
                Wood("YardWalnut",x,y+size*(.32f-.19f*line),-.118f,size*(line==2?.39f:.65f),.024f,.01f);
        }
        Wood("FigRed",.09f,1.06f,-.14f,.09f,.31f,.03f);
        Piece(PrimitiveType.Cylinder,"FigRed",new Vector3(.09f,1.165f,-.17f),
            new Vector3(.21f,.031f,.21f),stand).localEulerAngles=Vector3.right*90;
        return stand;
    }
}
