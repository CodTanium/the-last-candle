Shader "NewGame/Lava"
{
    Properties { _Hot("Hot", Color) = (6,1.9,0.25,1) _Crust("Crust", Color) = (0.05,0.014,0.01,1) _Scale("Scale", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Hot; float4 _Crust; float _Scale; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            float2 h2(float2 p) { return frac(sin(float2(dot(p, float2(127.1,311.7)), dot(p, float2(269.5,183.3)))) * 43758.5); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h2(i).x, h2(i+float2(1,0)).x, f.x), lerp(h2(i+float2(0,1)).x, h2(i+1).x, f.x), f.y); }
            float cracks(float2 p) { float2 g = floor(p), f = frac(p); float a = 8, b = 8; for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++) { float2 o = float2(x,y); float2 r = o + .5 + .4*sin(_Time.y*.35 + 6.28*h2(g+o)) - f; float d = dot(r,r); if (d<a) { b=a; a=d; } else b = min(b,d); } return sqrt(b)-sqrt(a); }
            float4 frag(V i) : SV_Target
            {
                float2 q = i.w.xz * _Scale + _Time.y * float2(.09,.05); q += .35*float2(ns(q*1.3+_Time.y*.12), ns(q*1.3+7-_Time.y*.1)); float c = cracks(q*1.05); float heat = pow(saturate(1 - c*2.3), 2.2) + .35*pow(ns(q*2.3 - _Time.y*.2), 3); heat *= .8 + .2*sin(_Time.y*1.3 + ns(q*.5)*9);
                float3 col = lerp(_Crust.rgb*(.6+.8*ns(q*7)), _Hot.rgb, saturate(heat)); return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
