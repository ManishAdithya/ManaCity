using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.Game
{
    /// Films the running game with ffmpeg: -record clip.mp4 -recordSeconds 45. Frames are taken by the clock as the game plays,
    /// 30 a second, and a late frame is repeated, so the film shows real pace and works with the screen locked.
    internal sealed class Recorder : MonoBehaviour
    {
        const int Rate = 30;
        readonly BlockingCollection<(byte[] data, int copies)> queue = new(12);
        readonly ConcurrentBag<byte[]> spare = new();
        Process film;
        Thread writer;
        RenderTexture shot;
        int late;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!string.IsNullOrEmpty(Streets.Arg("-record"))) new GameObject("Recorder").AddComponent<Recorder>();
        }

        IEnumerator Start()
        {
            while (Hub.WorldReady==null || !Hub.WorldReady()) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            string wanted = Streets.Arg("-recordSeconds");
            float seconds = string.IsNullOrEmpty(wanted) ? 45 : float.Parse(wanted,System.Globalization.CultureInfo.InvariantCulture);
            int w = Screen.width, h = Screen.height;
            shot = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            film = Process.Start(new ProcessStartInfo("ffmpeg",$"-v error -y -f rawvideo -pix_fmt rgba -s {w}x{h} -r {Rate} -i - -c:v h264_nvenc -preset p5 -cq 21 -pix_fmt yuv420p -movflags +faststart \"{Streets.Arg("-record")}\"")
                { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            writer = new Thread(() =>
            {
                foreach (var (data,copies) in queue.GetConsumingEnumerable())
                {
                    for (int i=0; i<copies; i++) film.StandardInput.BaseStream.Write(data,0,data.Length);
                    spare.Add(data);
                }
                film.StandardInput.Close();
            });
            writer.Start();
            var end = new WaitForEndOfFrame();
            float begin = Time.realtimeSinceStartup;
            int last = -1, total = Mathf.RoundToInt(seconds*Rate);
            while (last<total-1)
            {
                yield return end;
                int now = Mathf.Min(total-1,(int)((Time.realtimeSinceStartup-begin)*Rate));
                if (now<=last) continue;
                int copies = now-last;
                late += copies-1;
                last = now;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(shot);
                AsyncGPUReadback.Request(shot,0,TextureFormat.RGBA32,r =>
                {
                    if (r.hasError) return;
                    var from = r.GetData<byte>();
                    if (!spare.TryTake(out var data)) data = new byte[from.Length];
                    from.CopyTo(data);
                    queue.Add((data,copies));
                });
            }
            AsyncGPUReadback.WaitAllRequests();
            queue.CompleteAdding();
            while (writer.IsAlive || !film.HasExited) yield return null;
            UnityEngine.Debug.Log($"HR RECORD {total} frames, {late} repeated");
            Application.Quit();
        }

        void OnDestroy() { if (shot) shot.Release(); }
    }
}
