"""The dragon's fortress in the mountain (Blender 5.3, no window): walls, towers, gate house, bridge, stairs, cave mouth, cliffs, statue, treasure.
Same language as ruins.py: no textures, the colour attribute carries  R = shade in corners (baked), G = shade of this block, B = moss / wind. Materials go by name.
Unity puts photo stone on it from three sides (Shaders/Carved.shader). Metres, 4 m grid, pivot on the ground in the middle, front = -Y.
  blender -b -P tools/blender/fortress.py -- [names | group names] [--draft] [--pic]      builds pieces  (--draft: quick, no baked shade, goes to Temp only)
  blender -b -P tools/blender/fortress.py -- --sheet [group names] [--draft]              one picture per group, read back from the FBX files
Out: src/game/Assets/Game/Models/Fortress/<name>.fbx, pictures in src/game/Temp/fortress.  homeware.py borrows the kit below.
All shapes are made here by code: own work, free to share."""
import bpy, bmesh, sys, os, math, random, time
import numpy as np
from contextlib import contextmanager
from mathutils import Vector as V, Matrix, Euler
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); GAME = os.path.join(ROOT, 'src', 'game')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
T = math.tau; pi = math.pi; cos = math.cos; sin = math.sin; rad = math.radians
A = lambda *p: np.array(p, float)

# name: (first tint, second tint, photo, photos per metre, smooth, glow) - the same numbers the game uses in OldStoneBuilder.Kind (Unity colours, so sRGB); the new ones are the suggested values
LOOK = dict(
    Stone=((.92, .88, .77), (1.42, 1.32, 1.1), 'Rock030', .45, .12, 0), Trim=((.94, .73, .58), (1.36, 1.04, .8), 'Rock030', .5, .16, 0), Floor=((.8, .72, .61), (1.2, 1.08, .9), 'Rock030', .4, .18, 0),
    Rock=((.8, .82, .77), (1.12, 1.1, .98), 'Rocks011', .3, .12, 0), Wood=((1.1, .85, .62), (1.5, 1.15, .82), 'Planks037A', .6, .15, 0), Bark=((1.15, .98, .74), (1.5, 1.27, .93), 'Rock061', .8, .1, 0),
    Leaf=((.17, .36, .06), (.42, .58, .12), None, 1, .3, 0), ClothA=((.72, .25, .13), (.8, .3, .16), None, 1, .05, 0), ClothB=((.34, .24, .42), (.42, .31, .5), None, 1, .05, 0), Clay=((.38, .17, .09), (.5, .27, .14), None, 1, .35, 0),
    Iron=((.05, .048, .05), (.07, .065, .06), None, 1, .45, 0), Void=((.004, .004, .005), (.004, .004, .005), None, 1, 0, 0), Fire=((1, .3, .05), (1, .62, .2), None, 1, 0, 5), Glass=((.75, .3, .06), (1, .72, .3), None, 1, 0, 1.25),
    # new names
    Gold=((.68, .48, .17), (.98, .77, .38), None, 1, .72, 0), Steel=((.48, .48, .5), (.7, .7, .72), None, 1, .62, 0), Copper=((.6, .3, .17), (.78, .43, .25), None, 1, .55, 0), Bone=((.7, .64, .52), (.88, .83, .72), None, 1, .25, 0),
    Wax=((.74, .61, .42), (.91, .8, .6), None, 1, .5, 0), Paper=((.7, .58, .4), (.88, .79, .62), None, 1, .08, 0), Slate=((.68, .71, .75), (.9, .93, .97), 'Rock030', .7, .3, 0), Leather=((.36, .21, .12), (.52, .32, .19), None, 1, .3, 0),
    Linen=((.68, .63, .54), (.84, .8, .72), None, 1, .05, 0), ClothC=((.13, .28, .43), (.2, .38, .55), None, 1, .05, 0), ClothD=((.68, .47, .15), (.8, .6, .23), None, 1, .05, 0), Banner=((.48, .05, .06), (.62, .1, .09), None, 1, .08, 0), BannerGold=((.72, .52, .2), (.88, .68, .33), None, 1, .3, 0),
    Ember=((1, .34, .08), (1, .62, .22), None, 1, 0, 2.2), Ruby=((.78, .04, .08), (1, .24, .2), None, 1, .95, .35), Sapphire=((.08, .26, .88), (.3, .62, 1), None, 1, .95, .35), Emerald=((.04, .6, .3), (.32, .92, .55), None, 1, .95, .35),
    Apple=((.7, .12, .07), (.84, .42, .12), None, 1, .5, 0), Bread=((.6, .38, .18), (.82, .62, .38), None, 1, .15, 0), Cheese=((.86, .66, .26), (.94, .8, .45), None, 1, .3, 0), Mirror=((.5, .57, .63), (.68, .74, .8), None, 1, .97, 0))
SOFT = {'Leaf': .28, 'ClothA': .4, 'ClothB': .4, 'ClothC': .4, 'ClothD': .4, 'Banner': .4, 'BannerGold': .4, 'Linen': .4, 'Paper': .4, 'Mirror': 1}      # thin things never bake to black
MAKE = {}; GROUPS = {}
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d

# ================================================================= noise (numpy)
def _hash(i, s):
    i = i.astype(np.int64); h = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 + int(s) * 144665) & 0xffffffff; h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h = ((h ^ (h >> 16)) * 2246822519) & 0xffffffff; return ((h ^ (h >> 15)) & 0xffffff) / 0xffffff
def nz(p, seed=0):
    """smooth noise -1..1"""
    p = np.asarray(p, float); f = np.floor(p); t = p - f; t = t * t * (3 - 2 * t); o = 0
    for x in (0, 1):
        for y in (0, 1):
            for z in (0, 1): o = o + _hash(f + (x, y, z), seed) * (t[..., 0] if x else 1 - t[..., 0]) * (t[..., 1] if y else 1 - t[..., 1]) * (t[..., 2] if z else 1 - t[..., 2])
    return o * 2 - 1
def fbm(p, seed=0, n=4, gain=.5): p = np.asarray(p, float); return sum(nz(p * 2.03 ** i + i * 7.7, seed + i) * gain ** i for i in range(n)) / sum(gain ** i for i in range(n))
def voro(p, seed=0):
    """distance to the nearest and second point, the nearest point, its number 0..1"""
    p = np.asarray(p, float); f = np.floor(p); d1 = np.full(p.shape[:-1], 9.); d2 = d1.copy(); c = np.zeros_like(p); h = np.zeros_like(d1)
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1):
                q = f + (x, y, z); w = q + np.stack([_hash(q, seed + k) for k in (1, 2, 3)], -1); d = np.linalg.norm(p - w, axis=-1); near = d < d1; d2 = np.where(near, d1, np.minimum(d2, d)); d1 = np.where(near, d, d1); c = np.where(near[..., None], w, c); h = np.where(near, _hash(q, seed), h)
    return d1, d2, c, h
def crag(p, size, seed=0, tilt=.8, step=.6, soft=16.):
    """broken rock: every cell is its own tilted flat face, neighbours meet in a short steep edge; answer in metres, about -size/2 .. size/2"""
    q = np.asarray(p, float) / size; q = q + .16 * np.stack([nz(q * 1.7, seed + 11), nz(q * 1.7, seed + 12), nz(q * 1.7, seed + 13)], -1); f = np.floor(q); W = 0; S = 0
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1): c = f + (x, y, z); e = q - c - np.stack([_hash(c, seed + k) for k in (1, 2, 3)], -1); w = np.exp(-soft * np.linalg.norm(e, axis=-1)); dr = np.stack([_hash(c, seed + k) - .5 for k in (21, 22, 23)], -1); W = W + w; S = S + w * ((_hash(c, seed) - .5) * step + (e * dr).sum(-1) * tilt)
    return size * S / W
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def unit(v): v = np.asarray(v, float); return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def spline(pts, n):
    """smooth line through points (any number of columns)"""
    p = np.asarray(pts, float); k = len(p); t = np.linspace(0, k - 1, n); i = np.clip(t.astype(int), 0, k - 2); u = (t - i)[:, None]; a = p[np.maximum(i - 1, 0)]; b = p[i]; c = p[i + 1]; d = p[np.minimum(i + 2, k - 1)]
    return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)
def eul(r): return np.array(Euler([rad(a) for a in r]).to_matrix())
def look(z, x=(1, 0, 0)):
    """turn whose own z looks along z"""
    z = unit(z); x = np.asarray(x, float); x = x if abs(np.dot(unit(x), z)) < .97 else A(0, 1, 0); y = unit(np.cross(z, x)); return np.stack([np.cross(y, z), y, z], 1)
def strip(nu, nv, cu=False, cv=False):
    """quads of a net nu x nv, stored row by row (u first)"""
    a = np.arange(nu if cu else nu - 1); b = np.arange(nv if cv else nv - 1); i, j = [q.ravel() for q in np.meshgrid(a, b, indexing='ij')]; I = (i + 1) % nu; J = (j + 1) % nv; return np.stack([i * nv + j, I * nv + j, I * nv + J, i * nv + J], 1)

# ================================================================= the kit
class Pile:
    def __init__(s, seed=1): s.r = random.Random(seed); s.n = 0; s.v = []; s.g = []; s.b = []; s.d = []; s.f = []; s.mats = []; s.stack = []; s.low = 0; s.reach = 2.2; s.sharp = 38; s.limit = 60000; s.seed = seed
    def mat(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    @contextmanager
    def at(s, loc=(0, 0, 0), rot=(0, 0, 0), size=1.0, turn=None, bend=None):
        """everything made inside is moved / turned / scaled (size may mirror) or bent by a function"""
        m = (eul(rot) if turn is None else np.asarray(turn)) @ np.diag(np.ones(3) * size); s.stack.append((m, np.asarray(loc, float), bend)); yield s; s.stack.pop()
    def add(s, vs, fs, m, g=None, b=0.0, smooth=True, dark=1.0):
        vs = np.asarray(vs, float).reshape(-1, 3); n = len(vs); flip = False
        for M, o, bend in reversed(s.stack):
            if bend: vs = bend(vs)
            vs = vs @ M.T + o; flip ^= np.linalg.det(M) < 0
        g = s.r.random() if g is None else g; full = lambda x: np.broadcast_to(np.asarray(x(vs) if callable(x) else x, float), (n,)); s.v.append(vs); s.g.append(np.clip(full(g), 0, 1)); s.b.append(np.clip(full(b), 0, 1)); s.d.append(full(dark)); k = s.mat(m)
        if isinstance(fs, np.ndarray): fs = [fs]
        else:
            by = {}
            for f in fs: by.setdefault(len(f), []).append(f)
            fs = [np.array(q) for q in by.values()]
        for f in fs:
            if len(f): s.f.append(((f[:, ::-1] if flip else f) + s.n, k, smooth))
        s.n += n
    def tris(s): return sum(len(f) * (f.shape[1] - 2) for f, _, _ in s.f)
    # --- stones and boards
    def box(s, c, size, m, rot=(0, 0, 0), g=None, b=0.0, dark=1.0, turn=None):
        h = np.array(size) / 2; q = eul(rot) if turn is None else turn; vs = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * h @ q.T + np.asarray(c, float); s.add(vs, np.array([(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]), m, g, b, False, dark)
    def block(s, c, size, m='Stone', rot=(0, 0, 0), turn=None, bev=.035, cell=.24, cells=None, chip=1.0, rough=.012, wear=.6, freq=3.2, g=None, b=0.0, skip='', grain=0, dent=None, dark=1.0):
        """a hewn block: rounded edges, broken corners, rough faces. skip = sides nobody sees ('+y'); grain = depth of wood grain along the longest side; dent(p) moves points at the end"""
        h = np.array(size, float) / 2; e = min(bev, h.min() * .45); long = int(np.argmax(h)); L = []
        for a in range(3):
            step = cells[a] if cells else cell; k = max(1, int(round(2 * (h[a] - e) / step)))
            if a == 1 and '+y' in skip: L.append(np.concatenate([[-h[1]], np.linspace(-h[1] + e, h[1], k + 1)])); continue
            L.append(np.concatenate([[-h[a]], np.linspace(-h[a] + e, h[a] - e, k + 1), [h[a]]]))
        N = [len(q) for q in L]; vid = lambda i, j, k: (i * N[1] + j) * N[2] + k; Q = []
        for a in range(3):
            u, w = (a + 1) % 3, (a + 2) % 3; i, j = [q.ravel() for q in np.meshgrid(np.arange(N[u] - 1), np.arange(N[w] - 1), indexing='ij')]
            for sg in (-1, 1):
                if ('+' if sg > 0 else '-') + 'xyz'[a] in skip: continue
                def I(x, y): t = [0, 0, 0]; t[a] = np.full_like(x, 0 if sg < 0 else N[a] - 1); t[u] = x; t[w] = y; return vid(*t)
                q = np.stack([I(i, j), I(i + 1, j), I(i + 1, j + 1), I(i, j + 1)], 1); Q.append(q if sg > 0 else q[:, ::-1])
        Q = np.concatenate(Q); keep, inv = np.unique(Q, return_inverse=True); Q = inv.reshape(Q.shape); p = np.stack([L[0][keep // (N[1] * N[2])], L[1][keep // N[2] % N[1]], L[2][keep % N[2]]], 1)
        q = np.clip(p, -h + e, h - e); q[:, 1] = np.where(p[:, 1] >= h[1], h[1] * (1 if '+y' in skip else 1 - e / h[1]), q[:, 1]); n = unit(p - q); p = q + n * e; o = np.array([s.r.uniform(-50, 50) for _ in range(3)]); edge = 1 - np.abs(n).max(1)
        if grain:
            st = np.array([1 / .02] * 3); st[long] = 1.6; w = nz((p + o) * st, 5); p += n * (grain * (np.abs(w) - .5) * 1.4 + grain * .8 * nz((p + o) * st * (.35, .35, .35), 6))[:, None]; p -= n * (edge * wear * e * (.7 + nz((p + o) * 9, 8)))[:, None]
        else: p += n * (rough * 1.6 * fbm((p + o) * freq, 3, 3))[:, None] - n * (edge * wear * e * 1.6 * (.8 + 1.2 * nz((p + o) * 6, 9)))[:, None]
        k = int(chip) + (s.r.random() < chip % 1)
        for _ in range(k):   # a piece knocked off an edge or corner
            d = np.array([s.r.choice((-1, 1)) for _ in range(3)], float); free = s.r.randrange(3); d[free] = s.r.uniform(-1, 1); at = h * d; nn = unit(d * (np.arange(3) != free) + [s.r.uniform(-.35, .35) for _ in range(3)]); cut = min(h.min() * s.r.uniform(.12, .5), .11); al = p[:, free] - at[free]; over = (p - at) @ nn + cut - al * al * 2.2 / max(cut * 10, .05); over = np.clip(over, 0, None); p -= nn * (over * (.9 + .25 * nz((p + o) * 14, 4)))[:, None]
        turn = eul(rot) if turn is None else np.asarray(turn) @ eul(rot); p = p @ turn.T + np.asarray(c, float)
        if dent: p = dent(p)
        s.add(p, Q, m, g, b, True, dark)
    def plank(s, a, b, w, t, m='Wood', up=(0, 0, 1), g=None, grain=.004, chip=.4, fine=.028, bev=.008, **kw):
        """a board from a to b; up = the way its flat side looks"""
        a = np.asarray(a, float); b = np.asarray(b, float); x = unit(b - a); z = np.asarray(up, float); z = z if abs(np.dot(unit(z), x)) < .97 else A(0, 1, .01); y = unit(np.cross(z, x)); z = np.cross(x, y); L = np.linalg.norm(b - a)
        s.block((a + b) / 2, (L, w, t), m, turn=np.stack([x, y, z], 1), bev=bev, cells=(max(.12, L / 7), max(fine, w / 9), max(fine, t / 3)), chip=chip, grain=grain, g=g, **kw)
    def beam(s, a, b, w, t=None, m='Wood', **kw): s.plank(a, b, w, t or w, m, bev=min(.02, w * .15), grain=kw.pop('grain', .008), fine=max(.03, w / 7), **kw)
    def rows(s, x0, x1, z0, z1, y=0.0, deep=.45, m='Stone', course=.5, ratio=1.75, shift=0.0, hole=None, top=None, b=0.0, miss=0.0, gap=.02, rough=.016, out=.02, skip='+y', **kw):
        """courses of hewn blocks, front at y. hole(z) = list of (a, b) left open; top(x) = broken height; shift = every second course hangs over by this much, so copies side by side grip each other"""
        z = z0; k = 0
        while z < z1 - .06:
            h = course * s.r.uniform(.86, 1.14); h = z1 - z if z1 - z - h < course * .5 else h; o = shift * (k % 2); x = x0 + o; segs = []
            for a, e in sorted(hole(z + h * .5) if hole else []):
                if a > x: segs.append((x, min(a, x1 + o)))
                x = max(x, e)
            if x < x1 + o: segs.append((x, x1 + o))
            for a, e in segs:
                while a < e - .02:
                    w = h * ratio * s.r.uniform(.62, 1.38); w = e - a if e - a - w < h * .75 else w; mid = a + w / 2
                    if (not top or z + h * .6 < top(mid)) and s.r.random() >= miss: d = s.r.uniform(-out, out); s.block((mid, y + deep / 2 + d, z + h / 2), (w - gap, deep, h - gap), m, rot=(s.r.uniform(-.5, .5), s.r.uniform(-.4, .4), s.r.uniform(-.7, .7)), b=b(mid, z + h / 2) if callable(b) else b, rough=rough, skip=skip, **kw)
                    a += w
            z += h; k += 1
    def core(s, x0, x1, z0, z1, y0, y1, hole=None, m='Stone', step=.5, top=None, g=.08):
        """plain dark filling behind the blocks: this is the mortar you see in the gaps"""
        if not hole and not top: s.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), m, g=g, dark=.75); return
        z = z0
        while z < z1 - .01:
            h = min(step, z1 - z); x = x0; q = [hole(z + h * f) for f in (.02, .5, .98)] if hole else [[]]; big = max(q, key=lambda l: sum(b - a for a, b in l)); lim = lambda c: not top or z + h < top(c)
            for a, e in sorted(big) + [(x1, x1)]:
                if a > x + .02:
                    cut = max(1, int((a - x) / .5)) if top else 1; [s.box((x + (a - x) * (i + .5) / cut, (y0 + y1) / 2, z + h / 2), ((a - x) / cut, y1 - y0, h), m, g=g, dark=.75) for i in range(cut) if lim(x + (a - x) * (i + .5) / cut)]
                x = max(x, e)
            z += h
    def wedge_ring(s, c, r0, r1, deep, n, m='Trim', a0=0.0, a1=pi, key=0.0, **kw):
        """arch stones round c (in the x-z plane, front at c.y)"""
        rm = (r0 + r1) / 2; w = (a1 - a0) * rm / n
        for i in range(n):
            am = a0 + (a1 - a0) * (i + .5) / n; ex = key if key and i == n // 2 else 0; bend = lambda p, am=am: np.stack([np.cos(am - p[:, 0] / rm) * p[:, 2], p[:, 1], np.sin(am - p[:, 0] / rm) * p[:, 2]], 1)
            with s.at(c, bend=bend): s.block((0, deep / 2 - ex * .4 + s.r.uniform(-.02, .02), rm + ex / 2), (w - .02, deep + ex * .8, r1 - r0 + ex), m, **kw)
    # --- round things
    def net(s, P, m, cu=False, cv=False, g=None, b=0.0, smooth=True, flip=False, dark=1.0):
        P = np.asarray(P, float); nu, nv = P.shape[:2]; f = strip(nu, nv, cu, cv); fl = lambda x: x.ravel() if isinstance(x, np.ndarray) and x.ndim == 2 else x; s.add(P.reshape(-1, 3), f[:, ::-1] if flip else f, m, fl(g), fl(b), smooth, fl(dark))
    def lathe(s, prof, c=(0, 0, 0), m='Stone', n=24, g=None, b=0.0, wob=None, a0=0.0, a1=T, smooth=True, rot=(0, 0, 0), dark=1.0):
        """prof from the bottom outside upwards = looks outward"""
        prof = np.asarray(prof, float); full = abs(a1 - a0 - T) < 1e-4; k = n if full else n + 1; a = a0 + (a1 - a0) * np.arange(k) / n; aa, r = np.meshgrid(a, prof[:, 0], indexing='ij'); z = np.broadcast_to(prof[:, 1], r.shape); r = r * (wob(aa, z) if wob else 1); s.net(np.stack([np.cos(aa) * r, np.sin(aa) * r, z], -1) @ eul(rot).T + np.asarray(c, float), m, full, False, g, b, smooth, False, dark)
    def tube(s, pts, r, m, n=8, g=None, b=0.0, flat=1.0, closed=False, caps=True, up=None, smooth=True, shape=None, dark=1.0):
        """a round bar along points; r = one number or one per point; flat = squeeze; shape(angle) = own cross cut"""
        p = np.asarray(pts, float); k = len(p); r = np.broadcast_to(np.asarray(r, float), (k,)); d = unit(np.roll(p, -1, 0) - np.roll(p, 1, 0)) if closed else unit(np.gradient(p, axis=0)); ref = np.asarray(up, float) if up is not None else A(0, 0, 1) if abs(d[0][2]) < .9 else A(1, 0, 0); a = np.empty_like(p); last = unit(np.cross(d[0], ref))
        for i in range(k): last = unit(np.cross(d[i], ref)) if up is not None and np.linalg.norm(np.cross(d[i], ref)) > .05 else unit(last - d[i] * np.dot(last, d[i])); a[i] = last
        w = np.cross(d, a); t = np.arange(n) * T / n; q = shape(t) if shape else np.ones(n); P = p[:, None] + (a[:, None] * (np.cos(t) * q)[None, :, None] + w[:, None] * (np.sin(t) * q * flat)[None, :, None]) * r[:, None, None]; f = strip(k, n, closed, True)[:, ::-1]; fs = [f]
        if caps and not closed: j = np.arange(1, n - 1); o = (k - 1) * n; fs += [np.stack([0 * j, j, j + 1], 1)[:, ::-1], np.stack([o + 0 * j, o + j, o + j + 1], 1)]
        ex = lambda x: np.repeat(np.asarray(x, float), n) if hasattr(x, '__len__') else x; vs = P.reshape(-1, 3); s.add(vs, _flat(fs), m, ex(g) if g is not None else None, ex(b), smooth, ex(dark))
    def ball(s, c, r, m, n=12, g=None, b=0.0, rot=(0, 0, 0), dent=None):
        k = max(5, n // 2 + 1); t = np.linspace(0, pi, k); a = np.arange(n) * T / n; aa, tt = np.meshgrid(a, t, indexing='ij'); u = np.stack([np.cos(aa) * np.sin(tt), np.sin(aa) * np.sin(tt), -np.cos(tt)], -1); u = u * (dent(u)[..., None] if dent else 1); s.net(u * (np.ones(3) * r) @ eul(rot).T + np.asarray(c, float), m, True, False, g, b)
    def ring(s, c, R, r, m, n=24, k=8, g=None, turn=None, b=0.0, flat=1.0, wob=0.0):
        """a ring lying flat, or turned"""
        t = np.arange(n) * T / n; q = np.stack([np.cos(t), np.sin(t), t * 0], 1) * R; q = q * (1 + wob * nz(np.stack([np.cos(t) * 2, np.sin(t) * 2, t * 0 + s.r.random() * 9], 1)))[:, None]; s.tube((q if turn is None else q @ np.asarray(turn).T) + np.asarray(c, float), r, m, k, g, b, flat, True)
    def link(s, c, L, W, r, m, turn, n=36, k=10, g=None, dent=0.0):
        """one link of a chain: long hole along its own x"""
        t = np.arange(n) * T / n; e = (L - W) / 2; q = np.stack([np.cos(t) * W / 2 + np.sign(np.cos(t)) * e * np.minimum(1, np.abs(np.cos(t)) * 3), np.sin(t) * W / 2, t * 0], 1); s.tube(q @ np.asarray(turn).T + np.asarray(c, float), r * (1 + dent * nz(q * 9 + s.r.random() * 9)), m, k, g, closed=True)
    def chain(s, pts, L, W, r, m='Iron', k=8, n=20, dent=.05):
        """links along a line"""
        p = np.asarray(pts, float); q = spline(p, 200) if len(p) > 2 else np.linspace(p[0], p[1], 200); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); st = L - 2.1 * r; m_ = max(1, int(d[-1] / st)); P = [np.array([np.interp(i * st, d, q[:, a]) for a in range(3)]) for i in range(m_ + 1)]
        for i in range(m_):
            x = unit(P[i + 1] - P[i]); u = A(0, 0, 1) if abs(x[2]) < .9 else A(0, 1, 0); y = unit(np.cross(u, x)); z = np.cross(x, y); ro = pi / 4 + (i % 2) * pi / 2 + s.r.uniform(-.2, .2); y2 = y * cos(ro) + z * sin(ro); s.link((P[i] + P[i + 1]) / 2, L, W, r, m, np.stack([x, y2, np.cross(x, y2)], 1), n, k, dent=dent)
    def rivets(s, pts, r, m='Iron', out=(0, -1, 0), n=7, g=None):
        q = look(out); prof = [(1, 0), (.86, .45), (.45, .72), (.01, .8)]; a = np.arange(n) * T / n; u = np.array([[(cos(t) * x, sin(t) * x, z) for x, z in prof] for t in a]) * r @ q.T; f = strip(n, 4, True)
        for p in pts: s.add((u + np.asarray(p, float)).reshape(-1, 3), f, m, g)
    def sheet(s, f, nu, nv, m, b=0.0, g=None, holes=None, flip=False):
        """cloth: f(u, v) -> points, u and v 0..1; holes(u, v) true = torn away"""
        u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); P = f(u, v); q = strip(nu, nv); q = q[:, ::-1] if flip else q
        if holes is not None: h = holes(u, v).ravel(); q = q[~h[q].any(1)]
        cl = lambda x: x(u, v).ravel() if callable(x) else x; s.add(P.reshape(-1, 3), q, m, cl(g), cl(b))
    def slab(s, f, nu, nv, t, m, g=None, b=0.0, flip=False):
        """a sheet with thickness t (closed)"""
        u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); P = f(u, v); n = unit(np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1))); q = strip(nu, nv); o = nu * nv; e = np.concatenate([np.arange(nv), np.arange(1, nu) * nv + nv - 1, (nu - 1) * nv + np.arange(nv - 2, -1, -1), np.arange(nu - 2, 0, -1) * nv]); e2 = np.roll(e, -1); side = np.stack([e2, e, e + o, e2 + o], 1); fs = np.concatenate([q, q[:, ::-1] + o, side[:, ::-1]]); cl = lambda x: np.tile(x(u, v).ravel(), 2) if callable(x) else x
        s.add(np.concatenate([(P + n * t / 2).reshape(-1, 3), (P - n * t / 2).reshape(-1, 3)]), fs[:, ::-1] if flip else fs, m, cl(g), cl(b))
    def coins(s, P, N, r, m='Gold', n=11, thick=.2):
        """many single coins: middle points, the way they look, size"""
        k = len(P); N = unit(N); x = unit(np.cross(N, np.where(np.abs(N[:, 2:]) < .9, A(0, 0, 1), A(1, 0, 0)))); y = np.cross(N, x); r = np.broadcast_to(np.asarray(r, float), (k,)); t = np.arange(n) * T / n; ring = lambda q, z: P[:, None] + (x[:, None] * np.cos(t)[None, :, None] + y[:, None] * np.sin(t)[None, :, None]) * (r * q)[:, None, None] + (N * (r * z)[:, None])[:, None]
        vs = np.concatenate([ring(1, -thick), ring(1, thick), ring(.76, thick * .55)], 1); j = np.arange(n); J = (j + 1) % n; q = np.concatenate([np.stack([j + a * n, J + a * n, J + a * n + n, j + a * n + n], 1) for a in range(2)]); c = np.arange(1, n - 1); tr = np.stack([0 * c, c, c + 1], 1) + 2 * n; o = (np.arange(k) * n * 3)[:, None, None]; g = np.repeat([s.r.uniform(.15, 1) for _ in range(k)], n * 3)
        s.add(vs.reshape(-1, 3), [], m, g); base = s.n - k * n * 3; [s.f.append(((q_[None] + o).reshape(-1, q_.shape[1]) + base, s.mat(m), True)) for q_ in (q, tr)]
    def gem(s, c, r, m, n=8, turn=None, g=None, tall=1.0):
        prof = [(.01, -.85 * tall), (1, 0), (.95, .1), (.6, .42), (.01, .42)]; a = np.arange(n) * T / n; u = np.array([[(cos(t) * x, sin(t) * x, z) for x, z in prof] for t in a]) * r; f = strip(n, 5, True); u = u.reshape(-1, 3) @ (np.eye(3) if turn is None else np.asarray(turn)).T + np.asarray(c, float); w = u[f].reshape(-1, 3); gg = np.repeat([s.r.uniform(.1, 1) for _ in range(len(f))], 4) if g is None else g; s.add(w, np.arange(len(w)).reshape(-1, 4), m, gg, 0, False)
    def rock(s, c, size, m='Rock', sub=2, g=None, b=0.0, rot=None):
        """a loose broken stone with sharp sides; sub 1 = pebble, 2 = stone, 3 = boulder"""
        bm = bmesh.new(); R = s.r; [bm.verts.new(unit([R.gauss(0, 1) for _ in range(3)]) * R.uniform(.85, 1.1)) for _ in range((7, 8, 15, 24)[min(3, sub)])]; h = bmesh.ops.convex_hull(bm, input=bm.verts[:]); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        if sub >= 2: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.05, segments=1, affect='EDGES'); bmesh.ops.triangulate(bm, faces=bm.faces[:])
        if sub >= 3: bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .25], cuts=2, use_grid_fill=True); bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.normal_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.verts.index_update(); p = np.array([v.co[:] for v in bm.verts]); f = np.array([[v.index for v in q.verts] for q in bm.faces]); bm.free(); o = np.array([R.uniform(-60, 60) for _ in range(3)])
        if sub >= 2: p = p * (1 + .07 * nz(p * 2.3 + o, 2) + (.05 * fbm(p * 5 + o, 4, 3) if sub > 2 else 0))[:, None]
        q = eul([R.uniform(0, 360) for _ in range(3)] if rot is None else rot); s.add(p * np.ones(3) * size @ q.T + np.asarray(c, float), f, m, g, b)
    # --- clay: many simple closed shapes melted into one carved body
    def sculpt(s, fill, voxel, m, tris=20000, smooth=4, bump=None, g=None, b=0.0, dark=1.0):
        """fill(pile) makes rough closed shapes; they become one skin. bump(p, n) = finer relief in metres"""
        k = Pile(s.seed + 5); fill(k); o = to_object('clay', k, False); bpy.context.view_layer.objects.active = o; md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = voxel; md.use_smooth_shade = True
        if smooth: q = o.modifiers.new('s', 'SMOOTH'); q.factor = .5; q.iterations = smooth
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; n = len(me.vertices)
        if bump: p = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', p); q = np.empty(n * 3, np.float32); me.vertices.foreach_get('normal', q); p = p.reshape(-1, 3).astype(float); q = q.reshape(-1, 3).astype(float); p = p + q * bump(p, q)[:, None]; me.vertices.foreach_set('co', p.astype(np.float32).ravel()); me.update()
        t = sum(len(f.vertices) - 2 for f in me.polygons)
        if t > tris: md = o.modifiers.new('d', 'DECIMATE'); md.ratio = tris / t; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        p = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', p); me.calc_loop_triangles(); f = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', f); bpy.data.objects.remove(o); s.add(p.reshape(-1, 3), f.reshape(-1, 3), m, g, b, True, dark)

