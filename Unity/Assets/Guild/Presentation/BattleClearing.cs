using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

sealed partial class CourtyardWorld
{
    // Reuse the yard's Blender models and pigments, but keep the clearing outside
    // its camera frustum. No scene changes or additional simulation clocks.
    internal sealed partial class Clearing
    {
        readonly CourtyardWorld world;
        readonly Transform glade;
        readonly List<Object> owned = new List<Object>();
        readonly Transform lantern, halo;
        readonly Material dawn, frost, balm;
        readonly Light lanternLight;
        static readonly Vector3 Shrine = new Vector3(0, 1.06f, 5.49f);
        public Vector3 Centre => glade.position;

        public Clearing(CourtyardWorld world)
        {
            this.world = world;
            glade = new GameObject("Watch lantern clearing").transform;
            glade.SetParent(world.root,false);
            glade.localPosition = new Vector3(-130,0,0);
            dawn = Glow(new Color(1,.58f,.13f,1));
            frost = Glow(new Color(.23f,.74f,1,1));
            balm = Glow(new Color(.23f,1,.55f,1));
            Forest();
            lantern = new GameObject("The watch lantern").transform;
            lantern.SetParent(glade,false);
            lantern.localPosition = Shrine;
            for (int i=0; i<4; i++)
            {
                float a = i*PI/2+PI/4;
                Post(lantern,"YardIron",new Vector3(Cos(a)*.24f,.29f,Sin(a)*.24f),
                    new Vector3(.04f,.58f,.04f));
            }
            Post(lantern,"FigBrass",new Vector3(0,.02f,0),new Vector3(.54f,.1f,.54f));
            Post(lantern,"YardLight",new Vector3(0,.29f,0),new Vector3(.32f,.55f,.32f));
            for (int i=0; i<3; i++)
                Post(lantern,i==1 ? "YardIron":"FigBrass",new Vector3(0,.58f+.1f*i,0),
                    new Vector3(.53f-.14f*i,.12f,.53f-.14f*i));
            Post(lantern,"FigBrass",new Vector3(0,.89f,0),Vector3.one*.19f).localRotation = Quaternion.Euler(0,0,45);
            halo = MakePiece(PrimitiveType.Quad,dawn,Vector3.zero,Vector3.one,lantern);
            halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lanternLight = Lamp(lantern,new Vector3(0,.41f,-.38f),new Color(1,.54f,.15f),5,4);
            Lamp(glade,new Vector3(-2,3.6f,-2.5f),new Color(1,.89f,.62f),9,13);
            Lamp(glade,new Vector3(3.3f,3.2f,-1.1f),new Color(.65f,.83f,1),8,12);
            MakeEffects();
            MakeFieldInk();
        }

        Material Glow(Color color)
        {
            var mat = new Material(world.Arcane);
            mat.SetColor("_ColorRGBA",color);
            owned.Add(mat);
            return mat;
        }

