// Soft darkening under a vehicle where sky light cannot reach. Multiplies the road, so it needs no sorting.
Shader "HR/Contact"
{
    Properties { _Dark("Strength",Range(0,1))=.72 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend Zero SrcColor ZWrite Off Offset -1, -1 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Dark; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target { float2 q = abs(i.uv); float k = saturate(1 - length(max(q - .45, 0)) / .55); k = k * k * (3 - 2 * k); return half4((1 - _Dark * k).xxx, 1); }
            ENDHLSL
        }
    }
}
