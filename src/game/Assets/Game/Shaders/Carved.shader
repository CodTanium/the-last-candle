Shader "NewGame/Carved"
{
    // Old stone of Candlepeak (tools/blender/ruins.py). Colour R = shade in corners, G = shade of this block, B = moss or wind, A = 1 minus wear on edges (rich_pieces.py). The photo comes from three sides, so no block needs a UV map.
    Properties { [NoScaleOffset] _Map("Photo", 2D) = "gray" {} [NoScaleOffset] _Nrm("Relief", 2D) = "bump" {} [NoScaleOffset] _Rgh("Roughness, cracks", 2D) = "linearGrey" {} _Tint("Tint", Color) = (1,1,1,1) _Tint2("Second tint", Color) = (1,1,1,1) _Scale("Photos per metre", Float) = .4 _Relief("Relief", Float) = 1 _Moss("Moss", Float) = 0 _Smooth("Smooth", Float) = .15 _Window("Window", Float) = 1 _Wind("Wind", Float) = 0 _Through("Light through", Float) = 0 [HDR] _Glow("Glow", Color) = (0,0,0,0) _Metal("Metal", Float) = 0 _Local("Picture sticks to the object", Float) = 0 _Edge("Light edges", Float) = 0 _Fade("Fade", Float) = 0 _FadeY("Fade above", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Scenery.hlsl"
        TEXTURE2D(_Map); SAMPLER(sampler_Map); TEXTURE2D(_Nrm); TEXTURE2D(_Rgh);
        CBUFFER_START(UnityPerMaterial) float4 _Tint, _Tint2, _Glow; float _Scale, _Relief, _Moss, _Smooth, _Window, _Wind, _Through, _Metal, _Local, _Edge, _Fade, _FadeY; CBUFFER_END float _NGAsh;   // 1 = a burnt place: ash and soot lie where moss would grow, floors are darker (Fortress)
        struct A { float4 v : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        V Common(A i)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.w = TransformObjectToWorld(i.v.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c;
            if (_Wind > 0) { float t = _Time.y, k = _Wind * i.c.b * i.c.b; o.w += k * float3(sin(t * 1.4 + o.w.x * .5 + o.w.z * .3), sin(t * 2.3 + o.w.x * 1.7) * .5, cos(t * 1.1 + o.w.z * .6)); }
            o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o;
        }
        void Cut(float3 w, float2 px) { if (_Window > 0) HeroWindow(w, px); if (_Fade > 0) { float nz = frac(52.9829189 * frac(dot(floor(px), float2(.06711056, .00583715)))); clip(1 - _Fade * saturate((w.y - _FadeY) * 1.6 + .5) * 1.04 - nz); } }   // _Fade: a big building between the camera and the hero steps aside (Runtime/Veil.cs)
        #define S(u) SAMPLE_TEXTURE2D(_Map, sampler_Map, u).rgb
        #define N(u) UnpackNormalScale(SAMPLE_TEXTURE2D(_Nrm, sampler_Map, u), _Relief)
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Cut(i.w, i.p.xy); float3 w = i.w, n = normalize(i.n); if (!front) n = -n; float3 g = n, q = w, h = n; if (_Local > 0) { q = TransformWorldToObject(w) * length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)); h = normalize(TransformWorldToObjectDir(n)); }
                if (_Glow.a > 0 && _Smooth > .8)   // crystals and jewels: every face has its own light, edges burn, veins run inside
                {
                    float3 vd = GetWorldSpaceNormalizeViewDir(w), fn = normalize(cross(ddy(w), ddx(w))); if (dot(fn, vd) < 0) fn = -fn; float3 r = reflect(-vd, fn); Light l = GetMainLight(); half3 lo = _Tint.rgb, hi = _Tint2.rgb; float fr = pow(1 - saturate(dot(fn, vd)), 3), sky = saturate(r.y * .5 + .5), vein = smoothstep(.52, .6, nf(q.xy * 5 + q.z * 3)) * .5 + nf(q.zy * 1.7 + q.x) * .6;
                    half3 c = lo * (.18 + .55 * i.c.g) + hi * (sky * sky * .55 + fr * .9) * (.4 + .8 * i.c.g) + lerp(lo, hi, .5) * vein * _Glow.rgb * .55 + l.color * pow(saturate(dot(r, l.direction)), 40) * 1.6 + hi * saturate(dot(fn, l.direction)) * l.color * .22; return half4(MixFog(c, i.fog), 1);
                }
                if (_Glow.a > 0) { float f = .82 + .18 * sin(_Time.y * 9 + i.c.g * 40 + w.y * 6) * sin(_Time.y * 5.3 + i.c.g * 17); return half4(MixFog(_Glow.rgb * lerp(1, f, saturate(_Glow.a - .5) * 2) * (.35 + 1.1 * i.c.g) * lerp(_Tint.rgb, _Tint2.rgb, i.c.g), i.fog), 1); }
                float3 b = pow(abs(h), 5); b /= b.x + b.y + b.z; float k = _Scale; float2 off = floor(i.c.g * 37) * float2(.37, .61);   // every block cuts its own piece out of the photo
                half3 a = S(q.zy * k + off) * b.x + S(q.xz * k + off) * b.y + S(q.xy * k + off) * b.z; half3 t = N(q.zy * k + off) * b.x + N(q.xz * k + off) * b.y + N(q.xy * k + off) * b.z;
                // near by, the same stone is seen a second time, four times finer: grain and small cracks where the photo alone would be soft
                float close = saturate(1.6 - length(w - GetCameraPositionWS()) / 30); if (close > 0 && k < 1.2) { float3 qx = ddx(q), qy = ddy(q); float2 du, dv, dd; if (b.y > .5) { dd = q.xz; du = qx.xz; dv = qy.xz; } else if (b.x > b.z) { dd = q.zy; du = qx.zy; dv = qy.zy; } else { dd = q.xy; du = qx.xy; dv = qy.xy; } float f = k * 4.3; half3 fa = SAMPLE_TEXTURE2D_GRAD(_Map, sampler_Map, dd * f + off, du * f, dv * f).rgb; half av = dot(SAMPLE_TEXTURE2D_LOD(_Map, sampler_Map, dd, 12).rgb, half3(.3,.55,.15)); a *= lerp(1, clamp(dot(fa, half3(.3,.55,.15)) / max(av, .02), .45, 1.7), .5 * close); t.xy += UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Nrm, sampler_Map, dd * f + off, du * f, dv * f), _Relief * .6).xy * close; }
                float big = nf(q.xz * .23 + q.y * .31), fine = nf(q.xz * 2.7 + q.y * 1.9), lum = dot(a, half3(.3,.55,.15)); a = lerp(a, dot(a, half3(.3,.55,.15)), .35) * 2 * lerp(_Tint.rgb, _Tint2.rgb, saturate(i.c.g * .75 + (big - .45) * .9)) * lerp(.72, 1.22, i.c.g);
                float3 u = abs(h.y) > .9 ? float3(1,0,0) : normalize(cross(float3(0,1,0), h)), v = cross(h, u); if (_Local > 0) { u = TransformObjectToWorldDir(u); v = TransformObjectToWorldDir(v); } n = normalize(t.x * u + t.y * v + max(t.z, .3) * n);
                float ao = saturate(i.c.r * 1.9 + .08); a *= lerp(1, .74, _NGAsh * smoothstep(.7, .95, g.y)); a *= lerp(half3(.3,.26,.2), 1, saturate(ao * 1.25)); a *= lerp(.78, 1.08, fine * 1.1); float sm = _Smooth * lerp(1, saturate(.55 + lum * 2.1), _Local); if (_Edge > 0) { float e = saturate((1 - i.c.a) * (.55 + fine * 1.5)) * _Edge; a = lerp(a, a * 1.55 + .035, e); sm = lerp(sm, saturate(sm + .12), e); }
                #define R(u) SAMPLE_TEXTURE2D(_Rgh, sampler_Map, u).rg
                half2 rg = R(q.zy * k + off) * b.x + R(q.xz * k + off) * b.y + R(q.xy * k + off) * b.z; float hole = saturate((.5 - rg.g) * 2.4), stain = nw(q.xz * .19 + q.y * .27); sm = saturate(1 - (1 - sm) * (.42 + 1.16 * rg.r) * lerp(.9, 1.08, stain * 1.6)); a *= lerp(1, half3(.62,.58,.54), hole * .75) * lerp(.9, 1.12, stain * 1.5); ao *= 1 - hole * .45;   // roughness map: cracks are dull and dark, worn tops shine
                if (_Moss > 0) { float m = smoothstep(.44, .72, g.y * .42 + i.c.b * .42 + (nf(w.xz * .7 + w.y * .6 + 31) - .45) * 1.25 + (fine - .45) * .35 + (1 - ao) * .08) * saturate(_Moss); half3 mo = lerp(lerp(half3(.03,.05,.008), half3(.15,.19,.025), saturate(fine * 1.5 - .2)), lerp(half3(.022,.021,.023), half3(.105,.098,.096), saturate(fine * 1.5 - .2)), _NGAsh) * lerp(.7, 1.25, nf(w.xz * 9 + w.y * 7)); a = lerp(a, mo * lerp(.6, 1, ao), m); n = normalize(lerp(n, g + .5 * float3(nf(w.xz * 14) - .45, 0, nf(w.zx * 14 + 5) - .45), m * .8)); sm = lerp(sm, .04, m); }
                _ngPuddle = 0; _ngMetal = _Metal; half3 col = LitScene(w, n, a, sm, ao, i.p, 0);
                if (_Through > 0) { Light l = GetMainLight(TransformWorldToShadowCoord(w)); float3 vd = GetWorldSpaceNormalizeViewDir(w); col += a * l.color * l.shadowAttenuation * _Through * (.3 + pow(saturate(dot(-vd, l.direction)), 3) * 1.3); }
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            V vert(A i) { V o = Common(i); o.p = TransformWorldToHClip(ApplyShadowBias(o.w, o.n, _LightDirection));
                #if UNITY_REVERSED_Z
                o.p.z = min(o.p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.p.z = max(o.p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { Cut(i.w, i.p.xy); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { Cut(i.w, i.p.xy); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
