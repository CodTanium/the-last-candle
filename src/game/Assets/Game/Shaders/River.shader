// The river of the jungle: like Water, but it flows. uv.x = across (-1..1), uv.y = metres downstream; the second uv = direction of the stream.
Shader "NewGame/River"
{
    Properties { _Deep("Deep", Color) = (0.01,0.05,0.06,0.78) _Light("Light", Color) = (0.25,0.6,0.6,1) _Speed("Speed", Float) = 1.5 _Wide("Half width", Float) = 17 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #include "Scenery.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Deep; float4 _Light; float _Speed; float _Wide; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float fog : TEXCOORD1; float2 uv : TEXCOORD2; float2 d : TEXCOORD3; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0, float2 d : TEXCOORD1) { V o; o.uv = uv; o.d = d; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            float h2(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h2(i), h2(i+float2(1,0)), f.x), lerp(h2(i+float2(0,1)), h2(i+1), f.x), f.y); }
            float hgt(float2 p) { float t = _Time.y; return ns(p*1.7 + t*float2(.35,.2)) + .5*ns(p*3.9 - t*float2(.3,.45)) + .25*ns(p*8.3 + t*float2(-.5,.6)); }
            // light lines on the bottom: two drifting nets of ridges, bright only where both meet
            float net(float2 p) { float2 w = float2(ns(p*1.3 + _Time.y*.25), ns(p*1.3 - _Time.y*.22 + 7)); return 1 - abs(2*ns(p + w*1.4) - 1); }
            float caus(float2 p) { float t = _Time.y; float k = min(net(p*1.75 + float2(t*.12, 0)), net(p*2.2 - float2(0, t*.15) + 31)); return pow(saturate(k), 9); }
            float4 frag(V i) : SV_Target
            {
                // the middle runs faster than the banks; two layers slide over each other so no pattern stands still
                float mid = 1 - i.uv.x * i.uv.x; float2 q = float2(i.uv.x * _Wide, i.uv.y - _Time.y * _Speed), q2 = float2(q.x, (i.uv.y - _Time.y * _Speed * 1.7) * .45) + 13; float e = .06; float a = hgt(q) * .6 + hgt(q2 * .6) * .5, ax = hgt(q + float2(e,0)) * .6 + hgt((q2 + float2(e,0)) * .6) * .5, ay = hgt(q + float2(0,e)) * .6 + hgt((q2 + float2(0,e*.45)) * .6) * .5;
                float2 dn = float2(a - ax, a - ay) * 1.3, dir = normalize(i.d + 1e-5), side = float2(dir.y, -dir.x); if (_NGRain > 0) dn += (Ring(i.w.xz * 1.7, 0) + Ring(i.w.xz * 2.6 + 5, 4)) * .5 * _NGRain; float2 nw = side * dn.x + dir * dn.y; float3 n = normalize(float3(nw.x, 1, nw.y)); n = normalize(lerp(float3(0,1,0), n, .6));
                float3 vd = normalize(GetCameraPositionWS() - i.w); float2 uv = i.p.xy / _ScaledScreenParams.xy;
                float scene = LinearEyeDepth(SampleSceneDepth(uv + n.xz*.01), _ZBufferParams), own = i.p.w; float gap = scene - own; float foam = saturate(1 - gap*2.2) * smoothstep(.35, .75, ns(q*2.3) + saturate(.5 - gap)); 
                float streak = smoothstep(.72, .9, ns(float2(q.x*1.9, q.y*.22)) * .6 + ns(float2(q.x*4.3, q.y*.5) + 9) * .45) * mid; foam = saturate(foam + streak * .35);
                float3 col = _Deep.rgb + _Light.rgb * .10 * SampleSH(n) * 4; float3 spec = 0;
                Light m = GetMainLight(TransformWorldToShadowCoord(i.w)); spec += m.color * m.shadowAttenuation * pow(saturate(dot(n, normalize(m.direction + vd))), 700) * 1.3; float3 dif = m.color * m.shadowAttenuation * .12;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); uint cnt = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cnt) Light l = GetAdditionalLight(lightIndex, i.w); if (!IsMatchingLightLayer(l.layerMask, GetMeshRenderingLayer())) continue; float3 lc = l.color * l.distanceAttenuation; dif += lc * .10; spec += lc * pow(saturate(dot(n, normalize(l.direction + vd))), 140) * 1.2; LIGHT_LOOP_END
                #endif
                float deep = saturate((scene - own)*2.5); float line_ = caus(q - vd.xz*.25) * deep * saturate(1.6 - (scene - own)*.35); col += (_Light.rgb * .10 + dif * 1.3) * line_ * .85; float edge = pow(1 - saturate(vd.y), 3); col += (_Light.rgb * .10 + unity_AmbientSky.rgb * .55) * edge + unity_AmbientSky.rgb * .10 * saturate(n.x * 2 + n.z * 2);
                col += _Light.rgb * dif + min(spec, 1.1) + foam * (.25 + dif * 2.4 + unity_AmbientSky.rgb * .5); float al = saturate(lerp(.18, _Deep.a, saturate(gap*.55)) + foam*.5 + line_*.12 + dot(spec, .33));
                half4 mir = Mirror(i.w, n * 1.6, .04 + .3 * foam); float fr = saturate(Fresnel(normalize(lerp(float3(0,1,0), n, .6)), vd) * 2.4 + .34) * mir.a * (1 - foam * .8); col = lerp(col, mir.rgb, fr); al = saturate(al + fr * (1 - al)); return float4(MixFog(col, i.fog), al);
            }
            ENDHLSL
        }
    }
}
