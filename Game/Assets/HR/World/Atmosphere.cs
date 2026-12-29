using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HR.World
{
    /// Low sun on a dry evening: light, sky, haze, post-processing and quality levels.
    public sealed class Atmosphere : MonoBehaviour, IGameSystem
    {
        public int Order => -880; UnityEngine.Light sun; Volume volume; ColorAdjustments grade; float bright; int quality = 2; Camera main; readonly bool offPost = Hub.Off("post");
        static readonly int Wet = Shader.PropertyToID("_HRWet");

        public void Begin(WorldData w)
        {
            var lib = Library.Get; if (!lib) return; sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.LookRotation(lib.sunDirection); sun.color = new Color(1f, .82f, .63f); sun.intensity = 4.4f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; RenderSettings.sun = sun; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            RenderSettings.skybox = lib.sky; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.58f, .66f, .82f) * 1.75f; RenderSettings.ambientEquatorColor = new Color(.82f, .79f, .79f); RenderSettings.ambientGroundColor = new Color(.38f, .335f, .29f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = lib.reflection; RenderSettings.reflectionIntensity = .9f; RenderSettings.fog = false; // HR/Haze does this in one pass
            volume = new GameObject("Post").AddComponent<Volume>(); volume.isGlobal = true; var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; var bloom = p.Add<Bloom>(true); bloom.intensity.value = .32f; bloom.threshold.value = 1.25f; bloom.scatter.value = .68f; var col = grade = p.Add<ColorAdjustments>(true); col.postExposure.value = .38f; col.contrast.value = 5; col.saturation.value = -4; var wb = p.Add<WhiteBalance>(true); wb.temperature.value = 2; var vig = p.Add<Vignette>(true); vig.intensity.value = .2f; vig.smoothness.value = .5f; var grain = p.Add<FilmGrain>(true); grain.intensity.value = .08f;
            Hub.ApplyQuality += Apply; Apply(2);
        }
        void OnDestroy() => Hub.ApplyQuality -= Apply;

        void Apply(int q)
        {
            quality = q; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { a.renderScale = q == 0 ? .75f : 1; a.shadowDistance = q == 0 ? 60 : q == 1 ? 80 : 105; a.msaaSampleCount = 1; if (Hub.Off("shadows")) a.shadowDistance = 0; if (Hub.Off("half")) a.renderScale = .5f; }
            if (main) Setup(main);
        }
        void Setup(Camera c) { var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = !offPost; d.antialiasing = quality == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.TemporalAntiAliasing; d.taaSettings.quality = TemporalAAQuality.High; d.taaSettings.contrastAdaptiveSharpening = .35f; d.taaSettings.baseBlendFactor = .86f; d.dithering = true; d.renderShadows = true; }

        void LateUpdate()
        {
            Shader.SetGlobalFloat(Wet, Hub.Wetness); if (grade && bright != Hub.Brightness) grade.postExposure.value = .38f + (bright = Hub.Brightness); var c = Hub.Camera; if (!c || c == main) return; main = c; Setup(c);
        }
    }
}
