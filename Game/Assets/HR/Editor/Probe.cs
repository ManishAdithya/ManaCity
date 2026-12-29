using System.IO;
using System.Linq;
using System.Text;
using HR.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HR.EditorTools
{
    /// Fast model and sky check without a build: bash tools/unity.sh probe. Pictures go to Builds/probe.
    public static class Probe
    {
        const string Out = "../Builds/probe/";
        public static void Run()
        {
            Directory.CreateDirectory(Out); var log = new StringBuilder(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lib = HR.World.Library.Get; RenderSettings.skybox = lib.sky; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.6f, .65f, .75f); RenderSettings.ambientEquatorColor = Color.gray; RenderSettings.ambientGroundColor = Color.gray * .5f; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = lib.reflection;
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.nearClipPlane = .03f;
            // brightest azimuth of every sky
            foreach (var g in AssetDatabase.FindAssets("t:Cubemap", new[] { "Assets/HR/World/Source/hdris" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<Cubemap>(AssetDatabase.GUIDToAssetPath(g)); var m = new Material(Shader.Find("Skybox/Cubemap")); m.SetTexture("_Tex", c); m.SetFloat("_Exposure", .02f); RenderSettings.skybox = m; float best = 0, az = 0, el = 0;
                for (int a = 0; a < 360; a += 5) for (int e = 0; e < 60; e += 5) { cam.fieldOfView = 5; cam.transform.rotation = Quaternion.Euler(-e, a, 0); var t = Shot(cam, 8, 8, RenderTextureFormat.ARGBFloat); float v = t.GetPixels().Max(p => p.r + p.g + p.b); Object.DestroyImmediate(t); if (v > best) { best = v; az = a; el = e; } }
                log.AppendLine($"SKY {c.name} brightest azimuth {az} elevation {el} value {best * 50:F1}");
            }
            RenderSettings.skybox = lib.sky; var sun = new GameObject("sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.intensity = 2.5f; sun.transform.rotation = Quaternion.Euler(35, 30, 0); sun.shadows = LightShadows.Soft;
            foreach (var id in new[] { VehicleIds.PlayerBike, VehicleIds.PlayerAuto })
            {
                var v = Object.Instantiate(VehicleIds.Load(id)); v.transform.rotation = Quaternion.identity; var a = Object.Instantiate(Resources.Load<GameObject>("Riders/" + id + "_arms"), v.transform, false); a.transform.localRotation = Quaternion.Euler(0, 180, 0); Tell(log, v.transform, 0); var eye = v.GetComponentsInChildren<Transform>().First(t => t.name == "Eye");
                cam.fieldOfView = 73; cam.transform.SetPositionAndRotation(eye.position, Quaternion.Euler(9, 0, 0)); Save(cam, id + "_eye"); cam.fieldOfView = 40; Look(cam, new Vector3(-2.2f, 1.7f, 2.2f), new Vector3(0, .8f, 0)); Save(cam, id + "_front"); Object.DestroyImmediate(v);
            }
            foreach (var id in VehicleIds.Traffic.Concat(new[] { "auto_cng", "scooter_b", "motorcycle_b", "motorcycle_c", "hatchback_b", "suv_b", "bus_b", "truck_b", "auto_black", "auto_goods", "hatchback_c", "sedan_b", "suv_c", "bus_blue", "bus_white", "truck_box", "truck_tank" }))
            {
                var v = Object.Instantiate(VehicleIds.Load(id)); v.transform.rotation = Quaternion.identity; var r = Resources.Load<GameObject>("Riders/" + id + (id == "scooter" || id == "motorcycle_b" || id == "motorcycle_c" ? "_1" : "_0")); if (r) Object.Instantiate(r, v.transform, false).transform.localRotation = Quaternion.identity; float d = id.StartsWith("bus") || id == "truck" ? 3f : id.StartsWith("scooter") || id.StartsWith("motorcycle") ? 1f : 1.7f; cam.fieldOfView = 40; Look(cam, new Vector3(-2.1f, 1.8f, 2.4f) * d, new Vector3(0, .8f, 0)); Save(cam, "t_" + id + "_f"); Look(cam, new Vector3(1.9f, 1.7f, -2.6f) * d, new Vector3(0, .8f, 0)); Save(cam, "t_" + id + "_r"); Object.DestroyImmediate(v);
            }
            // walkers move towards +Z, so the camera in front must see faces
            var folk = Resources.LoadAll<GameObject>("People").OrderBy(p => p.name.Any(char.IsDigit) ? 0 : 1).ToArray(); Animation Still(GameObject v) => v.GetComponentInChildren<Animation>();
            for (int i = 0; i < folk.Length; i++)
            {
                int row = i % 9; var v = Object.Instantiate(folk[i]); v.transform.position = new Vector3((row - 4) * .8f, 0, i / 9 * 30); v.transform.localRotation = Quaternion.Euler(0, 180, 0); var an = Still(v); if (an) an.GetClip("walk").SampleAnimation(an.gameObject, .1f); if (i == 0) Tell(log, v.transform, 0);
            }
            cam.fieldOfView = 58; for (int i = 0; i * 9 < folk.Length; i++) { Look(cam, new Vector3(-1, 1.6f, i * 30 + 5.2f), new Vector3(0, .9f, i * 30)); Save(cam, "people" + i); }
            File.WriteAllText(Out + "probe.txt", log.ToString()); Debug.Log("HR PROBE DONE");
        }
        static void Look(Camera c, Vector3 p, Vector3 t) => c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(t - p));
        static void Tell(StringBuilder s, Transform t, int d)
        {
            var r = t.GetComponent<Renderer>(); s.AppendLine($"{new string(' ', d * 2)}{t.name} pos {t.position:F2} rot {t.eulerAngles:F0} scale {t.lossyScale:F2}" + (r ? $" bounds {r.bounds.min:F2} {r.bounds.max:F2}" : "")); foreach (Transform c in t) Tell(s, c, d + 1);
        }
        static Texture2D Shot(Camera c, int w, int h, RenderTextureFormat f)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, f); c.targetTexture = rt; c.Render(); if (w > 100) { c.Render(); c.Render(); } RenderTexture.active = rt; var t = new Texture2D(w, h, f == RenderTextureFormat.ARGBFloat ? TextureFormat.RGBAFloat : TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); return t;
        }
        static void Save(Camera c, string n) { var t = Shot(c, 960, 540, RenderTextureFormat.ARGB32); File.WriteAllBytes(Out + n + ".jpg", t.EncodeToJPG(88)); Object.DestroyImmediate(t); }
    }
}
