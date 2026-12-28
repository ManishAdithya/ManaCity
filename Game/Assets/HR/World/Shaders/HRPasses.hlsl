#ifndef HR_PASSES
#define HR_PASSES
#include "HRCommon.hlsl"
float3 _LightDirection;
#ifndef HR_CLIP
#define HR_CLIP(i)
#endif
#ifndef HR_OFFSET
#define HR_OFFSET(ws, i)
#endif
#ifndef HR_PLACE
#define HR_PLACE(i) i.pos.xyz
#define HR_PLACE_SHADOW(i) i.pos.xyz
#endif
struct SV { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; };
SV ShadowVert(HA i) { SV o; UNITY_SETUP_INSTANCE_ID(i); float3 ws = TransformObjectToWorld(HR_PLACE_SHADOW(i)); HR_OFFSET(ws, i); float3 n = TransformObjectToWorldNormal(i.n); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection))); o.uv = i.uv.xy; o.n = n; return o; }
SV DepthVert(HA i) { SV o; UNITY_SETUP_INSTANCE_ID(i); float3 ws = TransformObjectToWorld(HR_PLACE(i)); HR_OFFSET(ws, i); o.cs = TransformWorldToHClip(ws); o.uv = i.uv.xy; o.n = TransformObjectToWorldNormal(i.n); return o; }
half4 ZeroFrag(SV i) : SV_Target { HR_CLIP(i); return 0; }
half4 NormalFrag(SV i) : SV_Target { HR_CLIP(i); return half4(normalize(i.n), 0); }
#endif
