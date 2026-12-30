// Runtime/Lens.cs.  Pass 0, 1: ambient occlusion by horizon angles (GTAO: Jimenez, Activision, SIGGRAPH 2016), at half size and then smoothed along the depth.
// Pass 2: motion blur only for what moves on the screen by itself (swords, monsters, a roll): the ground stays sharp while the camera follows the hero.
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
        Pass
        {
            Name "Motion"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D_X(_LensMotion); float4x4 _LensWas, _LensNow; float4 _LensBlur;   // x shutter, y longest smear (part of the height), z 1 = show the mask
            float2 Seen(float4x4 m, float3 p) { float4 c = mul(m, float4(p, 1)); return c.xy / c.w * .5 + .5; }
            // xy = way over the screen since the last picture, z = 1 when the thing itself moves and not only the camera
            float3 Way(float2 uv) { float2 v = SAMPLE_TEXTURE2D_X_LOD(_LensMotion, sampler_PointClamp, uv, 0).xy; float3 p = At(uv); float2 c = Seen(_LensNow, p) - Seen(_LensWas, p); float2 d = (v - c) * _ScreenParams.xy; return float3(v, step(1.2, dot(d, d))); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; half4 src = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0); float2 st = _LensBlur.y * .45 * float2(_ScreenParams.y / _ScreenParams.x, 1); float jit = InterleavedGradientNoise(i.positionCS.xy, 0);
                float3 own = Way(uv); float2 best = own.xy * own.z; float bl = dot(best, best);
                for (int k = 0; k < 8; k++) { float a = (k + jit) * .7854; float3 w = Way(uv + float2(cos(a), sin(a)) * st * (k & 1 ? 1 : .5)); float l = dot(w.xy, w.xy) * w.z; if (l > bl) { bl = l; best = w.xy; } }
                float2 v = best * _LensBlur.x; float len = length(v * float2(_ScreenParams.x / _ScreenParams.y, 1)); if (len * _ScreenParams.y < 1.5) return src; v *= min(1, _LensBlur.y / len); if (_LensBlur.z > .5) return half4(own.z, len * 30, 0, 1);
                float z = Eye(uv); half3 sum = src.rgb; float ws = 1; const int T = 11;
                for (int t = 0; t < T; t++) { float f = (t + jit) / T - .5; float2 q = uv + v * f; if (any(q != saturate(q))) continue; float3 w = Way(q); float zz = Eye(q); float k2 = own.z > .5 ? 1 : w.z * step(zz, z + .3); sum += lerp(src.rgb, SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, q, 0).rgb, k2); ws += 1; }
                return half4(sum / ws, src.a);
            }
            ENDHLSL
        }
    }
}
