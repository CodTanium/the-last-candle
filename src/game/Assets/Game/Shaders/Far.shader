// What stands on the horizon behind the station (Editor/FarBuilder.cs). It never comes near, so it is cheap: one light, no shadows, no textures.
// The air makes the distance: every metre and every metre of depth adds the colour of the fog of this hour (aerial perspective), so it fits day, dusk, night, rain and snow by itself.
// Vertex colour: rgb = stone, a = what it is: 0 rock, 0.25 wall with windows, 0.5 water that falls, 0.75 fire of the mountain, 1 lamp.
Shader "NewGame/Far"
{
    Properties { _Air("Air per metre", Float) = .0016 _Floor("Mist lies at", Float) = -62 _Thick("Mist thickness", Float) = 26 _Snow("Snow from", Float) = 30 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
        HLSLINCLUDE
        #include "Scenery.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Air, _Floor, _Thick, _Snow; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
        struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; };
        V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n), ws = i.ws, to = ws - GetCameraPositionWS(); float dist = length(to); to /= dist; int kind = (int)round(i.c.a * 4); half3 alb = i.c.rgb, emi = 0; float2 wall = normalize(float2(n.z, -n.x) + 1e-4); float along = dot(ws.xz, wall);
                if (kind == 0)
                {   // rock: layers that lie, gullies that fall, firs on the soft slopes, snow on top
                    float steep = 1 - saturate(n.y), lay = nf(float2(ws.y * .16 + nf(ws.xz * .02) * 5, along * .02)), gul = nf(float2(along * .085, ws.y * .012)); alb *= .62 + .5 * lay + .35 * (gul - .45);
                    float fir = smoothstep(.62, .42, steep + (nf(ws.xz * .05) - .45) * .5) * smoothstep(_Snow, _Snow - 24, ws.y); alb = lerp(alb, half3(.045, .085, .07) * (.6 + nn(ws.xz * .55)), fir * .85);
                    float sno = smoothstep(.74, .5, steep + (gul - .45) * .7) * smoothstep(_Snow - 5, _Snow + 12, ws.y + (lay - .5) * 16); alb = lerp(alb, half3(.72, .78, .88), max(sno, _NGSnow * smoothstep(.7, .4, steep) * .9));
                }
                else if (kind == 1)
                {   // walls: courses of stone; narrow windows. Nobody lives there: only a few have a cold light at night
                    alb *= .8 + .35 * nn(float2(along * .8, ws.y * 1.3)); if (abs(n.y) < .3) { float2 g = float2(along / 2.6, ws.y / 4.4), f = abs(frac(g) - .5); float h = nh(floor(g) + 3.7); float pane = step(f.x, .13) * step(f.y, .24) * step(.38, h); alb *= 1 - .8 * pane; float blink = .75 + .25 * sin(_Time.y * (.6 + h) + h * 90); emi += pane * step(.84, h) * blink * lerp(half3(.25, .75, 1), half3(1, .55, .22), step(.965, h)) * 3.2 * _NGNight; } else if (_NGSnow > 0) alb = lerp(alb, .7, _NGSnow * saturate(n.y * 1.6));
                }
                else if (kind == 2) { float fall = nf(float2(along * .55, ws.y * .10 + _Time.y * 1.1)) * .6 + nf(float2(along * 1.7, ws.y * .24 + _Time.y * 2.3)) * .5; alb = lerp(half3(.16, .26, .30), half3(.9, .97, 1), smoothstep(.3, .75, fall)); n = -to; }
                else if (kind == 3) { float q = nf(float2(along * .16 + nf(ws.xz * .05) * 3, ws.y * .06 + _Time.y * .035)); emi = half3(1, .16, .02) * smoothstep(.46, .72, q) * 7 + half3(1, .5, .1) * smoothstep(.66, .8, q) * 6; alb *= .35; }
                else emi = i.c.rgb * (.35 + 5 * _NGNight) * (.92 + .08 * sin(_Time.y * 7 + ws.x));
                Light sun = GetMainLight(); half3 c = alb * (SampleSH(n) * .95 + sun.color * saturate(dot(n, sun.direction) * .85 + .12) * .8);
                half3 fog = unity_FogColor.rgb; float s = saturate(dot(to, sun.direction)); fog += sun.color * (pow(s, 5) * .10);
                float far = 1 - exp(-dist * _Air), low = exp(-max(ws.y - _Floor, 0) / _Thick) * (.72 + .6 * nf(ws.xz * .011 + _Time.y * .012)); float k = saturate(max(far, low) + far * low * .5);
                c = lerp(c, fog, k); c += emi * (1 - k * .82); return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment d
            half d(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment d
            half4 d(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
