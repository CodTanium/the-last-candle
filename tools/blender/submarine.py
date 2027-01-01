"""The iron whale: a rusted submarine of the last war, lying in the jungle river (Blender 5.3, no window). Own design, no flags, signs, names or numbers.
Outside: the hull in three parts with one origin (water = z 0, bow = -X, camera side = -Y), tower, gun, mast ... Inside: a kit for rooms along X, 12 m deep, back wall high, front edge low. Below: the flooded cave of the boss.
  blender -b -P tools/blender/submarine.py -- [names | group names] [--draft] [--pic]
Out: src/game/Assets/Game/Models/Submarine/<name>.fbx, pictures in src/game/Temp/submarine. All shapes are made here by code: own work, free to share."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F, bpy
from fortress import A, T, pi, cos, sin, rad, nz, fbm, ss, spline, look, eul, unit, rope, GAME, strip
# paint -> rust: the game mixes first and second tint by G and a slow noise, so every plate rusts in its own way
NEW = dict(Hull=((.15, .20, .20), (.43, .23, .13), .8, .34), Primer=((.25, .075, .055), (.40, .20, .10), .8, .3), Rust=((.18, .09, .055), (.50, .26, .13), .8, .16), SubWall=((.40, .46, .40), (.44, .27, .15), 0, .4), SubDeck=((.16, .18, .175), (.36, .21, .12), 0, .42),
           GlowTeal=((.03, .55, .50), (.25, 1, .80), 0, 0), GlassRed=((1, .05, .03), (1, .22, .10), 0, 0), DeepWater=((.008, .045, .045), (.02, .11, .10), 0, .95), EggSkin=((.20, .27, .11), (.58, .62, .30), 0, .86))
F.LOOK.update({n: (a, b, None, 1, s, {'GlowTeal': 1.3, 'GlassRed': 1.8}.get(n, 0)) for n, (a, b, m, s) in NEW.items()})
F.LOOK.update(BannerBlue=((.03, .06, .24), (.08, .16, .46), None, 1, .1, 0), Rope=((.2, .14, .08), (.5, .38, .22), None, 1, .1, 0), Coal=((.015, .015, .02), (.05, .05, .06), None, 1, .35, 0), GlassGold=((1, .42, .08), (1, .78, .36), None, 1, 0, 1.6), Moss=((.1, .14, .025), (.27, .32, .06), None, 1, .05, 0), Ivy=((.05, .13, .035), (.2, .33, .08), None, 1, .35, 0), Kelp=((.1, .2, .05), (.3, .36, .08), None, 1, .5, 0), Shell=((.62, .3, .28), (.98, .87, .76), None, 1, .6, 0), CoralB=((.3, .12, .42), (.6, .34, .66), None, 1, .25, 0), Coral=((.62, .1, .1), (.95, .36, .25), None, 1, .25, 0))
F.SOFT.update(Ivy=.4, Kelp=.4, Moss=.4)
_show = F.show_mat
def show_mat(n):
    """preview of the rusting surfaces: tint by G and noise, moss by B on top, scratched iron picture"""
    m = _show(n)
    if n not in NEW or F.LOOK[n][5]: return m
    a, b, moss, _ = NEW[n]; nt = m.node_tree; N = nt.nodes; ln = nt.links.new; bs = N['Principled BSDF']; sep = next(q for q in N if q.type == 'SEPARATE_COLOR'); lin = lambda t: (*[((q + .055) / 1.055) ** 2.4 for q in t], 1)
    def ma(op, x, y, z=None):
        q = N.new('ShaderNodeMath'); q.operation = op; q.use_clamp = op == 'MULTIPLY_ADD' and z == 'c'
        for i, v in enumerate((x, y, 0 if z == 'c' else z)):
            if v is None: continue
            if hasattr(v, 'is_linked'): ln(v, q.inputs[i])
            else: q.inputs[i].default_value = v
        return q.outputs[0]
    def noise(s): t = N.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = s; t.inputs['Detail'].default_value = 3; g = N.new('ShaderNodeNewGeometry'); ln(g.outputs['Position'], t.inputs['Vector']); return t.outputs[0]
    def mix(f, x, y, k='MIX'):
        q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = k
        for i, v in ((0, f), (6, x), (7, y)):
            if hasattr(v, 'is_linked'): ln(v, q.inputs[i])
            else: q.inputs[i].default_value = v
        return q.outputs[2]
    G = sep.outputs[1]; f = ma('MULTIPLY_ADD', ma('ADD', ma('MULTIPLY', G, .75), ma('MULTIPLY', ma('SUBTRACT', noise(.45), .47), 2.6)), 1.0, 'c'); c = mix(f, lin(a), lin(b)); fine = ma('MULTIPLY_ADD', noise(5), .9, .55); c = mix(1.0, c, ma('MULTIPLY', fine, ma('MULTIPLY_ADD', G, .5, .72)), 'MULTIPLY'); ao = ma('MULTIPLY_ADD', sep.outputs[0], 1.9, 'c'); c = mix(ao, (.012, .009, .006, 1), c)
    if moss: g = N.new('ShaderNodeNewGeometry'); s = N.new('ShaderNodeSeparateXYZ'); ln(g.outputs['Normal'], s.inputs[0]); v = ma('ADD', ma('MULTIPLY', s.outputs[2], .42), ma('ADD', ma('MULTIPLY', sep.outputs[2], .42), ma('MULTIPLY', ma('SUBTRACT', noise(1.4), .47), 2))); c = mix(ma('MULTIPLY_ADD', ma('SUBTRACT', v, .44), 3.4, 'c'), c, mix(noise(7), (.012, .025, .003, 1), (.09, .13, .012, 1)))
    ln(c, bs.inputs['Base Color']); return m
F.show_mat = show_mat
MAKE = {}; GROUPS = {}
def piece(group, tris=30000, reach=1.6):
    def d(f):
        def g(k): k.limit = tris; k.reach = reach; f(k)
        MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
Y = eul((90, 0, 0)); ALONG = (0, 90, 0); XT = look((1, 0, 0)); FRONT = look((0, -1, 0)); FR = (90, 0, 0)     # FR: a lathe made with it looks to the camera (its top is -Y)

# ================================================================= small iron words
def pipe(k, pts, r, m='Rust', n=9, smooth=0, flanges=0, g=None):
    """a pipe with round corners; flanges = one every so many metres"""
    p = np.asarray(pts, float); q = p
    if len(p) > 2:
        q = [p[0]]
        for i in range(1, len(p) - 1):
            a, b = p[i - 1] - p[i], p[i + 1] - p[i]; c = min(r * 3.2, np.linalg.norm(a) * .45, np.linalg.norm(b) * .45); a, b = p[i] + unit(a) * c, p[i] + unit(b) * c; q += [(1 - t) ** 2 * a + 2 * t * (1 - t) * p[i] + t * t * b for t in np.linspace(0, 1, 5)]
        q = np.array(q + [p[-1]])
    g = k.r.uniform(.2, .8) if g is None else g; k.tube(q, r, m, n, g)
    if flanges:
        for a, b in zip(p[:-1], p[1:]):
            L = np.linalg.norm(b - a); c = int(L / flanges); d = unit(b - a)
            for i in range(c): o = a + (b - a) * (i + .5) / c; [k.lathe([(r, s * .012 - .012), (r * 1.6, s * .012 - .012), (r * 1.6, s * .012 + .012), (r, s * .012 + .012)], o + d * (s * .016), m, max(8, n), g * .8) if 0 else None for s in ()]; collar(k, o, d, r, m, g)
def collar(k, o, d, r, m='Rust', g=.5, w=.03, n=12):
    q = look(d); a = np.arange(n) * T / n; pr = [(r * .95, -w), (r * 1.65, -w), (r * 1.65, w), (r * .95, w)]; P = np.array([[(cos(t) * x, sin(t) * x, z) for x, z in pr] for t in a]); k.net(P @ q.T + np.asarray(o, float), m, True, False, g, smooth=False); k.rivets([q @ A(cos(t) * r * 1.35, sin(t) * r * 1.35, w) + o for t in np.arange(6) * T / 6], r * .16, m, d, 5, g)
def turnwheel(k, at, r, d=(0, -1, 0), m='EnamelRed', spokes=5, stem=.12):
    q = look(d); at = np.asarray(at, float); o = at + unit(d) * stem; k.ring(o, r, r * .11, m, 22, 7, .5, q); k.tube([at, o + unit(d) * .02], r * .13, 'Steel', 7, .4); k.ball(o, r * .2, m, 8, .6)
    for i in range(spokes): t = T * i / spokes + .3; k.tube([o, o + q @ A(cos(t) * r, sin(t) * r, 0)], r * .07, m, 5, .5)
F.LOOK['EnamelRed'] = ((.24, .02, .02), (.42, .06, .05), None, 1, .6, 0)
def gauge(k, at, r, d=(0, -1, 0), lit='GlassGold', rim='Copper'):
    q = look(d); at = np.asarray(at, float); a = np.arange(18) * T / 18
    with k.at(at, turn=q): k.lathe([(r * 1.1, -.03), (r * 1.12, .02), (r * 1.02, .045), (r * .9, .03)], m=rim, n=18, g=.5); k.lathe([(r * .92, .022), (.001, .022)], m='Paper', n=18, g=k.r.uniform(.1, .7)); t = k.r.uniform(.3, 2.8); k.tube([(-cos(t) * r * .15, -sin(t) * r * .15, .032), (cos(t) * r * .75, sin(t) * r * .75, .032)], [r * .06, r * .02], 'Coal', 4, .2); [k.box((cos(t) * r * .76, sin(t) * r * .76, .026), (r * .14, r * .035, .006), 'Coal', turn=eul((0, 0, math.degrees(t))), g=.1) for t in np.linspace(-.5, pi + .5, 9)]; lit and k.ball((0, r * 1.02, .05), r * .1, lit, 6, .8)
def lampcage(k, at, d=(0, -1, 0), s=1.0, glass='GlassGold'):
    q = look(d)
    with k.at(at, turn=q, size=s):
        k.lathe([(.17, 0), (.17, .04), (.12, .06), (.12, .12), (.10, .13)], m='Rust', n=14, g=.4); k.lathe([(.085, .12), (.095, .2), (.08, .28), (.04, .32), (.001, .33)], m=glass, n=14, g=.8); [k.tube([(cos(t) * .125, sin(t) * .125, .1), (cos(t) * .135, sin(t) * .135, .22), (cos(t) * .09, sin(t) * .09, .34), (0, 0, .38)], .011, 'Iron', 5, .5) for t in np.arange(6) * T / 6]; [k.ring((0, 0, z), r, .01, 'Iron', 16, 5, .5) for z, r in ((.17, .136), (.27, .122))]; k.rivets([(cos(t) * .145, sin(t) * .145, .04) for t in np.arange(4) * T / 4], .016, 'Iron', (0, 0, 1), 5)
def leafcloud(k, pts, size=(.08, .2), m='Ivy', per=1, droop=.5, b=.3):
    """single leaves round points"""
    P = np.repeat(np.asarray(pts, float).reshape(-1, 3), per, 0); n = len(P)
    if not n: return
    r = np.random.RandomState(k.r.randrange(1 << 30)); P = P + r.normal(0, .06, (n, 3)); s = r.uniform(*size, n)[:, None]; d = unit(np.stack([r.normal(0, 1, n), r.normal(-.5, .8, n), r.normal(-droop, .5, n)], 1)); w = unit(np.cross(d, unit(r.normal(0, 1, (n, 3)) + (0, 0, 1.4)))); u = np.cross(w, d)
    V_ = np.stack([P, P + d * s * .28 + w * s * .44 + u * s * .10, P + d * s * .52 + w * s * .20 + u * s * .03, P + d * s * 1.08 - u * s * .10, P + d * s * .52 - w * s * .20 + u * s * .03, P + d * s * .28 - w * s * .44 + u * s * .10], 1).reshape(-1, 3); i = np.arange(n)[:, None] * 6; g = np.repeat(r.uniform(0, 1, n), 6); k.add(V_, np.concatenate([i + (0, 1, 2), i + (0, 2, 3), i + (0, 3, 4), i + (0, 4, 5)]).astype(int), m, g, np.tile([0, b, b, b * 1.6, b, b], n), False)
def vine(k, pts, r=.025, leaves=14, m='Ivy', size=(.08, .19), n=None):
    p = spline(pts, n or max(6, len(pts) * 5)); p = p + np.stack([nz(p * 2.1 + i * 9, 3) * .06 for i in range(3)], 1); q = np.linspace(0, 1, len(p)); k.tube(p, r * (1 - .7 * q), 'Bark', 5, .3); L = np.linspace(.05, 1, leaves) * (len(p) - 1); i = L.astype(int).clip(0, len(p) - 2); leafcloud(k, p[i] + (p[i + 1] - p[i]) * (L - i)[:, None], size, m)
def fern(k, at, s=.6, n=9, m='Ivy'):
    at = np.asarray(at, float)
    for i in range(n):
        a = T * i / n + k.r.uniform(-.3, .3); L = s * k.r.uniform(.7, 1.15); h = L * k.r.uniform(.5, .95); t = np.linspace(0, 1, 9); mid = np.stack([cos(a) * L * t, sin(a) * L * t, h * np.sin(t * pi * .72)], 1) + at; sd = A(-sin(a), cos(a), 0); w = L * .19 * np.sin(np.clip(t * 1.02, 0, 1) * pi) ** .7; g = k.r.random()
        for q in (-1, 1): P = np.stack([mid, mid + sd * (q * w)[:, None] + (0, 0, -.03 * s)], 1); zig = P.copy(); zig[1::2, 1] = mid[1::2] + (P[1::2, 1] - mid[1::2]) * .35; k.net(zig, m, g=g, b=np.stack([t * .3, t * .5], 1), flip=q < 0, smooth=False)
def barnacles(k, f, n, size=(.02, .06), m='Shell'):
    """f(random) -> (point, way out)"""
    for _ in range(n):
        p, d = f(k.r); s = k.r.uniform(*size); q = look(d)
        with k.at(p, turn=q): k.lathe([(s, 0), (s * .8, s * .6), (s * .45, s * 1.1), (s * .3, s * 1.05), (s * .2, s * .5)], m=m, n=6, g=k.r.random())
def crust(k, f, nu, nv, m, seed, out=.05, cut=.12, g=.5, b=0.0):
    """a rough growth on a surface: f(u, v) -> points, way out; only where the noise is high"""
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); P, N_ = f(u, v); h = fbm(P * 1.6, seed, 3); keep = h > cut; P = P + N_ * (out * np.clip(h - cut, 0, 1) * 4 - .015)[..., None]; q = strip(nu, nv); q = q[keep.ravel()[q].any(1)]; k.add(P.reshape(-1, 3), q, m, g, b)
def plateface(k, x0, x1, z0, z1, f, m, g=None, step=.25, bump=.02, seed=0, dark=None, b=0.0, hole=None, lip=.02, flip=False):
    """one steel plate on a curved wall: f(x, z) -> point, way out"""
    nx = max(2, int((x1 - x0) / step) + 1); nv = max(2, int((z1 - z0) / step) + 1); x, z = np.meshgrid(np.linspace(x0, x1, nx), np.linspace(z0, z1, nv), indexing='ij'); P, N_ = f(x, z); e = np.minimum(np.minimum(x - x0, x1 - x), np.minimum(z - z0, z1 - z)); d = bump * fbm(np.stack([x, z, x * 0 + seed], -1) * 1.7, seed % 97, 3) + lip * (e > 1e-6); P = P + N_ * d[..., None]
    dk = np.clip(.62 + 2.2 * e, 0, 1) if dark is None else dark(x, z) * np.clip(.62 + 2.2 * e, 0, 1); q = strip(nx, nv); q = q if not flip else q[:, ::-1]
    if hole is not None: h = hole(P); q = q[~h.ravel()[q].any(1)]
    k.add(P.reshape(-1, 3), q, m, k.r.random() if g is None else g, (b(P) if callable(b) else np.full(x.shape, b)).ravel(), True, dk.ravel())
def streaks(x, z, top, seed=0, deep=.55, long=1.6): s = np.clip(nz(np.stack([x * 5.5, z * .25, x * 0 + seed], -1), 4) - .1, 0, 1) * 1.5; return 1 - deep * np.clip(s, 0, 1) * np.exp(-np.clip(top - z, 0, 9) / long)

# ================================================================= the hull
LIST = 8.0; ROLL = eul((LIST, 0, 0)); BREAK = 13.0; UP = 10.5; HOLE = (-14.0, 2.45, 1.2)      # lists to the camera; broken behind the tower, the stern stands up; the wound: x, half width, lower edge
PROF = np.array([(0, -4), (1.3, -3.92), (2.7, -3.35), (3.85, -2.3), (4.42, -.9), (4.45, .35), (3.95, 1.35), (3.1, 2.0), (2.42, 2.3)]); SKIRT = np.array([(2.42, 2.3), (2.36, 2.6), (2.24, 3.3), (2.12, 3.86)])
_sp = spline(PROF, 60); _d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(_sp, axis=0), axis=1))]); GIRTH = _d[-1]
def ends(x): s = np.clip((x + 36) / 15, 0, 1); e = np.clip((36 - x) / 21, 0, 1); return s, e
def shape(x, y, z):
    """middle section -> the section at x"""
    s, e = ends(x); low = z < 2.3; w = np.where(low, np.maximum(s ** .62, .035) * np.maximum(e ** .72, .05), np.maximum(s ** .5, .06) * np.maximum(e ** .5, .22)); kz = -4 + 1.5 * (1 - s) ** 2.2 + 2.9 * (1 - e) ** 1.7; dz = 4 + .95 * (1 - s) ** 1.6 - .9 * (1 - e) ** 2; zz = kz + (z + 4) / 8 * (dz - kz); return np.stack([x - (1 - s) ** 4 * (zz + 1.5) * .42, y * w, zz], -1)
def roll(p):
    p = p @ ROLL.T; return p
def kink(p):
    """the stern broke off and stands up"""
    x = p[..., 0]; o = A(BREAK, 0, -1.5); q = (p - o) @ eul((0, -UP, 0)).T + o + (1.1, 0, .1); return np.where((x > BREAK)[..., None], q, p)
def body(x, t, side):
    """a point on the skin, t = metres from the keel up to the edge of the casing, and beyond it up the casing"""
    t = np.asarray(t, float); y = np.where(t < GIRTH, np.interp(t, _d, _sp[:, 0]), np.interp(t - GIRTH, [0, .3, 1.0, 1.57], SKIRT[:, 0])); z = np.where(t < GIRTH, np.interp(t, _d, _sp[:, 1]), np.interp(t - GIRTH, [0, .3, 1.0, 1.57], SKIRT[:, 1])); return shape(x, y * side, z)
def skinpt(x, t, side):
    h = .05; P = body(x, t, side); n = np.cross(body(x + h, t, side) - body(x - h, t, side), body(x, t + h, side) - body(x, t - h, side)) * -side; return P, unit(n)
def wound(P, more=0.0):
    """inside the torn hole (after the roll)"""
    x, y, z = P[..., 0], P[..., 1], P[..., 2]; r = np.stack([x * 1.9, z * 1.9, y * 0], -1); j = .75 * nz(r * .8, 41) + .35 * nz(r * 2.1, 42); return (np.abs(x - HOLE[0]) < HOLE[1] + j - more + .35 * np.clip(z - 2, 0, 1)) & (z > HOLE[2] + .10 + .12 * nz(r, 44) + more) & (y < 1.1 + j)
TOP = GIRTH + 1.57
def hull(k, x0, x1):
    fx = lambda p: roll(kink(p)) if x0 >= BREAK else roll(p); R = k.r; xs = np.linspace(x0, x1, int(round((x1 - x0) / 3)) + 1); rows = [0, 1.9, 3.6, 5.1, 6.4, 7.6, 8.7, GIRTH, TOP]; nearx = lambda x: abs(x - HOLE[0]) < 5
    def on(x, t, side): P, n = skinpt(x, t, side); q = fx(P); e = fx(P + n * .1) - q; return q, unit(e)
    # the inner skin and the ribs: seen where plates are gone
    for side in (-1, 1):
        x, t = np.meshgrid(np.linspace(x0 + .05, x1 - .05, int((x1 - x0) / .5)), np.linspace(0, TOP, 26), indexing='ij'); P, n = on(x, t, side); P = P - n * .16; q = strip(*x.shape); q = q[~wound(P, -.12).ravel()[q].any(1)] if side < 0 else q; k.add(P.reshape(-1, 3), q if side > 0 else q[:, ::-1], 'Rust', .12, 0, True, .4)
    for side in (-1, 1):
        for i, a in enumerate(xs[:-1]):
            b = xs[i + 1]
            for j in range(len(rows) - 1):
                off = 1.5 * (j % 2) * (0 < i); xa, xb = max(x0, a - off), min(x1, b - off + (1.5 if i == len(xs) - 2 and j % 2 else 0)); u, v = rows[j], rows[j + 1]; below = j < 4; seen = side < 0 and j >= 3; mid = fx(body(np.array((xa + xb) / 2), (u + v) / 2, side))
                if xb - xa < .2: continue
                gone = R.random() < (.09 if j >= 4 else .02) and abs(mid[0] - HOLE[0]) > 5
                if gone: [k.tube(on(np.full(6, q), np.linspace(u, v, 6), side)[0], .06, 'Rust', 5, .3) for q in np.arange(xa + .4, xb, .7)]; continue
                curl = R.random() < (.16 if j >= 4 else 0); cx, cz, cr = R.choice((xa, xb)), R.choice((u, v)), R.uniform(.5, 1.1); dents = [(R.uniform(xa, xb), R.uniform(u, v), R.uniform(.35, .9), R.uniform(.05, .16)) for _ in range(R.randrange(3))]
                def f(x, t, side=side, curl=curl, cx=cx, cz=cz, cr=cr, dents=dents):
                    P, n = on(x, t, side); d = x * 0
                    for q, w, r, h in dents: d = d - h * np.exp(-((x - q) ** 2 + (t - w) ** 2) / r ** 2)
                    if curl: d = d + .55 * np.clip(1 - np.hypot(x - cx, t - cz) / cr, 0, 1) ** 1.6
                    if side < 0 and abs(mid[0] - HOLE[0]) < 6: w = np.maximum(np.abs(P[..., 0] - HOLE[0]) - HOLE[1], (HOLE[2] - P[..., 2]) * 1.0); d = d + (.5 + .35 * nz(P * 1.4, 6)) * np.exp(-np.clip(w, 0, 9) / .33) * (P[..., 2] > .5)   # torn outward
                    return P + n * d[..., None], n
                near = side < 0 and abs(mid[0] - HOLE[0]) < 5 and j >= 4; st = .11 if near else .24 if seen else .45 if j >= 4 else .8; m = 'Primer' if j < 3 or (j == 3 and R.random() < .5) else 'Hull' if R.random() < .72 else 'Rust'
                plateface(k, xa - .03, xb + .03, u - .03, v + .03, f, m, R.choice((.1, .25, .4, .6, .8)) + R.uniform(-.05, .05), st, .015, R.randrange(9999), lambda x, z, v=v: streaks(x, z, v, k.seed), lambda P: np.clip((P[..., 2] - .4) * .16 + .35 * nz(P * .35, 9), 0, .75) + .45 * np.exp(-(P[..., 2] / .45) ** 2), (lambda P: wound(P)) if near else None, .012 + .012 * ((i + j) % 2), side > 0)
                if seen and mid[2] > -.6:   # rivets along the seams
                    for x_ in (xa + .1,): t_ = np.arange(u + .1, v - .05, .2); P, n = f(x_ + t_ * 0, t_); [k.rivets([p + q * .02], .032, m, q, 5, .5) for p, q in zip(P, n) if not wound(p[None])[0]]
                    t_ = v - .1; x_ = np.arange(xa + .1, xb, .24); P, n = f(x_, x_ * 0 + t_); [k.rivets([p + q * .02], .03, m, q, 5, .5) for p, q in zip(P, n) if not wound(p[None])[0]]
    # deck: a steel edge and half rotten boards on beams
    dk = lambda x, y, h=0.0: fx(shape(np.asarray(x, float), np.asarray(y, float), np.asarray(x, float) * 0 + 3.9) + (0, 0, h)); xx = np.linspace(x0, x1, int((x1 - x0) / .5)); keep = lambda p: not (abs(p[0] - HOLE[0]) < HOLE[1] + .5 and p[1] < .9)
    for side in (-1, 1): P = np.stack([dk(xx, xx * 0 + side * 2.14, -.03), dk(xx, xx * 0 + side * 2.12, .05), dk(xx, xx * 0 + side * 1.84, .05), dk(xx, xx * 0 + side * 1.84, -.06)], 1); q = strip(len(xx), 4); q = q[[keep(P.reshape(-1, 3)[w].mean(0)) or side > 0 for w in q]]; k.add(P.reshape(-1, 3), q if side < 0 else q[:, ::-1], 'Hull', .5, .5, False)
    P = np.stack([dk(xx, xx * 0 + y, -.3) for y in np.linspace(-1.9, 1.9, 6)], 1); q = strip(len(xx), 6); q = q[[keep(P.reshape(-1, 3)[w].mean(0)) for w in q]]; k.add(P.reshape(-1, 3), q, 'Rust', .05, 0, True, .35)
    for x in np.arange(x0 + .3, x1, .75):
        a, b = dk(x, -1.85, -.1), dk(x, 1.85, -.1); a = a if keep(a) else (a + b) / 2 + (0, .3, 0); k.tube([a, b], .07, 'Rust', 4, .3)
    rot = lambda x, y: .5 + .5 * nz(A(x * .22, y * .5, 7.), 12)
    for i, y in enumerate(np.linspace(-1.72, 1.72, 17)):
        x = x0 + R.uniform(0, 1.5) - 1.5
        while x < x1:
            L = R.uniform(1.8, 3.4); a, b = max(x, x0), min(x + L, x1); x += L + .02; bad = rot((a + b) / 2, y)
            if b - a < .3 or R.random() < .12 + .55 * ss(.5, .85, bad): continue
            if R.random() < .3: b = a + (b - a) * R.uniform(.35, .85)
            if abs((x0 >= BREAK) * 0 + (a + b) / 2 - 2) < 4.4 and x0 < 2 < x1 and abs(y) < 1.3: continue     # the tower stands here
            sag = R.uniform(-.16, -.02) if R.random() < .12 else 0; pa, pb = dk(a, y, .0), dk(b, y, sag)
            if not (keep(pa) and keep(pb)): continue
            c = (pa + pb) / 2; X = unit(pb - pa); up = unit(ROLL @ A(0, 0, 1) - X * np.dot(ROLL @ A(0, 0, 1), X)); y_ = np.cross(up, X); s, e = ends((a + b) / 2); w = .185 * max(s ** .5 * max(e ** .5, .22), .15); k.box(c, (np.linalg.norm(pb - pa), w, .05), 'Wood', turn=np.stack([X, y_, up], 1), g=R.uniform(.05, .7), b=.4, dark=R.uniform(.55, 1))
    # what grows: hanging vines, ferns, moss cushions
    for i in range(int((x1 - x0) * 1.15)):
        x = R.uniform(x0 + .5, x1 - .5); t0 = TOP + .05; L = R.uniform(1.0, 4.6)
        if abs(x - HOLE[0]) < 3.2 and L > 1.3: L = 1.0
        t = np.linspace(t0, t0 - L, 7); P, n = on(x + np.cumsum([R.uniform(-.14, .14) for _ in t]), t, -1); P = np.concatenate([[dk(x, -1.6, .08)], P + n * .09]); vine(k, P, R.uniform(.015, .035), int(L * 9), size=(.09, .22))
    for i in range(int((x1 - x0) * .7)):
        p = dk(R.uniform(x0 + .5, x1 - .5), R.uniform(-1.9, 1.9), .04)
        if keep(p): fern(k, p, R.uniform(.3, .75), R.randrange(6, 10), R.choice(('Ivy', 'Ivy', 'Kelp'))) if R.random() < .6 else k.ball(p, (R.uniform(.15, .45), R.uniform(.12, .3), R.uniform(.05, .13)), 'Moss', 9, R.random(), .3)
    def spot(r):
        x = r.uniform(x0 + .2, x1 - .2); t = r.uniform(4.2, 6.6); P, n = on(np.array(x), np.array(t), -1); return P + n * .02, n
    for _ in range(int((x1 - x0) * 5)):
        p, d = spot(R)
        if -.7 < p[2] < .55: barnacles(k, lambda r, p=p, d=d: (p, d), 1, (.03, .075))
    return on, dk, fx
def rail(k, dk, x0, x1, y, holes=(), step=1.6):
    xs = np.arange(x0, x1, step); tops = []
    for x in xs:
        a = dk(x, y, .02); q = ROLL @ A(k.r.uniform(-.1, .1), k.r.uniform(-.22, .1), 1); b = a + unit(q) * .95; tops.append((a, b)); k.tube([a, (a + b) / 2, b], .022, 'Rust', 6, .4); k.ball(b, .035, 'Rust', 6, .5)
    for i in range(len(xs) - 1):
        for h in (.52, .98):
            if k.r.random() < .3: continue
            a, b = [t[0] + (t[1] - t[0]) * h for t in (tops[i], tops[i + 1])]; k.tube([a, (a + b) / 2 - (0, 0, k.r.uniform(.03, .2)), b], .009, 'Iron', 4, .4)
def bollard(k, at): [k.lathe([(.12, 0), (.1, .03), (.09, .22), (.13, .25), (.12, .3), (.001, .32)], at + ROLL @ A(q * .22, 0, 0), 'Rust', 12, .4, .4) for q in (-1, 1)]; k.box(at, (.8, .34, .05), 'Rust', turn=ROLL, g=.5)
def deckhatch(k, at, open_=0):
    with k.at(at, turn=ROLL): k.lathe([(.52, 0), (.52, .22), (.44, .24), (.42, .1)], m='Hull', n=26, g=.6, b=.4); k.rivets([(cos(a) * .55, sin(a) * .55, .03) for a in np.arange(14) * T / 14], .03, 'Rust', (0, 0, 1), 5)
    with k.at(at + ROLL @ A(0, .5 if open_ else 0, .26), turn=ROLL @ eul((-open_, 0, 0))): k.lathe([(.01, -.02), (.52, -.02), (.54, .03), (.4, .1), (.001, .14)], (0, -.5 if open_ else 0, 0), 'Rust', 26, .5, .4); turnwheel(k, (0, -.5 if open_ else 0, .13), .22, (0, 0, 1), 'Rust', 4, .1)

@piece('outside', 46000, 2.6)
def sb_hull_a(k):
    """bow, x -36 .. -9, with the wound"""
    on, dk, fx = hull(k, -36.0, -9.0); R = k.r
    # torpedo doors: two on each side, one stands open
    for side in (-1, 1):
        for i, (x, t) in enumerate(((-30.2, 5.6), (-30.6, 7.3))):
            P, n = on(np.array(x), np.array(t), side)
            with k.at(P + n * .02, turn=look(n, (1, 0, 0))):
                k.lathe([(.62, -.25), (.62, .06), (.54, .09), (.44, .07), (.42, -.2)], m='Hull', n=30, g=.35, b=.2); k.lathe([(.42, -.18), (.001, -.18)], m='Void', n=24); k.rivets([(cos(a) * .58, sin(a) * .58, .08) for a in np.arange(16) * T / 16], .03, 'Rust', (0, 0, 1), 5)
                if side < 0 and i == 0: k.lathe([(.27, -.6), (.27, .16), (.24, .32), (.15, .44), (.001, .49)], m='Copper', n=24, g=.25); k.ring((0, 0, .1), .275, .015, 'Rust', 24, 5)
                else: k.lathe([(.43, .02), (.41, .07), (.25, .12), (.001, .14)], m='Rust', n=28, g=.6); [k.box((0, q * .2, .12), (.7, .05, .06), 'Rust', g=.4) for q in (-1, 1)]
            if side < 0 and i == 0:   # the open door hangs down
                with k.at(P + n * .28 + (.0, 0, -.72), turn=look(unit(n + (0, 0, -.9)), (1, 0, 0))): k.lathe([(.001, -.05), (.44, -.05), (.45, .02), (.25, .08), (.001, .1)], m='Rust', n=28, g=.6); [k.box((0, q * .2, .08), (.7, .05, .06), 'Rust') for q in (-1, 1)]
    # stem bar, net cutter, bow planes, anchor in its pocket
    t = np.linspace(.3, TOP, 26); P = (on(np.full(26, -35.9), t, -1)[0] + on(np.full(26, -35.9), t, 1)[0]) / 2; k.tube(P - (.06, 0, 0), .11, 'Rust', 8, .3); top = P[-1]
    k.tube(spline([top + (.5, 0, 0), top + (.4, 0, .75), top + (.0, 0, 1.0), top + (-.35, 0, .55)], 14), .05, 'Rust', 7, .5); [k.gem(top + A(.35 - .15 * i, 0, .82 + .08 * sin(i)), .09, 'Rust', 5, eul((0, 90, 0)), .4) for i in range(4)]
    for side in (-1, 1):
        o, n = on(np.array(-31.6), np.array(9.4), side); o = o + n * .1; y = side * 1.0; k.slab(lambda u, v, y=y, o=o: np.stack([o[0] - .6 + 1.6 * u + .2 * v, o[1] + y * v * 1.7, o[2] - v * .25 + .07 * np.sin(u * 7 + v * 4) * v], -1), 8, 8, .1, 'Hull', .5, .3, flip=side > 0); k.tube([o - n * .3, o + (0, y * .4, 0)], .11, 'Rust', 9)
    P, n = on(np.array(-27.5), np.array(9.3), -1)
    with k.at(P + n * .12 + (0, 0, .05), turn=look(n, (1, 0, 0))): k.tube([(0, -.9, .02), (0, .35, .02)], .07, 'Rust', 8, .4); k.tube(spline([(-.55, -.45, .05), (-.4, -.85, .05), (0, -1.0, .05), (.4, -.85, .05), (.55, -.45, .05)], 14), .07, 'Rust', 8, .4); k.ring((0, .45, .02), .12, .035, 'Rust', 14, 6)
    # inside the wound: floor of plates, back in the dark, torn ribs, pipes, cables, a warm bulb
    x, w, z = HOLE; k.box((x, -1.0, z - .06), (w * 2 + 1.2, 4.8, .12), 'SubDeck', g=.3); [k.box((x + a, -1.4, z + .015), (.94, 3.9, .03), 'SubDeck', g=R.random(), rot=(0, 0, R.uniform(-1, 1))) for a in np.arange(-2.4, 2.5, .97)]; [k.rivets([(x + a, b, z + .03) for a in np.arange(-2.7, 2.8, .485)], .02, 'Rust', (0, 0, 1), 5) for b in (-3.2, -1.6)]
    u = np.linspace(-1, 1, 14); q = np.linspace(0, 1, 9); U, Q = np.meshgrid(u, q, indexing='ij'); k.net(np.stack([x + U * (w + .5), .85 + .3 * (1 - U ** 2) - .9 * np.clip(Q - .55, 0, 1) ** 1.5, z + Q * 2.55], -1), 'SubWall', g=.35, dark=.8, flip=False)
    k.lathe([(.98, .02), (1.0, .1), (.84, .14), (.82, -.1)], (x + .1, .93, z + 1.12), 'Hull', 32, .4, rot=FR); k.lathe([(.83, .0), (.001, .0)], (x + .1, .9, z + 1.12), 'Void', 28, rot=FR); k.rivets([(x + .1 + cos(a) * .92, .81, z + 1.12 + sin(a) * .92) for a in np.arange(20) * T / 20], .03)
    for a in np.linspace(-w - .1, w + .1, 6):
        h = R.uniform(.5, 1.9); p = [(x + a, .8, z + 2.4), (x + a * 1.02, -.6, z + 2.6)] if abs(a) < w - .3 else [(x + a, -3.2, z + .0), (x + a * 1.04, -3.35, z + h * .6), (x + a * 1.12 + R.uniform(-.2, .2), -3.7 - .2 * h, z + h)]; k.tube(spline(p, 8) if len(p) > 2 else p, .055, 'Rust', 6, .4)
    pipe(k, [(x - w - .3, .7, z + 2.0), (x - .9, .6, z + 2.05), (x - .5, -.3, z + 1.7)], .06, 'Copper'); pipe(k, [(x + w + .4, .7, z + 1.8), (x + 1.4, .7, z + 1.85), (x + 1.4, .7, z + .1)], .05, 'Rust'); lampcage(k, (x - 1.6, .72, z + 1.75), (0, -1, -.2), 1.1)
    for i in range(7): a = x + R.uniform(-w, w); b = a + R.uniform(-.8, .8); k.tube(spline([(a, -1.2, z + 2.6), ((a + b) / 2, -1.6, z + 2.6 - R.uniform(.4, 1.2)), (b, -1.3 - R.uniform(0, .9), z + 2.4)] if i < 4 else [(a, -1.3, z + 2.6), (a + .05, -1.35, z + 1.9), (a - .08, -1.4, z + 2.4 - R.uniform(.8, 1.7))], 12), .018, 'Coal', 5, .6)
    gz = lambda a: z + 2.62 - .5 * math.cos((a - x) / (w + .9) * pi / 2) ** 2 + .05 * math.sin(a * 5); k.tube([(a, -2.45 - .25 * math.cos((a - x) / (w + .9) * pi / 2), gz(a)) for a in np.linspace(x - w - .9, x + w + .9, 22)], .07, 'Rust', 5, .35)     # a deck girder that still holds, bent
    for i in range(13): a = x + R.uniform(-w - .3, w + .3); vine(k, [(a, -2.6, gz(a) + .06), (a, -2.76, gz(a) - .15), (a + R.uniform(-.1, .1), -2.72, gz(a) - R.uniform(.4, 1.0))], .014, 13, size=(.08, .17))
    for i in range(26):     # tongues of plate, torn outward all round the hole
        q = i / 26; side = -1 if q < .4 else 1 if q > .6 else 0; h = z + .15 + (q / .4 if side < 0 else (1 - q) / .4 if side else 0) * 2.3; o = (np.array(x + side * (w + .25)) if side else np.array(x + (q - .5) / .1 * w)); t = np.interp(h if side else z + .25, [-.6, 1.2, 1.75, 2.1, 3.6], [6.2, 8.0, 9.0, GIRTH + .1, TOP]); P, n = on(o, np.array(t), -1); d = A(-side, 0, .25 * R.uniform(-1, 1)) if side else A(R.uniform(-.3, .3), 0, 1.0); d = unit(d - n * np.dot(d, n)); c = np.cross(n, d); L, W_ = R.uniform(.45, 1.1), R.uniform(.18, .42); cu = R.uniform(.5, 1.3)
        k.slab(lambda u, v, P=P, n=n, d=d, c=c, L=L, W_=W_, cu=cu: P + n * .05 - d * .25 + d * (np.sin(v * cu * 1.4) / (cu * 1.4) * L * 1.2)[..., None] + n * ((1 - np.cos(v * cu * 1.4)) / (cu * 1.4) * L * 1.3)[..., None] + c * ((u - .5) * 2 * W_ * (1 - v) ** .7 + .08 * np.sin(v * 9 + P[0]))[..., None], 5, 8, .03, R.choice(('Hull', 'Rust', 'Rust')), R.uniform(.1, .8), .2)
    for i in range(9): s = R.uniform(.3, .8); a = R.choice((-1, 1)) * R.uniform(1.2, w); k.slab(lambda u, v, s=s: np.stack([(u - .5) * s, (v - .5) * s * 1.3, .12 * np.sin(u * 4 + v * 3)], -1), 5, 5, .025, 'Rust', .5) if 0 else k.box((x + a, -2.9 + R.uniform(-.3, .8), z + .08), (s, s * .5, .03), 'Rust', (R.uniform(-15, 15), R.uniform(-15, 15), R.uniform(0, 180)))
    rail(k, dk, -33.5, -18.0, -2.0); rail(k, dk, -34, -10, 2.0); [bollard(k, dk(q, -1.6, .05)) for q in (-31.5, -20)]; deckhatch(k, dk(-22.5, 0, .02), 0); k.lathe([(.3, 0), (.26, .06), (.2, .3), (.3, .42), (.22, .5), (.001, .52)], dk(-29.5, 0, .02), 'Rust', 18, .4, .4)
    a, b = dk(-34.3, 0, .9), dk(-9.5, 0, 2.9); k.tube([a + (b - a) * q - (0, 0, 1.0 * sin(q * pi)) for q in np.linspace(0, 1, 16)], .018, 'Iron', 5, .5); [vine(k, [a + (b - a) * q - (0, 0, 1.0 * sin(q * pi)), a + (b - a) * q - (0, 0, 1.0 * sin(q * pi) + R.uniform(.3, 1.0))], .01, 9) for q in np.linspace(.12, .9, 9)]
@piece('outside', 42000, 2.6)
def sb_hull_b(k):
    """middle, x -9 .. 13, the tower stands at x 2"""
    on, dk, fx = hull(k, -9.0, BREAK); R = k.r; rail(k, dk, -8.5, -3.5, -2.0); rail(k, dk, 7.5, 12.5, -2.0); rail(k, dk, -8.5, 12.5, 2.0); deckhatch(k, dk(9.4, -.3, .02), 105); [bollard(k, dk(q, -1.6, .05)) for q in (-8.4, 11.3)]
    for a in (-6.5, 7.2): k.lathe([(.16, 0), (.15, .4), (.3, .55), (.33, .7), (.2, .72), (.18, .5)], dk(a, 1.2, .02), 'Rust', 16, .4, .3)
    # slots along the foot of the casing, a long tank rail, a chain that hangs
    for x in np.arange(-8.6, 12.6, .62):
        P, n = on(np.array(x), np.array(GIRTH + .42), -1)
        if R.random() < .85: k.box(P + n * .025, (.3, .05, .13), 'Void', turn=look(n, (1, 0, 0)) @ eul((90, 0, 0)))
    x = np.linspace(-8.8, 12.6, 38); P, n = on(x, x * 0 + 7.5, -1); k.tube(P + n * .1, .06, 'Rust', 7, .4); [k.tube([p - q * .1, p + q * .1], .05, 'Rust', 6) for p, q in zip(P[::4], n[::4])]
    # the broken end: ribs, pipes and cables hang into the crack
    for i in range(16): t = R.uniform(1, TOP); s = R.choice((-1, 1)); P, n = on(np.array(BREAK - .2), np.array(t), s); P = P - n * R.uniform(.1, .7); k.tube(spline([P - (.5, 0, 0), P, P + (R.uniform(.2, .8), 0, -R.uniform(0, .4)), P + (R.uniform(.5, 1.0), R.uniform(-.2, .2), -R.uniform(.3, 1.0))], 10), R.uniform(.015, .07), R.choice(('Rust', 'Rust', 'Copper', 'Coal')), 6)
@piece('outside', 44000, 2.6)
def sb_hull_c(k):
    """stern, x 13 .. 36, broken off and standing up: screws and rudders out of the water"""
    on, dk, fx = hull(k, BREAK, 36.0); R = k.r; rail(k, dk, 14, 27, -1.9); rail(k, dk, 14, 27, 1.9); deckhatch(k, dk(20.5, 0, .02), 0); W = fx
    G_ = lambda *p: W(A(*p)); turn = ROLL @ eul((0, -UP, 0))
    for i in range(14): t = R.uniform(1, TOP); s = R.choice((-1, 1)); P, n = on(np.array(BREAK + .2), np.array(t), s); P = P - n * R.uniform(.1, .7); k.tube(spline([P + (.5, 0, 0), P, P + (-R.uniform(.2, .7), 0, -R.uniform(0, .4)), P + (-R.uniform(.4, .8), R.uniform(-.2, .2), -R.uniform(.3, 1.0))], 10), R.uniform(.02, .07), 'Rust', 6)
    # a dark wall just inside the break
    a = np.linspace(-pi, pi, 40); t = np.abs(a) / pi * TOP; P = np.stack([on(np.array(BREAK + .5), np.array(q), -1 if w < 0 else 1)[0] for q, w in zip(t, a)]); c = P.mean(0); k.add(np.concatenate([P * .96 + c * .04, [c]]), [(i, i + 1, 40) for i in range(39)], 'Rust', .05, 0, True, .22)
    for side in (-1, 1):
        o = G_(33.4, side * 1.75, -1.75); a = G_(26.5, side * 1.3, -2.0); k.tube([a, o], .15, 'Rust', 12, .4); d = unit(o - a); screw(k, o + d * .25, 1.15, d, 'Bronze', 3); [k.tube([G_(32.6, side * 1.7, -1.72), G_(32.0, side * .25, z)], .09, 'Hull', 6, .4) for z in (-1.0, -2.6)]
        with k.at(G_(35.4, side * 1.75, -1.6), turn=turn): k.slab(lambda u, v: np.stack([(u - .35) * 1.35 * (1 - .15 * v), .05 * np.sin(u * 5), (v - .5) * 2.3], -1), 9, 11, .09, 'Hull', .5, .3); [k.box((-.05, 0, z), (1.2, .13, .05), 'Rust') for z in (-.7, 0, .7)]; k.tube([(-.1, 0, -1.3), (-.1, 0, 1.6)], .07, 'Rust', 8)
        with k.at(G_(33.6, side * .7, -.75), turn=turn): k.slab(lambda u, v, s=side: np.stack([(u - .5) * 1.5, s * v * 2.0, .05 * np.sin(u * 5 + v * 3)], -1), 8, 10, .1, 'Hull', .4, .4, flip=side < 0); k.tube(spline([(-.9, side * .2, 0), (-.4, side * 2.1, 0), (.8, side * 2.15, 0)], 12), .05, 'Rust', 7)
        for i in range(8): p = G_(R.uniform(29, 34.5), side * R.uniform(.4, 1.6), -1.4); vine(k, [p, p - (0, 0, .5), p - (R.uniform(-.1, .1), 0, R.uniform(.8, 1.9))], .014, 12, 'Kelp', (.1, .26))
def screw(k, at, r, d, m='Bronze', blades=3):
    with k.at(at, turn=look(d)):
        k.lathe([(.2 * r, -.3 * r), (.24 * r, 0), (.18 * r, .25 * r), (.001, .42 * r)], m=m, n=20, g=.5)
        for b in range(blades):
            a0 = T * b / blades; bad = .25 if b == 1 else 0
            def f(u, v, a0=a0, bad=bad): q = .2 * r + v * r * (.8 - bad * .25 * u); w = (u - .5) * (.35 + 1.15 * np.sin(np.clip(v * .92 + .1, 0, 1) * pi) ** .8) * r * .85; tw = .95 - .5 * v; s = v * v * .35; an = a0 + s + w * np.cos(tw) / np.maximum(q, .2 * r); return np.stack([np.cos(an) * q, np.sin(an) * q, w * np.sin(tw) + .06 * r * np.sin(v * 5 + u * 3) * bad * 4], -1)
            k.slab(f, 11, 16, .035 * r, m, lambda u, v: .3 + .5 * v, .2)
F.LOOK['Bronze'] = ((.2, .33, .26), (.62, .4, .18), None, 1, .5, 0)

# ================================================================= tower and what stands outside
@piece('outside', 60000, 2.4)
def sb_tower(k):
    """the conning tower with the list built in: stand its origin on the deck point (2, -.56, 3.88) of the hull without turning it"""
    R = k.r; f0 = .85
    with k.at((0, 0, -.12), turn=ROLL):
        def ring(z, a, out=0.0): L, W = 2.9 + .10 * z + out, 1.42 - .05 * z + out; c, s = np.cos(a), np.sin(a); e = np.sign(c) * np.abs(c) ** .82 * L; return np.stack([e + (.0 if out else 0), np.sign(s) * np.abs(s) ** .72 * W * (1 - .16 * (c < 0) * np.abs(c)), np.asarray(z) + 0 * c], -1)
        def fac(a, z): P = ring(z, a); n = unit(np.cross(ring(z, a + .02) - ring(z, a - .02), ring(z + .05, a) - ring(z - .05, a))); return P, n
        H = 2.75; nA = 14; edges = np.linspace(-pi, pi, nA + 1)
        for i in range(nA):
            for j, (z0, z1) in enumerate(((0, 1.35), (1.35, H))):
                a0, a1 = edges[i] - .015, edges[i + 1] + .015; cx = R.uniform(a0, a1); dn = R.uniform(0, .13)
                plateface(k, a0, a1, z0 - .02, z1 + .02, lambda a, z, cx=cx, dn=dn, z0=z0: (lambda P, n: (P + n * (-dn * np.exp(-((a - cx) ** 2 * 8 + (z - z0 - .6) ** 2 * 3)))[..., None], n))(*fac(a, z)), 'Hull' if R.random() < .7 else 'Rust', R.uniform(.05, .75), .13, .012, R.randrange(999), lambda a, z, z1=z1: streaks(a * 2.4, z, z1, 5, .6, 1.0), lambda P: np.clip(.2 + .3 * nz(P * .8, 3), 0, 1), None, .012 + .014 * ((i + j) % 2))
                [k.rivets([p + n * .02], .028, 'Rust', n, 5, .4) for p, n in zip(*fac(np.full(6, a0 + .05), np.linspace(z0 + .1, z1 - .1, 6)))]
        a = np.linspace(-pi, pi, 90)[:-1]; [k.tube(ring(z, a, o), r, m, 7, .4, closed=True) for z, o, r, m in ((.04, .04, .07, 'Rust'), (1.4, .05, .045, 'Rust'), (H, .05, .07, 'Rust'), (H + .32, .14, .05, 'Hull'))]; P = np.stack([ring(H, a, .02), ring(H + .3, a, .14), ring(H + .3, a, .08), ring(H - .08, a, -.05)], 1); k.net(P, 'Hull', True, False, .4, .3)
        # bridge floor of slats, openings, step irons, side lamps, a door
        [k.box((x, 0, H - .22), (.1, 2.5 * math.sqrt(max(.02, 1 - (x / 3.05) ** 4)), .05), 'Wood', g=R.uniform(.1, .7), b=.4, rot=(0, R.uniform(-3, 3), 0)) for x in np.arange(-2.7, 2.75, .125) if R.random() > .12]; k.box((0, 0, H - .5), (5.4, 2.4, .04), 'Rust', g=.05, dark=.35)
        k.lathe([(.48, 0), (.48, .3), (.4, .32), (.38, .05), (.001, .05)], (.6, .1, H - .2), 'Hull', 24, .4)
        with k.at((.6, .6, H + .12), (-100, 0, 0)): k.lathe([(.001, -.03), (.46, -.03), (.48, .03), (.3, .1), (.001, .12)], (0, -.48, 0), 'Rust', 24, .5); turnwheel(k, (0, -.48, .1), .2, (0, 0, 1), 'Rust', 4, .08)
        for x in (-1.6, -.2, 1.3): y = -1.42 * (1 - .16 * (x < 0) * .4) - .03; k.lathe([(.2, 0), (.2, .07), (.14, .09), (.13, .02)], (x, y + .06, 2.0), 'Copper', 18, .4, rot=FR); k.lathe([(.135, .05), (.001, .06)], (x, y + .06, 2.0), 'GlassGold' if x == -.2 else 'Void', 16, .3, rot=FR)
        k.box((.6, -1.46, .75), (.85, .1, 1.4), 'Rust', g=.6); k.box((.6, -1.5, .75), (.72, .06, 1.24), 'Hull', g=.2); turnwheel(k, (.6, -1.52, .8), .2, (0, -1, 0), 'Rust', 4); [k.box((.2, -1.53, z), (.16, .06, .07), 'Rust') for z in (.3, 1.2)]; [k.tube([(-.75, -1.42, z), (-.75, -1.55, z), (-.4, -1.55, z), (-.4, -1.42, z)], .018, 'Rust', 5) for z in np.arange(.3, 2.6, .3)]
        # wind deflector eyebrow, aft gun platform with rails, periscopes, horn, compass, aerial loop
        for q in (-1, 1): k.tube(ring(H + .55, np.linspace(.4, 1.25, 8) * q + 0, .1), .028, 'Rust', 6)
        plat = np.linspace(-pi / 2, pi / 2, 26); C = np.stack([2.9 + np.cos(plat) * 1.7, np.sin(plat) * 1.42, 0 * plat + 1.95], 1); k.add(np.concatenate([C, C - (0, 0, .1), [(2.6, 0, 1.95)]]), [(i, i + 1, 52) for i in range(25)] + [(i + 26, i + 27, i + 1, i) for i in range(25)], 'SubDeck', .3, .3); k.tube(C, .05, 'Rust', 6)
        for h in (.5, 1.0): k.tube(C + np.stack([0 * plat, 0 * plat, h + .06 * np.sin(plat * 5) * h], 1), .024, 'Rust', 6, .4)
        [k.tube([C[i], C[i] + (0, 0, 1.0)], .024, 'Rust', 6) for i in range(0, 26, 3)]; [k.tube([(4.2, q * .7, 1.9), (3.1, q * .8, .1)], .05, 'Rust', 6) for q in (-1, 1)]
        k.lathe([(.28, 0), (.26, .5), (.34, .55), (.3, .7), (.001, .74)], (3.4, 0, 1.95), 'Rust', 18, .4)
        for i, (x, y, h, lean, n) in enumerate(((-.7, .05, 3.3, (.25, -.1), .13), (-1.45, .1, 2.4, (-1.15, .1), .11))):
            k.lathe([(n + .16, 0), (n + .14, .55), (n + .08, .62), (n + .02, .62)], (x, y, H - .2), 'Hull', 20, .4); p = spline([(x, y, H), (x, y, H + h * .55), (x + lean[0] * .4, y + lean[1] * .4, H + h * .82), (x + lean[0], y + lean[1], H + h)], 18); k.tube(p, np.interp(np.linspace(0, 1, 18), [0, .55, .56, 1], [n, n, n * .72, n * .6]), 'Steel' if i == 0 else 'Hull', 14, .4); d = unit(p[-1] - p[-3]); e = p[-1]
            with k.at(e, turn=look(d, (0, 1, 0))): k.lathe([(n * .9, -.05), (n * 1.05, .1), (n * 1.0, .34), (n * .6, .42), (.001, .43)], m='Hull', n=16, g=.3); k.lathe([(n * .62, 0), (n * .55, .04), (.001, .05)], (-n * .98, 0, .2), 'GlassGold' if i == 0 else 'Mirror', 12, .7, rot=(0, -90, 0))
            vine(k, p[2:14] + (0, -n * 1.05, 0), .015, 16)
        k.tube([(1.7, .5, H), (1.7, .5, H + 1.5), (1.75, .45, H + 2.6)], .035, 'Rust', 7); k.ring((1.75, .45, H + 2.95), .36, .03, 'Rust', 28, 6, .5, Y); k.lathe([(.12, 0), (.1, .7), (.17, .75), (.17, .95), (.05, 1.0), (.001, 1.0)], (-2.1, -.2, H - .2), 'Copper', 16, .3); [k.tube([(-2.6, y, H), (-2.6, y, H + .8)], .02, 'Rust', 5) for y in (-.5, .5)]; k.tube([(-2.6, -.5, H + .8), (-2.6, .5, H + .8)], .02, 'Rust', 5)
        # green
        for i in range(34):
            q = R.uniform(-pi, 0) if i < 26 else R.uniform(0, pi); L = R.uniform(.5, 2.5); z = np.linspace(H + .3, H - L, 7); P, n = fac(q + np.cumsum([R.uniform(-.03, .03) for _ in z]), np.minimum(z, H)); P[:, 2] = z; vine(k, np.concatenate([[ring(H + .3, np.array(q), -.1)], P + n * .16]), R.uniform(.012, .028), int(L * 13) + 4)
        for i in range(9): fern(k, (R.uniform(-2.4, 4), R.uniform(-1.1, .9), 1.98 if i > 6 else H - .18), R.uniform(.35, .7), 8)
@piece('outside', 26000)
def sb_gun(k):
    """deck gun, list built in; muzzle to the bow (-X), a little up"""
    with k.at((0, 0, 0), turn=ROLL):
        k.lathe([(.85, 0), (.85, .06), (.62, .1), (.5, .3), (.42, .75), (.5, .85), (.5, .95), (.001, .96)], m='Rust', n=30, g=.4, b=.4); k.rivets([(cos(a) * .76, sin(a) * .76, .06) for a in np.arange(14) * T / 14], .035, 'Rust', (0, 0, 1), 6); [k.box((.1, y, 1.3), (.9, .1, .85), 'Hull', g=.35, b=.3) for y in (-.32, .32)]
        with k.at((0, 0, 1.55), (0, -7, 0)):
            k.lathe([(.001, 0), (.2, 0), (.21, .5), (.17, .55), (.16, 1.5), (.12, 1.56), (.1, 3.6), (.13, 3.62), (.13, 3.82), (.075, 3.83), (.07, 3.4)], (.85, 0, 0), 'Hull', 22, .35, rot=(0, -90, 0)); k.lathe([(.001, 0), (.24, 0), (.25, .45), (.2, .5), (.001, .5)], (1.1, 0, 0), 'Rust', 18, .5, rot=(0, -90, 0)); k.tube([(.6, 0, .3), (-1.4, 0, .24)], .09, 'Rust', 10, .5); k.tube([(.7, 0, -.26), (-.9, 0, -.22)], .07, 'Rust', 9); [k.ring((-x, 0, 0), .185, .03, 'Rust', 20, 6, .4, XT) for x in (.1, .5)]
            for y in (-.55, .55): turnwheel(k, (.5, y * .75, -.1), .22, (0, 1 if y > 0 else -1, 0), 'Rust', 4, .12); k.tube(spline([(.9, y * .6, -.2), (1.3, y * .9, -.3), (1.45, y, .0)], 9), .03, 'Rust', 6)
            k.box((.3, -.42, .28), (.5, .12, .14), 'Copper'); k.lathe([(.05, 0), (.05, .4), (.065, .42), (.05, .44)], (.45, -.42, .4), 'Copper', 12, rot=(0, -90, 0))
            vine(k, [(-.2, 0, .3), (-.8, -.15, .1), (-1.3, .05, .12), (-2.0, -.1, -.1), (-2.3, 0, -.7)], .02, 30); vine(k, [(-2.0, 0, .12), (-2.6, -.08, .1), (-2.75, 0, -.5)], .015, 14)
        for i in range(5): a = k.r.uniform(0, T); fern(k, (cos(a) * .9, sin(a) * .8, .03), k.r.uniform(.3, .55), 7)
@piece('outside', 9000)
def sb_mast(k):
    """an aerial mast, broken over, 5 m; wires hang from it"""
    k.lathe([(.3, 0), (.28, .05), (.14, .12), (.11, .5)], m='Rust', n=18, g=.4, b=.4); k.rivets([(cos(a) * .23, sin(a) * .23, .06) for a in np.arange(8) * T / 8], .03, 'Rust', (0, 0, 1)); p = spline([(0, 0, .3), (.03, 0, 2.2), (.12, 0, 3.4), (.35, -.05, 3.75), (1.2, -.2, 3.7), (2.3, -.4, 3.1)], 26); k.tube(p, np.linspace(.09, .04, 26), 'Rust', 9, .4); [k.tube([(-.5, 0, z), (.55, 0, z + .04)], .022, 'Rust', 6) for z in (1.8, 2.7)]
    for x, z in ((-.5, 1.8), (.55, 1.84), (-.5, 2.7), (.55, 2.74)): k.lathe([(.04, 0), (.06, .03), (.03, .06), (.06, .09), (.03, .12), (.001, .14)], (x, 0, z), 'Marble' if 0 else 'Bone', 10, .6); k.tube(spline([(x, 0, z), (x * 1.6, -.2, z - .7), (x * 2.2, -.3, .1)], 12), .01, 'Coal', 4)
    vine(k, p[1:20], .02, 46); [vine(k, [p[i], p[i] - (0, 0, .5), p[i] - (.1, 0, 1.2)], .012, 12) for i in (14, 18, 21, 24)]
@piece('outside', 12000)
def sb_propeller(k):
    """a lost screw, 2 m, half sunk in the bank"""
    screw(k, (0, 0, .62), 1.05, unit(A(.25, -.75, .62)), 'Bronze', 4); [fern(k, (cos(a) * 1.0, sin(a) * .7, 0), .5, 8) for a in (.3, 2.6, 4.2)]; k.ball((0, .15, -.05), (1.3, .9, .22), 'Moss', 30, .4, .2, dent=lambda u: 1 + .2 * nz(u * 3, 4)); barnacles(k, lambda r: (A(r.uniform(-.8, .8), r.uniform(-.3, .2), r.uniform(.3, 1.1)), (0, -1, .4)), 0)
@piece('outside', 16000)
def sb_mine(k):
    """contact mine, floats: middle of the ball at z .25, chain down to -4"""
    P = np.array([(sin(a) * cos(b), sin(a) * sin(b), cos(a)) for a, n in ((.55, 3), (1.25, 5), (2.1, 4)) for b in np.arange(n) * T / n + a * 2]); c = A(0, 0, .25)
    k.ball(c, .72, 'Hull', 30, .55, .25, dent=lambda u: 1 + .012 * nz(u * 6, 3)); k.ring(c, .725, .03, 'Rust', 44, 6, .5); k.rivets([c + A(cos(a) * .75, sin(a) * .75, 0) for a in np.arange(26) * T / 26], .026, 'Rust', (0, 0, 1), 5)
    for p in P: 
        with k.at(c + p * .7, turn=look(p)): k.lathe([(.12, 0), (.11, .05), (.06, .07), (.055, .24), (.03, .27), (.001, .275)], m='Rust', n=12, g=.5)
    with k.at(c, turn=np.eye(3)): k.lathe([(.18, .69), (.17, .76), (.05, .78), (.001, .78)], m='Rust', n=16); k.ring((0, 0, .86), .09, .025, 'Rust', 16, 6, .5, Y)
    k.chain([(0, 0, -.45), (.12, .05, -2.2), (-.05, 0, -4.2)], .3, .18, .035, 'Rust', 7, 16); [vine(k, [c + A(cos(a) * .7, sin(a) * .7, .1), c + A(cos(a) * .82, sin(a) * .82, -.5), c + A(cos(a) * .8, sin(a) * .8, -1.5)], .012, 14, 'Kelp', (.1, .22)) for a in np.arange(7) * T / 7]; barnacles(k, lambda r: (lambda a, z: (c + unit(A(cos(a), sin(a), z)) * .715, unit(A(cos(a), sin(a), z))))(r.uniform(0, T), r.uniform(-.7, -.05)), 50, (.02, .055))
    k.ball(c + A(.1, -.1, .67), (.34, .3, .07), 'Moss', 12, .4, .3)
def torpedo(k, at=(0, 0, 0), L=5.0, r=.27, rot=(0, 0, 0), m='Rust', nose='Copper', prop=True):
    with k.at(at, rot):
        k.lathe([(.05, -L / 2 + .1), (.08, -L / 2 + .15), (r * .75, -L / 2 + .8), (r, -L / 2 + 1.3), (r, L / 2 - .75)], m=m, n=26, g=.4, b=.25, rot=ALONG); k.lathe([(r + .004, L / 2 - .78), (r, L / 2 - .4), (r * .8, L / 2 - .15), (r * .45, L / 2 - .02), (.001, L / 2)], m=nose, n=26, g=.35, rot=ALONG); [k.ring((x, 0, 0), r + .006, .014, 'Iron', 26, 5, .4, XT) for x in (-L / 2 + 1.35, -.6, .7, L / 2 - .8)]
        for a in np.arange(4) * T / 4 + pi / 4:
            with k.at((0, 0, 0), turn=eul((math.degrees(a), 0, 0))): k.slab(lambda u, v: np.stack([-L / 2 + .25 + u * .75, 0 * u, .1 + v * .3 * (1 - .4 * u)], -1), 4, 4, .018, m, .5)
        prop and [screw(k, (-L / 2 + q, 0, 0), .24, (-1, 0, 0), 'Bronze', 4) for q in (.12, 0)]; k.rivets([(x, cos(a) * r, sin(a) * r) for x in (-.5, .8) for a in np.arange(14) * T / 14], .012, 'Iron', (1, 0, 0), 4)
@piece('outside', 14000)
def sb_torpedo(k):
    """a 5 m torpedo on the bank, nose half open"""
    torpedo(k, (0, 0, .28), rot=(20, 3, 0)); k.ball((-.6, .1, -.05), (2.0, .7, .2), 'Moss', 18, .3, .2, dent=lambda u: 1 + .25 * nz(u * 3, 2)); [fern(k, (x, y, 0), .5, 8) for x, y in ((-2, .5), (.4, .45), (1.5, -.35), (-.9, -.5))]; vine(k, [(-1.8, .3, .1), (-1.2, 0, .6), (-.5, -.28, .4), (.1, -.35, 0)], .02, 26)
def scrap(k, n, w, seed=0):
    for i in range(n):
        s = k.r.uniform(.5, 1.7); d = s * k.r.uniform(.4, .9); o = k.r.uniform(0, 99); c = k.r.uniform(-.5, .5); jag = lambda v: 1 + .22 * nz(np.stack([v * 7, v * 0 + o, v * 0], -1), 3)
        with k.at((k.r.uniform(-w, w), k.r.uniform(-w * .5, w * .5), k.r.uniform(.05, .35)), (k.r.uniform(-60, 60), k.r.uniform(-35, 35), k.r.uniform(0, 360))): k.slab(lambda u, v: np.stack([(u - .5) * s * jag(v), (v - .5) * d * jag(u + 3), c * (u - .5) ** 2 * s * 1.6 + .05 * nz(np.stack([u * 4, v * 4, u * 0 + o], -1), 5)], -1), 9, 8, .025, k.r.choice(('Hull', 'Rust', 'Rust', 'Primer')), k.r.random(), .35); k.rivets([((x - .5) * s * .85, d * .4, .03 + c * (x - .5) ** 2 * s * 1.6) for x in np.linspace(.08, .92, 6)], .022, 'Rust', (0, 0, 1), 5)
@piece('outside', 14000)
def sb_debris_a(k):
    """torn plates and ribs, 4 m"""
    scrap(k, 9, 1.5); [k.tube(spline([(x, -.6, 0), (x + .1, -.9, .9), (x + .2, -.5, 1.8 - .3 * i), (x + .3, .1, 2.1 - .5 * i)], 12), .06, 'Rust', 6, .4) for i, x in enumerate((-1.1, -.3, .6))]; [k.box((x, -.72, .55), (.0, 0, 0), 'Rust') for x in ()]; k.tube([(-1.3, -.85, .7), (.9, -.88, .75)], .045, 'Rust', 6); [fern(k, (k.r.uniform(-1.8, 1.8), k.r.uniform(-.9, .9), 0), .5, 8) for _ in range(6)]; vine(k, [(.9, -.4, 1.1), (.7, -.9, .8), (.2, -.95, .72), (-.6, -.95, .7), (-.9, -1, 0)], .02, 34)
@piece('outside', 14000)
def sb_debris_b(k):
    """pipes, a valve, a hatch lid and plates, 3.5 m"""
    scrap(k, 5, 1.3); pipe(k, [(-1.6, .2, .1), (-.4, .1, .35), (-.2, .05, 1.0), (.6, -.1, 1.15)], .1, 'Rust', 12, flanges=1); pipe(k, [(-1.2, -.5, .1), (1.5, -.3, .16)], .07, 'Copper', 10, flanges=.9); pipe(k, [(.1, .5, .1), (1.6, .3, .3), (1.7, .3, .8)], .06, 'Rust', flanges=1); turnwheel(k, (-.2, -.05, .7), .24, (0, -1, .2), 'EnamelRed', 5, .2)
    with k.at((.9, -.65, .3), (62, 10, 20)): k.lathe([(.001, -.05), (.62, -.05), (.65, .02), (.4, .1), (.001, .14)], m='Hull', n=30, g=.4, b=.3); turnwheel(k, (0, 0, .12), .25, (0, 0, 1), 'Rust', 4)
    [fern(k, (k.r.uniform(-1.6, 1.6), k.r.uniform(-.8, .8), 0), .45, 8) for _ in range(5)]

# ================================================================= inside: the kit
def bow(z): z = np.asarray(z, float); return .55 * np.sin(np.clip(z / 3.4, 0, 1) * pi * .5) - 1.35 * np.clip((z - 2.6) / 2.4, 0, 1) ** 1.7      # the back wall: goes back to z 3, then bends over the room
def wallpt(x, z): h = .02; n = np.stack([x * 0, -(x * 0 + 1), (bow(z + h) - bow(z - h)) / (2 * h)], -1); return np.stack([x, bow(z), z], -1), unit(n)
def shell(k, hole=None, dress=True, low='SubDeck'):
    """4 m of pressure hull: plates, ribs, rivets, a kick strip"""
    R = k.r; zs = [0, 1.15, 2.5, 3.8, 5.0]
    for j in range(4):
        cut = [-2, -.0 + (.5 if j % 2 else -.5), 2]
        for a, b in zip(cut[:-1], cut[1:]): plateface(k, a - .01, b + .01, zs[j] - .02, zs[j + 1] + .02, wallpt, low if j == 0 else 'SubWall', R.uniform(.05, .5) + (.3 if R.random() < .2 else 0), .16, .02, R.randrange(999), lambda x, z, t=zs[j + 1]: streaks(x, z, t, R.randrange(9), .5, .9) * (.62 + .38 * np.clip(z / 1.2, 0, 1)), 0, hole, .01 + .012 * (j % 2))
    for x in (-1.5, -.5, .5, 1.5):
        z = np.linspace(0, 5.0, 22); P, n = wallpt(z * 0 + x, z); keep = np.ones(22, bool) if hole is None else ~hole(P + (0, 0, 0)); idx = np.split(np.arange(22), np.where(np.diff(keep.astype(int)) != 0)[0] + 1)
        for q in idx:
            if keep[q[0]] and len(q) > 1: g = R.uniform(.2, .6); L = [P[q] + n[q] * o + (s, 0, 0) for o, s in ((0, -.035), (.15, -.035), (.15, -.09), (.18, -.09), (.18, .09), (.15, .09), (.15, .035), (0, .035))]; k.net(np.stack(L, 0), 'Rust' if 0 else 'SubDeck', g=g, smooth=False, dark=.9)
        k.rivets([p + (s, 0, 0) for p, w, ok in zip(P[1::2] + n[1::2] * .02, n[1::2], keep[1::2]) if ok for s in (-.14, .14)], .024, 'Rust', (0, -1, 0), 5, .5)
    k.net(np.stack([np.stack([x, bow(z) + .3 + 0 * x, z], -1) for x, z in ((np.linspace(-2, 2, 5), np.full(5, w)) for w in np.linspace(0, 5, 12))], 0), 'Rust', g=.1, dark=.4) if hole is None else None
    k.box((0, .1, .09), (4, .5, .18), 'Rust', g=.3); [k.box((x, -.17, .09), (.98, .05, .16), 'Hull', g=R.random()) for x in (-1.5, -.5, .5, 1.5)]
    e = np.linspace(-2, 2, 5); P = [(x, bow(5.0) - .02, 5.02) for x in e]; k.tube(P, .06, 'Rust', 6)
def run(k, z, r, m, out=.26, flanges=1.3, x0=-2, x1=2, g=None): y = float(bow(z)) - out; pipe(k, [(x0, y, z), (x1, y, z)], r, m, 10, flanges=flanges, g=g); [k.box((x, y + out * .5, z), (.05, out, .05), 'Iron') for x in (-1.5, .5)]
def cables(k, z, n=5, x0=-2, x1=2, sag=.05): [k.tube([(x, float(bow(z + i * .045)) - .22 - .03 * (i % 2), z + i * .045 - sag * (1 - math.cos((x + 2) * pi * 1.0)) * (.4 + .2 * i / n)) for x in np.linspace(x0, x1, 13)], .017, ('Coal', 'Coal', 'Rust', 'Copper', 'Coal')[i % 5], 5) for i in range(n)]
def box(k, at, s, m='Hull', g=None):
    x, y, z = at; k.block(at, s, m, bev=.03, chip=0, rough=.004, cell=.3, g=g); k.rivets([(x + a * (s[0] / 2 - .05), y - s[1] / 2, z + b * (s[2] / 2 - .05)) for a in (-1, 1) for b in (-1, 1)], .016, 'Rust', (0, -1, 0), 5)
@piece('inside', 17000)
def sb_back_4m(k): shell(k); run(k, 3.35, .085, 'Copper'); run(k, 3.1, .055, 'Rust', .24); cables(k, 3.75); run(k, .55, .1, 'Rust', .28, 1.9); turnwheel(k, (.9, float(bow(3.35)) - .36, 3.35), .2, (0, -1, 0), 'EnamelRed'); box(k, (-1.0, float(bow(1.9)) - .16, 1.9), (.5, .24, .62), 'Hull'); lampcage(k, (1.0, float(bow(2.3)) - .05, 2.3), (0, -1, -.1), .9)
@piece('inside', 26000)
def sb_back_pipes(k):
    """a wall of pipes and valve wheels: the trim station"""
    shell(k); R = k.r
    for i, (z, r, m) in enumerate(((4.1, .06, 'Rust'), (3.85, .11, 'Copper'), (3.5, .07, 'Rust'), (.4, .12, 'Rust'), (.75, .07, 'Copper'))): run(k, z, r, m, .24 + .05 * (i % 2), 1.0)
    for i, x in enumerate(np.linspace(-1.7, 1.7, 9)):
        r = (.05, .08, .045)[i % 3]; m = ('Copper', 'Rust', 'Hull')[i % 3]; y = float(bow(2)) - .3 - .06 * (i % 2); pipe(k, [(x, float(bow(3.6)) - .28, 3.75), (x, y, 3.2), (x, y, .9), (x, float(bow(.6)) - .28, .6)], r, m, 9, flanges=1.1); z = (1.35, 1.8, 2.25)[i % 3]; k.lathe([(r * 1.2, -.12), (r * 2, -.06), (r * 2, .06), (r * 1.2, .12)], (x, y, z), 'Steel' if i % 2 else 'Rust', 12, .5); turnwheel(k, (x, y - r, z), (.15, .19, .13)[i % 3], (0, -1, 0), ('EnamelRed', 'Hull', 'Copper')[(i * 2) % 3], 5, .13)
    [gauge(k, (x, float(bow(2.9)) - .42, 2.85), .12) for x in (-1.27, -.42, .42, 1.27)]
@piece('inside', 30000)
def sb_back_gauges(k):
    """the boards of the control room"""
    shell(k); R = k.r; y = float(bow(2)) - .42; k.block((0, y + .2, 2.0), (3.7, .34, 1.9), 'Hull', bev=.05, chip=0, rough=.004, cell=.3, g=.15); k.box((0, y + .22, .6), (3.4, .3, .9), 'SubDeck', g=.3); [k.box((x, y + .02, 2.0), (.03, .04, 1.86), 'Copper') for x in (-.62, .62)]
    gauge(k, (0, y + .01, 2.25), .44, lit='GlassRed'); [gauge(k, (x, y + .01, z), r) for x, z, r in ((-1.5, 2.6, .17), (-1.05, 2.6, .17), (-1.5, 2.15, .17), (-1.05, 2.15, .17), (-1.28, 1.6, .24), (1.28, 2.45, .27), (1.0, 1.85, .14), (1.35, 1.85, .14), (1.7, 1.85, .11), (-.35, 1.55, .11), (.35, 1.55, .11))]
    for i, x in enumerate(np.linspace(-1.65, 1.65, 18)): k.lathe([(.03, 0), (.03, .02), (.02, .03), (.001, .035)], (x, y + .02, 1.25), ('GlassGold', 'GlassGold', 'GlassRed', 'GlowTeal', 'Coal', 'Coal')[R.randrange(6)], 8, .8, rot=FR); x % 1 and k.tube([(x, y, 1.12), (x, y - .07, 1.16 - .1 * (i % 2))], .013, 'Steel', 5)
    for i, x in enumerate(np.linspace(.85, 1.75, 5)): k.tube([(x, y + .02, 1.45), (x, y - .16, 1.6 + .06 * (i % 2))], .02, 'Steel', 6); k.ball((x, y - .17, 1.61 + .06 * (i % 2)), .035, ('EnamelRed', 'Coal')[i % 2], 8)
    run(k, 3.6, .1, 'Copper', .28); run(k, 3.35, .05, 'Rust'); cables(k, 3.85, 6); [pipe(k, [(x, y + .2, 2.9), (x, float(bow(3.5)) - .28, 3.4)], .035, 'Copper') for x in (-1.5, -.9, .3, 1.2)]; lampcage(k, (0, float(bow(3.2)) - .12, 3.12), (0, -1, -.5), .9)
    k.box((1.5, y - .02, .75), (.5, .06, .55), 'Rust', (0, 0, 14)); [k.tube(spline([(1.5 + R.uniform(-.2, .2), y + .1, .8), (1.4 + R.uniform(-.3, .3), y - .2, .6), (1.4 + R.uniform(-.4, .4), y - .25, .2)], 8), .012, ('Copper', 'Coal', 'EnamelRed')[i % 3], 4) for i in range(7)]
@piece('inside', 26000)
def sb_back_bunks(k):
    """bunks for four, a locker, washing on a line"""
    shell(k); R = k.r; run(k, 3.6, .08, 'Copper'); cables(k, 3.85, 4)
    for x in (-1.0, 1.0):
        [k.tube([(x + a, -.95, .02), (x + a, -.95, 2.75), (x + a, -.2, 2.95)], .03, 'Rust', 7) for a in (-.93, .93)]
        for i, z in enumerate((.55, 1.65)):
            sl = -8 if (x > 0 and i) else 0
            with k.at((x, -.42, z), (sl, 0, 0)): [k.tube([(-.93, y, 0), (.93, y, 0)], .025, 'Rust', 6) for y in (-.5, .45)]; k.block((0, -.02, .1), (1.78, .88, .15), 'Linen', bev=.06, cell=.12, rough=.03, chip=0, g=R.uniform(.1, .5), dark=.8); k.ball((-.68, .05, .2), (.2, .3, .08), 'Linen', 12, .6); k.sheet(lambda u, v, o=R.random() * 9: np.stack([-.35 + u * 1.25, .42 - v * 1.05, .20 + .03 * np.sin(u * 9 + v * 5 + o) - .55 * np.clip(v - .82, 0, 1) * 2.2], -1), 16, 14, ('ClothC', 'Moss', 'Leather', 'ClothC')[i + (x > 0) * 2] if 0 else ('ClothC', 'Leather')[i], g=lambda u, v: .3 + .4 * np.sin(u * 9 + v * 5) ** 2, flip=True)
    [k.tube([(-.04, -.98, z), (.04, -.98, z)], .02, 'Rust', 5) for z in np.arange(.4, 2.6, .35)]; lampcage(k, (0, float(bow(2.7)) - .05, 2.65), (0, -1, 0), .8); k.tube(spline([(-1.9, -.98, 2.7), (0, -1.0, 2.55), (1.9, -.98, 2.7)], 14), .008, 'Rope', 4)
    for x in (-1.2, -.5, .8): k.sheet(lambda u, v, x=x: np.stack([x + (u - .5) * .42, -1.0 - .03 * np.sin(u * 8), 2.6 - v * .6 * (1 - .15 * np.cos(u * 12))], -1), 9, 8, 'Linen', .3, .4)
    k.lathe([(.12, 0), (.14, .2), (.13, .22), (.11, .03)], (.2, -.7, .02), 'Copper', 14); [k.tube(spline([(x, -.75, .02), (x, -.75, .3), (x + .02, -.85, .33)], 6), [.07, .06, .05, .06, .06, .05], 'Leather', 8) for x in (-1.5, -1.3)]
@piece('inside', 30000)
def sb_back_torn(k):
    """the hull is open: roots come in, barnacles round the edge. Water may run from (0, -.3, 1.4) to the floor (game effect)"""
    R = k.r; c = A(.1, 0, 2.55); r0 = lambda P: np.hypot((P[..., 0] - c[0]) / 1.25, (P[..., 2] - c[2]) / 1.35) - 1 + .30 * nz(P * 1.9, 5) + .13 * nz(P * 5, 6); hole = lambda P: r0(P) < 0
    old = globals()['wallpt']
    def bent(x, z): P, n = old(x, z); q = r0(P); return P + n * (.42 * np.exp(-np.clip(q, 0, 9) / .13) * (q > -.4) * (.6 + .6 * nz(P * 3, 8)))[..., None], n
    globals()['wallpt'] = bent
    try: shell(k, hole)
    finally: globals()['wallpt'] = old
    u, v = np.meshgrid(np.linspace(-1.9, 1.9, 26), np.linspace(.5, 4.8, 28), indexing='ij'); P = np.stack([u, bow(v) + .75 + .35 * fbm(np.stack([u, v, u * 0], -1) * .9, 4, 3), v], -1); k.net(P, 'Rock', g=.4, b=.5, dark=.55, flip=False)
    for i in range(16):
        a = R.uniform(0, T); s = c + A(cos(a) * 1.0, .75, sin(a) * 1.0); e = c + A(cos(a) * R.uniform(1.0, 1.7), 0, sin(a) * 1.0 - R.uniform(.4, 1.6)); e[1] = float(bow(e[2])) - R.uniform(.1, .5); m = (s + e) / 2 + (0, -.45, .2); q = [s, m, e, e + A(R.uniform(-.4, .4), -.12, -R.uniform(.4, 1.0))]; q[3][2] = max(q[3][2], .05); w = R.uniform(.03, .11); k.tube(spline(q, 18) + np.stack([nz(np.stack([np.arange(18) * .4, np.arange(18) * 0 + i, np.arange(18) * 0], 1), z) * .08 for z in (1, 2, 3)], 1), np.linspace(w, w * .25, 18), 'Bark', 8, R.random(), .3)
    for i in range(9): x = c[0] + R.uniform(-1.0, 1.0); z = c[2] - .95; vine(k, [(x, .3, z + .4), (x, float(bow(z)) - .3, z), (x, float(bow(.9)) - .3, R.uniform(.5, 1.2))], .012, 15)
    def edge(r): a = r.uniform(0, T); q = r.uniform(1.25, 1.6); z = c[2] + sin(a) * 1.35 * q; x = c[0] + cos(a) * 1.25 * q; z = min(4.8, max(.3, z)); return A(np.clip(x, -1.9, 1.9), float(bow(z)) - .04, z), (0, -1, 0)
    barnacles(k, edge, 90, (.025, .07)); [fern(k, (c[0] + a, .1, c[2] - 1.15), .55, 8) for a in (-.6, .1, .7)]; k.ball((0, -.35, 0), (1.5, .6, .1), 'Moss', 16, .3, 0, dent=lambda u: 1 + .25 * nz(u * 3, 2))
@piece('inside', 9000)
def sb_front_4m(k):
    """the cut edge to the camera, .9 m, thickness .5; inside = +Y"""
    R = k.r; x = np.linspace(-2, 2, 34); h = .84 + .07 * nz(np.stack([x * 1.7, x * 0, x * 0], 1), 3) * np.minimum(1, (2 - np.abs(x)) * 3)
    for y, f in ((-.2, False), (.2, True)): k.net(np.stack([np.stack([x, x * 0 + y + .06 * q * (y / .2), h * q], 1) for q in np.linspace(0, 1, 6)], 1), 'Hull' if y < 0 else 'SubWall', g=.4, flip=f, dark=np.tile(np.linspace(.6, 1, 6), (34, 1)))
    k.net(np.stack([np.stack([x, x * 0 - .26, h], 1), np.stack([x, x * 0, h + .03], 1), np.stack([x, x * 0 + .26, h], 1)], 1), 'Rust', g=.5); [k.box((a, .23, .42), (.09, .1, .82), 'SubDeck', g=.3) for a in (-1.5, -.5, .5, 1.5)]; k.rivets([(a + s, .26, z) for a in (-1.5, -.5, .5, 1.5) for s in (-.12, .12) for z in (.15, .4, .65)], .022, 'Rust', (0, 1, 0), 5); pipe(k, [(-2, .34, .2), (2, .34, .2)], .06, 'Copper', flanges=1.4); k.box((0, 0, .04), (4, .62, .08), 'Rust')
def fall(y): return .9 + 4.1 * ss(-5.6, 2.2, y) ** .9
@piece('inside', 30000)
def sb_bulkhead(k):
    """wall across the room at x 0, y -6 .. 6, round door 3 m wide in the middle, flat sill"""
    R = k.r; zc = 1.42; r = 1.5; inside = lambda y, z: np.hypot(y, z - zc) < r + .06
    for s in (-1, 1):
        ys = np.linspace(-6, 6, 97); q = np.linspace(0, 1, 34); yy, qq = np.meshgrid(ys, q, indexing='ij'); zz = qq * fall(yy); d = np.hypot(yy, zz - zc); near = np.abs(d - r) < .13; k_ = np.where(near, r / np.maximum(d, .1), 1); y2, z2 = np.where(near, yy * k_, yy), np.where(near, zc + (zz - zc) * k_, zz); P = np.stack([s * (.13 + .02 * fbm(np.stack([yy, zz, yy * 0], -1), 3, 3)), y2, np.maximum(z2, 0)], -1); f = strip(97, 34); hole = (np.hypot(P[..., 1], P[..., 2] - zc) < r - .02).ravel(); f = f[~hole[f].any(1)]
        cell = np.floor((ys[f[:, 0] // 34] + 6) / 2.0).astype(int) * 3 + np.minimum(2, ((f[:, 0] % 34) / 12).astype(int)); dk = streaks(yy, zz, fall(yy), 3, .5, 1.2) * (.6 + .4 * np.clip(zz / 1.0, 0, 1)); f = f[:, ::-1] if s > 0 else f
        for c in np.unique(cell): idx = f[cell == c]; u_, inv = np.unique(idx, return_inverse=True); k.add(P.reshape(-1, 3)[u_], inv.reshape(idx.shape), 'SubWall', R.uniform(.05, .5), 0, True, dk.ravel()[u_])
        with k.at((s * .13, 0, zc), turn=look((s, 0, 0))): a = np.linspace(0, T, 57)[:-1]; k.lathe([(r + .2, -.02), (r + .2, .1), (r + .06, .14), (r - .02, .1), (r - .04, -.16)], m='Hull', n=56, g=.35); k.rivets([(cos(t) * (r + .13), sin(t) * (r + .13), .12) for t in a[::2]], .035, 'Rust', (0, 0, 1), 6)
        for y in (-5, -3.3, 3.0, 4.6): z = np.linspace(0, float(fall(np.array(y))) - .02, 8); k.box((s * .2, y, z[-1] / 2), (.14, .06, z[-1]), 'SubDeck', g=.3); k.box((s * .27, y, z[-1] / 2), (.03, .18, z[-1]), 'SubDeck', g=.35); k.rivets([(s * .285, y + e, q) for q in np.arange(.2, z[-1], .35) for e in (-.06, .06)], .018, 'Rust', (s, 0, 0), 5)
        for y in (2.2, 3.9, 5.3): z = 2.6; k.tube([(s * .15, y, z), (s * .3, y, z)], .05, 'Rust', 7)
        pipe(k, [(s * .32, 5.9, 3.6), (s * .32, 2.3, 3.6), (s * .32, 2.3, 3.2), (s * .32, 1.75, 3.2)], .06, 'Copper'); pipe(k, [(s * .3, 5.9, 3.95), (s * .3, 1.6, 3.95)], .08, 'Rust', flanges=1.3); turnwheel(k, (s * .3, 3.3, 1.5), .2, (s, 0, 0), 'EnamelRed'); gauge(k, (s * .2, 3.9, 1.75), .15, (s, 0, 0)); lampcage(k, (s * .16, 2.35, 2.55), (s, 0, 0), .85, 'GlassRed' if s > 0 else 'GlassGold')
    ys = np.linspace(-6, 6, 60); k.net(np.stack([np.stack([ys * 0 - .16, ys, fall(ys)], 1), np.stack([ys * 0 - .1, ys, fall(ys) + .05], 1), np.stack([ys * 0 + .1, ys, fall(ys) + .05], 1), np.stack([ys * 0 + .16, ys, fall(ys)], 1)], 1), 'Rust', g=.5, flip=True)
    a = np.linspace(-.25, pi + .25, 40); k.net(np.stack([np.stack([a * 0 + x, np.cos(a) * (r - .04), zc + np.sin(a) * (r - .04)], 1) for x in (-.16, 0, .16)], 1), 'Rust', g=.35); k.box((0, 0, .02), (.6, 2.6, .05), 'SubDeck', g=.5); [k.box((x, 0, .05), (.05, 2.5, .03), 'Steel') for x in (-.2, 0, .2)]
@piece('inside', 14000)
def sb_door(k):
    """a loose round door, 2.9 m, stands upright, front = -Y, origin at its foot"""
    with k.at((0, 0, 1.46), turn=FRONT):
        k.lathe([(.001, -.12), (1.38, -.12), (1.45, -.06), (1.45, .06), (1.36, .1), (1.2, .1), (1.14, .16), (.6, .24), (.001, .27)], m='Hull', n=60, g=.35); k.ring((0, 0, -.11), 1.32, .04, 'Coal', 56, 6); k.rivets([(cos(a) * 1.28, sin(a) * 1.28, .1) for a in np.arange(30) * T / 30], .035, 'Rust', (0, 0, 1), 6); turnwheel(k, (0, 0, .24), .48, (0, 0, 1), 'EnamelRed', 6, .2)
        for a in np.arange(6) * T / 6 + .5: c, s = cos(a), sin(a); k.box((c * .85, s * .85, .24), (.9, .1, .07), 'Steel', (0, 0, math.degrees(a)), g=.3); k.box((c * 1.18, s * 1.18, .18), (.16, .26, .14), 'Rust', (0, 0, math.degrees(a)))
        [k.box((-1.5, y, 0), (.35, .3, .16), 'Rust') for y in (-.55, .55)]; k.lathe([(.2, 0), (.2, .05), (.14, .06), (.13, 0)], (0, .8, .2), 'Copper', 18); k.lathe([(.14, .03), (.001, .03)], (0, .8, .2), 'GlassGold', 16)
@piece('inside', 6000, 1.0)
def sb_floor_4m(k):
    """4 x 4 m of ribbed deck plates, some loose, top at z 0"""
    R = k.r; k.box((0, 0, -.12), (4, 4, .06), 'Rust', g=.05, dark=.4)
    for i in range(4):
        for j in range(2):
            x, y = -1.5 + i, -1 + j * 2; t = R.random() < .15
            with k.at((x, y, -.03 + .012 * t), (R.uniform(-1.2, 1.2) * t, R.uniform(-1.2, 1.2) * t, R.uniform(-.8, .8) * t)):
                g = R.uniform(.05, .8); m = 'SubDeck' if R.random() < .8 else 'Rust'; plateface(k, -.485, .485, -.985, .985, lambda a, b: (np.stack([a, b, a * 0], -1), np.broadcast_to(A(0, 0, 1), a.shape + (3,))), m, g, .16, .008, R.randrange(99)); [k.box((q * .487, 0, -.03), (.012, 1.97, .07), m, g=g) for q in (-1, 1)]; [k.box((0, q * .987, -.03), (.97, .012, .07), m, g=g) for q in (-1, 1)]
                for a in range(6):
                    for b in range(11): s = 1 if (a + b) % 2 else -1; k.box((-.4 + a * .16, -.85 + b * .17, .016), (.1, .022, .012), m, (0, 0, 45 * s), g)
                k.rivets([(a * .43, b * .93, .012) for a in (-1, 1) for b in (-1, 0, 1)], .022, 'Steel', (0, 0, 1), 6)
@piece('inside', 9000, 1.2)
def sb_grate_4m(k):
    """4 x 4 m grating over black water, top at z 0, water at -.75"""
    R = k.r; k.box((0, 0, -.78), (4, 4, .04), 'DeepWater', g=.5); [k.box((x, y, -.4), (w, d, .8), 'Rust', g=.2, dark=.5) for x, y, w, d in ((-1.98, 0, .04, 4), (1.98, 0, .04, 4), (0, 1.98, 4, .04), (0, -1.98, 4, .04))]
    [k.box((x, 0, -.09), (.07, 4, .16), 'Rust', g=.3) for x in (-1.96, -.98, 0, .98, 1.96)]; [k.box((0, y, -.09), (4, .07, .16), 'Rust', g=.3) for y in (-1.96, 0, 1.96)]; pipe(k, [(-2, .8, -.45), (2, .8, -.45)], .12, 'Rust', flanges=1.5); pipe(k, [(-2, -.9, -.5), (2, -.9, -.5)], .07, 'Copper', flanges=1.2)
    for i in range(4):
        for j in range(2):
            x, y = -1.47 + i * .98, -.98 + j * 1.96; g = R.uniform(.1, .6); gone = (i, j) == (2, 0); [k.box((x - .41 + a * .117, y, -.02), (.018, 1.8, .045), 'SubDeck', g=g) for a in range(8) if not (gone and a in (3, 4))]; [k.box((x, y - .8 + b * .32, -.025), (.88, .016, .03), 'SubDeck', g=g) for b in range(6)]
@piece('inside', 62000, 2.0)
def sb_tubes(k):
    """the end wall of the forward torpedo room: four tubes, 10 m wide, 5 m high, front = -Y, wall plane y 0"""
    R = k.r; W = 5.0; top = lambda x: 5.0 - .75 * (np.abs(x) / W) ** 3
    for i, (a, b) in enumerate(zip(np.linspace(-W, W, 6)[:-1], np.linspace(-W, W, 6)[1:])):
        for j in range(3): plateface(k, a - .01, b + .01, j / 3 - .005, (j + 1) / 3 + .005, lambda x, q: (np.stack([x, x * 0, q * top(x)], -1), np.broadcast_to(A(0, -1, 0), x.shape + (3,))), 'SubWall' if j else 'SubDeck', R.uniform(.05, .5), .06 if 0 else .2, .02, R.randrange(999), lambda x, q, j=j: streaks(x, q * 5, (j + 1) * 1.67, 3, .5, 1.0))
    k.box((0, .25, 2.3), (9.8, .3, 4.6), 'Rust', g=.1, dark=.5); x = np.linspace(-W, W, 30); k.tube(np.stack([x, x * 0, top(x)], 1), .1, 'Rust', 8); k.box((0, -.25, .1), (10, .5, .2), 'SubDeck')
    for n, (x, z) in enumerate(((-2.0, 3.25), (2.0, 3.25), (-2.0, 1.25), (2.0, 1.25))):
        op = n == 2
        with k.at((x, 0, z), turn=FRONT):
            k.lathe([(1.02, 0), (1.02, .1), (.92, .14), (.9, .3), (.96, .33), (.96, .5), (.86, .54), (.76, .52), (.74, .1)], m='Hull', n=48, g=.3); k.rivets([(cos(a) * .97, sin(a) * .97, .12) for a in np.arange(24) * T / 24], .036, 'Rust', (0, 0, 1), 6); [k.box((cos(a) * .97, sin(a) * .97, .42), (.16, .2, .22), 'Steel', (0, 0, math.degrees(a)), g=.35) for a in np.arange(8) * T / 8 + .2]
            if op: k.lathe([(.75, .05), (.74, -.02), (.001, -.02)], m='Void', n=40); [k.ring((0, 0, .1 + q * .13), .745, .02, 'Copper', 40, 5) for q in range(3)]
        if op:   # open door to the side, the nose of a torpedo looks out
            with k.at((x - 1.05, -.45, z), (0, 0, -72)):
                with k.at((-.95, 0, 0), turn=FRONT): door(k)
            torpedo(k, (x, -.2, z), 3.0, .42, (0, 0, -90), 'Hull', 'Copper', False)
        else:
            with k.at((x, -.53, z), turn=FRONT): door(k)
        gauge(k, (x + 1.35 * (1 if x < 0 else -1), -.06, z + .55), .2); s = 1 if x < 0 else -1; pipe(k, [(x + s * 1.35, -.2, z + .3), (x + s * 1.35, -.2, z - .7), (x + s * .9, -.2, z - .8)], .06, 'Copper', 10); turnwheel(k, (x + s * 1.35, -.24, z - .25), .19, (0, -1, 0), 'EnamelRed')
    for x in (-.42, 0, .42): pipe(k, [(x, -.25, .2), (x, -.25, 4.75)], .1 if x == 0 else .06, 'Copper' if x == 0 else 'Rust', 12, flanges=.9)
    for x in (-4.1, 4.1): k.lathe([(.32, 0), (.36, .1), (.36, 3.2), (.25, 3.42), (.1, 3.5), (.1, 3.7), (.001, 3.7)], (x, -.45, .2), 'Hull', 26, .5); [k.ring((x, -.45, z), .37, .03, 'Copper', 28, 6) for z in (.7, 1.9, 3.1)]; pipe(k, [(x, -.45, 3.8), (x, -.45, 4.15), (x * .1, -.3, 4.15)], .06, 'Copper', flanges=1.5)
    lampcage(k, (0, -.38, 2.25), (0, -1, 0), 1.2, 'GlassRed'); [lampcage(k, (x, -.1, 4.3), (0, -1, -.4), 1.0) for x in (-3.35, 3.35)]
def door(k):
    k.lathe([(.001, -.04), (.8, -.04), (.86, 0), (.86, .08), (.76, .12), (.62, .22), (.3, .3), (.001, .32)], m='Copper', n=44, g=.35); k.rivets([(cos(a) * .8, sin(a) * .8, .09) for a in np.arange(18) * T / 18], .028, 'Rust', (0, 0, 1), 6); turnwheel(k, (0, 0, .3), .36, (0, 0, 1), 'EnamelRed', 5, .16); [k.box((cos(a) * .55, sin(a) * .55, .24), (.5, .08, .06), 'Rust', (0, 0, math.degrees(a))) for a in np.arange(5) * T / 5 + .3]; k.box((-.92, 0, .04), (.2, .5, .12), 'Rust')
@piece('inside', 24000)
def sb_torpedo_rack(k):
    """two torpedoes in a cradle, one gone, 5.4 m, long = X"""
    for x in (-1.7, 0, 1.7): [k.tube([(x, y, 0), (x, y, 1.75)], .06, 'SubDeck', 6, .3) for y in (-.62, .62)]; [k.box((x, 0, z), (.12, 1.3, .08), 'SubDeck') for z in (.12, .98, 1.72)]; [k.tube([(x + .0, c + cos(a) * .32, z + .32 - sin(a) * .32) for a in np.linspace(.2, pi - .2, 9)], .03, 'Rust', 5) for c in (-.31, .31) for z in (.14, 1.0)]
    torpedo(k, (0, -.31, .47), 5.2, .27, (30, 0, 0), 'Hull'); torpedo(k, (.1, .31, 1.33), 5.2, .27, (10, 0, 0), 'Rust'); torpedo(k, (0, .31, .47), 5.2, .27, (70, 0, 0), 'Hull'); k.chain([(-1.7, -.6, 1.72), (-1.0, -.75, 1.05), (-.2, -.65, .9)], .14, .09, .016, 'Rust', 6, 12); k.tube([(-2.2, 0, 1.95), (2.2, 0, 1.95)], .05, 'Rust', 7); [k.box((x, 0, 1.85), (.1, .1, .22), 'Rust') for x in (-1.7, 0, 1.7)]
@piece('inside', 22000)
def sb_periscope(k):
    """the periscope, 5 m, eyepiece and handles to the camera"""
    k.lathe([(.75, 0), (.72, .05), (.5, .07), (.46, .02)], m='SubDeck', n=36, g=.4); k.rivets([(cos(a) * .62, sin(a) * .62, .06) for a in np.arange(12) * T / 12], .03, 'Rust', (0, 0, 1)); k.lathe([(.24, .03), (.24, 1.0), (.3, 1.05), (.3, 1.75), (.24, 1.82), (.19, 1.9), (.19, 4.95), (.001, 5.0)], m='Steel', n=30, g=.5); [k.ring((0, 0, z), .31, .03, 'Copper', 32, 7) for z in (1.08, 1.72)]; k.ring((0, 0, 3.6), .21, .05, 'Copper', 28, 7); k.block((0, -.32, 1.45), (.36, .3, .42), 'Hull', bev=.05, chip=0, g=.2)
    for x in (-.085, .085): k.lathe([(.055, 0), (.06, .1), (.075, .14), (.05, .15)], (x, -.45, 1.52), 'Coal', 14, .5, rot=FR); k.lathe([(.05, .13), (.001, .13)], (x, -.45, 1.52), 'GlowTeal', 12, .5, rot=FR)
    for s in (-1, 1): k.tube([(s * .25, -.15, 1.25), (s * .55, -.2, 1.2), (s * .78, -.22, 1.2)], [.05, .045, .045], 'Copper', 10); k.lathe([(.05, 0), (.06, .03), (.06, .26), (.05, .29), (.001, .3)], (s * .72, -.215, 1.2), 'Leather', 12, .4, rot=(0, 90 * s, 0)); pipe(k, [(s * .42, .25, .05), (s * .42, .25, 4.95)], .05, 'Rust' if s < 0 else 'Copper', flanges=1.3)
    turnwheel(k, (.3, 0, .75), .17, (1, 0, 0), 'EnamelRed'); gauge(k, (0, -.25, .8), .12); k.box((0, .25, 2.6), (1.1, .1, .08), 'Rust'); [k.tube(spline([(.1, .2, 4.8), (.5 + i * .06, .1, 3.8), (.3, .15, 2.7)], 14), .015, 'Coal', 5) for i in range(3)]
@piece('inside', 22000)
def sb_helm(k):
    """rudder and plane wheels with two seats, 3 m wide, the men look to the back wall"""
    k.block((0, .45, .55), (2.8, .5, 1.1), 'Hull', bev=.05, chip=0, cell=.3, g=.25); k.block((0, .5, 1.35), (2.6, .36, .6), 'SubWall', bev=.04, chip=0, cell=.3, g=.2, rot=(12, 0, 0)); [gauge(k, (x, .3, 1.38), r, (0, -1, .2)) for x, r in ((-.95, .2), (-.5, .13), (0, .23), (.5, .13), (.95, .2))]
    for x in (-.8, .8):
        turnwheel(k, (x, .2, .85), .36, (0, -1, .15), 'Copper', 6, .14); [k.ball(A(x, .05, .87) + look((0, -1, .15)) @ A(cos(a) * .36, sin(a) * .36, 0), .035, 'Wood', 8) for a in np.arange(6) * T / 6]; k.lathe([(.22, 0), (.2, .04), (.05, .07), (.045, .42), (.08, .45)], (x, -.75, 0), 'Rust', 18, .4); k.lathe([(.001, .43), (.24, .44), (.27, .49), (.25, .54), (.001, .55)], (x, -.75, 0), 'Leather', 20, .4); k.tube(spline([(x, -.92, .48), (x, -1.02, .7), (x, -1.0, .85)], 6), .025, 'Rust', 6); k.block((x, -1.0, .92), (.4, .08, .24), 'Leather', bev=.03, chip=0)
    for x in np.linspace(-.25, .25, 5): k.tube([(x, .2, 1.02), (x, .02, 1.1 + .05 * sin(x * 30))], .014, 'Steel', 5); k.ball((x, .01, 1.105 + .05 * sin(x * 30)), .026, 'EnamelRed', 7)
    [pipe(k, [(x, .6, 0.1), (x, .72, 1.7), (x, .72, 2.3)], .045, 'Copper') for x in (-1.2, 1.2)]
@piece('inside', 16000)
def sb_chart(k):
    """chart table 2.4 x 1.3 with a lamp, maps, dividers, a mug"""
    k.block((0, 0, .9), (2.4, 1.3, .09), 'Wood', bev=.02, chip=2, grain=.006, g=.3); [k.box((x, y, .43), (.09, .09, .86), 'Rust') for x in (-1.08, 1.08) for y in (-.55, .55)]; [k.box((x, -.62, .72), (.95, .05, .2), 'Wood', g=.2) for x in (-.55, .55)]; [k.tube([(x - .1, -.66, .72), (x + .1, -.66, .72)], .015, 'Copper', 6) for x in (-.55, .55)]
    for i, (x, y, r, w) in enumerate(((-.3, 0, 8, 1.3), (.45, .1, -14, 1.0), (.1, -.2, 30, .7))): 
        with k.at((x, y, .955 + .008 * i), (0, 0, r)): k.sheet(lambda u, v, w=w: np.stack([(u - .5) * w, (v - .5) * w * .7, .015 * np.sin(u * 5) + .13 * np.clip(u - .86, 0, 1) * 7 * np.clip(u - .86, 0, 1) * 4], -1), 16, 8, 'Paper', g=.5 + .15 * i); [k.tube(np.stack([np.linspace(-.4, .4, 12) * w, (.1 * j - .12) * w + .06 * np.sin(np.linspace(0, 6, 12) + j * 2 + i), np.full(12, .012)], 1), .004, 'ClothC' if j else 'EnamelRed', 3) for j in range(3)]
    k.lathe([(.16, 0), (.15, .03), (.03, .05)], (.95, .4, .945), 'Copper', 18); k.tube(spline([(.95, .4, .98), (1.0, .42, 1.4), (.8, .3, 1.62), (.55, .15, 1.6)], 14), .018, 'Copper', 7); k.lathe([(.17, 0), (.13, .1), (.05, .17), (.001, .18)], (.52, .13, 1.46), 'Emerald' if 0 else 'Hull', 20, .3); k.ball((.52, .13, 1.48), .055, 'GlassGold', 10, .9)
    k.lathe([(.045, 0), (.05, .1), (.045, .1), (.04, .01)], (-.95, -.35, .945), 'SubWall', 14); [k.tube([(-.3, .1, .98), (-.3 + s * .07, .3, .985)], [.012, .004], 'Gold', 5) for s in (-1, 1)]; [k.lathe([(.035, 0), (.035, .7)], (-.7, .5 - .08 * i, 1.0), 'Paper', 10, .4 + .2 * i, rot=ALONG) for i in range(3)]; k.block((-1.0, .3, .98), (.3, .22, .07), 'Leather', bev=.01, chip=0)
@piece('inside', 64000, 1.8)
def sb_diesel(k):
    """the great engine, 7 m, 2.4 m high, 1.7 deep; long = X"""
    R = k.r; L = 7.0; n = 6; k.block((0, 0, .2), (L, 1.7, .4), 'Rust', bev=.04, chip=0, cell=.3, g=.2); k.block((0, 0, .8), (L - .5, 1.4, .85), 'Hull', bev=.06, chip=0, cell=.3, g=.15); k.block((0, 0, 1.45), (L - .8, 1.05, .5), 'SubWall', bev=.06, chip=0, cell=.3, g=.15); xs = np.linspace(-2.7, 2.3, n)
    for i, x in enumerate(xs):
        k.lathe([(.36, 0), (.37, .1), (.33, .13), (.33, .34), (.36, .36), (.36, .44), (.2, .5), (.001, .5)], (x, 0, 1.65), 'Hull', 28, .3); k.rivets([(x + cos(a) * .31, sin(a) * .31, 2.1) for a in np.arange(8) * T / 8], .035, 'Steel', (0, 0, 1), 6); [k.tube([(x + s * .13, -.1, 2.12), (x + s * .13, -.1, 2.3)], .04, 'Copper', 8) for s in (-1, 1)]; k.tube([(x - .22, -.1, 2.31), (x + .22, -.1, 2.33)], .03, 'Steel', 7); k.tube([(x + .2, -.15, 2.3), (x + .2, -.62, 2.1), (x + .2, -.62, 1.25)], .02, 'Steel', 6)
        for s in (-1, 1): k.box((x, s * .715, .82), (.62, .04, .58), 'Rust' if (i + s) % 5 == 0 else 'SubDeck', g=R.random()); k.rivets([(x + a * .27, s * .74, .82 + b * .24) for a in (-1, 0, 1) for b in (-1, 1)], .024, 'Steel', (0, s, 0), 6); k.tube([(x - .1, s * .76, .85), (x + .1, s * .76, .85)], .018, 'Steel', 6)
        pipe(k, [(x, .3, 1.95), (x, .72, 1.95), (x, .72, 2.1)], .11, 'Rust', 12); pipe(k, [(x - .15, -.3, 1.9), (x - .15, -.6, 1.85), (x - .15, -.6, 1.55)], .055, 'Copper', 9); gauge(k, (x, -.56, 1.55), .08, lit=None); k.tube([(x + .15, -.35, 2.0), (x + .15, -.7, 1.7), (x + .05, -.72, 1.15)], .014, 'Copper', 5)
    pipe(k, [(-3.2, .74, 2.18), (3.0, .74, 2.18), (3.4, .74, 2.18), (3.4, .74, 2.9)], .2, 'Rust', 18, flanges=1.05); pipe(k, [(-3.2, -.62, 1.25), (2.8, -.62, 1.25)], .05, 'Steel', flanges=1.2); pipe(k, [(-3.3, -.66, 1.72), (2.9, -.66, 1.72)], .04, 'Copper', flanges=1.4); [k.ring((x, .74, 2.18), .215, .03, 'Iron', 22, 6, .5, XT) for x in np.arange(-3, 3, .5)]
    with k.at((-3.3, 0, .95), turn=look((-1, 0, 0))): k.lathe([(.78, -.1), (.8, .0), (.8, .12), (.72, .15), (.62, .1), (.2, .14), (.16, .28), (.001, .3)], m='Steel', n=48, g=.35); [k.lathe([(.09, .1), (.001, .1)], (cos(a) * .42, sin(a) * .42, .02), 'Void', 12) for a in np.arange(6) * T / 6]
    k.block((3.0, 0, 1.05), (.75, 1.25, 1.3), 'Hull', bev=.05, chip=0, cell=.3, g=.35); turnwheel(k, (3.38, -.2, 1.25), .34, (1, 0, 0), 'EnamelRed', 6); [gauge(k, (2.8 + .32 * (i % 2), -.64, 1.5 - .3 * (i // 2)), .12) for i in range(4)]; k.tube([(2.72, -.66, .75), (2.72, -.95, 1.0)], .025, 'Steel', 7); k.ball((2.72, -.96, 1.02), .05, 'EnamelRed', 9)
    k.tube([(-3.4, -.95, .95), (2.9, -.95, .95)], .025, 'Copper', 7); [k.tube([(x, -.95, 0), (x, -.95, .95)], .025, 'Copper', 7) for x in np.linspace(-3.4, 2.9, 7)]
    k.ball((-1.2, -.78, .02), (.7, .3, .03), 'Coal', 14, .2)
@piece('inside', 26000)
def sb_motor(k):
    """electric motor, 4 m, long = X, copper windings show"""
    [k.box((x, 0, .18), (.4, 1.6, .36), 'Rust', g=.3) for x in (-1.1, 1.1)]; k.lathe([(.5, -1.45), (.78, -1.4), (.8, -.9), (.8, .9), (.78, 1.4), (.5, 1.45)], (0, 0, 1.0), 'Hull', 44, .2, rot=ALONG); [k.ring((x, 0, 1.0), .81, .05, 'SubDeck', 44, 7, .4, XT) for x in (-.95, -.3, .3, .95)]; [k.box((x, cos(a) * .82, 1 + sin(a) * .82), (.5, .06, .06), 'Rust', turn=eul((math.degrees(a), 0, 0))) for a in np.arange(16) * T / 16 for x in (-.62, 0, .62)]
    for s in (-1, 1):
        k.lathe([(.15, 1.4), (.62, 1.42), (.7, 1.55), (.62, 1.68), (.2, 1.7)], (0, 0, 1.0), 'Copper', 40, .5, rot=(0, 90 * s, 0)); [k.tube([(s * 1.42, cos(a) * .3, 1 + sin(a) * .3), (s * 1.6, cos(a + .25) * .55, 1 + sin(a + .25) * .55), (s * 1.45, cos(a + .4) * .74, 1 + sin(a + .4) * .74)], .03, 'Copper', 5, R_) for R_, a in ((.3 + .5 * (i % 2), T * i / 24) for i in range(24))]; k.tube([(s * 1.4, 0, 1.0), (s * 2.05, 0, 1.0)], .12, 'Steel', 14); k.ring((s * 1.95, 0, 1.0), .26, .07, 'Rust', 26, 8, .4, XT); k.box((s * 1.85, 0, .45), (.22, .5, .9), 'Rust', g=.3)
    k.block((.2, -.55, 1.72), (1.1, .5, .3), 'SubDeck', bev=.03, chip=0, rot=(-25, 0, 0)); [k.tube(spline([(x, -.6, 1.85), (x, -.4, 2.3), (x + .1, .4, 2.5), (x + .1, .9, 2.4)], 12), .035, 'Coal', 7) for x in (-.15, .05, .25, .45)]; gauge(k, (-.75, -.79, 1.15), .14); gauge(k, (-.4, -.8, 1.15), .14, lit='GlassRed')
@piece('inside', 26000)
def sb_switchboard(k):
    """knife switches, meters, a burnt field: 3.6 m wide, 2.6 high, .5 deep, stands in front of the back wall"""
    R = k.r; k.block((0, .15, 1.35), (3.6, .4, 2.5), 'SubDeck', bev=.04, chip=0, cell=.3, g=.15); k.box((0, -.07, 1.35), (3.4, .05, 2.3), 'Coal', g=.6); [k.box((x, -.1, 1.35), (.05, .04, 2.3), 'Copper') for x in (-1.7, -.57, .57, 1.7)]; [k.box((0, -.1, z), (3.4, .04, .05), 'Copper') for z in (.2, 1.0, 1.75, 2.5)]
    for x in (-1.13, 0, 1.13):
        [gauge(k, (x + a, -.1, 2.13), .16, lit=('GlassGold', 'GlassRed')[R.randrange(2)]) for a in (-.27, .27)]
        for a in (-.36, -.12, .12, .36):
            up = R.random() < .6; [k.box((x + a, -.14, z), (.1, .08, .06), 'Copper') for z in (1.18, 1.6)]; e = A(x + a, -.16, 1.62) if up else A(x + a, -.5, 1.4); [k.tube([(x + a + s, -.15, 1.18), e + (s, 0, 0)], .014, 'Copper', 5) for s in (-.03, .03)]; k.lathe([(.022, 0), (.032, .05), (.03, .13), (.001, .15)], e, 'Coal', 9, .8, rot=(0, 0, 0) if up else (55, 0, 0))
        [k.lathe([(.035, 0), (.035, .025), (.001, .04)], (x + a, -.1, .84), R.choice(('GlassGold', 'GlassRed', 'GlowTeal', 'Coal')), 9, .8, rot=FR) for a in np.linspace(-.4, .4, 5)]; turnwheel(k, (x, -.1, .52), .2, (0, -1, 0), 'Copper', 4)
    [k.tube(spline([(x, .1, 2.6), (x + R.uniform(-.1, .1), .3, 2.95), (x + R.uniform(-.3, .3), .5, 3.3)], 9), .035, 'Coal', 6) for x in np.linspace(-1.5, 1.5, 11)]; k.ball((1.1, -.1, 1.4), (.45, .03, .4), 'Void', 14); [k.tube(spline([(1.1 + R.uniform(-.2, .2), -.1, 1.4), (1.1 + R.uniform(-.3, .3), -.35, 1.3), (1.1 + R.uniform(-.4, .4), -.4, .9 - R.uniform(0, .5))], 9), .01, ('Copper', 'Coal')[i % 2], 4) for i in range(10)]
@piece('inside', 24000)
def sb_galley(k):
    """stove, pots, shelf with tins, 2.4 m"""
    k.block((0, 0, .45), (2.3, .85, .9), 'SubWall', bev=.05, chip=0, cell=.25, g=.2); k.box((0, 0, .93), (2.36, .9, .06), 'Iron', g=.4); [(k.box((x, -.44, .5), (.62, .04, .5), 'Hull', g=.2), k.tube([(x - .2, -.5, .68), (x + .2, -.5, .68)], .02, 'Copper', 7)) for x in (-.75, .0)]; k.box((.0, -.46, .5), (.4, .03, .12), 'Ember' if 0 else 'Void'); [k.lathe([(.05, 0), (.045, .05), (.001, .055)], (.55 + .2 * i, -.43, .7), 'Copper', 10, rot=FR) for i in range(3)]; [k.ring((x, y, .97), .16, .015, 'Rust', 22, 5) for x in (-.75, -.25, .25, .75) for y in (-.18, .2)]
    def pot(x, y, r, h, m, lid=True, rot=(0, 0, 0)):
        with k.at((x, y, .98), rot): k.lathe([(r * .9, 0), (r, .03), (r, h), (r * 1.05, h + .01), (r * .96, h), (r * .94, .03), (.001, .03)], m=m, n=24, g=.4); [k.tube(spline([(s * r, -.05, h * .7), (s * (r + .07), 0, h * .75), (s * r, .05, h * .7)], 7), .012, 'Iron', 5) for s in (-1, 1)]; lid and k.lathe([(r * 1.04, h + .01), (r * .9, h + .04), (.05, h + .07), (.03, h + .1), (.001, h + .11)], m=m, n=24, g=.6)
    pot(-.75, .15, .22, .3, 'Copper'); pot(-.2, -.12, .16, .2, 'Steel', False); pot(.35, .15, .24, .22, 'Rust'); k.lathe([(.17, 0), (.2, .05), (.18, .05)], (.8, -.1, .98), 'Iron', 20); k.tube([(.95, -.1, 1.02), (1.25, -.25, 1.06)], .018, 'Iron', 6)
    k.box((0, .32, 1.9), (2.3, .3, .04), 'Wood', g=.2); k.box((0, .18, 1.99), (2.3, .02, .06), 'Copper'); [k.lathe([(r, 0), (r, h), (r * .9, h + .01), (.001, h + .01)], (x, .32, 1.92), m, 14, k.r.random()) for x, r, h, m in ((-1.0, .08, .2, 'Rust'), (-.8, .07, .14, 'Copper'), (-.6, .09, .18, 'Hull'), (-.1, .06, .22, 'Clay'), (.1, .09, .16, 'Rust'), (.33, .07, .2, 'Linen'), (.9, .1, .2, 'Copper'))]; [k.tube([(x, .42, 1.0), (x, .42, 1.9)], .02, 'Rust', 6) for x in (-1.1, 1.1)]
    k.tube([(-1.1, .1, 1.7), (1.1, .1, 1.7)], .014, 'Copper', 6); [(k.tube([(x, .1, 1.7), (x, .1, 1.42)], .01, 'Steel', 5), k.ball((x, .09, 1.36), (.05, .02, .06), 'Steel', 9)) for x in (-.6, -.4, -.2, .3)]; pipe(k, [(.95, .3, .95), (.95, .35, 3.2)], .11, 'Rust', 14, flanges=1.1)
@piece('inside', 12000)
def sb_table(k):
    """mess table 2.2 m with benches, plates, cards, a bottle"""
    k.block((0, 0, .78), (2.2, .8, .07), 'Wood', bev=.02, chip=2, grain=.006, g=.35); [(k.tube([(x, 0, 0), (x, 0, .76)], .05, 'Rust', 8), k.box((x, 0, .02), (.35, .5, .04), 'Rust')) for x in (-.75, .75)]
    for s in (-1, 1): k.block((0, s * .75, .45), (2.1, .34, .06), 'Wood', bev=.02, chip=1, grain=.005, rot=(0, 5 * (s > 0), 0)); [k.box((x, s * .75, .21), (.06, .28, .42), 'Rust') for x in (-.8, .8)]
    for x, y in ((-.7, -.2), (.1, .2), (.75, -.15)): k.lathe([(.07, 0), (.13, .015), (.12, .02), (.001, .01)], (x, y, .818), 'SubWall', 18, .3)
    k.lathe([(.045, 0), (.05, .02), (.05, .17), (.018, .23), (.018, .3), (.001, .3)], (-.25, .05, .818), 'Emerald', 14, .1); k.lathe([(.04, 0), (.045, .09), (.04, .09), (.035, .01)], (.4, -.1, .818), 'Copper', 12); [k.box((.0 + .07 * i, -.22 + .03 * (i % 3), .82 + .002 * i), (.06, .09, .002), 'Paper', (0, 0, 31 * i), g=.7) for i in range(7)]; F.candle(k, (.95, .2, .818), .035, .1)
@piece('inside', 9000)
def sb_lockers(k):
    """four steel lockers, one open with a coat, 2 m wide, 2 m high"""
    for i, x in enumerate((-.75, -.25, .25, .75)):
        op = i == 2; k.block((x, .1, 1.0), (.48, .5, 2.0), 'Hull', bev=.02, chip=0, cell=.4, g=(.1, .5, .3, .7)[i])
        if op: k.box((x, -.14, 1.0), (.42, .05, 1.85), 'Void'); k.sheet(lambda u, v, x=x: np.stack([x + (u - .5) * (.18 + .2 * v), -.19 - .03 * np.sin(u * 11), 1.75 - v * 1.2], -1), 11, 12, 'Leather', g=lambda u, v: .3 + .4 * np.sin(u * 11) ** 2)
        with k.at((x - .22, -.17, 1.0), (0, 0, -105 if op else 0)): k.box((.22, 0, 0), (.44, .03, 1.9), 'SubDeck', g=(.2, .6, .4, .8)[i]); [k.box((.22, -.02, z), (.26, .02, .02), 'Void') for z in (.55, .62, .69, .76)]; k.box((.37, -.03, 0), (.03, .04, .14), 'Steel')
    k.box((0, .1, 2.03), (2.0, .52, .05), 'Rust'); k.block((-.45, .1, 2.17), (.75, .3, .24), 'Linen', bev=.1, cell=.08, rough=.03, chip=0, g=.2, dark=.8); [k.ring((x, .1, 2.17), .15, .012, 'Leather', 16, 5, .4, XT) for x in (-.65, -.25)]; k.block((.55, .05, 2.17), (.5, .32, .22), 'Wood', bev=.01, chip=0)
@piece('inside', 12000)
def sb_battery(k):
    """a row of battery cells under cables, 3 m; one leaks"""
    k.block((0, 0, .08), (3.1, 1.2, .16), 'Rust', bev=.03, chip=0, cell=.4)
    for i in range(6):
        for j in range(2): x, y = -1.25 + i * .5, -.28 + j * .56; k.block((x, y, .55), (.44, .5, .8), 'Coal', bev=.03, chip=0, cell=.3, g=k.r.random()); k.box((x, y, .97), (.4, .46, .05), 'SubDeck', g=.3); [k.lathe([(.04, 0), (.035, .08), (.001, .09)], (x + s * .11, y, .99), 'Copper', 10) for s in (-1, 1)]; i < 5 and k.tube(spline([(x + .11, y, 1.05), (x + .25, y, 1.16), (x + .39, y, 1.05)], 7), .022, 'Coal', 6)
    k.ball((.8, -.62, .1), (.5, .25, .05), 'GlowTeal', 14, .4); [k.tube(spline([(.75 + .05 * i, -.54, .9 - .1 * i), (.75 + .06 * i, -.57, .4), (.75 + .04 * i, -.6, .1)], 6), .014, 'GlowTeal', 5) for i in range(3)]; [k.tube(spline([(s * 1.4, 0, 1.05), (s * 1.6, .3, 1.6), (s * 1.5, .6, 2.4)], 10), .035, 'Coal', 7) for s in (-1, 1)]
@piece('inside', 7000)
def sb_ladder(k):
    """ladder up to a closed hatch ring, 4.6 m"""
    [k.tube([(x, 0, 0), (x, .05, 4.4)], .035, 'Rust', 8) for x in (-.26, .26)]; [k.tube([(-.26, .05 * z / 4.4, z), (.26, .05 * z / 4.4, z - (.06 if i == 7 else 0))], .022, 'Steel', 7) for i, z in enumerate(np.arange(.3, 4.3, .3))]; k.ring((0, .45, 4.5), .62, .09, 'Hull', 36, 9, .4); k.lathe([(.001, .02), (.55, .02), (.56, .08), (.001, .14)], (0, .45, 4.45), 'Rust', 28); turnwheel(k, (0, .45, 4.46), .24, (0, 0, -1), 'EnamelRed', 5); [k.box((x, .02, .02), (.12, .2, .04), 'Rust') for x in (-.26, .26)]
@piece('inside', 26000, 2.0)
def sb_hatch_down(k):
    """a torn-open floor, 4 x 4 m: a plate ramp goes down along +X, teal light comes up. Floor level z 0, ramp ends at z -2.6"""
    R = k.r; ho = lambda P: (np.abs(P[..., 0] - .1) < 1.62 + .1 * nz(P * 3, 2)) & (np.abs(P[..., 1]) < 1.12 + .12 * nz(P * 3, 3))
    for i in range(4):
        for j in range(4): plateface(k, -2 + i, -1 + i, -2 + j, -1 + j, lambda a, b: (np.stack([a, b, a * 0 + .10 * np.exp(-np.clip(np.maximum(np.abs(a - .1) - 1.6, np.abs(b) - 1.1), 0, 9) / .1) * (1 + nz(np.stack([a * 4, b * 4, a * 0], -1), 3))], -1), np.broadcast_to(A(0, 0, 1), a.shape + (3,))), 'SubDeck', R.uniform(.1, .7), .1, .008, R.randrange(99), None, 0, ho)
    a = np.linspace(0, T, 41)[:-1]; e = np.stack([.1 + np.sign(np.cos(a)) * np.abs(np.cos(a)) ** .4 * 1.68, np.sign(np.sin(a)) * np.abs(np.sin(a)) ** .4 * 1.18], 1); k.net(np.stack([np.stack([e[:, 0] * (1 + .03 * q), e[:, 1] * (1 + .05 * q), np.full(40, -q * .55 - .02)], 1) for q in range(6)], 1), 'Rust', True, False, .2, dark=np.tile(np.linspace(.8, .25, 6), (40, 1)), flip=False); k.tube(np.stack([e[:, 0] * 1.03, e[:, 1] * 1.04, a * 0 + .03], 1), .05, 'Hull', 7, closed=True)
    for i in range(11): t = i / 10; k.box((-1.45 + 2.9 * t, 0, -.08 - 2.45 * t), (.32, 1.7, .05), 'SubDeck', g=R.uniform(.2, .7)); k.box((-1.31 + 2.9 * t, 0, -.05 - 2.45 * t), (.03, 1.7, .03), 'Copper')
    [k.tube([(-1.6, y, -.0), (1.5, y, -2.62)], .07, 'Rust', 7) for y in (-.88, .88)]; [k.tube([(-1.5, y, .0), (-1.45, y, .95), (.2, y, -.45)], .025, 'Copper', 7) for y in (-1.0, 1.0)]; k.box((.3, 0, -2.75), (3.6, 2.5, .04), 'GlowTeal', g=.25); [R_ for R_ in ()]
    for i in range(12): p = A(R.uniform(-1.5, 1.7), R.choice((-1, 1)) * 1.15, .03); k.tube(spline([p, p + (0, -np.sign(p[1]) * .1, -.2), p + (R.uniform(-.1, .1), -np.sign(p[1]) * .12, -R.uniform(.5, 1.6))], 8), np.linspace(.03, .008, 8), R.choice(('Kelp', 'Bark')), 5)
@piece('inside', 2500, .6)
def sb_lamp(k): lampcage(k, (0, 0, 0), (0, -1, 0), 1.25); pipe(k, [(0, -.02, .2), (0, -.02, .8)], .018, 'Iron')
@piece('inside', 2500, .6)
def sb_lamp_red(k): lampcage(k, (0, 0, 0), (0, -1, 0), 1.25, 'GlassRed'); pipe(k, [(0, -.02, .2), (0, -.02, .8)], .018, 'Iron')
@piece('inside', 7000)
def sb_steam(k):
    """a pipe that burst; steam leaves at (.1, -.3, 1.35) to the camera"""
    pipe(k, [(-.8, 0, .0), (-.8, 0, 1.3), (-.12, 0, 1.35)], .11, 'Rust', 14, flanges=.7); pipe(k, [(.35, 0, 1.36), (.9, 0, 1.4), (.9, 0, 2.6)], .11, 'Rust', 14, flanges=.8); [k.tube([(.1 + s * .2, cos(a) * .11, 1.355 + sin(a) * .11), (.1 + s * .06, cos(a) * .17, 1.355 + sin(a) * .17), (.1 + s * .0, cos(a) * .27, 1.355 + sin(a) * .27)], [.04, .03, .004], 'Rust', 4, .7) for a in np.arange(9) * T / 9 + .2 for s in (-1, 1)]; turnwheel(k, (-.8, -.1, .8), .2, (0, -1, 0), 'EnamelRed'); gauge(k, (.9, -.14, 1.9), .13, lit='GlassRed')
@piece('inside', 20000, 1.0)
def sb_skeleton(k):
    """a sailor who stayed: sits with his back to a wall (wall = +Y), cap and coat without any sign"""
    F.skull(k, (0, -.03, .94), 1.15, (-8, 0, 14)); b = lambda a, c, r: F.bone(k, a, c, r)
    sp = spline([(0, .02, .12), (0, .08, .4), (0, .08, .7), (0, .02, .9)], 9); [k.lathe([(.035, 0), (.045, .02), (.035, .045)], p, 'Bone', 8) for p in sp]
    for i in range(6): z = .82 - i * .065; w = .15 + .02 * math.sin(i); [k.tube(spline([(0, .08, z), (s * w, .06, z - .01), (s * w * .95, -.08, z - .05), (s * .04, -.13, z - .06)], 9), .011, 'Bone', 5) for s in (-1, 1)]
    k.lathe([(.08, 0), (.16, .06), (.17, .12), (.1, .1)], (0, .02, .02), 'Bone', 14, wob=lambda a, z: 1 + .15 * np.cos(2 * a)); b((-.1, 0, .12), (-.22, -.5, .42), .035); b((-.22, -.5, .42), (-.2, -.86, .06), .03); b((.1, 0, .12), (.3, -.52, .1), .035); b((.3, -.52, .1), (.42, -.98, .06), .03); b((-.19, .03, .84), (-.33, -.05, .5), .025); b((-.33, -.05, .5), (-.18, -.36, .4), .02); b((.19, .03, .84), (.34, 0, .48), .025); b((.34, 0, .48), (.45, -.2, .12), .02); b((-.19, .03, .85), (.19, .03, .85), .02)
    for s, o in ((-1, (-.2, -.88, .04)), (1, (.42, -1.0, .04))): k.tube(spline([A(*o) + (0, .1, .22), A(*o) + (0, .06, .05), A(*o) + (0, -.18, .03)], 9), np.linspace(.075, .06, 9), 'Leather', 9, .3)
    k.sheet(lambda u, v: np.stack([np.sin((u - .5) * 4.4) * (.24 + .07 * v), .1 - np.cos((u - .5) * 4.4) * .17 * (1 + .5 * v) + .12, .88 - v * .72 - .03 * np.sin(u * 17) * v], -1), 26, 14, 'BannerBlue', g=lambda u, v: .2 + .4 * np.sin(u * 17) ** 2, holes=lambda u, v: (nz(np.stack([u * 7, v * 6, u * 0], -1), 4) > .5) & (v > .25)); [k.sheet(lambda u, v, s=s: np.stack([s * (.2 + .15 * u) + .05 * np.cos(v * T) , .02 - .06 * u + .07 * np.sin(v * T), .87 - .36 * u], -1), 7, 10, 'BannerBlue', .3) for s in (-1, 1)]
    k.lathe([(.13, 0), (.14, .05), (.17, .08), (.15, .12), (.001, .13)], (0, .02, 1.16), 'BannerBlue', 20, .15, rot=(-10, 0, 12)); k.sheet(lambda u, v: np.stack([np.sin((u - .5) * 2.4) * (.13 + .07 * v), -np.cos((u - .5) * 2.4) * (.12 + .05 * v), 1.17 + .01 * v], -1), 10, 4, 'Leather'); k.lathe([(.045, 0), (.05, .02), (.05, .17), (.018, .23), (.018, .3), (.001, .3)], (.55, -.3, .05), 'Emerald', 12, .1, rot=(88, 0, 40)); k.block((-.12, -.42, .44), (.2, .15, .03), 'Leather', rot=(30, 0, 20), bev=.005, chip=0); barnacles(k, lambda r: (A(r.uniform(-.4, .5), r.uniform(-.8, .1), .02), (0, 0, 1)), 14, (.02, .05))
@piece('growth', 9000, .8)
def sb_barnacles(k):
    """a patch 1.4 m on a wall (front = -Y) or, turned, on a floor"""
    R = k.r
    for i in range(150): a = R.uniform(0, T); r = R.random() ** .7 * .7; s = R.uniform(.03, .1) * (1.2 - r); barnacles(k, lambda q, a=a, r=r: (A(cos(a) * r, .0, .7 + sin(a) * r * .9), unit(A(R.uniform(-.4, .4), -1, R.uniform(-.4, .4)))), 1, (s, s * 1.1), 'Shell' if R.random() < .8 else 'Bone')
    [k.ball((R.uniform(-.5, .5), .01, .7 + R.uniform(-.5, .5)), (R.uniform(.05, .12), .04, R.uniform(.05, .1)), 'CoralB', 9) for _ in range(8)]
@piece('growth', 20000, 1.0)
def sb_coral_glow(k):
    """coral that lights the dark, 1.5 m"""
    R = k.r; k.ball((0, 0, .02), (.7, .55, .2), 'Rock', 18, .4, .3, dent=lambda u: 1 + .3 * nz(u * 3, 2))
    def grow(p, d, r, n):
        q = [p]; w = [r]
        for i in range(5): d = unit(d + A(R.uniform(-.3, .3), R.uniform(-.3, .3), R.uniform(-.05, .25))); p = p + d * r * 1.9; r *= .93; q.append(p); w.append(r)
        k.tube(spline(np.array(q), 14), np.interp(np.linspace(0, 1, 14), np.linspace(0, 1, 6), w), 'CoralB', 9, .3 + .1 * n)
        if n < 2: [grow(p, unit(d + A(cos(a), sin(a), .2) * .8), r * .82, n + 1) for a in np.arange(R.choice((2, 3))) * 2.3 + R.random() * 6]
        else: k.ball(p + d * r * .4, r * 1.5, 'GlowTeal', 10, R.uniform(.4, 1)); [k.ball(q[i] + unit(A(R.uniform(-1, 1), -1, R.uniform(-.5, 1))) * w[i], r * .4, 'GlowTeal', 6, .7) for i in range(1, 5)]
    [grow(A(cos(a) * .3, sin(a) * .22, .1), unit(A(cos(a) * .6, sin(a) * .5, 1)), R.uniform(.05, .085), 0) for a in np.arange(5) * T / 5 + .4]
    for i in range(7):
        a = R.uniform(0, T); x, y = cos(a) * R.uniform(.35, .7), sin(a) * R.uniform(.3, .5); h = R.uniform(.12, .35); k.lathe([(.03, 0), (.035, h * .6), (.05, h), (.035, h), (.02, h * .7)], (x, y, .05), 'Coral', 10, R.random()); k.ball((x, y, h + .04), .03, 'GlowTeal', 7, .9)
@piece('growth', 20000, .9)
def sb_egg(k):
    """wet eggs in slime, 1.6 m; light inside, one is open"""
    R = k.r; E = [(0, 0, .42, .6), (-.52, .1, .34, .48), (.5, .15, .36, .5), (.2, -.42, .27, .36), (-.28, -.42, .24, .33), (-.75, -.25, .19, .26), (.72, -.28, .2, .27), (.05, .5, .33, .45)]
    k.sculpt(lambda q: (q.ball((0, 0, 0), (1.05, .8, .16), 'EggSkin', 20, dent=lambda u: 1 + .22 * nz(u * 3, 4)), [q.tube(spline([(cos(a) * .5, sin(a) * .4, .1), (cos(a) * 1.0, sin(a) * .8, .05), (cos(a + .2) * 1.35, sin(a + .2) * 1.05, .02)], 9), np.linspace(.12, .03, 9), 'EggSkin', 8) for a in np.arange(9) * T / 9]), .035, 'EggSkin', 5000, 5, g=.15)
    for i, (x, y, r, h) in enumerate(E):
        t = (R.uniform(-9, 9), R.uniform(-9, 9), 0)
        with k.at((x, y, .02), t):
            if i == 3: k.lathe([(r * .5, 0), (r * .95, h * .5), (r, h * .9), (r * .9, h * 1.25)], m='EggSkin', n=30, g=.5, wob=lambda a, z: 1 + .16 * np.cos(a * 5) * (z > h)); k.lathe([(r * .85, h * 1.2), (r * .9, h * .9), (r * .8, h * .5), (.001, h * .3)], m='GlowTeal', n=24, g=.25); [k.sheet(lambda u, v, a=a: np.stack([np.cos(a + (u - .5) * .9 * (1 - v)) * r * (.9 + .8 * v), np.sin(a + (u - .5) * .9 * (1 - v)) * r * (.9 + .8 * v), h * (1.25 + .5 * v - .9 * v * v)], -1), 6, 7, 'EggSkin', .6) for a in np.arange(5) * T / 5]; continue
            k.lathe([(r * .5, 0)] + [(r * math.sin(q) ** .8, h * (1 - math.cos(q))) for q in np.linspace(.5, pi - .03, 14)], m='EggSkin', n=28, g=lambda P: np.clip(.45 + .4 * nz(P * 7, 5), 0, 1)); [k.tube([(cos(a + .5 * math.sin(q * 2)) * r * math.sin(q) ** .8 * 1.012, sin(a + .5 * math.sin(q * 2)) * r * math.sin(q) ** .8 * 1.012, h * (1 - math.cos(q))) for q in np.linspace(.7, 2.9, 12)], r * .028, 'GlowTeal', 5, .6) for a in np.arange(7) * T / 7]; k.ball((0, -r * .72, h * .95), (r * .33, r * .25, r * .4), 'GlowTeal', 12, .5)
@piece('growth', 9000, .8)
def sb_weed(k):
    """weed that hangs down 2.4 m, origin at the TOP"""
    R = k.r
    for i in range(13):
        x, y = R.uniform(-.5, .5), R.uniform(-.12, .12); L = R.uniform(1.0, 2.4); o = R.random() * 9; w = R.uniform(.05, .11)
        k.sheet(lambda u, v, x=x, y=y, L=L, o=o, w=w: np.stack([x + (u - .5) * w * 2 * np.sin(np.clip(v * .96 + .08, 0, 1) * pi) ** .5 * (1 + .25 * np.sin(v * 30 + o)) + .1 * np.sin(v * 4 + o) * v, y + .07 * np.sin(v * 5 + o * 2) * v - .02 * np.cos(u * 6), -v * L], -1), 4, 18, 'Kelp' if i % 4 else 'Ivy', b=lambda u, v: v * .9, g=R.random())
    k.tube([(-.6, 0, 0), (.6, 0, .02)], .04, 'Bark', 7); [vine(k, [(x, 0, 0), (x + .05, -.03, -.7), (x, 0, -R.uniform(1.2, 2.1))], .012, 16) for x in (-.4, 0, .35)]

# ================================================================= the flooded cave below
@piece('below', 34000, 3.2)
def sb_cave_back(k):
    """12 m wide, 10 m high: rock that swallowed a piece of the hull; front = -Y, foot at y 0"""
    R = k.r; u, v = np.meshgrid(np.linspace(-6, 6, 120), np.linspace(-.3, 10, 100), indexing='ij'); q = np.stack([u, v * 0, v], -1); side = np.abs(u) / 6; c = np.hypot((u - .3) / 4.0, (v - 4.4) / 3.0); P = np.stack([u, 1.1 + 1.2 * np.clip(1 - c, 0, 1) ** .5 - 1.5 * ss(6, 10, v) - .3 * side, v], -1); d, sh = F.skin(P + (0, 5, 0), None, 23, 1.0); d = d * (.35 + .65 * ss(.75, 1.2, c)) * np.minimum(1, .25 + (6 - np.abs(u)) * .8); P = P + np.stack([0 * d, -d, 0 * d], -1); k.net(P, 'Rock', g=.45, b=np.clip(.25 + .3 * nz(P * .4, 3), 0, 1), dark=sh * .85, flip=False)
    # the piece of hull: ring ribs and torn plates in a round hollow
    for a in np.linspace(.12, pi - .12, 9): s = [(cos(a) * r * 1.3 + .3, y, 4.4 + sin(a) * r - 1.2) for r, y in ((3.0, .0), (3.05, 1.2))]
    for y in (-.35, .5, 1.3): a = np.linspace(-.35, pi + .35, 34); k.tube(np.stack([.3 + np.cos(a) * 3.6, np.full(34, y), 4.0 + np.sin(a) * 2.9], 1), .13, 'Rust', 7, .3)
    for i in range(12):
        a0 = -.3 + i * (pi + .6) / 12; a1 = a0 + (pi + .6) / 12
        if R.random() < .2: continue
        cr = R.uniform(.2, .9); plateface(k, a0 - .02, a1 + .02, -.7 + cr * .5, 1.6, lambda a, y: (np.stack([.3 + np.cos(a) * 3.72, y, 4.0 + np.sin(a) * 3.02], -1), -np.stack([np.cos(a), a * 0, np.sin(a)], -1)), 'Hull' if i % 3 else 'Rust', R.random(), .07 if 0 else .2, .05, R.randrange(99), None, .4, lambda P, o=R.random() * 9: P[..., 1] < -.45 + .5 * nz(np.stack([P[..., 0] * 1.5, P[..., 2] * 1.5, P[..., 0] * 0 + o], -1), 3))
    k.net(np.stack([np.stack([.3 + np.linspace(-3.5, 3.5, 16), np.full(16, 1.75), np.full(16, z)], 1) for z in np.linspace(1.2, 7, 8)], 1), 'Rust', g=.1, dark=.35, flip=True)
    for i in range(7): x = R.uniform(-2.6, 3.0); pipe(k, [(x, 1.5, 5.5 - .3 * i % 2), (x, .2, 5.4), (x + R.uniform(-.5, .5), -.6, 5.0 - R.uniform(0, 1.4))], R.uniform(.04, .12), R.choice(('Rust', 'Copper', 'Rust')), 9)
    for i in range(16): x = R.uniform(-5.7, 5.7); vine(k, [(x, -.9, 9.8), (x + .1, -1.1, 8.6), (x + R.uniform(-.3, .3), -1.0, 8.6 - R.uniform(.6, 3.4))], .03, 26, R.choice(('Ivy', 'Kelp')), (.14, .34))
    for i in range(14): a = R.uniform(-5.6, 5.6); s = R.uniform(.35, 1.2); k.rock((a, -.4 - s * .3 + R.uniform(-.4, .4), s * .2), (s * 1.2, s, s * .85), 'Rock', 3 if s > .6 else 2, b=.4)
    for i in range(22): x, z = R.uniform(-5.6, 5.6), R.uniform(.4, 3.5); j = int(np.argmin(np.abs(np.linspace(-6, 6, 120) - x))); w = int(np.argmin(np.abs(np.linspace(-.3, 10, 100) - z))); k.ball(P[j, w] + (0, -.04, 0), R.uniform(.05, .13), 'GlowTeal' if i % 2 else 'CoralB', 9, R.random())
@piece('below', 34000, 2.8)
def sb_keel(k):
    """giant ribs of the keel, an arch 14 m wide, 9 m high, 5 m deep; walk through it along Y"""
    R = k.r
    for i, y in enumerate((-2.2, -.75, .75, 2.2)):
        a = np.linspace(-.02, pi + .02, 60); top = 1.0 if i != 1 else .0; br = R.uniform(1.75, 2.1); seg = [(a[0], a[-1])] if i in (2,) else [(a[0], br - .22), (br + .14, a[-1])]
        for s0, s1 in seg:
            t = np.linspace(s0, s1, 30); W, H = 6.7, 8.6; C = np.stack([np.cos(t) * W * (1 - .12 * np.sin(t)), y + .25 * nz(np.stack([t * 1.5, t * 0 + i, t * 0], 1), 3), np.sin(t) * H - .1], 1); n = unit(np.stack([np.cos(t) / W, 0 * t, np.sin(t) / H], 1)); e = 1 + .3 * nz(np.stack([t * 6, t * 0 + i, t * 0], 1), 7) * .5; L = [C + n * (o * e)[:, None] + (0, w, 0) for o, w in ((-.32, -.06), (.24, -.06), (.24, -.3), (.34, -.3), (.34, .3), (.24, .3), (.24, .06), (-.32, .06), (-.32, .24), (-.42, .24), (-.42, -.24), (-.32, -.24))]; k.net(np.stack(L, 1), 'Rust', False, True, R.uniform(.2, .7), .35, False, dark=np.repeat((.75 + .25 * np.sin(t))[:, None], 12, 1)); k.rivets([p + m * .34 + (0, q, 0) for p, m in zip(C[1::2], n[1::2]) for q in (-.2, .2)], .05, 'Rust', (0, 0, 1), 5)
    for x, z, m in ((0, 8.55, .24), (-3.4, 7.3, .13), (3.4, 7.3, .13), (-5.6, 4.2, .12), (5.6, 4.2, .12)): k.tube(spline([(x, -2.6, z - .3 * (x > 0)), (x + .1, -.5, z), (x, 2.7, z - .1)], 12), m, 'Rust', 8, .3)
    for i in range(9): a = R.choice((R.uniform(.25, 1.1), R.uniform(2.0, 2.9))); da = R.uniform(.15, .3); y0 = R.choice((-2.2, -.7, .8)); o = R.random() * 9; plateface(k, a - da, a + da, y0, y0 + 1.4, lambda t, y: (np.stack([np.cos(t) * 7.05 * (1 - .12 * np.sin(t)), y, np.sin(t) * 9.0 - .1], -1), unit(np.stack([np.cos(t), t * 0, np.sin(t)], -1))), 'Hull', R.random(), .08, .1, R.randrange(99), None, .5, lambda P, o=o: nz(P * 1.4 + o, 4) > .45, .02, True)
    for s in (-1, 1):
        for i in range(9): z = R.uniform(.2, 1.0); k.rock((s * (6.7 + R.uniform(-.7, .7)), R.uniform(-2.6, 2.6), z * .25), (z * 1.3, z, z * .9), 'Rock', 3 if z > .6 else 2, b=.4)
    for i in range(20): a = R.uniform(.5, 2.7); y = R.choice((-2.2, -.75, .75, 2.2)); p = A(cos(a) * 6.5 * (1 - .12 * sin(a)), y, sin(a) * 8.3 - .3); vine(k, [p + (0, 0, .2), p - (0, .2, .4), p - (R.uniform(-.2, .2), .1, R.uniform(1.0, 3.2))], .025, 24, R.choice(('Kelp', 'Ivy')), (.14, .32))
    barnacles(k, lambda r: (lambda s, z, y: (A(s * (6.72 - z * .18) - s * .36, y, z), (-s, -.4, 0)))(r.choice((-1, 1)), r.uniform(.3, 2.6), r.choice((-2.2, -.75, .75, 2.2)) - .07), 90, (.05, .13))
@piece('below', 14000, 1.6)
def sb_anchor(k):
    """a 5 m anchor leaning in the mud"""
    with k.at((0, 0, .5), (0, -14, 0)):
        s = lambda z: .2 - .012 * z; k.lathe([(.26, -.3), (.24, 0), (.19, 4.0), (.22, 4.05), (.22, 4.3), (.001, 4.35)], m='Rust', n=8, g=.4, b=.35, smooth=False); k.ring((0, 0, 4.65), .4, .075, 'Rust', 30, 9, .5, Y, wob=.02); k.tube([(-1.5, 0, 3.75), (0, 0, 3.8), (1.5, 0, 3.72)], [.1, .16, .1], 'Rust', 9); [k.ball((q * 1.5, 0, 3.74), .18, 'Rust', 12) for q in (-1, 1)]
        a = np.linspace(-1.15, 1.15, 26); C = np.stack([np.sin(a) * 2.1, a * 0, 1.75 - np.cos(a) * 2.1], 1); k.tube(C, np.interp(np.abs(a), [0, 1.15], [.3, .13]), 'Rust', 9, .35, .35)
        for q in (-1, 1): p = A(sin(1.0) * 2.1 * q, 0, 1.75 - cos(1.0) * 2.1); k.slab(lambda u, v, q=q, p=p: p + np.stack([q * (.05 + .55 * u), (v - .5) * .95 * (1 - u) ** .6 * 1.0, .95 * u - .1 + 0 * v], -1), 8, 9, .12, 'Rust', .5, .3)
    F.rubble(k, (0, 0, 0), (1.6, .7), 9, (.2, .6), 'Rock', .4); barnacles(k, lambda r: (A(r.uniform(-1.2, 1.2), -.24, r.uniform(.2, .6)), (0, -1, .2)), 30, (.04, .1)); [vine(k, [(x, -.1, 4.1), (x * 1.05, -.2, 3.4), (x, -.15, 2.4)], .02, 22, 'Kelp', (.12, .28)) for x in (-1.6, -1.1, -.2, .4)]; k.chain([(-1.1, 0, 5.0), (-.9, -.8, 2.2), (-.2, -1.5, .15), (1.2, -1.7, .14), (2.4, -1.2, .14)], .5, .3, .06, 'Rust', 7, 18)
@piece('below', 9000, 1.4)
def sb_chain(k): k.chain([(0, 0, 0), (.15, .05, -2), (-.1, 0, -4), (.05, 0, -6)], .62, .38, .075, 'Rust', 8, 20); [vine(k, [(x, -.1, z), (x + .1, -.2, z - .6), (x, -.1, z - 1.3)], .015, 14, 'Kelp', (.1, .24)) for x, z in ((0, -.8), (.1, -2.4), (-.1, -4.0))]

# ================================================================= THE THINKING ROOM: the ship's mind, relays and glowing glass
F.LOOK.update(GlowTube=((1, .26, .03), (1, .60, .18), None, 1, 0, 1.7), Saffron=((.68, .30, .03), (.90, .50, .10), None, 1, .08, 0), Teal=((.02, .26, .28), (.06, .44, .43), None, 1, .08, 0))
WIRE = ('Coal', 'Coal', 'EnamelRed', 'Saffron', 'Teal', 'Copper', 'ClothC', 'Leather')
def flat(y): return lambda x, z: (np.stack([x, x * 0 + y, z], -1), np.broadcast_to(A(0, -1, 0), x.shape + (3,)))
def face(k, x0, x1, z0, z1, y, m='Hull', g=None, rv=.2):
    """one riveted front plate with rust running down"""
    plateface(k, x0, x1, z0, z1, flat(y), m, g, .12, .006, k.r.randrange(999), lambda x, z: streaks(x, z, z1, k.seed % 50, .5, .7), 0, None, .008)
    if rv: k.rivets([(x, y - .008, z) for x in np.linspace(x0 + .05, x1 - .05, max(2, int((x1 - x0) / rv) + 1)) for z in (z0 + .045, z1 - .045)], .014, 'Rust', (0, -1, 0), 5, .5)
def cabinet(k, w=2.0, h=2.8, d=.8, hole=(.5, 2.4), m='Hull'):
    """a riveted cabinet with an open field in its front between two heights"""
    y = -d / 2; k.block((0, 0, .07), (w, d, .14), 'Rust', bev=.02, chip=0, cell=.3); k.block((0, 0, h - .05), (w + .06, d + .06, .1), m, bev=.03, chip=0, cell=.25, g=.3, b=.35); k.box((0, d / 2 - .03, h / 2), (w - .1, .05, h - .2), 'SubDeck', g=.1, dark=.6)
    for q in (-1, 1):
        k.box((q * (w / 2 - .03), 0, h / 2), (.06, d, h - .16), m, g=k.r.uniform(.2, .6)); k.box((q * (w / 2 - .05), y - .01, h / 2), (.1, .05, h - .16), 'SubDeck', g=.4); k.rivets([(q * (w / 2 - .05), y - .035, z) for z in np.arange(.25, h - .15, .16)], .018, 'Rust', (0, -1, 0), 5, .5)
        [k.box((q * (w / 2 + .005), 0, z), (.02, d * .5, .03), 'SubDeck', (0, 25 * q, 0), g=.3) for z in np.arange(.5, 1.1, .08)]
    if hole[0] > .2: face(k, -w / 2 + .09, w / 2 - .09, .14, hole[0], y, m)
    if hole[1] < h - .15: face(k, -w / 2 + .09, w / 2 - .09, hole[1], h - .1, y, m)
    [k.box((0, y - .012, z), (w - .16, .05, .05), 'Copper', g=.35) for z in hole]
def lampdot(k, at, m='GlassGold', r=.022): k.lathe([(r * 1.35, 0), (r * 1.35, r * .6), (r, r * .7)], at, 'Copper', 8, .3, rot=FR); k.lathe([(r, r * .6), (r * .8, r * 1.2), (.001, r * 1.5)], at, m, 8, k.r.uniform(.5, 1), rot=FR)
def lamps(k, xs, y, zs, mix=('GlassGold', 'GlassGold', 'GlassRed', 'GlowTeal', 'Coal', 'Coal'), r=.022): [lampdot(k, (x, y, z), k.r.choice(mix), r) for x in xs for z in zs]
def valve(k, at, h=.19, r=.042, lit=True, rot=(0, 0, 0), n=8):
    """a vacuum tube: dark foot, glass that is brightest at the wire"""
    with k.at(at, rot):
        k.lathe([(r * .8, 0), (r * .85, h * .2), (r * .6, h * .24)], m='Coal', n=n, g=.7); pr = [(r * .62, h * .2), (r, h * .38), (r, h * .68), (r * .55, h * .9), (r * .14, h)]; a = k.r.uniform(.75, 1); G = np.tile(np.array([.7, 1, .65, .25, .1]) * a, (n, 1)); k.lathe(pr, m='GlowTube' if lit else 'Mirror', n=n, g=G if lit else .15)
        k.ring((0, 0, h * .27), r * .8, r * .12, 'Copper', n, 4, .5)
def screen(k, c, w, h, tilt=0, disc=False, d=.3, m='Hull', lip=.12):
    """a dark flat glass, its front exactly at c; tilt = degrees that the top leans back"""
    with k.at(c, (-tilt, 0, 0)):
        if disc: r = w / 2; k.lathe([(r + lip, -d), (r + lip, .03), (r + lip * .7, .07), (r + .02, .06), (r, .0)], m=m, n=40, g=.35, rot=FR); k.lathe([(r + .01, 0), (.001, 0)], m='Void', n=40, rot=FR); k.ring((0, -.055, 0), r + .02, .014, 'Copper', 40, 6, .6, Y); k.rivets([(cos(a) * (r + lip * .7), -.07, sin(a) * (r + lip * .7)) for a in np.arange(12) * T / 12 + .2], .017, 'Rust', n=6); return
        k.box((0, .01, 0), (w + .03, .02, h + .03), 'Void', g=.5); k.block((0, .02 + d / 2, 0), (w + lip * 2 - .02, d, h + lip * 2 - .02), m, bev=.05, chip=0, cell=.25, g=.2)
        for q in (-1, 1): k.block((0, -.015, q * (h + lip) / 2), (w + lip * 2, .11, lip), m, bev=.03, chip=0, rough=.004, cell=.2, g=.35); k.block((q * (w + lip) / 2, -.014, 0), (lip, .105, h), m, bev=.03, chip=0, rough=.004, cell=.2, g=.35)
        e = .012; k.tube([(-w / 2 - e, -.06, -h / 2 - e), (w / 2 + e, -.06, -h / 2 - e), (w / 2 + e, -.06, h / 2 + e), (-w / 2 - e, -.06, h / 2 + e)], .015, 'Copper', 5, .6, closed=True)
        k.rivets([(x, -.07, q * (h + lip) / 2) for q in (-1, 1) for x in np.linspace(-w / 2 - lip / 2, w / 2 + lip / 2, max(3, int(w / .2) + 1))], .016, 'Rust', n=6)
def cord(k, pts, r=.016, m=None, n=14): k.tube(spline(pts, n), r, m or k.r.choice(WIRE), 5)
def plug(k, at, m='Coal'): k.lathe([(.02, 0), (.022, .05), (.012, .07), (.001, .075)], at, m, 7, .7, rot=FR)
def strip_(k, pts, w=.07, m='Paper', n=40, up=(0, 0, 1), holes=True):
    """a loose band of paper with its punched holes; flat on the ground when up = z"""
    p = spline(pts, n); t = unit(np.gradient(p, axis=0)); u = np.broadcast_to(np.asarray(up, float), p.shape); s = unit(np.cross(t, u)) * w / 2; N_ = unit(np.cross(s, t)); k.net(np.stack([p + s, p - s], 1), m, g=.6)
    if holes: 
        for i in range(1, n - 1):
            for q in (-.7, -.35, .05, .4, .72):
                if k.r.random() < .5: c = p[i] + s[i] * q + N_[i] * .002; a, b = t[i] * .008, unit(s[i]) * .006; k.add([c - a - b, c + a - b, c + a + b, c - a + b], [(0, 1, 2, 3)], 'Void', .5, 0, False)
def keys(k, c, w, rows=4, n=11, pitch=.055, slope=14, m=('Bone', 'Coal')):
    """round typewriter keys on their stalks, no letters"""
    with k.at(c, (slope, 0, 0)):
        for j in range(rows):
            for i in range(n): x = (i - (n - 1) / 2 + .25 * (j % 2)) * w / n; y = j * pitch; z = .012 * j - (.012 if k.r.random() < .06 else 0); k.lathe([(.006, -.03), (.006, .012)], (x, y, z), 'Steel', 4, .4); k.lathe([(.017, .012), (.021, .015), (.021, .022), (.016, .024)], (x, y, z), 'Copper', 8, .5); k.lathe([(.016, .023), (.001, .0225)], (x, y, z), m[(i * 7 + j * 3) % 9 == 0], 8, .8)
        k.box((0, -.05, .012), (w * .55, .035, .014), 'Coal', g=.8)
def river(k, w, h, y, n=9, foot=True):
    """growth that creeps in: vines from the top, moss and shells at the foot"""
    R = k.r
    for i in range(n): x = R.choice((-1, 1)) * w * .5 * R.random() ** .45; L = R.uniform(.4, 1.5); vine(k, [(x, .1, h + .02), (x, y - .06, h - .02), (x + R.uniform(-.08, .08), y - .08, h - L * .5), (x + R.uniform(-.12, .12), y - .07, h - L)], R.uniform(.01, .02), int(L * 13), size=(.06, .15))
    if not foot: return
    [k.ball((x, y + .02, .02), (R.uniform(.15, .4), R.uniform(.08, .16), R.uniform(.05, .11)), 'Moss', 11, R.random(), .2) for x in (-w * .42, w * .2, w * .45)]; barnacles(k, lambda r: (A(r.uniform(-w / 2, w / 2), y - .03, .06 + r.random() ** 2 * .4), (0, -1, 0)), 34, (.014, .04)); fern(k, (w * .46, y, 0), .38, 7)
@piece('computer', 25000, .9)
def sb_comp_tubes(k):
    """a wall of glowing glass, 2 m"""
    R = k.r; cabinet(k, hole=(.5, 2.42)); [k.box((0, -.02, .53 + i * .27), (1.84, .62, .025), 'SubDeck', g=.4) for i in range(7)]
    for i in range(7):
        for x in np.linspace(-.82, .82, 13):
            for y in ((-.27, -.1) if i > 3 else (-.27,)): dead = R.random() < .1 or (i in (2, 3) and .3 < x < .62); gone = dead and R.random() < .3; gone or valve(k, (x, y, .543 + i * .27), R.uniform(.17, .205), R.uniform(.036, .046), not dead, (R.uniform(-4, 4), R.uniform(-5, 5) if not dead else R.uniform(-16, 16), 0), 7 if y < -.2 else 5)
    [k.box((x, -.43, 1.46), (.035, .03, 1.9), 'Copper', g=.4) for x in (-.31, .31)]; [k.tube([(-.92, -.43, z), (.92, -.43, z)], .009, 'Iron', 4, .5) for z in np.arange(.66, 2.4, .27)]
    gauge(k, (-.62, -.42, 2.56), .1); gauge(k, (.62, -.42, 2.56), .1, lit='GlassRed'); lamps(k, np.linspace(-.36, .36, 9), -.41, (2.53, 2.6)); [k.box((x, -.42, z), (.5, .02, .02), 'Void', (25, 0, 0)) for x in (-.5, .5) for z in np.arange(.22, .44, .05)]
    [cord(k, [(x, .2, 2.75), (x + R.uniform(-.1, .1), .22, 2.98), (x * .5, .3, 3.12), (x * .3, .42, 3.1)], .025, 'Coal') for x in np.linspace(-.7, .7, 7)]; river(k, 2, 2.8, -.4, 8)
REEL = .43
def reel(k, c, r=REEL, full=.78, a0=.3):
    with k.at(c, FR):
        k.lathe([(r * .34, -.05), (r * full, -.05), (r * full, .035), (r * .34, .035)], m='Leather', n=40, g=.2)
        for z in (-.065, .05):
            k.ring((0, 0, z), r * .97, .013, 'Steel', 44, 6, .6); k.lathe([(r * .36, z - .008), (r * .36, z + .008), (.001, z + .008)], m='Steel', n=24, g=.5)
            for i in range(3): a = np.linspace(a0 + i * T / 3 - .32, a0 + i * T / 3 + .32, 6); k.net(np.stack([np.stack([np.cos(a) * q, np.sin(a) * q, a * 0 + z + .006], 1) for q in np.linspace(r * .33, r * .97, 4)], 0), 'Steel', g=.45)
        k.lathe([(.075, .05), (.075, .085), (.05, .1), (.02, .1), (.001, .12)], m='EnamelRed', n=18, g=.5); [k.box((cos(a) * .05, sin(a) * .05, .1), (.05, .014, .02), 'Copper', (0, 0, math.degrees(a))) for a in np.arange(3) * T / 3 + a0]
@piece('computer', 25000, .9)
def sb_comp_tape(k):
    """tape drive: two reels, the tape runs over rollers into two glass wells"""
    R = k.r; cabinet(k, hole=(.42, 1.28)); face(k, -.91, .91, 1.28, 2.42, -.4, 'SubWall'); reel(k, (-.46, -.47, 1.93)); reel(k, (.46, -.47, 1.93), full=.6, a0=.9)
    k.box((0, -.3, .85), (1.8, .04, .82), 'Coal', g=.4); band = lambda pts: k.net(np.stack([spline(pts, 40) + (0, q, 0) for q in (-.035, .035)], 1), 'Leather', g=.7)
    for s in (-1, 1):
        [k.box((s * (.45 + q * .2), -.36, .85), (.03, .1, .82), 'Copper', g=.4) for q in (-1, 1)]; low = .62 if s < 0 else .82; x = s * .45; band([(s * (.46 + REEL * .7), -.45, 1.8), (s * .72, -.46, 1.45), (s * .62, -.41, 1.28), (s * .6, -.38, 1.0), (s * .6, -.38, low + .1), (x, -.38, low), (s * .3, -.38, low + .1), (s * .3, -.4, 1.0), (s * .28, -.45, 1.3), (s * .12, -.47, 1.42)])
        [k.lathe([(.045, 0), (.045, .015), (.03, .02), (.03, .08), (.045, .085), (.04, .1), (.001, .1)], (s * a, -.4, z), 'Steel', 14, .6, rot=FR) for a, z in ((.7, 1.4), (.27, 1.36))]
    k.block((0, -.46, 1.45), (.26, .14, .17), 'Copper', bev=.02, chip=0, g=.35); k.box((0, -.54, 1.45), (.05, .03, .12), 'Steel'); lamps(k, np.linspace(-.8, .8, 17), -.41, (2.5, 2.57, 2.64), ('GlassGold', 'GlassGold', 'GlowTeal', 'GlassRed', 'Coal'), .018); [k.tube([(x, -.41, .3), (x, -.5, .33)], .012, 'Steel', 5) for x in np.linspace(-.5, .5, 8)]
    lamps(k, np.linspace(-.5, .5, 8), -.41, (.22,)); strip_(k, [(.3, -.42, .55), (.42, -.55, .3), (.55, -.62, .05), (.8, -.75, .01), (1.0, -.62, .03), (.9, -.5, .012)], .06, 'Leather', 24, (0, -.4, 1), False); river(k, 2, 2.8, -.4, 7)
@piece('computer', 25000, .9)
def sb_comp_patch(k):
    """the plugboard: every cable is one thought"""
    R = k.r; cabinet(k, hole=(.75, 2.4)); k.box((0, -.37, 1.57), (1.82, .06, 1.62), 'Coal', g=.6); X = np.linspace(-.8, .8, 20); Z_ = np.linspace(.88, 2.26, 12); y = -.4; J = [(x, z) for x in X for z in Z_]
    [k.lathe([(.024, 0), (.024, .008), (.013, .012), (.011, .002)], (x, y, z), 'Copper', 7, R.random(), rot=FR) for x, z in J]; [k.box((x, y, 1.57), (.012, .012, 1.56), 'Copper') for x in (-.42, 0, .42)]
    for i in range(46):
        a = R.choice(J); b = R.choice([q for q in J if .12 < abs(q[0] - a[0]) < 1.1]); m = R.choice(WIRE); r = R.uniform(.010, .016); s = R.uniform(.12, .65); o = R.uniform(.07, .26); lo = min(a[1], b[1]) - s; e = y - .075; plug(k, (a[0], y, a[1]), m); plug(k, (b[0], y, b[1]), m); cord(k, [(a[0], e, a[1]), (a[0], e - o * .6, a[1] - .06), (a[0] * .7 + b[0] * .3, y - o, lo + s * .25), ((a[0] + b[0]) / 2, y - o, lo), (a[0] * .3 + b[0] * .7, y - o, lo + s * .25), (b[0], e - o * .6, b[1] - .06), (b[0], e, b[1])], r, m, 17)
    for i in range(15): a = R.choice(J); m = R.choice(WIRE); x = a[0]; q = x + R.uniform(-.3, .3); plug(k, (x, y, a[1]), m); cord(k, [(x, y - .07, a[1]), (x, y - .16, a[1] - .1), (q, y - .24, .7), (q, y - .2, .1), (q + R.uniform(-.2, .2), y - R.uniform(.35, .6), .02), (q + R.uniform(-.5, .5), y - R.uniform(.35, .8), .02)], R.uniform(.012, .018), m, 18)
    lamps(k, np.linspace(-.8, .8, 20), -.41, (2.51, 2.6), r=.017); [turnwheel(k, (x, -.41, .45), .1, (0, -1, 0), 'Copper', 3, .06) for x in (-.6, -.2, .2, .6)]; river(k, 2, 2.8, -.4, 5)
@piece('computer', 25000, .9)
def sb_comp_desk(k):
    """the operator's desk; the screen glass is .9 x .7, leans back 12 degrees"""
    R = k.r; k.block((0, 0, .75), (2.4, 1.0, .08), 'SubDeck', bev=.03, chip=0, cell=.2, g=.3); [(k.block((x, .02, .36), (.5, .88, .72), 'Hull', bev=.03, chip=0, cell=.25), [(face(k, x - .21, x + .21, z, z + .19, -.43, 'SubWall', rv=.4), k.tube([(x - .06, -.44, z + .1), (x - .06, -.47, z + .1), (x + .06, -.47, z + .1), (x + .06, -.44, z + .1)], .009, 'Copper', 5)) for z in (.08, .29, .5)]) for x in (-.92, .92)]
    screen(k, (-.3, .06, 1.33), .9, .7, 12, d=.36); k.block((-.3, .28, .86), (.8, .4, .2), 'Rust', bev=.03, chip=0)
    with k.at((-.3, -.3, .79)): k.block((0, .02, .03), (.86, .36, .07), 'Coal', bev=.02, chip=0, cell=.15, g=.8); keys(k, (0, -.09, .085), .76)
    with k.at((.76, .2, .8), (-24, 0, 0)):     # the side board: levers, meters, lamps
        k.block((0, .06, .22), (.74, .14, .5), 'Hull', bev=.03, chip=0, cell=.2, g=.3); [gauge(k, (x, -.015, .37), .085) for x in (-.24, 0, .24)]; lamps(k, np.linspace(-.3, .3, 9), -.012, (.17, .23), r=.016)
        for i, x in enumerate(np.linspace(-.27, .27, 5)): k.box((x, -.015, .06), (.05, .02, .12), 'Copper'); e = A(x, -.17, .09 + .05 * (i % 3)); k.tube([(x, -.02, .06), e], .01, 'Steel', 5); k.ball(e, .023, ('EnamelRed', 'Coal')[i % 2], 8)
    [valve(k, (x, .3, .79), .24, .05) for x in (.3, 1.13)]; [valve(k, (-1.08 + i * .11, .3 - .02 * i, .79), .2, .042, i != 1) for i in range(3)]
    lamp = [(-1.05, .05, .8), (-1.1, .1, 1.3), (-1.0, -.05, 1.5), (-.95, -.2, 1.44)]; k.lathe([(.1, 0), (.09, .02), (.02, .03)], (-1.05, .05, .79), 'Copper', 16); k.tube(spline(lamp, 12), .012, 'Copper', 6); k.lathe([(.11, 0), (.08, .07), (.025, .11), (.001, .115)], (-.95, -.2, 1.36), 'Hull', 18, .3); k.ball((-.95, -.2, 1.385), .035, 'GlassGold', 8, .9)
    [k.box((.55 + R.uniform(-.05, .05), -.27 + R.uniform(-.03, .03), .795 + .003 * i), (.21, .28, .002), 'Paper', (0, 0, R.uniform(-14, 14)), g=.6) for i in range(5)]; k.lathe([(.035, 0), (.04, .09), (.035, .09), (.031, .01), (.001, .01)], (1.02, -.33, .79), 'SubWall', 12); strip_(k, [(.2, -.2, .81), (.3, -.38, .83), (.36, -.52, .74), (.38, -.55, .4), (.45, -.62, .05), (.7, -.8, .012), (.95, -.7, .03)], .05, 'Paper', 40, (.1, -.6, 1))
    [cord(k, [(x, .4, .95), (x + .05, .56, .8), (x, .55, .3), (x + .1, .6, .03)], .02, 'Coal') for x in (-.5, -.3, -.1, .6)]; vine(k, [(1.15, .4, .84), (1.21, 0, .82), (1.22, -.3, .78), (1.18, -.54, .55), (1.2, -.52, .2)], .014, 26, size=(.06, .14)); [k.ball((x, -.42, .02), (.25, .12, .06), 'Moss', 11, .4, .2) for x in (-1.0, 1.0)]
    with k.at((-1.55, -.75, 0)): k.lathe([(.2, 0), (.18, .035), (.04, .06), (.035, .42), (.07, .45)], m='Rust', n=16, g=.4); k.lathe([(.001, .44), (.19, .45), (.21, .49), (.19, .53), (.001, .54)], m='Leather', n=18, g=.4)
