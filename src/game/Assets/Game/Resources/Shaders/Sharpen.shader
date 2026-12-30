// Sharpens the finished picture (Runtime/Picture.cs). It follows the idea of contrast adaptive sharpening: much where the picture is soft, little where an edge is already hard, so there are no bright lines round things.
Shader "TypeO/Sharpen"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _Sharp;   // x strength 0..1, y step in pixels (the render scale)
            float3 Tex(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb; }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 uv = i.texcoord, s = _BlitTexture_TexelSize.xy * _Sharp.y;
                float3 c = Tex(uv), n = Tex(uv + float2(0, s.y)), d = Tex(uv - float2(0, s.y)), e = Tex(uv + float2(s.x, 0)), w = Tex(uv - float2(s.x, 0));
                float3 lo = min(c, min(min(n, d), min(e, w))), hi = max(c, max(max(n, d), max(e, w)));
                float3 a = sqrt(saturate(min(lo, 1 - min(hi, 1)) / max(hi, 1e-4))); float3 k = -a * lerp(0.125, 0.2, _Sharp.x) * step(0.001, _Sharp.x);
                return half4(clamp((c + (n + d + e + w) * k) / (1 + 4 * k), 0, max(hi * 1.12, c)), 1);
            }
            ENDHLSL
        }
    }
}
