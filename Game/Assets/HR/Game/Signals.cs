using System.Collections.Generic;
using HR.Core;
using UnityEngine;
using Light = HR.Core.Light;

namespace HR.Game
{
    public sealed class Signals : MonoBehaviour, IGameSystem
    {
        public int Order => -800;
        internal static float ReplayTime = -1;
        internal static float TimeOffset;
        internal static float Clock => ReplayTime>=0 ? ReplayTime : Time.time-TimeOffset;
        readonly Dictionary<(int,int),float> offsets = new();
        readonly List<int> group = new();

        public static Light Phase(float time)
        {
            float t = Mathf.Repeat(time,40);
            return t<15 ? Light.Green : t<18 ? Light.Amber : Light.Red;
        }

        Light State(int node,int edge) => offsets.TryGetValue((node,edge),out float offset)
            ? Phase(Clock+offset) : Light.Green;

        public void Begin(WorldData w)
        {
            ReplayTime = -1;
            TimeOffset = 0;
            Hub.Signals.Clear();
            offsets.Clear();
            Hub.Signalled = (node,edge) => offsets.ContainsKey((node,edge));
            Hub.SignalState = State;
            var claimed = new bool[w.nodes.Length];
            for (int i=0; i<w.nodes.Length; i++)
            {
                var n = w.nodes[i];
                if (claimed[i] || n.edges.Count==0) continue;
                int major = 0;
                foreach (int id in n.edges) if (w.edges[id].Major) major++;
                if (!n.signal && (major<3 || n.edges.Count<3)) continue;
                group.Clear();
                group.Add(i);
                claimed[i] = true;
                var nearby = new HashSet<RoadEdge>();
                Streets.Map.Nearby(n.Pos,38,nearby);
                foreach (var road in nearby)
                {
                    if (!road.Major || road.layer!=w.edges[n.edges[0]].layer) continue;
                    Include(road.a);
                    Include(road.b);
                }
                void Include(int id)
                {
                    if (claimed[id] || (w.nodes[id].Pos-n.Pos).sqrMagnitude>=38*38) return;
                    claimed[id] = true;
                    group.Add(id);
                }
                Vector3 axis = Vector3.forward;
                float priority = 0;
                for (int k=0; k<group.Count; k++)
                {
                    int at = group[k];
                    foreach (int id in w.nodes[at].edges)
                    {
                        var e = w.edges[id];
                        int next = e.a==at ? e.b : e.a;
                        if (!claimed[next] && (w.nodes[next].Pos-n.Pos).sqrMagnitude<38*38 && e.length<45)
                        {
                            claimed[next] = true;
                            group.Add(next);
                        }
                        if (e.speed>priority)
                        {
                            priority = e.speed;
                            axis = RoadMath.DirectionFrom(e,e.a==at);
                        }
                    }
                }

                float delay = (i*17)%40;
                foreach (int at in group)
                foreach (int id in w.nodes[at].edges)
                {
                    var e = w.edges[id];
                    bool forward = e.b==at;
                    if ((!forward && e.oneway) || group.Contains(forward ? e.a : e.b)) continue;
                    float stop = forward ? e.length-e.trimB : e.trimA;
                    RoadMath.Sample(e,stop,out var p,out var d);
                    if (!forward) d = -d;
                    offsets[(at,id)] = delay+(Mathf.Abs(Vector3.Dot(d,axis))>.7071f ? 0 : 20);
                    Hub.Signals.Add(new SignalHead { node=at, edge=id, facing=-d,
                        pos=p-RoadMath.Right(d)*(e.width*.5f+.55f) });
                }
            }
        }
    }
}
