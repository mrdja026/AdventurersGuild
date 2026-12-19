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
    Material ember;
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
        YardAdditions.Replace(hearth,"Campfire");
        ember=new Material(Resources.Load<Shader>(Folder+"HearthFlame"));
        for(int i=0;i<flames.Length;i++)
        {
            var p=Quaternion.Euler(0,i*59,0)*Vector3.forward*(i==0 ? 0 : .18f);
            flames[i]=MakePiece(PrimitiveType.Quad,ember,p+Vector3.up*.38f,Vector3.one*.2f,hearth);
            flames[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
            var sun=RenderSettings.sun;
            sun.transform.rotation=Quaternion.Euler(evening ? 25 : part==0 ? 34 : 41,52,0);
            sun.shadowStrength=.93f;
            sun.color=night ? new Color(.56f,.69f,1) :
                evening ? new Color(1,.70f,.43f) : new Color(1,.89f,.74f);
            sun.intensity=night ? .53f : evening ? 1.74f : 2.27f;
            RenderSettings.ambientSkyColor=night ? new Color(.22f,.26f,.43f) : new Color(.73f,.82f,.95f);
            RenderSettings.ambientEquatorColor=night ? new Color(.25f,.21f,.28f) : new Color(.56f,.58f,.63f);
            RenderSettings.ambientGroundColor=night ? new Color(.17f,.13f,.16f) : new Color(.37f,.30f,.23f);
        }
        if (part!=3) return;
        fireTime+=delta;
        ember.SetFloat("_Seconds",fireTime);
        firelight.intensity=5.3f+.55f*Mathf.Sin(11*fireTime)+.35f*Mathf.Sin(17*fireTime);
        for(int i=0;i<flames.Length;i++)
        {
            float h=(i==0 ? .74f : .43f)+.12f*Mathf.Sin(fireTime*9+i*3)+.06f*Mathf.Cos(fireTime*17+i);
            flames[i].localScale=new Vector3(i==0 ? .52f : .33f,h,1);
            flames[i].localRotation=Quaternion.Euler(12,-23+i*37,12*Mathf.Sin(i+fireTime*7));
            var p=flames[i].localPosition;
            p.y=.12f+h*.45f;
            flames[i].localPosition=p;
        }
    }
}
