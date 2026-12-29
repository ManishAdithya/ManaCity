using HR.Core;
using UnityEngine.Rendering.Universal;
using UnityEngine;

namespace HR.Game
{
    public sealed class RiderView : MonoBehaviour, IGameSystem
    {
        public int Order => -890;
        public static bool Cinematic;
        /// 1 is the shake as made, 0 holds the view still.
        public static float Shake = 1;
        Camera rear, view;
        readonly Material[] mirrors = new Material[2];
        internal readonly RenderTexture[] feeds = new RenderTexture[2];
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
            rear.fieldOfView = 44;
            rear.farClipPlane = 95;
            var extra = rear.GetUniversalAdditionalCameraData();
            extra.SetRenderer(1);
            extra.renderShadows = false;
            extra.requiresColorTexture = false;
            extra.requiresDepthTexture = false;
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
            shake = (shake+bike.impact*Mathf.Sin(phase)*.045f)*Shake;
            look = Mathf.MoveTowards(look,!bike.controlled && Ride.Main && Ride.Main.screen==ScreenMode.Playing && Keys.Held(Act.LookBack) ? 180 : 0,dt*680);
            Vector3 eye = m.eye ? m.eye.position : m.root.TransformPoint(0,bike.auto ? 1.43f : 1.54f,-.15f);
            bool menu = Ride.Main && Ride.Main.screen==ScreenMode.Start;
            m.Outside(Cinematic || menu);
            view.fieldOfView = menu ? 34 : 73;
            if (menu) Portrait(t);
            else if (Cinematic)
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
            var still = Hub.View;
            if (still!=null && still.Length>5) view.fieldOfView = still[5];
            if (still!=null) transform.SetPositionAndRotation(new Vector3(still[0],still[1],still[2]),Quaternion.Euler(still[4],still[3],0));
            int frame = Time.frameCount;
            rear.enabled = !offMirrors && Rider.Quality>0 && m.glass.Count>0 && (frame&1)==0 && !Cinematic && !menu;
            if (!rear.enabled) return;
            int side = (frame>>1)&1;
            foreach (var pane in m.glass)
            {
                int index = pane.transform.name=="Mirror_L" ? 0 : 1;
                if (index!=side) continue;
                if (!feeds[index])
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (!shader) break;
                    feeds[index] = new RenderTexture(224,144,16);
                    mirrors[index] = new Material(shader) { mainTexture=feeds[index],
                        mainTextureScale=new Vector2(-1,1), mainTextureOffset=Vector2.right };
                }
                pane.sharedMaterial = mirrors[index];
                rear.targetTexture = feeds[index];
                Vector3 origin = pane.bounds.center;
                float outward = Mathf.Clamp(Mathf.Abs(t.InverseTransformPoint(origin).x)*20,10,22);
                rear.transform.SetPositionAndRotation(origin,t.rotation*Quaternion.Euler(5,180+(index==0 ? outward : -outward),0));
                return;
            }
            rear.enabled = false;
        }
        /// The main menu looks across the road at the parked vehicle, which stands to the right of the menu.
        void Portrait(Transform t)
        {
            float sway = Mathf.Sin(Time.unscaledTime*.13f);
            Vector3 body = t.position+Vector3.up*(Rider.Main.auto ? .95f : .82f), spot = t.TransformPoint(-2.1f+sway*.12f,1.2f+sway*.05f,4.9f);
            if (Physics.Linecast(body,spot,out var hit,1<<Layers.Static)) spot = Vector3.MoveTowards(hit.point,body,.25f);
            float near = Vector3.Distance(spot,body), across = view.aspect*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad);
            view.fieldOfView = Mathf.Clamp(34*5.4f/Mathf.Max(1.5f,near),34,64);
            // turned so that the vehicle comes to stand a little right of the middle
            var towards = Quaternion.LookRotation(body-spot);
            transform.SetPositionAndRotation(spot,Quaternion.Euler(towards.eulerAngles.x-1.5f,towards.eulerAngles.y-Mathf.Atan(across*.3f)*Mathf.Rad2Deg,0));
        }

        void OnDestroy()
        {
            foreach (var feed in feeds) if (feed) { feed.Release(); Destroy(feed); }
            foreach (var mirror in mirrors) if (mirror) Destroy(mirror);
        }
    }
}
