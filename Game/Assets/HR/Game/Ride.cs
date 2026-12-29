using System.Linq;
using System.Threading.Tasks;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public enum ScreenMode { Start, Playing, Paused, Finished, Failed }

    public sealed class Ride : MonoBehaviour, IGameSystem
    {
        public int Order => 100;
        public static Ride Main;
        public ScreenMode screen;
        // Compatibility for the old screens while the free-roam UI lands.
        public bool rush => false;
        public int score => 0;
        public int combo => 0;
        public int goal => 0;
        public int collisions => 0;
        public int reds => 0;
        public float remaining => 0;

        public bool wrong, automation;
        public float distance;
        public Vector3 destination;
        public Navigation nav;
        Vector3 previous;
        float nextCheck, nextRoute;
        int resets;
        Hour hour;
        Lane lane, target;
        /// The area people would name, where the road leads, and the smaller detail: a known building, the colony or the road.
        public string area = "", towards = "", location = "", targetName;
        public bool guiding, browsing;
        /// Seconds since midnight on the clock of this ride.
        public float clock = Directions.Evening;
        /// Everything ridden since the start.
        public float ridden;
        /// Counted up when it happens, so the screen can say so.
        public int reroutes, arrivals;
        public float SecondsLeft => guiding ? routeSeconds : 0;
        float routeSeconds;
        float lastDistance;
        int cursor, missesRoute;
        float cursorAt, pace, estimate;
        Task<Navigation> pending;

        void Use(Navigation result)
        {
            nav = result;
            pending = null;
            guiding = true;
            distance = lastDistance = nav.distance;
            routeSeconds = estimate = nav.Seconds(rider.auto);
            cursor = missesRoute = 0;
            cursorAt = -nav.begin;
            nextRoute = Time.time+.75f;
        }

        public bool Navigate(Lane finish,string label)
        {
            var candidate = Plan(finish);
            if (candidate==null) return false;
            Use(candidate);
            target = finish;
            targetName = label;
            finish.Pose(out destination,out _);
            return true;
        }

        /// The route from where the rider is, without riding it yet.
        public Navigation Plan(Lane finish)
        {
            var plan = new Navigation(map.world);
            var from = screen==ScreenMode.Start ? map.starts[map.selected] : map.Facing(rider.transform.position,rider.transform.forward);
            return plan.Guide(from,finish) ? plan : null;
        }

        public void Clear()
        {
            pending = null;
            guiding = false;
            nav.points.Clear();
            nav.route.Clear();
            nav.steps.Clear();
            distance = 0;
        }

        public void Browse(bool on)
        {
            browsing = on;
            Show(screen);
        }

        /// Behind the main menu the vehicle stands at the kerb of the chosen start and the traffic goes past.
        public void Park()
        {
            var spot = map.starts[map.selected];
            spot.Pose(out var p,out var d);
            RoadMath.Sample(spot.edge,spot.forward ? spot.s : spot.edge.length-spot.s,out var middle,out _);
            float edge = spot.edge.width*.5f-rider.model.half.x-.35f;
            rider.Warp(middle-RoadMath.Right(d)*edge,Quaternion.LookRotation(d));
            Traffic.Main.Restart();
        }

        public static bool Crossed(Vector3 before,Vector3 now,SignalHead h,RoadEdge e)
        {
            float a = Vector3.Dot(before-h.pos,h.facing), b = Vector3.Dot(now-h.pos,h.facing);
            if (a<=0 || b>0) return false;
            float side = Vector3.Dot(Vector3.Lerp(before,now,a/(a-b))-h.pos,RoadMath.Right(-h.facing))-.55f;
            return side>=0 && side<=(e.oneway ? e.width : e.width*.5f);
        }
        Streets map;
        Rider rider;

        public void Begin(WorldData w)
        {
            Main = this;
            map = Streets.Map;
            rider = Rider.Main;
            nav = new Navigation(w);
            automation = Streets.Arg("-autoplay")!=null || Streets.Arg("-shots")!=null || Streets.Arg("-perf")!=null || Streets.Arg("-checks")!=null || Streets.Arg("-photo")!=null;
            if (Streets.Arg("-menu")!=null) Show(ScreenMode.Start);
            else if (automation || Streets.Arg("-map")!=null || Streets.Arg("-destination")!=null || Streets.Arg("-keys")!=null || Streets.Arg("-start")!=null || Streets.Arg("-rush")!=null) StartRide();
            else Show(ScreenMode.Start);
        }

        public void Show(ScreenMode mode)
        {
            if (mode==ScreenMode.Start && screen!=ScreenMode.Start || mode==ScreenMode.Start && !parked) { parked = true; rider.controlled = false; RiderView.Cinematic = browsing = false; Clear(); Park(); }
            else if (mode!=ScreenMode.Start) parked = false;
            screen = mode;
            Time.timeScale = !browsing && (mode==ScreenMode.Playing || mode==ScreenMode.Start) ? 1 : 0;
        }

        bool parked;
        void SetClock()
        {
            hour = Hub.Hour;
            clock = hour switch { Hour.Morning => 8*3600, Hour.Sunset => 18.5f*3600, Hour.Night => 21*3600, _ => Directions.Evening };
        }

        void LateUpdate()
        {
            Settings.KeepAir();
            if (hour!=Hub.Hour) SetClock();
        }

        public void StartRide(bool busy=false)
        {
            if (busy) Settings.Set(Setting.Crowd,2);
            rider.Warp(Hub.StartPosition,Hub.StartRotation);
            Traffic.Main.Restart();
            previous = Hub.StartPosition;
            Clear();
            SetClock();
            ridden = pace = nextCheck = nextRoute = 0;
            resets = rider.resets;
            wrong = browsing = false;
            lane = map.starts[map.selected];
            string requested = Streets.Arg("-destination");
            if (!string.IsNullOrEmpty(requested))
            {
                bool found = false;
                var pair = requested.Split(',');
                if (pair.Length==2 && float.TryParse(pair[0],out float gx) && float.TryParse(pair[1],out float gz))
                    found = Navigate(map.Nearest(new Vector3(gx,0,gz)),map.Neighbourhood(new Vector3(gx,0,gz)));
                for (int i=0; i<map.names.Length && !found; i++)
                    if (string.Equals(requested,map.names[i],System.StringComparison.OrdinalIgnoreCase))
                        found = Navigate(map.starts[i],map.names[i]);
                foreach (var place in map.areas.all)
                    if (!found && string.Equals(requested,place.name,System.StringComparison.OrdinalIgnoreCase))
                        found = Navigate(map.Nearest(place.at),place.name);
                foreach (var point in map.places.Concat(map.landmarks))
                    if (!found && string.Equals(requested,point.name,System.StringComparison.OrdinalIgnoreCase))
                        found = Navigate(map.Nearest(new Vector3(point.x,0,point.z)),point.name);
                Debug.Log($"HR CHECK destination {requested} {(found ? "PASS" : "FAIL")} {distance:F0} m");
            }
            Show(ScreenMode.Playing);
        }

        // Match nearby legs in order. Crossing a road we'll use later must
        // not skip half the journey. A normal turn gets time to clear the box.
        void Track(Vector3 p)
        {
            var from = map.Facing(p,rider.transform.forward);
            float offset = cursorAt;
            missesRoute++;
            for (int i=cursor; i<nav.route.Count && (i==cursor || offset<=lastDistance-distance+65); i++)
            {
                var l = nav.route[i];
                if (from.edge==l.edge && from.forward==l.forward)
                {
                    from.Pose(out var at,out _);
                    if (RoadSurface.Squared(p,at)>(l.edge.width+4)*(l.edge.width+4)) break;
                    cursor = i;
                    cursorAt = offset;
                    distance = Mathf.Max(0,lastDistance-offset-from.s);
                    missesRoute = 0;
                    pending = null;
                    break;
                }
                offset += l.edge.length;
            }
            float done = Mathf.Max(0,lastDistance-distance);
            nav.Advance(done);
            estimate = Directions.Remaining(map.world,nav.route,nav.begin,lastDistance,rider.auto,done,pace);
            if (rider.controlled || missesRoute<3 || Time.time<nextRoute) return;
            pending ??= Recalculate(map.world,from,target);
        }

        static Task<Navigation> Recalculate(WorldData world,Lane from,Lane goal)
        {
            return Task.Run(() =>
            {
                var candidate = new Navigation(world);
                return candidate.Route(from,goal) ? candidate : null;
            });
        }

        void Replanned()
        {
            if (pending==null || !pending.IsCompleted) return;
            var task = pending;
            pending = null;
            nextRoute = Time.time+1;
            if (task.IsFaulted) { Debug.LogException(task.Exception); return; }
            var result = task.Result;
            if (result==null || missesRoute<3) return;
            var from = map.Facing(rider.transform.position,rider.transform.forward);
            if (from.edge!=result.route[0].edge || from.forward!=result.route[0].forward) return;
            result.Describe();
            Use(result);
            reroutes++;
            Debug.Log($"HR NEW ROUTE {distance:F0} m");
        }

        internal void Arrive()
        {
            arrivals++;
            Debug.Log($"HR ARRIVED {targetName}");
            Clear();
        }

        void Update()
        {
            if (Photo.On || browsing || screen!=ScreenMode.Playing || Signals.ReplayTime>=0 || !Hub.WorldReady()) return;
            float dt = Time.deltaTime;
            clock += dt;
            Vector3 p = rider.transform.position;
            if (resets!=rider.resets)
            {
                previous = p;
                resets = rider.resets;
            }
            if (Time.time>=nextCheck)
            {
                lane = map.Under(p,rider.transform.forward);
                nextCheck = Time.time+.25f;
                string street = Streets.Street(map.world,lane.edge), colony = map.Neighbourhood(p), near = Areas.Landmark(p,110);
                area = map.areas.Name(p);
                towards = map.areas.Towards(lane);
                if (area.Length==0) area = colony.Length>0 ? colony : street;
                location = Areas.Suchitra(p) ? "Suchitra Junction" : near.Length>0 ? "Near "+near : colony.Length>0 && !Areas.Same(colony,area) ? colony : street;
                lane.Pose(out _,out var dir);
                bool was = wrong;
                wrong = Vector3.Dot(dir,rider.transform.forward)<-.45f && Hub.PlayerSpeed>2;
                if (wrong && !was) Debug.Log($"HR WRONG SIDE at {p:F0} on {lane.edge.index} {location}");
                if (guiding) Track(p);
            }
            float travel = Mathf.Sqrt(RoadSurface.Squared(p,previous));
            previous = p;
            ridden += travel;
            if (guiding)
            {
                Replanned();
                if (Hub.PlayerSpeed>1) pace = Mathf.Lerp(pace,Hub.PlayerSpeed,1-Mathf.Exp(-dt*.35f));
                routeSeconds = Mathf.Lerp(routeSeconds,estimate,1-Mathf.Exp(-dt*1.35f));
                if (missesRoute==0) distance = Mathf.Max(0,distance+(wrong ? travel : -travel));
            }
            if (guiding && !rider.controlled && distance<35 && missesRoute==0 && !wrong && Arrived(p,rider.transform.forward,destination,target)) Arrive();
        }

        /// There, or beside it on a road that runs the same way: from the main road a place on the service road is reached too, from across the divider it is not.
        public static bool Arrived(Vector3 at,Vector3 heading,Vector3 destination,Lane target)
        {
            float d = (destination-at).sqrMagnitude;
            if (d<144) return true;
            if (d>35*35 || target.edge==null) return false;
            target.Pose(out _,out var way);
            return Vector3.Dot(way,heading)>.8f;
        }

        internal void CheckFreeRoam()
        {
            bool requested = !string.IsNullOrEmpty(Streets.Arg("-destination"));
            bool ok = screen==ScreenMode.Playing && (requested || !guiding && nav.steps.Count==0 && nav.points.Count==0)
                && (Streets.Arg("-rush")==null || Hub.Crowd==2);
            if (!requested)
            {
                ok &= Navigate(map.starts[(map.selected+1)%map.starts.Length],"Check");
                Clear();
                ok &= !guiding && nav.route.Count==0 && distance==0 && screen==ScreenMode.Playing;
            }
            Debug.Log($"HR CHECK free roam {(ok ? "PASS" : "FAIL")} crowd {Hub.Crowd} hour {Hub.Hour} monsoon {Hub.Monsoon}");
        }

        public float UntilTurn => Mathf.Max(0,nav.turnDistance+distance-lastDistance);
        void OnDestroy() => Time.timeScale = 1;
    }
}