WALL = (((-.92, -.10, 2.10), 1.45, 1.05, 4, False), ((.62, -.08, 2.52), .90, .66, 0, False), ((.36, -.10, 1.52), .60, .60, 6, True), ((1.32, -.10, 1.50), .74, .56, 6, False))
@piece('computer', 32000, 1.2)
def sb_comp_wall(k):
    """back wall with four eyes of glass"""
    shell(k); R = k.r; [screen(k, c, w, h, t, o, .42) for c, w, h, t, o in WALL]
    def duct(p, w=.11):
        p = [A(*q) for q in p]
        for a, b in zip(p[:-1], p[1:]): d = np.abs(b - a); k.box((a + b) / 2, d + w * np.where(d > 1e-6, 1, 1) * A(1, .8, 1), 'SubDeck', g=.35); [k.box(a + (b - a) * q, A(w, w * .8, w) * 1.25 * np.where(d > 1e-6, .25, 1), 'Copper', g=.4) for q in (.3, .7)]
    y = .12; duct([(-.92, y, 1.45), (-.92, y, .72), (1.32, y, .72), (1.32, y, 1.1)]); duct([(.36, y, 1.1), (.36, y, .72)]); duct([(-.1, y, 2.5), (.1, y, 2.5)]); duct([(1.1, y, 2.55), (1.62, y, 2.55), (1.62, y, 1.9)]); duct([(-.92, y, 2.75), (-.92, y + .1, 3.3)]); duct([(.62, y, 2.95), (.62, y + .1, 3.3)])
    k.box((1.62, -.0, 2.55), (.46, .26, .72), 'Hull', g=.4); [valve(k, (1.48 + .14 * i, -.17, 2.24 + .24 * j), .19, .042, (i, j) != (1, 1)) for i in range(3) for j in range(3)]; [k.box((1.62, -.16, 2.23 + .24 * j), (.44, .12, .018), 'Copper') for j in range(3)]
    k.block((0, .02, .92), (3.7, .44, .1), 'Hull', bev=.03, chip=0, cell=.3, g=.3); lamps(k, np.linspace(-1.75, 1.75, 30), -.21, (.92,), r=.017); [k.tube([(x, -.12, .96), (x, -.17, 1.06)], .011, 'Steel', 5) for x in np.linspace(-1.7, -.2, 14)]; [gauge(k, (x, -.01, .5), .13) for x in (-1.6, -1.25)]; k.box((-1.42, .14, .5), (.8, .26, .42), 'Hull', g=.2)
    run(k, 3.55, .1, 'Copper', .28); cables(k, 3.8, 7)
    for i in range(16): a = R.uniform(-1.8, 1.8); b = np.clip(a + R.uniform(-.7, .7), -1.9, 1.9); cord(k, [(a, .1, 3.5), (a, .02, 3.3), ((a + b) / 2, .0, 3.15 - R.uniform(0, .15)), (b, .04, 3.3), (b, .12, 3.5)], R.uniform(.012, .024))
    for i in range(9): x = R.uniform(-.1, 1.8); cord(k, [(x, .06, .7), (x + .05, -.1, .5), (x + R.uniform(-.2, .2), -.14, .15), (x + R.uniform(-.3, .3), -.3, .025)], R.uniform(.014, .026))
    [vine(k, [(x, float(bow(4.6)) - .1, 4.6), (x, -.05, 3.9), (x + .05, -.22, 3.3), (x - .05, -.24, 3.3 - L)], .018, 22, size=(.07, .17)) for x, L in ((-1.93, 1.5), (-1.86, .6), (-.03, .3), (1.93, 1.0))]; barnacles(k, lambda r: (A(r.uniform(-1.9, 1.9), -.2, .1 + .2 * r.random()), (0, -1, 0)), 26, (.02, .045))
