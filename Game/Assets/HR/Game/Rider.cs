using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public struct Handling
    {
        public float speed, steer, lean, dive, yaw, kick;
        public Controls controls;
        public static float WetRoad => Mathf.Clamp01(.55f*Hub.Wetness+.45f*Hub.Rain);
        public void Step(float gas, float turn, float front, float rear, bool auto, float wet, float dt, bool back=false,float grade=0)
        {
            float grip = Mathf.Lerp(.96f,.71f,wet);
            float before = speed, v = Mathf.Abs(speed);
            bool reverse = back && speed<=.2f && gas==0;
            float limit = auto ? 16.7f : 25;
            float brake = Mathf.Min(auto ? 7 : 9,front*6.6f+rear*3.6f)*grip;
            float drive = reverse ? (auto ? 1.65f : 1) : gas*(auto ? 3 : 5)*(1-.7f*v/limit);
            if (brake>0 || drive==0 || (reverse ? speed>0 : speed<0))
                speed = Mathf.MoveTowards(speed,0,dt*(brake+.65f+.035f*v+(speed<0 && !reverse ? 2 : 0)));
            else speed = Mathf.MoveTowards(speed,reverse ? (auto ? -3.6f : -1.15f) : limit,drive*dt);

            // Let a closed throttle coast down a grade. A foot or brake holds at rest.
            if (speed>0 && brake==0 && !reverse)
                speed = Mathf.Clamp(speed-Mathf.Clamp(grade,-.12f,.12f)*6*dt,0,limit);

            float lockRate = auto ? .29f : .4f;
            float lateral = (auto ? 4 : 7.4f)*grip*(1-brake*.045f);
            float range = Mathf.Min(1,lateral/(lockRate*Mathf.Max(1,speed*speed)));
            float response = turn==0 ? 5 : auto ? 2.6f : 3.6f;
            steer = Mathf.Clamp(Mathf.MoveTowards(steer,turn*range,dt*response*range),-range,range);
            float rate = speed*lockRate*steer;
            yaw = Mathf.Repeat(yaw+rate*Mathf.Rad2Deg*dt,360);
            lean = Mathf.MoveTowards(lean,-Mathf.Atan(speed*rate/9.81f)*Mathf.Rad2Deg*(auto ? .08f : .8f),75*dt);
            float accel = (speed-before)/dt;
            dive = Mathf.Lerp(dive,-accel*.32f,dt*7);
            controls = new Controls { speed=speed, steer=steer, front=front, rear=rear,
                throttle=reverse && auto ? .5f : gas, clutch=Mathf.Clamp01(1-v/1.8f),
                dive=dive*.024f, squat=-dive*.016f, reverse=reverse, foot=reverse && !auto ? 1 : 0 };
        }
    }

    public sealed class Rider : MonoBehaviour, IGameSystem
    {
        public int Order => -900;
        public static Rider Main;
        public static int Quality = 2;
        public Handling state;
        public bool auto, horn, controlled;
        public float throttle, impact;
        public int crashes, resets;
        internal Vehicle model;
        readonly Vehicle[] models = new Vehicle[2];
        readonly RoadSurface[] surfaces = new RoadSurface[2];
        internal Transform Art => surfaces[auto ? 1 : 0].art;
        static readonly int BeamAt = Shader.PropertyToID("_HRBeamAt"), BeamTo = Shader.PropertyToID("_HRBeamTo");
        UnityEngine.Light headlamp;
        BoxCollider box;
        GameObject ground;
        float lastImpact = -1, nextGroundCheck;
        Vector3 lastGroundCheck;
        readonly RaycastHit[] groundHits = new RaycastHit[8];
        const int Mask = (1<<Layers.Static) | (1<<Layers.Traffic);
        readonly RaycastHit[] seamHits = new RaycastHit[12];
        readonly Collider[] overlaps = new Collider[16];

        public void Begin(WorldData world)
        {
            Main = this;
            Hub.Player = transform;
            gameObject.layer = Layers.Player;
            box = gameObject.AddComponent<BoxCollider>();
            surfaces[0] = new RoadSurface(transform,2,true,out models[0]);
            surfaces[1] = new RoadSurface(transform,0,true,out models[1]);
            headlamp = new GameObject("Dipped beam").AddComponent<UnityEngine.Light>();
            headlamp.type = LightType.Spot;
            // Only a faint fill for vehicles and people. The beam on the road
            // and the walls is shaped in HRCommon.hlsl (HRBeam).
            headlamp.range = 26;
            headlamp.spotAngle = 60;
            headlamp.innerSpotAngle = 4;
            headlamp.color = new Color(1,.9f,.73f);
            headlamp.enabled = false;
            Switch(Streets.Arg("-vehicle")=="auto");
            Warp(Hub.StartPosition,Hub.StartRotation);
            ParseKeys(Streets.Arg("-keys"));
        }

        // Scripted keys for automated checks, e.g. -keys W4,WD1.5,S2: B rolls back/reverses, _ rear brake, letters held, then seconds.
        (string keys,float end)[] script;
        int segment;
        float scriptTime;
        void ParseKeys(string spec)
        {
            if (spec==null) return;
            var parts = spec.Split(',');
            script = new (string,float)[parts.Length];
            float end = 0;
            for (int i=0; i<parts.Length; i++)
            {
                string held = parts[i].TrimEnd('0','1','2','3','4','5','6','7','8','9','.');
                float.TryParse(parts[i].Substring(held.Length),System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,out float seconds);
                script[i] = (held,end+=seconds);
            }
        }

        /// Keys only move the vehicle during a ride, not behind the main menu.
        static bool Riding => Ride.Main && Ride.Main.screen==ScreenMode.Playing;
        bool Key(Act act)
        {
            if (!Riding) return false;
            if (script==null) return Keys.Held(act);
            var k = act==Act.Throttle ? KeyCode.W : act==Act.FrontBrake ? KeyCode.S : act==Act.RearBrake ? KeyCode.Space :
                act==Act.Left ? KeyCode.A : act==Act.Right ? KeyCode.D : act==Act.Reverse ? KeyCode.B : KeyCode.H;
            while (segment<script.Length && scriptTime>=script[segment].end) segment++;
            return segment<script.Length && script[segment].keys.IndexOf(k==KeyCode.Space ? '_' :
                char.ToUpperInvariant((char)k))>=0;
        }

        public void Switch(bool useAuto)
        {
            auto = useAuto;
            model = models[auto ? 1 : 0];
            foreach (var surface in surfaces) surface.art.gameObject.SetActive(surface.art==Art);
            headlamp.transform.SetParent(model.root,false);
            headlamp.transform.localPosition = new Vector3(0,auto ? .74f : .96f,model.half.z+.03f);
            headlamp.transform.localRotation = Quaternion.Euler(1.2f,-1,0);
            Draw(true);
            box.size = new Vector3(model.half.x*2,auto ? 1.64f : 1.45f,model.half.z*2);
            box.center = Vector3.up*(box.size.y*.5f+.13f);
        }

        // Physics runs at 50 Hz; the drawn pose is blended between steps so the camera does not judder.
        Vector3 lastP, nextP;
        Quaternion lastQ = Quaternion.identity, nextQ = Quaternion.identity;
        bool shown;
        void Blend()
        {
            if (!shown) { transform.GetPositionAndRotation(out nextP,out nextQ); shown = true; }
            float t = Mathf.Clamp01((Time.time-Time.fixedTime)/Time.fixedDeltaTime);
            var p = Vector3.Lerp(lastP,nextP,t);
            p.y = nextP.y;
            transform.SetPositionAndRotation(p,Quaternion.Slerp(lastQ,nextQ,t));
            Draw();
        }

        void Draw(bool snap=false)
        {
            surfaces[auto ? 1 : 0].Draw(transform.position,transform.rotation,Time.deltaTime,snap);
            headlamp.enabled = Hub.Dark>.03f;
            headlamp.intensity = Mathf.SmoothStep(0,1,Hub.Dark)*9;
            var lamp = headlamp.transform;
            Vector4 at = lamp.position, to = lamp.forward;
            at.w = headlamp.enabled ? Mathf.SmoothStep(0,1,Hub.Dark)*Mathf.Lerp(1.7f,2.6f,Hub.Rain) : 0;
            Shader.SetGlobalVector(BeamAt,at);
            Shader.SetGlobalVector(BeamTo,to);
        }

        internal void Snap()
        {
            transform.GetPositionAndRotation(out lastP,out lastQ);
            nextP = lastP;
            nextQ = lastQ;
            shown = false;
            Draw(true);
        }
        void Unblend()
        {
            if (shown) { transform.SetPositionAndRotation(nextP,nextQ); shown = false; }
            transform.GetPositionAndRotation(out lastP,out lastQ);
        }

        public void Warp(Vector3 p, Quaternion q)
        {
            Relief.Change(ref p);
            transform.SetPositionAndRotation(p,q);
            model.root.localRotation = Quaternion.identity;
            Snap();
            safe = default;
            joint = texture = 0;
            state = new Handling { yaw = q.eulerAngles.y };
            Hub.PlayerSpeed = impact = throttle = 0;
            frontHeight = backHeight = frontKick = backKick = 0;
            resets++;
        }

        Lane safe;
        Vector3 safeAt;
        float nextSafe;
        void RememberLane()
        {
            if (Time.time<nextSafe || state.speed<2) return;
            nextSafe = Time.time+.4f;
            var lane = Streets.Map.Nearest(transform.position);
            if (lane.edge==null) return;
            lane.Pose(out var p,out var d);
            var off = transform.position-p;
            if (Vector3.Dot(d,transform.forward)<.8f || Mathf.Abs(Vector3.Dot(off,RoadMath.Right(d)))>lane.edge.width) return;
            safe = lane;
            safeAt = transform.position;
        }

        public void ResetLane()
        {
            // go back to the lane last ridden, not whichever carriageway is closest to the wreck
            var lane = safe.edge!=null && (safeAt-transform.position).sqrMagnitude<3600 ? safe : Streets.Map.Nearest(transform.position);
            float origin = lane.s;
            for (int i=0; i<17; i++)
            {
                lane.s = Mathf.Clamp(origin+(i%2==0 ? 1 : -1)*((i+1)/2)*3,lane.Start,lane.Stop);
                for (lane.lane=0; lane.lane<lane.edge.lanes; lane.lane++)
                {
                    lane.Pose(out var p,out var dir);
                    var q = Quaternion.LookRotation(dir);
                    if (Physics.CheckBox(p+box.center,box.size*.5f+Vector3.one*.05f,q,Mask,QueryTriggerInteraction.Ignore)) continue;
                    Warp(p,q);
                    return;
                }
            }
            Warp(Hub.StartPosition,Hub.StartRotation);
            Traffic.Main.Restart();
        }

        void Update()
        {
            horn = !controlled && Time.timeScale > 0 && Key(Act.Horn);
            if (!controlled && Time.timeScale > 0 && Riding)
            {
                if (Keys.Down(Act.Vehicle)) Switch(!auto);
                if (Keys.Down(Act.Reset)) ResetLane();
            }
            Blend();
        }

        void FixedUpdate()
        {
            Unblend();
            if (!Hub.WorldReady()) return;
            CheckGround();
            if (controlled) return;
            float dt = Time.fixedDeltaTime;
            throttle = Key(Act.Throttle) ? 1 : 0;
            float turn = (Key(Act.Right) ? 1 : 0)-(Key(Act.Left) ? 1 : 0);
            float front = Key(Act.FrontBrake) ? 1 : 0;
            float rear = Key(Act.RearBrake) ? 1 : 0;
            scriptTime += dt;
            state.Step(throttle,turn,front,rear,auto,Handling.WetRoad,dt,Key(Act.Reverse),Relief.Grade(transform.position,transform.forward));
            throttle = state.controls.throttle;
            transform.rotation = Quaternion.Euler(0,state.yaw,0);
            Move(transform.forward*state.speed*dt,dt);
            Suspension(dt);
            Animate(dt);
            RememberLane();
        }

        float texture, joint, frontHeight, backHeight, frontKick, backKick;
        public static float WheelKick(float speed,float height,float previous)
            => Mathf.Clamp01(Mathf.Abs(speed)/12)*Mathf.Clamp01((height-previous)/.025f);

        internal void Suspension(float dt)
        {
            float v = Mathf.Abs(state.speed);
            texture += dt*v;
            if (lastP.y!=transform.position.y) joint = .24f;
            joint = Mathf.Max(0,joint-dt);
            float rough = Mathf.Min(1,v/7)*.0035f;
            float Dip(float t) => -.021f*Mathf.Sin(Mathf.Clamp01(t/.13f)*Mathf.PI);
            var axle = transform.forward*(model.half.z*.64f);
            float front = Relief.Bump(transform.position+axle), back = Relief.Bump(transform.position-axle);
            frontKick = Mathf.Max(WheelKick(v,front,frontHeight),frontKick*Mathf.Exp(-dt*16));
            backKick = Mathf.Max(WheelKick(v,back,backHeight),backKick*Mathf.Exp(-dt*16));
            frontHeight = front;
            backHeight = back;
            state.kick = Mathf.Max(frontKick,backKick);
            state.controls.dive += rough*Mathf.Sin(texture*4.7f)+Dip(joint-.11f)+.032f*frontKick;
            state.controls.squat += rough*Mathf.Sin((texture-1.4f)*4.7f)+Dip(joint)+.024f*backKick;
        }

        public void Animate(float dt)
        {
            impact = Mathf.MoveTowards(impact,0,dt*3);
            Hub.PlayerSpeed = state.speed;
            model.root.localRotation = Quaternion.Euler(0,0,state.lean);
            state.controls.speed = state.speed;
            model.Animate(in state.controls,dt);
        }

        // While the wheels straddle a transition the nose can reach a car
        // whose centre has already changed storey.
        internal bool Sweep(Vector3 p,Vector3 centre,Vector3 half,Vector3 direction,Quaternion rotation,float distance,out RaycastHit hit)
        {
            bool found = Physics.BoxCast(p+centre,half,direction,out hit,rotation,distance,Mask,QueryTriggerInteraction.Ignore);
            if (!RoadSurface.AtJoint(p,distance+10)) return found;
            var other = p;
            other.y = p.y>0 ? 0 : Relief.Storey;
            int n = Physics.BoxCastNonAlloc(other+centre,half,direction,seamHits,rotation,distance,1<<Layers.Traffic,QueryTriggerInteraction.Ignore);
            for (int i=0; i<n; i++)
            {
                var h = seamHits[i];
                if (found && h.distance>=hit.distance || !RoadSurface.Connected(p,h.transform.position)) continue;
                hit = h;
                found = true;
            }
            return found;
        }

        void Move(Vector3 delta,float dt)
        {
            Vector3 p = transform.position, half = box.size*.5f;
            var q = transform.rotation;
            for (int i=0; i<3 && delta.sqrMagnitude>1e-8f; i++)
            {
                if (!Sweep(p,box.center,half,delta.normalized,q,delta.magnitude+.025f,out var hit))
                {
                    p += delta;
                    break;
                }
                float travel = Mathf.Max(0,hit.distance-.025f);
                p += delta.normalized*travel;
                Vector3 normal = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
                float strength = Mathf.Abs(Vector3.Dot(normal,transform.forward));
                if (Mathf.Abs(state.speed)*strength > 1 && Time.time-lastImpact>.45f)
                {
                    crashes++;
                    lastImpact = Time.time;
                    impact = Mathf.Clamp01(Mathf.Abs(state.speed)*strength*.095f+.12f);
                    state.yaw += Vector3.Dot(normal,transform.right)*impact*14;
                }
                state.speed *= 1-.85f*strength;
                delta = Vector3.ProjectOnPlane(delta.normalized*(delta.magnitude-travel),normal);
            }
            if (p.y==0 || p.y==Relief.Storey) Relief.Change(ref p);
            int count = Physics.OverlapBoxNonAlloc(p+box.center,half,overlaps,q,Mask,QueryTriggerInteraction.Ignore);
            for (int i=0; i<count; i++)
            {
                var other = overlaps[i];
                if (Physics.ComputePenetration(box,p,q,other,other.transform.position,other.transform.rotation,out var n,out float distance))
                {
                    p += Vector3.ProjectOnPlane(n,Vector3.up)*(distance+.03f);
                }
            }
            transform.position = p;
        }

        // Isolated collision fixtures for -checks. Exercise the same box sweep and handling as manual input.
        internal void CheckEscape()
        {
            bool original = auto;
            int savedCrashes = crashes, savedResets = resets;
            var obstacle = new GameObject("Escape fixture") { layer=Layers.Static };
            var wall = obstacle.AddComponent<BoxCollider>();
            var side = obstacle.AddComponent<BoxCollider>();
            var pole = obstacle.AddComponent<CapsuleCollider>();
            pole.radius = .16f;
            pole.height = 6;
            Vector3 origin = Hub.StartPosition+Vector3.up*100;
            foreach (bool useAuto in new[] { false,true })
            foreach (string kind in new[] { "divider","wall","pole","corner","stopped vehicle" })
            {
                Switch(useAuto);
                float height = kind=="divider" ? .42f : 3;
                bool car = kind=="stopped vehicle";
                obstacle.layer = car ? Layers.Traffic : Layers.Static;
                wall.size = car ? new Vector3(1.7f,height,4) : new Vector3(8,height,.4f);
                wall.center = car ? new Vector3(.5f,0,1.8f) : Vector3.zero;
                pole.enabled = kind=="pole";
                wall.enabled = !pole.enabled;
                pole.center = new Vector3(.12f,0,0);
                side.enabled = kind=="corner"; // a second wall right beside the vehicle
                side.size = new Vector3(.4f,height,8);
                side.center = new Vector3(-model.half.x-.3f,0,-2);
                obstacle.transform.position = origin+new Vector3(0,height*.5f,4);
                Physics.SyncTransforms();
                transform.SetPositionAndRotation(origin,Quaternion.identity);
                state = default;
                lastImpact = -1;
                int before = crashes;
                float contact = 0;
                for (int i=0; i<270; i++)
                {
                    bool back = i>=130;
                    state.Step(back ? 0 : 1,back ? .35f : 0,0,0,auto,Hub.Wetness,.02f,back);
                    transform.rotation = Quaternion.Euler(0,state.yaw,0);
                    Move(transform.forward*state.speed*.02f,.02f);
                    if (i==129) contact = transform.position.z;
                }
                bool ok = crashes>before && resets==savedResets && contact-transform.position.z>1 &&
                    state.speed<-.9f && state.controls.reverse && state.controls.steer>0;
                Debug.Log($"HR CHECK {(auto ? "auto reverse" : "bike rollback")} {kind} {(ok ? "PASS" : "FAIL")} clearance {contact-transform.position.z:F2}");
            }
            Destroy(obstacle);
            Switch(original);
            Warp(Hub.StartPosition,Hub.StartRotation);
            crashes = savedCrashes;
            resets = savedResets;
            lastImpact = -1;
        }

        void CheckGround()
        {
            if (Time.time<nextGroundCheck && (transform.position-lastGroundCheck).sqrMagnitude<100) return;
            nextGroundCheck = Time.time+.25f;
            lastGroundCheck = transform.position;
            int hits = Physics.RaycastNonAlloc(transform.position+Vector3.up*2,Vector3.down,groundHits,4,1<<Layers.Ground,QueryTriggerInteraction.Ignore);
            for (int i=0; i<hits; i++)
            {
                if (groundHits[i].collider.gameObject==ground) continue;
                if (ground) ground.SetActive(false);
                return;
            }
            if (!ground)
            {
                ground = new GameObject("Temporary ground") { layer=Layers.Ground };
                ground.AddComponent<BoxCollider>().size = new Vector3(50,.2f,50);
            }
            ground.transform.position = transform.position-Vector3.up*.1f;
            ground.SetActive(true);
        }
        void OnDestroy() { if (ground) Destroy(ground); }
    }
}
