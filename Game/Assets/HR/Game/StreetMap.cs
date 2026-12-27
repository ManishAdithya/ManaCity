using System.Collections.Generic;
using HR.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HR.Game
{
    public sealed class StreetMap : MaskableGraphic
    {
        public bool overview;
        readonly HashSet<RoadEdge> nearby = new();
        static readonly Color32 Major = new(121,141,151,255), Minor = new(68,85,97,255);
        Vector3 centre, right, forward;
        public static Vector2 Pin(Vector3 p) => new(p.x*.057f,(p.z-600)*.057f);
        Vector2 Project(Vector3 p)
        {
            if (overview) return Pin(p);
            Vector3 v = p-centre;
            return new Vector2(Vector3.Dot(v,right),Vector3.Dot(v,forward))*.6f;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var map = Streets.Map;
            if (!map || !Hub.Player) return;
            centre = Hub.Player.position;
            forward = Hub.Player.forward;
            right = Hub.Player.right;
            if (overview)
            {
                foreach (var e in map.world.edges) if (e.Major) Road(vh,e);
                return;
            }
            map.Nearby(centre,320,nearby);
            foreach (var e in nearby) Road(vh,e);
            var path = Ride.Main.nav.points;
            for (int i=1; i<path.Count; i++) Line(vh,Project(path[i-1]),Project(path[i]),5,Hud.Gold);
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(-9,-9),Color.white,Vector2.zero);
            vh.AddVert(new Vector3(0,14),Color.white,Vector2.zero);
            vh.AddVert(new Vector3(9,-9),Color.white,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
        }

        void Road(VertexHelper vh,RoadEdge e)
        {
            float width = overview ? 1.3f : Mathf.Max(1.5f,e.width*.58f);
            for (int k=1; k<e.line.Length; k++)
                Line(vh,Project(e.line[k-1]),Project(e.line[k]),width,e.Major ? Major : Minor);
        }

        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color32 tint)
        {
            if (vh.currentVertCount>=64000) return;
            var bounds = rectTransform.rect;
            if (Mathf.Min(a.x,b.x)>bounds.xMax || Mathf.Max(a.x,b.x)<bounds.xMin ||
                Mathf.Min(a.y,b.y)>bounds.yMax || Mathf.Max(a.y,b.y)<bounds.yMin) return;
            Vector2 normal = Vector2.Perpendicular(b-a).normalized*width*.5f;
            int i = vh.currentVertCount;
            vh.AddVert(a-normal,tint,Vector2.zero);
            vh.AddVert(a+normal,tint,Vector2.zero);
            vh.AddVert(b+normal,tint,Vector2.zero);
            vh.AddVert(b-normal,tint,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }
    }
}
