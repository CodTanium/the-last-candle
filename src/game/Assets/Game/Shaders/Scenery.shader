Shader "NewGame/Scenery"
{
    // Trees, plants, houses: photo lighting, wind, light through leaves, and a window around the hero.
    Properties { _Ever("Evergreen", Float) = 0 _Dry("Under a roof", Float) = 0 _BaseMap("Colour", 2D) = "white" {} [NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {} _BaseColor("Tint", Color) = (1,1,1,1) _Cutoff("Cutoff", Float) = 0 _Wind("Wind", Float) = 0 _Flutter("Flutter", Float) = 0 _Through("Light through", Float) = 0 _Smooth("Smooth", Float) = 0.15 _Round("Round normals", Float) = 0 _Vary("Colour variety", Float) = 0 _Window("Hero window", Float) = 1 _Root("Darker root", Float) = 0 _Mono("Own colour only", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Scenery.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST, _BaseColor; float _Cutoff, _Wind, _Flutter, _Through, _Smooth, _Round, _Vary, _Window, _Root, _Mono, _Dry, _Ever; CBUFFER_END
        struct A { float4 v : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float3 k : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
        V Common(A i)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float3 w = TransformObjectToWorld(i.v.xyz), root = TransformObjectToWorld(float3(0,0,0)); float h = max(0, w.y - root.y);
            float t = _Time.y; float gust = .5 + .5 * sin(t * .7 + dot(root.xz, float2(.09, .07))); float a = _Wind * h * h / (h + 3); w.x += a * (sin(t * 1.6 + root.x * .7 + root.z * .4) * .5 + gust * .8); w.z += a * cos(t * 1.3 + root.z * .8) * .45;
            w += _Flutter * sin(t * float3(5.1, 6.3, 4.4) + w.zxy * 3.1) * (.4 + gust); o.w = w; o.n = TransformObjectToWorldNormal(i.n); if (_Round > 0) o.n = normalize(lerp(o.n, normalize(w - root - float3(0, h * .35, 0) + float3(0, .4, 0)), _Round)); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
            o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.k = float3(nh(root.xz), ComputeFogFactor(TransformWorldToHClip(w).z), h); return o;
        }
        half4 Tex(V i) { half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); c.rgb = lerp(c.rgb, dot(c.rgb, half3(.35,.5,.15)) * 2.2, _Mono) * _BaseColor.rgb; if (_Cutoff > 0) clip(c.a - _Cutoff); return c; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            V vert(A i) { V o = Common(i); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half4 c = Tex(i); if (_Window > 0) HeroWindow(i.w, i.p.xy); float3 n = normalize(i.n);
                float3 tn = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)); float3 b = cross(n, i.t.xyz) * i.t.w; if (dot(i.t.xyz, i.t.xyz) > .1) n = normalize(tn.x * i.t.xyz + tn.y * b + tn.z * n); if (!front && _Round < .5) n = -n;
                half3 alb = c.rgb * lerp(1, .72 + .56 * float3(i.k.x, frac(i.k.x * 7.3), frac(i.k.x * 3.1)) , _Vary); alb *= lerp(1, saturate(.35 + i.k.z * 2.2), _Root); if (_Cutoff > 0) alb = Season(alb, i.k.x, _Root > .1 ? .35 : 1 - _Ever, _Root > .1 ? 1 : .25); _ngDry = _Dry; half3 col = LitScene(i.w, n, alb, _Smooth, 1, i.p, 0);
                if (_Through > 0) { Light m = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 vd = GetWorldSpaceNormalizeViewDir(i.w); col += alb * m.color * m.shadowAttenuation * _Through * (.25 + pow(saturate(dot(-vd, m.direction)), 3) * 1.5); }
                return half4(MixFog(col, i.k.y), 1);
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
            V vert(A i) { V o = Common(i); float4 p = TransformWorldToHClip(ApplyShadowBias(o.w, o.n, _LightDirection)); 
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.p = p; return o; }
            half4 frag(V i) : SV_Target { Tex(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i) { V o = Common(i); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { Tex(i); if (_Window > 0) HeroWindow(i.w, i.p.xy); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i) { V o = Common(i); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { Tex(i); if (_Window > 0) HeroWindow(i.w, i.p.xy); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