HEART = (0, 0, 2.3)
@piece('computer', 48000, 1.6)
def sb_comp_core(k):
    """the memory: woven planes round a heart of light, open to the front"""
    R = k.r; k.lathe([(1.3, 0), (1.3, .1), (1.22, .14), (1.22, .3), (1.12, .34), (1.1, .52), (.98, .56), (.001, .56)], m='Hull', n=48, g=.3, b=.2); k.rivets([(cos(a) * 1.26, sin(a) * 1.26, .125) for a in np.arange(36) * T / 36], .026, 'Rust', (0, 0, 1), 6)
    [k.rivets([(cos(a) * 1.22, sin(a) * 1.22, .22)], .02, 'Rust', (cos(a), sin(a), 0), 5) for a in np.arange(40) * T / 40]
    for a in np.arange(26) * T / 26: valve(k, (cos(a) * 1.05, sin(a) * 1.05, .535), .22, .042, R.random() > .12, n=7)
    side = [pi / 8 + i * pi / 4 for i in range(8)]; rc = .98
    for a in side: k.tube([(cos(a) * rc, sin(a) * rc, .5), (cos(a) * rc, sin(a) * rc, 3.95)], .038, 'Copper', 8, .3); [k.ball((cos(a) * rc, sin(a) * rc, z), .062, 'Steel', 8, .4) for z in (.95, 2.3, 3.65)]
    for z, r in ((.95, .035), (2.28, .03), (2.34, .03), (3.65, .035)):
        a = np.linspace(-pi / 2 + .8, 1.5 * pi - .8, 40) if 2 < z < 3 else np.linspace(-pi, pi, 56); k.tube(np.stack([np.cos(a) * 1.02, np.sin(a) * 1.02, a * 0 + z], 1), r, 'Hull', 7, .4)
    for i in range(8):     # the woven planes; the front side stays open
        am = i * pi / 4; front = abs((am + pi / 2 + pi) % T - pi)
        if front < .1: continue
        for z in (1.62, 2.98):
            if front < .9 and z > 2 and i == 7: continue
            with k.at((cos(am) * .92, sin(am) * .92, z), turn=look((cos(am), sin(am), 0), (-sin(am), cos(am), 0))):
                w, h = .29, .58; flip = 1; ax = A(1, 0, 0); k.tube([(-w, -h, 0), (w, -h, 0), (w, h, 0), (-w, h, 0)], .024, 'Copper', 5, .35, closed=True); U, W_ = np.linspace(-w + .05, w - .05, 7), np.linspace(-h + .05, h - .05, 13); bad = i in (6, 7) and z < 2
                [k.tube([(u, -h, 0), (u, h if not (bad and j > 3) else .1, 0)], .0045, 'Copper', 3, .6, caps=False) for j, u in enumerate(U)]; [k.tube([(-w, v, 0), (w if not (bad and v > .1) else -.05, v, 0)], .0045, 'EnamelRed', 3, .6, caps=False) for v in W_]
                [k.box((u, v, 0), (.03, .03, .014), 'GlowTube' if R.random() < .3 else 'Coal', (0, 0, 45), g=R.uniform(.4, 1)) for ju, u in enumerate(U) for v in W_ if not (bad and v > .1 and ju > 3)]
                if bad: [cord(k, [(u, .1, 0), (u + .03, .02, .1), (u + R.uniform(-.1, .1), -.25, .14)], .005, 'Copper', 8) for u in U[3:]]
    c = A(*HEART); k.ball(c, .42, 'GlowTeal', 34, lambda P: np.clip(.5 + .55 * nz(P * 5.5, 5), .05, 1), 0, dent=lambda u: 1 + .07 * nz(u * 3.1, 4))
    for t, r in (((20, 25, 0), .56), ((70, -20, 0), .61), ((-55, 35, 0), .66)): k.ring(c, r, .021, 'Copper', 44, 6, .5, eul(t)); q = eul(t); [k.ball(c + q @ A(cos(a) * r, sin(a) * r, 0), .04, 'GlowTube', 8, .8) for a in np.arange(4) * T / 4]
    for s in (-1, 1): k.lathe([(.3, 0), (.26, .12), (.1, .3), (.07, .8), (.1, 1.0), (.06, 1.22), (.12, 1.3)] if s < 0 else [(.42, 0), (.38, .14), (.12, .3), (.07, .5), (.11, .75), (.06, .86), (.12, .92)], (0, 0, .56 if s < 0 else 3.78), 'Copper', 24, .4, rot=(0, 0, 0) if s < 0 else (180, 0, 0))
    for a in np.arange(9) * T / 9: q = np.linspace(.35, 1.0, 9); k.tube(np.stack([np.cos(a + q * 2) * .3 * np.sin(q * pi) + np.cos(a) * .05, np.sin(a + q * 2) * .3 * np.sin(q * pi) + np.sin(a) * .05, 2.72 + (q - .35) * 1.55], 1), .011, 'GlowTube', 4, .5)
    k.lathe([(1.08, 3.72), (1.12, 3.78), (1.12, 3.95), (1.0, 4.02), (.7, 4.08), (.62, 4.2), (.6, 4.32), (.4, 4.4), (.001, 4.4)], m='Hull', n=48, g=.35, b=.35); k.lathe([(.001, 3.73), (1.08, 3.73)], m='SubDeck', n=40, g=.1); k.rivets([(cos(a) * 1.06, sin(a) * 1.06, 4.0) for a in np.arange(28) * T / 28], .024, 'Rust', (0, 0, 1), 6)
    for i, a in enumerate(np.linspace(-pi / 2 + .62, 1.5 * pi - .62, 13)):     # thick cables from the crown into the floor
        r = R.uniform(.04, .07); d = R.uniform(-.12, .12); P = [(.55, 4.24), (.85, 4.27), (1.13, 4.1), (1.2, 3.6), (1.17, 2.6), (1.2, 1.4), (1.27, .5), (1.32, .04), (1.36, -.12)]; k.tube(spline([(cos(a + d * j / 8) * q, sin(a + d * j / 8) * q, z) for j, (q, z) in enumerate(P)], 26), r, 'Coal' if i % 3 else 'Leather', 8, .5); [k.ring((cos(a + d * j / 8) * q, sin(a + d * j / 8) * q, z), r * 1.15, .014, 'Copper', 12, 5) for j, (q, z) in enumerate(P) if j in (4, 5)]
    [vine(k, [(cos(a) * .8, sin(a) * .8, 4.1), (cos(a) * 1.18, sin(a) * 1.18, 4.0), (cos(a) * 1.2, sin(a) * 1.2, 3.5), (cos(a + .1) * 1.12, sin(a + .1) * 1.12, 3.6 - L)], .018, int(16 * L) + 6, size=(.07, .17)) for a, L in ((-2.45, .9), (-.75, 1.5), (-.95, .5), (.3, 1.4), (3.0, 1.2), (-2.2, .4))]
    [k.ball((cos(a) * 1.25, sin(a) * 1.25, .03), (.3, .2, .09), 'Moss', 11, .4, .2) for a in (-2.2, -.6, 1.0)]; [gauge(k, (x, -1.18 * math.sqrt(1 - (x / 1.22) ** 2) - .05, .235), .075) for x in (-.2, 0, .2)]
