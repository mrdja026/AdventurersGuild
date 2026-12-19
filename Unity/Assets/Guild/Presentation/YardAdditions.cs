using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Optional private environment models; absence leaves the previous yard intact.
static class YardAdditions
{
    static RangerLook.Model[] models;
    static bool attempted;
    internal static bool Ready => models!=null;
    internal static RangerLook.Model House => Load() ? models[0] : null;
    static bool Load()
    {
        if (attempted) return models!=null;
        attempted=true;
        try
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/EnvironmentIntake/Yard/YardAdditions.bin" : "LocalArt/YardAdditions.bin"));
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="YARD134!") throw new InvalidDataException("Unknown yard additions kit");
            var loaded=new RangerLook.Model[3];
            for(int i=0;i<loaded.Length;i++) loaded[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Yard addition "+i);
            if(new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete yard additions kit");
            // The GLB leaves the stone base and iron implements untextured.
            var forge=loaded[1].Materials;
            forge[1].shader=Resources.Load<Shader>("Courtyard/Weathering");
            forge[1].SetTexture("_Weather",Resources.Load<Texture2D>("Courtyard/rock_path"));
            forge[1].SetColor("_BaseColor",new Color(.49f,.44f,.37f));
            foreach(int i in new[]{5,8})
            {
                forge[i].SetColor("_BaseColor",new Color(.34f,.31f,.28f));
                forge[i].SetFloat("_Metallic",.53f);
                forge[i].SetFloat("_Smoothness",.36f);
            }
            models=loaded;
        }
        catch(Exception error) { Debug.LogWarning("Using original yard scenery. "+error.Message); }
        return models!=null;
    }
    internal static bool Replace(Transform holder,string name)
    {
        int index=name=="Clinic" ? 0 : name=="Timber" ? 1 : name=="Campfire" ? 2 : -1;
        if(index<0 || !Load()) return false;
        var old=holder.GetComponentsInChildren<MeshRenderer>(true);
        bool any=false;
        Bounds bounds=new Bounds();
        foreach(var renderer in old)
        {
            var filter=renderer.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh) continue;
            var box=filter.sharedMesh.bounds;
            var matrix=holder.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
            for(int i=0;i<8;i++)
            {
                var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                var point=matrix.MultiplyPoint3x4(box.center+Vector3.Scale(box.extents,sign));
                if(!any) { bounds=new Bounds(point,Vector3.zero); any=true; }
                else bounds.Encapsulate(point);
            }
        }
        if(!any || bounds.size.sqrMagnitude<.0001f) return false;
        var data=models[index];
        var item=new GameObject("Detailed "+name,typeof(MeshFilter),typeof(MeshRenderer));
        item.layer=holder.gameObject.layer;
        item.transform.SetParent(holder,false);
        var dims=data.Mesh.bounds.size;
        // Fit each axis within the existing footprint to keep paths clear.
        float scale=Mathf.Min(bounds.size.x/Mathf.Max(dims.x,.0001f),bounds.size.z/Mathf.Max(dims.z,.0001f));
        if(index!=2) scale=Mathf.Min(scale,bounds.size.y/Mathf.Max(dims.y,.0001f));
        item.transform.localScale=Vector3.one*scale;
        var center=bounds.center;
        center.y=bounds.min.y+data.Mesh.bounds.extents.y*scale;
        item.transform.localPosition=center-data.Mesh.bounds.center*scale;
        item.GetComponent<MeshFilter>().sharedMesh=data.Mesh;
        item.GetComponent<MeshRenderer>().sharedMaterials=data.Materials;
        foreach(var renderer in old) renderer.enabled=false;
        return true;
    }
}
