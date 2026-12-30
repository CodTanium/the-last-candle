#ifndef NG_MIRROR
#define NG_MIRROR
// The picture under the plane (Runtime/Mirrors.cs). rough 0 = a clear mirror, 1 = only colour; a = how much of it counts here.
TEXTURE2D(_NGMirror); SAMPLER(sampler_NGMirror); float4 _NGMirrorAt; float4x4 _NGMirrorVP;   // At: height, strength, small pictures
half4 Mirror(float3 w, float3 n, half rough)
{
    if (_NGMirrorAt.y <= .001 || GetCameraPositionWS().y < _NGMirrorAt.x) return 0; float near = saturate(1.5 - abs(w.y - _NGMirrorAt.x) * 2.2); if (near <= 0) return 0;
    float4 c = mul(_NGMirrorVP, float4(w.x, _NGMirrorAt.x, w.z, 1)); if (c.w <= 0) return 0; float2 uv = c.xy / c.w * .5 + .5 + n.xz * float2(.045, .045); float2 e = saturate(min(uv, 1 - uv) * 12); if (e.x * e.y <= 0) return 0;
    half4 m = SAMPLE_TEXTURE2D_LOD(_NGMirror, sampler_NGMirror, uv, sqrt(saturate(rough)) * _NGMirrorAt.z * .75); half a = saturate(m.a); return half4(min(m.rgb / max(a, .05), 6), a * near * e.x * e.y * _NGMirrorAt.y);   // only things: where the sky is mirrored a = 0
}
half Fresnel(float3 n, float3 v) { return .03 + .97 * pow(1 - saturate(dot(n, v)), 5); }
#endif