@piece('computer', 16000, .6)
def sb_comp_cipher(k):
    """a small machine that turns words into other words"""
    R = k.r; k.block((0, 0, .72), (.95, .7, .05), 'Wood', bev=.015, chip=1, grain=.005, g=.3); [k.tube([(x * .4, y * .28, .7), (x * .43, y * .31, 0)], .025, 'Rust', 7) for x in (-1, 1) for y in (-1, 1)]; [k.tube([(-.42, y * .3, .2), (.42, y * .3, .2)], .014, 'Rust', 5) for y in (-1, 1)]
    with k.at((-.06, 0, .745)):
        k.block((0, .02, .08), (.58, .5, .16), 'Wood', bev=.012, chip=0, grain=.004, g=.15); k.box((0, .02, .163), (.53, .45, .012), 'Coal', g=.6); [k.box((x * .285, y * .24 + .02, .08), (.03, .03, .17), 'Copper') for x in (-1, 1) for y in (-1, 1)]
        keys(k, (0, -.17, .19), .46, 3, 9, .05, 6)
        for j in range(3): [(k.lathe([(.018, 0), (.018, .006), (.014, .008)], ((i - 4 + .25 * (j % 2)) * .051, .01 + j * .042, .169), 'Copper', 8, .4), k.lathe([(.014, .006), (.001, .009)], ((i - 4 + .25 * (j % 2)) * .051, .01 + j * .042, .169), 'GlowTube' if (i * 5 + j * 7) % 13 in (0, 4) else 'Bone', 8, .8)) for i in range(9)]
        for i, x in enumerate(np.linspace(-.15, .15, 5)):     # rotors
            k.lathe([(.03, -.028), (.07, -.026), (.07, -.004), (.082, -.002), (.082, .016), (.07, .018), (.07, .026), (.03, .028)], (x, .185, .2), ('Steel', 'Copper')[i % 2], 26, .5, rot=ALONG); [k.box((x + .007, .185 + cos(a) * .083, .2 + sin(a) * .083), (.016, .01, .01), 'Coal', turn=eul((math.degrees(a), 0, 0))) for a in np.arange(13) * T / 13 + i * .3]
        k.tube([(-.24, .185, .2), (.25, .185, .2)], .016, 'Steel', 8); [k.box((x, .185, .2), (.02, .06, .09), 'Copper') for x in (-.21, .21)]; k.lathe([(.035, 0), (.035, .03), (.001, .035)], (.25, .185, .2), 'EnamelRed', 12, rot=ALONG)
        with k.at((0, .27, .165), (-22, 0, 0)): k.block((0, .015, .24), (.58, .03, .48), 'Wood', bev=.01, chip=0, grain=.003, g=.2); k.box((0, -.003, .24), (.46, .01, .34), 'Paper', g=.4); [k.box((-.02 + R.uniform(-.02, .02), -.009, .12 + .035 * i), (.36 * R.uniform(.6, 1), .003, .006), 'Coal') for i in range(8)]
        k.ring((.35, -.02, .035), .04, .02, 'Paper', 18, 5, .6); strip_(k, [(.29, -.02, .1), (.36, -.05, .09), (.42, -.16, .03), (.44, -.32, .015), (.47, -.4, -.1), (.42, -.44, -.35), (.5, -.46, -.55), (.4, -.52, -.735), (.15, -.55, -.735)], .022, 'Paper', 44, (.3, -.5, 1))
        [k.tube(spline([(-.2 + i * .035, -.24, .06), (-.2 + i * .03, -.3, .03), (.0 + i * .04, -.3, .02), (.02 + i * .04, -.24, .06)], 9), .006, WIRE[i + 2], 4) for i in range(5)]
    vine(k, [(-.46, .3, .76), (-.45, .05, .77), (-.48, -.25, .74), (-.46, -.36, .5), (-.45, -.33, .2)], .01, 20, size=(.05, .1)); lampcage(k, (.38, .24, .74), (0, 0, 1), .45, 'GlassGold'); [k.ball((x, y, .02), (.16, .12, .05), 'Moss', 10, .4, .2) for x, y in ((-.44, -.3), (.42, .32))]
