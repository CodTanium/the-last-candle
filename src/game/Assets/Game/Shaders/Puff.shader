Shader "NewGame/Puff"
{
    // Smoke, steam, spray: soft, uneven, lit by the sun and the sky. Colour and strength come from the particle.
    Properties { _Soft("Soft", Float) = 1 _Bow("Rainbow", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Scenery.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Soft, _Bow; CBUFFER_END
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float3 w : TEXCOORD1; };
            V vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.uv = uv; o.c = c; return o; }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.uv * 2 - 1); float n = nf(i.uv * 2.6 + i.c.a * 3 + i.w.xz * .2); float a = saturate(1 - r) * smoothstep(.2, .75, n + .45 - r * .5); float sc = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams); a *= saturate((sc - i.p.w) / _Soft);
                float3 l = SampleSH(float3(0,1,0)) + _MainLightColor.rgb * .35 * (.6 + n); if (_Bow > 0) { float3 v = normalize(i.w - GetCameraPositionWS()); l += _MainLightColor.rgb * pow(saturate(dot(v, _MainLightPosition.xyz)), 4) * .5; float b = (degrees(acos(clamp(dot(v, -_MainLightPosition.xyz), -1, 1))) - 40.5) / 2.2; l += saturate(1 - abs(float3(b - .85, b - .5, b - .15)) * 2.6) * _MainLightColor.rgb * .28 * step(.05, _MainLightPosition.y); }   // sun through the spray, and a rainbow where a real one would stand: 40 to 42 degrees round the shadow of your head
                return half4(MixFog(i.c.rgb * min(l, 1.15), ComputeFogFactor(i.p.z)), a * i.c.a);
            }
            ENDHLSL
        }
    }
}
