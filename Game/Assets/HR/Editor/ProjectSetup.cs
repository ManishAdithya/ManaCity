using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HR.Core;
using HR.World;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HR.EditorTools
{
    /// Batch entry points: -executeMethod HR.EditorTools.ProjectSetup.Run | .Build
    public static class ProjectSetup
    {
        const string Src = "Assets/HR/World/Source/", Mats = "Assets/HR/World/Materials/", Res = "Assets/Resources/", Scene = "Assets/Scenes/Main.unity";
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        [MenuItem("Hyderabad Rush/Set up project")]
        public static void Run()
        {
            foreach (var d in new[] { Mats, Res + "World", "Assets/Scenes", "Assets/Settings" }) Directory.CreateDirectory(d); AssetDatabase.Refresh();
            if (File.Exists(Scene)) EditorSceneManager.OpenScene(Scene); Pipeline(); Textures(); var mats = Materials(); Models(mats); Library(mats); UiPrefabs.Run(); MainScene(); Player(); AssetDatabase.SaveAssets(); Debug.Log("HR SETUP DONE");
        }

        static void Pipeline()
        {
            const string path = "Assets/Settings/URP.asset"; var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!a)
            {
                var data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, "Assets/Settings/Renderer.asset"); ResourceReloader.TryReloadAllNullIn(data, "Packages/com.unity.render-pipelines.universal"); data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                var t = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion"); if (t != null) { var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t); f.name = "SSAO"; AssetDatabase.AddObjectToAsset(f, data); var s = new SerializedObject(f); void Set(string n, float v) { var p = s.FindProperty("m_Settings." + n); if (p == null) return; if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0; else p.intValue = (int)v; } Set("Intensity", 1.6f); Set("Radius", .35f); Set("Downsample", 1); Set("DirectLightingStrength", .2f); s.ApplyModifiedPropertiesWithoutUndo(); data.rendererFeatures.Add(f); }
                EditorUtility.SetDirty(data); a = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(a, path);
            }
            // ambient occlusion from depth after the opaque pass: no second trip through the geometry
            var ao = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/Renderer.asset").FirstOrDefault(x => x && x.name == "SSAO"); if (ao) { var aq = new SerializedObject(ao); aq.FindProperty("m_Settings.AfterOpaque").boolValue = true; aq.FindProperty("m_Settings.Source").intValue = 0; aq.FindProperty("m_Settings.Downsample").boolValue = true; aq.FindProperty("m_Settings.Intensity").floatValue = 1.1f; aq.FindProperty("m_Settings.Radius").floatValue = .4f; aq.ApplyModifiedPropertiesWithoutUndo(); }
            // haze pass for the rider's camera, and a bare second renderer for mirrors and puddle reflections
            var full = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Renderer.asset"); var haze = M("W_Haze", Shader.Find("HR/Haze")); haze.SetFloat("_Density", .0009f); haze.SetFloat("_Height", 70); haze.SetFloat("_Shaft", .8f); haze.SetColor("_Ambient", new Color(.76f, .72f, .67f)); haze.SetColor("_SunHaze", new Color(.90f, .89f, .87f));
            if (!full.rendererFeatures.Any(x => x && x.name == "Haze")) { var h = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); h.name = "Haze"; AssetDatabase.AddObjectToAsset(h, full); full.rendererFeatures.Add(h); }
            var hz = (FullScreenPassRendererFeature)full.rendererFeatures.First(x => x && x.name == "Haze"); hz.passMaterial = haze; hz.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing; hz.fetchColorBuffer = false; hz.requirements = ScriptableRenderPassInput.Depth; EditorUtility.SetDirty(hz); EditorUtility.SetDirty(full);
            const string bare = "Assets/Settings/RendererLight.asset"; var light = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(bare); if (!light) { light = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(light, bare); ResourceReloader.TryReloadAllNullIn(light, "Packages/com.unity.render-pipelines.universal"); light.postProcessData = full.postProcessData; EditorUtility.SetDirty(light); }
            var so = new SerializedObject(a); var list = so.FindProperty("m_RendererDataList"); list.arraySize = 2; list.GetArrayElementAtIndex(0).objectReferenceValue = full; list.GetArrayElementAtIndex(1).objectReferenceValue = light; void P(string n, Action<SerializedProperty> f) { var p = so.FindProperty(n); if (p != null) f(p); else Debug.LogWarning("URP property missing: " + n); }
            P("m_ShadowCascadeCount", p => p.intValue = 3); P("m_Cascade3Split", p => p.vector2Value = new Vector2(.09f, .32f)); P("m_ShadowDistance", p => p.floatValue = 150); P("m_MainLightShadowmapResolution", p => p.intValue = 2048); P("m_SoftShadowsSupported", p => p.boolValue = true); P("m_SupportsHDR", p => p.boolValue = true); P("m_MSAA", p => p.intValue = 1); P("m_RequireDepthTexture", p => p.boolValue = true); P("m_UseSRPBatcher", p => p.boolValue = true); P("m_AdditionalLightsRenderingMode", p => p.intValue = 0);
            so.ApplyModifiedPropertiesWithoutUndo(); GraphicsSettings.defaultRenderPipeline = a; int q = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = a; QualitySettings.vSyncCount = 1; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.lodBias = 1.5f; } QualitySettings.SetQualityLevel(q, false);
        }

        static void Textures()
        {
            var dirs = new[] { Src.TrimEnd('/'), Res + "People/Textures", Res + "Props/Textures", Res + "Vehicles/Textures", Res + "World" }.Where(AssetDatabase.IsValidFolder).ToArray();
            foreach (var g in AssetDatabase.FindAssets("t:Texture", dirs))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); if (AssetImporter.GetAtPath(p) is not TextureImporter t) continue; string n = Path.GetFileNameWithoutExtension(p); if (t.userData == "hr1") continue; t.userData = "hr1"; t.maxTextureSize = n.StartsWith("marks") ? 8192 : n.StartsWith("asphalt") || n == "signs" || n == "ads" || n.StartsWith("names_") || n == "leaves" || n == "foliage" || n == "foliage_nor" ? 4096 : 2048; t.anisoLevel = 8; t.mipmapEnabled = true; t.streamingMipmaps = false;
                if (p.EndsWith(".hdr")) { t.textureShape = TextureImporterShape.TextureCube; t.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; t.sRGBTexture = false; var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; s.seamlessCubemap = true; t.SetTextureSettings(s); t.maxTextureSize = n == SkyName ? 2048 : 512; }
                else if (n.EndsWith("_nor") || n.EndsWith("_normal")) { t.textureType = TextureImporterType.NormalMap; if (p.Contains("People")) t.maxTextureSize = 512; }
                else if (n.EndsWith("_arm")) t.sRGBTexture = false; else if (n.EndsWith("_ms")) { t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; } else if (p.EndsWith(".png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; }
                t.SaveAndReimport();
            }
        }

        static Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        static Material M(string name, Shader s) { string p = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s) { name = name }; AssetDatabase.CreateAsset(m, p); } m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static Material Scan(string name, string shader, string tex, float tile, float bump = 1, float gloss = 1, float wet = 0, float world = 0)
        {
            var m = M(name, Shader.Find("HR/" + shader)); m.SetTexture("_Albedo", T(Src + "textures/" + tex + "_diff.jpg")); m.SetTexture("_Normal", T(Src + "textures/" + tex + "_nor.jpg")); m.SetTexture("_Mask", T(Src + "textures/" + tex + "_arm.jpg")); m.SetFloat("_Tile", tile); m.SetFloat("_Bump", bump); if (shader == "Surface") { m.SetFloat("_Gloss", gloss); m.SetFloat("_WetAmount", wet); m.SetFloat("_Mode", world); } return m;
        }
        static Material Plain(string name, Color c, float metal, float smooth, bool clear = false)
        {
            var m = M(name, Lit); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (clear) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); } return m;
        }
        static Color L(float r, float g, float b) => new Color(r, g, b).gamma; // art/blender/lib.py stores linear colours

        static Dictionary<string, Material> Materials()
        {
            var d = new Dictionary<string, Material>(); void A(Material m) => d[m.name] = m;
            A(Plain("paint", L(.55f, .03f, .03f), .25f, .86f)); var paints = new[] { L(.75f, .75f, .74f), L(.42f, .43f, .45f), L(.03f, .03f, .035f), L(.02f, .05f, .16f), L(.42f, .02f, .02f), L(.16f, .17f, .18f), L(.03f, .14f, .3f), L(.36f, .24f, .13f), L(.7f, .7f, .68f), L(.05f, .12f, .09f) }; for (int i = 0; i < paints.Length; i++) { var m = Plain("paint_" + i, paints[i], i == 0 || i == 8 ? 0 : .35f, .88f); A(m); Directory.CreateDirectory(Res + "Paints"); var pp = Res + "Paints/paint_" + i + ".mat"; if (!AssetDatabase.LoadAssetAtPath<Material>(pp)) AssetDatabase.CopyAsset(Mats + "paint_" + i + ".mat", pp); }
            A(Plain("paint2", L(.8f, .8f, .78f), .05f, .8f)); A(Plain("auto_yellow", L(.80f, .42f, .02f), 0, .7f)); A(Plain("auto_green", L(.02f, .22f, .08f), 0, .7f)); A(Plain("canvas", L(.018f, .018f, .02f), 0, .25f)); A(Plain("black", L(.012f, .012f, .013f), 0, .5f)); A(Plain("gap", Color.black, 0, .1f)); A(Plain("rubber", L(.014f, .014f, .014f), 0, .2f)); A(Plain("grip", L(.02f, .02f, .02f), 0, .3f)); A(Plain("chrome", L(.8f, .8f, .82f), 1, .93f)); A(Plain("steel", L(.42f, .42f, .43f), 1, .62f)); A(Plain("alloy", L(.5f, .5f, .52f), 1, .7f)); A(Plain("engine", L(.2f, .2f, .205f), .9f, .5f));
            A(Plain("glass", new Color(.05f, .06f, .065f, .62f), 0, .96f, true)); A(Plain("mirror", L(.9f, .9f, .9f), 1, .98f)); A(Plain("seat", L(.022f, .02f, .02f), 0, .42f)); A(Plain("interior", L(.035f, .033f, .032f), 0, .2f)); A(Plain("lamp", L(.92f, .93f, .95f), .3f, .94f)); A(Plain("lamp_red", L(.45f, .01f, .01f), 0, .88f)); var lr = d["lamp_red"]; lr.EnableKeyword("_EMISSION"); lr.SetColor("_EmissionColor", new Color(.5f, .01f, .01f)); A(Plain("lamp_amber", L(.85f, .26f, .02f), 0, .85f)); A(Plain("plate_white", L(.8f, .8f, .78f), 0, .5f)); A(Plain("plate_yellow", L(.82f, .58f, .03f), 0, .5f)); A(Plain("wood", L(.23f, .11f, .05f), 0, .3f)); A(Plain("cargo", L(.35f, .1f, .03f), 0, .4f)); A(Plain("statue_gold", L(.62f, .37f, .10f), .35f, .42f)); A(Plain("statue_skin", L(.36f, .19f, .10f), 0, .5f)); A(Plain("needle", L(.8f, .03f, .01f), 0, .6f)); A(Plain("red", L(.5f, .015f, .015f), 0, .6f)); A(Plain("concrete", L(.42f, .4f, .37f), 0, .15f)); A(Plain("oldconcrete", L(.215f, .20f, .175f), 0, .12f)); A(Plain("insulator", L(.3f, .13f, .07f), 0, .7f)); A(Plain("paint_yellow", L(.7f, .5f, .05f), 0, .4f)); A(Plain("lampcase", L(.6f, .6f, .6f), .2f, .6f));
            var g = Plain("gauge", Color.white, 0, .5f); g.SetTexture("_BaseMap", T(Res + "World/dial.jpg")); A(g); var bark = Plain("bark", Color.white * .8f, 0, .1f); bark.SetTexture("_BaseMap", T(Src + "textures/bark_brown_02_diff.jpg")); bark.SetTexture("_BumpMap", T(Src + "textures/bark_brown_02_nor.jpg")); bark.EnableKeyword("_NORMALMAP"); A(bark); var pale = Plain("bark_pale", new Color(.74f, .69f, .60f), 0, .12f); pale.SetTexture("_BaseMap", T(Src + "textures/painted_plaster_wall_diff.jpg")); pale.SetTexture("_BumpMap", T(Src + "textures/bark_brown_02_nor.jpg")); pale.SetFloat("_BumpScale", .35f); pale.EnableKeyword("_NORMALMAP"); A(pale); var lv = M("leaves", Shader.Find("HR/Foliage")); lv.SetTexture("_Albedo", T(Res + "Props/Textures/leaves.png")); lv.SetFloat("_Cut", .35f); A(lv);
            foreach (var f in Directory.Exists(Res + "People/Textures") ? Directory.GetFiles(Res + "People/Textures", "*_color.*").Where(x => !x.EndsWith(".meta")) : new string[0]) { var n = Path.GetFileNameWithoutExtension(f).Replace("_color", ""); var m = Plain(n, Color.white, 0, .22f); m.SetTexture("_BaseMap", T(f.Replace('\\', '/'))); var nr = T(Res + "People/Textures/" + n + "_normal.jpg"); if (nr) { m.SetTexture("_BumpMap", nr); m.EnableKeyword("_NORMALMAP"); } if (n.Contains("opacity")) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .4f); m.SetFloat("_Cull", 0); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; } A(m); }
            foreach (var f in Directory.Exists(Res + "Props/Textures") ? Directory.GetFiles(Res + "Props/Textures", "*_diff.*").Where(x => !x.EndsWith(".meta")) : new string[0]) { var n = Path.GetFileNameWithoutExtension(f).Replace("_diff", ""); Material m; if (n == "shrub" || n == "weed") { m = M("prop_" + n, Shader.Find("HR/Foliage")); m.SetTexture("_Albedo", T(f.Replace('\\', '/'))); m.SetFloat("_Cut", .4f); m.SetFloat("_Sway", .02f); } else { m = Plain("prop_" + n, Color.white, 0, .32f); m.SetTexture("_BaseMap", T(f.Replace('\\', '/'))); var nr = T(Res + "Props/Textures/" + n + "_nor.jpg"); if (nr) { m.SetTexture("_BumpMap", nr); m.EnableKeyword("_NORMALMAP"); } if (f.EndsWith(".png")) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; } } A(m); }
            var rd = Scan("W_Road", "Road", "asphalt_02", .28f, 1.1f); rd.SetTexture("_Second", T(Src + "textures/asphalt_04_diff.jpg")); rd.SetTexture("_SecondN", T(Src + "textures/asphalt_04_nor.jpg")); rd.SetTexture("_Damage", T(Src + "textures/road_damaged_diff.jpg")); rd.SetTexture("_DamageN", T(Src + "textures/road_damaged_nor.jpg")); A(rd); A(Scan("W_Ground", "Surface", "brown_mud_dry", .22f, 1.2f, .7f, 1, 1)); A(Scan("W_Paver", "Surface", "concrete_pavers", .5f, 1, 1, 1, 1)); A(Scan("W_Kerb", "Surface", "concrete_wall_008", .5f, .8f, .8f, .8f)); A(Scan("W_Concrete", "Surface", "grey_plaster_02", .35f, .8f, .5f, .5f)); A(Scan("W_Facade", "Facade", "painted_plaster_wall", .3f, .7f)); A(Scan("W_Roof", "Surface", "concrete_floor_worn_001", .3f, 1, .8f, .8f, 1)); A(Scan("W_Shutter", "Surface", "painted_metal_shutter", .42f, 1, 1)); A(Scan("W_Metal", "Surface", "concrete_wall_008", .8f, .15f, 1.6f)); A(Scan("W_Paint", "Surface", "painted_plaster_wall", .8f, .3f, 1)); A(Scan("W_Grass", "Surface", "dirt", .3f, 1, .5f, .6f, 1)); A(Scan("W_Tank", "Surface", "painted_plaster_wall", .5f, .15f, 2.2f));
            var sg = Plain("W_Sign", Color.white, 0, .55f); sg.SetTexture("_BaseMap", T(Res + "World/signs.jpg")); A(sg); A(Plain("W_Water", L(.03f, .045f, .035f), 0, .95f)); foreach (var (n, c, metal, smooth) in new[] { ("galv", L(.45f, .46f, .47f), .8f, .5f), ("signal_black", L(.012f, .012f, .013f), 0f, .5f), ("shelter_blue", L(.03f, .12f, .32f), .1f, .6f), ("plank", L(.20f, .11f, .06f), 0f, .2f), ("bamboo", L(.45f, .32f, .15f), 0f, .4f), ("cloth_blue", L(.03f, .10f, .30f), 0f, .2f), ("cloth_red", L(.42f, .05f, .03f), 0f, .2f), ("mango", L(.72f, .30f, .02f), 0f, .5f), ("apple", L(.45f, .03f, .02f), 0f, .65f), ("guava", L(.35f, .45f, .08f), 0f, .5f), ("banana", L(.75f, .50f, .04f), 0f, .45f), ("sack", L(.35f, .26f, .16f), 0f, .1f) }) A(Plain(n, c, metal, smooth)); A(Plain("shelter_glass", new Color(.62f, .68f, .68f, .35f), 0, .9f, true));
            var fo = M("foliage", Shader.Find("HR/Foliage")); fo.SetTexture("_Albedo", T(Res + "Props/Textures/foliage.png")); fo.SetTexture("_Normal", T(Res + "Props/Textures/foliage_nor.jpg")); fo.SetFloat("_Cut", .42f); fo.SetFloat("_Mapped", 1); A(fo);
            A(Scan("W_Yard", "Surface", "concrete_pavement", .28f, 1, .9f, .8f, 1)); A(Scan("W_Block", "Surface", "concrete_block_wall", .42f, 1, .6f, .3f)); A(Scan("W_Stone", "Surface", "stone_brick_wall_001", .40f, 1.2f, .5f, .3f)); A(Scan("W_Iron", "Surface", "corrugated_iron_02", .5f, 1, 1, .3f)); var pl = Plain("W_Place", Color.white, 0, .5f); pl.SetTexture("_BaseMap", T(Res + "World/places.jpg")); A(pl); foreach (var (n, t) in new[] { ("W_Name0", "names_0"), ("W_Name1", "names_1"), ("W_Name2", "names_2"), ("W_Name3", "names_3"), ("W_Ads", "ads") }) { var m = Plain(n, Color.white, 0, .5f); m.SetTexture("_BaseMap", T(Res + "World/" + t + ".jpg")); A(m); } foreach (var (n, t) in new[] { ("W_Mark", "marks"), ("W_Mark2", "marks2"), ("W_Mark3", "marks3") }) { var mk = Plain(n, Color.white, 0, .4f); mk.SetTexture("_BaseMap", T(Res + "World/" + t + ".png")); mk.SetFloat("_AlphaClip", 1); mk.SetFloat("_Cutoff", .4f); mk.EnableKeyword("_ALPHATEST_ON"); mk.renderQueue = 2450; A(mk); } foreach (var (n, c, metal, smooth) in new[] { ("lm_cream", L(.70f, .58f, .40f), 0f, .2f), ("lm_red", L(.42f, .07f, .04f), 0f, .25f), ("lm_blue", L(.06f, .22f, .42f), 0f, .3f), ("lm_green", L(.05f, .28f, .13f), 0f, .3f), ("lm_pink", L(.62f, .26f, .26f), 0f, .25f), ("lm_yellow", L(.75f, .46f, .06f), 0f, .3f), ("lm_white", L(.74f, .73f, .68f), 0f, .3f), ("lm_dark", L(.03f, .028f, .026f), 0f, .1f), ("lm_gold", L(.80f, .52f, .14f), 1f, .7f), ("pump_white", L(.72f, .73f, .72f), .1f, .65f) }) A(Plain(n, c, metal, smooth)); var lg = Plain("lamp_green", L(.02f, .45f, .1f), 0, .7f); lg.EnableKeyword("_EMISSION"); lg.SetColor("_EmissionColor", new Color(.05f, .9f, .25f)); A(lg); var pc = M("W_Contact", Shader.Find("HR/Contact")); pc.SetFloat("_Dark", .62f); A(pc);
            d["W_Ground"].SetTexture("_Second", T(Src + "textures/red_laterite_soil_stones_diff.jpg")); d["W_Ground"].SetTexture("_SecondN", T(Src + "textures/red_laterite_soil_stones_nor.jpg")); d["W_Ground"].SetFloat("_Mix", 1); d["W_Stone"].SetFloat("_Light", 2.7f); d["W_Block"].SetFloat("_Light", 2.3f); d["W_Facade"].SetTexture("_Brick", T(Src + "textures/brick_wall_10_diff.jpg")); d["W_Facade"].SetTexture("_BrickN", T(Src + "textures/brick_wall_10_nor.jpg")); d["W_Facade"].SetTexture("_Cement", T(Src + "textures/grey_plaster_02_diff.jpg")); d["W_Facade"].SetTexture("_Second", T(Src + "textures/damaged_plaster_diff.jpg")); d["W_Facade"].SetTexture("_Stone", T(Src + "textures/granite_tile_03_diff.jpg"));
            A(Plain("W_Cable", L(.01f, .01f, .01f), 0, .3f)); var sig = M("W_Signal", Shader.Find("Universal Render Pipeline/Unlit")); A(sig); Cockpit(d, A); return d;
        }

        /// Materials of the V1.1 vehicles, hands and printed parts.
        static void Cockpit(Dictionary<string, Material> d, Action<Material> A)
        {
            Material Tex(string name, string map, float smooth, float metal = 0) { var m = Plain(name, Color.white, metal, smooth); m.SetTexture("_BaseMap", T(Res + "World/" + map + ".jpg")); return m; }
            void Bump(Material m, string nor, float k, float tile = 1) { m.SetTexture("_BumpMap", T(nor)); m.SetFloat("_BumpScale", k); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
            void Coat(Material m, float mask) { m.shader = Shader.Find("Universal Render Pipeline/Complex Lit"); m.SetFloat("_ClearCoat", 1); m.SetFloat("_ClearCoatMask", mask); m.SetFloat("_ClearCoatSmoothness", .96f); m.EnableKeyword("_CLEARCOAT"); }
            var ct = M("contact", Shader.Find("HR/Contact")); A(ct); Copy(ct, "World/contact"); A(Plain("tint", L(.012f, .013f, .015f), 0, .95f)); var bp = Plain("bike_paint", L(.012f, .055f, .30f), .55f, .72f); Coat(bp, 1); A(bp); A(Plain("headlining", L(.3f, .29f, .27f), 0, .15f)); A(Plain("school_yellow", L(.72f, .38f, .02f), 0, .72f)); A(Plain("water_can", L(.12f, .38f, .62f), 0, .7f)); A(Plain("strap", L(.07f, .035f, .018f), 0, .45f)); A(Plain("thread", L(.5f, .02f, .02f), 0, .2f)); A(Plain("flower", L(.85f, .25f, .015f), 0, .2f)); A(Plain("leaf", L(.05f, .16f, .02f), 0, .3f)); A(Plain("brass", L(.72f, .46f, .13f), 1, .72f));
            foreach (var hn in new[] { "black", "white", "red", "blue", "grey" }) { var hm = Tex("helmet_" + hn, "helmet_" + hn, hn == "grey" ? .55f : .86f); if (hn != "grey") Coat(hm, .8f); A(hm); } A(Plain("visor", new Color(.10f, .115f, .125f, .78f), 0, .96f, true)); A(Plain("visor_clear", new Color(.62f, .68f, .7f, .2f), 0, .96f, true)); A(Tex("gauge_speed", "gauge_speed", .55f)); A(Tex("gauge_rpm", "gauge_rpm", .55f)); A(Tex("gauge_auto", "gauge_auto", .55f)); A(Tex("watch", "watch", .7f)); A(Tex("bus_board", "bus", .5f)); A(Tex("truck_board", "truck", .5f)); var br = Plain("bus_red", L(.42f, .025f, .02f), .1f, .72f); Coat(br, .5f); A(br); A(Plain("bus_cream", L(.74f, .66f, .47f), .05f, .66f)); A(Plain("bus_blue", L(.03f, .16f, .42f), .1f, .7f)); A(Plain("bus_white", L(.76f, .77f, .76f), .05f, .66f)); A(Plain("bus_orange", L(.80f, .20f, .02f), .05f, .66f)); A(Plain("tank_blue", L(.03f, .22f, .45f), .1f, .55f)); var deco = Tex("auto_deco", "auto", .5f); A(deco);
            var plastic = Src + "textures/concrete_wall_008_nor.jpg"; var dash = Plain("dash", L(.022f, .022f, .024f), 0, .38f); if (T(plastic)) Bump(dash, plastic, .35f, 6); A(dash); A(Plain("dash_grey", L(.10f, .10f, .11f), 0, .35f));
            var canvas = Plain("auto_canvas", L(.74f, .36f, .018f), 0, .42f); Bump(canvas, Src + "textures/rough_linen_nor.jpg", .35f, 3); A(canvas); var quilt = Plain("auto_quilt", L(.10f, .012f, .015f), 0, .5f); if (T(plastic)) Bump(quilt, plastic, .8f, 3); A(quilt);
            var check = Plain("sleeve_check", new Color(.95f, .97f, 1f), 0, .12f); check.SetTexture("_BaseMap", T(Src + "textures/gingham_check_diff.jpg")); Bump(check, Src + "textures/gingham_check_nor.jpg", .8f, 3.2f); A(check); var kh = Plain("sleeve_khaki", L(.40f, .29f, .15f), 0, .12f); kh.SetTexture("_BaseMap", T(Src + "textures/rough_linen_diff.jpg")); Bump(kh, Src + "textures/rough_linen_nor.jpg", .9f, 3.5f); A(kh);
            const string V = Res + "Vehicles/Textures/"; Directory.CreateDirectory(Res + "Variants");
            foreach (var f in Directory.GetFiles(V, "*_diff.jpg"))
            {
                var n = Path.GetFileName(f).Replace("_diff.jpg", ""); string kin = System.Text.RegularExpressions.Regex.Replace(n, "_v[0-9]+$", ""); var m = Plain(n, Color.white, 0, n == "hand" ? .36f : n.StartsWith("scooter") ? .42f : .5f); m.SetTexture("_BaseMap", T(V + n + "_diff.jpg"));
                if (T(V + kin + "_nor.jpg")) Bump(m, V + kin + "_nor.jpg", n == "hand" ? .7f : 1); if (T(V + kin + "_ms.png")) { m.SetTexture("_MetallicGlossMap", T(V + kin + "_ms.png")); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 1); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                A(m); if (n != kin) Copy(m, "Variants/" + n);
            }
            for (int i = 0; i < 16; i++) { var m = Tex("plate_" + i, "plates", .45f); m.SetTextureScale("_BaseMap", new Vector2(.5f, .125f)); m.SetTextureOffset("_BaseMap", new Vector2(i % 2 * .5f, 1 - (i / 2 + 1) * .125f)); if (i == 11 || i == 13) A(m); Copy(m, "Plates/plate_" + i); if (i == 0) { var p = Tex("plate", "plates", .45f); p.SetTextureScale("_BaseMap", new Vector2(.5f, .125f)); p.SetTextureOffset("_BaseMap", new Vector2(0, .875f)); A(p); } }
        }
        static void Copy(Material m, string to) { var p = Res + to + ".mat"; Directory.CreateDirectory(Path.GetDirectoryName(p)); var c = AssetDatabase.LoadAssetAtPath<Material>(p); if (!c) { c = new Material(m) { name = m.name }; AssetDatabase.CreateAsset(c, p); } else { c.shader = m.shader; c.CopyPropertiesFromMaterial(m); EditorUtility.SetDirty(c); } }

        static void Models(Dictionary<string, Material> mats)
        {
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); var i = (ModelImporter)AssetImporter.GetAtPath(p); bool ped = p.Contains("/People/"), car = p.Contains("/Vehicles/"); bool fresh = car || p.Contains("/Riders/") || p.Contains("/Props/"); string stamp = "hr4 " + new FileInfo(p).Length; if (fresh ? i.userData == stamp : i.GetExternalObjectMap().Count > 0) continue; i.userData = stamp; i.importBlendShapes = p.EndsWith("_arms.fbx"); i.importBlendShapeNormals = ModelImporterNormals.Calculate; i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; i.importCameras = i.importLights = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.animationType = ped ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None; i.importAnimation = ped; i.isReadable = false; i.bakeAxisConversion = false;
                if (!ped && !p.EndsWith("_arms.fbx")) { var pr = typeof(ModelImporter).GetProperty("generateMeshLods"); if (pr != null) pr.SetValue(i, true); }
                if (ped) i.clipAnimations = new[] { new ModelImporterClipAnimation { name = "walk", takeName = i.defaultClipAnimations.FirstOrDefault()?.takeName ?? "Take 001", firstFrame = 0, lastFrame = 30, loopTime = true, wrapMode = WrapMode.Loop }, new ModelImporterClipAnimation { name = "idle", takeName = i.defaultClipAnimations.FirstOrDefault()?.takeName ?? "Take 001", firstFrame = 40, lastFrame = 100, loopTime = true, wrapMode = WrapMode.Loop } };
                var names = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(m => m.name).Concat(i.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToArray(); foreach (var n in names) if (mats.TryGetValue(n, out var m)) i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m); else Debug.LogWarning($"No material '{n}' for {p}"); i.SaveAndReimport();
            }
        }

        static void Library(Dictionary<string, Material> m)
        {
            const string path = Res + "World/Library.asset"; var l = AssetDatabase.LoadAssetAtPath<HR.World.Library>(path); if (!l) { l = ScriptableObject.CreateInstance<HR.World.Library>(); AssetDatabase.CreateAsset(l, path); }
            l.materials = HR.World.Library.MaterialNames.Select(n => m["W_" + n]).ToArray(); GameObject G(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(Res + n + ".fbx");
            l.props = HR.World.Library.PropNames.Select(n => G("Props/" + n)).ToArray(); l.far1 = HR.World.Library.PropNames.Take(8).Select(n => G("Props/" + n + "_far1")).ToArray(); l.far2 = HR.World.Library.PropNames.Take(8).Select(n => G("Props/" + n + "_far2")).ToArray(); l.signal = G("Props/signal"); l.signalArm = G("Props/signal_arm"); foreach (var x in HR.World.Library.PropNames) if (!G("Props/" + x)) Debug.LogError("Missing prop " + x); l.boards = T(Res + "World/boards.jpg"); l.signalPole = m["W_Signal"];
            var hdr = SkyName; var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Src + "hdris/" + hdr + ".hdr"); l.reflection = cube; l.sky = M("W_Sky", Shader.Find("Skybox/Cubemap")); l.sky.SetTexture("_Tex", cube); l.sky.SetFloat("_Exposure", SkyExposure); l.sky.SetFloat("_Rotation", SkyRotation); l.sky.SetColor("_Tint", new Color(.5f, .5f, .5f)); l.sunDirection = SunDirection; l.reflection = Reflection(l.sky) ?? cube; EditorUtility.SetDirty(l);
        }
        // Probe.cs finds where the sun stands in the picture (SkySun); the sky is turned so that it sits west-north-west, as on a summer evening at 6 PM.
        const string SkyName = "kloppenheim_06_puresky"; const float SkyExposure = 1.25f, SkyRotation = SkySun - SunAzimuth + 360; const float SkySun = 38, SunAzimuth = 282, SunHeight = 16; static Vector3 SunDirection => Quaternion.Euler(SunHeight, SunAzimuth - 180, 0) * Vector3.forward;

        /// Blurred reflections of the sky as it is actually turned in the game.
        static Cubemap Reflection(Material sky)
        {
            const string path = "Assets/HR/World/Source/sky_reflection.exr"; var old = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (string.IsNullOrEmpty(old.path)) old = EditorSceneManager.OpenScene(Scene); sky = AssetDatabase.LoadAssetAtPath<Material>(Mats + "W_Sky.mat"); var env = new Material(Shader.Find("HR/EnvSky")); env.SetTexture("_Tex", sky.GetTexture("_Tex")); env.SetFloat("_Exposure", SkyExposure); env.SetFloat("_Rotation", SkyRotation); env.SetColor("_Tint", sky.GetColor("_Tint")); sky = env; var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene); RenderSettings.skybox = sky; var p = new GameObject("probe").AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Baked; p.clearFlags = ReflectionProbeClearFlags.Skybox; p.cullingMask = 0; p.resolution = 256; p.hdr = true;
            bool ok = Lightmapping.BakeReflectionProbe(p, path); AssetDatabase.ImportAsset(path); var c = AssetDatabase.LoadAssetAtPath<Cubemap>(path); Debug.Log("HR SETUP reflection " + ok + " " + (c ? c.width : 0)); UnityEngine.SceneManagement.SceneManager.SetActiveScene(old); EditorSceneManager.CloseScene(scene, true); return c ? c : null;
        }

        static void MainScene()
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Bootstrap").AddComponent<Bootstrap>(); EditorSceneManager.SaveScene(s, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }

        static void Player()
        {
            PlayerSettings.productName = Hub.Title; PlayerSettings.companyName = "ManaCity"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.gcIncremental = true; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 }); /* Unity's D3D12 runtime faults on exit here */ PlayerSettings.enableFrameTimingStats = true; PlayerSettings.SplashScreen.show = false;
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var arr = so.FindProperty("m_AlwaysIncludedShaders"); foreach (var n in new[] { "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Lit" }) { var sh = Shader.Find(n); bool has = false; for (int i = 0; i < arr.arraySize; i++) has |= arr.GetArrayElementAtIndex(i).objectReferenceValue == sh; if (!has && n.EndsWith("Unlit")) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; } } so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Hyderabad Rush/Build Windows game")]
        public static void Build()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = "../Builds/V3/Chowrastha.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4 });
            Debug.Log($"HR BUILD {r.summary.result} {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} errors"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
