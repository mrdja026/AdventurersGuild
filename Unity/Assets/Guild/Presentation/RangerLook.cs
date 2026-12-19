using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Private test art stays outside Assets. The player can run without the kit.
// The corresponding Blender exporter is Art/Churchyard/export_ranger.py.
static class RangerLook
{
    public static int Mode { get; set; } = 1;
    static readonly string Kit = Path.GetFullPath(Path.Combine(Application.dataPath,"..",
        Application.isEditor ? "Logs/Churchyard/Runtime/Ranger.bin" : "LocalArt/Ranger.bin"));
    static bool failed;
    public static bool Available => !failed && (loaded || File.Exists(Kit));
    static bool loaded;
    internal static Model Ranger, Kaede, Bow;
    static readonly Dictionary<string,Model> cast = new Dictionary<string,Model>();
    static readonly HashSet<string> missing = new HashSet<string>();

    internal static Model Character(string name)
    {
        if (name=="Ranger") return Load() ? Ranger : null;
        if (cast.TryGetValue(name,out var found)) return found;
        if (missing.Contains(name)) return null;
        try
        {
            var folder=Path.GetDirectoryName(Kit);
            using var input=new BinaryReader(File.OpenRead(Path.Combine(folder,name+".bin")));
            if (new string(input.ReadChars(8))!="GUILD128") throw new InvalidDataException("Unknown model");
            var model=new Model(input,new List<Texture2D>(),true,name);
            if (new string(input.ReadChars(3))!="END") throw new InvalidDataException("Incomplete model");
            cast.Add(name,model);
            return model;
        }
        catch (Exception ex)
        {
            missing.Add(name);
            Debug.LogWarning("Using original "+name+". "+ex.Message);
            return null;
        }
    }

    internal sealed class Model
    {
        internal readonly Vector3[] Rest;
        internal readonly Mesh Mesh;
        internal readonly Material[] Materials;

        internal Model(BinaryReader input, List<Texture2D> textures, bool character, string name)
        {
            Vector3 ReadPoint() => new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            int Count(int max)
            {
                int n=input.ReadInt32();
                if (n<0 || n>max) throw new InvalidDataException("Invalid character data");
                return n;
            }
            Mesh=new Mesh {name=name, indexFormat=IndexFormat.UInt32};
            if (character)
            {
                Rest=new Vector3[15];
                var bind=new Matrix4x4[Rest.Length];
                for (int i=0;i<Rest.Length;i++)
                {
                    Rest[i]=ReadPoint();
                    bind[i]=Matrix4x4.Translate(-Rest[i]);
                }
                Mesh.bindposes=bind;
            }
            int count=Count(250000);
            var positions=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            for (int i=0;i<count;i++)
            {
                positions[i]=ReadPoint();
                normals[i]=ReadPoint();
                uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
            }
            Mesh.vertices=positions;
            Mesh.normals=normals;
            Mesh.uv=uv;
            if (character)
            {
                var ids=input.ReadBytes(4*count);
                var weights=new BoneWeight[count];
                for (int i=0;i<count;i++)
                    weights[i]=new BoneWeight {
                        boneIndex0=ids[i*4],boneIndex1=ids[i*4+1],boneIndex2=ids[i*4+2],boneIndex3=ids[i*4+3],
                        weight0=input.ReadSingle(),weight1=input.ReadSingle(),weight2=input.ReadSingle(),weight3=input.ReadSingle()
                    };
                Mesh.boneWeights=weights;
            }
            Materials=new Material[Count(32)];
            Mesh.subMeshCount=Materials.Length;
            var paint=Resources.Load<Material>("Courtyard/Paint");
            for (int i=0;i<Materials.Length;i++)
            {
                int n=Count(2000000);
                var tri=new int[n];
                Buffer.BlockCopy(input.ReadBytes(n*4),0,tri,0,n*4);
                Mesh.SetTriangles(tri,i,false);
                var rgb=ReadPoint();
                int index=input.ReadInt32();
                int size=Count(8388608);
                if (size!=0)
                {
                    var image=new Texture2D(2,2,TextureFormat.RGBA32,true);
                    if (index!=textures.Count || !image.LoadImage(input.ReadBytes(size),true))
                        throw new InvalidDataException("Invalid character map");
                    textures.Add(image);
                }
                var material=new Material(paint) {name=name+" "+i};
                material.SetColor("_BaseColor",new Color(rgb.x,rgb.y,rgb.z,1).gamma);
                if (name=="Kaede" && (i==6 || i==7))
                    material.SetColor("_BaseColor",new Color(.12f,.105f,.10f,1));
                material.SetFloat("_Cull",0);
                if (index>=0)
                {
                    material.SetTexture("_BaseMap",textures[index]);
                    if ((name=="Kaede" && i<6) ||
                        (name=="Viking" && (i==0 || i==4)) ||
                        (name=="Wizard" && (i==3 || i==4)))
                    {
                        material.EnableKeyword("_ALPHATEST_ON");
                        material.SetFloat("_AlphaClip",1);
                        material.SetFloat("_Cutoff",.45f);
                        material.renderQueue=(int)RenderQueue.AlphaTest;
                    }
                }
                Materials[i]=material;
            }
            Mesh.RecalculateBounds();
            Mesh.UploadMeshData(true);
        }
    }

