#ifndef HR_COMMON
#define HR_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct HA { float4 pos : POSITION; float3 n : NORMAL; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct HV { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float4 uv : TEXCOORD2; float4 uv1 : TEXCOORD3; half4 col : TEXCOORD4; half fog : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

float _HRWet, _HRRain, _HRDark; // puddles 0..1, falling rain 0..1, lamps and windows lit 0..1
/// Height of the ground, on a coarse grid over the whole map: where walls meet the earth, and how deep the haze is.
TEXTURE2D(_HRRelief); SAMPLER(sampler_HRRelief); float4 _HRReliefArea; // x0, z0, 1 / size x, 1 / size z
float HRGround(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_HRRelief, sampler_HRRelief, (xz - _HRReliefArea.xy) * _HRReliefArea.zw, 0).r; }

float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float vnoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
float fbm(float2 p) { return vnoise(p) * .5 + vnoise(p * 2.03 + 7.1) * .27 + vnoise(p * 4.1 + 3.7) * .15 + vnoise(p * 8.3) * .08; }
/// Rings that drops make on standing water: slope of the surface.
TEXTURE2D(_HREcho); SAMPLER(sampler_HREcho); TEXTURE2D_FLOAT(_HREchoDepth); SAMPLER(sampler_HREchoDepth); float4x4 _HREchoVP; float _HREchoOn;
bool HREchoAt(float3 p, out float2 uv, out float behind) { float4 c = mul(_HREchoVP, float4(p, 1)); uv = c.xy / max(c.w, .01) * .5 + .5; behind = c.w - LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_HREchoDepth, sampler_HREchoDepth, uv, 0).r, _ZBufferParams); return c.w > .05 && all(uv > 0) && all(uv < 1); }
// What a wet surface mirrors from the last picture: walks along the mirrored ray through its depth. a = how sure.
half4 HRMirror(float3 ws, float3 r, half rough, float jitter)
{
    if (r.y < -.02) return 0; float t = .12 + jitter * .25, before = 0, behind; bool hit = false; float2 uv;
    [loop] for (int k = 0; k < 18; k++) { if (!HREchoAt(ws + r * t, uv, behind)) return 0; if (behind > .02 * t && behind < .6 + t * .35) { hit = true; break; } before = t; t = t * 1.34 + .10; }
    if (!hit) return 0; float a = before, b = t;
    [loop] for (int j = 0; j < 4; j++) { float m = (a + b) * .5; HREchoAt(ws + r * m, uv, behind); if (behind > 0) b = m; else a = m; }
    HREchoAt(ws + r * b, uv, behind); float2 e = min(uv, 1 - uv); float sure = saturate(min(e.x * 9, e.y * 14)) * saturate(2.4 - b / 30); if (sure <= 0) return 0;
    half3 c = SAMPLE_TEXTURE2D_LOD(_HREcho, sampler_HREcho, uv, clamp(rough * 5.5 + b * .03, 0, 4.5)).rgb; return half4(min(c, 12), sure);
}
// Exchanges the sky in a wet surface for what really stands there.
half3 HRWetLook(half3 lit, HV i, float3 n, half sm, half wet)
{
    [branch] if (wet < .02 || _HREchoOn < .5) return lit; float3 v = GetWorldSpaceNormalizeViewDir(i.ws), r = reflect(-v, n); half rough = 1 - sm; half f = lerp(.04, sm, pow(1 - saturate(dot(n, v)), 4)) / (rough * rough * rough * rough + 1); half4 m = HRMirror(i.ws, r, rough, InterleavedGradientNoise(i.cs.xy, (int)(_Time.y * 60) & 63)); return max(0, lit + (m.rgb - GlossyEnvironmentReflection(r, rough, 1)) * f * m.a * wet);
}
float2 HRDrops(float2 p, float size) { float2 g = 0; for (int k = 0; k < 2; k++) { float2 q = p / size + k * 7.31, c = floor(q); float r = h21(c + k * 3.7), t = _Time.y * (1.1 + r * .7) + r * 9, n = floor(t), f = frac(t); float2 o = float2(h21(c + n * 1.7), h21(c + n * 2.9 + 5)) * .6 + .2, d = frac(q) - o; float l = length(d) + 1e-4, w = (l - f * .42) * 38; g += d / l * sin(w) * exp(-w * w * .10) * (1 - f) * step(l, .45) * step(h21(c + n * 5.3 + 2), .42); } return g; }
/// Anti-aliased box: 1 inside [a,b].
float band(float x, float a, float b) { float w = max(fwidth(x), 1e-4); return saturate((x - a) / w + .5) * saturate((b - x) / w + .5); }

HV HRVert(HA i)
{
    HV o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
    o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.uv1 = i.uv1; o.col = i.col; o.fog = ComputeFogFactor(o.cs.z); return o;
}

/// A direction that is never nothing. Across a thin wire the normals of its two sides cancel out; a plain normalize then
/// gives a broken pixel, and the glow makes a white flash of it.
float3 HRUnit(float3 v) { float l = dot(v, v); return l > 1e-8 ? v * rsqrt(l) : float3(0, 1, 0); }

half3 HRNormal(half3 n, half3 ts, float3 t)
{
    float3 T = HRUnit(t - n * dot(t, n)); float3 B = cross(n, T); return HRUnit(ts.x * T + ts.y * B + ts.z * n);
}

/// The rider's dipped beam. A plain spot light burns the asphalt before the wheel and leaves the road beyond dark, so its shape is drawn here:
/// a flat upper edge that rises to the left, a wide near field, and a long reach along the lane.
float4 _HRBeamAt, _HRBeamTo; // lamp and strength, direction
half3 HRBeam(float3 ws, half3 n)
{
    float3 q = ws - _HRBeamAt.xyz, f = _HRBeamTo.xyz; float z = dot(q, f); [branch] if (_HRBeamAt.w <= 0 || z < .5 || z > 62) return 0;
    float3 r = normalize(float3(f.z, 0, -f.x)); float u = dot(q, r) / z, v = -dot(q, cross(f, r)) / z;
    float cut = lerp(.035, 1, smoothstep(-.012, .030, v + saturate(-u) * .16)), wide = exp(-u * u * 11) + .22 * exp(-u * u * 1.6);
    return half3(1, .90, .74) * (_HRBeamAt.w * cut * wide * smoothstep(.8, 5, z) * smoothstep(62, 26, z) / (1 + z * z / 230) * lerp(.45, 1, saturate(dot(n, -normalize(q)))));
}

half4 HRLit(HV i, half3 n, half3 albedo, half smooth, half occ, half metal, half3 emit)
{
    InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord = TransformWorldToShadowCoord(i.ws);
    d.fogCoord = i.fog; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.metallic = metal; s.smoothness = smooth; s.occlusion = occ; s.emission = emit; s.alpha = 1; s.normalTS = half3(0, 0, 1);
    half4 c = UniversalFragmentPBR(d, s); c.rgb += albedo * (1 - metal) * occ * HRBeam(i.ws, n); c.rgb = MixFog(c.rgb, i.fog); if (AnyIsNaN(c.rgb) || AnyIsInf(c.rgb)) c.rgb = albedo * .3; return half4(min(c.rgb, 64), 1);
}
#endif