def _flat(fs): return [np.asarray(f) for f in fs] if len({f.shape[1] for f in fs}) == 1 else _Many(fs)
class _Many(list): pass
_old_add = Pile.add
def _add(s, vs, fs, m, g=None, b=0.0, smooth=True, dark=1.0):
    """also takes a list of number tables with different side counts"""
    if isinstance(fs, _Many):
        n0 = s.n; _old_add(s, vs, np.zeros((0, 3), int), m, g, b, smooth, dark); flip = np.prod([np.linalg.det(M) for M, _, _ in s.stack]) < 0 if s.stack else False; k = s.mat(m); [s.f.append(((f[:, ::-1] if flip else f) + n0, k, smooth)) for f in fs]
    elif isinstance(fs, list) and fs and isinstance(fs[0], np.ndarray): _old_add(s, vs, np.concatenate(fs), m, g, b, smooth, dark)
    else: _old_add(s, vs, fs, m, g, b, smooth, dark)
Pile.add = _add

# ================================================================= mesh, shade, file, picture
def to_object(name, k, col=True):
    me = bpy.data.meshes.new(name); v = np.concatenate(k.v); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.astype(np.float32).ravel()); L = np.concatenate([f.ravel() for f, _, _ in k.f]); cnt = np.concatenate([np.full(len(f), f.shape[1]) for f, _, _ in k.f]); me.loops.add(len(L)); me.loops.foreach_set('vertex_index', L.astype(np.int32)); me.polygons.add(len(cnt)); me.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(cnt)[:-1]]).astype(np.int32))
    me.polygons.foreach_set('material_index', np.concatenate([np.full(len(f), m) for f, m, _ in k.f]).astype(np.int32)); me.polygons.foreach_set('use_smooth', np.concatenate([np.full(len(f), q) for f, _, q in k.f])); me.update(calc_edges=True); me.validate(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    if col: me.set_sharp_from_angle(angle=rad(k.sharp))
    return o
def gpu():
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'
    try: pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)
