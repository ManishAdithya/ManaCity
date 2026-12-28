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
        public int nearMisses;
        public float horn, density;
        readonly System.Random random = new(449);
        readonly HashSet<RoadEdge> nearby = new();
        readonly List<RoadEdge> roads = new(), corridor = new();
        Agent[] fleet = new Agent[116];
        Vector3 centre, rider, heading, riderHalf;
        int capacity, cursor, crossings, violations, over30, over60, recycled, visible, overlaps;
        int ticks, duration, cycles, resolved, scan;
        long elapsedTicks, allocated;
        float longest, movingMetres;
        double metres;
        bool monitor, trace, parked;
        enum Stop { None, Red, Yield, Leader, Footprint, NoExit, Rider, Pickup, Reaction, Exit }
        Agent obstacle;
        readonly Dictionary<Vector2Int,Agent> grid = new(192);
        readonly List<Agent> neighbours = new(116);
        readonly List<Vector3> stops = new();
        static Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x/36),Mathf.FloorToInt(p.z/36));
        void Index(Agent a)
        {
            var cell = Cell(a.p);
            grid.TryGetValue(cell,out a.link);
            grid[cell] = a;
        }
        void Around(Vector3 p)
        {
            neighbours.Clear();
            var cell = Cell(p);
            for (int x=-1; x<=1; x++)
            for (int z=-1; z<=1; z++)
                if (grid.TryGetValue(new(cell.x+x,cell.y+z),out var a))
                    for (; a!=null; a=a.link) if (a.active) neighbours.Add(a);
        }
        struct Snapshot
        {
            public bool active;
            public Vector3 position, direction;
            public float speed;
        }
        Snapshot[] tape;
        bool showingReplay;

        internal void AllocateTape(int frames) => tape = new Snapshot[frames*fleet.Length];

        internal void Record(int frame)
        {
            for (int i=0; i<fleet.Length; i++)
            {
                var a = fleet[i];
                tape[frame*fleet.Length+i] = new Snapshot { active=a.active, position=a.p, direction=a.d, speed=a.speed };
            }
        }

        internal void Playback(int frame)
        {
            showingReplay = frame>=0;
            for (int i=0; i<fleet.Length; i++)
            {
                var a = fleet[i];
                Snapshot shot = showingReplay ? tape[frame*fleet.Length+i] :
                    new Snapshot { active=a.active, position=a.p, direction=a.d, speed=a.speed };
                if (a.body.gameObject.activeSelf!=shot.active) a.body.gameObject.SetActive(shot.active);
                if (!shot.active) continue;
                a.body.position = shot.position;
                a.body.rotation = Quaternion.LookRotation(shot.direction);
                a.model.Animate(shot.speed,0,false,Time.fixedDeltaTime);
            }
        }
        float hornDelay;

        sealed class Agent
        {
            public Rigidbody body;
            public Agent link, blocker;
            public int id, visit;
            public bool cycle;
            public Stop reason;
            public float standing, delay;
            public float pickup, dwell, reaction, stalled;
            public bool held;
            public Vehicle model;
            public int type;
            public bool active, turning, close;
            public Lane path, next;
            public float speed, pace, sway, offset, filter, change, wait, u, arc;
            public Vector3 p, d, a, b, c, end;
            public Vector3 Half => model.half;
            public bool Small => type == 1 || type == 2;
        }

        public void Begin(WorldData w)
        {
            Main = this;
            string check = Streets.Arg("-checkTraffic");
            monitor = check!=null;
            parked = monitor && Streets.Arg("-parkTraffic")!=null;
            trace = Streets.Arg("-trafficTrace")!=null;
            if (!int.TryParse(check,out duration) || duration<1) duration = 180;
            foreach (var point in w.points)
                if (point.kind=="bus_stop") stops.Add(new Vector3(point.x,0,point.z));
            if (Hub.Off("traffic")) fleet = System.Array.Empty<Agent>();
            for (int i=0; i<fleet.Length; i++)
            {
                int type = (i%20) switch { 0 => 6, 1 => 7, 2 => 5, 3 => 4, <6 => 3, <11 => 0, <16 => 1, _ => 2 };
                var obj = new GameObject(VehicleIds.Traffic[type]) { layer=Layers.Traffic };
                obj.transform.SetParent(transform,false);
                obj.SetActive(false);
                var a = fleet[i] = new Agent { id=i, type=type, model=new Vehicle(obj.transform,type,false),
                    pace=.5f+(float)random.NextDouble()*.24f };
                a.sway = ((float)random.NextDouble()*2-1)*(a.Small ? .75f : .18f);
                a.body = obj.AddComponent<Rigidbody>();
                a.body.isKinematic = true;
                a.body.interpolation = RigidbodyInterpolation.Interpolate;
                var box = obj.AddComponent<BoxCollider>();
                box.center = Vector3.up*a.Half.y;
                box.size = a.Half*2;
            }
            Refresh(Hub.Player.position);
        }

        public void Restart()
        {
            grid.Clear();
            foreach (var a in fleet) if (a.active) Disable(a);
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
            foreach (var place in Streets.Map.landmarks)
                if ((new Vector3(place.x,0,place.z)-p).sqrMagnitude<180*180) activity++;
            capacity = Mathf.Min(fleet.Length,44+(Streets.Map.Nearest(p).edge.Major ? 45 : 0)+Mathf.Min(27,activity*3));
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
                float near = Mathf.Max(0,(mid-p).magnitude-e.length*.5f);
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

        static void Disable(Agent a)
        {
            a.active = false;
            a.body.gameObject.SetActive(false);
        }

        void Spawn(Agent a,bool initial)
        {
            for (int trial=0; trial<12 && roads.Count>0; trial++)
            {
                var e = corridor.Count>0 && random.Next(100)<70 ? corridor[random.Next(corridor.Count)] : roads[random.Next(roads.Count)];
                if (a.type>=6 && (!e.Major || e.length<14)) continue;
                var l = new Lane { edge=e, forward=e.oneway || random.Next(2)==0, lane=random.Next(e.lanes) };
                l.s = Mathf.Lerp(l.Start,l.Stop,(float)random.NextDouble());
                l.Pose(out var p,out var d);
                float range = (p-rider).sqrMagnitude;
                if (range>215*215 || range<40*40 || (!initial && range<145*145 && Vector3.Dot(p-rider,heading)>0)) continue;
                if (l.Stop-l.s<a.Half.z+1 || l.s-l.Start<a.Half.z) continue;
                Around(p);
                if (!Clear(a,p,d,1.4f)) continue;
                a.path = l;
                a.speed = e.speed*a.pace/4.5f;
                a.offset = a.u = a.wait = a.change = 0;
                a.filter = a.sway;
                a.close = a.turning = false;
                a.p = p;
                a.d = d;
                a.active = true;
                a.next = Choose(a);
                a.reaction = a.stalled = 0;
                a.held = false;
                a.blocker = null;
                a.delay = a.standing = 0;
                PlanStop(a);
                Index(a);
                a.body.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));
                a.body.gameObject.SetActive(true);
                return;
            }
        }

        Lane Choose(Agent a)
        {
            var l = a.path;
            var node = Streets.Map.world.nodes[l.Exit];
            Vector3 dir = -RoadMath.DirectionFrom(l.edge,!l.forward);
            float best = float.NegativeInfinity;
            Lane result = default;
            foreach (int index in node.edges)
            {
                var e = Streets.Map.world.edges[index];
                bool forward = e.a==l.Exit;
                if (e==l.edge || (!forward && e.oneway) || (a.type==6 && !e.Major) || e.length<.1f) continue;
                float score = Vector3.Dot(dir,RoadMath.DirectionFrom(e,forward)) + (float)random.NextDouble()*.95f
                    + (e.Major ? .25f : 0) + (e.cls==l.edge.cls ? .5f : 0);
                if (score<=best) continue;
                best = score;
                result = new Lane { edge=e, forward=forward, lane=Mathf.Min(l.lane,e.lanes-1) };
            }
            return result;
        }

        // Separation along the four local axes of two oriented footprints.
        static bool Separated(Vector3 diff,Vector3 axis,Vector3 h,Vector3 d,Vector3 k,float pad)
            => Mathf.Abs(Vector3.Dot(diff,axis)) > h.z+pad+Mathf.Abs(Vector3.Dot(axis,d))*k.z
                +Mathf.Abs(Vector3.Dot(axis,RoadMath.Right(d)))*k.x;

        static bool Touch(Vector3 diff,Vector3 d,Vector3 h,Vector3 f,Vector3 k,float pad)
        {
            if (diff.sqrMagnitude>196) return false;
            return !Separated(diff,d,h,f,k,pad) && !Separated(diff,f,k,d,h,pad)
                && !Separated(diff,RoadMath.Right(d),new Vector3(0,0,h.x),f,k,pad)
                && !Separated(diff,RoadMath.Right(f),new Vector3(0,0,k.x),d,h,pad);
        }

        bool Clear(Agent a,Vector3 p,Vector3 d,float pad)
        {
            obstacle = null;
            if (Touch(p-rider,d,a.Half,heading,riderHalf,pad)) return false;
            foreach (var b in neighbours)
                if (b!=a && b.active && Touch(p-b.p,d,a.Half,b.d,b.Half,pad)) { obstacle = b; return false; }
            return true;
        }

        public static float Follow(float speed,float desired,float gap,float leader,float dt)
        {
            float safe = 1.1f+Mathf.Max(0,speed*.95f+speed*(speed-leader)/7);
            float ratio = speed/Mathf.Max(.1f,desired);
            float spacing = safe/Mathf.Max(.1f,gap);
            float accel = Mathf.Max(-7,2.7f*(1-ratio*ratio*ratio*ratio-spacing*spacing));
            return Mathf.Clamp(speed+accel*dt,0,Mathf.Max(0,gap-.25f)/dt);
        }

        void FixedUpdate()
        {
            if (fleet.Length==0 || showingReplay || !Hub.WorldReady()) return;
            long start = monitor ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            long bytes = monitor ? System.GC.GetAllocatedBytesForCurrentThread() : 0;
            rider = Hub.Player.position;
            heading = Hub.Player.forward;
            riderHalf = Rider.Main.model.half;
            if ((rider-centre).sqrMagnitude>1600) Refresh(rider);
            float dt = Time.fixedDeltaTime;
            hornDelay -= dt;
            horn = Mathf.Max(0,horn-dt);
            density = 0;
            grid.Clear();
            foreach (var a in fleet) if (a.active) Index(a);
            for (int i=0; i<2; i++)
            {
                var a = fleet[cursor++%capacity];
                if (!a.active) Spawn(a,false);
            }
            foreach (var a in fleet)
            {
                if (!a.active) continue;
                float dist = (a.p-rider).sqrMagnitude;
                if (dist>220*220) { Disable(a); continue; }
                if (dist<35*35) density += .08f;
                Around(a.p);
                Vector3 before = a.p;
                Step(a,dt);
                if (monitor && a.active)
                {
                    float travel = Vector3.Distance(before,a.p);
                    metres += travel;
                    if (ticks*dt>=duration-10) movingMetres += travel;
                    a.standing = travel<dt*.1f ? a.standing+dt : 0;
                }
            }
            if (!monitor) return;
            allocated += System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            elapsedTicks += System.Diagnostics.Stopwatch.GetTimestamp()-start;
            Observe(dt);
        }

        public static bool OutOfView(Vector3 relative,Vector3 forward)
            => relative.sqrMagnitude>215*215 || Vector3.Dot(relative,forward)<-65;

        void Observe(float dt)
        {
            ticks++;
            foreach (var a in fleet)
            {
                if (!a.active) continue;
                Around(a.p);
                foreach (var b in neighbours)
                    if (b.id>a.id && Touch(a.p-b.p,a.d,a.Half,b.d,b.Half,0)) overlaps++;
                if (a.standing==0) { a.delay = 0; continue; }
                var root = a;
                for (int i=0; i<fleet.Length && root.blocker!=null && root.blocker.active && root.blocker.standing>0; i++)
                    root = root.blocker;
                a.delay = root.reason==Stop.Red ? 0 : a.delay+dt;
                longest = Mathf.Max(longest,a.delay);
                if (a.delay>=30 && a.delay-dt<30) over30++;
                if (a.delay>=60 && a.delay-dt<60) over60++;
                if (trace && a.standing>=1 && (a.standing-dt<1 || (int)(a.standing/5)>(int)((a.standing-dt)/5)))
                    Debug.Log($"HR WAIT t={ticks*dt:F1} id={a.id} type={a.type} for={a.standing:F1} nonred={a.delay:F1} {a.reason} by={a.blocker?.id} root={root.reason} edge={a.path.edge.index}:{a.path.lane} remain={a.path.Stop-a.path.s:F1} turn={a.turning} next={a.next.edge?.index} at={a.p} rider={Vector3.Distance(a.p,rider):F1}");
            }
            if (ticks%25==0) ScanCycles();
            if (ticks<Mathf.RoundToInt(duration/dt)) return;
            Debug.Log($"HR CHECK stop lines {(crossings>0 && violations==0 ? "PASS" : "FAIL")} crossings {crossings} on red {violations}");
            Debug.Log($"HR CHECK flow at {duration}s {(movingMetres>300 && over60==0 && visible==0 && overlaps==0 ? "PASS" : "FAIL")} stalled over 60s {over60} recycled {recycled} final 10s {movingMetres:F0} vehicle-metres {Census()}");
            Debug.Log($"HR CHECK traffic longestNonRed {longest:F2} over30 {over30} over60 {over60} cycles {cycles} resolved {resolved} recycledInView {visible} overlaps {overlaps} vehicleMetres {metres:F0} msPerStep {elapsedTicks*1000.0/System.Diagnostics.Stopwatch.Frequency/ticks:F4} bytes {allocated}");
            monitor = false;
            Time.timeScale = 1;
            if (Application.isBatchMode) Application.Quit();
        }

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
                if (!key.cycle)
                {
                    cycles++;
                    if (trace) Debug.Log($"HR CYCLE id={key.id} {key.reason} by={key.blocker.id} edge={key.path.edge.index}");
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

        void PlanStop(Agent a)
        {
            a.pickup = -1;
            a.dwell = 0;
            var l = a.path;
            float start = l.s;
            if (l.lane!=0 || l.Stop-l.s<32) return;
            if (a.type==0 && random.Next(6)==0) a.pickup = Mathf.Lerp(l.s,l.Stop,.6f);
            if (a.type!=6) return;
            foreach (var stop in stops)
            {
                for (float s=start+14; s<l.Stop-10; s+=4)
                {
                    l.s = s;
                    l.Pose(out var p,out var d);
                    if ((stop-p).sqrMagnitude>64 || Vector3.Dot(stop-p,RoadMath.Right(d))>0) continue;
                    a.pickup = s;
                    return;
                }
            }
        }

        void Step(Agent a,float dt)
        {
            a.reason = Stop.None;
            a.blocker = null;
            Agent priority = null;
            float gap = 80, lead = 0;
            Vector3 right = RoadMath.Right(a.d);
            float remain = a.path.Stop-a.path.s;
            bool approach = !a.turning && remain<36;
            bool red = approach && Hub.SignalState(a.path.Exit,a.path.edge.index)!=HR.Core.Light.Green;
            if (red && remain>a.Half.z) a.held = true;
            if (a.held && !red)
            {
                a.held = false;
                a.reaction = .25f+a.pace*.6f+a.type*.035f;
            }
            a.reaction -= dt;
            bool yield = false;
            // Stop reserving a crossing for a vehicle that cannot enter it.
            bool impatient = a.stalled>5 && !red;
            foreach (var b in neighbours)
            {
                if (!b.active || a==b) continue;
                var diff = b.p-a.p;
                if (diff.sqrMagnitude>1225) continue;
                float ahead = Vector3.Dot(diff,a.d);
                if (approach && remain<14 && !red && !impatient && a.path.Exit==b.path.Exit && b.path.edge!=a.path.edge
                    && Hub.SignalState(b.path.Exit,b.path.edge.index)==HR.Core.Light.Green
                    && (b.turning || (b.path.Stop-b.path.s<12 && (b.path.edge.speed>a.path.edge.speed ||
                        (b.path.edge.speed==a.path.edge.speed && b.path.edge.index<a.path.edge.index))))) { yield = true; priority = b; }
                if (ahead<=0 || Mathf.Abs(Vector3.Dot(diff,right))>a.Half.x+b.Half.x+.23f) continue;
                // Crossing traffic does not lead this lane. Footprint checks still guard every move.
                float alignment = Vector3.Dot(b.d,a.d);
                if (alignment<.45f && (a.turning || impatient)) continue;
                float free = ahead-a.Half.z-b.Half.z;
                if (free<gap) { a.reason = Stop.Leader; a.blocker = b; gap = free; lead = Mathf.Max(0,b.speed*alignment); }
            }

            Vector3 rel = rider-a.p;
            float front = Vector3.Dot(rel,a.d);
            float side = Mathf.Abs(Vector3.Dot(rel,right));
            bool close = Mathf.Abs(front)<a.Half.z+1 && side<a.Half.x+riderHalf.x+1;
            if (!a.close && close && front<0 && side>a.Half.x+riderHalf.x+.1f && Hub.PlayerSpeed>8)
                a.close = true;
            if (a.close && front>a.Half.z+riderHalf.z)
            {
                if (side<a.Half.x+riderHalf.x+1.3f && Rider.Main.impact==0 && Hub.PlayerSpeed>6) nearMisses++;
                a.close = false;
            }
            if (side>a.Half.x+riderHalf.x+1.5f || front< -a.Half.z-2 || Rider.Main.impact>0) a.close = false;
            if (front>0 && side<a.Half.x+riderHalf.x+.5f && front-a.Half.z-riderHalf.z<gap)
            {
                a.reason = Stop.Rider; a.blocker = null;
                gap = front-a.Half.z-riderHalf.z;
                lead = Mathf.Max(0,Hub.PlayerSpeed*Vector3.Dot(heading,a.d));
                if (gap<6 && hornDelay<0) { horn = .3f; hornDelay = 2.4f; }
            }
            float old = a.speed;
            a.change -= dt;
            if (impatient && a.change<=0 && a.turning && a.next.edge.lanes>1)
            {
                var exit = a.next;
                exit.lane = (exit.lane+1)%exit.edge.lanes;
                exit.Pose(out var end,out var dir);
                if (Vector3.Dot(end-a.p,a.d)>1 && Clear(a,end,dir,.25f))
                {
                    a.next = exit;
                    Curve(a);
                }
                a.change = 3;
            }
            if (a.pickup<0 && !a.turning && remain>(impatient ? 2 : red && a.Small ? 4 : 9) && gap<16 && lead<old+2 && a.change<=0 && a.path.edge.lanes>1)
                Pass(a,right);
            if (a.pickup>=0 && a.pickup-a.path.s<24)
            {
                float toKerb = a.pickup-a.path.s;
                if (toKerb<gap) { a.reason = Stop.Pickup; a.blocker = null; gap = toKerb; lead = 0; }
                if (toKerb<1.3f && old<.4f && (a.dwell+=dt)>(a.type==6 ? 6 : 3))
                    a.pickup = -1;
            }
            if ((red && remain>=a.Half.z) || yield || a.next.edge==null)
            {
                float stop = remain-a.Half.z;
                if (stop<gap && !a.turning)
                {
                    a.reason = red ? Stop.Red : yield ? Stop.Yield : Stop.NoExit;
                    a.blocker = priority;
                    gap = stop; lead = 0;
                }
            }
            float target = a.path.edge.speed/3.6f*a.pace;
            if (a.turning || remain<8) target = Mathf.Min(target,8);
            if (a.reaction>0) { a.reason = Stop.Reaction; a.blocker = null; }
            a.speed = a.reaction>0 ? 0 : Follow(old,target,gap,lead,dt);
            a.stalled = old<.1f ? a.stalled+dt : 0;
            a.wait = old<.1f && !red ? a.wait+dt : 0;
            // Pool blocked off-camera agents after a missed phase, including dead ends.
            bool hidden = rel.sqrMagnitude>80*80 || Vector3.Dot(rel,heading)>0;
            if ((hidden && a.wait>12) || (a.stalled>45 && !red && a.wait>6) || a.stalled>75)
            {
                recycled++;
                if (!OutOfView(a.p-rider,heading)) visible++;
                Disable(a);
                return;
            }
            if (!a.turning && remain<=a.speed*dt && a.next.edge!=null && (!red || remain<a.Half.z) && !yield)
                Curve(a);

            float step = a.speed*dt;
            Vector3 p,d;
            float offset = a.offset;
            if (a.turning)
            {
                float t = Mathf.Min(1,a.u+step/a.arc);
                Vector3 x = Vector3.Lerp(a.a,a.b,t), y = Vector3.Lerp(a.b,a.c,t), z = Vector3.Lerp(a.c,a.end,t);
                Vector3 v = Vector3.Lerp(x,y,t), w = Vector3.Lerp(y,z,t);
                p = Vector3.Lerp(v,w,t);
                d = (w-v).normalized;
            }
            else
            {
                var l = a.path;
                l.s += step;
                l.Pose(out p,out d);
                if ((!red && remain<3) || a.speed>5) a.filter = a.sway;
                if (a.pickup>=0 && a.pickup-l.s<18)
                    a.filter = Mathf.Min(0,-l.edge.width*.5f-RoadMath.LaneOffset(l.edge,0)+a.Half.x+.18f);
                offset = Mathf.MoveTowards(offset,a.filter,dt*1.45f);
                p += RoadMath.Right(d)*offset;
            }
            if (d.sqrMagnitude<.5f) d = a.d;
            // Bound the lateral jump at a sharp OSM polyline kink.
            p = Vector3.MoveTowards(a.p,p,step+dt*2);
            d = Vector3.RotateTowards(a.d,d,dt*2.4f,0);
            if (!Clear(a,p,d,.08f)) { a.reason = Stop.Footprint; a.blocker = obstacle; a.speed = 0; return; }
            if (monitor)
            {
                if (!a.turning && Hub.Signalled(a.path.Exit,a.path.edge.index))
                {
                    var line = a.path;
                    line.s = line.Stop;
                    line.Pose(out var point,out var forward);
                    if (Vector3.Dot(a.p+a.d*a.Half.z-point,forward)<0 &&
                        Vector3.Dot(p+d*a.Half.z-point,forward)>=0)
                    {
                        crossings++;
                        if (Hub.SignalState(line.Exit,line.edge.index)==HR.Core.Light.Red) violations++;
                    }
                }
            }
            if (a.turning)
            {
                a.u += step/a.arc;
                if (a.u>=1)
                {
                    a.path = a.next;
                    PlanStop(a);
                    a.next = Choose(a);
                    a.turning = false;
                    a.filter = a.offset = 0;
                }
            }
            else { a.path.s += step; a.offset = offset; }
            a.p = p;
            a.d = d;
            a.body.MovePosition(p);
            a.body.MoveRotation(Quaternion.LookRotation(d));
            a.model.Animate(a.speed,0,a.speed<old-.03f,dt);
        }

        void Pass(Agent a,Vector3 right)
        {
            var l = a.path;
            int lane = l.lane+1<l.edge.lanes ? l.lane+1 : l.lane-1;
            float shift = RoadMath.LaneOffset(l.edge,lane)-RoadMath.LaneOffset(l.edge,l.lane);
            if (a.stalled>4 && l.lane>0 && lane>l.lane && !Clear(a,a.p+right*shift,a.d,.5f))
            {
                lane = l.lane-1;
                shift = RoadMath.LaneOffset(l.edge,lane)-RoadMath.LaneOffset(l.edge,l.lane);
            }
            a.change = 3;
            if (Mathf.Abs(a.offset-a.sway)>.15f && a.stalled<4) return;
            if (a.Small && a.stalled<4 && Clear(a,a.p+right*(shift*.5f-a.offset),a.d,.12f))
            {
                a.filter = shift*.5f;
                return;
            }
            if (!Clear(a,a.p+right*(shift-a.offset),a.d,a.stalled>4 ? .2f : 1)) return;
            l.lane = lane;
            a.path = l;
            a.offset -= shift;
            a.filter = a.sway;
            a.next = Choose(a);
        }

        static void Curve(Agent a)
        {
            a.turning = true;
            a.u = 0;
            a.next.s = a.next.Start;
            a.next.Pose(out a.end,out var dir);
            a.a = a.p;
            a.arc = Mathf.Max(.2f,Vector3.Distance(a.a,a.end)*1.1f);
            a.b = a.a+a.d*(a.arc*.36f);
            a.c = a.end-dir*(a.arc*.36f);
        }
    }
}
