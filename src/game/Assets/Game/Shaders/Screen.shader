// A living screen of the old machine. _Style 0: code that writes itself. 1: round sonar. 2: waves and numbers. 3: code that rises in the air (additive, for a cylinder).
Shader "NewGame/Screen"
{
    Properties { [HDR] _Tint("Phosphor", Color) = (.25,1,.55,1) [HDR] _Hot("Second colour", Color) = (1,.62,.2,1) _Style("Style", Float) = 0 _Cells("Letters across, lines", Vector) = (26,14,0,0) _Seed("Seed", Float) = 1 _Power("Power", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint, _Hot, _Cells; float _Style, _Seed, _Power; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(v.xyz); o.uv = uv; return o; }
            // one letter: 4 x 5 dots in a cell, always the same for the same number
            float Letter(float2 f, float n) { float2 d = f * float2(5.4, 7); float2 c = floor(d), i = abs(frac(d) - .5); return (c.x < 4 && c.y > 0 && c.y < 6) * step(.46, nh(c + n * 7.13)) * smoothstep(.5, .3, max(i.x, i.y)); }
            float2 Code(float2 uv, float2 cells, float rate, float write)
            {
                float t = _Time.y * rate + _Seed * 31, s = floor(t); float2 q = float2(uv.x * cells.x, uv.y * cells.y); float row = floor(q.y), ln = s - row, col = floor(q.x), h = nh(float2(ln, _Seed));
                float ind = floor(nh(float2(floor(ln / 3), _Seed + 3)) * 3) * 2 + 1, len = ind + 5 + h * (cells.x - ind - 7); if (h < .12) len = 0; float now = row < .5 ? frac(t) * write + (1 - write) : 1;
                float on = step(ind, col) * step(col, lerp(ind, len, now)); float word = step(.16, nh(float2(col, ln) + 5)); float g = Letter(frac(q), floor(nh(float2(col, ln) + _Seed) * 40)) * on * word;
                float cur = (row < .5) * (abs(col - floor(lerp(ind, len, now)) - 1) < .5) * step(.5, frac(_Time.y * 2)); return float2(g * (col < ind + 4 && h > .5 ? 1.7 : .85) + cur, step(.82, h));
            }
            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv, c = uv * 2 - 1; float t = _Time.y; float3 col = 0; float alpha = 1;
                if (_Style < .5) { float2 k = Code(uv, _Cells.xy, 1.7, 1); col = lerp(_Tint.rgb, _Hot.rgb, k.y) * k.x; }
                else if (_Style < 1.5)
                {
                    float r = length(c), a = atan2(c.y, c.x), sw = frac((a + t * 1.1) / 6.2832); clip(1 - r); col = _Tint.rgb * (pow(saturate(sw), 5) * .75 + smoothstep(.02, 0, abs(frac(r * 4) - .5) * .25) * .35 + smoothstep(.012, 0, min(abs(c.x), abs(c.y))) * .3);
                    for (int k = 0; k < 5; k++) { float2 p = (float2(nh(float2(k, _Seed)), nh(float2(k + 9, _Seed))) - .5) * 1.4; p += .05 * float2(sin(t * .13 + k), cos(t * .17 + k)); float at = frac((atan2(p.y, p.x) + t * 1.1) / 6.2832); col += (k == 0 ? _Hot.rgb * 2 : _Tint.rgb) * exp(-dot(c - p, c - p) * (k == 0 ? 160 : 420)) * pow(saturate(at), 3) * 2.2; }
                }
                else if (_Style < 2.5)
                {
                    float w = sin(c.x * 9 + t * 3) * .22 * sin(t * .7 + c.x * 2) + (nf(float2(c.x * 6 + t * 2, _Seed)) - .45) * .5, w2 = sin(c.x * 15 - t * 2.2) * .13; col = _Tint.rgb * exp(-abs(c.y - .25 - w) * 34) * 1.5 + _Hot.rgb * exp(-abs(c.y + .42 - w2) * 40) * 1.2 + _Tint.rgb * .10 * (smoothstep(.06, 0, abs(frac(uv.x * 10) - .5) * .12) + smoothstep(.06, 0, abs(frac(uv.y * 7) - .5) * .12));
                    float2 k = Code(float2(uv.x * 1, (uv.y - .86) * 7), float2(_Cells.x, 1), 1.1, 1); col += _Hot.rgb * k.x * step(.86, uv.y);
                }
                else { float2 k = Code(float2(uv.x, uv.y * .999 + 0), _Cells.xy, 0, 0); float2 q = float2(uv.x * _Cells.x, uv.y * _Cells.y - t * (.5 + nh(float2(floor(uv.x * _Cells.x), 3)) * 1.4)); float id = floor(nh(floor(q) + _Seed) * 40), live = step(.42, nh(floor(q) + 11)); float head = pow(saturate(nf(float2(floor(q.x) * 3.1, floor(q.y) * .17 + t * .2)) * 1.6 - .25), 3); col = lerp(_Tint.rgb, _Hot.rgb, step(.93, nh(floor(q) + 2))) * Letter(frac(q), id) * live * head * smoothstep(0, .12, uv.y) * smoothstep(1, .55, uv.y); alpha = 0; }
                if (alpha > 0) { float vig = saturate(1.25 - dot(c, c) * .42); col = col * (.72 + .28 * sin(uv.y * _Cells.y * 44)) + _Tint.rgb * .035 * (1 + .6 * nf(uv * 3 + t * .3)); col += _Tint.rgb * .10 * smoothstep(.05, 0, abs(frac(uv.y + t * .13) - .5)); col *= vig * (.93 + .07 * sin(t * 47 + _Seed)); col *= 1 - .7 * step(.985, nh(float2(floor(t * 9), _Seed))); }
                return half4(col * _Power, alpha);
            }
            ENDHLSL
        }
    }
}
