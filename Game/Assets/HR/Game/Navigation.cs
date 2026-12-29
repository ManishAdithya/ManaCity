using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// A state means "arrived via this directed edge". Two ways into the
    /// same junction have different legal exits and different turn costs.
    public sealed class Navigation
    {
        readonly WorldData world;
        public readonly List<Lane> route = new();
        public readonly List<Vector3> points = new();
        public readonly List<Step> steps = new();
        public float distance, turnDistance, begin;
        public string instruction;
        public float Seconds(bool auto) => Directions.Seconds(world,route,begin,distance,auto);

        public Navigation(WorldData data) => world = data;

        // The heap and distance labels are scratch, never owned by a displayed
        // route. Replans on a worker can't overwrite the map preview.
        [ThreadStatic] static Search scratch;
        sealed class Search
        {
            public float[] costs;
            public int[] from;
            readonly List<(int state,float priority)> open = new(2048);

            public void Reset(int n)
            {
                if (costs==null || costs.Length<n)
                {
                    costs = new float[n];
                    from = new int[n];
                }
                Array.Fill(costs,float.PositiveInfinity,0,n);
                open.Clear();
            }

            public void Push(int state,int via,float cost,float estimate)
            {
                costs[state] = cost;
                from[state] = via;
                float priority = cost+estimate;
                int i = open.Count;
                open.Add(default);
                while (i>0 && open[(i-1)/2].priority>priority)
                {
                    open[i] = open[(i-1)/2];
                    i = (i-1)/2;
                }
                open[i] = (state,priority);
            }

            public bool Pop(out int state)
            {
                state = -1;
                if (open.Count==0) return false;
                state = open[0].state;
                var tail = open[^1];
                open.RemoveAt(open.Count-1);
                if (open.Count==0) return true;
                int i = 0;
                while (2*i+1<open.Count)
                {
                    int child = 2*i+1;
                    if (child+1<open.Count && open[child+1].priority<open[child].priority) child++;
                    if (tail.priority<=open[child].priority) break;
                    open[i] = open[child];
                    i = child;
                }
                open[i] = tail;
                return true;
            }
        }

        public static bool Allowed(WorldData w,int incoming,int node,int outgoing)
        {
            foreach (var ban in w.bans)
                if (ban.node==node && ban.from==incoming && ban.to==outgoing) return false;
            return true;
        }

        // Metres of equivalent travel. A right turn crosses opposing traffic.
        // Reversing is reserved for a dead end or a break in a divided road.
        static float TurnCost(WorldData w,Lane incoming,int node,Lane next)
        {
            var a = incoming.edge;
            var b = next.edge;
            if (a==null) return 0;
            if (a==b)
            {
                foreach (int id in w.nodes[node].edges)
                {
                    var other = w.edges[id];
                    if (a!=other && (other.a==node || !other.oneway) && Allowed(w,a.index,node,id))
                        return float.PositiveInfinity;
                }
                return 390;
            }
            if (a.line==null || b.line==null) return 0;
            var dir = -RoadMath.DirectionFrom(a,!incoming.forward);
            var exit = RoadMath.DirectionFrom(b,next.forward);
            float dot = Vector3.Dot(dir,exit);
            if (dot<-.82f && w.nodes[node].edges.Count>2) return a.oneway && b.oneway ? 320 : float.PositiveInfinity;
            if (dot>.86f || w.nodes[node].edges.Count==2) return 0;
            return Vector3.Dot(exit,RoadMath.Right(dir))>0 ? 27 : 13;
        }

        static float LengthCost(RoadEdge e) => 1+Mathf.Clamp01((60-e.speed)/45)*.28f+(e.width<4.5f ? .15f : 0);

        Lane Decode(int key)
        {
            var e = world.edges[key/2];
            return new Lane { edge=e, forward=(key&1)==0, lane=e.lanes/2 };
        }

        public bool Find(int start,int end) => Solve(start,end,default,default);

        bool Solve(int start,int end,Lane first,Lane last)
        {
            route.Clear();
            points.Clear();
            steps.Clear();
            distance = 0;
            int root = world.edges.Length*2;
            var tree = scratch ??= new Search();
            tree.Reset(root+1);
            tree.Push(root,-1,0,0);
            Vector3 goal = world.nodes[end].Pos;
            if (last.edge!=null) RoadMath.Sample(last.edge,last.forward ? last.s : last.edge.length-last.s,out goal,out _);
            while (tree.Pop(out int key))
            {
                Lane incoming = key==root ? first : Decode(key);
                int node = key==root ? start : incoming.Exit;
                if (last.edge==null ? node==end : key!=root && incoming.edge==last.edge && incoming.forward==last.forward)
                {
                    while (key!=root)
                    {
                        var l = Decode(key);
                        if (route.Count==0 && last.edge!=null) l = last;
                        route.Add(l);
                        distance += route.Count==1 && last.edge!=null ? last.s : l.edge.length;
                        key = tree.from[key];
                    }
                    if (first.edge!=null)
                    {
                        route.Add(first);
                        distance += first.edge.length-first.s;
                    }
                    route.Reverse();
                    return true;
                }
                float cost = tree.costs[key];
                if (float.IsNegativeInfinity(cost)) continue; // stale heap entry
                tree.costs[key] = float.NegativeInfinity;
                if (incoming.edge!=null && (Hub.Signalled(node,incoming.edge.index) || world.nodes[node].signal)) cost += 38;
                foreach (int id in world.nodes[node].edges)
                {
                    var e = world.edges[id];
                    bool forward = e.a==node;
                    if (!forward && e.oneway || incoming.edge!=null && !Allowed(world,incoming.edge.index,node,id)) continue;
                    int next = id*2+(forward ? 0 : 1);
                    if (tree.costs[next]<=cost) continue;
                    var l = Decode(next);
                    bool final = e==last.edge && forward==last.forward;
                    float price = cost+LengthCost(e)*(final ? last.s : e.length)+TurnCost(world,incoming,node,l);
                    if (price>=tree.costs[next]) continue;
                    // A short link between opposing carriageways can disguise a
                    // reversal as two ordinary right turns. Charge it only once.
                    int previous = tree.from[key];
                    if (previous>=0 && incoming.edge.length<35 && e.oneway)
                    {
                        var before = previous==root ? first : Decode(previous);
                        if (Directions.Opening(before,incoming,l)) price += 480;
                    }
                    if (price<tree.costs[next])
                        tree.Push(next,key,price,final ? 0 : Mathf.Sqrt(RoadSurface.Squared(world.nodes[l.Exit].Pos,goal)));
                }
            }
            return false;
        }

        // Only immutable road data and thread-local scratch are used here.
        internal bool Route(Lane start,Lane finish)
        {
            if (start.edge==null || finish.edge==null || finish.closed ||
                start.edge.oneway && !start.forward || finish.edge.oneway && !finish.forward) return false;
            begin = start.s;
            if (start.edge==finish.edge && start.forward==finish.forward && start.s<=finish.s)
            {
                route.Clear();
                route.Add(finish);
                distance = finish.s-start.s;
                return true;
            }
            return Solve(start.Exit,finish.forward ? finish.edge.a : finish.edge.b,start,finish);
        }

        public bool Guide(Lane start,Lane finish)
        {
            if (!Route(start,finish)) return false;
            Describe();
            return true;
        }

        internal void Describe()
        {
            points.Clear();
            for (int i=0; i<route.Count; i++)
            {
                Lane l = route[i];
                float end = i==route.Count-1 ? l.s : l.edge.length;
                for (float s=i==0 ? begin : 0; s<end; s+=12)
                {
                    l.s = s;
                    l.Pose(out var p,out _);
                    points.Add(p);
                }
                l.s = end;
                l.Pose(out var endpoint,out _);
                points.Add(endpoint);
            }
            Directions.Fill(world,route,begin,distance,steps,Streets.Map ? Streets.Map.areas : null);
            SetInstruction();
        }

        void SetInstruction()
        {
            turnDistance = steps[0].at;
            instruction = steps[0].turn==Turn.Arrive ? "Arrive" : Directions.Say(steps[0],"");
        }

        internal void Advance(float done)
        {
            while (steps.Count>1 && done>steps[0].at+2)
            {
                steps.RemoveAt(0);
                SetInstruction();
            }
        }
    }
}
