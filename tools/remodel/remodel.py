"""Remodel engine (Blender 5.3, no window): takes a game character that already works and gives it a richer body, keeping its skeleton.
  blender -b --factory-startup -P tools/remodel/remodel.py -- <id> [--draft | --bake set,set | --export | --pictures]
<id> = a recipe in tools/remodel/models/<id>.py. --draft: small pictures, no baking, no export. --bake: only bake these sets (several can run side by side).
--export: write the model from the baked sets. --pictures: photograph it with the baked sets.
Out: src/game/Assets/Game/Models/Remodel/<id>/ (<id>.fbx, <set>_Color/_Normal/_Mask.png, <id>.json) and pictures in src/game/Temp/remodel/<id>/.
Source packs are only read. The plate and scroll idea comes from the owner's own hero.py in The Last Candle."""
import bpy, bmesh, sys, os, math, random, time, json, importlib.util
import numpy as np
from mathutils import Vector as V, Matrix, noise
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
sys.modules['remodel'] = sys.modules[__name__]
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
SHORT = os.path.join(os.path.expanduser('~'), 'TheLastCandle')          # short path: the full one is too long for Windows tools
GAME = SHORT if os.path.isdir(os.path.join(SHORT, 'Assets')) else os.path.join(ROOT, 'src', 'game'); PACK = os.path.join(GAME, 'Assets', 'ThirdParty')
sin, cos, pi, T, rad, C = math.sin, math.cos, math.pi, math.tau, math.radians, bpy.context
def lerp(a, b, t): return a + (b - a) * t
def clamp(x, a=0.0, b=1.0): return max(a, min(b, x))
def sm(a, b, x): t = clamp((x - a) / (b - a)); return t * t * (3 - 2 * t)
def gauss(x, w): return math.exp(-(x / w) ** 2)

