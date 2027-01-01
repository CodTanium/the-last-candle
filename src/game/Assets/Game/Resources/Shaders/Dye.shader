// Dyes cloth once, into a picture: _Mode 0 = only what is green (leather, steel and gold thread keep their colour), 1 = everything.
Shader "Hidden/NewGame/Dye"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader { Pass { ZTest Always ZWrite Off Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _Tint; float _Mode, _Keep;
        struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(appdata_img v) { V o; o.p = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
        float4 frag(V i) : SV_Target { float4 c = tex2D(_MainTex, i.uv); float l = dot(c.rgb, float3(.3, .59, .11)); float green = saturate((c.g - max(c.r, c.b * 1.05)) / max(.004, c.g) * 6 - .25); float k = lerp(green, 1, _Mode); float3 dyed = l * _Tint.rgb * _Tint.a; return float4(lerp(c.rgb, dyed, k * (1 - _Keep)), c.a); }
        ENDHLSL
    } }
}
