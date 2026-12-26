Shader "NewGame/Carved"
{
    // Old stone of Candlepeak (tools/blender/ruins.py). Colour R = shade in corners, G = shade of this block, B = moss or wind. The photo comes from three sides, so no block needs a UV map.
    Properties { [NoScaleOffset] _Map("Photo", 2D) = "gray" {} [NoScaleOffset] _Nrm("Relief", 2D) = "bump" {} _Tint("Tint", Color) = (1,1,1,1) _Tint2("Second tint", Color) = (1,1,1,1) _Scale("Photos per metre", Float) = .4 _Relief("Relief", Float) = 1 _Moss("Moss", Float) = 0 _Smooth("Smooth", Float) = .15 _Window("Window", Float) = 1 _Wind("Wind", Float) = 0 _Through("Light through", Float) = 0 [HDR] _Glow("Glow", Color) = (0,0,0,0) _Metal("Metal", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Scenery.hlsl"
        TEXTURE2D(_Map); SAMPLER(sampler_Map); TEXTURE2D(_Nrm);
        CBUFFER_START(UnityPerMaterial) float4 _Tint, _Tint2, _Glow; float _Scale, _Relief, _Moss, _Smooth, _Window, _Wind, _Through, _Metal; CBUFFER_END
        struct A { float4 v : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        V Common(A i)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.w = TransformObjectToWorld(i.v.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c;
            if (_Wind > 0) { float t = _Time.y, k = _Wind * i.c.b * i.c.b; o.w += k * float3(sin(t * 1.4 + o.w.x * .5 + o.w.z * .3), sin(t * 2.3 + o.w.x * 1.7) * .5, cos(t * 1.1 + o.w.z * .6)); }
            o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o;
        }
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); if (_Window > 0) HeroWindow(i.w, i.p.xy); float3 w = i.w, n = normalize(i.n); if (!front) n = -n; float3 g = n;
                if (_Glow.a > 0) { float f = .82 + .18 * sin(_Time.y * 9 + i.c.g * 40 + w.y * 6) * sin(_Time.y * 5.3 + i.c.g * 17); return half4(MixFog(_Glow.rgb * lerp(1, f, saturate(_Glow.a - .5) * 2) * (.35 + 1.1 * i.c.g) * lerp(_Tint.rgb, _Tint2.rgb, i.c.g), i.fog), 1); }
                float3 b = pow(abs(n), 5); b /= b.x + b.y + b.z; float k = _Scale; float2 off = floor(i.c.g * 37) * float2(.37, .61);   // every block cuts its own piece out of the photo
                half3 a = S(w.zy * k + off) * b.x + S(w.xz * k + off) * b.y + S(w.xy * k + off) * b.z; half3 t = N(w.zy * k + off) * b.x + N(w.xz * k + off) * b.y + N(w.xy * k + off) * b.z;
                float big = nf(w.xz * .23 + w.y * .31), fine = nf(w.xz * 2.7 + w.y * 1.9); a = lerp(a, dot(a, half3(.3,.55,.15)), .35) * 2 * lerp(_Tint.rgb, _Tint2.rgb, saturate(i.c.g * .75 + (big - .45) * .9)) * lerp(.72, 1.22, i.c.g);
                float3 u = abs(n.y) > .9 ? float3(1,0,0) : normalize(cross(float3(0,1,0), n)), v = cross(n, u); n = normalize(t.x * u + t.y * v + max(t.z, .3) * n);
                float ao = saturate(i.c.r * 1.9 + .08); a *= lerp(half3(.3,.26,.2), 1, saturate(ao * 1.25)); a *= lerp(.78, 1.08, fine * 1.1); float sm = _Smooth;
                if (_Moss > 0) { float m = smoothstep(.44, .72, g.y * .42 + i.c.b * .42 + (nf(w.xz * .7 + w.y * .6 + 31) - .45) * 1.25 + (fine - .45) * .35 + (1 - ao) * .08) * saturate(_Moss); half3 mo = lerp(half3(.03,.05,.008), half3(.15,.19,.025), saturate(fine * 1.5 - .2)) * lerp(.7, 1.25, nf(w.xz * 9 + w.y * 7)); a = lerp(a, mo * lerp(.6, 1, ao), m); n = normalize(lerp(n, g + .5 * float3(nf(w.xz * 14) - .45, 0, nf(w.zx * 14 + 5) - .45), m * .8)); sm = lerp(sm, .04, m); }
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
            half4 frag(V i) : SV_Target { if (_Window > 0) HeroWindow(i.w, i.p.xy); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { if (_Window > 0) HeroWindow(i.w, i.p.xy); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