# ------------------------------------------------------------------ kit: a pile of new parts, every point with bone weights, every face with a flat place in the picture
class Kit:
    def __init__(s): s.v = []; s.f = []; s.uv = []; s.m = []; s.w = []; s.wear = []; s.mats = []
    def mark(s): return len(s.v), len(s.f)
    def mirror(s, start):
        """copies everything since 'start' to the other side; bones _r become _l and back"""
        a, b = start; d = len(s.v) - a; n = len(s.f); swap = lambda k: k[:-2] + ('_l' if k.endswith('_r') else '_r') if k[-2:] in ('_r', '_l') else k
        s.w += [{swap(k): x for k, x in w.items()} for w in s.w[a:]]; s.wear += s.wear[a:]; s.v += [V((-p.x, p.y, p.z)) for p in s.v[a:]]
        s.f += [tuple(i + d for i in f[::-1]) for f in s.f[b:n]]; s.uv += [q[::-1] for q in s.uv[b:n]]; s.m += s.m[b:n]
    def flip(s, start):
        """moves everything since 'start' to the other side"""
        a, b = start; s.mirror(start); n = (len(s.v) - a) // 2; k = (len(s.f) - b) // 2; s.v[a:a + n] = []; s.w[a:a + n] = []; s.wear[a:a + n] = []; s.f[b:] = [tuple(i - n for i in f) for f in s.f[b + k:]]; s.uv[b:b + k] = []; s.m[b:b + k] = []
    def grid(s, G, m, w, wear=.1, closeu=False, closev=False, out=None):
        """G[i][j] = points; 'out' = a point inside, so the faces look away from it"""
        if m not in s.mats: s.mats.append(m)
        nu, nv = len(G), len(G[0]); o = len(s.v); lu = [0.0]; lv = [0.0]; mi, mj = nu // 2, nv // 2
        for i in range(1, nu + 1): lu.append(lu[-1] + max((G[i % nu][j] - G[i - 1][j]).length for j in (0, mj, nv - 1)))
        for j in range(1, nv + 1): lv.append(lv[-1] + max((G[i][j % nv] - G[i][j - 1]).length for i in (0, mi, nu - 1)))
        fs = []; uv = []
        for i in range(nu if closeu else nu - 1):
            for j in range(nv if closev else nv - 1):
                a, b = (i + 1) % nu, (j + 1) % nv; fs.append((i * nv + j, a * nv + j, a * nv + b, i * nv + b)); uv.append([(lu[i], lv[j]), (lu[i + 1], lv[j]), (lu[i + 1], lv[j + 1]), (lu[i], lv[j + 1])])
        P = [p for r in G for p in r]
        if out is not None:
            vol = 0
            for f in fs[::max(1, len(fs) // 60)]: q = [P[i] for i in f]; n = (q[2] - q[0]).cross(q[3] - q[1]); c = sum(q, V()) / 4; vol += n.dot(c - (out(c) if callable(out) else V(out)))
            if vol < 0: fs = [f[::-1] for f in fs]; uv = [q[::-1] for q in uv]
        s.v += P; s.f += [tuple(i + o for i in f) for f in fs]; s.uv += uv; s.m += [s.mats.index(m)] * len(fs); s.w += [dict(w(p)) if callable(w) else ({w: 1.0} if isinstance(w, str) else w) for p in P]
        s.wear += [wear[i][j] for i in range(nu) for j in range(nv)] if isinstance(wear, list) else [wear] * len(P)
    def tube(s, pts, r, m, w, n=6, flat=1.0, wear=.45, close=False, up=None):
        """a round line; r can be a list; flat < 1 with 'up' makes a band"""
        pts = [V(p) for p in pts]; k = len(pts); G = []; last = None; mid = sum(pts, V()) / k
        for i, p in enumerate(pts):
            a, b = (pts[i - 1], pts[(i + 1) % k]) if close else (pts[max(i - 1, 0)], pts[min(i + 1, k - 1)]); d = (b - a).normalized()
            x = (d.cross(up(p) if callable(up) else V(up)) if up is not None else (last - d * last.dot(d) if last else d.orthogonal())); x = x.normalized(); last = x; y = d.cross(x); q = r[i] if hasattr(r, '__len__') else r
            G.append([p + (x * cos(j * T / n) + y * sin(j * T / n) * flat) * q for j in range(n)])
        if not close: G = [[pts[0]] * n] + G + [[pts[-1]] * n]
        near = lambda c: min(pts, key=lambda p: (p - c).length_squared); s.grid(G, m, w, wear, close, True, near)
    def ball(s, c, r, m, w, n=12, k=8, rot=None, wear=.35):
        c = V(c); r = r if hasattr(r, '__len__') else (r, r, r); at = lambda a, b: V((r[0] * sin(a) * cos(b), r[1] * sin(a) * sin(b), r[2] * cos(a)))
        s.grid([[c + (rot @ at(pi * i / k, T * j / n) if rot else at(pi * i / k, T * j / n)) for j in range(n)] for i in range(k + 1)], m, w, wear, False, True, c)
    def box(s, c, size, m, w, rot=None, p=5.0, n=20, k=12, wear=.2, puff=None):
        """a soft box (super ellipsoid); puff(q) can push points around"""
        c = V(c); f = lambda x: math.copysign(abs(x) ** (2 / p), x); G = []
        for i in range(k + 1):
            a = pi * i / k; row = []
            for j in range(n):
                b = T * j / n; q = V((f(sin(a)) * f(cos(b)) * size[0], f(sin(a)) * f(sin(b)) * size[1], f(cos(a)) * size[2])); q = puff(q) if puff else q; row.append(c + (rot @ q if rot else q))
            G.append(row)
        s.grid(G, m, w, wear, False, True, c)
    def lathe(s, c, axis, prof, m, w, n=16, wear=.25):
        """prof = (way along the axis, radius)"""
        c = V(c); d = V(axis).normalized(); x = d.orthogonal().normalized(); y = d.cross(x); h = (prof[0][0] + prof[-1][0]) / 2
        s.grid([[c + d * a + (x * cos(j * T / n) + y * sin(j * T / n)) * r for j in range(n)] for a, r in prof], m, w, wear, False, True, lambda p: c + d * (p - c).dot(d) if True else c + d * h)
    def build(s, name, mats):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in s.v], [], s.f); me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', [True] * len(s.f)); [me.materials.append(mats[m]) for m in s.mats]
        me.uv_layers.new(name='UVMap').data.foreach_set('uv', [x for q in s.uv for p in q for x in p]); me.attributes.new('wear', 'FLOAT', 'POINT').data.foreach_set('value', s.wear)
        o = bpy.data.objects.new(name, me); C.collection.objects.link(o); weigh(o, s.w)
        b = bmesh.new(); b.from_mesh(me); bmesh.ops.dissolve_degenerate(b, dist=1e-6, edges=b.edges); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); b.to_mesh(me); b.free(); return o

def weigh(o, ws):
    """at most four bones for a point, sum 1 (what Unity reads)"""
    for i, w in enumerate(ws):
        top = sorted(w.items(), key=lambda x: -x[1])[:4]; t = sum(x for _, x in top) or 1
        for k, x in top:
            if x / t > .004: (o.vertex_groups.get(k) or o.vertex_groups.new(name=k)).add([i], x / t, 'REPLACE')

