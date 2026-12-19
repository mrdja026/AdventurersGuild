using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

sealed partial class CourtyardWorld
{
    bool hasBanks;
    // Each plant or stone batch carries the Blender material pigment per vertex.
    // Reuse one mesh per tree species, with the study's instance transforms.
    bool LoadBanks(Material terrain)
    {
        string file=Path.Combine(Application.dataPath,"..",Application.isEditor ?
            "Logs/EnvironmentIntake/Yard/Banks.bin" : "LocalArt/Banks.bin");
        if (!File.Exists(file)) return false;
        var bank=new GameObject("Riverside study").transform;
        bank.SetParent(root,false);
        try
        {
            using var input=new BinaryReader(File.OpenRead(file));
            int Count(int max)
            {
                int n=input.ReadInt32();
                if (n<1 || n>max) throw new InvalidDataException("Invalid bank record");
                return n;
            }
            Vector3 Triple()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            byte[] Read(int size)
            {
                var bytes=input.ReadBytes(size);
                if (bytes.Length!=size) throw new EndOfStreamException();
                return bytes;
            }
            if (new string(input.ReadChars(8))!="BANK138!") throw new InvalidDataException("Unknown banks kit");
            string[] labels={"Blender paths","Silver current","River stone","River meadow","Alder reach"};
            var materials=new Material[labels.Length];
            materials[0]=materials[1]=terrain;
            for (int i=2;i<materials.Length;i++)
            {
                var m=new Material(Resources.Load<Shader>(Folder+"RiverGrove"));
                m.SetFloat("_Kind",i);
                m.SetTexture("_Grain",Resources.Load<Texture2D>(Folder+"rock_path"));
                materials[i]=m;
            }
            int groups=Count(32);
            for(int i=0;i<groups;i++)
            {
                int kind=input.ReadInt32(),vertices=Count(900000),indices=Count(3000000),instances=Count(128);
                var mesh=new Mesh {name=labels[kind]};
                mesh.SetVertexBufferParams(vertices,new VertexAttributeDescriptor(VertexAttribute.Position),
                    new VertexAttributeDescriptor(VertexAttribute.Normal),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4));
                mesh.SetVertexBufferData(Read(vertices*28),0,0,vertices*28);
                mesh.SetIndexBufferParams(indices,IndexFormat.UInt32);
                mesh.SetIndexBufferData(Read(indices*4),0,0,indices*4);
                mesh.subMeshCount=1;
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,indices));
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                for (int j=0;j<instances;j++)
                {
                    var item=new GameObject(labels[kind],typeof(MeshFilter),typeof(MeshRenderer));
                    item.transform.SetParent(bank,false);
                    item.transform.SetPositionAndRotation(Triple(),Quaternion.Euler(0,input.ReadSingle(),0));
                    item.transform.localScale=Triple();
                    if (kind==1) item.layer=4;
                    item.GetComponent<MeshFilter>().sharedMesh=mesh;
                    item.GetComponent<MeshRenderer>().sharedMaterial=materials[kind];
                    if (kind==4 && item.transform.position.z>-13)
                    {
                        var tree=item.GetComponent<MeshRenderer>();
                        tree.enabled=false;
                    }
                }
            }
            if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete banks kit");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Riverside geometry unavailable. "+e.Message);
            Object.Destroy(bank.gameObject);
            return false;
        }
    }
}
