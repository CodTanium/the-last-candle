Shader "NewGame/Churn"
{
    // White water at the foot of a fall: it boils in the middle, rings and rags of foam run outwards, tear and vanish. uv: angle in metres on the rim, distance from the middle 0..1.
    Properties { _Foam("Foam", Color) = (.9,.96,1,1) _Size("Radius", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-19" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Foam; float _Size; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 q : TEXCOORD0; float3 w : TEXCOORD1; float fog : TEXCOORD2; float r : TEXCOORD3; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; float t = _Time.y; o.r = uv.y; o.w = TransformObjectToWorld(v.xyz); o.w.y += (nn(v.xz * 1.5 + t * 1.3) - .4) * .22 * smoothstep(.75, .1, uv.y) * min(1, _Size * .3); o.q = v.xz; o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            float n2(float2 p) { return nn(p) * .6 + nn(p * 2.3 + 5.2) * .4; }
            // the pattern is carried outwards: two copies half a beat apart fade into each other, so it never stretches away (flow maps, as in Uncharted)
            float carried(float2 q, float2 dir, float ph) { float a = frac(_Time.y * .55 + ph); return (n2(( q - dir * a * 1.2) * 2.6 + ph * 37) * .55 + n2((q - dir * a * 1.5) * 8.5 + ph * 11) * .45) * (1 - abs(a * 2 - 1)); }
            half4 frag(V i) : SV_Target
            {
                float r = i.r; float2 dir = normalize(i.q + 1e-4); float h = nn(i.q * .8) * .3; float f = carried(i.q, dir, h) + carried(i.q, dir, h + .5); float ring = sin((r * _Size * 2.4 - _Time.y * 3.2 + nn(i.q * 1.1) * 3)) * .5 + .5;
                float a = smoothstep(.40 + r * .24, .62 + r * .22, f + ring * .07 * (1 - r) + smoothstep(.5, 0, r) * .30) * smoothstep(1, .5, r); Light m = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 sky = SampleSH(float3(0, 1, 0)); sky = lerp(dot(sky, float3(.3, .55, .15)), sky, .4); float3 c = _Foam.rgb * (sky * .9 + m.color * m.shadowAttenuation * .55) * (.7 + f * .6); return half4(MixFog(c, i.fog), a * .82);
            }
            ENDHLSL
        }
    }
}