class Plate:
    """a sheet f(u, v) -> (point, point inside the body) with thickness, rolled edges, raised lines and scrolls"""
    def __init__(s, kit, f, nu, nv, w, m, trim='', tm='Brass', r=.003, bump=None, lip=.005, wear=.12):
        s.k = kit; s.f = f; s.bump = bump; s.w = w; s.r = r; s.tm = tm; G = [[s.at(i / nu, j / nv) for j in range(nv + 1)] for i in range(nu + 1)]
        W = [[.75 if min(i, nu - i, j, nv - j) == 0 else wear + (.35 * min(1, abs(bump(i / nu, j / nv)) * 60) if bump else 0) for j in range(nv + 1)] for i in range(nu + 1)]
        if lip:   # the edge folds in, so it looks like a thick sheet
            edge = lambda i, j: s.at(clamp((i - 1) / nu), clamp((j - 1) / nv)) - s.nor(clamp((i - 1) / nu), clamp((j - 1) / nv)) * lip
            G = [[edge(i, j) if i in (0, nu + 2) or j in (0, nv + 2) else G[i - 1][j - 1] for j in range(nv + 3)] for i in range(nu + 3)]; W = [[.8 if i in (0, nu + 2) or j in (0, nv + 2) else W[i - 1][j - 1] for j in range(nv + 3)] for i in range(nu + 3)]
        if m: kit.grid(G, m, w, W, out=lambda c: min((f(a, b)[1] for a in (.1, .5, .9) for b in (.1, .5, .9)), key=lambda q: (q - c).length_squared))
        for key, line in dict(u=[(0, j / nv) for j in range(nv + 1)], U=[(1, j / nv) for j in range(nv + 1)], v=[(i / nu, 0) for i in range(nu + 1)], V=[(i / nu, 1) for i in range(nu + 1)]).items():
            if key in trim: kit.tube([s.at(*p) + s.nor(*p) * r * .3 for p in line], r, tm, w, 6)
    def nor(s, u, v):
        e = .01; a = s.f(min(1, u + e), v)[0] - s.f(max(0, u - e), v)[0]; b = s.f(u, min(1, v + e))[0] - s.f(u, max(0, v - e))[0]; n = a.cross(b); p, c = s.f(u, v); n = n if n.length > 1e-10 else p - c; n = n.normalized(); return n if n.dot(p - c) > 0 else -n
    def at(s, u, v, up=0.0): return s.f(u, v)[0] + s.nor(u, v) * (up + (s.bump(u, v) if s.bump else 0))
    def line(s, pts, r=.0022, m=None, up=.0006, taper=True):
        k = len(pts); s.k.tube([s.at(clamp(u), clamp(v), up) for u, v in pts], [r * (.35 + .65 * sin(pi * min(1, .12 + i / (k - 1) * .88)) if taper else 1) for i in range(k)], m or s.tm, s.w, 5)
    def curl(s, u, v, su, sv, a0=0, turn=1.35, r=.0024, n=18, m=None): s.line([(u + su * cos(rad(a0) + t * turn * T) * (1 - t) ** .75, v + sv * sin(rad(a0) + t * turn * T) * (1 - t) ** .75) for t in (i / n for i in range(n + 1))], r, m)
    def studs(s, pts, r=.004, m=None):
        for u, v in pts: n = s.nor(u, v); s.k.ball(s.at(u, v), (r, r, r * .7), m or s.tm, s.w, 8, 5, n.to_track_quat('Z', 'Y').to_matrix())
    def stitches(s, pts, m='Thread', r=.0009, size=.0065, up=.0004):
        """single stitches along a way over the sheet"""
        L = [s.at(clamp(u), clamp(v), up) for u, v in pts]; d = [0.0]
        for a, b in zip(L, L[1:]): d.append(d[-1] + (b - a).length)
        def go(x):
            for i in range(1, len(d)):
                if x <= d[i]: return L[i - 1].lerp(L[i], (x - d[i - 1]) / max(1e-9, d[i] - d[i - 1]))
            return L[-1]
        for i in range(int(d[-1] / size)): a, b = go((i + .18) * size), go((i + .82) * size); s.k.tube([a, (a + b) / 2 + s.nor(*pts[len(pts) // 2]) * r * .4, b], [r * .7, r, r * .7], m, s.w, 4, wear=.2)

class Skin:
    """the body the new parts sit on: finds the surface and copies its weights"""
    def __init__(s, objs, keep=None, face=None):
        """keep(point) and face(object, polygon) choose what counts as body"""
        s.p = []; s.w = []; f = []
        for o in objs:
            n = len(s.p); g = {x.index: x.name for x in o.vertex_groups}; s.p += [o.matrix_world @ v.co for v in o.data.vertices]; s.w += [{g[e.group]: e.weight for e in v.groups if e.weight > .01} for v in o.data.vertices]
            f += [tuple(i + n for i in q.vertices) for q in o.data.polygons if (not keep or all(keep(s.p[i + n]) for i in q.vertices)) and (not face or face(o, q))]
        s.t = BVHTree.FromPolygons(s.p, f); use = {i for q in f for i in q}; s.k = KDTree(len(use)); [s.k.insert(s.p[i], i) for i in use]; s.k.balance()
    def reach(s, c, d, far=.6):
        """outermost surface seen from c in direction d"""
        h = s.t.ray_cast(c + d * far, -d, far); return far - h[3] if h[0] is not None else None
    def weights(s, p, n=6):
        r = {}
        for _, i, d in s.k.find_n(p, n):
            for k, x in s.w[i].items(): r[k] = r.get(k, 0) + x / (d + .004) ** 2
        t = sum(r.values()); return {k: x / t for k, x in r.items()}
    def wrap(s, ray, lift, nu=36, nv=24, soft=3, far=.6):
        """a smooth sheet that lies 'lift' above the surface. ray(u, v) -> (middle, direction)"""
        R = np.full((nu + 1, nv + 1), np.nan)
        for i in range(nu + 1):
            for j in range(nv + 1): x = s.reach(*ray(i / nu, j / nv), far); R[i, j] = np.nan if x is None else x
        R = np.where(np.isnan(R), np.nanmedian(R), R); A = R.copy()
        for _ in range(soft): Q = np.pad(A, 1, mode='edge'); A = (Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:] + 2 * Q[1:-1, 1:-1]) / 6; A = np.maximum(A, R - .001)
        for _ in range(2): Q = np.pad(A, 1, mode='edge'); A = (Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:] + 2 * Q[1:-1, 1:-1]) / 6
        def f(u, v):
            x, y = clamp(u) * nu, clamp(v) * nv; i, j = min(int(x), nu - 1), min(int(y), nv - 1); a, b = x - i, y - j; r = lerp(lerp(A[i, j], A[i + 1, j], a), lerp(A[i, j + 1], A[i + 1, j + 1], a), b); c, d = ray(u, v); return c + d * float(r + (lift(u, v) if callable(lift) else lift)), c
        return f

# ------------------------------------------------------------------ materials: worked out here, then baked into pictures
class Mat:
    """one material. Each output (color, metal, rough) can be shown as pure light, so the bake takes it exactly."""
    all = {}
    def __init__(s, name, a=(.5, .5, .5), b=None, metal=0.0, rough=.6, worn=None, dirt=(.022, .017, .012), wear=.8, grain=None, bump=.5, scale=14.0, mud=0.0, setup=None, spec=.5, edge=(.505, .56), **more):
        s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.bs = next(x for x in s.t.nodes if x.type == 'BSDF_PRINCIPLED'); s.out = next(x for x in s.t.nodes if x.type == 'OUTPUT_MATERIAL'); Mat.all[s.m.name] = s; b = b or tuple(x * .55 for x in a)
        s.pos = s.N('TexCoord').outputs['Object']; s.edge = s.math('ADD', s.N('Attribute', attribute_name='wear').outputs['Fac'], s.map(s.N('NewGeometry').outputs['Pointiness'], *edge)); ao = s.N('AmbientOcclusion', samples=12); ao.inputs['Distance'].default_value = .06; s.ao = s.math('ADD', .30, s.math('MULTIPLY', ao.outputs['AO'], .70))      # never quite black: parts that touch at rest move apart in the game
        big, mid, fine = s.noise(scale * .45, 4), s.noise(scale * 2.3, 6), s.noise(scale * 11, 7)
        s.color = s.mix(b, a, s.map(s.math('ADD', s.math('MULTIPLY', big, .6), s.math('MULTIPLY', mid, .4)), .36, .64)); s.metal = metal; s.rough = s.math('ADD', rough - .10, s.math('MULTIPLY', s.map(mid, .3, .7), .20)); s.h = s.math('MULTIPLY', fine, .25); s.normal = None; s.k = s.edge
        if setup: setup(s)
        s.grain(grain, more)
        if worn:
            w = s.map(s.math('MULTIPLY', s.edge, s.map(fine, .2, .75)), .18, .62); w = s.math('MULTIPLY', w, wear); s.color = s.mix(s.color, worn, w); s.rough = s.math('SUBTRACT', s.rough, s.math('MULTIPLY', w, .12))
        g = s.math('MULTIPLY', s.map(s.ao, .80, .45), s.map(mid, .25, .6)); s.color = s.mix(s.color, dirt, s.math('MULTIPLY', g, .5)); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', g, .25)); s.metal = s.math('MULTIPLY', s.metal, s.math('SUBTRACT', 1.0, s.math('MULTIPLY', g, .7)))
        if mud:   # dust and dry mud that climbs from the ground
            z = s.N('SeparateXYZ'); s.link(s.pos, z.inputs[0]); q = s.math('MULTIPLY', s.map(s.math('ADD', z.outputs[2], s.math('MULTIPLY', mid, .35)), .62, .16), s.map(fine, .3, .6)); q = s.math('MULTIPLY', q, mud); s.color = s.mix(s.color, (.070, .052, .035), q); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', q, .3)); s.metal = s.math('MULTIPLY', s.metal, s.math('SUBTRACT', 1.0, q))
        bu = s.N('Bump'); bu.inputs['Strength'].default_value = bump; bu.inputs['Distance'].default_value = .0016; s.link(s.h, bu.inputs['Height']); 
        if s.normal: s.link(s.normal, bu.inputs['Normal'])
        s.link(bu.outputs[0], s.bs.inputs['Normal']); s.put(s.color, s.bs.inputs['Base Color']); s.put(s.rough, s.bs.inputs['Roughness']); s.put(s.metal, s.bs.inputs['Metallic']); s.bs.inputs['Specular IOR Level'].default_value = spec
    def N(s, t, **k):
        x = s.t.nodes.new('ShaderNode' + t); [setattr(x, q, w) for q, w in k.items()]; return x
    def link(s, a, b): s.t.links.new(a, b)
    def put(s, a, b):
        if isinstance(a, (int, float)): b.default_value = a
        elif isinstance(a, tuple): b.default_value = (*a, 1)
        else: s.link(a, b)
    def math(s, op, a, b=0.0): x = s.N('Math', operation=op); x.use_clamp = op in ('ADD', 'SUBTRACT', 'MULTIPLY'); s.put(a, x.inputs[0]); s.put(b, x.inputs[1]); return x.outputs[0]
    def raw(s, op, a, b=0.0): x = s.N('Math', operation=op); s.put(a, x.inputs[0]); s.put(b, x.inputs[1]); return x.outputs[0]
    def map(s, a, lo, hi): x = s.N('MapRange'); x.interpolation_type = 'SMOOTHSTEP'; x.inputs[1].default_value = lo; x.inputs[2].default_value = hi; s.put(a, x.inputs[0]); return x.outputs[0]
    def mix(s, a, b, f, how='MIX'): x = s.N('Mix', data_type='RGBA', blend_type=how); s.put(a, x.inputs[6]); s.put(b, x.inputs[7]); s.put(f, x.inputs[0]); return x.outputs[2]
    def noise(s, scale, d=5, st=(1, 1, 1)): p = s.N('Mapping'); p.inputs['Scale'].default_value = st; s.link(s.pos, p.inputs[0]); x = s.N('TexNoise'); x.inputs['Scale'].default_value = scale; x.inputs['Detail'].default_value = d; s.link(p.outputs[0], x.inputs['Vector']); return x.outputs[0]
    def cells(s, scale, kind='DISTANCE_TO_EDGE'): x = s.N('TexVoronoi', feature=kind); x.inputs['Scale'].default_value = scale; s.link(s.pos, x.inputs['Vector']); return x.outputs[0]
    def image(s, path, data=False, uv='UVMap'):
        t = s.N('TexImage'); t.image = bpy.data.images.load(path, check_existing=True) if isinstance(path, str) else path; u = s.N('UVMap', uv_map=uv); s.link(u.outputs[0], t.inputs[0])
        if data: t.image.colorspace_settings.name = 'Non-Color'
        return t.outputs[0]
    def tangent(s, path, strength=1.0, uv='UVMap'): n = s.N('NormalMap', uv_map=uv); n.inputs[0].default_value = strength; s.link(s.image(path, True, uv), n.inputs[1]); s.normal = n.outputs[0]
    # grains: height, colour and shine of cloth, leather and metal
    def weave(s, threads, uv='UVMap'):
        """over and under threads; threads = how many across the whole picture"""
        q = s.N('SeparateXYZ'); u = s.N('UVMap', uv_map=uv); s.link(u.outputs[0], q.inputs[0]); a = s.raw('SINE', s.raw('MULTIPLY', q.outputs[0], threads * T)); b = s.raw('SINE', s.raw('MULTIPLY', q.outputs[1], threads * T)); return s.raw('ADD', s.raw('MULTIPLY', s.raw('MULTIPLY', a, b), .5), .5)
    def hide(s): e = s.map(s.cells(330), .0, .10); return s.math('ADD', s.math('MULTIPLY', e, .55), s.math('MULTIPLY', s.map(s.noise(28, 6, (1, 1, 2.5)), .35, .65), .45))
    def cuts(s): a = s.map(s.noise(60, 3, (1, .07, .8)), .64, .72); b = s.map(s.noise(52, 3, (.09, 1, 1)), .65, .73); return s.math('ADD', a, b)
    def grain(s, kind, o):
        on = o.get('on', 1.0); H = lambda x, k: setattr(s, 'h', s.math('ADD', s.h, s.math('MULTIPLY', x, s.math('MULTIPLY', on, k))))
        if kind == 'cloth':
            w = s.weave(o.get('threads', 640), o.get('uv', 'UVMap')); H(w, .5); H(s.map(s.noise(9, 3), .3, .7), .9); s.color = s.mix(s.color, (.35, .35, .35), s.math('MULTIPLY', s.math('SUBTRACT', 1.0, w), .55), 'MULTIPLY')
        if kind == 'leather': h = s.hide(); H(h, .9); s.color = s.mix(s.color, (.35, .3, .28), s.math('MULTIPLY', s.math('SUBTRACT', 1.0, h), .5), 'MULTIPLY')
        if kind == 'metal':
            c = s.cuts(); H(s.math('SUBTRACT', 1.0, c), .35); H(s.map(s.cells(38, 'F1'), .0, .75), .45); s.color = s.mix(s.color, o.get('scratch', (.62, .62, .64)), s.math('MULTIPLY', c, .5)); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', c, .1))
    def show(s, what):
        """colour, metal, shine or shadow as pure light; None = the real material"""
        l = s.out.inputs[0].links; [s.t.links.remove(x) for x in l]
        if what is None: s.link(s.bs.outputs[0], s.out.inputs[0]); return
        e = s.t.nodes.get('Show') or s.N('Emission'); e.name = 'Show'; [s.t.links.remove(x) for x in e.inputs[0].links]; q = {'color': s.color, 'metal': s.metal, 'rough': s.rough, 'ao': s.ao}[what]; s.put((q, q, q) if isinstance(q, (int, float)) else q, e.inputs[0]); s.link(e.outputs[0], s.out.inputs[0])

def pixels(path):
    im = bpy.data.images.load(path); a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); r = a.reshape(im.size[1], im.size[0], 4).copy(); bpy.data.images.remove(im); return r      # colours come as they stand in the file (sRGB)
def median_at(img, o):
    """middle colour of a picture at the places an object uses"""
    n = img.shape[0]; uv = np.array([l.uv[:] for l in o.data.uv_layers['UVMap'].data]) % 1; return np.median(img[(uv[:, 1] * (n - 1)).astype(int), (uv[:, 0] * (n - 1)).astype(int)], 0)
def repaint(im, a): q = np.ones((*a.shape[:2], 4), np.float32); q[..., :3] = a; im.pixels.foreach_set(q.ravel()); im.update(); im.pack()
def linear(a): return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
def srgb(a): a = np.clip(a, 0, 1); return np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
def picture(name, a, data=True):
    """numpy (h, w, 3) linear -> image inside Blender"""
    h, w = a.shape[:2]; im = bpy.data.images.new(name, w, h, float_buffer=True, is_data=data); q = np.ones((h, w, 4), np.float32); q[..., :3] = a; im.pixels.foreach_set(q.ravel()); im.update(); im.pack(); return im
def save_png(path, rgba):
    h, w = rgba.shape[:2]; im = bpy.data.images.new('out', w, h, alpha=True, is_data=True); im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel()); im.update(); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

