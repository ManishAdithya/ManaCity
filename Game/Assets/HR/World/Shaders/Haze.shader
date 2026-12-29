// Evening haze: distance fog that thins with height, brighter towards the sun, with shafts taken from the sun's shadow map.
Shader "HR/Haze"
{
    Properties { _Density("Density per metre",Float)=.0011 _Height("Scale height",Float)=70 _Ambient("Haze light",Color)=(.60,.58,.55,1) _SunHaze("Sun haze",Color)=(1,.96,.92,1) _Shaft("Shaft strength",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Haze" Blend One SrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Ambient, _SunHaze; float _Density, _Height, _Shaft; CBUFFER_END
            TEXTURE2D(_HRRelief); SAMPLER(sampler_HRRelief); float4 _HRReliefArea; float HRHazeGround(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_HRRelief, sampler_HRRelief, (xz - _HRReliefArea.xy) * _HRReliefArea.zw, 0).r; }
            float HG(float c, float g) { float k = 1 + g * g - 2 * g * c; return (1 - g * g) / (k * sqrt(k)); }
            float Depth(float y0, float dy, float a, float b) { float k = dy / _Height; return abs(k) < 1e-4 ? _Density * exp(-y0 / _Height) * (b - a) : _Density * exp(-y0 / _Height) * (exp(-k * a) - exp(-k * b)) / k; }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float z = SampleSceneDepth(uv); bool sky = z == UNITY_RAW_FAR_CLIP_VALUE; float3 ws = ComputeWorldSpacePosition(uv, sky ? .00001 : z, UNITY_MATRIX_I_VP), cam = GetCameraPositionWS(), d = ws - cam; float len = length(d); d /= len; if (sky) len = 6000;
                float foot = HRHazeGround(cam.xz); cam.y -= foot; Light sun = GetMainLight(); float c = dot(d, sun.direction); float od = Depth(max(cam.y, 0), d.y, 0, len); float T = exp(-od);
                // shafts: march the first 80 m through the shadow map
                float far = min(len, 80), lit = 0, wsum = 0; const int N = 12; float j = InterleavedGradientNoise(i.positionCS.xy, (int)(_Time.y * 60) & 63), step_ = far / N;
                for (int k = 0; k < N; k++) { float s = (k + j) * step_; float3 q = cam + d * s; float w = exp(-max(q.y, 0) / 9) * .8 + .2; lit += MainLightRealtimeShadow(TransformWorldToShadowCoord(q + float3(0, foot, 0))) * w; wsum += w; }
                lit /= wsum; float nearPart = 1 - exp(-Depth(max(cam.y, 0), d.y, 0, far) * 1.7);
                float phase = HG(c, .72) * .20 + HG(c, .25) * .22; half3 warm = _SunHaze.rgb * sun.color * phase;
                half3 rgb = _Ambient.rgb * (1 - T) + warm * ((1 - T) * lerp(.55, .8, sky) + nearPart * lit * _Shaft); return half4(rgb, T);
            }
            ENDHLSL
        }
    }
}