def bake_out(name, k, out, draft):
    t0 = time.time(); o = to_object(name, k); me = o.data; full = k.tris(); soft = np.zeros(k.n)
    for f, m, _ in k.f:
        if k.mats[m] in SOFT: soft[f.ravel()] = SOFT[k.mats[m]]
    gbd = np.stack([np.concatenate(q) for q in (k.g, k.b, k.d)] + [soft], 1).astype(np.float32); at = [me.attributes.new('v%d' % i, 'FLOAT', 'POINT') for i in range(4)]; [a.data.foreach_set('value', gbd[:, i].copy()) for i, a in enumerate(at)]
    if full > k.limit:   # keeps chips and edges, takes points out of the flat faces
        md = o.modifiers.new('d', 'DECIMATE'); md.ratio = k.limit / full; new = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = new; me = new; me.set_sharp_from_angle(angle=rad(k.sharp))
    [me.materials.append(show_mat(n)) for n in k.mats]; n = len(me.vertices); val = np.empty((n, 4), np.float32)
    for i in range(4): q = np.empty(n, np.float32); me.attributes['v%d' % i].data.foreach_get('value', q); val[:, i] = q
    [me.attributes.remove(me.attributes['v%d' % i]) for i in range(4)]; col = me.color_attributes.new('Col', 'BYTE_COLOR', 'POINT'); me.color_attributes.active_color = col; ao = np.ones(n, np.float32); sc = bpy.context.scene; gpu()
    if not draft:
        bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, k.low - .01)); pl = bpy.context.object; w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = k.reach; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; sc.cycles.samples = 40; sc.render.bake.target = 'VERTEX_COLORS'; bpy.ops.object.bake(type='AO'); a = np.empty(n * 4, np.float32); col.data.foreach_get('color', a); ao = a.reshape(-1, 4)[:, 0]; bpy.data.objects.remove(pl)
    c = np.stack([np.maximum(ao, val[:, 3]) * val[:, 2], val[:, 0], val[:, 1], np.ones(n)], 1).astype(np.float32); col.data.foreach_set('color', np.clip(c, 0, 1).ravel()); me.update()
    os.makedirs(out, exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; path = os.path.join(out, name + '.fbx')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, colors_type='LINEAR', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    lo = [min(b[i] for b in o.bound_box) for i in range(3)]; hi = [max(b[i] for b in o.bound_box) for i in range(3)]
    me.calc_loop_triangles(); print(f'PIECE {name}: {len(me.loop_triangles)} triangles{" (from %d)" % full if full > k.limit else ""}, size {o.dimensions.x:.2f} x {o.dimensions.y:.2f} x {o.dimensions.z:.2f}, from {lo[0]:.2f} {lo[1]:.2f} {lo[2]:.2f} to {hi[0]:.2f} {hi[1]:.2f} {hi[2]:.2f}, {os.path.getsize(path) // 1024} KB, {",".join(k.mats)}, ao {ao.mean():.2f}, {time.time() - t0:.0f} s', flush=True); return o

_SHOWN = {}
def show_mat(n):
    """close to what Carved.shader does: photo from three sides x tint by G x corner shade by R"""
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; ln = nt.links.new; b = N['Principled BSDF']; t1, t2, photo, scale, sm, glow = LOOK[n]; t1, t2 = [[((q + .055) / 1.055) ** 2.4 for q in t] for t in (t1, t2)]; m.diffuse_color = (*[min(1, c) for c in t1], 1); at = N.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; sep = N.new('ShaderNodeSeparateColor'); ln(at.outputs[0], sep.inputs[0])
    def mix(kind, a, c, f=1.0):
        x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = kind; x.clamp_result = False
        for i, q in ((0, f), (6, a), (7, c)):
            if hasattr(q, 'links') or hasattr(q, 'is_linked'): ln(q, x.inputs[i])
            else: x.inputs[i].default_value = q if i == 0 or len(q) == 4 else (*q, 1)
        return x.outputs[2]
    def rng(v, a, c, lo=0, hi=1): r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = lo; r.inputs[2].default_value = hi; r.inputs[3].default_value = a; r.inputs[4].default_value = c; ln(v, r.inputs[0]); return r.outputs[0]
    G = sep.outputs[1]; c = mix('MIX', t1, t2, G); c = mix('MULTIPLY', c, rng(G, .72, 1.22)); ao = rng(sep.outputs[0], .1, 1, 0, .4); c = mix('MULTIPLY', c, mix('MIX', (.3, .26, .2), (1, 1, 1), ao))
    if photo:
        tex = N.new('ShaderNodeTexImage'); tex.image = bpy.data.images.load(os.path.join(GAME, 'Assets', 'ThirdParty', 'ambientcg-' + photo, photo + '_2K-JPG_Color.jpg'), check_existing=True); tex.projection = 'BOX'; tex.projection_blend = .25; co = N.new('ShaderNodeNewGeometry'); vm = N.new('ShaderNodeVectorMath'); vm.operation = 'MULTIPLY_ADD'; ln(co.outputs['Position'], vm.inputs[0]); vm.inputs[1].default_value = [scale] * 3; off = N.new('ShaderNodeCombineXYZ'); fl = N.new('ShaderNodeMath'); fl.operation = 'FLOOR'; ln(rng(G, 0, 37), fl.inputs[0]); [ln(rng(fl.outputs[0], 0, 37 * f, 0, 37), off.inputs[i]) for i, f in enumerate((.37, .61, .53))]; ln(off.outputs[0], vm.inputs[2]); ln(vm.outputs[0], tex.inputs[0]); hs = N.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = .65; hs.inputs['Value'].default_value = 2; ln(tex.outputs[0], hs.inputs['Color']); c = mix('MULTIPLY', c, hs.outputs[0]); bp = N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .5; bp.inputs['Distance'].default_value = .04; ln(tex.outputs[0], bp.inputs['Height']); ln(bp.outputs[0], b.inputs['Normal'])
    ln(c, b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1 - sm
    if glow: ln(c, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow if glow < 1 else 1.6
    return m
def stage(size, light=1.0):
    sc = bpy.context.scene; gpu(); bpy.ops.mesh.primitive_plane_add(size=size * 8, location=(0, 0, -.004)); g = bpy.context.object; gm = bpy.data.materials.new('ground'); gm.use_nodes = True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.13, .115, .095, 1); gm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .95; g.data.materials.append(gm)
    w = bpy.data.worlds.new('sky'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value = (.4, .47, .62, 1); bg.inputs[1].default_value = .55 * light; l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = 4.2 * light; l.data.color = (1, .83, .62); l.data.angle = .02; l.rotation_euler = (rad(46), 0, rad(-72)); sc.collection.objects.link(l); return g
def camera(mid, dist, pitch=46, yaw=-38, fov=30):
    sc = bpy.context.scene; cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.angle = rad(fov); cd.clip_end = 900; cd.clip_start = .02; cam.rotation_euler = (rad(90 - pitch), 0, rad(yaw)); cam.location = V(mid) + cam.rotation_euler.to_matrix() @ V((0, 0, dist)); return cam
def snap(path, w, h, samples=24): sc = bpy.context.scene; sc.render.resolution_x = w; sc.render.resolution_y = h; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.render.image_settings.file_format = 'JPEG' if path.endswith('jpg') else 'PNG'; sc.render.filepath = path; os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.render.render(write_still=True)
def man(at):
    """the hero, 1.8 m, only to see the size"""
    k = Pile(3); [k.tube(p, r, 'Linen', 10, .8) for p, r in (([(-.12, 0, 0), (-.11, 0, .9)], [.07, .1]), ([(.12, 0, 0), (.11, 0, .9)], [.07, .1]), ([(0, 0, .85), (0, 0, 1.2), (0, 0, 1.48)], [.17, .2, .14]), ([(-.24, 0, 1.42), (-.32, -.04, .85)], [.07, .045]), ([(.24, 0, 1.42), (.32, -.04, .85)], [.07, .045]))]; k.ball((0, 0, 1.66), .13, 'Linen', 12, .8); o = to_object('man', k); m = bpy.data.materials.new('man'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.05, .35, .6, 1); o.data.materials.append(m); o.location = at
def sheet(name, names, src, pics, width, gap, res=(1700, 1000), hero=True, fov=30, back=None):
    """all pieces of a group in rows, seen from the game camera, read back from the files"""
    bpy.ops.wm.read_factory_settings(use_empty=True); objs = []; _SHOWN.clear()
    for n in names:
        p = os.path.join(src, n + '.fbx')
        if not os.path.exists(p): print('missing', n); continue
        bpy.ops.import_scene.fbx(filepath=p); o = bpy.context.selected_objects[0]; bpy.ops.object.transform_apply(location=False, rotation=True, scale=True); bpy.context.view_layer.update()
        for i, m in enumerate(o.data.materials): o.data.materials[i] = _mat(m.name.split('.')[0])
        bb = np.array([o.matrix_world @ V(q) for q in o.bound_box]); low = bb.min(0)[2]; up = -low if low < -1 or (np.ptp(bb[:, 2]) < .4 and low < -.1) else 0; o.location.z += up; bb[:, 2] += up; objs.append((n, o, bb.min(0), bb.max(0)))
    view = eul((0, 0, -38)); x = y = 0; row = 0; far = []
    for n, o, lo, hi in objs:   # rows run along the picture
        w = (hi - lo)[0] * .8 + (hi - lo)[1] * .62 + gap; d = (hi - lo)[1] * .8 + (hi - lo)[0] * .62 + (hi - lo)[2] * .6 + gap
        if x > 0 and x + w > width: x = 0; y -= row; row = 0
        c = view @ A(x + w / 2, y, 0) - A((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, 0); o.location = o.location + V(c); far.append((x, x + w, y - d / 2, y + d / 2, hi[2])); x += w; row = max(row, d)
    x0 = min(f[0] for f in far); y0 = min(f[2] for f in far); bpy.context.view_layer.update(); pts = [np.array(o.matrix_world @ V(q)) for _, o, _, _ in objs for q in o.bound_box]
    if hero: h = view @ A(x0 - .7, y0 + .7, 0); man(h); pts += [h + (a, b, c) for a in (-.4, .4) for b in (-.4, .4) for c in (0, 1.85)]
    pts = np.array(pts); stage(np.ptp(pts[:, :2], 0).max()); R = np.array(Euler((rad(44), 0, rad(-38))).to_matrix()); q = pts @ R; c = (q.min(0) + q.max(0)) / 2; tx = math.tan(rad(fov / 2)); ty = tx * res[1] / res[0]
    for _ in range(4): d = max(max(np.abs(q[:, 0] - c[0]) / tx + q[:, 2] - c[2]), max(np.abs(q[:, 1] - c[1]) / ty + q[:, 2] - c[2])); f = 1 / (d - (q[:, 2] - c[2])); u, v = (q[:, 0] - c[0]) * f, (q[:, 1] - c[1]) * f; c = c + A((u.max() + u.min()) / 2 * d, (v.max() + v.min()) / 2 * d, 0)
    camera(R @ c, d * 1.05, fov=fov); snap(os.path.join(pics, name + '.jpg'), *res); print('SHEET', name, flush=True)
def _mat(n):
    if n not in _SHOWN: _SHOWN[n] = show_mat(n)
    return _SHOWN[n]
def close_up(name, o, pics, pitch=40, yaw=-32):
    bb = np.array([q[:] for q in o.bound_box]); size = np.linalg.norm(bb.max(0) - bb.min(0)); stage(size); camera((bb.max(0) + bb.min(0)) / 2, size * 1.62, pitch, yaw, 34); bpy.data.objects['Plane'].location.z = (bb.min(0)[2] if bb.min(0)[2] < -1 else 0) - .004; snap(os.path.join(pics, 'one', name + '.jpg'), 900, 900)
def main(pieces, groups, models, pics, widths, reach=None, limit=None):
    draft = '--draft' in ARGS; out = os.path.join(pics, 'draft') if draft else models; asked = [a for a in ARGS if not a.startswith('--')]
    if '--sheet' in ARGS:
        for g in asked or list(groups):
            try: sheet(g, groups[g], out, pics, *widths[g])
            except Exception: import traceback; print('FAILED sheet', g); traceback.print_exc(limit=-3)
        return
    for n in [q for a in asked or list(groups) for q in groups.get(a, [a])]:
        try:
            bpy.ops.wm.read_factory_settings(use_empty=True); k = Pile(sum(map(ord, n))); k.reach = reach or k.reach; k.limit = limit or k.limit; pieces[n](k); o = bake_out(n, k, out, draft)
            if '--pic' in ARGS: close_up(n, o, pics)
        except Exception: import traceback; print('FAILED', n); traceback.print_exc(limit=-4)

# ================================================================= shared small things (homeware uses them too)
def flame(k, at, h=.12, g=.5):
    """a candle flame: three thin tongues"""
    at = np.asarray(at, float); k.tube(at + spline([(0, 0, 0), (h * .04, 0, h * .3), (-h * .04, 0, h * .65), (h * .03, 0, h)], 7), h * np.array([.08, .17, .2, .17, .11, .05, .004]), 'Fire', 7, g)
def candle(k, at, r, h, lit=True, drips=6):
    """melted candle: wavy rim, hollow top, wax running down"""
    R = k.r; at = np.asarray(at, float); o = R.uniform(0, 90); low = R.uniform(.02, .3) * min(h, r * 5); a = np.arange(14) * T / 14; rim = np.array([1 + .0 * x for x in a]); prof = [(1.25, 0), (1.06, .05), (1, .3), (1.02, .7), (.99, .95), (.9, 1.0), (.62, .985), (.3, .95), (.01, .94)]; P = np.empty((14, len(prof), 3)); w = nz(np.stack([np.cos(a) * 1.4, np.sin(a) * 1.4, a * 0 + o], 1), 2)
    for j, (q, z) in enumerate(prof): e = r * q * (1 + .06 * nz(np.stack([np.cos(a) * 2, np.sin(a) * 2, a * 0 + z * 3 + o], 1), 4)); P[:, j] = np.stack([np.cos(a) * e, np.sin(a) * e, h * z - low * np.clip(w, 0, 1) * (z > .8)], 1)
    g = R.uniform(.35, 1); k.net(P + at, 'Wax', True, g=g)
    for _ in range(drips):
        t = R.uniform(0, T); L = h * R.uniform(.25, .95); top = h * .97 - low * .4; z = np.linspace(top, max(0, top - L), 6); e = r * (1.0 + .05 * R.random()); q = np.stack([np.cos(t + z * 0) * e, np.sin(t + z * 0) * e, z], 1); q[0, :2] *= .8; k.tube(q + at, r * np.array([.12, .2, .17, .16, .2, .26]), 'Wax', 6, g + .1)
    if lit: k.tube([at + (0, 0, h * .93 - low * .2), at + (.1 * r, 0, h + r * .5)], r * .07, 'Iron', 5, .2); flame(k, at + (0, 0, h + r * .35), min(.16, max(.05, r * 2.4)))
def goblet(k, at, h, m='Gold', rot=(0, 0, 0), gems='Ruby'):
    with k.at(at, rot, h): k.lathe([(.3, 0), (.31, .03), (.25, .07), (.1, .12), (.06, .2), (.11, .27), (.06, .33), (.07, .42), (.2, .5), (.3, .66), (.32, .85), (.34, 1), (.315, 1.0), (.29, .85), (.26, .66), (.12, .54), (.01, .52)], m=m, n=20, g=.7); [k.gem((cos(a) * .3, sin(a) * .3, .72), .055, gems, 6, look((cos(a), sin(a), 0)), .6) for a in np.arange(6) * T / 6]; k.ring((0, 0, .6), .272, .018, m, 20, 5, .4); k.ring((0, 0, .9), .335, .014, m, 20, 5, .4)
def skull(k, at, s=1.0, rot=(0, 0, 0), m='Bone', jaw=True):
    """a human skull, .22 m tall at s = 1, looks to -Y"""
    def f(q):
        q.ball((0, .02, .145), (.075, .092, .078), m, 18); q.ball((0, -.045, .115), (.058, .045, .05), m, 14); q.ball((0, -.066, .065), (.036, .03, .03), m, 12); [q.ball((x * .052, -.052, .095), (.022, .028, .018), m, 10) for x in (-1, 1)]; q.tube([(-.055, -.078, .137), (0, -.09, .142), (.055, -.078, .137)], .013, m, 8); [q.tube([(x * .062, -.04, .09), (x * .074, .0, .1), (x * .07, .03, .11)], .009, m, 6) for x in (-1, 1)]
        if jaw: q.tube(spline([(-.058, .015, .085), (-.055, -.0, .035), (-.03, -.07, .012), (0, -.083, .01), (.03, -.07, .012), (.055, 0, .035), (.058, .015, .085)], 16), .013, m, 7)
    def bump(p, n): d = 0; [d := d - e * np.exp(-(np.linalg.norm((p - c) / w, axis=1) ** 4)) for c, w, e in ((A(-.029, -.095, .113), A(.019, .04, .017), .034), (A(.029, -.095, .113), A(.019, .04, .017), .034), (A(0, -.1, .083), A(.0095, .03, .014), .022))]; return d
    with k.at(at, rot, s): k.sculpt(f, .0052, m, 1500, 2, bump, g=.75, dark=1); [k.box((.0085 * (i - 2.5), -.094 + .0016 * (i - 2.5) ** 2, .047), (.0072, .008, .013), m, g=.95) for i in range(6)]; jaw and [k.box((.0085 * (i - 2.5), -.09 + .0016 * (i - 2.5) ** 2, .029), (.0072, .008, .012), m, g=.9) for i in range(6)]
def bone(k, a, b, r, m='Bone', g=None):
    a = np.asarray(a, float); b = np.asarray(b, float); d = unit(b - a); sd = unit(np.cross(d, A(.3, .2, 1))); g = k.r.uniform(.3, 1) if g is None else g; k.tube(np.linspace(a, b, 7) + np.outer(np.sin(np.linspace(0, pi, 7)), sd) * r * .5, r * np.array([1.15, .8, .62, .58, .62, .8, 1.15]), m, 8, g); [k.ball(p + sd * r * .62 * q, r * .85, m, 8, g) for p in (a, b) for q in (-1, 1)]
def sword(k, at, L=1.0, rot=(0, 0, 0), m='Steel', hilt='Gold', broken=False):
    """point along +Z, grip end at the bottom"""
    with k.at(at, rot, L):
        z = np.linspace(.24, .7 if broken else 1.0, 9); w = np.interp(z, [.24, .85, .95, 1], [.034, .026, .018, .001]); P = np.stack([np.stack([x * w, y * (.0085 + 0 * w) * (w / .034), z], 1) for x, y in ((-1, 0), (-.45, -.7), (0, -.35), (.45, -.7), (1, 0), (.45, .7), (0, .35), (-.45, .7))]); k.net(P, m, True, g=np.repeat(np.array([[.2], [.9], [.3], [.75], [.2], [.8], [.3], [.9]]), 9, 1), smooth=False)
        k.tube(spline([(-.13, 0, .27), (-.07, 0, .238), (0, 0, .235), (.07, 0, .238), (.13, 0, .27)], 11), [.014, .011, .012, .013, .017, .019, .017, .013, .012, .011, .014], hilt, 8, .6); k.ball((0, 0, .06), .027, hilt, 10, .7); k.tube([(0, 0, .08), (0, 0, .15), (0, 0, .23)], [.013, .017, .014], 'Leather', 8, .5); [k.ring((0, 0, .09 + .017 * i), .016, .0035, 'Leather', 10, 5, .9) for i in range(8)]
def rope(k, pts, r, m='Linen', turns=None, n=None):
    """three strands laid round each other"""
    p = np.asarray(pts, float); L = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); n = n or max(8, int(L / r / 1.6)); q = spline(p, n) if len(p) > 2 else np.linspace(p[0], p[1], n); d = unit(np.gradient(q, axis=0)); u = unit(np.cross(d, A(.13, .21, 1))); w = np.cross(d, u); t = np.linspace(0, (turns or L / r / 7) * T, n)
    for i in range(3): a = t + i * T / 3; k.tube(q + (u * np.cos(a)[:, None] + w * np.sin(a)[:, None]) * r * .52, r * .56, m, 5, .35 + .2 * i)
def sack_round(a, z, o): return 1 + .05 * nz(np.stack([np.cos(a) * 3, np.sin(a) * 3, z * 3 + o], -1))
def chest(k, at, w=1.0, rot=(0, 0, 0), open_=70, fill=True):
    """wooden chest, iron bands with rivets, round lid on a hinge; w = its length"""
    R = k.r
    with k.at(at, rot, w):
        for i in range(4):
            z = .03 + .1 * i; [k.plank((-.5, y, z + .05), (.5, y, z + .05), .096, .035, up=(0, y, 0), fine=.035) for y in (-.27, .27)]; [k.plank((x, -.26, z + .05), (x, .26, z + .05), .096, .035, up=(x, 0, 0), fine=.035) for x in (-.485, .485)]
        k.box((0, 0, .03), (.96, .52, .03), 'Wood', g=.2); band = lambda x: [k.block((x, y * 1.02, .22), (.07, .02, .44), 'Iron', bev=.006, cell=.1, chip=.3, rough=.002) for y in (-.295, .295)]; [band(x) for x in (-.42, 0, .42)]; k.rivets([(x + d, -.312, z) for x in (-.42, 0, .42) for d in (-.02, .02) for z in (.05, .16, .28, .4)], .011, n=6); [k.block((0, y, .425), (1.02, .02, .045), 'Iron', bev=.006, cell=.15, rough=.002) for y in (-.297, .297)]; [k.ring((x * .53, 0, .27), .07, .011, 'Iron', 16, 6, .5, look((1, 0, 0))) for x in (-1, 1)]
        k.block((0, -.32, .37), (.13, .03, .15), 'Gold', bev=.01, cell=.06, rough=.002); k.ball((0, -.337, .385), .016, 'Void', 8)
        if fill: k.add(*_mound(.47, .25, lambda x, y: .4 + .1 * np.exp(-(x * x * 5 + y * y * 14)) + .012 * nz(np.stack([x * 30, y * 30, x * 0], -1))), 'Gold', .25); n = 70; P = np.array([(R.uniform(-.44, .44), R.uniform(-.23, .23), 0) for _ in range(n)]); P[:, 2] = .415 + .1 * np.exp(-(P[:, 0] ** 2 * 5 + P[:, 1] ** 2 * 14)); k.coins(P, np.array([(R.gauss(0, .5), R.gauss(-.1, .5), 1) for _ in range(n)]), .036, n=10)
        with k.at((0, .29, .45), (-open_, 0, 0)):
            for i in range(7): a0 = pi * i / 7; a1 = pi * (i + 1) / 7; p = lambda a: (-.29 - .29 * cos(a), .2 * sin(a)); am = (a0 + a1) / 2; y, z = p(am); (y0, z0), (y1, z1) = p(a0), p(a1); k.plank((-.5, y, z), (.5, y, z), math.hypot(y1 - y0, z1 - z0) * 1.04, .03, up=(0, -cos(am) * .2, sin(am) * .29), fine=.03)
            for x in (-.42, 0, .42): t = np.linspace(0, pi, 11); q = np.stack([t * 0 + x, -.29 - .312 * np.cos(t), .222 * np.sin(t)], 1); k.tube(q, .034, 'Iron', 6, .5, flat=.32, up=(1, 0, 0)); k.rivets([q[i] * (1, 1, 1.03) for i in range(1, 10, 2)], .01, out=(0, -.2, 1), n=6)
            for x in (-.49, .49): t = np.linspace(0, pi, 12); k.add([(x, -.29 - .285 * cos(a), .19 * sin(a)) for a in t], [tuple(range(12)) if x < 0 else tuple(range(12))[::-1]], 'Wood', .4, smooth=False)
def _mound(rx, ry, f, nu=30, nv=22): u, v = np.meshgrid(np.linspace(-rx, rx, nu), np.linspace(-ry, ry, nv), indexing='ij'); return np.stack([u, v, f(u, v)], -1).reshape(-1, 3), strip(nu, nv)
def bump2(X, Z, pts, r, h=1.0, soft=2.0):
    """relief of a line with thickness: pts (x, z), r one per point"""
    p = np.asarray(pts, float); r = np.broadcast_to(np.asarray(r, float), (len(p),)); o = np.zeros_like(X)
    for i in range(max(1, len(p) - 1)):
        a = p[i]; b = p[min(i + 1, len(p) - 1)]; d = b - a; L = max(d @ d, 1e-9); t = np.clip(((X - a[0]) * d[0] + (Z - a[1]) * d[1]) / L, 0, 1); q = np.hypot(X - a[0] - d[0] * t, Z - a[1] - d[1] * t) / (r[i] + (r[min(i + 1, len(p) - 1)] - r[i]) * t); o = np.maximum(o, np.clip(1 - q ** soft, 0, 1) ** .5)
    return o * h

# ================================================================= the pieces (front = -Y)
def damp(x, z): return max(0, .45 - z * .12)            # moss sits low
def slit(k, x, z0, z1, y, w=.16, back=.55):
    """arrow slit with a frame of worked stone; the hole itself is left open in rows()"""
    h = z1 - z0; [k.block((x + q * (w / 2 + .13), y + .12, z0 + h * (i + .5) / 3), (.24, .4, h / 3 - .02), 'Trim', bev=.04, chip=1.4) for q in (-1, 1) for i in range(3)]; k.block((x, y + .1, z1 + .13), (.86, .44, .25), 'Trim', bev=.04, chip=2); k.block((x, y + .04, z0 - .1), (.92, .56, .2), 'Trim', bev=.05, chip=2, rot=(6, 0, 0)); k.box((x, y + back, (z0 + z1) / 2), (.7, .1, h + .1), 'Void', g=0)
def slot(*gaps): return lambda z: [(x - .3, x + .3) for x, z0, z1 in gaps if z0 - .12 < z < z1 + .2]
def merlons(k, xs, w, z, h, y, deep=.55, m='Stone', worn=.12):
    """teeth of the wall, each of a few blocks with a sloped cap"""
    for x in xs:
        c = h * k.r.uniform(1 - worn * 2, 1); k.rows(x - w / 2, x + w / 2, z, z + c - .2, y, deep, m, .42, skip='', out=.01, b=.15); k.block((x, y + deep / 2, z + c - .1), (w + .12, deep + .14, .2), 'Trim', bev=.07, chip=2.5, cell=.16, rough=.02, b=.35); k.block((x, y + deep / 2, z + c + .04), (w - .2, deep - .16, .12), 'Trim', bev=.05, chip=1, b=.35)
def corbels(k, xs, y, z, out=.42, m='Trim'):
    for x in xs: [k.block((x, y - out * (.25 + .5 * i / 2) + .12, z + .17 * i + .085), (.24, .34 + out * i / 2, .165), m, bev=.045, chip=.8, cell=.18) for i in range(3)]
def bend_round(R): return lambda p: np.stack([np.sin(p[:, 0] / R) * (R - p[:, 1]), -np.cos(p[:, 0] / R) * (R - p[:, 1]), p[:, 2]], 1)
def rubble(k, at, spread, n, size=(.1, .4), m='Stone', b=.2):
    at = np.asarray(at, float)
    for i in range(n):
        s = k.r.uniform(*size) * (.5 + .5 * k.r.random()); p = at + (k.r.gauss(0, spread[0]), k.r.gauss(0, spread[1]), s * .2)
        if k.r.random() < .45: k.block(p, (s * 1.7, s * 1.1, s), m, rot=(k.r.uniform(-25, 25), k.r.uniform(-25, 25), k.r.uniform(0, 360)), chip=3, bev=.04, cell=.2, rough=.03, b=b)
        else: k.rock(p, (s * .8, s * .65, s * .5), m, 2, b=b)
def torch(k, at, s=1.0):
    """iron basket on the wall with fire"""
    with k.at(at, size=s):
        k.block((0, .02, -.1), (.16, .06, .5), 'Iron', bev=.015, cell=.1, rough=.004); k.rivets([(0, -.01, .1), (0, -.01, -.3)], .022); k.tube(spline([(0, 0, -.25), (0, -.18, -.3), (0, -.36, -.18), (0, -.38, .02)], 9), .028, 'Iron', 7, .5); c = A(0, -.38, 0); k.lathe([(.02, 0), (.12, .03), (.17, .12), (.14, .12), (.02, .06)], c, 'Iron', 12, .4)
        for a in np.arange(8) * T / 8: k.tube(c + [(cos(a) * .15, sin(a) * .15, .1), (cos(a) * .19, sin(a) * .19, .25), (cos(a) * .23, sin(a) * .23, .36)], [.012, .012, .004], 'Iron', 5, .5)
        k.ring(c + (0, 0, .24), .19, .012, 'Iron', 16, 5); [k.rock(c + (k.r.uniform(-.09, .09), k.r.uniform(-.09, .09), .12), (.05, .05, .04), 'Ember', 1) for _ in range(5)]
        for i in range(6): a = i * 2.4; q = .02 + .02 * i; k.tube(c + spline([(cos(a) * q, sin(a) * q, .1), (cos(a) * q * 1.4, sin(a) * q * 1.4, .26), (cos(a + .5) * q * .5, sin(a + .5) * q * .5, .55 - .04 * i)], 6), [.05, .075, .065, .04, .02, .002], 'Fire', 6, .3 + .1 * i)

# ---------------------------------------------------------------- walls
def wall_face(k, y=-.7, holes=None, top=None, x0=-2, x1=2, z1=5.6, miss=0.0, sh=.34, **kw):
    k.rows(x0, x1, 0, .95, y - .16, .6, course=.48, ratio=1.9, shift=sh, b=.5, top=top, chip=1.8, out=.04, hole=holes, miss=miss, **kw); k.rows(x0, x1, .95, 1.15, y - .12, .5, 'Trim', .2, 5, shift=sh, b=.35, top=top, bev=.07); k.rows(x0, x1, 1.15, z1, y, .45, course=.5, shift=sh, hole=holes, top=top, b=damp, chip=1.3, miss=miss, out=.03, **kw)
def ends(k, half, y0, y1, z1, top=None, x=1.98, course=.52):
    """closes both ends of a wall with real stones (hidden when the next piece stands there)"""
    for q in (-1, 1):
        with k.at((q * x, (y0 + y1) / 2, 0), (0, 0, 90 * q)): k.rows(-(y1 - y0) / 2, (y1 - y0) / 2, 0, z1, 0, .3, course=course, b=damp, cell=.3, chip=1.5, top=(lambda _: top(q * x)) if top else None)
@piece('walls')
def wall_4m(k):
    h = slot((0, 2.5, 3.7)); wall_face(k, holes=h); slit(k, 0, 2.5, 3.7, -.7); k.core(-1.95, 1.95, 0, 5.55, -.62, .62, h); ends(k, 2, -.6, .6, 5.55)
    with k.at(rot=(0, 0, 180)): k.rows(-2, 2, 0, 5.6, -.7, .4, course=.55, shift=-.34, b=damp, cell=.32)
    # the walk on top stands out over corbels
    corbels(k, [-1.75, -1.25, -.75, -.25, .25, .75, 1.25, 1.75], -.7, 5.05); k.rows(-2, 2, 5.56, 5.76, -1.16, 1.0, 'Trim', .2, 5, bev=.05, chip=1.5); k.rows(-2, 2, 5.6, 5.74, -.2, .98, 'Floor', .14, 6, skip='-z', b=.3, cell=.3); merlons(k, (-1, 1), 1.16, 5.76, 1.24, -1.12); k.rows(-2, 2, 5.76, 6.16, -1.1, .5, course=.4, shift=.34, skip='', b=.2)
    # iron ring for a banner, a beam hole, a patch of small stones
    for x in (-1.25, 1.25): k.block((x, -.72, 4.55), (.2, .1, .2), 'Iron', bev=.02, cell=.1, rough=.004); k.ring((x, -.8, 4.42), .13, .02, 'Iron', 18, 7, .5, look((0, -1, .25)))
    [k.block((x, -.95, 4.1), (.18, .7, .18), 'Wood', chip=2, grain=.008, bev=.015, cells=(.05, .2, .05)) for x in (-.9, .9)]
@piece('walls')
def wall_ruined(k):
    n = lambda x: 4.1 + 1.5 * sin(x * 1.1 + 2.2) + .9 * float(nz(A(x * 1.7, 3, 1), 4)) - max(0, 1.5 - abs(x - .75) * 1.4); wall_face(k, top=n, miss=.035, skip=''); ends(k, 2, -.55, .55, 5.6, n); k.core(-1.95, 1.95, 0, 5.6, -.6, .6, top=lambda x: n(x) - .12, step=.4)
    with k.at(rot=(0, 0, 180)): k.rows(-2, 2, 0, 5.6, -.7, .4, course=.55, shift=-.34, b=damp, cell=.3, top=lambda x: n(-x) + .1, miss=.03, skip='')
    for i in range(52): x = k.r.uniform(-1.95, 1.95); y = k.r.uniform(-.5, .55); s = k.r.uniform(.1, .24); k.rock((x, y, n(x) + s * .1 + .1), (s * 1.2, s, s * .7), 'Stone', 2, b=.5)   # the filling of the wall lies open
    rubble(k, (.4, -1.5, 0), (.75, .35), 20, (.12, .42), b=.35); rubble(k, (-.2, 1.2, 0), (.8, .3), 7, (.12, .36), b=.35)
    [k.beam((x, -.5, z), (x + .1, -1.5 - .3 * q, z - .1 + q * .1), .17, chip=3) for x, z, q in ((-1.35, 3.2, 1), (1.5, 2.9, 0))]
@piece('walls')
def wall_low(k):
    k.rows(-2, 2, 0, .86, -.36, .4, course=.42, shift=.3, b=.5, chip=1.6); k.core(-1.95, 1.95, 0, .84, -.3, .3); ends(k, 2, -.3, .3, .84, course=.42)
    with k.at(rot=(0, 0, 180)): k.rows(-2, 2, 0, .86, -.36, .4, course=.42, shift=-.3, b=.5, chip=1.4)
    x = -2
    for w in (1.05, .85, 1.15, .95): k.block((x + w / 2, k.r.uniform(-.02, .02), .98), (w - .02, .9, .25), 'Trim', bev=.08, chip=3.5, cell=.13, rough=.02, rot=(0, k.r.uniform(-.8, .8), k.r.uniform(-1.5, 1.5)), b=.4, wear=1); x += w
    rubble(k, (.9, -.7, 0), (.5, .15), 6, (.08, .2), b=.4)
@piece('walls')
def claw_marks(k):
    """three claws tore this wall open"""
    top = lambda x: 4.7 + .7 * sin(x * 1.3 + 1) - 1.6 * math.exp(-(x - 1.6) ** 2 * 2.2); c = [([(-1.5 + .95 * i + d, z) for d, z in ((0, 4.7 - .15 * i), (.18, 3.6), (.5, 2.4), (1.0, 1.1 + .2 * i))], [.12, .23, .21, .04]) for i in range(3)]
    def dent(p): X, Z = p[:, 0], p[:, 2]; d = sum(bump2(X, Z, q, r, .5, 1.6) for q, r in c); lip = sum(bump2(X, Z, q, np.array(r) * 1.65, .09) for q, r in c); f = np.clip((.2 - p[:, 1]) / .6, 0, 1); p = p.copy(); p[:, 1] += np.where(d > 0, d * (1 + .25 * nz(p * 9, 3)), -lip * (.6 + .8 * nz(p * 6, 5))) * f; return p
    k.rows(-2, 2, 0, .9, -.6, .8, course=.46, shift=.3, b=.45, top=top, chip=1.6, dent=dent, cells=(.12, .3, .1)); k.rows(-2, 2, .9, 5.6, -.5, .75, course=.5, shift=.3, b=damp, top=top, chip=1.3, dent=dent, cells=(.075, .25, .075), out=.03, gap=.024, skip=''); ends(k, 2, -.1, .5, 5.6, top); k.core(-1.95, 1.95, 0, 5.6, .06, .45, top=lambda x: top(x) - .1, g=.02, step=.4)
    with k.at(rot=(0, 0, 180)): k.rows(-2, 2, 0, 5.6, -.55, .35, course=.55, shift=-.3, b=damp, cell=.32, top=lambda x: top(-x), skip='')
    for i in range(30): x = k.r.uniform(-1.9, 1.9); s = k.r.uniform(.1, .22); k.rock((x, k.r.uniform(-.2, .4), top(x) + s * .1), (s * 1.2, s, s * .7), 'Stone', 2, b=.45)
    rubble(k, (.7, -1.25, 0), (.8, .3), 22, (.08, .34)); claw = spline([(0, 0, 0), (.22, 0, .1), (.45, 0, .04), (.62, 0, -.13)], 16)
    with k.at((-.95, -1.35, .16), (10, 0, 215), 1.15): k.tube(claw, np.interp(np.linspace(0, 1, 16), [0, .1, .4, 1], [.1, .125, .095, .004]), 'Bone', 14, np.linspace(.2, .95, 16), shape=lambda t: 1 + .05 * np.cos(t * 5))   # one claw broke off
# ---------------------------------------------------------------- towers and gate
@piece('towers')
def corner_tower(k):
    R0 = 3.3; h = lambda z: [(x - .3, x + .3) for x, a, b in SL if a - .12 < z < b + .2]; SL = [(R0 * a, z, z + 1.2) for a, z in ((-1.1, 2.6), (.2, 4.6), (1.3, 2.9), (-.55, 6.6), (.95, 6.9), (2.4, 5.0))]
    with k.at(bend=bend_round(R0 + .28)): W = pi * (R0 + .28); k.rows(-W, W, 0, 1.3, 0, .6, course=.62, ratio=2.0, b=.5, cells=(.34, .5, .3), chip=1.6, out=.04)
    with k.at(bend=bend_round(R0 + .18)): W = pi * (R0 + .18); k.rows(-W, W, 1.3, 1.52, 0, .5, 'Trim', .22, 5.5, bev=.08, cells=(.4, .5, .2), b=.4)
    with k.at(bend=bend_round(R0)):
        W = pi * R0; k.rows(-W, W, 1.52, 8.7, 0, .5, course=.62, ratio=1.8, hole=h, b=damp, cells=(.36, .5, .3), chip=.9, out=.03); [slit(k, x, a, b, 0) for x, a, b in SL]; k.rows(-W, W, 8.7, 8.95, -.08, .5, 'Trim', .25, 5, bev=.07, cells=(.4, .5, .2))
    k.lathe([(R0 - .1, 0), (R0 - .1, 11.2), (0, 11.2)], m='Stone', n=40, g=.08, dark=.75)
    Rc = 3.85
    with k.at(bend=bend_round(Rc)): W = pi * Rc; n = 22; corbels(k, [-W + 2 * W * (i + .5) / n for i in range(n)], .48, 8.95, .5); k.rows(-W, W, 9.48, 9.7, -.04, 1.3, 'Trim', .22, 4.5, bev=.06, cells=(.4, .7, .2)); k.rows(-W, W, 9.7, 10.35, 0, .5, course=.33, ratio=2.3, skip='', cells=(.4, .5, .3)); n = 11; merlons(k, [-W + 2 * W * (i + .5) / n for i in range(n)], 1.22, 10.35, 1.3, 0, .5)
    # the slate roof, a hole burned in it
    a0, a1, z0, z1, r0 = -.25, .75, 10.3, 14, 3.1; hole = lambda a, t: abs((a - .3 + pi) % T - pi) / .42 + abs(t - .42) / .3 < 1 + .3 * float(nz(A(a * 6, t * 9, 0), 3))
    for i in range(12): a = i * T / 12; k.beam((cos(a) * (r0 - .15), sin(a) * (r0 - .15), z0), (cos(a) * .08, sin(a) * .08, z1 - .25), .14, chip=1)
    [k.ring((0, 0, z0 + (z1 - z0) * t), (r0 - .2) * (1 - t), .05, 'Wood', 24, 6) for t in (.2, .42, .62)]
    for j in range(15):
        t = j / 15; r = r0 * (1 - t) + .02; n = max(6, int(T * r / .34)); sl = math.atan2(z1 - z0, r0)
        for i in range(n):
            a = T * (i + .5 * (j % 2)) / n + k.r.uniform(-.01, .01)
            if hole(a + pi * .62, t) or k.r.random() < .025: continue
            L = .42; q = np.stack([A(-sin(a), cos(a), 0), A(cos(a) * -cos(sl), sin(a) * -cos(sl), sin(sl)), A(cos(a) * sin(sl), sin(a) * sin(sl), cos(sl))], 1); c = A(cos(a) * r, sin(a) * r, z0 + (z1 - z0) * t) + q[:, 1] * L * .3 + q[:, 2] * .03; k.block(c, (T * r / n - .012, L, .035), 'Slate', rot=(-3.5 + k.r.uniform(-1.5, 1.5), k.r.uniform(-1.5, 1.5), k.r.uniform(-2, 2)), turn=q, bev=.01, cell=.3, chip=.7, rough=.004)
    k.lathe([(.34, 13.55), (.3, 13.7), (.1, 13.95), (.16, 14.05), (.05, 14.2), (.02, 14.6), (0, 14.62)], m='Iron', n=12)
    for a in (-24, 36):
        with k.at(rot=(0, 0, a)): torch(k, (0, -R0, 3.6), 1.5)
@piece('towers')
def square_tower(k):
    H = 9.6; S = 2.7
    for i in range(4):
        hs = [(0, 5.4, 6.7)] if i else [(-1.1, 5.4, 6.7), (1.1, 5.4, 6.7)]; f = slot(*hs); door = lambda z, f=f, i=i: f(z) + ([(-.95, .95)] if i == 0 and z < 2.5 else [])
        with k.at(rot=(0, 0, 90 * i)):
            k.rows(-S + .5, S - .5, 0, 1.2, -S - .2, .55, course=.58, ratio=1.9, b=.5, hole=door, cells=(.32, .5, .28), chip=1.6, out=.04); k.rows(-S + .5, S - .5, 1.2, H, -S, .5, course=.56, b=damp, hole=door, cells=(.32, .5, .28), out=.035); [slit(k, x, a, b, -S) for x, a, b in hs]
            k.rows(-S + .5, S - .5, 4.4, 4.65, -S - .1, .4, 'Trim', .25, 5, bev=.07, b=.3)
            corbels(k, [-S + .3 + (2 * S - .6) * j / 9 for j in range(10)], -S, H - .5, .45); k.rows(-S - .5, S + .5, H, H + .24, -S - .5, 1.0, 'Trim', .24, 5, bev=.06); k.rows(-S - .45, S + .45, H + .24, H + .72, -S - .46, .5, course=.48, skip=''); merlons(k, (-2.55, -.85, .85, 2.55), 1.05, H + .72, 1.1, -S - .46, .5)
            z = 0; j = 0   # corner stones, long and short by turns
            while z < H - .1:
                h = .6; L = (1.05, .7)[j % 2]; w = (.7, 1.05)[j % 2]; o = .28 if z < 1.2 else .1; k.block((-S - o + L / 2, -S - o + w / 2, z + h / 2), (L, w, h - .025), 'Trim' if z >= 1.2 else 'Stone', bev=.05, chip=2, b=.5 if z < 1.2 else .15, cell=.27, rough=.02); z += h; j += 1
    k.core(-S + .1, S - .1, 0, H + .2, -S + .1, S - .1, lambda z: [(-.95, .95)] if z < 2.6 else []); k.box((0, -S + .95, 1.4), (1.9, .1, 2.8), 'Void', g=0); k.rows(-S, S, H + .1, H + .28, -S, .9, 'Floor', .18, 5); [k.rows(-S, S, H + .1, H + .28, -S + .9 * i, .9, 'Floor', .18, 5, skip='-z', cell=.35) for i in range(1, 6)]
    # the door: planks, iron, a stone arch above
    k.wedge_ring((0, -S - .28, 1.75), .92, 1.36, .75, 9, a0=.12, a1=pi - .12, key=.1, chip=1.5); [k.block((x * 1.12, -S - .02, z), (.4, .55, .56), 'Trim', chip=2, bev=.05) for x in (-1, 1) for z in (.3, .88, 1.46)]
    [k.plank((-.74 + .295 * i, -S + .32, 0.02), (-.74 + .295 * i, -S + .32, 2.62 - .5 * abs(i - 2.5) ** 1.5 / 4), .285, .09, up=(0, -1, 0), chip=1.5) for i in range(6)]
    for z in (.5, 1.75): k.block((0, -S + .26, z), (1.7, .03, .12), 'Iron', bev=.012, cell=.12, rough=.005); k.rivets([(x * .21, -S + .24, z) for x in range(-3, 4)], .03)
    k.ring((.5, -S + .2, 1.15), .1, .016, 'Iron', 16, 6, .5, look((0, -1, 0))); torch(k, (-1.75, -S, 2.6), 1.2); torch(k, (1.75, -S, 2.6), 1.2)
    # wooden gallery on one side, half broken
    for x in (-1.6, -.5, .6, 1.7): k.beam((x, -S + .2, 7.4), (x, -S - 1.35, 7.4), .17); k.beam((x, -S, 6.7), (x, -S - 1.1, 7.35), .13)
    for i in range(6): k.plank((-1.9 + k.r.uniform(-.1, .1), -S - .15 - .21 * i, 7.52), (1.9 + k.r.uniform(-.7, .1), -S - .15 - .21 * i, 7.52), .2, .05, chip=2)
    for x in (-1.75, -.55, .65): k.beam((x, -S - 1.25, 7.5), (x, -S - 1.25, 8.5), .1)
    k.beam((-1.95, -S - 1.25, 8.45), (1.0, -S - 1.25, 8.52), .09); [k.plank((-1.85 + .27 * i, -S - 1.33, 7.5), (-1.85 + .27 * i, -S - 1.33, 8.3 + k.r.uniform(-.1, .1)), .25, .035, up=(0, -1, 0), chip=2) for i in range(10) if i not in (6,)]
def dragon_mask(k, at, s, m='Trim', tris=9000):
    """carved dragon head that looks out of a wall, about 1 m wide at s = 1"""
    def f(q):
        q.ball((0, .1, .1), (.3, .3, .26), m, 20); q.tube([(0, 0, .08), (0, -.3, .02), (0, -.58, -.08)], [.26, .2, .14], m, 16, flat=.8); q.ball((0, -.6, -.05), (.17, .12, .1), m, 14); q.tube([(0, 0, -.18), (0, -.3, -.24), (0, -.48, -.26)], [.18, .13, .08], m, 14, flat=.5)
        for x in (-1, 1):
            q.tube(spline([(x * .06, -.4, .13), (x * .2, -.14, .26), (x * .33, .1, .3)], 8), [.035, .05, .06, .065, .065, .06, .055, .05], m, 10); q.tube(spline([(x * .2, .1, .28), (x * .42, .14, .5), (x * .55, .1, .82), (x * .46, .0, 1.05)], 12), np.linspace(.1, .015, 12), m, 10); q.tube(spline([(x * .26, .1, .02), (x * .5, .08, .05), (x * .7, .02, -.05)], 8), np.linspace(.09, .015, 8), m, 8); q.ball((x * .085, -.66, .02), (.05, .05, .045), m, 10); q.ball((x * .22, -.15, .13), (.06, .05, .05), m, 12)
            for i in range(5): y = -.62 + .11 * i; q.tube([(x * (.11 + .022 * i), y, -.1 + .015 * i), (x * (.115 + .022 * i), y - .01, -.21 + .01 * i)], [.026, .004], m, 6)
        for i in range(5): q.tube([(0, .02 - .13 * i, .33 - .055 * i), (0, .08 - .13 * i, .44 - .06 * i)], [.05, .008], m, 6)
    with k.at(at, size=s): k.sculpt(f, .022, m, tris, 1, lambda p, n: .008 * np.minimum(1, (lambda v: v[1] - v[0])(voro(p * 13, 3)) * 3) * (p[:, 1] > -.5) + .004 * nz(p * 22, 2), g=.6)
@piece('towers')
def gate_house(k):
    W, D, Z, r = 2.8, 2.2, 4.2, 2.8; arc = lambda z: W if z < Z else math.sqrt(max(0, r * r - (z - Z) ** 2)) if z < Z + r else 0
    hole = lambda z: [(-arc(z) - .12, arc(z) + .12)] if arc(z) > .2 else []; big = lambda z: [(-arc(z) - .3, arc(z) + .3)] if arc(z) > .2 else []
    for i in (0, 1):
        with k.at(rot=(0, 0, 180 * i)):
            k.rows(-3.4, 3.4, 0, 9.0, -D, .5, hole=big, course=.52, b=damp, cells=(.3, .5, .26), out=.03); k.wedge_ring((0, -D - .16, Z), r, r + .5, .7, 15, key=.18, chip=1.6, cell=.18); k.wedge_ring((0, -D - .06, Z), r + .5, r + .74, .5, 21, 'Stone', chip=1); [k.block((x * (W + .27), -D + .16, .02 + .543 * (j + .5)), (.54 + .16 * (j % 2), .7, .525), 'Trim', chip=1.8, bev=.05, cell=.2, b=.3 if j < 2 else .05) for x in (-1, 1) for j in range(8)]
            corbels(k, [-3 + .6 * j for j in range(11)], -D, 8.45, .45); k.rows(-3.4, 3.4, 9.0, 9.22, -D - .48, 1.0, 'Trim', .22, 5, bev=.06); k.rows(-3.4, 3.4, 9.22, 9.65, -D - .44, .5, course=.43, skip=''); merlons(k, (-2.5, -.85, .85, 2.5), 1.0, 9.65, 1.05, -D - .44, .5)
    k.core(-3.4, 3.4, 0, 9.1, -D + .1, D - .1, lambda z: [(-arc(z) - .14, arc(z) + .14)] if arc(z) > .2 else [], step=.25); [k.rows(-3.4, 3.4, 9.02, 9.2, -D + .55 + .85 * i, .85, 'Floor', .18, 5, skip='-z', cell=.35) for i in range(4)]
    # inside of the passage
    for x in (-1, 1):
        with k.at((x * (W + .05), 0, 0), (0, 0, -90 * x)): k.rows(-D + .55, D - .55, 0, Z, 0, .3, course=.54, b=damp, cells=(.35, .4, .3))
    for j in range(4): y = -1.55 + 1.03 * j; k.wedge_ring((0, y - .5, Z), r + .03, r + .35, 1.02, 11, 'Stone', chip=.5, cells=(.35, .4, .3))
    # two gate towers in front, eight sided
    for x in (-1, 1):
        with k.at((x * 4.75, -.9, 0)):
            R = 1.75
            for i in range(8):
                a = i * 45; w = R * math.tan(pi / 8); hs = [(0, 5.5, 6.7)] if i in (0, 1, 7) else []
                with k.at(rot=(0, 0, a)): k.rows(-w - .06, w + .06, 0, 1.2, -R - .2, .5, course=.6, b=.5, cells=(.32, .5, .28), chip=1.5); k.rows(-w - .04, w + .04, 1.2, 1.42, -R - .12, .4, 'Trim', .22, 5, bev=.07); k.rows(-w, w, 1.42, 10.0, -R, .45, course=.56, hole=slot(*hs), b=damp, cells=(.32, .5, .28)); [slit(k, q, a0, b0, -R) for q, a0, b0 in hs]; k.rows(-w - .02, w + .02, 4.75, 4.95, -R - .08, .4, 'Trim', .2, 5, bev=.06); corbels(k, (-.42, .42), -R, 9.5, .4); k.rows(-w - .2, w + .2, 10.0, 10.22, -R - .42, .9, 'Trim', .22, 5, bev=.06); k.rows(-w - .16, w + .16, 10.22, 10.6, -R - .38, .45, course=.38, skip=''); merlons(k, (0,), 1.0, 10.6, .95, -R - .38, .45)
            k.lathe([(R - .02, 0), (R - .02, 10.2), (0, 10.2)], n=8, m='Stone', g=.08, a0=pi / 8, a1=T + pi / 8, dark=.75, smooth=False)
        torch(k, (x * 4.75, -2.68, 3.1), 1.5)
    # portcullis, drawn up: only its teeth hang in the arch
    for i in range(10): x = -2.475 + .55 * i; k.block((x, -1.1, 8.0), (.12, .1, 3.6), 'Iron', bev=.02, cell=.3, rough=.006, chip=.5) if abs(x) < 2.6 else 0; k.tube([(x, -1.1, 6.25), (x, -1.1, 6.0)], [.075, .004], 'Iron', 4, .7)
    for z in (6.42, 6.9, 7.4): k.block((0, -1.17, z), (5.4, .07, .11), 'Iron', bev=.02, cell=.3, rough=.006); k.rivets([(-2.475 + .55 * i, -1.2, z) for i in range(10)], .035)
    # leaves of the gate, open against the walls
    for x in (-1, 1):
        for i in range(6): k.plank((x * 2.72, .15 + .32 * i, .05), (x * 2.72, .15 + .32 * i, 4.5 - .1 * i), .31, .1, up=(-x, 0, 0), chip=2, grain=.006)
        for z in (.6, 2.1, 3.7): k.block((x * 2.65, .95, z), (.04, 1.9, .16), 'Iron', bev=.012, cell=.16, rough=.006); k.rivets([(x * 2.62, .15 + .32 * i, z + d) for i in range(6) for d in (-.04, .04)], .03, out=(-x, 0, 0))
        k.ring((x * 2.58, 1.6, 1.4), .15, .022, 'Iron', 18, 7, .5, look((1, 0, 0)))
        # chains of the bridge
        k.block((x * 2.75, -D - .24, 7.55), (.5, .3, .5), 'Trim', chip=1.5, bev=.05); k.ring((x * 2.75, -D - .42, 7.5), .17, .035, 'Iron', 18, 8, .5, look((1, 0, 0))); k.chain([(x * 2.75, -D - .5, 7.4), (x * 2.78, -D - .62, 5.4), (x * 2.82, -D - .7, 3.4), (x * 2.86, -D - .75, 1.2)], .34, .2, .034)
    dragon_mask(k, (0, -D - .25, 7.85), 1.35)
    for x in (-1, 1): k.tube(spline([(x * .75, -D - .02, 7.55), (x * 1.3, -D - .08, 7.95), (x * 1.75, -D - .08, 7.7), (x * 1.95, -D - .05, 7.2)], 20), np.linspace(.1, .03, 20), 'Trim', 8, .6)
# ---------------------------------------------------------------- bridge, stairs, floor
@piece('ways')
def bridge_segment(k):
    """8 m along Y, the road at height 0; an arch below, pillars go to bridge_pier"""
    for i, (x0, x1) in enumerate(((-2.55, 2.55),)):
        y = -4
        while y < 3.95: d = k.r.uniform(.62, .95); d = 4 - y if 4 - y - d < .5 else d; k.rows(x0, x1, -.2, .0, y + .008, d - .02, 'Floor', .2, 5.2, skip='-z', cells=(.2, .2, .2), rough=.02, out=.0, bev=.045, chip=1.6, b=.25); y += d
    k.box((0, 0, -.4), (5.6, 8, .7), 'Stone', g=.06, dark=.8); F = lambda y: -2.55 + 1.65 * math.sqrt(max(0, 1 - (y / 3.72) ** 2))
    for x in (-1, 1):
        with k.at((x * 3.0, 0, 0), (0, 0, 90 * x)):
            k.rows(-4, 4, -2.55, -.3, 0, .5, course=.45, hole=lambda z: [(-c, c)] if (c := 3.72 * math.sqrt(max(0, 1 - ((z + 2.55) / 1.75) ** 2)) if z < -.8 else 0) > .05 else [], cells=(.3, .5, .25), b=.35)
            n = 23; an = [pi * (i + .5) / n for i in range(n)]
            for a in an: c = A(-cos(a) * 3.72, .2, -2.55 + sin(a) * 1.65); t = unit(A(sin(a) * 3.72, 0, cos(a) * 1.65)); nn = A(-t[2], 0, t[0]); k.block(c + nn * .2 + (0, -.1, 0), (math.hypot(sin(a) * 3.72, cos(a) * 1.65) * pi / n - .02, .72, .46), 'Trim', turn=np.stack([t, A(0, 1, 0), nn], 1), chip=1.4, bev=.045)
            k.rows(-4, 4, -.3, -.02, -.16, .62, 'Trim', .28, 4, bev=.07, b=.35); k.rows(-4, 4, 0, .78, -.08, .46, course=.4, skip='', b=.4, chip=1.5, shift=.0, miss=.02); y = -4
            for w in (1.6, 1.3, 1.75, 1.45, 1.9): k.block((y + w / 2, .15, .9), (w - .02, .66, .22), 'Trim', bev=.07, chip=3, cells=(.2, .16, .12), rough=.02, wear=1, b=.4); y += w
            for q in (-3.55, 0, 3.55): k.block((q, .12, .5), (.72, .74, 1.1), 'Stone', bev=.06, chip=2.5, b=.3); k.block((q, .12, 1.14), (.9, .92, .2), 'Trim', bev=.07, chip=2, b=.35); k.block((q, .12, 1.32), (.6, .62, .2), 'Trim', bev=.09, chip=1, b=.35)
    N = 24; a = np.linspace(0, pi, N); P = np.array([[(x, -cos(t) * 3.72, -2.55 + sin(t) * 1.65) for x in np.linspace(-2.9, 2.9, 8)] for t in a]); P[..., 2] += .02 * nz(P * 2, 1); k.net(P, 'Stone', g=.25, dark=.6); k.low = -3
    for x in (-2.2, 2.3): rubble(k, (x, k.r.uniform(-2, 2), 0), (.15, .9), 4, (.06, .15))
@piece('ways')
def bridge_pier(k):
    """same pivot height as the bridge: its head is at -2.5, its foot at -14"""
    k.low = -14.2; z0 = -14
    for i, (w, d, z1) in enumerate(((3.9, 1.65, -11.8), (3.45, 1.3, -3.1))):
        a = z0 if i == 0 else -11.8
        for s in (0, 1):
            with k.at(rot=(0, 0, 180 * s)):
                k.rows(-w + .9, w - .9, a, z1, -d, .5, course=.62, b=lambda x, z: .5 if z < -11 else .3, cells=(.34, .5, .3), chip=1.6, out=.045)
                for q in (-1, 1):   # sharp nose against the water and wind
                    p0 = A(q * (w - .9), -d, 0); p1 = A(q * (w + d * .55), 0, 0); L = np.linalg.norm(p1 - p0); ang = math.degrees(math.atan2((p1 - p0)[1] * q, (p1 - p0)[0] * q))
                    with k.at((p0 + p1) / 2, (0, 0, ang)): k.rows(-L / 2, L / 2, a, z1, 0, .5, course=.62, b=.4, cells=(.34, .5, .3), chip=2, out=.03)
        o = [(-w + .9, -d), (w - .9, -d), (w + d * .55, 0), (w - .9, d), (-w + .9, d), (-w - d * .55, 0)]; c = [(x * .955, y * .9) for x, y in o]; vs = [(x, y, z) for z in (a, z1 + .02) for x, y in c]; k.add(vs, [(j, (j + 1) % 6, (j + 1) % 6 + 6, j + 6) for j in range(6)] + [(6, 7, 8, 9, 10, 11)], 'Stone', .06, smooth=False, dark=.75)
        for s in (0, 1):
            with k.at(rot=(0, 0, 180 * s)): k.rows(-w + .3, w - .3, z1 - .1, z1 + .2, -d - .14, d + .14, 'Trim', .3, 4, bev=.09, chip=2, b=.4)
    k.rows(-3.2, 3.2, -2.9, -2.45, -1.6, 3.2, 'Trim', .45, 3, bev=.08, chip=2.5, skip='', cells=(.4, .4, .2)); corbels(k, (-2.4, -1.2, 0, 1.2, 2.4), -1.3, -3.45, .35)
    with k.at(rot=(0, 0, 180)): corbels(k, (-2.4, -1.2, 0, 1.2, 2.4), -1.3, -3.45, .35)
    for i in range(26): a = i * 2.4; s = k.r.uniform(.3, 1.0); q = k.r.uniform(.95, 1.2); k.rock((cos(a) * 4.5 * q, sin(a) * 2.4 * q, z0 + s * .15), (s * 1.3, s, s * .75), 'Rock', 3 if s > .6 else 2, b=.5, rot=(k.r.uniform(-15, 15), k.r.uniform(-15, 15), k.r.uniform(0, 360)))
@piece('ways')
def stairs_wide(k):
    """18 steps, 10 m wide, feet wore them hollow in the middle"""
    n = 18; hz = 3 / n; dy = 6 / n; dent = lambda p: p - np.stack([p[:, 0] * 0, p[:, 0] * 0, .035 * np.exp(-(p[:, 0] / 2.1) ** 2) * (1 + .5 * nz(p * (1.2, 3, 0), 3)) * (p[:, 2] % hz > 0)], 1)
    for i in range(n):
        y = -3 + dy * i; x = -5
        while x < 4.98: w = k.r.uniform(1.0, 1.9); w = 5 - x if 5 - x - w < .8 else w; k.block((x + w / 2, y + .28 + k.r.uniform(-.008, .008), hz * (i + 1) - .13), (w - .016, .56, .26), 'Stone' if i % 6 else 'Trim', bev=.03, cells=(.17, .12, .2), chip=2.2, rough=.013, wear=.9, skip='+y-z', dent=dent, b=.12 + .3 * (abs(x + w / 2) > 3.8)); x += w
    vs = [(x, y, z) for x in (-5, 5) for y, z in ((-2.7, 0), (3, 0), (3, 2.82))]; k.add(vs, [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], 'Stone', .06, smooth=False, dark=.8)
    for x in (-1, 1):   # side walls that step down, a carved scroll and a fire bowl at the foot
        X = x * 5.5; [k.rows(X - .48, X + .48, 0, z, y, 1.52, course=.45, skip='', cells=(.3, .35, .25), b=damp) for y, z in ((-3.0, 1.15), (-1.5, 1.9), (0, 2.65), (1.5, 3.4))]
        for y, z in ((-3.0, 1.15), (-1.5, 1.9), (0, 2.65), (1.5, 3.4)): k.block((X, y + .74, z + .1), (1.16, 1.62, .22), 'Trim', bev=.07, chip=3, cells=(.18, .2, .1), wear=1, b=.35)
        k.block((X, -3.45, .7), (1.25, 1.2, 1.4), 'Trim', bev=.08, chip=3, cells=(.16, .16, .16), b=.25, rough=.02); k.block((X, -3.45, 1.5), (1.45, 1.4, .24), 'Trim', bev=.08, chip=3, cell=.18, b=.3); k.block((X, -3.45, .1), (1.5, 1.45, .24), 'Stone', bev=.08, chip=3, cell=.2, b=.4); dragon_mask(k, (X, -4.05, .82), .62, tris=3500)
        k.lathe([(.3, 1.6), (.34, 1.72), (.2, 1.84), (.24, 1.95), (.55, 2.1), (.68, 2.3), (.7, 2.4), (.6, 2.4), (.5, 2.24), (.01, 2.2)], (X, -3.45, 0), 'Iron', 22, .5); [k.rock((X + k.r.uniform(-.4, .4), -3.45 + k.r.uniform(-.4, .4), 2.3), (.13, .11, .09), 'Ember' if j % 3 else 'Void', 2) for j in range(22)]; fire(k, (X, -3.45, 2.28), .42, .95, 12)
def fire(k, at, r, h, n=12):
    at = np.asarray(at, float)
    for i in range(n): a = i * 2.4; q = r * math.sqrt(i / n) * .8; L = h * (1.05 - .65 * i / n) * k.r.uniform(.8, 1.2); w = r * .2; k.tube(at + spline([(cos(a) * q, sin(a) * q, 0), (cos(a) * q * 1.25, sin(a) * q * 1.25, L * .3), (cos(a + .5) * q * .8, sin(a + .5) * q * .8, L * .65), (cos(a + .9) * q * .55, sin(a + .9) * q * .55, L)], 9), w * np.array([.5, .85, 1, .92, .74, .52, .32, .15, .01]), 'Fire', 8, np.linspace(1, .12, 9) * .8)
def worn(p): return p + np.stack([p[:, 0] * 0, p[:, 0] * 0, .012 * fbm(p * (1.1, 1.1, 0), 5, 3)], 1)
@piece('ways')
def floor_plates_a(k):
    """8 x 8 m, big old slabs in rows; highest point 5 cm"""
    k.box((0, 0, -.12), (8, 8, .16), 'Floor', g=.02, dark=.55); y = -4
    while y < 3.98:
        d = k.r.uniform(.75, 1.25); r = 4 - y; d = d if r - d >= .7 else r if r < 1.4 else r / 2; x = -4
        while x < 3.98:
            w = min(1.5, d * k.r.uniform(.75, 1.7)); r = 4 - x; w = w if r - w >= .6 else r if r < 1.6 else r / 2; c = (x + w / 2, y + d / 2); z = k.r.uniform(-.012, .012); rot = (k.r.uniform(-.5, .5), k.r.uniform(-.5, .5), k.r.uniform(-.5, .5)); q = k.r.random(); kw = dict(bev=.028, cells=(.16, .16, .1), rough=.011, dent=worn, skip='-z', b=.18, wear=1); g = k.r.random()
            if q < .16 and w > .9:   # split slab
                f = k.r.uniform(.35, .65); an = k.r.uniform(-14, 14); sh = math.tan(rad(an)) * d / 2
                for s, a, e in ((-1, x, x + w * f), (1, x + w * f, x + w)):
                    def dent(p, X=x + w * f, s=s, yc=c[1], t=math.tan(rad(an))): p = p.copy(); L = X + (p[:, 1] - yc) * t + .03 * nz(p * 7, 6) - s * .012; hit = (p[:, 0] - L) * s < 0; edge = np.abs(p[:, 0] - X) < abs(sh) + .1; p[:, 0] = np.where(hit | (edge & (np.abs(p[:, 0] - X) < .03)), L, p[:, 0]); return worn(p)
                    k.block(((a + e) / 2, c[1], z - .035), (e - a - .012, d - .026, .12), 'Floor', rot=(rot[0] * 2, s * k.r.uniform(.2, 1), 0), g=g, chip=2, **{**kw, 'dent': dent})
            elif q < .2: [k.rock((x + k.r.uniform(.1, w - .1), y + k.r.uniform(.1, d - .1), -.035), (k.r.uniform(.06, .17), k.r.uniform(.06, .14), .045), 'Floor', 2, b=.3, rot=(0, 0, k.r.uniform(0, 360))) for _ in range(int(26 * w * d))]
            else: k.block((*c, z - .035), (w - .026, d - .026, .12), 'Floor', rot=rot, chip=2.4, g=g, **kw)
            x += w
        y += d
@piece('ways')
def floor_plates_b(k):
    """8 x 8 m: a border of worked stone, diagonal squares and small keys"""
    k.box((0, 0, -.12), (8, 8, .16), 'Floor', g=.02, dark=.55); kw = dict(bev=.026, cells=(.15, .15, .1), rough=.01, dent=worn, skip='-z', b=.15, wear=1)
    for i in range(4):
        with k.at(rot=(0, 0, 90 * i)):
            x = -4
            for w in (.62, 1.5, 1.25, 1.45, 1.1, 1.46): k.block((x + w / 2, -3.69, -.03 + k.r.uniform(-.008, .012)), (w - .024, .6, .12), 'Trim', chip=2.2, rot=(0, k.r.uniform(-.3, .3), 0), **kw); x += w
    L = 3.38; s = 1.127; c45 = cos(pi / 4); n = 8
    def clip(p, turn=None):
        p = worn(p); p = p.copy(); p[:, 0] = np.clip(p[:, 0], -L + .012, L - .012); p[:, 1] = np.clip(p[:, 1], -L + .012, L - .012); return p
    for i in range(-n, n):
        for j in range(-n, n):
            c = ((i + j + 1) * s * c45, (j - i) * s * c45)
            if max(abs(c[0]), abs(c[1])) > L + .5 * s: continue
            if abs(abs(c[0]) - L) + abs(abs(c[1]) - L) < .02: continue
            if k.r.random() < .05: [k.rock((min(L, max(-L, c[0] + k.r.uniform(-.4, .4))), min(L, max(-L, c[1] + k.r.uniform(-.4, .4))), -.035), (k.r.uniform(.06, .15), k.r.uniform(.05, .12), .045), 'Floor', 2, b=.3, rot=(0, 0, k.r.uniform(0, 360))) for _ in range(16)]; continue
            k.block((*c, -.033 + k.r.uniform(-.012, .01)), (s - .22, s - .024, .12), 'Floor', rot=(k.r.uniform(-.5, .5), k.r.uniform(-.5, .5), 45), chip=2, **{**kw, 'dent': clip})
            e = A(cos(rad(45)), sin(rad(45))) * (s / 2 - .0) ; [k.block((c[0] + e[0], c[1] + e[1], -.036), (.2, .36, .12), 'Trim', rot=(0, 0, 45), chip=.6, **{**kw, 'dent': clip}) if q == 0 else k.block((c[0] + e[0] + q * -e[1] * .66, c[1] + e[1] + q * e[0] * .66, -.036), (.2, .36, .12), 'Floor', rot=(0, 0, 45), chip=.6, **{**kw, 'dent': clip}) for q in (-1, 0, 1) if max(abs(c[0] + e[0]), abs(c[1] + e[1])) < L - .1]

# ---------------------------------------------------------------- the mountain
def skin(P, N, seed, amount=1.0, sizes=((4.2, .95), (1.7, .8), (.72, .75)), tall=.6):
    """broken mountain: big tilted faces that stand upright, smaller ones on them. Gives how far each point moves and how dark it is (G stays one number per rock: the shader cuts its photo by G)"""
    q = P.reshape(-1, 3); d = sum(crag(q * (1, 1, tall if i < 2 else .8), s, seed + i * 40, .95, .6, (26, 19, 11)[i]) * a for i, (s, a) in enumerate(sizes)) + .05 * fbm(q * 2.3, seed + 3, 3); s = np.clip(.42 + d * .16 + .16 * nz(q * .5, seed + 6), .12, 1); return (d * amount).reshape(P.shape[:-1]), s.reshape(P.shape[:-1])
def cliff(k, w, d, h, seed, nu=150, nv=110, lean=.16, foot=8):
    """three buttresses of different height in one skin, open at the back"""
    u, v = np.meshgrid(np.linspace(0, pi, nu), np.linspace(0, 1, nv), indexing='ij'); c, s = np.cos(u), np.sin(u); c = np.sign(c) * np.abs(c) ** .8; s = np.abs(s) ** .55; t = np.clip(v / .82, 0, 1); q = np.clip((v - .82) / .18, 0, 1); col = crag(np.stack([c * w * .5, s * 0 + seed, s * 0], -1), w * .3, seed + 2, .3, 1.3, 22) / (w * .3); top = h * (.84 + .3 * col); r = (1 - lean * t ** 1.4 + .09 * (1 - ss(0, .14, t))); cap = 1 - q ** 1.2; z = top * t + .03 * h * np.sin(q * pi / 2)
    P = np.stack([-c * w / 2 * r * (.35 + .65 * cap), d / 2 - s * d * r * cap * (1 + .22 * col), z], -1); up = ss(0, .5, q); N = unit(np.stack([-c * (1 - up), -s * (1 - up) - .001, .1 + up * 1.2], -1)); D, sh = skin(P, N, seed); edge = np.minimum(1, np.sin(u) * 5); P = P + N * (D * (.3 + .7 * edge) * (1 - .55 * up))[..., None]; P[..., 1] = np.minimum(P[..., 1], d / 2); P[..., 2] = np.where(v == 0, -.3, P[..., 2]); n = unit(np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1))); b = np.clip(n[..., 2], 0, 1) * .7; k.net(P, 'Rock', g=.5, b=b, dark=sh)
    for i in range(foot * 2):   # fallen pieces at the foot
        a = pi * k.r.uniform(.12, .88); s_ = k.r.uniform(.25, 1.2) * k.r.uniform(.5, 1); k.rock((-cos(a) * w * .52, d / 2 - sin(a) ** .55 * d * 1.12 - s_ * .3, s_ * .15), (s_ * 1.3, s_, s_ * .8), 'Rock', 3 if s_ > .5 else 2, b=.35, rot=(k.r.uniform(-25, 25), k.r.uniform(-25, 25), k.r.uniform(0, 360)))
    k.sharp = 30; k.reach = 3.5
@piece('cliffs')
def cliff_a(k): cliff(k, 12, 5.5, 14.5, 3)
@piece('cliffs')
def cliff_b(k): cliff(k, 9, 5, 12.5, 17, 125, 110, .28)
@piece('cliffs')
def cliff_c(k): cliff(k, 16, 6.5, 16, 31, 180, 115, .1, 11); 
def relief(k, c, w, h, f, nx, nz_, m='Trim', worn_=.02, seed=1):
    """a carved plate that stands up, looks to -Y; f(X, Z) = height in metres"""
    x, z = np.meshgrid(np.linspace(-w / 2, w / 2, nx), np.linspace(0, h, nz_), indexing='ij'); H = f(x, z); p = np.stack([x, z * 0 + seed, z], -1); wear = np.clip(.75 + .9 * fbm(p * .9, seed, 3), .25, 1); H2 = H * wear + worn_ * fbm(p * 2.4, seed + 3, 4); cr = voro(p * .55, seed + 8); H2 = H2 - .05 * np.clip(.035 - (cr[1] - cr[0]), 0, .035) / .035
    k.net(np.stack([x, -H2, z], -1) + np.asarray(c, float), m, g=.62, b=.1, dark=np.clip(.2 + H * 4, 0, 1))
def scales(X, Z, s): r = np.floor(Z / s); u = (X / s + .5 * (r % 2)) % 1 - .5; v = (Z / s) % 1; return np.clip(1 - np.hypot(u * 1.5, v - 1.0) ** 2 * .9, 0, 1)
def worshippers(X, Z, xs, z0, s, h=.09):
    o = np.zeros_like(X)
    for x in xs:
        q = -1 if x > 0 else 1
        for pts, r in (([(x, z0 + .02), (x + .28 * s * -q, z0 + .05 * s)], [.13 * s, .1 * s]), ([(x - .22 * s * q, z0 + .14 * s), (x - .05 * s * q, z0 + .5 * s), (x + .06 * s * q, z0 + .74 * s)], [.17 * s, .15 * s, .1 * s]), ([(x + .1 * s * q, z0 + .92 * s)] * 2, [.1 * s] * 2), ([(x + .03 * s * q, z0 + .66 * s), (x + .28 * s * q, z0 + .82 * s), (x + .42 * s * q, z0 + 1.08 * s)], [.055 * s, .05 * s, .04 * s])): o = np.maximum(o, bump2(X, Z, pts, r, h))
    return o
def flames2(X, Z, x, z, s, h=.07): return np.maximum.reduce([bump2(X, Z, spline([(x + d * s, z), (x + d * s * 1.5, z + .3 * l * s), (x + d * s * .7, z + .65 * l * s), (x + d * s * 1.2, z + l * s)], 7), s * np.array([.1, .13, .12, .09, .06, .03, .008]), h) for d, l in ((-.2, .75), (0, 1.15), (.2, .8))])
def carving_a(X, Z):
    """the dragon comes down from the sun, people bring fire"""
    r = np.hypot(X - .15, Z - 5.35); a = np.arctan2(Z - 5.35, X - .15); H = .09 * (r < .42) + .03 * (np.abs(r - .3) < .04) + .06 * ((r > .5) & (r < .62 + .32 * (np.abs(np.sin(a * 6)) > .55)) & (np.abs(np.sin(a * 6)) > .35)); body = spline([(1.15, 4.75), (.5, 4.45), (-.75, 4.25), (-1.05, 3.65), (-.35, 3.2), (.6, 3.0), (.95, 2.5), (.35, 2.1), (-.3, 2.2)], 34); t = np.linspace(0, 1, 34); R = np.interp(t, [0, .3, .62, .85, 1], [.03, .16, .27, .19, .13]); B = bump2(X, Z, body, R, .2); H = np.maximum(H * (B < .02), B * (.8 + .3 * scales(X, Z, .13)))
    for q in range(6, 30, 2): d = unit(body[min(q + 1, 33)] - body[q - 1]); n = A(d[1], -d[0]) * (-1 if q < 20 else 1); H = np.maximum(H, bump2(X, Z, [body[q] + n * R[q] * .8, body[q] + n * R[q] * 1.75 - d * .06], [.05, .006], .11))
    root = A(-.2, 3.25)
    for i, (x, z) in enumerate(((-1.5, 2.95), (-1.35, 2.2), (-.75, 1.75))): H = np.maximum(H, bump2(X, Z, spline([root, (root + (x, z)) / 2 + (-.12, .22), (x, z)], 8), np.linspace(.06, .015, 8), .15))
    tri = lambda a, b, c: np.minimum.reduce([(q[0] - p[0]) * (Z - p[1]) - (q[1] - p[1]) * (X - p[0]) for p, q in ((a, b), (b, c), (c, a))]) > 0; H = np.maximum(H, .055 * (tri(tuple(root), (-1.5, 2.95), (-1.35, 2.2)) | tri(tuple(root), (-1.35, 2.2), (-.75, 1.75))))
    H = np.maximum(H, bump2(X, Z, [(-.28, 2.22), (-.62, 2.08), (-.86, 1.92)], [.17, .13, .06], .24)); H = np.maximum(H, bump2(X, Z, [(-.3, 2.05), (-.6, 1.86)], [.1, .04], .17)); H = np.maximum(H, bump2(X, Z, spline([(-.2, 2.33), (.0, 2.55), (.05, 2.8)], 6), np.linspace(.07, .01, 6), .2)); H -= .08 * np.exp(-((X + .5) ** 2 + (Z - 2.15) ** 2) / .0018)
    H = np.maximum(H, flames2(X, Z, .0, .55, .75)); H = np.maximum(H, bump2(X, Z, [(-.3, .5), (.3, .5)], .1, .11)); H = np.maximum(H, bump2(X, Z, [(0, .1), (0, .45)], [.18, .08], .1)); return np.maximum(H, worshippers(X, Z, (-1.2, -.68, .7, 1.2), .08, .78))
def carving_b(X, Z):
    """its face, and everybody on their knees"""
    x = np.abs(X); face = bump2(x, Z, [(0, 4.3), (0, 3.7), (0, 2.75)], [.62, .5, .3], .2, 2.6); H = face * (.85 + .2 * scales(X, Z, .16) * (Z > 3.2)); H = np.maximum(H, bump2(x, Z, spline([(.35, 4.6), (.85, 4.9), (1.2, 5.45), (.95, 6.05)], 14), np.linspace(.19, .025, 14), .2) * (.85 + .15 * np.sin(Z * 38 + x * 20))); H = np.maximum(H, bump2(x, Z, spline([(.5, 4.1), (.95, 4.25), (1.4, 4.65)], 9), np.linspace(.13, .015, 9), .15)); H = np.maximum(H, bump2(x, Z, spline([(.45, 3.65), (.85, 3.6), (1.2, 3.8)], 9), np.linspace(.1, .012, 9), .13)); H = np.maximum(H, bump2(x, Z, [(.1, 3.85), (.33, 4.12), (.58, 4.28)], [.05, .085, .04], .29))
    e = ((x - .3) / .17) ** 2 + ((Z - 3.93 - (x - .3) * .35) / .075) ** 2; H = np.where(e < 1, .12 + .1 * np.sqrt(np.clip(1 - e, 0, 1)) - .1 * (np.abs(x - .3) < .025), H); H = H - .1 * np.exp(-((x - .13) ** 2 + ((Z - 2.85) * .8) ** 2) / .003); H = np.maximum(H, .17 * (np.abs(Z - 2.52 + .16 * x) < .035) * (x < .45))
    for i in range(4): H = np.maximum(H, bump2(x, Z, [(.08 + .11 * i, 2.5), (.085 + .11 * i, 2.28 + .035 * i)], [.05, .006], .17))
    for i in range(5): H = np.maximum(H, bump2(x, Z, [(0, 4.75 - .22 * i)] * 2, [.07 - .006 * i] * 2, .27))
    H = np.maximum(H, bump2(X, Z, [(-1.5, 1.98), (1.5, 1.98)], .05, .08)); H = np.maximum(H, worshippers(X, Z, (-1.25, -.7, .7, 1.25), 1.12, .7)); H = np.maximum(H, bump2(X, Z, [(-1.5, 1.05), (1.5, 1.05)], .04, .07)); H = np.maximum(H, worshippers(X, Z, (-1.3, -.85, -.4, .4, .85, 1.3), .1, .72)); r = np.hypot(X, Z - 1.5); return np.maximum(H, .09 * (r < .24) - .05 * (np.abs(X) < .035) * (r < .17))
@piece('cliffs')
def cave_mouth(k):
    """opening 13 m wide, 11 m high, 8 m deep; rock mass 30 m wide. Behind it dragon_cave begins"""
    k.limit = 118000; k.sharp = 32; k.reach = 3.5; nu, nv = 230, 124; u, v = np.meshgrid(np.linspace(0, pi, nu), np.linspace(0, 1, nv), indexing='ij'); sup = lambda a, h, e: (-np.sign(np.cos(u)) * a * np.abs(np.cos(u)) ** (2 / e), h * np.abs(np.sin(u)) ** (2 / e)); cx, cz = sup(6.95, 11.4, 2.5); ox, oz = sup(15, 17.2, 3.4); oz = oz * (1 + .1 * nz(np.stack([ox * .3, oz * 0, oz * 0], -1), 5)); n0, n1 = unit(np.stack([cx / 6.95 ** 2, cz / 11.4 ** 2], -1)).transpose(2, 0, 1)
    key = np.array([0, .27, .33, .39, .82, .9, 1]); y = np.interp(v, key, [4, -2.6, -3.3, -3.6, -2.7, -1.9, 4]); m = np.interp(v, key, [0, 0, 0, 0, .93, 1, 1]) ** .9; lip = np.interp(v, key, [0, 0, .28, .8, .0, 0, 0]); x = cx + (ox - cx) * m + n0 * lip; z = cz + (oz - cz) * m + n1 * lip; P = np.stack([x, y, z], -1); inn = np.interp(v, [0, .29, .4], [1, 1, 0]); out = np.interp(v, [.82, .95], [0, 1]); N = unit(np.stack([n0 * (inn + out), -(1 - inn) * (1 - out) - .001, n1 * (inn + out) + .1 * out], -1)); D, g = skin(P, N, 71, 1.0); D = np.where(inn > .01, D * (1 - inn) + inn * (.45 + D * .55).clip(.02), D); D = np.where((v > .3) & (v < .5), D.clip(-.35), D); P = P + N * D[..., None]; P[..., 2] = np.where(np.sin(u) < .02, 0, P[..., 2]); P[..., 1] = np.minimum(P[..., 1], 4); room = ss(8.1, 8.8, np.abs(P[..., 0])) * ss(13.4, 12.6, np.abs(P[..., 0])) * ss(9.2, 8.3, P[..., 2]); P[..., 1] = np.maximum(P[..., 1], -3.7 * room - 9 * (1 - room)); nn = unit(np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1))); dark = np.interp(P[..., 1] * (inn > .5) - 9 * (inn <= .5), [-3, 2.6], [1, .06]); k.net(P, 'Rock', g=.5, b=np.abs(nn[..., 2]) * .5 * (v > .4), dark=dark * np.where(inn > .5, 1, g))
    for i in range(15): a = pi * (.18 + .64 * i / 14) + k.r.uniform(-.03, .03); y = k.r.uniform(-2.6, 1.5); x = -math.copysign(abs(cos(a)) ** .8, cos(a)) * 7.25; z = 11.95 * sin(a) ** .8; L = k.r.uniform(.25, .75); k.tube([(x, y, z + .5), (x + .03, y, z), (x, y + .02, z - L * .5), (x, y, z - L)], [.3, .24, .11, .01], 'Rock', 9, .4, dark=np.interp(y, [-3, 2.6], [1, .06]))
    # two carved plates in stone frames
    for x, f, sd in ((-10.4, carving_a, 3), (10.4, carving_b, 9)):
        with k.at((x, -4.55, .75), (0, 0, 9 * (1 if x < 0 else -1))):
            k.box((0, .75, 3.1), (3.7, 1.3, 6.4), 'Stone', g=.1, dark=.8); relief(k, (0, 0, 0), 3.4, 6.2, f, 84, 152, seed=sd)
            for q in (-1, 1): z = 0; [k.block((q * (1.97 + .04 * (j % 2)), .1, .31 + .62 * j), (.56 + .1 * (j % 2), .95, .6), 'Stone', chip=2.5, bev=.06, cell=.2, b=.2) for j in range(10)]; k.lathe([(.2, 0), (.24, .1), (.17, .2), (.16, 5.7), (.23, 5.85), (.25, 6.1), (.1, 6.15)], (q * 1.95, -.42, 0), 'Trim', 14, wob=lambda a, z: 1 + .08 * np.cos(a * 4 + z * 5))
            k.rows(-2.5, 2.5, 6.2, 6.7, -.62, 1.3, 'Trim', .5, 2.4, bev=.07, chip=2.5, cell=.2, b=.4); k.rows(-2.0, 2.0, 6.7, 7.05, -.45, 1.1, 'Stone', .35, 3, bev=.07, chip=2.5, cell=.2, b=.4); k.rows(-2.6, 2.6, -.75, -.32, -1.15, 1.9, course=.45, ratio=2.4, bev=.07, chip=2.5, b=.4); k.rows(-2.3, 2.3, -.32, .02, -.8, 1.4, 'Trim', .35, 3, bev=.06, chip=2.5, b=.3)
            for j in range(16): r = k.r.uniform(.05, .1); candle(k, (k.r.uniform(-2.2, 2.2), -.95 + k.r.uniform(-.12, .12), -.32), r, k.r.uniform(.12, .42), k.r.random() < .7, 3)
    # stone horns grow out of the rock above the mouth, an eye between them
    for q in (-1, 1): t = np.linspace(0, 1, 30); k.tube(spline([(q * 2.9, -1.3, 13.0), (q * 5.4, -4.2, 13.9), (q * 7.9, -5.6, 14.5), (q * 10.3, -6.3, 15.9), (q * 11.4, -6.2, 18.6), (q * 10.9, -5.7, 20.6)], 30), np.interp(t, [0, .3, 1], [1.15, .95, .03]) * (1 + .05 * np.abs(np.sin(t * 60))), 'Trim', 16, .7, dark=1); hp = spline([(q * 2.9, -1.3, 13.0), (q * 5.4, -4.2, 13.9), (q * 7.9, -5.6, 14.5), (q * 10.3, -6.3, 15.9), (q * 11.4, -6.2, 18.6), (q * 10.9, -5.7, 20.6)], 60); [k.ring(hp[j], r, w, 'Copper', 40, 8, .6, look(hp[j + 1] - hp[j - 1])) for j, r, w in ((12, 1.05, .1), (15, 1.02, .06), (36, .59, .06), (38, .55, .04))]
    with k.at((0, -4.15, 13.45), (-6, 0, 0)):
        def eye(X, Z): r = np.hypot(X, Z - 1.4); e = (np.abs(X) / 1.12) ** 1.6 + (np.abs(Z - 1.4) / .55) ** 1.6; a = np.arctan2(Z - 1.4, X); H = .1 * (np.abs(r - 1.27) < .1) + .07 * ((r > .86) & (r < 1.12) & (np.sin(a * 14) > .1)); return np.where(e < 1, .13 + .22 * np.sqrt(np.clip(1 - r * r / .4, 0, 1)) - .16 * ((np.abs(X) / .09 + np.abs(Z - 1.4) / .5) < 1), np.maximum(H, .16 * (e < 1.35)))
        x, z = np.meshgrid(np.linspace(0, 1, 34), np.arange(109) * T / 108, indexing='ij'); X = x * 1.42 * np.cos(z); Z = 1.4 + x * 1.42 * np.sin(z); H = eye(X, Z); k.net(np.stack([X, -H, Z], -1), 'Trim', g=.7, dark=np.clip(.2 + H * 3.4, 0, 1)); k.lathe([(1.4, -.9), (1.46, 0), (1.42, .12), (1.4, .1)], (0, 0, 1.4), 'Trim', 40, rot=(90, 0, 0), g=.6)
    for i in range(18): q = k.r.choice((-1, 1)); s = k.r.uniform(.25, .8); k.rock((q * (k.r.uniform(6.7, 8.0) + s * 1.2), k.r.uniform(-4.8, -2.8), s * .2), (s * 1.2, s, s * .75), 'Rock', 3 if s > .5 else 2, b=.3)