# ------------------------------------------------------------------ objects
def bring(path):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(PACK, path)); return [o for o in bpy.data.objects if o not in old]
def only(o, more=()):
    bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in (o, *more)]; C.view_layer.objects.active = o
def free(o):
    """rest pose, own mesh in world space, no modifiers"""
    mw = o.matrix_world.copy(); o.parent = None; [o.modifiers.remove(m) for m in list(o.modifiers)]; o.data.transform(mw); o.matrix_world = Matrix(); 
    if mw.determinant() < 0: o.data.flip_normals()
def cut(o, keep_face):
    b = bmesh.new(); b.from_mesh(o.data); d = b.verts.layers.deform.active; bmesh.ops.delete(b, geom=[f for f in b.faces if not keep_face(f, d)], context='FACES'); b.to_mesh(o.data); b.free()
def finer(o, levels=1, hard=38, crease=.75):
    """rounder shape: more faces, hard edges stay hard"""
    b = bmesh.new(); b.from_mesh(o.data); c = b.edges.layers.float.get('crease_edge') or b.edges.layers.float.new('crease_edge')
    for e in b.edges: e[c] = crease if len(e.link_faces) == 2 and e.calc_face_angle(0) > rad(hard) else 0
    b.to_mesh(o.data); b.free()
    if o.data.has_custom_normals: only(o); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); [setattr(e, 'use_edge_sharp', False) for e in o.data.edges]
    if levels: m = o.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = levels; m.boundary_smooth = 'PRESERVE_CORNERS'; only(o); bpy.ops.object.modifier_apply(modifier='s')
