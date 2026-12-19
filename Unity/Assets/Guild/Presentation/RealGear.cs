using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Original equipment objects retain their gameplay visibility and animation.
// Their meshes are replaced with separately fitted private gear.
static class RealGear
{
    static RangerLook.Model[] gear;
    static bool attempted;
    static readonly Dictionary<Transform,Vector3> offsets=new Dictionary<Transform,Vector3>();

    static bool Load()
    {
        if (attempted) return gear!=null;
        attempted=true;
        try
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/Churchyard/Runtime/Gear.bin" : "LocalArt/Gear.bin"));
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="GEAR129!") throw new InvalidDataException("Unknown gear");
            var loaded=new RangerLook.Model[7];
            for (int i=0;i<loaded.Length;i++)
                loaded[i]=new RangerLook.Model(input,new List<Texture2D>(),false,"Gear "+i);
            if (new string(input.ReadChars(3))!="END") throw new InvalidDataException("Incomplete gear");
            gear=loaded;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Using original equipment. "+ex.Message);
        }
        return gear!=null;
    }

    // Rack coordinates are in the holder's space, outside its stretched display frame.
    internal static bool Display(Transform holder,Vector3 center,bool shield,float width,float height)
    {
        if (!Load()) return false;
        var model=gear[shield ? 1 : 4];
        var bounds=model.Mesh.bounds;
        if (bounds.size.x<=0 || bounds.size.y<=0) return false;
        float scale=Mathf.Min(width/bounds.size.x,height/bounds.size.y);
        var item=new GameObject(shield ? "Practice shield" : "Practice sword",typeof(MeshRenderer),typeof(MeshFilter));
        item.transform.SetParent(holder,false);
        item.transform.localRotation=shield ? Quaternion.Euler(0,180,0) : Quaternion.Euler(0,0,180);
        item.transform.localScale=Vector3.one*scale;
        item.transform.localPosition=center-item.transform.localRotation*(bounds.center*scale);
        item.GetComponent<MeshFilter>().sharedMesh=model.Mesh;
        item.GetComponent<MeshRenderer>().sharedMaterials=model.Materials;
        return true;
    }

    static int Kind(string item,string role)
    {
        if (item.EndsWith("_ChopAxe") || item.EndsWith("_BorrowedAxe") ||
            item.EndsWith("_HeavyAxe")) return 0;
        if (item.EndsWith("_HealStaff") || item.EndsWith("_WardStaff")) return 3;
        if (item.EndsWith("_GearL"))
        {
            if (role=="iva") return 6;
            if (role=="bora") return 0;
            if (role=="vuk") return 2;
            if (role=="mira" || role=="oleg") return 3;
            if (role=="milos" || role=="rada" || role=="dara") return 4;
        }
        if (item.EndsWith("_GearR"))
        {
            if (role=="milos" || role=="rada" || role=="dara") return 1;
            if (role=="vuk") return 2;
            if (role=="iva") return 3;
        }
        return -1;
    }

    // The owner sets the original part's position, rotation and active state.
    // Parent the new mesh to that same pivot so those rules remain authoritative.
    internal static void Attach(Transform original,string role)
    {
        if (!original || original.Find("Fitted equipment")) return;
        int kind=Kind(original.name,role);
        if (kind<0 || !Load()) return;
        var old=original.GetComponent<MeshRenderer>();
        var filter=original.GetComponent<MeshFilter>();
        if (!old || !filter || !filter.sharedMesh) return;
        if (!Place(original,filter.sharedMesh.bounds,kind,old,false)) return;
        old.enabled=false;
    }

    // Workstation arrows and knives are grouped primitives. Fit a single
    // replacement to the combined local bounds and keep the group animation.
    internal static void AttachGroup(Transform group,string kind)
    {
        if (!group || group.Find("Fitted equipment") || !Load()) return;
        int index=kind=="arrow" ? 5 : kind=="knife" ? 2 : -1;
        if (index<0) return;
        var meshes=group.GetComponentsInChildren<MeshRenderer>(true);
        bool any=false;
        Bounds target=new Bounds();
        foreach (var old in meshes)
        {
            var filter=old.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            Bounds box=filter.sharedMesh.bounds;
            Matrix4x4 m=group.worldToLocalMatrix*old.transform.localToWorldMatrix;
            for (int i=0;i<8;i++)
            {
                Vector3 point=box.center+Vector3.Scale(box.extents,
                    new Vector3((i&1)==0 ? -1 : 1,(i&2)==0 ? -1 : 1,(i&4)==0 ? -1 : 1));
                point=m.MultiplyPoint3x4(point);
                if (!any) { target=new Bounds(point,Vector3.zero); any=true; }
                else target.Encapsulate(point);
            }
        }
        if (!any || meshes.Length==0 || !Place(group,target,index,meshes[0],true)) return;
        foreach (var old in meshes) old.enabled=false;
    }

    // The skinned wrist and the original segmented wrist have different
    // proportions. Apply their offset after the actor's pose is sampled.
    internal static void AlignGrip(Transform original,Vector3 worldGrip)
    {
        if (!original || !offsets.TryGetValue(original,out Vector3 offset)) return;
        var child=original.Find("Fitted equipment");
        if (child)
            child.localPosition=offset+original.InverseTransformVector(worldGrip-original.position);
    }

    static bool Place(Transform original,Bounds target,int kind,MeshRenderer old,bool group)
    {
        var shape=gear[kind];
        Bounds src=shape.Mesh.bounds;
        if (src.size.sqrMagnitude<.00001f || target.size.sqrMagnitude<.00001f) return false;
        var child=new GameObject("Fitted equipment");
        child.layer=original.gameObject.layer;
        child.transform.SetParent(original,false);
        child.AddComponent<MeshFilter>().sharedMesh=shape.Mesh;
        var renderer=child.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=shape.Materials;
        renderer.shadowCastingMode=old.shadowCastingMode;
        renderer.receiveShadows=old.receiveShadows;
        Vector3 direction=target.center;
        Vector3 grip=Vector3.zero;
        if (kind==1 || kind==6)
        {
            // Align the shield's face with the thinnest dimension of the old board.
            Vector3 d=target.size;
            direction=d.x<d.y && d.x<d.z ? Vector3.right :
                      d.y<d.z ? Vector3.up : Vector3.forward;
            child.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,direction);
        }
        else
        {
            // The original axes for staff and axe run upward in the mesh.
            // Their bounding centres can lie below the grip and must not
            // determine which end points up.
            if (!group && (kind==0 || kind==3)) direction=Vector3.up;
            if (direction.sqrMagnitude<.0001f)
            {
                Vector3 d=target.size;
                direction=d.x>d.y && d.x>d.z ? Vector3.right :
                          d.y>d.z ? Vector3.up : Vector3.forward;
            }
            child.transform.localRotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);
        }
        float limit=kind==0 ? 1.05f : kind==1 ? .62f : kind==2 ? .48f :
                    kind==3 ? 1.9f : kind==4 ? .90f : 2f;
        float scale=Mathf.Min(limit,target.size.magnitude/src.size.magnitude);
        child.transform.localScale=Vector3.one*scale;
        // Exported shafts are centered, with their hand grips near the lower
        // end. Keep those grips at the old hand pivot, rather than fitting
        // the center of the object to the center of its former mesh.
        if (!group)
        {
            if (kind==0) grip=new Vector3(0,-.30f,0);
            if (kind==1) grip=new Vector3(0,0,-.08f);
            if (kind==2) grip=new Vector3(0,-.40f,0);
            if (kind==3) grip=new Vector3(0,-.07f,0);
            if (kind==4) grip=new Vector3(0,-.37f,0);
        }
        child.transform.localPosition=(group ? target.center : Vector3.zero)
            -child.transform.localRotation*(grip*scale);
        if (!group) offsets[original]=child.transform.localPosition;
        return true;
    }
}
