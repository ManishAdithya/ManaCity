#ifndef HR_COMMON
#define HR_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct HA { float4 pos : POSITION; float3 n : NORMAL; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct HV { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float4 uv : TEXCOORD2; float4 uv1 : TEXCOORD3; half4 col : TEXCOORD4; half fog : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

float _HRWet; TEXTURE2D(_HRPlanar); SAMPLER(sampler_HRPlanar); float _HRPlanarOn;

float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float vnoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
float fbm(float2 p) { return vnoise(p) * .5 + vnoise(p * 2.03 + 7.1) * .27 + vnoise(p * 4.1 + 3.7) * .15 + vnoise(p * 8.3) * .08; }
/// Anti-aliased box: 1 inside [a,b].
float band(float x, float a, float b) { float w = max(fwidth(x), 1e-4); return saturate((x - a) / w + .5) * saturate((b - x) / w + .5); }

HV HRVert(HA i)
{
    HV o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
    o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.uv1 = i.uv1; o.col = i.col; o.fog = ComputeFogFactor(o.cs.z); return o;
}

half3 HRNormal(half3 n, half3 ts, float3 t)
{
    float3 T = normalize(t - n * dot(t, n)); float3 B = cross(n, T); return normalize(ts.x * T + ts.y * B + ts.z * n);
}

half4 HRLit(HV i, half3 n, half3 albedo, half smooth, half occ, half metal, half3 emit)
{
    InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord = TransformWorldToShadowCoord(i.ws);
    d.fogCoord = i.fog; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.metallic = metal; s.smoothness = smooth; s.occlusion = occ; s.emission = emit; s.alpha = 1; s.normalTS = half3(0, 0, 1);
    half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.fog); return half4(c.rgb, 1);
}
#endif
