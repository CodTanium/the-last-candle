Shader "NewGame/Sky"
{
    Properties { _Top("Top", Color) = (.16,.38,.72,1) _Mid("Middle", Color) = (.5,.72,.92,1) _Rim("Horizon", Color) = (1,.86,.68,1) _Sun("Sun", Color) = (1,.85,.6,1) _Cloud("Cloud", Color) = (1,.96,.92,1) _Shade("Cloud shade", Color) = (.62,.66,.8,1) _Cover("Cover", Float) = .5 _Moon("Moon: direction, size", Vector) = (0,0,0,0) _Stars("Stars", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Scenery.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Top, _Mid, _Rim, _Sun, _Cloud, _Shade; float _Cover, _Stars; float4 _Moon; CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), s = _MainLightPosition.xyz; float y = d.y; float3 c = lerp(_Rim.rgb, _Mid.rgb, smoothstep(-.02, .22, y)); c = lerp(c, _Top.rgb, smoothstep(.15, .8, y)); float a = saturate(dot(d, s)); c += _Sun.rgb * (pow(a, 6) * .18 + pow(a, 60) * .35 + smoothstep(.9994, .9998, a) * 6);
                if (y > .01) { float2 q = d.xz / (y + .12) * 1.3 + _Time.y * .006; float n = nf(q) + .35 * nf(q * 3.7 + 9), n2 = nf(q + s.xz * .12) + .35 * nf((q + s.xz * .12) * 3.7 + 9); float k = smoothstep(_Cover, _Cover + .28, n) * smoothstep(.01, .16, y); c = lerp(c, lerp(_Shade.rgb, _Cloud.rgb, saturate(.55 + (n - n2) * 3)) + _Sun.rgb * pow(a, 8) * .5, k * .92); }
                if (_Stars > 0 && y > -.02)
                {   // the desert: a sky full of stars, the milky way, a moon with its seas
                    float2 e = float2(atan2(d.x, d.z), y); for (int l = 0; l < 2; l++) { float2 g = e * (l ? 210 : 120) + l * 17; float h = nh(floor(g)); float st = step(l ? .90 : .955, h) * pow(saturate(1 - 2.4 * length(frac(g) - .5 + (float2(frac(h * 91), frac(h * 57)) - .5) * .5)), 4) * (.65 + .35 * sin(_Time.y * (2 + h * 3) + h * 200)); c += st * lerp(float3(1, .82, .62), float3(.68, .82, 1), frac(h * 33)) * (l ? 1.1 : 2.4) * _Stars * smoothstep(.0, .14, y); }
                    float3 mw = normalize(float3(-.35, .62, -.7)); float b = exp(-pow(dot(d, mw) * 3.4, 2)); c += b * (.35 + nf(e * 7) * .9) * lerp(float3(.16, .13, .30), float3(.42, .26, .26), nf(e * 3 + 5)) * _Stars * .62 * smoothstep(0, .2, y);
                    if (_Moon.w > 0) { float3 m = normalize(_Moon.xyz), r = normalize(cross(float3(0, 1, 0), m)), u = cross(m, r); float2 q = float2(dot(d, r), dot(d, u)) / _Moon.w; float L = length(q); float on = smoothstep(1.0, .97, L) * step(0, dot(d, m)); float seas = nf(q * 2.1 + 3) * .55 + nf(q * 6 + 8) * .3; c = lerp(c, float3(1.25, 1.12, .92) * lerp(1.15, .62, smoothstep(.34, .52, seas)) * (1 - .35 * L * L), on); c += float3(.55, .52, .62) * exp(-max(L - 1, 0) * 1.5) * .42 * (1 - on) * step(0, dot(d, m)); }
                }
                if (_NGNight > 0 && y > 0)
                {   // stars that twinkle, and curtains of northern light
                    float2 sp = d.xz / (y + .35) * 42; float h = nh(floor(sp)); float star = step(.93, h) * pow(saturate(1 - 2.6 * length(frac(sp) - .5 + (float2(frac(h * 91), frac(h * 57)) - .5) * .5)), 4) * (.6 + .4 * sin(_Time.y * 3 + h * 200)); c += star * 2.2 * _NGNight * smoothstep(0, .2, y);
                    float2 q2 = d.xz / (y + .28); float wave = nf(q2 * .9 + float2(_Time.y * .025, 0)); float band = pow(saturate(1 - abs(wave - .47 - q2.y * .05) * 7), 3); float rays = .45 + .55 * nn(float2(q2.x * 9 + wave * 20, _Time.y * .35)); c += lerp(float3(.05, 1, .5), float3(.75, .12, 1), saturate(nf(q2 * .7 + 30) * 1.7 - .35)) * band * rays * _NGNight * smoothstep(.02, .25, y) * .85;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
