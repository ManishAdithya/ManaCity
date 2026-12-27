Shader "HR/Road"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Second("Patch albedo",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second);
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
                float2 p = i.ws.xz; float2 uv = p * _Tile; float2 uv2 = float2(uv.y, -uv.x) * .37 + .31; float big = fbm(p * .07), mid = fbm(p * .45 + 11), fine = vnoise(p * 5);
                half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 a2 = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv2).rgb; a = lerp(a, a2, .4); half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb;
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump);
                float patchy = smoothstep(.56, .6, vnoise(p * float2(.16, .21) + 40)); a = lerp(a, SAMPLE_TEXTURE2D(_Second, sampler_Albedo, uv * 1.3).rgb * .72, patchy * .75); a *= lerp(.42, .72, big + .15);
                float across = i.uv.x, along = i.uv.y, W = i.uv.z, L = i.uv.w, lanes = max(1, i.uv1.x), lw = W / lanes, fromEdge = min(across, W - across);
                float track = 0, crack = smoothstep(.035, .0, abs(vnoise(p * .55 + vnoise(p * 2.3) * .5) - .5)) * step(.52, big); a *= 1 - crack * .5;
                if (i.col.g > .5)
                {
                    float c = frac(across / lw); track = exp(-pow((abs(c - .5) - .24) * 9, 2)); a *= lerp(1, .84, track); a *= lerp(1, .82, exp(-pow((c - .5) * 7, 2)) * mid); a = lerp(a, half3(.17, .14, .11), smoothstep(.9, .0, fromEdge + mid * .7 - .25) * .8);
                    float dash = band(frac(along / 9) * 9, 0, 3), k = round(across / lw), on = step(.5, k) * step(k, lanes - .5), line_ = 0, yellow = 0; float dk = across - k * lw;
                    float centre = (1 - i.uv1.y) * step(abs(k - lanes * .5), .1);
                    line_ += on * (1 - centre) * dash * band(dk, -.06, .06) * i.col.r; line_ += on * centre * lerp(dash * band(dk, -.05, .05), band(abs(dk), .07, .17), i.col.r);
                    float side = band(fromEdge, .28, .40) * i.col.r; line_ += side; yellow = side * step(W * .5, across) * i.uv1.y;
                    float z0 = along, z1 = L - along;
                    for (int e = 0; e < 2; e++) { float z = e ? z1 : z0, has = e ? i.uv1.w : i.uv1.z; if (has > .5 && z < 8) { float keep = 1 - band(z, -1, 6.4); line_ *= keep; float near = e ? (i.uv1.y > .5 ? 1 : step(across, W * .5)) : (i.uv1.y > .5 ? 0 : step(W * .5, across)); line_ += band(z, 1.2, 4.2) * band(frac(across / 1.1) * 1.1, 0, .55) + band(z, 5.4, 5.75) * near; } }
                    float worn = smoothstep(.28, .62, fbm(p * 1.7 + 3) * .7 + fine * .35 + (1 - track) * .16); half3 paint = lerp(half3(.62, .61, .57), half3(.66, .42, .06), yellow); a = lerp(a, paint * lerp(.75, 1, fine), saturate(line_) * worn * .9);
                }
                // standing water gathers in the low, noisy areas and wheel tracks
                float level = fbm(p * float2(.16, .13) + 21) + track * .05 + smoothstep(1.4, 0, fromEdge) * .1 - m.g * .03; float puddle = smoothstep(.655 - _HRWet * .12, .72 - _HRWet * .1, level) * saturate(_HRWet * 1.6); float damp = saturate(_HRWet * 1.25 - .15 + (level - .5));
                a *= lerp(1, .46, max(damp * .85, puddle)); half sm = lerp(1 - m.g, .66, damp * .8); sm = lerp(sm, .965, puddle); ts = normalize(lerp(ts, half3(0, 0, 1), puddle * .94));
                float3 N = HRNormal(normalize(i.n), ts, float3(1, 0, 0)); half4 c = HRLit(i, N, a, sm * lerp(1, .45, _HRPlanarOn * max(puddle, damp * .5)), lerp(1, m.r, .7), 0, 0);
                if (_HRPlanarOn > .5)
                {
                    float2 s = GetNormalizedScreenSpaceUV(i.cs); s += N.xz * lerp(.10, .02, puddle); half3 r = SAMPLE_TEXTURE2D_LOD(_HRPlanar, sampler_HRPlanar, s, lerp(4.2, .4, puddle)).rgb;
                    float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float f = .02 + .98 * pow(1 - saturate(V.y), 5); c.rgb = lerp(c.rgb, r, saturate(f * lerp(damp * .34, .9, puddle)) * exp(-length(i.ws - _WorldSpaceCameraPos) * .004));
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
