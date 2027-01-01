// Molten rock: a skin of dark, cooled plates that drifts on a hot stream. Everything is computed from the place in the world, so any flat mesh works.
//   temperature decides the colour (as with real glowing rock): yellow-white where it is open and quick, then orange, then deep red at the edge of a plate, then black stone
//   two layers of the same flow, each reset in turn, so the pattern bends round the current without tearing (flow map with two phases)
//   _Hot = colour of the hot middle (any colour: frost and rift use blue and violet), _Crust = the stone, _Scale = size of the plates, _Open = how much of it lies open
Shader "NewGame/Lava"
{
    Properties { _Hot("Hot", Color) = (3,1.35,0.2,1) _Crust("Crust", Color) = (0.05,0.014,0.01,1) _Scale("Scale", Float) = 1 _Open("Open", Range(0,1)) = 0.16 _Speed("Speed", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Hot; float4 _Crust; float _Scale; float _Open; float _Speed; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float fog : TEXCOORD1; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            float2 h2(float2 p) { float3 q = frac(p.xyx * float3(.1031,.1030,.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h2(i).x, h2(i+float2(1,0)).x, f.x), lerp(h2(i+float2(0,1)).x, h2(i+1).x, f.x), f.y); }
            float fb(float2 p) { return ns(p)*.5 + ns(p*2.03+17)*.27 + ns(p*4.1+5)*.15 + ns(p*8.3+9)*.08; }
            // plates: x = distance to the nearest edge (0 on the edge), y = a number of its own for every plate
            float2 plates(float2 p) { float2 g = floor(p), f = frac(p), mr = 0, mg = 0; float a = 8; [unroll] for (int y=-1;y<=1;y++) [unroll] for (int x=-1;x<=1;x++) { float2 o = float2(x,y); float2 r = o + .12 + .76*h2(g+o) - f; float d = dot(r,r); if (d<a) { a=d; mr=r; mg=o; } }
                float e = 8; [unroll] for (int j=-1;j<=1;j++) [unroll] for (int i=-1;i<=1;i++) { float2 o = mg + float2(i,j); float2 r = o + .12 + .76*h2(g+o) - f; float2 d = r - mr; if (dot(d,d) > 1e-4) e = min(e, dot(.5*(mr+r), normalize(d))); } return float2(e, h2(g+mg+3.7).y); }
            // the current: a slow stream with eddies (the turn of a noise, so it never piles up)
            float2 current(float2 p) { float e = .35; float2 q = p*.07; float n = fb(q); return float2(.8,.35) + float2(fb(q+float2(0,e)) - n, n - fb(q+float2(e,0))) * 2.2; }
            // height of the skin and heat below it at one place
            float3 skin(float2 q)
            {
                float2 bend = float2(ns(q*2.6), ns(q*2.6+31)) - .5; float2 big = plates(q*.55 + bend*.34), small = plates(q*1.75 + bend*.6 + 7); float grain = fb(q*6.5);
                float lane = smoothstep(.62 - .34*_Open, .80 - .30*_Open, fb(q*.30 + 11) + .12*bend.x);                       // wide lanes where the skin is torn open
                float gap = lerp(.040, .13, lane), rim = big.x - gap*(.55 + .9*grain); float h = smoothstep(0, .10, rim) * (.72 + .28*big.y); float fine = small.x - lerp(.012,.10,lane)*(.4+grain); h *= lerp(.45 + .55*smoothstep(0,.07,fine), 1, .35*big.y); h = saturate(h * (1 - .82*lane*smoothstep(.35,.75,fb(q*1.3+3))));
                float heat = saturate(1 - h*1.55) * (.40 + .24*lane + .40*fb(q*2.2+20)) + .22*lane*(1-h); float core = saturate(1 - big.x/max(gap*(.55 + .9*grain), .01)); heat *= lerp(.52, 1.22, core*core) * lerp(.50, 1.12, smoothstep(.34,.62,fb(q*.34+40)));   // hottest in the middle of a crack; some fields have almost gone out
                return float3(h*(.55 + .45*fb(q*13+3)) , heat, big.y);
            }
            float3 glow(float t) { float m = max(_Hot.r, max(_Hot.g, _Hot.b)); float3 c = _Hot.rgb / m; float3 dark = c*c*c * float3(.9,.75,.9); float3 white = c + float3(.0,.32,.16)*(1-c); float3 o = lerp(dark*.10, dark*.55, smoothstep(.05,.30,t)); o = lerp(o, c*.40, smoothstep(.25,.55,t)); o = lerp(o, white*.95, smoothstep(.58,.98,t)); return o * min(m, 3) * smoothstep(.02,.22,t); }
            float4 frag(V i) : SV_Target
            {
                float2 b = i.w.xz * _Scale; float time = _Time.y * _Speed; float2 v = current(b) * .075; const float T = 7; float o = ns(b*.21)*.6; float f0 = frac(time/T + o), f1 = frac(time/T + o + .5); float w = smoothstep(.15,.85,abs(f0*2 - 1));
                float2 q0 = b - v*f0*T + 0, q1 = b - v*f1*T + 23.7; float3 a0 = skin(q0), a1 = skin(q1); float3 s = lerp(a0, a1, w); float near = saturate(1 - i.p.w/170);
                // slope of the skin: light from the sun and the sky on real plates
                float e = .035; float2 dx = float2(e,0), dy = float2(0,e); float hx = lerp(skin(q0+dx).x, skin(q1+dx).x, w), hy = lerp(skin(q0+dy).x, skin(q1+dy).x, w); float3 n = normalize(float3((s.x-hx)*(.10/e)*near, .22, (s.x-hy)*(.10/e)*near)); 
                Light L = GetMainLight(); float3 look = normalize(_WorldSpaceCameraPos - i.w); float3 half_ = normalize(L.direction + look); float3 sky = SampleSH(n); float3 alb = _Crust.rgb*.55 + float3(.030,.031,.036)*(.45 + .9*s.z) + .025*fb(b*9); 
                float gloss = pow(saturate(dot(n, half_)), 42) * .55 * s.x, fres = pow(1 - saturate(dot(n, look)), 4) * .45; float3 rock = alb * (sky + L.color * saturate(dot(n, L.direction))) + (L.color*gloss + sky*fres) * .10 * smoothstep(.25,.8,s.x);
                rock = lerp(rock, dot(rock, .333), .65) * (.45 + 1.3*fb(b*2.7+60)); float pulse = .90 + .10*sin(_Time.y*.9 + fb(b*.4)*14); float t = s.y * pulse; float3 fire = glow(t); float3 lit = _Hot.rgb/max(_Hot.r, max(_Hot.g,_Hot.b)) * .20 * smoothstep(.75,.2,s.x) * smoothstep(0,.25,s.x);                 // hot stone at the rim of a plate
                return float4(lerp(MixFog(rock*saturate(s.x*2.2+.15) + fire + lit, i.fog), rock*saturate(s.x*2.2+.15) + fire + lit, .55), 1);
            }
            ENDHLSL
        }
        // the two depth passes: needed since the renderer paints only what it has found to be visible (depth priming)
        Pass
        {
            Tags { "LightMode"="DepthOnly" } Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Hot; float4 _Crust; float _Scale; float _Open; float _Speed; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Hot; float4 _Crust; float _Scale; float _Open; float _Speed; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
