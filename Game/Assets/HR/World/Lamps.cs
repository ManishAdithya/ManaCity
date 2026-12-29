using System.Collections.Generic;
using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.World
{
    /// Street lamps and shop light after dark. Every lamp in view gets a halo; the nearest ones are real lights, taken from a small pool and faded in and out by distance.
    public sealed class Lamps : MonoBehaviour
    {
        struct Spot { public Vector3 p, dir; public Color c; public float power, range, halo; public bool shop; }
        const int Pool = 44; const float Reach = 78, HaloReach = 420; readonly UnityEngine.Light[] pool = new UnityEngine.Light[Pool]; readonly Dictionary<object, Spot[]> tiles = new Dictionary<object, Spot[]>(); readonly List<(float d, Spot s)> near = new List<(float, Spot)>(256);
        // halos are gathered twice a second, or after a few metres, and then only drawn: walking through every lamp of the town in every frame is slow
        sealed class Sheet { public readonly Matrix4x4[] at = new Matrix4x4[400]; public readonly Vector4[] tint = new Vector4[400]; public int n; } readonly List<Sheet> sheets = new List<Sheet>(); Vector3 gathered; float stale, shone;
        Mesh card; MaterialPropertyBlock block; static readonly int GlowId = Shader.PropertyToID("_Glow"); static Lamps one; Vector3 last; float again;
        static readonly Color Sodium = new Color(1, .62f, .26f), Led = new Color(.86f, .93f, 1), Warm = new Color(1, .80f, .54f);
        void Awake() => one = this;

        /// A tile came: note its lamps. Called by the streamer with the finished, lifted objects.
        internal static void Come(object key, List<(Prop p, Matrix4x4[] m, Bounds b)> props, List<(Vector3 p, Vector3 n, float w)> shops, List<Vector3> heads = null)
        {
            if (!one) return; var l = new List<Spot>(); foreach (var (p, m, _) in props)
            {
                if (p != Prop.Pole && p != Prop.Lamp) continue; foreach (var q in m)
                {
                    uint h = (uint)(Mathf.RoundToInt(q.m03 * 3) * 73856093 ^ Mathf.RoundToInt(q.m23 * 3) * 19349663); if (h % 100 < (p == Prop.Pole ? 14 : 4)) continue; // some never work
                    // whole streets share one kind of lamp
                    uint street = Geo.Hash("lamp" + Mathf.FloorToInt(q.m03 / 180) + "." + Mathf.FloorToInt(q.m23 / 180)); var c = street % 100 < 34 ? Sodium : Led; if (p == Prop.Lamp) { foreach (int s in new[] { -1, 1 }) l.Add(new Spot { p = q.MultiplyPoint3x4(new Vector3(s * 2.25f, 8.98f, 0)), dir = Vector3.down, c = c, power = 92, range = 26, halo = 1.5f }); }
                    else l.Add(new Spot { p = q.MultiplyPoint3x4(new Vector3(Arm, 6.52f, 0)), dir = Vector3.down, c = c, power = 54, range = 21, halo = 1.1f });
                }
            }
            if (heads != null) foreach (var p in heads) { uint street = Geo.Hash("lamp" + Mathf.FloorToInt(p.x / 180) + "." + Mathf.FloorToInt(p.z / 180)); l.Add(new Spot { p = p, dir = Vector3.down, c = street % 100 < 34 ? Sodium : Led, power = 92, range = 26, halo = 1.5f }); }
            if (shops != null) foreach (var (p, n, w) in shops) { uint h = (uint)(Mathf.RoundToInt(p.x * 5) * 73856093 ^ Mathf.RoundToInt(p.z * 5) * 19349663); if (h % 100 < 22) continue; l.Add(new Spot { p = p, dir = (n + Vector3.down * .9f).normalized, c = h % 3 == 0 ? Warm : h % 3 == 1 ? Led : new Color(1, .93f, .82f), power = 9 + w * 2.2f, range = 8.5f, halo = 0, shop = true }); }
            one.tiles[key] = l.ToArray(); one.again = 0; one.stale = 0;
        }
        internal static void Leave(object key) { if (one) { one.tiles.Remove(key); one.again = 0; one.stale = 0; } }
        /// Where the arm of the pole model holds the lamp.
        const float Arm = 1.7f;

        void LateUpdate()
        {
            var cam = Hub.Camera; if (Hub.Dark < .3f || !cam) { if (pool[0] && pool[0].enabled) foreach (var l in pool) l.enabled = false; return; }
            if (!pool[0]) for (int i = 0; i < Pool; i++) { var g = new GameObject("Lamp"); g.transform.SetParent(transform, false); var l = pool[i] = g.AddComponent<UnityEngine.Light>(); l.type = LightType.Spot; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.enabled = false; }
            if (!card) { card = new Mesh { name = "Card" }; card.SetVertices(new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }); card.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); card.UploadMeshData(false); block = new MaterialPropertyBlock(); }
            var e = cam.transform.position; var f = cam.transform.forward; float k = Mathf.InverseLerp(.3f, 1, Hub.Dark), level = Mathf.Lerp(.35f, 1, k);
            again -= Time.unscaledDeltaTime; if (again <= 0 || (e - last).sqrMagnitude > 4)
            {
                again = .25f; last = e; near.Clear(); foreach (var t in tiles.Values) foreach (var s in t) { var d = s.p - e; float r = d.magnitude; float far = s.shop ? Reach * .6f : Reach; if (r > far) continue; float rank = r * (s.shop ? 1.5f : 1) + (Vector3.Dot(d, f) < -s.range * .8f ? 60 : 0); near.Add((rank, s)); }
                near.Sort((a, b) => a.d.CompareTo(b.d)); float edge = near.Count > Pool ? near[Pool].d : 1e9f;
                for (int i = 0; i < Pool; i++)
                {
                    var l = pool[i]; if (i >= near.Count) { l.enabled = false; continue; } var (rank, s) = near[i]; float r = (s.p - e).magnitude, far = s.shop ? Reach * .6f : Reach, fade = Mathf.Clamp01((far - r) / 16) * Mathf.Clamp01((edge - rank) / 12); if (fade <= 0) { l.enabled = false; continue; }
                    l.enabled = true; l.transform.SetPositionAndRotation(s.p, Quaternion.LookRotation(s.dir, Mathf.Abs(s.dir.y) > .95f ? Vector3.forward : Vector3.up)); l.color = s.c; l.intensity = s.power * fade * level; l.range = s.range; l.spotAngle = s.shop ? 150 : 142; l.innerSpotAngle = s.shop ? 60 : 50;
                }
            }
            // halos
            stale -= Time.unscaledDeltaTime; if (stale <= 0 || (e - gathered).sqrMagnitude > 64 || Mathf.Abs(shone - level) > .01f)
            {
                stale = .5f; gathered = e; shone = level; foreach (var s in sheets) s.n = 0; int w = 0;
                foreach (var t in tiles.Values) foreach (var s in t) { if (s.halo <= 0) continue; var d = s.p - e; if (d.sqrMagnitude > HaloReach * HaloReach) continue; if (w == sheets.Count) sheets.Add(new Sheet()); var q = sheets[w]; q.at[q.n] = Matrix4x4.Translate(s.p); var c = s.c * (1.6f * level); q.tint[q.n++] = new Vector4(c.r, c.g, c.b, s.halo); if (q.n == 400) w++; }
            }
            var rp = new RenderParams(Library.Get.glow) { worldBounds = new Bounds(e, Vector3.one * HaloReach * 2), camera = cam, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 1 };
            foreach (var s in sheets) if (s.n > 0) { block.SetVectorArray(GlowId, s.tint); Graphics.RenderMeshInstanced(rp, card, 0, s.at, s.n); }
        }
    }
}
