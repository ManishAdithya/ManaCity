using System.Collections.Generic;
using HR.Core;
using NUnit.Framework;
using UnityEngine;

namespace HR.Game.Tests
{
    public class RouteTests
    {
        [Test]
        public void TurnBanAppliesToBothPartialEdges()
        {
            var w = new WorldData { nodes=new[] { new RoadNode(),new RoadNode(),new RoadNode() },
                bans=new[] { new Ban { from=0,node=1,to=1 } }, edges=new RoadEdge[2] };
            for (int i=0; i<2; i++)
            {
                w.edges[i] = new RoadEdge { index=i,a=i,b=i+1,oneway=true,lanes=1,width=6,length=20,
                    line=new[] { Vector3.forward*i*20,Vector3.forward*(i+1)*20 }, dist=new[] { 0f,20f } };
                w.nodes[i].edges.Add(i);
                w.nodes[i+1].edges.Add(i);
            }
            Lane a = new() { edge=w.edges[0],forward=true,s=10 }, b = new() { edge=w.edges[1],forward=true,s=5 };
            var nav = new Navigation(w);
            Assert.IsFalse(nav.Guide(a,b));
            w.bans = System.Array.Empty<Ban>();
            Assert.IsTrue(nav.Guide(a,b));
            Assert.AreEqual(15,nav.distance);
            b.forward = false;
            Assert.IsFalse(nav.Guide(a,b));
            b.forward = b.closed = true;
            Assert.IsFalse(nav.Guide(a,b));
        }

        // Independent lower bound. Ignore direction, turn restrictions, lane
        // side and the rider's heading, including on both partial edges.
        readonly SortedSet<(float metres,int node)> queue = new();
        float[] cost;
        float Shortest(WorldData w,Lane start,Lane end,bool directed=false)
        {
            cost ??= new float[w.nodes.Length];
            System.Array.Fill(cost,float.PositiveInfinity);
            queue.Clear();
            void Add(int n,float d)
            {
                if (d>=cost[n]) return;
                cost[n] = d;
                queue.Add((d,n));
            }
            Add(start.Exit,start.edge.length-start.s);
            if (!directed) Add(start.forward ? start.edge.a : start.edge.b,start.s);
            float best = start.edge==end.edge && (!directed || start.forward==end.forward && start.s<=end.s) ? Mathf.Abs(start.s-(start.forward==end.forward ? end.s : end.edge.length-end.s)) : float.PositiveInfinity;
            while (queue.Count>0)
            {
                var (d,n) = queue.Min;
                if (d>=best) break;
                queue.Remove((d,n));
                if (d>cost[n]) continue;
                if (!directed && n==end.Exit) best = Mathf.Min(best,d+end.edge.length-end.s);
                if (n==(end.forward ? end.edge.a : end.edge.b)) best = Mathf.Min(best,d+end.s);
                foreach (int i in w.nodes[n].edges)
                {
                    var e = w.edges[i];
                    if (directed && e.oneway && n!=e.a) continue;
                    Add(e.a==n ? e.b : e.a,d+e.length);
                }
            }
            return best;
        }

