using System;
using System.Collections.Generic;
using System.IO;
using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

sealed partial class CourtyardWorld
{
    internal sealed partial class Clearing
    {
        // Only retain the current battlefield. A second party on the same
        // map reuses the meshes and lighting, even after closing the board.
        Mesh studyScene;
        Material studyLight;
        Texture2D studyMap;
        Posting studyMission;
        Vector3 studyLantern;
        bool UsingStudy => studyLight && groundRenderer.sharedMaterial==studyLight;

        void ReleaseStudy()
        {
            if (studyScene) UnityEngine.Object.Destroy(studyScene);
            if (studyLight) UnityEngine.Object.Destroy(studyLight);
            if (studyMap) UnityEngine.Object.Destroy(studyMap);
            studyScene=null;
            studyLight=null;
            studyMap=null;
        }

        bool PlaceStudy()
        {
            if (!studyScene || studyMission!=match.Mission)
            {
                string path=Path.Combine(Application.dataPath,"..",
                    Application.isEditor ? "Logs/Churchyard/Fields" : "LocalArt",
                    match.Mission+(Application.isEditor ? ".bin" : "Field.bin"));
                if (!File.Exists(path)) return false;
                ReleaseStudy();
                try
                {
                    using var reader=new BinaryReader(File.OpenRead(path));
                    void CheckCells(IReadOnlyList<Hex> cells)
                    {
                        var expected=new HashSet<Hex>(cells);
                        if (reader.ReadInt32()!=cells.Count) throw new InvalidDataException("Obstacle count");
                        for (int i=0;i<cells.Count;i++)
                            if (!expected.Remove(new Hex(reader.ReadInt32(),reader.ReadInt32())))
                                throw new InvalidDataException("Obstacle position");
                    }
                    byte[] Bytes(int count)
                    {
                        var data=reader.ReadBytes(count);
                        if (data.Length!=count) throw new EndOfStreamException();
                        return data;
                    }
                    if (new string(reader.ReadChars(8))!="FIELD139") throw new InvalidDataException("Unknown battlefield");
                    CheckCells(match.Cover);
                    CheckCells(match.Rocks);
                    studyLantern=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    int vertices=reader.ReadInt32(),indices=reader.ReadInt32();
                    if (vertices<1 || vertices>3000000 || indices<3 || indices>10500000 || indices%3!=0)
                        throw new InvalidDataException("Battle scenery size");
                    studyScene=new Mesh { name="Blender "+match.Mission };
                    studyScene.SetVertexBufferParams(vertices,new VertexAttributeDescriptor(VertexAttribute.Position));
                    studyScene.SetVertexBufferData(Bytes(vertices*12),0,0,vertices*12);
                    studyScene.SetIndexBufferParams(indices,IndexFormat.UInt32);
                    studyScene.SetIndexBufferData(Bytes(indices*4),0,0,indices*4);
                    studyScene.subMeshCount=1;
                    studyScene.SetSubMesh(0,new SubMeshDescriptor(0,indices));
                    studyScene.RecalculateBounds();
                    studyScene.UploadMeshData(true);
                    int length=reader.ReadInt32();
                    if (length<=0 || length>33554432) throw new InvalidDataException("Battle lighting size");
                    studyMap=new Texture2D(2,2,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Clamp };
                    if (!studyMap.LoadImage(Bytes(length),true) || studyMap.width!=4096 || studyMap.height!=2560 ||
                        new string(reader.ReadChars(3))!="END" || reader.BaseStream.Position!=reader.BaseStream.Length)
                        throw new InvalidDataException("Invalid Cycles bake");
                    // Keep fine grass blades visible through the final player downsample.
                    studyMap.mipMapBias=-.65f;
                    studyLight=new Material(Resources.Load<Shader>(Folder+"BattleStudy"));
                    studyLight.SetTexture("_LightMap",studyMap);
                    studyMission=match.Mission;
                }
                catch (Exception error)
                {
                    ReleaseStudy();
                    Debug.LogWarning("Battle study unavailable: "+error.Message);
                    return false;
                }
            }
            foreach (var item in oldBackdrop) item.SetActive(false);
            groundRenderer.GetComponent<MeshFilter>().sharedMesh=levelTerrain;
            groundRenderer.sharedMaterial=studyLight;
            var scenery=new GameObject("Cycles "+studyMission,typeof(MeshFilter),typeof(MeshRenderer));
            scenery.transform.SetParent(barriers,false);
            scenery.GetComponent<MeshFilter>().sharedMesh=studyScene;
            var renderer=scenery.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=studyLight;
            // Static shadows are already in the Cycles bake. Characters
            // cast live shadows onto the scenery and occupy the same depth buffer.
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return true;
        }
    }
}
