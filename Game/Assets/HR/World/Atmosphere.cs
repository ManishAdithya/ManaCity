using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HR.World
{
    /// Low sun after rain: light, sky, haze, post-processing, wet-road reflections and quality levels.
    public sealed class Atmosphere : MonoBehaviour, IGameSystem
    {
        public int Order => -880; UnityEngine.Light sun; Volume volume; Camera mirror; RenderTexture planar; int quality = 2; Camera main; readonly bool offPlanar = Hub.Off("planar"), offPost = Hub.Off("post");
        static readonly int Tex = Shader.PropertyToID("_HRPlanar"), On = Shader.PropertyToID("_HRPlanarOn"), Wet = Shader.PropertyToID("_HRWet");

        public void Begin(WorldData w)
        {
            var lib = Library.Get; if (!lib) return; sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.LookRotation(lib.sunDirection); sun.color = new Color(1f, .80f, .56f); sun.intensity = 2.9f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; RenderSettings.sun = sun; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            RenderSettings.skybox = lib.sky; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.52f, .60f, .74f) * 1.2f; RenderSettings.ambientEquatorColor = new Color(.60f, .58f, .56f); RenderSettings.ambientGroundColor = new Color(.26f, .22f, .18f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = lib.reflection; RenderSettings.reflectionIntensity = .9f; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(.66f, .69f, .73f); RenderSettings.fogDensity = .0019f;
            volume = new GameObject("Post").AddComponent<Volume>(); volume.isGlobal = true; var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; var bloom = p.Add<Bloom>(true); bloom.intensity.value = .32f; bloom.threshold.value = 1.15f; bloom.scatter.value = .68f; var col = p.Add<ColorAdjustments>(true); col.postExposure.value = .42f; col.contrast.value = 12; col.saturation.value = -9; var wb = p.Add<WhiteBalance>(true); wb.temperature.value = 2; var vig = p.Add<Vignette>(true); vig.intensity.value = .2f; vig.smoothness.value = .5f; var mb = p.Add<MotionBlur>(true); mb.intensity.value = .14f; mb.quality.value = MotionBlurQuality.Medium; var grain = p.Add<FilmGrain>(true); grain.intensity.value = .12f;
            mirror = new GameObject("Wet road reflection").AddComponent<Camera>(); mirror.enabled = false; mirror.transform.SetParent(transform, false); Hub.ApplyQuality += Apply; Apply(2); RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After;
        }
        void OnDestroy() { Hub.ApplyQuality -= Apply; RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After; if (planar) planar.Release(); }

        void Apply(int q)
        {
            quality = q; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { a.renderScale = q == 0 ? .75f : 1; a.shadowDistance = q == 0 ? 60 : q == 1 ? 85 : 120; a.msaaSampleCount = 1; if (Hub.Off("shadows")) a.shadowDistance = 0; if (Hub.Off("half")) a.renderScale = .5f; }
            if (planar) { planar.Release(); Destroy(planar); planar = null; } if (q > 0) { int h = q == 1 ? 360 : 540; planar = new RenderTexture(h * 16 / 9, h, 24, RenderTextureFormat.ARGBHalf) { useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, name = "Planar" }; }
            if (main) Setup(main);
        }
        void Setup(Camera c) { var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = !offPost; d.antialiasing = quality == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.TemporalAntiAliasing; d.dithering = true; d.renderShadows = true; }

        void LateUpdate()
        {
            Shader.SetGlobalFloat(Wet, Hub.Wetness); var c = Hub.Camera; if (!c) return; if (c != main) { main = c; Setup(c); } bool on = !offPlanar && planar && Hub.Wetness > .05f && c.transform.position.y > .1f; Shader.SetGlobalFloat(On, on ? 1 : 0); mirror.enabled = on; if (!on) return;
            mirror.CopyFrom(c); mirror.targetTexture = planar; mirror.depth = c.depth - 5; mirror.farClipPlane = 260; mirror.cullingMask = ~((1 << 1) | (1 << 4) | (1 << Layers.Player) | (1 << 5)); mirror.allowMSAA = false; mirror.useOcclusionCulling = false; var d = mirror.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = d.requiresDepthOption = CameraOverrideOption.Off;
            var m = Matrix4x4.identity; m.m11 = -1; var v = c.worldToCameraMatrix * m; mirror.transform.position = Vector3.Scale(c.transform.position, new Vector3(1, -1, 1)); mirror.worldToCameraMatrix = v; Vector3 cp = v.MultiplyPoint(new Vector3(0, .03f, 0)), cn = v.MultiplyVector(Vector3.up).normalized; mirror.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn))); mirror.nonJitteredProjectionMatrix = mirror.projectionMatrix; Shader.SetGlobalTexture(Tex, planar);
        }
        void Before(ScriptableRenderContext x, Camera c) { if (c == mirror) GL.invertCulling = true; }
        void After(ScriptableRenderContext x, Camera c) { if (c == mirror) GL.invertCulling = false; }
    }
}
