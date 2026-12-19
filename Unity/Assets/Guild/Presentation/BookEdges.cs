using System.Collections.Generic;
using UnityEngine;

public sealed partial class GuildBoard
{
    Mesh bookEdges, raisedGutter, raisedEdges;
    Material bookEdgeMaterial;

    // The existing page-turn mesh and IMGUI text remain in place. This
    // shallow extruded book sits behind the readable spread.
    void DrawBookEdges()
    {
        if (!bookEdgeMaterial)
        {
            var shader=Resources.Load<Shader>("Folio/BookEdges");
            if (!shader || !shader.isSupported) return;
            bookEdgeMaterial=new Material(shader);
            bookEdges=MakeBookEdges();
            raisedGutter=MakeRaisedGutter();
            raisedEdges=MakeRaisedEdges();
        }
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        if (bookEdgeMaterial.SetPass(0)) Graphics.DrawMeshNow(bookEdges,GUI.matrix);
        GL.PopMatrix();
    }

    void ReleaseBookEdges()
    {
        if (bookEdges) Destroy(bookEdges);
        if (raisedGutter) Destroy(raisedGutter);
        if (raisedEdges) Destroy(raisedEdges);
        if (bookEdgeMaterial) Destroy(bookEdgeMaterial);
        bookEdges=null;
        raisedGutter=null;
        raisedEdges=null;
        bookEdgeMaterial=null;
    }

    void DrawRaisedGutter()
    {
        if (!bookEdgeMaterial || !raisedGutter) return;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        if (bookEdgeMaterial.SetPass(0))
        {
            Graphics.DrawMeshNow(raisedEdges,GUI.matrix);
            Graphics.DrawMeshNow(raisedGutter,GUI.matrix);
        }
        GL.PopMatrix();
    }

    static Mesh MakeRaisedEdges()
    {
        // Curved outer page shoulders shade the exposed edge and are kept
        // outside the content columns. Colors fade to transparent inward.
        var verts=new List<Vector3>();
        var colors=new List<Color32>();
        var triangles=new List<int>();
        void Shoulder(float outer,float inner)
        {
            const int count=16;
            int start=verts.Count;
            for(int i=0;i<=count;i++)
            {
                float u=i/(float)count;
                float x=Mathf.Lerp(outer,inner,u);
                float arc=Mathf.Sin(u*Mathf.PI)*.08f;
                byte alpha=(byte)Mathf.RoundToInt((1-u)*(1-u)*115);
                var ink=new Color32(67,31,13,alpha);
                verts.Add(new Vector3(x,105+2*(1-u),arc));
                verts.Add(new Vector3(x,600-2*(1-u),arc));
                colors.Add(ink); colors.Add(ink);
                if(i==count) continue;
                int n=start+i*2;
                triangles.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});
            }
        }
        Shoulder(36,65);
        Shoulder(1084,1055);
        var mesh=new Mesh {name="Curved page shoulders"};
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh MakeRaisedGutter()
    {
        // Curved strips sink into the spine and lift the page shoulders.
        // The mesh stays inside the 44-pixel binding and does not cover text.
        const int strips=24;
        var v=new Vector3[(strips+1)*2];
        var c=new Color32[v.Length];
        var triangles=new int[strips*6];
        for (int i=0;i<=strips;i++)
        {
            float u=i/(float)strips;
            float edge=Mathf.Abs(u*2-1);
            float dip=(1-edge)*(1-edge);
            float x=538+44*u;
            byte brown=(byte)Mathf.RoundToInt(54+95*edge);
            v[i*2]=new Vector3(x,103+2*dip,.025f+.08f*dip);
            v[i*2+1]=new Vector3(x,601-2*dip,.025f+.08f*dip);
            c[i*2]=c[i*2+1]=new Color32(brown,(byte)(brown*.66f),(byte)(brown*.39f),165);
            if (i==strips) continue;
            int k=i*6, n=i*2;
            triangles[k]=n; triangles[k+1]=n+1; triangles[k+2]=n+2;
            triangles[k+3]=n+2; triangles[k+4]=n+1; triangles[k+5]=n+3;
        }
        var mesh=new Mesh {name="Curved ledger gutter"};
        mesh.vertices=v;
        mesh.colors32=c;
        mesh.triangles=triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh MakeBookEdges()
    {
        var vertices=new List<Vector3>();
        var colors=new List<Color32>();
        var indices=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
        {
            int n=vertices.Count;
            vertices.AddRange(new[]{a,b,c,d});
            colors.AddRange(new[]{color,color,color,color});
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        Vector3 P(float x,float y,float depth) => new Vector3(x+depth*.22f,y+depth*.72f,depth*.01f);
        void Face(float x0,float y0,float x1,float y1,float a,float b,Color32 tint)
        {
            Quad(P(x0,y0,a),P(x1,y1,a),P(x1,y1,b),P(x0,y0,b),tint);
        }
        var dark=new Color32(39,18,15,255);
        var leather=new Color32(89,39,24,255);
        var edge=new Color32(143,86,42,255);
        var gold=new Color32(177,125,57,255);
        // Project the depth down and right, making the book block read as a
        // physical object even when the player uses the flat controls.
        Face(17,91,1103,91,0,15,edge);
        Face(17,91,17,605,0,15,dark);
        Face(1103,91,1103,605,0,15,leather);
        Face(17,605,1103,605,0,15,leather);
        Face(17,605,1103,605,15,18,dark);
        // Individual leaves, with varied edge tones, are visible below the
        // spread. Their perspective is independent of page navigation.
        for (int i=0;i<11;i++)
        {
            byte t=(byte)(198+(i%3)*5);
            var paper=new Color32(t,(byte)(t-24),(byte)(t-62),255);
            float depth=2+i*.86f;
            Face(34,602,1086,602,depth,depth+.42f,paper);
            Face(34,106,34,602,depth,depth+.3f,paper);
            Face(1086,106,1086,602,depth,depth+.3f,paper);
        }
        // Two raised brass corner guards and a central leather hinge.
        Face(18,595,75,595,14,16,gold);
        Face(1043,595,1102,595,14,16,gold);
        Face(544,605,576,605,0,17,dark);
        Face(550,605,570,605,1,15,edge);
        var mesh=new Mesh {name="Extruded leather ledger"};
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
