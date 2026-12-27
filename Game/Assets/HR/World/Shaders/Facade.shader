Shader "HR/Facade"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask);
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
                half sm = (1 - m.g) * .5; half occ = m.r; half3 emit = 0; float metal = 0;
                if (style >= 0 && i.uv.z > .5)
                {
                    float ww = min(bw * .56, lerp(1.1, 1.75, frac(seed * 7.7))), x0 = (bw - ww) * .5, y0 = .92, y1 = min(fh - .55, 2.22); if (style > 2.5) { ww = bw * .86; x0 = bw * .07; y0 = .5; y1 = fh - .3; }
                    bool door = r > .86 && style < 2.5; if (door) y0 = .12; float2 w = float2(l.x - x0, l.y - y0); float hh = y1 - y0; float inside = band(l.x, x0, x0 + ww) * band(l.y, y0, y1), surround = band(l.x, x0 - .09, x0 + ww + .09) * band(l.y, y0 - .1, y1 + .09) - inside;
                    a = lerp(a, a * 1.35 + .05, saturate(surround) * .6); a = lerp(a, a * lerp(.45, 1, saturate((y0 - l.y) * 1.1 + n2 * .5)), band(l.x, x0, x0 + ww) * step(l.y, y0 - .1));
                    float panes = style > 2.5 ? 3 : 2; float px = frac(w.x / ww * panes) * ww / panes; float frame = saturate(1 - band(w.x, .05, ww - .05) * band(w.y, .05, hh - .05) + band(px, -.01, .035) + band(w.y, hh * .7, hh * .7 + .04) * step(style, 2.5));
                    float grille = step(style, 2.5) * step(r2, .7) * max(band(frac(w.y / .14) * .14, 0, .013), band(frac(w.x / .3) * .3, 0, .014)); half3 cloth = lerp(half3(.32, .26, .2), half3(.12, .2, .25), r2) * lerp(.55, 1, vnoise(float2(w.x * 14 + r * 40, 1))); half3 room = lerp(half3(.018, .02, .023), cloth * .4, step(.45, r) * smoothstep(.1, .14, abs(frac(w.x / ww + r2) - .5)));
                    float deep = saturate((y1 - l.y) * 2.4) * saturate((l.x - x0) * 6 + .3); half3 g = room * lerp(.3, 1, deep); half3 fc = r2 > .5 ? half3(.5, .5, .48) : half3(.16, .09, .05); if (door) g = fc * .8;
                    g = lerp(g, fc * lerp(.5, 1, deep), saturate(frame)); g = lerp(g, half3(.1, .1, .1), grille); a = lerp(a, g, inside); sm = lerp(sm, door ? .3 : .9, inside * (1 - saturate(frame + grille))); occ = lerp(occ, .6 + .4 * deep, inside); ts = lerp(ts, half3(0, 0, 1), inside); emit = inside * step(.93, r) * half3(.5, .36, .18) * .35 * (1 - frame);
                    if (inside > .5 && !door) ts.xy += (h21(cell + floor(w.x / ww * panes)) - .5) * .03;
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
