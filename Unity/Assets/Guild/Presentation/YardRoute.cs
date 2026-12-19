using System.Collections.Generic;
using UnityEngine;

// Small, authored network for CourtyardWorld. Build once on a destination change,
// including when the start is partway along an old route. Sampling is allocation free.
sealed class YardRoute
{
    static Vector3 Ground(float x, float z) => new Vector3(x, 0, z);
    static readonly Vector3[] Waypoints =
    {
        Ground(-6.97f,-4.95f), Ground(-5.42f,-3.4f), Ground(-4.52f,-3.36f), // timber
        Ground(-4.48f,1.16f),Ground(-4.59f,.04f),
        Ground(-4.75f,-1.65f),Ground(-4.56f,-2.35f),Ground(-1.16f,-3.65f),Ground(-1.07f,-3.31f),
        Ground(-1.77f,-2.21f),Ground(-2.9f,-1.76f),Ground(.45f,-1.41f),Ground(.85f,-1.17f),Ground(1.03f,-.92f), Ground(-3.1f,1.36f), Ground(-4.25f,-.72f),
        Ground(-4.1f,-1.42f), Ground(-2.12f,-1.25f), Ground(-.52f,-2.1f), // above well
        Ground(-1.35f,-1.36f), Ground(.12f,-2.78f), Ground(1.74f,-.69f), // square
        Ground(2.46f,-1.35f), Ground(3.55f,-2.55f), Ground(4.28f,-2.65f),
        Ground(4.76f,-3.21f),Ground(5.57f,-3.24f), Ground(6.56f,-2.6f),
        Ground(5.68f,-2.77f), Ground(8.24f,-2.49f), Ground(7.59f,-3.21f),
        Ground(-1.4f,-5.35f), Ground(-3.25f,-5.72f), Ground(-4.1f,-5.15f), // bank
        Ground(-3.45f,-11.38f), Ground(-2.55f,-11.38f), // bridge approach
        new Vector3(-3.45f,RiversideArchitecture.DeckHeight(-15.2f),-15.2f),
        Ground(-1.32f,-8.55f), Ground(-.97f,-10.34f), Ground(2.29f,-8.39f), // ward
        Ground(-.3f,-9.72f), Ground(.7f,-9.83f), Ground(4.12f,-8.42f), // behind the board
        Ground(.8f,1.36f), Ground(1.68f,1.08f), Ground(2.18f,.65f),
        Ground(2.86f,2.42f), Ground(3.3f,2.48f), Ground(5.35f,2.59f) // clinic
    };

    // Footprints include clearance for a walker. Reserve the standing spaces too.
    static readonly (float x, float z, float radius)[] Obstacles =
    {
        (-7.427f,-3.806f,.91f), (-9.627f,-5.506f,.91f), (-9.5f,-2.95f,.8f),
        (-7.1f,-1.1f,1.13f), (-6.4f,-7f,1.24f), (-2.8f,-3.6f,1.54f),
        (1,-6.5f,1.1f), (2.7f,-6.5f,1.05f), (6.024f,-.822f,.96f), (8.524f,-.822f,.96f),
        (3.38f,.04f,1.04f), (3.36f,1.2f,1), (4.85f,1.33f,.97f),
        (4.8f,4.1f,.92f), (5.35f,4.2f,.92f), (7.38f,3.16f,.78f),
        // Benches, lockbox, relic plinth, freight pallet, ward and axe post.
        (1.55f,-10.66f,1.05f),(-.18f,-4.6f,1.09f), (5.16f,-4.24f,.93f), (-5.74f,2.12f,.94f), (1.9f,2.33f,.91f),
        (-5.8f,-.08f,.93f), (-5.61f,-5.51f,.79f),
        (-.2f,-8.65f,.88f), (1.14f,-8.37f,.88f), // both halves of the posting board
        (-5.76f,-1.93f,.75f), (-.66f,-.91f,.67f), (-.7f,2.42f,.84f), (8.66f,-3.55f,.88f),
        (-3.5f,.2f,1), (-1.4f,.35f,.95f), (.25f,.35f,.95f), (-2.05f,2.41f,.8f),
        (-6.45f,-3.45f,.95f), (5.1f,-1.4f,.98f), (-2.55f,-14.35f,.82f)
    };