def join(objs, name): only(objs[0], objs[1:]); bpy.ops.object.join(); objs[0].name = name; objs[0].data.name = name; return objs[0]
def tidy_weights(o):
    ws = []; g = {x.index: x.name for x in o.vertex_groups}
    for v in o.data.vertices: ws.append({g[e.group]: e.weight for e in v.groups if e.weight > .001})
    o.vertex_groups.clear(); weigh(o, ws)
def pack_uv(o, margin=.0018, smart=False):
    only(o[0], o[1:]) if isinstance(o, list) else only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
    if smart: bpy.ops.uv.smart_project(angle_limit=rad(66), island_margin=margin)
    else: bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=margin, shape_method='AABB')
    bpy.ops.object.mode_set(mode='OBJECT')
def triangles(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

# ------------------------------------------------------------------ bake, export, pictures
def gpu():
    sc = C.scene; sc.render.engine = 'CYCLES'; pr = C.preferences.addons['cycles'].preferences
    for k in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
        try: pr.compute_device_type = k; pr.get_devices()
        except Exception: continue
        d = [x for x in pr.devices if x.type == k]
        if d: [setattr(x, 'use', x.type == k) for x in pr.devices]; sc.cycles.device = 'GPU'; return k
    return 'CPU'
def bake(o, name, size, folder):
    o = o if isinstance(o, list) else [o]; sc = C.scene; mats = list({m.name: Mat.all[m.name] for q in o for m in q.data.materials}.values()); bk = sc.render.bake; bk.use_selected_to_active = False; bk.margin = 12; bk.normal_space = 'TANGENT'; got = {}; only(o[0], o[1:])
    loose = [q for q in bpy.data.objects if q.type == 'MESH' and ' Extra ' in q.name]; groups = [g for g in [[q for q in o if q not in loose]] + [[q] for q in o if q in loose] if g] if loose else [o]
    def once(kind, key, samples, margin):
        im = bpy.data.images.new(name + key, size, size, float_buffer=True, is_data=True); im.pixels.foreach_set(np.full(size * size * 4, -1 if margin == 0 else 0, np.float32)); bk.margin = margin; bk.use_clear = margin > 0
        for m in mats: t = m.t.nodes.get('Target') or m.N('TexImage'); t.name = 'Target'; t.image = im; m.t.nodes.active = t
        sc.cycles.samples = samples; bpy.ops.object.bake(type=kind); a = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(size, size, 4)
    def run(kind, key, samples):
        if not loose: got[key] = once(kind, key, samples, 12); return
        all_ = np.full((size, size, 4), -1, np.float32)      # clothes that only some people wear throw no shadow on the others
        for g in groups:
            for q in loose: q.hide_render = q not in g
            only(g[0], g[1:]); a = once(kind, key, samples, 0); hit = a[..., 3] >= 0; all_[hit] = a[hit]
        for q in loose: q.hide_render = False
        for _ in range(12):      # the margin: empty points take the value of a neighbour
            for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)): n = np.roll(all_, st, ax); hit = (all_[..., 3] < 0) & (n[..., 3] >= 0); all_[hit] = n[hit]
        only(o[0], o[1:]); got[key] = np.maximum(all_, 0)
    for key, n in (('color', 8), ('metal', 4), ('rough', 4), ('ao', 24)): [m.show(key) for m in mats]; run('EMIT', key, n)
    [m.show(None) for m in mats]; run('NORMAL', 'normal', 8); one = np.ones((size, size, 1), np.float32); L = lambda k: got[k][..., :1]
    save_png(os.path.join(folder, name + '_Color.png'), np.concatenate((srgb(got['color'][..., :3]), one), 2)); save_png(os.path.join(folder, name + '_Normal.png'), np.concatenate((got['normal'][..., :3], one), 2)); save_png(os.path.join(folder, name + '_Mask.png'), np.concatenate((L('metal'), L('ao'), one * 0, 1 - L('rough')), 2))
