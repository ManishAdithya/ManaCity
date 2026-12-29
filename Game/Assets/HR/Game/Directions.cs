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
                        // from one side of a road to the other its own name says nothing
                        string street = Ahead(world,route,i);
                        if (street==Streets.Street(world,a.edge)) street = "";
                        Add(steps,new Step { turn=turn, at=along, street=street, near=Areas.Suchitra(at) ? "Suchitra Junction" : Areas.Landmark(at,70),
                            toward=areas==null ? "" : Leads(areas,route,i) });
                    }
                }
                along += b.edge.length;
            }
            steps.Add(new Step { turn=Turn.Arrive, at=distance, street="" });
        }

        /// Two turns to the same side a few metres apart are one U-turn through a gap in the divider.
        static void Add(List<Step> steps,Step next)
        {
            if (steps.Count>0)
            {
                var last = steps[^1];
                if (last.turn==next.turn && (next.turn==Turn.Left || next.turn==Turn.Right) && next.at-last.at<28)
                {
                    steps[^1] = new Step { turn=Turn.UTurn, at=last.at, street=next.street, near=last.near, toward=next.toward };
                    return;
                }
            }
            steps.Add(next);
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
                if (other==a.edge || other==b.edge || !other.Major && !other.cls.EndsWith("_link") || other.oneway && other.a!=a.Exit) continue;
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
            return string.IsNullOrEmpty(s.street) ? what : what+" onto "+s.street;
        }
        /// The smaller second line: where it leads and the road's own name.
        public static string Detail(Step s)
        {
            if (s.turn==Turn.Arrive) return "";
            string road = s.street ?? "";
            if (string.IsNullOrEmpty(s.near)) return string.IsNullOrEmpty(s.toward) ? "" : road;
            string way = string.IsNullOrEmpty(s.toward) ? "" : "Towards "+s.toward;
            return way.Length>0 && road.Length>0 ? way+", "+road : way+road;
        }

        /// Seconds to ride the rest of a route: a little under each road's own speed, with time for corners and signals.
        public static float Seconds(WorldData world,List<Lane> route,float begin,float distance,bool auto)
        {
            float time = 0, left = distance, top = auto ? 45 : 60;
            for (int i=0; i<route.Count && left>0; i++)
            {
                var e = route[i].edge;
                float run = Mathf.Min(left,i==0 ? e.length-begin : e.length);
                left -= run;
                time += run*3.6f/Mathf.Clamp(e.speed*.8f,14,top);
                if (i==0) continue;
                var at = route[i-1];
                if (Vector3.Angle(-RoadMath.DirectionFrom(at.edge,!at.forward),RoadMath.DirectionFrom(e,route[i].forward))>32) time += 4;
                if (Hub.Signalled(at.Exit,at.edge.index)) time += 9;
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
