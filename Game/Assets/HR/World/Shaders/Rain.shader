// Falling streaks (_Splash 0) and splashes on the ground (_Splash 1). Every card carries a random place in a box that is wrapped round the camera.
Shader "HR/Rain"
{
    Properties { _Splash("Splash",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "HRCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Splash; CBUFFER_END
            float3 _Pace;
            struct A { float3 r : POSITION; float4 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : TEXCOORD1; };
            half3 Lit(float3 ws, float4 cs) { half3 l = SampleSH(half3(0, 1, 0)) * .55 + GetMainLight().color * .12; return l + _HRDark * half3(.05, .045, .04); }
            V vert(A i)
            {
                V o; float3 eye = _WorldSpaceCameraPos, ws; float a;
                if (_Splash < .5)
                {
                    const float3 box = float3(26, 15, 26); float3 fall = float3(.9, -9.2 - i.uv.z * 1.6, .5); float3 p = (frac(i.r + (fall * _Time.y - eye) / box) - .5) * box; float3 to = normalize(p); float3 streak = fall - _Pace; float len = clamp(length(streak) * .030, .12, .62); streak = normalize(streak); float3 side = normalize(cross(streak, to)); float d = length(p);
                    ws = eye + p + streak * (i.uv.y - .5) * len + side * (i.uv.x - .5) * lerp(.0035, .010, saturate(d / 12)); a = .55 * smoothstep(.7, 2.2, d) * smoothstep(13, 8, d);
                }
                else
                {
                    const float2 box = float2(24, 24); float rate = 2.1 + i.uv.z, t = _Time.y * rate + i.uv.z * 17, k = floor(t), f = frac(t); float2 xz = (frac(i.r.xz + float2(h21(float2(k, i.r.x * 97)), h21(float2(i.r.z * 91, k))) - eye.xz / box) - .5) * box + eye.xz; float g = HRGround(xz) + .035, d = length(float3(xz.x, g, xz.y) - eye); float3 right = normalize(UNITY_MATRIX_V[0].xyz); float s = lerp(.016, .042, f); ws = float3(xz.x, g, xz.y) + right * (i.uv.x - .5) * s + float3(0, 1, 0) * i.uv.y * s * (1.2 - f) * 1.3; a = .5 * (1 - f) * smoothstep(12, 7, d);
                }
                o.cs = TransformWorldToHClip(ws); o.uv = i.uv.xy; o.c = half4(Lit(ws, o.cs), a); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv * 2 - 1; float a = _Splash < .5 ? (1 - q.x * q.x) * smoothstep(0, .25, i.uv.y) * smoothstep(1, .6, i.uv.y) : saturate(1.15 - length(float2(q.x, i.uv.y * 1.1)) - .5 * saturate(sin(q.x * 9 + 1) - i.uv.y)) * .9; return half4(i.c.rgb, i.c.a * a);
            }
            ENDHLSL
        }
    }
}
