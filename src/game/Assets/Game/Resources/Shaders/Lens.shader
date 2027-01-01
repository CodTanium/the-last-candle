// Runtime/Lens.cs.  Pass 0, 1: ambient occlusion by horizon angles (GTAO: Jimenez, Activision, SIGGRAPH 2016), at half size and then smoothed along the depth.
Shader "TypeO/Lens"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _Lens;   // x radius in metres, y strength, z slices, w metres to pixels at 1 m
        float3 At(float2 uv) { return ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP); }
        float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
        ENDHLSL
        Pass
        {
            Name "Occlusion"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                if (raw < 1e-6) return 1;
                #else
                if (raw > .999999) return 1;
                #endif
                float z = LinearEyeDepth(raw, _ZBufferParams); if (z > 110) return 1; float3 P = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP), V = normalize(_WorldSpaceCameraPos - P), N = SampleSceneNormals(uv); P += N * z * .0015;
                float2 px = _ScreenParams.zw - 1, asp = float2(px.x, px.y); float R = _Lens.x, rad = clamp(R * _Lens.w / z, 4, 120); int2 q = int2(i.positionCS.xy) & 3; float jit = ((q.x * 5 + q.y * 11) & 15) / 16.0, jit2 = ((q.x * 7 + q.y * 3) & 15) / 16.0; int S = (int)_Lens.z; float vis = 0;
                for (int s = 0; s < S; s++)
                {
                    float phi = (s + jit) * PI / S; float2 w = float2(cos(phi), sin(phi)); float2 e = w * asp * 2; float3 D = normalize(ComputeWorldSpacePosition(uv + e, raw, UNITY_MATRIX_I_VP) - ComputeWorldSpacePosition(uv - e, raw, UNITY_MATRIX_I_VP));   // the way of this slice in the world
                    float3 O = D - dot(D, V) * V, ax = normalize(cross(D, V)), pn = N - ax * dot(N, ax); float len = max(length(pn), 1e-4), cn = clamp(dot(pn, V) / len, -1, 1), g = sign(dot(O, pn)) * acos(cn), sg = sin(g);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float hz = -1; for (int t = 0; t < 5; t++) { float f = (t + .35 + jit2 * .65) / 5; float2 u = uv + w * asp * k * (f * f * rad + 1.3); float3 d = At(u) - P; float l2 = dot(d, d); float c = dot(d, V) * rsqrt(max(l2, 1e-6)); hz = max(hz, lerp(-1, c, saturate(1.15 - l2 / (R * R)))); }
                        float h = g + clamp(k * acos(clamp(hz, -1, 1)) - g, -HALF_PI, HALF_PI); vis += len * (cn + 2 * h * sg - cos(2 * h - g)) * .25;
                    }
                }
                return lerp(pow(saturate(vis / S), _Lens.y), 1, saturate((z - 80) / 30));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Smooth"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, ts = _BlitTexture_TexelSize.xy, b = (floor(uv / ts - .5) + .5) * ts; float z = Eye(uv), sum = 0, ws = 0;
                for (int y = -1; y <= 2; y++) for (int x = -1; x <= 2; x++) { float2 q = b + float2(x, y) * ts; float w = 1 / (.015 + abs(Eye(q) - z) / max(z, 1) * 12); sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, q, 0).r * w; ws += w; }
                return sum / ws;
            }
            ENDHLSL
        }
    }
}
