using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Exported by Art/Riverside/export_architecture.py. Both façades share
// one metre-scale mesh, including the baked visibility and all 26 finishes.
static class RiversideArchitecture
{
    static RangerLook.Model lodge, crossing;
    static bool attempted;
    internal static RangerLook.Model Lodge { get { Load(); return lodge; } }

    static void Load()
    {
        if (attempted) return;
        attempted=true;
        try
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/EnvironmentIntake/Yard/Riverside.bin" : "LocalArt/Riverside.bin"));
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="HALL138!") throw new InvalidDataException("Unknown riverside kit");
            var finish=Resources.Load<Shader>("Courtyard/RiversideArchitecture");
            Vector4 ReadVector() => new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),1);
            RangerLook.Model Read(string name)
            {
                var model=new RangerLook.Model(input,new List<Texture2D>(),false,name);
                foreach(var material in model.Materials)
                {
                    material.shader=finish;
                    material.SetVector("_Low",ReadVector());
                    material.SetVector("_High",ReadVector());
                    material.SetVector("_Grain",ReadVector());
                    material.SetFloat("_Metal",input.ReadSingle());
                    material.SetFloat("_Glow",input.ReadSingle());
                }
                return model;
            }
            var house=Read("Crossed Keys");
            var bridge=Read("Oak footbridge");
            if(new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete riverside kit");
            lodge=house;
            crossing=bridge;
        }
        catch(Exception error) { Debug.LogWarning("Using fallback architecture. "+error.Message); }
    }

    internal static bool Place(Transform parent)
    {
        if(Lodge==null) return false;
        void Add(RangerLook.Model model,string name,float x,float z,float yaw)
        {
            var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            item.transform.SetParent(parent,false);
            item.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
            item.GetComponent<MeshFilter>().sharedMesh=model.Mesh;
            item.GetComponent<MeshRenderer>().sharedMaterials=model.Materials;
        }
        Add(lodge,"Detailed Hall",-3,7.8f,0);
        // Blender (x,y,z) maps to (1.55-x,z,-10.66-y) at the practice circle.
        Add(lodge,"Crossed Keys",.28f,-24.51f,180);
        Add(crossing,"Guild crossing",-3,-15,180);
        return true;
    }

    internal static float DeckHeight(float z)
    {
        float t=(z+15)/3.3f;
        return crossing==null ? .02f : .425f*Mathf.Max(0,1-t*t);
    }
}
