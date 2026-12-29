Shader "HR/Surface"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Gloss("Smoothness scale",Float)=1 _WetAmount("Wet",Range(0,1))=0 _Mode("0 uv 1 world",Float)=0 [NoScaleOffset]_Second("Second",2D)="white"{} [NoScaleOffset]_SecondN("Second normal",2D)="bump"{} _Mix("Mix second",Float)=0 _Light("Brightness",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_SecondN);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; float _Tile, _Bump, _Gloss, _WetAmount, _Mode, _Mix, _Light; CBUFFER_END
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
            half4 frag(HV i) : SV_Target
            {
                float over = i.ws.y - HRGround(i.ws.xz); float2 uv = (_Mode > .5 ? i.ws.xz : i.uv.xy) * _Tile; half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb;
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump); float3 N = normalize(i.n);
                float big = fbm(i.ws.xz * .11 + i.ws.y * .07), fine = fbm(i.ws.xz * .9 + i.ws.y);
                if (_Mix > .5)
                {   // bare plots: red earth, trodden mud and dry scrub in patches
                    float2 v = i.ws.xz * .31; half3 b = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, v).rgb; float k = smoothstep(.40, .60, fbm(i.ws.xz * .13 + 40) + (b.r - .4) * .5); a = lerp(a * half3(1.12, 1.18, 1.22) + .02, b * half3(1.25, 1.45, 1.35) + half3(.03, .028, .02), k); float sand = 1 - i.col.a; a = lerp(a, half3(.53, .44, .33) * lerp(.72, 1.12, fine) * lerp(.85, 1.12, vnoise(i.ws.xz * 9)) * lerp(.8, 1.1, vnoise(float2(i.ws.x * .9 + i.ws.z * .2, i.ws.z * .06))), sand * .88); ts = normalize(lerp(ts, UnpackNormalScale(SAMPLE_TEXTURE2D(_SecondN, sampler_Albedo, v), 1.2), k)); float g = smoothstep(.56, .74, fbm(i.ws.xz * .21 + 9) + vnoise(i.ws.xz * 7) * .16); a = lerp(a, half3(.17, .17, .07) * lerp(.5, 1.5, vnoise(i.ws.xz * 23)), g * .6 * (1 - sand));
                }
                a *= i.col.rgb * _Light * lerp(.78, 1.16, big) * lerp(.9, 1.08, fine);
                float up = saturate(N.y); float wet = _WetAmount * _HRWet * up; a *= lerp(1, .55, wet); half sm = saturate((1 - m.g) * _Gloss); sm = lerp(sm, .72, wet * lerp(smoothstep(.35, .7, big), .85, _HRRain)); if (_HRRain > 0) { float pud = _WetAmount * up * smoothstep(.50, .62, fbm(i.ws.xz * .42 + 60)) * _HRRain; a = lerp(a, a * .5 + half3(.012, .010, .007), pud); sm = lerp(sm, .92, pud); float nr = saturate(1.3 - length(i.ws - _WorldSpaceCameraPos) / 16); ts = normalize(lerp(ts, half3(nr > 0 ? HRDrops(i.ws.xz, .42) * .35 * nr : 0, 1), pud)); a *= lerp(1, .80, (1 - up) * _HRRain * smoothstep(.2, .7, big)); sm = max(sm, .42 * _HRRain * (1 - up)); }
                if (_Mode < .5) { float3 q = float3(i.ws.x + i.ws.z, i.ws.y, 0); a *= lerp(.62, 1, saturate(over * .8 + fine * .5)) * lerp(1, .8, (1 - up) * smoothstep(.45, .8, vnoise(q.xy * float2(2.2, .13)))); }
                float3 T = abs(N.y) > .7 ? float3(1, 0, 0) : float3(N.z, 0, -N.x); return HRLit(i, HRNormal(N, ts, T), a, sm, m.r, 0, 0);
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
