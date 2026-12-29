using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HR.Core
{
    /// Implement on a MonoBehaviour in HR.World or HR.Game. Bootstrap finds, creates and starts every system, so nobody edits the scene.
    public interface IGameSystem { int Order { get; } void Begin(WorldData world); }

    public enum Light { Green, Amber, Red }
    /// Time of day. Evening is the low golden sun the game has always had.
    public enum Hour { Morning, Evening, Sunset, Night }
    public struct SignalHead { public Vector3 pos; public Vector3 facing; public int node, edge; }

    /// What the rider is doing this step. HR.Game fills it; Vehicle/ArmRig turn it into visible motion.
    public struct Controls
    {
        public float speed;                       // m/s along +Z, negative when rolling back or reversing
        public float steer;                       // -1 left .. 1 right, the handlebar position actually used by the physics
        public float throttle, front, rear;       // 0..1
        public float clutch;                      // 0..1, pulled when stopped or changing gear
        public float dive;                        // fork travel, metres, + compresses the front
        public float squat;                       // rear suspension travel, metres, + compresses
        public float foot;                        // 0..1, foot down and pushing back (bike rollback)
        public bool reverse;                      // reverse gear or rollback engaged
    }

    /// Everything the two halves of the game share at runtime.
    public static class Hub
    {
        public const string Title = "Chowrastha";
        public static WorldData World;
        // --- set by HR.Game ---
        public static Transform Player;                 // moves with the ridden vehicle; streaming follows it
        public static Camera Camera;                    // the rider camera; HR.World attaches post-processing
        public static float PlayerSpeed;                // m/s
        public static List<SignalHead> Signals = new List<SignalHead>();
        public static Func<int, int, Light> SignalState = (node, edge) => Light.Green; // approach along edge into node
        /// True when traffic from this edge meets a signal at this node: the world draws the stop line, crossing and poles there. Set before any tile is built.
        public static Func<int, int, bool> Signalled = (node, edge) => false;
        public static Vector3 StartPosition; public static Quaternion StartRotation = Quaternion.identity;
        // --- set by HR.World ---
        public static Func<bool> WorldReady = () => true;       // colliders exist around Player
        /// How much of the surroundings is in place after a start or a jump, 0..1.
        public static Func<float> WorldLoaded = () => 1;
        public static float Brightness;                         // stops of light added to the picture, set by the player
        public static Action<int> ApplyQuality = q => { };       // 0 low, 1 medium, 2 high
        /// Profiling aid: -off planar,ssao,shadows,post,props,traffic,mirrors
        public static bool Off(string what) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-off"); return i >= 0 && i + 1 < a.Length && a[i + 1].Split(',').Contains(what); }
        /// -camera x,y,z,yaw,pitch[,field of view][|next view …] holds the view still, for checking places. With several views one picture is taken of each.
        public static readonly float[][] Views = ReadViews(); public static int ViewAt; public static float[] View => ViewAt < Views.Length ? Views[ViewAt] : null;
        static float[][] ReadViews() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-camera"); return i < 0 || i + 1 >= a.Length ? new float[0][] : Array.ConvertAll(a[i + 1].Split('|'), v => Array.ConvertAll(v.Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture))); }
        public static float Wetness = 0.12f;
        // --- chosen by the player (HR.Game keeps them in the settings, HR.UI shows them, then calls ApplyAir) ---
        public static Hour Hour = Hour.Evening; public static bool Monsoon;
        /// How busy the roads are: 0 quiet, 1 usual, 2 rush hour.
        public static int Crowd = 1;
        public static Action ApplyAir = () => { };
        // --- set by HR.World every frame while the light or the weather changes ---
        /// 0 by day, 1 at night: lamps, head lights and shop lights follow it.
        public static float Dark;
        /// 0 dry .. 1 heavy rain: sound, spray, grip.
        public static float Rain;
        /// Every vehicle on the road with its lamps, for HR.World to light after dark.
        public static readonly HashSet<Lit> Lamps = new HashSet<Lit>();
    }

    /// Lamps of one vehicle, in the space of `at`.
    public sealed class Lit { public Transform at; public Vector3 head, tail, half; public bool single, brake; }

    /// Cost of each system this frame in milliseconds, for -trace. Costs nothing when tracing is off.
    public static class Cost
    {
        public static bool On; public static readonly Dictionary<string, double> Now = new Dictionary<string, double>(); public static string Note = "";
        public static long Start() => On ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        public static void Stop(string what, long from) { if (!On) return; Now.TryGetValue(what, out double t); Now[what] = t + (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
    }

    /// Photo mode. HR.Game owns the camera and the file, HR.UI the screen around it.
    public static class Photo
    {
        public static bool On; public static Action Open = () => { }, Close = () => { }, Shoot = () => { };
        public static float Fov = 55, Roll; /// 0 sharp everywhere, 1 strong blur behind the subject
        public static float Blur; public static float Focus = 6; public static bool Hidden; // Hidden: the screen shows only the picture
        /// Path of a picture that has just been written.
        public static Action<string> Saved = p => { };
    }

    /// Collision layers (indices only; no names needed).
    public static class Layers { public const int Ground = 8, Static = 9, Traffic = 10, Player = 11, Pedestrian = 12; }

    /// Models live in Resources/Vehicles/<id>. Origin on the ground at the vehicle centre, +Z forward, metres.
    /// Optional child names: Wheel_* (spin about local X), Steer (turns about local Y), Mirror_L, Mirror_R (flat glass, faces rider),
    /// Needle_Speed (turns about local Z), Eye (rider camera), Seat_* (rider mounts), Light_Brake, Light_Head.
    public static class VehicleIds
    {
        public const string PlayerBike = "player_bike", PlayerAuto = "player_auto";
        public static readonly string[] Traffic = { "auto", "scooter", "motorcycle", "hatchback", "sedan", "suv", "bus", "truck" };
        public static GameObject Load(string id) => Resources.Load<GameObject>("Vehicles/" + id);
    }

    public class Bootstrap : MonoBehaviour
    {
        /// Raised just before the city is read from disk, so something can be on the screen by then.
        public static event Action Starting;
        /// While these are set and false the city is not read yet, or not set up yet.
        public static Func<bool> Wait, WaitToSetUp;
        /// 0 while the city is read, 1 once it is.
        public static bool Read;
        System.Collections.IEnumerator Start()
        {
            Starting?.Invoke(); yield return null; yield return null; while (Wait != null && !Wait()) yield return null;
            float t0 = Time.realtimeSinceStartup; Read = false; string root = WorldData.Root; var read = System.Threading.Tasks.Task.Run(() => WorldData.Load(root)); while (!read.IsCompleted) yield return null;
            Hub.World = read.GetAwaiter().GetResult(); Read = true; float t1 = Time.realtimeSinceStartup; yield return null; while (WaitToSetUp != null && !WaitToSetUp()) yield return null; float t2 = Time.realtimeSinceStartup;
            var types = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("HR."))
                .SelectMany(a => a.GetTypes()).Where(t => !t.IsAbstract && typeof(IGameSystem).IsAssignableFrom(t) && typeof(MonoBehaviour).IsAssignableFrom(t));
            foreach (var s in types.Select(t => (IGameSystem)new GameObject(t.Name).AddComponent(t)).OrderBy(s => s.Order).ToList()) s.Begin(Hub.World);
            Debug.Log($"HR START read {t1 - t0:F1} s, set up {Time.realtimeSinceStartup - t2:F1} s");
        }
    }
}
