using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The private scene kit contains only the supplied chapel scan and grave
// studies. The battle simulation remains the authority for obstacle cells.
static class ChurchScenery
{
    static bool tried;
    static RangerLook.Model[] pieces;
    static bool detailTried;
    static RangerLook.Model[] detail;
    static Material flintMaterial;
    static RangerLook.Model[] crossfire;
    static bool fieldTried;
    internal static Material Heath { get; private set; }

    static bool LoadCrossfire()
    {
        if (fieldTried) return crossfire!=null;
        fieldTried=true;
        try
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/Churchyard/Runtime" : "LocalArt","Crossfire.bin"));
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="FIELD138") throw new InvalidDataException("Unknown field kit");
            int length=input.ReadInt32();
            if (length<=0 || length>32*1024*1024) throw new InvalidDataException("Invalid soil map length");
            var soil=new Texture2D(2,2,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Mirror };
            if (!soil.LoadImage(input.ReadBytes(length),true)) throw new InvalidDataException("Invalid soil map");
            var found=new RangerLook.Model[10];
            for (int i=0;i<found.Length;i++)
                found[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Crossfire "+i);
            if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete field kit");
            Heath=new Material(Resources.Load<Shader>("Courtyard/ChurchyardGround"));
            Heath.SetTexture("_Soil",soil);
            Heath.SetFloat("_Baked",1);
            crossfire=found;
        }
        catch (Exception ex) { Debug.LogWarning("Crossfire study unavailable. "+ex.Message); }
        return crossfire!=null;
    }

    internal static bool PlaceCrossfire(Transform parent)
    {
        var house=YardAdditions.House;
        if (house==null || !LoadCrossfire()) return false;
        Transform PlaceModel(string name,RangerLook.Model model,bool flint=false)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=model.Mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterials=flint ? new[]{FlintMaterial} : model.Materials;
            return obj.transform;
        }
        // Transforms, including both rocky cells and the three graves on
        // the centre line, are preserved from the 73-cell Crossfire study.
        for (int i=0;i<crossfire.Length;i++)
        {
            string name=i<4 ? "Crossfire sedge" : i<7 ? "Crossfire heather" :
                i<9 ? "Crossfire limestone" : "Crossfire graves";
            PlaceModel(name,crossfire[i],i==7 || i==8);
        }
        // Rebuild the northern row with the supplied medieval house and
        // guild lodge. The original village crop is absent from this kit.
        void House(float x,float z,float yaw,float size)
        {
            var t=PlaceModel("Crossfire houses",house);
            t.localScale=Vector3.one*size;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.localPosition=new Vector3(x,-house.Mesh.bounds.min.y*size-.08f,z);
        }
        House(-5.62f,7.78f,201,5.65f);
        House(5.67f,7.89f,72,5.17f);
        var lodge=RiversideArchitecture.Lodge;
        if (lodge!=null)
        {
            var t=PlaceModel("Crossfire timber inn",lodge);
            t.localPosition=new Vector3(.03f,-.17f,9.4f);
            t.localScale=Vector3.one*.86f;
            t.localRotation=Quaternion.Euler(0,14,0);
        }
        else House(0,7.67f,172,6.05f);
        return true;
    }
    static Material FlintMaterial
    {
        get
        {
            if (!flintMaterial) flintMaterial=new Material(Resources.Load<Shader>("Courtyard/ChurchyardFlint"));
            return flintMaterial;
        }
    }

    // Use the same stone surface for the broken curtain wall and the short
    // sections that represent actual cover. The footprint of each cover
    // section stays within its own hex, even on the tilted top course.
    internal static void Wall(Transform parent,Vector3 at,float yaw,int columns,int seed)
    {
        var roll=new System.Random(seed);
        var turn=Quaternion.Euler(0,yaw,0);
        for (int column=0;column<columns;column++)
        {
            int courses=columns==2 ? 3+column : 2+roll.Next(5);
            for (int tier=0;tier<courses;tier++)
            {
                float drift=(tier%2==0 ? -.04f : .04f);
                float x=(column-.5f*(columns-1))*.54f+drift;
                float tilt=(float)roll.NextDouble()-.5f;
                var block=CourtyardWorld.MakePiece(PrimitiveType.Cube,FlintMaterial,
                    at+turn*new Vector3(x,.12f+tier*.235f,tilt*.09f),
                    new Vector3(.526f,.22f,.42f+tilt*.08f),parent);
                block.name="Broken masonry";
                block.localRotation=turn*Quaternion.Euler(tilt*6,tilt*13,tilt*(tier==courses-1 ? 15 : 4));
            }
        }
    }
    internal static bool DetailReady
    {
        get
        {
            if (detailTried) return detail!=null;
            detailTried=true;
            try
            {
                string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                    Application.isEditor ? "Logs/Churchyard/Runtime" : "LocalArt"));
                using var input=new BinaryReader(File.OpenRead(Path.Combine(folder,"ChurchDetail.bin")));
                if (new string(input.ReadChars(8))!="CHURCH34") throw new InvalidDataException("Unknown churchyard detail kit");
                var found=new RangerLook.Model[9];
                for (int i=0;i<found.Length;i++)
                    found[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Churchyard detail "+i);
                if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                    throw new InvalidDataException("Incomplete churchyard detail kit");
                detail=found;
            }
            catch (Exception ex) { Debug.LogWarning("Churchyard ground detail unavailable. "+ex.Message); }
            return detail!=null;
        }
    }
    internal static bool Ready
    {
        get
        {
            if (tried) return pieces!=null;
            tried=true;
            try
            {
                string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                    Application.isEditor ? "Logs/Churchyard/Runtime" : "LocalArt"));
                using var input=new BinaryReader(File.OpenRead(Path.Combine(folder,"Church.bin")));
                if (new string(input.ReadChars(8))!="CHURCH32") throw new InvalidDataException("Unknown churchyard kit");
                var found=new RangerLook.Model[5];
                for (int i=0;i<found.Length;i++)
                    found[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Churchyard "+i);
                if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                    throw new InvalidDataException("Incomplete churchyard kit");
                pieces=found;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Using original battle scenery. "+ex.Message);
            }
            return pieces!=null;
        }
    }
    internal static Transform Place(Transform parent,int index,string name,Vector3 position,float yaw,float scale=1)
    {
        if (!Ready || (uint)index>=(uint)pieces.Length) return null;
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        var t=obj.transform;
        t.SetParent(parent,false);
        t.localPosition=position;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        t.localScale=Vector3.one*scale;
        obj.GetComponent<MeshFilter>().sharedMesh=pieces[index].Mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterials=index==4 ? new[]{FlintMaterial} : pieces[index].Materials;
        return t;
    }
    internal static Transform PlaceDetail(Transform parent,int index)
    {
        if (!DetailReady || (uint)index>=(uint)detail.Length) return null;
        var obj=new GameObject("Churchyard detail "+index,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.GetComponent<MeshFilter>().sharedMesh=detail[index].Mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterials=index>=7 ? new[]{FlintMaterial} : detail[index].Materials;
        return obj.transform;
    }
}
