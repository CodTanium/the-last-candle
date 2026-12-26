Shader "NewGame/Fall"
{
    // Falling water: long white streaks over blue green. uv.y runs down the fall.
    Properties { _Deep("Deep", Color) = (.2,.45,.55,.8) _Foam("Foam", Color) = (.95,1,1,1) _Speed("Speed", Float) = 1.4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-18" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Deep, _Foam; float _Speed; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; float3 w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(w); o.uv = uv; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed; float2 u = i.uv; float n = nf(float2(u.x * 9, u.y * 1.6 + t)) * 1.1 + .5 * nf(float2(u.x * 26, u.y * 3.1 + t * 1.7)); float f = smoothstep(.6, 1.15, n + .25 * smoothstep(.75, 1, u.y) + .2 * smoothstep(.08, 0, u.y));
                float e = smoothstep(0, .13, u.x + (n - .7) * .12) * smoothstep(1, .87, u.x - (n - .7) * .12); float3 c = lerp(_Deep.rgb, _Foam.rgb, f) * (.3 + _MainLightColor.rgb * .3); return half4(MixFog(c, i.fog), saturate(_Deep.a + f) * e);
            }
            ENDHLSL
        }
    }
}