    readonly List<(Vector3 p, float metres)> points = new List<(Vector3, float)>();
    public float Length => points[points.Count-1].metres;

    public YardRoute(Vector3 start, Vector3 goal)
    {
        points.Add((start,0));
        if (!Clear(start,goal))
        {
            var turns = FindTurns(start,goal);
            for (int i = 1; i < turns.Count-1; i++)
            {
                // Quadratic fillets prevent the sudden heading changes of a polyline.
                Vector3 corner = turns[i];
                var a = Vector3.MoveTowards(corner, Vector3.Lerp(corner,turns[i-1],.4f), .8f);
                var b = Vector3.MoveTowards(corner, Vector3.Lerp(corner,turns[i+1],.4f), .8f);
                // Tighten the curve if rounding this corner would cut through a prop.
                for (int retry=0; retry<3 && !Clear(a,b); retry++)
                {
                    a = Vector3.Lerp(a,corner,.5f);
                    b = Vector3.Lerp(b,corner,.5f);
                }
                for (int j=0; j<=8; j++)
                {
                    float t = j / 8f;
                    Add(Vector3.Lerp(Vector3.Lerp(a,corner,t), Vector3.Lerp(corner,b,t), t));
                }
            }
        }
        Add(goal);
    }

    void Add(Vector3 p)
    {
        var last = points[points.Count-1];
        points.Add((p,last.metres+Vector3.Distance(last.p,p)));
    }

    public Vector3 At(float metres)
    {
        if (metres <= 0) return points[0].p;
        if (metres >= Length) return points[points.Count-1].p;
        for (int i=1; i<points.Count; i++)
        {
            var b = points[i];
            if (metres > b.metres) continue;
            var a = points[i-1];
            var p=Vector3.Lerp(a.p,b.p,Mathf.InverseLerp(a.metres,b.metres,metres));
            if (p.z < -11.38f && p.x < -1.8f)
                p.y=RiversideArchitecture.DeckHeight(p.z);
            return p;
        }
        return points[points.Count-1].p;
    }

    static bool Clear(Vector3 a, Vector3 b)
    {
        // Only enter the bridge along a lane between the rails.
        bool OnBridge(Vector3 p) => p.z < -11.45f && p.x < -1.8f;
        if (OnBridge(a)!=OnBridge(b))
        {
            var bank=OnBridge(a)?b:a;
            if (bank.z > -11.38f || bank.x < -3.7f || bank.x > -2.3f) return false;
        }
        Vector3 delta = b-a;
        float length2 = delta.sqrMagnitude;
        if (length2 < .000001f) return true;
        foreach (var (x,z,radius) in Obstacles)
        {
            var p = Ground(x,z);
            float r2 = radius*radius;
            // Allow a character to leave or enter their own reserved space.
            if ((a-p).sqrMagnitude < r2 || (b-p).sqrMagnitude < r2) continue;
            float t = Mathf.Clamp01(Vector3.Dot(p-a,delta)/length2);
            if ((a+t*delta-p).sqrMagnitude < r2) return false;
        }
        return true;
    }

    static List<Vector3> FindTurns(Vector3 start, Vector3 goal)
    {
        // Dijkstra on the visible segments. Both ends join the graph where they stand.
        int last = Waypoints.Length+1;
        Vector3 Node(int i) => i==0 ? start : i==last ? goal : Waypoints[i-1];
        var seen = new bool[last+1];
        var from = new int[last+1];
        var distance = new float[last+1];
        for (int i=1; i<=last; i++) distance[i] = float.PositiveInfinity;
        while (true)
        {
            int next = last;
            for (int i=0; i<last; i++)
                if (!seen[i] && distance[i]<distance[next]) next = i;
            if (next==last) break;
            seen[next] = true;
            for (int i=1; i<=last; i++)
            {
                if (seen[i]) continue;
                float cost = distance[next]+Vector3.Distance(Node(next),Node(i));
                if (cost>=distance[i] || !Clear(Node(next),Node(i))) continue;
                distance[i] = cost;
                from[i] = next;
            }
        }
        var turns = new List<Vector3>();
        for (int i=last; i!=0; i=from[i]) turns.Add(Node(i));
        turns.Add(start);
        turns.Reverse();
        return turns;
    }
}
