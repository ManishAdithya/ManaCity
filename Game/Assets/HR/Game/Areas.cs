using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// The names people here use: which area a place belongs to, where a road leads and which known building stands near.
    /// The list is StreamingAssets/World/areas.txt. Nothing is said that the list or the map does not have.
    public sealed class Areas
    {
        public sealed class Area { public string name; public Vector3 at; public float reach; public bool main; }
        public readonly List<Area> all = new();
        readonly WorldData world;
        readonly Dictionary<int,string> led = new();

        public Areas(WorldData data,string text)
        {
            world = data;
            foreach (var line in text.Split('\n'))
            {
                var p = line.Split('|');
                if (line.StartsWith("#") || p.Length<5) continue;
                float N(int i) => float.Parse(p[i],CultureInfo.InvariantCulture);
                all.Add(new Area { name=p[0].Trim(), at=new Vector3(N(1),0,N(2)), reach=N(3), main=p[4].Trim()=="main" });
            }
        }
        /// A road's name from the map, written the way a sign would write it: "colony main rd" is Colony Main Road. The name itself stays the map's.
        public static string Road(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            if (written.TryGetValue(name,out string done)) return done;
            var words = new List<string>();
            foreach (string word in name.Split(' ',System.StringSplitOptions.RemoveEmptyEntries))
            {
                string w = word.ToLowerInvariant().TrimEnd('.');
                if (w is "rd") words.Add("Road");
                else if (w is "st") words.Add("Street");
                else if (w is "no" or "no:") { if (words.Count==0 || words[^1]!="Number") words.Add("Number"); }
                else if (w is "to" && words.Count>0) words.Add("to");
                else if (w is "umcc" or "idpl" or "hmt" or "cdm") words.Add(w.ToUpperInvariant());
                else if (w is "slum") continue;
                else if (word.Length>3 && word==word.ToUpperInvariant() && name==name.ToUpperInvariant()) words.Add(word[0]+w.Substring(1));
                else words.Add(char.ToUpperInvariant(word[0])+word.Substring(1));
            }
            return written[name] = string.Join(" ",words);
        }
        static readonly Dictionary<string,string> written = new();

        public static Areas Read(WorldData world)
        {
            string file = Path.Combine(WorldData.Root,"areas.txt");
            return new Areas(world,File.Exists(file) ? File.ReadAllText(file) : "");
        }

        /// The area at p, judged by how deep inside its reach the point lies. Far from all of them there is none.
        public Area At(Vector3 p)
        {
            Area best = null;
            float least = 900;
            foreach (var a in all)
            {
                float d = Vector3.Distance(a.at,p)-a.reach;
                if (d<least) { least = d; best = a; }
            }
            return best;
        }
        public string Name(Vector3 p)
        {
            var a = At(p);
            return a==null ? "" : Vector3.Distance(a.at,p)>a.reach+450 ? "Near "+a.name : a.name;
        }

        /// Follows the road straight on until it comes into another area people steer by. Empty when it ends or turns off before that.
        public string Towards(Lane lane)
        {
            int key = lane.edge.index*2+(lane.forward ? 1 : 0);
            if (led.TryGetValue(key,out string known)) return known;
            lane.Pose(out var from,out _);
            string here = Bare(Name(from)), found = "";
            float gone = lane.edge.length;
            var seen = new HashSet<int> { lane.edge.index };
            for (int i=0; i<400 && gone<7500; i++)
            {
                var node = world.nodes[lane.Exit];
                var at = At(node.Pos);
                if (at!=null && at.main && at.name!=here && Vector3.Distance(at.at,node.Pos)<at.reach) { found = at.name; break; }
                Vector3 ahead = -RoadMath.DirectionFrom(lane.edge,!lane.forward);
                Lane next = default;
                float best = 48;
                foreach (int id in node.edges)
                {
                    var e = world.edges[id];
                    bool f = e.a==lane.Exit;
                    if (seen.Contains(id) || !f && e.oneway) continue;
                    float angle = Vector3.Angle(ahead,RoadMath.DirectionFrom(e,f));
                    // the same road goes on before a side road that happens to be a little straighter
                    if (e.name!=lane.edge.name || string.IsNullOrEmpty(e.name)) angle += 14;
                    if (e.cls!=lane.edge.cls) angle += 10;
                    if (lane.edge.Major && !e.Major) angle += 25;
                    if (angle<best) { best = angle; next = new Lane { edge=e, forward=f }; }
                }
                if (next.edge==null) break;
                lane = next;
                seen.Add(lane.edge.index);
                gone += lane.edge.length;
            }
            return led[key] = found;
        }
        /// The same name in another spelling: Qutubullapur and Quthbullapur, PET Bashirabad and Pet Basheerabad.
        public static bool Same(string a,string b) => Sound(a)==Sound(b);
        static string Sound(string s)
        {
            var b = new System.Text.StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant())
                if (char.IsLetterOrDigit(c) && "aeiouhy".IndexOf(c)<0 && (b.Length==0 || b[^1]!=c)) b.Append(c);
            return b.ToString();
        }
        static string Bare(string name) => name.StartsWith("Near ") ? name.Substring(5) : name;

        /// A building placed from street photographs, or empty.
        public static string Landmark(Vector3 p,float within)
        {
            float best = within*within;
            string name = "";
            foreach (var l in HR.Core.Landmark.All)
            {
                float d = (l.x-p.x)*(l.x-p.x)+(l.z-p.z)*(l.z-p.z);
                if (d<best) { best = d; name = l.name; }
            }
            float college = new Vector2(p.x-844,p.z-436).magnitude;
            return college<within && college*college<best ? "Loyola College" : name;
        }

        /// The crossing everybody knows by name. Its arms are spread over a hundred metres.
        public static bool Suchitra(Vector3 p) => p.x*p.x+p.z*p.z<110*110;
    }
}
