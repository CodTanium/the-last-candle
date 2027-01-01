// The air (Runtime/Atmosphere.cs): pass 0 marches through the ground fog at half size, pass 1 puts it over the picture together with four layers of rain or snow.
// Fog that gets thinner with height, one octave of noise moved by the wind, light phase toward the sun: after Assassin's Creed 4 (Wronski, SIGGRAPH 2014) and Inigo Quilez.
// Rain in four layers at their own distance, speed and size, hidden by what stands before them: after Remember Me (Lagarde 2012).
Shader "TypeO/Atmosphere"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        TEXTURE2D(_AirNoise); SAMPLER(sampler_AirNoise);
        float4 _AirFog;      // density at the ground, falloff with height, height of the ground, amount of noise
        float4 _AirColor;    // light of the sky in the fog; w = haze everywhere
        float4 _AirSun;      // light of the sun or moon in the fog; w = how much it points toward the sun
        float4 _AirWind;     // way the wind has gone (x, z), time, slant of the rain
        float4 _AirHero;     // where the hero stands, radius of the clear air
        float4 _AirFall;     // rain, snow, brightness of the drops, gusts
        float4 _AirFallColor;
        float4 _AirLampAt[16], _AirLampColor[16]; int _AirLamps;

        float3 WorldAt(float2 uv, float raw) { return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); }
        float RawFar() { return UNITY_REVERSED_Z ? 0.0 : 1.0; }
        ENDHLSL

        Pass
        {
            Name "Fog"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS
            #define STEPS 32
            float _NGCanopy; float Lobe(float mu, float g) { return (1.0 - g * g) / (4.0 * pow(abs(1.0 + g * g - 2.0 * g * mu), 1.5)); }   // Henyey and Greenstein: how much light goes on in this direction

            float Thick(float3 p)
            {
                float h = max(p.y - _AirFog.z, -1.0); float2 w = _AirWind.xy;
                float a = SAMPLE_TEXTURE2D_LOD(_AirNoise, sampler_AirNoise, (p.xz + w) * 0.031 + p.y * 0.021, 0).r, b = SAMPLE_TEXTURE2D_LOD(_AirNoise, sampler_AirNoise, (p.xz * float2(0.93, 1.07) + w * 1.7) * 0.083 - p.y * 0.05, 0).g;
                float n = saturate((a * 0.68 + b * 0.32 - 0.36) * 2.6);   // banks of fog with holes between them
                float d = _AirFog.x * exp(-h * _AirFog.y * lerp(1.0, 1.5 - n, _AirFog.w)) * lerp(1.0, n * 1.9, _AirFog.w) * saturate((p.y - _AirFog.z + 7.5) * 0.2);   // nothing hangs far below the feet: a chasm or a lava sea stays clear
                float3 q = p - _AirHero.xyz; float near = dot(q.xz, q.xz) / (_AirHero.w * _AirHero.w);
                return d * (1.0 - 0.8 * exp(-near)) + _AirColor.w;   // the hero keeps clear air around him
            }

            // light of a lamp gathered along the ray, exact (no steps, no noise): integral of 1 / (r * r + e)
            float Gather(float3 o, float3 d, float far, float3 at) { float3 q = o - at; float b = dot(d, q), c = dot(q, q) + 0.12, s = rsqrt(max(c - b * b, 1e-3)); return s * (atan((far + b) * s) - atan(b * s)); }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float raw = SampleSceneDepth(uv); float3 end = WorldAt(uv, raw), o = _WorldSpaceCameraPos; float3 d = end - o; float far = length(d); d /= far; far = min(far, 140.0);
                float top = _AirFog.z + 5.5 / max(_AirFog.y, 0.05) * 0.8, t0 = 0.0, t1 = far;   // only the part of the ray inside the fog
                if (o.y > top) t0 = d.y < -1e-4 ? (top - o.y) / d.y : far; else if (d.y > 1e-4) t1 = min(far, (top - o.y) / d.y);
                int2 px = int2(i.positionCS.xy) & 3; float j = frac((px.x * 5 + px.y * 11) / 16.0 + 0.03125); float3 sum = 0; float T = 1.0; Light sun = GetMainLight();
                float mu = dot(d, sun.direction), phase = 0.32 + _AirSun.w * (0.62 * Lobe(mu, 0.68) + 0.38 * Lobe(mu, -0.25));   // two lobes: bright toward the sun, and a soft one back to the eye, or a camera that looks down would never see a beam
                if (t1 > t0)
                {
                    float dt = (t1 - t0) / STEPS;
                    for (int k = 0; k < STEPS; k++)
                    {
                        float3 p = o + d * (t0 + (k + j) * dt); float a = Thick(p); float s = 1.0;
                        #if defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS)
                        s = MainLightRealtimeShadow(TransformWorldToShadowCoord(p)); s = lerp(s, 1.0, saturate((length(p - o) - 60.0) / 20.0));
                        #endif
                        if (_NGCanopy > 0.01) { float2 q = p.xz - sun.direction.xz / max(sun.direction.y, 0.25) * (p.y - 14.0) + float2(sin(_AirWind.z * 0.5), cos(_AirWind.z * 0.37)) * 0.28; float hole = SAMPLE_TEXTURE2D_LOD(_AirNoise, sampler_AirNoise, q * 0.052, 0).r * 0.6 + SAMPLE_TEXTURE2D_LOD(_AirNoise, sampler_AirNoise, q * 0.13, 0).g * 0.4; s *= lerp(1.0, smoothstep(0.50, 0.62, hole) * 3.2, _NGCanopy); }   // beams through the leaves

                        float e = exp(-a * dt); sum += T * (1.0 - e) * (_AirColor.rgb + _AirSun.rgb * phase * s); T *= e;
                    }
                }
                float3 lamps = 0;
                for (int l = 0; l < _AirLamps; l++) { float3 at = _AirLampAt[l].xyz; float r = _AirLampAt[l].w; float3 q = at - o; float along = clamp(dot(q, d), 0.0, far); float off = length(o + d * along - at); float k = saturate(1.0 - off / r); if (k > 0.0) lamps += _AirLampColor[l].rgb * Gather(o, d, far, at) * k * k; }
                return half4(sum + lamps * lerp(1.0, T, 0.5), T);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Over the picture"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float2 Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

            // one curtain of rain: streaks in cells, on a sheet that hangs in the world at this distance
            float Rain(float2 p, float size, float speed, float seed, float2 px)
            {
                p.x += p.y * _AirWind.w; float2 c = float2(0.55, 5.2) * size; float col = floor(p.x / c.x); float2 r = Hash(float2(col, seed)); float y = p.y / c.y + _AirWind.z * speed * (0.85 + 0.3 * r.x) / c.y + r.y * 17.0; float row = floor(y); float2 q = Hash(float2(col * 1.7 + seed, row));
                float x = (frac(p.x / c.x) - 0.15 - 0.7 * q.x) * c.x, w = max(0.011 * size, px.x * 0.75), len = 0.22 + 0.3 * q.y, f = frac(y) - 0.1; float body = smoothstep(0.0, 0.05, f) * smoothstep(len, len * 0.35, f);
                return saturate(1.0 - abs(x) / w) * body * step(q.y, 0.72) * saturate(0.011 * size / w * 1.6);
            }
            // one curtain of snow: soft flakes that sway; the near ones are large and out of focus
            float Snow(float2 p, float size, float speed, float seed, float soft)
            {
                p.x += p.y * _AirWind.w * 1.6; p.y += _AirWind.z * speed; float2 c = 1.25 * size; float2 id = floor(p / c); float2 q = Hash(id + seed * 7.0); float2 f = (frac(p / c) - 0.5) * c; f -= (q - 0.5) * c * 0.62; f.x += sin(_AirWind.z * (0.7 + q.x) + q.y * 6.28) * 0.12 * size;
                float r = size * (0.018 + 0.034 * q.y); return smoothstep(r * (1.0 + soft), r * (1.0 - soft) * 0.55, length(f)) * step(q.x, 0.8);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float raw = SampleSceneDepth(uv), z = LinearEyeDepth(raw, _ZBufferParams);
                // fog: 4 x 4 pixels of the small picture that lie at the same depth (hides the pattern of the steps, keeps the edges)
                float2 ts = _BlitTexture_TexelSize.xy, base = (floor(uv / ts - 0.5) + 0.5) * ts; half4 sum = 0; float ws = 0;
                for (int y = -1; y <= 2; y++) for (int x = -1; x <= 2; x++) { float2 q = base + float2(x, y) * ts; float zz = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams); float w = 1.0 / (0.02 + abs(zz - z) / max(z, 1.0) * 6.0); sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, q, 0) * w; ws += w; }
                half4 fog = sum / ws; float3 col = fog.rgb * (1.0 + (InterleavedGradientNoise(i.positionCS.xy, 0) - 0.5) * 0.03); float T = fog.a;
                if (_AirFall.x + _AirFall.y > 0.003)
                {
                    float3 o = _WorldSpaceCameraPos, end = WorldAt(uv, RawFar()); float3 d = normalize(end - o), fw = -UNITY_MATRIX_V[2].xyz, rt = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz; d /= max(dot(d, fw), 0.05); float a = 0.0;
                    const float at[4] = { 5.0, 10.5, 17.0, 27.0 }; const float big[4] = { 0.62, 0.9, 1.25, 1.9 }; const float see[4] = { 0.30, 0.5, 0.62, 0.55 };
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float D = at[k]; float3 p = o + d * D; float2 s = float2(dot(p, rt), dot(p, up)); float show = saturate((z - D) * 0.6) * see[k]; float2 px = fwidth(s);
                        float gust = lerp(1.0, saturate(SAMPLE_TEXTURE2D_LOD(_AirNoise, sampler_AirNoise, s * 0.018 + float2(_AirWind.z * 0.045 * (1 + k * 0.3), k * 0.37), 0).r * 2.4 - 0.45), _AirFall.w);
                        a += show * gust * (_AirFall.x > 0.003 ? Rain(s, big[k], 15.0 + 2.0 * k, k * 3.1 + 1.0, px) * _AirFall.x : 0.0);
                        a += show * lerp(1.0, gust, 0.7) * (_AirFall.y > 0.003 ? (Snow(s, big[k], 1.5 + 0.35 * k, k * 5.3 + 2.0, k == 0 ? 0.9 : 0.55) + Snow(s * 1.13 + 3.7, big[k] * 0.7, 1.9 + 0.3 * k, k * 2.9 + 9.0, 0.6)) * _AirFall.y : 0.0);
                    }
                    a = saturate(a * _AirFall.z); col = col * (1.0 - a) + _AirFallColor.rgb * a; T *= 1.0 - a;
                }
                return half4(col, T);
            }
            ENDHLSL
        }
    }
}