def card(k, at, rot, g=None):
    with k.at(at, rot): k.box((0, 0, 0), (.187, .083, .0022), 'Paper', g=k.r.uniform(.3, .9) if g is None else g); [k.box((-.08 + .016 * k.r.randrange(11), -.03 + .012 * k.r.randrange(6), 0), (.005, .009, .0032), 'Void') for _ in range(5)]
@piece('computer', 25000, .9)
def sb_comp_cards(k):
    """the card reader, its boxes, and what fell out"""
    R = k.r
    with k.at((-.5, .35, 0)):
        k.block((0, 0, .5), (1.2, .66, .86), 'Hull', bev=.04, chip=0, cell=.2, g=.25); face(k, -.54, .54, .14, .82, -.335, 'SubWall'); [k.box((x * .5, y * .25, .04), (.1, .1, .08), 'Rust') for x in (-1, 1) for y in (-1, 1)]; k.block((-.32, .02, 1.02), (.42, .5, .22), 'SubDeck', bev=.03, chip=0, g=.3); [k.box((-.32 + q * .115, -.02, 1.24), (.014, .3, .24), 'Copper') for q in (-1, 1)]
        [k.box((-.32, -.1 + .0042 * i, 1.23), (.19 + .004 * (i % 3), .003, .085 * 2), 'Paper', (-12, 0, R.uniform(-1, 1)), g=.3 + .5 * (i % 4) / 3) for i in range(36)]; [k.lathe([(.05, -.15), (.05, .15)], (.0 + .17 * i, .0, .97), 'Steel', 16, .5, rot=FR) for i in range(3)]
        for i in range(4): x = -.02 + .15 * i; k.box((x, -.12, 1.03), (.012, .34, .2), 'Copper', (0, 14, 0)); [k.box((x + .05 + .004 * j, -.12, 1.02), (.003, .187, .083 * 1.6), 'Paper', (0, 14, 0), g=R.random()) for j in range(R.randrange(2, 9))]
        [gauge(k, (x, -.35, .66), .085) for x in (-.4, -.18)]; lamps(k, np.linspace(.02, .46, 7), -.345, (.62, .7), r=.017); turnwheel(k, (.3, -.34, .36), .15, (0, -1, 0), 'EnamelRed', 5, .08); [k.box((-.3, -.345, z), (.4, .02, .018), 'Void') for z in (.24, .3, .36, .42)]; [valve(k, (.2 + .11 * i, .22, .93), .2, .042, i != 2) for i in range(4)]
    for i, (x, y, r, s) in enumerate(((.55, .35, 12, 1), (.6, .33, -6, 1), (1.02, .1, 38, 1))):
        z = .17 * (i == 1)
        with k.at((x, y, z), (0, 0, r)): [k.box((0, q * .125, .08), (.44, .012, .16), 'Wood', g=.3) for q in (-1, 1)]; [k.box((q * .215, 0, .08), (.012, .25, .16), 'Wood', g=.4) for q in (-1, 1)]; k.box((0, 0, .008), (.43, .24, .014), 'Wood'); k.box((0, -.133, .09), (.07, .006, .035), 'Copper'); [k.box((-.19 + .0062 * j, 0, .085 + .012 * R.random()), (.0035, .2, .14), 'Paper', (0, R.uniform(4, 12), 0), g=R.random()) for j in range(58) if i != 2 or j < 30]
    for i in range(92): a = R.gauss(0, 1); card(k, (np.clip(.62 + a * .42, -1.0, 1.4), np.clip(-.42 + R.gauss(0, .22), -1.0, .02), .006 + .0035 * (i % 8)), (R.uniform(-3, 3), R.uniform(-3, 3), R.uniform(0, 360)))
    strip_(k, [(-.85, -.02, .55), (-.86, -.15, .5), (-.9, -.25, .1), (-1.0, -.45, .012), (-1.25, -.7, .014), (-1.05, -1.0, .012), (-.6, -.85, .03), (-.55, -.55, .1), (-.75, -.6, .13), (-.7, -.85, .06), (-.3, -1.05, .012), (.15, -.85, .016), (.5, -1.1, .03), (.95, -.95, .012), (1.35, -1.15, .02)], .07, 'Paper', 110, (0, -.12, 1))
    k.ring((-1.12, -.2, .035), .11, .034, 'Paper', 26, 6, .5); k.lathe([(.05, 0), (.05, .07), (.03, .07)], (-1.12, -.2, 0), 'Copper', 12); vine(k, [(-1.05, .4, .9), (-1.13, .1, .85), (-1.12, .0, .5), (-1.15, -.02, .1)], .013, 18, size=(.06, .13)); [k.ball((x, y, .01), (.24, .14, .05), 'Moss', 11, .4, .2) for x, y in ((-1.0, .02), (.1, .0), (1.2, .4))]
