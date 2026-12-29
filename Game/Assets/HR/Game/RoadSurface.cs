using HR.Core;
using UnityEngine;

namespace HR.Game
{
    // Physics owns the parent. Everything attached here, including the contact patch,
    // passenger and lights, moves together on the interpolated road surface.
    internal sealed class RoadSurface
    {
        public const int DeckTraffic = 13; // rendering only, the box remains on Layers.Traffic
        public readonly Transform art;
        readonly float wheelbase;
        readonly Renderer[] renderers;
        Quaternion bank;
        bool upper, ready;

        public RoadSurface(Transform parent,int type,bool player,out Vehicle model)
        {
            art = new GameObject("On road").transform;
            art.SetParent(parent,false);
            model = new Vehicle(art,type,player);
            wheelbase = model.half.z*1.28f;
            if (!player) renderers = art.GetComponentsInChildren<Renderer>(true);
        }

        public void Draw(Vector3 p,Quaternion yaw,float dt,bool snap=false)
        {
            bool deck = p.y>Relief.Storey*.5f;
            if (renderers!=null && upper!=deck)
                foreach (var r in renderers) r.gameObject.layer = deck ? DeckTraffic : Layers.Traffic;
            upper = deck;
            var tilt = Relief.Tilt(p,yaw,wheelbase)*Quaternion.Inverse(yaw);
            // Filter the normal alone. Heading, lean and handlebar motion have no added lag.
            bank = !ready || snap ? tilt : Quaternion.Slerp(bank,tilt,1-Mathf.Exp(-dt*15));
            ready = true;
            // each axle climbs a speed breaker on its own; the middle of the vehicle rises by half of both
            Vector3 axle = yaw*Vector3.forward*(wheelbase*.5f), at = Relief.Lift(p);
            at.y += (Relief.Bump(p+axle)+Relief.Bump(p-axle))*.5f;
            art.SetPositionAndRotation(at,bank*yaw);
        }

        public static float Squared(Vector3 a,Vector3 b)
        {
            float x = a.x-b.x, z = a.z-b.z;
            return x*x+z*z;
        }

        // Two boxes on opposite sides of a ramp seam can still touch. The ground
        // box must be beyond the end, not on the road passing underneath.
        public static bool Connected(Vector3 a,Vector3 b)
        {
            if (Mathf.Abs(a.y-b.y)<1) return true;
            Vector3 top = a.y>b.y ? a : b, foot = a.y>b.y ? b : a;
            if (Squared(a,b)>50*50) return false;
            float reach = Mathf.Sqrt(Squared(a,b))+3;
            foreach (var run in Relief.Decks)
            {
                var e = run.edge;
                if (End(e,e.line[0],true) || End(e,e.line[^1],false)) return true;
            }
            return false;

            bool End(RoadEdge e,Vector3 end,bool start)
            {
                if (Squared(top,end)>reach*reach || Squared(foot,end)>reach*reach) return false;
                Vector3 d = RoadMath.DirectionFrom(e,start);
                return Vector3.Dot(foot-end,d)<2 && Vector3.Dot(top-end,d)>-2 &&
                    Mathf.Abs(Vector3.Dot(top-end,RoadMath.Right(d)))<e.width*.5f+3;
            }
        }

        public static bool AtJoint(Vector3 p,float radius)
        {
            if (!Relief.Rough(p.x,p.z)) return false;
            foreach (var r in Relief.Decks)
                if (Squared(p,r.line[0])<radius*radius || Squared(p,r.line[^1])<radius*radius) return true;
            return false;
        }
    }
}
