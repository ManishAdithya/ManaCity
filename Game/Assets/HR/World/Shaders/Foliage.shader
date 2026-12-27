Shader "HR/Foliage"
{
    Properties { _Albedo("Leaves",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} _Tint("Tint",Color)=(1,1,1,1) _Cut("Cutoff",Range(0,1))=.4 _Sway("Sway",Float)=.05 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; half4 _Tint; float _Cut, _Sway; CBUFFER_END
        #define HR_CLIP(i) clip(SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, i.uv.xy).a - _Cut)
        #define HR_OFFSET(ws, i) ws.xz += sin(_Time.y * 1.7 + ws.x * .4 + ws.z * .3 + float2(0, 1.3)) * _Sway * saturate(ws.y * .15) + sin(_Time.y * 6 + ws.yx * 5) * _Sway * .18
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
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            HV vert(HA i)
            {
                HV o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ws = TransformObjectToWorld(i.pos.xyz); HR_OFFSET(o.ws, i); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.uv1 = float4(TransformObjectToWorld(float3(0, 0, 0)), 0); o.col = i.col; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(HV i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, i.uv.xy); clip(t.a - _Cut); half3 N = normalize(i.n); float vary = h21(floor(i.uv1.xz)); half3 a = t.rgb * _Tint.rgb * lerp(.8, 1.15, vary) * lerp(half3(1.1, 1, .8), 1, frac(vary * 7));
                half4 c = HRLit(i, N, a, .28, lerp(.45, 1, i.col.r), 0, 0); Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float back = pow(saturate(dot(V, -L.direction)), 3) + .25 * saturate(-dot(N, L.direction)); c.rgb += a * half3(1.0, 1.15, .45) * L.color * L.shadowAttenuation * back * .5 * exp(-length(i.ws - _WorldSpaceCameraPos) * .01); return c;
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