def kept(folder, st, k):
    """the raw bake, or the picture the game keeps when the raw one is cleaned away"""
    raw = os.path.join(folder, f'{st}_{k}.png'); game = os.path.join(GAME, 'Assets', 'Game', 'Models', 'Remodel', os.path.basename(folder), f'{st}_{k}'); return next((f for f in (raw, game + '.jpg', game + '.png') if os.path.exists(f)), raw)
def baked_look(o, st, folder):
    """wear the baked pictures (what the game will show) and drop every other layout"""
    a = o.data.uv_layers.active.name; [o.data.uv_layers.remove(l) for l in [x for x in o.data.uv_layers if x.name != a]]; o.data.uv_layers[0].name = 'UVMap'
    m = bpy.data.materials.new('Remodel_' + st); m.use_nodes = True; t = m.node_tree; bs = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); I = {}
    for k in ('Color', 'Normal', 'Mask'): I[k] = t.nodes.new('ShaderNodeTexImage'); I[k].image = bpy.data.images.load(kept(folder, st, k)); I[k].image.alpha_mode = 'CHANNEL_PACKED'; I[k].image.colorspace_settings.name = 'sRGB' if k == 'Color' else 'Non-Color'
    n = t.nodes.new('ShaderNodeNormalMap'); q = t.nodes.new('ShaderNodeSeparateColor'); i = t.nodes.new('ShaderNodeInvert'); L = t.links.new
    L(I['Color'].outputs[0], bs.inputs['Base Color']); L(I['Normal'].outputs[0], n.inputs[1]); L(n.outputs[0], bs.inputs['Normal']); L(I['Mask'].outputs[0], q.inputs[0]); L(q.outputs[0], bs.inputs['Metallic']); L(I['Mask'].outputs[1], i.inputs[1]); L(i.outputs[0], bs.inputs['Roughness'])
    o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); [o.data.attributes.remove(x) for x in [y for y in o.data.attributes if y.name == 'wear']]
