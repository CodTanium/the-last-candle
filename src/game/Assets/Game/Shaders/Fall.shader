Shader "NewGame/Fall"
{
    // Falling water, built like the big games do it (docs/WATERFALLS.md): three sheets with their own streams. Editor/FallBuilder.cs writes into the mesh how long ago the water left the lip,
    // so the pattern runs faster and gets longer on the way down by itself. Clear and whole at the lip, torn into strands and white further down, white where it hits a ledge.
    // uv: across -1..1, seconds since the lip. uv2: metres across, sheet 0..2, way down 0..1, hit 0..1. tangent: the side.
    Properties { _Deep("Deep", Color) = (.05,.2,.22,.8) _Foam("Foam", Color) = (.9,.96,1,1) _Speed("Speed", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-18" "RenderType"="Transparent" }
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
            CBUFFER_START(UnityPerMaterial) float4 _Deep, _Foam; float _Speed; CBUFFER_END
            struct A { float4 v : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float3 w : TEXCOORD2; float3 n : TEXCOORD3; float3 s : TEXCOORD4; float fog : TEXCOORD5; };
            float n2(float2 p) { return nn(p) * .66 + nn(p * 2.13 + 5.2) * .34; }
            // how much water is here: broad streams that wander, and fine threads in them
            float body(float x, float t, float4 k) { float s = k.y * 17.3; x += (nn(float2(x * .7 + s, t * 1.1)) - .5) * .7 * k.z; return n2(float2(x * 2.3 + s, t * 2.4)) * .62 + n2(float2(x * 8.5 - s, t * 6.5 + s)) * .38; }
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.v.xyz), n = TransformObjectToWorldNormal(i.n); float t = i.uv.y - _Time.y * _Speed; float big = saturate(length(TransformObjectToWorldDir(i.t.xyz, false)) * i.t.w);
                w += n * (nn(float2(i.k.x * 1.4 + i.k.y * 9, t * 1.7)) - .5) * .55 * big * saturate(i.k.z * 3);   // the sheet itself swells and thins
                o.w = w; o.p = TransformWorldToHClip(w); o.n = n; o.s = TransformObjectToWorldDir(i.t.xyz); o.uv = i.uv; o.k = i.k; o.fog = ComputeFogFactor(o.p.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = i.uv.y - _Time.y * _Speed, way = saturate(i.k.z), hit = saturate(i.k.w), sheet = i.k.y; float d = body(i.k.x, t, i.k), dx = body(i.k.x + .06, t, i.k);
                float edge = pow(abs(i.uv.x), 5) * .42 + pow(abs(i.uv.x), 2) * .10 * way; float gate = lerp(-.05, .40, sqrt(way)) + sheet * lerp(.40, .085, saturate(way * 5)) - hit * .16; float a = smoothstep(gate, gate + lerp(.34, .2, way), d - edge);
                float white = saturate(smoothstep(.38, .68, d) * (.25 + way * .9) + hit * .85 + sheet * .12); float thin = 1 - smoothstep(gate, gate + .45, d);
                float3 v = normalize(GetCameraPositionWS() - i.w); float3 n = normalize(i.n * (dot(i.n, v) < 0 ? -1 : 1) + i.s * (d - dx) * 3.4 + float3(0, .25, 0));
                Light m = GetMainLight(TransformWorldToShadowCoord(i.w)); float sun = saturate(dot(n, m.direction) * .6 + .4), through = pow(saturate(dot(-v, m.direction)), 3) * .8 * (.4 + thin); float3 lit = m.color * m.shadowAttenuation * (sun + through), glint = m.color * m.shadowAttenuation * pow(saturate(dot(n, normalize(m.direction + v))), 90) * (1 - white * .7);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); uint cnt = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cnt) Light l = GetAdditionalLight(lightIndex, i.w); if (!IsMatchingLightLayer(l.layerMask, GetMeshRenderingLayer())) continue; float3 lc = l.color * l.distanceAttenuation; lit += lc * (.45 + .45 * saturate(dot(n, l.direction))); glint += lc * pow(saturate(dot(n, normalize(l.direction + v))), 60) * .5; LIGHT_LOOP_END
                #endif
                float3 sky = SampleSH(n) + unity_AmbientSky.rgb * .25; sky = lerp(dot(sky, float3(.3, .55, .15)), sky, .4); float rim = pow(1 - saturate(abs(dot(n, v))), 4);
                float3 clear = _Deep.rgb * (sky * 1.4 + lit * .7) + sky * rim * .5, foam = _Foam.rgb * (sky * .75 + lit * .62) * lerp(.72, 1.08, smoothstep(.3, .75, d)); float3 c = lerp(clear, foam, white) + min(glint, 1.2) * .6;
                float gap = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams) - i.p.w; a *= saturate(gap * 3 + .15);   // no hard line where it touches rock and pool
                a *= smoothstep(1.0, .955, way + (nn(float2(i.k.x * 3.1, _Time.y * 2.2)) - .5) * .05);   // the foot dissolves in the foam, never a straight line
                a *= smoothstep(0, .03, way + .012) * lerp(_Deep.a, 1, white) * (sheet > 1.5 ? .75 : 1); return half4(MixFog(c, i.fog), saturate(a));
            }
            ENDHLSL
        }
    }
}
