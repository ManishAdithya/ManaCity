Shader "HR/Surface"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 _Gloss("Smoothness scale",Float)=1 _WetAmount("Wet",Range(0,1))=0 _Mode("0 uv 1 world",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; float _Tile, _Bump, _Gloss, _WetAmount, _Mode; CBUFFER_END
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
            half4 frag(HV i) : SV_Target
            {
                float2 uv = (_Mode > .5 ? i.ws.xz : i.uv.xy) * _Tile; half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb;
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump); float3 N = normalize(i.n);
                float big = fbm(i.ws.xz * .11 + i.ws.y * .07), fine = fbm(i.ws.xz * .9 + i.ws.y);
                a *= i.col.rgb * lerp(.78, 1.16, big) * lerp(.9, 1.08, fine);
                float up = saturate(N.y); float wet = _WetAmount * _HRWet * up; a *= lerp(1, .55, wet); half sm = saturate((1 - m.g) * _Gloss); sm = lerp(sm, .72, wet * smoothstep(.35, .7, big));
                if (_Mode < .5) { float3 q = float3(i.ws.x + i.ws.z, i.ws.y, 0); a *= lerp(.62, 1, saturate(i.ws.y * .8 + fine * .5)) * lerp(1, .8, (1 - up) * smoothstep(.45, .8, vnoise(q.xy * float2(2.2, .13)))); }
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
