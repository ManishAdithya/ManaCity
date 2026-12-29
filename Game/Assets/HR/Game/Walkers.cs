using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    [DefaultExecutionOrder(6)]
    public sealed class Walkers : MonoBehaviour, IGameSystem
    {
        public int Order => -600;
        internal static Walkers Main;
        const int Static = 1<<Layers.Static, Moving = (1<<Layers.Traffic)|(1<<Layers.Player);
        const float Radius = .29f;
        sealed class Walker
        {
            public Transform body;
            public Animation gait;
            public AnimationState walk, idle;
            public Lane lane, destination;
            public Walker second, third;
            public Vector3 pos, target, facing;
            public float speed, phase, wait, inset, crossAt, elapsed, span, crossingSpeed;
            public int sign;
            public bool active, crossing, returning, stands, walking, started, displayedWalk;
            public void Animate(bool moving)
            {
                walking = moving;
                ShowGait(moving);
            }
            public void ShowGait(bool moving)
            {
                if (!gait || (started && displayedWalk==moving)) return;
                started = true;
                displayedWalk = moving;
                gait.CrossFade(moving ? "walk" : "idle",.25f);
                var state = moving ? walk : idle;
                if (state==null) return;
                state.normalizedTime = phase;
                state.speed = moving ? (crossing ? crossingSpeed : speed)/1.25f : .86f+phase*.28f;
            }
        }

        readonly Walker[] people = new Walker[104];
        readonly List<Walker> crossing = new(104);
        readonly List<Lane> frontage = new(256), stops = new(32);
        readonly HashSet<RoadEdge> nearby = new();
        readonly System.Random rng = new(521);
        Vector3 centre;
        int capacity, tick, crowd = -1, activity;
        bool changing;
        internal int crossed, waitingAtStops, groups, together, divided;
        internal long allocated;
        float Random01() => (float)rng.NextDouble();

        struct Pose
        {
            public bool active, walking;
            public Vector3 position, facing;
            public Pose(Walker p)
            {
                active = p.active;
                walking = p.walking;
                position = p.pos;
                facing = p.facing;
            }
        }
        Pose[] tape;

        internal void AllocateTape(int frames) => tape = new Pose[frames*people.Length];

        internal void Record(int frame)
        {
            for (int i=0; i<people.Length; i++) tape[frame*people.Length+i] = new Pose(people[i]);
        }

        internal void Playback(int frame)
        {
            for (int i=0; i<people.Length; i++)
            {
                var p = people[i];
                var pose = frame>=0 ? tape[frame*people.Length+i] : new Pose(p);
                if (p.body.gameObject.activeSelf!=pose.active) p.body.gameObject.SetActive(pose.active);
                if (!pose.active) continue;
                p.body.SetPositionAndRotation(Feet(pose.position),Quaternion.LookRotation(pose.facing));
                p.ShowGait(pose.walking);
            }
        }

        public void Begin(WorldData w)
        {
            Main = this;
            var models = Resources.LoadAll<GameObject>("People");
            for (int i=0; i<people.Length; i++)
            {
                var obj = new GameObject("Walker") { layer=Layers.Pedestrian };
                obj.transform.SetParent(transform,false);
                if (models.Length>0)
                {
                    var art = Instantiate(models[i%models.Length],obj.transform,false);
                    art.transform.localRotation = Quaternion.Euler(0,180,0);
                    foreach (var t in art.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Pedestrian;
                }
                var p = people[i] = new Walker { body=obj.transform, gait=obj.GetComponentInChildren<Animation>(),
                    speed=.95f+Random01()*.85f, phase=Random01() };
                if (p.gait)
                {
                    p.gait.cullingType = AnimationCullingType.BasedOnRenderers;
                    p.walk = p.gait["walk"];
                    p.idle = p.gait["idle"];
                }
                obj.SetActive(false);
            }
        }

        public static int Activity(float dark,float rain)
            => Mathf.RoundToInt(100*Mathf.Lerp(1,.54f,dark)*Mathf.Lerp(1,.6f,rain));

        void Refresh(Vector3 rider)
        {
            centre = rider;
            frontage.Clear();
            stops.Clear();
            foreach (var stop in Traffic.Main.stops)
            {
                stop.Pose(out var pos,out _);
                if ((pos-rider).sqrMagnitude<130*130) stops.Add(stop);
            }
            foreach (var h in Hub.Signals)
            {
                if ((h.pos-rider).sqrMagnitude>125*125) continue;
                var e = Streets.Map.world.edges[h.edge];
                var l = new Lane { edge=e, forward=e.b==h.node };
                l.s = l.Stop-8;
                frontage.Add(l);
            }
            foreach (var shop in Streets.Map.world.places)
            {
                var pos = new Vector3(shop.x,0,shop.z);
                if ((pos-rider).sqrMagnitude<125*125) frontage.Add(Streets.Map.Nearest(pos));
            }
            int level = Activity(Hub.Dark,Hub.Rain);
            changing |= crowd>=0 && (crowd!=Hub.Crowd || activity!=level);
            activity = level;
            crowd = Hub.Crowd;
            int usual = Mathf.Min(88,32+4*frontage.Count+12*stops.Count);
            capacity = Mathf.RoundToInt(Traffic.Population(usual,people.Length,crowd)*activity*.01f);
        }

        static Vector3 Kerb(Lane l,float inset)
        {
            l.Pose(out var p,out var d);
            return p-RoadMath.Right(d)*(RoadMath.LaneOffset(l.edge,0)+l.edge.width*.5f+inset)
                +Vector3.up*(l.edge.Major ? .165f : 0);
        }

        static Vector3 Feet(Vector3 at) => Relief.Lift(at)+Vector3.up*Relief.Bump(at);

        // Test the whole swept space, including low barriers, before committing to a step.
        static bool Blocked(Vector3 from,Vector3 to,int mask)
        {
            var span = to-from;
            span.y = 0;
            return Physics.CheckBox((from+to)*.5f+Vector3.up*.89f,new Vector3(Radius,.69f,span.magnitude*.5f+Radius),
                span.sqrMagnitude<.00001f ? Quaternion.identity : Quaternion.LookRotation(span),mask,QueryTriggerInteraction.Ignore);
        }

        static bool Ramp(Vector3 p)
        {
            if (!Relief.Rough(p.x,p.z)) return false;
            foreach (var r in Relief.Banks)
                if (r.Near(p.x,p.z,r.half+1,out float s,out _) && r.Along(s)>.05f && Relief.Cut(p.x,p.z,out _)==null) return true;
            foreach (var r in Relief.Decks)
                if (r.Near(p.x,p.z,r.half+1,out float s,out _) && !Relief.Run.past && r.height>0 && r.Along(s)<3) return true;
            return false;
        }

        bool Occupied(Vector3 at)
        {
            foreach (var p in people)
                if (p.active && (p.pos-at).sqrMagnitude<.64f) return true;
            return Ramp(at) || Blocked(at,at,Static|Moving);
        }

        void Place(int index,Vector3 rider)
        {
            bool waiting = stops.Count>0 && index%10==0;
            bool group = !waiting && index%6==1;
            for (int attempt=0; attempt<4; attempt++)
            {
                Lane l;
                if (waiting) l = stops[rng.Next(stops.Count)];
                else if (frontage.Count>0 && attempt<2) l = frontage[rng.Next(frontage.Count)];
                else
                {
                    float angle = Random01()*Mathf.PI*2;
                    var point = rider+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*rng.Next(18,126);
                    l = Streets.Map.Nearest(point);
                }
                l.lane = 0;
                if (l.edge.level>0 || l.edge.bridge || l.Stop-l.Start<10) continue;
                l.s = Mathf.Clamp(l.s+(Random01()-.5f)*(waiting ? 10 : 34),l.Start+3,l.Stop-4);
                bool companions = group && index+1<capacity && !people[index+1].active && attempt<2;
                if (companions) l.s = l.Stop-3.8f;
                float inset = l.edge.Major ? .52f+Random01()*.78f : .38f+Random01()*.32f;
                var at = Kerb(l,inset);
                float range = (at-rider).sqrMagnitude;
                if (range<9*9 || range>145*145 || changing && !Traffic.Hidden(at,rider) || Occupied(at)) continue;
                l.Pose(out _,out var d);
                var right = RoadMath.Right(d);
                if (companions)
                {
                    var pair = l;
                    pair.s += 1.05f;
                    var two = Kerb(pair,inset);
                    if (Occupied(two) || Blocked(at,two,Static)) continue;
                    var first = people[index];
                    StartAt(first,l,inset,at,right,false);
                    first.crossAt = l.s;
                    first.second = people[index+1];
                    StartAt(first.second,pair,inset,two,right,true);
                    pair.s += 1.05f;
                    var three = Kerb(pair,inset);
                    if (index+2<capacity && !people[index+2].active && rng.Next(2)==0 &&
                        !Occupied(three) && !Blocked(two,three,Static))
                    {
                        first.third = people[index+2];
                        StartAt(first.third,pair,inset,three,right,true);
                    }
                    groups++;
                    return;
                }
                if (group && index+1<capacity && !people[index+1].active)
                {
                    var other = at+d*1.08f;
                    if (Occupied(other) || Blocked(at,other,Static)) continue;
                    var third = at+d*.54f-right*.83f;
                    bool trio = index+2<capacity && !people[index+2].active && inset<.95f && l.edge.Major
                        && rng.Next(2)==0 && !Occupied(third) && !Blocked(at,third,Static);
                    var focus = trio ? (at+other+third)/3 : (at+other)*.5f;
                    StartAt(people[index],l,inset,at,focus-at,true);
                    StartAt(people[index+1],l,inset,other,focus-other,true);
                    if (trio) StartAt(people[index+2],l,inset,third,focus-third,true);
                    groups++;
                }
                else
                {
                    StartAt(people[index],l,inset,at,waiting ? right-d*.6f : d,waiting);
                    if (waiting) waitingAtStops++;
                }
                return;
            }
        }

        void StartAt(Walker p,Lane l,float inset,Vector3 pos,Vector3 facing,bool stands)
        {
            p.active = true;
            p.second = p.third = null;
            p.stands = stands;
            p.inset = inset;
            p.wait = p.elapsed = 0;
            p.pos = p.target = pos;
            p.lane = l;
            p.sign = 1;
            p.crossAt = CanCross(l.edge) && !Hub.Signalled(l.Exit,l.edge.index) && rng.Next(3)==0
                ? Mathf.Lerp(l.s,l.Stop-2.7f,.45f) : l.Stop-2.7f;
            p.facing = facing.normalized;
            p.body.SetPositionAndRotation(Feet(pos),Quaternion.LookRotation(p.facing));
            p.body.gameObject.SetActive(true);
            p.started = false;
            p.Animate(!stands);
        }

        // The right edge of a divided carriageway is a median, never a destination.
        public static bool CanCross(RoadEdge e) => e.level==0 && !e.bridge && !(e.Major && e.oneway);

        void TurnBack(Walker p)
        {
            p.sign = -p.sign;
            p.wait = 0;
            p.crossAt = p.sign>0 ? p.lane.Stop-2.7f : p.lane.Start+2.7f;
        }

        // A divided road has two separate lane records. Only accept an opening
        // with a matching opposite carriageway and a clear path to its far kerb.
        bool Opposite(Walker p,out Lane destination)
        {
            var l = p.lane;
            destination = l;
            if (CanCross(l.edge))
            {
                destination.forward = !l.forward;
                destination.s = l.edge.length-l.s;
                return true;
            }
            if (!l.forward || l.s<l.Stop-4 || l.edge.level!=0 || l.edge.bridge) return false;
            l.Pose(out _,out var d);
            var right = RoadMath.Right(d);
            Streets.Map.Nearby(p.pos,32,nearby);
            float best = 31;
            foreach (var e in nearby)
            {
                if (e==l.edge || !e.oneway || !e.Major || e.level!=0 || e.bridge) continue;
                for (int i=1; i<e.line.Length; i++)
                {
                    var f = (e.line[i]-e.line[i-1]).normalized;
                    if (Vector3.Dot(f,d)>-.93f) continue;
                    float s = Vector3.Dot(p.pos-e.line[i-1],f);
                    if (s< -2 || s>e.dist[i]-e.dist[i-1]+2) continue;
                    var other = new Lane { edge=e, forward=true, s=e.dist[i-1]+s };
                    if (other.Stop<=other.Start || other.s<other.Start-2 || other.s>other.Stop+2) continue;
                    other.s = Mathf.Clamp(other.s,other.Start,other.Stop);
                    var delta = Kerb(other,p.inset)-p.pos;
                    float width = Vector3.Dot(delta,right);
                    if (width<l.edge.width+e.width+2*p.inset-.6f || width>=best || Mathf.Abs(Vector3.Dot(delta,d))>3) continue;
                    destination = other;
                    best = width;
                }
            }
            return destination.edge!=l.edge;
        }

        bool Ready(Walker p,out Vector3 across)
        {
            across = default;
            if (!Opposite(p,out p.destination)) return false;
            across = Kerb(p.destination,p.inset);
            var span = across-p.pos;
            float size = span.magnitude;
            for (int s=0; s<=Mathf.CeilToInt(size); s++)
                if (Ramp(Vector3.Lerp(p.pos,across,s/size))) return false;
            if (Blocked(p.pos,across,Static|Moving) || Blocked(new Vector3(p.pos.x,0,p.pos.z),
                new Vector3(across.x,0,across.z),Static)) return false;
            foreach (var other in crossing)
            {
                var delta = other.pos-p.pos;
                if (Mathf.Abs(Vector3.Dot(delta,RoadMath.Right(span.normalized)))<.85f &&
                    Vector3.Dot(delta,span)>0 && Vector3.Dot(delta,span)<span.sqrMagnitude) return false;
            }
            return Traffic.Main.SafeToCross(p.pos,across);
        }

        void SetOff(Walker p,Vector3 across,float speed)
        {
            p.target = across;
            p.span = Vector3.Distance(p.pos,across);
            p.crossingSpeed = speed;
            p.stands = p.returning = false;
            p.crossing = true;
            p.wait = 0;
            crossing.Add(p);
            if (p.destination.edge!=p.lane.edge) divided++;
        }

        static bool Companion(Walker p,Walker other) => other!=null && other.active && other.stands &&
            p.lane.edge==other.lane.edge && (other.pos-p.pos).sqrMagnitude<6;

        void AtEnd(Walker p,float dt)
        {
            p.Animate(false);
            p.wait += dt;
            if (p.wait<.8f+p.phase) return;
            var l = p.lane;
            if (p.sign<0 || p.wait>12) { p.second = p.third = null; TurnBack(p); return; }
            if (Hub.Signalled(l.Exit,l.edge.index) && Hub.SignalState(l.Exit,l.edge.index)!=HR.Core.Light.Red) return;
            // Retry a gap four times per second, even in a busy queue.
            if (Mathf.FloorToInt((p.wait-dt)*4)==Mathf.FloorToInt(p.wait*4)) return;
            if (!Ready(p,out var across))
            {
                // A continuous divider can end at the trimmed corner. Walk
                // there on the pavement first and re-check the entire opening.
                if (p.second==null && !CanCross(l.edge) && l.Stop-l.s>1 && p.wait>3)
                {
                    p.crossAt = l.Stop-.35f;
                    p.wait = 0;
                }
                return;
            }
            bool pair = Companion(p,p.second), trio = pair && Companion(p,p.third);
            Vector3 two = default, three = default;
            if (pair && !Ready(p.second,out two) || trio && !Ready(p.third,out three)) return;
            SetOff(p,across,p.speed);
            if (pair) { SetOff(p.second,two,p.speed); together++; }
            if (trio) SetOff(p.third,three,p.speed);
            p.second = p.third = null;
        }

        void Move(Walker p,float dt)
        {
            var l = p.lane;
            float step = (p.crossing ? p.crossingSpeed : p.speed)*dt;
            if (!p.crossing)
            {
                if (l.s==p.crossAt && (p.target-p.pos).sqrMagnitude<.0001f) { AtEnd(p,dt); return; }
                l.s = Mathf.MoveTowards(l.s,p.crossAt,step);
                p.target = Kerb(l,p.inset);
            }
            var aim = p.target;
            if (p.crossing) aim.y = p.pos.y;
            var next = Vector3.MoveTowards(p.pos,aim,step);
            if (p.crossing && l.edge.Major)
            {
                float left = Vector3.Distance(next,aim);
                float edge = Mathf.Min(left,p.span-left);
                next.y = .165f*Mathf.Clamp01((p.inset+.15f-edge)*3);
            }
            if (!p.crossing && Ramp(next) || Blocked(p.pos,next,Static|Moving))
            {
                p.Animate(false);
                p.wait += dt;
                if (!p.crossing && p.wait>1) TurnBack(p);
                else if (p.crossing && !p.returning && p.wait>1)
                {
                    // The rider can enter a crossing after we have set off.
                    // Retrace the checked route if the original kerb is clear.
                    var back = Kerb(l,p.inset);
                    if (!Blocked(p.pos,back,Moving|Static))
                    {
                        p.target = back;
                        p.returning = true;
                    }
                }
                return;
            }
            p.wait = 0;
            p.lane = l;
            var dir = next-p.pos;
            dir.y = 0;
            if (dir.sqrMagnitude>.000001f)
                p.body.forward = p.facing = Vector3.RotateTowards(p.facing,dir.normalized,dt*5,0);
            p.Animate(true);
            p.pos = next;
            p.body.position = Feet(next);
            if (!p.crossing || (p.target-next).sqrMagnitude>.0001f) return;
            p.crossing = false;
            if (p.walk!=null) p.walk.speed = p.speed/1.25f;
            crossing.Remove(p);
            if (p.returning) { TurnBack(p); return; }
            p.lane = p.destination;
            p.crossAt = p.lane.Stop-2.7f;
            crossed++;
        }

        internal bool OccupiesRoad(Vector3 pos,Vector3 dir,Vector3 half)
        {
            for (int i=0; i<crossing.Count; i++)
            {
                var p = crossing[i];
                if ((p.pos-pos).sqrMagnitude>40*40) continue;
                // Guard the remaining path also against turning vehicles and
                // lane changes, which a longitudinal following gap cannot see.
                var span = p.target-p.pos;
                span.y = 0;
                if (Traffic.Touch(p.pos+span*.5f-pos,dir,half,span.normalized,
                    new Vector3(.46f,0,span.magnitude*.5f+.46f),0)) return true;
            }
            return false;
        }

        // Reserve a crossing only from the moment someone actually steps out.
        internal float Gap(Vector3 pos,Vector3 dir,Vector3 half,float gap)
        {
            for (int i=0; i<crossing.Count; i++)
            {
                var p = crossing[i];
                if ((p.pos-pos).sqrMagnitude>50*50 || !RoadSurface.Connected(p.pos,pos)) continue;
                gap = Mathf.Min(gap,Traffic.CrossingGap(p.pos,p.target,pos,dir,half));
            }
            return gap;
        }

        void FixedUpdate()
        {
            if (Signals.ReplayTime>=0 || !Hub.WorldReady()) return;
            long start = Cost.Start();
            long bytes = Cost.On ? System.GC.GetAllocatedBytesForCurrentThread() : 0;
            Vector3 rider = Hub.Player.position;
            if (crowd!=Hub.Crowd || capacity==0 || (centre-rider).sqrMagnitude>45*45 ||
                tick%25==0 && activity!=Activity(Hub.Dark,Hub.Rain)) Refresh(rider);
            float dt = Time.fixedDeltaTime;
            int budget = 2;
            tick++;
            for (int i=0; i<people.Length; i++)
            {
                var p = people[i];
                if (!p.active)
                {
                    if (i<capacity && budget>0) { Place(i,rider); budget--; }
                    continue;
                }
                float dist = (p.pos-rider).sqrMagnitude;
                if (dist>170*170 || i>=capacity && !p.crossing && dist>12*12 && Traffic.Hidden(p.pos,rider))
                {
                    if (p.crossing) crossing.Remove(p);
                    p.active = p.crossing = false;
                    p.body.gameObject.SetActive(false);
                    continue;
                }
                if (p.stands) continue;
                p.elapsed += dt;
                if (!p.crossing && dist>50*50 && ((tick+i)&3)!=0) continue;
                Move(p,p.elapsed);
                p.elapsed = 0;
            }
            if (Cost.On) allocated += System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            Cost.Stop("street",start);
        }
    }
}
