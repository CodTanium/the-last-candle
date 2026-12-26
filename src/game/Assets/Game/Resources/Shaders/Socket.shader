Shader "NewGame/Socket"
{
    // A spell or skill slot of the HUD, drawn into a small picture by Runtime/Socket.cs: a scene that belongs to the spell, its icon, the cooldown as a clock, a forged rim.
    Properties { _Icon("Icon", 2D) = "black" {} _A("Dark", Color) = (.2,.02,0,1) _B("Main", Color) = (1,.4,.05,1) _C("Hot", Color) = (1,.9,.5,1) }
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
            sampler2D _Icon; float4 _A, _B, _C; float _Kind, _Round, _Picture, _Cd, _Cast, _Ready, _Cant, _Fill, _T, _Hover;
            float streak(float2 p, float n, float speed, float seed) { float2 g = float2(p.x * .7 - _T * speed, p.y * n); float id = floor(g.y); float h = hash(float2(id, seed)); float x = frac(g.x * (.5 + h) + h * 7); float w = .06 + .4 * x * smoothstep(1, .86, x); return pow(x, 3.5) * smoothstep(1, .9, x) * smoothstep(w, w * .3, abs(frac(g.y) - .5)) * step(.3, h) * 1.3; }
            float3 scene(float2 q, float r, float an)
            {
                float t = _T; int k = (int)(_Kind + .5); float3 c = _A.rgb * (.5 + .5 * fbm(q * 2 + 3));
                if (k == 0) { float2 p = float2(q.x * 1.9, q.y * 1.3 - t * 1.5); float n = fbm(p + fbm(p * 1.3 + 4) * .9); float f = saturate(n * 1.9 - (q.y + 1) * .52 - q.x * q.x * .35 + .12); c += lerp(_B.rgb, _C.rgb, smoothstep(.35, .8, f)) * smoothstep(.05, .5, f) * 1.5; float2 e = float2(q.x * 6, q.y * 4 - t * 2.4); float h = hash(floor(e)); c += _C.rgb * step(.86, h) * smoothstep(.22, .02, length(frac(e) - .5)) * (.6 - q.y * .4); }
                else if (k == 1) { float ray = pow(.5 + .5 * sin(an * 8 + t * .6), 6) + .6 * pow(.5 + .5 * sin(an * 12 - t * .9), 10); c += _B.rgb * ray * (1.1 - r * .6) + _C.rgb * exp(-r * 3.2) * (1.1 + .3 * sin(t * 3)); c += _C.rgb * smoothstep(.035, .0, abs(r - .66)) * (.4 + .6 * step(.5, frac(an * 1.9099 + t * .25))); c += _B.rgb * smoothstep(.06, 0, abs(r - frac(t * .45) * 1.1)) * (1 - frac(t * .45)); }
                else if (k == 2) { float2 p = float2(q.x * .8 + q.y * .6, q.y * .8 - q.x * .6); c += _B.rgb * (streak(p, 5, 1.3, 1) + streak(p + .3, 9, 2.1, 7) * .7) * 1.7 + _C.rgb * pow(streak(p, 5, 1.3, 1), 3); float th = smoothstep(.09, .02, abs(q.y - .5 * sin(q.x * 3 + t * .3) + .35)); c += _B.rgb * th * .5; }
                else if (k == 3) { float id = floor(q.x * 4 + 10); float h = hash(float2(id, 3)), up = saturate(.5 + .75 * sin(t * 1.5 - id * .9 + h)); float x = abs(frac(q.x * 4 + 10) - .5) * 2, top = -1 + (1.0 + .7 * h) * up; float s = smoothstep(.05, -.04, x + .06 - saturate((top - q.y) * 1.25)); c += lerp(_B.rgb * .5, _C.rgb, saturate(q.y + 1.0 - x * .7)) * s; c += _B.rgb * fbm(float2(q.x * 2, q.y * 2 - t * .6)) * saturate(.4 - q.y) * .8; }
                else if (k == 4) { float w = sin(r * 15 - t * 6 + fbm(q * 3) * 3); c += _B.rgb * pow(.5 + .5 * w, 3) * (1.2 - r) * 1.4 + _C.rgb * pow(.5 + .5 * w, 12) * (1 - r) ; c *= smoothstep(.0, .3, r) + .05; c += _C.rgb * smoothstep(.05, .0, abs(r - .2)) * .8; }
                else if (k == 5) { float a2 = an + r * 3.2 - t * 1.4; float n = fbm(float2(cos(a2), sin(a2)) * r * 2.6 + t * .15); c += _B.rgb * smoothstep(.35, .8, n) * 1.4 + _C.rgb * pow(streak(q.yx * float2(1, 1), 6, 1.6, 5), 2); }
                else if (k == 6) { float s = frac(t * .55) * 2.3 - .3; float2 p = q - float2(-.5, -.6); float rr = length(p), aa = atan2(p.y, p.x) / 1.5708; float arc = smoothstep(.22, .0, abs(rr - .95)) * smoothstep(s + .02, s - .02, aa) * smoothstep(s - 1.1, s, aa); c += _B.rgb * arc * 1.3 + _C.rgb * pow(arc, 3) * 1.4 + _B.rgb * .16 * fbm(q * 3 + t * .2); }
                else if (k == 7) { float cr = pow(1 - abs(2 * fbm(q * 1.9 + 2) - 1), 9), g = .55 + .45 * sin(t * 2 - r * 4); c += _B.rgb * cr * 2.4 * g + _C.rgb * pow(cr, 3) * 1.8 * g + _B.rgb * exp(-(q.y + 1) * 2.6) * .5; }
                else if (k == 8) { float2 p = q.yx; c += _B.rgb * (streak(-p * float2(-1, 1), 6, 1.4, 2) + .6 * streak(p + .4, 10, 2.2, 9)) * 1.3; c += _C.rgb * smoothstep(.5, .9, fbm(float2(q.x * 3 + t * .3, q.y * 3))) * saturate(-.2 - q.y) * 1.2; }
                else if (k == 9) { float a = abs(atan2(q.x, q.y + .5)); float w = pow(.5 + .5 * sin(length(q - float2(0, -.35)) * 17 - t * 7), 5); c += lerp(_B.rgb, _C.rgb, w) * w * (1.15 - r * .7) * 1.2; }
                else if (k == 10) { float s = lerp(-.95, .8, _Fill) + .05 * sin(q.x * 5 + t * 2.6) + .03 * sin(q.x * 9 - t * 3.8); float in1 = smoothstep(.02, -.02, q.y - s) * step(.01, _Fill); float n = fbm(q * 2 + float2(0, -t * .4)); c = lerp(c * .5, lerp(_A.rgb * 2, _B.rgb, n * 1.4), in1); c += _C.rgb * exp(-abs(q.y - s) * 26) * step(.01, _Fill) * .8; float2 e = float2(q.x * 4, q.y * 4 - t * 1.3); float h = hash(floor(e)); c += _C.rgb * in1 * step(.7, h) * smoothstep(.06, 0, abs(length(frac(e) - .5) - .2)) * .6; }
                else if (k == 11) c += _B.rgb * (streak(q, 6, 1.5, 4) + .7 * streak(q + .2, 11, 2.4, 8)) * 1.5 + _C.rgb * pow(streak(q, 6, 1.5, 4), 3);
                else { float cr = pow(1 - abs(2 * fbm(q * 2.3 + 5) - 1), 12); c = lerp(float3(.035, .032, .035), float3(.09, .08, .085), fbm(q * 4)) + _B.rgb * cr * (.12 + .1 * sin(t * 1.3)); }
                return c;
            }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 q = (i.uv * 2 - 1) * 1.35; float an = atan2(q.y, q.x), len = length(q); float2 b = abs(q) - .68; float box = length(max(b, 0)) + min(max(b.x, b.y), 0) + .68; float r = lerp(box, len, _Round); float t = _T; float4 c = 0;
                float awake = (1 - _Cant) * (1 - step(.001, _Cd)) * step(_Kind, 11.5);

                // light that leaves the slot: a calm breath when ready, a burst on use and when it comes back
                float n = fbm(float2(an * 2.3, len * 3 - t * 1.4)); float au = awake * (.18 + .1 * sin(t * 2.1)) * _Round + _Cast * .9 + _Ready * 1.1 + _Hover * .3; float halo = saturate(1 - (r - .98) / (.1 + .26 * n)); c = float4(lerp(_B.rgb, _C.rgb, halo * halo * saturate(_Cast + _Ready)), halo * halo * saturate(au) * step(.95, r) * smoothstep(1.35, 1.15, len));
                float wave = _Ready > .02 ? smoothstep(.07, 0, abs(r - lerp(1.33, .9, _Ready))) * _Ready : 0; c = over(c, float4(_C.rgb, wave * .9 * smoothstep(1.35, 1.25, max(abs(q.x), abs(q.y)))));

                if (r < .88)
                {
                    float2 p = q / .88; float3 col = scene(p, length(p), an) * lerp(.72, 1, awake);
                    // the icon breathes; a painted spell glows into the scene, a skill sign is bone with the colour of its power round it
                    float z = 1 + .035 * sin(t * 2.3) + _Cast * .28; float2 wob = float2(noise(q * 5 + t * 1.3), noise(q * 5 - t * 1.1 + 9)) - .5; float2 iu = q / (_Picture > .5 ? 1.72 : 1.42) / z + .5 + wob * .014 * awake;
                    float4 ic = tex2D(_Icon, saturate(iu)); float inside = step(abs(iu.x - .5), .5) * step(abs(iu.y - .5), .5); ic.a *= inside;
                    if (_Picture > .5) { float3 g = ic.rgb * ic.a; col *= 1 - .45 * ic.a * saturate(dot(g, .8)); col += g * (1.25 + .5 * _Cast); }
                    else if (_Kind < 11.5) { float o = 0; for (int s = 0; s < 8; s++) { float2 d = float2(cos(s * .785), sin(s * .785)) * .05; o += tex2D(_Icon, saturate(iu + d)).a; } o = saturate(o / 5) * inside; col = lerp(col, _A.rgb * .25, o * .75); col += _B.rgb * o * (1 - ic.a) * (.35 + .25 * sin(t * 2.3) * awake); float bright = saturate(dot(ic.rgb, .45)); col = lerp(col, lerp(float3(1, .95, .84), _C.rgb + .15, .35) * (.45 + .6 * bright), ic.a); }

                    float grey = dot(col, float3(.3, .55, .15)); col = lerp(col, float3(.55, .62, .85) * grey * .55, _Cant);
                    if (_Cd > .001) { float a = frac(atan2(q.x, q.y) / 6.28318 + 1); float gone = 1 - _Cd; float shade = step(gone, a); col = lerp(col, grey * float3(.2, .2, .24), shade * .88); float d = abs(a - gone); d = min(d, 1 - d) * 6.28318 * len; col += _C.rgb * (exp(-d * 45) * 1.3 + exp(-d * 9) * .3) * smoothstep(0, .25, len); }
                    col += _C.rgb * _Cast * (.35 + .8 * exp(-len * 2)) + _C.rgb * _Ready * .5; col *= smoothstep(1.02, .5, r) * .55 + .5; col += .16 * smoothstep(.5, .9, q.y + .15 * q.x) * smoothstep(.88, .7, r) * (1 - .6 * _Cant);
                    c = over(c, float4(col, smoothstep(.88, .865, r)));
                }

                // the forged rim, a small brother of the globes: runes that fill again while the spell cools down
                float claw = _Round > .5 ? pow(abs(sin(an * 2)), 18) : 0; float ro = 1 + claw * .1, ri = .85 - claw * .03; float ring = smoothstep(ri, ri + .02, r) * smoothstep(ro, ro - .025, r);
                if (ring > 0)
                {
                    float k = (r - ri) / (ro - ri); float2 nn = q / max(len, 1e-3) * cos(k * 3.1416); float li = saturate(.42 + .5 * dot(nn, float2(-.45, .89))); float3 m = lerp(float3(.035, .022, .012), float3(.85, .56, .25), li * li) * (.82 + .36 * noise(float2(an * 18, r * 30))) * smoothstep(0, .16, k) * smoothstep(1, .84, k) + .01;
                    float a = frac(atan2(q.x, q.y) / 6.28318 + 1); float cell = abs(frac(a * 24) - .5); float mark = smoothstep(.28, .18, cell) * smoothstep(.22, .34, k) * smoothstep(.78, .66, k) * (1 - saturate(claw * 3)) * step(_Kind, 11.5); float lit = step(a, 1 - _Cd) * (1 - .85 * _Cant); m = lerp(m, m * .25, mark); m += (_B.rgb + _C.rgb * .35) * mark * lit * (.7 + .3 * sin(t * 2.4 + floor(a * 24) * 1.7) + _Cast + _Ready * 1.5); m += _C.rgb * claw * (_Cast + _Ready) * .7; c = over(c, float4(m, ring));
                }
                return saturate(c);
            }
            ENDCG
        }
    }
}
