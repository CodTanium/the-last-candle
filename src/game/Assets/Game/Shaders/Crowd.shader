Shader "NewGame/Crowd"
{
    // Thousands of spectators as a few benches of people, repeated (Runtime/Crowd.cs).
    // _NGCrowd (Runtime/Colosseum.cs): x how wild they are 0..1, y where the wave is now 0..1, z how strong it is, w free.
    Properties { _Smooth("Smooth", Float) = .12 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Scenery.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Smooth; CBUFFER_END float4 _NGCrowd;
        float4 _Temper; float _Colours;   // each flock its own (Crowd.cs): x as one body, y speed, z size of the movement, w how easily they get up; _Colours: 0 army, 1 senate, 2 people
        // a bench of people is one mesh. a: part / 255, arm, height / 2, shade; s: the shoulder of this point, side; from the seat; r: where this person sits on the bench (x, z); q: own number, light of the lamps on the bench / 2, height of the seat / 2
        struct A { float4 v : POSITION; float4 n : NORMAL; float4 a : TEXCOORD0; float4 s : TEXCOORD1; float2 r : TEXCOORD2; float4 q : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; float fog : TEXCOORD3; half4 k : TEXCOORD4; };
        static const half3 Cloth[36] = {
            half3(.52,.06,.05), half3(.60,.09,.06), half3(.46,.05,.05), half3(.66,.60,.50), half3(.56,.08,.05), half3(.36,.24,.14), half3(.18,.28,.16), half3(.50,.38,.22), half3(.58,.07,.05), half3(.30,.30,.24), half3(.70,.64,.54), half3(.40,.16,.08),
            half3(.90,.88,.84), half3(.86,.83,.78), half3(.93,.91,.88), half3(.84,.78,.66), half3(.90,.88,.84), half3(.62,.44,.62), half3(.86,.66,.34), half3(.50,.68,.72), half3(.88,.84,.78), half3(.80,.52,.50), half3(.92,.90,.86), half3(.70,.74,.56),
            half3(.62,.52,.38), half3(.48,.30,.18), half3(.74,.42,.10), half3(.16,.27,.46), half3(.20,.36,.20), half3(.62,.10,.08), half3(.78,.72,.60), half3(.36,.24,.16), half3(.30,.42,.48), half3(.68,.62,.52), half3(.42,.40,.36), half3(.80,.58,.24) };
        static const half3 Skin[6] = { half3(.80,.56,.42), half3(.72,.48,.34), half3(.62,.40,.27), half3(.50,.31,.20), half3(.36,.21,.13), half3(.25,.145,.09) };
        static const half3 Hair[6] = { half3(.05,.035,.03), half3(.12,.07,.04), half3(.24,.13,.06), half3(.46,.32,.16), half3(.40,.38,.36), half3(.72,.70,.66) };
        // the surfaces that are the same for everybody: from part 6 on. w = shine (over 1: metal)
        static const half4 Fixed[14] = { half4(.62,.42,.14,1.5), half4(.80,.80,.78,.5), half4(.02,.02,.025,.4), half4(.36,.04,.04,.4), half4(.50,.51,.54,1.6), half4(.88,.86,.80,.1), half4(.30,.05,.34,.3), half4(.86,.60,.20,1.6), half4(.52,.05,.04,.15), half4(.12,.09,.07,.1), half4(.50,.27,.11,.2), half4(1,.55,.18,0), half4(.05,.42,.36,.5), half4(.74,.66,.52,.4) };
        V vert(A i)
        {
            V o; UNITY_SETUP_INSTANCE_ID(i); float3 v = i.v.xyz, root = TransformObjectToWorld(float3(i.r.x, 0, i.r.y)); float h = nh(root.xz * 3.7 + i.q.x * 9), h2 = nh(root.zx * 5.3 + 9 + i.q.x * 9), t = _Time.y; float up = i.a.z * 2, tilt = up; float turn = frac(atan2(root.x, root.z) / 6.2831853 + 1);
            float easy = h * .75 / max(_Temper.w, .05), wild = smoothstep(easy, easy + .3, _NGCrowd.x) * _Temper.z; float d = abs(frac(turn - _NGCrowd.y + .5) - .5); float wave = exp(-d * d * 260) * _NGCrowd.z * saturate(_Temper.z * 1.6);
            float own = h * 60, all = (root.x + root.z) * .05, speed = lerp((5 + 3 * h), 5.2, _Temper.x) * _Temper.y, ph = t * speed + lerp(own, all, _Temper.x), beat = sin(ph); beat = lerp(beat, sign(beat) * pow(abs(beat), .4), _Temper.x);
            if (i.a.y > .5) { float3 sh0 = float3(i.r.x + i.s.x, i.q.z * 2 + i.s.y * 1.2, i.r.y + i.s.z), r = v - sh0; float L = length(r); float k = saturate(wild * (.62 + .5 * beat) + wave * 1.1); float3 to = normalize(r / max(L, .001) * .16 + float3(sin(h * 90 + i.s.w * 2) * .22 * (1 - _Temper.x), 1, cos(h * 70) * .22) + float3(sin(t * 6 + own), 0, cos(t * 5 + h * 40)) * .16 * wild * (1 - _Temper.x)); v = sh0 + lerp(r, to * L, k); }
            v.y += wild * abs(sin(ph * .5)) * .15 + wave * .34; float lean = (sin(t * (.5 + h * .6) + h * 30) * .035 + sin(t * 3.1 + h * 8) * .05 * wild) * tilt * (1 - .7 * _Temper.x); v.xz += float2(cos(h * 77), sin(h * 77)) * lean;
            int part = (int)(i.a.x * 255 + .5), pal = (int)(_Colours + .5) * 12; half3 c = 1; half sh = .1, metal = 0, glow = 0; half3 skin = Skin[(int)(h2 * 5.99)], hair = Hair[(int)(frac(h * 13.7) * 5.99)], cl = Cloth[pal + (int)(frac(h * 7.1 + h2) * 11.99)], tr = Cloth[pal + (int)(frac(h2 * 9.3 + h) * 11.99)];
            if (part <= 1) { c = skin; sh = .28; } else if (part == 2) c = cl; else if (part == 3) c = lerp(cl, tr, step(.6, frac(h * 31))); else if (part == 4) c = tr; else if (part == 5) c = hair; else { half4 f = Fixed[min(part - 6, 13)]; c = f.rgb; sh = frac(f.w); metal = f.w > 1 ? .7 : 0; if (part == 17) glow = 5.5 * (.8 + .2 * sin(t * 13 + own) * sin(t * 7.3 + own)); }
            half warm = i.q.y * 2 * (.85 + .15 * sin(t * 9 + root.x) * sin(t * 6.1 + root.z)); o.k = half4(sh, metal, glow, warm); o.c = half4(c * lerp(.8, 1.12, frac(h * 19)), i.a.w); o.w = TransformObjectToWorld(v); o.n = TransformObjectToWorldNormal(i.n.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            { HeroWindow(i.w, i.p.xy); float3 n = normalize(i.n); if (!front) n = -n; _ngMetal = i.k.y; half3 col = LitScene(i.w, n, i.c.rgb, i.k.x, i.c.a, i.p, i.c.rgb * i.k.z + i.c.rgb * half3(1, .55, .24) * i.k.w); return half4(MixFog(col, i.fog), 1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            half4 frag(V i) : SV_Target { HeroWindow(i.w, i.p.xy); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { HeroWindow(i.w, i.p.xy); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
