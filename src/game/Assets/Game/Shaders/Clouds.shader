Shader "NewGame/Clouds"
{
    // A sheet of the sea of clouds under the mountain.
    Properties { _Color("Colour", Color) = (1,.95,.9,.8) _Shade("Shade", Color) = (.6,.68,.85,1) _Scale("Scale", Float) = .012 _Cover("Cover", Float) = .42 _Hole("Clear radius", Float) = 55 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Scenery.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color, _Shade; float _Scale, _Cover, _Hole; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float fog : TEXCOORD1; };
            V vert(float4 v : POSITION) { V o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.w.xz * _Scale + _Time.y * float2(.006, .003) + i.w.y; float n = nf(q) + .3 * nf(q * 4.3 + _Time.y * .01), n2 = nf(q + _MainLightPosition.xz * .16) + .3 * nf((q + _MainLightPosition.xz * .16) * 4.3); float r = length(i.w.xz);
                float a = smoothstep(_Cover, _Cover + .3, n) * smoothstep(_Hole, _Hole + 45, r) * smoothstep(470, 300, r); float sc = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams); a *= saturate((sc - i.p.w) / 9);
                float3 c = lerp(_Shade.rgb, _Color.rgb * (.75 + .3 * _MainLightColor.rgb), saturate(.5 + (n - n2) * 2.6)); return half4(MixFog(c, i.fog * .5 + .5), a * _Color.a);
            }
            ENDHLSL
        }
    }
}
