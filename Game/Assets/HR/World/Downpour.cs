using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.World
{
    /// Monsoon rain round the eye: one mesh of streaks that the shader wraps about the camera, and the small crowns drops throw up on the ground.
    public sealed class Downpour : MonoBehaviour
    {
        Mesh streaks, crowns; Material rain, splash; Vector3 was; Vector3 pace; static readonly int Pace = Shader.PropertyToID("_Pace"), Flash = Shader.PropertyToID("_HRFlash"); float next = 9, flash; System.Random dice = new System.Random(5);
        static Mesh Cards(int n, int seed)
        {
            var v = new Vector3[n * 4]; var uv = new Vector4[n * 4]; var t = new int[n * 6]; var r = new System.Random(seed); float R() => (float)r.NextDouble();
            for (int i = 0; i < n; i++) { var p = new Vector3(R(), R(), R()); float k = R(); for (int j = 0; j < 4; j++) { v[i * 4 + j] = p; uv[i * 4 + j] = new Vector4(j is 1 or 2 ? 1 : 0, j >= 2 ? 1 : 0, k, R()); } int a = i * 6, b = i * 4; t[a] = b; t[a + 1] = b + 1; t[a + 2] = b + 2; t[a + 3] = b; t[a + 4] = b + 2; t[a + 5] = b + 3; }
            var m = new Mesh { name = "Rain", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.UploadMeshData(true); return m;
        }
        void LateUpdate()
        {
            var c = Hub.Camera; if (!c || Hub.Rain <= 0) return; var lib = Library.Get; if (!streaks) { streaks = Cards(12000, 3); crowns = Cards(2200, 4); rain = lib.rain; splash = lib.splash; }
            var p = c.transform.position; float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-3f); var v = (p - was) / dt; was = p; if (v.sqrMagnitude < 3600) pace = Vector3.Lerp(pace, v, 1 - Mathf.Exp(-dt * 8)); Shader.SetGlobalVector(Pace, pace);
            // far lightning now and then: the sky brightens for a moment, no bolt
            next -= Time.deltaTime; if (next < 0) { next = 14 + (float)dice.NextDouble() * 34; flash = 1; } flash = Mathf.Max(0, flash - Time.deltaTime * 2.4f); Shader.SetGlobalFloat(Flash, flash > 0 ? flash * (.5f + .5f * Mathf.Sin(flash * 31)) : 0);
            var b = new Bounds(p, Vector3.one * 60); var rp = new RenderParams(rain) { worldBounds = b, camera = c, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 1 }; Graphics.RenderMesh(rp, streaks, 0, Matrix4x4.identity); rp.material = splash; Graphics.RenderMesh(rp, crowns, 0, Matrix4x4.identity);
        }
        void OnDisable() => Shader.SetGlobalFloat(Flash, 0);
    }
}