        static Light Lamp(Transform parent,Vector3 at,Color color,float range,float intensity)
        {
            var light = new GameObject("Clearing light").AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        Transform Post(Transform parent,string key,Vector3 pos,Vector3 size) =>
            world.Piece(PrimitiveType.Cube,key,pos,size,parent);

        void Standard(float x,string silk)
        {
            var stake = new GameObject("Company standard").transform;
            stake.SetParent(glade,false);
            stake.localPosition = new Vector3(x,0,4.99f);
            stake.localRotation = Quaternion.Euler(0,Sign(x)*21,0);
            Post(stake,"YardWalnut",new Vector3(0,1.64f,0),new Vector3(.11f,3.28f,.11f));
            Post(stake,"FigBrass",new Vector3(0,2.83f,0),new Vector3(1.51f,.075f,.08f));
            Post(stake,"FigBrass",new Vector3(0,3.27f,0),Vector3.one*.21f).localRotation = Quaternion.Euler(0,0,45);
            Post(stake,silk,new Vector3(0,2,-.09f),new Vector3(1.12f,1.66f,.05f));
            Post(stake,silk,new Vector3(0,1.17f,-.09f),new Vector3(.79f,.79f,.04f)).localRotation = Quaternion.Euler(0,0,45);
            for (int i=-1; i<=1; i+=2)
                Post(stake,"YardGold",new Vector3(i*.47f,2,-.12f),new Vector3(.035f,1.65f,.02f));
            Post(stake,"FigSun",new Vector3(0,1.98f,-.14f),new Vector3(.57f,.57f,.03f)).localRotation = Quaternion.Euler(0,0,45);
            Post(stake,silk,new Vector3(0,1.98f,-.17f),new Vector3(.32f,.32f,.03f)).localRotation = Quaternion.Euler(0,0,45);
            Post(stake,"FigSun",new Vector3(0,1.98f,-.2f),new Vector3(.09f,1.21f,.03f));
        }

        void Forest()
        {
            // The path broadens into a warm dust patch around the lantern.
            const int n = 120;
            var vertices = new Vector3[(n+1)*(n+1)];
            var colors = new Color[vertices.Length];
            var indices = new int[n*n*6];
            int face = 0;
            for (int j=0; j<=n; j++)
            for (int i=0; i<=n; i++)
            {
                float x = (i-n/2)*.48f, z = (j-n/2)*.36f;
                float noise = PerlinNoise(x*.45f+2,z*.45f+5);
                float radius = Sqrt(x*x*.41f+z*z)+noise;
                float path = Min(radius-5.18f,Abs(z-.52f*Sin(x*.7f))-1.1f);
                int k=j*(n+1)+i;
                vertices[k] = new Vector3(x,Clamp01((radius-8.65f)*.3f)*noise*1.2f,z);
                colors[k] = new Color(Clamp01(.22f-.57f*path+.46f*noise),noise,0);
                if (j==n || i==n) continue;
                int b=k+n+1;
                indices[face++]=k; indices[face++]=b; indices[face++]=b+1;
                indices[face++]=k; indices[face++]=b+1; indices[face++]=k+1;
            }
            var turf = new Material(Resources.Load<Shader>(Folder+"Meadow"));
            turf.SetTexture("_Grass",Resources.Load<Texture2D>(Folder+"aerial_grass_rock"));
            turf.SetTexture("_Dirt",Resources.Load<Texture2D>(Folder+"rock_path"));
            var mesh = new Mesh { name="Woodland trail",vertices=vertices,triangles=indices,colors=colors };
            mesh.RecalculateNormals();
            owned.Add(turf);
            owned.Add(mesh);
            glade.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            glade.gameObject.AddComponent<MeshRenderer>().sharedMaterial = turf;

            var rng = new System.Random(837);
            float Pick(float a,float b) => Lerp(a,b,(float)rng.NextDouble());
            void Set(string model,float x,float z,float yaw,float scale=1,float y=0) =>
                world.Place(model,x,z,yaw,scale,y).SetParent(glade,false);
            for (int i=0; i<65; i++)
            {
                float x=Pick(-19,19), z=Pick(7.6f,17);
                Set(i%6==0 ? "GoldOak" : i%3==0 ? "Oak" : "Fir",x,z,Pick(0,360),Pick(.68f,1.68f));
            }
            for (int i=0; i<125; i++)
            {
                float x=Pick(-13,13), z=Pick(-9,9);
                if (Abs(z)<5.1f || (z>0 && Abs(x)<1.3f)) continue;
                Set(i%3==1 ? "Rock" : "Bush",x,z,Pick(0,360),Pick(.4f,1.25f),-.13f);
            }
            for (int i=-1; i<=1; i+=2)
            {
                Set("GoldOak",9.9f*i,5.7f,26*i,1.18f);
                Set("Fir",10.74f*i,1.25f,108*i,1.2f);
                Set("Palisade",3.5f*i,6.35f,180+16*i,.86f);
                Set("Barrel",4.7f*i,5.55f,7*i,.84f);
                Set("crate",1.87f*i,5.92f,6*i,.85f);
                Set("Bush",9.1f*i,2.41f,18,.92f);
                Set("Rock",9.15f*i,-3.2f,63,1.04f,-.16f);
                Standard(6.35f*i,i>0 ? "FigWine":"YardSea");
            }
            Post(glade,"YardFlint",new Vector3(0,.13f,Shrine.z),new Vector3(1.43f,.26f,1.42f));
            Post(glade,"YardStone",new Vector3(0,.56f,Shrine.z),new Vector3(.92f,.69f,.87f));
            Post(glade,"YardChalk",new Vector3(0,.97f,Shrine.z),new Vector3(1.13f,.18f,1.11f));
        }

        public void Hide()
        {
            if (glade.gameObject.activeSelf) glade.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            Object.Destroy(glade.gameObject);
            foreach (var o in owned) Object.Destroy(o);
        }
    }
}
