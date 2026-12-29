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
    /// Copies the finished sound mix to a file. Runs on the audio thread.
    internal sealed class Tap : MonoBehaviour
    {
        public System.IO.FileStream file;
        public volatile int channels;
        byte[] bytes = Array.Empty<byte>();
        void OnAudioFilterRead(float[] data,int count)
        {
            var to = file;
            if (to==null) return;
            channels = count;
            if (bytes.Length!=data.Length*4) bytes = new byte[data.Length*4];
            Buffer.BlockCopy(data,0,bytes,0,bytes.Length);
            lock (to) if (to.CanWrite) to.Write(bytes,0,bytes.Length);
        }
    }

    /// Films the running game with ffmpeg: -record clip.mp4 -recordSeconds 45. Frames are taken by the clock as the game plays,
    /// 30 a second, and a late frame is repeated, so the film shows real pace and works with the screen locked.
    /// The sound is what the rider hears, taken from the listener and joined to the picture at the end.
    internal sealed class Recorder : MonoBehaviour
    {
        const int Rate = 30;
        readonly BlockingCollection<(byte[] data, int copies)> queue = new(75); // two and a half seconds, longer than the encoder takes to start
        readonly ConcurrentBag<byte[]> spare = new();
        Process film;
        Thread writer;
        RenderTexture shot;
        int late;
        Tap tap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!string.IsNullOrEmpty(Streets.Arg("-record"))) new GameObject("Recorder").AddComponent<Recorder>();
        }

        IEnumerator Start()
        {
            while (Hub.WorldReady==null || !Hub.WorldReady() || !Hub.Camera) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            string wanted = Streets.Arg("-recordSeconds");
            float seconds = string.IsNullOrEmpty(wanted) ? 45 : float.Parse(wanted,System.Globalization.CultureInfo.InvariantCulture);
            int w = Screen.width, h = Screen.height;
            shot = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            string path = Streets.Arg("-record"), picture = path+".picture.mp4", sound = path+".sound.raw";
            film = Process.Start(new ProcessStartInfo("ffmpeg",$"-v error -y -f rawvideo -pix_fmt rgba -s {w}x{h} -r {Rate} -i - -c:v h264_nvenc -preset p5 -cq 21 -pix_fmt yuv420p -movflags +faststart \"{picture}\"")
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
            // The mix passes through every filter beside the listener, which sits on the rider's camera.
            tap = Hub.Camera.gameObject.AddComponent<Tap>();
            UnityEngine.Debug.Log($"HR RECORD listens {Hub.Camera.GetComponent<AudioListener>()} filter {tap} rate {AudioSettings.outputSampleRate} volume {AudioListener.volume}");
            tap.file = new System.IO.FileStream(sound,System.IO.FileMode.Create,System.IO.FileAccess.Write,System.IO.FileShare.Read,1<<20);
            Streets.Zero = Time.unscaledTime; // scripted keys count from the first picture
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
            var heard = tap.file;
            tap.file = null;
            lock (heard) heard.Dispose();
            AsyncGPUReadback.WaitAllRequests();
            queue.CompleteAdding();
            while (writer.IsAlive || !film.HasExited) yield return null;
            film = Process.Start(new ProcessStartInfo("ffmpeg",$"-v error -y -i \"{picture}\" -f f32le -ar {AudioSettings.outputSampleRate} -ac {Mathf.Max(1,tap.channels)} -i \"{sound}\" -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart \"{path}\"")
                { UseShellExecute = false, CreateNoWindow = true });
            while (!film.HasExited) yield return null;
            if (film.ExitCode==0) { System.IO.File.Delete(picture); System.IO.File.Delete(sound); }
            UnityEngine.Debug.Log($"HR RECORD {total} frames, {late} repeated");
            Application.Quit();
        }

        void OnDestroy() { if (shot) shot.Release(); }
    }
}
