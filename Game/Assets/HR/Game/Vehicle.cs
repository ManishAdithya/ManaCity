using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// One vehicle model: picks a body and paint for traffic, turns inputs into visible motion for both.
    internal class Vehicle
    {
        public readonly Transform root, eye;
        public readonly Vector3 half;
        public readonly List<Renderer> glass = new();
        readonly List<Transform> wheels = new();
        readonly Transform steer, brake, fork, throttle, leverF, leverC, needle, rpm;
        readonly Quaternion bars, dial, rpmDial, roll, restF, restC;
        readonly Vector3 forkRest;
        readonly bool player, auto;
        readonly ArmRig arms;
        readonly Sway sway;
        float spin, revs = .1f, shownSpeed, gas, pullF, pullC, dive;

        static readonly Vector3[] sizes = { new(1.42f,1.8f,2.7f), new(.68f,1.2f,1.85f),
            new(.74f,1.2f,2.1f), new(1.7f,1.5f,3.8f), new(1.78f,1.45f,4.5f), new(1.9f,1.8f,4.6f),
            new(2.5f,3.2f,10.5f), new(2.45f,3.1f,7.5f) };
        /// Bodies per traffic type; repeats make a body more common. A size is given where it differs from the type's own.
        static readonly (string id, Vector3 size)[][] bodies = {
            new (string, Vector3)[] { ("auto_black",default), ("auto",default), ("auto_black",default), ("auto_cng",default), ("auto_goods",new(1.42f,1.8f,3.3f)), ("auto_black",default) },
            new (string, Vector3)[] { ("scooter",default), ("scooter",default), ("scooter_b",default), ("scooter",default) },
            new (string, Vector3)[] { ("motorcycle",default), ("motorcycle_b",default), ("motorcycle",default), ("motorcycle_c",default), ("motorcycle_b",default) },
            new (string, Vector3)[] { ("hatchback_c",new(1.78f,1.48f,3.97f)), ("hatchback",new(1.6f,1.7f,3.55f)), ("hatchback_c",new(1.78f,1.48f,3.97f)), ("hatchback_b",new(1.5f,1.85f,3.4f)) },
            new (string, Vector3)[] { ("sedan_b",new(1.74f,1.46f,4.44f)), ("sedan",default) },
            new (string, Vector3)[] { ("suv_c",new(1.92f,1.53f,4.33f)), ("suv",default), ("suv_c",new(1.92f,1.53f,4.33f)), ("suv_b",default) },
            new (string, Vector3)[] { ("bus_blue",default), ("bus",default), ("bus_b",new(2.5f,3,7.1f)), ("bus_blue",default), ("bus_white",default) },
            new (string, Vector3)[] { ("truck",default), ("truck_b",new(1.6f,1.9f,3.9f)), ("truck_box",default), ("truck_b",new(1.6f,1.9f,3.9f)), ("truck_tank",default) } };
        /// Order in which paints are handed out: most cars here are white, silver or grey.
        static readonly int[] shades = { 0, 1, 8, 5, 0, 4, 8, 2, 0, 3, 1, 8, 9, 0, 5, 6, 8, 1, 7 };
        static int dressed;
        static readonly int[] made = new int[8];
        static Material[] paints, plates;
        static readonly Dictionary<string, Material[]> skins = new();

        public Vehicle(Transform parent, int type, bool player)
        {
            this.player = player;
            auto = type==0;
            string id;
            half = sizes[type]*.5f;
            if (player) id = auto ? VehicleIds.PlayerAuto : VehicleIds.PlayerBike;
            else
            {
                var body = bodies[type][made[type]++%bodies[type].Length];
                id = body.id;
                if (body.size!=default) half = body.size*.5f;
            }
            var prefab = VehicleIds.Load(id);
            if (!prefab) prefab = VehicleIds.Load(VehicleIds.Traffic[type]);
            root = prefab ? Object.Instantiate(prefab,parent,false).transform : new GameObject(id).transform;
            if (!prefab) root.SetParent(parent,false);
            root.localRotation = Quaternion.identity; // imported models carry a half turn on their root
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "Eye": eye = t; break;
                    case "Steer": steer = t; bars = t.localRotation; break;
                    case "Fork": fork = t; forkRest = t.localPosition; break;
                    case "Throttle": throttle = t; roll = t.localRotation; break;
                    case "Lever_F": leverF = t; restF = t.localRotation; break;
                    case "Lever_C": leverC = t; restC = t.localRotation; break;
                    case "Needle_Speed": needle = t; dial = t.localRotation; break;
                    case "Needle_Rpm": rpm = t; rpmDial = t.localRotation; break;
                    case "Light_Brake": brake = t; break;
                    case "Mirror_L": case "Mirror_R": t.localPosition += new Vector3(0,.0008f,-.0035f);
                        if (player && !auto) t.localScale *= .905f; // the glass ends inside its frame
                        if (t.TryGetComponent<Renderer>(out var r)) glass.Add(r);
                        break;
                    default: if (t.name.StartsWith("Wheel_")) wheels.Add(t); break;
                }
            if (player) arms = ArmRig.Load(id,root,steer);
            else Dress(id);
            sway = Sway.On(root,player,auto,half);
            Ground(parent);
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = player ? Layers.Player : Layers.Traffic;
        }

        static Mesh pad;
        static Material contact;
        /// Soft darkening on the road underneath.
        void Ground(Transform parent)
        {
            contact ??= Resources.Load<Material>("World/contact");
            if (!contact) return;
            if (!pad)
            {
                pad = new Mesh { name="contact" };
                pad.SetVertices(new[] { new Vector3(-1,0,-1), new Vector3(-1,0,1), new Vector3(1,0,1), new Vector3(1,0,-1) });
                pad.SetUVs(0,new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) });
                pad.SetTriangles(new[] { 0,1,2,0,2,3 },0);
            }
            var g = new GameObject("contact") { layer = player ? Layers.Player : Layers.Traffic };
            g.transform.SetParent(parent,false);
            g.transform.localPosition = Vector3.up*.045f;
            bool narrow = half.x<.5f;
            g.transform.localScale = new Vector3(half.x*(narrow ? 1.0f : 1.18f),1,half.z*1.1f);
            g.AddComponent<MeshFilter>().sharedMesh = pad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = contact;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static T Pick<T>(T[] from, int n) => from[(n%from.Length+from.Length)%from.Length];
        /// Paint, registration plate and a posed rider for a traffic vehicle.
        void Dress(string id)
        {
            int n = dressed++;
            paints ??= Resources.LoadAll<Material>("Paints");
            plates ??= Resources.LoadAll<Material>("Plates");
            bool hire = id.StartsWith("auto") || id.StartsWith("bus") || id.StartsWith("truck");
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i=0; i<mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string name = mats[i].name;
                    if (name=="paint" && paints.Length>0) { mats[i] = Pick(paints,shades[(n*7+n/3)%shades.Length]); hit = true; }
                    else if (name=="plate" && plates.Length==16) { mats[i] = Resources.Load<Material>("Plates/plate_"+(hire ? 10+n%6 : n*3%10)); hit = true; }
                    else if (name=="scooter" || name=="ybr" || name=="classic_metal")
                    {
                        if (!skins.TryGetValue(name,out var set))
                        {
                            var all = new List<Material> { mats[i] };
                            for (int k=1; k<8; k++) { var v = Resources.Load<Material>("Variants/"+name+"_v"+k); if (v) all.Add(v); }
                            skins[name] = set = all.ToArray();
                        }
                        mats[i] = Pick(set,n*3+n/5);
                        hit = true;
                    }
                }
                if (hit) r.sharedMaterials = mats;
            }
            string crew = id.StartsWith("auto") ? "auto" : id;
            GameObject prefab = null;
            for (int k=4; k>0 && !prefab; k--) prefab = Resources.Load<GameObject>("Riders/"+crew+"_"+(n*5+n/4)%k);
            if (prefab) Object.Instantiate(prefab,root,false).transform.localRotation = Quaternion.identity;
        }

        GameObject whole;
        /// Views from outside show a whole seated rider instead of the first-person arms.
        public void Outside(bool on)
        {
            if (!player || on==(whole && whole.activeSelf)) return;
            if (!whole)
            {
                var prefab = Resources.Load<GameObject>(auto ? "Riders/auto_0" : "Riders/motorcycle_b_0");
                if (!prefab) return;
                whole = Object.Instantiate(prefab,root,false);
                whole.transform.localRotation = Quaternion.identity;
                foreach (var t in whole.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Player;
                sway.Find(whole.transform);
            }
            whole.SetActive(on);
            arms?.Show(!on);
        }

        /// Player vehicles: bars, levers, throttle, fork, clocks and the rider's arms.
        public void Animate(in Controls c, float dt)
        {
            float ease = 1-Mathf.Exp(-dt*16), pace = Mathf.Abs(c.speed);
            gas = Mathf.Lerp(gas,c.throttle,1-Mathf.Exp(-dt*10));
            pullF = Mathf.Lerp(pullF,c.front,ease);
            pullC = Mathf.Lerp(pullC,Mathf.Max(c.clutch,auto ? 0 : c.reverse ? .8f : 0),ease);
            dive = Mathf.Lerp(dive,Mathf.Clamp(c.dive,-.02f,.055f),ease);
            Spin(c.speed,dt);
            // the bars barely move at speed; engine and road shake them a little
            float buzz = Mathf.Sin(Time.time*83)*Mathf.Lerp(.10f,.05f,Mathf.Clamp01(pace/8))+(Mathf.PerlinNoise(Time.time*9,3)-.5f)*Mathf.Clamp01(pace/12)*.5f;
            float lockTo = Mathf.Lerp(auto ? 30 : 26,auto ? 9 : 5.5f,Mathf.Clamp01(pace/11));
            if (whole && whole.activeSelf) lockTo = Mathf.Min(lockTo,9); // the seated rider's hands stay where they are
            if (steer) steer.localRotation = bars*Quaternion.AngleAxis(c.steer*lockTo+buzz,Rake(auto));
            if (throttle) throttle.localRotation = roll*Quaternion.AngleAxis(gas*34,Vector3.left);
            if (leverF) leverF.localRotation = restF*Quaternion.Euler(0,pullF*9.7f,0);
            if (leverC) leverC.localRotation = restC*Quaternion.Euler(0,-pullC*9.7f,0);
            if (fork) fork.localPosition = forkRest+Rake(false)*dive;
            shownSpeed = Mathf.Lerp(shownSpeed,pace*3.6f,1-Mathf.Exp(-dt*7));
            float top = auto ? 80 : 140;
            if (needle) needle.localRotation = dial*Quaternion.Euler(0,0,130-Mathf.Min(shownSpeed,top)*260/top);
            float kmh = pace*3.6f, gear = kmh<14 ? 14 : kmh<27 ? 27 : kmh<42 ? 42 : kmh<60 ? 60 : 105;
            float want = Mathf.Lerp(1.3f,8.2f,Mathf.Clamp01(kmh/gear))*Mathf.Lerp(.62f,1,gas)+gas*.8f;
            if (kmh<2) want = 1.35f+gas*2.6f;
            revs = Mathf.Lerp(revs,want,1-Mathf.Exp(-dt*6));
            if (rpm) rpm.localRotation = rpmDial*Quaternion.Euler(0,0,130-Mathf.Min(revs+Mathf.Sin(Time.time*31)*.03f,12)*260/12);
            bool braking = c.front+c.rear>.05f;
            if (brake && brake.gameObject.activeSelf!=braking) brake.gameObject.SetActive(braking);
            arms?.Follow(gas,pullF,pullC,dt);
            sway.Hear(c.speed,c.steer,braking);
        }
        /// Steering axis: a motorcycle's leans back 26 degrees, the auto's bars turn on a steep column.
        static Vector3 Rake(bool auto) => Quaternion.Euler(auto ? -12 : -26,0,0)*Vector3.up;

        void Spin(float speed, float dt)
        {
            spin = speed*dt*Mathf.Rad2Deg/(auto ? .2f : .305f);
            foreach (var wheel in wheels) wheel.Rotate(Vector3.right,spin);
        }

        /// Traffic.
        public void Animate(float speed, float turn, bool braking, float dt)
        {
            if (player) return;
            if (steer) steer.localRotation = bars*Quaternion.Euler(0,turn*9,0); // no more than the hands of a seated rider can hide
            if (brake && brake.gameObject.activeSelf!=braking) brake.gameObject.SetActive(braking);
            if (dt>0 && speed!=0) Spin(speed,dt);
            sway.Hear(speed,turn,braking);
        }
    }

    /// First-person arms. The hands follow the bars exactly, the right one also rolls with the throttle, and the forearms keep pointing at the elbows.
    internal sealed class ArmRig
    {
        sealed class Side
        {
            public Transform hand, fore;
            public SkinnedMeshRenderer skin;
            public Vector3 handP, foreP, elbow;      // rest pose in the space of the vehicle
            public Quaternion handQ, foreQ;
            public int reach = -1, pull = -1;
            public Vector3 grip, axis;
            public float shown;
        }
        readonly Side[] sides = { new(), new() };
        readonly Transform body, bars;
        readonly Matrix4x4 barsRest;

        public static ArmRig Load(string id, Transform root, Transform bars)
        {
            var prefab = Resources.Load<GameObject>("Riders/"+id+"_arms");
            return prefab && bars ? new ArmRig(prefab,root,bars) : null;
        }

        ArmRig(GameObject prefab, Transform root, Transform steer)
        {
            body = root;
            bars = steer;
            rig = Object.Instantiate(prefab,root,false).transform;
            rig.localRotation = Quaternion.Euler(0,180,0);
            barsRest = (root.worldToLocalMatrix*bars.localToWorldMatrix).inverse;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                int k = t.name.EndsWith("_R") ? 0 : t.name.EndsWith("_L") ? 1 : -1;
                if (k<0) continue;
                if (t.name.StartsWith("Hand_")) sides[k].hand = t;
                else if (t.name.StartsWith("Fore_")) sides[k].fore = t;
                if (t.TryGetComponent<SkinnedMeshRenderer>(out var skin))
                {
                    sides[k].skin = skin;
                    skin.updateWhenOffscreen = true;
                    for (int i=0; i<skin.sharedMesh.blendShapeCount; i++)
                    {
                        string name = skin.sharedMesh.GetBlendShapeName(i);
                        if (name.EndsWith("Reach")) sides[k].reach = i;
                        else if (name.EndsWith("Pull")) sides[k].pull = i;
                    }
                }
            }
            for (int k=0; k<2; k++)
            {
                var s = sides[k];
                if (!s.hand || !s.fore) continue;
                s.handP = root.InverseTransformPoint(s.hand.position);
                s.foreP = root.InverseTransformPoint(s.fore.position);
                s.handQ = Quaternion.Inverse(root.rotation)*s.hand.rotation;
                s.foreQ = Quaternion.Inverse(root.rotation)*s.fore.rotation;
                s.elbow = s.foreP+s.foreQ*Vector3.up*.29f; // bones point along their own Y
                Transform grip = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name==(k==0 ? "Grip_R" : "Grip_L")) grip = t;
                s.grip = grip ? root.InverseTransformPoint(grip.position) : s.handP;
            }
        }

        public void Show(bool on) { foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
        readonly Transform rig;

        public void Follow(float gas, float front, float clutch, float dt)
        {
            // how far the bars have moved since the rest pose, in the space of the vehicle
            var moved = body.worldToLocalMatrix*bars.localToWorldMatrix*barsRest;
            for (int k=0; k<2; k++)
            {
                var s = sides[k];
                if (!s.hand || !s.fore) continue;
                var twist = k==0 ? Quaternion.AngleAxis(-gas*15,Vector3.right) : Quaternion.identity;
                Vector3 wrist = moved.MultiplyPoint3x4(s.grip+twist*(s.handP-s.grip));
                Quaternion hand = moved.rotation*twist*s.handQ;
                // the elbow gives way a little, the rest is taken up by the wrist
                Vector3 elbow = s.elbow+(wrist-s.handP)*.45f;
                Quaternion fore = Quaternion.FromToRotation(s.elbow-s.foreP,elbow-wrist)*s.foreQ;
                s.fore.SetPositionAndRotation(body.TransformPoint(wrist),body.rotation*fore);
                s.hand.SetPositionAndRotation(body.TransformPoint(wrist),body.rotation*hand);
                float pull = k==0 ? front : clutch;
                s.shown = Mathf.MoveTowards(s.shown,pull>.02f ? 1 : 0,dt*7);
                if (s.reach>=0) s.skin.SetBlendShapeWeight(s.reach,Mathf.SmoothStep(0,100,s.shown)*(1-pull));
                if (s.pull>=0) s.skin.SetBlendShapeWeight(s.pull,pull*100*s.shown);
            }
        }
    }
}
