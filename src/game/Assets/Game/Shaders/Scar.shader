// Broken ground, painted on the floor inside a box and multiplied with what is there: it has the light, the shadows and the fog of the floor by itself. 0.5 = leave as it is.
// _Scar = kind (0 stone 1 sand 2 earth 3 ice 4 metal), depth 0..1, seed, radius in metres.
Shader "NewGame/Scar"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" "RenderType"="Transparent" }
        Pass
        {
            Blend DstColor SrcColor ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Scar) UNITY_INSTANCING_BUFFER_END(P)
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.p = TransformObjectToHClip(v.p.xyz); return o; }
            float  h1(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float  ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h1(i), h1(i+float2(1,0)), f.x), lerp(h1(i+float2(0,1)), h1(i+1), f.x), f.y); }
            float  fbm(float2 p) { return ns(p)*.55 + ns(p*2.1+9)*.29 + ns(p*4.3+21)*.16; }
            // broken pieces: x distance to the crack between two pieces, y a number for the piece
            float2 cell(float2 p) { float2 g = floor(p), f = frac(p), bo = 0, bi = 0; float a = 9; for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++) { float2 o = float2(x,y), c = o + float2(h1(g+o), h1(g+o+17.7)) - f; float d = dot(c,c); if (d < a) { a = d; bo = c; bi = g + o; } } float e = 9; for (int j=-2;j<=2;j++) for (int k=-2;k<=2;k++) { float2 o = float2(k,j), c = o + float2(h1(g+o), h1(g+o+17.7)) - f; if (dot(c-bo,c-bo) > 1e-4) e = min(e, dot(.5*(bo+c), normalize(c-bo))); } return float2(e, h1(bi + 3.1)); }

            // height of the ground in "parts of the hole": 0 = untouched, minus = down, plus = pushed up; z = how dark the open crack is
            float3 shape(float2 p, float2 m, float kind, float deep, float sd)
            {
                float r = length(p) + (fbm(m * 1.1 + sd) - .5) * .34, hole = 1 - smoothstep(0, .42 + .22 * deep, r), rim = exp(-pow((r - .60) / .13, 2)), h = 0, crack = 0, face = 0;
                if (kind < .5 || kind > 2.5 && kind < 3.5) { float ice = step(2.5, kind); float2 c = cell(m * (ice ? 1.25 : 1.7) + sd); float reach = saturate(1.15 - r - .55 * (c.y - .4)); float2 far = cell(m * .8 + sd + 5); crack = (1 - smoothstep(.02, .06 + .09 * deep * reach, c.x)) * smoothstep(.02, .35, reach); face = (c.y - .42) * smoothstep(.1, .6, reach) * (.5 + deep); crack = max(crack, (1 - smoothstep(0, .04, far.x)) * smoothstep(1.0, .6, r)); h = (-hole * (.55 + .8 * c.y) + (c.y - .5) * .55 * smoothstep(.0, .45, reach) + rim * .35 * c.y) * deep; }
                else if (kind < 1.5) { h = (-hole * 1.15 + rim * .75 * (.6 + .8 * ns(m * 2.2 + sd))) * deep + (fbm(m * 5 + sd) - .5) * .10 * smoothstep(1, .4, r); }
                else if (kind < 2.5) { float cl = fbm(m * 3.4 + sd); h = (-hole * (.8 + .6 * cl) + rim * .8 * cl) * deep + (cl - .5) * .5 * smoothstep(1, .35, r) * deep; crack = smoothstep(.60, .78, 1 - abs(ns(m * 1.6 + sd) * 2 - 1)) * smoothstep(.95, .4, r) * .35; }
                else { h = -hole * hole * deep * 1.2 + rim * .22 * deep; crack = (1 - smoothstep(0, .02, abs(ns(m * 1.4 + sd) - .5))) * smoothstep(.7, .25, r) * deep * .8; }
                return float3(h, crack, face);
            }
            float4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 S = UNITY_ACCESS_INSTANCED_PROP(P, _Scar);
                float2 uv = i.p.xy / _ScaledScreenParams.xy; float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 wp = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP), o = TransformWorldToObject(wp); float2 p = o.xz * 2; float r = length(p); if (r > 1 || abs(o.y) > .5) return .5;
                float3 nn = cross(ddy(wp), ddx(wp)); float up = abs(nn.y) / max(1e-6, length(nn)); float keep = smoothstep(.45, .8, up) * (1 - smoothstep(.30, .5, abs(o.y))) * (1 - smoothstep(.80, 1, r));
                float kind = S.x, deep = S.y, sd = S.z; float2 m = p * S.w;   // light from the upper left, the way the eye expects it: slopes that face it are brighter
                float3 a = shape(p, m, kind, deep, sd); float2 X = ddx(wp).xz, Y = ddy(wp).xz, L = float2(.6, -.8); float det = X.x * Y.y - X.y * Y.x;   // how the height changes along the light, from the neighbour pixels: one look at the pattern instead of three
                float slope = abs(det) < 1e-9 ? 0 : clamp((ddx(a.x) * (L.x * Y.y - L.y * Y.x) + ddy(a.x) * (X.x * L.y - X.y * L.x)) / det, -6, 6);
                float hole = saturate(-a.x), k = .5 + clamp(slope * .085, -.30, .42) + a.z * .52 - hole * (kind > .5 && kind < 1.5 ? .16 : .13) - a.y * (kind > 2.5 && kind < 3.5 ? -.30 : .50); float grit = (ns(m * 23 + sd) - .5) * .10 * smoothstep(1, .3, r) * deep; k += grit;
                float3 tint = kind > 1.5 && kind < 2.5 ? float3(1.04,.97,.88) : 1; return float4(lerp(.5, saturate(max(k, .035)) * tint, keep), 1);
            }
            ENDHLSL
        }
    }
}
