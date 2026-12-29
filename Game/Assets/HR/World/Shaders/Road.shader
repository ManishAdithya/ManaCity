Shader "HR/Road"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_SecondN("Second normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Second("Patch albedo",2D)="white"{} [NoScaleOffset]_Damage("Broken surface",2D)="white"{} [NoScaleOffset]_DamageN("Broken normal",2D)="bump"{} [NoScaleOffset]_Cement("Cement",2D)="white"{} [NoScaleOffset]_CementN("Cement normal",2D)="bump"{} [NoScaleOffset]_Earth("Earth",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_SecondN); TEXTURE2D(_Damage); TEXTURE2D(_DamageN); TEXTURE2D(_Cement); TEXTURE2D(_CementN); TEXTURE2D(_Earth);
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
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            // uv: metres across from the left edge, metres along, width, length. uv1: lanes, one-way, crossing at start, crossing at end. col.r major, col.g has markings
            half4 frag(HV i) : SV_Target
            {
                float2 p = i.ws.xz; float dist = length(i.ws - _WorldSpaceCameraPos), close = saturate(1.4 - dist / 45); float2 uv = p * _Tile; float2 uv2 = float2(uv.y, -uv.x) * .37 + .31; float big = fbm(p * .07), mid = fbm(p * .45 + 11), fine = vnoise(p * 5);
                half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 a2 = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv2).rgb; a = lerp(a, a2, .4); half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb;
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump);
                float across = i.uv.x, along = i.uv.y, W = i.uv.z, L = i.uv.w, lanes = max(1, i.uv1.x), lw = W / lanes, open = step(.9, i.uv1.y) * step(i.uv1.y, .995) * (1 - step(.97, i.uv1.y) * step(i.uv1.y, .98)), fromEdge = min(across, W - across + open * 99), marked = step(.5, i.col.g), middle = step(.97, i.uv1.y) * step(i.uv1.y, .98), edge = marked > .5 && middle < .5 ? fromEdge : 9, fresh = 1 - i.col.a, dusty = step(.6, fresh) * step(fresh, .9);
                a = lerp(a, dot(a, half3(.3, .59, .11)), .5) * 1.1 + half3(.047, .046, .043); a *= lerp(lerp(.86, 1.16, big + .1), lerp(.50, .57, big) * half3(1.05, 1, .93), fresh); float rough = lerp(.78, .95, m.g); if (fresh > .4) { half3 s1 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.3).rgb, s2 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv2 * 1.9).rgb; half3 s = lerp(s1, s2, .45); a = lerp(dot(s, half3(.3, .59, .11)), s, .6) * .80 * lerp(lerp(.98, 1.16, big) * half3(1.04, 1, .93), lerp(.60, .70, big) * half3(1.02, 1, .96), smoothstep(.7, .95, fresh)) * lerp(.94, 1.05, fine); a = lerp(a, a * half3(1.52, 1.42, 1.24) + half3(.022, .017, .010), dusty); ts = normalize(half3(UnpackNormalScale(SAMPLE_TEXTURE2D(_SecondN, sampler_Albedo, uv * 1.3), _Bump * .8).xy, 1)); rough = .9; }
                // worn, crazed stretches from a photographed broken road
                float bad = smoothstep(.57, .72, fbm(p * .11 + 60) + smoothstep(1.5, .1, edge) * .10) * (1 - fresh); half3 dm = SAMPLE_TEXTURE2D(_Damage, sampler_Albedo, p * .21).rgb; a = lerp(a, dm * 1.05 + half3(.047, .044, .040), bad * .8); ts = normalize(lerp(ts, UnpackNormalScale(SAMPLE_TEXTURE2D(_DamageN, sampler_Albedo, p * .21), 1.25), bad));
                // cut and refilled trenches: straight sides, darker newer asphalt, a bead of tar round them
                float2 cs = marked > .5 ? float2(across, along + h21(floor(i.uv1.xy + W)) * 40) : p; float2 cell = floor(cs / float2(5.3, 11)), f = cs - cell * float2(5.3, 11); float h0 = h21(cell + 3.1), h1 = h21(cell + 8.7); float2 lo = float2(.5 + h1 * 1.5, .8 + h0 * 4), hi = lo + (h0 > .5 ? float2(.55 + h1 * .5, 5.5) : float2(1.3 + h1 * 1.6, 1.4 + h1 * 2.5)); float2 wob = (float2(vnoise(cs * 3), vnoise(cs * 3 + 9)) - .5) * .10; float2 q = f + wob;
                float hasPatch = step(h21(cell + 1.7), .26 - fresh * .2), inP = band(q.x, lo.x, hi.x) * band(q.y, lo.y, hi.y) * hasPatch, rim = (band(q.x, lo.x - .05, hi.x + .05) * band(q.y, lo.y - .05, hi.y + .05) - inP * hasPatch) * hasPatch; a = lerp(a, SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.6).rgb * lerp(.46, .72, h1), inP * .7); a = lerp(a, half3(.045, .044, .042), saturate(rim) * .6); rough = lerp(rough, .55, saturate(rim));
                // hairline cracks, sealed here and there with tar
                float2 cw = p + (float2(vnoise(p * 1.7), vnoise(p * 1.7 + 31)) - .5) * .7; float ck = abs(vnoise(cw * .62) - .5), ck2 = abs(vnoise(cw * 1.9 + 17) - .5); float gaps = smoothstep(.42, .60, vnoise(p * .55 + 51)); float crack = smoothstep(.010, .002, ck) * smoothstep(.50, .60, big) * gaps + smoothstep(.018, .004, ck2) * bad * .35 * gaps; crack *= close * (1 - fresh * .97); a *= 1 - saturate(crack) * .26; float tar = smoothstep(.014, .008, abs(vnoise(cw * .31 + 77) - .5)) * smoothstep(.62, .68, mid) * smoothstep(.5, .58, vnoise(p * .17 + 7)); tar *= 1 - fresh; a = lerp(a, half3(.05, .049, .047), tar * .5); rough = lerp(rough, .6, tar * .8);
                bool cement = i.uv1.z > .1 && i.uv1.z < .5; float gone = 0;
                if (!cement) a = lerp(dot(a, half3(.3, .59, .11)), a, .40) * .64; // sunlit asphalt in the street photos is a neutral mid grey
                if (cement)
                {   // cement concrete laid in bays: pale, dusty, ribbed by the broom, with joints, a few broken bays filled with earth, and ragged edges
                    float2 at = marked > .5 ? float2(across, along) : p; float bayL = 4.6, half_ = W > 4.4 ? W * .5 : W; float2 bay = float2(floor(at.x / half_), floor(at.y / bayL)); float tone = h21(bay + floor(W * 10) + floor(L)), tone2 = fbm(p * .16 + 70);
                    half3 c1 = SAMPLE_TEXTURE2D(_Cement, sampler_Albedo, p * .31).rgb, c2 = SAMPLE_TEXTURE2D(_Cement, sampler_Albedo, float2(p.y, -p.x) * .117 + .3).rgb; half3 c = lerp(c1, c2, .45); c = lerp(dot(c, half3(.3, .59, .11)), c, .35);
                    a = c * half3(1.20, 1.03, .83) * lerp(1.85, 2.25, tone2) * (marked > .5 ? lerp(.90, 1.07, tone) : 1) * lerp(.93, 1.05, fine); ts = lerp(half3(0, 0, 1), UnpackNormalScale(SAMPLE_TEXTURE2D(_CementN, sampler_Albedo, p * .31), .8), .8); rough = lerp(.80, .93, mid);
                    a *= lerp(1, .94, step(.5, frac(at.y / .045)) * close * (1 - smoothstep(.2, .8, fwidth(at.y) / .045))); // broom lines
                    float dirt = smoothstep(.36, .72, fbm(p * .33 + 23)); a = lerp(a, half3(.42, .335, .235) * lerp(.85, 1.1, fine), dirt * .42);
                    if (marked > .5)
                    {
                        float wx = (vnoise(p * 2.2) - .5) * .03, j1 = abs(frac(at.y / bayL + .5) - .5) * bayL + wx, j2 = W > 4.4 ? abs(across - half_ + wx) : 9, joint = saturate(smoothstep(.022, .008, j1) + smoothstep(.022, .008, j2)) * smoothstep(.2, .45, vnoise(p * .8 + 3)); a = lerp(a, a * .36, joint * saturate(1.7 - dist / 40)); a *= 1 - .10 * smoothstep(.22, .02, min(j1, j2)) * step(.4, mid);
                        a *= lerp(1, .86, exp(-pow((abs(across / W - .5) - .19) * 9, 2)) * smoothstep(.3, .6, tone2)); // where wheels run
                        float hole = h21(bay + 41.3 + floor(L)); float lost = step(.945, hole) * smoothstep(.47, .53, fbm(at * .8 + hole * 90) + band(frac(at.y / bayL), .12, .88) * .16 + band(frac(at.x / half_), .12, .88) * .1 - .12);
                        float rag = smoothstep(.02, -.05, fromEdge - .04 - (fbm(float2(along * .7, across > W * .5 ? 9 : 0) + W) - .30) * 1.05 - (vnoise(p * 4) - .5) * .12); gone = saturate(lost + rag); half3 er = SAMPLE_TEXTURE2D(_Earth, sampler_Albedo, p * .33).rgb; er = lerp(dot(er, half3(.3, .59, .11)), er, .22) * half3(1.80, 1.66, 1.36) + half3(.052, .044, .028); float lip = smoothstep(0, .5, gone) * smoothstep(1, .5, gone); a = lerp(a, er * lerp(.8, 1.1, fine), gone); a *= 1 - lip * .35; rough = lerp(rough, .95, gone); ts = normalize(lerp(ts, half3((vnoise(p * 9) - .5) * .5, (vnoise(p * 9 + 40) - .5) * .5, 1), gone));
                        // round manhole in a collar of newer cement
                        float mk = floor(along / 31), mz = along - mk * 31 - 6 - h21(float2(mk, W)) * 17, mx = across - W * (.38 + .24 * h21(float2(mk, L))); float mr = length(float2(mx, mz)); if (max(abs(mx), abs(mz)) < .78 && h21(float2(mk, W + L)) > .38) { float sq = max(abs(mx), abs(mz)), plate = step(mr, .34); a = lerp(a, c1 * half3(.95, .93, .88) * .95, smoothstep(.78, .72, sq + (fine - .5) * .1)); float ringy = band(mr, .335, .372) + band(mr, .19, .21) * .5; a = lerp(a, half3(.23, .215, .195) * lerp(.8, 1.2, step(.5, frac(mx * 11)) * step(.5, frac(mz * 11))), plate); a *= 1 - ringy * .62; gone *= step(.75, sq); }
                    }
                    // a slab breaks right across, in a jagged line; not every slab has
                    float hc = h21(bay + 17.9 + floor(L)); float2 bc = (bay + .5 + (float2(h21(bay + 5.3), h21(bay + 9.1)) - .5) * .5) * float2(half_, bayL); float2 cd = float2(cos(hc * 97), sin(hc * 97)); float ckc = abs(dot(at - bc, cd) + (vnoise(at * .9 + hc * 50) - .5) * .7 + (vnoise(at * 4.3 + 11) - .5) * .11 + (vnoise(at * 13) - .5) * .03); a *= 1 - smoothstep(.0065, .0015, ckc) * step(hc, .36) * smoothstep(.25, .5, vnoise(at * .6 + 80)) * close * .42 * (1 - gone); edge = 9; crack = 0;
                    a = lerp(a, a * half3(.62, .60, .58), smoothstep(.66, .8, fbm(p * .5 + 130)) * .5); // spilt water, oil
                }
                float track = 0, line_ = 0, yellow = 0;
                if (marked > .5 && !cement)
                {
                    float c = frac(across / lw); track = exp(-pow((abs(c - .5) - .24) * 9, 2)); a *= lerp(1, .87, track); rough *= lerp(1, .94, track); a *= lerp(1, .84, exp(-pow((c - .5) * 6, 2)) * smoothstep(.35, .7, mid)); // tyre polish, oil down the middle
                    float dash = band(frac(along / 9) * 9, 0, 3), k = round(across / lw), on = step(.5, k) * step(k, lanes - .5); on *= 1 - step(.4, fresh) * i.uv1.y * step(W, 8); float dk = across - k * lw;
                    float centre = (1 - i.uv1.y) * step(abs(k - lanes * .5), .1);
                    line_ += on * (1 - centre) * (1 - step(.4, fresh) * step(W, 11.5)) * dash * band(dk, -.06, .06) * i.col.r; line_ += on * centre * step(8.4, W + i.col.r * 99) * lerp(dash * band(dk, -.05, .05), band(abs(dk), .07, .17), i.col.r);
                    float side = (middle > .5 ? band(across, .09, .21) : band(fromEdge, .28 + dusty * .2, .40 + dusty * .22)) * i.col.r; line_ += side; yellow = side * step(W * .5, across) * i.uv1.y * (1 - fresh); if (i.uv1.y > .9 && i.uv1.y < .995) { line_ -= side * step(W * .5, across); yellow = 0; } // no divider: the double line stands between the halves
                    float z0 = along, z1 = L - along;
                    for (int e = 0; e < 2; e++) { float z = e ? z1 : z0, has = e ? i.uv1.w : i.uv1.z; if (has > .5 && z < 8) { float keep = 1 - band(z, -1, 6.4); line_ *= keep; float near = e ? (i.uv1.y > .5 ? 1 : step(across, W * .5)) : (i.uv1.y > .5 ? 0 : step(W * .5, across)); line_ += band(z, 1.2, 4.2) * band(frac(across / 1.1) * 1.1, 0, .55) + band(z, 5.3, 5.75) * near; } }
                    float worn = smoothstep(.30, .56, fbm(p * 1.7 + 3) * .62 + fine * .30 + (1 - track) * .20 - bad * .16 + m.g * .06) * lerp(.55, 1, vnoise(p * .09 + 90)) * (1 - i.col.b * .75); half3 paint = lerp(half3(.60, .59, .55), half3(.62, .39, .06), yellow) * lerp(.72, 1, mid); a = lerp(a, paint, saturate(line_) * worn * .92); rough = lerp(rough, .62, saturate(line_) * worn);
                    // manhole covers near the kerb lane
                    float mk = floor(along / 37), mz = along - mk * 37 - 9 - h21(float2(mk, W)) * 18, mx = across - W * .5 - lw * .5 * (h21(float2(mk, L)) > .5 ? 1 : -1); float mr = length(float2(mx, mz)); if (mr < .55 && h21(float2(mk, W + L)) > .45) { float ringy = band(mr, .30, .335) + band(mr, .40, .52) * .3, plate = step(mr, .40); half3 iron = half3(.055, .048, .042) * lerp(.7, 1.4, step(.5, frac(mx * 14)) * step(.5, frac(mz * 14))); a = lerp(lerp(a, half3(.20, .19, .18), step(mr, .52)), iron, plate); a *= 1 - ringy * .6; rough = lerp(rough, .5, plate); }
                }
                // reddish dust, grit and leaf litter gather along the edges
                float grit = cement ? 0 : (1 - .55 * saturate(line_)) * smoothstep(2.1 + i.col.b * 1.3 + dusty * .5, .05, edge + (mid - .5) * 2.2) * marked * (1 + i.col.b * .3) + smoothstep(.52, .78, mid) * .17 * (1 - track * .6); a = lerp(a, half3(.36, .29, .205) * lerp(.72, 1.15, fine), saturate(grit) * .66); rough = lerp(rough, .95, saturate(grit)); ts.xy *= lerp(1, 1.5, saturate(grit));
                // water: a few small muddy leftovers, a metre or so across, in hollows and along the kerb. Most stretches are dry.
                float spot = lerp(smoothstep(.66, .80, vnoise(p * .047 + 5)), 1, _HRRain * .9); float level = vnoise(p * .85 + 21) * .62 + fbm(p * 2.1 + 3) * lerp(.30, .17, _HRRain) + smoothstep(1.3, .1, edge) * .10 + bad * .05;
                level += _HRRain * (.15 + smoothstep(1.1, .1, min(across, W - across)) * .07 * marked + gone * .06); float puddle = smoothstep(lerp(.79, .745, _HRRain), lerp(.815, .845, _HRRain), level + spot * .10 - .06) * spot * step(.02, _HRWet), damp = saturate(smoothstep(.62, .78, level + spot * .10 - .06) * spot) * step(.02, _HRWet) * .8;
                a *= lerp(1, .58, max(damp, puddle)); half sm = 1 - rough; sm = lerp(sm, .45, damp * .7); a *= lerp(1, lerp(.56, .80, _HRDark), _HRRain * (1 - puddle)); sm = lerp(sm, .80, _HRRain * .92); ts.xy *= lerp(1, .42, _HRRain); a = lerp(a, lerp(half3(.085, .068, .048), half3(.036, .031, .026) * lerp(1, 1.7, _HRDark), _HRRain), puddle * lerp(.75, .85, _HRRain)); sm = lerp(sm, lerp(.86, .95, _HRRain), puddle); ts = normalize(lerp(ts, half3((vnoise(p * 7) - .5) * .05, (vnoise(p * 7 + 40) - .5) * .05, 1), puddle * .9)); if (_HRRain > 0) { float nr = saturate(1.4 - dist / 18); if (nr > 0) ts = normalize(half3(ts.xy + HRDrops(p, .38) * lerp(.10, .34, puddle) * nr * _HRRain, ts.z)); }
                float3 N = HRNormal(normalize(i.n), ts, float3(1, 0, 0)); half4 c = HRLit(i, N, a, sm, lerp(1, m.r, .7) * (1 - crack * .3), 0, 0);
                c.rgb = HRWetLook(c.rgb, i, normalize(lerp(N, float3(0, 1, 0), .35 + .4 * puddle)), sm, max(puddle, _HRRain * .85));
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
