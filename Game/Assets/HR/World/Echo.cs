using HR.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace HR.World
{
    /// Keeps a half-size copy of the finished picture for the next frame, so wet roads can mirror the lamps, signs and vehicles that are in view.
    public sealed class Echo : ScriptableRendererFeature
    {
        sealed class Pass : ScriptableRenderPass
        {
            RTHandle last, deep; Matrix4x4 before; int seen = -9; static readonly int Tex = Shader.PropertyToID("_HREcho"), Deep = Shader.PropertyToID("_HREchoDepth"), VP = Shader.PropertyToID("_HREchoVP"), On = Shader.PropertyToID("_HREchoOn"); sealed class Data { public TextureHandle to; }
            public Pass Need() { ConfigureInput(ScriptableRenderPassInput.Depth); return this; }
            public void Drop() { last?.Release(); deep?.Release(); last = deep = null; Shader.SetGlobalFloat(On, 0); }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
            {
                var cam = frame.Get<UniversalCameraData>(); var res = frame.Get<UniversalResourceData>(); if (cam.cameraType != CameraType.Game || cam.camera != Hub.Camera) return;
                if (Hub.Wetness <= .001f && Hub.Rain <= 0 || Off) { Shader.SetGlobalFloat(On, 0); return; }
                var d = cam.cameraTargetDescriptor; d.width = Mathf.Max(8, d.width / 2); d.height = Mathf.Max(8, d.height / 2); d.msaaSamples = 1; d.depthStencilFormat = GraphicsFormat.None; d.graphicsFormat = GraphicsFormat.B10G11R11_UFloatPack32; d.useMipMap = true; d.autoGenerateMips = false; d.mipCount = 6;
                RenderingUtils.ReAllocateHandleIfNeeded(ref last, d, FilterMode.Trilinear, TextureWrapMode.Clamp, name: "_HREcho"); d.graphicsFormat = GraphicsFormat.R32_SFloat; d.useMipMap = false; d.mipCount = 1; RenderingUtils.ReAllocateHandleIfNeeded(ref deep, d, FilterMode.Point, TextureWrapMode.Clamp, name: "_HREchoDepth");
                var now = cam.camera.nonJitteredProjectionMatrix * cam.camera.worldToCameraMatrix; Shader.SetGlobalTexture(Tex, last); Shader.SetGlobalTexture(Deep, deep); Shader.SetGlobalMatrix(VP, before); Shader.SetGlobalFloat(On, Time.frameCount - seen <= 2 ? 1 : 0); before = now; seen = Time.frameCount;
                var to = g.ImportTexture(last); g.AddBlitPass(res.activeColorTexture, to, Vector2.one, Vector2.zero, passName: "Echo"); if (res.cameraDepthTexture.IsValid()) g.AddBlitPass(res.cameraDepthTexture, g.ImportTexture(deep), Vector2.one, Vector2.zero, filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest, passName: "Echo depth");
                using var b = g.AddUnsafePass<Data>("Echo mips", out var data); data.to = to; b.UseTexture(to, AccessFlags.ReadWrite); b.AllowPassCulling(false); b.SetRenderFunc((Data x, UnsafeGraphContext c) => c.cmd.GenerateMips(x.to));
            }
        }
        static readonly bool Off = Hub.Off("echo"); Pass pass;
        public override void Create() => pass = new Pass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }.Need();
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d) => r.EnqueuePass(pass);
        protected override void Dispose(bool all) => pass?.Drop();
    }
}