    internal static bool Load()
    {
        if (loaded || failed) return loaded;
        try
        {
            using var input=new BinaryReader(File.OpenRead(Kit));
            if (new string(input.ReadChars(8))!="GUILDR01") throw new InvalidDataException("Unknown kit");
            var textures=new List<Texture2D>();
            Ranger=new Model(input,textures,true,"Ranger");
            Bow=new Model(input,textures,false,"Yew");
            Kaede=new Model(input,textures,true,"Kaede");
            if (new string(input.ReadChars(3))!="END") throw new InvalidDataException("Incomplete kit");
            loaded=true;
        }
        catch (Exception ex)
        {
            failed=true;
            Debug.LogWarning("Using original Ranger. "+ex.Message);
        }
        return loaded;
    }
}

sealed partial class FigureMotion
{
    RangerSkin skin;
    readonly bool canTransform;
    void DressRanger(string clip,float phase,float weight)
    {
        if (skin==null && !canTransform && CastName()==null) return;
        if (skin==null)
        {
            if (canTransform && !RangerLook.Load()) return;
            var castModel=canTransform ? null : RangerLook.Character(CastName());
            if (!canTransform && castModel==null) return;
            skin=new RangerSkin(this,castModel);
        }
        skin.Sample(this,clip,phase,weight);
    }

    string CastName() => id switch {
        "milos" or "rada" or "dara" => "Milos",
        "iva" => "Iva",
        "vuk" => "Vuk",
        "mira" => "Mira",
        "tara" => "Ranger",
        "bora" => "Viking",
        "sena" => "Iva",
        "oleg" => "Viking",
        _ => null
    };
    // Accessory and workshop anchors continue to use the game's original pivots.
    // Only the visible body changes. Sample the same inputs at every pause or seek.
    sealed class RangerSkin
    {
        readonly SkinnedMeshRenderer body;
        readonly MeshRenderer bow;
        readonly LineRenderer stringLine, transformation;
        readonly Transform[] bones=new Transform[15];
        internal Transform Joint(int index) => bones[index];
        readonly List<MeshRenderer> original=new List<MeshRenderer>();
        Vector3[] rest;
        int mode;
        readonly RangerLook.Model castModel;
        readonly bool ranger;
        readonly Quaternion[] motion = new Quaternion[15];
        float changedAt = -10;
        internal RangerSkin(FigureMotion pose, RangerLook.Model model)
        {
            castModel=model;
            ranger=pose.canTransform;
            Transform Child(string name)
            {
                var t=new GameObject(name).transform;
                t.SetParent(pose.root,false);
                return t;
            }
            void Include(Part p)
            {
                if (p!=null) original.Add(p.Node.GetComponent<MeshRenderer>());
            }
            Include(pose.pelvis);
            Include(pose.chest);
            Include(pose.head);
            Include(pose.cape);
            foreach (var limb in new[]{pose.sword,pose.shield,pose.legL,pose.legR})
            {
                Include(limb.upper);
                Include(limb.lower);
                Include(limb.end);
            }
            if (ranger) Include(pose.shield.gear);
            if (!ranger && (pose.id=="milos" || pose.id=="rada" || pose.id=="dara"))
                Include(pose.sword.gear);
            foreach (var part in new[]{pose.sword.gear,pose.shield.gear,pose.axe,
                                      pose.healStaff,pose.wardStaff,pose.heavyAxe})
                if (part!=null && !(ranger && part==pose.shield.gear))
                    RealGear.Attach(part.Node,pose.id);
            for (int i=0;i<bones.Length;i++) bones[i]=Child("Ranger joint "+i);
            body=Child("Ranger costume").gameObject.AddComponent<SkinnedMeshRenderer>();
            body.bones=bones;
            body.rootBone=pose.root;
            body.updateWhenOffscreen=true;
            body.quality=SkinQuality.Bone4;
            bow=Child("Yew").gameObject.AddComponent<MeshRenderer>();
            if (ranger)
            {
                bow.gameObject.AddComponent<MeshFilter>().sharedMesh=RangerLook.Bow.Mesh;
                bow.sharedMaterials=RangerLook.Bow.Materials;
            }
            LineRenderer Line(string name, Color color, float width)
            {
                var line=Child(name).gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace=false;
                line.sharedMaterial=new Material(Resources.Load<Material>("Courtyard/Paint"));
                line.sharedMaterial.SetColor("_BaseColor",color);
                line.startColor=line.endColor=color;
                line.startWidth=line.endWidth=width;
                line.shadowCastingMode=ShadowCastingMode.Off;
                return line;
            }
            stringLine=Line("Bowstring",new Color(.9f,.77f,.52f),.012f);
            stringLine.positionCount=3;
            transformation=Line("Transformation ring",new Color(.18f,.8f,1f),.035f);
            transformation.positionCount=65;
        }

