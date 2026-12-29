using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HR.Core;
using Unity.Profiling;
using UnityEngine;

namespace HR.Game
{
    /// -trace file.csv: what every frame cost and why. Writes file.csv and a summary to file.json, then quits.
    public sealed class Trace : MonoBehaviour, IGameSystem
    {
        public int Order => 200;
        string path; float start = -1; double due; bool on;
        readonly List<(float t, float ms, float cpu, float render, float gpu, long alloc, int gc, int draws, int tris, float x, float z, string note)> rows = new(20000);
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly List<double> street = new(20000);
        long vehicles, nearby;
        ProfilerRecorder alloc, draws, tris; int collections;
        StreamWriter tour;
        readonly char[] number = new char[64];
        int minute;
        // The first seconds after a start are not part of the usual figures. -traceFrom 0 shows them.
        readonly float warm = float.TryParse(Streets.Arg("-traceFrom"),NumberStyles.Float,CultureInfo.InvariantCulture,out float w) ? w : 3;

        public void Begin(WorldData w)
        {
            path = Streets.Arg("-trace"); on = !string.IsNullOrEmpty(path); enabled = on; if (!on) return;
            Cost.On = true; alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame"); draws = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            if (!float.TryParse(Streets.Arg("-seconds"),NumberStyles.Float,CultureInfo.InvariantCulture,out float s)) s = 60;
            due = s-.3f; collections = GC.CollectionCount(0);
            if (Streets.Arg("-tour")!=null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                tour = new StreamWriter(path,false,new UTF8Encoding(false),65536);
                tour.WriteLine("t,ms,cpu,render,gpu,alloc,gc,draws,tris,x,z,note");
                due = s+3; // collect the requested duration after warm-up
            }
        }

        // Long rides keep neither an ever-growing frame list nor a second copy
        // of the CSV. Write into the stream's fixed buffer without boxing.
        void Value(double value)
        {
            if (!value.TryFormat(number,out int length,"0.000",CultureInfo.InvariantCulture))
                throw new InvalidDataException("Frame value outside trace range");
            tour.Write(number,0,length);
            tour.Write(',');
        }

        void TourFrame(float t,float ms,bool have,int gc,float x,float z,string note)
        {
            Value(t); Value(ms);
            Value(have ? timing[0].cpuMainThreadFrameTime : 0);
            Value(have ? timing[0].cpuRenderThreadFrameTime : 0);
            Value(have ? timing[0].gpuFrameTime : 0);
            Value(alloc.LastValue); Value(gc-collections); Value(draws.LastValue); Value(tris.LastValue);
            Value(x); Value(z);
            tour.WriteLine(note);
            if (t>=minute*60)
            {
                tour.Flush();
                using var process = System.Diagnostics.Process.GetCurrentProcess();
                // Mono's Process.WorkingSet64 returns zero on Windows. The
                // launcher samples the native PID and both WDDM heaps instead.
                Debug.Log(FormattableString.Invariant($"HR TOUR sample {minute++} t {t:F2} pid {process.Id} mono {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()} unity {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} size {Screen.width}x{Screen.height} quality {Rider.Quality} hour {Hub.Hour} rain {Hub.Rain:F2} at {x:F0} {z:F0}"));
            }
        }

        void Update()
        {
            if ((start<0 || tour==null) && (Ride.Main.screen!=ScreenMode.Playing || !Hub.WorldReady()))
            {
                Cost.Now.Clear();
                Cost.Note = "";
                return;
            }
            if (start<0) start = Time.realtimeSinceStartup;
            float t = Time.realtimeSinceStartup-start;
            FrameTimingManager.CaptureFrameTimings();
            bool have = FrameTimingManager.GetLatestTimings(1,timing)>0;
            int gc = GC.CollectionCount(0);
            if (t>warm)
            {
                float ms = Time.unscaledDeltaTime*1000; string note = "";
                Cost.Now.TryGetValue("street",out double cost);
                if (tour==null) street.Add(cost);
                vehicles += Traffic.Main.activeCount;
                nearby += Traffic.Main.within60;
                if (ms>18) { var b = new StringBuilder(); foreach (var c in Cost.Now) if (c.Value>.4) b.Append(c.Key).Append(' ').Append(c.Value.ToString("0.0",CultureInfo.InvariantCulture)).Append(' '); note = b.Append(Cost.Note.Replace(',',';')).ToString(); }
                var p = Hub.Player.position;
                if (tour!=null) TourFrame(t-3,ms,have,gc,p.x,p.z,note);
                else rows.Add((t,ms,have ? (float)timing[0].cpuMainThreadFrameTime : 0,have ? (float)timing[0].cpuRenderThreadFrameTime : 0,have ? (float)timing[0].gpuFrameTime : 0,alloc.LastValue,gc-collections,(int)draws.LastValue,(int)tris.LastValue,p.x,p.z,note));
                foreach (var c in Cost.Now) { sums.TryGetValue(c.Key,out var o); sums[c.Key] = (o.total+c.Value,Math.Max(o.worst,c.Value)); }
            }
            collections = gc; Cost.Now.Clear(); Cost.Note = "";
            if (t>=due)
            {
                if (tour!=null)
                {
                    tour.Dispose();
                    tour = null;
                    Debug.Log("HR TOUR finished");
                }
                else Write();
                enabled = false;
                if (Streets.Arg("-shots")==null) Application.Quit();
            }
        }
        readonly Dictionary<string,(double total,double worst)> sums = new();

