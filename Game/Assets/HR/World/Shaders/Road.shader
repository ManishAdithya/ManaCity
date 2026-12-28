Shader "HR/Road"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_SecondN("Second normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Second("Patch albedo",2D)="white"{} [NoScaleOffset]_Damage("Broken surface",2D)="white"{} [NoScaleOffset]_DamageN("Broken normal",2D)="bump"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_SecondN); TEXTURE2D(_Damage); TEXTURE2D(_DamageN);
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
                float across = i.uv.x, along = i.uv.y, W = i.uv.z, L = i.uv.w, lanes = max(1, i.uv1.x), lw = W / lanes, fromEdge = min(across, W - across), marked = step(.5, i.col.g), edge = marked > .5 ? fromEdge : 9, fresh = 1 - i.col.a, dusty = step(.6, fresh) * step(fresh, .9);
                a = lerp(a, dot(a, half3(.3, .59, .11)), .5) * 1.2 + half3(.105, .095, .078); a *= lerp(lerp(.86, 1.16, big + .1), lerp(.50, .57, big) * half3(1.05, 1, .93), fresh); float rough = lerp(.78, .95, m.g); if (fresh > .4) { half3 s1 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.3).rgb, s2 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv2 * 1.9).rgb; half3 s = lerp(s1, s2, .45); a = lerp(dot(s, half3(.3, .59, .11)), s, .6) * lerp(lerp(.98, 1.16, big) * half3(1.04, 1, .93), lerp(.60, .70, big) * half3(1.02, 1, .96), smoothstep(.7, .95, fresh)) * lerp(.94, 1.05, fine); a = lerp(a, a * half3(1.52, 1.42, 1.24) + half3(.022, .017, .010), dusty); ts = normalize(half3(UnpackNormalScale(SAMPLE_TEXTURE2D(_SecondN, sampler_Albedo, uv * 1.3), _Bump * .8).xy, 1)); rough = .9; }
                // worn, crazed stretches from a photographed broken road
                float bad = smoothstep(.57, .72, fbm(p * .11 + 60) + smoothstep(1.5, .1, edge) * .10) * (1 - fresh); half3 dm = SAMPLE_TEXTURE2D(_Damage, sampler_Albedo, p * .21).rgb; a = lerp(a, dm * 1.15 + half3(.075, .07, .062), bad * .8); ts = normalize(lerp(ts, UnpackNormalScale(SAMPLE_TEXTURE2D(_DamageN, sampler_Albedo, p * .21), 1.25), bad));
                // cut and refilled trenches: straight sides, darker newer asphalt, a bead of tar round them
                float2 cs = marked > .5 ? float2(across, along + h21(floor(i.uv1.xy + W)) * 40) : p; float2 cell = floor(cs / float2(5.3, 11)), f = cs - cell * float2(5.3, 11); float h0 = h21(cell + 3.1), h1 = h21(cell + 8.7); float2 lo = float2(.5 + h1 * 1.5, .8 + h0 * 4), hi = lo + (h0 > .5 ? float2(.55 + h1 * .5, 5.5) : float2(1.3 + h1 * 1.6, 1.4 + h1 * 2.5)); float2 wob = (float2(vnoise(cs * 3), vnoise(cs * 3 + 9)) - .5) * .10; float2 q = f + wob;
                float hasPatch = step(h21(cell + 1.7), .26 - fresh * .2), inP = band(q.x, lo.x, hi.x) * band(q.y, lo.y, hi.y) * hasPatch, rim = (band(q.x, lo.x - .05, hi.x + .05) * band(q.y, lo.y - .05, hi.y + .05) - inP * hasPatch) * hasPatch; a = lerp(a, SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.6).rgb * lerp(.46, .72, h1), inP * .7); a = lerp(a, half3(.045, .044, .042), saturate(rim) * .6); rough = lerp(rough, .55, saturate(rim));
                // hairline cracks, sealed here and there with tar
                float2 cw = p + (float2(vnoise(p * 1.7), vnoise(p * 1.7 + 31)) - .5) * .7; float ck = abs(vnoise(cw * .62) - .5), ck2 = abs(vnoise(cw * 1.9 + 17) - .5); float gaps = smoothstep(.42, .60, vnoise(p * .55 + 51)); float crack = smoothstep(.010, .002, ck) * smoothstep(.50, .60, big) * gaps + smoothstep(.018, .004, ck2) * bad * .35 * gaps; crack *= close * (1 - fresh * .97); a *= 1 - saturate(crack) * .26; float tar = smoothstep(.014, .008, abs(vnoise(cw * .31 + 77) - .5)) * smoothstep(.62, .68, mid) * smoothstep(.5, .58, vnoise(p * .17 + 7)); tar *= 1 - fresh; a = lerp(a, half3(.05, .049, .047), tar * .5); rough = lerp(rough, .6, tar * .8);
                float track = 0, line_ = 0, yellow = 0;
                if (marked > .5)
                {
                    float c = frac(across / lw); track = exp(-pow((abs(c - .5) - .24) * 9, 2)); a *= lerp(1, .87, track); rough *= lerp(1, .94, track); a *= lerp(1, .84, exp(-pow((c - .5) * 6, 2)) * smoothstep(.35, .7, mid)); // tyre polish, oil down the middle
                    float dash = band(frac(along / 9) * 9, 0, 3), k = round(across / lw), on = step(.5, k) * step(k, lanes - .5); on *= 1 - step(.4, fresh) * i.uv1.y * step(W, 8); float dk = across - k * lw;
                    float centre = (1 - i.uv1.y) * step(abs(k - lanes * .5), .1);
                    line_ += on * (1 - centre) * (1 - step(.4, fresh) * step(W, 11.5)) * dash * band(dk, -.06, .06) * i.col.r; line_ += on * centre * step(8.4, W + i.col.r * 99) * lerp(dash * band(dk, -.05, .05), band(abs(dk), .07, .17), i.col.r);
                    float side = band(fromEdge, .28 + dusty * .2, .40 + dusty * .22) * i.col.r; line_ += side; yellow = side * step(W * .5, across) * i.uv1.y * (1 - fresh);
                    float z0 = along, z1 = L - along;
                    for (int e = 0; e < 2; e++) { float z = e ? z1 : z0, has = e ? i.uv1.w : i.uv1.z; if (has > .5 && z < 8) { float keep = 1 - band(z, -1, 6.4); line_ *= keep; float near = e ? (i.uv1.y > .5 ? 1 : step(across, W * .5)) : (i.uv1.y > .5 ? 0 : step(W * .5, across)); line_ += band(z, 1.2, 4.2) * band(frac(across / 1.1) * 1.1, 0, .55) + band(z, 5.3, 5.75) * near; } }
                    float worn = smoothstep(.30, .56, fbm(p * 1.7 + 3) * .62 + fine * .30 + (1 - track) * .20 - bad * .16 + m.g * .06) * lerp(.55, 1, vnoise(p * .09 + 90)) * (1 - i.col.b * .75); half3 paint = lerp(half3(.60, .59, .55), half3(.62, .39, .06), yellow) * lerp(.72, 1, mid); a = lerp(a, paint, saturate(line_) * worn * .92); rough = lerp(rough, .62, saturate(line_) * worn);
                    // manhole covers near the kerb lane
                    float mk = floor(along / 37), mz = along - mk * 37 - 9 - h21(float2(mk, W)) * 18, mx = across - W * .5 - lw * .5 * (h21(float2(mk, L)) > .5 ? 1 : -1); float mr = length(float2(mx, mz)); if (mr < .55 && h21(float2(mk, W + L)) > .45) { float ringy = band(mr, .30, .335) + band(mr, .40, .52) * .3, plate = step(mr, .40); half3 iron = half3(.055, .048, .042) * lerp(.7, 1.4, step(.5, frac(mx * 14)) * step(.5, frac(mz * 14))); a = lerp(lerp(a, half3(.20, .19, .18), step(mr, .52)), iron, plate); a *= 1 - ringy * .6; rough = lerp(rough, .5, plate); }
                }
                // reddish dust, grit and leaf litter gather along the edges
                float grit = (1 - .55 * saturate(line_)) * smoothstep(2.1 + i.col.b * 1.3 + dusty * .5, .05, edge + (mid - .5) * 2.2) * marked * (1 + i.col.b * .3) + smoothstep(.52, .78, mid) * .30 * (1 - track * .6); a = lerp(a, half3(.36, .29, .205) * lerp(.72, 1.15, fine), saturate(grit) * .72); rough = lerp(rough, .95, saturate(grit)); ts.xy *= lerp(1, 1.5, saturate(grit));
                // water: a few small muddy leftovers, a metre or so across, in hollows and along the kerb. Most stretches are dry.
                float spot = smoothstep(.66, .80, vnoise(p * .047 + 5)); float level = vnoise(p * .85 + 21) * .62 + fbm(p * 2.1 + 3) * .30 + smoothstep(1.3, .1, edge) * .10 + bad * .05;
                float puddle = smoothstep(.79, .815, level + spot * .10 - .06) * spot * step(.02, _HRWet), damp = saturate(smoothstep(.62, .78, level + spot * .10 - .06) * spot) * step(.02, _HRWet) * .8;
                a *= lerp(1, .58, max(damp, puddle)); half sm = 1 - rough; sm = lerp(sm, .45, damp * .7); a = lerp(a, half3(.085, .068, .048), puddle * .75); sm = lerp(sm, .86, puddle); ts = normalize(lerp(ts, half3((vnoise(p * 7) - .5) * .05, (vnoise(p * 7 + 40) - .5) * .05, 1), puddle * .9));
                float3 N = HRNormal(normalize(i.n), ts, float3(1, 0, 0)); half4 c = HRLit(i, N, a, sm, lerp(1, m.r, .7) * (1 - crack * .3), 0, 0);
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