        internal void Sample(FigureMotion p,string clip,float phase,float weight)
        {
            int selected=ranger ? RangerLook.Mode : 1;
            if (mode!=selected)
            {
                mode=selected;
                if (ranger) changedAt=Time.unscaledTime;
                foreach (var m in original) m.enabled=mode==0;
                body.enabled=mode!=0;
                bow.enabled=false;
                if (mode!=0)
                {
                    var model=ranger ? (mode==1 ? RangerLook.Ranger : RangerLook.Kaede) : castModel;
                    rest=model.Rest;
                    body.sharedMesh=model.Mesh;
                    body.sharedMaterials=model.Materials;
                    body.localBounds=new Bounds(Vector3.up,Vector3.one*3.5f);
                }
            }
            int layer=p.chest.Node.gameObject.layer;
            transformation.gameObject.layer=layer;
            float elapsed=Time.unscaledTime-changedAt;
            transformation.enabled=elapsed<1.15f;
            if (transformation.enabled)
            {
                float height=Mathf.PingPong(elapsed*3.5f,2.0f);
                for (int i=0;i<65;i++)
                {
                    float a=i*Mathf.PI*2/64;
                    transformation.SetPosition(i,new Vector3(.65f*Mathf.Cos(a),height,.65f*Mathf.Sin(a)));
                }
            }
            stringLine.enabled=false;
            if (mode==0) return;
            body.gameObject.layer=bow.gameObject.layer=layer;
            stringLine.gameObject.layer=layer;
            body.shadowCastingMode=bow.shadowCastingMode=original[0].shadowCastingMode;
            var shift=p.pelvis.Node.localPosition-p.pelvis.origin;
            // Slight crouch keeps both knees on the right side of extension.
            var hips=rest[0]+shift-Vector3.up*.031f;
            var hipTurn=p.pelvis.Turn;
            var turn=p.chest.Turn;
            var torso=hips+hipTurn*(rest[1]-rest[0]);
            bones[0].SetLocalPositionAndRotation(hips,hipTurn);
            bones[1].SetLocalPositionAndRotation(torso,turn);
            bones[2].SetLocalPositionAndRotation(torso+turn*(rest[2]-rest[1]),p.head.Turn);
            // The imported figures face +Z. Select sides by actual FBX pivots.
            bool left=p.side<0;
            Solve(3,left?p.sword:p.shield,torso,turn,false);
            Solve(9,left?p.shield:p.sword,torso,turn,false);
            Solve(6,left?p.legL:p.legR,hips,hipTurn,true);
            Solve(12,left?p.legR:p.legL,hips,hipTurn,true);
            // Fade the Blender pose at clip boundaries. Preserve hand and
            // prop alignment while adapting each source rig to this body.
            string rig = p.id switch {
                "bora" or "milos" or "rada" or "dara" => "Viking",
                "vuk" => "Rogue",
                "tara" when mode==1 => "Rogue",
                "iva" or "mira" => "Wizard",
                _ => null
            };
            if (rig!=null && clip!=null &&
                BlenderMotion.Sample(rig,clip,phase,motion,out _))
            {
                float blend=weight*Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase));
                if (clip=="Walk" || clip=="Run")
                {
                    ApplyMotionChain(6,blend,false);
                    ApplyMotionChain(12,blend,false);
                }
                else
                {
                    ApplyMotionChain(3,blend,true);
                    ApplyMotionChain(9,blend,true);
                }
            }
            Vector3 main=p.root.TransformPoint(Grip(left?3:9));
            Vector3 off=p.root.TransformPoint(Grip(left?9:3));
            RealGear.AlignGrip(p.sword.gear?.Node,main);
            RealGear.AlignGrip(p.shield.gear?.Node,off);
            RealGear.AlignGrip(p.axe?.Node,(main+off)*.5f);
            RealGear.AlignGrip(p.healStaff?.Node,off);
            RealGear.AlignGrip(p.wardStaff?.Node,main);
            RealGear.AlignGrip(p.heavyAxe?.Node,main);
            var gear=p.shield.gear?.Node;
            bow.enabled=ranger && gear!=null && gear.gameObject.activeSelf;
            if (bow.enabled)
            {
                bow.transform.SetLocalPositionAndRotation(Grip(left?9:3),p.shield.gear.Turn);
                stringLine.enabled=true;
                stringLine.SetPosition(0,bow.transform.localPosition+bow.transform.localRotation*new Vector3(0,.70f,.04f));
                stringLine.SetPosition(1,bow.transform.localPosition+bow.transform.localRotation*new Vector3(0,0,-.14f));
                stringLine.SetPosition(2,bow.transform.localPosition+bow.transform.localRotation*new Vector3(0,-.70f,.04f));
            }
        }

        Vector3 Grip(int i) => bones[i+2].localPosition+bones[i+2].localRotation*
            (rest[i+2]-rest[i+1]).normalized*.074f;

        void ApplyMotionChain(int i,float blend,bool keepTip)
        {
            var first=Quaternion.Slerp(bones[i].localRotation,motion[i],blend);
            var second=Quaternion.Slerp(bones[i+1].localRotation,motion[i+1],blend);
            var end=Quaternion.Slerp(bones[i+2].localRotation,motion[i+2],blend);
            Vector3 start=bones[i].localPosition;
            Vector3 middle=start+first*(rest[i+1]-rest[i]);
            Vector3 tip=middle+second*(rest[i+2]-rest[i+1]);
            if (keepTip)
            {
                // Keep the hand on the existing animated tool or weapon.
                tip=bones[i+2].localPosition;
                Vector3 a=rest[i+1]-rest[i], b=rest[i+2]-rest[i+1];
                Vector3 axis=(tip-start).normalized;
                float d=Mathf.Clamp((tip-start).magnitude,Mathf.Abs(a.magnitude-b.magnitude)+.001f,
                    a.magnitude+b.magnitude-.0002f);
                float along=(a.sqrMagnitude-b.sqrMagnitude+d*d)/(2*d);
                Vector3 pole=Vector3.ProjectOnPlane(middle-start,axis).normalized;
                if (pole.sqrMagnitude<.1f)
                    pole=Vector3.ProjectOnPlane(bones[i+1].localPosition-start,axis).normalized;
                middle=start+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,a.sqrMagnitude-along*along));
                tip=start+axis*d;
                first=Quaternion.FromToRotation(a,middle-start);
                second=Quaternion.FromToRotation(b,tip-middle);
                end=bones[i+2].localRotation;
            }
            bones[i].SetLocalPositionAndRotation(start,first);
            bones[i+1].SetLocalPositionAndRotation(middle,second);
            bones[i+2].SetLocalPositionAndRotation(tip,end);
        }

        void Solve(int i,Limb source,Vector3 parent,Quaternion rotation,bool leg)
        {
            Vector3 start=parent+rotation*(rest[i]-rest[leg?0:1]);
            Vector3 first=rest[i+1]-rest[i], second=rest[i+2]-rest[i+1];
            Vector3 goal=source.end.Node.localPosition;
            if (leg) goal.y+=rest[i+2].y-source.end.origin.y;
            else goal-=(goal-source.lower.Node.localPosition).normalized*.074f;
            Vector3 axis=(goal-start).normalized;
            float a=first.magnitude,b=second.magnitude;
            float d=Mathf.Clamp((goal-start).magnitude,Mathf.Abs(a-b)+.001f,a+b-.0002f);
            float along=(a*a-b*b+d*d)/(2*d);
            Vector3 pole=source.lower.Node.localPosition-start;
            if (leg) pole+=Vector3.forward*.085f;
            var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            if (bend.sqrMagnitude<.1f) bend=Vector3.ProjectOnPlane(leg?Vector3.forward:Vector3.down,axis).normalized;
            Vector3 mid=start+along*axis+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 tip=start+d*axis;
            var upper=Quaternion.FromToRotation(first,mid-start);
            var lower=Quaternion.FromToRotation(second,tip-mid);
            bones[i].SetLocalPositionAndRotation(start,upper);
            bones[i+1].SetLocalPositionAndRotation(mid,lower);
            bones[i+2].SetLocalPositionAndRotation(tip,leg ? source.end.Turn : lower);
        }
    }
}

