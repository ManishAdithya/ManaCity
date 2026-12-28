// Copies the wet-road reflection and drops broken numbers, which would otherwise spread through the smaller copies as black blocks.
Shader "HR/Clean"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            Texture2D<float4> _Raw; float4 _RawSize;
            float4 vert(uint id : SV_VertexID) : SV_Position { return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, .5, 1); }
            bool Bad(float3 c) { return any((asuint(c) & 0x7fffffff) >= 0x7f800000); }
            float4 frag(float4 p : SV_Position) : SV_Target
            {
                int2 q = int2(p.xy), top = int2(_RawSize.xy) - 1; float3 c = _Raw.Load(int3(q, 0)).rgb; if (!Bad(c)) return float4(clamp(c, 0, 64), 1);
                float3 sum = 0; float n = 0; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float3 s = _Raw.Load(int3(clamp(q + int2(x, y), 0, top), 0)).rgb; if (!Bad(s)) { sum += clamp(s, 0, 64); n++; } }
                return float4(sum / max(n, 1), 1);
            }
            ENDHLSL
        }
    }
}
