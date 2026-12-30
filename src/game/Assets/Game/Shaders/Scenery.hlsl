#ifndef NG_SCENERY
#define NG_SCENERY
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _NGHero;   // hero chest, w = radius of the window through trees and roofs (0 = off)
float nh(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
float nn(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(nh(i), nh(i+float2(1,0)), f.x), lerp(nh(i+float2(0,1)), nh(i+1), f.x), f.y); }
float nf(float2 p) { return nn(p)*.5 + nn(p*2.03+7.1)*.25 + nn(p*4.11+3.7)*.125 + nn(p*8.2+1.3)*.0625; }
// a round window between the camera and the hero, with a soft dotted rim
void HeroWindow(float3 ws, float2 px)
{
    if (_NGHero.w <= 0) return; float3 c = normalize(GetCameraPositionWS() - _NGHero.xyz), d = ws - _NGHero.xyz; float t = dot(d, c); if (t < 1.2 || t > 45) return;
    float r = length(d - c * t) / _NGHero.w; const float4x4 b = float4x4(0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5) / 16.0; uint2 q = uint2(px) % 4; clip(saturate((r - .55) * 2.4) - b[q.x][q.y] - .02);
}
float _NGNight, _NGWet, _NGRain, _NGSnow; static float _ngPuddle = 0, _ngDry = 0; static half3 _ngShine = 0; static half _ngMetal = 0;   // set by Runtime/Ambience.cs; _ngPuddle: 1 where water can stand (Land sets it)
// the year (Runtime/Year.cs): x leaves turned, y grass dry, z fresh green. Only what is green changes; h = one plant's own number
float4 _NGYear;
half3 Season(half3 a, float h, float fall, float dry)
{
    half g = saturate((a.g - max(a.r * .92, a.b)) * 9), l = dot(a, half3(.3, .6, .1)); a = lerp(a, l * lerp(half3(1.9, .62, .16), half3(1.75, 1.18, .24), h), g * fall * _NGYear.x * .92); a = lerp(a, l * half3(1.5, 1.18, .52), g * dry * _NGYear.y); return a * lerp(1, half3(.94, 1.16, .84), g * _NGYear.z);
}
float2 Ring(float2 p, float s) { float2 i = floor(p), f = frac(p) - .5; float h = nh(i + s), t = frac(_Time.y * 1.4 + h); f += (float2(nh(i + 3 + s), nh(i + 9 + s)) - .5) * .5; float r = length(f); return f / max(r, .01) * sin((r - t * .45) * 42) * smoothstep(.07, 0, abs(r - t * .45)) * (1 - t); }
// rain darkens and polishes, water stands on paving and earth and shows the rings of the drops; snow lies on everything that looks up
void Sodden(float3 ws, inout float3 n, inout half3 alb, inout half smooth)
{
    if (_ngDry > .5) return; if (_NGWet > 0) { float up = saturate(n.y), pud = smoothstep(.47, .53, nf(ws.xz * .33 + 11) + (_NGWet - 1) * .4) * smoothstep(.55, .9, up) * _ngPuddle * _NGWet; alb *= lerp(1, .68, _NGWet * (.4 + .6 * up)) * lerp(1, .42, pud); smooth = lerp(smooth, max(smooth, .55), _NGWet * up * .8); smooth = lerp(smooth, .86, pud); _ngShine = pud * (unity_FogColor.rgb * .28 + unity_AmbientSky.rgb * .22); float3 flat3 = float3(0, 1, 0); if (_NGRain > 0) flat3.xz += (Ring(ws.xz * 1.7, 0) + Ring(ws.xz * 2.6 + 5, 4)) * .16 * _NGRain; n = normalize(lerp(n, flat3, pud * .95)); }
    if (_NGSnow > 0) { float k = _NGSnow * smoothstep(1.02 - .3 * _NGSnow, 1.22 - .28 * _NGSnow, saturate(n.y) + (nf(ws.xz * .45) - .45) * 1.1) * (1 - .45 * _ngPuddle) * smoothstep(-30, -5, ws.y); alb = lerp(alb, half3(.5, .56, .67), k * .88); smooth = lerp(smooth, .3, k); }
}
float _NGCanopy;   // moving shade of the leaves far above (Runtime/Outland.cs)
float Shade(float3 ws) { float3 l = _MainLightPosition.xyz; float2 p = ws.xz - l.xz / max(l.y, .25) * (ws.y - 14) + float2(sin(_Time.y * .5 + ws.z * .1), cos(_Time.y * .37 + ws.x * .1)) * .28; float k = smoothstep(.36, .56, nf(p * .16) + (nf(p * .75 + 5) - .45) * .55); return lerp(1, lerp(.42, 1.12, k), _NGCanopy); }
half3 LitScene(float3 ws, float3 n, half3 alb, half smooth, half occ, float4 pcs, half3 emi)
{
    Sodden(ws, n, alb, smooth); if (_NGCanopy > 0) alb *= Shade(ws); InputData d = (InputData)0; d.positionWS = ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(ws); d.shadowCoord = TransformWorldToShadowCoord(ws); d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(pcs); d.shadowMask = 1;
    SurfaceData s = (SurfaceData)0; s.albedo = alb; s.metallic = _ngMetal; s.smoothness = smooth; s.occlusion = occ; s.alpha = 1; s.emission = emi + _ngShine; return UniversalFragmentPBR(d, s).rgb;
}
#endif