@piece('cliffs')
def dragon_cave(k):
    """the hall behind cave_mouth, seen from inside: 66 m wide, 72 m deep, 30 m high, open to -Y. Stone teeth, pillars, seams of fire in the floor"""
    k.limit = 150000; k.sharp = 32; k.reach = 5; R = k.r; nu, nv = 300, 90; a, e = np.meshgrid(np.linspace(0, T, nu, endpoint=False), np.linspace(-.03, pi / 2, nv), indexing='ij'); ce, se = np.cos(e), np.sin(e); dome = lambda a, e: np.stack([np.cos(a) * np.cos(e) ** .7 * 33, 38 + np.sin(a) * np.cos(e) ** .7 * 36, np.sign(np.sin(e)) * np.abs(np.sin(e)) ** .9 * 30], -1); P = dome(a, np.minimum(e, pi / 2 - 1e-4) if False else np.clip(e, -.03, pi / 2 - .001)); N = unit(A(0, 38, 4) - P); D, sh = skin(P, N, 131, 1.5, ((6.5, 1.3), (2.6, .9), (1.1, .7))); rib = .9 * np.clip(np.sin(a * 11 + 1.5 * nz(P * .15, 4)), 0, 1) ** 2 * ce; back = np.clip((P[..., 1] - 6) / 10, .25, 1); P = P + N * ((D + rib) * back)[..., None]
    f = strip(nu, nv, True, False)[:, ::-1]; m = P.reshape(-1, 3)[f].mean(1); hole = (m[:, 1] < 20) & ((np.abs(m[:, 0]) / 14.2) ** 2.5 + (np.clip(m[:, 2], 0, 99) / 21.5) ** 2.5 < 1); k.add(P.reshape(-1, 3), f[~hole], 'Rock', .5, 0, True, (sh * np.interp(P[..., 2], [0, 14, 30], [1, .85, .5])).ravel())
    for i in range(64):   # teeth of stone from the roof
        q = R.uniform(0, T); w = R.uniform(.35, 1.25); p = dome(np.array(q), np.array(w)); L = R.uniform(2, 7.5) * (1.2 if w > .8 else .7); r = L * R.uniform(.11, .17); p = p + unit(A(0, 38, 6) - p) * 1.2; k.tube([p + (0, 0, 1.2), p, p + (R.uniform(-.2, .2), .1, -L * .45), p + (R.uniform(-.3, .3), .1, -L)], [r * 1.7, r * 1.15, r * .55, .03], 'Rock', 9, .4, dark=.7)
    for i in range(26):   # and from the floor, along the walls
        q = R.uniform(-.25, pi + .25); p = A(math.cos(q) * R.uniform(27, 31), 38 + math.sin(q) * R.uniform(29, 33), -.3); L = R.uniform(1.5, 6); r = L * R.uniform(.16, .24); k.tube([p, p + (0, 0, L * .2), p + (R.uniform(-.2, .2), 0, L * .6), p + (R.uniform(-.3, .3), 0, L)], [r * 1.5, r, r * .5, .04], 'Rock', 10, .5, b=.2)
    for x, y, r in ((-27, 24, 1.9), (28, 30, 2.2), (-20, 62, 2.3), (17, 66, 2.0)):   # pillars, grown together
        z = np.linspace(-.4, 27, 40); w = r * (.75 + .9 * (np.abs(z - 12) / 14) ** 2.4) * (1 + .12 * np.sin(z * 2.1 + x)); k.tube(np.stack([x + .5 * np.sin(z * .3 + x), y + z * 0, z], 1), w, 'Rock', 22, .5, dark=np.interp(z, [0, 27], [1, .5]), shape=lambda t: 1 + .13 * np.sin(t * 5 + x) + .07 * np.sin(t * 11))
    for i in range(70): q = R.uniform(-.5, pi + .5); d = R.uniform(.78, .95); s = R.uniform(.3, 1.6); k.rock((math.cos(q) * 33 * d, 38 + math.sin(q) * 36 * d, s * .25), (s * 1.2, s, s * .8), 'Rock', 3 if s > .8 else 2, b=.3)
    for x0, y0, x1, y1 in ((-29, 12, -14, 7), (29, 14, 15, 8), (-30, 36, -24, 50), (30, 40, 25, 54), (-10, 70, 12, 69)):   # seams of fire
        t = np.linspace(0, 1, 26); p = np.stack([x0 + (x1 - x0) * t + 1.3 * np.sin(t * 13 + x0), y0 + (y1 - y0) * t + 1.0 * np.sin(t * 17 + y0), t * 0 + .05], 1); k.tube(p, .1 + .45 * np.sin(t * pi) * (1 + .5 * np.sin(t * 31)), 'Ember', 8, .7, flat=.12, up=(0, 0, 1))
