Shader "NewGame/Land"
{
    // The mountain: grass, earth, rock and snow by slope, height and painted colour. Rock is projected from three sides, so cliffs never stretch.
    Properties { [NoScaleOffset] _Grass("Grass", 2D) = "green" {} [NoScaleOffset] _GrassN("Grass normal", 2D) = "bump" {} [NoScaleOffset] _Dirt("Earth", 2D) = "gray" {} [NoScaleOffset] _Rock("Rock", 2D) = "gray" {} [NoScaleOffset] _RockN("Rock normal", 2D) = "bump" {} [NoScaleOffset] _Snow("Snow", 2D) = "white" {} [NoScaleOffset] _PaveR("Paving roughness", 2D) = "linearGrey" {} [NoScaleOffset] _DirtR("Earth roughness", 2D) = "linearGrey" {} [NoScaleOffset] _Pave("Paving", 2D) = "gray" {} [NoScaleOffset] _PaveN("Paving normal", 2D) = "bump" {} _SnowAt("Snow height", Float) = 38 _Lush("Lush: deep green, moss", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Scenery.hlsl"
        TEXTURE2D(_Grass); TEXTURE2D(_GrassN); TEXTURE2D(_Dirt); TEXTURE2D(_Rock); TEXTURE2D(_RockN); TEXTURE2D(_Snow); TEXTURE2D(_Pave); TEXTURE2D(_PaveN); TEXTURE2D(_PaveR); TEXTURE2D(_DirtR); SAMPLER(sampler_Grass);
        CBUFFER_START(UnityPerMaterial) float _SnowAt; float _Lush; CBUFFER_END
        struct A { float4 v : POSITION; float3 n : NORMAL; float4 c : COLOR; };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float fog : TEXCOORD3; };
        V Common(A i) { V o; o.w = TransformObjectToWorld(i.v.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
        #define S(t,u) SAMPLE_TEXTURE2D(t, sampler_Grass, u)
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
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), w = i.w; float far = saturate((length(w.xz) - 60) / 120); float m1 = nf(w.xz * .06), m2 = nf(w.xz * .35 + 40);
                half3 gr = lerp(Untiled(TEXTURE2D_ARGS(_Grass, sampler_Grass), w.xz * .28, w.xz), S(_Grass, w.xz * .043).rgb, .35 + .45 * far) * 1; gr = lerp(gr, dot(gr, half3(.3,.6,.1)), .55) * lerp(half3(.5,.6,.3), half3(.95,.86,.48), smoothstep(.25, .7, m1)); half wet = 0; if (_Lush > 0) { half3 lf = S(_Grass, w.xz * .23).rgb, lb = S(_Grass, w.zx * .071 + .37).rgb; half v = dot(lf, half3(.4,.5,.1)); lf = lerp(lf, lb, .3) * lerp(half3(1.05,.86,.62), half3(.78,.98,.55), smoothstep(.25,.7,m1)) * 1.55; half mk = smoothstep(.40, .62, m2 * .55 + m1 * .45 + (nf(w.xz * 2.3 + 11) - .45) * .5 + i.c.b * .12); half3 mossy = lerp(half3(.028,.075,.03), half3(.13,.24,.045), smoothstep(.2,.8, nf(w.xz * 6 + 3) * .7 + v * 1.3)) * (.6 + 1.6 * v); gr = lerp(lf, mossy, mk * .85); wet = (1 - mk) * .22 + .06; } if (_Lush < .5) { float yr = nf(w.xz * .4 + 17); half3 dr = dot(gr, half3(.3,.6,.1)) * lerp(half3(1.35,1.08,.55), half3(1.5,1.0,.42), yr); gr = lerp(gr, dr, saturate(_NGYear.y * .95 + _NGYear.x * .25 * yr)); gr *= lerp(1, half3(.86,1.16,.78), _NGYear.z); } half3 gn = UnpackNormalScale(S(_GrassN, w.xz * .28), .8 * (1 - far));
                half3 di = Untiled(TEXTURE2D_ARGS(_Dirt, sampler_Grass), w.xz * .22, w.xz + 40) * half3(1.0, .93, .82) * 1.12 * lerp(.55, 1.25, nf(w.xz * 1.6 + 7)) * lerp(.8, 1.1, m2); float3 b = pow(abs(n), 4); b /= b.x + b.y + b.z; float rs = lerp(.13, .035, far);
                half3 ro = S(_Rock, w.zy * rs).rgb * b.x + S(_Rock, w.xz * rs).rgb * b.y + S(_Rock, w.xy * rs).rgb * b.z; ro *= lerp(half3(.8,.82,.84), half3(1.12,1.0,.84), nf(float2(w.y * .16, w.x * .02 + w.z * .02))) * 1.25;
                half3 rn = UnpackNormalScale(S(_RockN, w.zy * rs), 1.3) * b.x + UnpackNormalScale(S(_RockN, w.xz * rs), 1.3) * b.y + UnpackNormalScale(S(_RockN, w.xy * rs), 1.3) * b.z;
                half3 pa = S(_Pave, w.xz * .2).rgb * lerp(.8, 1.3, m2) * half3(1.32, 1.24, 1.1); half3 pn = UnpackNormalScale(S(_PaveN, w.xz * .2), 1.5); float close = saturate(1.6 - length(w - GetCameraPositionWS()) / 30); half3 fr = UnpackNormalScale(S(_RockN, w.xz * .62), .9), fc = S(_Rock, w.xz * .62).rgb; half fl = clamp(dot(fc, half3(.3,.55,.15)) / max(.02, dot(SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Grass, w.xz, 12).rgb, half3(.3,.55,.15))), .5, 1.6); pa *= lerp(1, fl, .5 * close); pn.xy += fr.xy * .5 * close; di *= lerp(1, fl, .6 * close); float mo = smoothstep(.5, .72, nf(w.xz * .55 + 90) + (nf(w.xz * 5) - .45) * .5); pa = lerp(pa, gr * .95, mo * .75);
                float steep = smoothstep(.78, .62, n.y + (m2 - .45) * .25), dirt = smoothstep(.35, .65, i.c.r + (m2 - .45) * .7), pave = smoothstep(.4, .6, i.c.g + (m2 - .45) * .35), snow = smoothstep(-6, 8, w.y - _SnowAt + (m1 - .45) * 30) * smoothstep(.45, .7, n.y);
                half2 pr = SAMPLE_TEXTURE2D(_PaveR, sampler_Grass, w.xz * .2).rg, dr2 = SAMPLE_TEXTURE2D(_DirtR, sampler_Grass, w.xz * .22).rg; float stain = nw(w.xz * .13 + 3); pa *= lerp(1, half3(.6,.56,.5), saturate((.5 - pr.g) * 2.2) * .7) * lerp(.88, 1.12, stain * 1.6); di *= lerp(1, .68, saturate((.5 - dr2.g) * 2)) * lerp(.86, 1.12, stain * 1.6); half3 alb = lerp(gr, di, dirt); half3 tn = lerp(gn, normalize(half3(fr.xy * close, 1)), dirt * .8); float sm = saturate(.10 + dirt * (.5 - dr2.r) * .5); alb = lerp(alb, pa, pave); tn = lerp(tn, pn, pave); sm = lerp(sm, saturate(1 - .66 * (.42 + 1.16 * pr.r)), pave); ro = lerp(ro, half3(.1,.13,.035) * (.5 + m2 * 1.4), smoothstep(.45, .8, n.y + (m2 - .45) * 1.1) * .8 * smoothstep(-40, -5, w.y)); alb = lerp(alb, ro, steep); tn = lerp(tn, rn, steep); sm = lerp(sm, .22, steep);
                alb = lerp(alb, S(_Snow, w.xz * .1).rgb * 1.05, snow); sm = lerp(sm, .35, snow); alb = lerp(alb, half3(.09,.2,.07) * (.6 + m2), i.c.b * (1 - steep) * (1 - snow) * (1 - _Lush)); sm = max(sm, wet * (1 - steep)); sm = lerp(sm, .42, _Lush * dirt * (1 - pave) * (1 - steep) * smoothstep(.35, .6, nf(w.xz * .9 + 21)));   // blue = forest far below
                float3 t = normalize(cross(n, float3(0,0,1))), bt = cross(n, t); n = normalize(tn.x * t + tn.y * bt + max(tn.z, .2) * n);
                _ngPuddle = saturate(pave + dirt * .75) * (1 - steep); return half4(MixFog(LitScene(w, n, alb * i.c.a, sm, 1, i.p, 0), i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
            half4 frag(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
