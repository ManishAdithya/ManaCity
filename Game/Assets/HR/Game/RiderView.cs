using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public sealed class RiderView : MonoBehaviour, IGameSystem
    {
        public int Order => -890;
        public static bool Cinematic;
        Camera rear, view;
        Material mirror;
        RenderTexture feed;
        float look, phase;
        readonly bool offMirrors = Hub.Off("mirrors");

        public void Begin(WorldData world)
        {
            Cinematic = false;
            view = Hub.Camera = gameObject.AddComponent<Camera>();
            tag = "MainCamera";
            gameObject.AddComponent<AudioListener>();
            view.nearClipPlane = .035f;
            view.farClipPlane = 1500;
            view.fieldOfView = 73;
            rear = new GameObject("Rear view").AddComponent<Camera>();
            rear.enabled = false;
            rear.transform.SetParent(transform,false);
            rear.fieldOfView = 55;
            rear.farClipPlane = 130;
            rear.cullingMask &= ~(1 << Layers.Player);
            rear.allowHDR = rear.allowMSAA = false;
            rear.depth = -2;
            UpdateView();
        }

        void LateUpdate() => UpdateView();
        void UpdateView()
        {
            var bike = Rider.Main;
            var t = bike.transform;
            var m = bike.model;
            var s = bike.state;
            float dt = Time.deltaTime;
            phase += dt*(33+s.speed*4);
            float shake = Mathf.Sin(phase)*.0014f + (Mathf.PerlinNoise(phase*.13f,0)-.5f)*s.speed*.001f;
            shake += bike.impact*Mathf.Sin(phase)*.045f;
            look = Mathf.MoveTowards(look,!bike.controlled && Input.GetKey(KeyCode.C) ? 180 : 0,dt*680);
            Vector3 eye = m.eye ? m.eye.position : m.root.TransformPoint(0,bike.auto ? 1.43f : 1.54f,-.15f);
            if (Cinematic)
            {
                Vector3 target = t.TransformPoint(1.8f,2.3f,-5.8f);
                if (Physics.Linecast(eye,target,out var hit,1<<Layers.Static)) target = hit.point+hit.normal*.2f;
                transform.SetPositionAndRotation(target,Quaternion.LookRotation(eye+t.forward*4-target));
            }
            else
            {
                transform.SetPositionAndRotation(eye+Vector3.up*shake+t.forward*(s.dive*.018f),
                    t.rotation*Quaternion.Euler(9+s.dive+shake*9,look+s.steer*3,s.lean*.34f));
            }
            rear.enabled = !offMirrors && Rider.Quality>0 && m.glass.Count>0 && Time.frameCount%3==0 && !Cinematic;
            if (!rear.enabled) return;
            if (!feed)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) { rear.enabled = false; return; }
                feed = new RenderTexture(384,160,16);
                rear.targetTexture = feed;
                mirror = new Material(shader);
                mirror.mainTexture = feed;
                mirror.mainTextureScale = new Vector2(-1,1);
                mirror.mainTextureOffset = Vector2.right;
            }
            foreach (var pane in m.glass) pane.sharedMaterial = mirror;
            rear.transform.SetPositionAndRotation(eye,t.rotation*Quaternion.Euler(4,180,0));
        }
        void OnDestroy()
        {
            if (feed) { feed.Release(); Destroy(feed); }
            if (mirror) Destroy(mirror);
        }
    }
}
