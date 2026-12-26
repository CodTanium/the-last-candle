"""The four portals round the great candle, the sacrificial stone and the candle coin (Blender 5.3, no window).
  blender -b -P tools/blender/portals.py -- [names] [--draft] [--shots=front,game,dusk]
  names: portal_forest portal_tide portal_sun portal_moon altar_stone candle_coin        (none = all, one after the other)
Out: src/game/Assets/Game/Models/Portals/<name>.fbx, pictures in src/game/Temp/portals. --draft = no baked corners, quicker.
Same rules as tools/blender/ruins.py (its Pile is used here): no textures; colour R = shade in corners (baked), G = shade of this block, B = moss / wind.
Portals: front looks to -Y, ground z = 0, opening 2.6 wide, 4.6 high, its middle at x = 0, y = 0. Extra objects: Neon (line of light), Embers, Surface (tiny, middle of the opening).
The two spots for the sacrificial stones (x = -2.75 and 2.75, y = -2.5) stay free, see altar_spot.
Big rocks are carved as distance fields (numpy), turned into a skin and thinned out. All shapes are made here: own work, free to share."""
import bpy, bmesh, sys, os, math, random, time
import numpy as np
from mathutils import Vector as V, Euler, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); _kit = {'__file__': os.path.join(HERE, 'ruins.py'), '__name__': 'ruins_kit'}
exec(compile(open(_kit['__file__'], encoding='utf-8').read().split('def bake_out')[0], 'ruins.py', 'exec'), _kit); Pile = _kit['Pile']
ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ROOT, 'src', 'game', 'Assets', 'Game', 'Models', 'Portals'); PICS = os.path.join(ROOT, 'src', 'game', 'Temp', 'portals'); PHOTO = os.path.join(ROOT, 'src', 'game', 'Assets', 'ThirdParty')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; DRAFT = '--draft' in ARGS; SHOTS = next((a[8:].split(',') for a in ARGS if a.startswith('--shots=')), None)
T = math.tau; pi = math.pi; cos, sin = math.cos, math.sin; HALF, SPRING = 1.3, 3.3   # the opening: half width, where the round top begins

# name: tint dark, tint light, photo, photos per metre, moss, smooth, metal, glow (strength), leafy     = what Unity should use as well
MAT = dict(
    Stone=((.92, .88, .77), (1.42, 1.32, 1.1), 'Rock030', .45, 1, .12, 0, 0, 0), Trim=((.94, .73, .58), (1.36, 1.04, .8), 'Rock030', .5, .7, .16, 0, 0, 0), Floor=((.8, .72, .61), (1.2, 1.08, .9), 'Rock030', .4, 1, .18, 0, 0, 0), Rock=((.8, .82, .77), (1.12, 1.1, .98), 'Rocks011', .3, 1, .12, 0, 0, 0),
    Wood=((1.1, .85, .62), (1.5, 1.15, .82), 'Planks037A', .6, 0, .15, 0, 0, 0), Bark=((.62, .55, .42), (1.0, .88, .66), 'Rock061', .8, 0, .1, 0, 0, 0), Iron=((.05, .048, .05), (.07, .065, .06), None, 1, 0, .45, .6, 0, 0), Clay=((.38, .17, .09), (.5, .27, .14), None, 1, 0, .35, 0, 0, 0),
    Leaf=((.17, .36, .06), (.42, .58, .12), None, 1, 0, .3, 0, 0, 1), Fire=((1, .3, .05), (1, .62, .2), None, 1, 0, 0, 0, 5, 0), Void=((.004, .004, .005), (.004, .004, .005), None, 1, 0, 0, 0, 0, 0))
MAT.update(
    Ivy=((.05, .13, .035), (.2, .33, .08), None, 1, 0, .35, 0, 0, 1), Moss=((.1, .14, .025), (.27, .32, .06), None, 1, 0, .05, 0, 0, 1), Neon=((1, .12, .008), (1, .27, .025), None, 1, 0, 0, 0, 1.3, 0), Wax=((.62, .52, .36), (.86, .77, .58), None, 1, 0, .55, 0, 0, 0),
    Gold=((.78, .5, .14), (1, .74, .28), None, 1, 0, .6, .75, 0, 0), Marble=((2.5, 2.75, 2.65), (4.1, 4.2, 3.9), 'Rock030', .3, .45, .45, 0, 0, 0), Coral=((.62, .1, .1), (.95, .36, .25), None, 1, 0, .25, 0, 0, 0), CoralB=((.3, .12, .42), (.6, .34, .66), None, 1, 0, .25, 0, 0, 0), Shell=((.62, .3, .28), (.98, .87, .76), None, 1, 0, .6, 0, 0, 0),
    Bronze=((.2, .4, .32), (.8, .5, .2), None, 1, 0, .5, .75, 0, 0), Kelp=((.1, .2, .05), (.3, .36, .08), None, 1, 0, .5, 0, 0, 1), Sand=((.78, .56, .34), (.95, .73, .47), None, 1, 0, .08, 0, 0, 0), Sandstone=((1.9, 1.3, .78), (2.9, 2.1, 1.35), 'Rock030', .42, 0, .1, 0, 0, 0), Straw=((.45, .34, .14), (.72, .57, .26), None, 1, 0, .1, 0, 0, 1), Turquoise=((.03, .3, .34), (.1, .55, .55), None, 1, 0, .7, 0, 0, 0),
    Basalt=((.3, .34, .46), (.62, .68, .88), 'Rock030', .5, 0, .4, 0, 0, 0), Silver=((.5, .54, .62), (.9, .93, 1), None, 1, 0, .6, 1, 0, 0), Crystal=((.16, .06, .62), (.5, .52, 1), None, 1, 0, .9, 0, .85, 0))
NEON = dict(portal_forest=((1, .12, .008), (1, .27, .025)), portal_tide=((.02, .75, .8), (.2, 1, .8)), portal_sun=((1, .62, .06), (1, .85, .3)), portal_moon=((.26, .05, 1), (.45, .2, 1)))
MAKE = {}
def piece(f): MAKE[f.__name__] = f; return f

# ================================================================= noise and distance fields (points = N x 3)
_r = np.random.default_rng(7); _perm = np.tile(_r.permutation(256), 2).astype(np.int32); _grad = _r.normal(size=(256, 3)); _grad = (_grad / np.linalg.norm(_grad, axis=1)[:, None]).astype(np.float32); _cell = _r.random((256, 3)).astype(np.float32)
def pts(P): return np.asarray(P, np.float32).reshape(-1, 3)
def perlin(P, f=1.0, seed=0):
    Q = pts(P) * np.float32(1) * np.asarray(f, np.float32) + np.float32(seed * 7.31 + .5); I = np.floor(Q); F = Q - I; I = I.astype(np.int32) & 255; U = F * F * F * (F * (F * 6 - 15) + 10); out = np.zeros(len(Q), np.float32)
    for c in range(8):
        d = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); J = (I + d) & 255; h = _perm[_perm[_perm[J[:, 0]] + J[:, 1]] + J[:, 2]]; w = np.prod(np.where(d, U, 1 - U), axis=1); out += w * np.einsum('ij,ij->i', _grad[h], F - d.astype(np.float32))
    return out * 1.6
def fbm(P, f=1.0, n=4, seed=0, gain=.5):
    o = 0; a = 1.0
    for i in range(n): o = o + a * perlin(P, np.asarray(f) * 2 ** i, seed + i * 3); a *= gain
    return o
def worley(P, f=1.0, seed=0):
    """distance to the border between two cells: 0 = on a crack"""
    Q = pts(P) * np.asarray(f, np.float32) + np.float32(seed * 5.17); I = np.floor(Q).astype(np.int32); F = Q - I; a = np.full(len(Q), 9, np.float32); b = a.copy()
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1): J = (I + (x, y, z)) & 255; h = _perm[_perm[_perm[J[:, 0]] + J[:, 1]] + J[:, 2]]; d = np.linalg.norm(_cell[h] + np.float32((x, y, z)) - F, axis=1); b = np.minimum(b, np.maximum(a, d)); a = np.minimum(a, d)
    return b - a
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def dirs(n, seed): r = np.random.default_rng(seed); i = np.arange(n) + .5; z = 1 - 2 * i / n; a = i * 2.39996; q = np.sqrt(1 - z * z); D = np.stack([np.cos(a) * q, np.sin(a) * q, z], 1) + r.normal(0, .22, (n, 3)); return (D / np.linalg.norm(D, axis=1)[:, None]).astype(np.float32), r.uniform(.72, 1, n).astype(np.float32)
def boulder(P, c, size, seed, n=15, k=.11):
    """a stone with flat, softly rounded faces"""
    q = (P - np.float32(c)) / np.float32(size); D, R = dirs(n, seed); s = np.zeros(len(q), np.float32)
    for d, r in zip(D, R): s += np.exp(np.clip((q @ d - r) / k, -40, 40))
    return k * np.log(s + 1e-12) * min(size)
def door_sdf(P, r, spring=SPRING): z = np.maximum(P[:, 2] - spring, 0); return np.sqrt(P[:, 0] ** 2 + z * z) - r

def nets(F, lo, h):
    """skin of a distance field: one point in every cell the surface goes through"""
    S = F < 0; n = np.array(F.shape); c = np.zeros(n - 1, np.uint8)
    for o in range(8): x, y, z = o & 1, o >> 1 & 1, o >> 2 & 1; c += S[x:n[0] - 1 + x, y:n[1] - 1 + y, z:n[2] - 1 + z]
    mix = (c > 0) & (c < 8); ix = np.full(c.shape, -1, np.int32); C = np.argwhere(mix); ix[mix] = np.arange(len(C)); acc = np.zeros((len(C), 3), np.float32); cnt = np.zeros(len(C), np.float32)
    for ax in range(3):
        for u in (0, 1):
            for w in (0, 1): a = np.zeros(3, int); a[(ax + 1) % 3] = u; a[(ax + 2) % 3] = w; b = a.copy(); b[ax] = 1; A = C + a; B = C + b; fa = F[A[:, 0], A[:, 1], A[:, 2]]; fb = F[B[:, 0], B[:, 1], B[:, 2]]; x = (fa < 0) != (fb < 0); t = np.where(x, fa / np.where(x, fa - fb, 1), 0); acc += np.where(x[:, None], a + t[:, None] * (b - a), 0); cnt += x
    v = np.float32(lo) + h * (C + acc / cnt[:, None]); fs = []
    for ax in range(3):
        s = np.moveaxis(S, [ax, (ax + 1) % 3, (ax + 2) % 3], [0, 1, 2]); j = np.moveaxis(ix, [ax, (ax + 1) % 3, (ax + 2) % 3], [0, 1, 2]); E = np.argwhere(s[:-1, 1:-1, 1:-1] != s[1:, 1:-1, 1:-1]); i, u, w = E.T; u = u + 1; w = w + 1
        q = np.stack([j[i, u - 1, w - 1], j[i, u, w - 1], j[i, u, w], j[i, u - 1, w]], 1); fl = ~s[i, u, w]; q[fl] = q[fl][:, ::-1]; fs.append(q)
    return v, np.concatenate(fs)
def thin(v, f, target):
    me = bpy.data.meshes.new('t'); me.from_pydata(v.tolist(), [], f.tolist()); o = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, target / (len(f) * 2)); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg).to_mesh(); e.calc_loop_triangles()
    a = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get('co', a); t = np.empty(len(e.loop_triangles) * 3, np.int32); e.loop_triangles.foreach_get('vertices', t); bpy.data.objects.remove(o); bpy.data.meshes.remove(me); return a.reshape(-1, 3), t.reshape(-1, 3)
def normals(v, f): n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); a = np.linalg.norm(n, axis=1); return n / np.maximum(a, 1e-9)[:, None], a / 2

class Carved:
    """field(P) -> distance, number of the stone; detail(P, d, id) -> distance with cracks, only asked near the skin"""
    def __init__(s, lo, hi, h, field, detail, target, band=.42):
        s.lo = np.float32(lo); s.h = h; n = np.ceil((np.float32(hi) - s.lo) / h).astype(int) + 1; s.F = np.empty(n, np.float32); g = np.stack(np.meshgrid(np.arange(n[1]), np.arange(n[2]), indexing='ij'), -1).reshape(-1, 2)
        for a in range(0, n[0], 12):   # slab by slab, small in memory
            xs = np.arange(a, min(n[0], a + 12)); P = np.empty((len(xs), len(g), 3), np.float32); P[..., 0] = xs[:, None]; P[..., 1:] = g; P = P.reshape(-1, 3) * h + s.lo; d, i = field(P); b = np.abs(d) < band; d[b] = detail(P[b], d[b], i[b]); s.F[xs] = d.reshape(len(xs), n[1], n[2])
        v, f = nets(s.F, s.lo, h); s.v, s.f = thin(v, f, target); s.n, s.a = normals(s.v, s.f); s.id = field(s.v[s.f].mean(1))[1]; s.raw = len(f) * 2
    def dist(s, P):
        q = (pts(P) - s.lo) / s.h; q = np.clip(q, 0, np.array(s.F.shape) - 1.001); I = q.astype(int); t = q - I; o = 0
        for c in range(8): d = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); J = I + d; o = o + s.F[J[:, 0], J[:, 1], J[:, 2]] * np.prod(np.where(d, t, 1 - t), axis=1)
        return o
    def grad(s, P): P = pts(P); e = s.h * 1.5; g = np.stack([s.dist(P + np.float32(d) * e) - s.dist(P - np.float32(d) * e) for d in np.eye(3)], 1); return g / np.maximum(np.linalg.norm(g, axis=1), 1e-6)[:, None]
    def cling(s, P, off=.0):
        P = pts(P).copy()
        for _ in range(5): P -= s.grad(P) * (s.dist(P) - off)[:, None] * .8
        return P
    def spread(s, n, weight, seed=1):
        """n points on the skin, thick where weight(points, normals) is high"""
        r = np.random.default_rng(seed); c = s.v[s.f].mean(1); w = np.maximum(weight(c, s.n), 0) * s.a; i = r.choice(len(w), n, p=w / w.sum()); a, b = r.random((2, n)); q = a + b > 1; a[q], b[q] = 1 - a[q], 1 - b[q]; t = s.v[s.f[i]]; return (t[:, 0] + a[:, None] * (t[:, 1] - t[:, 0]) + b[:, None] * (t[:, 2] - t[:, 0])).astype(np.float32), s.n[i]

_box, _ico = {}, {}
def ico(sub):
    if sub not in _ico: bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); _ico[sub] = (np.array([v.co for v in bm.verts], np.float32), np.array([[v.index for v in f.verts] for f in bm.faces])); bm.free()
    return _ico[sub]
def cube(n):
    if n not in _box:
        ix = {}; fs = []; N = n + 1
        def P(*p): return ix.setdefault(p, len(ix))
        for a in range(3):
            for e in (0, n):
                for u in range(n):
                    for w in range(n):
                        q = []
                        for i, j in ((u, w), (u + 1, w), (u + 1, w + 1), (u, w + 1)): p = [0, 0, 0]; p[a] = e; p[(a + 1) % 3] = i; p[(a + 2) % 3] = j; q.append(P(*p))
                        fs.append(q if e else q[::-1])
        _box[n] = (np.array(list(ix)), np.array(fs))
    return _box[n]
def rotm(rot): return np.array(Euler([math.radians(a) for a in rot]).to_matrix(), np.float32)
def unit(a): a = np.asarray(a, np.float32); return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)

