// Roads, areas and routes of the map. Every piece of road is one quad that carries its own length and half width, so ends and joins are round and edges stay smooth at any size.
Shader "HR/MapLine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Frame ("Visible part: centre, half size", Vector) = (0,0,100000,100000)
        _Radius ("Corner radius", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8 _Stencil ("Stencil ID", Float) = 0 _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255 _StencilReadMask ("Stencil Read Mask", Float) = 255 _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 at : TEXCOORD0; float2 size : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 at : TEXCOORD0; nointerpolation float2 size : TEXCOORD1; float2 local : TEXCOORD2; };
            float4 _Frame; float _Radius;
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.at = v.at; o.size = v.size; o.local = v.vertex.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d = length(float2(i.at.x - clamp(i.at.x, 0, i.size.x), i.at.y)) - i.size.y;
                float edge = saturate(.5 - d / max(1e-4, fwidth(d)));
                float2 q = abs(i.local - _Frame.xy) - _Frame.zw + _Radius;
                float r = length(max(q, 0)) + min(max(q.x, q.y), 0) - _Radius;
                float clipped = saturate(.5 - r / max(1e-4, fwidth(r)));
                return fixed4(i.color.rgb, i.color.a * edge * clipped);
            }
            ENDCG
        }
    }
}
