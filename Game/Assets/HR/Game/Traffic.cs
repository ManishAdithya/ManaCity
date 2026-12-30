using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    [DefaultExecutionOrder(10)]
    public sealed class Traffic : MonoBehaviour, IGameSystem
    {
        public int Order => -700;
        public static Traffic Main;
        public float horn, density;
        internal int activeCount, within60;
        readonly System.Random random = new(449);
        readonly HashSet<RoadEdge> nearby = new(2048);
        readonly List<RoadEdge> roads = new(4096), corridor = new(2048);
        public const int MaxFleet = 160;
        const int RushFleet = 184;
        Agent[] fleet = new Agent[RushFleet];
        int crowd = -1;
        Vector3 centre, rider, heading, riderHalf;
        int capacity, cursor, crossings, violations, over30, over60, recycled, visible, overlaps;
        int ticks, duration, cycles, resolved, scan, total30, total60;
        int filters, kerbFilters, passes, busStops, autoStops, yields;
        long elapsedTicks, allocated;
        float longest, movingMetres;
        double metres;
        bool monitor, trace, parked;
        enum Stop { None, Red, Yield, Leader, Footprint, NoExit, Rider, Pickup, Reaction, Exit, Pedestrian }
        Agent obstacle;
        // 16 cells span more than the fleet diameter, so wrapping never aliases a neighbour.
        readonly Agent[] grid = new Agent[256], neighbours = new Agent[RushFleet];
        internal readonly List<Lane> stops = new();
        readonly Dictionary<(int,bool),List<float>> pickupPoints = new();
        readonly System.Random services = new(733);
        bool[] circle;
        int count;
        static int Tile(float x) => Mathf.FloorToInt(x/36);
        static int Cell(int x,int z) => (x&15) | ((z&15)<<4);
        void Index(Agent a)
        {
            int cell = Cell(Tile(a.p.x),Tile(a.p.z));
            a.link = grid[cell];
            grid[cell] = a;
        }
        void Around(Vector3 p)
        {
            count = 0;
            int cx = Tile(p.x), cz = Tile(p.z);
            for (int x=cx-1; x<=cx+1; x++)
            for (int z=cz-1; z<=cz+1; z++)
                for (var a=grid[Cell(x,z)]; a!=null; a=a.link)
                    if (a.active && RoadSurface.Squared(p,a.p)<=36*36 && RoadSurface.Connected(p,a.p)) neighbours[count++] = a;
        }
        struct Snapshot
        {
            public bool active;
            public Vector3 position, direction;
            public float speed, yaw, lean, steering;
            public bool braking;
            public Snapshot(Agent a)
            {
                active = a.active;
                position = a.p;
                direction = a.d;
                speed = a.reversing ? -a.speed : a.speed;
                yaw = a.yaw;
                lean = a.lean;
                steering = a.steering;
                braking = a.braking;
            }
        }
        Snapshot[] tape;
        bool showingReplay;

        internal void AllocateTape(int frames)
        {
            tape = new Snapshot[frames*fleet.Length];
            Walkers.Main.AllocateTape(frames);
        }

        internal void Record(int frame)
        {
            long start = Cost.Start();
            Walkers.Main.Record(frame);
            for (int i=0; i<fleet.Length; i++)
            {
                var a = fleet[i];
                tape[frame*fleet.Length+i] = new Snapshot(a);
            }
            Cost.Stop("street",start);
        }

        internal void Playback(int frame)
        {
            showingReplay = frame>=0;
            Walkers.Main.Playback(frame);
            for (int i=0; i<fleet.Length; i++)
            {
                var a = fleet[i];
                Snapshot shot = showingReplay ? tape[frame*fleet.Length+i] :
                    new Snapshot(a);
                if (a.body.gameObject.activeSelf!=shot.active) a.body.gameObject.SetActive(shot.active);
                if (!shot.active) continue;
                a.snap |= RoadSurface.Squared(a.body.position,shot.position)>9;
                a.body.position = shot.position;
                a.body.rotation = Quaternion.LookRotation(shot.direction);
                a.model.root.localRotation = Quaternion.Euler(0,shot.yaw,shot.lean);
                a.model.Animate(shot.speed,shot.steering,shot.braking,Time.fixedDeltaTime);
            }
        }
        float hornDelay;

        sealed class Agent
        {
            public Rigidbody body;
            public RoadSurface surface;
            public bool snap;
            public Agent link, blocker;
            public int id, visit, arrival;
            public float shunt, escapeSide, gear;
            public float steerHold, steerSide, steerRate, lateralSpeed;
            public float priority, adjust, arrivalOffset, queued, backed;
            public bool committed;
            public Lane after;
            public bool[] routes;
            public bool cycle, reporting;
            public Stop reason;
            public float standing, delay;
            public Vector3 jamAt;
            public Vector3 jamFrom;
            public float jam; // seconds spent on the same three metres of a junction
            public bool squeezing;
            public Vector3 previous, facing;
            public float priorSpeed, lateralRun, lastMove, unexplained;
            public int lastSide;
            public float swung, swingAge; // heading since its last reversal, and how long ago that was
            public float back, lastYaw;
            public float pickup, dwell, pause, reaction, stalled, animationTime, passSpeed;
            public float headway, passing, steering, lean, yaw, travel, acceleration, cornerSpeed;
            public bool braking;
            public bool held, reversing, departing;
            public Vehicle model;
            public int type;
            public bool active, turning, changeOffscreen;
            public Lane path, next;
            public float speed, pace, sway, offset, filter, change, wait, u, arc;
            public Vector3 p, d, a, b, c, end;
            public Vector3 Half => model.half;
            public bool Small => type == 1 || type == 2;
        }

        // Keep the same mix in the shorter residential pool. Vehicle supplies both
        // box and small goods bodies for type 7 and both local bus bodies for 6.
        public static int TypeAt(int id) => (id%40) switch {
            0 or 21 => 6, 9 or 28 => 7, 6 or 24 => 5, 12 => 4,
            17 or 31 or 38 => 3, 1 or 5 or 10 or 14 or 18 or 22 or 26 or 30 or 34 or 39 => 0,
            _ => id%2==0 ? 1 : 2
        };

        public static int FleetTarget(bool major,int activity,float signalDistance)
        {
            float junction = Mathf.InverseLerp(175,45,signalDistance);
            return Mathf.Min(MaxFleet,(major ? 100 : 36)+Mathf.Min(24,activity*3)
                +Mathf.RoundToInt(junction*(major ? 40 : 24)));
        }

        internal float Pace(Rigidbody body,Vector3 heading)
        {
            if (body) foreach (var a in fleet)
                if (a.body==body) return Mathf.Max(0,a.speed*Vector3.Dot(a.d,heading));
            return 0;
        }

        public static int Population(int usual,int limit,int level)
            => Mathf.Min(limit,level==0 ? Mathf.Max(1,usual/3) : level==2 ? Mathf.RoundToInt(usual*1.45f) : usual);

        // Density changes retire people and vehicles only outside the picture.
        // Leave room at the frame edge and for the two rear views.
        internal static bool Hidden(Vector3 p,Vector3 rider)
        {
            var camera = Hub.Camera;
            if (!camera) return true;
            if (RoadSurface.Squared(p,rider)<95*95 && !RiderView.Cinematic &&
                Vector3.Dot(p-rider,Hub.Player.forward)<0) return false;
            var screen = camera.WorldToViewportPoint(Relief.Lift(p)+Vector3.up);
            return screen.z< -6 || screen.x<-.15f || screen.x>1.15f || screen.y<-.2f || screen.y>1.2f;
        }

        public void Begin(WorldData w)
        {
            Main = this;
            circle = new bool[w.edges.Length];
            foreach (var edge in w.edges) circle[edge.index] = OnCircle(w,edge);
            string check = Streets.Arg("-checkTraffic");
            monitor = check!=null;
            parked = monitor && Streets.Arg("-parkTraffic")!=null;
            trace = Streets.Arg("-trafficTrace")!=null;
            if (!int.TryParse(check,out duration) || duration<1) duration = 180;
            if (Hub.Off("traffic")) fleet = System.Array.Empty<Agent>();
            var routes = new Dictionary<(float,float,bool),bool[]>();
            var extra = new System.Random(991);
            for (int i=0; i<fleet.Length; i++)
            {
                int type = TypeAt(i);
                var mix = i<MaxFleet ? random : extra;
                var obj = new GameObject(VehicleIds.Traffic[type]) { layer=Layers.Traffic };
                obj.transform.SetParent(transform,false);
                obj.SetActive(false);
                var a = fleet[i] = new Agent { id=i, type=type, surface=new RoadSurface(obj.transform,type,false,out var vehicle), model=vehicle,
                    pace=(type==0 || type>=6 ? .41f : .54f)+(float)mix.NextDouble()*.25f,
                    headway=(type==1 || type==2 ? .6f : .8f)+(float)mix.NextDouble()*.4f };
                var key = (a.Half.x*2,a.Half.z*2,type>=6);
                if (!routes.TryGetValue(key,out a.routes))
                    routes[key] = a.routes = Routes(w,key.Item1,key.Item2,key.Item3);
                a.sway = ((float)mix.NextDouble()*2-1)*(a.Small ? .18f : .08f);
                a.body = obj.AddComponent<Rigidbody>();
                a.body.isKinematic = true;
                a.body.interpolation = RigidbodyInterpolation.Interpolate;
                var box = obj.AddComponent<BoxCollider>();
                box.center = Vector3.up*a.Half.y;
                box.size = a.Half*2;
            }
            foreach (var point in w.points)
                if (point.kind=="bus_stop") MapStop(new Vector3(point.x,0,point.z));
            Refresh(Hub.Player.position);
        }

        void LateUpdate()
        {
            if (Application.isBatchMode || Time.deltaTime==0) return;
            foreach (var a in fleet)
            {
                if (showingReplay ? !a.body.gameObject.activeSelf : !a.active) continue;
                a.body.transform.GetPositionAndRotation(out var p,out var q);
                a.surface.Draw(p,q,Time.deltaTime,a.snap);
                a.snap = false;
            }
        }

        public void Restart()
        {
            System.Array.Clear(grid,0,grid.Length);
            foreach (var a in fleet) if (a.active) Disable(a,true);
            if (parked)
            {
                float best = float.PositiveInfinity;
                Vector3 junction = Hub.StartPosition;
                foreach (var head in Hub.Signals)
                {
                    var node = Streets.Map.world.nodes[head.node];
                    float distance = (node.Pos-Hub.StartPosition).sqrMagnitude;
                    if (node.edges.Count<3 || distance>=best) continue;
                    best = distance;
                    junction = node.Pos;
                }
                Rider.Main.Warp(junction,Hub.StartRotation);
                Rider.Main.controlled = true;
                Debug.Log($"HR CHECK parked rider at {junction}");
            }
            Refresh(Hub.Player.position);
            rider = centre;
            heading = Hub.Player.forward;
            riderHalf = Rider.Main.model.half;
            for (int i=0; i<capacity; i++) Spawn(fleet[i],true);
        }

        void Refresh(Vector3 p)
        {
            centre = p;
            Streets.Map.Nearby(p,240,nearby);
            // Local shops and bus stops attract traffic. Residential stretches have a smaller fleet.
            int activity = 0;
            foreach (var place in Streets.Map.world.places)
                if ((new Vector3(place.x,0,place.z)-p).sqrMagnitude<150*150 && ++activity==8) break;
            float signal = float.PositiveInfinity;
            foreach (var h in Hub.Signals) signal = Mathf.Min(signal,(h.pos-p).sqrMagnitude);
            int prior = capacity;
            capacity = Population(FleetTarget(Streets.Map.Nearest(p).edge.Major,activity,Mathf.Sqrt(signal)),fleet.Length,Hub.Crowd);
            if (crowd>=0 && crowd!=Hub.Crowd)
                for (int i=Mathf.Min(prior,capacity); i<Mathf.Max(prior,capacity); i++)
                    fleet[i].changeOffscreen = true;
            crowd = Hub.Crowd;
            roads.Clear();
            corridor.Clear();
            Vector3 along = Hub.Player.forward, across = Hub.Player.right;
            foreach (var e in nearby)
            {
                if (e.length-e.trimA-e.trimB < 6) continue;
                if (e.Major) foreach (var v in e.line)
                    if (Mathf.Abs(Vector3.Dot(v-p,across))<38 && Mathf.Abs(Vector3.Dot(v-p,along))<235)
                    {
                        for (int i=0; i<Mathf.CeilToInt(e.length*e.lanes/60); i++) corridor.Add(e);
                        break;
                    }
                RoadMath.Sample(e,e.length*.5f,out var mid,out _);
                float near = Mathf.Max(0,Mathf.Sqrt(RoadSurface.Squared(mid,p))-e.length*.5f);
                int weight = e.Major ? Mathf.CeilToInt((near<70 ? 9 : 3)*Mathf.Clamp(e.length/60,.5f,4)) : 1;
                for (int i=0; i<weight; i++) roads.Add(e);
            }
        }

        /// Where the vehicles are, for automated runs.
        public string Census()
        {
            int on=0, trunk=0, ahead=0, still=0, close=0;
            foreach (var a in fleet)
            {
                if (!a.active) continue;
                on++;
                if (a.path.edge.cls=="trunk") trunk++;
                if (a.speed<.2f) still++;
                float f = Vector3.Dot(a.p-rider,heading), s = Mathf.Abs(Vector3.Dot(a.p-rider,Hub.Player.right));
                if (s<9 && f>0 && f<120) ahead++;
                if ((a.p-rider).sqrMagnitude<3600) close++;
            }
            return $"vehicles {on} trunk {trunk} still {still} ahead120 {ahead} within60 {close} roads {roads.Count}";
        }

        void Disable(Agent a,bool reset=false)
        {
            if (monitor && !reset && !OutOfView(a.p-rider,heading) && (!a.changeOffscreen || !Hidden(a.p,rider))) visible++;
            a.changeOffscreen = false;
            a.active = false;
            a.body.gameObject.SetActive(false);
        }

        // Meter arrivals upstream of a queue. A stationary rider shouldn't
        // eventually pull the entire neighbourhood fleet onto two approaches.
        bool BackedUp(Vector3 pos,Vector3 dir,int lanes)
        {
            int room = lanes*3+1; // about what one green lets through
            Vector3 right = RoadMath.Right(dir);
            foreach (var b in fleet)
            {
                if (!b.active || b.speed>1 || Vector3.Dot(b.d,dir)<.85f) continue;
                if (!RoadSurface.Connected(b.p,pos)) continue;
                Vector3 rel = b.p-pos;
                float ahead = Vector3.Dot(rel,dir);
                if (ahead>0 && ahead<185 && Mathf.Abs(Vector3.Dot(rel,right))<10 && --room<=0) return true;
            }
            return false;
        }

        void Spawn(Agent a,bool initial)
        {
            for (int trial=0; trial<12 && roads.Count>0; trial++)
            {
                Lane l = default;
                // Start one local service on its approach to the nearest mapped stop.
                if (initial && a.type==6 && a.id==0 && trial==0)
                {
                    float nearest = 155*155;
                    foreach (var stop in stops)
                    {
                        stop.Pose(out var at,out _);
                        float distance = (at-rider).sqrMagnitude;
                        if (distance>=nearest || stop.s-stop.Start<a.Half.z+11 || !HasWayOut(stop,a)) continue;
                        nearest = distance;
                        l = stop;
                        l.s = Mathf.Max(l.Start+a.Half.z+1,stop.s-20);
                    }
                }
                if (l.edge==null)
                {
                    var road = corridor.Count>0 && random.Next(100)<70 ? corridor[random.Next(corridor.Count)] : roads[random.Next(roads.Count)];
                    if (a.type>=6 && (!road.Major || road.length<14)) continue;
                    l = new Lane { edge=road, forward=road.oneway || random.Next(2)==0, lane=a.type==6 ? 0 : random.Next(road.lanes) };
                    if (!HasWayOut(l,a)) continue;
                    l.s = Mathf.Lerp(l.Start,l.Stop,(float)random.NextDouble());
                }
                var e = l.edge;
                l.Pose(out var p,out var d);
                float range = RoadSurface.Squared(p,rider);
                if (range>215*215 || range<(initial ? 12*12 : 55*55) ||
                    (!initial && range<145*145 && Vector3.Dot(p-rider,heading)>0)) continue;
                if (initial && trial<4 && range>105*105) continue;
                float front = Vector3.Dot(rider-p,d);
                if (range<24*24 && Hub.PlayerSpeed<.5f && front>0 && front<=l.Stop-l.s &&
                    Mathf.Abs(Vector3.Dot(rider-p,RoadMath.Right(d)))<a.Half.x+riderHalf.x+.6f) continue;
                if (l.Stop-l.s<a.Half.z+1 || l.s-l.Start<a.Half.z) continue;
                if (!initial && (BackedUp(p,d,e.lanes) || a.changeOffscreen && !Hidden(p,rider))) continue;
                Around(p);
                if (!Clear(a,p,d,a.Small ? .85f : 1.35f)) continue;
                a.path = l;
                // Join at a speed the space already visible can support. In particular
                // don't appear at cruising speed one metre behind a standing queue.
                float room = l.Stop-l.s-a.Half.z;
                if (Hub.Signalled(l.Exit,e.index)) room -= 5.3f;
                for (int i=0; i<count; i++)
                {
                    var b = neighbours[i];
                    var diff = b.p-p;
                    float along = Vector3.Dot(diff,d);
                    if (along>0 && Mathf.Abs(Vector3.Dot(diff,RoadMath.Right(d)))<a.Half.x+b.Half.x+.55f)
                        room = Mathf.Min(room,along-b.Half.z-a.Half.z);
                }
                a.speed = Mathf.Min(e.speed*a.pace/4.5f*RainPace(Hub.Rain),Mathf.Sqrt(5*Mathf.Max(0,room-1)));
                a.acceleration = 0;
                a.offset = a.u = a.wait = a.change = 0;
                a.filter = a.sway;
                a.turning = false;
                a.p = p;
                a.d = d;
                a.active = true;
                a.changeOffscreen = false;
                PlanExit(a,Choose(a,a.path));
                a.reaction = a.stalled = a.animationTime = 0;
                a.passing = a.steering = a.lean = a.yaw = a.travel = 0;
                a.model.root.localRotation = Quaternion.identity;
                a.held = a.reversing = false;
                a.blocker = null;
                a.facing = default;
                a.shunt = a.delay = a.standing = a.priority = a.adjust = a.jam = 0;
                a.squeezing = false;
                a.steerHold = a.steerSide = a.steerRate = a.lateralSpeed = 0;
                a.committed = false;
                a.arrival = 0;
                a.queued = 0;
                PlanStop(a);
                Index(a);
                a.snap = true;
                a.body.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));
                a.body.gameObject.SetActive(true);
                return;
            }
        }

        // A long rigid body needs the outside sweep of its front axle as well
        // as its own length. A truck can't reverse direction in an 11 m stub.
        public static bool CanTurnBack(RoadEdge road,float length) => !road.oneway && road.width>=(length>5 ? length*1.55f : length)+.6f
            && road.length-road.trimA-road.trimB>=length*2+5;

        // Prune dead ends backwards, once per body size. One-hop lookahead can
        // strand a car several streets into a chain of progressively narrower roads.
        public static bool[] Routes(WorldData w,float width,float length,bool majorOnly)
        {
            var usable = new bool[2*w.edges.Length];
            var lost = new Queue<int>();
            foreach (var e in w.edges)
            {
                if (e.length<.1f || majorOnly && !e.Major || e.width*(e.oneway ? 1 : .5f)<width+.18f) continue;
                usable[2*e.index] = true;
                usable[2*e.index+1] = !e.oneway;
            }
            void Check(int node)
            {
                var edges = w.nodes[node].edges;
                foreach (int id in edges)
                {
                    var e = w.edges[id];
                    int incoming = 2*id+(e.a==node ? 1 : 0);
                    if (!usable[incoming]) continue;
                    bool exit = false;
                    foreach (int next in edges)
                    {
                        if (next==id && !CanTurnBack(e,length) || !Navigation.Allowed(w,id,node,next)) continue;
                        if (!usable[2*next+(w.edges[next].a==node ? 0 : 1)]) continue;
                        exit = true;
                        break;
                    }
                    if (exit) continue;
                    usable[incoming] = false;
                    lost.Enqueue(e.a==node ? e.b : e.a);
                }
            }
            for (int i=0; i<w.nodes.Length; i++) Check(i);
            while (lost.Count>0) Check(lost.Dequeue());
            return usable;
        }

        static bool HasWayOut(Lane l,Agent a) => a.routes[2*l.edge.index+(l.forward ? 0 : 1)];

        // A mapped roundabout can be several very short links. Follow the
        // named carriageway back to its start, without classifying slip roads.
        public static bool OnCircle(WorldData world,RoadEdge start)
        {
            if (!start.oneway || !start.Major || string.IsNullOrEmpty(start.name)) return false;
            var link = start;
            float length = 0;
            for (int i=0; i<16; i++)
            {
                length += link.length;
                if (length>250) break;
                if (link.b==start.a) return i>=2;
                RoadEdge next = null;
                foreach (int id in world.nodes[link.b].edges)
                {
                    var e = world.edges[id];
                    if (e.a!=link.b || !e.oneway || e.name!=start.name) continue;
                    if (next!=null) return false;
                    next = e;
                }
                if (next==null) break;
                link = next;
            }
            return false;
        }

        Lane Choose(Agent a,Lane l,RoadEdge avoid=null)
        {
            var node = Streets.Map.world.nodes[l.Exit];
            Vector3 dir = -RoadMath.DirectionFrom(l.edge,!l.forward);
            float best = float.NegativeInfinity;
            Lane result = default;
            foreach (int index in node.edges)
            {
                var e = Streets.Map.world.edges[index];
                bool forward = e.a==l.Exit;
                if (e==l.edge || e==avoid || (!forward && e.oneway) ||
                    !Navigation.Allowed(Streets.Map.world,l.edge.index,l.Exit,index)) continue;
                var candidate = new Lane { edge=e, forward=forward, lane=Mathf.Min(l.lane,e.lanes-1) };
                if (!HasWayOut(candidate,a)) continue;
                float score = Vector3.Dot(dir,RoadMath.DirectionFrom(e,forward)) + (float)random.NextDouble()*.95f
                    + (e.Major ? .25f : 0) + (e.cls==l.edge.cls ? .5f : 0);
                // A tangent and matching road class otherwise favour circling
                // indefinitely. The outer lane takes the earlier exits.
                if (circle[l.edge.index] && !circle[index] && e.Major)
                    score += l.lane==0 ? 1.6f : .95f;
                if (score<=best) continue;
                best = score;
                result = candidate;
            }
            if (result.edge==null && avoid==null && CanTurnBack(l.edge,a.Half.z*2) &&
                Navigation.Allowed(Streets.Map.world,l.edge.index,l.Exit,l.edge.index))
                result = new Lane { edge=l.edge, forward=!l.forward };
            result.s = result.edge==null ? 0 : result.Start;
            return result;
        }

        // Separation along the four local axes of two oriented footprints.
        static bool Separated(Vector3 diff,Vector3 axis,Vector3 h,Vector3 d,Vector3 k,float pad)
            => Mathf.Abs(Vector3.Dot(diff,axis)) > h.z+pad+Mathf.Abs(Vector3.Dot(axis,d))*k.z
                +Mathf.Abs(Vector3.Dot(axis,RoadMath.Right(d)))*k.x;

        public static bool Touch(Vector3 diff,Vector3 d,Vector3 h,Vector3 f,Vector3 k,float pad)
        {
            if (diff.sqrMagnitude>196 && h.z+k.z<11 && h.x+k.x<4) return false;
            return !Separated(diff,d,h,f,k,pad) && !Separated(diff,f,k,d,h,pad)
                && !Separated(diff,RoadMath.Right(d),new Vector3(0,0,h.x),f,k,pad)
                && !Separated(diff,RoadMath.Right(f),new Vector3(0,0,k.x),d,h,pad);
        }

        // Continuous separating-axis test. Over the next two seconds each pair
        // of projected intervals overlaps for some span of time. Only their
        // intersection is a conflict, so a car clearing the lane can keep going.
        static bool Slab(float separation,float closing,float size,ref float first,ref float last)
        {
            if (Mathf.Abs(closing)<.001f) return Mathf.Abs(separation)<size;
            float a = (separation-size)/closing, b = (separation+size)/closing;
            first = Mathf.Max(first,Mathf.Min(a,b));
            last = Mathf.Min(last,Mathf.Max(a,b));
            return last>first;
        }

        public static float ConflictTime(Vector3 diff,Vector3 closing,Vector3 d,Vector3 h,Vector3 f,Vector3 k)
        {
            var right = RoadMath.Right(d);
            var other = RoadMath.Right(f);
            float c = Mathf.Abs(Vector3.Dot(d,f)), s = Mathf.Abs(Vector3.Dot(right,f));
            float from = 0, to = 2.2f;
            if (Slab(Vector3.Dot(diff,right),Vector3.Dot(closing,right),h.x+k.x*c+k.z*s+.13f,ref from,ref to) &&
                Slab(Vector3.Dot(diff,d),Vector3.Dot(closing,d),h.z+k.z*c+k.x*s+.13f,ref from,ref to) &&
                Slab(Vector3.Dot(diff,other),Vector3.Dot(closing,other),k.x+h.x*c+h.z*s+.13f,ref from,ref to) &&
                Slab(Vector3.Dot(diff,f),Vector3.Dot(closing,f),k.z+h.z*c+h.x*s+.13f,ref from,ref to))
                return from;
            return float.PositiveInfinity;
        }

        // Test along the driver's path. Projecting a car onto an oblique zebra
        // misses collisions where the nearest point is to one side of the bonnet.
        public static float CrossingGap(Vector3 from,Vector3 to,Vector3 pos,Vector3 dir,Vector3 half)
        {
            var span = to-from;
            span.y = 0;
            if (span.sqrMagnitude<.00001f) span = RoadMath.Right(dir)*.004f;
            var foot = new Vector3(.47f,0,span.magnitude*.5f+.47f);
            return 24*ConflictTime(from+span*.5f-pos,dir*24,dir,half,span.normalized,foot);
        }

        // Check approach speed as well as the currently empty crossing.
        public static bool Approaching(Vector3 from,Vector3 to,Vector3 pos,Vector3 dir,Vector3 half,float speed)
        {
            if ((from-pos).sqrMagnitude>90*90 || !RoadSurface.Connected(from,pos)) return false;
            float gap = CrossingGap(from,to,pos,speed<0 ? -dir : dir,half);
            return gap<.2f+Mathf.Abs(speed)*.95f+speed*speed/5.5f;
        }

        internal bool SafeToCross(Vector3 from,Vector3 to)
        {
            if (Approaching(from,to,Hub.Player.position,Hub.Player.forward,Rider.Main.model.half,Hub.PlayerSpeed)) return false;
            foreach (var a in fleet)
                if (a.active && Approaching(from,to,a.p,a.d,a.Half,a.speed)) return false;
            return true;
        }

        static bool Contact(Vector3 p,Vector3 q,Vector3 d,Vector3 h,Vector3 f,Vector3 k,float pad)
        {
            if (!RoadSurface.Connected(p,q)) return false;
            p.y = q.y;
            return Touch(p-q,d,h,f,k,pad);
        }

        bool Clear(Agent a,Vector3 p,Vector3 d,float pad,bool separating=false)
        {
            obstacle = null;
            if (Contact(p,rider,d,a.Half,heading,riderHalf,a.squeezing && Hub.PlayerSpeed<.5f ? -.35f : pad) && !separating) return false;
            if (Walkers.Main.OccupiesRoad(p,d,a.Half)) return false;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (b==a || !b.active || a.squeezing || !Contact(p,b.p,d,a.Half,b.d,b.Half,pad)) continue;
                if (b.squeezing && Contact(a.p,b.p,a.d,a.Half,b.d,b.Half,.08f)) continue;
                obstacle = b;
                return false;
            }
            return true;
        }

        // Several long vehicles can wedge each other in the middle of a junction
        // so that nobody has a legal move left. After a quarter of a minute one
        // of them goes on slowly, even if its corner brushes past the others.
        void Squeeze(Agent a)
        {
            if (!a.squeezing)
            {
                a.squeezing = a.jam>15 && a.reason!=Stop.Pedestrian && !(a.reason==Stop.Leader && a.blocker!=null && Vector3.Dot(a.d,a.blocker.d)>.8f);
                if (a.squeezing) { squeezes++; a.jam = 0; a.jamFrom = a.p; if (a.path.Stop-a.path.s<a.Half.z+1) a.committed = true; }
                return;
            }
            if (a.jam<12 && (a.p-a.jamFrom).sqrMagnitude<4) return;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (b!=a && b.active && Contact(a.p,b.p,a.d,a.Half,b.d,b.Half,.1f)) return;
            }
            a.squeezing = false;
            a.jam = 0;
        }

        public static float RainPace(float rain) => Mathf.Lerp(1,.875f,rain);
        public static float RainGap(float headway,float rain) => headway+Mathf.Clamp01(rain)*.36f;

        static float Acceleration(float speed,float desired,float gap,float leader,float headway)
        {
            // IDM with a 1.1 m standstill gap. Close on a slower leader in time to
            // decelerate at 2.8 m/s² instead of waiting for a footprint conflict.
            float safe = 1.1f+Mathf.Max(0,speed*headway+speed*(speed-leader)/5.5f);
            float ratio = speed/Mathf.Max(.1f,desired);
            float spacing = safe/Mathf.Max(.1f,gap);
            return Mathf.Max(-6.9f,2.7f*(1-ratio*ratio*ratio*ratio-spacing*spacing));
        }

        public static float Follow(float speed,float desired,float gap,float leader,float dt,float headway=.95f)
            => Mathf.Clamp(speed+Acceleration(speed,desired,gap,leader,headway)*dt,0,Mathf.Max(0,gap-.25f)/dt);

        public static float Cruise(float speed,float desired,float gap,float leader,float dt,float headway,ref float acceleration)
        {
            float demand = Acceleration(speed,desired,gap,leader,headway);
            float closing = Mathf.Max(0,speed-leader);
            float braking = closing*closing/(2*Mathf.Max(.1f,gap-.7f));
            // Normal changes in pedal pressure take several ticks. A new cut-in
            // must still leave enough distance to stop even with a positive throttle.
            acceleration = Mathf.MoveTowards(acceleration,demand,dt*(demand<acceleration ? 8 : 5));
            if (braking>2.5f) acceleration = Mathf.Min(acceleration,-Mathf.Min(6.9f,braking));
            if (speed<=0 && acceleration<0) acceleration = 0;
            return Mathf.Max(0,speed+acceleration*dt);
        }

        void FixedUpdate()
        {
            if (fleet.Length==0 || showingReplay || !Hub.WorldReady()) return;
            // Opening the menu resets Replay's accelerated batch check to real time.
            if (monitor && ticks==0 && Application.isBatchMode) Time.timeScale = 30;
            long frameStart = Cost.Start();
            long start = monitor ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            long bytes = monitor ? System.GC.GetAllocatedBytesForCurrentThread() : 0;
            rider = Hub.Player.position;
            heading = Hub.Player.forward;
            riderHalf = Rider.Main.model.half;
            if (crowd!=Hub.Crowd || (rider-centre).sqrMagnitude>1600) Refresh(rider);
            float dt = Time.fixedDeltaTime;
            hornDelay -= dt;
            horn = Mathf.Max(0,horn-dt);
            density = 0;
            activeCount = within60 = 0;
            System.Array.Clear(grid,0,grid.Length);
            foreach (var a in fleet) if (a.active) Index(a);
            for (int i=0; i<2; i++)
            {
                var a = fleet[cursor++%capacity];
                if (!a.active) Spawn(a,false);
            }
            foreach (var a in fleet)
            {
                if (!a.active) continue;
                float dist = RoadSurface.Squared(a.p,rider);
                if (dist>220*220 || a.id>=capacity && (a.changeOffscreen ? dist>18*18 && Hidden(a.p,rider) : OutOfView(a.p-rider,heading))) { Disable(a); continue; }
                activeCount++;
                if (dist<3600) within60++;
                if (dist<35*35) density += .08f;
                Around(a.p);
                Vector3 before = a.p;
                Step(a,dt);
                a.standing = RoadSurface.Squared(before,a.p)<dt*dt*.01f ? a.standing+dt : 0;
                if (monitor && a.active)
                {
                    float travel = Mathf.Sqrt(RoadSurface.Squared(before,a.p));
                    metres += travel;
                    if (ticks*dt>=duration-10) movingMetres += travel;
                }
            }
            ticks++;
            if (ticks%25==0) ScanCycles();
            Cost.Stop("street",frameStart);
            if (!monitor) return;
            allocated += System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            elapsedTicks += System.Diagnostics.Stopwatch.GetTimestamp()-start;
            Observe(dt);
        }

        public static bool OutOfView(Vector3 relative,Vector3 forward)
            => relative.sqrMagnitude>220*220 || Vector3.Dot(relative,forward)<-102;

        struct Manner
        {
            public float slide, seconds;
            public int flips, stops, drops, swings;
            public float widest;
            public override string ToString() => $"{slide:F2}/{flips}/{stops}/{drops}/{swings}({widest:F0})";
            public bool Pass => slide<=.1f+seconds*.001f && flips<=1+seconds/120 && stops==0 && drops<=1+seconds/30 && swings<=2+seconds/60;
        }
        int squeezes;
        float brushed;
        readonly Manner[] manner = new Manner[4];

        void Measure(Agent a,float dt)
        {
            if ((a.p-rider).sqrMagnitude>6400)
            {
                a.facing = default;
                return;
            }
            ref var m = ref manner[a.Small ? 0 : a.type==0 ? 1 : a.type>=6 ? 3 : 2];
            m.seconds += dt;
            if (a.facing!=default)
            {
                float side = Vector3.Dot(a.p-a.previous,RoadMath.Right(a.facing));
                if (a.speed<.3f) m.slide += Mathf.Abs(side);
                if (a.priorSpeed-a.speed>7*dt+.00001f)
                {
                    m.drops++;
                    if (trace) Debug.Log($"HR DROP t={ticks*dt:F2} from={a.priorSpeed:F2} {About(a)}");
                }
                a.lastMove += dt;
                if (a.lastMove>4) { a.lastSide = 0; a.lateralRun = 0; a.lastMove = 0; }
                if (side*a.lateralRun<0) a.lateralRun = 0;
                a.lateralRun += side;
                if (Mathf.Abs(a.lateralRun)>.05f)
                {
                    if (a.lastSide*a.lateralRun<0)
                    {
                        m.flips++;
                        if (trace) Debug.Log($"HR FLIP t={ticks*dt:F2} side={side:F4} held={a.steerHold:F1} {About(a)}");
                    }
                    a.lastSide = a.lateralRun>0 ? 1 : -1;
                    a.lastMove = a.lateralRun = 0;
                }
                bool free = a.standing>0 && a.reason!=Stop.Red && a.reason!=Stop.Pedestrian &&
                    a.reason!=Stop.Yield && a.reason!=Stop.Exit && a.reason!=Stop.Rider &&
                    !(a.reason==Stop.Pickup && (a.type==6 || RoadMath.LaneOffset(a.path.edge,a.path.lane)+a.offset+a.path.edge.width*.5f-a.Half.x<.6f));
                for (int i=0; free && i<count; i++)
                {
                    var b = neighbours[i];
                    var delta = b.p-a.p;
                    float front = Vector3.Dot(delta,a.d);
                    if (b!=a && front>0 && front<a.Half.z+b.Half.z+8 &&
                        Mathf.Abs(Vector3.Dot(delta,RoadMath.Right(a.d)))<a.Half.x+b.Half.x+.23f) free = false;
                }
                a.unexplained = free ? a.unexplained+dt : 0;
                if (a.unexplained>2 && a.unexplained-dt<=2)
                {
                    m.stops++;
                    if (trace) Debug.Log($"HR IDLE t={ticks*dt:F2} {About(a)}");
                }
            }
            else { a.lastSide = 0; a.lastMove = a.lateralRun = a.unexplained = 0; }
            Swing(a,ref m,dt);
            a.previous = a.p;
            a.facing = a.d;
            a.priorSpeed = a.speed;
        }

        // The nose going one way and back within two seconds. A few are lane
        // changes and bends; many are vehicles weaving along the road.
        void Swing(Agent a,ref Manner m,float dt)
        {
            if (a.facing==default) { a.swung = 0; a.swingAge = 9; a.lastYaw = a.yaw; return; }
            a.swingAge += dt;
            float turned = Vector3.SignedAngle(a.facing,a.d,Vector3.up)+a.yaw-a.lastYaw;
            a.lastYaw = a.yaw;
            float was = a.swung;
            if (turned==0) return;
            if (was==0 || turned*was>=0) { a.swung += turned; a.back = 0; return; }
            a.back += turned;
            if (Mathf.Abs(a.back)<4) return;
            // Turning at a junction, or round a circle, the road itself swings.
            bool straight = !a.turning && !circle[a.path.edge.index] && a.path.s-a.path.Start>12 && a.path.Stop-a.path.s>4;
            if (Mathf.Abs(was)>=4 && a.swingAge<2 && straight)
            {
                m.swings++;
                m.widest = Mathf.Max(m.widest,Mathf.Abs(was));
                if (trace) Debug.Log($"HR SWING t={ticks*dt:F2} width={was:F1} after={a.swingAge:F2} {About(a)}");
            }
            a.swung = a.back;
            a.back = a.swingAge = 0;
        }

        void Observe(float dt)
        {
            foreach (var a in fleet)
            {
                if (!a.active) continue;
                Around(a.p);
                for (int i=0; i<count; i++)
                {
                    var b = neighbours[i];
                    if (b.id<=a.id || !Contact(a.p,b.p,a.d,a.Half,b.d,b.Half,0)) continue;
                    if (a.squeezing || b.squeezing) brushed += dt; else overlaps++;
                }
                Measure(a,dt);
                if (a.reporting)
                {
                    a.reporting = false;
                    Debug.Log($"HR CYCLE id={a.id} {a.reason} by={a.blocker.id} edge={a.path.edge.index}");
                }
                if (a.standing==0) { a.delay = 0; continue; }
                if (a.standing>=30 && a.standing-dt<30) total30++;
                if (a.standing>=60 && a.standing-dt<60) total60++;
                var root = a;
                for (int i=0; i<fleet.Length && root.blocker!=null && root.blocker.active && root.blocker.standing>0; i++)
                    root = root.blocker;
                a.delay = root.reason==Stop.Red ? 0 : a.delay+dt;
                longest = Mathf.Max(longest,a.delay);
                if (a.delay>=30 && a.delay-dt<30) over30++;
                if (a.delay>=60 && a.delay-dt<60) over60++;
                if (trace && a.delay>=30 && a.delay-dt<30)
                    Debug.Log($"HR STAND id={a.id} rider={rider} heading={heading} wait={a.wait:F2} backed={a.backed:F2} offset={a.offset:F3} adjust={a.adjust:F2} committed={a.committed}");
                if (trace && a.standing>=1 && (a.standing-dt<1 || (int)(a.standing/5)>(int)((a.standing-dt)/5)))
                    Debug.Log($"HR WAIT t={ticks*dt:F1} id={a.id} type={a.type} for={a.standing:F1} nonred={a.delay:F1} {a.reason} by={a.blocker?.id} root={root.reason} edge={a.path.edge.index}:{a.path.lane} remain={a.path.Stop-a.path.s:F1} turn={a.turning} next={a.next.edge?.index}:{a.next.lane} at={a.p} d={a.d} offset={a.offset:F1} end={a.end} rider={Vector3.Distance(a.p,rider):F1}{(a.blocker!=null && a.blocker.standing<1 ? " HELD BY "+About(a.blocker) : "")}");
            }
            if (ticks<Mathf.RoundToInt(duration/dt)) return;
            string lines = crossings==0 ? "no coverage" : violations==0 ? "PASS" : "FAIL";
            bool good = true;
            foreach (var m in manner) good &= m.Pass;
            Debug.Log($"HR CHECK manner {(good ? "PASS" : "FAIL")} slideM/flips/stops/drops/swings(widest) bikes {manner[0]} autos {manner[1]} cars {manner[2]} long {manner[3]}");
            Debug.Log($"HR CHECK observed vehicle-seconds {manner[0].seconds:F0} {manner[1].seconds:F0} {manner[2].seconds:F0} {manner[3].seconds:F0}");
            Debug.Log($"HR CHECK stop lines {lines} crossings {crossings} on red {violations}");
            Debug.Log($"HR CHECK manoeuvres filters {filters} laneChanges {passes} busDwells {busStops} autoDwells {autoStops} pedestrianYields {yields} kerbFilters {kerbFilters}");
            Debug.Log($"HR CHECK walkers crossed {Walkers.Main.crossed} groups {Walkers.Main.groups} waitingAtStops {Walkers.Main.waitingAtStops} groupCrossings {Walkers.Main.together} medianCrossings {Walkers.Main.divided}");
            Debug.Log($"HR CHECK flow at {duration}s {(movingMetres>300 && over60==0 && visible==0 && overlaps==0 ? "PASS" : "FAIL")} stalled over 60s {over60} recycled {recycled} final 10s {movingMetres:F0} vehicle-metres {Census()}");
            Debug.Log($"HR CHECK traffic longestNonRed {longest:F2} over30 {over30} over60 {over60} includingRed30 {total30} includingRed60 {total60} cycles {cycles} resolved {resolved} recycledInView {visible} overlaps {overlaps} vehicleMetres {metres:F0} msPerStep {elapsedTicks*1000.0/System.Diagnostics.Stopwatch.Frequency/ticks:F4} bytes {allocated} squeezes {squeezes} brushedSeconds {brushed:F1}");
            monitor = false;
            Time.timeScale = 1;
            if (Application.isBatchMode) Application.Quit();
        }

        static string About(Agent b) => $"id={b.id} type={b.type} wait={b.wait:F1} speed={b.speed:F2} {b.reason} by={b.blocker?.id} remain={b.path.Stop-b.path.s:F1} turn={b.turning} at={b.p} d={b.d} offset={b.offset:F2} filter={b.filter:F2} adjust={b.adjust:F1} priority={b.priority:F1} backed={b.backed:F2}";

        void ScanCycles()
        {
            int first = ++scan;
            foreach (var a in fleet)
            {
                if (a.visit>=first) continue;
                scan++;
                var b = a;
                while (b!=null && b.active && b.standing>=1 && b.visit<first)
                {
                    b.visit = scan;
                    b = b.blocker;
                }
                if (b==null || b.visit!=scan) continue;
                var key = b;
                for (var c=b.blocker; c!=b; c=c.blocker) if (c.id<key.id) key = c;
                var winner = b;
                for (var c=b.blocker; c!=b; c=c.blocker)
                    if (c.committed!=winner.committed ? c.committed :
                        GoesFirst(c.path.edge.Major,c.arrival,c.id,winner.path.edge.Major,winner.arrival,winner.id)) winner = c;
                winner.priority = 1;
                if (!key.cycle)
                {
                    cycles++;
                    key.reporting = monitor && trace;
                }
                key.cycle = true;
                key.visit = int.MaxValue;
            }
            foreach (var a in fleet)
            {
                if (!a.cycle) continue;
                if (a.visit==int.MaxValue) a.visit = scan;
                else { resolved++; a.cycle = false; }
            }
        }

        // A stop marker may be on a pavement or at the centre of a junction.
        // Choose one usable kerb, with room for a full bus outside the junction.
        void MapStop(Vector3 point)
        {
            Streets.Map.Nearby(point,40,nearby);
            float best = 40*40;
            Lane stop = default;
            foreach (var e in nearby)
            {
                if (!e.Major || e.bridge || e.level>0 || e.length-e.trimA-e.trimB<24) continue;
                for (int side=0; side<(e.oneway ? 1 : 2); side++)
                {
                    var l = new Lane { edge=e, forward=side==0 };
                    int entry = l.forward ? e.a : e.b;
                    if (Streets.Map.world.nodes[entry].edges.Count<2 ||
                        fleet.Length>0 && !HasWayOut(l,fleet[0])) continue;
                    for (float s=l.Start+12; s<=l.Stop-10; s+=2)
                    {
                        l.s = s;
                        l.Pose(out var p,out var d);
                        var kerb = p-RoadMath.Right(d)*(RoadMath.LaneOffset(e,0)+e.width*.5f);
                        float distance = (kerb-point).sqrMagnitude;
                        if (distance>=best) continue;
                        best = distance;
                        stop = l;
                    }
                }
            }
            if (stop.edge==null) return;
            stops.Add(stop);
            var key = (stop.edge.index,stop.forward);
            if (!pickupPoints.TryGetValue(key,out var list)) pickupPoints[key] = list = new();
            list.Add(stop.s);
        }

        void PlanStop(Agent a)
        {
            a.pickup = -1;
            a.dwell = 0;
            a.departing = false;
            var l = a.path;
            if (l.lane!=0 || l.edge.bridge || l.edge.level>0) return;
            pickupPoints.TryGetValue((l.edge.index,l.forward),out var list);
            if (a.type==0 && l.Stop-l.s>32 && l.edge.width>4.8f)
            {
                bool corner = Hub.Signalled(l.Exit,l.edge.index) || Streets.Map.world.nodes[l.Exit].edges.Count>3;
                if (services.Next(corner ? 3 : 6)!=0) return;
                float at = corner ? l.Stop-13-(float)services.NextDouble()*5 :
                    Mathf.Lerp(l.s+14,l.Stop-12,(float)services.NextDouble());
                if (list!=null) foreach (float s in list) if (Mathf.Abs(s-at)<14) return;
                a.pickup = at;
            }
            if (a.type==6 && list!=null) foreach (float s in list)
                if (s>=l.s+10 && (a.pickup<0 || s<a.pickup)) a.pickup = s;
            if (a.pickup>=0) a.pause = Dwell(a.type==6,(float)services.NextDouble());
        }

        public static float Dwell(bool bus,float sample) => bus ? Mathf.Lerp(8,20,sample) : Mathf.Lerp(5,25,sample);

        bool CanRejoin(Agent a,Vector3 right)
        {
            float shift = a.sway-a.offset;
            if (shift<0) { shift = -shift; right = -right; }
            if (shift<.15f) return true;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (a==b || Vector3.Dot(a.d,b.d)<.5f) continue;
                var diff = b.p-a.p;
                float side = Vector3.Dot(diff,right);
                float corner = b.Half.z*Mathf.Abs(Vector3.Dot(b.d,right));
                if (side<=0 || side>shift+a.Half.x+b.Half.x+corner+.3f) continue;
                float along = Vector3.Dot(diff,a.d);
                float free = Mathf.Abs(along)-a.Half.z-b.Half.z;
                // A stopped follower in our original lane is already yielding.
                if (along<0 && b.speed<.3f && free>.25f) continue;
                if (along>=0 ? !MergeSpace(free,b.speed,a.speed) : !MergeSpace(free,a.speed,b.speed)) return false;
            }
            return true;
        }

        void PlanExit(Agent a,Lane exit)
        {
            a.next = exit;
            a.after = default;
            a.backed = 0;
            if (exit.edge==null) return;
            var enter = -RoadMath.DirectionFrom(a.path.edge,!a.path.forward);
            var leave = RoadMath.DirectionFrom(exit.edge,exit.forward);
            float deflection = Mathf.Acos(Mathf.Clamp(Vector3.Dot(enter,leave),-1,1));
            float trim = a.path.edge.length-a.path.Stop+exit.Start;
            a.cornerSpeed = deflection<.22f ? float.PositiveInfinity :
                Mathf.Clamp(Mathf.Sqrt(2.8f*trim/deflection),2,8);
            // Check through a median opening into the lane beyond it. Keep that route
            // when the turn ends so the space we checked is the space we actually use.
            if (exit.Stop-exit.Start<a.Half.z*2+2) a.after = Choose(a,exit);
        }

        public static bool GoesFirst(bool major,int arrival,int id,bool otherMajor,int otherArrival,int otherId,bool aged=false)
            => !aged && major!=otherMajor ? major : arrival!=otherArrival ? arrival<otherArrival : id<otherId;

        public static bool ExitSpace(float length,float rearDistance) => rearDistance>=length+1;
        // On a short connector the front bumper can already overhang the next
        // stop line at spawn or turn completion. Only forward motion claims it.
        public static bool EntersJunction(float nose,float step) => step>0 && nose<=step;

        // Too close to the line for an ordinary stop: from here a moving
        // vehicle claims the junction, and the others brake for it in time.
        public static bool Claims(float nose,float speed) => speed>1.5f && nose<.3f+speed*speed/7;

        static bool MayClaim(Agent a,float nose) => Claims(nose,a.speed) && (!Hub.Signalled(a.path.Exit,a.path.edge.index) ||
            Signals.Main.GreenLeft(a.path.Exit,a.path.edge.index)>.5f+nose/a.speed);

        public static bool MergeSpace(float gap,float speed,float following)
            => gap>=1+Mathf.Max(0,following-speed)*1.5f;

        static bool SameLane(Lane a,Lane b) => a.edge==b.edge && a.forward==b.forward && a.lane==b.lane;

        public static bool ConflictingMerge(Lane first,Lane exit,Lane other,Lane destination,bool heavy)
        {
            if (SameLane(exit,destination)) return true;
            if (exit.edge!=destination.edge || first.Exit!=other.Exit) return false;
            // Swapping lanes crosses even for two small vehicles. A bus also
            // needs room when fanning out from the same approach lane.
            if (first.edge==other.edge)
                return (first.lane-other.lane)*(exit.lane-destination.lane)<0 || heavy && first.lane==other.lane;
            if (!heavy) return false;
            first.s = first.Stop;
            other.s = other.Stop;
            first.Pose(out var p,out var d);
            other.Pose(out var q,out var f);
            if (Vector3.Dot(d,f)<.8f) return true;
            float side = Vector3.Dot(p-q,RoadMath.Right((d+f).normalized));
            return Mathf.Abs(side)<2.7f || side*(exit.lane-destination.lane)<=0;
        }

        // Filtering creates two or three lines within one numbered lane. Do
        // not let two of them swap order while fanning out in the junction.
        public static bool CrossesExit(Lane exit,Lane other,Vector3 right,float side)
        {
            if (exit.edge==other.edge) return side*(exit.lane-other.lane)<=0;
            // A filtered bike going straight can be on the inside of a left
            // turn. Compare the two exit mouths, not their local lane numbers.
            if (other.edge==null || (exit.forward ? exit.edge.a : exit.edge.b)!=
                (other.forward ? other.edge.a : other.edge.b)) return false;
            exit.s = exit.Start;
            other.s = other.Start;
            exit.Pose(out var p,out _);
            other.Pose(out var q,out _);
            return side*Vector3.Dot(p-q,right)<=0;
        }

        static bool CutAcross(Agent a,Lane exit,Agent b)
        {
            if (a.turning || a.path.edge!=b.path.edge || a.path.forward!=b.path.forward) return false;
            bool same = a.path.lane==b.path.lane;
            if (!same && exit.edge==b.next.edge) return false;
            var along = -RoadMath.DirectionFrom(a.path.edge,!a.path.forward);
            var diff = a.p-b.p;
            // Leave room for a shunt or a turn across an adjacent lane.
            // A single file can split once the leading rear bumper clears.
            bool shunting = same && b.turning && b.shunt>0;
            float room = !same || exit.edge==b.next.edge || shunting ? 4 : 0;
            if (Vector3.Dot(diff,along)< -a.Half.z-b.Half.z-room) return false;
            if (shunting) return true;
            var right = RoadMath.Right(along);
            float side = Vector3.Dot(diff,right);
            return Mathf.Abs(side)<a.Half.x+b.Half.x+.3f || CrossesExit(exit,b.next,right,side);
        }

        // Reserve one whole vehicle beyond the box, including space for its rear bumper.
        bool Room(Agent a,Lane exit)
        {
            exit.s = Mathf.Min(exit.Stop,exit.Start+a.Half.z+.65f);
            exit.Pose(out var p,out var d);
            if (RoadSurface.Squared(p,a.p)>20*20)
            {
                // The far side of a wide, skew junction can be outside Around(a.p).
                Around(p);
                bool free = Clear(a,p,d,.35f);
                Around(a.p);
                if (!free) return false;
            }
            else if (!Clear(a,p,d,.35f)) return false;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (b==a || !b.active) continue;
                // A bus entering a short connector already checked the lane
                // beyond it. Keep that lane clear while its tail spans both boxes.
                if (b.committed && (ConflictingMerge(a.path,exit,b.path,b.next,a.type>=6 || b.type>=6) ||
                    b.type>=6 && b.after.edge!=null && ConflictingMerge(a.path,exit,b.next,b.after,true) ||
                    CutAcross(a,exit,b)) ||
                    SameLane(b.path,exit) && !ExitSpace(a.Half.z*2,b.path.s-exit.Start-b.Half.z))
                {
                    obstacle = b;
                    return false;
                }
            }
            return true;
        }

        bool BypassesRider(Agent a,Lane exit)
        {
            if (Hub.PlayerSpeed>.5f || RoadSurface.Squared(rider,a.p)>35*35 || !RoadSurface.Connected(a.p,rider)) return true;
            var line = a.path;
            line.s = line.Stop;
            line.Pose(out var start,out var incoming);
            if (a.turning) start = a.p;
            else start += RoadMath.Right(incoming)*a.offset;
            exit.Pose(out var end,out var outgoing);
            end.y = start.y;
            var span = end-start;
            float t = Mathf.Clamp01(Vector3.Dot(rider-start,span)/Mathf.Max(.01f,span.sqrMagnitude));
            var direction = Vector3.Lerp(incoming,outgoing,t).normalized;
            if (direction.sqrMagnitude<.5f) direction = incoming;
            return !Contact(Vector3.Lerp(start,end,t),rider,direction,a.Half,heading,riderHalf,.3f);
        }

        bool ExitFree(Agent a)
        {
            obstacle = null;
            if (!BypassesRider(a,a.next) || !Room(a,a.next)) return false;
            if (!a.turning && a.queued<20 && (ComingOut(a,a.next) || !Sweep(a,a.next))) return false;
            return a.after.edge==null || Room(a,a.after);
        }

        // Never start a turn into the side of somebody who is stuck across it:
        // the two would then stand nose to nose with no way out for either.
        bool Sweep(Agent a,Lane exit)
        {
            if (a.turning) return true;
            var line = a.path;
            line.s = line.Stop;
            line.Pose(out var start,out var incoming);
            start += RoadMath.Right(incoming)*a.offset;
            exit.s = exit.Start;
            exit.Pose(out var end,out var outgoing);
            end.y = start.y;
            float arc = Vector3.Distance(start,end)*1.1f;
            var b1 = start+incoming*(arc*.36f);
            var b2 = end-outgoing*(arc*.36f);
            for (int i=1; i<4; i++)
            {
                float t = i*.25f, v = 1-t;
                var p = v*v*v*start+3*v*v*t*b1+3*v*t*t*b2+t*t*t*end;
                var d = (v*v*(b1-start)+2*v*t*(b2-b1)+t*t*(end-b2)).normalized;
                if (d.sqrMagnitude<.5f) continue;
                for (int k=0; k<count; k++)
                {
                    var b = neighbours[k];
                    if (b==a || !b.active || b.wait>=1 && Vector3.Dot(b.d,d)>.3f) continue;
                    Vector3 at = b.p, facing = b.d;
                    if (b.wait<1)
                    {
                        // Still rolling up to its own line, or turning onto a very short
                        // road that ends at it: count the place where it will stand.
                        var stop = b.turning ? b.next : b.path;
                        if (b.turning) stop.s = stop.Start;
                        else if (b.committed) continue;
                        if (stop.edge==null || stop.Exit!=a.path.Exit || stop.edge==a.path.edge ||
                            stop.Stop-stop.s-b.Half.z>6) continue;
                        stop.s = Mathf.Max(stop.s,stop.Stop-b.Half.z);
                        stop.Pose(out at,out facing);
                        if (!b.turning) at += RoadMath.Right(facing)*b.offset;
                        if (Vector3.Dot(facing,d)>.3f) continue;
                    }
                    if (!Contact(p,at,d,a.Half,facing,b.Half,.1f)) continue;
                    obstacle = b;
                    return false;
                }
            }
            return true;
        }

        public static bool FitsPast(float width,float half,float otherHalf) => width>=(half+otherHalf)*2+1.4f;

        // A lane too narrow for one to swing in beside another: whoever is about to leave it goes first.
        bool ComingOut(Agent a,Lane exit)
        {
            if (exit.edge.oneway || exit.edge==a.path.edge) return false;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (b==a || !b.active || b.turning || b.path.edge!=exit.edge || b.path.forward==exit.forward) continue;
                if (b.path.Stop-b.path.s>16 || b.queued>20 || FitsPast(exit.edge.width,a.Half.x,b.Half.x)) continue;
                obstacle = b;
                return true;
            }
            return false;
        }

        void Divert(Agent a)
        {
            var lane = a.next;
            // Changing lane to find room on the circle can keep a queue
            // feeding itself. Take an open exit first when one is available.
            if (!a.turning && circle[a.path.edge.index] && circle[lane.edge.index])
            {
                var road = Choose(a,a.path,lane.edge);
                if (road.edge!=null && BypassesRider(a,road) && Room(a,road) && Sweep(a,road))
                {
                    PlanExit(a,road);
                    return;
                }
            }
            for (int i=1; i<lane.edge.lanes; i++)
            {
                lane.lane = (lane.lane+1)%lane.edge.lanes;
                if (!BypassesRider(a,lane) || !Room(a,lane) || !Sweep(a,lane)) continue;
                lane.Pose(out var p,out _);
                if (a.turning && Vector3.Dot(p-a.p,a.d)<.6f) continue;
                PlanExit(a,lane);
                if (a.turning) Curve(a);
                return;
            }
            if (circle[a.path.edge.index] && !circle[a.next.edge.index]) return;
            var alternative = Choose(a,a.path,a.next.edge);
            if (alternative.edge==null || !BypassesRider(a,alternative) || !Room(a,alternative) || !Sweep(a,alternative)) return;
            alternative.Pose(out var end,out _);
            if (a.turning && Vector3.Dot(end-a.p,a.d)<1) return;
            PlanExit(a,alternative);
            if (a.turning) Curve(a);
        }

        // Seconds of road a driver turns the wheel for in advance.
        public const float Foresight = .25f;

        public static float SteeringLimit(bool small,float roll) => Mathf.Abs(roll)*(small ? .42f : .24f);

        public static float Steer(float offset,float target,float sweep,float heldSide)
        {
            if ((target-offset)*heldSide<0) return offset;
            return Mathf.MoveTowards(offset,target,sweep);
        }

        // Follow the reference path with the front wheels. Integrate translation
        // along the body's heading, then turn it for the next tick. In particular a
        // change of lane, map tangent or bezier parameter can't side-slip a car.
        static void Track(Agent a,ref Vector3 point,ref Vector3 tangent,Vector3 ahead,float step,float dt)
        {
            Vector3 error = point-a.p;
            float lateral = Vector3.Dot(error,RoadMath.Right(tangent));
            float bend = Mathf.Atan2(Vector3.Dot(ahead,RoadMath.Right(a.d)),Vector3.Dot(ahead,a.d));
            a.steerRate = TurnRate(a.steerRate,lateral,bend,a.speed,a.Half.z,a.Small,dt);
            float yaw = a.steerRate*dt;
            tangent = a.d*Mathf.Cos(yaw)+RoadMath.Right(a.d)*Mathf.Sin(yaw);
            // At bends the inside lane travels less distance than the map centre.
            float along = Vector3.Dot(error,a.d);
            point = a.p+a.d*Mathf.Clamp(along,step*.72f,step*1.22f);
        }

        // Radians a second a driver turns to reach a line `lateral` metres to the
        // right that runs `bend` radians to the right of the bonnet. Never faster
        // than the steering can be straightened again: a rate that arrives too fast
        // overshoots, comes back too fast, and the vehicle weaves for ever.
        public static float TurnRate(float rate,float lateral,float bend,float speed,float half,bool small,float dt)
        {
            float look = Mathf.Max(small ? 1 : 1.4f,Mathf.Max(half*.8f,speed*.6f));
            float angle = Mathf.DeltaAngle(0,(bend+Mathf.Atan(Mathf.Clamp(lateral/look,-.65f,.65f)))*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            float limit = Mathf.Min(Mathf.Min(1.9f,speed/Mathf.Max(.8f,half*.78f)),7/Mathf.Max(3.7f,speed));
            float hand = small ? 8 : 6;
            float size = Mathf.Abs(angle);
            float wanted = Mathf.Sign(angle)*Mathf.Min(limit,Mathf.Min(size*7,Mathf.Sqrt(size*hand*1.1f)));
            return Mathf.Clamp(Mathf.MoveTowards(rate,wanted,dt*hand),-limit,limit);
        }

        // Keep a single steering choice through a shunt, even if the nearest
        // obstacle changes. Only direct rider contact permits a radial escape.
        bool EaseAside(Agent a,Agent other,ref Vector3 p,ref Vector3 d,ref float offset,float dt)
        {
            Vector3 side = RoadMath.Right(a.d);
            var away = a.p-(other==null ? rider : other.p);
            bool contact = other==null && Contact(a.p,rider,a.d,a.Half,heading,riderHalf,.08f);
            var l = a.path;
            float lane = RoadMath.LaneOffset(l.edge,l.lane);
            float limit = Mathf.Max(0,l.edge.width*.5f-a.Half.x-.08f);
            if (a.shunt<=0)
            {
                a.escapeSide = a.steerHold>0 ? a.steerSide : Vector3.Dot(away,side)>0 ? 1 : -1;
                a.gear = Vector3.Dot(away,a.d)>0 || a.backed>=1.2f ? 1 : -1;
                a.shunt = 3;
            }
            float roll = a.gear*dt*Mathf.Min(.65f,a.speed+dt*2);
            float shift = a.escapeSide*SteeringLimit(a.Small,roll);
            bool extend = false;
            if (contact)
            {
                var radial = Vector3.ProjectOnPlane(away,Vector3.up).normalized*(dt*Mathf.Min(.65f,a.speed+dt*3));
                shift = Vector3.Dot(radial,side);
                roll = Vector3.Dot(radial,a.d);
            }
            if (!a.turning)
            {
                if (lane+a.offset+shift< -limit || lane+a.offset+shift>(l.edge.oneway ? limit : -a.Half.x-.08f))
                {
                    shift = 0;
                    if (contact) roll = Mathf.Sign(roll)*dt*.55f;
                }
                if (l.s+roll<l.Start || l.s+roll>=l.Stop) return false;
            }
            else if (!contact)
            {
                if (roll>0 && Vector3.Dot(a.end-a.p,a.d)<.1f)
                {
                    // Carry the turn endpoint down the exit lane when the rear
                    // corner cannot clear a parked rider at the original trim.
                    a.next.Pose(out _,out var exit);
                    if (Vector3.Dot(exit,a.d)<.8f || a.next.s+1>=a.next.Stop) return false;
                    extend = true;
                }
                if (Mathf.Abs(a.offset+shift)>2.3f) shift = 0;
            }
            var aim = a.p+a.d*roll+side*shift;
            if (!Clear(a,aim,a.d,.08f,contact))
            {
                // A follower can close the reversing gap before the full shunt.
                if (roll<0 && other==null && obstacle!=null) a.gear = 1;
                // A tight turn can still point at the rider after one shunt.
                // Allow another run-up if the front has stayed pinned there.
                if (roll>0 && a.turning && other==null && a.standing>5 && a.backed<3 &&
                    Contact(aim,rider,a.d,a.Half,heading,riderHalf,.08f)) a.gear = -1;
                return false;
            }
            if (extend) a.next.s += 1;
            if (!a.turning) a.path.s += roll;
            a.backed = Mathf.Max(0,a.backed-roll);
            p = aim;
            d = a.d;
            offset = a.offset+shift;
            a.filter = offset;
            a.adjust = 4;
            return true;
        }

        // Keep a stream of new arrivals from taking every gap at a merge.
        // A committed vehicle always clears first, and the oldest waiting nose
        // gets the next opening even after its normal yield timeout.
        public static bool MergeTurn(float queued,int arrival,int id,int otherArrival,int otherId)
            => queued>=5 && otherArrival>0 && (otherArrival<arrival || otherArrival==arrival && otherId<id);

        // On a link shorter than itself a vehicle still has its tail in the junction
        // behind. It has to clear before anybody else enters the next one.
        public static bool Straddles(float link,float half) => link<half*2+3;

        static bool Astride(Agent a) => !a.turning && Straddles(a.path.Stop-a.path.Start,a.Half.z);

        static bool GiveWay(Agent a,Agent b)
        {
            if (a.priority>0 || b.next.edge==null) return false;
            // It turns onto a short connector and goes on through this junction.
            if (b.turning && b.after.edge!=null && b.next.Exit==a.path.Exit && b.next.edge!=a.path.edge && a.queued<=6)
                return b.wait<1 && b.speed>1;
            if (a.path.Exit!=b.path.Exit) return false;
            // It cannot start before this one has gone, so waiting for it would hold both.
            if (!b.committed && !b.turning && b.reason==Stop.Exit && b.blocker==a) return false;
            if (!b.committed && !b.turning && a.path.edge!=b.path.edge && Astride(a)!=Astride(b))
            {
                if (Astride(a)) return false;
                if (a.queued<20 && Hub.SignalState(b.path.Exit,b.path.edge.index)==HR.Core.Light.Green) return true;
            }
            // Reserve the gap through the whole merge, even when the traffic
            // yielding to it has itself been waiting for more than six seconds.
            if (!b.committed && b.path.Stop-b.path.s-b.Half.z<2 && b.blocker!=a &&
                (b.reason==Stop.Exit || b.reason==Stop.Yield) &&
                MergeTurn(b.queued,a.arrival,a.id,b.arrival,b.id) &&
                ConflictingMerge(a.path,a.next,b.path,b.next,a.type>=6 || b.type>=6) &&
                Hub.SignalState(b.path.Exit,b.path.edge.index)==HR.Core.Light.Green) return true;
            if (b.path.edge==a.path.edge) return false;
            if (a.queued>6) return false;
            if (b.committed) return b.wait<2;
            if (b.arrival==0 || b.wait>=2 && b.priority<=0) return false;
            // An earlier arrival finally gets a gap even on a busy side street.
            bool first = b.priority>0 || GoesFirst(b.path.edge.Major,b.arrival,b.id,
                a.path.edge.Major,a.arrival,a.id,a.queued>5 || b.queued>5);
            return first && Hub.SignalState(b.path.Exit,b.path.edge.index)==HR.Core.Light.Green;
        }

        // A wide vehicle can pass slowly with 50 cm instead of the usual
        // 70 cm beside the rider. Keep the same margin at the kerb.
        public static float PassingOffset(float across,float clearance,float min,float max,float allowance)
        {
            float left = across-clearance, right = across+clearance;
            if (across>0) return left>=min-allowance ? Mathf.Max(left,min) : right;
            return right<=max+allowance ? Mathf.Min(right,max) : left;
        }

        // Aim from the lane centre, so the target stays put as we steer out.
        // Keep it until the rear clears. A bus needs several metres of run-up
        // even for a small correction, especially at walking speed.
        bool Detour(Agent a,Vector3 right,float front,out float aim,ref float gap,ref float lead,ref float target)
        {
            aim = a.offset;
            var l = a.path;
            float tail = a.Half.z+riderHalf.z+1;
            // The junction planner checks the swept turn beyond the stop line.
            if (a.turning || Hub.PlayerSpeed>.5f || front< -tail || front>30 || front>l.Stop-l.s ||
                Mathf.Abs(Vector3.Dot(a.d,heading))<.8f) return false;
            float across = Vector3.Dot(rider-a.p,right)+a.offset;
            float clearance = a.Half.x+riderHalf.x+.7f;
            bool multi = l.edge.lanes>1;
            if (multi)
            {
                // Measure at the rider, not along a changing heading.
                // A few degrees of steering can otherwise swap the chosen side.
                var at = l;
                at.s += front;
                at.Pose(out var point,out var tangent);
                var axis = RoadMath.Right(tangent);
                across = Vector3.Dot(rider-point,axis);
                clearance += Mathf.Abs(Vector3.Dot(heading,axis))*riderHalf.z;
            }
            if (Mathf.Abs(across)>clearance+Mathf.Abs(a.offset)+.3f) return false;
            if (a.pickup>=0 && Mathf.Abs(a.pickup-l.s-front)<24) a.pickup = -1;
            float lane = RoadMath.LaneOffset(l.edge,l.lane);
            float limit = l.edge.width*.5f-a.Half.x-.1f;
            float min = -limit-lane, max = (l.edge.oneway ? limit : -a.Half.x-.1f)-lane;
            float desired = PassingOffset(across,clearance,min,max,multi && a.type>=6 ? .2f : 0);
            if (desired<min || desired>max) return false;
            if (Mathf.Abs(across-desired)<clearance-.001f) target = Mathf.Min(target,3);
            // Once clear, hold the line instead of chasing small changes in the
            // road tangent or steering back towards the rider from a wider lane.
            if (Mathf.Abs(across-a.offset)>=clearance-.1f)
                return Mathf.Abs(across-a.sway)<clearance;
            float shift = desired-a.offset;
            target = Mathf.Min(target,6);
            if (Mathf.Abs(shift)>.1f)
            {
                for (int i=0; i<count; i++)
                {
                    var b = neighbours[i];
                    if (a==b || !b.active) continue;
                    var delta = b.p-a.p;
                    float side = Vector3.Dot(delta,right);
                    if (Mathf.Abs(side)<a.Half.x+b.Half.x+.23f && Vector3.Dot(a.d,b.d)>.8f) continue;
                    if (side*shift<=0 || Mathf.Abs(side-shift)>a.Half.x+b.Half.x+.35f) continue;
                    float along = Vector3.Dot(delta,a.d);
                    float room = Mathf.Abs(along)-a.Half.z-b.Half.z;
                    bool opposing = Vector3.Dot(a.d,b.d)<-.5f;
                    if (opposing ? along<0 || room>front+tail+b.speed*3 :
                        along<0 ? MergeSpace(room,a.speed,b.speed) : room>2) continue;
                    // Leave enough room to steer once the opening arrives.
                    float runway = front-tail-Mathf.Abs(shift)/.24f;
                    if (front>tail && runway<gap)
                    {
                        // Waiting for a merge gap, not pinned against the rider.
                        // Reversing here would steer into the occupied gap.
                        a.reason = Stop.Yield;
                        a.blocker = b;
                        gap = runway;
                        lead = 0;
                    }
                    return true;
                }
            }
            aim = desired;
            return true;
        }

        void Step(Agent a,float dt)
        {
            a.priority -= dt;
            a.adjust -= dt;
            a.shunt -= dt;
            a.steerHold -= dt;
            if (a.reason==Stop.Red || (a.p-a.jamAt).sqrMagnitude>9) { a.jamAt = a.p; a.jam = 0; }
            else if (a.turning || a.committed || a.path.Stop-a.path.s<a.Half.z-1 ||
                a.path.Stop-a.path.s>a.Half.z+8 && (a.reason==Stop.Footprint || a.reason==Stop.Yield || a.reason==Stop.None)) a.jam += dt;
            else a.jam = Mathf.Max(0,a.jam-dt); // an ordinary queue, or waiting its turn at the line
            Squeeze(a);
            bool backing = a.reversing && a.shunt>0;
            a.reversing = false;
            bool yielding = a.reason==Stop.Pedestrian;
            a.reason = Stop.None;
            a.blocker = null;
            Agent priority = null;
            float gap = 80, lead = 0, targetSpeed = a.path.edge.speed/3.6f*a.pace*RainPace(Hub.Rain);
            if (!a.turning) targetSpeed = Mathf.Min(targetSpeed,a.path.BreakerSpeed(a.path.s,a.Half.z));
            if (a.next.edge!=null && a.next.edge.hump>=0)
            {
                float toExit = a.turning ? a.arc*(1-a.u) : a.path.Stop-a.path.s;
                targetSpeed = Mathf.Min(targetSpeed,a.next.BreakerSpeed(a.next.Start-toExit,a.Half.z));
            }
            if (a.type>=6) targetSpeed *= 1-Mathf.Clamp(Relief.Grade(a.p,a.d,a.Half.z)*2.2f,0,.18f);
            Vector3 right = RoadMath.Right(a.d);
            float remain = a.path.Stop-a.path.s;
            // The mapped centre line can itself bend sharply before the node.
            // Keep a bike out of a narrowing side gap alongside a turning bus.
            bool bend = false;
            if (!a.turning && a.path.edge.line.Length>2)
            {
                var look = a.path;
                look.s = Mathf.Min(look.Stop,look.s+Mathf.Clamp(a.speed*1.7f,7,18));
                look.Pose(out _,out var tangent);
                float curve = Vector3.Dot(tangent,a.d);
                bend = curve<.91f;
                if (bend) targetSpeed = Mathf.Min(targetSpeed,curve<.55f ? 3.6f : 5);
            }
            bool approach = !a.turning && remain<36;
            float nose = remain-a.Half.z;
            bool entry = approach && !a.committed && nose<Mathf.Clamp(a.speed*1.2f+a.speed*a.speed/7,12,32);
            if (entry && a.arrival==0) a.arrival = ticks+1;
            bool red = approach && !a.committed && Hub.SignalState(a.path.Exit,a.path.edge.index)!=HR.Core.Light.Green;
            if (approach && !a.committed && !red && nose>0)
            {
                float left = Signals.Main.GreenLeft(a.path.Exit,a.path.edge.index);
                if (left<4 && nose>left*a.speed && nose>1+a.speed*a.speed/10) red = true;
            }
            if (red && remain>a.Half.z) a.held = true;
            if (a.held && !red)
            {
                a.held = false;
                a.reaction = a.speed<.35f ? .18f+a.headway*.45f+a.type*.025f : 0;
            }
            a.reaction -= dt;
            if (entry && !red && nose<4) a.queued += dt;
            bool impatient = a.wait>3 || a.priority>0;
            Agent turningAcross = null;
            bool besideBus = false;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (!b.active || a==b) continue;
                var diff = b.p-a.p;
                diff.y = 0;
                float ahead = Vector3.Dot(diff,a.d);
                if (entry && !red && GiveWay(a,b)) priority = b;
                // A dead end has no junction trim. Let one nose swing across
                // the whole turning head before the parallel queue pulls up.
                if (entry && a.next.edge==a.path.edge && b.path.edge==a.path.edge &&
                    b.path.forward==a.path.forward && b.next.edge==b.path.edge &&
                    (b.committed || b.path.s>a.path.s && b.path.Stop-b.path.s<10 && b.blocker!=a))
                    turningAcross = b;
                if (ahead<=0)
                {
                    // The centre of a stopped bus can be behind us while its
                    // front corner is still in the path of our turn.
                    if (b.type>=6 && b.speed<.5f && ahead> -b.Half.z-a.Half.z && diff.sqrMagnitude<100)
                        besideBus = true;
                    continue;
                }
                float lateral = Mathf.Abs(Vector3.Dot(diff,right));
                float alignment = Vector3.Dot(b.d,a.d);
                // A filtering bike still needs to clear the rear corner of a
                // queued truck after the normal three-second yield expires.
                if (a.squeezing && alignment<.8f) continue;
                if (alignment<.998f && lateral<10 && ahead<22 && (!impatient ||
                    a.priority<=0 && b.type>=6 && alignment>.8f && b.standing>0 && b.blocker!=a))
                {
                    float closing = Mathf.Max(1.2f,a.speed);
                    float when = ConflictTime(diff,a.d*closing-b.d*b.speed,a.d,a.Half,b.d,b.Half);
                    float projection = Mathf.Max(0,b.speed*alignment);
                    // Don't brake for a car pulling away or chase the side of
                    // another vehicle in a bend. Let the leading nose pass first.
                    if (when<2.2f && (alignment<.8f || projection<closing) &&
                        (alignment>.45f || b.committed || !a.committed || b.speed<.5f))
                    {
                        float clear = when*Mathf.Max(.35f,closing-projection)+.34f;
                        if (clear<gap)
                        {
                            gap = clear;
                            lead = projection;
                            a.reason = Stop.Yield;
                            a.blocker = b;
                        }
                    }
                }
                if (lateral>a.Half.x+b.Half.x+.23f) continue;
                // Crossing traffic does not lead this lane. Footprint checks still guard every move.
                if (alignment<.45f && (a.turning || impatient || alignment<-.8f)) continue;
                float free = ahead-a.Half.z-b.Half.z;
                // A vehicle already alongside another is not following its rear.
                // Use the same clearance as the footprint check so two
                // parallel bikes can still roll forward at the tightest gap.
                if (free<0 && alignment>.97f && lateral>a.Half.x+b.Half.x+.08f) continue;
                if (free<gap) { a.reason = Stop.Leader; a.blocker = b; gap = free; lead = Mathf.Max(0,b.speed*alignment); }
            }

            Vector3 rel = rider-a.p;
            bool shared = RoadSurface.Connected(a.p,rider);
            rel.y = 0;
            float front = shared ? Vector3.Dot(rel,a.d) : float.NegativeInfinity;
            float side = shared ? Mathf.Abs(Vector3.Dot(rel,right)) : float.PositiveInfinity;
            if (front>0 && side<a.Half.x+riderHalf.x+(a.squeezing && Hub.PlayerSpeed<.5f ? -.35f : impatient ? .12f : .5f) && front-a.Half.z-riderHalf.z<gap
                && (!a.committed || Hub.PlayerSpeed>.5f))
            {
                a.reason = Stop.Rider; a.blocker = null;
                gap = front-a.Half.z-riderHalf.z;
                lead = Mathf.Max(0,Hub.PlayerSpeed*Vector3.Dot(heading,a.d));
                if (gap<6 && hornDelay<0) { horn = .3f; hornDelay = 2.4f; }
            }
            float old = a.speed;
            bool detour = Detour(a,right,front,out float aim,ref gap,ref lead,ref targetSpeed);
            a.change -= dt;
            if (!red && a.wait>3 && a.change<=0 && a.next.edge!=null && (entry || a.turning)
                && (a.turning || !ExitFree(a)))
            {
                Divert(a);
                a.change = 3;
            }
            if (a.passing>0 && (a.passing-=dt)<=0 && !CanRejoin(a,right))
            {
                // A queue may have barely moved since the first gap opened.
                // Stay on the seam until the whole bike has passed the bus,
                // even when it waits for another pickup in front of it.
                a.passing = .6f;
                a.change = Mathf.Max(a.change,a.passing);
            }
            // A bus can pull alongside after the initial shoulder check. Pause
            // the inward steering as well as the original merge in that case.
            if (a.Small && !a.turning && !detour && a.passing<=0 && Mathf.Abs(a.offset-a.sway)>.25f &&
                a.adjust<=0 && !CanRejoin(a,right))
            {
                a.filter = a.offset;
                a.passing = .4f;
                a.passSpeed = Mathf.Max(3.5f,old);
                a.lateralSpeed = 0;
            }
            // Leave the adjacent lane available for the detour. Filtering into
            // this gap forces a second steering reversal a few metres later.
            bool passingRider = Hub.PlayerSpeed<=.5f && front> -10 && front<45 && front<=remain && side<6 &&
                Vector3.Dot(a.d,heading)>.8f;
            if (!bend && !detour && !passingRider && a.pickup<0 && !a.departing && !a.committed && !a.turning && remain>(a.Small ? 9 : 15)
                && a.reason==Stop.Leader && gap<20 && lead<old+2 && a.change<=0 && a.type<6 && a.adjust<=0)
                Pass(a,right,lead,red);
            // Skip a hail if parked traffic prevented the auto from pulling in.
            if (a.type==0 && a.pickup>=0 && a.pickup-a.path.s<6 &&
                RoadMath.LaneOffset(a.path.edge,a.path.lane)+a.offset+a.path.edge.width*.5f-a.Half.x>.55f)
                a.pickup = -1;
            if (a.pickup>=0 && a.pickup-a.path.s<34)
            {
                float toKerb = a.pickup-a.path.s;
                if (toKerb<gap) { a.reason = Stop.Pickup; a.blocker = null; gap = toKerb; lead = 0; }
                if (toKerb<1.45f && old<.1f && (a.dwell+=dt)>=a.pause)
                {
                    if (a.type==6) { busStops++; PlanStop(a); }
                    else { autoStops++; a.pickup = -1; }
                    a.departing = true;
                }
            }
            // The door closes on time. If a filtering bike is pinned alongside,
            // roll ahead along the kerb to make a gap before steering out.
            if (a.departing)
            {
                if (CanRejoin(a,right)) { a.departing = false; a.filter = a.sway; }
                else { a.filter = a.offset; targetSpeed = Mathf.Min(targetSpeed,2); }
            }
            // The painted zebra is 1.2 to 4.2 m upstream of the junction trim.
            // Leave the zebra clear. Bikes can fill the space between it and the
            // first row of cars, spreading across the seams and the kerb lane.
            float inset = a.Small ? 4.5f : 7.2f;
            float lineGap = red && a.path.edge.Major && a.path.edge.length>=24 && nose>inset+a.speed*a.speed/10 ? nose-inset : nose;
            if (turningAcross!=null && !red)
            {
                priority = turningAcross;
                lineGap -= Mathf.Min(10,turningAcross.Half.z*2+2);
            }
            if ((red || entry) && lineGap<gap)
            {
                Stop reason = red ? Stop.Red : a.next.edge==null ? Stop.NoExit :
                    priority!=null ? Stop.Yield : !ExitFree(a) ? Stop.Exit : Stop.None;
                if (reason!=Stop.None)
                {
                    a.reason = reason;
                    a.blocker = reason==Stop.Yield ? priority : reason==Stop.Exit ? obstacle : null;
                    gap = lineGap;
                    lead = 0;
                }
                else if (turningAcross==null && MayClaim(a,nose)) a.committed = true;
            }
            else if (entry && !red && priority==null && turningAcross==null && lead>2 && MayClaim(a,nose) && ExitFree(a)) a.committed = true;
            // Something else stopped it short of the line, so the claim lapses.
            else if (approach && a.committed && nose>.1f && old<.1f) a.committed = false;
            float pedestrian = Walkers.Main.Gap(a.p,a.d,a.Half,gap);
            if (pedestrian<gap)
            {
                if (!yielding) yields++;
                a.reason = Stop.Pedestrian;
                a.blocker = null;
                gap = pedestrian;
                lead = 0;
            }
            float target = targetSpeed;
            if (a.next.edge!=null && !float.IsInfinity(a.cornerSpeed))
                target = Mathf.Min(target,Mathf.Sqrt(a.cornerSpeed*a.cornerSpeed+4*Mathf.Max(0,remain-3)));
            if (a.turning || remain<8) target = Mathf.Min(target,a.next.edge==a.path.edge ? 2 : 8);
            if (a.committed && shared && Hub.PlayerSpeed<=.5f && rel.sqrMagnitude<64) target = Mathf.Min(target,2);
            if (a.reaction>0) { a.reason = Stop.Reaction; a.blocker = null; }
            if (a.passing>0 && a.Small) target = Mathf.Min(target,a.passSpeed);
            bool busFollowing = a.type==6 && a.reason==Stop.Leader && Vector3.Dot(a.d,a.blocker.d)>.95f;
            a.speed = Cruise(old,a.reaction>0 ? 0 : target,busFollowing ? gap-.55f : gap,lead,dt,
                RainGap(a.headway,Hub.Rain),ref a.acceleration);
            // Hold the brake at the line. Chasing the final centimetres of the
            // 1.1 m stopping gap can pin two bikes side by side until green.
            if (a.reaction>0 && old==0 || a.reason==Stop.Red && old<.1f && nose<1.35f)
            {
                a.speed = 0;
                a.acceleration = 0;
            }
            if (a.reason==Stop.Red || a.reason==Stop.Exit || a.reason==Stop.Yield && a.blocker==priority && !a.committed)
                a.speed = Mathf.Min(a.speed,Mathf.Max(0,nose-.05f)/dt);
            a.stalled = old<.1f ? a.stalled+dt : 0;
            bool blockedByRider = a.reason==Stop.Rider && nose>9 && Hub.PlayerSpeed<.5f;
            a.wait = (old<.5f || a.shunt>0 && a.adjust>0) && (!red || blockedByRider) ? a.wait+dt : 0;
            if (a.wait>25 && OutOfView(-rel,heading) && (!Hub.Camera || Vector3.Dot(Hub.Camera.transform.position-Relief.Lift(a.p),Hub.Camera.transform.forward)>0))
            {
                recycled++;
                Disable(a);
                return;
            }
            bool steerEarly = a.committed && (a.next.edge==a.path.edge || shared && Hub.PlayerSpeed<.5f && rel.sqrMagnitude<100);
            if (!a.turning && remain<=a.speed*dt+(steerEarly ? a.Half.z : 0) && a.next.edge!=null && !red && gap>0)
                Curve(a);

            float step = a.speed*dt;
            Vector3 p,d,further;
            float offset = a.offset;
            if (a.turning)
            {
                float t = Mathf.Min(1,a.u+step/a.arc);
                Vector3 x = Vector3.Lerp(a.a,a.b,t), y = Vector3.Lerp(a.b,a.c,t), z = Vector3.Lerp(a.c,a.end,t);
                Vector3 v = Vector3.Lerp(x,y,t), w = Vector3.Lerp(y,z,t);
                p = Vector3.Lerp(v,w,t);
                d = (w-v).normalized;
                t = Mathf.Min(1,t+a.speed*Foresight/a.arc);
                x = Vector3.Lerp(a.a,a.b,t);
                y = Vector3.Lerp(a.b,a.c,t);
                z = Vector3.Lerp(a.c,a.end,t);
                further = Vector3.Lerp(y,z,t)-Vector3.Lerp(x,y,t);
            }
            else
            {
                var l = a.path;
                l.s += step;
                l.Pose(out p,out d);
                var onward = l;
                onward.s += a.speed*Foresight;
                onward.Pose(out _,out further);
                if (a.adjust<=0 && a.passing<=0 && !a.departing) a.filter = a.sway;
                if (a.pickup>=0 && a.pickup-l.s<26)
                    a.filter = Mathf.Min(0,-l.edge.width*.5f-RoadMath.LaneOffset(l.edge,0)+a.Half.x+.18f);
                float targetOffset = a.filter;
                // Even on a painted divider, stay on the left while passing.
                targetOffset = RoadOffset(l,a.Half.x,targetOffset);
                // A stationary driver cannot translate sideways to change lanes.
                float wanted = detour ? aim : targetOffset;
                // Going back to the middle of the lane is no hurry. Only a pass,
                // an obstacle or a stop at the kerb needs a quick hand.
                bool calm = !detour && a.passing<=0 && a.adjust<=0 && a.pickup<0 && !a.departing;
                float haste = calm ? .7f : 1.4f;
                float lateralRate = Mathf.Clamp((wanted-offset)*haste*2,-haste,haste);
                a.lateralSpeed = Mathf.MoveTowards(a.lateralSpeed,lateralRate,dt*2.1f);
                float sweep = Mathf.Min(dt*Mathf.Abs(a.lateralSpeed),SteeringLimit(a.Small,step));
                if (a.speed>=.3f && a.lateralSpeed*lateralRate>0)
                    offset = Steer(offset,wanted,sweep,!detour && a.steerHold>0 ? a.steerSide : 0);
                p += RoadMath.Right(d)*offset;
            }
            if (d.sqrMagnitude<.5f) d = a.d;
            if (further.sqrMagnitude<.000001f) further = d;
            Track(a,ref p,ref d,further,step,dt);
            bool filtering = a.Small && a.passing>0;
            if (!a.turning && (filtering || besideBus && a.type<6))
            {
                // Stay parallel until the rear clears. Leave extra steering
                // room across the nose of a bus stopped on an oblique road.
                for (int i=0; i<count; i++)
                {
                    var b = neighbours[i];
                    if (b.type<6 || b.turning) continue;
                    var diff = b.p-a.p;
                    bool corner = b.speed<.5f && Vector3.Dot(diff,a.d)<=0;
                    if (!corner && !filtering || Vector3.Dot(a.d,b.d)<(corner ? .8f : .94f)) continue;
                    var across = RoadMath.Right(b.d);
                    float space = Vector3.Dot(diff,across);
                    if (Mathf.Abs(Vector3.Dot(diff,b.d))>a.Half.z+b.Half.z+1 ||
                        Mathf.Abs(space)>a.Half.x+b.Half.x+(corner ? 1.2f : .45f) || space*Vector3.Dot(d,across)<=0) continue;
                    float rateLimit = Mathf.Min(1.6f,a.speed/Mathf.Max(.8f,a.Half.z*.78f));
                    d = Vector3.RotateTowards(a.d,b.d,dt*rateLimit,0);
                    if (!corner) p = a.p+d*step;
                    a.steerRate = 0;
                    break;
                }
            }
            bool nudge = false, refit = false;
            if (!Clear(a,p,d,.08f))
            {
                var conflict = obstacle;
                // If only the proposed lateral move or rotation is blocked, keep
                // rolling in the current lane instead of interlocking side by side.
                var straight = a.p+a.d*step;
                if (step>0 && (!a.turning || a.wait>1 && Vector3.Dot(a.end-a.p,a.d)>.2f)
                    && Vector3.Dot(a.d,d)>.99f && Clear(a,straight,a.d,.08f))
                {
                    p = straight;
                    refit = a.turning;
                    d = a.d;
                    offset = a.offset;
                    a.filter = offset;
                }
                else
                {
                    // A pedestrian's reserved path and the rider can intrude
                    // across the turn after the longitudinal check. Keep their
                    // right of way until the path clears, including during a shunt.
                    a.reason = conflict!=null ? Stop.Footprint :
                        Contact(p,rider,d,a.Half,heading,riderHalf,.08f) ? Stop.Rider : Stop.Pedestrian;
                    a.blocker = conflict;
                    a.speed = 0;
                    a.acceleration = 0;
                    step = 0;
                    if (a.reason==Stop.Pedestrian || (a.wait<1.25f && a.adjust<=0) || red && !blockedByRider) return;
                    nudge = true;
                }
            }
            else if (!a.squeezing && (!red || blockedByRider) && (a.wait>2.5f || a.adjust>0) && (a.speed<.1f || a.shunt>0 && a.adjust>0 && a.speed<.8f) &&
                (a.reason==Stop.Rider || a.reason==Stop.Exit && a.blocker==null || a.reason==Stop.Leader && (a.priority>0 ||
                a.blocker.standing>2 && Vector3.Dot(a.d,a.blocker.d)<.8f))) nudge = true;
            if (backing && !a.squeezing && !red && a.reason!=Stop.Pedestrian) nudge = true;
            if (nudge)
            {
                a.speed = old;
                if (!EaseAside(a,a.blocker,ref p,ref d,ref offset,dt)) { a.speed = 0; return; }
                step = 0;
                float advance = Vector3.Dot(p-a.p,a.d);
                a.reversing = advance<0;
                a.speed = Mathf.Abs(advance)/dt;
            }
            if (!a.turning)
            {
                if (approach && Hub.Signalled(a.path.Exit,a.path.edge.index))
                {
                    var line = a.path;
                    line.s = line.Stop;
                    line.Pose(out var point,out var forward);
                    if (Vector3.Dot(a.p+a.d*a.Half.z-point,forward)<0 &&
                        Vector3.Dot(p+d*a.Half.z-point,forward)>=0)
                    {
                        if (Hub.SignalState(line.Exit,line.edge.index)!=HR.Core.Light.Green) { a.speed = 0; a.reason = Stop.Red; a.blocker = null; a.committed = false; return; }
                        if (monitor)
                        {
                            crossings++;
                            if (Hub.SignalState(line.Exit,line.edge.index)==HR.Core.Light.Red) violations++;
                        }
                        a.committed = true;
                    }
                }
            }
            if (a.turning)
            {
                if (nudge || refit)
                {
                    a.p = p;
                    a.offset = offset;
                    Curve(a);
                }
                if (!refit) a.u += step/a.arc;
                if (a.u>=1)
                {
                    a.path = a.next;
                    p.y = a.path.edge.level;
                    PlanStop(a);
                    PlanExit(a,a.after.edge!=null ? a.after : Choose(a,a.path));
                    // The nose may already be past the line of a short connector.
                    a.committed = a.next.edge!=null && a.next.edge!=a.path.edge && Claims(a.path.Stop-a.path.s-a.Half.z,a.speed) &&
                        !Hub.Signalled(a.path.Exit,a.path.edge.index) && ExitFree(a);
                    a.arrival = 0;
                    a.queued = 0;
                    a.turning = false;
                    a.passing = 0;
                    a.offset = a.arrivalOffset;
                    a.filter = a.sway;
                }
            }
            else
            {
                if (!red && EntersJunction(nose,step) && !Hub.Signalled(a.path.Exit,a.path.edge.index)) a.committed = true;
                a.path.s += step;
                a.backed = Mathf.Max(0,a.backed-step);
                if (Mathf.Abs(offset-a.offset)>.001f)
                {
                    a.steerSide = Mathf.Sign(offset-a.offset);
                    a.steerHold = 4;
                }
                a.offset = offset;
            }
            var movement = p-a.p;
            movement.y = 0;
            if (nudge && Mathf.Abs(Vector3.Dot(movement,right))>.001f)
            {
                a.steerSide = Mathf.Sign(Vector3.Dot(movement,right));
                a.steerHold = 4;
            }
            float distance = movement.magnitude;
            a.travel += Vector3.Dot(movement,a.d)<0 ? -distance : distance;
            float roll = Vector3.Dot(movement,a.d);
            float yaw = nudge && Mathf.Abs(roll)>.001f ?
                Mathf.Atan(Mathf.Clamp(Vector3.Dot(movement,right)/roll,-.2f,.2f))*Mathf.Rad2Deg : 0;
            float previousYaw = a.yaw;
            // Every small move back and forth asks for the other side. The body
            // follows slowly, or it would wag like a tail.
            a.yaw = Mathf.MoveTowards(previousYaw,yaw,dt*14);
            float rate = (Vector3.Dot(d,right)+(a.yaw-previousYaw)*Mathf.Deg2Rad)/dt;
            a.steering = Mathf.Lerp(a.steering,Mathf.Clamp(rate*.85f,-1,1),dt*9);
            if (a.Small) a.lean = Mathf.Lerp(a.lean,Mathf.Clamp(-rate*a.speed*4,-17,17),dt*6);
            if (a.p.y!=p.y) a.body.position = p; // never interpolate a sixty metre storey change
            else if (nudge || a.p!=p) a.body.MovePosition(p);
            if (a.d!=d) a.body.MoveRotation(Quaternion.LookRotation(d));
            a.p = p;
            a.d = d;
            // Keep physics and brake lamps at full rate. Only distant wheel
            // animation can wait a few ticks, with the elapsed time carried over.
            bool braking = a.speed<old-.03f;
            a.animationTime += dt;
            if (braking!=a.braking || (a.travel!=0 || old>0) && (rel.sqrMagnitude<55*55 || ((ticks+a.id)&3)==0 || a.speed==0))
            {
                a.model.root.localRotation = Quaternion.Euler(0,a.yaw,a.lean);
                a.model.Animate(a.travel/a.animationTime,a.steering,braking,a.animationTime);
                a.braking = braking;
                a.animationTime = a.travel = 0;
            }
            else if (a.speed==0) a.animationTime = 0;
        }

        public static float RoadOffset(Lane l,float half,float desired)
        {
            float origin = -RoadMath.LaneOffset(l.edge,l.lane);
            float margin = half+.09f;
            float min = origin-l.edge.width*.5f+margin;
            float max = origin+(l.edge.oneway ? l.edge.width*.5f : 0)-margin;
            return min>max ? (min+max)*.5f : Mathf.Clamp(desired,min,max);
        }

        // Check both seams before committing. A bike can stay between lanes
        // through a queue without claiming a new exit for every car it passes.
        public static float FilterLine(Lane l,float half,int sign)
        {
            float origin = RoadMath.LaneOffset(l.edge,l.lane);
            int next = l.lane+sign;
            if (next<0) return -l.edge.width*.5f+half+.13f-origin;
            if (next>=l.edge.lanes) return RoadOffset(l,half,l.edge.width);
            return (RoadMath.LaneOffset(l.edge,next)-origin)*.5f;
        }

        bool Filter(Agent a,Vector3 right,int sign,float lead,bool red)
        {
            var l = a.path;
            float seam = FilterLine(l,a.Half.x,sign);
            if (Mathf.Abs(seam-a.offset)<.55f) return false;
            if (a.steerHold>0 && (seam-a.offset)*a.steerSide<0) return false;
            var target = a.p+right*(seam-a.offset);
            if (!Clear(a,target,a.d,.14f)) return false;
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (b==a || !b.active || Vector3.Dot(a.d,b.d)<.75f) continue;
                var diff = b.p-target;
                float corner = b.Half.z*Mathf.Abs(Vector3.Dot(right,b.d));
                if (Mathf.Abs(Vector3.Dot(diff,right))>a.Half.x+b.Half.x+corner+.15f) continue;
                float along = Vector3.Dot(diff,a.d);
                float free = Mathf.Abs(along)-a.Half.z-b.Half.z;
                if (along>=0 ? free<Mathf.Max(b.type>=6 ? 12 : 5,a.speed*1.2f) || b==a.blocker :
                    !MergeSpace(free,a.speed,b.speed)) return false;
            }
            a.filter = seam;
            a.passSpeed = lead+2.4f+a.headway*1.45f;
            a.change = a.passing = red ? 12 : 7;
            if (l.lane==0 && sign<0) kerbFilters++;
            filters++;
            return true;
        }

        void Pass(Agent a,Vector3 right,float lead,bool red)
        {
            var l = a.path;
            a.change = .55f;
            if (a.Small && lead<4)
            {
                int side = (a.id&1)==0 ? -1 : 1;
                if (Filter(a,right,side,lead,red) || Filter(a,right,-side,lead,red)) return;
            }
            if (l.edge.lanes<2 || l.Stop-l.s<20 || red || a.speed<1 || lead>a.speed-.65f) return;
            int lane = l.lane+1<l.edge.lanes ? l.lane+1 : l.lane-1;
            float shift = RoadMath.LaneOffset(l.edge,lane)-RoadMath.LaneOffset(l.edge,l.lane);
            if (a.stalled>4 && l.lane>0 && lane>l.lane && !Clear(a,a.p+right*shift,a.d,.5f))
            {
                lane = l.lane-1;
                shift = RoadMath.LaneOffset(l.edge,lane)-RoadMath.LaneOffset(l.edge,l.lane);
            }
            a.change = 3;
            if (a.steerHold>0 && (shift-a.offset)*a.steerSide<0) return;
            if (Mathf.Abs(a.offset-a.sway)>.15f && a.stalled<4) return;
            var target = a.p+right*(shift-a.offset);
            if (!Clear(a,target,a.d,a.stalled>4 ? .2f : 1)) return;
            // Leave a braking gap for a faster vehicle already in the target lane.
            for (int i=0; i<count; i++)
            {
                var b = neighbours[i];
                if (a==b || Vector3.Dot(a.d,b.d)<.75f) continue;
                var diff = target-b.p;
                if (Mathf.Abs(Vector3.Dot(diff,right))>a.Half.x+b.Half.x+.25f) continue;
                float behind = Vector3.Dot(diff,a.d);
                float free = Mathf.Abs(behind)-a.Half.z-b.Half.z;
                if (behind>0 ? free<1+b.speed*.7f || !MergeSpace(free,a.speed,b.speed) :
                    free<1+a.speed*.7f || !MergeSpace(free,b.speed,a.speed)) return;
            }
            l.lane = lane;
            a.change = 9;
            passes++;
            a.path = l;
            a.offset -= shift;
            a.filter = a.sway;
            PlanExit(a,Choose(a,a.path));
        }

        static void Curve(Agent a)
        {
            if (!a.turning) { a.offset = 0; a.adjust = 0; }
            a.committed = a.turning = true;
            a.u = 0;
            a.next.s = Mathf.Max(a.next.s,a.next.Start);
            if (a.next.edge==a.path.edge)
                a.next.s = Mathf.Min(a.next.Stop,a.next.Start+a.Half.z);
            a.next.Pose(out a.end,out var dir);
            // Bend the connector in XZ on the incoming storey. Step switches
            // the rigidbody once, at the start of the outgoing lane.
            a.end.y = a.p.y;
            // Untrimmed continuations can be shorter than the lateral lane offset.
            // Carry the offset across instead of steering broadside into a neighbour.
            a.arrivalOffset = 0;
            float along = Vector3.Dot(a.end-a.p,dir);
            var across = RoadMath.Right(dir);
            float shift = Vector3.Dot(a.p-a.end,across);
            // Nor does a road that only gets wider need a swerve at the joint.
            bool straightOn = along<9 && Mathf.Abs(shift)<.9f && Vector3.Dot(a.d,dir)>.96f;
            if ((straightOn || along<2 && Vector3.Dot(a.d,dir)>.65f) && a.next.edge!=a.path.edge)
            {
                a.arrivalOffset = shift;
                a.end += across*a.arrivalOffset+dir*Mathf.Max(0,.1f-along);
            }
            a.a = a.p;
            a.arc = Mathf.Max(.2f,Vector3.Distance(a.a,a.end)*1.1f);
            a.b = a.a+a.d*(a.arc*(a.adjust>0 ? .12f : .36f));
            a.c = a.end-dir*(a.arc*.36f);
        }
    }
}
