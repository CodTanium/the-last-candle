Shader "NewGame/Slash"
{
    Properties { [HDR]_Color("Color", Color) = (3,2,1,1) _T("Progress", Range(0,1)) = 0.5 _Seed("Seed", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Color; float _T, _Seed;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x), lerp(h(i+float2(0,1)),h(i+1),f.x), f.y); }
            float4 frag(V i) : SV_Target
            {   // u: along the cut, v: hilt 0 .. tip 1. The head runs ahead, the tail tears into threads
                float head = saturate(_T * 2.1), age = head - i.uv.x; if (age < 0) discard; float fade = saturate(1 - age * 1.15) * saturate(2.1 - _T * 2.1);
                float thread = n(float2(i.uv.x * 5 + _Seed - _T * 3, i.uv.y * 26)) * .65 + n(float2(i.uv.x * 14 - _T * 6, i.uv.y * 60 + _Seed)) * .35;
                float body = smoothstep(.25 + age * .55 + _T * .25, 1, thread + i.uv.y * .55) * smoothstep(0, .35, i.uv.y);
                float edge = pow(saturate(1 - abs(i.uv.y - .93) * 9), 2) * 2.4, lead = exp(-age * 26) * 1.6 * smoothstep(.1, .6, i.uv.y); float ends = smoothstep(0, .08, i.uv.x) * smoothstep(1, .84, i.uv.x) * smoothstep(1, .97, i.uv.y);
                return float4(_Color.rgb * (body * .55 + edge + lead) * fade * ends + (edge * .25 + lead * .5) * fade * ends, 1);
            }
            ENDHLSL
        }
    }
}