@piece('computer', 14000, .5)
def sb_comp_cables(k):
    """cables across the floor, 4 m along X, never higher than .1"""
    R = k.r; x = np.linspace(-2, 2, 34)
    for i in range(15):
        o = R.uniform(0, 99); r = (.034, .024, .018, .028, .014)[i % 5]; y = -.3 + .6 * i / 14 + .20 * np.sin(x * 1.1 + 1.0) * (1 - (x / 2) ** 4) + (.11 * nz(np.stack([x * 1.3 + o, x * 0, x * 0], 1), 3)) * (1 - (x / 2) ** 4); z = r + .032 * np.clip(nz(np.stack([x * 1.9 + o, x * 0 + 5, x * 0], 1), 4), 0, 1); k.tube(np.stack([x, y, z], 1), r, WIRE[(i * 3) % 8] if i % 5 > 1 else 'Coal', 6, .3 + .5 * R.random())
    for a in (-1.35, .1, 1.45): c = .20 * sin(a * 1.1 + 1) * (1 - (a / 2) ** 4); k.box((a, c, .078), (.09, .84, .012), 'Rust', (0, 0, R.uniform(-6, 6)), g=.4); [k.box((a, c + q * .43, .04), (.1, .03, .08), 'Rust', g=.4) for q in (-1, 1)]; k.rivets([(a, c + q * .38, .084) for q in (-1, 1)], .016, 'Steel', (0, 0, 1), 6)
    for i in range(7): a = R.uniform(-1.5, 1.5); s = R.choice((-1, 1)); m = R.choice(WIRE[2:]); e = A(a + R.uniform(-.3, .3), s * R.uniform(.5, .75), .012); cord(k, [(a - .4, 0, .03), (a, s * .35, .02), e], .011, m, 12); [k.tube([e, e + (R.uniform(-.05, .05), s * .05, .012 + .01 * j)], .003, 'Copper', 3) for j in range(3)]
    [k.ball((a, b, 0), (.28, .15, .04), 'Moss', 12, .4, .2) for a, b in ((-1.7, .3), (.6, -.38), (1.2, .5))]; [k.add(np.array([(0, 0, .0), (.03, .04, .012), (0, .10, .004), (-.03, .04, .012)]) @ eul((0, 0, R.uniform(0, 360))).T + A(R.uniform(-1.8, 1.8), R.choice((-1, 1)) * R.uniform(.3, .6), .012), [(0, 1, 2, 3)], 'Ivy', None, 0, False) for _ in range(46)]

if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(GAME, 'Assets', 'Game', 'Models', 'Submarine'), os.path.join(GAME, 'Temp', 'submarine'), dict(outside=(90, 2), inside=(60, 2), growth=(20, 1), below=(60, 2), computer=(24, 1)))
