Shader "HR/Road"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Second("Patch albedo",2D)="white"{} [NoScaleOffset]_Damage("Broken surface",2D)="white"{} [NoScaleOffset]_DamageN("Broken normal",2D)="bump"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_Damage); TEXTURE2D(_DamageN);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST, _Second_ST; float _Tile, _Bump; CBUFFER_END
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
            // uv: metres across from the left edge, metres along, width, length. uv1: lanes, one-way, crossing at start, crossing at end. col.r major, col.g has markings
            half4 frag(HV i) : SV_Target
            {
                float2 p = i.ws.xz; float dist = length(i.ws - _WorldSpaceCameraPos), close = saturate(1.4 - dist / 45); float2 uv = p * _Tile; float2 uv2 = float2(uv.y, -uv.x) * .37 + .31; float big = fbm(p * .07), mid = fbm(p * .45 + 11), fine = vnoise(p * 5);
                half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 a2 = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv2).rgb; a = lerp(a, a2, .4); half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb;
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump);
                float across = i.uv.x, along = i.uv.y, W = i.uv.z, L = i.uv.w, lanes = max(1, i.uv1.x), lw = W / lanes, fromEdge = min(across, W - across), marked = step(.5, i.col.g), edge = marked > .5 ? fromEdge : 9;
                a *= lerp(.95, 1.45, big + .12); float rough = lerp(.70, .93, m.g);
                // worn, crazed stretches from a photographed broken road
                float bad = smoothstep(.50, .66, fbm(p * .11 + 60) + smoothstep(1.5, .1, edge) * .10); half3 dm = SAMPLE_TEXTURE2D(_Damage, sampler_Albedo, p * .21).rgb; a = lerp(a, dm * .82, bad * .9); ts = normalize(lerp(ts, UnpackNormalScale(SAMPLE_TEXTURE2D(_DamageN, sampler_Albedo, p * .21), 1.25), bad));
                // cut and refilled trenches: straight sides, darker newer asphalt, a bead of tar round them
                float2 cs = marked > .5 ? float2(across, along + h21(floor(i.uv1.xy + W)) * 40) : p; float2 cell = floor(cs / float2(5.3, 11)), f = cs - cell * float2(5.3, 11); float h0 = h21(cell + 3.1), h1 = h21(cell + 8.7); float2 lo = float2(.5 + h1 * 1.5, .8 + h0 * 4), hi = lo + (h0 > .5 ? float2(.55 + h1 * .5, 5.5) : float2(1.3 + h1 * 1.6, 1.4 + h1 * 2.5)); float2 wob = (float2(vnoise(cs * 3), vnoise(cs * 3 + 9)) - .5) * .10; float2 q = f + wob;
                float hasPatch = step(h21(cell + 1.7), .26), inP = band(q.x, lo.x, hi.x) * band(q.y, lo.y, hi.y) * hasPatch, rim = (band(q.x, lo.x - .05, hi.x + .05) * band(q.y, lo.y - .05, hi.y + .05) - inP * hasPatch) * hasPatch; a = lerp(a, SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.6).rgb * lerp(.30, .52, h1), inP * .85); a = lerp(a, half3(.018, .018, .02), saturate(rim) * .8); rough = lerp(rough, .55, saturate(rim));
                // hairline cracks, sealed here and there with tar
                float2 cw = p + (float2(vnoise(p * 1.7), vnoise(p * 1.7 + 31)) - .5) * .7; float ck = abs(vnoise(cw * .62) - .5), ck2 = abs(vnoise(cw * 1.9 + 17) - .5); float gaps = smoothstep(.42, .60, vnoise(p * .55 + 51)); float crack = smoothstep(.010, .002, ck) * smoothstep(.50, .60, big) * gaps + smoothstep(.018, .004, ck2) * bad * .35 * gaps; crack *= close; a *= 1 - saturate(crack) * .55; float tar = smoothstep(.014, .008, abs(vnoise(cw * .31 + 77) - .5)) * smoothstep(.62, .68, mid) * smoothstep(.5, .58, vnoise(p * .17 + 7)); a = lerp(a, half3(.022, .022, .024), tar * .75); rough = lerp(rough, .45, tar * .8);
                float track = 0, line_ = 0, yellow = 0;
                if (marked > .5)
                {
                    float c = frac(across / lw); track = exp(-pow((abs(c - .5) - .24) * 9, 2)); a *= lerp(1, .80, track); rough *= lerp(1, .88, track); a *= lerp(1, .74, exp(-pow((c - .5) * 6, 2)) * smoothstep(.35, .7, mid)); // tyre polish, oil down the middle
                    float dash = band(frac(along / 9) * 9, 0, 3), k = round(across / lw), on = step(.5, k) * step(k, lanes - .5); float dk = across - k * lw;
                    float centre = (1 - i.uv1.y) * step(abs(k - lanes * .5), .1);
                    line_ += on * (1 - centre) * dash * band(dk, -.06, .06) * i.col.r; line_ += on * centre * lerp(dash * band(dk, -.05, .05), band(abs(dk), .07, .17), i.col.r);
                    float side = band(fromEdge, .28, .40) * i.col.r; line_ += side; yellow = side * step(W * .5, across) * i.uv1.y;
                    float z0 = along, z1 = L - along;
                    for (int e = 0; e < 2; e++) { float z = e ? z1 : z0, has = e ? i.uv1.w : i.uv1.z; if (has > .5 && z < 8) { float keep = 1 - band(z, -1, 6.4); line_ *= keep; float near = e ? (i.uv1.y > .5 ? 1 : step(across, W * .5)) : (i.uv1.y > .5 ? 0 : step(W * .5, across)); line_ += band(z, 1.2, 4.2) * band(frac(across / 1.1) * 1.1, 0, .55) + band(z, 5.3, 5.75) * near; } }
                    float worn = smoothstep(.30, .56, fbm(p * 1.7 + 3) * .62 + fine * .30 + (1 - track) * .20 - bad * .16 + m.g * .06); half3 paint = lerp(half3(.60, .59, .55), half3(.62, .39, .06), yellow) * lerp(.72, 1, mid); a = lerp(a, paint, saturate(line_) * worn * .92); rough = lerp(rough, .62, saturate(line_) * worn);
                    // manhole covers near the kerb lane
                    float mk = floor(along / 37), mz = along - mk * 37 - 9 - h21(float2(mk, W)) * 18, mx = across - W * .5 - lw * .5 * (h21(float2(mk, L)) > .5 ? 1 : -1); float mr = length(float2(mx, mz)); if (mr < .55 && h21(float2(mk, W + L)) > .45) { float ringy = band(mr, .30, .335) + band(mr, .40, .52) * .3, plate = step(mr, .40); half3 iron = half3(.055, .048, .042) * lerp(.7, 1.4, step(.5, frac(mx * 14)) * step(.5, frac(mz * 14))); a = lerp(lerp(a, half3(.20, .19, .18), step(mr, .52)), iron, plate); a *= 1 - ringy * .6; rough = lerp(rough, .5, plate); }
                }
                // reddish dust, grit and leaf litter gather along the edges
                float grit = smoothstep(1.35, .05, edge + (mid - .5) * 1.3) * marked + smoothstep(.62, .8, mid) * .22; a = lerp(a, half3(.225, .165, .115) * lerp(.7, 1.2, fine) * (.6 + a.g * 2.2), saturate(grit) * .72); rough = lerp(rough, .95, saturate(grit)); ts.xy *= lerp(1, 1.5, saturate(grit));
                // water stays only where the road dips: a few low stretches, the kerb channel, broken patches
                float low = smoothstep(.60, .72, vnoise(p * .031 + 5) * .7 + vnoise(p * .083 + 19) * .3); float level = fbm(p * float2(.23, .19) + 21) * .8 + vnoise(p * 1.3) * .09 + low * .10 + bad * .035 + track * .02 + smoothstep(1.1, 0, edge) * .07 - inP * .05;
                float puddle = smoothstep(.695 - _HRWet * .06, .715 - _HRWet * .06, level) * step(.02, _HRWet); float damp = saturate(smoothstep(.56 - _HRWet * .05, .70 - _HRWet * .05, level) * (.35 + low * .65)) * saturate(_HRWet * 1.8);
                a *= lerp(1, .52, max(damp, puddle)); half sm = 1 - rough; sm = lerp(sm, .60, damp * .85); a = lerp(a, a * .5 + half3(.018, .014, .010), puddle); sm = lerp(sm, .97, puddle); ts = normalize(lerp(ts, half3((vnoise(p * 9 + _Time.y * .4) - .5) * .012, 0, 1), puddle * .97));
                float3 N = HRNormal(normalize(i.n), ts, float3(1, 0, 0)); half4 c = HRLit(i, N, a, sm * lerp(1, .5, _HRPlanarOn * puddle), lerp(1, m.r, .7) * (1 - crack * .3), 0, 0);
                if (_HRPlanarOn > .5)
                {
                    float2 s = GetNormalizedScreenSpaceUV(i.cs); s += N.xz * lerp(.10, .02, puddle); half3 r = SAMPLE_TEXTURE2D_LOD(_HRPlanar, sampler_HRPlanar, s, lerp(4.2, .3, puddle)).rgb;
                    float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float f = .02 + .98 * pow(1 - saturate(V.y), 5); c.rgb = lerp(c.rgb, r, saturate(f * lerp(damp * .30, .92, puddle)) * exp(-dist * .004));
                }
                return c;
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
