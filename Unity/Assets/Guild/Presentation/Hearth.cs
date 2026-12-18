using UnityEngine;

sealed partial class CourtyardWorld
{
    static readonly Vector3[] CampSeats =
    {
        new Vector3(-4.35f,0,1.2f), new Vector3(-1.65f,0,1.04f),
        new Vector3(-4.03f,0,2.54f), new Vector3(-2.04f,0,2.52f),
        new Vector3(-3.64f,0,.01f), new Vector3(-2.39f,0,.01f),
        new Vector3(-.63f,0,2.15f)
    };
    Transform hearth;
    Light firelight;
    readonly Transform[] flames = new Transform[7];
    float fireTime;
    int litPart = -1;

    void BuildHearth()
    {
        hearth = new GameObject("Guildhall brazier").transform;
        hearth.SetParent(root,false);
        hearth.position = new Vector3(-3,0,1.28f);
        for (int i=0;i<10;i++)
        {
            var turn=Quaternion.Euler(0,i*36,0);
            var stone=Piece(PrimitiveType.Cube,i%2==0?"YardStone":"YardFlint",
                turn*new Vector3(0,.09f,.49f),new Vector3(.29f,.18f,.19f),hearth);
            stone.localRotation=turn;
        }
        for (int i=0;i<3;i++)
        {
            var log=Piece(PrimitiveType.Cylinder,"YardWalnut",Vector3.up*(.11f+i*.07f),
                new Vector3(.15f,.81f,.15f),hearth);
            log.localRotation=Quaternion.Euler(87,60*i,0);
        }
        var ember=new Material(paint);
        ember.EnableKeyword("_EMISSION");
        ember.SetColor("_BaseColor",new Color(1,.55f,.08f));
        ember.SetColor("_EmissionColor",new Color(2.8f,.52f,.03f));
        for(int i=0;i<flames.Length;i++)
        {
            var p=Quaternion.Euler(0,i*59,0)*Vector3.forward*(i==0 ? 0 : .18f);
            flames[i]=MakePiece(PrimitiveType.Sphere,ember,p+Vector3.up*.38f,Vector3.one*.2f,hearth);
        }
        var lamp=new GameObject("Firelight").transform;
        lamp.SetParent(hearth,false);
        lamp.localPosition=Vector3.up*.92f;
        firelight=lamp.gameObject.AddComponent<Light>();
        firelight.type=LightType.Point;
        firelight.color=new Color(1,.43f,.12f);
        firelight.range=7;
        firelight.shadows=LightShadows.None;

    }

    void LightYard(int part,float delta)
    {
        if (litPart!=part)
        {
            litPart=part;
            bool night=part==3, evening=part==2;
            hearth.gameObject.SetActive(night);
            RenderSettings.sun.color=night ? new Color(.56f,.69f,1) :
                evening ? new Color(1,.70f,.43f) : new Color(1,.91f,.77f);
            RenderSettings.sun.intensity=night ? .53f : evening ? 1.74f : 2.15f;
            RenderSettings.ambientSkyColor=night ? new Color(.22f,.26f,.43f) : new Color(.76f,.83f,.96f);
            RenderSettings.ambientEquatorColor=night ? new Color(.25f,.21f,.28f) : new Color(.65f,.63f,.62f);
            RenderSettings.ambientGroundColor=night ? new Color(.17f,.13f,.16f) : new Color(.49f,.42f,.38f);
        }
        if (part!=3) return;
        fireTime+=delta;
        firelight.intensity=5.3f+.55f*Mathf.Sin(11*fireTime)+.35f*Mathf.Sin(17*fireTime);
        for(int i=0;i<flames.Length;i++)
        {
            float h=(i==0 ? .74f : .43f)+.12f*Mathf.Sin(fireTime*9+i*3)+.06f*Mathf.Cos(fireTime*17+i);
            flames[i].localScale=new Vector3(.19f,h,.19f);
            flames[i].localRotation=Quaternion.Euler(i*3,0,12*Mathf.Sin(i+fireTime*7));
            var p=flames[i].localPosition;
            p.y=.23f+h*.42f;
            flames[i].localPosition=p;
        }
    }
}
