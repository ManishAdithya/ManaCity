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
        sealed class Tile { public TileData data; public GameObject root; public GameObject[] near; public int tx, tz; public Piece[] far, flat, detail; public List<(Prop p, Matrix4x4[] m, Bounds b)> props = new List<(Prop, Matrix4x4[], Bounds)>(); }
        /// Meshes of one part of a tile that are shown, hidden or left to throw shadows together.
        sealed class Piece
        {
            public readonly List<MeshRenderer> all = new List<MeshRenderer>(16), casters = new List<MeshRenderer>(12); public Bounds b; bool any; int state = -1; public static int Turned;
            public void Add(MeshRenderer r) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } all.Add(r); if (r.shadowCastingMode != ShadowCastingMode.Off) casters.Add(r); }
            /// 0 seen and casting, 1 seen only, 2 casting only, 3 neither
            public void Set(int s)
            {
                if (s == state) return; Turned += all.Count; bool was = state >= 2, off = s >= 2; state = s; if (was != off || !any) foreach (var r in all) r.forceRenderingOff = off; if (casters.Count == 0) return;
                var mode = s == 0 ? ShadowCastingMode.On : s == 2 ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off; foreach (var r in casters) { r.shadowCastingMode = mode; r.forceRenderingOff = s == 3; }
            }
        }
        struct Part { public bool paint, bark; public Mesh mesh; public Material mat; public int sub; public Matrix4x4 local; }

        CityIndex index; Library lib; readonly Dictionary<long, Tile> live = new Dictionary<long, Tile>(); readonly HashSet<long> pending = new HashSet<long>(), known = new HashSet<long>(); static long Id(int x, int z) => ((long)x << 32) ^ (uint)z; readonly ConcurrentQueue<(int x, int z, TileData d, Exception e)> done = new ConcurrentQueue<(int, int, TileData, Exception)>();
        readonly List<Part>[] parts = new List<Part>[(int)Prop.Count], far1 = new List<Part>[(int)Prop.Count], far2 = new List<Part>[(int)Prop.Count]; static readonly float[] Reach = { 380, 380, 380, 380, 260, 380, 380, 380, 330, 85, 45, 230, 260, 120, 120, 150, 90, 70, 70, 80, 70, 60, 80, 70, 60, 50, 90, 80, 80, 120, 120, 120, 150, 170, 170, 170, 170, 170, 170, 170, 190, 130, 130, 75, 260, 75, 130, 220, 330, 300, 380, 380, 380, 130, 230, 170, 200, 300, 300, 300, 300, 300, 60 };
        internal static bool Parked(Prop p) => p == Prop.Scooter || p == Prop.Bike || p >= Prop.ScooterB && p <= Prop.Van;
        int radius = 3; float detail = 150, reachScale = 1; SemaphoreSlim gate; Transform boards; float S;
        Material[] paints; readonly bool offProps = Hub.Off("props");

        public void Begin(WorldData w)
        {
            lib = Library.Get; if (!lib) { Debug.LogError("World library missing: run HR.EditorTools.ProjectSetup.Run"); return; }
            TileBuilder.Measure(lib); TileBuilder.ReadStrays(System.IO.Path.Combine(Application.streamingAssetsPath, "World", "strays.txt")); paints = Resources.LoadAll<Material>("Paints"); S = w.tileSize; index = new CityIndex(w); gate = new SemaphoreSlim(Mathf.Clamp(SystemInfo.processorCount / 4, 1, 3)); void Know(string t) { int at = t.IndexOf('_', 1); known.Add(Id(int.Parse(t.Substring(0, at)), int.Parse(t.Substring(at + 1)))); } foreach (var t in w.tiles) Know(t); foreach (var k in index.edgesByTile.Keys) Know(k);
            GameObject Of(GameObject[] a, int i) => a != null && i < a.Length ? a[i] : null; for (int i = 0; i < parts.Length; i++) { parts[i] = Collect(Of(lib.props, i)); far1[i] = Collect(Of(lib.far1, i)); far2[i] = Collect(Of(lib.far2, i)); }
            Hub.WorldReady = Ready; Hub.WorldLoaded = Loaded; Hub.ApplyQuality += Quality; Quality(2); Signs(w);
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
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { var r = f.GetComponent<MeshRenderer>(); if (!r || f.name.StartsWith("Mirror") || f.name == "Gauge") continue; for (int s = 0; s < f.sharedMesh.subMeshCount; s++) { var m = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]; if (m) l.Add(new Part { paint = m.name == "paint", bark = m.name.StartsWith("bark"), mesh = f.sharedMesh, mat = m, sub = s, local = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }); } }
            return l;
        }

        /// With -camera the city loads around the held view instead of the rider.
        static Vector3 Focus => Hub.View is float[] v ? new Vector3(v[0], 0, v[2]) : Hub.Player ? Hub.Player.position : Hub.StartPosition;
        (int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(p.z / S));
        /// Asked by every moving thing in every step, so the answer is kept until the rider changes tile or a tile comes or goes.
        bool Ready() { var (cx, cz) = At(Focus); if (cx == readyX && cz == readyZ && readyFor == changes) return ready; readyX = cx; readyZ = cz; readyFor = changes; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { long k = Id(cx + i, cz + j); if (known.Contains(k) && !live.ContainsKey(k)) { filling = true; return ready = false; } } if (filling && !Full(cx, cz)) return ready = false; filling = false; return ready = true; }
        float Loaded() { if (Ready()) return 1; var (cx, cz) = At(Focus); int all = 0, up = 0; for (int i = -radius; i <= radius; i++) for (int j = -radius; j <= radius; j++) { long k = Id(cx + i, cz + j); if (!Near(i, j) || !known.Contains(k)) continue; all++; if (live.ContainsKey(k)) up++; } return all == 0 ? 1 : up / (float)all; }
        int readyX, readyZ, readyFor = -1, changes; bool ready;
        /// After a start or a jump the whole view is loaded before the ride goes on, so nothing is still being built while riding.
        volatile bool filling = true;
        bool Near(int i, int j) => i * i + j * j <= (radius + .5f) * (radius + .5f);
        bool Full(int cx, int cz) { for (int i = -radius; i <= radius; i++) for (int j = -radius; j <= radius; j++) { long k = Id(cx + i, cz + j); if (Near(i, j) && known.Contains(k) && !live.ContainsKey(k)) return false; } return true; }

        void Update()
        {
            if (index == null) return; long t1 = Cost.Start(); Stream(); Cost.Stop("stream", t1);
        }
        void Stream()
        {
            var f = Focus; var (cx, cz) = At(f); bool riding = Ready(); int most = riding ? 5 : 9;
            for (int ring = 0; ring <= radius && pending.Count < most; ring++) for (int i = -ring; i <= ring; i++) for (int j = -ring; j <= ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring || !Near(i, j) || pending.Count >= most) continue; int x = cx + i, z = cz + j; long k = Id(x, z);
                        if (!known.Contains(k) || live.ContainsKey(k) || !pending.Add(k)) continue;
                        Interlocked.Increment(ref working); Task.Run(() => { bool queue = !filling; if (queue) gate.Wait(); try { if (!closing) done.Enqueue((x, z, TileBuilder.Build(index, x, z), null)); } catch (Exception e) { done.Enqueue((x, z, null, e)); } finally { if (queue) gate.Release(); Interlocked.Decrement(ref working); } });
                    }
            if (countProps) { int gc = GC.CollectionCount(0); if (Time.unscaledDeltaTime > .021f && Time.timeSinceLevelLoad > 3) Debug.Log($"HR SPIKE {Time.unscaledDeltaTime * 1000:0.0} ms at {Time.timeSinceLevelLoad:0.0}s gc {gc - gcWas} streaming {spent * 1000:0.0} ms {step} drops {dropped}"); gcWas = gc; spent = 0; step = ""; dropped = 0; }
            // while riding, spend at most about 2 ms a frame on new tiles
            double limit = riding ? .002 : .05, t0 = Time.realtimeSinceStartupAsDouble;
            do
            {
                if (raising == null) { if (!done.TryDequeue(out var r)) break; long k = Id(r.x, r.z); if (r.e != null) { Debug.LogException(r.e); known.Remove(k); pending.Remove(k); changes++; continue; } raising = Raise(r.d, r.x, r.z); }
                double u0 = Time.realtimeSinceStartupAsDouble; bool more = raising.MoveNext(); if (countProps || Cost.On) { double u = Time.realtimeSinceStartupAsDouble - u0; spent += u; if (u > .001) { string say = $"{what} {u * 1000:0.0};"; if (countProps) step += say; if (Cost.On) Cost.Note += say; } } if (!more) raising = null; else if (raising.Current is Task) break;
            } while (Time.realtimeSinceStartupAsDouble - t0 < limit);
            List<long> drop = null;
            foreach (var kv in live)
            {
                var t = kv.Value; if (Mathf.Max(Mathf.Abs(t.tx - cx), Mathf.Abs(t.tz - cz)) > radius + 1) { (drop ??= new List<long>()).Add(kv.Key); continue; }
                var c = new Vector3(Mathf.Clamp(f.x, t.tx * S, t.tx * S + S), 0, Mathf.Clamp(f.z, t.tz * S, t.tz * S + S)); if ((c - new Vector3(f.x, 0, f.z)).magnitude > detail + 60) { foreach (var g in t.near) if (g && g.activeSelf) g.SetActive(false); continue; }
                const int N = TileData.NearCells; float q = S / N; for (int i = 0; i < t.near.Length; i++) { var g = t.near[i]; if (!g) continue; float x0 = t.tx * S + i % N * q, z0 = t.tz * S + i / N * q, dx = f.x - Mathf.Clamp(f.x, x0, x0 + q), dz = f.z - Mathf.Clamp(f.z, z0, z0 + q), far = detail + (g.activeSelf ? 12 : 0); bool on = dx * dx + dz * dz < far * far; if (on != g.activeSelf) g.SetActive(on); }
            }
            if (drop != null) foreach (var k in drop) { dropped++; var t = live[k]; Drop(t); live.Remove(k); changes++; index.Forget(t.data.key); }
        }

        void Drop(Tile t) { Lamps.Leave(t); foreach (var m in t.root.GetComponentsInChildren<MeshFilter>(true)) Destroy(m.sharedMesh); foreach (var c in t.root.GetComponentsInChildren<MeshCollider>(true)) Destroy(c.sharedMesh); Destroy(t.root); }

        int gcWas, dropped; double spent; string step = "", what = "";
        System.Collections.IEnumerator raising;
        System.Collections.IEnumerator Raise(TileData d, int x, int z)
        {
            var t = new Tile { data = d, tx = x, tz = z, root = new GameObject("Tile " + d.key), near = new GameObject[TileData.NearCells * TileData.NearCells], detail = new Piece[TileData.NearCells * TileData.NearCells], far = new Piece[TileData.FarCells * TileData.FarCells], flat = new Piece[TileData.FarCells * TileData.FarCells] }; t.root.transform.SetParent(transform, false); t.root.transform.position = d.origin;
            for (int i = 0; i < (int)Mat.Count; i++) {
                if (d.farCut[i] != null) foreach (var b in d.farCut[i]) { if (b == null) continue; if (countProps || Cost.On) what = $"far {(Mat)i} {b.t.Count / 3}"; { int k = Array.IndexOf(d.farCut[i], b); (((Mat)i is Mat.Road or Mat.Ground or Mat.Paver or Mat.Grass or Mat.Water or Mat.Yard or Mat.Kerb ? t.flat : t.far)[k] ??= new Piece()).Add(Show(b, (Mat)i, t.root.transform, true)); b.Free(); } yield return null; }
                if (d.nearCut[i] != null) for (int k = 0; k < d.nearCut[i].Length; k++) { var b = d.nearCut[i][k]; if (b == null) continue; if (!t.near[k]) { t.near[k] = new GameObject("Detail"); t.near[k].SetActive(false); t.near[k].transform.SetParent(t.root.transform, false); } if (countProps || Cost.On) what = $"near {(Mat)i} {b.t.Count / 3}"; (t.detail[k] ??= new Piece()).Add(Show(b, (Mat)i, t.near[k].transform, i != (int)Mat.Cable)); b.Free(); yield return null; }
            }
            what = "colliders"; var g = new GameObject("Ground") { layer = Layers.Ground }; g.transform.SetParent(t.root.transform, false); var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(S / 2, -.5f, S / 2); bc.size = new Vector3(S, 1, S); if (d.upper) { var bu = g.AddComponent<BoxCollider>(); bu.center = new Vector3(S / 2, Relief.Storey - .5f, S / 2); bu.size = bc.size; }
            var s = new GameObject("Solid") { layer = Layers.Static }; s.transform.SetParent(t.root.transform, false);
            if (d.solid.t.Count > 0) { var mc = s.AddComponent<MeshCollider>(); mc.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; var sm = d.solid.Upload("Solid", true); var id = sm.GetEntityId(); Interlocked.Increment(ref working); var bake = Task.Run(() => { try { Physics.BakeMesh(id, false, MeshColliderCookingOptions.UseFastMidphase); } finally { Interlocked.Decrement(ref working); } }); while (!bake.IsCompleted) yield return bake; mc.sharedMesh = sm; what = "posts"; yield return null; }
            int placed = 0; GameObject bin = null; foreach (var (p, r, h) in d.posts) { if (placed++ % 12 == 0) { if (placed > 1) yield return null; what = "posts"; bin = new GameObject("Posts") { layer = Layers.Static }; bin.transform.SetParent(t.root.transform, false); } var c = bin.AddComponent<CapsuleCollider>(); c.center = p - d.origin + Vector3.up * h * .5f; c.radius = r; c.height = h; }
            for (int i = 0; i < d.farCut.Length; i++) d.farCut[i] = d.nearCut[i] = null; foreach (var q in d.batches) if (parts[(int)q.p].Count > 0) t.props.Add(q);
            long own = Id(x, z); Lamps.Come(t, t.props, d.shops, d.heads); live[own] = t; pending.Remove(own); changes++;
        }

        MeshRenderer Show(MeshBuf b, Mat m, Transform parent, bool shadow)
        {
            var g = new GameObject(m.ToString()) { layer = m == Mat.Road ? 4 : m == Mat.Contact || parent.name == "Detail" ? 1 : 0 }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = b.Upload(m.ToString()); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.materials[(int)m]; r.lightProbeUsage = LightProbeUsage.Off;
            r.shadowCastingMode = shadow && m != Mat.Road && m != Mat.Ground && m != Mat.Paver && m != Mat.Grass && m != Mat.Water && m != Mat.Yard && m != Mat.Contact && m != Mat.Mark && m != Mat.Mark2 && m != Mat.Mark3 ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
        }

        /// Every object picks its own detail level. What the rider sees and what only the mirrors or shadows need are drawn separately, so each camera can skip the other half.
        sealed class Bucket { public Prop p; public int lod; public bool front; public readonly List<Matrix4x4> m = new List<Matrix4x4>(64), shade = new List<Matrix4x4>(16); public readonly List<Matrix4x4>[] tint = new List<Matrix4x4>[Hues]; public Bounds b; public float near; }
        const int Lods = 9, Hues = 4; readonly Bucket[] buckets = new Bucket[(int)Prop.Count * Lods * 2]; readonly List<Bucket> live2 = new List<Bucket>(); readonly Plane[] planes = new Plane[6]; readonly Matrix4x4[] scratch = new Matrix4x4[400];
        static float Size(Prop p) => p <= Prop.Palm ? 9 : p == Prop.Pole || p == Prop.Lamp ? 5 : p == Prop.Shelter ? 4 : p > Prop.Shelter ? p == Prop.Pump || p >= Prop.Hedge ? 2.6f : 8 : 2.4f;
        void LateUpdate() { long t1 = Cost.Start(); DrawProps(); Cost.Stop("props", t1); }
        readonly Skyline sky = new Skyline(); readonly bool noHiding = Hub.Off("hiding"); static float ShadowReach => Mathf.Min(105, Atmosphere.Shade); static float DetailShadow => Mathf.Min(48, Atmosphere.Shade);
        /// Works out what the buildings hide, then switches whole parts of tiles off. Parts that are out of sight but close still throw their shadows.
        void Hide(Vector3 eye)
        {
            sky.Begin(eye); if (noHiding) sky.Ready = false; else { foreach (var t in live.Values) { float dx = Mathf.Max(t.tx * S - eye.x, 0, eye.x - t.tx * S - S), dz = Mathf.Max(t.tz * S - eye.z, 0, eye.z - t.tz * S - S); if (dx * dx + dz * dz < 190 * 190) sky.Add(t.data.walls); } sky.Finish(); } long t3 = Cost.Start();
            foreach (var t in live.Values)
            {
                foreach (var q in t.flat) if (q != null) q.Set(Hidden(q.b) ? 3 : 1);
                foreach (var q in t.far) if (q != null) { bool far = q.b.SqrDistance(eye) > ShadowReach * ShadowReach; q.Set(Hidden(q.b) ? far ? 3 : 2 : far ? 1 : 0); }
                for (int i = 0; i < t.detail.Length; i++) { var q = t.detail[i]; if (q == null || !t.near[i].activeSelf) continue; bool far = q.b.SqrDistance(eye) > DetailShadow * DetailShadow; q.Set(Hidden(q.b) ? far ? 3 : 2 : far ? 1 : 0); }
            }
            Cost.Stop("switch", t3);
        }
        bool Hidden(in Bounds b) => sky.Ready && sky.Hidden(b.min.x, b.min.z, b.max.x, b.max.z, b.max.y);
        static readonly int EyeId = Shader.PropertyToID("_HREye");
        /// Which set of leaf cards a tree needs at a distance; the numbers belong to Leaf() in Foliage.shader. Level 2 only throws a coarser shadow than level 1.
        static int TreeLevel(float d) => d < 34.5f ? 0 : d < 40.5f ? 1 : d < 82.5f ? 2 : 3;
        List<Part> Crown(int p, int lod) => lod == 0 ? parts[p] : lod < 3 ? far1[p] : far2[p];
        void DrawProps()
        {
            var cam = Hub.Camera; if (!cam || index == null) return; var eye = cam.transform.position; Shader.SetGlobalVector(EyeId, eye); long t2 = Cost.Start(); Piece.Turned = 0; Hide(eye); Cost.Stop("hide", t2); if (Cost.On && Piece.Turned > 60) Cost.Note += $"switched {Piece.Turned};"; if (offProps) return; GeometryUtility.CalculateFrustumPlanes(cam, planes); foreach (var k in live2) { k.m.Clear(); k.shade.Clear(); foreach (var l in k.tint) l?.Clear(); } live2.Clear();
            Vector3 n0 = planes[0].normal, n1 = planes[1].normal, n2 = planes[2].normal, n3 = planes[3].normal; float d0 = planes[0].distance, d1 = planes[1].distance, d2 = planes[2].distance, d3 = planes[3].distance;
            foreach (var t in live.Values) foreach (var (p, m, b) in t.props)
                {
                    float reach = Reach[(int)p] * reachScale; if (b.SqrDistance(eye) > reach * reach) continue; float size = Size(p); bool tree = p <= Prop.Palm, parked = Parked(p) || p == Prop.Fruit || p == Prop.Snacks || p == Prop.Cow; float back = tree ? 95 : 48; bool tall = tree || p == Prop.Pole || p == Prop.Lamp || p >= Prop.Shelter && p != Prop.Pump && p < Prop.Hedge; bool all = Hidden(b); float rad = size * (tree ? .62f : .75f), top = tree ? 1.25f : 1; float shadeFront = tree ? 100 : tall ? 60 : parked ? 32 : 16, shadeBack = tree ? 55 : tall ? 50 : 7; if (Atmosphere.Shade < shadeFront) shadeFront = Atmosphere.Shade; if (Atmosphere.Shade < shadeBack) shadeBack = Atmosphere.Shade;
                    if (b.SqrDistance(eye) > (back + size) * (back + size)) { var wide = b; wide.Expand(size * 4); if (!GeometryUtility.TestPlanesAABB(planes, wide)) continue; } // a whole tile of them behind the rider
                    for (int i = 0; i < m.Length; i++)
                    {
                        var c = new Vector3(m[i].m03, m[i].m13 + size * .4f, m[i].m23); float dist = Vector3.Distance(c, eye); if (dist > reach) continue; bool unseen = all || sky.Ready && dist > 12 && sky.Hidden(c.x, c.z, tree ? rad * Mathf.Max(1, m[i].m11) : rad, m[i].m13 + size * top * (tree ? Mathf.Max(1, m[i].m11) : 1)); if (unseen && dist > shadeFront) continue;
                        bool front = Vector3.Dot(n0, c) + d0 > -size && Vector3.Dot(n1, c) + d1 > -size && Vector3.Dot(n2, c) + d2 > -size && Vector3.Dot(n3, c) + d3 > -size; if (!front && dist > back) continue;
                        int lod = tree ? TreeLevel(Vector3.Distance(new Vector3(m[i].m03, m[i].m13, m[i].m23), eye)) : Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, dist / (parked ? 3.6f : p <= Prop.Weed ? 6 : 7)), 2) * (parked ? 1.75f : p <= Prop.Weed ? 1.3f : 1)), 0, p <= Prop.Weed ? 4 : Lods - 2); if (!front && lod < Lods - 1 && !tree) lod++; if (parked && lod > 3) lod |= 1; // few distinct levels keep the draw count low
                        int hue = parked ? (int)((uint)(c.x * 13.7f + c.z * 7.3f + 1e6f) % Hues) : 0, key = ((int)p * Lods + lod) * 2 + (front ? 1 : 0); var k = buckets[key] ??= new Bucket { p = p, lod = lod, front = front }; if (k.m.Count == 0 && k.shade.Count == 0) { live2.Add(k); k.b = new Bounds(c, Vector3.zero); k.near = dist; } else { k.b.Encapsulate(c); if (dist < k.near) k.near = dist; } if (!unseen) k.m.Add(m[i]); if (dist < (front ? shadeFront : shadeBack)) k.shade.Add(m[i]); if (parked && !unseen) (k.tint[hue] ??= new List<Matrix4x4>(16)).Add(m[i]);
                    }
                }
            if (countProps && Time.frameCount % 200 == 0) Tally();
            foreach (var k in live2)
            {
                if (noTrees && (k.p <= Prop.Weed || k.p == Prop.Herb) || noParked && Parked(k.p)) continue; bool tree = k.p <= Prop.Palm, tall = tree || k.p == Prop.Pole || k.p == Prop.Lamp || k.p >= Prop.Shelter && k.p != Prop.Pump && k.p != Prop.Hedge && k.p != Prop.Herb; k.b.Expand(Size(k.p) * 2.4f); int pi = (int)k.p, layer = tall ? 0 : 1;
                // only the copies close enough to throw a visible shadow go into the shadow map, a step or two coarser
                if (tree && far1[pi].Count > 0) { Draw(k, Crown(pi, k.lod), -(k.lod + 1) / 2, false, layer); if (k.shade.Count > 0) Draw(k, k.lod < 2 ? far1[pi] : far2[pi], 0, true, layer); }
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
            foreach (var k in live2) { long t = 0; bool tree = k.p <= Prop.Palm; int lod = tree ? 0 : k.lod; foreach (var q in tree && far1[(int)k.p].Count > 0 ? Crown((int)k.p, k.lod) : parts[(int)k.p]) t += q.mesh.GetLod(q.sub, Mathf.Min(lod, q.mesh.lodCount - 1)).indexCount / 3; t *= k.m.Count; all += t; sum.TryGetValue(k.p, out var o); sum[k.p] = (o.tris + t, o.n + k.m.Count, o.lods + " " + k.lod + (k.front ? "f" : "b") + k.m.Count); }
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
            var rp = new RenderParams(mat) { worldBounds = k.b, forceMeshLod = Mathf.Min(lod < 0 ? q.bark ? -2 * lod : 0 : lod, Mathf.Max(0, q.mesh.lodCount - 1)), shadowCastingMode = shadow, receiveShadows = true, layer = layer };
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
            var g = new GameObject("Gantry").transform; g.SetParent(boards, false); p -= RoadMath.Right(dir) * (width * .5f + .9f); g.SetPositionAndRotation(Relief.Lift(p), Quaternion.LookRotation(dir)); var buf = new MeshBuf(); buf.Box(Vector3.zero, Vector3.right, Vector3.forward, .22f, 7, .22f, new Color32(150, 152, 155, 255)); buf.Box(new Vector3(2.6f, 6.7f, 0), Vector3.right, Vector3.forward, 5.4f, .16f, .16f, new Color32(150, 152, 155, 255)); buf.Box(new Vector3(3, 5.2f, .06f), Vector3.right, Vector3.forward, 4.6f, 1.5f, .06f, new Color32(120, 122, 124, 255)); Add(g, buf, lib.materials[(int)Mat.Metal]);
            var s = new MeshBuf(); float u = (cell % 2) * .5f, v = 1 - (cell / 2 + 1) / 6f; s.Quad(new Vector3(.72f, 5.22f, .02f), new Vector3(.72f, 6.68f, .02f), new Vector3(5.28f, 6.68f, .02f), new Vector3(5.28f, 5.22f, .02f), new Vector4(u, v), new Vector4(u, v + 1 / 6f), new Vector4(u + .5f, v + 1 / 6f), new Vector4(u + .5f, v), default, new Color32(255, 255, 255, 255)); var r = Add(g, s, new Material(lib.materials[(int)Mat.Sign])); r.sharedMaterial.SetTexture("_BaseMap", lib.boards);
            Post(p, .15f, 6);
        }
        /// Collider of something drawn on the slope; the physics stays flat.
        void Post(Vector3 p, float r, float h) { var o = new GameObject("Post") { layer = Layers.Static }; o.transform.SetParent(boards, false); o.transform.position = p; var c = o.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h; c.center = Vector3.up * h * .5f; }
        MeshRenderer Add(Transform t, MeshBuf b, Material m) { var g = new GameObject("part"); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = b.Upload("part"); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return r; }

        void SignalPoles()
        {
            var orb = new MeshBuf(); int hub = orb.Add(Vector3.zero, Vector3.back, new Vector4(.5f, .5f), default, new Color32(255, 255, 255, 255)); for (int i = 0; i <= 20; i++) { float a = i * Mathf.PI / 10; orb.Add(new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * .142f, Vector3.back, new Vector4(.5f + Mathf.Sin(a) * .5f, .5f + Mathf.Cos(a) * .5f), default, new Color32(255, 255, 255, 255)); if (i > 0) { orb.t.Add(hub); orb.t.Add(hub + i); orb.t.Add(hub + i + 1); } } var om = orb.Upload("lamp");
            foreach (var h in Hub.Signals)
            {
                var f = h.facing.sqrMagnitude > .1f ? h.facing : Vector3.forward; var at = h.pos; at.y = 0; bool arm = index.w.edges[h.edge].width >= 6.5f; var g = Instantiate(arm ? lib.signalArm : lib.signal, boards, false).transform; g.name = "Signal"; g.SetPositionAndRotation(Relief.Lift(at), Quaternion.LookRotation(-f)); Post(at, .14f, 4);
                for (int k = 0; k < (arm ? 2 : 1); k++) for (int i = 0; i < 3; i++) { var o = new GameObject("lamp"); o.transform.SetParent(g, false); o.transform.localPosition = k == 0 ? new Vector3(0, 3.35f - i * .35f, -.288f) : new Vector3(4.6f, 6.25f - i * .35f, -.198f); o.AddComponent<MeshFilter>().sharedMesh = om; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.signalPole; r.shadowCastingMode = ShadowCastingMode.Off; lamps.Add((r, h.node, h.edge)); }
            }
        }
        void FixedUpdate()
        {
            if (index == null || Time.time < nextLamp) return; nextLamp = Time.time + .2f; if (lamps.Count == 0) { if (Hub.Signals.Count == 0) return; SignalPoles(); } var f = Focus;
            for (int i = 0; i < lamps.Count; i++) { var (r, n, e) = lamps[i]; if (new Vector2(r.transform.position.x - f.x, r.transform.position.z - f.z).sqrMagnitude > 90000) { if (r.enabled) r.enabled = false; continue; } r.enabled = true; var s = Hub.SignalState(n, e); int k = i % 3; bool on = k == 0 && s == HR.Core.Light.Red || k == 1 && s == HR.Core.Light.Amber || k == 2 && s == HR.Core.Light.Green; var c = k == 0 ? new Color(1, .05f, .02f) : k == 1 ? new Color(1, .5f, .02f) : new Color(.05f, 1, .35f); mpb.SetColor("_BaseColor", on ? c * 7 : c * .035f); r.SetPropertyBlock(mpb); }
        }
    }
}
