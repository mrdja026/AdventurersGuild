using System;
using System.IO;
using UnityEngine;

// Local presentation samples from the saved Blender retarget study. This has no
// effect on the simulation, and can be sampled repeatedly at a paused time.
static class BlenderMotion
{
    static readonly string[] rigs = {"Viking","Rogue","Wizard"};
    static readonly string[] clips = {"Walk","Run","Strike","Block","Cast"};
    sealed class Frame
    {
        internal Vector3 Offset;
        internal readonly Quaternion[] Rotations = new Quaternion[15];
    }
    static readonly Frame[,,] data = new Frame[3,5,67];
    static readonly int[,] counts = new int[3,5];
    static bool attempted, loaded;

    static bool Load()
    {
        if (attempted) return loaded;
        attempted=true;
        try
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath,"..",
                Application.isEditor ? "Logs/Churchyard/Runtime" : "LocalArt"));
            using var input=new BinaryReader(File.OpenRead(Path.Combine(folder,"Actions.bin")));
            if (new string(input.ReadChars(8))!="GMOTION1") throw new InvalidDataException("Unknown motion kit");
            for (int r=0;r<3;r++)
            for (int c=0;c<5;c++)
            {
                int count=input.ReadInt32();
                if (count<2 || count>67) throw new InvalidDataException("Invalid clip length");
                counts[r,c]=count;
                for (int f=0;f<count;f++)
                {
                    var frame=new Frame();
                    frame.Offset=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    for (int b=0;b<15;b++)
                    {
                        frame.Rotations[b]=new Quaternion(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                        float length=Quaternion.Dot(frame.Rotations[b],frame.Rotations[b]);
                        if (float.IsNaN(length) || Mathf.Abs(length-1)>.005f)
                            throw new InvalidDataException("Invalid joint rotation");
                    }
                    data[r,c,f]=frame;
                }
            }
            if (new string(input.ReadChars(3))!="END" || input.BaseStream.Position!=input.BaseStream.Length)
                throw new InvalidDataException("Incomplete motion kit");
            loaded=true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Using existing motion. "+ex.Message);
        }
        return loaded;
    }

    // Phase is clamped, so exact zero and one reproduce the first and last
    // Blender samples. Callers choose whether to loop or blend the endpoints.
    internal static bool Sample(string rig,string clip,float phase,Quaternion[] rotations,out Vector3 pelvisOffset)
    {
        pelvisOffset=Vector3.zero;
        int r=Array.IndexOf(rigs,rig), c=Array.IndexOf(clips,clip);
        if (r<0 || c<0 || rotations==null || rotations.Length<15 || float.IsNaN(phase) || !Load()) return false;
        float at=Mathf.Clamp01(phase)*(counts[r,c]-1);
        int a=Mathf.FloorToInt(at), b=Mathf.Min(a+1,counts[r,c]-1);
        float t=at-a;
        Frame first=data[r,c,a], second=data[r,c,b];
        pelvisOffset=Vector3.Lerp(first.Offset,second.Offset,t);
        for (int i=0;i<15;i++)
            rotations[i]=Quaternion.Slerp(first.Rotations[i],second.Rotations[i],t);
        return true;
    }
}