# ---------------------------------------------------------------- the hoard of the dragon
@piece('hoard')
def dragon_statue(k):
    """it sits like a watch dog, wings half folded; 5 m with its base"""
    top = 1.12
    for z, w, h, m in ((0, 2.7, .26, 'Stone'), (.26, 2.4, .16, 'Trim')): [k.block((x * w / 4, y * w / 4, z + h / 2), (w / 2 - .02, w / 2 - .02, h), m, chip=3, bev=.05, cell=.14, b=.35) for x in (-1, 1) for y in (-1, 1)]
    k.box((0, 0, .7), (2.0, 2.0, .6), 'Stone', g=.1)
    for i in range(4):
        with k.at(rot=(0, 0, 90 * i)): k.rows(-1.05, 1.05, .42, .95, -1.07, .3, course=.27, chip=1.5, cell=.16, bev=.03); k.block((-1.05, -1.05, .68), (.3, .3, .54), 'Trim', chip=2, cell=.14)
    [k.block((x * .58, y * .58, top - .09), (1.14, 1.14, .19), 'Trim', chip=3, bev=.05, cell=.13, b=.3) for x in (-1, 1) for y in (-1, 1)]
    neck = spline([(0, .15, 2.6), (0, -.22, 3.15), (0, -.12, 3.7), (0, -.18, 4.12), (0, -.5, 4.36)], 16); wing = lambda x: (A(x * .42, .25, 3.05), A(x * 1.0, .75, 4.55), A(x * 1.25, .95, 4.95))
    def f(q):
        m = 'Trim'; q.tube(spline([(0, .95, 1.5), (0, .72, 1.8), (0, .3, 2.35), (0, -.05, 2.85), (0, -.18, 3.2)], 14), np.interp(np.linspace(0, 1, 14), [0, .2, .55, .8, 1], [.4, .58, .58, .56, .36]), m, 20); q.tube(neck, np.interp(np.linspace(0, 1, 16), [0, .3, 1], [.42, .33, .2]), m, 16)
        # head: long, heavy brow, open jaw
        q.ball((0, -.62, 4.42), (.24, .28, .21), m, 18); q.tube([(0, -.68, 4.42), (0, -.98, 4.32), (0, -1.25, 4.2)], [.2, .145, .1], m, 14, flat=.85); q.ball((0, -1.25, 4.22), (.12, .09, .08), m, 12); q.tube([(0, -.6, 4.25), (0, -.9, 4.08), (0, -1.12, 3.98)], [.16, .1, .06], m, 12, flat=.55)
        for x in (-1, 1):
            q.tube(spline([(x * .06, -.95, 4.47), (x * .17, -.75, 4.57), (x * .22, -.5, 4.58)], 7), .055, m, 8); q.tube(spline([(x * .15, -.45, 4.54), (x * .27, -.1, 4.68), (x * .33, .2, 4.92), (x * .25, .36, 5.2)], 12), np.linspace(.085, .016, 12), m, 9); q.tube(spline([(x * .2, -.5, 4.36), (x * .4, -.28, 4.36), (x * .52, -.05, 4.44)], 7), np.linspace(.07, .014, 7), m, 8); q.tube(spline([(x * .16, -.55, 4.22), (x * .32, -.36, 4.16), (x * .4, -.18, 4.2)], 7), np.linspace(.055, .012, 7), m, 8)
            for j in range(4): q.tube([(x * (.085 + .02 * j), -1.2 + .13 * j, 4.16 + .02 * j), (x * (.09 + .02 * j), -1.2 + .13 * j, 4.06 + .02 * j)], [.022, .005], m, 6)
            # legs
            q.ball((x * .55, .62, 1.62), (.33, .52, .5), m, 16); q.tube([(x * .62, .3, 1.42), (x * .68, .0, 1.24), (x * .7, -.32, 1.2)], [.24, .17, .14], m, 12); q.tube(spline([(x * .38, -.05, 2.85), (x * .58, .05, 2.3), (x * .56, -.22, 1.75), (x * .52, -.42, 1.28)], 10), [.27, .27, .25, .22, .19, .17, .15, .14, .14, .14], m, 12)
            for c, s in (((x * .7, -.38, 1.17), 1), ((x * .52, -.5, 1.17), 1.05)):
                for d in (-1, 0, 1): a = d * .45 + x * .1; p = A(*c); e = A(sin(a), -cos(a), 0); q.tube([p, p + e * .16 * s + (0, 0, .04), p + e * .28 * s + (0, 0, -.0)], [.085, .07, .06], m, 8); q.tube([p + e * .27 * s + (0, 0, .02), p + e * .38 * s + (0, 0, .01), p + e * .44 * s + (0, 0, -.05)], [.045, .03, .006], m, 6)
            # wing: arm, fingers, skin between them
            s0, s1, s2 = wing(x); q.tube([s0, (s0 + s1) / 2 + (x * .1, .1, 0), s1], [.17, .11, .09], m, 10); q.tube([s1, s2, s2 + (x * -.02, -.1, .1)], [.085, .05, .012], m, 8); tips = [A(x * 1.5, 1.05, 1.9), A(x * 1.12, 1.35, 1.55), A(x * .72, 1.4, 1.75), A(x * .35, 1.05, 2.1)]; fing = [spline([s1, (s1 + t) / 2 + (x * (.34 - .1 * i), .22, .28), t], 12) for i, t in enumerate(tips)]
            for w in fing: q.tube(w, np.linspace(.07, .022, 12), m, 8)
            for g1, g2 in zip(fing[:-1], fing[1:]): q.slab(lambda u, v, g1=g1, g2=g2: (lambda i: g1[i] * (1 - v[..., None]) + g2[i] * v[..., None] + np.stack([u * 0, .1 * np.sin(v * pi) * u, .28 * np.sin(v * pi) * u ** 3], -1))(np.round(u * 11).astype(int)), 12, 7, .055, m)
        q.tube(spline([(0, 1.0, 1.45), (.35, 1.15, 1.3), (.95, .85, 1.24), (1.02, .1, 1.22), (.98, -.55, 1.2), (.62, -.92, 1.2), (.1, -.95, 1.2), (-.25, -.86, 1.24)], 30), np.linspace(.3, .035, 30), m, 12); q.tube([(-.2, -.88, 1.22), (-.38, -.84, 1.3), (-.52, -.86, 1.24)], [.03, .11, .01], m, 8, flat=.5)
        for i in range(17): t = i / 16; p = spline(np.concatenate([neck[::-1][1::4], [(0, .62, 2.55), (0, .98, 2.05), (0, 1.2, 1.6)]]), 17)[i]; h = .2 + .1 * sin(pi * t); d = unit(A(0, .75, .5 + .3 * (1 - t))); q.tube([p + d * (.16 + .1 * t), p + d * (.2 + .1 * t + h)], [.075, .008], m, 6)
    def bump(p, n):
        v = voro(p * (9, 9, 7.5) + .1 * nz(p * 4, 2)[:, None], 3); sc = .02 * np.clip((v[1] - v[0]) * 2.4, 0, 1); body = (p[:, 2] < 4.3) * (np.abs(p[:, 0]) < .95) * (p[:, 1] < 1.02) * np.where(np.abs(p[:, 0]) > .55, (p[:, 1] < .62), 1); belly = (np.abs(p[:, 0]) < .24) * (n[:, 1] < -.35) * (p[:, 2] > 1.7) * (p[:, 2] < 4.1); eye = sum(np.exp(-(np.linalg.norm((p - A(x * .19, -.76, 4.47)) / (.03, .05, .032), axis=1) ** 2)) for x in (-1, 1)); return np.where(belly > 0, .022 * np.abs(np.sin(p[:, 2] * 19)), sc * body) - .035 * eye + .008 * nz(p * 12, 7) - .03 * np.clip(nz(p * 2.2, 9) - .55, 0, 1)
    k.sculpt(f, .026, 'Trim', 46000, 1, bump, g=.62, b=.2); [k.ball((x * .185, -.775, 4.465), .03, 'Ember', 8, .8) for x in (-1, 1)]; candles = [(k.r.uniform(-1.2, 1.2), -1.24, .42) for _ in range(9)]; [candle(k, c, k.r.uniform(.035, .06), k.r.uniform(.08, .26), k.r.random() < .8, 3) for c in candles]
