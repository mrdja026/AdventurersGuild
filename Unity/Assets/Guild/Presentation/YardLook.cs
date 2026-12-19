using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Private training-ground meshes are optional. Original objects keep their
// transforms and gameplay anchors when the kit is unavailable.
static class YardLook
{
    static readonly string[] names = {"Dummy","ArcheryTarget","Palisade","Barrel","Hall","Oak"};
    static RangerLook.Model[] models;
    static bool attempted;

    static bool Load()
    {
        if (attempted) return models!=null;
        attempted=true;
        try
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/EnvironmentIntake/Yard/Yard.bin" : "LocalArt/Yard.bin"));
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="YARD132!") throw new InvalidDataException("Unknown yard kit");
            var data=new RangerLook.Model[names.Length];
            for(int i=0;i<data.Length;i++)
                data[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Yard "+names[i]);
            if(new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete yard kit");
            // The lodge and oak use procedural Blender materials. Add the fine
            // surface detail back in world space, independent of their UVs.
            var finish=Resources.Load<Shader>("Courtyard/Weathering");
            var grain=Resources.Load<Texture2D>("Courtyard/rock_path");
            for(int i=4;i<data.Length;i++)
            foreach(var mat in data[i].Materials)
            {
                Color color=mat.GetColor("_BaseColor");
                mat.shader=finish;
                mat.SetColor("_BaseColor",color);
                mat.SetTexture("_Weather",grain);
            }
            models=data;
        }
        catch(Exception error) { Debug.LogWarning("Using original yard props. "+error.Message); }
        return models!=null;
    }

    internal static void Replace(Transform holder,string name)
    {
        if (YardAdditions.Replace(holder,name)) return;
        int index=Array.IndexOf(names,name);
        if (name=="Timber" || name=="Clinic") index=4;
        if (name=="GoldOak" || name=="Fir") index=5;
        // Keep the dense, detailed tree mesh near the playable yard only.
        if (index==5 && (Mathf.Abs(holder.position.x)>19 || holder.position.z < -23 || holder.position.z > 16)) return;
        if(index<0 || !Load()) return;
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
        if(!any || bounds.size.sqrMagnitude<.0001f) return;
        var data=models[index];
        var item=new GameObject("Detailed "+name,typeof(MeshFilter),typeof(MeshRenderer));
        item.layer=holder.gameObject.layer;
        item.transform.SetParent(holder,false);
        var dims=data.Mesh.bounds.size;
        float scale=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)/Mathf.Max(dims.x,dims.y,dims.z);
        item.transform.localScale=Vector3.one*scale;
        item.transform.localPosition=bounds.center-data.Mesh.bounds.center*scale;
        if (index==4)
        {
            // The saved lodge includes a portico beyond the old facade.
            // Keep the stair and both posts clear of the two north stools.
            item.transform.position+=Vector3.forward*1.5f;
        }
        item.GetComponent<MeshFilter>().sharedMesh=data.Mesh;
        item.GetComponent<MeshRenderer>().sharedMaterials=data.Materials;
        foreach(var renderer in old) renderer.enabled=false;
    }
}
