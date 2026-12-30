Shader "NewGame/Water"
{
    Properties { _Deep("Deep", Color) = (0.01,0.05,0.06,0.78) _Light("Light", Color) = (0.25,0.6,0.6,1) }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Mirror.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Deep; float4 _Light; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float fog : TEXCOORD1; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            float h2(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h2(i), h2(i+float2(1,0)), f.x), lerp(h2(i+float2(0,1)), h2(i+1), f.x), f.y); }
            float hgt(float2 p) { float t = _Time.y; return ns(p*1.7 + t*float2(.35,.2)) + .5*ns(p*3.9 - t*float2(.3,.45)) + .25*ns(p*8.3 + t*float2(-.5,.6)); }
            // light lines on the bottom: two drifting nets of ridges, bright only where both meet
            float net(float2 p) { float2 w = float2(ns(p*1.3 + _Time.y*.25), ns(p*1.3 - _Time.y*.22 + 7)); return 1 - abs(2*ns(p + w*1.4) - 1); }
            float caus(float2 p) { float t = _Time.y; float k = min(net(p*1.75 + float2(t*.12, 0)), net(p*2.2 - float2(0, t*.15) + 31)); return pow(saturate(k), 9); }
            float4 frag(V i) : SV_Target
            {
                float2 q = i.w.xz; float e = .06, a = hgt(q); float3 n = normalize(float3((a - hgt(q+float2(e,0)))*1.1, 1, (a - hgt(q+float2(0,e)))*1.1)); n = normalize(lerp(float3(0,1,0), n, .55));
                float3 vd = normalize(GetCameraPositionWS() - i.w); float2 uv = i.p.xy / _ScaledScreenParams.xy;
                float scene = LinearEyeDepth(SampleSceneDepth(uv + n.xz*.01), _ZBufferParams), own = i.p.w; float foam = saturate(1 - (scene - own)*7) * (.55 + .45*sin(a*9 + _Time.y*2));
                float3 col = _Deep.rgb + _Light.rgb * .10 * SampleSH(n) * 4; float3 spec = 0;
                Light m = GetMainLight(TransformWorldToShadowCoord(i.w)); spec += m.color * m.shadowAttenuation * pow(saturate(dot(n, normalize(m.direction + vd))), 700) * 1.3; float3 dif = m.color * m.shadowAttenuation * .12;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); uint cnt = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cnt) Light l = GetAdditionalLight(lightIndex, i.w); if (!IsMatchingLightLayer(l.layerMask, GetMeshRenderingLayer())) continue; float3 lc = l.color * l.distanceAttenuation; dif += lc * .10; spec += lc * pow(saturate(dot(n, normalize(l.direction + vd))), 140) * 1.2; LIGHT_LOOP_END
                #endif
                float deep = saturate((scene - own)*2.5); float line_ = caus(q - vd.xz*.25) * deep * saturate(1.6 - (scene - own)*.35); col += (_Light.rgb * .10 + dif * 1.3) * line_ * .85; float edge = pow(1 - saturate(vd.y), 3); col += _Light.rgb * edge * .12;
                col += _Light.rgb * dif + min(spec, 1.1) + foam * _Light.rgb * (.12 + dif * 1.2); float al = saturate(_Deep.a + foam*.3 + line_*.12 + dot(spec, .33));
                half4 mir = Mirror(i.w, n * 1.6, .04 + .3 * foam); float fr = saturate(Fresnel(normalize(lerp(float3(0,1,0), n, .6)), vd) * 2.4 + .34) * mir.a * (1 - foam * .8); col = lerp(col, mir.rgb, fr); al = saturate(al + fr * (1 - al)); return float4(MixFog(col, i.fog), al);
            }
            ENDHLSL
        }
    }
}