class Kit(Pile):
    def __init__(s, seed=1): super().__init__(seed); s.q = np.random.default_rng(seed); s.more = {}
    def extra(s, name): s.more.setdefault(name, Kit(5)); return s.more[name]
    def put(s, v, f, m, g=None, b=0.0, smooth=True):
        """numpy points and faces; g, b = one value or one for each point"""
        v = np.asarray(v, np.float64); n = len(v); g = np.zeros(n) + (s.r.uniform(0, 1) if g is None else g); b = np.zeros(n) + b; f = np.asarray(f); low = v[:, 2] < -.1
        if low.any():   # what lies deep in the ground is never seen
            f = f[~low[f].all(1)]
            if not len(f): return
            u, i = np.unique(f, return_inverse=True); f = i.reshape(f.shape); v, g, b = v[u], g[u], b[u]; n = len(v)
        o = len(s.v); s.v += v.tolist(); s.g += g.tolist(); s.b += b.tolist(); f = (f + o).tolist(); s.f += f; s.m += [s.mat(m)] * len(f); s.sm += [smooth] * len(f)
    def carved(s, c, m, g, b):
        """g = shade for each stone number (each stone keeps its own skin, so the photo does not smear), b(points, normals) = moss"""
        key = c.id[:, None] * len(c.v) + c.f; u, inv = np.unique(key, return_inverse=True); vi = u % len(c.v); vn = np.zeros_like(c.v); np.add.at(vn, c.f.ravel(), np.repeat(c.n * c.a[:, None], 3, 0)); s.put(c.v[vi], inv.reshape(-1, 3), m, np.asarray(g)[u // len(c.v)], b(c.v[vi], unit(vn)[vi]))
    def hewn(s, c, size, m='Stone', rot=(0, 0, 0), turn=None, bev=.05, rough=.012, chips=3, deep=.07, g=None, b=0.0, n=5, taper=0.0, bend=None):
        """a cut stone with worn edges, knocked off corners and an uneven face"""
        I, F = cube(n); h = np.float32(size) / 2; e = np.minimum(bev, h * .6); line = lambda a: np.concatenate([[-h[a], -h[a] + e[a]], np.linspace(-h[a] + e[a], h[a] - e[a], n - 1)[1:-1], [h[a] - e[a], h[a]]]); p = np.stack([line(a)[I[:, a]] for a in range(3)], 1).astype(np.float32); q = np.clip(p, -h + e, h - e); d = p - q; k = np.linalg.norm(d / e, axis=1); p = q + d / np.maximum(k, 1)[:, None]; sd = s.r.uniform(0, 90)
        for _ in range(s.r.randint(max(0, chips - 1), chips + 1)):
            u = np.float32([s.r.choice((-1, 1)) * s.r.uniform(.5, 1.2), s.r.choice((-1, 1)) * s.r.uniform(.5, 1.2), s.r.choice((-1, 1)) * s.r.uniform(.5, 1.2)]); u[s.r.randrange(3)] *= s.r.choice((.12, 1)); u = unit(u); lim = np.abs(h * u).sum() - s.r.uniform(.35, 1.3) * deep; o = p @ u - lim; p -= np.maximum(o, 0)[:, None] * u
        p += unit(p) * (perlin(p + sd, 2.7) * rough * 1.6 + perlin(p + sd, 7) * rough)[:, None]
        if taper: p[:, 0] *= 1 + taper * p[:, 2] / h[2]
        if bend: p = bend(p)
        R = rotm(rot); R = np.array(turn, np.float32) @ R if turn is not None else R; s.put(p @ R.T + np.float32(c), F, m, g, b)
    def stone(s, c, size, seed, m='Rock', sub=3, rot=(0, 0, 0), n=12, k=.05, rough=.05, g=None, b=.6, crack=0.0):
        """a loose stone: flat faces, soft edges, cracks"""
        D, F = ico(sub); N, R = dirs(n, seed); q = np.zeros(len(D), np.float32); a = 1 / k
        for d, r in zip(N, R): q += np.exp(np.clip((D @ d) / r * a, -50, 50))
        r = a / np.log(q); p = D * r[:, None]; p = p * (1 + rough * fbm(p, 2.2, 3, seed) - crack * (1 - step(0, .16, worley(p + .15 * perlin(p, 3, seed)[:, None], 1.6, seed))))[:, None]; s.put((p * np.float32(size)) @ rotm(rot).T + np.float32(c), F, m, g, b)
    def leaves(s, P, D, N, L, m='Ivy', wide=.55, lobes=False, b=.25, g=None, fold=.16):
        """many single leaves: P start, D way it hangs, N side it shows"""
        n = len(P); D = unit(D); X = unit(np.cross(D, N)); N = np.cross(X, D); L = (np.zeros(n) + L)[:, None]; sh = [(0, 0, 0), (-.55, .28, 1), (-.2, .5, .5), (0, 1, -.6), (.2, .5, .5), (.55, .28, 1)] if lobes else [(0, 0, 0), (-.5, .42, 1), (0, 1, -.5), (.5, .42, 1)]
        v = np.stack([P + X * (x * wide * 2 * L) + D * (y * L) + N * (z * fold * L) for x, y, z in sh], 1); k = len(sh); o = np.arange(n)[:, None, None] * k; F = o + np.array([[0, 3, 1], [1, 3, 2], [0, 5, 3], [5, 4, 3]] if lobes else [[0, 2, 1], [0, 3, 2]]); g = s.q.random(n) if g is None else np.zeros(n) + g; s.put(v.reshape(-1, 3), F.reshape(-1, 3)[:, ::-1], m, np.repeat(g, k), np.repeat(np.zeros(n) + b, k), False)
    def fern(s, at, out, L, n=9, m='Leaf', pairs=13, wide=.2, sag=.75, lift=.9):
        """leaves of one plant; out = the way it grows (up for the ground, away from the wall on a wall)"""
        at = np.float32(at); out = unit(out); a = unit(np.cross(out, (.13, .3, 1) if abs(out[2]) < .9 else (0, 1, 0))); c = np.cross(out, a); q = s.q
        for i in range(n):
            w = i * 2.39996 + q.uniform(-.3, .3); d = unit(a * cos(w) + c * sin(w) + out * lift * q.uniform(.35, 1.25)); l = L * q.uniform(.65, 1.15); t = np.linspace(0, 1, pairs + 2)[:, None]; S = at + d * l * (t - .1 * t * t) + np.float32((0, 0, -1)) * sag * l * t * t; fw = unit(np.gradient(S, axis=0)); sd = unit(np.cross(fw, (0, 0, 1)) + 1e-4); up = np.cross(sd, fw); g = float(np.clip(q.normal(.5, .22), .05, .95)); tt = t[:, 0]
            r = .012 * l; s.put(np.concatenate([S - sd * r, S + sd * r]), [(j, j + 1, j + pairs + 3, j + pairs + 2) for j in range(pairs + 1)], m, max(0, g - .25), np.tile(tt, 2) * .8, False); j = np.arange(1, pairs + 1); ln = wide * l * np.sin(pi * np.clip(tt[j] * .84 + .18, 0, 1)) ** .75 * q.uniform(.85, 1.12, pairs)
            for k in (-1, 1): s.leaves(S[j], sd[j] * k * .86 + fw[j] * .5 - up[j] * q.uniform(.1, .4), up[j], ln, m, .17 + .9 / pairs, b=tt[j] * .9, g=np.clip(g + q.uniform(-.12, .12, pairs), 0, 1), fold=.05)
    def strand(s, p0, L, m='Ivy', size=.12, thick=.012, per=16, sway=.1, face=(0, -1, 0), stem='Bark', b=.35):
        """a vine that hangs down, with single leaves"""
        q = s.q; n = max(4, int(L / .22)); t = np.linspace(0, 1, n + 1); f = q.uniform(0, 9); P = np.float32(p0) + np.stack([sway * np.sin(t * 5 + f) * t, sway * .6 * np.sin(t * 4 + f * 2) * t, -L * t], 1); s.tube(P.tolist(), [thick * (1.2 - u) for u in t], stem, 3, .35, np.repeat(t * b, 3).tolist() ); k = int(L * per)
        if k < 1: return
        u = np.sort(q.random(k)) * n * .999; i = u.astype(int); w = (u - i)[:, None]; A = P[i] * (1 - w) + P[i + 1] * w; a = q.uniform(-1.4, 1.4, k); face = np.float32(face); sd = np.cross((0, 0, 1), face); D = sd * np.sin(a)[:, None] + face * q.uniform(.1, .7, (k, 1)) + np.float32((0, 0, -1)) * q.uniform(.4, 1.1, (k, 1)); s.leaves(A, D, face + q.normal(0, .35, (k, 3)) + (0, 0, .5), size * q.uniform(.6, 1.25, k) * (1.15 - .5 * u / n), m, .42, b=b * u / n)
    def vine(s, P, r, m='Bark', n=6, g=.4, b=0.0): s.tube(np.asarray(P).tolist(), [r * (1.1 - .75 * i / (len(P) - 1)) for i in range(len(P))], m, n, g, b)

def neon(k, y=-.27, r=.028, off=.035, sill=.075):
    """the line of light: once round the opening and along the threshold, with a thin second thread; its own object so the game can switch it"""
    e = k.extra('Neon'); R = HALF - off; z = np.linspace(sill, SPRING, 26); a = np.linspace(0, pi, 41)[1:-1]; x = np.linspace(R, -R, 20)[1:-1]
    P = np.concatenate([np.stack([z * 0 - R, z * 0 + y, z], 1), np.stack([-np.cos(a) * R, a * 0 + y, SPRING + np.sin(a) * R], 1), np.stack([z * 0 + R, z * 0 + y, z[::-1]], 1), np.stack([x, x * 0 + y, x * 0 + sill], 1)])
    def loop(P, r, n, g):
        d = unit(np.roll(P, -1, 0) - np.roll(P, 1, 0)); u = np.float32((0, -1, 0)); w = np.cross(d, u); N = len(P); t = np.arange(n) * T / n; r = np.zeros(N) + r; v = P[:, None] + (u * np.cos(t)[:, None])[None] * r[:, None, None] + w[:, None] * np.sin(t)[None, :, None] * r[:, None, None]; i, j = np.meshgrid(np.arange(N), np.arange(n), indexing='ij'); i, j = i.ravel(), j.ravel()
        e.put(v.reshape(-1, 3), np.stack([i * n + j, (i + 1) % N * n + j, (i + 1) % N * n + (j + 1) % n, i * n + (j + 1) % n], 1), 'Neon', np.repeat(g, n))
    q = np.arange(len(P)); loop(P, r * (1 + .18 * perlin(P, 3, 4)), 8, .5 + .4 * perlin(P, 1.1, 2)); c = np.float32((0, y, 2.2)); w = perlin(P, 2.3, 9)[:, None] * .045; loop(P + unit(P - c) * (w - .02) + np.float32((0, -.02, 0)), .009, 5, .95 + q * 0)
def frame(k, m='Stone', y=(-.32, .62), wide=.56, steps=(.42, .62), n=13, b=.2, inner=True, **a):
    """the door of cut stones: two legs and a round of wedge stones"""
    R = k.r; d = y[1] - y[0]; ym = (y[0] + y[1]) / 2
    for s in (-1, 1):
        z = 0
        while z < SPRING - .02:
            h = R.uniform(*steps); h = SPRING - z if SPRING - z - h < .3 else h; w = wide * R.uniform(.88, 1.14); k.hewn((s * (HALF + w / 2), ym + R.uniform(-.025, .025), z + h / 2), (w, d, h - .014), m, (R.uniform(-.8, .8), R.uniform(-.8, .8), R.uniform(-1.2, 1.2)), b=b, **a); z += h
    for i in range(n):
        t = pi * (i + .5) / n; w = wide * R.uniform(.95, 1.16); r = HALF + w / 2; k.hewn((cos(t) * r, ym + R.uniform(-.03, .03), SPRING + sin(t) * r), (pi * r / n - .014, d, w), m, turn=Euler((0, pi / 2 - t, 0)).to_matrix(), taper=w / 2 / r, b=b, **a)
def lining(k, m, r=1.42, w=.42, y=(-.17, .5)):
    """a plain ring behind the cut stones: closes every gap"""
    a = np.linspace(0, pi, 25); X = np.concatenate([[-1, *-np.cos(a), 1]]); Z = np.concatenate([[0, *np.sin(a), 0]]); B = np.concatenate([[-SPRING], a * 0, [-SPRING]]); v = [np.stack([X * q, X * 0 + d, SPRING + B + Z * q], 1) for q, d in ((r, y[0]), (r + w, y[0]), (r + w, y[1]), (r, y[1]))]; n = len(X); k.put(np.concatenate(v), [(j * n + i, (j + 1) % 4 * n + i, (j + 1) % 4 * n + i + 1, j * n + i + 1) for j in range(4) for i in range(n - 1)], m, .1, .3)
def course(k, x0, x1, z0, z1, y, thick, m, h=.5, w=(.6, 1.2), hole=None, top=None, edge=None, **a):
    """courses of cut stones; hole(z) = half width that stays open in the middle, edge(z) = how far the outer ends step in"""
    R = k.r; z = z0
    while z < z1 - .05:
        t = min(h * R.uniform(.85, 1.15), z1 - z); t = z1 - z if z1 - z - t < .2 else t; e = edge(z + t / 2) if edge else 0; gap = hole(z + t / 2) if hole else 0; A, B = x0 + e, x1 - e
        for p, q in ([(A, B)] if gap <= 0 or A > gap or B < -gap else [(A, -gap), (gap, B)]):
            x = p
            while x < q - .05:
                c = R.uniform(*w); c = q - x if q - x - c < w[0] * .6 else c
                if not top or z + t / 2 < top(x + c / 2): k.hewn((x + c / 2, y + R.uniform(-.03, .03), z + t / 2), (c - .014, thick, t - .012), m, (R.uniform(-.4, .4), R.uniform(-.4, .4), R.uniform(-.6, .6)), **a)
                x += c
        z += t
def over(k, n, weight, seed=1):
    """points and directions on all that is made so far: weight(points, normals, materials names)"""
    f = [(q[0], q[i], q[i + 1]) for q in k.f for i in range(1, len(q) - 1)]; m = np.array([j for q, j in zip(k.f, k.m) for _ in range(len(q) - 2)]); v = np.array(k.v, np.float32); f = np.array(f); N, a = normals(v, f); r = np.random.default_rng(seed); w = np.maximum(weight(v[f].mean(1), N, np.array(k.mats)[m]), 0) * a; i = r.choice(len(f), n, p=w / w.sum()); u, t = r.random((2, n)); q = u + t > 1; u[q], t[q] = 1 - u[q], 1 - t[q]; t3 = v[f[i]]; return t3[:, 0] + u[:, None] * (t3[:, 1] - t3[:, 0]) + t[:, None] * (t3[:, 2] - t3[:, 0]), N[i]
def grid(k, S, m, g=.5, b=0.0, wrap=False, flip=False):
    """a skin through a field of points S[i, j]"""
    n, w = S.shape[:2]; i, j = np.meshgrid(np.arange(n - 1), np.arange(w if wrap else w - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); l = (j + 1) % w; f = np.stack([i * w + j, i * w + l, (i + 1) * w + l, (i + 1) * w + j], 1); k.put(S.reshape(-1, 3), f[:, ::-1] if flip else f, m, g if np.isscalar(g) else np.asarray(g).ravel(), b if np.isscalar(b) else np.asarray(b).ravel())
def backing(k, m, outer, y0, y1, r=1.72):
    """plain body behind the courses, so no light comes through the joints; outer = (x, z) from the foot to the middle"""
    a = np.linspace(0, pi / 2, 10); I = np.concatenate([[(r, 0), (r, SPRING * .5)], np.stack([np.cos(a) * r, SPRING + np.sin(a) * r], 1)]); O = np.float32(outer); t = np.linspace(0, len(O) - 1, len(I)); i = np.minimum(t.astype(int), len(O) - 2); O = O[i] + (O[i + 1] - O[i]) * (t - i)[:, None]
    for s in (-1, 1): L = lambda A, y: np.stack([A[:, 0] * s, A[:, 0] * 0 + y, A[:, 1]], 1); grid(k, np.stack([L(I, y0), L(O, y0), L(O, y1), L(I, y1), L(I, y0)], 1), m, .1, flip=s < 0)
def drift(k, h, ripple, x, y, m='Sand', d=.13, g=.5):
    """blown sand: a soft skin where h(points) is above the ground"""
    X, Y = np.meshgrid(np.arange(*x, d), np.arange(*y, d), indexing='ij'); P = np.stack([X, Y, X * 0], -1).reshape(-1, 3).astype(np.float32); z = h(P); cx, cy = (x[0] + x[1]) / 2, (y[0] + y[1]) / 2; e = np.maximum(np.abs(P[:, 0] - cx) / (x[1] - x[0]), np.abs(P[:, 1] - cy) / (y[1] - y[0])) * 2; e = np.hypot((P[:, 0] - cx) / (x[1] - x[0]), (P[:, 1] - cy) / (y[1] - y[0])) * 2 + .1 * perlin(P, .7, 2); z = z - .35 * step(.72, 1.05, e); z = np.maximum(z, -.05) + ripple(P) * step(.02, .12, z); P[:, 2] = z; n, w = X.shape; i, j = np.meshgrid(np.arange(n - 1), np.arange(w - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); f = np.stack([i * w + j, (i + 1) * w + j, (i + 1) * w + j + 1, i * w + j + 1], 1); f = f[(z[f] > .025).any(1)]; u, q = np.unique(f, return_inverse=True); k.put(P[u], q.reshape(-1, 4), m, np.clip(g + .3 * perlin(P[u], .8, 5), 0, 1))
def altar_spot(x, y, m=0.0): return abs(abs(x) - 2.75) < .85 + m and abs(y + 2.5) < .75 + m   # here the game puts the sacrificial stones
def pick(P, c, r): return np.exp(-(((P - np.float32(c)) / np.float32(r)) ** 2).sum(1))

# ================================================================= the pieces
@piece
def portal_forest(k):
    """after the picture: a round door in a huge rough boulder, ivy and fern over it from above and right"""
    R = k.r; q = k.q
    ST = [((-.05, 1.35, 3.0), (3.1, 1.8, 4.6), 1), ((-1.75, 1.0, 5.1), (1.75, 1.45, 1.9), 2), ((.75, 1.15, 5.75), (2.1, 1.55, 1.7), 3), ((2.75, .65, 4.95), (1.45, 1.5, 2.15), 4), ((2.65, .75, 1.75), (1.3, 1.25, 2.2), 5), ((-2.85, -.05, 1.35), (1.1, 1.05, 2.0), 6), ((-2.55, 1.35, 3.5), (1.15, 1.3, 1.7), 7), ((3.0, .6, 3.25), (1.15, 1.15, 1.7), 8)]
    def field(P):
        D = np.stack([boulder(P, c, s, 40 + i * 3) for c, s, i in ST]); i = D.argmin(0); d = D.min(0); dr = door_sdf(P, 1.66); d = np.maximum(d, -dr); return np.maximum(d, np.minimum(-.13 - P[:, 1], .55 - dr)), i
    def detail(P, d, i):
        W = P + .22 * np.stack([perlin(P, 1.1, 3), perlin(P, 1.1, 5), perlin(P, 1.1, 8)], 1); d = d - .16 * fbm(P, .7, 2, 11) - .028 * fbm(P, 3.4, 4, 20, .6)
        d = d + .16 * (1 - step(0, .075, worley(W, (.5, .5, .3), 2))) + .05 * (1 - step(0, .05, worley(W, (1.2, 1.2, .7), 6))) * step(-.2, .2, perlin(P, .7, 31)); return d + .05 * np.abs(perlin(P, (3.5, 3.5, .6), 9)) * step(-.2, .3, perlin(P, .6, 14))
    c = Carved((-4.35, -1.35, -.25), (4.65, 3.35, 7.9), .05, field, detail, 40000)
    moss = lambda P, n: np.clip(.34 + .5 * step(1.6, 0, P[:, 2]) + .35 * perlin(P, .8, 40) + .35 * np.maximum(n[:, 2], 0) + .25 * pick(P, (-1.5, 0, 5.5), (2, 9, 2)), 0, 1); k.carved(c, 'Rock', (.42, .3, .5, .62, .38, .46, .24, .55), moss)
    frame(k, 'Stone', b=.5, wide=.55, rough=.017, chips=5, deep=.13, n=15, steps=(.36, .66), bev=.05); lining(k, 'Stone')
    for x0, w in ((-1.0, .95), (0, 1.05), (1.0, .95)): k.hewn((x0, -.05, -.03), (w, 1.15 + R.uniform(-.1, .1), .16), 'Floor', (R.uniform(-.8, .8), R.uniform(-.8, .8), R.uniform(-2, 2)), b=.4, rough=.02)
    neon(k)
    # stones at both sides and in front, as in the picture
    for i, (x, y, z, sx, sy, sz, sub, b) in enumerate(((3.5, -.75, .45, .9, .8, .95, 5, .75), (4.0, .4, .5, .7, .75, .95, 4, .2), (4.15, -1.0, .2, .45, .45, .5, 4, .5), (4.4, -2.3, .1, .65, .6, .5, 4, .3), (2.65, -1.05, .12, .42, .38, .35, 3, .7), (-2.6, -1.35, .1, .85, .55, .4, 5, .7), (-3.65, -.85, .15, .55, .5, .5, 4, .65), (-3.95, .1, .3, .6, .6, .8, 4, .6), (-3.95, -1.6, .1, .5, .45, .4, 4, .7), (-3.9, -2.4, .05, .4, .34, .25, 3, .8), (3.0, -1.5, .05, .3, .26, .22, 3, .7))): k.stone((x, y, z), (sx, sy, sz), 70 + i * 3, 'Rock', sub, (R.uniform(-8, 8), R.uniform(-8, 8), R.uniform(0, 360)), b=b, crack=.03, rough=.07, k=.08, n=20)
    for i, (x, y, w, d) in enumerate(((-.05, -1.25, 1.35, .5), (.55, -2.3, 1.0, .45), (-1.35, -2.0, .65, .4), (1.75, -1.8, .55, .36), (-.4, -3.2, .8, .42), (1.35, -3.1, .55, .35), (2.35, -2.85, .5, .33), (-2.0, -2.9, .55, .35), (-2.9, -2.65, .45, .3), (.35, -3.9, .5, .3), (-1.3, -3.75, .42, .28))): k.stone((x, y, .0), (w, d, .085), 110 + i * 3, 'Floor', 3 if w < .7 else 4, (R.uniform(-2, 2), R.uniform(-2, 2), R.uniform(-14, 14)), n=11, b=.5, rough=.1, crack=.05, k=.03)
    for i in range(130):
        a = R.uniform(-1.62, 1.62) - pi / 2; r = R.uniform(2.0, 4.6); x, y = cos(a) * r, sin(a) * r * .85 + .3; z = R.uniform(.035, .13) * (1.5 if abs(x) > 2 else 1); altar_spot(x, y) or k.stone((x, y, z * .2), (z * R.uniform(.9, 1.5), z, z * R.uniform(.55, .8)), 200 + i, R.choice(('Rock', 'Rock', 'Floor')), 1 if z < .1 else 2, (0, 0, R.uniform(0, 360)), b=.45)
    # roots over the shoulder and down both sides of the door
    def root(P, r, n=6, m='Bark'):
        P = np.float32(P); t = np.linspace(0, len(P) - 1, (len(P) - 1) * 5 + 1); i = np.minimum(t.astype(int), len(P) - 2); w = (t - i)[:, None]; Q = P[i] * (1 - w) + P[i + 1] * w; Q += .16 * np.stack([perlin(Q, 1.3, 60 + len(k.v) % 7), Q[:, 0] * 0, perlin(Q, 1.4, 70)], 1); r *= .6; Q = c.cling(Q, r * 1.0); k.vine(Q, r, m, n, R.uniform(.2, .6)); return Q
    for P, r in (([(-2.9, 0, 6.2), (-2.3, 0, 5.2), (-2.1, 0, 4.2), (-2.05, 0, 3.0)], .08), ([(-1.0, 0, 6.6), (-1.2, 0, 5.7), (-1.9, 0, 4.7), (-2.3, 0, 3.6)], .07), ([(.4, 0, 7.0), (.7, 0, 6.0), (1.5, 0, 5.1), (2.0, 0, 4.0), (2.1, 0, 2.4), (2.25, 0, .1)], .1), ([(1.6, 0, 6.6), (1.8, 0, 5.2), (2.3, 0, 3.8), (2.6, 0, 2.2), (2.9, 0, .4)], .065), ([(-.2, 0, 6.8), (-.4, 0, 5.9), (.4, 0, 5.3), (1.3, 0, 4.9)], .06), ([(-3.2, 0, 2.6), (-2.8, 0, 1.7), (-2.6, 0, .3)], .045)):
        Q = root(P, r)
        for j in range(3, len(Q) - 4, 4): d = R.uniform(-1, 1); a = Q[j]; root([a, a + np.float32((d * .5, 0, -.5)), a + np.float32((d * .75, 0, -1.2))], r * .38, 4)
    # ivy: thick at the top left and in a fall at the right of the door
    front = lambda P, n: step(.75, -.2, P[:, 1] - .12 * P[:, 2]) * (.35 + np.maximum(0, -n[:, 1]) + .7 * np.maximum(n[:, 2], 0)) * (door_sdf(P, 1.3) > .1); left = lambda P: 1.3 * pick(P, (-1.6, 0, 5.4), (1.5, 9, 1.35)); fall = lambda P: 1.25 * pick(P, (1.95, 0, 3.0), (.62, 9, 2.8)); top = lambda P: 1.2 * pick(P, (.1, 0, 5.7), (1.7, 9, .8)); mask = lambda P: left(P) + fall(P) + top(P) + .35 * pick(P, (-2.9, 0, 1.9), (.4, 9, .8)); clump = lambda P: step(-.25, .35, perlin(P, 1.5, 50))
    P, N = c.spread(9000, lambda P, n: front(P, n) * mask(P) * (.12 + clump(P)), 3); n = len(P); lift = q.random(n) ** 1.6 * .3 * mask(P).clip(0, 1); P = P + N * lift[:, None]; D = np.float32((0, 0, -1)) + N * q.uniform(-.1, .7, (n, 1)) + q.normal(0, .5, (n, 3)); big = q.random(n) < .22; g = np.clip(.18 + lift * 2.1 + q.normal(0, .13, n), 0, 1)
    k.leaves(P[big], D[big], N[big] + (0, 0, .4), q.uniform(.11, .18, big.sum()), 'Ivy', .52, True, b=.1 + lift[big], g=g[big]); k.leaves(P[~big], D[~big], N[~big] + (0, 0, .4), q.uniform(.06, .125, (~big).sum()), 'Ivy', .4, b=.1 + lift[~big], g=g[~big])
    # moss cushions, ferns that grow out of the wall
    P, N = c.spread(46, lambda P, n: front(P, n) * (left(P) + 1.5 * fall(P) + top(P) + .3 * pick(P, (2.6, 0, 6.6), (1, 9, .8))), 8)
    for p, n in zip(P, N): k.fern(p, n + (0, -.2, .55), R.uniform(.45, .9), R.randint(5, 7), pairs=9, sag=.85, lift=.8, wide=.24)
    # hanging vines over the arch
    for i in range(44):
        x = R.uniform(-2.0, 2.2); z = SPRING + math.sqrt(max(0, 2.05 ** 2 - x * x)) + R.uniform(-.1, .6); edge = abs(x) / 2; p = c.cling([(x, -.6, z)], .06)[0]; p[1] = min(p[1], -.4); k.strand(p, R.uniform(.35, .85) + 1.5 * max(0, edge - .62) * R.uniform(.4, 1.6), 'Ivy', .115, per=26)
    for i in range(20): t = R.uniform(.12, .95) * pi; r = R.uniform(1.62, 1.95); k.strand((cos(t) * r, R.uniform(-.42, -.36), SPRING + sin(t) * r), R.uniform(.25, .5), 'Ivy', .12, per=30)
    for i in range(26): x = R.uniform(1.45, 2.7); k.strand(c.cling([(x, -.6, R.uniform(1.6, 5.6))], .1)[0] + np.float32((0, -.08, 0)), R.uniform(.6, 1.6), 'Ivy', .12, per=24)
    for i in range(12): k.strand(c.cling([(R.uniform(-3.2, -1.7), -.6, R.uniform(3.4, 5.6))], .1)[0], R.uniform(.5, 1.3), 'Ivy', .115, per=22)
    # ground: ferns round the stones, grass and moss tufts
    for x, y, L in ((3.0, -1.35, .85), (4.0, -1.5, .8), (4.4, -.35, 1.0), (4.4, .9, 1.0), (4.0, -.5, .9), (3.2, .1, .8), (2.35, -.75, .8), (2.1, -.9, .6), (-1.95, -.75, .7), (-2.9, -1.35, .75), (-3.3, -1.2, .8), (-3.95, -1.05, .7), (-4.2, -.8, .9), (-4.2, .8, .9), (-3.75, -1.8, .7), (-1.75, -1.75, .5), (-4.0, -2.2, .7), (3.7, -1.7, .55), (-3.9, -2.9, .5), (4.3, -2.0, .6), (2.2, -1.5, .45), (-1.75, -1.5, .42)): k.fern((x, y, .02), (0, -.15, 1), L * 1.1, 11, pairs=13, sag=.62, lift=1.1, wide=.2)
    n = 2600; a = q.uniform(-1.7, 1.7, n) - pi / 2; r = q.uniform(1.6, 4.7, n); P = np.stack([np.cos(a) * r, np.sin(a) * r * .85 + .3, a * 0], 1); keep = perlin(P, .9, 77) + .12 * np.abs(P[:, 0]) > .2; P = P[keep]; n = len(P); k.leaves(P, q.normal(0, .5, (n, 3)) + (0, 0, 1), q.normal(0, 1, (n, 3)), q.uniform(.06, .17, n), 'Moss', .12, b=.5)
    e = k.extra('Embers')
    for x, y, r in ((-1.75, -2.3, .055), (-2.95, -1.25, .04), (1.9, -2.2, .04), (3.75, -3.05, .06), (-.9, -2.75, .025), (.9, -1.75, .022), (2.7, -1.9, .02), (-1.7, -3.4, .03)): e.ball((x, y, r + .1), r, 'Fire', 8, .15)

def box(P, c, h, r=.0): q = np.abs(P - np.float32(c)) - np.float32(h) + r; return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - r
def seg(P, a, b, r): a, b = np.float32(a), np.float32(b); u = b - a; t = np.clip((P - a) @ u / (u @ u), 0, 1); return np.linalg.norm(P - a - t[:, None] * u, axis=1) - r
def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * .25
def coral(k, at, d, L, r, depth, m, spread=.75, flat=None, g=None):
    """grows in forks; flat = direction it does not grow in (a fan)"""
    q = k.q; at = np.float32(at); d = unit(d); g = float(q.uniform(.1, .6)) if g is None else g; mid = at + d * L * .5 + q.normal(0, .06, 3) * L; end = at + d * L; k.tube([at.tolist(), mid.tolist(), end.tolist()], [r, r * .88, r * (.74 if depth > 0 else .5)], m, 5 if r > .05 else 4, min(1, g))
    if depth <= 0: return
    for _ in range(2 if q.random() < .62 or depth < 2 else 3):
        e = q.normal(0, spread, 3)
        if flat is not None: e -= np.float32(flat) * (e @ np.float32(flat)) * .92
        coral(k, end, d + e + (0, 0, .22), L * q.uniform(.68, .92), r * .72, depth - 1, m, spread, flat, g + .09)
def shell(k, at, R, turn=None, m='Shell', ribs=13, n=(130, 24), cup=.75, spread=1.4, g0=.45):
    """scallop: opens to the front (-Y), hinge at the bottom"""
    a = np.linspace(-spread, spread, n[0])[None]; v = np.linspace(.03, 1, n[1])[:, None]; rib = np.cos(a / spread * pi * ribs); r = R * v * (.84 + .16 * np.cos(a * 1.05)) * (1 + .03 * rib * v); saw = (v * 11) % 1; y = R * (.2 - cup * .36 * v ** 2.2 + .034 * v * rib - .006 * saw); F = np.stack([np.sin(a) * r, y + 0 * a, np.cos(a) * r], -1); B = F + np.float32((0, .035 * R + .01, 0)); g = np.clip(g0 + .3 * np.sin(v * 24) * v + .22 * rib * v + 0 * a + .55 * v - .35, 0, 1); M = np.float32(turn) if turn is not None else np.eye(3, dtype=np.float32); at = np.float32(at)
    grid(k, F @ M.T + at, m, g); grid(k, B @ M.T + at, m, g * .7, flip=True); grid(k, np.stack([F[-1], B[-1]]) @ M.T + at, m, .7)
    for s in (0, -1): grid(k, np.stack([F[:, s], B[:, s]], 1) @ M.T + at, m, .4, flip=s == 0)
def drum(k, c, h, r, m='Marble', turn=None, ragged=0.0, top=1.0, flutes=20, rows=6, seed=0, b=.25):
    """a piece of a fluted column; ragged = broken upper end"""
    n = flutes * 4; a = np.arange(n) * T / n; z = np.concatenate([[0, .02], np.linspace(.05, h - .05, rows - 2), [h - .02, h]]); fl = 1 - .075 * np.abs(np.sin(a * flutes / 2)) ** .7; t = z / h; rr = r * (1 + (top - 1) * t) * np.where((t <= 0) | (t >= 1), .955, 1); P = np.stack([np.cos(a)[None] * fl * rr[:, None], np.sin(a)[None] * fl * rr[:, None], z[:, None] + 0 * a], -1)
    chip = perlin(P.reshape(-1, 3) + seed, 3.2 / max(r, .3) * .5, seed).reshape(P.shape[:2]); P[..., :2] *= (1 - .09 * np.maximum(chip - .25, 0) * 2)[..., None]
    if ragged: lim = h - ragged * (.55 + .8 * perlin(np.stack([P[0, :, 0], P[0, :, 1], P[0, :, 0] * 0], 1), 1.9, seed + 4)); P[..., 2] = np.minimum(P[..., 2], lim[None])
    rings = [P[-1] * np.float32((f, f, 1)) + np.float32((0, 0, 1)) * (ragged * .4 * perlin(P[-1] * f + 3, 3, seed)[:, None] * (1 - f) if ragged else 0) for f in (.7, .35, .02)]; P = np.concatenate([(P[0] * np.float32((.02, .02, 1)))[None], P, np.stack(rings)]); M = np.float32(turn) if turn is not None else np.eye(3, dtype=np.float32); grid(k, P @ M.T + np.float32(c), m, k.r.uniform(.2, .9), b, wrap=True)
def spiral(k, c, r, turns, thick, m, side=1, y=-1, n=26, g=.6): c = V(c); k.tube([c + V((cos(t) * r * (1 - .86 * i / n) * side, 0, sin(t) * r * (1 - .86 * i / n))) for i in range(n + 1) for t in [turns * T * i / n + pi / 2]], [thick * (1 - .45 * i / n) for i in range(n + 1)], m, 6, g)
def barnacles(k, P, N, size=(.02, .055), m='Shell'):
    q = k.q
    for p, n in zip(P, N):
        r = q.uniform(*size); u = unit(np.cross(n, (.3, .2, .9))); w = np.cross(n, u); a = np.arange(6) * T / 6; ring = lambda f, h, z=0: p + (u * np.cos(a)[:, None] + w * np.sin(a)[:, None]) * (r * f * (1 + z * np.cos(a * 4))[:, None]) + n * h * r; grid(k, np.stack([ring(1, -.1, .12), ring(.62, .85, .1), ring(.45, .9), ring(.32, .35)]), m, np.repeat([.2, .8, .9, 0], 6), wrap=True)
def starfish(k, p, n, r, m='Coral'):
    u = unit(np.cross(n, (.3, .9, .2))); w = np.cross(n, u); a = np.arange(20) * T / 20 + k.r.uniform(0, 2); f = np.array([1, .52, .3, .52] * 5) * r; ring = lambda s, h: p + (u * np.cos(a)[:, None] + w * np.sin(a)[:, None]) * (f * s)[:, None] + n * h * r; grid(k, np.stack([ring(1, 0), ring(.8, .13), ring(.35, .24), ring(.02, .3)]), m, np.repeat([.3, .6, .8, 1], 20), wrap=True)
def ribbon(k, p, L, w, m='Kelp', way=(0, 0, 1), sway=.22, n=11):
    """a blade of kelp with a wavy edge"""
    q = k.q; t = np.linspace(0, 1, n); f = q.uniform(0, 9); a = q.uniform(0, T); d = np.float32((cos(a), sin(a), 0)); S = np.float32(p) + np.float32(way) * (t * L)[:, None] + d * (sway * np.sin(t * 5 + f) * t * L * .5)[:, None]; e = np.float32((-sin(a), cos(a), 0)) + d * .3; W = w * np.sin(pi * np.clip(t * .9 + .07, 0, 1)) ** .6; o = np.cross(e, way) * (np.sin(t * 17 + f) * w * .35)[:, None]; grid(k, np.stack([S - e * W[:, None] + o, S + 0 * o, S + e * W[:, None] - o], 1), m, np.clip(q.uniform(.1, .9) + .1 * np.sin(t * 9), 0, 1)[:, None].repeat(3, 1), (t * .8)[:, None].repeat(3, 1))
def chain(k, pts3, r, m='Bronze', link=.16):
    P = np.float32(pts3); L = np.linalg.norm(np.diff(P, axis=0), axis=1); s = np.concatenate([[0], np.cumsum(L)]); u = np.arange(link / 2, s[-1], link)
    for i, x in enumerate(u):
        j = min(np.searchsorted(s, x) - 1, len(P) - 2); d = (P[j + 1] - P[j]) / L[j]; p = P[j] + d * (x - s[j]); a = unit(np.cross(d, (.1, 1, .05) if i % 2 else (1, .1, .05))); t = np.arange(9) * T / 8; k.tube((p + d * (np.cos(t) * link * .68)[:, None] + a * (np.sin(t) * link * .36)[:, None]).tolist(), r, m, 5, .5)
def jar(k, c, s, m='Clay', turn=None, n=18): M = Euler([math.radians(a) for a in turn]).to_matrix() if turn else None; o = len(k.v); k.lathe([(0, 0), (.09 * s, 0), (.12 * s, .04 * s), (.26 * s, .32 * s), (.29 * s, .5 * s), (.22 * s, .72 * s), (.1 * s, .86 * s), (.09 * s, .98 * s), (.14 * s, 1.03 * s), (.13 * s, 1.06 * s), (.08 * s, 1.02 * s), (.07 * s, .8 * s)], (0, 0, 0), m, n, .5); [k.tube([(x * .1 * s, 0, .95 * s), (x * .25 * s, 0, .96 * s), (x * .27 * s, 0, .8 * s), (x * .22 * s, 0, .68 * s)], .022 * s, m, 5, .5) for x in (-1, 1)]; k.v[o:] = [(M @ V(p) if M else V(p)) + V(c) for p in k.v[o:]]

@piece
def portal_tide(k):
    """a temple the sea took and gave back: marble door under a giant shell, one column whole, one broken, all grown over with coral"""
    R = k.r; q = k.q; mb = dict(rough=.007, bev=.03, deep=.1, b=.25)
    frame(k, 'Marble', wide=.46, steps=(.5, .8), n=11, chips=4, y=(-.32, .6), **mb); lining(k, 'Marble', w=.36); neon(k)
    k.arch_ring((0, -.29, SPRING), [(.06, 0), (.06, .06), (.1, .09), (.15, .09), (.19, .055), (.23, .055), (.27, .1), (.36, .1), (.41, .0)], HALF, SPRING - .28, 'Marble', 36, .75)
    for s in (-1, 1): k.hewn((s * 1.55, -.2, .15), (.62, .62, .32), 'Marble', chips=5, **mb); k.hewn((s * 1.55, -.24, 3.28), (.6, .5, .16), 'Marble', chips=3, **mb)
    # the wall that is left of the house
    top = lambda x: (4.7 if x < 0 else 3.6) - .75 * max(0, abs(x) - 1.9) + .5 * _kit['noise'].noise(V((x * 1.7, 2, 5))); course(k, -3.7, 3.55, 0, 4.9, .45, .62, 'Marble', .52, (.55, 1.05), lambda z: 1.68 if z < SPRING else math.sqrt(max(.04, 1.68 ** 2 - (z - SPRING) ** 2)), top, chips=5, n=4, **mb)
    backing(k, 'Marble', [(3.2, 0), (3.2, 1.6), (2.5, 2.2), (1.98, 3.5), (1.5, 4.4), (.8, 4.9), (0, 5.05)], .25, .62, 1.7); k.hewn((0, -.3, 4.98), (.6, .62, .82), 'Marble', chips=2, taper=.18, **mb); shell(k, (0, .42, 4.72), 2.45, rotm((-7, 0, 0)), n=(105, 15))
    for s in (-1, 1): k.stone((s * .52, .38, 4.95), (.55, .22, .33), 5 + s, 'Shell', 3, (0, s * 18, 0), b=0, rough=.03); spiral(k, (s * .74, -.05, 5.12), .32, 1.9, .07, 'Marble', s)
    for i in range(9): k.ball((-.29 + .0725 * i, -.4 - .1 * sin(pi * i / 8) - .06, 5.12 - .16 * sin(pi * i / 8)), .034 + .02 * sin(pi * i / 8), 'Shell', 9, .95)
    # trident on the keystone
    k.tube([(0, -.68, 4.5), (0, -.68, 5.1), (0, -.66, 6.05)], .045, 'Bronze', 7, .8); [k.tube([(0, -.67, 5.52), (s * .16, -.67, 5.55), (s * .23, -.67, 5.7), (s * .22, -.67, 5.98)], .037, 'Bronze', 6, .8) for s in (-1, 1)]; [k.tube([(x, -.67, z), (x, -.67, z + .05), (x, -.67, z + .2)], [.03, .085, .004], 'Bronze', 5, .9) for x, z in ((0, 6.03), (-.22, 5.95), (.22, 5.95))]; k.torus((0, -.68, 5.5), .06, .022, 'Bronze', 12, 6)
    # columns
    def base(x, y): k.hewn((x, y, .16), (1.28, 1.28, .36), 'Marble', chips=6, **mb); k.lathe([(.56, .34), (.6, .39), (.6, .45), (.5, .5), (.48, .55), (.54, .6), (.54, .65), (.44, .7)], (x, y, 0), 'Marble', 40, .7, .3)
    def capital(c, M=np.eye(3)): o = len(k.v); k.lathe([(.37, 0), (.41, .04), (.38, .08), (.5, .2), (.46, .24)], (0, 0, 0), 'Marble', 32, .6); [spiral(k, (s * .47, y, .12), .22, 2.2, .05, 'Marble', s) for s in (-1, 1) for y in (-.4, .4)]; [k.tube([(s * .47, -.42, .12), (s * .47, .42, .12)], .15, 'Marble', 12, .5) for s in (-1, 1)]; k.hewn((0, 0, .36), (1.16, 1.0, .15), 'Marble', chips=4, **mb); M = np.float32(M); k.v[o:] = [M @ np.float32(p) + np.float32(c) for p in k.v[o:]]
    X = 3.0; Y = -.62; base(-X, Y); base(X, Y); z = .7
    for i in range(5): drum(k, (-X + R.uniform(-.02, .02), Y + R.uniform(-.02, .02), z), .84, .44 - .014 * i, top=.968, seed=i); z += .845
    capital((-X, Y, z)); z += .44; ze = z
    drum(k, (X, Y, .7), .84, .44, top=.968, seed=11); drum(k, (X + .03, Y, 1.545), 1.15, .425, top=.95, ragged=.75, seed=13, rows=9)
    # the piece of roof beam on the whole column, with the running wave
    for x, w in ((-3.55, 1.0), (-2.62, .84)): k.hewn((x, Y, ze + .2), (w, .9, .4), 'Marble', chips=5, **mb)
    for x, w in ((-3.62, .86), (-2.8, .74), (-2.2, .4)): k.hewn((x, Y + .04, ze + .62), (w, .82, .42), 'Marble', chips=5, **mb)
    for x, w in ((-3.68, .95), (-2.78, .82)): k.hewn((x, Y - .05, ze + .93), (w, 1.12, .19), 'Marble', chips=6, **mb)
    for i in range(6): c = (-3.93 + .34 * i, Y - .385, ze + .63); spiral(k, c, .13, 1.6, .026, 'Marble', 1, n=16, g=.9); k.tube([(c[0] - .17, c[1], ze + .5), (c[0] - .06, c[1], ze + .53), (c[0] + .03, c[1], ze + .75)], .02, 'Marble', 5, .9)
    # fallen: a drum, a capital, blocks
    M = Euler((pi / 2, 0, .55)).to_matrix(); drum(k, (4.35, -3.0, .4), .95, .43, turn=M, seed=21, ragged=.3); capital((4.4, -1.45, .3), Euler((2.2, .3, .4)).to_matrix())
    for x, y, z, w, a in ((-4.05, -2.7, .12, .6, 20), (-4.5, -1.5, .16, .65, -35), (2.1, -1.7, .1, .45, 50), (4.0, .6, .2, .75, 15), (-4.2, .5, .25, .8, 70), (1.6, -3.5, .08, .4, 5), (-1.6, -3.2, .06, .38, 63)): k.hewn((x, y, z), (w, w * .7, w * .55), 'Marble', (R.uniform(-16, 16), R.uniform(-16, 16), a), chips=6, **mb)
    y = -.1   # worn floor of the house
    while y > -3.5:
        x = -2.1 + .5 * (int(y * 10) % 2)
        while x < 2.0:
            w = R.uniform(.65, 1.0)
            if abs(x + w / 2) < 2.1 + .5 * y * .5 + .6 * R.random(): k.hewn((x + w / 2, y - .1, -.03 + R.uniform(-.015, .01)), (w - .02, .74, .16), 'Marble', (R.uniform(-1.2, 1.2), R.uniform(-1.2, 1.2), R.uniform(-1.5, 1.5)), n=4, chips=4, **mb)
            x += w
        y -= .76
    drift(k, lambda P: (.3 * pick(P, (-3.6, -.9, 0), (1.3, 1.3, 9)) + .3 * pick(P, (3.7, -1.2, 0), (1.4, 1.5, 9)) + .16 * pick(P, (-2.0, -2.9, 0), (1.3, .7, 9)) + .2 * pick(P, (0, 1.6, 0), (4.0, .8, 9)) - .06 + .045 * perlin(P, .8, 3)), lambda P: .012 * np.sin(P[:, 1] * 24 + 3 * perlin(P, .7, 8)) * (np.abs(P[:, 0]) > 1.2), (-5.0, 5.05), (-4.0, 2.6), d=.11)
    # anchor and chain
    A = Euler((math.radians(-14), math.radians(24), math.radians(-12))).to_matrix(); at = V((2.05, -1.15, .22)); W = lambda x, y, z: at + A @ V((x, y, z)); k.tube([W(0, 0, 0), W(0, 0, 1.0), W(0, 0, 2.05)], [.085, .06, .055], 'Bronze', 8, .35); k.tube([W(cos(t) * .78, 0, .62 + sin(t) * .72) for t in np.linspace(pi * 1.12, pi * 1.88, 13)], [.03 + .055 * sin(pi * i / 12) for i in range(13)], 'Bronze', 8, .4)
    for s in (-1, 1): p = [W(s * .72, 0, .38), W(s * .92, 0, .58), W(s * .52, -.17, .6), W(s * .52, .17, .6), W(s * .66, 0, .75)]; k.put([tuple(v) for v in p], [(1, 2, 0), (1, 0, 3), (1, 4, 2), (1, 3, 4), (4, 3, 2), (0, 2, 3)][:4] + [(4, 3, 2), (0, 2, 3)], 'Bronze', .7, 0, False)
    k.tube([W(0, -.62, 1.78), W(0, .62, 1.78)], [.05, .05], 'Bronze', 7, .5); [k.ball(W(0, s * .64, 1.78), .085, 'Bronze', 9, .6) for s in (-1, 1)]; k.tube([W(cos(t) * .15, 0, 2.18 + sin(t) * .15) for t in np.arange(13) * T / 12], .032, 'Bronze', 6, .5); e = W(0, 0, 2.3); t = np.linspace(0, 1, 18); chain(k, np.stack([e.x + 1.1 * t, e.y - .3 * t, e.z + (.55 * t - 1.5 * t * (1 - t))], 1), .02); chain(k, [(3.2, -1.4, 2.4), (3.45, -1.25, 1.5), (3.6, -1.45, .5), (3.2, -1.7, .1), (2.4, -1.62, .06), (1.75, -1.9, .06), (1.6, -2.5, .06)], .02)
    jar(k, (-2.0, -1.35, .0), .85, turn=(8, -14, 30)); jar(k, (-2.7, -1.45, .22), .9, turn=(82, 0, 35)); jar(k, (3.85, -2.05, .16), .7, turn=(75, 20, -60))
    # what lives on it
    for at, d, L, r, n, m in (((-4.05, -.2, .0), (-.35, -.1, 1), .7, .1, 5, 'Coral'), ((3.75, -.15, .0), (.35, -.1, 1), .68, .095, 5, 'Coral'), ((-1.95, .55, 4.55), (-.5, -.3, .8), .3, .05, 5, 'Coral'), ((3.0, -.55, 2.2), (.1, -.1, 1), .36, .06, 5, 'CoralB'), ((-2.2, -.95, 0), (-.1, -.4, 1), .24, .045, 5, 'CoralB'), ((2.45, .1, 3.0), (.3, -.5, .7), .24, .04, 5, 'CoralB'), ((-3.75, Y, ze + 1.0), (-.3, -.1, .9), .24, .04, 4, 'CoralB')): coral(k, at, d, L, r, n, m)
    for at, L in (((-3.6, -1.35, .1), .3), ((3.55, -.95, 2.0), .22), ((2.35, -.15, 2.6), .24)): coral(k, at, (0, -.25, 1), L * 1.3, .036, 4, 'CoralB' if L > .25 else 'Coral', .62, (.2, .97, 0))
    for x, y, z, r, i in ((-3.95, -1.85, .15, .4, 1), (4.45, -.75, .15, .46, 2), (1.75, -3.1, .05, .22, 3), (-1.85, -.95, .06, .22, 4)): D, F = ico(4); w = perlin(D + .35 * np.stack([perlin(D, 2.4, i), perlin(D, 2.4, i + 1), perlin(D, 2.4, i + 2)], 1), 4.6, i); h = step(0, .16, np.abs(w)); k.put(D * (r * (.93 + .08 * h))[:, None] * np.float32((1, 1, .8)) + np.float32((x, y, z)), F, ('Coral', 'CoralB')[i % 2], .15 + .75 * h)
    for x, y, z, s in ((-3.95, -1.2, .1, 1.0), (4.55, -1.5, .1, .8), (1.95, -.75, .02, .6), (-1.72, .1, 4.2, .55)):   # tube sponges
        for i in range(8): a = i * 2.4; h = s * R.uniform(.35, .95); w = s * R.uniform(.07, .11); c = (x + cos(a) * .16 * s * (i % 4) / 1.5, y + sin(a) * .16 * s * (i % 4) / 1.5, z); k.lathe([(w * .7, 0), (w, h * .5), (w * 1.12, h * .93), (w * 1.05, h), (w * .75, h * .97), (w * .6, h * .6), (0, h * .55)], c, 'CoralB' if s > .7 else 'Straw', 11, R.uniform(.3, .9), wob=lambda a, z, i=i: 1 + .07 * sin(a * 3 + z * 9 + i))
    hard = lambda P, N, m: np.isin(m, ('Marble', 'Bronze', 'Clay')) * (P[:, 1] < .3) * (door_sdf(P, 1.38) > 0) * step(-.2, .35, perlin(P, 1.3, 21)) * (.15 + step(3.4, .1, P[:, 2])) * (N[:, 2] < .85); P, N = over(k, 245, hard, 3); barnacles(k, P, N); P, N = over(k, 60, hard, 5); barnacles(k, P, N, (.05, .09)); P, N = over(k, 14, lambda P, N, m: (m == 'Marble') * (N[:, 1] < -.5) * (P[:, 2] < 4) * (door_sdf(P, 1.4) > 0) * (P[:, 1] < 0), 9); [starfish(k, p + n * .01, n, R.uniform(.11, .2), R.choice(('Coral', 'CoralB', 'Straw'))) for p, n in zip(P, N)]
    for x, y, r in ((.9, -2.7, .11), (-.7, -2.2, .16), (2.75, -1.9, .1)): starfish(k, np.float32((x, y, .07)), np.float32((0, 0, 1)), r)
    for x, y in [a for a in ((R.choice((-1, 1)) * R.uniform(1.6, 4.4), R.uniform(-3.4, -1.2)) for _ in range(28)) if not altar_spot(*a)][:16]: shell(k, (x, y, .06 + .1 * R.random()), R.uniform(.09, .17), rotm((R.uniform(50, 110), 0, R.uniform(0, 360))), n=(28, 5), ribs=9, g0=R.uniform(.2, .8))
    for x, y in ((-3.9, .3), (-4.3, -.5), (4.2, .2), (4.6, -.6), (-2.5, -.1), (3.9, -.4)): [ribbon(k, (x + R.uniform(-.25, .25), y + R.uniform(-.2, .2), 0), R.uniform(1.0, 2.7), R.uniform(.05, .1)) for _ in range(8)]
    P, N = over(k, 46, lambda P, N, m: np.isin(m, ('Marble', 'Shell')) * (P[:, 1] < .2) * (P[:, 2] > 3.4) * (N[:, 1] < .1) * (door_sdf(P, 1.42) > 0) * (np.abs(P[:, 0]) > .6), 12); [ribbon(k, p + n * .03, R.uniform(.5, 1.5) * (.5 + .16 * p[2]), R.uniform(.03, .065), way=(0, -.12, -1), sway=.12, n=8) for p, n in zip(P, N)]
    P, N = over(k, 1500, lambda P, N, m: (m == 'Marble') * step(.0, .4, perlin(P, 1.1, 33)) * (N[:, 2] > .3) * (P[:, 2] > .2), 14); n = len(P); k.leaves(P, N + q.normal(0, .6, (n, 3)), q.normal(0, 1, (n, 3)), q.uniform(.05, .13, n), 'Kelp', .22, b=.3)

def feather(k, p, d, L, w, m='Gold', y=0.0, g=.5):
    """a flat beaten feather on a wall that looks to -Y"""
    p = np.float32(p); d = unit(np.float32((d[0], 0, d[1]))); s = np.float32((-d[2], 0, d[0])); t = np.array([0, .25, .6, .85, 1]); W = w * np.array([.55, .9, 1, .8, .15]); o = np.float32((0, -1, 0)); S = np.stack([p + d * L * u + o * y for u in t]); grid(k, np.stack([S - s * W[:, None] / 2, S - s * W[:, None] * .4 + o * .03, S - s * .008 + o * .036, S + o * .052, S + s * .008 + o * .036, S + s * W[:, None] * .4 + o * .03, S + s * W[:, None] / 2], 1), m, g)
def glyph(k, c, s, i, turn=None, m='Sandstone', g=.15):
    """a sign on a wall: s = height; turn = how the wall stands"""
    o = len(k.v); a = dict(m=m, chips=0, bev=.012, rough=.003, n=3, g=g); y = -.01; i %= 9; Tb = lambda P, r=.05: k.tube([(x * s, y, z * s) for x, z in P], r * s, m, 5, g)
    if i == 0: k.torus((0, y, 0), .3 * s, .06 * s, m, 16, 5, g); k.ball((0, y, 0), .12 * s, m, 8, g)
    if i == 1: Tb([(-.45, .1), (-.25, -.1), (-.05, .1), (.15, -.1), (.35, .1), (.45, 0)]); Tb([(-.45, -.15), (-.25, -.35), (-.05, -.15), (.15, -.35), (.35, -.15), (.45, -.25)])
    if i == 2: k.torus((0, y, .25 * s), .15 * s, .05 * s, m, 12, 5, g); Tb([(0, .1), (0, -.45)], .06); Tb([(-.25, .02), (.25, .02)], .06)
    if i == 3: Tb([(-.42, 0), (-.15, .2), (.15, .2), (.42, 0), (.15, -.14), (-.15, -.14), (-.42, 0)]); k.ball((0, y, .03 * s), .1 * s, m, 8, g); Tb([(.05, -.14), (.0, -.4), (.15, -.45)])
    if i == 4: [k.hewn((x * s, y, 0), (.12 * s, .05, .7 * s), **a) for x in (-.28, 0, .28)]
    if i == 5: Tb([(.35, -.45), (.05, -.3), (-.1, 0), (-.05, .3), (-.25, .42), (-.42, .32)], .075); Tb([(.0, -.05), (.3, -.15), (.42, -.4)], .07); Tb([(-.02, -.35), (-.05, -.48)], .03)
    if i == 6: Tb([(-.4, -.3), (0, .4), (.4, -.3), (-.4, -.3)])
    if i == 7: Tb([(0, -.45), (0, .1)], .05); [Tb([(0, .0), (x * .5, .25), (x, .42)], .045) for x in (-.35, -.12, .12, .35)]
    if i == 8: Tb([(-.4, -.2), (-.4, .05), (-.2, .3), (.2, .3), (.4, .05), (.4, -.2)]); k.hewn((0, y, -.3 * s), (.9 * s, .05, .1 * s), **a)
    M = turn if turn is not None else Euler((0, 0, 0)).to_matrix(); k.v[o:] = [M @ V(p) + V(c) for p in k.v[o:]]

@piece
def portal_sun(k):
    """desert gate: leaning sandstone walls, gold sun on the roof, winged beetle over the door, obelisks, sand up to the knees"""
    R = k.r; q = k.q; sa = dict(rough=.02, bev=.045, b=0)
    frame(k, 'Sandstone', wide=.44, steps=(.45, .7), n=13, chips=4, deep=.1, y=(-.4, .55), rough=.014, bev=.035); lining(k, 'Sandstone', w=.4); neon(k)
    H = 5.6; open_ = lambda z: 1.74 if z < SPRING else math.sqrt(max(0, 1.74 ** 2 - (z - SPRING) ** 2)); lean = lambda z: .145 * z; course(k, -3.75, 3.75, 0, H, .35, 1.15, 'Sandstone', .56, (.7, 1.35), open_, None, lean, chips=5, deep=.14, **sa); k.hewn((0, .55, 5.3), (4.4, .8, .5), 'Sandstone', chips=0, n=3, g=.2); backing(k, 'Sandstone', [(3.62, 0), (3.2, 3.0), (2.85, H - .1), (0, H - .1)], .0, .8)
    for s in (-1, 1):   # foot stones, corner roll
        k.hewn((s * 2.85, .2, .2), (2.1, 1.7, .5), 'Sandstone', chips=6, deep=.2, **sa); k.tube([(s * (3.72 - lean(z)), -.26, z) for z in np.linspace(.4, H, 9)], .085, 'Sandstone', 9, .75)
    # hollow cornice: every leaf cut, some with gold
    k.tube([(-2.95, -.28, H + .06), (0, -.29, H + .06), (2.95, -.28, H + .06)], .1, 'Sandstone', 10, .8); n = 27
    for i in range(n):
        x = -2.98 + 5.96 * (i + .5) / n
        if i in (3, 22, 23): continue
        def flare(p, h=.31): t = np.clip(p[:, 2] / h * .5 + .5, 0, 1); p[:, 1] -= .34 * t ** 2.2 * (p[:, 1] < 0); p[:, 0] *= 1; return p
        k.hewn((x + (x / 2.98) * .1, .25, H + .44), (5.96 / n - .008, 1.0, .62), 'Sandstone', chips=1 if i % 5 else 4, deep=.09, rough=.006, bev=.02, n=5, bend=flare, g=(.35, .8)[i % 2]); i % 3 or feather(k, (x + (x / 2.98) * .1, -.3, H + .2), (0, 1), .44, .1, y=.07, g=.6)
    k.hewn((0, .4, H + .42), (5.8, .8, .6), 'Sandstone', chips=0, n=3, g=.25); course(k, -3.2, 3.2, H + .75, H + .97, .1, 1.5, 'Sandstone', .22, (.6, 1.3), None, lambda x: 9 if not 1.6 < x < 2.5 else 0, chips=6, deep=.13, **sa); course(k, -1.5, 1.5, H + .97, H + 1.32, .2, 1.0, 'Sandstone', .35, (.5, .9), None, None, chips=4, deep=.12, **sa)
    for s in (-1, 1): k.tube([(s * .55, .1, H + 1.2), (s * 1.12, .1, H + 1.45), (s * 1.42, .1, H + 1.95), (s * 1.38, .1, H + 2.5), (s * 1.2, .1, H + 2.85)], [.24, .22, .17, .1, .02], 'Sandstone', 10, .6)
    # the sun: beaten gold, two of the rays are gone
    C = np.float32((0, .02, H + 2.02)); n = 96; a = np.arange(n) * T / n; r = np.array([.0, .12, .2, .23, .27, .3, .48, .5, .53, .57, .6, .74, .77, .8, .86, .9, .94, .95]); h = np.array([.26, .25, .2, .13, .13, .2, .17, .2, .22, .2, .14, .12, .16, .18, .18, .15, .05, -.02]); X = np.cos(a)[None] * r[:, None]; Z = np.sin(a)[None] * r[:, None]; ham = .02 * perlin(np.stack([X, Z, X * 0], -1).reshape(-1, 3), 9, 4).reshape(X.shape); ray = .035 * np.maximum(0, np.cos(a * 24))[None] * ((r > .3) & (r < .48))[:, None] + .03 * np.maximum(0, np.cos(a * 32))[None] * ((r > .6) & (r < .77))[:, None]; hh = h[:, None] + ham + ray
    for s in (-1, 1): grid(k, C + np.stack([X, s * hh, Z], -1), 'Gold', np.clip(.45 + 3 * (ham + ray), 0, 1), wrap=True, flip=s > 0)
    for i in range(20):
        t = T * (i + .5) / 20 + pi / 2
        if i in (4, 13): continue
        L = (.72, .42)[i % 2]; d = np.float32((cos(t), 0, sin(t))); s = np.float32((-sin(t), 0, cos(t))); u = np.linspace(0, 1, 8); bent = .28 if i == 7 else 0; S = C + d * (.9 + L * u)[:, None] + s * ((.05 if i % 2 else .0) * np.sin(u * 7))[:, None] + np.float32((0, -1, 0)) * (bent * u ** 2)[:, None]; W = (.125 * (1 - u) ** .8 + .006)[:, None]; e = np.float32((0, 1, 0)); grid(k, np.stack([S - s * W, S - e * W * .5, S + s * W, S + e * W * .5], 1), 'Gold', .6, wrap=True, flip=True)
    k.torus(tuple(C + np.float32((0, -.1, 0))), .965, .05, 'Gold', 64, 8, .8)
    # beetle with wings over the door
    c = V((0, -.5, 5.2)); k.ball(c, .2, 'Turquoise', 16, .5, squash=(.85, .5, 1.15)); k.ball(c + V((0, -.02, .26)), .13, 'Gold', 12, .5, squash=(1.1, .6, .8)); k.tube([c + V((0, -.11, .18)), c + V((0, -.115, 0)), c + V((0, -.07, -.22))], .012, 'Gold', 5, .8); k.torus(c + V((0, 0, .52)), .15, .035, 'Gold', 24, 7); k.ball(c + V((0, 0, .52)), .13, 'Gold', 12, .7, squash=(1, .4, 1))
    for s in (-1, 1):
        [k.tube([c + V((s * .12, -.04, z)), c + V((s * .26, -.05, z + dz)), c + V((s * .2, -.05, z + dz * 2.4))], [.025, .02, .012], 'Gold', 5, .5) for z, dz in ((.15, .1), (0, -.06), (-.12, -.1))]
        for tier, (cnt, L, w, y0) in enumerate(((13, .62, .15, .0), (11, .42, .14, .035), (9, .24, .13, .07))):
            for i in range(cnt):
                t = i / (cnt - 1); x = .2 + 2.0 * t * (1 - .12 * tier); z = 5.42 + .16 * sin(t * pi) - .2 * t * t; f = -1.35 + 1.15 * t ** 1.3
                if s > 0 and tier == 0 and i in (8, 9): continue
                feather(k, (s * x, -.27, z), (s * cos(f), sin(f)), L * (1 + .45 * t), w, y=y0, g=(.35, .65, .9)[tier])
        k.tube([(s * (.16 + 2.0 * t), -.36, 5.45 + .16 * sin(t * pi) - .2 * t * t) for t in np.linspace(0, 1, 12)], [.05 - .025 * i / 11 for i in range(12)], 'Gold', 7, .85)
        # signs in the wall, inlay on the door stones
        for j in range(6): z = 4.25 - .62 * j; [glyph(k, (s * x, -.24, z), .4, R.randrange(9), g=R.uniform(.05, .3)) for x in ((2.22, 2.72) if z > 1.5 else (2.2, 2.7, 3.2)) if x < 3.45 - lean(z)]
        k.block((s * 1.86, -.27, 2.4), (.045, .06, 4.1), 'Gold', g=.4)
        for j in range(8): k.hewn((s * 1.52, -.41, .3 + .42 * j), (.15, .05, .15), ('Turquoise', 'Gold')[j % 2], (0, 45, 0), chips=1, deep=.03, bev=.015, rough=.003, n=3)
    for i in range(13): t = pi * (i + .5) / 13; k.hewn((cos(t) * 1.52, -.41, SPRING + sin(t) * 1.52), (.15, .05, .15), ('Turquoise', 'Gold')[i % 2], (0, 45 - math.degrees(t), 0), chips=1, deep=.03, bev=.015, rough=.003, n=3)
    # obelisks: one stands and leans, one is broken and its head lies in the sand
    def shaft(c, h, w0, w1, M, seg, cap, broken=0):
        z = 0; M = np.float32(M); c = np.float32(c)
        for i, f in enumerate(seg):
            l = h * f; wa = w0 + (w1 - w0) * z / h; wb = w0 + (w1 - w0) * (z + l) / h; o = len(k.v); last = broken and i == len(seg) - 1
            def slim(p, wa=wa, wb=wb, l=l, last=last):
                t = p[:, 2] / l + .5; p[:, :2] *= (1 + (wb / wa - 1) * t)[:, None]
                if last: lim = l * .5 - broken * (.5 + .9 * p[:, 0] / wa + .5 * perlin(p * np.float32((1, 1, 0)), 3.1, 3)); p[:, 2] = np.minimum(p[:, 2], np.maximum(lim, -l * .4))
                return p
            k.hewn((0, 0, z + l / 2), (wa, wa, l - .02), 'Sandstone', chips=6, deep=.14, bend=slim, **dict(sa, n=9 if last else 6)); z += l; k.v[o:] = [M @ np.float32(p) + c for p in k.v[o:]]
        n = int((z - broken - .5) / .56); A = np.float32(Euler((0, 0, 0)).to_matrix())
        for j in range(n):
            zz = .55 + .56 * j; w = w0 + (w1 - w0) * zz / h
            for f in range(4): F = Euler((0, 0, f * pi / 2)).to_matrix(); p = F @ V((0, -w / 2 + .0, zz)); f in (0, 1, 3) and glyph(k, tuple(M @ np.float32(p) + c), .4, R.randrange(9), Matrix(M.tolist()) @ F, g=.1)
        if cap: o = len(k.v); w = w1 / 2 * 1.02; k.put(np.float32([(-w, -w, z), (w, -w, z), (w, w, z), (-w, w, z), (0, 0, z + w * 2.4)]), [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'Gold', .6, 0, False); k.block((0, 0, z), (w * 2.1, w * 2.1, .07), 'Gold', g=.4); k.v[o:] = [M @ np.float32(p) + c for p in k.v[o:]]
    shaft((4.35, -.55, .15), 5.4, .92, .62, Euler((.035, .055, .12)).to_matrix(), (.3, .37, .33), True); k.hewn((4.35, -.55, .1), (1.5, 1.5, .42), 'Sandstone', (2, 3, 7), chips=6, deep=.2, **sa)
    shaft((-4.35, -.6, .15), 5.4, .92, .62, Euler((.02, -.05, -.1)).to_matrix(), (.3, .28), False, .75); k.hewn((-4.35, -.6, .1), (1.5, 1.5, .42), 'Sandstone', (-2, 2, -6), chips=6, deep=.2, **sa); shaft((-1.55, -3.75, .24), 2.2, .72, .6, Euler((0, math.radians(-83), math.radians(2))).to_matrix(), (1,), True)
    for i in range(14): x = R.choice((-1, 1)) * R.uniform(1.9, 4.6); w = R.uniform(.22, .55); y = R.uniform(-3.1, -1.0); altar_spot(x, y, .2) or k.hewn((x, y, w * .2), (w, w * .8, w * .65), 'Sandstone', (R.uniform(-30, 30), R.uniform(-30, 30), R.uniform(0, 180)), chips=6, deep=.12, n=4, **sa)
    y = -.15
    while y > -3.4:
        x = -1.75 + R.uniform(-.2, .2)
        while x < 1.5: w = R.uniform(.6, 1.0); R.random() < .88 and k.hewn((x + w / 2, y - .1, -.03 + R.uniform(-.015, .012)), (w - .02, .66, .16), 'Sandstone', (R.uniform(-1.4, 1.4), R.uniform(-1.4, 1.4), R.uniform(-2, 2)), n=4, chips=4, deep=.1, **sa); x += w
        y -= .68
    path = lambda P: step(1.25, 2.2, np.abs(P[:, 0] + .15 * P[:, 1])); drift(k, lambda P: ((1.15 * pick(P, (-3.3, -.5, 0), (1.15, .85, 9)) + .55 * pick(P, (-4.5, -1.2, 0), (1.2, 1.2, 9)) + .75 * pick(P, (3.2, -.55, 0), (1.1, .8, 9)) + .6 * pick(P, (4.6, .2, 0), (1.2, 1.4, 9)) + .3 * pick(P, (-2.6, -2.7, 0), (1.6, .9, 9)) + .28 * pick(P, (3.3, -2.5, 0), (1.5, .8, 9))) * path(P) + .35 * pick(P, (0, 1.75, 0), (4.2, .7, 9)) - .09 + .05 * perlin(P, .7, 6)), lambda P: .016 * np.sin(P[:, 1] * 20 + P[:, 0] * 5 + 3.5 * perlin(P, .55, 8)) * path(P), (-5.6, 5.65), (-3.9, 2.7), d=.115)
    for i in range(120): x = R.uniform(-4.8, 4.8); y = R.uniform(-3.6, -.6); z = R.uniform(.03, .1); k.stone((x, y, .02 + (.1 if abs(x) > 2 else 0)), (z * 1.3, z, z * .7), 300 + i, 'Sandstone', 1 if z < .07 else 2, (0, 0, R.uniform(0, 360)), b=0)
    jar(k, (2.05, -1.35, .0), .95, turn=(4, 6, 10), n=24); jar(k, (2.6, -1.65, .1), .7, turn=(70, 15, 40), n=24); jar(k, (-2.15, -1.3, .05), .75, 'Turquoise', (-8, -10, 0), 24)
    for x, y, L in ((3.75, -1.7, .6), (-3.75, -1.75, .55), (4.9, -1.5, .65), (-5.0, -.9, .6), (1.75, -1.8, .4), (-3.9, -2.4, .5), (1.75, -3.3, .45)): n = 60; P = np.zeros((n, 3)) + (x, y, .02) + q.normal(0, .07, (n, 3)) * (1, 1, 0); D = q.normal(0, .5, (n, 3)) + (0, 0, 1.1); k.leaves(P, D, q.normal(0, 1, (n, 3)), L * q.uniform(.5, 1.2, n), 'Straw', .035, b=.5, fold=.05)

def crystal(k, p, d, L, r, m='Crystal', base=.25, g=None):
    """six sides, pointed at both ends; every face has its own shade"""
    q = k.q; d = unit(d); u = unit(np.cross(d, (.3, .5, .2))); w = np.cross(d, u); a = np.arange(6) * T / 6 + q.normal(0, .12, 6); rr = r * q.uniform(.8, 1.15, 6); p = np.float32(p); R = lambda f, h: p + (u * np.cos(a)[:, None] + w * np.sin(a)[:, None]) * (rr * f)[:, None] + d * h * L; lo, hi = R(.86, base), R(1, .62) + d * (q.uniform(-.09, .09, 6) * L)[:, None]; tip = p + d * L + u * r * q.uniform(-.3, .3); bot = p; vs, gs, fs = [], [], []; g0 = q.uniform(.25, .65) if g is None else g
    for i in range(6):
        j = (i + 1) % 6
        for poly, e in (((lo[i], lo[j], hi[j], hi[i]), 0), ((hi[i], hi[j], tip, tip), .22), ((lo[j], lo[i], bot, bot), -.2)): o = len(vs); vs += list(poly); gs += [np.clip(g0 + e + q.uniform(-.22, .22), 0, 1)] * 4; fs += [(o, o + 1, o + 2)] + ([(o, o + 2, o + 3)] if e == 0 else [])
    k.put(np.array(vs), np.array(fs), m, np.array(gs), 0.0, False)
def pipe(k, x, y, z0, z1, r, turn=0.0, m='Basalt', g=None):
    """a six sided basalt pillar with joints and a worn head"""
    q = k.q; a = np.arange(6) * T / 6 + turn; a = np.stack([a - .09, a + .09], 1).ravel(); f = 1 + np.repeat(q.normal(0, .045, 6), 2); z = [z0]; 
    while z[-1] < z1 - .75: z.append(z[-1] + q.uniform(.42, .85))
    z.append(z1); rows = []; off = np.zeros(2); push = q.normal(0, .012, (len(z), 2))
    for i in range(len(z) - 1): o = push[i]; rows += [(z[i] + .012, .965, o), (z[i] + .05, 1, o), (z[i + 1] - .05, 1, o), (z[i + 1] - .012, .965, o)]
    rows += [(z1 + q.uniform(.0, .02), .6, push[-2]), (z1 + q.uniform(.0, .035), .02, push[-2])]; S = np.stack([np.stack([x + o[0] + np.cos(a) * r * f * s, y + o[1] + np.sin(a) * r * f * s, h + 0 * a], 1) for h, s, o in rows]); S[-3:-1, :, 2] += .016 * (np.cos(a - q.uniform(0, 6)) * q.uniform(0, 1.3))[None]; grid(k, S, m, float(q.uniform(0, 1)) if g is None else g, .1, wrap=True)
def moon(k, c, r, phase, m='Silver', y=0.0):
    """a small flat moon; phase -1..1 = how much is eaten from one side"""
    n = 18; t = np.linspace(-pi / 2, pi / 2, n); L = np.stack([-np.cos(t) * (r if phase >= 0 else -r * (1 + 2 * phase) if phase < 0 else r), np.sin(t) * r], 1); Rr = np.stack([np.cos(t) * (r if phase <= 0 else r * (1 - 2 * phase)), np.sin(t) * r], 1); c = np.float32(c); F = lambda P, d: c + np.stack([P[:, 0], P[:, 0] * 0 - d, P[:, 1]], 1); grid(k, np.stack([F(L, 0), F(L * .93 + Rr * .07, .03), F(L * .5 + Rr * .5, .042), F(L * .07 + Rr * .93, .03), F(Rr, 0)], 1), m, .7)

@piece
def portal_moon(k):
    """night: pipes of black basalt, a silver crescent round the door, and crystal shards that close the ring in the air"""
    R = k.r; q = k.q; ba = dict(rough=.006, bev=.03, deep=.08, b=.05)
    frame(k, 'Basalt', wide=.42, steps=(.5, .85), n=11, chips=3, y=(-.42, .5), **ba); lining(k, 'Basalt', w=.3, y=(-.17, 1.15)); neon(k)
    # silver: a thin band in the frame and the faces of the moon over the arch
    band = np.linspace(0, pi, 49)
    for r in (1.36, 1.66): X = np.concatenate([[-r, -r], -np.cos(band) * r, [r, r]]); Z = np.concatenate([[.35, SPRING * .5], SPRING + np.sin(band) * r, [SPRING * .5, .35]]); k.tube(np.stack([X, X * 0 - .425, Z], 1).tolist(), .014, 'Silver', 5, .8)
    for i, ph in enumerate((.92, .75, .5, .25, 0, -.25, -.5, -.75, -.92)): t = pi - pi * (i + .5) / 9; moon(k, (cos(t) * 1.51, -.43, SPRING + sin(t) * 1.51), .115 if ph else .15, ph)
    for s in (-1, 1):
        for j in range(6): z = 2.95 - .5 * j; k.tube([(s * 1.51, -.43, z + .15), (s * 1.51 + .0, -.45, z), (s * 1.51, -.43, z - .15)], [.003, .028, .003], 'Silver', 4, .8); k.tube([(s * 1.51 - .09, -.43, z), (s * 1.51, -.45, z), (s * 1.51 + .09, -.43, z)], [.003, .028, .003], 'Silver', 4, .8)
    # the great crescent
    Oc, Or, Ic, Ir = np.float32((-.2, 3.25)), 4.0, np.float32((.72, 3.75)), 3.38
    def field(P):
        a = P[:, (0, 2)]; ro = np.linalg.norm(a - Oc, axis=1); ri = np.linalg.norm(a - Ic, axis=1); t = np.maximum(ri - Ir, 0) + np.maximum(Or - ro, 0); y = np.abs(P[:, 1] - .3); edge = np.maximum(ro - Or, Ir - ri); half = .07 + .36 * np.sqrt(np.clip(-edge / .62, 0, 1)); d = np.maximum(edge, (y - half) * .8); return np.maximum(d, -door_sdf(P, 1.74)), np.zeros(len(P), int)
    crat = [(q.uniform(-4.1, 1.8), q.uniform(-.2, 7.2), (.33, .25, .22, .19)[j] if j < 4 else q.uniform(.045, .13)) for j in range(260)]; crat.sort(key=lambda a: -a[2]); crat = [a for i, a in enumerate(crat) if all((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2 > ((a[2] + b[2]) * 1.12) ** 2 for b in crat[:i])]
    def detail(P, d, i):
        for x, z, r in crat: e = np.hypot(P[:, 0] - x, P[:, 2] - z) / r; b = e < 1.6; d[b] += (.3 * r * np.maximum(0, 1 - e[b] ** 2) - .1 * r * np.exp(-((e[b] - 1.12) / .16) ** 2)) * (P[b, 1] < .3)
        ri = np.linalg.norm(P[:, (0, 2)] - Ic, axis=1); return d - .03 * fbm(P, 1.6, 4, 5, .55) + .035 * (1 - step(0, .03, worley(P + .12 * perlin(P, 2, 3)[:, None], .4, 9)))
    c = Carved((-4.4, -.35, -.2), (4.0, .95, 7.45), .036, field, detail, 22000); k.carved(c, 'Silver', (.5,), lambda P, n: 0 * P[:, 0])
    # basalt pipes: high at the left behind the moon, sinking to the right, steps in front
    r = .3; dx = r * 1.5 * 1.03; dy = r * math.sqrt(3) * 1.03
    heads = []
    for i in range(-10, 11):
        for j in range(-6, 6):
            x = i * dx; y = .2 + j * dy + (dy / 2 if i % 2 else 0); e = q.normal(0, .22)
            if y > .72:
                if y > 2.6: continue
                h = 5.3 - .42 * abs(x + 2.1) ** 1.25 + e * 1.6 - .5 * max(0, y - 1.4); z0 = -.1 if abs(x) > 1.95 else SPRING + math.sqrt(max(0, 1.74 ** 2 - x * x)) - .12; h = max(h, z0 + .5) if abs(x) <= 1.95 else h
                if h < .3 or x > 4.3 or (abs(x) <= 1.95 and y > 1.75): continue
                pipe(k, x, y, z0, h, r, 0); heads.append((x, y, h))
            elif abs(x) > 2.0 and y > -2.6:
                far = math.hypot((abs(x) - 2.0) * .8, max(0, -y) * 1.1); h = (1.75 if x < 0 else 1.25) - .62 * far + e
                if y > -.75 and y < .75 and x < 0: h = min(h, 1.5)
                if h > .02 and abs(x) < 4.75 and not altar_spot(x, y, .12): pipe(k, x, y, -.1, h, r, 0); heads.append((x, y, h))
    for i in range(-9, 10):   # floor of cut pipes
        for j in range(-8, 2):
            x = i * dx * .98; y = .1 + j * dy * .98 + (dy / 2 if i % 2 else 0)
            if abs(x) < 2.05 + .25 * y + .5 * q.random() and y > -3.6: pipe(k, x, y, -.1, .035 + q.uniform(-.02, .02), r * .97, 0)
    # crystals that grow, shards that float
    def cluster(x, y, z, s, n, lean=(0, 0, 1)): [crystal(k, (x + q.normal(0, .12) * s, y + q.normal(0, .12) * s, z - .1), np.float32(lean) + q.normal(0, .42, 3) * (0 if i == 0 else 1), s * (1.15 if i == 0 else q.uniform(.35, .85)), s * (.13 if i == 0 else q.uniform(.05, .1))) for i in range(n)]
    for a in ((-2.75, -1.2, .35, 1.15, 12, (-.15, -.2, 1)), (-3.9, -.6, .7, .95, 9, (-.4, -.1, 1)), (2.7, -1.15, .1, 1.0, 11, (.2, -.2, 1)), (3.95, -.4, .1, 1.3, 11, (.3, -.1, 1)), (-1.85, -1.5, .0, .5, 8), (1.75, -1.6, .0, .45, 8), (3.95, -1.9, .0, .6, 8), (-3.95, -1.9, .0, .6, 7), (-1.2, .95, 5.6, .7, 9, (.1, -.3, 1)), (2.6, .8, 3.0, .8, 8, (.3, -.4, 1)), (-3.4, 1.0, 5.0, .9, 9, (-.4, -.3, 1)), (.5, 1.0, 5, .5, 7)): b = min(heads, key=lambda h: (h[0] - a[0]) ** 2 + (h[1] - a[1]) ** 2); near = (b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2 < .3; cluster(*((*b[:2], b[2] + .03) if near else a[:3]), *a[3:])
    f = k.extra('Shards')
    for i in range(17): t = math.radians(76 - 98 * (i + .2) / 17); rr = 3.85 + R.uniform(-.25, .3); s = sin(pi * (i + 1.5) / 19); p = np.float32((-.05 + cos(t) * rr, .25 + R.uniform(-.35, .3), 3.35 + sin(t) * rr)); L = (.45 + .95 * s) * R.uniform(.7, 1.15); d = unit(np.float32((sin(t), R.uniform(-.2, .2), -cos(t))) + f.q.normal(0, .16, 3)); crystal(f, p - d * L / 2, d, L, L * R.uniform(.13, .19), base=.33)
    for i in range(60): t = math.radians(R.uniform(-22, 84)); rr = 3.85 + R.gauss(0, .42); p = np.float32((-.05 + cos(t) * rr, .25 + R.gauss(0, .3), 3.35 + sin(t) * rr)); L = R.uniform(.07, .24); crystal(f, p, f.q.normal(0, 1, 3), L, L * .2, base=.35)
    # silver stars on thin chains under the upper horn
    for x, z, L in ((.95, 7.1, .9), (1.35, 7.0, 1.55), (1.75, 6.85, .75), (.4, 7.15, .55)):
        y = -.02; k.tube([(x, y + .3, z), (x, y, z - .12), (x, y, z - L)], .009, 'Silver', 4, .6); c0 = np.float32((x, y, z - L - .13)); a = np.arange(16) * T / 16; rr = np.array([.23, .06, .11, .06] * 4); ring = c0 + np.stack([np.cos(a) * rr, 0 * a, np.sin(a) * rr], 1); grid(k, np.stack([np.repeat((c0 + (0, -.045, 0))[None], 16, 0), ring, np.repeat((c0 + (0, .045, 0))[None], 16, 0)]), 'Silver', .8, wrap=True, flip=False)
    for i in range(110): a = R.uniform(-1.6, 1.6) - pi / 2; d = R.uniform(1.9, 4.4); z = R.uniform(.03, .11); altar_spot(cos(a) * d, sin(a) * d * .85) or k.stone((cos(a) * d, sin(a) * d * .85, z * .3), (z * 1.2, z, z * .8), 500 + i, 'Basalt', 1 if z < .08 else 2, (0, 0, R.uniform(0, 360)), b=0)

@piece
def altar_stone(k):
    """1.1 high; the coin lies in the round socket in the middle of the bowl, its middle at (0, 0, 1.09)"""
    R = k.r; q = k.q; A = [pi * i / 2 for i in range(4)]; TOP = 1.06
    def field(P):
        z = P[:, 2]; s = 1 + .13 * np.clip((.8 - z) / .6, 0, 1) ** 1.5; Q = P.copy(); Q[:, 0] /= s; Q[:, 1] /= s
        d = smin(box(P, (0, 0, .08), (.68, .56, .13), .03), box(Q, (0, 0, .5), (.45, .36, .42), .05), .06); d = smin(d, box(P, (0, 0, .945), (.6, .49, .115), .025), .05); return d, np.zeros(len(P), int)
    def detail(P, d, i):
        x, y, z = P.T; r = np.hypot(x, y); a = np.arctan2(y, x); d = d - .02 * fbm(P, 3.3, 3, 4) - .006 * fbm(P, 14, 2, 8)
        for j in range(9): u = dirs(9, 77)[0][j]; u = unit(np.float32((np.sign(u[0]), np.sign(u[1]), .35 * u[2]))); d = np.maximum(d, P @ u - (np.float32((.6, .49, 0)) @ np.abs(u) + max(0, u[2]) * TOP - .012 - .007 * (j % 4) + 9 * (z < .8) * (u[2] < 0) + .07 * (z < .8)))   # knocked off corners
        d = d + .022 * (1 - step(0, .06, worley(P + .05 * perlin(P, 4, 2)[:, None], (1.9, 1.9, 1.3), 12))) * step(0, .25, perlin(P, 1.7, 6))
        bowl = np.sqrt(r * r + (np.maximum(z - .98, -9) * 2.6) ** 2 * (z < .98)) - (.385 + .25 * np.maximum(z - TOP, -.03)); ped = np.maximum(r - .235, z - 1.085); d = np.maximum(d, -np.maximum(bowl, .885 - z)); d = np.minimum(d, np.maximum(ped, .8 - z)); d = np.maximum(d, -np.maximum(r - .183, 1.066 - z))
        for t in A:   # the worn channels: out of the bowl, over the edge, down the side
            u, w = x * cos(t) + y * sin(t), -x * sin(t) + y * cos(t); w = w + .025 * np.sin(z * 11 + t) * (z < .98) + .012 * np.sin(u * 22); e = .605 if abs(cos(t)) > .5 else .495; g = np.maximum(np.hypot(w, np.maximum(1.005 - .0 * u - z, 0)) - .034, .28 - u); b = .45 if e > .5 else .36; side = np.hypot(w, np.maximum(np.where(z > .84, e, b * (1 + .13 * np.clip((.8 - z) / .6, 0, 1) ** 1.5)) - .022 - u, 0)) - .026; d = np.maximum(d, -np.minimum(g, np.maximum(side, np.maximum(.2 - z, -u))))
        rim = np.maximum(np.abs(r - .435) - .007, 1.04 - z); d = np.maximum(d, -rim)
        rn = np.maximum((np.abs((a * 40 / T) % 1 - .5) - .17) * .07, np.abs(r - .468) - .018 * (1 + .5 * np.sign(np.sin(np.floor(a * 40 / T) * 2.7)))); d = np.maximum(d, -np.maximum(rn, 1.04 - z))
        for sx in (-1, 1):   # cut in the front, left and right of the channel: a candle and a ring of rays
            u = x - sx * .235; v = z - .52; f = np.minimum(np.maximum(np.abs(u) - .036, np.abs(v + .062) - .064), np.hypot(u * (1.6 + 12 * np.maximum(v - .06, 0)), v - .07) - .055); rr = np.hypot(u, v); ray = np.maximum(np.abs(rr - .188) - .026, (np.abs((np.arctan2(v, u) * 16 / T) % 1 - .5) - .3 * np.clip((.212 - rr) / .06, 0, 1)) * rr * .39); f = np.minimum(f, np.minimum(np.abs(rr - .15) - .006, ray)); yf = -.36 * (1 + .13 * np.clip((.8 - z) / .6, 0, 1) ** 1.5); d = np.maximum(d, -np.maximum(f, np.abs(y - yf) - .04))
        return d
    c = Carved((-.78, -.66, -.06), (.78, .66, 1.16), .0105, field, detail, 17000, 9); k.carved(c, 'Stone', (.45,), lambda P, n: np.clip(.65 * step(.45, 0, P[:, 2]) + .2 * perlin(P, 3, 8), 0, 1))
    # old wax: pools round candle stubs, runs over the edge
    C = [(-.47, -.37, .13, .05), (-.375, -.415, .06, .036), (.47, -.36, .09, .046), (.46, .36, .2, .052), (.365, .41, .1, .038), (-.47, .36, .05, .05)]
    def wax(P):
        d = np.full(len(P), 9, np.float32)
        for j, (x, y, h, r) in enumerate(C):
            d = smin(d, (np.linalg.norm((P - np.float32((x, y, TOP))) / np.float32((.1, .08, .022)), axis=1) - 1) * .022, .03); d = smin(d, seg(P, (x, y, TOP), (x, y, TOP + h - r * .3), r), .02)
            for i in range(5):
                a = i * 2.4 + j; e = (x + cos(a) * .07, y + sin(a) * .055, TOP + .004); d = smin(d, seg(P, (x + cos(a) * r, y + sin(a) * r, TOP + h * (.35 + .12 * i)), (x + cos(a) * r * 1.15, y + sin(a) * r * 1.15, TOP), .009), .015); d = smin(d, seg(P, (x, y, TOP), e, .012), .02)
            for i in range(4): sx, sy = np.sign(x), np.sign(y); o = -.07 + .05 * i; L = R0[j * 4 + i]; top = (x + o, sy * .5, TOP - .02); d = smin(d, seg(P, top, (x + o + .01, sy * .505, TOP - .05 - L), .012 + .004 * (i % 2)), .016); d = smin(d, seg(P, (x, y, TOP), top, .013), .02); d = smin(d, np.linalg.norm(P - np.float32((x + o + .01, sy * .507, TOP - .055 - L)), axis=1) - .017, .012)
        for x, y, h, r in C: d = np.maximum(d, -(np.linalg.norm((P - np.float32((x, y, TOP + h + r * .72))) / np.float32((r * .8, r * .8, r * .55)), axis=1) - 1) * r * .5)
        return d, np.zeros(len(P), int)
    R0 = [R.uniform(.02, .3) for _ in range(40)]; w = Carved((-.68, -.58, .62), (.68, .58, 1.36), .0085, wax, lambda P, d, i: d - .003 * perlin(P, 14, 3), 7000, 9); k.carved(w, 'Wax', (.45,), lambda P, n: 0 * P[:, 0])
    for x, y, h, r in C: k.tube([(x, y, TOP + h - .02), (x + .004, y, TOP + h + .02), (x + .012, y + .004, TOP + h + .042)], .0045, 'Iron', 5, .3)
    for i in range(34): a = R.uniform(0, T); r = R.uniform(.66, .9); z = R.uniform(.015, .05); k.stone((cos(a) * r, sin(a) * r * .85, z * .3), (z * 1.3, z, z * .8), 20 + i, 'Stone', 2, (0, 0, R.uniform(0, 360)), b=.4)
    n = 260; a = q.uniform(0, T, n); P = np.stack([np.cos(a) * q.uniform(.62, .84, n), np.sin(a) * q.uniform(.52, .74, n), a * 0], 1)[perlin(np.stack([np.cos(a), np.sin(a), a * 0], 1), 2.2, 5) > -.05]; n = len(P); k.leaves(P, q.normal(0, .4, (n, 3)) + (0, 0, 1), q.normal(0, 1, (n, 3)), q.uniform(.04, .11, n), 'Moss', .12, b=.4)
    e = k.extra('Neon'); e.torus((0, 0, 1.07), .172, .005, 'Neon', 64, 6, .7, 'Z'); e.torus((0, 0, 1.01), .241, .008, 'Neon', 72, 6, .6, 'Z')   # light in the socket and in the channels: on when the coin lies there
    for t in A: u = np.float32((cos(t), sin(t), 0)); w = np.float32((-sin(t), cos(t), 0)); E = .605 if abs(cos(t)) > .5 else .495; b = .45 if E > .5 else .36; side = lambda z: (E if z > .84 else b * (1 + .13 * min(1, max(0, (.8 - z) / .6)) ** 1.5)) - .016; e.tube([u * r + w * -.012 * sin(r * 22) + np.float32((0, 0, .981)) for r in np.linspace(.36, E - .03, 7)] + [u * side(z) - w * (.025 * sin(z * 11 + t) + .012 * sin(side(z) * 22)) + np.float32((0, 0, z)) for z in np.linspace(.965, .24, 18)], .0065, 'Neon', 5, .5)
@piece
def candle_coin(k):
    """0.35 wide, lies flat, middle at 0; the candle looks up (+Z) and stands towards +Y, the rays look down"""
    def relief(x, y, back):
        r = np.hypot(x, y); a = np.arctan2(y, x); h = .006 * step(.150, .156, r); dots = np.hypot(((a * 48 / T) % 1 - .5) * T * .141 / 48, r - .141); h = np.maximum(h, .004 * step(.0055, .002, dots))
        if back:
            w = np.abs((a * 16 / T) % 1 - .5) * 2; L = np.where(np.floor(a * 16 / T) % 2 == 0, .128, .105); h = np.maximum(h, .0065 * step(.0, .35, 1 - w - np.clip((r - .05) / (L - .05), 0, 1)) * (r > .046) * (r < L)); h = np.maximum(h, .008 * np.sqrt(np.clip(1 - (r / .04) ** 2, 0, 1))); return h * (.55 + .45 * step(-.3, .3, perlin(np.stack([x, y, x * 0], 1), 13, 3)))
        body = step(.0, .006, .027 - np.abs(x + .002 * np.sin(y * 90))) * (y < -.004) * (y > -.112); h = np.maximum(h, body * (.0055 + .0045 * np.sqrt(np.clip(1 - (x / .029) ** 2, 0, 1)))); dr = np.minimum.reduce([np.maximum(np.abs(x - cx) - .0055, np.maximum(y + .003, ly - y)) for cx, ly in ((-.019, -.05), (-.006, -.028), (.008, -.07), (.021, -.038))]); h = np.maximum(h, .0125 * step(.003, -.003, dr)); h = np.maximum(h, .009 * step(.004, 0, np.maximum(np.abs(y + .115) - .007, np.abs(x) - .047))); h = np.maximum(h, .009 * step(.003, .001, np.abs(x)) * (y > -.006) * (y < .012))
        t = np.clip((y - .008) / .09, 0, 1); wf = .03 * np.sin(pi * t ** .62) ** 1.0; xx = x - .006 * np.sin(t * 5); f = np.where((t > 0) & (t < 1), np.clip(1 - np.abs(xx) / np.maximum(wf, 1e-4), 0, 1), 0); h = np.maximum(h, .013 * np.sqrt(f)); h = h - .004 * step(.35, .8, np.where((t > .05) & (t < .55), np.clip(1 - np.abs(xx) / np.maximum(wf * .6, 1e-4), 0, 1), 0))
        rf = np.hypot(x, y - .045); af = np.arctan2(y - .045, x); ray = (rf > .058) * (r < .13) * (y > -.03); h = np.maximum(h, .0045 * step(.55, .85, np.cos(af * 18)) * ray * (np.where(np.floor(af * 18 / T + .5) % 2 == 0, .092, .078) > rf)); return h
    def field(P):
        x, y, z = P.T; r = np.hypot(x, y); a = np.arctan2(y, x); top = np.where(z > 0, relief(x, y, False), relief(x, y, True)); R = .175 - .0018 * (np.cos(a * 72) > 0) * (np.abs(z) < .013) - .001 * np.maximum(0, perlin(np.stack([np.cos(a), np.sin(a), a * 0], 1), 3, 2)); q = np.stack([r - R + .005, np.abs(z) - .0135 - top + .005], 1); return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - .005 - .0009 * fbm(P, 28, 2, 5) + .0022 * step(.75, 1.1, perlin(P, 24, 9) * 1.6), np.zeros(len(P), int)
    c = Carved((-.181, -.181, -.032), (.181, .181, .034), .0021, field, lambda P, d, i: d, 10000, 0); k.carved(c, 'Gold', (.6,), lambda P, n: 0 * P[:, 0])

# ================================================================= bake, export, pictures
def material(n, kind=None):
    """what Shaders/Carved.shader does, near enough to judge by"""
    a, b2, photo, scale, moss, smooth, metal, glow, leafy = MAT[n]; a, b2 = NEON.get(kind, (a, b2)) if n == 'Neon' else (a, b2); m = bpy.data.materials.new(n); m.use_nodes = True; m.diffuse_color = (*b2, 1); nt = m.node_tree; N = nt.nodes; L = nt.links.new; B = N['Principled BSDF']; B.inputs['Roughness'].default_value = 1 - smooth; B.inputs['Metallic'].default_value = metal * .8
    def mth(op, x, y=0.0, z=0.0, clamp=False):
        e = N.new('ShaderNodeMath'); e.operation = op; e.use_clamp = clamp
        for i, v in enumerate((x, y, z)):
            if hasattr(v, 'node'): L(v, e.inputs[i])
            else: e.inputs[i].default_value = v
        return e.outputs[0]
    def mix(f, x, y, mode='MIX'):
        e = N.new('ShaderNodeMix'); e.data_type = 'RGBA'; e.blend_type = mode; e.clamp_factor = True
        for i, v in ((0, f), (6, x), (7, y)):
            if hasattr(v, 'node'): L(v, e.inputs[i])
            else: e.inputs[i].default_value = v if i == 0 else (*v, 1)
        return e.outputs[2]
    at = N.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; sp = N.new('ShaderNodeSeparateColor'); L(at.outputs[0], sp.inputs[0]); r, g, b = sp.outputs[:3]; col = mix(g, a, b2)
    if glow:
        B.inputs['Base Color'].default_value = (*b2, 1); em = mix(mth('ADD', .35, mth('MULTIPLY', g, 1.1)), (0, 0, 0), col); L(em, B.inputs['Emission Color']); B.inputs['Emission Strength'].default_value = min(glow, 1.4) if n != 'Fire' else 1.2; em.node.inputs[7].default_value[3] = 1; return m
    if photo:
        co = N.new('ShaderNodeNewGeometry').outputs['Position']; vm = N.new('ShaderNodeVectorMath'); vm.operation = 'MULTIPLY_ADD'; vm.inputs[1].default_value = (scale,) * 3; L(co, vm.inputs[0]); off = mth('MULTIPLY', mth('FLOOR', mth('MULTIPLY', g, 37)), .37); L(off, vm.inputs[2])
        def tex(kind, nc=False):
            e = N.new('ShaderNodeTexImage'); im = bpy.data.images.load(os.path.join(PHOTO, 'ambientcg-' + photo, f'{photo}_2K-JPG_{kind}.jpg'), check_existing=True); im.colorspace_settings.name = 'Non-Color' if nc else 'sRGB'; e.image = im; e.projection = 'BOX'; e.projection_blend = .3; L(vm.outputs[0], e.inputs[0]); return e.outputs[0]
        ph = tex('Color'); bw = N.new('ShaderNodeRGBToBW'); L(ph, bw.inputs[0]); cc = N.new('ShaderNodeCombineColor'); [L(bw.outputs[0], cc.inputs[i]) for i in range(3)]; ph = mix(.35, ph, cc.outputs[0]); col = mix(1.0, mix(1.0, ph, (2, 2, 2), 'MULTIPLY'), col, 'MULTIPLY'); bp = N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .5; bp.inputs['Distance'].default_value = .03; L(bw.outputs[0], bp.inputs['Height']); L(bp.outputs[0], B.inputs['Normal'])
    ao = mth('ADD', mth('MULTIPLY', r, 1.9), .08, clamp=True); f = mth('MULTIPLY', ao, mth('ADD', .72, mth('MULTIPLY', g, .5)) if photo else 1.0); cc = N.new('ShaderNodeCombineColor'); [L(mth('POWER', f, p), cc.inputs[i]) for i, p in enumerate((1.0, 1.1, 1.25))]; col = mix(1.0, col, cc.outputs[0], 'MULTIPLY')
    if moss:
        ge = N.new('ShaderNodeNewGeometry'); sx = N.new('ShaderNodeSeparateXYZ'); L(ge.outputs['Normal'], sx.inputs[0])
        def nz(s, w): e = N.new('ShaderNodeTexNoise'); e.inputs['Scale'].default_value = s; e.inputs['Detail'].default_value = 3; e.noise_dimensions = '4D'; e.inputs['W'].default_value = w; L(ge.outputs['Position'], e.inputs['Vector']); return e.outputs[0]
        s = mth('ADD', mth('ADD', mth('MULTIPLY', sx.outputs[2], .42), mth('MULTIPLY', b, .42)), mth('ADD', mth('MULTIPLY', mth('SUBTRACT', nz(.9, 3), .5), 1.7), mth('MULTIPLY', mth('SUBTRACT', nz(4, 1), .5), .5))); mr = N.new('ShaderNodeMapRange'); mr.interpolation_type = 'SMOOTHSTEP'; mr.inputs[1].default_value = .44; mr.inputs[2].default_value = .72; L(s, mr.inputs[0]); col = mix(mth('MULTIPLY', mr.outputs[0], moss), col, mix(nz(11, 5), (.02, .035, .006), (.17, .21, .03)))
    L(col, B.inputs['Base Color'])
    if leafy: B.inputs['Subsurface Weight'].default_value = 0; B.inputs['Specular IOR Level'].default_value = .3
    return m
def build(name, k, kind):
    me = bpy.data.meshes.new(name); me.from_pydata(k.v, [], k.f); me.update(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); [me.materials.append(bpy.data.materials.get(n) or material(n, kind)) for n in k.mats]; me.polygons.foreach_set('material_index', k.m); me.polygons.foreach_set('use_smooth', k.sm); me.set_sharp_from_angle(angle=math.radians(44)); me.polygons.foreach_set('use_smooth', k.sm); col = me.color_attributes.new('Col', 'BYTE_COLOR', 'POINT'); me.color_attributes.active_color = col; return o
def paint(o, k, ao): c = np.stack([ao, np.clip(k.g, 0, 1), np.clip(k.b, 0, 1), np.ones(len(ao))], 1).astype(np.float32); o.data.color_attributes['Col'].data.foreach_set('color', c.ravel()); o.data.update()
def finish(name, k):
    t0 = time.time(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; o = build(name, k, name); n = len(k.v); ao = np.ones(n, np.float32); portal = name.startswith('portal')
    try: pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)
    if not DRAFT:
        bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, -.01)); pl = bpy.context.object; w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = 2.0 if portal else .5; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; sc.cycles.samples = 48; sc.render.bake.target = 'VERTEX_COLORS'; bpy.ops.object.bake(type='AO'); a = np.empty(n * 4, np.float32); o.data.color_attributes['Col'].data.foreach_get('color', a); ao = a.reshape(-1, 4)[:, 0]; bpy.data.objects.remove(pl)
    leafy = np.zeros(n, bool); fl = np.array([MAT[k.mats[m]][8] for m in k.m], bool); lens = np.array([len(f) for f in k.f]); flat = np.concatenate([np.asarray(f) for f in k.f]); leafy[flat[np.repeat(fl, lens)]] = True; ao = np.where(leafy, np.maximum(ao, .22 + .3 * np.array(k.b)), ao); paint(o, k, ao); objs = [o]; tri = lambda k: sum(len(f) - 2 for f in k.f); told = [f'{name} {tri(k)}']
    for nm, e in k.more.items(): x = build(nm, e, name); paint(x, e, np.ones(len(e.v))); objs.append(x); told.append(f'{nm} {tri(e)}')
    if portal: me = bpy.data.meshes.new('Surface'); me.from_pydata([(-.001, 0, 0), (.001, 0, 0), (0, 0, .001)], [], [(0, 1, 2)]); me.materials.append(material('Void')); x = bpy.data.objects.new('Surface', me); x.location = (0, 0, 2.3); bpy.context.collection.objects.link(x); objs.append(x); bpy.context.view_layer.update()
    os.makedirs(OUT, exist_ok=True); os.makedirs(PICS, exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in objs]; bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, colors_type='LINEAR', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    by = {}; [by.__setitem__(k.mats[m], by.get(k.mats[m], 0) + len(f) - 2) for f, m in zip(k.f, k.m)]; d = o.dimensions; bb = [V(b) for b in o.bound_box]; print(f'PORTALS {" + ".join(told)} triangles; size {d.x:.2f} x {d.y:.2f} x {d.z:.2f}, x {bb[0].x:.2f}..{bb[6].x:.2f} y {bb[0].y:.2f}..{bb[6].y:.2f} z {bb[0].z:.2f}..{bb[6].z:.2f}; {by}; export {time.time() - t0:.0f} s')
    for s in SHOTS if SHOTS is not None else (('front', 'game', 'dusk') if portal else ('front', 'game')): shoot(name, o, s, portal)
    print(f'PORTALS {name} done in {time.time() - t0:.0f} s')

def shoot(name, o, kind, portal):
    sc = bpy.context.scene; tmp = []
    def link(x): sc.collection.objects.link(x); tmp.append(x); return x
    def light(t, e, c, at=None, rot=None, size=.02): d = bpy.data.lights.new('l', t); d.energy = e; d.color = c; x = link(bpy.data.objects.new('l', d)); x.location = at or (0, 0, 9); x.rotation_euler = rot or (0, 0, 0); (setattr(d, 'angle', size) if t == 'SUN' else setattr(d, 'shadow_soft_size', size)); return x
    def plain(c, e=0.0): m = bpy.data.materials.new('p'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = e; b.inputs['Roughness'].default_value = .9; return m
    dusk = kind == 'dusk'; gc = dict(portal_forest=(.05, .055, .03), portal_tide=(.3, .27, .2), portal_sun=(.42, .3, .17), portal_moon=(.07, .07, .09)).get(name, (.2, .17, .13)); gc = tuple(c * (.5 if dusk else 1) for c in gc)
    me = bpy.data.meshes.new('g'); me.from_pydata([(-90, -90, 0), (90, -90, 0), (90, 90, 0), (-90, 90, 0)], [], [(0, 1, 2, 3)]); me.materials.append(plain(gc)); link(bpy.data.objects.new('g', me)); w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value = (.018, .06, .062, 1) if dusk else (.35, .42, .55, 1); bg.inputs[1].default_value = .55 if dusk else .55
    if dusk: light('SUN', .55, (.55, .85, .85), rot=(math.radians(38), 0, math.radians(35)), size=.5)
    else: light('SUN', 4, (1, .85, .65), rot=(math.radians(48), 0, math.radians(-62)) if kind == 'game' else (math.radians(52), 0, math.radians(-35)))
    if portal:
        n = NEON[name][1]; [light('POINT', e * (1 if dusk else .5), n, at, size=.3) for at, e in (((0, -.75, 4.1), 28), ((-.8, -.7, 2), 22), ((.8, -.7, 2), 22), ((0, -.9, .5), 26))]
    if dusk:
        r = random.Random(3); sp = Kit(3); n = 150   # only for the picture: sparks and far trees
        for i in range(n): t = r.random(); x = r.uniform(-1.2, 1.2); z = r.uniform(.2, 4.4); (abs(x) < .6 and r.random() < .55) or door_sdf(np.float32([[x, 0, z]]), 1.2)[0] > 0 or sp.ball((x, r.uniform(-.3, .5), z), .012 + .022 * r.random() ** 3, 'Neon', 6, r.random())
        [sp.tube([(x, y, -1), (x + r.uniform(-.6, .6), y, 4), (x + r.uniform(-1.5, 1.5), y, 12)], [.5, .3, .35], 'Void', 8) for x, y in ((-8.6, 5), (-6, 11), (7.5, 8), (10, 6), (5, 15), (-11, 14), (12, 13))]; x = build('sparks', sp, name); paint(x, sp, np.ones(len(sp.v))); tmp.append(x)
    cd = bpy.data.cameras.new('c'); cam = link(bpy.data.objects.new('c', cd)); sc.camera = cam; bb = [V(b) for b in o.bound_box]; mid = sum(bb, V()) / 8; size = max((a - b).length for a in bb for b in bb); cd.clip_end = 300; sc.render.resolution_x, sc.render.resolution_y = 1000, 760
    if kind == 'game': cd.type = 'ORTHO'; cd.ortho_scale = size * (1.02 if portal else 1.15); cam.rotation_euler = (math.radians(48), 0, math.radians(35)); cam.location = mid + cam.rotation_euler.to_matrix() @ V((0, 0, 60))
    elif portal: cam.location = (.4, -17, 2.1); cam.rotation_euler = (math.radians(91.7 if dusk else 94 + max(0, bb[6].z - 7.5) * 1.2), 0, 0); cd.angle = math.radians(41 if dusk else 40 + max(0, bb[6].z - 7.5) * 4); sc.render.resolution_y = 700 if dusk else 760
    else: cd.type = 'ORTHO'; cd.ortho_scale = size * .95; cam.rotation_euler = (math.radians(78 if name != 'candle_coin' else 25), 0, math.radians(12)); cam.location = mid + cam.rotation_euler.to_matrix() @ V((0, 0, 30))
    if dusk: sc.view_layers[0].use_pass_mist = False
    p = os.path.join(PICS, f'{name}_{kind}.png'); sc.cycles.samples = 40; sc.cycles.max_bounces = 4; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = .4 if dusk else -.1; sc.render.filepath = p; bpy.ops.render.render(write_still=True); bloom(p, 1.5 if dusk else .7, dusk); [bpy.data.objects.remove(x) for x in tmp]
def bloom(p, k, dusk):
    """soft light round bright spots, as the game camera does"""
    im = bpy.data.images.load(p); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4); c = a[..., :3]; sat = c.max(-1) - c.min(-1); hot = c * (np.clip(c.max(-1) - .72, 0, 1) * 3 * np.clip(sat * 2.2, 0, 1))[..., None]; fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None]; o = 0
    for s, g in ((3, .5), (11, .5), (34, .45)): G = np.exp(-2 * (pi * s) ** 2 * (fx * fx + fy * fy)); o = o + g * np.stack([np.fft.irfft2(np.fft.rfft2(hot[..., i]) * G, (h, w)) for i in range(3)], -1)
    a[..., :3] = 1 - (1 - np.clip(c, 0, 1)) * (1 - np.clip(o * k, 0, 1)); im.pixels.foreach_set(a.ravel()); im.filepath_raw = p; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

names = [a for a in ARGS if not a.startswith('--')] or list(MAKE)
for n in names:
    try: bpy.ops.wm.read_factory_settings(use_empty=True); t = time.time(); k = Kit(sum(map(ord, n))); MAKE[n](k); print(f'PORTALS {n} shaped in {time.time() - t:.0f} s'); finish(n, k)
    except Exception: import traceback; print('PORTALS FAILED', n); traceback.print_exc(limit=-4)
