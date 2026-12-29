using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// What a vehicle and the people on it do by themselves: the body nods on its springs, riders put a foot down when they stop,
    /// lie into bends, brace for the brakes and look around. Only drawing: nothing here moves a collider.
    internal sealed class Sway : MonoBehaviour
    {
        struct Crew { public SkinnedMeshRenderer skin; public int left, right, lean, look, brace; public float a, b, c, d, e; }
        Transform body;              // null for the player, whose view must not nod twice
        Crew[] crew = new Crew[0];
        Lit lamps;
        bool auto, small;
        float heard = -9, speed, turn, last, push, travel, seed;
        bool braking;
        float pitch, pitchRate, roll, rollRate, lift, tip;
        float glance, glanceTo, glanceWait;
        int foot;
        Vector3 restP, shownP;
        Quaternion restQ, shownQ;
        bool moved;

        public static Sway On(Transform root,bool player,bool auto,Vector3 half)
        {
            var s = root.gameObject.AddComponent<Sway>();
            s.body = player ? null : root;
            s.auto = auto;
            s.small = half.x<.5f;
            s.seed = Random.value*100;
            // most people here put the left foot down, some both, a few the right one
            float pick = Random.value;
            s.foot = pick<.62f ? 1 : pick<.88f ? 3 : 2;
            s.lamps = new Lit { at=root, half=half, single=s.small || auto };
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name=="Light_Head") s.lamps.head = root.InverseTransformPoint(t.position);
                else if (t.name=="Light_Brake") s.lamps.tail = root.InverseTransformPoint(t.position);
            if (s.lamps.head==default) s.lamps.head = new Vector3(0,.8f,half.z);
            if (s.lamps.tail==default) s.lamps.tail = new Vector3(0,.8f,-half.z);
            s.Find(root);
            if (s.isActiveAndEnabled) Hub.Lamps.Add(s.lamps);
            return s;
        }

        public void Find(Transform root)
        {
            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var list = new System.Collections.Generic.List<Crew>();
            foreach (var skin in skins)
            {
                var mesh = skin.sharedMesh;
                int Key(string name)
                {
                    for (int i=0; i<mesh.blendShapeCount; i++) if (mesh.GetBlendShapeName(i).EndsWith(name)) return i;
                    return -1;
                }
                var c = new Crew { skin=skin, left=Key("FootL"), right=Key("FootR"), lean=Key("Lean"), look=Key("Look"), brace=Key("Brace") };
                if (c.lean>=0) list.Add(c);
            }
            crew = list.ToArray();
        }

        public void Hear(float speed,float turn,bool braking)
        {
            heard = Time.time;
            this.speed = Mathf.Abs(speed);
            this.turn = turn;
            this.braking = braking;
        }

        void OnEnable() { if (lamps!=null) Hub.Lamps.Add(lamps); }
        void OnDisable() { Hub.Lamps.Remove(lamps); Undo(); }

        void Undo()
        {
            if (!moved || !body) return;
            if (body.localRotation==shownQ) body.localRotation = restQ;
            if (body.localPosition==shownP) body.localPosition = restP;
            moved = false;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime,.05f);
            if (dt<=0) return;
            // a vehicle at rest is not animated by the traffic any more
            float v = Time.time-heard>.15f ? 0 : speed;
            lamps.brake = braking && v>0 || v==0;
            var cam = Hub.Camera;
            if (body && (!cam || (cam.transform.position-body.position).sqrMagnitude>75*75)) { Undo(); last = v; return; }
            push = Mathf.Lerp(push,Mathf.Clamp((v-last)/dt,-7,5),1-Mathf.Exp(-dt*8));
            last = v;
            travel += v*dt;
            if (body) Springs(v,dt);
            if (crew.Length>0) People(v,dt);
        }

        void Springs(float v,float dt)
        {
            float soft = small ? .34f : auto ? .30f : .24f;
            float wantPitch = Mathf.Clamp(-push*soft,-1.3f,1.6f);
            float rough = Mathf.Clamp01(v/6);
            // left and right wheels meet the unevenness of the road at different moments
            float bumps = Mathf.PerlinNoise(travel*.55f,seed)-.5f, tilt = Mathf.PerlinNoise(travel*.42f,seed+31)-.5f;
            float wantRoll = small ? 0 : turn*Mathf.Clamp01(v/7)*1.5f+tilt*rough*1.1f;
            float k = 95, c = 9;
            pitchRate += ((wantPitch+bumps*rough*.7f-pitch)*k-pitchRate*c)*dt;
            pitch += pitchRate*dt;
            rollRate += ((wantRoll-roll)*k-rollRate*c)*dt;
            roll += rollRate*dt;
            lift = Mathf.Lerp(lift,bumps*rough*.022f,1-Mathf.Exp(-dt*20));
            // at rest a two-wheeler rests against the leg on the ground; an auto shakes with its engine
            tip = Mathf.MoveTowards(tip,small && v<.6f ? foot==1 ? 3.2f : foot==2 ? -3.2f : 0 : 0,dt*9);
            float engine = auto && v<2 ? Mathf.Sin(Time.time*74+seed)*.10f : 0;
            if (body.localRotation!=shownQ || !moved) restQ = body.localRotation;
            if (body.localPosition!=shownP || !moved) restP = body.localPosition;
            body.localRotation = restQ*Quaternion.Euler(pitch,0,roll+tip+engine);
            body.localPosition = restP+Vector3.up*lift;
            shownQ = body.localRotation;
            shownP = body.localPosition;
            moved = true;
        }

        void People(float v,float dt)
        {
            bool down = v<.75f;
            glanceWait -= dt;
            if (glanceWait<=0)
            {
                // waiting riders look about, moving ones only glance
                float r = Random.value;
                glanceTo = r<.45f ? 0 : r<.8f ? Random.Range(.35f,1) : -Random.Range(.2f,.42f);
                glanceWait = v<.75f ? Random.Range(1.2f,4) : glanceTo==0 ? Random.Range(2.5f,8) : Random.Range(.5f,1.1f);
            }
            float aim = Mathf.Abs(turn)>.12f && v>.75f ? Mathf.Clamp(-turn*1.1f,-.42f,.8f) : glanceTo;
            glance = Mathf.Lerp(glance,aim,1-Mathf.Exp(-dt*5));
            float lean = Mathf.Clamp(-turn*Mathf.Clamp01(v/5)*1.2f,-.9f,1);
            float brace = Mathf.Clamp(-push*.35f+Mathf.Sin(Time.time*1.6f+seed)*.06f+.05f,-.4f,1);
            for (int i=0; i<crew.Length; i++)
            {
                ref var c = ref crew[i];
                if (!c.skin || !c.skin.isVisible) continue;
                Set(c.skin,c.left,ref c.a,Mathf.MoveTowards(c.a,down && (foot&1)!=0 ? 1 : 0,dt*3.2f));
                Set(c.skin,c.right,ref c.b,Mathf.MoveTowards(c.b,down && (foot&2)!=0 ? 1 : 0,dt*3.2f));
                Set(c.skin,c.lean,ref c.c,Mathf.Lerp(c.c,lean,1-Mathf.Exp(-dt*6)));
                Set(c.skin,c.look,ref c.d,glance);
                Set(c.skin,c.brace,ref c.e,Mathf.Lerp(c.e,brace,1-Mathf.Exp(-dt*7)));
            }
        }

        static void Set(SkinnedMeshRenderer skin,int key,ref float shown,float to)
        {
            if (key<0 || Mathf.Abs(to-shown)<.002f && to!=0 && to!=1) return;
            if (to==shown) return;
            shown = to;
            skin.SetBlendShapeWeight(key,(to>0 && to<1 && (key==0 || key==1) ? to*to*(3-2*to) : to)*100);
        }
    }
}
