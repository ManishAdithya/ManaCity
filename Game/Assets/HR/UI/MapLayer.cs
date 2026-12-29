using System.Collections.Generic;
using System.Threading.Tasks;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class MapLayer : MaskableGraphic
    {
        Mesh mesh;
        public void Put(MapSheet s)
        {
            if (!mesh) { mesh = new Mesh { name="Map" }; mesh.MarkDynamic(); }
            mesh.Clear();
            mesh.SetVertices(s.v); mesh.SetColors(s.c); mesh.SetUVs(0,s.at); mesh.SetUVs(1,s.size); mesh.SetTriangles(s.t,0);
            canvasRenderer.SetMesh(mesh);
        }
        protected override void UpdateGeometry() { if (mesh) canvasRenderer.SetMesh(mesh); }
        protected override void OnDestroy() { if (mesh) Destroy(mesh); base.OnDestroy(); }
    }
}
