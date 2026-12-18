using Guild.Simulation;
using UnityEngine;

// Animation distances are in metres. A dated assignment owns a destination,
// never a reward. If the player skips ahead, start the new leg where we stand.
sealed class Walker
{
    public readonly Transform Root;
    public readonly FigureMotion Motion;
    public bool Walking => route != null;
    public float Seconds { get; private set; }
    readonly float idleOffset;
    Vector3 goal;
    YardRoute route;
    float along, stride, speed, departure;
    Activity task;

    public Walker(Transform root,string id,int order,System.Collections.Generic.Dictionary<string,Material> paints)
    {
        Root = root;
        Motion = new FigureMotion(root,id,paints);
        idleOffset = order * .49f;
        Root.gameObject.SetActive(false);
    }

    public void Move(Vector3 destination,float yaw,Activity next,float delta,float realSeconds,Fatigue fatigue=default,bool camping=false)
    {
        Motion.Resting = false;
        Motion.Camping = false;
        var facing = Quaternion.Euler(0,yaw,0);
        if (!Root.gameObject.activeSelf)
        {
            Root.gameObject.SetActive(true);
            Root.SetPositionAndRotation(destination,facing);
            goal = destination;
            task = next;
            route = null;
            stride = Seconds = departure = 0;
        }
        if (destination != goal || task != next)
        {
            // The timber crew stows its axes while the freight handler
            // crosses the shed entrance. This only affects the visible walk.
            departure = !Walking && task == Activity.Timber ? .62f : 0;
            goal = destination;
            task = next;
            route = new YardRoute(Root.position,goal);
            along = Seconds = 0;
            // At Watch speed this gives a 1.85 m/s walk. Leave room for
            // at least one work cycle even on a long trip from the bridge.
            speed = Mathf.Max(5.55f,route.Length / 2.56f);
        }
        if (departure>0)
        {
            float wait=Mathf.Min(delta,departure);
            departure-=wait;
            delta-=wait;
            if (delta<=0)
            {
                Motion.Pose(Activity.Idle,(.62f-departure)*3,stride,0);
                return;
            }
        }
        float poseDelta = Mathf.Min(delta*3, Mathf.Max(realSeconds,delta));
        if (Walking)
        {
            float remaining = route.Length - along;
            float step = Mathf.Min(remaining,delta*speed);
            along += step;
            stride += step;
            var point = route.At(along);
            var tangent = route.At(along+.3f) - route.At(along-.22f);
            tangent.y = 0;
            if (tangent.sqrMagnitude > .00001f)
            {
                var turn = Quaternion.Slerp(Quaternion.LookRotation(tangent), facing,
                    Mathf.SmoothStep(0,1,1-(remaining-step)/.55f));
                Root.rotation = Quaternion.RotateTowards(Root.rotation,turn,delta*1550);
            }
            Root.position = point;
            if (step < remaining)
            {
                Seconds += poseDelta;
                float weight = Mathf.Clamp01(Mathf.Min(along,remaining-step)*3.2f);
                Motion.Pose(Activity.Idle,Seconds,stride,weight);
                return;
            }
            route = null;
            Root.SetPositionAndRotation(goal,facing);
            Seconds = 0;
            if (delta > 0) poseDelta *= 1 - step / (delta*speed);
        }
        float pace = fatigue.Efficiency(task) / 100f;
        Seconds += poseDelta * pace;
        Motion.Resting = task==Activity.Idle && !Walking;
        Motion.Camping = camping;
        Motion.Strain = fatigue;
        Motion.Pose(task,Seconds+(task == Activity.Idle ? idleOffset : 0),stride,0);
    }
}