        [Test, Timeout(120000)]
        public void NorthHyderabad()
        {
            var w = WorldData.Load();
            var go = new GameObject("Routes");
            var saved = Streets.Map;
            Vector3 position = Hub.StartPosition;
            Quaternion rotation = Hub.StartRotation;
            try
            {
                var map = go.AddComponent<Streets>();
                map.Begin(w);
                var tour = new List<Lane>();
                var stops = new Dictionary<int,int>();
                Assert.IsTrue(Replay.BuildTour(map,tour,stops));
                Assert.AreEqual(map.starts.Length,new HashSet<int>(stops.Values).Count);
                Assert.AreSame(tour[0].edge,tour[^1].edge);
                Assert.AreEqual(tour[0].forward,tour[^1].forward);
                Assert.IsTrue(tour.Exists(l => !l.edge.Major && l.edge.hump>=0));
                for (int i=1; i<tour.Count; i++)
                {
                    var before = tour[i-1];
                    var lane = tour[i];
                    Assert.IsTrue(lane.forward || !lane.edge.oneway);
                    Assert.AreEqual(before.Exit,lane.forward ? lane.edge.a : lane.edge.b);
                    Assert.IsTrue(Navigation.Allowed(w,before.edge.index,before.Exit,lane.edge.index));
                }
                var nav = new Navigation(w);
                var random = new System.Random(445);
                int dead = 0, openings = 0;
                int pairs = 0, isolated = 0, failed = 0, reversals = 0, outliers = 0;
                float maximum = 0, total = 0;
                void Check(Lane a,Lane b,string name)
                {
                    float baseline = Shortest(w,a,b);
                    if (float.IsInfinity(baseline))
                    {
                        Debug.Log($"HR ROUTE {name} disconnected {a.edge.index} -> {b.edge.index} even without one-way restrictions");
                        isolated++;
                        return;
                    }
                    pairs++;
                    if (!nav.Guide(a,b))
                    {
                        failed++;
                        Debug.LogWarning($"HR ROUTE unreachable {name} {a.edge.index}:{a.forward} -> {b.edge.index}:{b.forward}");
                        return;
                    }
                    Assert.AreSame(a.edge,nav.route[0].edge);
                    Assert.AreEqual(a.forward,nav.route[0].forward);
                    Assert.AreSame(b.edge,nav.route[^1].edge);
                    Assert.AreEqual(b.forward,nav.route[^1].forward);
                    int turns = 0;
                    string why = "";
                    for (int k=0; k<nav.route.Count; k++)
                    {
                        var l = nav.route[k];
                        if (!l.forward && l.edge.oneway) Assert.Fail("Wrong way on "+l.edge.index);
                        if (k==0) continue;
                        var prev = nav.route[k-1];
                        if (prev.edge==l.edge)
                        {
                            dead++;
                            why += $" dead-end {prev.Exit}";
                        }
                        else if (k>1 && nav.route[k-2].edge.oneway && l.edge.oneway && prev.edge.length<35 &&
                            Vector3.Dot(-RoadMath.DirectionFrom(nav.route[k-2].edge,!nav.route[k-2].forward),RoadMath.DirectionFrom(l.edge,l.forward))<-.82f)
                        {
                            openings++;
                            why += $" median {prev.edge.index}";
                        }
                        if (prev.Exit!=(l.forward ? l.edge.a : l.edge.b)) Assert.Fail("Disconnected at "+prev.Exit);
                        foreach (var ban in w.bans)
                            if (ban.from==prev.edge.index && ban.node==prev.Exit && ban.to==l.edge.index) Assert.Fail("Banned at "+ban.node);
                    }
                    foreach (var step in nav.steps) if (step.turn==Turn.UTurn) turns++;
                    reversals += turns;
                    Assert.GreaterOrEqual(nav.distance+.2f,baseline);
                    float ratio = nav.distance/Mathf.Max(1,baseline);
                    maximum = Mathf.Max(maximum,ratio);
                    total += ratio;
                    if (ratio>1.5f || turns>1 || name=="Suchitra-Alwal")
                    {
                        if (ratio>1.5f || turns>1) outliers++;
                        float legal = Shortest(w,a,b,true);
                        if (legal>baseline*1.25f) why += " fixed heading and one-way approaches";
                        if (nav.distance>legal+100) why += " extra distance for turns, bans and road class";
                        Debug.Log($"HR ROUTE {name} {a.edge.index}:{a.s:F0} -> {b.edge.index}:{b.s:F0} {nav.distance:F0}/{baseline:F0} x{ratio:F2} U={turns} directed-min={legal:F0}{why}");
                    }
                    if (name=="Suchitra-Alwal") Assert.LessOrEqual(turns,1);
                }
                var names = new[] { "Suchitra","Kompally","Alwal","Bowenpally","Pet Basheerabad","Quthbullapur","Bolarum","Balanagar" };
                var places = new[] { map.starts[0],map.starts[1],map.starts[3],map.starts[5],map.starts[2],map.starts[7],map.starts[4],map.Nearest(new Vector3(-3100,0,-3700),true) };
                for (int i=0; i<places.Length; i++)
                    for (int j=0; j<places.Length; j++)
                        if (i!=j) Check(places[i],places[j],names[i]+"-"+names[j]);
                Assert.AreEqual(56,pairs);
                Lane Pick()
                {
                    var e = w.edges[random.Next(w.edges.Length)];
                    return new Lane { edge=e, forward=e.oneway || random.Next(2)==1,s=(float)random.NextDouble()*e.length };
                }
                for (int i=0; pairs<356; i++) Check(Pick(),Pick(),"random-"+i);
                Debug.Log($"HR ROUTE pairs={pairs} disconnected={isolated} failed={failed} U={reversals} dead={dead} median={openings} avg={total/pairs:F3} max={maximum:F3} outliers={outliers}");
                Assert.Zero(failed);
            }
            finally
            {
                Streets.Map = saved;
                Hub.StartPosition = position;
                Hub.StartRotation = rotation;
                Object.DestroyImmediate(go);
            }
        }
    }
}
