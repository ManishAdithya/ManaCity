using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.World
{
    /// Streams 256 m tiles around the player: built on worker threads, uploaded a little per frame.
    public sealed class WorldStreamer : MonoBehaviour, IGameSystem
    {
        public int Order => -1000;
        sealed class Tile { public TileData data; public GameObject root, near; public int tx, tz; public List<(Prop p, Matrix4x4[] m, Bounds b, int hue)> props = new List<(Prop, Matrix4x4[], Bounds, int)>(); }
        struct Part { public bool paint; public Mesh mesh; public Material mat; public int sub; public Matrix4x4 local; }

        CityIndex index; Library lib; readonly Dictionary<string, Tile> live = new Dictionary<string, Tile>(); readonly HashSet<string> pending = new HashSet<string>(), known = new HashSet<string>(); readonly ConcurrentQueue<(int x, int z, TileData d, Exception e)> done = new ConcurrentQueue<(int, int, TileData, Exception)>();
        readonly List<Part>[] parts = new List<Part>[(int)Prop.Count]; static readonly float[] Reach = { 330, 330, 330, 330, 70, 45, 230, 260, 130, 130, 140, 90, 70, 70, 80, 70, 60, 80, 70, 60, 50, 90, 80, 80 };
        int radius = 3; float detail = 150, reachScale = 1; SemaphoreSlim gate; Transform boards; float S;
        Material[] paints; readonly bool offProps = Hub.Off("props");

        public void Begin(WorldData w)
        {
            lib = Library.Get; if (!lib) { Debug.LogError("World library missing: run HR.EditorTools.ProjectSetup.Run"); return; }
            paints = Resources.LoadAll<Material>("Paints"); S = w.tileSize; index = new CityIndex(w); gate = new SemaphoreSlim(Mathf.Clamp(SystemInfo.processorCount / 4, 1, 3)); foreach (var t in w.tiles) known.Add(t); foreach (var k in index.edgesByTile.Keys) known.Add(k);
            for (int i = 0; i < parts.Length; i++) parts[i] = Collect(i < lib.props.Length ? lib.props[i] : null);
            Hub.WorldReady = Ready; Hub.ApplyQuality += Quality; Quality(2); Signs(w);
        }
        volatile bool closing; int working;
        void OnDestroy() { Hub.ApplyQuality -= Quality; Settle(); }
        void OnApplicationQuit() => Settle();
        /// Workers must not outlive the scripting runtime.
        void Settle() { closing = true; for (int i = 0; i < 300 && Volatile.Read(ref working) > 0; i++) Thread.Sleep(10); }
        void Quality(int q) { radius = q == 0 ? 2 : q == 1 ? 3 : 4; detail = q == 0 ? 90 : q == 1 ? 140 : 190; reachScale = q == 0 ? .6f : q == 1 ? .85f : 1.1f; }

        static List<Part> Collect(GameObject g)
        {
            var l = new List<Part>(); if (!g) return l;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { var r = f.GetComponent<MeshRenderer>(); if (!r || f.name.StartsWith("Mirror") || f.name == "Gauge") continue; for (int s = 0; s < f.sharedMesh.subMeshCount; s++) { var m = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]; if (m) l.Add(new Part { paint = m.name == "paint", mesh = f.sharedMesh, mat = m, sub = s, local = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }); } }
            return l;
        }

        Vector3 Focus => Hub.Player ? Hub.Player.position : Hub.StartPosition;
        (int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(p.z / S));
        bool Ready() { var (cx, cz) = At(Focus); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { string k = WorldData.TileKey(cx + i, cz + j); if (known.Contains(k) && !live.ContainsKey(k)) return false; } return true; }

        void Update()
        {
            if (index == null) return; var f = Focus; var (cx, cz) = At(f);
            for (int ring = 0; ring <= radius && pending.Count < 5; ring++) for (int i = -ring; i <= ring; i++) for (int j = -ring; j <= ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring || i * i + j * j > (radius + .5f) * (radius + .5f) || pending.Count >= 5) continue; int x = cx + i, z = cz + j; string k = WorldData.TileKey(x, z);
                        if (!known.Contains(k) || live.ContainsKey(k) || !pending.Add(k)) continue;
                        Interlocked.Increment(ref working); Task.Run(() => { gate.Wait(); try { if (!closing) done.Enqueue((x, z, TileBuilder.Build(index, x, z), null)); } catch (Exception e) { done.Enqueue((x, z, null, e)); } finally { gate.Release(); Interlocked.Decrement(ref working); } });
                    }
            // while riding, spend at most about 2 ms a frame on new tiles
            double limit = Ready() ? .002 : .05, t0 = Time.realtimeSinceStartupAsDouble;
            do
            {
                if (raising == null) { if (!done.TryDequeue(out var r)) break; string k = WorldData.TileKey(r.x, r.z); if (r.e != null) { Debug.LogException(r.e); known.Remove(k); pending.Remove(k); continue; } raising = Raise(r.d, r.x, r.z); }
                if (!raising.MoveNext()) raising = null; else if (raising.Current is Task) break;
            } while (Time.realtimeSinceStartupAsDouble - t0 < limit);
            List<string> drop = null;
            foreach (var kv in live)
            {
                var t = kv.Value; if (Mathf.Max(Mathf.Abs(t.tx - cx), Mathf.Abs(t.tz - cz)) > radius + 1) { (drop ??= new List<string>()).Add(kv.Key); continue; }
                var c = new Vector3(Mathf.Clamp(f.x, t.tx * S, t.tx * S + S), 0, Mathf.Clamp(f.z, t.tz * S, t.tz * S + S)); float dist = (c - new Vector3(f.x, 0, f.z)).magnitude; bool on = dist < (t.near.activeSelf ? detail + 20 : detail); if (on != t.near.activeSelf) t.near.SetActive(on);
            }
            if (drop != null) foreach (var k in drop) { Drop(live[k]); live.Remove(k); index.Forget(k); }
        }

        void Drop(Tile t) { foreach (var m in t.root.GetComponentsInChildren<MeshFilter>(true)) Destroy(m.sharedMesh); foreach (var c in t.root.GetComponentsInChildren<MeshCollider>(true)) Destroy(c.sharedMesh); Destroy(t.root); }

        System.Collections.IEnumerator raising;
        System.Collections.IEnumerator Raise(TileData d, int x, int z)
        {
            var t = new Tile { data = d, tx = x, tz = z, root = new GameObject("Tile " + d.key), near = new GameObject("Detail") }; t.root.transform.SetParent(transform, false); t.root.transform.position = d.origin; t.near.transform.SetParent(t.root.transform, false);
            for (int i = 0; i < (int)Mat.Count; i++) { Show(d.far[i], (Mat)i, t.root.transform, true); yield return null; Show(d.near[i], (Mat)i, t.near.transform, i != (int)Mat.Cable); yield return null; }
            t.near.SetActive(false);
            var g = new GameObject("Ground") { layer = Layers.Ground }; g.transform.SetParent(t.root.transform, false); var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(S / 2, -.5f, S / 2); bc.size = new Vector3(S, 1, S);
            var s = new GameObject("Solid") { layer = Layers.Static }; s.transform.SetParent(t.root.transform, false);
            if (d.solid.t.Count > 0) { var mc = s.AddComponent<MeshCollider>(); mc.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; var sm = d.solid.Upload("Solid"); var id = sm.GetEntityId(); Interlocked.Increment(ref working); var bake = Task.Run(() => { try { Physics.BakeMesh(id, false, MeshColliderCookingOptions.UseFastMidphase); } finally { Interlocked.Decrement(ref working); } }); while (!bake.IsCompleted) yield return bake; mc.sharedMesh = sm; yield return null; }
            foreach (var (p, r, h) in d.posts) { var c = s.AddComponent<CapsuleCollider>(); c.center = p - d.origin + Vector3.up * h * .5f; c.radius = r; c.height = h; }
            for (int i = 0; i < d.props.Length; i++)
            {
                var l = d.props[i]; if (l == null || parts[i].Count == 0) continue;
                // small spatial batches cull well and stay under the instancing limit
                var cells = new Dictionary<int, List<Matrix4x4>>(); foreach (var m in l) { int grid = i < 4 ? 4 : 7, k = Mathf.Clamp((int)((m.m03 - d.origin.x) / S * grid), 0, grid - 1) + grid * Mathf.Clamp((int)((m.m23 - d.origin.z) / S * grid), 0, grid - 1); if (i == (int)Prop.Scooter || i == (int)Prop.Bike) k += 49 * (int)((uint)(m.m03 * 13.7f + m.m23 * 7.3f + 1e6f) % 3); if (!cells.TryGetValue(k, out var q)) cells[k] = q = new List<Matrix4x4>(); q.Add(m); }
                foreach (var (k, q) in cells) for (int a = 0; a < q.Count; a += 400) { var arr = q.GetRange(a, Mathf.Min(400, q.Count - a)).ToArray(); var b = new Bounds(arr[0].GetColumn(3), Vector3.zero); foreach (var m in arr) b.Encapsulate(m.GetColumn(3)); b.Expand(new Vector3(8, 20, 8)); t.props.Add(((Prop)i, arr, b, k * 7 + x * 3 + z)); }
                yield return null;
            }
            live[d.key] = t; pending.Remove(d.key);
        }

        void Show(MeshBuf b, Mat m, Transform parent, bool shadow)
        {
            if (b == null || b.t.Count == 0) return; var g = new GameObject(m.ToString()) { layer = m == Mat.Road ? 4 : 0 }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = b.Upload(m.ToString()); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.materials[(int)m]; r.lightProbeUsage = LightProbeUsage.Off;
            r.shadowCastingMode = shadow && m != Mat.Road && m != Mat.Ground && m != Mat.Paver && m != Mat.Grass && m != Mat.Water ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            var cam = Hub.Camera; if (!cam || index == null || offProps) return; var eye = cam.transform.position;
            foreach (var t in live.Values) foreach (var (p, m, b, hue) in t.props)
                {
                    float dist = Mathf.Sqrt(b.SqrDistance(eye)), reach = Reach[(int)p] * reachScale; if (dist > reach) continue; bool tall = p <= Prop.Palm || p == Prop.Pole || p == Prop.Lamp; int lod = p <= Prop.Weed ? 0 : Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, dist / 9), 2)), 0, 5);
                    foreach (var q in parts[(int)p])
                    {
                        var rp = new RenderParams(q.paint ? paints[(hue & 0xffff) % paints.Length] : q.mat) { worldBounds = b, forceMeshLod = lod, shadowCastingMode = dist < (tall ? 80 : 26) ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, layer = tall ? 0 : 1 };
                        if (q.local.isIdentity) Graphics.RenderMeshInstanced(rp, q.mesh, q.sub, m); else { var x = Scratch(m, q.local); Graphics.RenderMeshInstanced(rp, q.mesh, q.sub, x, m.Length); }
                    }
                }
        }
        readonly Matrix4x4[] scratch = new Matrix4x4[400]; Matrix4x4[] Scratch(Matrix4x4[] m, Matrix4x4 l) { for (int i = 0; i < m.Length; i++) scratch[i] = m[i] * l; return scratch; }

        // ------------------------------------------------ signals and direction boards

        readonly List<(Renderer r, int node, int edge)> lamps = new List<(Renderer, int, int)>(); MaterialPropertyBlock mpb; float nextLamp;
        void Signs(WorldData w)
        {
            boards = new GameObject("Direction boards").transform; boards.SetParent(transform, false); mpb = new MaterialPropertyBlock();
            // green gantry boards along NH-44: rows follow art/signs/make.mjs
            void Board(float x, float z, int cell) { int best = -1; float bd = 60; for (int i = 0; i < w.edges.Length; i++) { var e = w.edges[i]; if (e.cls != "trunk" || !e.oneway || e.length < 40) continue; RoadMath.Sample(e, e.length * .5f, out var m, out _); float q = Vector2.Distance(new Vector2(m.x, m.z), new Vector2(x, z)); if (q < bd || best < 0 && q < 400) { bd = q; best = i; } } if (best < 0) return; var g = w.edges[best]; RoadMath.Sample(g, g.length * .5f, out var p, out var d); Gantry(p, d, g.width, cell); }
            Board(120, 420, 1); Board(-120, -330, 9); Board(240, 860, 2); Board(-60, -160, 7); Board(430, 1700, 11);
        }
        void Gantry(Vector3 p, Vector3 dir, float width, int cell)
        {
            var g = new GameObject("Gantry").transform; g.SetParent(boards, false); g.SetPositionAndRotation(p - RoadMath.Right(dir) * (width * .5f + .9f), Quaternion.LookRotation(dir)); var buf = new MeshBuf(); buf.Box(Vector3.zero, Vector3.right, Vector3.forward, .22f, 7, .22f, new Color32(150, 152, 155, 255)); buf.Box(new Vector3(2.6f, 6.7f, 0), Vector3.right, Vector3.forward, 5.4f, .16f, .16f, new Color32(150, 152, 155, 255)); buf.Box(new Vector3(3, 5.2f, .06f), Vector3.right, Vector3.forward, 4.6f, 1.5f, .06f, new Color32(120, 122, 124, 255)); Add(g, buf, lib.materials[(int)Mat.Metal]);
            var s = new MeshBuf(); float u = (cell % 2) * .5f, v = 1 - (cell / 2 + 1) / 6f; s.Quad(new Vector3(.72f, 5.22f, .02f), new Vector3(.72f, 6.68f, .02f), new Vector3(5.28f, 6.68f, .02f), new Vector3(5.28f, 5.22f, .02f), new Vector4(u, v), new Vector4(u, v + 1 / 6f), new Vector4(u + .5f, v + 1 / 6f), new Vector4(u + .5f, v), default, new Color32(255, 255, 255, 255)); var r = Add(g, s, new Material(lib.materials[(int)Mat.Sign])); r.sharedMaterial.SetTexture("_BaseMap", lib.boards);
            var c = g.gameObject.AddComponent<CapsuleCollider>(); c.radius = .15f; c.height = 6; c.center = Vector3.up * 3; g.gameObject.layer = Layers.Static;
        }
        MeshRenderer Add(Transform t, MeshBuf b, Material m) { var g = new GameObject("part"); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = b.Upload("part"); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return r; }

        void SignalPoles()
        {
            var pole = new MeshBuf(); pole.Box(Vector3.zero, Vector3.right, Vector3.forward, .14f, 3.4f, .14f, new Color32(214, 170, 30, 255)); pole.Box(new Vector3(0, 2.5f, -.05f), Vector3.right, Vector3.forward, .34f, 1.05f, .26f, new Color32(22, 22, 24, 255)); var pm = pole.Upload("signal"); var orb = new MeshBuf(); orb.Quad(new Vector3(-.12f, -.12f), new Vector3(-.12f, .12f), new Vector3(.12f, .12f), new Vector3(.12f, -.12f), Vector4.zero, new Vector4(0, 1), new Vector4(1, 1), new Vector4(1, 0), default, new Color32(255, 255, 255, 255)); var om = orb.Upload("lamp");
            foreach (var h in Hub.Signals)
            {
                var g = new GameObject("Signal").transform; g.SetParent(boards, false); var f = h.facing.sqrMagnitude > .1f ? h.facing : Vector3.forward; var at = h.pos; at.y = 0; g.SetPositionAndRotation(at, Quaternion.LookRotation(-f)); g.gameObject.AddComponent<MeshFilter>().sharedMesh = pm; g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = lib.materials[(int)Mat.Metal];
                for (int i = 0; i < 3; i++) { var o = new GameObject("lamp"); o.transform.SetParent(g, false); o.transform.localPosition = new Vector3(0, 3.35f - i * .32f, -.19f); o.AddComponent<MeshFilter>().sharedMesh = om; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.signalPole; r.shadowCastingMode = ShadowCastingMode.Off; lamps.Add((r, h.node, h.edge)); }
            }
        }
        void FixedUpdate()
        {
            if (index == null || Time.time < nextLamp) return; nextLamp = Time.time + .2f; if (lamps.Count == 0) { if (Hub.Signals.Count == 0) return; SignalPoles(); } var f = Focus;
            for (int i = 0; i < lamps.Count; i++) { var (r, n, e) = lamps[i]; if ((r.transform.position - f).sqrMagnitude > 90000) { if (r.enabled) r.enabled = false; continue; } r.enabled = true; var s = Hub.SignalState(n, e); int k = i % 3; bool on = k == 0 && s == HR.Core.Light.Red || k == 1 && s == HR.Core.Light.Amber || k == 2 && s == HR.Core.Light.Green; var c = k == 0 ? new Color(1, .05f, .02f) : k == 1 ? new Color(1, .5f, .02f) : new Color(.05f, 1, .35f); mpb.SetColor("_BaseColor", on ? c * 5 : c * .06f); r.SetPropertyBlock(mpb); }
        }
    }
}
