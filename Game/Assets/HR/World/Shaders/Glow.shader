// Halo round a lamp: a card that faces the eye, added to the picture. _Glow per copy: colour, size.
Shader "HR/Glow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" } Cull Off ZWrite Off Blend One One
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Glow) UNITY_INSTANCING_BUFFER_END(P)
            float _HRRain;
            struct A { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 c : TEXCOORD1; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); float4 g = UNITY_ACCESS_INSTANCED_PROP(P, _Glow); float3 c = TransformObjectToWorld(float3(0, 0, 0)), v = c - _WorldSpaceCameraPos; float d = length(v); float s = g.w * (1 + _HRRain * .5) * (.55 + d * .012); c -= v / d * min(.45, d * .3);
                o.cs = TransformWorldToHClip(c + UNITY_MATRIX_V[0].xyz * i.p.x * s + UNITY_MATRIX_V[1].xyz * i.p.y * s); o.uv = i.p.xy * 2; o.c = g.rgb * smoothstep(.6, 4, d) * exp(-d * .0028); return o;
            }
            half4 frag(V i) : SV_Target { float r = length(i.uv); float a = saturate(1 - r); a = a * a * .32 + exp(-r * r * 90) * 4 + exp(-r * r * 14) * .32; return half4(i.c * a * step(r, 1), 0); }
            ENDHLSL
        }
    }
}
