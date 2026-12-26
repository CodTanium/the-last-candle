Shader "NewGame/Mote"
{
    Properties { _Add("Additive", Range(0,1)) = 1 _Puff("Smoke noise", Range(0,1)) = 0 _Boost("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Add, _Puff, _Boost; struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 w : TEXCOORD1; };
            V vert(A v) { V o; float3 w = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(w); o.c = v.c; o.uv = v.uv * 2 - 1; o.w = w.xz + w.y; return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x), lerp(h(i+float2(0,1)),h(i+1),f.x), f.y); }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.uv), a = saturate(1 - r); if (_Puff > .5) { float t = n(i.w * 3.1) * .6 + n(i.w * 7.7) * .4; a = saturate(a * 1.6) * smoothstep(.25, .8, t + a * .35); } else a = saturate(a * 1.8); a *= i.c.a;
                return float4(i.c.rgb * a * _Boost, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
