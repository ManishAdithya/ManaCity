using HR.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HR.World
{
    /// The time of day and the weather: sun or moon, sky, haze, exposure, wet ground. The player picks one of four hours and may add the monsoon; nothing here runs by the clock.
    public sealed class Atmosphere : MonoBehaviour, IGameSystem
    {
        public int Order => -880; UnityEngine.Light sun; Volume volume; ColorAdjustments grade; WhiteBalance white; Bloom bloom; DepthOfField soft; int quality = 2; Camera main; readonly bool offPost = Hub.Off("post"); Library lib; Air now; Lamps lamps; Downpour rain;
        static readonly int Wet = Shader.PropertyToID("_HRWet"), RainId = Shader.PropertyToID("_HRRain"), DarkId = Shader.PropertyToID("_HRDark");

        /// One look of the sky and everything that follows from it.
        struct Air
        {
            public int sky; public float az, el, sun, shade, exposure, bloom, temp, dark, rain, density, shaft, reflect; public Color sunC, up, side, down, haze, glow, tint;
        }
        static Color K(float r, float g, float b, float k = 1) => new Color(r * k, g * k, b * k);
        /// Sky pictures in Library order: 0 evening, 1 morning, 2 sunset, 3 night, 4 rain clouds.
        static Air Of(Hour h, bool monsoon)
        {
            var a = h switch
            {
                Hour.Morning => new Air { sky = 1, az = 98, el = 44, sun = 4.3f, shade = .90f, sunC = K(1, .96f, .90f), up = K(.52f, .64f, .88f, 1.85f), side = K(.80f, .83f, .88f, 1.1f), down = K(.34f, .32f, .295f), exposure = .16f, temp = 0, density = .00055f, haze = K(.60f, .70f, .84f), glow = K(.80f, .82f, .84f), shaft = .3f, tint = K(1.35f, 1.45f, 1.62f), bloom = .25f, reflect = .95f },
                Hour.Sunset => new Air { sky = 2, az = 284, el = 6.2f, sun = 3.3f, shade = .9f, sunC = K(1, .56f, .27f), up = K(.50f, .54f, .72f, 1.4f), side = K(.78f, .66f, .62f, 1.05f), down = K(.31f, .26f, .23f), exposure = .86f, temp = 9, density = .0011f, haze = K(.60f, .49f, .44f), glow = K(1.05f, .72f, .44f), shaft = 1, dark = .42f, tint = K(.80f, .74f, .72f), bloom = .42f, reflect = .85f },
                Hour.Night => new Air { sky = 3, az = 128, el = 38, sun = .32f, shade = .8f, sunC = K(.60f, .72f, 1), up = K(.150f, .172f, .240f, 2.3f), side = K(.190f, .165f, .150f, 2.5f), down = K(.120f, .102f, .088f, 1.9f), exposure = 1.25f, temp = -2, density = .0014f, haze = K(.185f, .165f, .155f), glow = K(.16f, .17f, .2f), shaft = 0, dark = 1, tint = K(.10f, .115f, .15f), bloom = .62f, reflect = .55f },
                _ => new Air { sky = 0, az = 282, el = 16, sun = 4.4f, shade = .92f, sunC = K(1, .82f, .63f), up = K(.58f, .66f, .82f, 1.75f), side = K(.82f, .79f, .79f), down = K(.38f, .335f, .29f), exposure = .38f, temp = 2, density = .0009f, haze = K(.76f, .72f, .67f), glow = K(.90f, .89f, .87f), shaft = .8f, tint = K(1, 1, 1, 1.23f), bloom = .32f, reflect = .9f },
            };
            if (!monsoon) return a; a.sky = 4; a.rain = 1; a.shaft = 0; a.density = (h == Hour.Morning ? .00135f : a.density) * 2.6f; a.bloom += .1f;
            if (h == Hour.Night) { a.sun = .06f; a.up = K(.140f, .152f, .180f, 3.1f); a.side = K(.185f, .165f, .152f, 2.9f); a.down = K(.120f, .102f, .088f, 2.5f); a.tint = K(.036f, .034f, .036f); a.haze = K(.185f, .170f, .160f); a.density = .0022f; a.exposure = 1.42f; return a; }
            float d = h == Hour.Sunset ? .44f : h == Hour.Morning ? .86f : .74f; var cool = h == Hour.Sunset ? K(.80f, .86f, 1) : K(.94f, .97f, 1); a.sun = .55f * d; a.sunC = cool; a.shade = .5f; a.up = K(.98f, 1.03f, 1.10f, 1.02f * d) * cool; a.side = K(.62f, .63f, .65f, d) * cool; a.down = K(.27f, .255f, .24f, d); a.haze = K(.56f, .575f, .60f, d) * cool; a.glow = a.haze; a.tint = K(.62f, .635f, .66f, d) * cool; a.exposure = .80f; a.temp = -3; a.dark = h == Hour.Sunset ? .75f : .35f; a.reflect = 1.15f; return a;
        }

        public void Begin(WorldData w)
        {
            Terrain(); lib = Library.Get; if (!lib) return; sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; RenderSettings.sun = sun; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.fog = false; // HR/Haze does this in one pass
            volume = new GameObject("Post").AddComponent<Volume>(); volume.isGlobal = true; var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.25f; bloom.scatter.value = .68f; bloom.clamp.overrideState = true; bloom.clamp.value = 40; grade = p.Add<ColorAdjustments>(true); grade.contrast.value = 5; grade.saturation.value = -4; white = p.Add<WhiteBalance>(true); var vig = p.Add<Vignette>(true); vig.intensity.value = .2f; vig.smoothness.value = .5f; var grain = p.Add<FilmGrain>(true); grain.intensity.value = .08f; soft = p.Add<DepthOfField>(true); soft.mode.value = DepthOfFieldMode.Bokeh; soft.active = false;
            lamps = gameObject.AddComponent<Lamps>(); gameObject.AddComponent<Beams>(); rain = gameObject.AddComponent<Downpour>(); Hub.ApplyQuality += Apply; Hub.ApplyAir += Change; Apply(2); Change();
        }
        void OnDestroy() { Hub.ApplyQuality -= Apply; Hub.ApplyAir -= Change; }

        void Change()
        {
            now = Of(Hub.Hour, Hub.Monsoon); var a = now; sun.transform.rotation = Quaternion.Euler(a.el, a.az - 180, 0); sun.color = a.sunC; sun.intensity = a.sun; sun.shadowStrength = a.shade; RenderSettings.ambientSkyColor = a.up; RenderSettings.ambientEquatorColor = a.side; RenderSettings.ambientGroundColor = a.down;
            // a stormy sky has no sun to turn towards; the others are turned so that the sun or moon of the picture stands where the light comes from
            var sky = lib.skies[a.sky]; sky.SetFloat("_Rotation", Mathf.Repeat(lib.skySun[a.sky] - a.az, 360)); sky.SetFloat("_Exposure", 1); sky.SetVector("_Tint", a.tint); RenderSettings.skybox = sky; RenderSettings.customReflectionTexture = lib.reflections[Hub.Monsoon ? 4 : a.sky]; RenderSettings.reflectionIntensity = a.reflect * (Hub.Monsoon && Hub.Hour == Hour.Night ? .09f : 1);
            var h = lib.haze; h.SetFloat("_Density", a.density); h.SetFloat("_Shaft", a.shaft); h.SetColor("_Ambient", a.haze); h.SetColor("_SunHaze", a.glow); bloom.intensity.value = a.bloom; white.temperature.value = a.temp; grade.postExposure.value = a.exposure + Hub.Brightness;
            Apply(quality); Hub.Dark = a.dark; Hub.Rain = a.rain; Hub.Wetness = a.rain > 0 ? 1 : .12f; Shader.SetGlobalFloat(DarkId, a.dark); Shader.SetGlobalFloat(RainId, a.rain); foreach (var m in lib.materials) if (m && m.HasProperty("_EmissionColor") && m.name is "W_Sign" or "W_Place" or "W_Ads" or "W_Name0" or "W_Name1" or "W_Name2" or "W_Name3" or "W_Civic") m.SetColor("_EmissionColor", Color.white * (a.dark * a.dark * (m.name == "W_Ads" ? .55f : 1.15f)));
        }

        /// The ground heights on a 24 m grid, for the shaders.
        static void Terrain()
        {
            const float x0 = -7200, z0 = -5300, sx = 14400, sz = 14160; const int n = 600, m = 590; var h = new float[n * m]; System.Threading.Tasks.Parallel.For(0, m, j => { for (int i = 0; i < n; i++) h[j * n + i] = Relief.Ground(x0 + (i + .5f) * sx / n, z0 + (j + .5f) * sz / m); });
            var t = new Texture2D(n, m, TextureFormat.RFloat, false, true) { name = "Relief", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixelData(h, 0); t.Apply(false, true); Shader.SetGlobalTexture("_HRRelief", t); Shader.SetGlobalVector("_HRReliefArea", new Vector4(x0, z0, 1 / sx, 1 / sz));
        }

        /// How far shadows are worth drawing: moonlight and rain clouds throw faint ones, a rainy night none.
        public static float Shade { get; private set; } = 105;
        void Apply(int q)
        {
            quality = q; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { a.renderScale = q == 0 ? .75f : 1; float reach = now.sun == 0 || now.sun > 1 ? 105 : now.sun < .1f ? 0 : 52; Shade = Mathf.Min(reach, q == 0 ? 60 : q == 1 ? 80 : 105); a.shadowDistance = Shade; if (sun) sun.shadows = reach > 0 ? LightShadows.Soft : LightShadows.None; a.msaaSampleCount = 1; if (Hub.Off("shadows")) a.shadowDistance = 0; if (Hub.Off("half")) a.renderScale = .5f; }
            if (main) Setup(main);
        }
        void Setup(Camera c) { var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = !offPost; d.antialiasing = quality == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.TemporalAntiAliasing; d.taaSettings.quality = TemporalAAQuality.High; d.taaSettings.contrastAdaptiveSharpening = .35f; d.taaSettings.baseBlendFactor = .86f; d.dithering = true; d.stopNaN = true; d.renderShadows = true; }

        void LateUpdate()
        {
            if (!lib) return; Shader.SetGlobalFloat(Wet, Hub.Wetness); grade.postExposure.value = now.exposure + Hub.Brightness; bool blur = Photo.On && Photo.Blur > .05f; if (soft.active != blur) soft.active = blur; if (blur) { soft.focusDistance.value = Mathf.Max(.3f, Photo.Focus); soft.focalLength.value = Mathf.Lerp(70, 160, Photo.Blur); soft.aperture.value = Mathf.Lerp(4, 2, Photo.Blur); } var c = Hub.Camera; if (!c || c == main) return; main = c; Setup(c);
        }
    }
}
