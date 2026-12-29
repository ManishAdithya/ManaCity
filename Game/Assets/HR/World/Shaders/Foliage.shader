Shader "HR/Foliage"
{
    Properties { _Albedo("Leaves",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} _Tint("Tint",Color)=(1,1,1,1) _Cut("Cutoff",Range(0,1))=.4 _Sway("Sway",Float)=.05 _Mapped("Use normal map",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; half4 _Tint; float _Cut, _Sway, _Mapped; CBUFFER_END
        #define HR_CLIP(i) clip(SAMPLE_TEXTURE2D_BIAS(_Albedo, sampler_Albedo, i.uv.xy, -1.2).a - _Cut)
        #define HR_OFFSET(ws, i) ws.xz += sin(_Time.y * 1.7 + ws.x * .4 + ws.z * .3 + float2(0, 1.3)) * _Sway * saturate(ws.y * .15) + sin(_Time.y * 6 + ws.yx * 5) * _Sway * .18
        #define HR_PLACE(i) Leaf(i.pos.xyz, i.uv1, i.col.a, false)
        #define HR_PLACE_SHADOW(i) Leaf(i.pos.xyz, i.uv1, i.col.a, true)
        // Trees never swap their crown: with distance, one leaf card after another shrinks to nothing (last ranks first) while the others grow a little. WorldStreamer.TreeLevel draws a set that still holds every card needed at that distance.
        float3 _HREye;
        float Fall(float d, float a, float b, float va, float vb) { return va * pow(vb / va, saturate((d - a) / (b - a))); }
        float3 Leaf(float3 p, float4 card, float rank, bool shade)
        {
            if (card.w < 1.5) return p; // palms, bushes and hedges have no card centres. Unity hands them their first UV set with w = 1 instead, and they must keep their shape.
            float d = distance(_HREye, TransformObjectToWorld(float3(0, 0, 0)));
            float v = shade ? Fall(d, 24, 40, .355, .128) : d < 45 ? Fall(d, 13, 34, 1.12, .355) : Fall(d, 48, 82, .355, .128); float w = saturate((v - rank) / (.1 * v)); return card.xyz + (p - card.xyz) * (w * pow(min(v, 1), -.42));
        }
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
            HV vert(HA i)
            {
                HV o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ws = TransformObjectToWorld(HR_PLACE(i)); HR_OFFSET(o.ws, i); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.uv1 = float4(TransformObjectToWorld(float3(0, 0, 0)), 0); o.col = i.col; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(HV i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D_BIAS(_Albedo, sampler_Albedo, i.uv.xy, -1.2); float dist = length(i.ws - _WorldSpaceCameraPos); clip(t.a - _Cut * lerp(1, .55, saturate(dist / 90))); half3 N = normalize(i.n); float vary = h21(floor(i.uv1.xz)), leafy = _Mapped > .5 ? i.col.g : .5;
                if (_Mapped > .5 && dist < 45)
                {   // photographed leaf clusters: leaf-scale normals bent onto the crown's own shape
                    half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, i.uv.xy), 1); float3 dp1 = ddx(i.ws), dp2 = ddy(i.ws); float2 du = ddx(i.uv.xy), dv = ddy(i.uv.xy); float3 G = normalize(cross(dp2, dp1)); float3 T = normalize(dp1 * dv.y - dp2 * du.y + 1e-5), B = normalize(dp2 * du.x - dp1 * dv.x + 1e-5); N = normalize(N + (T * ts.x + B * ts.y) * .75);
                }
                half3 a = t.rgb * _Tint.rgb * (_Mapped > .5 ? 1.18 : 1) * lerp(.8, 1.2, vary) * lerp(.72, 1.25, leafy) * lerp(half3(.86, .90, .62), half3(.52, .74, .58), frac(vary * 7)); if (_Mapped > .5) a = lerp(a, dot(a, half3(.34, .5, .16)) * lerp(half3(1.5, 1.0, .52), half3(1.18, 1.02, .55), frac(vary * 13)), i.col.b * lerp(.5, 1, frac(vary * 5)));
                a = lerp(a, dot(a, half3(.3, .55, .15)) * half3(1.12, 1.02, .62), .28); half ao = i.col.r; half3 L = _MainLightPosition.xyz; float3 V = GetWorldSpaceNormalizeViewDir(i.ws); half shadow = 1; [branch] if (_MainLightColor.g > .08) { shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.ws)); shadow = lerp(shadow, 1, GetMainLightShadowFade(i.ws)); } half nl = dot(N, L), occ = lerp(.50, 1, ao);
                // leaves scatter light instead of mirroring it: wrapped sun, sky, and a yellow-green glow when the sun is behind them
                half back = pow(saturate(dot(V, -L)), 4) * .9 + .45 * saturate(-nl * .7 + .3); half3 sun = _MainLightColor.rgb; half4 c; c.a = 1; c.rgb = a * (SampleSH(N) * occ + sun * shadow * saturate(nl * .8 + .2) * lerp(.55, 1, ao) + half3(.95, 1.25, .35) * sun * lerp(.25, 1, shadow) * back * .26 * lerp(.25, 1, ao)); half3 H = normalize(L + V); c.rgb += sun * shadow * pow(saturate(dot(N, H)), 24) * .05 * ao;
                #if USE_CLUSTER_LIGHT_LOOP
                {   // street lamps and head lights in the leaves
                    InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint pixelLightCount = GetAdditionalLightsCount(); half3 sum = 0;
                    LIGHT_LOOP_BEGIN(pixelLightCount) Light e = GetAdditionalPerObjectLight(lightIndex, i.ws); sum += e.color * e.distanceAttenuation * (saturate(dot(N, e.direction)) * .7 + .3); LIGHT_LOOP_END
                    c.rgb += a * sum * lerp(.45, 1, ao);
                }
                #endif
                return c;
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
