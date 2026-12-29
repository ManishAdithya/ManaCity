using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public enum Turn { Straight, Left, Right, KeepLeft, KeepRight, UTurn, Arrive }

    /// One thing to do on the way. At is how far along the route it comes.
    public struct Step { public Turn turn; public string street, near, toward; public float at; }

    /// Turns a route over the road graph into what a rider has to do, and how long it takes.
    public static class Directions
    {
        /// The world set at six in the evening: the clock starts there with every ride.
        public const float Evening = 18*3600;

        /// Names people know come first: the crossing or building at the turn, then the area the road leads to. The road's official name is kept beside them.
        public static void Fill(WorldData world,List<Lane> route,float begin,float distance,List<Step> steps,Areas areas = null)
        {
            steps.Clear();
            if (route.Count==0) return;
            float along = route[0].edge.length-begin;
            for (int i=1; i<route.Count; i++)
            {
                var a = route[i-1];
                var b = route[i];
                if (along>=distance) break;
                if (a.edge!=b.edge || a.forward!=b.forward)
                {
                    var turn = Between(world,a,b);
                    if (turn!=Turn.Straight)
                    {
                        var at = world.nodes[a.Exit].Pos;
                        float instructionAt = along;
                        // from one side of a road to the other its own name says nothing
                        string street = Ahead(world,route,i);
                        if (street==Streets.Street(world,a.edge)) street = "";
                        if (i>1 && Opening(route[i-2],a,b) && steps.Count>0 && Mathf.Abs(steps[^1].at-(along-a.edge.length))<.1f)
                        {
                            at = world.nodes[route[i-2].Exit].Pos;
                            instructionAt -= a.edge.length;
                            turn = Turn.UTurn;
                            steps.RemoveAt(steps.Count-1);
                        }
                        steps.Add(new Step { turn=turn, at=instructionAt, street=street, near=Areas.Suchitra(at) ? "Suchitra Junction" : Areas.Landmark(at,70),
                            toward=areas==null ? "" : Leads(areas,route,i) });
                    }
                }
                along += b.edge.length;
            }
            steps.Add(new Step { turn=Turn.Arrive, at=distance, street="" });
        }

        // Two turns in a neighbourhood need not be a reversal. Check the
        // headings of both carriageways and the length of the gap itself.
        internal static bool Opening(Lane a,Lane link,Lane b)
        {
            if (a.edge==null || !a.edge.oneway || !b.edge.oneway || link.edge.length>=35 ||
                a.edge.line==null || b.edge.line==null) return false;
            return Vector3.Dot(-RoadMath.DirectionFrom(a.edge,!a.forward),RoadMath.DirectionFrom(b.edge,b.forward))<-.82f;
        }

        static Turn Between(WorldData world,Lane a,Lane b)
        {
            Vector3 from = -RoadMath.DirectionFrom(a.edge,!a.forward), to = RoadMath.DirectionFrom(b.edge,b.forward);
            float angle = Vector3.SignedAngle(from,to,Vector3.up), size = Mathf.Abs(angle);
            if (size>145) return Turn.UTurn;
            var links = a.Exit<world.nodes.Length ? world.nodes[a.Exit].edges : null;
            if (links==null || links.Count<3) return Turn.Straight; // the road bends, there is nothing to choose
            if (size>32) return angle>0 ? Turn.Right : Turn.Left;
            foreach (int id in links)
            {
                // a fork: another road of some size leaves in nearly the same direction
                var other = world.edges[id];
                if (other==a.edge || other==b.edge || !other.Major && other.cls?.EndsWith("_link")!=true || other.oneway && other.a!=a.Exit) continue;
                float way = Vector3.SignedAngle(from,RoadMath.DirectionFrom(other,other.a==a.Exit),Vector3.up);
                if (Mathf.Abs(way)<42 && Mathf.Abs(way-angle)>6) return angle>way ? Turn.KeepRight : Turn.KeepLeft;
            }
            return Turn.Straight;
        }

        /// The road being turned into. Short unnamed links are looked past.
        static string Ahead(WorldData world,List<Lane> route,int i)
        {
            float looked = 0;
            for (int k=i; k<route.Count && looked<60; k++)
            {
                string name = Streets.Street(world,route[k].edge);
                if (name.Length>0) return name;
                looked += route[k].edge.length;
            }
            return "";
        }

        /// The next area on the way that people steer by, or where the road leads.
        static string Leads(Areas areas,List<Lane> route,int i)
        {
            route[i].Pose(out var from,out _);
            string here = areas.At(from)?.name;
            float gone = 0;
            for (int k=i; k<route.Count && gone<6000; k++)
            {
                var l = route[k];
                l.s = l.edge.length;
                l.Pose(out var p,out _);
                var a = areas.At(p);
                if (a!=null && a.main && a.name!=here && Vector3.Distance(a.at,p)<a.reach) return a.name;
                gone += l.edge.length;
            }
            return areas.Towards(route[i]);
        }

        public static string Say(Step s,string destination)
        {
            string what = s.turn switch
            {
                Turn.Left => "Turn left", Turn.Right => "Turn right", Turn.KeepLeft => "Keep left", Turn.KeepRight => "Keep right",
                Turn.UTurn => "U-turn", Turn.Arrive => "Arrive at "+destination, _ => "Go straight"
            };
            if (s.turn==Turn.Arrive) return what;
            if (!string.IsNullOrEmpty(s.near)) return what+(s.near=="Suchitra Junction" ? " at " : " near ")+s.near;
            if (!string.IsNullOrEmpty(s.toward)) return what+" towards "+s.toward;
            return string.IsNullOrEmpty(s.street) ? what : what+(s.street.StartsWith("Towards ") ? " t"+s.street.Substring(1) : " onto "+s.street);
        }
        /// The smaller second line: where it leads and the road's own name.
        public static string Detail(Step s)
        {
            if (s.turn==Turn.Arrive) return "";
            string road = s.street ?? "";
            if (string.IsNullOrEmpty(s.near)) return string.IsNullOrEmpty(s.toward) ? "" : road;
            string way = string.IsNullOrEmpty(s.toward) ? "" : "Towards "+s.toward;
            if (road.StartsWith("Towards ")) return way.Length>0 ? way : road; // the map calls a few roads by where they lead
            return way.Length>0 && road.Length>0 ? way+", "+road : way+road;
        }

        /// Seconds to ride the rest of a route: a little under each road's own speed, with time for corners and signals.
        public static float Seconds(WorldData world,List<Lane> route,float begin,float distance,bool auto)
        {
            return Remaining(world,route,begin,distance,auto,0,0);
        }

        public static float Remaining(WorldData world,List<Lane> route,float begin,float distance,bool auto,float done,float pace)
        {
            float time = 0, left = distance, top = auto ? 45 : 60;
            for (int i=0; i<route.Count && left>0; i++)
            {
                var e = route[i].edge;
                float run = Mathf.Min(left,i==0 ? e.length-begin : e.length);
                left -= run;
                if (done>=run) { done -= run; continue; }
                if (i>0 && done<=0)
                {
                    var at = route[i-1];
                    float angle = Vector3.SignedAngle(-RoadMath.DirectionFrom(at.edge,!at.forward),RoadMath.DirectionFrom(e,route[i].forward),Vector3.up);
                    if (Mathf.Abs(angle)>32) time += Mathf.Abs(angle)>145 ? 10 : angle>0 ? 5 : 3;
                    if (Hub.Signalled(at.Exit,at.edge.index) || world.nodes[at.Exit].signal) time += 8;
                }
                float speed = Mathf.Clamp(e.speed*.8f,12,top)/3.6f;
                float metres = run-done;
                float near = pace>0 ? Mathf.Clamp(180-time*speed,0,metres) : 0;
                time += (metres-near)/speed+near/Mathf.Clamp(pace,speed*.45f,speed*1.35f);
                done = 0;
            }
            return time;
        }

        public static string Clock(float seconds)
        {
            int minutes = (int)(seconds/60)%1440, hour = minutes/60;
            return $"{(hour+11)%12+1}:{minutes%60:00} {(hour<12 ? "am" : "pm")}";
        }

        public static string Distance(float metres) => metres>=950 ? (metres/1000).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" km"
            : metres<10 ? "0 m" : (Mathf.RoundToInt(metres/10)*10)+" m";

        public static string Minutes(float seconds)
        {
            int m = Mathf.Max(1,Mathf.RoundToInt(seconds/60));
            return m<60 ? m+" min" : m/60+" h "+m%60+" min";
        }
    }
}