def hoard(k, r, h, n, seed, size=.062):
    """a hill of gold with single coins on it; gives the height of the hill back"""
    def f(x, y): q = np.hypot(x, y) / r; a = np.arctan2(y, x); q = q * (1 + .26 * nz(np.stack([np.cos(a) * 1.6, np.sin(a) * 1.6, a * 0 + seed], -1), 2)); return h * (np.clip(1 - q, 0, 1) ** .95 * (1 + .3 * nz(np.stack([x * 1.3, y * 1.3, x * 0 + seed], -1), 3))) - .5 * np.clip(q - 1, 0, .3)
    t = np.linspace(0, 1, 46) ** .9; a = np.arange(96) * T / 96; aa, tt = np.meshgrid(a, t, indexing='ij'); x, y = np.cos(aa) * tt * r * 1.35, np.sin(aa) * tt * r * 1.35; z = f(x, y); v = voro(np.stack([x, y, z * .8], -1) / .125, 5); e = np.stack([x, y, z * .8], -1) / .125 - v[2]; c = (v[2] * 997).astype(np.int64); lean = e[..., 0] * (_hash(c, 1) - .5) + e[..., 1] * (_hash(c, 2) - .5)
    k.net(np.stack([x, y, z + .05 * (v[3] - .5) + .07 * lean], -1), 'Gold', True, g=v[3] * .7, flip=True, dark=np.clip(.4 + (v[1] - v[0]) * 1.5, 0, 1)); P = []
    for i in range(n): q = math.sqrt(k.r.random()) * (1.0 if i % 9 else 1.3); a = k.r.uniform(0, T); P.append((cos(a) * q * r, sin(a) * q * r, 0))
    P = np.array(P); e = .04; z = np.maximum(f(P[:, 0], P[:, 1]), 0); up = lambda x, y: np.maximum(f(x, y), 0); N = unit(np.stack([z - up(P[:, 0] + e, P[:, 1]), z - up(P[:, 0], P[:, 1] + e), z * 0 + e], 1)); N = N + np.array([[k.r.gauss(0, .36) for _ in range(3)] for _ in range(n)]) * (z > .03)[:, None]; N[:, 2] = np.abs(N[:, 2]) + .05; P[:, 2] = z + .02 * (z > .03) + .012; k.coins(P, N, np.array([size * k.r.uniform(.8, 1.25) for _ in range(n)]), n=8); return lambda x, y: float(np.maximum(f(np.float64(x), np.float64(y)), 0))
