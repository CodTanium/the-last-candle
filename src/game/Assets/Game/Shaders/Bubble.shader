Shader "NewGame/Bubble"
{
    // A bubble of dark energy: black inside with slow smoke and stars, a burning violet skin, veins of light. Used on a sphere (Runtime/DarkBubble.cs).
    Properties { [HDR] _A("Smoke", Color) = (.16,.03,.55,1) [HDR] _B("Skin", Color) = (2.2,.7,5,1) _Swell("Swell", Float) = .06 _Pull("Pull", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _A, _B; float _Swell, _Pull; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; };
            float bob(float3 p, float t) { return sin(p.x * 5 + t * 1.7) * sin(p.y * 6 - t * 1.3) * sin(p.z * 5.5 + t); }
            V vert(float4 v : POSITION, float3 n : NORMAL) { V o; float t = _Time.y; float3 d = normalize(v.xyz); v.xyz *= 1 + _Swell * (bob(d, t) + .5 * bob(d.zxy * 2.1, t * 1.7)) + _Pull * .25 * sin(t * 40) * .1; o.w = TransformObjectToWorld(v.xyz); o.n = TransformObjectToWorldNormal(n); o.o = d; o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * .35; float3 n = normalize(i.n), e = GetWorldSpaceNormalizeViewDir(i.w); float f = 1 - saturate(dot(n, e)); float3 r = refract(-e, n, .72);   // look into it: the smoke lies deeper than the skin
                float an = atan2(r.z, r.x), q = length(r.xz); float2 s = float2(cos(an + q * 4 - t * 2), sin(an + q * 4 - t * 2)) * q; float a = nf(s * 3.2 + r.y * 2 + t), b = nf(s * 7 + a * 3 - t * 1.6); float smoke = smoothstep(.38, .75, a * .6 + b * .5);
                float vein = pow(saturate(1 - abs(nf(i.o.xy * 3 + i.o.z * 2.3 + t * .8) - .47) * 14), 3) * (.4 + .6 * sin(_Time.y * 3 + i.o.y * 9)); float star = step(.985, nh(floor((s + r.y) * 34))) * (.5 + .5 * sin(_Time.y * 5 + s.x * 90));
                float3 c = _A.rgb * smoke * 1.5 + _B.rgb * (pow(f, 2.6) * 1.25 + max(vein, 0) * .22 + star * .8 * (1 - f)); return half4(c * (1 + _Pull * 2), saturate(.93 + f * .07));
            }
            ENDHLSL
        }
    }
}
