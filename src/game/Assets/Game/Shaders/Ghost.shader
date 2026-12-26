Shader "NewGame/Ghost"
{
    Properties { [HDR]_Color("Color", Color) = (.3,.7,1.5,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Color; struct A { float4 p : POSITION; float3 n : NORMAL; }; struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A v) { V o; o.w = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); return o; }
            float4 frag(V i) : SV_Target { float f = 1 - saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.w))); return float4(_Color.rgb * (.06 + pow(f, 1.8)) * _Color.a, 1); }
            ENDHLSL
        }
    }
}
