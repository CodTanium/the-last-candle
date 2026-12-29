Shader "NewGame/Veil"
{
    // What you see through a portal round the candle. uv 0..1 in the arched opening. Style 0 forest at dusk with golden sparks, 1 under water, 2 burning noon, 3 night sky.
    Properties { _Style("Style", Float) = 0 _Open("Open", Range(0,1)) = 1 [HDR] _A("Deep", Color) = (.02,.08,.08,1) [HDR] _B("Light", Color) = (1,.45,.1,1) _Aspect("Height / width", Float) = 1.77 }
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
            CBUFFER_START(UnityPerMaterial) float4 _A, _B; float _Style, _Open, _Aspect; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.uv = uv; return o; }
            // sparks: one in each cell, they drift and blink
            float Sparks(float2 q, float n, float up, float size, float seed) { q.y -= _Time.y * up; float2 c = floor(q * n), f = frac(q * n) - .5; float h = nh(c + seed), g = nh(c + seed + 17.3); f += (float2(h, g) - .5) * .7 + .12 * float2(sin(_Time.y * (.6 + h) + g * 40), cos(_Time.y * .7 + h * 40)); float r = length(f); return step(.45, h) * exp(-r * r / (size * size)) * (.45 + .55 * sin(_Time.y * (1 + g * 3) + h * 50)); }
            half4 frag(V i) : SV_Target
            {
                float2 u = i.uv * 2 - 1, q = float2(u.x, i.uv.y * _Aspect * 2); float top = _Aspect * 2 - 1, d = q.y > top ? length(float2(q.x, q.y - top)) : abs(q.x); clip(1 - d);   // the round-topped door
                float3 vd = normalize(i.w - GetCameraPositionWS()); float2 par = float2(dot(vd, UNITY_MATRIX_M._m00_m10_m20 / length(UNITY_MATRIX_M._m00_m10_m20)), vd.y); float rim = smoothstep(.55, 1, max(d, 1 - q.y * 2.2)), t = _Time.y; float3 c; float a = .93;
                if (_Style < .5)
                {
                    float fog = nf(q * 1.1 + float2(t * .05, 0) + par * 1.5); c = _A.rgb * (.45 + 1.7 * fog) * lerp(1.25, .55, saturate(q.y / 3)); for (int k = 0; k < 3; k++) { float s = 2.2 + k * 1.7, x = q.x * s + par.x * (3 + 3 * k) + k * 3.7; float w = abs(frac(x + .13 * sin(q.y * 1.7 + k)) - .5); c *= lerp(.45 + .16 * k, 1, smoothstep(.05, .2, w + .06 * step(.5, nh(float2(floor(x), k))))); }
                    float s1 = Sparks(q + par * .8, 2.6, .05, .085, 1) + Sparks(q + par * 1.6, 4.3, .08, .09, 5) * .7 + Sparks(q + par * 2.6, 7.5, .03, .1, 9) * .5; c += _B.rgb * s1 * 3; c += _B.rgb * rim * rim * .35; a = .9;
                }
                else if (_Style < 1.5)
                {
                    float2 w = q * 1.6 + par * 2 + float2(sin(q.y * 3 + t), cos(q.x * 3.4 + t * .8)) * .13; float ca = pow(saturate(1 - abs(nf(w * 1.7 + t * .16) - nf(w * 1.7 - t * .13 + 9)) * 2.6), 7); float shaft = pow(saturate(nf(float2(q.x * 2.3 - q.y * .5 + par.x * 3, t * .12))), 2); c = lerp(_A.rgb * .5, _A.rgb * 2.2, saturate(q.y / 3.4)) + _B.rgb * (saturate(ca) * .5 + shaft * saturate(q.y / 3) * 1.1); c += _B.rgb * Sparks(q + par, 4.5, .35, .12, 3) * .7; c += _B.rgb * rim * .5;
                }
                else if (_Style < 2.5)
                {
                    float2 o = float2(q.x, q.y - 2.3) + par * .6; float r = length(o), an = atan2(o.y, o.x); float ray = .5 + .5 * sin(an * 14 + sin(t * .4) * 2) * sin(an * 5 - t * .3); float dune = smoothstep(0, .03, .95 + .22 * sin(q.x * 2.1 + par.x * 6) + .1 * sin(q.x * 5) - q.y); float heat = nf(float2(q.x * 3, q.y * 2 - t * .7)); c = lerp(_A.rgb * 1.7, _A.rgb * .8, saturate(q.y / 3.5)) + _B.rgb * exp(-max(r - .42, 0) * 2.6) * (.75 + .5 * ray) + _B.rgb * smoothstep(.44, .4, r) * 2; c = lerp(c, _A.rgb * (.5 + .5 * heat), dune * .8); c += _B.rgb * Sparks(q + par, 5, .5, .07, 7) * .8; c += _B.rgb * rim * .45;
                }
                else
                {
                    float2 g = q + par * 1.4; float neb = nf(g * .9 + t * .02), n2 = nf(g * 1.9 - t * .03 + 5); c = _A.rgb * (.25 + 1.6 * neb * neb) + _B.rgb * pow(n2, 3) * 1.4; for (int k = 0; k < 3; k++) { float n = 7 + k * 6; float2 cc = floor((q + par * (1 + k)) * n), f = frac((q + par * (1 + k)) * n) - .5; float h = nh(cc + k * 9); c += (h > .86) * exp(-dot(f, f) * 90) * (.5 + .5 * sin(t * (1 + h * 5) + h * 90)) * 2.2; }
                    float2 m = q - float2(0, 2.75) + par * .5; float disk = smoothstep(.5, .47, length(m)), bite = smoothstep(.47, .5, length(m - float2(.2, .08))); c += disk * bite * float3(.9, .95, 1.2) * 1.6 + _B.rgb * exp(-length(m) * 2.1) * .55; c += _B.rgb * rim * .5;
                }
                float grow = smoothstep(0, 1, _Open * 1.25 - abs(q.y / (_Aspect * 2) - .45) * .5); return half4(c, a * grow);
            }
            ENDHLSL
        }
    }
}
