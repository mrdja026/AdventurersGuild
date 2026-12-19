using System.Collections.Generic;
using UnityEngine;

// Shared static meshes keep the more detailed stations inexpensive to create.
static class WorkshopMeshes
{
    static Mesh chamfer, stump;
    internal static Mesh Chamfer()
    {
        if (chamfer) return chamfer;
        var vertices=new List<Vector3>(); var normals=new List<Vector3>();
        var uv=new List<Vector2>(); var triangles=new List<int>();
        var normal=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        var across=new[]{Vector3.back,Vector3.forward,Vector3.right,Vector3.right,Vector3.right,Vector3.left};
        var along=new[]{Vector3.up,Vector3.up,Vector3.back,Vector3.forward,Vector3.up,Vector3.up};
        float[] grid={-.5f,-.445f,.445f,.5f};
        for(int face=0;face<6;face++)
        {
            int start=vertices.Count;
            for(int y=0;y<4;y++) for(int x=0;x<4;x++)
            {
                var p=normal[face]*.5f+across[face]*grid[x]+along[face]*grid[y];
                var center=new Vector3(Mathf.Clamp(p.x,-.445f,.445f),Mathf.Clamp(p.y,-.445f,.445f),Mathf.Clamp(p.z,-.445f,.445f));
                var n=(p-center).normalized;
                vertices.Add(center+n*.055f); normals.Add(n); uv.Add(new Vector2(grid[x]+.5f,grid[y]+.5f));
            }
            for(int y=0;y<3;y++) for(int x=0;x<3;x++)
            {
                int a=start+y*4+x;
                triangles.Add(a);triangles.Add(a+1);triangles.Add(a+4);
                triangles.Add(a+1);triangles.Add(a+5);triangles.Add(a+4);
            }
        }
        chamfer=new Mesh {name="Workshop dressed edges"};
        chamfer.SetVertices(vertices);chamfer.SetNormals(normals);chamfer.SetUVs(0,uv);
        chamfer.SetTriangles(triangles,0);chamfer.RecalculateBounds();
        return chamfer;
    }
    // Cylinder primitive has a two-unit height; preserve those bounds for existing transforms.
    internal static Mesh Stump()
    {
        if(stump) return stump;
        const int sides=32;
        var vertices=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>();
        for(int j=0;j<=sides;j++)
        {
            int k=j%sides;
            float a=k*Mathf.PI*2/sides;
            float r=.48f+.012f*Mathf.Sin(k*2.3f)+.008f*Mathf.Cos(k*5.1f);
            for(int y=0;y<2;y++)
            {
                vertices.Add(new Vector3(Mathf.Sin(a)*r*(y==0?1.03f:1),y==0?-1:1,Mathf.Cos(a)*r*(y==0?1.03f:1)));
                uv.Add(new Vector2(j/(float)sides,y));
            }
        }
        for(int j=0;j<sides;j++)
        {
            int a=j*2;
            triangles.Add(a);triangles.Add(a+2);triangles.Add(a+1);
            triangles.Add(a+1);triangles.Add(a+2);triangles.Add(a+3);
        }
        stump=new Mesh {name="Irregular splitting block"};
        stump.SetVertices(vertices);stump.SetUVs(0,uv);stump.SetTriangles(triangles,0);
        stump.RecalculateNormals();stump.RecalculateBounds();
        return stump;
    }
}
