// A mark on the floor painted into a box: whatever lies inside the box (stone, steps, sand, roots) gets the picture. _Look = element, level 1..5, seed, radius in metres. _Age = grown 0..1, left 1..0, seconds.
Shader "NewGame/Sigil"
{
    Properties { _Look("Element, level, seed, radius", Vector) = (1,3,0,2) _Age("Grown, left, seconds", Vector) = (1,1,0,0) [HDR]_Color("Color", Color) = (1,.45,.12,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Look, _Age, _Color; CBUFFER_END
            struct A { float4 p : POSITION; }; struct V { float4 p : SV_POSITION; };
            V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); return o; }

            float  h1(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 h2(float2 p) { return float2(h1(p), h1(p + 17.7)); }
            float  ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h1(i), h1(i+float2(1,0)), f.x), lerp(h1(i+float2(0,1)), h1(i+1), f.x), f.y); }
            float  fbm(float2 p) { return ns(p)*.55 + ns(p*2.1+9)*.29 + ns(p*4.3+21)*.16; }
            float  ridge(float2 p) { float a = 1-abs(ns(p)*2-1), b = 1-abs(ns(p*2.2+7)*2-1); return a*a*a*.7 + b*b*b*.4; }
            float2 cell(float2 p) { float2 g = floor(p), f = frac(p); float a = 9, b = 9; for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++) { float2 o = float2(x,y); float d = length(o + h2(g+o) - f); if (d < a) { b = a; a = d; } else b = min(b, d); } return float2(a, b - a); }   // nearest, distance to the crack
            float  lin(float d, float w, float aa) { return 1 - smoothstep(w, w + aa, abs(d)); }
            float2x2 rot(float a) { float s, c; sincos(a, s, c); return float2x2(c,-s,s,c); }

            // one sign: a few strokes chosen by a number
            float glyph(float2 u, float k, float aa) { float s = 0; float2 q = abs(u); if (q.x > .5 || q.y > .5) return 0; float n = floor(k * 64); s = max(s, lin(u.x, .05, aa) * step(q.y, .4)); if (fmod(n,2) > .5) s = max(s, lin(u.y - .2, .05, aa) * step(q.x, .28)); if (fmod(floor(n/2),2) > .5) s = max(s, lin(u.y + .22 - q.x*.8, .05, aa) * step(q.x, .3)); if (fmod(floor(n/4),2) > .5) s = max(s, lin(length(u) - .24, .05, aa)); if (fmod(floor(n/8),2) > .5) s = max(s, lin(u.x + u.y - .1, .05, aa) * step(length(u), .42)); return s; }
            float band(float2 p, float r0, float r1, float n, float turn, float seed, float aa) { float r = length(p); float a = atan2(p.y, p.x) / 6.28318 + turn; float c = a * n; float id = fmod(floor(c) + n*8, n); float2 u = float2(frac(c) - .5, (r - (r0+r1)*.5) / (r1-r0)); return glyph(u, h1(float2(id, seed)), aa / (r1-r0)) * step(r0, r) * step(r, r1); }
            float star(float2 p, float n, float s, float aa) { float d = 9; for (int i = 0; i < 8; i++) { if (i >= n) break; float a = 6.28318 * i / n, b = a + 6.28318 * s / n; float2 A = float2(cos(a), sin(a)), B = float2(cos(b), sin(b)), pa = p - A, ba = B - A; d = min(d, length(pa - ba * saturate(dot(pa,ba)/dot(ba,ba)))); } return lin(d, .012, aa); }

            float4 frag(V i) : SV_Target
            {
                float2 uv = i.p.xy / _ScaledScreenParams.xy; float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 wp = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP); float3 o = TransformWorldToObject(wp); float2 p = o.xz * 2; float r = length(p);
                float3 nn = cross(ddy(wp), ddx(wp)); float up = abs(nn.y) / max(1e-6, length(nn));
                if (abs(o.y) > .5 || r > 1.02) return 0;
                float e = _Look.x, L = _Look.y, sd = _Look.z, R = _Look.w, t = _Age.z, aa = max(.006, fwidth(r) * 1.4); if (aa > .2) aa = .02; float a = atan2(p.y, p.x); float2 m = p * R;
                float body = saturate((_Age.x * 1.05 - r) * 7), soft = 1 - smoothstep(.35, .98, r), pat = 0, dark = 0; float3 col = _Color.rgb / max(.35, max(_Color.r, max(_Color.g, _Color.b))), tone = col;

                if (e < .5)      { float2 c = cell(m * 1.5 + sd); pat = (1 - smoothstep(.0, .10, c.y)) * 1.5 * saturate(1.3 - r + ns(m*2+sd)*.4); dark = soft * .55; tone = lerp(col, float3(1,.62,.22), .45); }
                else if (e < 1.5) { float2 q = m * 1.7 + sd; float w = fbm(q + float2(0, t*.5)); float k = ridge(q + w * .9 - normalize(p + 1e-4) * t * .35); pat = pow(saturate(k), 1.6) * 1.9 + pow(saturate(w * 1.2 - r * .55), 3) * 1.6; dark = soft * .8; tone = lerp(float3(1,.16,.02), float3(1,.55,.10), saturate(pat * .42)); }
                else if (e < 2.5) { float2 c = cell(m * 1.9 + sd), f = cell(m * 6 + sd); float spoke = pow(abs(cos(a * 3)), 60) + pow(abs(cos(a * 3 + 1.047 * .5)), 90) * .6; pat = (1 - smoothstep(0, .06, c.y)) * .9 + (1 - smoothstep(0, .10, f.y)) * .35 + spoke * saturate(1 - r) * .9 + .28 * soft; dark = 0; tone = lerp(col, float3(.85,.97,1), saturate(pat * .6)); }
                else if (e < 3.5) { float ray = pow(abs(cos(a * 6 + t * .25)), 14) * saturate(1.05 - r) * smoothstep(.12, .3, r); pat = ray * .95 + lin(r - .3, .012, aa) + lin(r - .16, .02, aa) * .8 + soft * .22 + exp(-r * r * 22) * .9; tone = lerp(col, float3(1,.97,.82), saturate(pat * .3)); }
                else if (e < 4.5) { float2 q = mul(rot(r * 3.6 - t * 1.1), p) * R; float k = ridge(q * 1.3 + sd); pat = pow(saturate(k), 1.8) * 1.7 * saturate(1.25 - r) + (1 - smoothstep(.0, .09, abs(r - .22 - .02 * sin(t * 5)))) * .5; dark = saturate(1 - r) * .95; tone = lerp(col, float3(.95,.6,1), saturate(pat * .45)); }
                else if (e < 5.5) { float s = floor(t * 13); float2 q = m * 1.25 + sd + h2(float2(s, sd)) * 3; float k = 1 - abs(ns(q + fbm(q * 2.5) * .9) * 2 - 1); pat = pow(saturate(k), 16) * 2.6 * saturate(1.25 - r) + pow(saturate(1 - abs(ns(q * 1.7 + 31) * 2 - 1)), 22) * 1.5 + soft * .10; dark = soft * .3; tone = lerp(col, 1, saturate(pat * .5)); }
                else if (e < 6.5) { float2 q = m * 2 + sd; float2 c = cell(q + float2(sin(t + q.y), cos(t * .8 + q.x)) * .16); pat = (1 - smoothstep(.0, .12, abs(c.x - .34))) * .75 + fbm(m * 1.4 + t * .25) * soft * .9; dark = soft * .5; }
                else             { float n = ns(float2(a * 3.2, sd)) * .5 + ns(float2(a * 9, sd + 4)) * .3; float w = smoothstep(.02, -.05, r - .35 - n * .75); pat = w * (.35 + .5 * ridge(m * 2 + sd)); dark = w * .75; }

                float edge = 1 - smoothstep(.62 + .12 * fbm(m * 2 + sd), .97, r); pat *= edge * (.55 + .13 * L); dark *= edge;
                float sign = 0;
                if (L > 1.5) sign += lin(r - .93, .013, aa) + lin(r - .885, .004, aa) * .7 + lin(r - .93, .035, aa) * step(.94, frac(a * 1.90986)) * .8;
                if (L > 2.5) sign += band(p, .70, .86, 18, t * .035, sd, aa) + lin(r - .68, .006, aa) * .8;
                if (L > 3.5) { float n = e < 1.5 ? 5 : e < 2.5 ? 6 : e < 3.5 ? 8 : e < 4.5 ? 7 : 6, st = e < 2.5 && e > 1.5 ? 2 : n > 6 ? 3 : 2; sign += star(mul(rot(-t * .22), p) / .67, n, st, aa / .67) * .9; }
                if (L > 4.5) { sign += band(p, .44, .54, 14, -t * .06, sd + 3, aa) * .9 + lin(r - .42, .005, aa) + lin(r - .56, .005, aa); pat += exp(-r * r * 9) * (.7 + .3 * sin(t * 8)); }
                float hot = 1 + 1.2 * saturate(1 - t * 3); float lead = lin(r - _Age.x * 1.02, .03, .06) * saturate(1 - t * 3.5) * 1.6;
                float left = _Age.y, flat01 = smoothstep(.35, .7, up); float3 c3 = (tone * pat + lerp(col, 1, .06) * sign * (.75 + .25 * sin(t * 6 + r * 9)) * 1.25 + col * lead) * body * hot * left * flat01;
                c3 *= .24 + .03 * L; return float4(c3, saturate(dark * body * left * flat01 * .75 + dot(c3, .18)));
            }
            ENDHLSL
        }
    }
}
