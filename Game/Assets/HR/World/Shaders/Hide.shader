// Street cattle: one photographed hide, a coat per animal. Most are white or grey zebu crosses, some brown, a few black and white.
Shader "HR/Hide"
{
    Properties { _Albedo("Hide",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            HV vert(HA i) { HV o = HRVert(i); o.uv1 = float4(TransformObjectToWorld(float3(0, 0, 0)), 0); return o; }
            half4 frag(HV i) : SV_Target
            {
                float2 uv = i.uv.xy; half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; float who = h21(floor(i.uv1.xz * 3)), fine = fbm(uv * 60), big = fbm(uv * 7 + who * 40); half l = dot(a, half3(.3, .59, .11));
                float eyes = min(min(distance(uv, float2(.460, .151)), distance(uv, float2(.557, .160))), min(distance(uv, float2(.471, .051)), distance(uv, float2(.546, .056)))); float patch = smoothstep(.11, .035, l) * smoothstep(.012, .022, eyes) * (1 - step(uv.y, .2) * step(.76, uv.x)) * (1 - step(uv.y, .12) * step(uv.x, .21)), pink = smoothstep(.10, .2, a.r - a.b);
                {
                    a = lerp(a, half3(.42, .385, .33) * lerp(.80, 1.12, fine), patch); half3 coat = who < .40 ? half3(1.30, 1.32, 1.34) : who < .58 ? half3(.72, .74, .78) : who < .76 ? half3(.62, .33, .17) : who < .9 ? half3(.95, .70, .45) : half3(.17, .155, .15); a = lerp(a * coat * lerp(.82, 1.08, big), a, pink * .7); if (who >= .9) a = lerp(half3(.030, .026, .024), half3(.052, .044, .038), big) * lerp(.75, 1.2, fine);
                }
                a *= lerp(.7, 1, saturate(i.n.y * .5 + .75)); return HRLit(i, normalize(i.n), a, .22, 1, 0, 0);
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
