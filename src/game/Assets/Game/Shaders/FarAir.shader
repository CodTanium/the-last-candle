// Mist between the mountains and smoke over the burning one (Editor/FarBuilder.cs). Cards that drift; uv.x along, uv.y up. Colour a = strength, r > .5 = smoke that rises.
Shader "NewGame/FarAir"
{
    Properties { _Glow("Fire under the smoke", Color) = (1,.25,.05,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Glow; CBUFFER_END
            struct A { float4 p : POSITION; float2 u : TEXCOORD0; half4 c : COLOR; }; struct V { float4 p : SV_POSITION; float2 u : TEXCOORD0; float3 ws : TEXCOORD1; half4 c : COLOR; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.ws); o.u = v.u; o.c = v.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half3 fog = unity_FogColor.rgb; float t = _Time.y; float2 u = i.u;
                if (i.c.r > .5)
                {
                    float w = lerp(.16, .5, u.y), bend = (nf(float2(u.y * 2.2 - t * .035, 3)) - .47) * .5 * u.y + u.y * u.y * .22, x = (u.x - .5 - bend) / w; float n = nf(float2(x * 1.4 + 4, u.y * 3.6 - t * .06)) + .45 * nf(float2(x * 4 + 9, u.y * 10 - t * .11)); float a = smoothstep(1, .2, abs(x)) * smoothstep(.34, .74, n) * smoothstep(1, .5, u.y) * smoothstep(0, .04, u.y);
                    half3 c = lerp(fog * .30, fog * .8, saturate(u.y * 1.1 + (n - .6) * .5)); c += _Glow.rgb * exp(-u.y * 7) * (.5 + 1.1 * _NGNight) * n; return half4(c, a * i.c.a);
                }
                float n = nf(float2(u.x * 7 + t * .006 * (1 + i.c.g), u.y * 1.7 + i.c.b * 9)) + .4 * nf(float2(u.x * 21 - t * .011, u.y * 4 + i.c.b * 5)); float a = smoothstep(.34, .85, n + (1 - u.y) * .28) * smoothstep(0, .35, u.y) * smoothstep(1, .45, u.y) * smoothstep(0, .08, u.x) * smoothstep(1, .92, u.x);
                return half4(fog * 1.06, a * i.c.a);
            }
            ENDHLSL
        }
    }
}