def export(path, rig, objs):
    only(rig, objs); bpy.ops.export_scene.fbx(filepath=path, use_selection=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', use_tspace=False, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
def turn(rig, name, axis, deg):
    b = rig.pose.bones[name]; a = (rig.matrix_world.inverted().to_3x3() @ V(axis)).normalized(); h = b.head.copy(); b.matrix = Matrix.Translation(h) @ Matrix.Rotation(rad(deg), 4, a) @ Matrix.Translation(-h) @ b.matrix; C.view_layer.update()
def shoot(folder, shots, size, samples):
    sc = C.scene; sc.cycles.samples = samples; sc.cycles.use_denoising = True; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.20, .21, .23, 1); bg.inputs[1].default_value = .8; os.makedirs(folder, exist_ok=True)
    for at, e, c, s in (((-2.2, 2.6, 3.0), 210, (1, .93, .84), 1.2), ((2.6, 1.6, 1.8), 80, (.7, .8, 1), 1.6), ((1.2, -2.8, 2.8), 200, (.8, .88, 1), 1.0), ((-2.4, -1.8, 2.0), 110, (1, .8, .6), 1.0)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.color = c; l.size = s; o = bpy.data.objects.new('l', l); o.location = at; o.rotation_euler = (V((0, 0, 1.05)) - V(at)).to_track_quat('-Z', 'Y').to_euler(); C.collection.objects.link(o)
    cam = bpy.data.cameras.new('c'); cam.lens = 85; co = bpy.data.objects.new('c', cam); C.collection.objects.link(co); sc.camera = co; sc.render.resolution_x, sc.render.resolution_y = size; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    for tag, an, z, d, h in shots: a = rad(an); co.location = V((sin(a) * d, cos(a) * d, z + h)); co.rotation_euler = (V((0, 0, z)) - co.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(folder, tag + '.png'); bpy.ops.render.render(write_still=True)

def main():
    args = sys.argv[sys.argv.index('--') + 1:]; name = args[0]; draft = '--draft' in args; t0 = time.time(); say = lambda x: print(f'REMODEL {x} ({time.time() - t0:.0f} s)', flush=True)
    sp = importlib.util.spec_from_file_location(name, os.path.join(HERE, 'models', name + '.py')); r = importlib.util.module_from_spec(sp); bpy.ops.wm.read_factory_settings(use_empty=True); sp.loader.exec_module(r); say('graphics: ' + gpu())
    out = os.path.join(GAME, 'Assets', 'Game', 'Models', 'Remodel', name); pics = os.path.join(GAME, 'Temp', 'remodel', name); raw = pics if getattr(r, 'JPG', False) else out; os.makedirs(raw, exist_ok=True)      # JPG: the raw bake stays in Temp, store.py makes small pictures
    rig, parts, extra = r.build(draft)      # parts: (object, set, size, replaces, double sided); extra: only for the pictures
    for o, st, *_ in parts: tidy_weights(o); say(f'{o.name}: {triangles(o)} triangles, set {st}')
    todo = args[args.index('--bake') + 1].split(',') if '--bake' in args else []
    if not draft:
        os.makedirs(out, exist_ok=True)
        done = set()
        for o, st, size, *_ in parts:
            if todo and st not in todo: continue
            b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(o.data); b.free(); 
            if todo and st not in done:
                done.add(st); same = [q[0] for q in parts if q[1] == st]
                for q in same[1:]: b = bmesh.new(); b.from_mesh(q.data); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(q.data); b.free()
                bake(same, st, size, raw); say(f'baked {st} {size}')
            elif todo: pass
            else: baked_look(o, st, raw)
        if todo: say('bake done'); return
    for o in [p[0] for p in parts] + extra: m = o.modifiers.new('Armature', 'ARMATURE'); m.object = rig
    if '--export' in args or not (draft or '--pictures' in args):
        export(os.path.join(out, name + '.fbx'), rig, [p[0] for p in parts]); json.dump({'id': name, 'prefab': r.PREFAB, 'ownArmour': r.OWN_ARMOUR, 'noClassic': not getattr(r, 'CLASSIC', True), 'meshes': [{'name': o.name, 'set': st, 'doubleSided': ds, 'replaces': rp} for o, st, _, rp, ds in parts]}, open(os.path.join(out, name + '.json'), 'w'), indent=1); say('exported')
        if '--export' in args: return
    if 'WEAR' in os.environ:      # WEAR="Coat Hood": only these loose clothes on the picture
        for o in [p[0] for p in parts]: o.hide_render = o.name.startswith('Folk Extra') and o.name.split()[-1] not in os.environ['WEAR'].split()
        pics = os.path.join(pics, '_'.join(os.environ['WEAR'].split()))
    r.pose(rig); shoot(pics, r.SHOTS, (600, 800) if draft else (1000, 1320), 20 if draft else 40); say('pictures done')
if __name__ == '__main__': main()
