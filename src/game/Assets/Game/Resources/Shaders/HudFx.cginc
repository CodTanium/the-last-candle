// Shared by the HUD shaders (Orb, Socket): noise and "b on top of a".
float hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
float fbm(float2 p) { float v = 0, a = .5; for (int i = 0; i < 4; i++) { v += noise(p) * a; p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 7.3; a *= .5; } return v; }
float4 over(float4 a, float4 b) { float o = b.a + a.a * (1 - b.a); return float4((b.rgb * b.a + a.rgb * a.a * (1 - b.a)) / max(o, 1e-4), o); }
