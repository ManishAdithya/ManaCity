using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public sealed class Navigation
    {
        readonly WorldData world;
        readonly float[] costs;
        readonly int[] from;
        readonly List<(int node,float cost)> open = new();
        public readonly List<Lane> route = new();
        public readonly List<Vector3> points = new();
        public float distance, turnDistance;
        public string instruction;

        public Navigation(WorldData data)
        {
            world = data;
            costs = new float[data.nodes.Length];
            from = new int[costs.Length];
        }

        void Push(int node,float cost)
        {
            int i = open.Count;
            open.Add(default);
            while (i>0 && open[(i-1)/2].cost>cost)
            {
                open[i] = open[(i-1)/2];
                i = (i-1)/2;
            }
            open[i] = (node,cost);
        }

        int Pop()
        {
            int node = open[0].node;
            var tail = open[^1];
            open.RemoveAt(open.Count-1);
            if (open.Count==0) return node;
            int i = 0;
            while (2*i+1<open.Count)
            {
                int child = 2*i+1;
                if (child+1<open.Count && open[child+1].cost<open[child].cost) child++;
                if (tail.cost<=open[child].cost) break;
                open[i] = open[child];
                i = child;
            }
            open[i] = tail;
            return node;
        }

        public bool Find(int start,int end)
        {
            open.Clear();
            route.Clear();
            points.Clear();
            distance = 0;
            System.Array.Fill(costs,float.PositiveInfinity);
            costs[start] = 0;
            Push(start,0);
            Vector3 goal = world.nodes[end].Pos;
            while (open.Count>0)
            {
                int at = Pop();
                if (at==end)
                {
                    distance = costs[end];
                    while (at!=start)
                    {
                        var e = world.edges[from[at]];
                        route.Add(new Lane { edge=e,forward=e.b==at });
                        at = e.b==at ? e.a : e.b;
                    }
                    route.Reverse();
                    return true;
                }
                foreach (int id in world.nodes[at].edges)
                {
                    var e = world.edges[id];
                    if (e.a!=at && e.oneway) continue;
                    int next = e.a==at ? e.b : e.a;
                    float cost = costs[at]+e.length;
                    if (cost>=costs[next]) continue;
                    costs[next] = cost;
                    from[next] = id;
                    Push(next,cost+Vector3.Distance(world.nodes[next].Pos,goal));
                }
            }
            return false;
        }

        public bool Guide(Lane start,Lane finish)
        {
            bool direct = start.edge==finish.edge && start.forward==finish.forward && start.s<=finish.s;
            if (!Find(start.Exit,direct ? start.Exit : finish.forward ? finish.edge.a : finish.edge.b)) return false;
            distance += direct ? finish.s-start.s : start.edge.length-start.s+finish.s;
            if (!direct) route.Insert(0,start);
            route.Add(finish);
            for (int i=0; i<route.Count; i++)
            {
                Lane l = route[i];
                float begin = i==0 ? start.s : 0;
                float end = i==route.Count-1 ? finish.s : l.edge.length;
                for (float s=begin; s<end; s+=12)
                {
                    l.s = s;
                    l.Pose(out var p,out _);
                    points.Add(p);
                }
                l.s = end;
                l.Pose(out var endpoint,out _);
                points.Add(endpoint);
            }
            instruction = "Arrive";
            turnDistance = distance;
            float along = start.edge.length-start.s;
            for (int i=1; i<route.Count; i++)
            {
                var a = route[i-1];
                var b = route[i];
                float angle = Vector3.SignedAngle(-RoadMath.DirectionFrom(a.edge,!a.forward),
                    RoadMath.DirectionFrom(b.edge,b.forward),Vector3.up);
                if (Mathf.Abs(angle)>32)
                {
                    instruction = Mathf.Abs(angle)>145 ? "U-turn" : angle>0 ? "Turn right" : "Turn left";
                    turnDistance = along;
                    break;
                }
                along += b.edge.length;
            }
            return true;
        }
    }
}
