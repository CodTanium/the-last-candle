Shader "NewGame/Shock"
{
    Properties { _T("Progress", Range(0,1)) = 0.3 _Power("Power", Float) = 0.05 [HDR]_Color("Color", Color) = (1,.6,.3,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            float4 _Color; float _T, _Power;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv * 2 - 1; return o; }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.uv), e = sqrt(_T) * .92, w = lerp(.22, .06, _T), k = saturate(1 - abs(r - e) / w); k = k*k*(3-2*k); float a = k * (1 - _T); if (a < .004) discard;
                float2 uv = i.p.xy / _ScaledScreenParams.xy - normalize(i.uv + 1e-4) * k * _Power * (1 - _T); float3 c = SampleSceneColor(uv); return float4(c * (1 + k * .25) + _Color.rgb * k * k * (1 - _T) * _Color.a, saturate(a * 3));
            }
            ENDHLSL
        }
    }
}
