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
        public bool rush, wrong, automation;
        public int score, combo, goal, collisions, reds;
        public float remaining, metres, distance;
        public Vector3 destination;
        public Navigation nav;
        Vector3 previous;
        float nextCheck, wrongTime, lastCombo, lastRed, clean, nextRoute;
        int crashes, misses, resets;
        Lane lane, target;
        /// The area people would name, where the road leads, and the smaller detail: a known building, the colony or the road.
        public string area = "", towards = "", location = "", targetName;
        public bool guiding, browsing;
        /// Seconds since midnight on the clock of this ride.
        public float clock = Directions.Evening;
        /// Everything ridden since the start, either way of play.
        public float ridden;
        /// Counted up when it happens, so the screen can say so.
        public int reroutes, arrivals;
        public float SecondsLeft => guiding ? routeSeconds : 0;
        float routeSeconds;
        Vector3 previousNose;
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
            if (rush) return;
            pending = null;
            guiding = false;
            nav.points.Clear();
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
            automation = Streets.Arg("-autoplay")!=null || Streets.Arg("-shots")!=null || Streets.Arg("-perf")!=null;
            if (Streets.Arg("-menu")!=null) Show(ScreenMode.Start);
            else if (automation || Streets.Arg("-map")!=null || Streets.Arg("-destination")!=null || Streets.Arg("-keys")!=null || Streets.Arg("-start")!=null) StartRide(Streets.Arg("-rush")!=null);
            else Show(ScreenMode.Start);
        }

        public void Show(ScreenMode mode)
        {
            if (mode==ScreenMode.Start && screen!=ScreenMode.Start || mode==ScreenMode.Start && !parked) { parked = true; rider.controlled = false; RiderView.Cinematic = guiding = browsing = false; nav.points.Clear(); Park(); }
            else if (mode!=ScreenMode.Start) parked = false;
            screen = mode;
            Time.timeScale = !browsing && (mode==ScreenMode.Playing || mode==ScreenMode.Start) ? 1 : 0;
        }

        bool parked;
        public void StartRide(bool timed)
        {
            rush = timed;
            rider.Warp(Hub.StartPosition,Hub.StartRotation);
            Traffic.Main.Restart();
            previous = Hub.StartPosition;
            previousNose = previous+rider.transform.forward*rider.model.half.z;
            guiding = browsing = false;
            clock = Directions.Evening;
            ridden = 0;
            crashes = rider.crashes;
            resets = rider.resets;
            misses = Traffic.Main.nearMisses;
            score = combo = collisions = reds = 0;
            wrong = false;
            metres = distance = wrongTime = clean = nextCheck = nextRoute = 0;
            lastRed = -10;
            lane = map.starts[map.selected];
            nav.points.Clear();
            if (timed)
            {
                for (int i=1; i<map.starts.Length; i++)
                {
                    goal = (map.selected+i)%map.starts.Length;
                    if (nav.Guide(lane,map.starts[goal])) break;
                }
                map.starts[goal].Pose(out destination,out _);
                target = map.starts[goal];
                targetName = map.names[goal];
                guiding = true;
                distance = lastDistance = nav.distance;
                routeSeconds = nav.Seconds(rider.auto);
                remaining = 40+distance/10;
            }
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
                if (found && rush) remaining = 40+distance/10;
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
            if (browsing || screen!=ScreenMode.Playing || Signals.ReplayTime>=0 || !Hub.WorldReady()) return;
            float dt = Time.deltaTime;
            clock += dt;
            Vector3 p = rider.transform.position;
            Vector3 nose = p+rider.transform.forward*rider.model.half.z;
            if (resets!=rider.resets)
            {
                previous = p;
                previousNose = nose;
                resets = rider.resets;
                if (rush) Penalize(75);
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
            if (!rush)
            {
                if (guiding && !rider.controlled && distance<35 && missesRoute==0 && !wrong && Arrived(p,rider.transform.forward,destination,target)) Arrive();
                return;
            }
            if (travel>0 && Time.time-lastRed>1)
            {
                foreach (var h in Hub.Signals)
                {
                    if ((p-h.pos).sqrMagnitude>900 || !Crossed(previousNose,nose,h,map.world.edges[h.edge])
                        || Hub.SignalState(h.node,h.edge)!=HR.Core.Light.Red) continue;
                    Red();
                    lastRed = Time.time;
                    break;
                }
            }
            previousNose = nose;
            remaining -= dt;
            if (Hub.PlayerSpeed<0) travel = 0;
            Award(travel,dt,p);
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

        void Red() { reds++; Penalize(150); }

        void Award(float travel,float dt,Vector3 p)
        {
            if (wrong)
            {
                wrongTime += dt;
                if (wrongTime>=1) { Penalize(35); wrongTime = 0; }
            }
            else
            {
                wrongTime = 0;
                score += (int)(metres+travel)-(int)metres;
                metres += travel;
                clean += travel;
                if (clean>=100) { clean -= 100; score += 35; }
            }
            if (Time.time-lastCombo>4) combo = 0;
            if (misses!=Traffic.Main.nearMisses)
            {
                misses = Traffic.Main.nearMisses;
                if (!wrong) { combo = Mathf.Min(5,combo+1); score += combo*25; lastCombo = Time.time; }
            }
            if (crashes!=rider.crashes) { crashes = rider.crashes; collisions++; Penalize(200); }
            if (remaining<=0) Show(ScreenMode.Failed);
            else if ((destination-p).sqrMagnitude<144)
            {
                score += Mathf.CeilToInt(remaining*5);
                Show(ScreenMode.Finished);
            }
        }

        internal void CheckScoring()
        {
            var saved = destination;
            float clock = remaining;
            remaining = 10;
            destination = Vector3.forward*100;
            Red();
            wrong = true;
            Award(0,1,Vector3.zero);
            wrong = false;
            Traffic.Main.nearMisses++;
            Award(0,0,Vector3.zero);
            bool ok = score==-160 && combo==1 && reds==1;
            rider.crashes++;
            Award(0,0,destination);
            ok &= score==-310 && collisions==1 && combo==0 && screen==ScreenMode.Finished;
            Debug.Log($"HR CHECK scoring {(ok ? "PASS" : "FAIL")} score {score}");
            score = reds = collisions = 0;
            misses = --Traffic.Main.nearMisses;
            crashes = --rider.crashes;
            destination = saved;
            remaining = clock;
            Show(ScreenMode.Playing);
        }

        public float UntilTurn => Mathf.Max(0,nav.turnDistance+distance-lastDistance);
        void Penalize(int amount) { score -= amount; clean = combo = 0; }
        void OnDestroy() => Time.timeScale = 1;
    }
}
