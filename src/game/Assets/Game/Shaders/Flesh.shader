// Bodies, clothes and weapons: Unity's Lit with four things more. Light goes through skin (wrapped and red at the edge of the shadow, after GPU Gems ch. 16 and Penner 2011; through thin parts from behind, after Barre-Brisebois, Frostbite 2011),
// fine uneven roughness, no glitter on small relief (specular antialiasing, Tokuyoshi and Kaplanyan 2019), and warm folds (coloured occlusion, Jimenez 2016). _ClearCoatMask = how much light goes through; metal lets none through.
Shader "NewGame/Flesh"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {} [MainColor] _BaseColor("Color", Color) = (1,1,1,1) _Cutoff("Cutoff", Range(0,1)) = .5 _Smoothness("Smoothness", Range(0,1)) = .5 _SmoothnessTextureChannel("Smoothness channel", Float) = 0
        _Metallic("Metallic", Range(0,1)) = 0 _MetallicGlossMap("Metallic", 2D) = "white" {} _SpecColor("Specular", Color) = (.2,.2,.2) _SpecGlossMap("Specular", 2D) = "white" {} [ToggleOff] _SpecularHighlights("Highlights", Float) = 1 [ToggleOff] _EnvironmentReflections("Reflections", Float) = 1
        _BumpScale("Scale", Float) = 1 _BumpMap("Normal Map", 2D) = "bump" {} _Parallax("Scale", Range(.005,.08)) = .005 _ParallaxMap("Height", 2D) = "black" {} _OcclusionStrength("Strength", Range(0,1)) = 1 _OcclusionMap("Occlusion", 2D) = "white" {} [HDR] _EmissionColor("Color", Color) = (0,0,0) _EmissionMap("Emission", 2D) = "white" {}
        _DetailMask("Detail Mask", 2D) = "white" {} _DetailAlbedoMapScale("Scale", Range(0,2)) = 1 _DetailAlbedoMap("Detail Albedo", 2D) = "linearGrey" {} _DetailNormalMapScale("Scale", Range(0,2)) = 1 [Normal] _DetailNormalMap("Detail Normal", 2D) = "bump" {} _ClearCoatMask("Light goes through", Range(0,1)) = 0 _ClearCoatSmoothness("-", Float) = 0
        _WorkflowMode("WorkflowMode", Float) = 1 _Surface("__surface", Float) = 0 _Blend("__blend", Float) = 0 _Cull("__cull", Float) = 2 [ToggleUI] _AlphaClip("__clip", Float) = 0 _SrcBlend("__src", Float) = 1 _DstBlend("__dst", Float) = 0 _SrcBlendAlpha("__srcA", Float) = 1 _DstBlendAlpha("__dstA", Float) = 0 _ZWrite("__zw", Float) = 1 _BlendModePreserveSpecular("_", Float) = 1 _AlphaToMask("__am", Float) = 0 _AddPrecomputedVelocity("_", Float) = 0 _XRMotionVectorsPass("_", Float) = 1 [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1 _QueueOffset("Queue offset", Float) = 0
        [HideInInspector][NoScaleOffset] unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {} [HideInInspector][NoScaleOffset] unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {} [HideInInspector][NoScaleOffset] unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True" } LOD 300
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend [_SrcBlend][_DstBlend], [_SrcBlendAlpha][_DstBlendAlpha] ZWrite [_ZWrite] Cull [_Cull] AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment frag
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            float fh(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float fn(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(fh(i), fh(i+float2(1,0)), f.x), lerp(fh(i+float2(0,1)), fh(i+1), f.x), f.y); }
            // what plain diffuse light leaves out: light that bends round the edge, and light that comes through from behind
            half3 Through(Light l, float3 n, float3 v, half3 tint, half thin, half shade) { half nl = dot(n, l.direction), w = .45, bend = max(0, saturate((nl + w) / ((1 + w) * (1 + w))) - saturate(nl) * .72 - .0) * lerp(shade, 1, .15); half back = pow(saturate(dot(v, -normalize(l.direction + n * .35))), 3) * thin * lerp(shade, 1, .35); return l.color * l.distanceAttenuation * (bend * tint + back * tint * tint * 1.4); }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); SurfaceData s; InitializeStandardLitSurfaceData(i.uv, s); InputData d; InitializeInputData(i, s.normalTS, d); InitializeBakedGIData(i, d);
                float3 nx = ddx(d.normalWS), ny = ddy(d.normalWS); half rough = 1 - s.smoothness; rough = saturate(rough * lerp(.86, 1.16, fn(i.uv * 210) * .6 + fn(i.uv * 47 + 9) * .4)); half a2 = rough * rough; a2 *= a2; a2 = saturate(a2 + min(.18, .5 * (dot(nx, nx) + dot(ny, ny)))); s.smoothness = 1 - sqrt(sqrt(a2));
                half4 c = UniversalFragmentPBR(d, s); half k = _ClearCoatMask * (1 - s.metallic); half top = max(max(s.albedo.r, s.albedo.g), max(s.albedo.b, .02));
                #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
                half o = SampleAmbientOcclusion(d.normalizedScreenSpaceUV); half3 al = s.albedo; half3 mb = max(o, ((o * (2.0404 * al - .3324) + (-4.7951 * al + .6417)) * o + (2.7552 * al + .6903)) * o) - o; c.rgb += mb * al * d.bakedGI * s.occlusion;
                #endif
                if (k > .01)
                {
                    float3 gx = ddx(i.positionWS), gy = ddy(i.positionWS), gn = normalize(i.normalWS), g1 = ddx(gn), g2 = ddy(gn); half thin = saturate(sqrt((dot(g1, g1) + dot(g2, g2)) / max(dot(gx, gx) + dot(gy, gy), 1e-8)) * .035); half3 tint = lerp(half3(1, .34, .2), s.albedo / top, .5);   // round and small = thin: ears, fingers, horns
                    Light m = GetMainLight(d.shadowCoord, i.positionWS, d.shadowMask); half3 e = Through(m, d.normalWS, d.viewDirectionWS, tint, thin, m.shadowAttenuation);
                    #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = d; uint cnt = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(cnt) Light l = GetAdditionalLight(lightIndex, i.positionWS, d.shadowMask);
                    #ifdef _LIGHT_LAYERS
                    if (!IsMatchingLightLayer(l.layerMask, GetMeshRenderingLayer())) continue;
                    #endif
                    e += Through(l, d.normalWS, d.viewDirectionWS, tint, thin, l.shadowAttenuation); LIGHT_LOOP_END
                    #endif
                    c.rgb += e * s.albedo * k * s.occlusion;
                }
                c.rgb = MixFog(c.rgb, d.fogCoord); c.a = OutputAlpha(c.a, IsSurfaceTypeTransparent(_Surface)); return c;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
    FallBack "Universal Render Pipeline/Lit"
}
