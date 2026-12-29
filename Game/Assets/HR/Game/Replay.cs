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
                Ride.Main.CheckScoring();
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
            autoplay = Streets.Arg("-autoplay")!=null && Streets.Arg("-keys")==null && !menu;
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
                BuildHighway(w);
            }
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
                    if (seen.Contains(id) || e.cls!="trunk" || (e.oneway && e.a!=current.Exit)) continue;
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
            int n = l.edge.lanes*2-1;
            if (float.IsNaN(side)) side = aim = RoadMath.LaneOffset(l.edge,l.lane);
            if (Time.time>=nextLook)
            {
                nextLook = Time.time+.35f;
                float best = float.NegativeInfinity;
                for (int k=0; k<n; k++)
                {
                    float o = lane+w*.5f*k;
                    float free = Physics.BoxCast(t.position+t.right*(o-side)+Vector3.up*.88f-t.forward*1.5f,new Vector3(.5f,.6f,.5f),t.forward,out var hit,t.rotation,45,
                        (1<<Layers.Traffic)|(1<<Layers.Static),QueryTriggerInteraction.Ignore) ? hit.distance : 45;
                    float score = free-Mathf.Abs(o-side)*2.2f-(Mathf.Abs(o-aim)>.1f ? 5 : 0);
                    if (score>best) { best = score; aim = o; }
                }
            }
            aim = Mathf.Clamp(aim,lane-w*.2f,lane+w*(l.edge.lanes-.8f));
            float move = Mathf.Clamp(aim-side,-1,1)*Mathf.Min(2.4f,rider.state.speed*.22f)*dt;
            var beside = t.position+Vector3.up*.88f+t.right*(Mathf.Sign(move)*.55f);
            if (!Physics.CheckBox(beside,new Vector3(.45f,.6f,1.3f),t.rotation,1<<Layers.Traffic,QueryTriggerInteraction.Ignore)) side += move;
            return side-RoadMath.LaneOffset(l.edge,l.lane);
        }

        void Drive(float dt)
        {
            var l = highway[routeIndex];
            var t = rider.transform;
            float gap = 60;
            float along = -progress;
            for (int i=routeIndex; i<highway.Count && along<gap; i++)
            {
                var approach = highway[i];
                float line = along+approach.Stop-rider.model.half.z;
                if (line>=0 && Hub.SignalState(approach.Exit,approach.edge.index)!=HR.Core.Light.Green)
                    gap = Mathf.Min(gap,line);
                along += approach.edge.length;
            }
            if (Physics.BoxCast(t.position+Vector3.up*.88f,new Vector3(.4f,.6f,1),t.forward,
                out var hit,t.rotation,40,(1<<Layers.Traffic)|(1<<Layers.Static),QueryTriggerInteraction.Ignore))
                gap = Mathf.Min(gap,hit.distance);
            float v = Traffic.Follow(rider.state.speed,Mathf.Min(18,l.edge.speed/3.6f),gap,0,dt);
            progress += v*dt;
            while (progress>=l.edge.length)
            {
                progress -= l.edge.length;
                if (++routeIndex>=highway.Count)
                {
                    routeIndex = 0;
                    progress = highway[0].s;
                    rider.Warp(Hub.StartPosition,Hub.StartRotation);
                    Traffic.Main.Restart();
                }
                l = highway[routeIndex];
            }
            l.s = progress;
            l.Pose(out var point,out var dir);
            point += RoadMath.Right(dir)*Weave(l,t,dt);
            float turn = Mathf.Clamp(Vector3.SignedAngle(t.forward,dir,Vector3.up)/22,-1,1);
            rider.throttle = v>=rider.state.speed ? .7f : 0;
            rider.state.Step(rider.throttle,turn,rider.throttle==0 ? 1 : 0,0,rider.auto,Hub.Wetness,dt);
            rider.state.speed = v;
            t.SetPositionAndRotation(Vector3.MoveTowards(t.position,point,(v*1.25f+.4f)*dt),
                Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(dir),dt*78));
            rider.state.yaw = t.eulerAngles.y;
            rider.Animate(dt);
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
                Debug.Log($"HR SHOT {photo+1} {Traffic.Main.Census()} at {rider.transform.position:F0} speed {rider.state.speed:F1} crashes {rider.crashes} resets {rider.resets} score {Ride.Main.score}");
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
