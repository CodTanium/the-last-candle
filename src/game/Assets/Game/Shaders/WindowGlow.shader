// The warm light behind a window: goes away together with the wall in the round window before the hero, weak by day, full at night.
Shader "NewGame/WindowGlow"
{
    Properties { [HDR] _BaseColor("Light", Color) = (1.35, .8, .34, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Scenery.hlsl"
        CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
        struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float fog : TEXCOORD1; };
        V vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); o.w = TransformObjectToWorld(a.v.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { HeroWindow(i.w, i.p.xy); return half4(MixFog(_BaseColor.rgb * lerp(.3, 1, saturate(_NGNight)), i.fog), 1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { HeroWindow(i.w, i.p.xy); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { HeroWindow(i.w, i.p.xy); float3 n = normalize(cross(ddy(i.w), ddx(i.w))); return half4(dot(n, _WorldSpaceCameraPos - i.w) < 0 ? -n : n, 0); }
            ENDHLSL
        }
    }
}
