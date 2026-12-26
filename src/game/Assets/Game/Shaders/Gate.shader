Shader "NewGame/Gate"
{
    // The living surface of a world gate: a slow whirl of two colours with a burning rim. uv 0..1.
    Properties { [HDR] _A("Inner", Color) = (.2,.6,1,1) [HDR] _B("Outer", Color) = (1,1,1,1) _Speed("Speed", Float) = .5 _Arms("Arms", Float) = 3 _Noise("Noise", Float) = 1 _Open("Open", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _A, _B; float _Speed, _Arms, _Noise, _Open; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(v.xyz); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv * 2 - 1; float r = length(q), an = atan2(q.y, q.x), t = _Time.y * _Speed; float n = nf(float2(an * 1.6 * _Noise + r * 3 - t, r * 5 - t * 1.6)); float2 wq = q * 3 + float2(cos(t), sin(t)) * .6; float n2 = nf(wq + n * 1.6);
                float arm = .5 + .5 * sin(an * _Arms + r * 9 - t * 5 + n * 5); float3 c = lerp(_A.rgb * .35, _B.rgb, arm * arm * (.35 + .65 * r)) * (.35 + n2 * 1.6) ; float rim = smoothstep(.72, .97, r + n * .12) * smoothstep(1.06, .95, r); c += _B.rgb * rim * 2.2; c += _A.rgb * exp(-r * 6) * 1.6 * _Open;
                return half4(c, smoothstep(1.02, .93, r + (n - .5) * .08) * lerp(.72, .96, rim));
            }
            ENDHLSL
        }
    }
}
