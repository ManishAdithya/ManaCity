// Only used to bake reflections: the evening sky with ground and a blurred line of buildings, so that paint and glass reflect a street.
Shader "HR/EnvSky"
{
    Properties { _Tex("Sky",Cube)="grey"{} _Exposure("Exposure",Float)=1 _Rotation("Rotation",Float)=0 _Tint("Tint",Color)=(.5,.5,.5,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex); float _Exposure, _Rotation; half4 _Tint;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            float h(float n) { return frac(sin(n * 91.7) * 4375.5); }
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float a = -_Rotation * 3.14159 / 180, s = sin(a), c = cos(a); float3 t = float3(c * d.x + s * d.z, d.y, -s * d.x + c * d.z); half3 sky = SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, t, 0).rgb * _Exposure * _Tint.rgb * 2;
                float az = atan2(d.x, d.z) * 57.3 + 180, cell = az / 9, k = floor(cell), top = lerp(.10, .36, h(k)) * step(.12, h(k + 40)), open = step(.94, frac(cell)); half3 wall = lerp(half3(.20, .17, .14), half3(.42, .37, .31), h(k + 7)) * lerp(.55, 1, saturate(d.y * 5 + .3)); wall *= lerp(.45, 1, step(.35, frac(d.y * 22))) ;
                half3 ground = lerp(half3(.13, .12, .11), half3(.07, .065, .06), saturate(-d.y * 2)); half3 col = d.y < 0 ? ground : lerp(sky, wall, step(d.y, top) * (1 - open)); return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
