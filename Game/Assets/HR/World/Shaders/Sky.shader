// The sky picture, turned and tinted. Lightning behind the clouds lifts it for a moment.
Shader "HR/Sky"
{
    Properties { [NoScaleOffset]_Tex("Sky",Cube)="grey"{} _Exposure("Exposure",Float)=1 _Rotation("Rotation",Float)=0 _Tint("Tint",Vector)=(1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex); float _Exposure, _Rotation, _HRFlash; half4 _Tint;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float a = -_Rotation * 3.14159265 / 180, s = sin(a), c = cos(a); float3 t = float3(c * d.x + s * d.z, max(d.y, .004), -s * d.x + c * d.z); half3 k = SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, t, 0).rgb; k = min(k, 60) * _Exposure * _Tint.rgb; return half4(k * (1 + _HRFlash * 1.6) + _HRFlash * half3(.05, .055, .07), 1);
            }
            ENDHLSL
        }
    }
}
