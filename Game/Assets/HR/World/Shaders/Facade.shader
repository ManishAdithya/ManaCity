Shader "HR/Facade"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 [NoScaleOffset]_Second("Worn plaster",2D)="white"{} [NoScaleOffset]_Stone("Stone",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_Stone);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; float _Tile, _Bump; CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex HRVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            // uv: metres along, metres up, bays, floors. uv1: seed, style, wall length, wall height (style < 0: blank wall)
            half4 frag(HV i) : SV_Target
            {
                float2 q = i.uv.xy; float2 uv = q * _Tile + i.uv1.x * 7; half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb; half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump); float3 N = normalize(i.n);
                float seed = i.uv1.x, style = i.uv1.y, H = i.uv1.w, fh = H / max(1, i.uv.w), bw = i.uv1.z / max(1, i.uv.z); float n1 = fbm(q * .35 + seed * 31), n2 = vnoise(q * float2(3.1, .16) + seed * 13), n3 = fbm(q * 2.2 + seed);
                a = lerp(a, 1, .45) * i.col.rgb; float2 cell = float2(floor(q.x / bw), floor(q.y / fh)); float2 l = float2(frac(q.x / bw) * bw, frac(q.y / fh) * fh); float r = h21(cell + seed * 57), r2 = h21(cell * 1.7 + seed * 91);
                if (H > 20) { float k = fmod(floor(cell.x / 2) + floor(seed * 9), 3); a = lerp(a, a * half3(.80, .52, .40), step(k, .5)); a = lerp(a, a * 1.12, step(1.5, k)); }
                if (style > .5) a *= lerp(1, half3(.72, .66, .6), band(l.y, 0, .28) * step(1.5, style)); // floor band
                a *= lerp(1, .5, smoothstep(.42, .85, n2) * saturate((q.y / H - .35) * 1.3) * .8 + smoothstep(H - .1, H - 1.4, q.y) * 0); a *= lerp(.5, 1, saturate(q.y * .7 + n3 - .1)); a *= lerp(.82, 1.08, n1);
                // patches where the paint has gone, rain streaks under the parapet, a stone plinth on some fronts
                float worn = smoothstep(.58, .74, fbm(q * .55 + seed * 77) + smoothstep(1.6, 0, q.y) * .14 + smoothstep(H - 1.2, H, q.y) * .08) * step(.35, frac(seed * 5.3)); half3 w2 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, q * .33).rgb; a = lerp(a, w2 * lerp(half3(.95, .92, .88), i.col.rgb, .35) * .9, worn * .8);
                float plinth = step(q.y, .55) * step(.55, frac(seed * 9.1)); a = lerp(a, SAMPLE_TEXTURE2D(_Stone, sampler_Albedo, q * .8).rgb * .7, plinth);
                half sm = lerp((1 - m.g) * .5, .55, plinth); half occ = m.r; half3 emit = 0; float metal = 0;
                if (style >= 0 && i.uv.z > .5)
                {
                    float ww = min(bw * .56, lerp(1.1, 1.75, frac(seed * 7.7))), x0 = (bw - ww) * .5, y0 = .92, y1 = min(fh - .55, 2.22); if (style > 2.5) { ww = bw * .86; x0 = bw * .07; y0 = .5; y1 = fh - .3; }
                    bool door = r > .86 && style < 2.5; if (door) y0 = .12; float2 w = float2(l.x - x0, l.y - y0); float hh = y1 - y0; float inside = band(l.x, x0, x0 + ww) * band(l.y, y0, y1), surround = band(l.x, x0 - .09, x0 + ww + .09) * band(l.y, y0 - .1, y1 + .09) - inside;
                    a = lerp(a, a * 1.35 + .05, saturate(surround) * .6); a = lerp(a, a * lerp(.45, 1, saturate((y0 - l.y) * 1.1 + n2 * .5)), band(l.x, x0, x0 + ww) * step(l.y, y0 - .1));
                    // the opening is a real recess: trace the eye ray to the sill, the jambs and the pane 17 cm in
                    float3 V = normalize(_WorldSpaceCameraPos - i.ws), S = GetMainLight().direction, X = float3(-N.z, 0, N.x); float2 v = float2(dot(V, X), V.y) / max(.12, dot(V, N)), sn = float2(dot(S, X), S.y) / max(.05, dot(S, N)); const float D = .17; float2 p = w - v * D, box = float2(ww, hh); float2 past = max(-p, p - box); bool jamb = max(past.x, past.y) > 0 && style < 2.5; float2 full = abs(v) + 1e-4, room2 = v > 0 ? w / full : (box - w) / full; float dt = min(min(room2.x, room2.y), D); float2 hit = w - v * dt; float2 toSun = hit + sn * (jamb ? dt : D); bool shade = dot(S, N) < .02 || toSun.x < 0 || toSun.y < 0 || toSun.x > ww || toSun.y > hh; if (style > 2.5) { p = w; shade = false; }
                    float panes = style > 2.5 ? 3 : 2; float px = frac(p.x / ww * panes) * ww / panes; float frame = saturate(1 - band(p.x, .055, ww - .055) * band(p.y, .055, hh - .055) + band(px, -.012, .04) + band(p.y, hh * .7, hh * .7 + .045) * step(style, 2.5));
                    float2 gp = w - v * .035; float grille = style < 2.5 && r2 < .7 && !door ? max(band(frac(gp.y / .14) * .14, 0, .013), band(frac(gp.x / .3) * .3, 0, .014)) * step(0, gp.x) * step(gp.x, ww) * step(0, gp.y) * step(gp.y, hh) : 0; float2 rp = w - v * .5; half3 cloth = lerp(half3(.34, .25, .17), half3(.12, .20, .24), r2) * lerp(.5, 1.1, vnoise(float2(rp.x * 13 + r * 40, 1))); float drawn = step(.40, r) * smoothstep(.10, .16, abs(frac(rp.x / ww + r2) - .5)); half3 room = lerp(half3(.016, .018, .021), cloth * .5, drawn);
                    half3 fc = r2 > .5 ? half3(.46, .46, .44) : r2 > .25 ? half3(.17, .095, .05) : half3(.12, .20, .18); half3 g = room; if (door) { float2 dp = abs(frac(float2(p.x / ww * 2, p.y / hh * 3)) - .5); g = fc * lerp(.55, .9, step(max(dp.x, dp.y), .36)); }
                    g = lerp(g, fc, saturate(frame) * (door ? .4 : 1)); half3 reveal = a * 1.1 * (hit.y < .004 ? 1.15 : 1); g = jamb ? reveal : g; g = lerp(g, half3(.075, .07, .065), grille); a = lerp(a, g, inside); float lit = step(.90, r) * step(style, 2.5) * (door ? 0 : 1); float glassy = jamb || door ? 0 : 1 - saturate(frame + grille); sm = lerp(sm, lerp(.3, .93, glassy), inside); occ = lerp(occ, jamb ? lerp(.85, .5, dt / D) : .55, inside); ts = lerp(ts, half3(0, 0, 1), inside);
                    if (shade && inside > .5) i.ws += 0; a *= lerp(1, .42, inside * (shade ? 1 : 0) * (dot(S, N) > 0 ? 1 : 0)); emit = inside * lit * glassy * lerp(half3(.95, .62, .28), cloth * 2.2, drawn) * .8;
                    if (inside > .5 && !door && !jamb) ts.xy += (h21(cell + floor(p.x / ww * panes)) - .5) * .03;
                }
                return HRLit(i, HRNormal(N, ts, float3(N.z, 0, -N.x)), a, sm, occ, metal, emit);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ZeroFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment ZeroFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment NormalFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
    }
}
