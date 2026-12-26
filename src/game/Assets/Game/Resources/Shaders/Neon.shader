Shader "NewGame/Neon"
{
    // A glass tube full of light: white core, coloured halo, pulses that run along it. uv.x = metres along the tube, uv.y = across. Dim by day (_NGNeon).
    Properties { [HDR] _Color("Colour", Color) = (0,1,1,1) _Power("Power", Float) = 1 _Flow("Pulses", Float) = 0 _Seed("Seed", Float) = 0 _Day("Light by day", Float) = .3 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Power, _Flow, _Seed, _Day; CBUFFER_END
            float _NGNeon;
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(v.xyz); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float y = abs(i.uv.y * 2 - 1), t = _Time.y + _Seed * 17; float core = smoothstep(.3, .1, y), halo = pow(saturate(1 - y), 2.2);
                float hum = .93 + .07 * sin(t * 31); float buzz = step(.985, frac(sin(floor(t * 11) * 12.9898 + _Seed) * 43758.5)); hum *= 1 - .65 * buzz;
                float run = _Flow > 0 ? .7 + 1.5 * pow(frac(i.uv.x * _Flow - t * .35), 6) : 1; float on = _Power * lerp(_Day, 1, _NGNeon) * hum * run;
                return half4((_Color.rgb * halo * 1.1 + (_Color.rgb * .6 + .5) * core * 1.5) * on, 1);
            }
            ENDHLSL
        }
    }
}
