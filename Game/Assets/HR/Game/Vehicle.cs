using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    internal class Vehicle
    {
        public readonly Transform root, eye;
        public readonly Vector3 half;
        readonly Transform steer, needle, brake;
        readonly List<Transform> wheels = new();
        readonly Quaternion bars, dial;
        public readonly List<Renderer> glass = new();
        static readonly Vector3[] sizes = { new(1.42f,1.8f,2.7f), new(.68f,1.2f,1.85f),
            new(.74f,1.2f,2.1f), new(1.7f,1.5f,3.8f), new(1.78f,1.45f,4.5f), new(1.9f,1.8f,4.6f),
            new(2.5f,3.2f,10.5f), new(2.45f,3.1f,7.5f) };
        public Vehicle(Transform parent, int type, bool player)
        {
            half = sizes[type]*.5f;
            string id = player ? (type == 0 ? VehicleIds.PlayerAuto : VehicleIds.PlayerBike) : VehicleIds.Traffic[type];
            var prefab = VehicleIds.Load(!player && type==0 && dressed%3==1 ? "auto_cng" : id);
            if (prefab) { root = Object.Instantiate(prefab,parent,false).transform; root.localRotation = Quaternion.identity; Dress(id,player); }
            else
            {
                root = new GameObject(id).transform;
                root.SetParent(parent,false);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.GetComponent<Collider>().enabled = false;
                cube.transform.SetParent(root,false);
                cube.transform.localScale = new Vector3(half.x*2,player ? .68f : half.y*1.7f,half.z*2);
                cube.transform.localPosition = Vector3.up*(player ? .5f : half.y);
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = player ? Layers.Player : Layers.Traffic;
                switch (t.name)
                {
                    case "Eye": eye = t; break;
                    case "Steer": steer = t; bars = t.localRotation; break;
                    case "Needle_Speed": needle = t; dial = t.localRotation; break;
                    case "Light_Brake": brake = t; break;
                    case "Mirror_L": case "Mirror_R":
                        if (t.TryGetComponent<Renderer>(out var r)) glass.Add(r);
                        break;
                    default: if (t.name.StartsWith("Wheel_")) wheels.Add(t); break;
                }
            }
        }

        static Material[] paints;
        static int dressed;
        /// Gives each traffic vehicle its own paint and a posed rider; the player gets first-person arms.
        void Dress(string id, bool player)
        {
            int n = dressed++;
            if (!player)
            {
                paints ??= Resources.LoadAll<Material>("Paints");
                if (paints.Length>0) foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials; bool hit = false;
                    for (int i=0; i<mats.Length; i++) if (mats[i] && mats[i].name=="paint") { mats[i] = paints[(n*7+n/3)%paints.Length]; hit = true; }
                    if (hit) r.sharedMaterials = mats;
                }
            }
            var prefab = player ? Resources.Load<GameObject>("Riders/"+id+"_arms") : null;
            for (int k=4; !player && k>0 && !prefab; k--) prefab = Resources.Load<GameObject>("Riders/"+id+"_"+(n*5+n/4)%k);
            if (!prefab) return; // imported models carry a half turn on their root; clear it so +Z is forward
            var body = Object.Instantiate(prefab,root,false).transform;
            body.localRotation = Quaternion.identity;
            if (player) foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name=="Steer") { body.SetParent(t,true); break; }
        }

        /// Player vehicles: full cockpit animation.
        public void Animate(in Controls c, float dt)
        {
            Animate(c.speed,c.steer,c.front+c.rear>.05f,dt);
        }

        /// Traffic.
        public void Animate(float speed, float turn, bool braking, float dt)
        {
            if (steer) steer.localRotation = bars*Quaternion.Euler(0,turn*26,0);
            if (needle) needle.localRotation = dial*Quaternion.Euler(0,0,130-Mathf.Min(speed*3.6f,120)*260/120);
            if (brake && brake.gameObject.activeSelf != braking) brake.gameObject.SetActive(braking);
            foreach (var wheel in wheels) wheel.Rotate(Vector3.right,speed*dt*190);
        }
    }
}
