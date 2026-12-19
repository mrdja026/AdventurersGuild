using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Local meshes share their original textures. Each workshop still owns its
// individual transforms, including the freight load and its hand animation.
static class StationArt
{
    static readonly string[] Names = { "Bench", "Crate", "Plinth", "Flask", "Lantern", "Crystal", "Cask", "Lock", "Jug" };
    static Dictionary<string,RangerLook.Model> models;
    static bool attempted;

    static bool Available()
    {
        if (attempted) return models != null;
        attempted = true;
        try
        {
            var path = Path.Combine(Application.dataPath, "..", Application.isEditor
                ? "Logs/EnvironmentIntake/Yard/Stations.bin" : "LocalArt/Stations.bin");
            using var input = new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8)) != "STAT138!") throw new InvalidDataException("Unknown station kit");
            var textures = new List<Texture2D>();
            var data = new Dictionary<string,RangerLook.Model>();
            foreach (var name in Names)
                data.Add(name, new RangerLook.Model(input,textures,false,"Station "+name));
            if (new string(input.ReadChars(3)) != "END" || input.BaseStream.Position != input.BaseStream.Length)
                throw new InvalidDataException("Incomplete station kit");
            models = data;
        }
        catch (Exception e) { Debug.LogWarning("Using original workshop props. "+e.Message); }
        return models != null;
    }

    internal static bool Fit(Transform holder, string name, Vector3 center, Vector3 size, float yaw=0, bool replace=false)
    {
        if (!Available()) return false;
        var model=models[name];
        if (replace)
            foreach (var original in holder.GetComponentsInChildren<MeshRenderer>(true))
                original.enabled=false;
        var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        item.layer=holder.gameObject.layer;
        item.transform.SetParent(holder,false);
        var extent=model.Mesh.bounds.size;
        item.transform.localScale=new Vector3(size.x/extent.x,size.y/extent.y,size.z/extent.z);
        item.transform.localPosition=center;
        item.transform.localRotation=Quaternion.Euler(0,yaw,0);
        item.GetComponent<MeshFilter>().sharedMesh=model.Mesh;
        item.GetComponent<MeshRenderer>().sharedMaterials=model.Materials;
        return true;
    }

    internal static bool Bench(Transform holder,float z,float width,float height,float depth)
    {
        // The forge table includes its raised back. Register the planks,
        // not the top of that back, against the animated hands.
        float h=height*(.29448f/.149f);
        return Fit(holder,"Bench",new Vector3(0,h*.5f,z),new Vector3(width,h,depth),180,true);
    }
}