def crown(k, at, r, rot=(0, 0, 0)):
    with k.at(at, rot, r):
        a = np.arange(60) * T / 60; hi = .55 + .45 * np.abs(np.cos(a * 3)) ** 3; P = np.stack([np.stack([np.cos(a) * q, np.sin(a) * q, z], 1) for q, z in ((1, 0 * a), (1.04, .12 + 0 * a), (.99, .2 + 0 * a), (1.05, hi), (.99, hi), (.94, .1 + 0 * a), (.94, 0 * a))], 1); k.net(P, 'Gold', True, g=.7); [k.ring((0, 0, z), 1.02, .035, 'Gold', 40, 6, .5) for z in (.02, .27)]
        for i in range(6): b = i * T / 6; k.ball((cos(b) * 1.03, sin(b) * 1.03, 1.06), .09, 'Gold', 8, .9); k.gem((cos(b) * 1.0, sin(b) * 1.0, .5), .13, ('Ruby', 'Sapphire')[i % 2], 8, look((cos(b), sin(b), 0)), .5); b += T / 12; k.gem((cos(b), sin(b), .15), .07, 'Emerald', 6, look((cos(b), sin(b), 0)), .5)
def helmet(k, at, s=1.0, rot=(0, 0, 0), m='Steel', trim='Gold', horns=False):
    """closed helmet, .32 m tall at s = 1, opening down, looks to -Y"""
    with k.at(at, rot, s):
        n = 40; a = np.arange(n) * T / n; prof = [(.118, 0), (.112, .04), (.114, .1), (.125, .17), (.122, .22), (.1, .275), (.06, .31), (.012, .322)]; P = np.empty((n, len(prof), 3))
        for j, (r, z) in enumerate(prof): fr = np.clip(-np.sin(a), 0, 1) ** 6; e = r * (1 + .28 * fr * (z < .24) * (1 - abs(z - .1) * 3)); P[:, j] = np.stack([np.cos(a) * e * .92, np.sin(a) * e * 1.06, z - .05 * (np.clip(-np.sin(a), 0, 1) ** 3) * (z < .05)], 1)
        k.net(P, m, True, g=.55 + .25 * np.cos(a * 2)[:, None] * np.ones(len(prof))); z = np.linspace(-.1, .11, 8); k.tube([(0, .135 * -cos(q), .19 + .145 * sin(q)) for q in np.linspace(.35, 2.7, 16)], .013, trim, 7, .7, up=(1, 0, 0)); [k.block((x * .052, -.142 + .0, .168), (.075, .025, .017), 'Void', bev=.004, cell=.03, rough=0, chip=0, rot=(0, x * 8, x * 24)) for x in (-1, 1)]; [k.ball((x * (.022 + .02 * i), -.148 + .012 * i, .075 - .022 * j), .0055, 'Void', 6) for x in (-1, 1) for i in range(3) for j in range(4)]
        k.tube([(cos(q) * .111, sin(q) * .127 * (1 + .22 * max(0, -sin(q)) ** 6), .012 - .05 * max(0, -sin(q)) ** 3) for q in np.linspace(0, T, 41)[:-1]], .011, trim, 7, .6, closed=True); k.tube([(cos(q) * .117, sin(q) * .134 * (1 + .2 * max(0, -sin(q)) ** 6), .2 + .012 * max(0, -sin(q))) for q in np.linspace(0, T, 41)[:-1]], .009, trim, 6, .7, closed=True); k.rivets([(cos(q) * .124, sin(q) * .142, .2) for q in np.arange(5) * .5 + pi + .55 if abs(q - 1.5 * pi) > .2], .009, trim, out=(0, -1, 0), n=6)
        if horns: [k.tube(spline([(x * .1, 0, .22), (x * .2, .0, .24), (x * .27, -.02, .33), (x * .25, -.05, .44)], 14), np.interp(np.linspace(0, 1, 14), [0, .1, 1], [.034, .032, .003]) * (1 + .06 * np.sin(np.arange(14) * 2.4)), 'Bone', 12, np.linspace(.3, .9, 14)) for x in (-1, 1)]; [k.ring((x * .118, 0, .222), .036, .008, trim, 16, 6, .6, look((1, 0, .1))) for x in (-1, 1)]
def shield(k, at, s=1.0, rot=(0, 0, 0), face='ClothA', rim='Steel', boss='Gold'):
    """round shield, 1 m wide at s = 1, looks to +Z"""
    with k.at(at, rot, s):
        k.lathe([(.5, -.03), (.5, .0), (.44, .03), (.2, .075), (.01, .085)], m='Wood', n=36, g=.3); [k.plank((-.455 * math.sqrt(max(.03, 1 - (y / .48) ** 2)), y, .055 + .035 * (1 - (y / .48) ** 2)), (.455 * math.sqrt(max(.03, 1 - (y / .48) ** 2)), y, .055 + .035 * (1 - (y / .48) ** 2)), .118, .02, face if i % 2 else 'Wood', chip=1, fine=.03) for i, y in enumerate(np.linspace(-.42, .42, 8))]
        k.ring((0, 0, .015), .5, .03, rim, 44, 8, .5, wob=.02); k.rivets([(cos(a) * .5, sin(a) * .5, .035) for a in np.arange(16) * T / 16], .018, boss, (0, 0, 1)); k.lathe([(.17, .08), (.17, .1), (.135, .115), (.12, .16), (.075, .2), (.01, .215)], m=boss, n=24, g=.65); k.rivets([(cos(a) * .15, sin(a) * .15, .1) for a in np.arange(8) * T / 8], .012, rim, (0, 0, 1)); [k.block((cos(a) * .3, sin(a) * .3, .1), (.3, .045, .014), rim, rot=(0, 3, math.degrees(a)), bev=.005, cell=.06, rough=.002) for a in np.arange(4) * T / 4 + pi / 4]
def vase(k, at, h, m='Clay', rot=(0, 0, 0), band='Gold'):
    with k.at(at, rot, h): k.lathe([(.17, 0), (.18, .03), (.15, .05), (.27, .25), (.34, .45), (.31, .62), (.17, .76), (.13, .82), (.14, .9), (.2, .97), (.21, 1), (.17, .99), (.1, .85), (.01, .8)], m=m, n=26, g=.6, wob=lambda a, z: 1 + .012 * np.cos(a * 12) * (z < .7)); [k.ring((0, 0, z), r, .012, band, 26, 5, .7) for r, z in ((.345, .45), (.32, .6), (.15, .8))]; [k.tube(spline([(x * .13, 0, .88), (x * .3, 0, .86), (x * .36, 0, .72), (x * .29, 0, .64)], 10), .022, band, 7, .5) for x in (-1, 1)]
def breastplate(k, at, s=1.0, rot=(0, 0, 0), m='Steel', trim='Gold'):
    """chest armour .62 m tall at s = 1, stands on its hem, looks to -Y"""
    with k.at(at, rot, s):
        n = 48; a = np.arange(n) * T / n; rows = [(0, .2, .14), (.05, .185, .135), (.12, .165, .12), (.2, .17, .125), (.32, .2, .155), (.42, .205, .15), (.5, .19, .12), (.56, .15, .085)]; P = np.empty((n, len(rows), 3)); c, q = np.cos(a), np.sin(a)
        for j, (z, w, d) in enumerate(rows): arm = np.exp(-((z - .5) / .11) ** 2) * np.abs(c) ** 6 * .3; e = np.clip(-q, 0, 1); P[:, j] = np.stack([c * w * (1 - arm), q * d - e ** 10 * .025 + .0 * z, z + .04 * (np.abs(c) ** 2) * (z > .5) - .07 * (z > .55) * np.clip(np.abs(q), 0, 1) ** 2], 1)
        k.net(P, m, True, g=.5 + .3 * np.cos(a * 4)[:, None] * np.ones(len(rows)) * .8); k.tube(P[:, 0] * 1.01, .011, trim, 7, .7, closed=True); k.tube(P[:, -1], .012, trim, 7, .7, closed=True); k.tube(P[:, 2] * 1.0, .02, 'Leather', 7, .5, closed=True, flat=.6)
        for x in (-1, 1):   # muscles, shoulder plates, skirt
            k.tube(spline([(x * .02, -.168, .4), (x * .09, -.172, .37), (x * .16, -.12, .4)], 9), [.006, .011, .014, .016, .016, .014, .012, .009, .005], trim, 7, .7); [k.tube([(x * .016, -.162 + .008 * i, .28 - .05 * i), (x * .05, -.153 + .008 * i, .282 - .05 * i), (x * .08, -.136 + .007 * i, .275 - .05 * i)], .011, m, 6, .85) for i in range(2)]
            for i in range(3): k.lathe([(.115 - .012 * i, -.05), (.12 - .012 * i, -.015), (.1 - .012 * i, .03), (.05, .065), (.01, .07)], (x * (.215 + .012 * i), 0, .5 - .045 * i), m, 20, .75 - .18 * i, rot=(0, x * (28 + 14 * i), 0)); k.ring(A(x * (.215 + .012 * i), 0, .5 - .045 * i) + eul((0, x * (28 + 14 * i), 0)) @ A(0, 0, -.045), .117 - .012 * i, .006, trim, 22, 5, .6, eul((0, x * (28 + 14 * i), 0)))
        [k.block((cos(b) * .2, sin(b) * .145, -.045), (.085, .012, .15), 'Leather', rot=(10 * -sin(b) * -1, 0, math.degrees(b) + 90), bev=.004, cell=.04, rough=.002) for b in np.arange(13) * T / 13]; k.gem((0, -.182, .43), .03, 'Ruby', 8, look((0, -1, .1)), .5); k.ring((0, -.176, .43), .034, .007, trim, 18, 6, .8, look((0, -1, .1)))
JEWEL = ('Ruby', 'Sapphire', 'Emerald')
def sprinkle(k, f, n, r, size=(.04, .1)):
    for i in range(n): a = k.r.uniform(0, T); q = math.sqrt(k.r.random()) * r; x, y = cos(a) * q, sin(a) * q; s = k.r.uniform(*size); k.gem((x, y, f(x, y) + s * .4), s, JEWEL[i % 3], k.r.choice((6, 8)), eul((k.r.uniform(-60, 60), k.r.uniform(-60, 60), k.r.uniform(0, 90))), tall=.75)
@piece('hoard')
def treasure_pile_a(k):
    """4.4 m wide, 1.3 high: cups, a crown, a chest, swords"""
    f = hoard(k, 2.1, 1.45, 1150, 4, .075); chest(k, (-.75, -.75, f(-.75, -.75) - .22), 1.05, (12, -8, -28), 75); crown(k, (.12, -.2, f(.12, -.2) - .04), .2, (-14, 8, 0)); P = lambda x, y, d=0: (x, y, f(x, y) + d)
    for x, y, h, r, g in ((.75, -.9, .42, (12, 10, 0), 'Ruby'), (-.1, -1.45, .36, (80, 0, 35), 'Emerald'), (1.35, -.2, .4, (30, 40, 0), 'Sapphire'), (.35, .75, .45, (-10, 5, 0), 'Ruby')): goblet(k, P(x, y, -.03 + (.08 if r[0] > 60 else 0)), h, 'Gold', r, g)
    sword(k, P(.62, .1, .85), 1.35, (168, 14, 20)); sword(k, P(-.5, .55, 1.0), 1.4, (-170, -12, 70)); shield(k, P(.95, -.62, .12), .8, (-48, 18, 20), 'ClothB'); vase(k, P(-1.35, .25, -.1), .75, 'Gold', (0, -14, 0), 'Copper'); vase(k, P(1.1, .75, -.1), .7, 'ClothC', (0, 16, 0)); helmet(k, P(-.05, -1.0, -.02), 1.15, (-18, 10, -15)); sprinkle(k, f, 26, 1.7)
    k.lathe([(.36, 0), (.4, .02), (.42, .05), (.39, .045), (.3, .02), (.01, .02)], P(.3, -1.55, .03), 'Gold', 32, .6, rot=(8, 12, 0)); t = np.linspace(0, 1, 60); q = [(x, y, f(x, y) + .03) for x, y in spline([(-.35, -.6), (.1, -.75), (.45, -1.1), (.2, -1.5), (.5, -1.85)], 44)]; [k.ball(p, .033, 'Bone', 8, .95) for p in q]
@piece('hoard')
def treasure_pile_b(k):
    """5.6 m wide, 1.9 high: two chests, armour of lost knights"""
    f = hoard(k, 2.75, 2.1, 1500, 11, .088); P = lambda x, y, d=0: (x, y, f(x, y) + d); chest(k, P(1.1, -1.25, -.2), 1.2, (14, 6, 24), 62); chest(k, P(-1.35, -.35, -.28), 1.0, (4, -24, -62), 95); breastplate(k, P(-.35, -1.05, .02), 1.45, (-26, 8, -16)); helmet(k, P(.25, -.75, .02), 1.4, (-22, -12, 14), horns=True); helmet(k, P(-1.0, -1.65, .04), 1.2, (62, 20, 40), 'Copper')
    shield(k, P(.05, -1.95, .14), .95, (-62, 0, -12), 'ClothA'); shield(k, P(1.85, .1, .14), .9, (-20, 48, 0), 'ClothC'); [sword(k, P(x, y, d), L, r) for x, y, d, L, r in ((.1, .1, .95, 1.5, (176, 9, 0)), (-.6, .3, 1.0, 1.45, (-166, -16, 50)), (.7, -.35, .16, 1.4, (82, 0, 60)))]; [goblet(k, P(x, y, d), h, 'Gold', r, g) for x, y, d, h, r, g in ((-1.75, -1.15, .0, .4, (8, -14, 0), 'Sapphire'), (1.9, -1.0, .06, .42, (76, 20, 30), 'Ruby'), (.75, -1.95, .06, .38, (85, 0, -50), 'Emerald'), (.75, .35, -.03, .5, (-6, 10, 0), 'Emerald'))]
    vase(k, P(-.95, .75, -.12), .95, 'Gold', (6, -10, 0), 'Copper'); vase(k, P(1.25, .95, -.12), .85, 'ClothC', (0, 12, 0)); crown(k, P(-.2, -.1, -.02), .24, (-10, -8, 0)); sprinkle(k, f, 34, 2.2, (.05, .13)); skull(k, P(-.65, -1.95, .0), 1.25, (-10, 0, -25))
@piece('hoard')
def bone_pile(k):
    """what the dragon left over: a ribcage, skulls, broken arms"""
    R = k.r; sp = spline([(-1.25, .5, .3), (-.5, .35, .62), (.3, .3, .6), (1.05, .45, .28)], 13)
    for i, p in enumerate(sp): k.block(p, (.1, .15, .13), 'Bone', bev=.035, cell=.05, rot=(0, 0, 0), g=R.uniform(.4, .8), chip=1); k.tube([p + (0, 0, .05), p + (-.03, 0, .22)], [.03, .012], 'Bone', 7); [k.tube([p + (0, 0, .02), p + (0, y * .16, .06)], [.028, .012], 'Bone', 6) for y in (-1, 1)]
    for i in range(1, 12):
        for y in (-1, 1):
            if (i, y) in ((4, -1), (9, -1), (6, 1)): continue
            p = sp[i]; w = .62 * sin(pi * (i + .8) / 13.6) ** .5; q = spline([p + (0, y * .05, 0), p + (.02, y * w * .75, .1), p + (.05, y * w * 1.05, -.2), p + (.1, y * w * .7, -p[2] + .02)], 14); cut = 14 if R.random() < .75 else R.randrange(8, 12); k.tube(q[:cut], np.interp(np.linspace(0, 1, 14), [0, .2, 1], [.042, .036, .018])[:cut], 'Bone', 8, R.uniform(.35, .95), flat=.7)
    [bone(k, (x, y, z), A(x, y, z) + unit(A(cos(a), sin(a), R.uniform(-.12, .16))) * L, R.uniform(.022, .036)) for x, y, z, a, L in [(R.gauss(0, .75), R.gauss(-.4, .4), R.uniform(.03, .16), R.uniform(0, T), R.uniform(.3, .62)) for _ in range(38)]]
    for x, y, z, s, r in ((-.35, -.75, .06, 1.25, (-12, 8, 20)), (.3, -.95, .0, 1.15, (-10, -20, -30)), (.75, -.45, .05, 1.2, (-25, 30, 40)), (-.95, -.55, .02, 1.1, (-15, -10, -10)), (.0, -.45, .22, 1.2, (-20, 5, 5))): skull(k, (x, y, z), s, r, jaw=s > 1.18)
    helmet(k, (1.15, -.85, .07), 1.0, (60, 15, 50)); shield(k, (-1.15, -.95, .1), .75, (-14, -10, 0), 'ClothB'); sword(k, (.95, .1, .05), 1.1, (92, 0, 130), broken=True); [k.tube([(x, y, .02), (x + dx, y + dy, .03)], .009, 'Wood', 6) for x, y, dx, dy in ((-.2, -1.3, .5, .1), (.4, -1.35, .3, .35), (-1.3, .0, .2, .55))]; k.limit = 40000
@piece('hoard')
def chain_giant(k):
    """a chain for a beast: a block in the ground, a ring, 7 m of links, the last one torn open"""
    k.block((-3.3, 0, .28), (1.35, 1.35, .56), 'Stone', bev=.08, chip=4, cell=.14, rough=.03, b=.35); k.block((-3.3, 0, .62), (1.0, 1.0, .16), 'Trim', bev=.06, chip=3, cell=.14, b=.2); k.lathe([(.34, .68), (.34, .76), (.24, .8), (.2, .86), (.01, .88)], (-3.3, 0, 0), 'Iron', 22, .5); k.rivets([(-3.3 + cos(a) * .28, sin(a) * .28, .78) for a in np.arange(8) * T / 8], .045, out=(0, 0, 1), n=8); k.ring((-3.02, 0, .98), .34, .085, 'Iron', 34, 12, .5, eul((90, 0, 12)), wob=.02)
    p = np.array([(-2.72, 0, .92), (-2.2, -.08, .34), (-1.5, -.42, .13), (-.6, -.5, .13), (.2, .1, .13), (.9, .62, .13), (1.8, .45, .13), (2.5, -.15, .13), (3.1, -.55, .13)]); q = spline(p, 240); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); L, W, r = .74, .46, .088; n = int(d[-1] / (L - 2 * r)); at = lambda s: A(*[np.interp(s, d, q[:, i]) for i in range(3)])
    for i in range(n):
        a, b = at(i * (L - 2 * r)), at((i + 1) * (L - 2 * r)); x = unit(b - a); tilt = (22 if i % 2 else 72) + k.r.uniform(-9, 9); u = unit(np.cross(A(0, 0, 1), x)); w = np.cross(x, u); y = u * cos(rad(tilt)) + w * sin(rad(tilt)); c = (a + b) / 2; c[2] = max(c[2], r + abs(y[2]) * (W / 2)) - .02; k.link(c, L, W, r, 'Iron', np.stack([x, y, np.cross(x, y)], 1), 40, 12, dent=.09)
    c = at(d[-1]) + (.33, -.22, -.02); t = np.linspace(.5, T - .15, 30); k.tube(np.stack([c[0] + np.cos(t) * .34 + .1 * (t > 5.4) * (t - 5.4), c[1] + np.sin(t) * .22 - .16 * np.clip(t - 5, 0, 2), c[2] + .0 * t + .05 * np.clip(t - 5, 0, 2)], 1), np.interp(t, [.5, .8, 5.8, 6.2], [.06, .09, .088, .045]), 'Iron', 12, .6); rubble(k, (-3.2, -.7, 0), (.5, .2), 7, (.08, .2))
