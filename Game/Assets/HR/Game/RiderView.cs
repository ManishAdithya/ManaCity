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

        float over;
        internal void PreparePhoto() => UpdateView();
        void LateUpdate() => UpdateView();
        void UpdateView()
        {
            if (Photo.On || PhotoMode.ClosedFrame==Time.frameCount) { rear.enabled = false; return; }
            var bike = Rider.Main;
            var t = bike.transform;
            var m = bike.model;
            var s = bike.state;
            float dt = Time.deltaTime;
            phase += dt*(33+s.speed*4);
            float shake = Mathf.Sin(phase)*.0014f + (Mathf.PerlinNoise(phase*.13f,0)-.5f)*s.speed*.001f;
            shake = (shake+bike.impact*Mathf.Sin(phase)*.045f+s.kick*.018f)*Shake;
            look = Mathf.MoveTowards(look,!bike.controlled && Ride.Main && Ride.Main.screen==ScreenMode.Playing && Keys.Held(Act.LookBack) ? 180 : 0,dt*680);
            Vector3 eye = m.eye ? m.eye.position : m.root.TransformPoint(0,bike.auto ? 1.43f : 1.54f,-.15f);
            bool menu = Ride.Main && Ride.Main.screen==ScreenMode.Start;
            m.Outside(Cinematic || menu);
            view.fieldOfView = menu ? 34 : 73;
            var art = bike.Art;
            if (menu) Portrait(t);
            else if (Cinematic)
            {
                Vector3 target = t.TransformPoint(1.8f,2.3f,-5.8f);
                Vector3 flatEye = t.TransformPoint(art.InverseTransformPoint(eye));
                if (Physics.Linecast(flatEye,target,out var hit,1<<Layers.Static)) target = hit.point+hit.normal*.2f;
                // a bus or an auto beside the rider: the camera rises over its roof
                bool crowded = Physics.CheckBox(target+Vector3.down*.6f,new Vector3(1.6f,1.4f,4.5f),t.rotation,1<<Layers.Traffic);
                over = Mathf.MoveTowards(over,crowded ? 1 : 0,dt*(crowded ? 1.1f : .45f));
                target += Vector3.up*(1.9f*over*over*(3-2*over));
                target = Relief.Lift(target);
                transform.SetPositionAndRotation(target,Quaternion.LookRotation(eye+art.forward*4-target));
            }
            else
            {
                transform.SetPositionAndRotation(eye+art.up*shake+art.forward*(s.dive*.018f),
                    art.rotation*Quaternion.Euler(9+s.dive+shake*9,look+s.steer*3,s.lean*.34f));
            }
            var still = Hub.View;
            if (still!=null && still.Length>5) view.fieldOfView = still[5];
            if (still!=null) transform.SetPositionAndRotation(still[1]>55 && still[1]<90 ? Relief.Lift(new Vector3(still[0],still[1],still[2])) : new Vector3(still[0],still[1]+Relief.Ground(still[0],still[2]),still[2]),Quaternion.Euler(still[4],still[3],0));
            int frame = Time.frameCount;
            // On low quality the mirrors are drawn half as often, but never left blank.
            int beat = Rider.Quality>0 ? 1 : 2;
            rear.enabled = !offMirrors && m.glass.Count>0 && (frame&((1<<beat)-1))==0 && !Cinematic && !menu;
            if (!rear.enabled) return;
            rear.cullingMask = ~((1<<Layers.Player) | (t.position.y>0 ? (1<<Layers.Traffic)|(1<<Layers.Pedestrian) : 1<<RoadSurface.DeckTraffic));
            int side = (frame>>beat)&1;
            foreach (var pane in m.glass)
            {
                int index = pane.transform.name=="Mirror_L" ? 0 : 1;
                if (index!=side) continue;
                if (!feeds[index])
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (!shader) break;
                    feeds[index] = new RenderTexture(384,248,24) { filterMode=FilterMode.Trilinear, useMipMap=true, autoGenerateMips=true };
                    mirrors[index] = new Material(shader) { mainTexture=feeds[index],
                        mainTextureScale=new Vector2(-1,1), mainTextureOffset=Vector2.right };
                }
                pane.sharedMaterial = mirrors[index];
                rear.targetTexture = feeds[index];
                Vector3 origin = pane.bounds.center;
                float outward = Mathf.Clamp(Mathf.Abs(art.InverseTransformPoint(origin).x)*20,10,22);
                rear.transform.SetPositionAndRotation(origin,art.rotation*Quaternion.Euler(5,180+(index==0 ? outward : -outward),0));
                return;
            }
            rear.enabled = false;
        }
        /// Behind the main menu the camera is always under way, slowly: towards the parked vehicle from the front, past it up the road, then above the traffic.
        /// Each move has a few places it can be filmed from; the first with a clear view is taken, and a move without one is left out.
        void Portrait(Transform t)
        {
            if ((t.position-parkedAt).sqrMagnitude>1 || Rider.Main.auto!=parkedAuto || !Hub.WorldReady())
            {
                // another start or vehicle: begin again with the vehicle
                scene = Scenes.Length-1;
                moveTime = MoveSeconds+1;
                first = true;
                parkedAt = t.position;
                parkedAuto = Rider.Main.auto;
            }
            moveTime += Mathf.Min(Time.unscaledDeltaTime,.05f);
            if (moveTime>MoveSeconds)
            {
                Next(t);
                moveTime = 0;
            }
            float k = moveTime/MoveSeconds;
            Cut = Mathf.Clamp01(Mathf.Max(first ? 0 : 1-moveTime/.7f,(moveTime-MoveSeconds+.7f)/.7f));
            if (moveTime>1) first = false;
            Cut = Cut*Cut*(3-2*Cut);
            view.fieldOfView = shot.lens;
            Aim(t,shot,k,out var spot,out var turn);
            Vector3 lifted = Relief.Lift(spot);
            if (shot.facing)
            {
                var body = t.position+Vector3.up*(Rider.Main.auto ? .95f : .82f);
                turn = Quaternion.FromToRotation(body-spot,Relief.Lift(body)-lifted)*turn;
            }
            else turn = Relief.Tilt(spot,t.rotation)*Quaternion.Inverse(t.rotation)*turn;
            transform.SetPositionAndRotation(lifted,turn);
        }
        /// How dark the picture is while one move gives way to the next.
        public static float Cut;
        static readonly float MoveSeconds = float.TryParse(Streets.Arg("-menuMove"),out float s) ? s : 19;
        readonly struct Move
        {
            public readonly Vector3 from, to, turnFrom, turnTo; // metres from the vehicle's side: right, up, ahead; then the turn of the camera
            public readonly float lens;
            public readonly bool facing; // turned to the vehicle
            public Move(Vector3 a,Vector3 b,Vector3 ta,Vector3 tb,float l,bool f = false) { from = a; to = b; turnFrom = ta; turnTo = tb; lens = l; facing = f; }
        }
        static readonly Move[][] Scenes =
        {
            new Move[]
            {
                new(new(-1.35f,1.35f,7.4f),new(-1.15f,1.12f,4.5f),default,default,35,true),
                new(new(.3f,1.4f,8.6f),new(.1f,1.2f,5.6f),default,default,35,true),
                new(new(3.4f,1.45f,7.2f),new(3.1f,1.2f,4.6f),default,default,35,true)
            },
            new Move[]
            {
                new(new(-1.2f,1.5f,-8),new(-1.2f,1.65f,-4.6f),new(2,-6,0),new(1.5f,-1,0),46),
                new(new(.6f,2,-8),new(.5f,1.9f,-5.2f),new(4,-9,0),new(4,-11,0),46),
                new(new(.6f,2.1f,-5.6f),new(.5f,2,-4.4f),new(5,-11,0),new(5,-13,0),52)
            },
            new Move[]
            {
                new(new(3.4f,5.3f,-13),new(3.4f,5.6f,3),new(9,-5,0),new(6,-1,0),46),
                new(new(1.6f,4.6f,-9),new(1.6f,4.8f,3),new(8,-5,0),new(6,-1,0),46),
                new(new(1.2f,3.6f,-5),new(1.2f,3.8f,5),new(7,-5,0),new(5,-1,0),50),
                new(new(1.2f,3,3),new(1.2f,3.2f,12),new(5,-4,0),new(4,0,0),50)
            }
        };
        int scene;
        Move shot;
        float moveTime;
        bool parkedAuto, first = true;
        Vector3 parkedAt;

        void Next(Transform t)
        {
            float best = -1;
            int bestScene = 0;
            bool lane = Streets.Map.starts[Streets.Map.selected].edge.width<7.5f;
            for (int i=1; i<=Scenes.Length; i++)
            {
                int n = (scene+i)%Scenes.Length;
                foreach (var m in Scenes[n])
                {
                    float clear = Clear(t,m);
                    if (lane && !m.facing && m.from.x<0) clear *= .7f; // beside a lane stand railings and gates
                    if (clear>best+.001f) { best = clear; shot = m; bestScene = n; }
                    if (clear>=.8f) { shot = m; scene = n; return; }
                }
            }
            scene = bestScene; // a narrow place: the clearest there is
        }

        void Aim(Transform t,Move m,float k,out Vector3 spot,out Quaternion turn)
        {
            Vector3 p = Vector3.Lerp(m.from,m.to,k);
            spot = t.TransformPoint(p.x-Rider.Main.model.half.x-.35f,p.y,p.z);
            if (!m.facing) { turn = t.rotation*Quaternion.Euler(Vector3.Lerp(m.turnFrom,m.turnTo,k)); return; }
            // turned so that the vehicle comes to stand a little right of the middle
            Vector3 body = t.position+Vector3.up*(Rider.Main.auto ? .95f : .82f);
            float across = view.aspect*Mathf.Tan(m.lens*.5f*Mathf.Deg2Rad);
            var towards = Quaternion.LookRotation(body-spot).eulerAngles;
            turn = Quaternion.Euler(towards.x-1.5f,towards.y-Mathf.Atan(across*.3f)*Mathf.Rad2Deg,0);
        }

        /// How much of the picture, right of the menu, is free of anything close by, at the worst moment of the move. 0 when the way itself is blocked.
        float Clear(Transform t,Move m)
        {
            const int Solid = 1<<Layers.Static;
            bool backs = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true; // also from inside a building
            float least = 1;
            Vector3 body = t.position+Vector3.up*1.1f, last = default;
            for (int step=0; step<4 && least>0; step++)
            {
                Aim(t,m,step/3f,out var spot,out var turn);
                Vector3 low = new(spot.x,t.position.y+.45f,spot.z); // a railing between the two
                if (spot.y-t.position.y<2.5f && Physics.Linecast(t.position+Vector3.up*.45f,low,Solid)) { least = 0; break; }
                Vector3 over = new(body.x,Mathf.Max(body.y,spot.y),body.z);
                if (Physics.CheckSphere(spot,.4f,Solid) || Physics.Linecast(body,over,Solid) || Physics.Linecast(over,spot,Solid)
                    || step>0 && Physics.SphereCast(last,.3f,spot-last,out _,Vector3.Distance(last,spot),Solid) || Signal(spot,turn)) { least = 0; break; }
                last = spot;
                float high = Mathf.Tan(m.lens*.5f*Mathf.Deg2Rad), wide = high*view.aspect;
                int free = 0, all = 0;
                for (int x=0; x<10; x++)
                    for (int y=0; y<5; y++)
                    {
                        var ray = turn*new Vector3(wide*Mathf.Lerp(-.45f,.98f,x/9f),high*Mathf.Lerp(-.6f,.75f,y/4f),1);
                        all++;
                        if (!Physics.Raycast(spot,ray,6,Solid)) free++;
                    }
                least = Mathf.Min(least,(float)free/all);
            }
            Physics.queriesHitBackfaces = backs;
            return least;
        }
        /// A signal head filling the picture: they hang where the high camera passes.
        static bool Signal(Vector3 spot,Quaternion turn)
        {
            foreach (var h in Hub.Signals)
            {
                if ((h.pos-spot).sqrMagnitude>400) continue;
                var facing = h.facing.sqrMagnitude>.1f ? h.facing : Vector3.forward;
                Vector3 at = h.pos, side = Quaternion.LookRotation(-facing)*Vector3.right;
                at.y = 3;
                for (int k=0; k<2; k++)
                {
                    Vector3 to = Quaternion.Inverse(turn)*(at-spot);
                    if (to.magnitude<8 && to.z>-1 && Mathf.Abs(to.x)<Mathf.Max(1,to.z)) return true;
                    at += side*4.6f+Vector3.up*2.9f;
                }
            }
            return false;
        }

        void OnDestroy()
        {
            foreach (var feed in feeds) if (feed) { feed.Release(); Destroy(feed); }
            foreach (var mirror in mirrors) if (mirror) Destroy(mirror);
        }
    }
}
