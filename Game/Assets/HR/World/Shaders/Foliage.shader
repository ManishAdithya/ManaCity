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
                half4 t = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, i.uv.xy); float dist = length(i.ws - _WorldSpaceCameraPos); clip(t.a - _Cut * lerp(1, .55, saturate(dist / 90))); half3 N = normalize(i.n); float vary = h21(floor(i.uv1.xz)), leafy = _Mapped > .5 ? i.col.g : .5;
                if (_Mapped > .5)
                {   // photographed leaf clusters: leaf-scale normals bent onto the crown's own shape
                    half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, i.uv.xy), 1); float3 dp1 = ddx(i.ws), dp2 = ddy(i.ws); float2 du = ddx(i.uv.xy), dv = ddy(i.uv.xy); float3 G = normalize(cross(dp2, dp1)); float3 T = normalize(dp1 * dv.y - dp2 * du.y + 1e-5), B = normalize(dp2 * du.x - dp1 * dv.x + 1e-5); N = normalize(N + (T * ts.x + B * ts.y) * .75);
                }
                half3 a = t.rgb * _Tint.rgb * lerp(.8, 1.2, vary) * lerp(.72, 1.25, leafy) * lerp(half3(1.12, 1, .75), half3(.92, 1, .95), frac(vary * 7));
                half ao = i.col.r; half4 c = HRLit(i, N, a, _Mapped > .5 ? .28 : .06, lerp(.22, 1, ao), 0, 0); Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float back = pow(saturate(dot(V, -L.direction)), 4) * .9 + .45 * saturate(-dot(N, L.direction) * .7 + .3); c.rgb += a * half3(1.15, 1.2, .35) * L.color * lerp(.25, 1, L.shadowAttenuation) * back * .42 * lerp(.25, 1, ao); return c;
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
