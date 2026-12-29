using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    [DefaultExecutionOrder(5)]
    public sealed class Replay : MonoBehaviour, IGameSystem
    {
        public int Order => 150;
        struct Frame
        {
            public Vector3 position;
            public Quaternion rotation;
            public Handling state;
            public float throttle, signalTime;
            public bool auto;
        }
        Frame[] tape;
        Frame resume;
        Rider rider;
        /// The last minute is being shown again.
        public static bool Showing => Signals.ReplayTime>=0;
        bool playback, menu, autoplay, perf, shots, done, stopped;
        int head, count, remaining, index, version, photo, routeIndex;
        string folder;
        float seconds, elapsed, nextShot = 4, progress;
        readonly List<Lane> highway = new();
        bool tour;
        readonly Dictionary<int,int> visits = new();
        Navigation following;
        float stoppedAt;
        int explore;
        readonly FrameTiming[] timing = new FrameTiming[1];
        double main, render, gpu;
        int timed, skip;
        readonly List<float> times = new(65536);
        readonly WaitForEndOfFrame endOfFrame = new();

        public void Begin(WorldData w)
        {
            rider = Rider.Main;
            if (Streets.Arg("-checks")!=null)
            {
                rider.CheckEscape();
                Ride.Main.CheckFreeRoam();
                int judged = 0, right = 0;
                foreach (var start in Streets.Map.starts)
                {
                    start.Pose(out var at,out var along);
                    foreach (int way in new[] { 1, -1 })
                    {
                        judged++;
                        Streets.Map.Under(at,along*way).Pose(out _,out var road);
                        if (Vector3.Dot(road,along*way)<-.45f == (way<0)) right++;
                    }
                }
                Debug.Log($"HR CHECK wrong side {(right==judged ? "PASS" : "FAIL")} {right} of {judged}");
                StartCoroutine(CheckMirrors());
            }
            if (Streets.Arg("-checkTraffic")!=null)
                Time.timeScale = Application.isBatchMode ? 30 : 6;
            tape = new Frame[Mathf.RoundToInt(60/Time.fixedDeltaTime)];
            Traffic.Main.AllocateTape(tape.Length);
            menu = Streets.Arg("-menu")!=null;
            tour = Streets.Arg("-tour")!=null;
            autoplay = (tour || Streets.Arg("-autoplay")!=null) && Streets.Arg("-keys")==null && !menu;
            folder = Streets.Arg("-shots");
            shots = !string.IsNullOrEmpty(folder) && Streets.Arg("-at")==null; // the screens take their own pictures then
            perf = Streets.Arg("-perf")!=null;
            if (!shots) folder = Application.persistentDataPath;
            if (perf || shots) Directory.CreateDirectory(folder);
            if (!float.TryParse(Streets.Arg("-seconds"),System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,out seconds) || seconds<=0) seconds = 60;
            if (Streets.Arg("-checkTraffic")!=null && Streets.Arg("-parkTraffic")!=null) autoplay = false;
            if (autoplay)
            {
                rider.controlled = true;
                if (tour)
                {
                    if (!BuildTour(Streets.Map,highway,visits))
                        throw new InvalidOperationException("Could not join all eight tour stops");
                    progress = highway[0].s;
                    float length = 0, local = 0;
                    for (int i=0; i<highway.Count-1; i++)
                    {
                        length += highway[i].edge.length;
                        if (!highway[i].edge.Major) local += highway[i].edge.length;
                    }
                    Debug.Log($"HR TOUR start {Streets.Map.names[Streets.Map.selected]} route {length:F0} m local {local:F0} m");
                }
                else if (!Ride.Main.guiding) BuildHighway(w);
            }
        }

        // Join directed routes on their common edge. Include a colony road near
        // Quthbullapur to exercise small streets, junctions and speed breakers.
        public static bool BuildTour(Streets map,List<Lane> path,Dictionary<int,int> stops)
        {
            int[] order = { 0,6,2,1,4,3,5,7 };
            var nav = new Navigation(map.world);
            int first = Array.IndexOf(order,map.selected);
            var from = map.starts[map.selected];
            path.Clear();
            stops.Clear();
            path.Add(from);
            stops.Add(0,map.selected);
            for (int i=1; i<=order.Length; i++)
            {
                int area = order[(first+i)%order.Length];
                var goal = map.starts[area];
                if (area==7)
                {
                    goal.Pose(out var point,out _);
                    var roads = new HashSet<RoadEdge>();
                    map.Nearby(point,500,roads);
                    Lane via = default;
                    float best = 500*500;
                    foreach (var e in roads)
                    {
                        if (e.Major || e.oneway || e.hump<0 || e.width<5) continue;
                        var l = new Lane { edge=e, forward=true, s=e.hump };
                        l.Pose(out var p,out _);
                        float distance = (p-point).sqrMagnitude;
                        if (distance>=best || !nav.Route(from,l) || !nav.Route(l,goal)) continue;
                        best = distance;
                        via = l;
                    }
                    if (via.edge!=null && nav.Route(from,via))
                    {
                        for (int k=1; k<nav.route.Count; k++) path.Add(nav.route[k]);
                        from = via;
                    }
                }
                if (!nav.Route(from,goal)) return false;
                for (int k=1; k<nav.route.Count; k++) path.Add(nav.route[k]);
                stops[path.Count-1] = area;
                from = goal;
            }
            return path.Count>1;
        }

        IEnumerator CheckMirrors()
        {
            yield return new WaitForSecondsRealtime(3);
            yield return endOfFrame;
            var feeds = Hub.Camera.GetComponent<RiderView>().feeds;
            int different = 0;
            if (feeds[0] && feeds[1])
            {
                var saved = RenderTexture.active;
                var image = new Texture2D(feeds[0].width,feeds[0].height);
                Color32[] Read(RenderTexture feed)
                {
                    RenderTexture.active = feed;
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
                    return image.GetPixels32();
                }
                var left = Read(feeds[0]);
                var right = Read(feeds[1]);
                for (int i=0; i<left.Length; i++)
                    if (Mathf.Abs(left[i].g-right[i].g)>10) different++;
                RenderTexture.active = saved;
                Destroy(image);
            }
            Debug.Log($"HR CHECK mirrors {(different>500 ? "PASS" : "FAIL")} differing pixels {different}");
        }

        void BuildHighway(WorldData w)
        {
            var map = Streets.Map;
            Lane start = map.starts[map.selected];
            if (start.edge.cls!="trunk")
            {
                var nav = new Navigation(w);
                if (nav.Guide(start,map.starts[0])) highway.AddRange(nav.route);
                start = map.starts[0];
            }
            if (highway.Count==0) highway.Add(start);
            var seen = new HashSet<int>();
            var current = start;
            while (seen.Add(current.edge.index))
            {
                var next = default(Lane);
                float best = -2;
                foreach (int id in w.nodes[current.Exit].edges)
                {
                    var e = w.edges[id];
                    if (!Navigation.Allowed(w,current.edge.index,current.Exit,id) || seen.Contains(id) || e.cls!="trunk" || (e.oneway && e.a!=current.Exit)) continue;
                    bool forward = e.a==current.Exit;
                    float score = RoadMath.DirectionFrom(e,forward).z;
                    if (score<=best) continue;
                    next = new Lane { edge=e,forward=forward,lane=e.lanes/2 };
                    best = score;
                }
                if (next.edge==null) break;
                highway.Add(next);
                current = next;
            }
            progress = highway[0].s;
        }

        float side = float.NaN, aim, nextLook;
        /// Picks the clearest line through traffic, like a commuter filtering between lanes.
        float Weave(Lane l,Transform t,float dt)
        {
            float lane = RoadMath.LaneOffset(l.edge,0), w = (l.edge.oneway ? l.edge.width : l.edge.width*.5f)/l.edge.lanes;
            if (l.edge.lanes==1 && !tour) { side = aim = lane; return 0; }
            int n = l.edge.lanes*2-1;
            float room = tour ? Mathf.Max(0,w*.5f-rider.model.half.x-.22f) : 0;
            float min = lane-room, max = lane+w*(l.edge.lanes-1)+room;
            if (tour) n = Mathf.Max(2,Mathf.CeilToInt(max-min)+1);
            if (float.IsNaN(side)) side = aim = RoadMath.LaneOffset(l.edge,l.lane);
            if (Time.time>=nextLook)
            {
                nextLook = Time.time+.35f;
                float best = float.NegativeInfinity;
                for (int k=0; k<n; k++)
                {
                    float o = tour ? Mathf.Lerp(min,max,k/(float)(n-1)) : lane+w*.5f*k;
                    float free = rider.Sweep(t.position,t.right*(o-side)+Vector3.up*.88f-t.forward*1.5f,new Vector3(.5f,.6f,.5f),t.forward,t.rotation,45,out var hit) ? hit.distance : 45;
                    float score = free-Mathf.Abs(o-side)*2.2f-(Mathf.Abs(o-aim)>.1f ? 5 : 0);
                    if (score>best) { best = score; aim = o; }
                }
            }
            side = Mathf.Clamp(side,min,max);
            aim = tour ? Mathf.Clamp(aim,min,max) : Mathf.Clamp(aim,lane-w*.2f,lane+w*(l.edge.lanes-.8f));
            float move = Mathf.Clamp(aim-side,-1,1)*Mathf.Min(2.4f,rider.state.speed*.22f)*dt;
            var beside = t.position+Vector3.up*.88f+t.right*(Mathf.Sign(move)*.55f);
            int mask = (1<<Layers.Traffic) | (tour ? 1<<Layers.Static : 0);
            if (!Physics.CheckBox(beside,new Vector3(.45f,.6f,1.3f),t.rotation,mask,QueryTriggerInteraction.Ignore)) side += move;
            return side-RoadMath.LaneOffset(l.edge,l.lane);
        }

        // On a tight turn the two offset lane ends may be several metres
        // apart. Follow the same trimmed junction as traffic, never a chord
        // across the inside corner or a straight ray into the far wall.
        void TourPose(int index,float s,float offset,out Vector3 p,out Vector3 d)
        {
            var lane = highway[index];
            lane.s = s;
            lane.Pose(out p,out d);
            p += RoadMath.Right(d)*offset;
            if (s>=lane.Start && s<=lane.Stop) return;
            bool entering = s>lane.Stop;
            var before = entering ? lane : highway[index==0 ? highway.Count-2 : index-1];
            var after = entering ? highway[index+1] : lane;
            float length = before.edge.length-before.Stop+after.Start;
            if (length<.25f) return;
            float u = Mathf.Clamp01(entering ? (s-before.Stop)/length : 1-(after.Start-s)/length);
            before.s = before.Stop;
            after.s = after.Start;
            before.Pose(out var a,out var from);
            after.Pose(out var b,out var to);
            a.y = b.y = lane.edge.level;
            float width = rider.model.half.x+.12f;
            float line = RoadMath.LaneOffset(lane.edge,lane.lane)+offset;
            a += RoadMath.Right(from)*Traffic.RoadOffset(before,width,line-RoadMath.LaneOffset(before.edge,before.lane));
            b += RoadMath.Right(to)*Traffic.RoadOffset(after,width,line-RoadMath.LaneOffset(after.edge,after.lane));
            float arm = Vector3.Distance(a,b)*.39f;
            var c = a+from*arm;
            var e = b-to*arm;
            float v = 1-u;
            p = a*(v*v*v)+3*c*(v*v*u)+3*e*(v*u*u)+b*(u*u*u);
            var direction = v*v*(c-a)+2*u*v*(e-c)+u*u*(b-e);
            if (direction.sqrMagnitude>.0001f) d = direction.normalized;
        }

        void Follow(Navigation path)
        {
            highway.Clear();
            highway.AddRange(path.route);
            progress = path.begin;
            routeIndex = 0;
            side = float.NaN;
            stoppedAt = 0;
        }

        // Walk on from the current lane. No jump back to the launch point
        // when the highway finishes or the player clears a destination.
        bool Explore(Lane start)
        {
            var map = Streets.Map;
            var path = new Navigation(map.world);
            for (int i=0; i<map.starts.Length; i++)
            {
                var goal = map.starts[explore++%map.starts.Length];
                if (!path.Route(start,goal) || path.distance<100) continue;
                Follow(path);
                return true;
            }
            return false;
        }

        float boxed, hold;
        void Drive(float dt)
        {
            var ride = Ride.Main;
            var t = rider.transform;
            if (!tour && ride.guiding && ride.nav!=following)
            {
                following = ride.nav;
                Follow(following);
            }
            else if (!ride.guiding && following!=null)
            {
                if (stoppedAt>0 && Time.time-stoppedAt<2) return;
                following = null;
                if (!Explore(Streets.Map.Facing(t.position,t.forward))) return;
            }
            if (highway.Count==0) return;
            var l = highway[routeIndex];
            float gap = 60, leader = 0, desired = Mathf.Min(18,l.edge.speed/3.6f);
            float along = -progress;
            float remaining = float.PositiveInfinity;
            for (int i=routeIndex; i<highway.Count && along<gap; i++)
            {
                var approach = highway[i];
                desired = Mathf.Min(desired,approach.BreakerSpeed(-along,rider.model.half.z));
                if (following!=null && i==highway.Count-1)
                {
                    remaining = along+approach.s;
                    gap = Mathf.Min(gap,remaining+1.05f);
                    break;
                }
                float line = along+approach.Stop-rider.model.half.z;
                if (line>=0 && Hub.SignalState(approach.Exit,approach.edge.index)!=HR.Core.Light.Green)
                    gap = Mathf.Min(gap,line);
                along += approach.edge.length;
                if (i+1>=highway.Count) continue;
                var next = highway[i+1];
                float corner = Vector3.Dot(-RoadMath.DirectionFrom(approach.edge,!approach.forward),RoadMath.DirectionFrom(next.edge,next.forward));
                if (corner<.8f) desired = Mathf.Min(desired,Mathf.Sqrt(Mathf.Max(0,along-3)*6+(corner<-.6f ? 4 : 15)));
            }
            float sight = Mathf.Clamp(l.edge.length-progress+1,2,40);
            Vector3 probe = t.forward;
            if (tour)
            {
                float offset = float.IsNaN(side) ? 0 : side-RoadMath.LaneOffset(l.edge,l.lane);
                TourPose(routeIndex,progress,offset,out _,out probe);
                if (progress<l.Start || progress>l.Stop) sight = Mathf.Min(sight,4);
                gap = Walkers.Main.Gap(t.position,probe,rider.model.half,gap);
            }
            if (rider.Sweep(t.position,Vector3.up*.88f,new Vector3(rider.model.half.x,.6f,1),probe,
                tour ? Quaternion.LookRotation(probe) : t.rotation,sight,out var hit) &&
                hit.distance<gap)
            {
                gap = hit.distance;
                leader = Traffic.Main.Pace(hit.rigidbody,probe);
            }
            // Boxed in by somebody who cannot turn past us: roll back two
            // metres, as a rider would, and leave the gap open for a moment.
            boxed = gap<2 && rider.state.speed<.1f && hit.rigidbody && leader<.1f ? boxed+dt : hold>0 ? boxed : 0;
            hold -= dt;
            if (boxed>9)
            {
                bool room = progress>.2f && !rider.Sweep(t.position,Vector3.up*.88f,new Vector3(rider.model.half.x,.6f,1),-probe,t.rotation,.9f,out _);
                if (hold<=0) hold = 9;
                if (hold>5 && room) progress -= dt*.5f;
                if (hold<.1f) boxed = 0;
                gap = 0;
            }
            float v = Traffic.Follow(rider.state.speed,desired,gap,leader,dt);
            bool arrived = remaining<.45f && v<.4f;
            if (arrived) v = 0;
            progress += Mathf.Min(v*dt,Mathf.Max(0,remaining));
            while (progress>=l.edge.length && (following==null || routeIndex<highway.Count-1))
            {
                progress -= l.edge.length;
                routeIndex++;
                if (tour && routeIndex>=highway.Count-1) routeIndex = 0;
                if (tour && visits.TryGetValue(routeIndex,out var area))
                    Debug.Log($"HR TOUR entered {Streets.Map.names[area]} at {Time.time:F1}s");
                if (routeIndex>=highway.Count)
                {
                    l.s = l.edge.length;
                    if (!Explore(l)) { highway.Clear(); return; }
                }
                l = highway[routeIndex];
            }
            l.s = progress;
            float shift = Weave(l,t,dt);
            Vector3 point,dir;
            if (tour) TourPose(routeIndex,progress,shift,out point,out dir);
            else
            {
                l.Pose(out point,out dir);
                point += RoadMath.Right(dir)*shift;
            }
            float turn = Mathf.Clamp(Vector3.SignedAngle(t.forward,dir,Vector3.up)/22,-1,1);
            rider.throttle = v>0 && v>=rider.state.speed ? .7f : 0;
            rider.state.Step(rider.throttle,turn,rider.throttle==0 ? 1 : 0,0,rider.auto,Handling.WetRoad,dt);
            rider.state.speed = v;
            var here = t.position;
            here.y = point.y;
            t.SetPositionAndRotation(Vector3.MoveTowards(here,point,(v*1.25f+.4f)*dt),
                Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(dir),dt*90));
            rider.state.yaw = t.eulerAngles.y;
            rider.Suspension(dt);
            rider.Animate(dt);
            if (!arrived) return;
            if (stoppedAt==0) { stoppedAt = Time.time; ride.Arrive(); }
        }

        Frame Save() => new Frame { position=rider.transform.position, rotation=rider.transform.rotation,
            state=rider.state, signalTime=Signals.Clock, auto=rider.auto, throttle=rider.throttle };

        void Restore(Frame frame)
        {
            rider.transform.SetPositionAndRotation(frame.position,frame.rotation);
            rider.state = frame.state;
            if (frame.auto!=rider.auto) rider.Switch(frame.auto);
            rider.throttle = frame.throttle;
            rider.Animate(Time.fixedDeltaTime);
        }

        void StopReplay()
        {
            playback = false;
            rider.controlled = autoplay;
            Signals.TimeOffset = Time.time-resume.signalTime;
            Signals.ReplayTime = -1;
            Restore(resume);
            rider.Snap();
            Traffic.Main.Playback(-1);
        }

        void FixedUpdate()
        {
            if (!Hub.WorldReady()) return;
            if (playback)
            {
                if (remaining==0) { StopReplay(); return; }
                Signals.ReplayTime = tape[index].signalTime;
                Restore(tape[index]);
                if (remaining==count) rider.Snap();
                Traffic.Main.Playback(index);
                index = (index+1)%tape.Length;
                remaining--;
                return;
            }
            if (autoplay) Drive(Time.fixedDeltaTime);
            if (version!=rider.resets) { head = count = 0; version = rider.resets; }
            tape[head] = Save();
            Traffic.Main.Record(head);
            head = (head+1)%tape.Length;
            count = Mathf.Min(tape.Length,count+1);
        }

        void Update()
        {
            if (Ride.Main.screen==ScreenMode.Playing && !Ride.Main.browsing && Keys.Down(Act.Cinematic)) RiderView.Cinematic = !RiderView.Cinematic;
            if (Ride.Main.screen!=ScreenMode.Playing && !menu)
            {
                if (playback) StopReplay();
                if (shots && !stopped) { stopped = true; StartCoroutine(Menu()); } // one picture of every menu or result
                return;
            }
            stopped = false;
            if (!Ride.Main.browsing && Keys.Down(Act.Replay) && count>0)
            {
                if (playback) StopReplay();
                else
                {
                    resume = Save();
                    index = (head-count+tape.Length)%tape.Length;
                    remaining = count;
                    rider.controlled = playback = true;
                }
            }
            if (done || (!shots && !perf) || !Hub.WorldReady()) return;
            float dt = Time.unscaledDeltaTime;
            if (perf && elapsed>3 && skip--<=0) // screenshots stall a frame or two and must not count
            {
                times.Add(dt);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1,timing)>0) { main += timing[0].cpuMainThreadFrameTime; render += timing[0].cpuRenderThreadFrameTime; gpu += timing[0].gpuFrameTime; timed++; }
            }
            elapsed += dt;
            if (elapsed==dt) QualitySettings.vSyncCount = 0;
            if (shots && Hub.Views.Length>1)
            {   // one picture of each held view, once its surroundings have loaded and settled
                if (elapsed-arrived<(Hub.ViewAt==0 ? 4 : 1.6f) || leaving) return;
                leaving = true;
                StartCoroutine(NextView());
                return;
            }
            bool snap = shots && elapsed>=nextShot && nextShot<=seconds;
            if (snap) { nextShot += 4; skip = 4; }
            done = elapsed>=seconds;
            if (snap || done) StartCoroutine(Capture(snap,done));
        }

        float arrived;
        bool leaving;
        IEnumerator NextView()
        {
            done = Hub.ViewAt>=Hub.Views.Length-1;
            yield return Capture(true,done);
            if (done) yield break;
            Hub.ViewAt++;
            yield return null;
            arrived = elapsed;
            leaving = false;
        }
        IEnumerator Menu() { yield return new WaitForSecondsRealtime(.6f); yield return Capture(true,false); }
        IEnumerator Capture(bool snap,bool finish)
        {
            yield return endOfFrame;
            if (snap)
            {
                Debug.Log($"HR SHOT {photo+1} {Traffic.Main.Census()} at {rider.transform.position:F0} speed {rider.state.speed:F1} crashes {rider.crashes} resets {rider.resets}");
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,$"ride-{++photo:000}.png"),image.EncodeToPNG());
                Destroy(image);
            }
            if (!finish) yield break;
            if (perf)
            {
                times.Sort();
                double total = 0, slow = 0;
                int n = Mathf.CeilToInt(times.Count*.01f);
                for (int i=0; i<times.Count; i++)
                {
                    total += times[i];
                    if (i>=times.Count-n) slow += times[i];
                }
                double average = total>0 ? times.Count/total : 0;
                double low = slow>0 ? n/slow : 0;
                File.WriteAllText(Path.Combine(folder,"perf.json"),
                    FormattableString.Invariant($"{{ \"averageFps\": {average:F2}, \"onePercentLowFps\": {low:F2}, \"mainMs\": {main/Mathf.Max(1,timed):F2}, \"renderMs\": {render/Mathf.Max(1,timed):F2}, \"gpuMs\": {gpu/Mathf.Max(1,timed):F2} }}"));
            }
            Application.Quit();
        }
    }
}
