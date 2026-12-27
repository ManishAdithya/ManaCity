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
        sealed class Tile { public TileData data; public GameObject root; public GameObject[] near; public int tx, tz; public List<(Prop p, Matrix4x4[] m, Bounds b)> props = new List<(Prop, Matrix4x4[], Bounds)>(); }
        struct Part { public bool paint; public Mesh mesh; public Material mat; public int sub; public Matrix4x4 local; }

        CityIndex index; Library lib; readonly Dictionary<string, Tile> live = new Dictionary<string, Tile>(); readonly HashSet<string> pending = new HashSet<string>(), known = new HashSet<string>(); readonly ConcurrentQueue<(int x, int z, TileData d, Exception e)> done = new ConcurrentQueue<(int, int, TileData, Exception)>();
        readonly List<Part>[] parts = new List<Part>[(int)Prop.Count], far1 = new List<Part>[(int)Prop.Count], far2 = new List<Part>[(int)Prop.Count]; static readonly float[] Reach = { 380, 380, 380, 380, 260, 330, 85, 45, 230, 260, 120, 120, 150, 90, 70, 70, 80, 70, 60, 80, 70, 60, 50, 90, 80, 80, 120, 120, 120, 150, 170, 170, 170, 170, 190, 130, 130, 75, 260, 75, 130, 220 };
        static bool Parked(Prop p) => p == Prop.Scooter || p == Prop.Bike || p >= Prop.ScooterB && p <= Prop.Van;
        int radius = 3; float detail = 150, reachScale = 1; SemaphoreSlim gate; Transform boards; float S;
        Material[] paints; readonly bool offProps = Hub.Off("props");

        public void Begin(WorldData w)
        {
            lib = Library.Get; if (!lib) { Debug.LogError("World library missing: run HR.EditorTools.ProjectSetup.Run"); return; }
            paints = Resources.LoadAll<Material>("Paints"); S = w.tileSize; index = new CityIndex(w); gate = new SemaphoreSlim(Mathf.Clamp(SystemInfo.processorCount / 4, 1, 3)); foreach (var t in w.tiles) known.Add(t); foreach (var k in index.edgesByTile.Keys) known.Add(k);
            GameObject Of(GameObject[] a, int i) => a != null && i < a.Length ? a[i] : null; for (int i = 0; i < parts.Length; i++) { parts[i] = Collect(Of(lib.props, i)); far1[i] = Collect(Of(lib.far1, i)); far2[i] = Collect(Of(lib.far2, i)); }
            Hub.WorldReady = Ready; Hub.ApplyQuality += Quality; Quality(2); Signs(w);
        }
        volatile bool closing; int working;
        void OnDestroy() { Hub.ApplyQuality -= Quality; Settle(); }
        void OnApplicationQuit() => Settle();
        /// Workers must not outlive the scripting runtime.
        void Settle() { closing = true; for (int i = 0; i < 300 && Volatile.Read(ref working) > 0; i++) Thread.Sleep(10); }
        void Quality(int q) { radius = q == 0 ? 2 : q == 1 ? 3 : 4; detail = q == 0 ? 70 : q == 1 ? 105 : 135; reachScale = q == 0 ? .6f : q == 1 ? .85f : 1.1f; }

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
            if (countProps) { int gc = GC.CollectionCount(0); if (Time.unscaledDeltaTime > .021f && Time.timeSinceLevelLoad > 3) Debug.Log($"HR SPIKE {Time.unscaledDeltaTime * 1000:0.0} ms at {Time.timeSinceLevelLoad:0.0}s gc {gc - gcWas} streaming {spent * 1000:0.0} ms {step} drops {dropped}"); gcWas = gc; spent = 0; step = ""; dropped = 0; }
            // while riding, spend at most about 2 ms a frame on new tiles
            double limit = Ready() ? .002 : .05, t0 = Time.realtimeSinceStartupAsDouble;
            do
            {
                if (raising == null) { if (!done.TryDequeue(out var r)) break; string k = WorldData.TileKey(r.x, r.z); if (r.e != null) { Debug.LogException(r.e); known.Remove(k); pending.Remove(k); continue; } raising = Raise(r.d, r.x, r.z); }
                double u0 = Time.realtimeSinceStartupAsDouble; bool more = raising.MoveNext(); if (countProps) { double u = Time.realtimeSinceStartupAsDouble - u0; spent += u; if (u > .002) step += $"{what} {u * 1000:0.0};"; } if (!more) raising = null; else if (raising.Current is Task) break;
            } while (Time.realtimeSinceStartupAsDouble - t0 < limit);
            List<string> drop = null;
            foreach (var kv in live)
            {
                var t = kv.Value; if (Mathf.Max(Mathf.Abs(t.tx - cx), Mathf.Abs(t.tz - cz)) > radius + 1) { (drop ??= new List<string>()).Add(kv.Key); continue; }
                var c = new Vector3(Mathf.Clamp(f.x, t.tx * S, t.tx * S + S), 0, Mathf.Clamp(f.z, t.tz * S, t.tz * S + S)); if ((c - new Vector3(f.x, 0, f.z)).magnitude > detail + 60) { foreach (var g in t.near) if (g && g.activeSelf) g.SetActive(false); continue; }
                const int N = TileData.NearCells; float q = S / N; for (int i = 0; i < t.near.Length; i++) { var g = t.near[i]; if (!g) continue; float x0 = t.tx * S + i % N * q, z0 = t.tz * S + i / N * q, dx = f.x - Mathf.Clamp(f.x, x0, x0 + q), dz = f.z - Mathf.Clamp(f.z, z0, z0 + q), far = detail + (g.activeSelf ? 12 : 0); bool on = dx * dx + dz * dz < far * far; if (on != g.activeSelf) g.SetActive(on); }
            }
            if (drop != null) foreach (var k in drop) { dropped++; Drop(live[k]); live.Remove(k); index.Forget(k); }
        }

        void Drop(Tile t) { foreach (var m in t.root.GetComponentsInChildren<MeshFilter>(true)) Destroy(m.sharedMesh); foreach (var c in t.root.GetComponentsInChildren<MeshCollider>(true)) Destroy(c.sharedMesh); Destroy(t.root); }

        int gcWas, dropped; double spent; string step = "", what = "";
        System.Collections.IEnumerator raising;
        System.Collections.IEnumerator Raise(TileData d, int x, int z)
        {
            var t = new Tile { data = d, tx = x, tz = z, root = new GameObject("Tile " + d.key), near = new GameObject[TileData.NearCells * TileData.NearCells] }; t.root.transform.SetParent(transform, false); t.root.transform.position = d.origin;
            for (int i = 0; i < (int)Mat.Count; i++) {
                if (d.farCut[i] != null) foreach (var b in d.farCut[i]) { if (b == null) continue; if (countProps) what = $"far {(Mat)i} {b.t.Count / 3}"; Show(b, (Mat)i, t.root.transform, true); yield return null; }
                if (d.nearCut[i] != null) for (int k = 0; k < d.nearCut[i].Length; k++) { var b = d.nearCut[i][k]; if (b == null) continue; if (!t.near[k]) { t.near[k] = new GameObject("Detail"); t.near[k].SetActive(false); t.near[k].transform.SetParent(t.root.transform, false); } if (countProps) what = $"near {(Mat)i} {b.t.Count / 3}"; Show(b, (Mat)i, t.near[k].transform, i != (int)Mat.Cable); yield return null; }
            }
            what = "colliders"; var g = new GameObject("Ground") { layer = Layers.Ground }; g.transform.SetParent(t.root.transform, false); var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(S / 2, -.5f, S / 2); bc.size = new Vector3(S, 1, S);
            var s = new GameObject("Solid") { layer = Layers.Static }; s.transform.SetParent(t.root.transform, false);
            if (d.solid.t.Count > 0) { var mc = s.AddComponent<MeshCollider>(); mc.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; var sm = d.solid.Upload("Solid"); var id = sm.GetEntityId(); Interlocked.Increment(ref working); var bake = Task.Run(() => { try { Physics.BakeMesh(id, false, MeshColliderCookingOptions.UseFastMidphase); } finally { Interlocked.Decrement(ref working); } }); while (!bake.IsCompleted) yield return bake; mc.sharedMesh = sm; what = "posts"; yield return null; }
            int placed = 0; foreach (var (p, r, h) in d.posts) { var c = s.AddComponent<CapsuleCollider>(); c.center = p - d.origin + Vector3.up * h * .5f; c.radius = r; c.height = h; if (++placed % 24 == 0) yield return null; }
            foreach (var q in d.batches) if (parts[(int)q.p].Count > 0) t.props.Add(q);
            live[d.key] = t; pending.Remove(d.key);
        }

        void Show(MeshBuf b, Mat m, Transform parent, bool shadow)
        {
            if (b == null || b.t.Count == 0) return; var g = new GameObject(m.ToString()) { layer = m == Mat.Road ? 4 : m == Mat.Contact ? 1 : 0 }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = b.Upload(m.ToString()); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.materials[(int)m]; r.lightProbeUsage = LightProbeUsage.Off;
            r.shadowCastingMode = shadow && m != Mat.Road && m != Mat.Ground && m != Mat.Paver && m != Mat.Grass && m != Mat.Water && m != Mat.Yard && m != Mat.Contact ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// Every object picks its own detail level. What the rider sees and what only the mirrors or shadows need are drawn separately, so each camera can skip the other half.
        sealed class Bucket { public Prop p; public int lod; public bool front; public readonly List<Matrix4x4> m = new List<Matrix4x4>(64), shade = new List<Matrix4x4>(16); public readonly List<Matrix4x4>[] tint = new List<Matrix4x4>[Hues]; public Bounds b; public float near; }
        const int Lods = 9, Hues = 4; readonly Bucket[] buckets = new Bucket[(int)Prop.Count * Lods * 2]; readonly List<Bucket> live2 = new List<Bucket>(); readonly Plane[] planes = new Plane[6]; readonly Matrix4x4[] scratch = new Matrix4x4[400];
        static float Size(Prop p) => p <= Prop.Palm ? 9 : p == Prop.Pole || p == Prop.Lamp ? 5 : p == Prop.Shelter ? 4 : 2.4f;
        void LateUpdate()
        {
            var cam = Hub.Camera; if (!cam || index == null || offProps) return; var eye = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, planes); foreach (var k in live2) { k.m.Clear(); k.shade.Clear(); foreach (var l in k.tint) l?.Clear(); } live2.Clear();
            Vector3 n0 = planes[0].normal, n1 = planes[1].normal, n2 = planes[2].normal, n3 = planes[3].normal; float d0 = planes[0].distance, d1 = planes[1].distance, d2 = planes[2].distance, d3 = planes[3].distance;
            foreach (var t in live.Values) foreach (var (p, m, b) in t.props)
                {
                    float reach = Reach[(int)p] * reachScale; if (b.SqrDistance(eye) > reach * reach) continue; float size = Size(p); bool tree = p <= Prop.Palm, parked = Parked(p) || p == Prop.Fruit || p == Prop.Snacks || p == Prop.Cow; float back = tree ? 95 : 48; bool tall = tree || p == Prop.Pole || p == Prop.Lamp || p == Prop.Shelter; float shadeFront = tree ? 100 : tall ? 60 : parked ? 32 : 16, shadeBack = tree ? 55 : tall ? 50 : 7;
                    for (int i = 0; i < m.Length; i++)
                    {
                        var c = new Vector3(m[i].m03, m[i].m13 + size * .4f, m[i].m23); float dist = Vector3.Distance(c, eye); if (dist > reach) continue;
                        bool front = Vector3.Dot(n0, c) + d0 > -size && Vector3.Dot(n1, c) + d1 > -size && Vector3.Dot(n2, c) + d2 > -size && Vector3.Dot(n3, c) + d3 > -size; if (!front && dist > back) continue;
                        int lod = tree ? dist < 20 ? 0 : dist < 70 ? 1 : 2 : Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, dist / (parked ? 3.6f : p <= Prop.Weed ? 6 : 7)), 2) * (parked ? 1.75f : p <= Prop.Weed ? 1.3f : 1)), 0, p <= Prop.Weed ? 4 : Lods - 2); if (!front && lod < Lods - 1 && (!tree || lod == 0)) lod++; if (parked && lod > 3) lod |= 1; // few distinct levels keep the draw count low
                        int hue = parked ? (int)((uint)(c.x * 13.7f + c.z * 7.3f + 1e6f) % Hues) : 0, key = ((int)p * Lods + lod) * 2 + (front ? 1 : 0); var k = buckets[key] ??= new Bucket { p = p, lod = lod, front = front }; if (k.m.Count == 0) { live2.Add(k); k.b = new Bounds(c, Vector3.zero); k.near = dist; } else { k.b.Encapsulate(c); if (dist < k.near) k.near = dist; } k.m.Add(m[i]); if (dist < (front ? shadeFront : shadeBack)) k.shade.Add(m[i]); if (parked) (k.tint[hue] ??= new List<Matrix4x4>(16)).Add(m[i]);
                    }
                }
            if (countProps && Time.frameCount % 200 == 0) Tally();
            foreach (var k in live2)
            {
                if (noTrees && k.p <= Prop.Weed || noParked && Parked(k.p)) continue; bool tree = k.p <= Prop.Palm, tall = tree || k.p == Prop.Pole || k.p == Prop.Lamp || k.p == Prop.Shelter; k.b.Expand(Size(k.p) * 2.4f); int pi = (int)k.p, layer = tall ? 0 : 1;
                // only the copies close enough to throw a visible shadow go into the shadow map, a step or two coarser
                if (tree && far1[pi].Count > 0) { Draw(k, k.lod == 0 ? parts[pi] : k.lod == 1 ? far1[pi] : far2[pi], -k.lod, false, layer); if (k.shade.Count > 0) Draw(k, k.lod == 0 ? far1[pi] : far2[pi], 0, true, layer); }
                else { int lod = tree ? 0 : k.lod; Draw(k, parts[pi], lod, false, layer); if (k.shade.Count > 0) Draw(k, parts[pi], lod + (Parked(k.p) ? 2 : 1), true, layer); }
            }
        }
        readonly bool countProps = Hub.Off("count"), noTrees = Hub.Off("trees"), noParked = Hub.Off("parked");
        /// With -off count: triangles sent for each kind of object, to the log.
        int calls; readonly int[] callsBy = new int[(int)Prop.Count];
        void Tally()
        {
            var cs = new System.Text.StringBuilder("HR TALLY draws " + calls / 200); for (int i = 0; i < callsBy.Length; i++) { if (callsBy[i] >= 200) cs.Append(' ').Append((Prop)i).Append(' ').Append(callsBy[i] / 200); callsBy[i] = 0; } calls = 0; Debug.Log(cs.ToString());
            var sum = new Dictionary<Prop, (long tris, int n, string lods)>(); long all = 0;
            foreach (var k in live2) { long t = 0; bool tree = k.p <= Prop.Palm; int lod = tree ? 0 : k.lod; foreach (var q in tree && far1[(int)k.p].Count > 0 ? k.lod == 0 ? parts[(int)k.p] : k.lod == 1 ? far1[(int)k.p] : far2[(int)k.p] : parts[(int)k.p]) t += q.mesh.GetLod(q.sub, Mathf.Min(lod, q.mesh.lodCount - 1)).indexCount / 3; t *= k.m.Count; all += t; sum.TryGetValue(k.p, out var o); sum[k.p] = (o.tris + t, o.n + k.m.Count, o.lods + " " + k.lod + (k.front ? "f" : "b") + k.m.Count); }
            var l = new List<KeyValuePair<Prop, (long tris, int n, string lods)>>(sum); l.Sort((a, b) => b.Value.tris.CompareTo(a.Value.tris)); long near = 0, wide = 0, nearN = 0, wideN = 0; foreach (var t in live.Values) foreach (var mf in t.root.GetComponentsInChildren<MeshFilter>()) { long c = mf.sharedMesh.GetIndexCount(0) / 3; if (mf.transform.parent.name == "Detail") { near += c; nearN++; } else { wide += c; wideN++; } } Debug.Log($"HR TALLY tiles detail {near / 1000}k in {nearN}, wide {wide / 1000}k in {wideN}"); var w = new System.Text.StringBuilder("HR TALLY " + all / 1000 + "k\n"); foreach (var e in l) w.Append("HR TALLY ").Append(e.Key).Append(' ').Append(e.Value.tris / 1000).Append("k n").Append(e.Value.n).Append(" lods ").Append(parts[(int)e.Key].Count > 0 ? parts[(int)e.Key][0].mesh.lodCount : 0).Append(e.Value.lods).Append('\n'); Debug.Log(w.ToString());
        }
        void Draw(Bucket k, List<Part> set, int lod, bool shade, int layer)
        {
            var shadow = shade ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off;
            foreach (var q in set)
            {
                if (shade || !q.paint || k.tint[0] == null && k.tint[1] == null && k.tint[2] == null && k.tint[3] == null) { Send(k, q, q.paint ? paints[0] : q.mat, shade ? k.shade : k.m, lod, shadow, layer); continue; }
                for (int h = 0; h < Hues; h++) if (k.tint[h] != null && k.tint[h].Count > 0) Send(k, q, paints[((int)k.p * 3 + h * 7) % paints.Length], k.tint[h], lod, shadow, layer);
            }
        }
        void Send(Bucket k, Part q, Material mat, List<Matrix4x4> m, int lod, ShadowCastingMode shadow, int layer)
        {
            calls++; callsBy[(int)k.p]++;
            var rp = new RenderParams(mat) { worldBounds = k.b, forceMeshLod = Mathf.Min(lod < 0 ? q.mat.name == "bark" ? -2 * lod : 0 : lod, Mathf.Max(0, q.mesh.lodCount - 1)), shadowCastingMode = shadow, receiveShadows = true, layer = layer };
            for (int a = 0; a < m.Count; a += 400) { int n = Mathf.Min(400, m.Count - a); if (q.local.isIdentity) Graphics.RenderMeshInstanced(rp, q.mesh, q.sub, m, n, a); else { for (int i = 0; i < n; i++) scratch[i] = m[a + i] * q.local; Graphics.RenderMeshInstanced(rp, q.mesh, q.sub, scratch, n); } }
        }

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
            var orb = new MeshBuf(); int hub = orb.Add(Vector3.zero, Vector3.back, new Vector4(.5f, .5f), default, new Color32(255, 255, 255, 255)); for (int i = 0; i <= 20; i++) { float a = i * Mathf.PI / 10; orb.Add(new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * .142f, Vector3.back, new Vector4(.5f + Mathf.Sin(a) * .5f, .5f + Mathf.Cos(a) * .5f), default, new Color32(255, 255, 255, 255)); if (i > 0) { orb.t.Add(hub); orb.t.Add(hub + i); orb.t.Add(hub + i + 1); } } var om = orb.Upload("lamp");
            foreach (var h in Hub.Signals)
            {
                var f = h.facing.sqrMagnitude > .1f ? h.facing : Vector3.forward; var at = h.pos; at.y = 0; bool arm = index.w.edges[h.edge].width >= 6.5f; var g = Instantiate(arm ? lib.signalArm : lib.signal, boards, false).transform; g.name = "Signal"; g.SetPositionAndRotation(at, Quaternion.LookRotation(-f)); var c = g.gameObject.AddComponent<CapsuleCollider>(); c.radius = .14f; c.height = 4; c.center = Vector3.up * 2; g.gameObject.layer = Layers.Static;
                for (int k = 0; k < (arm ? 2 : 1); k++) for (int i = 0; i < 3; i++) { var o = new GameObject("lamp"); o.transform.SetParent(g, false); o.transform.localPosition = k == 0 ? new Vector3(0, 3.35f - i * .35f, -.288f) : new Vector3(4.6f, 6.25f - i * .35f, -.198f); o.AddComponent<MeshFilter>().sharedMesh = om; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.signalPole; r.shadowCastingMode = ShadowCastingMode.Off; lamps.Add((r, h.node, h.edge)); }
            }
        }
        void FixedUpdate()
        {
            if (index == null || Time.time < nextLamp) return; nextLamp = Time.time + .2f; if (lamps.Count == 0) { if (Hub.Signals.Count == 0) return; SignalPoles(); } var f = Focus;
            for (int i = 0; i < lamps.Count; i++) { var (r, n, e) = lamps[i]; if ((r.transform.position - f).sqrMagnitude > 90000) { if (r.enabled) r.enabled = false; continue; } r.enabled = true; var s = Hub.SignalState(n, e); int k = i % 3; bool on = k == 0 && s == HR.Core.Light.Red || k == 1 && s == HR.Core.Light.Amber || k == 2 && s == HR.Core.Light.Green; var c = k == 0 ? new Color(1, .05f, .02f) : k == 1 ? new Color(1, .5f, .02f) : new Color(.05f, 1, .35f); mpb.SetColor("_BaseColor", on ? c * 7 : c * .035f); r.SetPropertyBlock(mpb); }
        }
    }
}
