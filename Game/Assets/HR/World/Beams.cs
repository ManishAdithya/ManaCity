using System.Collections.Generic;
using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.World
{
    /// Head and tail lamps of the traffic after dark. Every lamp that faces the eye gets a halo; the nearest vehicles also throw a real beam on the road.
    public sealed class Beams : MonoBehaviour
    {
        const int Pool = 12; readonly UnityEngine.Light[] pool = new UnityEngine.Light[Pool]; readonly Lit[] owner = new Lit[Pool]; readonly List<(float d, Lit v)> near = new List<(float, Lit)>(128); readonly Matrix4x4[] at = new Matrix4x4[500]; readonly Vector4[] tint = new Vector4[500]; Mesh card; MaterialPropertyBlock block; static readonly int GlowId = Shader.PropertyToID("_Glow"); float again; bool lit;
        static readonly Color Halogen = new Color(1, .80f, .52f), Led = new Color(.88f, .94f, 1), Red = new Color(1, .06f, .03f);
        void LateUpdate()
        {
            var cam = Hub.Camera; if (Hub.Dark < .3f || !cam) { if (lit) foreach (var l in pool) if (l) l.enabled = false; lit = false; return; }
            lit = true; if (!pool[0]) for (int i = 0; i < Pool; i++) { var g = new GameObject("Beam"); g.transform.SetParent(transform, false); var l = pool[i] = g.AddComponent<UnityEngine.Light>(); l.type = LightType.Spot; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.spotAngle = 74; l.innerSpotAngle = 22; l.range = 21; l.enabled = false; }
            if (!card) { card = new Mesh { name = "Card" }; card.SetVertices(new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }); card.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); card.UploadMeshData(false); block = new MaterialPropertyBlock(); }
            var e = cam.transform.position; var f = cam.transform.forward; float k = Mathf.InverseLerp(.3f, 1, Hub.Dark), level = Mathf.Lerp(.4f, 1, k); int n = 0;
            again -= Time.unscaledDeltaTime; bool sort = again <= 0; if (sort) { again = .2f; near.Clear(); }
            foreach (var v in Hub.Lamps)
            {
                if (!v.at) continue; var p = v.at.position; var d = p - e; float r = d.sqrMagnitude; if (r > 240 * 240) continue; bool own = v.at.gameObject.layer == Layers.Player; if (sort && !own && r < 60 * 60) near.Add((r + (Vector3.Dot(d, f) < -14 ? 3600 : 0), v));
                if (Vector3.Dot(d, f) < -4 || n > 490 || own && r < 4) continue; var ahead = v.at.forward; float face = Vector3.Dot(ahead, -d) / Mathf.Sqrt(r + .01f); var side = v.at.right * (v.half.x * .72f); int lamps = v.single ? 1 : 2; uint h = (uint)v.GetHashCode();
                if (face > -.1f)
                { // a head lamp is bright from the front and only a spot from the side
                    var c = (h % 3 == 0 ? Led : Halogen) * (level * Mathf.Lerp(.25f, 2.6f, Mathf.Pow(Mathf.Clamp01(face), 3))); var q = v.at.TransformPoint(v.head) + ahead * .06f; for (int i = 0; i < lamps; i++) { at[n] = Matrix4x4.Translate(lamps == 1 ? q : q + (i == 0 ? side : -side)); tint[n++] = new Vector4(c.r, c.g, c.b, v.single ? .75f : .95f); }
                }
                if (face < .1f)
                {
                    var c = Red * (level * (v.brake ? 1.7f : .55f) * Mathf.Clamp01(.3f - face)); var q = v.at.TransformPoint(v.tail) - ahead * .05f; for (int i = 0; i < lamps; i++) { at[n] = Matrix4x4.Translate(lamps == 1 ? q : q + (i == 0 ? side : -side) * 1.1f); tint[n++] = new Vector4(c.r, c.g, c.b, v.brake ? .62f : .45f); }
                }
            }
            if (sort) { near.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < Pool; i++) owner[i] = i < near.Count ? near[i].v : null; }
            for (int i = 0; i < Pool; i++)
            {
                var l = pool[i]; var v = owner[i]; if (v == null || !v.at || !v.at.gameObject.activeInHierarchy) { l.enabled = false; continue; }
                l.enabled = true; float r = (v.at.position - e).magnitude; l.transform.SetPositionAndRotation(v.at.TransformPoint(v.head) + v.at.forward * .12f, v.at.rotation * Quaternion.Euler(7.5f, -1.5f, 0)); l.color = (uint)v.GetHashCode() % 3 == 0 ? Led : Halogen; l.intensity = (v.single ? 28 : 44) * level * Mathf.Clamp01((60 - r) / 15);
            }
            if (n == 0) return; block.SetVectorArray(GlowId, tint); Graphics.RenderMeshInstanced(new RenderParams(Library.Get.glow) { worldBounds = new Bounds(e, Vector3.one * 500), camera = cam, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 1 }, card, 0, at, n);
        }
    }
}