        void Write()
        {
            var c = new StringBuilder("t,ms,cpu,render,gpu,alloc,gc,draws,tris,x,z,note\n"); var i = CultureInfo.InvariantCulture; int n = rows.Count; if (n==0) return;
            double Sum(Func<int,double> f) { double s = 0; for (int k=0; k<n; k++) s += f(k); return s; }
            var ms = new float[n]; int late = 0, slow = 0, bad = 0;
            for (int k=0; k<n; k++) { var r = rows[k]; ms[k] = r.ms; if (r.ms>17.7f) late++; if (r.ms>25) slow++; if (r.ms>33.4f) bad++; c.Append(string.Format(i,"{0:0.000},{1:0.00},{2:0.00},{3:0.00},{4:0.00},{5},{6},{7},{8},{9:0},{10:0},{11}\n",r.t,r.ms,r.cpu,r.render,r.gpu,r.alloc,r.gc,r.draws,r.tris,r.x,r.z,r.note)); }
            Array.Sort(ms); double tail = 0; int one = Mathf.CeilToInt(n*.01f); for (int k=n-one; k<n; k++) tail += ms[k];
            street.Sort();
            Debug.Log($"HR STREET frames {n} p99 {street[(int)(n*.99f)]:F3} ms vehicles {vehicles/(double)n:F1} within60 {nearby/(double)n:F1}");
            Debug.Log($"HR WALKERS allocated {Walkers.Main.allocated} bytes");
            var systems = new StringBuilder(); foreach (var q in sums) systems.Append(string.Format(i,"{0}\"{1}\": [{2:0.000}, {3:0.0}]",systems.Length>0 ? ", " : "",q.Key,q.Value.total/n,q.Value.worst));
            string json = string.Format(i,"{{ \"frames\": {0}, \"fps\": {1:0.0}, \"low1\": {2:0.0}, \"p50\": {3:0.0}, \"p95\": {4:0.0}, \"p99\": {5:0.0}, \"worst\": {6:0.0}, \"late\": {7:0.00}, \"over25\": {8}, \"over33\": {9}, \"cpu\": {10:0.00}, \"render\": {11:0.00}, \"gpu\": {12:0.00}, \"allocKB\": {13:0.0}, \"collections\": {14}, \"draws\": {15:0}, \"ktris\": {16:0}, \"scale\": {18:0.00}, \"systems\": {{ {17} }} }}",
                n,1000*n/Sum(k=>rows[k].ms),1000*one/tail,ms[n/2],ms[(int)(n*.95f)],ms[(int)(n*.99f)],ms[n-1],100f*late/n,slow,bad,Sum(k=>rows[k].cpu)/n,Sum(k=>rows[k].render)/n,Sum(k=>rows[k].gpu)/n,Sum(k=>rows[k].alloc)/n/1024,Sum(k=>rows[k].gc),Sum(k=>rows[k].draws)/n,Sum(k=>rows[k].tris)/n/1000,systems,ScalableBufferManager.widthScaleFactor);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); File.WriteAllText(path,c.ToString()); File.WriteAllText(Path.ChangeExtension(path,".json"),json); Debug.Log("HR TRACE "+json);
        }
        void OnDestroy() { if (!on) return; tour?.Dispose(); alloc.Dispose(); draws.Dispose(); tris.Dispose(); }
    }
}