# ---------------------------------------------------------------- dressing
def cloth_net(w, h, folds, deep, seed, tail=.0):
    def P(u, v): v = np.asarray(v, float); u = np.asarray(u, float); sway = .05 * np.sin(v * 5 + seed); y = -deep * np.sin(u * folds * T + 1.3 * np.sin(v * 2.4 + seed)) * (.25 + .75 * v) - .06 * np.sin(v * 3.6 + seed) * v; return np.stack([(u - .5) * w * (1 - .05 * v) + sway * v, y, -v * h - tail * np.minimum(u, 1 - u) * 0], -1)
    return P
def ribbon(k, P, pts, wid, m, off=.014, g=.6, wind=1.0):
    """flat shape sewn on cloth: line in cloth units (metres from the top middle), width"""
    p = np.asarray(pts, float); d = unit(np.gradient(p, axis=0)); n = np.stack([-d[:, 1], d[:, 0]], 1) * np.broadcast_to(np.asarray(wid, float), (len(p),))[:, None] / 2; W, H = P.size; q = np.stack([p - n, p, p + n], 1); X = P(q[..., 0] / W + .5, q[..., 1] / H); X[..., 1] -= off; k.net(X, m, g=g, b=np.clip(q[..., 1] / H, 0, 1) * wind, flip=True)
@piece('dressing')
def banner_long(k):
    """1.7 x 6.2 m of torn cloth on a beam; hang the back against a wall. B grows to the hem: wind"""
    w, h = 1.7, 5.7; P = cloth_net(w, h, 2.5, .07, 1.0); P.size = (w, h); top = 6.15; edge = lambda u: 1 - .16 * np.abs(np.abs(u - .5) * 2 - .5) * -1 * 0 - .13 * (1 - np.abs(u - .5) * 2) - .035 * nz(np.stack([u * 11, u * 0, u * 0], -1), 4)
    k.beam((-1.15, -.3, top), (1.15, -.3, top), .12, chip=2); [k.lathe([(.075, 0), (.085, .05), (.05, .1), (.09, .17), (.03, .26), (.01, .3)], (x * 1.12, -.3, top), 'Gold', 14, .6, rot=(0, 90 * x, 0)) for x in (-1, 1)]
    for x in (-.7, .7): k.block((x, -.02, top + .02), (.14, .05, .42), 'Iron', bev=.015, cell=.08, rough=.003); k.tube(spline([(x, -.03, top - .12), (x, -.2, top - .14), (x, -.34, top - .1), (x, -.4, top + .02)], 8), .026, 'Iron', 7, .5); k.rivets([(x, -.05, top + d) for d in (.15, -.1)], .02)
    with k.at((0, -.3, top - .02)):
        k.sheet(lambda u, v: P(u, v * edge(u)), 45, 74, 'Banner', b=lambda u, v: v * edge(u), g=lambda u, v: .45 + .35 * nz(np.stack([u * 3, v * 9, u * 0], -1), 3), flip=True, holes=lambda u, v: (nz(np.stack([u * 5, v * 17, u * 0], -1), 12) > .74) & (v > .3) & ((np.abs(u - .5) > .28) | (v > .72)))
        [k.sheet(lambda u, v, x=x: np.stack([x + (u - .5) * .15, -.09 * np.cos(v * T * .8) - 0, .09 * np.sin(v * T * .8)], -1), 4, 10, 'Banner', g=.4) for x in np.linspace(-.72, .72, 7)]
        for q in (-1, 1): z = np.linspace(.06, h * .93, 60); ribbon(k, P, np.stack([z * 0 + q * (w / 2 - .1), z], 1), .075, 'BannerGold'); ribbon(k, P, np.stack([z * 0 + q * (w / 2 - .19), z], 1), .02, 'BannerGold')
        t = np.linspace(0, T, 40); ribbon(k, P, np.stack([np.cos(t) * .5, 1.75 + np.sin(t) * .5], 1), .06, 'BannerGold')
        for q in (-1, 1):   # eye of the dragon, flames round it
            x = np.linspace(-.42, .42, 24); ribbon(k, P, np.stack([x, 1.75 + q * .2 * np.cos(x / .42 * pi / 2) ** .8], 1), .05, 'BannerGold', .017)
        z = np.linspace(-.17, .17, 12); ribbon(k, P, np.stack([z * 0, 1.75 + z], 1), .11 * np.cos(z / .175 * pi / 2) + .004, 'BannerGold', .018, .9)
        for i in range(12): a = i * T / 12; q = np.linspace(0, 1, 8); r = .56 + q * (.2 + .06 * (i % 2)); ribbon(k, P, np.stack([np.cos(a + .25 * np.sin(q * pi)) * r, 1.75 + np.sin(a + .25 * np.sin(q * pi)) * r], 1), .1 * (1 - q) ** .8 + .004, 'BannerGold', .016, .7)
        for i in range(4): x = np.linspace(-.5, .5, 21); ribbon(k, P, np.stack([x, 2.95 + .34 * i + .13 * np.abs(x) * 2], 1), (.09, .035, .09, .035)[i], 'BannerGold', .015, .5)
        for i in range(90):   # loose threads
            u = k.r.random(); e = float(edge(np.array(u))); p = P(u, e); L = k.r.uniform(.05, .3); s = .006; k.add([p + (-s, 0, .02), p + (s, 0, .02), p + (s * .8 + .02 * k.r.uniform(-1, 1), k.r.uniform(-.02, .02), -L * .5), p + (-s * .8, 0, -L * .5), p + (k.r.uniform(-.05, .05), k.r.uniform(-.03, .03), -L)], [(0, 3, 2, 1), (3, 4, 2)], 'Banner', k.r.uniform(.2, .9), .98)
@piece('dressing')
def brazier_large(k):
    """iron bowl on three claw legs, 1.9 m, with fire"""
    [k.block((cos(a) * .42, sin(a) * .42, .07), (.82, .82, .16), 'Stone', turn=eul((0, 0, math.degrees(a))), bev=.04, chip=3, cell=.13, b=.3) for a in np.arange(4) * T / 4 + pi / 4]; k.lathe([(.12, 1.0), (.3, 1.04), (.58, 1.14), (.78, 1.32), (.86, 1.52), (.92, 1.56), (.93, 1.61), (.86, 1.62), (.74, 1.4), (.5, 1.28), (.01, 1.26)], m='Iron', n=44, g=.45, wob=lambda a, z: 1 + .01 * nz(np.stack([np.cos(a) * 5, np.sin(a) * 5, z * 6], -1), 3)); [k.ring((0, 0, z), r, .025, 'Copper', 44, 7, .6) for r, z in ((.8, 1.34), (.935, 1.585))]
    for i in range(3):
        with k.at(rot=(0, 0, 120 * i + 30)):
            k.tube(spline([(.5, 0, 1.16), (.86, 0, 1.12), (.8, 0, .75), (.55, 0, .45), (.72, 0, .22)], 18), np.interp(np.linspace(0, 1, 18), [0, .3, .7, 1], [.05, .075, .05, .07]), 'Iron', 10, .5); k.tube(spline([(.84, 0, 1.18), (1.02, 0, 1.3), (1.1, 0, 1.52), (1.0, 0, 1.7)], 10), np.linspace(.06, .008, 10), 'Iron', 8, .7)
            for d in (-32, 0, 32):
                with k.at((.74, 0, .22), (0, 0, d)): k.tube(spline([(0, 0, 0), (.13, 0, .06), (.24, 0, -.0), (.29, 0, -.07)], 9), [.06, .058, .055, .05, .046, .04, .03, .018, .004], 'Iron', 8, .5)
            k.ring((.9, 0, 1.02), .09, .016, 'Iron', 18, 6, .5, eul((90, 0, 0)))
        a, b = [A(cos(rad(120 * (i + j) + 30)), sin(rad(120 * (i + j) + 30)), 0) * .9 + (0, 0, .95) for j in (0, 1)]; k.chain([a, (a + b) / 2 * .9 - (0, 0, .28), b], .13, .085, .013, n=14, k=6)
    for i in range(9): a = i * T / 9; dragon = 0; k.block((cos(a) * .835, sin(a) * .835, 1.44), (.1, .035, .2), 'Copper', turn=eul((0, 0, math.degrees(a) + 90)) @ eul((-22, 0, 0)), bev=.015, cell=.04, rough=.002)
    for i in range(60): a = i * 2.4; q = .72 * math.sqrt(i / 60); s = k.r.uniform(.07, .13); k.rock((cos(a) * q, sin(a) * q, 1.42 + .14 * (1 - q) + k.r.uniform(-.02, .03)), (s, s * .85, s * .7), 'Ember' if k.r.random() < .55 else 'Void', 1, g=k.r.uniform(.1, 1))
    for i in range(5): a = i * 1.3; k.beam((cos(a) * .5, sin(a) * .5, 1.45), (-cos(a) * .25, -sin(a) * .25, 1.75), .09, dark=.45)
    fire(k, (0, 0, 1.46), .5, 1.05, 14); k.limit = 16000
@piece('dressing')
def candle_cluster(k):
    """thirty candles that melted into each other, on old stone"""
    R = k.r; [k.block((x, y, z), s, 'Stone', rot=(0, 0, r), bev=.05, chip=3, cell=.13, b=.3) for x, y, z, s, r in ((-.35, .1, .1, (.8, .95, .22), 4), (.42, .05, .09, (.75, .9, .2), -6), (.05, .32, .3, (.9, .5, .22), 3))]
    def f(x, y): return (.2 + .21 * ss(-.02, .12, y - .1 + .04 * np.cos(x * 9)) * (np.abs(x - .05) < .5)) * 1 + .035 * nz(np.stack([x * 5, y * 5, x * 0], -1), 4)
    a, t = np.meshgrid(np.arange(72) * T / 72, np.linspace(0, 1, 34), indexing='ij'); rr = 1 + .16 * nz(np.stack([np.cos(a) * 2.4, np.sin(a) * 2.4, a * 0], -1), 7) + .07 * nz(np.stack([np.cos(a) * 7, np.sin(a) * 7, a * 0], -1), 8); x, y = np.cos(a) * t * .84 * rr, np.sin(a) * t * .6 * rr; z = (f(x, y) + .04) * ss(1.0, .62, t) ** .8 + .02 * (t < .96) - .03 * (t > .99); k.net(np.stack([x, y, z], -1), 'Wax', True, g=.55, flip=True)
    for i in range(34): a = i * 2.4; q = .62 * math.sqrt((i + .5) / 34); x, y = cos(a) * q, sin(a) * q * .75; r = R.uniform(.03, .075); h = R.uniform(.1, .32) + (.42 * (1 - q / .62) if i % 3 else .1) * R.uniform(.6, 1.2); candle(k, (x, y, float(f(np.float64(x), np.float64(y)))), r, h, R.random() < .8, 5)
    for i in range(14): x = R.uniform(-.7, .7); z = .22; y = -.44 - .05 * R.random(); L = R.uniform(.08, .2); k.tube([(x, y + .12, z + .02), (x, y, z), (x, y - .02, z - L * .6), (x, y - .02, z - L)], [.013, .016, .01, .015], 'Wax', 7, .7)
    skull(k, (.52, -.3, .2), 1.0, (-6, 0, 22)); k.limit = 30000; k.sharp = 55
@piece('dressing')
def pillar_carved(k):
    """6.4 m; a dragon winds round it"""
    H0, H1, R0 = .95, 5.35, .5; k.block((0, 0, .15), (1.7, 1.7, .32), 'Stone', bev=.06, chip=5, cell=.16, b=.45); k.block((0, 0, .42), (1.42, 1.42, .24), 'Trim', bev=.06, chip=4, cell=.15, b=.3); k.lathe([(.69, .52), (.72, .6), (.69, .68), (.58, .74), (.58, .8), (.64, .86), (.6, .94), (.52, .97)], m='Trim', n=48, g=.55); [k.ball((cos(a) * .66, sin(a) * .66, .6), .075, 'Trim', 8, .7) for a in np.arange(20) * T / 20]
    a, z = np.meshgrid(np.arange(132) * T / 132, np.linspace(H0, H1, 190), indexing='ij'); turns = 2.15; t = (z - H0 - .2) / (H1 - H0 - .5); H = np.zeros_like(a); flute = .018 * np.cos(a * 16) * ((t < .02) | (t > 1.0))
    for j in range(-1, 4):
        zc = lambda q: H0 + .2 + (H1 - H0 - .5) * q; tt = (a / T + j) / turns; d = (z - zc(tt)) * cos(math.atan((H1 - H0 - .5) / (turns * T * R0))); R = np.interp(tt, [0, .12, .5, .85, .95, 1], [.03, .12, .25, .21, .13, .14]) * ((tt >= 0) & (tt <= 1)); q = np.where(R > 0, np.abs(d) / np.maximum(R, 1e-6), 9); B = np.sqrt(np.clip(1 - q ** 2.4, 0, 1)) * R * .85; B = B * (.86 + .2 * scales(a * R0 * 1.2 + tt * 3, d + 9, .11)); H = np.maximum(H, B); sp = ((q > .85) & (q < 1.6) & (d > 0) & (R > .1)) * np.clip(1.6 - q, 0, .7) * np.clip(np.cos(tt * 210), 0, 1) * .16; H = np.maximum(H, sp)
    back = .02 * (voro(np.stack([np.cos(a) * 2.2, np.sin(a) * 2.2, z * 1.4], -1), 5)[3] - .5) + .012 * fbm(np.stack([np.cos(a) * 3, np.sin(a) * 3, z * 3], -1), 3); r = R0 * (1 - .06 * (z - H0) / (H1 - H0)) + np.where(H > .012, H, back + flute); k.net(np.stack([np.cos(a) * r, np.sin(a) * r, z], -1), 'Trim', True, g=.62, dark=np.clip(.22 + H * 3.4, 0, 1))
    e = T * ((turns * 1.0) % 1); dragon_mask(k, (sin(-.42) * .62, -cos(.42) * .62, 4.75), .52, tris=5000)
    k.lathe([(.5, 5.3), (.56, 5.36), (.52, 5.42), (.52, 5.5), (.62, 5.62), (.8, 5.86), (.82, 5.92), (.6, 5.92)], m='Trim', n=48, g=.55, wob=lambda a, z: 1 + .05 * np.abs(np.cos(a * 8)) * ((z > 5.45) & (z < 5.9))); k.block((0, 0, 6.02), (1.75, 1.75, .22), 'Trim', bev=.05, chip=4, cell=.15, b=.2); k.block((0, 0, 6.24), (1.5, 1.5, .24), 'Stone', bev=.06, chip=5, cell=.15, b=.3)
def wheel(k, at, r, rot=(0, 0, 0), broken=False, w=.13):
    """spoked cart wheel, stands in the x-z plane"""
    with k.at(at, rot):
        n = 7; k.lathe([(.09, -.16), (.13, -.13), (.14, 0), (.13, .13), (.09, .16), (.01, .165)], (0, 0, 0), 'Wood', 16, .4, rot=(90, 0, 0)); [k.ring((0, y, 0), .135, .014, 'Iron', 18, 6, .5, eul((90, 0, 0))) for y in (-.11, .11)]
        for i in range(n):
            if broken and i in (1, 2): continue
            a0, a1 = T * i / n, T * (i + 1) / n; m = 6; bend = lambda p, a0=a0, a1=a1: np.stack([np.cos((a0 + a1) / 2 + p[:, 0] / r) * (r - .07 + p[:, 2]), p[:, 1], np.sin((a0 + a1) / 2 + p[:, 0] / r) * (r - .07 + p[:, 2])], 1)
            with k.at(bend=bend): k.block((0, 0, 0), (r * T / n - .012, w, .14), 'Wood', cells=(.09, .035, .035), bev=.012, grain=.005, chip=1.5); k.block((0, 0, .08), (r * T / n - .004, w * .8, .022), 'Iron', cells=(.1, .05, .05), bev=.005, rough=.002, chip=0)
            for q in (.25, .75): a = a0 + (a1 - a0) * q; k.beam((cos(a) * .1, 0, sin(a) * .1), (cos(a) * (r - .1), 0, sin(a) * (r - .1)), .065, chip=1)
@piece('dressing')
def siege_wreck(k):
    """a stone thrower that did not help"""
    burnt = lambda p: np.clip(.45 + .9 * nz(p * 1.1, 6), .16, 1); kw = dict(dark=burnt, chip=3)
    for x in (-.8, .8): k.beam((x, -2.0, .62), (x * (1 if x < 0 else 1.05), 1.9, .62 if x < 0 else .4), .24, **kw); k.beam((x, .1, .7), (x * 1.0, .25, 2.35 if x < 0 else 1.55), .2, **kw); k.beam((x, 1.35, .68), (x, .3, 2.0 if x < 0 else 1.45), .14, **kw); k.beam((x, -1.2, .7), (x, .1, 1.65 if x < 0 else 1.35), .13, **kw)
    [k.beam((-1.05, y, .62), (1.05, y, .62 if y < 1 else .5), .2, **kw) for y in (-1.8, -.5, 1.6)]; k.beam((-1.05, .25, 2.3), (.3, .22, 2.24), .2, **kw); k.beam((.35, .1, 1.95), (1.35, -.5, .95), .18, **kw)
    for i in range(15): x = -.62 + .085 * i; rope(k, [(x, -.38, .74), (x + .02, -.5, .78), (x, -.62, .74), (x, -.62, .5), (x, -.4, .5), (x, -.38, .74)], .032, n=16) if i % 2 == 0 else 0
    arm = spline([(0, -.5, .7), (.05, .3, 1.5), (.12, .95, 2.15)], 12); k.tube(arm, np.linspace(.13, .1, 12), 'Wood', 12, .4, dark=burnt); [k.tube([arm[-1] + (cos(a) * .05, 0, sin(a) * .05), arm[-1] + (cos(a) * .07, .16 + .1 * sin(a * 3), .12 + .07 * cos(a * 2)), arm[-1] + (cos(a) * .06, .28 + .14 * sin(a * 3), .22 + .1 * cos(a * 2))], [.04, .025, .003], 'Wood', 5) for a in np.arange(8) * T / 8]
    k.beam((1.3, 1.9, .12), (2.5, .7, .16), .17, chip=3); k.lathe([(.12, 0), (.3, .06), (.4, .2), (.42, .3), (.37, .3), (.3, .13), (.01, .08)], (2.72, .45, .1), 'Wood', 20, .4, rot=(35, 20, 0)); [k.ring(A(2.72, .45, .1) + eul((35, 20, 0)) @ A(0, 0, z), r, .018, 'Iron', 26, 6, .5, eul((35, 20, 0))) for r, z in ((.41, .22), (.32, .09))]
    wheel(k, (-1.12, -1.55, .62), .62, (0, 0, 90)); wheel(k, (-1.12, 1.45, .62), .62, (0, 20, 90)); wheel(k, (1.25, -1.6, .62), .62, (0, 0, 84), True); wheel(k, (1.75, 1.75, .1), .62, (84, 0, 30), True); k.beam((-1.2, -1.55, .62), (1.35, -1.6, .62), .12); k.beam((-1.2, 1.45, .62), (.9, 1.5, .5), .12)
    [k.plank((x, y, .04), (x + cos(a) * L, y + sin(a) * L, .05 + k.r.uniform(0, .1)), .16, .04, **kw) for x, y, a, L in [(k.r.uniform(-1.8, 1.8), k.r.uniform(-2.4, 2.2), k.r.uniform(0, T), k.r.uniform(.5, 1.3)) for _ in range(11)]]; [k.rock((x, y, .17), (.2, .19, .18), 'Stone', 3) for x, y in ((-1.9, -.4), (-1.65, -.05), (-2.0, .05), (.4, -2.35))]; k.rock((-1.82, -.17, .43), (.19, .19, .17), 'Stone', 3)
    for i in range(9):   # arrows that hit it
        p = A(k.r.uniform(-1, 1) * .8, k.r.uniform(-1.9, 1.6), .74); d = unit(A(k.r.uniform(-.4, .4), -.5, .9)); k.tube([p - d * .05, p + d * .72], .011, 'Wood', 5, .8); q = look(d); [k.add([p + d * .56, p + d * .7, p + d * .73 + q[:, 0] * cos(a) * .05 + q[:, 1] * sin(a) * .05, p + d * .58 + q[:, 0] * cos(a) * .05 + q[:, 1] * sin(a) * .05], [(0, 1, 2, 3)], 'ClothA', .5) for a in (0, 2.1, 4.2)]
    shield(k, (.0, -2.15, .42), .85, (-70, 0, 8), 'ClothC'); helmet(k, (.85, -2.3, .05), 1.0, (50, 0, 60)); rope(k, [(-.9, .3, 2.2), (-1.25, .1, 1.3), (-1.5, -.2, .3), (-1.9, -.7, .04), (-1.7, -1.2, .04), (-2.2, -1.5, .04)], .03); k.limit = 45000

def _run():
    m = os.path.join(GAME, 'Assets', 'Game', 'Models', 'Fortress'); p = os.path.join(GAME, 'Temp', 'fortress'); w = dict(walls=(34, 1.2), towers=(60, 2), ways=(44, 1.5), cliffs=(90, 3), hoard=(34, .8), dressing=(26, .6)); main(MAKE, GROUPS, m, p, w)
if __name__ == '__main__': _run()
