using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public struct Handling
    {
        public float speed, steer, lean, dive, yaw;
        public void Step(float gas, float turn, float front, float rear, bool auto, float wet, float dt)
        {
            float grip = Mathf.Lerp(1,.68f,wet);
            float limit = auto ? 16.7f : 25;
            float power = (auto ? 3.3f : 5.7f)*(1-.65f*speed/limit);
            float brake = Mathf.Min(9,front*6.8f+rear*3.8f)*grip;
            float accel = gas*power - (1-gas)*(.65f+.035f*speed) - brake;
            speed = Mathf.Clamp(speed+accel*dt,0,limit);
            steer = Mathf.MoveTowards(steer,turn,dt*(auto ? 3 : 4.5f));
            float lateral = (auto ? 4 : 7.4f)*grip*(1-brake*.045f);
            float rate = Mathf.Min(speed*(auto ? .25f : .36f),lateral/Mathf.Max(1,speed));
            yaw = Mathf.Repeat(yaw+steer*rate*Mathf.Rad2Deg*dt,360);
            lean = Mathf.MoveTowards(lean,-Mathf.Atan(steer*speed*rate/9.81f)*Mathf.Rad2Deg*(auto ? .08f : .8f),85*dt);
            dive = Mathf.Lerp(dive,speed > .1f ? -accel*.32f : 0,dt*7);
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
        BoxCollider box;
        GameObject ground;
        float lastImpact = -1, trapped, nextGroundCheck;
        Vector3 lastGroundCheck;
        readonly RaycastHit[] groundHits = new RaycastHit[8];
        const int Mask = (1<<Layers.Static) | (1<<Layers.Traffic);
        readonly Collider[] overlaps = new Collider[16];

        public void Begin(WorldData world)
        {
            Main = this;
            Hub.Player = transform;
            gameObject.layer = Layers.Player;
            box = gameObject.AddComponent<BoxCollider>();
            models[0] = new Vehicle(transform,2,true);
            models[1] = new Vehicle(transform,0,true);
            Switch(Streets.Arg("-vehicle")=="auto");
            Warp(Hub.StartPosition,Hub.StartRotation);
            script = Streets.Arg("-keys")?.Split(',');
        }

        // Scripted keys for automated checks, e.g. -keys W4,WD1.5,S2: letters held, then seconds.
        string[] script;
        float scriptTime;
        bool Key(KeyCode k)
        {
            if (script==null) return Input.GetKey(k);
            float t = scriptTime;
            foreach (var part in script)
            {
                string held = part.TrimEnd('0','1','2','3','4','5','6','7','8','9','.');
                t -= float.Parse(part.Substring(held.Length),System.Globalization.CultureInfo.InvariantCulture);
                if (t<0) return held.Contains(k==KeyCode.Space ? "_" : k.ToString());
            }
            return false;
        }

        public void Switch(bool useAuto)
        {
            auto = useAuto;
            model = models[auto ? 1 : 0];
            foreach (var m in models) m.root.gameObject.SetActive(m == model);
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
            transform.SetPositionAndRotation(Vector3.Lerp(lastP,nextP,t),Quaternion.Slerp(lastQ,nextQ,t));
        }
        void Unblend()
        {
            if (shown) { transform.SetPositionAndRotation(nextP,nextQ); shown = false; }
            transform.GetPositionAndRotation(out lastP,out lastQ);
        }

        public void Warp(Vector3 p, Quaternion q)
        {
            transform.SetPositionAndRotation(p,q);
            lastP = nextP = p;
            lastQ = nextQ = q;
            state = new Handling { yaw = q.eulerAngles.y };
            Hub.PlayerSpeed = impact = trapped = throttle = 0;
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
            horn = !controlled && Time.timeScale > 0 && Key(KeyCode.H);
            if (!controlled && Time.timeScale > 0)
            {
                if (Input.GetKeyDown(KeyCode.V)) Switch(!auto);
                if (Input.GetKeyDown(KeyCode.R)) ResetLane();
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
            throttle = Key(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0;
            float turn = (Key(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Key(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float front = Key(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0;
            float rear = Key(KeyCode.Space) ? 1 : 0;
            scriptTime += dt;
            state.Step(throttle,turn,front,rear,auto,Hub.Wetness,dt);
            transform.rotation = Quaternion.Euler(0,state.yaw,0);
            Move(transform.forward*state.speed*dt,dt);
            Animate(dt);
            RememberLane();
        }

        public void Animate(float dt)
        {
            impact = Mathf.MoveTowards(impact,0,dt*3);
            Hub.PlayerSpeed = state.speed;
            model.root.localRotation = Quaternion.Euler(0,0,state.lean);
            model.Animate(state.speed,state.steer/(1+state.speed*.25f),state.dive>.55f,dt);
        }

        void Move(Vector3 delta,float dt)
        {
            Vector3 p = transform.position, half = box.size*.5f;
            var q = transform.rotation;
            bool blocked = false;
            for (int i=0; i<3 && delta.sqrMagnitude>1e-8f; i++)
            {
                if (!Physics.BoxCast(p+box.center,half,delta.normalized,out var hit,q,delta.magnitude+.025f,Mask,QueryTriggerInteraction.Ignore))
                {
                    p += delta;
                    break;
                }
                float travel = Mathf.Max(0,hit.distance-.025f);
                p += delta.normalized*travel;
                Vector3 normal = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
                float strength = Mathf.Abs(Vector3.Dot(normal,transform.forward));
                if (state.speed*strength > 1 && Time.time-lastImpact>.45f)
                {
                    crashes++;
                    lastImpact = Time.time;
                    impact = Mathf.Clamp01(state.speed*strength*.095f+.12f);
                    state.yaw += Vector3.Dot(normal,transform.right)*impact*14;
                }
                state.speed *= 1-.85f*strength;
                delta = Vector3.ProjectOnPlane(delta.normalized*(delta.magnitude-travel),normal);
                blocked = true;
            }
            int count = Physics.OverlapBoxNonAlloc(p+box.center,half,overlaps,q,Mask,QueryTriggerInteraction.Ignore);
            for (int i=0; i<count; i++)
            {
                var other = overlaps[i];
                if (Physics.ComputePenetration(box,p,q,other,other.transform.position,other.transform.rotation,out var n,out float distance))
                {
                    p += Vector3.ProjectOnPlane(n,Vector3.up)*(distance+.03f);
                    blocked = true;
                }
            }
            transform.position = p;
            trapped = blocked && (throttle>0 || count>0) ? trapped+dt : 0;
            if (trapped>1.3f) ResetLane();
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
