using System.IO;
using UnityEngine;

// Sample the same 24 fps loop as Riverside.blend. The pose is driven by the
// actor's activity clock, including pause and repeat, without changing orders.
sealed partial class FigureMotion
{
    static Pose[,] wardFrames;
    static RangerLook.Model practiceStaff;
    static bool triedWard;

    static bool LoadWard()
    {
        if (triedWard) return practiceStaff!=null;
        triedWard=true;
        string path=Path.Combine(Application.dataPath,"..",Application.isEditor ?
            "Logs/EnvironmentIntake/Yard/Practice.bin" : "LocalArt/Practice.bin");
        if (!File.Exists(path)) return false;
        try
        {
            using var input=new BinaryReader(File.OpenRead(path));
            if (new string(input.ReadChars(8))!="WARD138!") throw new InvalidDataException("Unknown practice kit");
            var model=new RangerLook.Model(input,new System.Collections.Generic.List<Texture2D>(),false,"Ward staff");
            foreach (var mat in model.Materials)
            {
                var c=mat.GetColor("_BaseColor");
                if (c.g>.8f && c.b>.8f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",new Color(.07f,.79f,.72f));
                }
                else if (c.r>.8f) mat.SetFloat("_Metallic",.55f);
            }
            wardFrames=new Pose[121,16];
            for (int f=0;f<=120;f++)
            for (int i=0;i<16;i++)
            {
                var p=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                var q=new Quaternion(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                if (!(p.sqrMagnitude<16 && Mathf.Abs(Quaternion.Dot(q,q)-1)<.001f))
                    throw new InvalidDataException("Invalid ward sample");
                wardFrames[f,i]=new Pose(p,q);
            }
            if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete practice kit");
            practiceStaff=model;
            return true;
        }
        catch (System.Exception e) { Debug.LogWarning("Using standard cast. "+e.Message); return false; }
    }

    public bool Practice(Transform station,ref Transform staff,float seconds)
    {
        if (id!="mira" || skin==null || !LoadWard()) return false;
        if (!staff)
        {
            var item=new GameObject("Riverside staff",typeof(MeshFilter),typeof(MeshRenderer));
            staff=item.transform;
            staff.SetParent(station,false);
            item.GetComponent<MeshFilter>().sharedMesh=practiceStaff.Mesh;
            item.GetComponent<MeshRenderer>().sharedMaterials=practiceStaff.Materials;
        }
        sword.gear?.Show(false);
        staff.localScale=Vector3.one;
        float frame=Mathf.Repeat(seconds*24,120);
        int index=Mathf.FloorToInt(frame);
        float t=frame-index;
        for (int i=0;i<16;i++)
        {
            var a=wardFrames[index,i];
            var b=wardFrames[index+1,i];
            var part=i==15 ? staff : skin.Joint(i);
            part.SetLocalPositionAndRotation(Vector3.Lerp(a.position,b.position,t),Quaternion.Slerp(a.rotation,b.rotation,t));
        }
        float cycle=frame/120;
        Impact=Mathf.SmoothStep(0,1,(cycle-.28f)*4.3f)*(1-Mathf.SmoothStep(0,1,(cycle-.64f)*4));
        return true;
    }
}
