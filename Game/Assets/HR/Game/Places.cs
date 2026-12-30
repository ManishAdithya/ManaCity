using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// Finds places, landmarks and roads by name for the route planner.
    public sealed class Places
    {
        public sealed class Found { public string name, note, key; public Vector3 at; public RoadEdge road; internal int rank; }
        readonly List<Found> all = new();
        readonly Streets map;

        public Places(Streets streets)
        {
            map = streets;
            for (int i=0; i<map.names.Length; i++)
            {
                map.starts[i].Pose(out var p,out _);
                Put(map.names[i],"Area",p,0);
            }
            foreach (var a in map.areas.all) Put(a.name,"Area",a.at,0);
            foreach (var p in map.places)
                if (!map.areas.all.Exists(a => Areas.Same(a.name,p.name) && (a.at-new Vector3(p.x,0,p.z)).sqrMagnitude<2000*2000)) Put(p.name,"Colony",new Vector3(p.x,0,p.z),1);
            foreach (var p in map.landmarks) if (p.kind=="landmark") Put(p.name,"Landmark",new Vector3(p.x,0,p.z),2);
            foreach (var s in map.world.sites) Put(s.name,Kind(s.kind),new Vector3(s.x,0,s.z),2);
            foreach (var p in map.landmarks) Put(p.name,Sort(p),new Vector3(p.x,0,p.z),p.kind=="landmark" ? 2 : 4);
            var roads = new Dictionary<string,Found>();
            foreach (var e in map.world.edges)
            {
                string name = Areas.Road(e.name);
                if (name.Length==0 || roads.ContainsKey(name)) continue;
                roads[name] = Put(name,"Road",e.line[e.line.Length/2],3);
            }
            foreach (var r in roads.Values) if (r!=null) r.road = map.world.edges[0]; // marks it as a road; the nearest piece is looked up when chosen
        }

        Found Put(string name,string note,Vector3 at,int rank)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length<3) return null;
            string key = Plain(name);
            if (note!="Road") foreach (var f in all) if (f.key==key && (f.at-at).sqrMagnitude<1500*1500) return null;
            var found = new Found { name=name.Trim(), note=note, key=key, at=at, rank=rank };
            all.Add(found);
            return found;
        }

        static string Kind(string s) => s switch { "station" => "Railway station", "police" => "Police station", "food" => "Restaurant", "hall" => "Function hall", "depot" => "Bus depot", "sport" => "Sports", "base" or "place" or "office" => "Landmark", "prayer" => "Church", _ => char.ToUpperInvariant(s[0])+s.Substring(1) };
        static string Sort(MapPoint p)
        {
            if (p.kind=="landmark") return "Landmark";
            if (p.kind=="bus_stop") return "Bus stop";
            string s = (string.IsNullOrEmpty(p.sub) || p.sub=="yes" ? p.kind : p.sub).Replace('_',' ');
            if (s.Length<2) return "Place";
            return s=="fuel" ? "Petrol pump" : s=="place of worship" ? "Place of worship" : s=="childcare" ? "Anganwadi or childcare" : char.ToUpperInvariant(s[0])+s.Substring(1);
        }

        /// Lower case, letters and digits only, and the spellings that change from board to board made alike.
        public static string Plain(string s)
        {
            var b = new System.Text.StringBuilder(s.Length);
            bool gap = false;
            foreach (char c in s.ToLowerInvariant())
            {
                if (c is '\'' or '’') continue; // Ann's, Anns
                if (!char.IsLetterOrDigit(c)) { gap = b.Length>0; continue; }
                if (gap) b.Append(' ');
                gap = false;
                b.Append(c);
            }
            return b.ToString();
        }

        /// The best matches first: names that start with the words, then any word that does, then anything that holds them. Near before far.
        public void Search(string text,Vector3 near,List<Found> result,int most)
        {
            result.Clear();
            string want = Plain(text);
            if (want.Length==0) return;
            var scored = new List<(float score,Found found)>();
            foreach (var f in all)
            {
                int at = f.key.IndexOf(want,StringComparison.Ordinal);
                float score = at==0 ? 0 : at>0 && f.key[at-1]==' ' ? f.rank==0 ? 2 : 10 : at>0 && want.Length>2 ? 20 : -1;
                if (score<0 && want.Length>4 && Close(f.key,want)) score = 30;
                if (score<0) continue;
                if (f.key.Length==want.Length) score -= 5;
                scored.Add((score+f.rank+Vector3.Distance(f.at,near)*.0004f,f));
            }
            scored.Sort((a,b) => a.score.CompareTo(b.score));
            for (int i=0; i<scored.Count && result.Count<most; i++) result.Add(scored[i].found);
        }

        /// One wrong, missing or extra letter is forgiven, compared with the start of the name.
        static bool Close(string key,string want)
        {
            for (int n=want.Length-1; n<=want.Length+1; n++)
                if (n<=key.Length && Differ(key,n,want)<=1) return true;
            return false;
        }
        static int Differ(string a,int n,string b)
        {
            int i = 0, j = 0, wrong = 0;
            while (i<n && j<b.Length)
            {
                if (a[i]==b[j]) { i++; j++; continue; }
                if (++wrong>1) return 2;
                if (n>b.Length) i++; else if (n<b.Length) j++; else { i++; j++; }
            }
            return wrong+(n-i)+(b.Length-j);
        }

        /// Where a route to it ends: for a road, its piece closest to the rider.
        public Lane Lane(Found f,Vector3 near)
        {
            if (f.road==null) return map.Nearest(f.at);
            float best = float.PositiveInfinity;
            Vector3 to = f.at;
            foreach (var e in map.world.edges)
                if (Areas.Road(e.name)==f.name)
                {
                    RoadMath.Sample(e,e.length*.5f,out var mid,out _);
                    float d = (mid-near).sqrMagnitude;
                    if (d<best) { best = d; to = mid; }
                }
            return map.Nearest(to);
        }
    }
}
