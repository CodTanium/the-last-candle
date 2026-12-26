Shader "NewGame/Orb"
{
    // Health and mana globe of the HUD, drawn into a small picture by Runtime/Orbs.cs. The globe has radius 1, the picture shows 1.5 (room for the flames).
    Properties { _Deep("Deep", Color) = (.2,0,0,1) _Lit("Lit", Color) = (1,.1,.05,1) _Hot("Hot", Color) = (1,.6,.3,1) }
    SubShader
    {
        Pass
        {
            Blend Off ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "HudFx.cginc"
            float4 _Deep, _Lit, _Hot, _FlashC; float _Fill, _Ghost, _Tilt, _Wave, _Low, _Beat, _Flash, _Aura, _Mana, _T;
            float bubbles(float2 q, float n, float speed, float seed)
            {
                float2 p = float2(q.x * n, q.y * n - _T * speed); float col = floor(p.x); p.y += hash(float2(col, seed)) * 9; float2 id = float2(col, floor(p.y)), f = frac(p) - .5; float h = hash(id + seed); if (h < .55) return 0;
                f.x += sin(_T * 2 + h * 40) * .18; float d = length(f), r = .07 + .16 * frac(h * 17); return smoothstep(.05, 0, abs(d - r)) * .8 + smoothstep(r, 0, d) * .25;
            }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 q = (i.uv * 2 - 1) * 1.5; float r = length(q), an = atan2(q.y, q.x), t = _T; float4 c = 0;
                float beat = _Low * exp(-_Beat * 5);

                // flames outside the rim: full mana, low life, and right after a hit
                float fl = fbm(float2(an * 2.2 + sin(an) * 1.5, r * 3 - t * 1.7)); float tongue = saturate(1 - (r - 1.02) / (.12 + .36 * fl * (.6 + .4 * sin(an)))); float au = saturate(_Aura + _Flash * .7 + beat * 1.6 + _Low * .3);
                c = float4(lerp(_Lit.rgb, _Hot.rgb, tongue * tongue), tongue * tongue * au * step(.98, r) * smoothstep(1.5, 1.3, r));

                // inside the glass
                if (r < .97)
                {
                    float z = sqrt(saturate(1 - r * r)); float2 p = q * (1 + .4 * r * r);
                    float amp = .018 + _Wave; float level = lerp(-.93, .93, _Fill);
                    float s1 = level + _Tilt * q.x + amp * (sin(q.x * 5 + t * 2.6) * .6 + sin(q.x * 9 - t * 3.7) * .4), s2 = level - _Tilt * q.x * .7 + amp * (sin(q.x * 4 - t * 2.1 + 2) * .7 + sin(q.x * 11 + t * 3.1) * .3) + .025;
                    float smoke = fbm(p * 1.8 + float2(t * .06, -t * .1)); float3 col = float3(.022, .018, .018) + _Lit.rgb * smoke * smoke * (.22 + .5 * beat);

                    float full = step(.985, _Fill), none = step(_Fill, .004); s1 = lerp(s1, 2, full); s2 = lerp(s2, 2, full); float inB = smoothstep(.012, -.012, q.y - s2) * (1 - none), inF = smoothstep(.012, -.012, q.y - s1) * (1 - none);
                    float g = lerp(-.93, .93, _Ghost) + _Tilt * q.x * .5; float ghost = step(q.y, g) * (1 - inF) * step(_Fill + .004, _Ghost); col = lerp(col, _Hot.rgb * (.5 + .5 * smoke), ghost * .62);
                    col = lerp(col, _Deep.rgb * 1.7 + _Lit.rgb * .12, inB * .85);

                    // blood: slow heavy folds.  mana: a whirl with bright threads
                    float2 w = float2(fbm(p * 1.7 + float2(0, -t * .22)), fbm(p * 1.7 + float2(5.2, t * .17))); float n = fbm(p * 2.1 + w * 2.4 + float2(t * .05, -t * .12));
                    float a2 = an + r * 2.6 - t * .55; float arm = pow(.5 + .5 * sin(a2 * 3 + n * 5), 3) * smoothstep(0, .35, r); float thread = pow(1 - abs(2 * fbm(p * 2.6 + w * 1.6 - t * .16) - 1), 9);
                    float body = lerp(smoothstep(.25, .8, n), saturate(smoothstep(.3, .85, n) * .7 + arm * .5), _Mana); float3 liq = lerp(_Deep.rgb, _Lit.rgb, body); liq += _Hot.rgb * thread * lerp(.28, .75, _Mana);
                    float depth = saturate((s1 - q.y) * .8); liq *= lerp(1.45, 1.05, depth); liq += _Hot.rgb * (bubbles(p, 5, .9, 3) + bubbles(p + .37, 8, 1.4, 11) * .6) * .4;
                    if (_Mana > .5) { float2 sp = p * 7; float2 id = floor(sp); float h = hash(id); liq += _Hot.rgb * step(.78, h) * pow(saturate(1 - 2.4 * length(frac(sp) - .5)), 3) * (.5 + .5 * sin(t * 4 + h * 60)) * 1.6; }
                    liq *= 1 + beat * 1.3; col = lerp(col, liq, inF);
                    float line1 = exp(-abs(q.y - s1) * 38) * (1 - full) * (1 - none); col += _Hot.rgb * line1 * (.8 + .4 * noise(float2(q.x * 14 + t, t * 2)));

                    // the hit or the healing runs through the glass
                    float crack = pow(1 - abs(2 * fbm(q * 3.1 + 9) - 1), 14); col += _FlashC.rgb * _Flash * (.28 + crack * 2.2 + .7 * exp(-abs(frac(q.y * .5 - t * .9) - .5) * 14));

                    // a real ball: dark towards the edge, coloured light on the rim, two reflections
                    col *= lerp(.3, 1.08, pow(z, .7)); col += lerp(_Lit.rgb, _Hot.rgb, .3) * pow(1 - z, 3.2) * (.32 + .5 * beat);
                    float2 h1 = (q - float2(-.34, .5)) * float2(1, 1.9); h1 = float2(h1.x * .87 + h1.y * .3, h1.y * .95 - h1.x * .25); col += pow(saturate(1 - length(h1) / .42), 2) * .5; col += smoothstep(.05, 0, length(q - float2(-.52, .27))) * .5;
                    col += smoothstep(.05, 0, abs(r - .84)) * smoothstep(.55, 1, dot(normalize(q + 1e-4), float2(.6, -.8))) * (.12 + .3 * _Lit.rgb);
                    c = over(c, float4(col, smoothstep(.97, .955, r)));
                }

                // forged rim with four claws; the runes burn as high as the liquid stands
                float claw = pow(abs(sin(an * 2)), 22); float ro = 1.085 + claw * .1, ri = .925 - claw * .05; float ring = smoothstep(ri, ri + .012, r) * smoothstep(ro, ro - .014, r);
                if (ring > 0)
                {
                    float k = (r - ri) / (ro - ri); float2 nn = q / max(r, 1e-3) * cos(k * 3.1416); float light = saturate(.42 + .5 * dot(nn, float2(-.45, .89))); float grain = .82 + .36 * noise(float2(an * 26, r * 34));
                    float3 metal = lerp(float3(.035, .022, .012), float3(.85, .56, .25), light * light) * grain * smoothstep(0, .14, k) * smoothstep(1, .86, k) + float3(.012, .008, .005);
                    float cell = frac(an / 6.28318 * 36 + .5) - .5, id = floor(an / 6.28318 * 36 + .5); float mark = smoothstep(.3, .2, abs(cell + (k - .5) * (hash(float2(id, 4)) - .5) * .9)) * smoothstep(.2, .3, k) * smoothstep(.8, .7, k) * (1 - saturate(claw * 3));
                    float on = smoothstep(.05, -.05, q.y / max(r, 1e-3) - lerp(-1.06, 1.06, _Fill)) * step(.004, _Fill); metal = lerp(metal, metal * .25, mark); metal += (_Lit.rgb * 1.1 + _Hot.rgb * .5) * mark * on * (.75 + .25 * sin(t * 2.2 + id * 1.7) + beat * 1.5 + _Flash);
                    metal += _Hot.rgb * claw * (.05 + .5 * beat + .5 * _Flash); c = over(c, float4(metal, ring));
                }
                return float4(saturate(c.rgb), saturate(c.a));
            }
            ENDCG
        }
    }
}
