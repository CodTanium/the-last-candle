"""Things for the houses of Candlepeak and things that lie on the ground as loot (Blender 5.3, no window). Kit, colours and file format come from fortress.py.
Metres, real size, pivot on the floor in the middle, front = -Y. Pieces for a wall have their back at y = 0, their lowest point at z = 0: hang them as high as you like.
  blender -b -P tools/blender/homeware.py -- [names | group names] [--draft] [--pic]        blender -b -P tools/blender/homeware.py -- --sheet [group names] [--draft]
Out: src/game/Assets/Game/Models/Home/<name>.fbx, pictures in src/game/Temp/home. All shapes are made here by code: own work, free to share."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, A, T, pi, cos, sin, rad, nz, fbm, voro, ss, unit, spline, eul, look, strip, candle, flame, goblet, helmet, breastplate, sword, shield, rope, vase, fire, chest, bump2, rubble, JEWEL
MAKE = {}; GROUPS = {}; DYE = ('ClothA', 'ClothB', 'ClothC', 'ClothD')
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
# ---------------------------------------------------------------- small helpers
def woven(k, P, pick, b=0.0):
    """a cloth in many colours: pick = name per square of the net P"""
    nu, nv = P.shape[:2]; q = strip(nu, nv); names = np.asarray(pick).ravel(); v = P.reshape(-1, 3); g = np.clip(.5 + .4 * nz(v * (40, 40, 40), 3), 0, 1)
    for n in dict.fromkeys(names): f = q[names == n]; ix, inv = np.unique(f, return_inverse=True); k.add(v[ix], inv.reshape(f.shape), str(n), g[ix], b)
def fringe(k, pts, out, L=.07, m='Linen'):
    for p, o in zip(pts, out): p = np.asarray(p, float); o = unit(np.asarray(o, float)); sd = unit(np.cross(o, (0, 0, 1))) * .005; e = p + o * L * k.r.uniform(.7, 1.15) + (sd * k.r.uniform(-2, 2)); e[2] = .004; k.add([p - sd, p + sd, e + sd * .7, e - sd * .7], [(0, 1, 2, 3)], m)
def leaf(k, at, yaw, L, w, up=.9, droop=1.1, m='Leaf', g=None, n=6):
    at = np.asarray(at, float); d = A(cos(yaw), sin(yaw), 0); s = A(-sin(yaw), cos(yaw), 0); t = np.linspace(0, 1, n); mid = at + np.outer(t * L * .9, d) + np.outer(up * L * t - droop * L * t * t, A(0, 0, 1)); wd = w * np.sin(pi * np.clip(t * .88 + .08, 0, 1)) ** .9; wd[-1] = .001; P = np.stack([mid - np.outer(wd, s) + np.outer(wd * .35, A(0, 0, 1)), mid, mid + np.outer(wd, s) + np.outer(wd * .35, A(0, 0, 1))], 1); k.net(P, m, g=k.r.uniform(.15, .9) if g is None else g, b=np.repeat(t[:, None], 3, 1) * .8, flip=True)
def pot(k, at, r, h, m='Clay', soil=True):
    with k.at(at): k.lathe([(.62 * r, 0), (.66 * r, .01), (.9 * r, h * .78), (1.04 * r, h * .8), (1.06 * r, h * .97), (1.0 * r, h), (.9 * r, h), (.86 * r, h * .86), (.01, h * .84)], m=m, n=22, g=.6, wob=lambda a, z: 1 + .012 * nz(np.stack([np.cos(a) * 2, np.sin(a) * 2, z * 9], -1), 4)); k.ring((0, 0, h * .55), r * .83, r * .035, m, 22, 5, .8); soil and k.ball((0, 0, h * .8), (r * .88, r * .88, h * .09), 'Bark', 12, .1)
def jar(k, at, r, h, m='Clay', lid='ClothA'):
    with k.at(at): k.lathe([(r * .8, 0), (r * .86, h * .03), (r, h * .3), (r, h * .62), (r * .74, h * .8), (r * .72, h * .9), (r * .78, h * .92)], m=m, n=16); k.lathe([(r * 1.02, h * .84), (r * .78, h * .92), (r * .8, h * .97), (r * .6, h * 1.02), (.001, h * 1.04)], m=lid, n=20, wob=lambda a, z: 1 + .09 * np.cos(a * 10) * (z < h * .9)); k.ring((0, 0, h * .9), r * .8, r * .05, 'Linen', 16, 5)
def book(k, at, w, h, t, m='Leather', rot=(0, 0, 0)):
    """stands on its foot, its back looks to -Y; w deep, h high, t thick"""
    with k.at(at, rot):
        g = k.r.random(); [k.box((x * (t / 2 - .003), w / 2, h / 2), (.007, w, h), m, g=g) for x in (-1, 1)]; a = np.linspace(pi, T, 6); c = np.stack([np.cos(a) * t / 2, np.sin(a) * t * .28 + .003, a * 0], 1); k.net(np.stack([c, c + (0, 0, h)], 1), m, g=g); k.box((0, w / 2 - .002, h / 2), (t - .013, w - .012, h - .014), 'Paper'); [k.tube(c * 1.04 + (0, 0, h * z), .0035, 'Gold' if t > .03 else m, 4, .7) for z in (.18, .8)]
def plate(k, at, r, m='Clay', rot=(0, 0, 0)): k.lathe([(r * .55, 0), (r * .6, .004), (r, r * .16), (r * .985, r * .19), (r * .6, r * .06), (.001, r * .05)], at, m, 24, rot=rot)
def bowl(k, at, r, m='Wood', rot=(0, 0, 0)): k.lathe([(r * .4, 0), (r * .42, .01), (r * .78, r * .28), (r, r * .62), (r * .95, r * .64), (r * .7, r * .3), (.001, r * .14)], at, m, 24, rot=rot, wob=lambda a, z: 1 + .01 * np.sin(a * 3))
def mug(k, at, r=.042, h=.1, m='Clay', yaw=0.0):
    with k.at(at, (0, 0, yaw)): k.lathe([(r * .9, 0), (r, .005), (r * .93, h * .5), (r, h), (r * .88, h), (r * .82, h * .4), (.001, h * .35)], m=m, n=16); k.tube(spline([(r * .9, 0, h * .8), (r * 1.7, 0, h * .75), (r * 1.65, 0, h * .35), (r * .88, 0, h * .22)], 9), .007, m, 6)
def apple(k, at, r=.04, m='Apple'): k.ball(at, r, m, 12, k.r.random(), rot=(k.r.uniform(-30, 30), k.r.uniform(-30, 30), 0), dent=lambda u: 1 - .22 * np.exp(-((u[..., 2] - 1) / .13) ** 2) - .1 * np.exp(-((u[..., 2] + 1) / .1) ** 2) + .03 * np.cos(np.arctan2(u[..., 1], u[..., 0]) * 5) * (u[..., 2] < 0)); at = np.asarray(at, float); k.tube([at + (0, 0, r * .75), at + (r * .15, 0, r * 1.25)], r * .06, 'Bark', 5)
def loaf(k, at, L, r, yaw=0.0, cuts=4):
    with k.at(at, (0, 0, yaw)):
        t = np.linspace(-1, 1, 26); a = np.arange(18) * T / 18; P = np.stack([np.stack([t * L / 2, np.cos(q) * r * (1 - np.abs(t) ** 3.2) ** .5 * 1.05, r * .62 + np.sin(q) * r * .72 * (1 - np.abs(t) ** 3.2) ** .5], 1) for q in a], 1); up = np.clip(np.sin(a), 0, 1)[None, :] ** 2; cut = sum(np.exp(-((t[:, None] - (i / (cuts - 1) * 1.3 - .65) - np.cos(a)[None, :] * .16) / .045) ** 2) for i in range(cuts)) * up; P[..., 2] -= cut * r * .16; k.net(P, 'Bread', False, True, g=np.clip(.25 + cut * .8 + .15 * nz(P * 60, 3), 0, 1))
def cushion(k, c, w, d, h, m, rot=(0, 0, 0), piping='Gold'):
    with k.at(c, rot):
        u, v = np.meshgrid(np.linspace(-1, 1, 17), np.linspace(-1, 1, 17), indexing='ij'); b = (np.clip(1 - u ** 4, 0, 1) * np.clip(1 - v ** 4, 0, 1)) ** .45; e = 1 - .07 * (1 - np.abs(v) ** 2) * np.abs(u); f = 1 - .07 * (1 - np.abs(u) ** 2) * np.abs(v); [k.net(np.stack([u * w / 2 * e, v * d / 2 * f, q * h / 2 * b + .004 * nz(np.stack([u * 4, v * 4, u * 0 + q], -1), 2) * b], -1), m, g=.4 + .2 * b, flip=q < 0) for q in (-1, 1)]
        t = np.linspace(-1, 1, 14)[:-1]; r = [(x * w / 2 * (1 - .07 * (1 - y * y) * abs(x)), y * d / 2 * (1 - .07 * (1 - x * x) * abs(y)), 0) for x, y in [(q, -1) for q in t] + [(1, q) for q in t] + [(-q, 1) for q in t] + [(-1, -q) for q in t]]; k.tube(r, .007, piping, 6, closed=True); [k.ball((x * w / 2, y * d / 2, 0), .018, piping, 8) for x in (-1, 1) for y in (-1, 1)]
def turned(k, a, b, r, m='Wood', n=12):
    """a turned leg"""
    a = np.asarray(a, float); b = np.asarray(b, float); t = np.array([0, .04, .08, .1, .13, .16, .3, .5, .68, .72, .76, .8, .84, .96, 1]); w = np.array([.7, .95, .8, .55, .95, .6, .72, .95, .7, .5, .95, .5, 1, 1, .95]); k.tube(a + np.outer(t, b - a), r * w, m, n)
def draped(k, x0, x1, y0, y1, z, m, hang=.12, seed=1):
    """a cloth on a table that hangs over front and back"""
    L = y1 - y0 + 2 * hang; v = np.linspace(0, L, 40); u = np.linspace(x0, x1, 14); y = np.where(v < hang, y0 - .012, np.where(v > L - hang, y1 + .012, y0 + v - hang)); h = np.where(v < hang, z - hang + v, np.where(v > L - hang, z - v + L - hang, z)); U, Y = np.meshgrid(u, y, indexing='ij'); H = np.broadcast_to(h, U.shape); n = nz(np.stack([U * 9, Y * 9, U * 0 + seed], -1), 3); P = np.stack([U, Y + np.where(H < z, .012 * np.sin(U * 40) * (z - H) / hang * np.sign(Y - (y0 + y1) / 2), 0), H + .004 + .003 * n], -1); i, j = np.meshgrid(np.arange(13), np.arange(39), indexing='ij'); woven(k, P, np.where((np.abs(i - 6) == 5) | (np.abs(np.abs(j - 19) - 16) < 1), 'Linen', m))
# ---------------------------------------------------------------- floor and wall
@piece('rooms')
def rug_round(k):
    """2.3 m: rings of colour, a candle flame star in the middle"""
    n, m = 96, 34; a, t = np.meshgrid(np.arange(n + 1) * T / n, np.linspace(0, 1, m), indexing='ij'); r = 1.12 * t * (1 + .012 * nz(np.stack([np.cos(a) * 3, np.sin(a) * 3, a * 0], -1), 2)); z = .012 + .003 * np.cos(t * (m - 1) * pi) + .006 * nz(np.stack([np.cos(a) * r * 2.4, np.sin(a) * r * 2.4, r * 0], -1), 5) + .001 * np.cos(a * n / 2); z = np.where(t > .985, .001, z); P = np.stack([np.cos(a) * r, np.sin(a) * r, z], -1); i, j = np.meshgrid(np.arange(n), np.arange(m - 1), indexing='ij'); w = (i % 12) / 12; tri = np.abs(w - .5) * 2; pick = np.full(i.shape, 'ClothA', object); pick[j < 11] = 'ClothD'; pick[(j < 11) & (j > 2 + 8 * (1 - tri))] = 'ClothC'; pick[(j == 11) | (j == 12) | (j == 22) | (j == 23)] = 'Linen'; pick[(j > 23) & (j < 30)] = 'ClothB'; pick[(j > 23) & (j < 30) & (np.abs(j - 26.5) < 3.4 * (1 - np.abs((i % 6) / 6 - .42) * 2.2))] = 'ClothD'; pick[j >= 31] = 'Linen'; pick[(j > 13) & (j < 21) & ((i + j) % 8 < 2)] = 'ClothD'; woven(k, P[:, ::-1], pick[:, ::-1]); b = np.arange(150) * T / 150; fringe(k, [(cos(q) * 1.11, sin(q) * 1.11, .01) for q in b], [(cos(q), sin(q), 0) for q in b], .08)
@piece('rooms')
def rug_long(k):
    """3 x 0.95 m runner with diamonds"""
    nu, nv = 118, 36; x, y = np.meshgrid(np.linspace(-1.5, 1.5, nu), np.linspace(-.475, .475, nv), indexing='ij'); z = .012 + .0025 * np.cos(np.arange(nv) * pi)[None, :] + .012 * np.clip(nz(np.stack([x * 1.6, y * 1.2, x * 0], -1), 6), 0, 1) + .0015 * np.cos(np.arange(nu) * pi)[:, None]; z[:, [0, -1]] = .001; y = y + .012 * nz(np.stack([x * 2, x * 0, x * 0], -1), 3); i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1), indexing='ij'); c = np.abs(j - 17); d = np.abs((i + 4) % 25 - 12) + c; p = np.full(i.shape, 'ClothA', object); p[d < 13] = 'ClothC'; p[d < 10] = 'ClothD'; p[d < 7] = 'ClothA'; p[d < 3] = 'Linen'; p[(d >= 13) & (d < 15)] = 'Linen'; p[c > 12] = 'ClothB'; p[(c > 13) & (c < 16) & ((i // 2) % 3 == 0)] = 'ClothD'; p[c == 12] = 'Linen'; e = np.minimum(i, nu - 2 - i); p[(e > 1) & (e < 4)] = 'Linen'; p[e < 2] = 'ClothB'; woven(k, np.stack([x, y, z], -1), p)
    for q in (-1, 1): Y = np.linspace(-.46, .46, 56); fringe(k, [(q * 1.495, v, .01) for v in Y], [(q, 0, 0)] * 56, .1)
def shelf_things(k, x0, x1, y, z, depth, seed, kinds='bbbjbpbbj'):
    """fills one board from left to right; y = front edge"""
    x = x0; R = k.r
    for c in kinds * 3:
        if c == 'b':
            for _ in range(R.randrange(2, 5)):
                t = R.uniform(.022, .05); h = R.uniform(.17, .25)
                if x + t > x1: return
                lean = R.uniform(-7, 0) if R.random() < .25 else 0; book(k, (x + t / 2, y + R.uniform(.01, .04), z), min(depth - .05, .16), h, t, R.choice(('Leather', 'ClothA', 'ClothB', 'ClothC', 'ClothD', 'Leather')), (0, lean, 0)); x += t + .003 + (-lean) * .002
        elif c == 'j':
            r = R.uniform(.04, .058)
            if x + 2 * r > x1: return
            jar(k, (x + r + .01, y + depth / 2, z), r, R.uniform(.12, .19), R.choice(('Clay', 'Linen', 'ClothC', 'Clay')), R.choice(DYE)); x += 2 * r + .025
        else:
            r = .06
            if x + 2 * r > x1: return
            pot(k, (x + r + .02, y + depth / 2, z), r, .1); [leaf(k, (x + r + .02, y + depth / 2, z + .085), i * 2.4, R.uniform(.12, .22), .022, 1.1, 1.3 + .6 * (i % 3), n=5) for i in range(14)]; x += 2 * r + .04
@piece('rooms')
def wall_shelf_full(k):
    """1.3 m wide, back at y = 0"""
    k.low = -3; d = .24
    for z in (.22, .62): k.plank((-.65, -d / 2, z), (.65, -d / 2, z), d, .035, chip=2)
    for x in (-.5, .5):
        k.plank((x, -.02, 0), (x, -.02, 1.0), .07, .035, up=(0, -1, 0))
        for z in (.2, .6): k.tube(spline([(x, -.03, z - .17), (x, -.1, z - .13), (x, -.17, z - .06), (x, -.2, z - .005)], 9), .016, 'Iron', 7, .5); k.ring((x, -.075, z - .055), .035, .007, 'Iron', 14, 6, .6, look((1, 0, 0))); k.rivets([(x, -.04, z - .15), (x, -.04, z - .04)], .01)
    shelf_things(k, -.63, .63, -d, .238, d, 1, 'bjbbpbj'); shelf_things(k, -.63, .63, -d, .638, d, 2, 'pbbjbjb')
    for i in range(5): x = -.4 + .2 * i; k.tube(spline([(x, -.2, .2), (x, -.2, .165), (x + .018, -.2, .15), (x + .02, -.2, .17)], 8), .004, 'Iron', 5); (mug(k, (x + .01, -.2, .07), .033, .075, ('Clay', 'Copper')[i % 2], 90) if i % 2 == 0 else k.tube([(x + .018, -.2, .155), (x + .018, -.2, .09), (x + .018, -.2, .0)], [.012, .03, .006], 'Leaf', 7))
@piece('rooms')
def hanging_herbs(k):
    """a pole with bunches, 1.5 m wide; the pole hangs at z = 0.95 on two ropes"""
    k.low = -3; k.tube([(-.75, -.12, .93), (-.3, -.12, .95), (.2, -.12, .945), (.75, -.12, .96)], .019, 'Bark', 9, .5); [(rope(k, [(x, -.12, .96), (x * .98, -.06, 1.16)], .009), k.ring((x, -.12, .95), .025, .007, 'Linen', 12, 5, .5, look((1, 0, 0))), k.block((x * .98, -.04, 1.17), (.05, .08, .05), 'Iron', bev=.008, cell=.04, rough=.001)) for x in (-.6, .6)]; R = k.r
    for i in range(8):
        x = -.63 + .18 * i; c = A(x, -.12, .93); L = R.uniform(.35, .6); kind = i % 4; k.ring(c - (0, 0, .07), .018, .008, 'Linen', 10, 5); k.tube([c + (0, 0, .02), c - (0, 0, .07)], .005, 'Linen', 5)
        if kind == 3:   # garlic and onions on a plait
            for j in range(9): a = j * 2.2; p = c + (cos(a) * .035, sin(a) * .035, -.09 - .045 * j); k.ball(p, .032, 'Linen' if i < 4 else 'Copper', 10, dent=lambda u: 1 + .35 * np.exp(-((u[..., 2] - 1) / .1) ** 2) + .03 * np.cos(np.arctan2(u[..., 1], u[..., 0]) * 7))
            continue
        for j in range(16):
            a = j * 2.4; q = .02 + .055 * math.sqrt(j / 16); e = c + (cos(a) * q * 1.6, sin(a) * q * 1.6, -L * R.uniform(.75, 1.05)); s = c + (cos(a) * .008, sin(a) * .008, -.03); k.tube([s, (s + e) / 2 + (cos(a) * .01, sin(a) * .01, 0), e], [.004, .003, .002], 'Bark' if kind else 'Leaf', 3, .6)
            for t in np.linspace(.4, 1, 4): p = s + (e - s) * t; b = R.uniform(0, T); leaf(k, p, b, .05, .012 + .005 * kind, .2, .8, 'Leaf', n=4) if kind != 1 else k.ball(p, (.009, .009, .016), 'ClothB', 6)
def layer(k, w, h, top, m, d, g=None, n=56):
    """one layer of paint: everything below the line top(x)"""
    x = np.linspace(-w / 2, w / 2, n); z = np.clip(top(x), .002, h); P = np.stack([np.stack([x, x * 0 - .03 - d, .085 + z * f], 1) for f in (0, .85, 1)] + [np.stack([x, x * 0 - .028, .085 + z], 1)], 1); k.net(P, m, g=.5 if g is None else g)
def dab(k, x, z, r, m, d, g=.6, n=18, rz=None): k.net(np.array([[(x + cos(a) * r * f, -.03 - d - (.002 if f < 1 else 0), .085 + z + sin(a) * (rz or r) * f) for f in (.001, .9, 1)] for a in np.arange(n) * T / n]), m, True, g=g, flip=False)
def stroke(k, pts, r, m, d, g=.6): p = np.asarray(pts, float); k.tube(np.stack([p[:, 0], p[:, 0] * 0 - .03 - d, .085 + p[:, 1]], 1), r, m, 6, g, flat=.25, up=(0, 1, 0))
def ridge(seed, lo, hi, f, sharp=1.0): return lambda x: lo + (hi - lo) * (.5 + .5 * (sharp * (1 - 2 * np.abs(nz(np.stack([x * f, x * 0 + seed, x * 0], -1), 2))) + (1 - sharp) * nz(np.stack([x * f, x * 0 + seed, x * 0], -1), 3))) + .015 * nz(np.stack([x * f * 4, x * 0 + seed, x * 0], -1), 4)
@piece('rooms')
def painting_a(k):
    """the great candle over the valley at dusk; 1.1 x 0.8 m"""
    k.low = -3; w, h = painting(k, 1.1, .8); layer(k, w, h, lambda x: x * 0 + h, 'ClothC', 0, .3); layer(k, w, h, lambda x: .5 + .03 * np.sin(x * 6), 'ClothB', .002, .6); layer(k, w, h, lambda x: .42 + .02 * np.sin(x * 7 + 2), 'ClothA', .004, .8); dab(k, .2, .37, .1, 'ClothD', .006, .9, 26); dab(k, .2, .37, .075, 'Cheese', .008, .9, 24)
    [stroke(k, [(x + t * L, z + .008 * sin(t * 7 + i)) for t in np.linspace(-.5, .5, 9)], np.array([.001, .008, .012, .014, .015, .013, .012, .007, .001]), 'Linen', .009, .7) for i, (x, z, L) in enumerate(((.3, .55, .3), (-.33, .52, .26), (.05, .59, .22), (.33, .44, .24)))]
    layer(k, w, h, ridge(3, .24, .46, 3.2), 'ClothB', .008, .1); layer(k, w, h, ridge(8, .16, .34, 4.1), 'ClothC', .011, .2); layer(k, w, h, lambda x: .15 + .05 * np.sin(x * 5 + 1.6), 'Leaf', .015, .15); layer(k, w, h, lambda x: .085 + .035 * np.sin(x * 6 + 3.4), 'Leaf', .021, .6)
    stroke(k, [(-.22, .14), (-.222, .3), (-.22, .5)], [.05, .044, .042], 'Linen', .02, .9); [stroke(k, [(-.22 + a, .5), (-.22 + a * 1.05, b)], [.007, .009], 'Linen', .03, .6) for a, b in ((-.03, .38), (.012, .43), (.034, .33))]; stroke(k, [(-.22, .5), (-.225, .54), (-.212, .58), (-.22, .625)], [.012, .024, .016, .001], 'ClothD', .024, .95)
    for x, z, s in ((-.08, .13, 1), (-.02, .115, .8), (-.36, .12, 1.1), (.09, .1, 1.1), (.3, .12, .9)): X = np.array([(-.03, 0), (.03, 0), (.03, .035), (0, .065), (-.03, .035)]) * s + (x, z); k.add([(a, -.055, .085 + b) for a, b in X], [(0, 1, 2, 4)], 'Linen', .5, smooth=False); k.add([(a, -.057, .085 + b) for a, b in np.array([(-.038, .033), (.038, .033), (0, .07)]) * s + (x, z)], [(0, 1, 2)], 'ClothA', .4); dab(k, x, z + .018 * s, .006 * s, 'Glass', .028, .8, 8)
    [stroke(k, [(x, z), (x, z + .05 * s), (x, z + .1 * s)], [.02 * s, .014 * s, .001], 'Leaf', .024, g) for x, z, s, g in ((-.42, .1, 1.1, .1), (.2, .07, 1.2, .2), (.24, .06, .9, .5), (.42, .05, 1.4, .1), (-.14, .06, .8, .4), (.38, .08, 1, .3))]
@piece('rooms')
def painting_b(k):
    """the old dragon asleep on his hill of gold; 0.8 x 1.0 m"""
    k.low = -3; w, h = painting(k, .8, 1.0); layer(k, w, h, lambda x: x * 0 + h, 'ClothB', 0, .2); dab(k, .17, .69, .1, 'Linen', .004, .95, 28); dab(k, .125, .715, .088, 'ClothB', .007, .2, 28); [dab(k, k.r.uniform(-.29, .29), k.r.uniform(.5, .8), .004, 'Linen', .003, 1, 6) for _ in range(26)]; layer(k, w, h, ridge(5, .34, .62, 4.2), 'ClothC', .008, .15); layer(k, w, h, lambda x: .34 * np.exp(-(x / .27) ** 2) + .015 * np.sin(x * 30), 'ClothD', .012, .4)
    for i in range(90): x = k.r.uniform(-.3, .3); z = .33 * math.exp(-(x / .27) ** 2) * k.r.uniform(.05, .97); dab(k, x, z, .011, 'Gold', .014, k.r.random(), 7, .007)
    root = A(.04, .43); tips = [A(.27, .66), A(.31, .5), A(.24, .37)]; el = A(.1, .63); [k.add([(p[0], -.05 - .001 * i, .085 + p[1]) for p in (root, el, a, (a + b) / 2 + (-.03, -.0), b)], [(0, 4, 3, 2, 1)], 'Leather', .4 + .25 * i, smooth=False) for i, (a, b) in enumerate(zip(tips[:-1], tips[1:]))]; [stroke(k, [root, el] if i == 0 else [el, (el + t) / 2 + (.02, .02), t], .008, 'ClothA', .023, .3) for i, t in enumerate([el] + tips)]
    t = np.linspace(0, 1, 26); body = spline([(.3, .1), (.27, .24), (.14, .36), (-.03, .4), (-.14, .33), (-.2, .24), (-.25, .2)], 26); stroke(k, body, np.interp(t, [0, .5, .75, 1], [.004, .075, .05, .036]), 'ClothA', .016, .5); stroke(k, [(-.23, .215), (-.29, .185), (-.325, .165)], [.045, .034, .02], 'ClothA', .024, .8); [stroke(k, spline([(-.2, .24), (-.14, .28 + d), (-.1, .34 + d)], 8), np.linspace(.013, .001, 8), 'Linen', .03, .8) for d in (0, .03)]; stroke(k, [(-.265, .217), (-.245, .21), (-.225, .217)], [.001, .005, .001], 'ClothD', .036, 1); [stroke(k, [body[i] + (0, .055), body[i] + (.018, .085)], [.012, .001], 'Leather', .02, .8) for i in range(8, 20, 2)]
    [stroke(k, [(-.335 - .02 * i, .19 + .05 * i), (-.32 - .01 * i, .215 + .05 * i), (-.335 - .0 * i, .24 + .05 * i)], [.001, .009, .001], 'Linen', .02, .5) for i in range(2)]
def painting(k, w, h):
    k.box((0, -.012, h / 2), (w - .08, .024, h - .08), 'Wood', g=.2)
    for i, (a, b) in enumerate((((-w / 2, 0), (w / 2, 0)), ((w / 2, 0), (w / 2, h)), ((w / 2, h), (-w / 2, h)), ((-w / 2, h), (-w / 2, 0)))):
        a, b = A(a[0], 0, a[1]), A(b[0], 0, b[1]); d = unit(b - a); n = A(-d[2], 0, d[0]); prof = [(0, 0), (0, .03), (.012, .045), (.03, .05), (.042, .04), (.055, .052), (.07, .042), (.088, .03)]; P = np.array([[a + n * o + d * o - A(0, f, 0), b + n * o - d * o - A(0, f, 0)] for o, f in prof]); Q = P[:, :1] + (P[:, 1:] - P[:, :1]) * np.linspace(0, 1, 9)[None, :, None]; k.net(Q, 'Gold', g=.45 + .06 * i); m = int(np.linalg.norm(b - a) / .034); [k.ball(a + d * (.05 + (np.linalg.norm(b - a) - .1) * (j + .5) / m) + n * .03 - A(0, .05, 0), (.012, .007, .012), 'Gold', 6, .9) for j in range(m)]; c = a + (n + d) * .042 - A(0, .05, 0); k.ball(c, (.045, .014, .045), 'Gold', 12, .6); [k.ball(c + A(cos(q), 0, sin(q)) * .034 - A(0, .008, 0), (.018, .009, .018), 'Gold', 7, .85) for q in np.arange(6) * T / 6]
    return w - .17, h - .17
@piece('rooms')
def curtain_window(k):
    """window with lead glass, curtains and a flower box; 1.7 wide, 1.75 high, back at y = 0"""
    k.low = -3; w, h, z0 = .92, 1.15, .32; k.box((0, -.01, z0 + h / 2), (w, .015, h), 'Glass', g=.35); [k.plank((x * (w / 2 + .035), -.05, z0 - .05), (x * (w / 2 + .035), -.05, z0 + h + .07), .09, .09, up=(0, -1, 0)) for x in (-1, 1)]; [k.plank((-w / 2 - .1, -.055, z), (w / 2 + .1, -.055, z), .09, .1, up=(0, -1, 0)) for z in (z0 - .045, z0 + h + .045)]; k.plank((0, -.04, z0), (0, -.04, z0 + h), .05, .05, up=(0, -1, 0)); k.plank((-w / 2, -.04, z0 + h * .62), (w / 2, -.04, z0 + h * .62), .045, .05, up=(0, -1, 0))
    for i in range(-7, 9):   # lead lines, crosswise
        for q in (-1, 1):
            t = np.linspace(-1, 1, 40); x = i * .13 + t * .8 * 1; z = z0 + h / 2 + q * t * .8 * 1.4; ok = (np.abs(x) < w / 2) & (z > z0) & (z < z0 + h)
            if ok.sum() > 1: p = np.stack([x[ok], x[ok] * 0 - .022, z[ok]], 1); k.tube([p[0], p[-1]], .0055, 'Iron', 4, .5)
    zr = z0 + h + .16; k.tube([(-.86, -.15, zr), (.86, -.15, zr)], .016, 'Copper', 10, .5); [k.ball((x * .88, -.15, zr), .034, 'Copper', 10, .7) for x in (-1, 1)]; [k.tube(spline([(x, -.0, zr - .05), (x, -.1, zr - .05), (x, -.15, zr - .02)], 6), .01, 'Iron', 6) for x in (-.8, .8)]
    for q in (-1, 1):
        def P(u, v): tie = np.exp(-((v - .62) / .16) ** 2); wd = .46 * (1 - .62 * tie) * (1 + .12 * v); x = q * (.84 - u * wd - .03 * tie); fold = np.sin(u * 7 * T + .6 * np.sin(v * 5)) * (.028 - .012 * tie + .012 * v); return np.stack([x, -.15 + fold - .02 * tie, zr - .012 - v * 1.5 + .01 * np.cos(u * 7 * T) * (v < .02)], -1)
        k.sheet(P, 58, 24, 'ClothA', g=lambda u, v: .5 + .4 * np.sin(u * 7 * T), flip=q > 0); [k.ring((q * (.82 - .066 * i), -.15, zr), .024, .005, 'Copper', 10, 5, .6, look((1, 0, 0))) for i in range(7)]; k.tube(spline([(q * .86, -.03, zr - .93), (q * .78, -.2, zr - .95), (q * .66, -.2, zr - .93), (q * .62, -.1, zr - .9)], 10), .014, 'Gold', 6, .6)
    k.plank((-.62, -.13, .26), (.62, -.13, .26), .25, .035); k.block((0, -.15, .335), (.86, .15, .13), 'Clay', bev=.012, cell=.08, rough=.002); k.box((0, -.15, .385), (.82, .12, .035), 'Bark', g=.1); R = k.r
    for i in range(34): x = R.uniform(-.38, .38); y = -.15 + R.uniform(-.045, .045); leaf(k, (x, y, .4), R.uniform(0, T), R.uniform(.07, .13), .014, 1.3, .9, n=4)
    for i in range(13): x = -.37 + .062 * i; y = -.16 + R.uniform(-.04, .03); z = .5 + R.uniform(-.03, .06); k.tube([(x, y, .4), (x, y, z)], .003, 'Leaf', 4); c = ('ClothA', 'ClothD', 'Linen')[i % 3]; [k.ball((x + cos(a) * .017, y - .006, z + sin(a) * .017), (.013, .006, .013), c, 6) for a in np.arange(5) * T / 5]; k.ball((x, y - .012, z), .008, 'Gold', 6)
# ---------------------------------------------------------------- furniture
@piece('furniture')
def cupboard_open(k):
    """1.2 x 0.5 x 2.0 m, doors wide open, full shelves"""
    k.reach = .16; W, D, H = 1.2, .46, 1.92; [k.plank((-W / 2 + .1 + .2 * i, D / 2 - .015, .1), (-W / 2 + .1 + .2 * i, D / 2 - .015, H - .06), .195, .025, up=(0, -1, 0), fine=.05) for i in range(6)]; [k.plank((x * (W / 2 - .015), y, .0), (x * (W / 2 - .015), y, H - .05), .222, .035, up=(x, 0, 0), fine=.05) for x in (-1, 1) for y in (-.115, .115)]
    [k.plank((-W / 2 + .03, 0, z), (W / 2 - .03, 0, z), D - .03, .03, fine=.06) for z in (.12, .5, .95, 1.38)]; k.plank((-W / 2 - .05, -.02, H - .03), (W / 2 + .05, -.02, H - .03), D + .1, .05, chip=2, fine=.06); k.plank((-W / 2 - .03, -.25, H - .09), (W / 2 + .03, -.25, H - .09), .08, .05, up=(0, -1, 0)); k.plank((-W / 2, -.225, .05), (W / 2, -.225, .05), .1, .035, up=(0, -1, 0))
    x = np.linspace(-.6, .6, 41); P = np.stack([np.stack([x, x * 0 + y, z], 1) for y, z in ((-.03, H * 1 + 0 * x), (-.03, H + .05 + .12 * np.exp(-(x / .2) ** 2) + .05 * np.exp(-((np.abs(x) - .52) / .06) ** 2)), (.0, H + .05 + .12 * np.exp(-(x / .2) ** 2) + .05 * np.exp(-((np.abs(x) - .52) / .06) ** 2)), (.0, H + 0 * x))], 1); k.net(P, 'Wood', g=.6); k.ring((0, -.04, H + .085), .045, .012, 'Gold', 18, 6, .7, look((0, 1, 0)))
    for q in (-1, 1):
        with k.at((q * (W / 2 - .01), -D / 2 - .005, 0), (0, 0, q * 112)):   # the door, hinge at x = 0
            s = -q; [k.plank((s * (.075 + .145 * i), 0, .14), (s * (.075 + .145 * i), 0, H - .13), .142, .024, up=(0, -1, 0), fine=.04) for i in range(4)]
            for z in (.35, 1.0, 1.6): k.plank((s * .02, -.022, z), (s * .56, -.022, z), .075, .02, up=(0, -1, 0)); k.plank((s * .02, .018, z), (s * .42, .018, z), .035, .008, 'Iron', up=(0, 1, 0), grain=0, rough=.001); k.rivets([(s * .1 * i, .024, z) for i in range(1, 5)], .009, out=(0, 1, 0))
            k.ring((s * .53, .04, .95), .03, .006, 'Iron', 14, 6, .5, look((0, 1, .2)))
    R = k.r; [plate(k, (-.42 + .17 * i, .17, 1.46), .085, ('Clay', 'Linen', 'ClothC')[i % 3], (72, 0, 0)) for i in range(6)]; [mug(k, (-.42 + .14 * i, -.08, 1.396), .04, .09, ('Copper', 'Clay')[i % 2], R.uniform(0, 360)) for i in range(7)]; [jar(k, (-.46 + .155 * i, .05, .966), R.uniform(.055, .068), R.uniform(.17, .28), R.choice(('Clay', 'Linen', 'ClothC')), DYE[i % 4]) for i in range(7)]; [bowl(k, (-.38, -.02, .516 + .035 * i), .12 - .003 * i, 'Clay') for i in range(4)]; loaf(k, (.02, -.02, .516), .3, .07, 8); loaf(k, (.05, .1, .516), .28, .065, -4); jar(k, (.36, 0, .516), .1, .28, 'Clay', 'ClothA'); k.lathe([(.13, 0), (.15, .04), (.16, .16), (.12, .2), (.1, .2), (.1, .1), (.001, .1)], (-.33, 0, .136), 'Copper', 22); k.tube(spline([(-.48, 0, .29), (-.42, 0, .42), (-.24, 0, .42), (-.18, 0, .29)], 12), .008, 'Iron', 6); [k.tube([(x, -.17, .2), (x, .15, .2)], [.075, .075], 'ClothD', 12) for x in (.05, .21)]; k.tube([(.13, -.17, .33), (.13, .15, .33)], .07, 'ClothA', 12); [k.ball((.42 + .05 * (i % 2), -.08 + .07 * i, .18), .05, 'Copper', 10) for i in range(3)]
@piece('furniture')
def kitchen_table_set(k):
    """table 1.75 x 0.9, dinner on it, two stools"""
    H = .76; [k.plank((-.875, -.36 + .18 * i, H - .025), (.875, -.36 + .18 * i, H - .025), .177, .045, chip=2, fine=.035) for i in range(5)]; [turned(k, (x * .74, y * .34, 0), (x * .74, y * .34, H - .05), .05) for x in (-1, 1) for y in (-1, 1)]; [k.plank((-.72, y * .34, H - .1), (.72, y * .34, H - .1), .09, .025, up=(0, y, 0)) for y in (-1, 1)]; [k.plank((x * .74, -.33, H - .1), (x * .74, .33, H - .1), .09, .025, up=(x, 0, 0)) for x in (-1, 1)]; k.beam((-.74, 0, .16), (.74, 0, .16), .05); [k.beam((x * .74, -.34, .16), (x * .74, .34, .16), .05) for x in (-1, 1)]
    draped(k, -.19, .19, -.45, .45, H, 'ClothC'); k.plank((-.66, -.06, H + .012), (-.2, -.06, H + .012), .24, .022, chip=1); loaf(k, (-.5, -.04, H + .022), .26, .065, 12); [k.lathe([(.055, 0), (.06, .006), (.058, .014), (.001, .015)], (-.31 + .035 * i, -.07 + .012 * i, H + .03 + .01 * i), 'Bread', 16, .9, rot=(0, 28, 0)) for i in range(3)]; sword_ = 0
    with k.at((-.3, -.2, H + .03), (0, 0, 15)): k.add([(0, 0, 0), (.17, -.004, 0), (.2, .02, 0), (0, .032, 0), (0, 0, .003), (.17, -.004, .003), (0, .032, .005)], [(0, 3, 2, 1), (4, 5, 2, 6), (0, 1, 5, 4), (2, 3, 6)], 'Steel', .7, smooth=False); k.tube([(-.11, .016, .004), (-.05, .018, .006), (0, .016, .004)], [.012, .014, .011], 'Wood', 8)
    a0, a1 = .5, T - .45; r, z = .12, .085; a = np.linspace(a0, a1, 30); Q = A(.0, .0, H + .008); c = A(.42, .16, H + .006); k.lathe([(.11, 0), (.12, .012), (.12, .073), (.11, .085), (.001, .085)], c, 'Cheese', 30, .75, a0=a0, a1=a1); [k.add([c, c + (cos(q) * .115, sin(q) * .115, 0), c + (cos(q) * .115, sin(q) * .115, .085), c + (0, 0, .085)], [(0, 1, 2, 3) if q == a0 else (0, 3, 2, 1)], 'Cheese', .3, smooth=False) for q in (a0, a1)]; [k.ball(c + (cos(a0) * t, sin(a0) * t - .001, z_), .009, 'Void', 7) for t, z_ in ((.04, .03), (.07, .06), (.09, .025))]
    with k.at((.56, .19, H + .006), (0, 0, 20)): k.lathe([(.11, 0), (.12, .012), (.12, .073), (.11, .085), (.001, .085)], m='Cheese', n=6, g=.6, a0=0, a1=.6); k.add([(0, 0, 0), (.115, 0, 0), (.115, 0, .085), (0, 0, .085), (cos(.6) * .115, sin(.6) * .115, 0), (cos(.6) * .115, sin(.6) * .115, .085)], [(0, 1, 2, 3), (0, 3, 5, 4)], 'Cheese', .4, smooth=False)
    for x, y in ((-.02, -.27), (.55, -.22), (-.05, .28)): bowl(k, (x, y, H + .006), .1, 'Wood'); k.ball((x, y, H + .038), (.076, .076, .013), 'Copper', 14); [k.ball((x + k.r.uniform(-.045, .045), y + k.r.uniform(-.045, .045), H + .05), .012, k.r.choice(('Leaf', 'Cheese', 'Apple')), 6) for _ in range(6)]; k.tube(spline([(x + .06, y, H + .05), (x + .12, y - .02, H + .08), (x + .18, y - .03, H + .1)], 8), [.016, .012, .006, .006, .006, .006, .007, .008], 'Wood', 7, flat=.6)
    k.lathe([(.06, 0), (.075, .02), (.085, .09), (.06, .17), (.055, .21), (.068, .235), (.06, .235), (.05, .18), (.001, .17)], (.22, .3, H), 'Clay', 22, .7); k.tube(spline([(.28, .3, H + .2), (.35, .3, H + .19), (.35, .3, H + .1), (.3, .3, H + .07)], 10), .011, 'Clay', 7); mug(k, (.32, -.3, H), m='Copper', yaw=20); mug(k, (-.25, .22, H), m='Clay', yaw=-50); [apple(k, (.74 + dx, -.02 + dy, H + .037 + dz)) for dx, dy, dz in ((0, 0, 0), (-.07, .05, 0), (.02, .09, 0), (-.02, .045, .055))]; candle(k, (.05, .06, H + .01), .022, .13); plate(k, (.05, .06, H + .004), .06, 'Copper')
    for x, y, r in ((-.45, -.75, 8), (.5, -.72, -20), (.1, .78, 30)):
        with k.at((x, y, 0), (0, 0, r)): k.lathe([(.14, .42), (.165, .43), (.17, .455), (.15, .465), (.001, .458)], m='Wood', n=22, g=.5, wob=lambda a, z: 1 + .02 * np.cos(a * 3)); [k.tube([(cos(q) * .17, sin(q) * .17, 0), (cos(q) * .14, sin(q) * .14, .22), (cos(q) * .1, sin(q) * .1, .43)], [.016, .022, .018], 'Wood', 8) for q in (.5, 2.6, 4.7)]; k.ring((0, 0, .17), .147, .009, 'Wood', 18, 6)
@piece('furniture')
def bed_quilt(k):
    """1.15 x 2.15 m; head at +Y, patchwork quilt"""
    [turned(k, (x * .54, y, 0), (x * .54, y, h), .045) for x in (-1, 1) for y, h in ((-1.03, .72), (1.03, 1.12))]; [k.ball((x * .54, y, h + .03), .05, 'Wood', 12) for x in (-1, 1) for y, h in ((-1.03, .72), (1.03, 1.12))]; [k.plank((x * .54, -1.0, .3), (x * .54, 1.0, .3), .17, .04, up=(x, 0, 0), fine=.05) for x in (-1, 1)]; [k.plank((-.44 + .176 * i, 1.03, .3), (-.44 + .176 * i, 1.03, .92 + .1 * cos((i - 2.5) * .55)), .17, .03, up=(0, -1, 0), fine=.05) for i in range(6)]; k.plank((-.52, 1.02, .42), (.52, 1.02, .42), .1, .05, up=(0, -1, 0)); [k.plank((-.5, -1.03, z), (.5, -1.03, z), .11, .035, up=(0, -1, 0)) for z in (.3, .45, .6)]; k.ring((0, .99, .78), .09, .012, 'Gold', 26, 6, .6, look((0, 1, 0))); k.block((0, 0, .41), (1.03, 1.98, .2), 'Linen', bev=.06, cell=.12, rough=.008, chip=0, g=.6)
    nu, nv = 57, 73; u, v = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(0, 1, nv), indexing='ij'); w = u * .78; over = np.clip(np.abs(w) - .52, 0, 1); x = np.sign(w) * np.minimum(np.abs(w), .52 + .035 * np.tanh(over * 20)); cu = np.abs(((u + 1) * 4) % 1 - .5); cv = np.abs((v * 9) % 1 - .5); puff = np.clip(1 - (np.maximum(cu, cv) * 2) ** 5, 0, 1); y = -1.0 + v * 1.42; body = .07 * np.exp(-(w / .22) ** 2) * ss(0, .3, v); z = .53 - over * (1 + .1 * np.sin(v * 24)) + .032 * puff + body + .018 * nz(np.stack([w * 5, v * 7, u * 0], -1), 5); x = x + np.sign(w) * .025 * puff * (over > 0) + .012 * np.sin(v * 22) * (over > 0); y = y - .02 * (v < .01); P = np.stack([x, y, z], -1); i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1), indexing='ij'); a, b = i // 7, j // 8; pick = np.array(['ClothA', 'ClothD', 'ClothC', 'Linen', 'ClothB'], object)[(a * 2 + b * 3 + (a * b) % 3) % 5]; inner = (np.abs(i % 7 - 3) + np.abs(j % 8 - 3.5) < 2.6) & ((a + b) % 2 == 0); pick[inner] = 'Linen'; pick[inner & (pick == 'Linen') & ((a * 2 + b * 3 + (a * b) % 3) % 5 == 3)] = 'ClothA'; woven(k, P, pick); f = np.linspace(0, 1, 30); k.tube([(-.56 + 1.12 * t, .44 + .012 * sin(t * 14), .575 + .02 * sin(t * 9) + .06 * math.exp(-((t - .5) / .2) ** 2)) for t in f], .04, 'Linen', 8, .8, flat=.6)
    cushion(k, (-.22, .74, .59), .5, .36, .19, 'Linen', (14, 0, 5), 'Linen'); cushion(k, (.25, .75, .6), .46, .34, .19, 'Linen', (16, 0, -7), 'Linen'); cushion(k, (.04, .58, .68), .32, .28, .13, 'ClothA', (34, 0, 8))
@piece('furniture')
def cradle(k):
    """0.95 m, on rockers, with a small blanket and a moon"""
    for y in (-.4, .4):
        a = np.linspace(-.62, .62, 15); k.tube([(sin(t) * .55, y, .62 - cos(t) * .58) for t in a], .024, 'Wood', 8, .5, up=(0, 1, 0)); s = np.linspace(-1, 1, 23); top = .62 + (.2 if y > 0 else .06) * np.cos(s * pi / 2) + .02 * np.cos(s * 9); P = np.stack([np.stack([s * (.2 + .1 * q), s * 0 + y, .12 + q * (top - .12)], 1) for q in np.linspace(0, 1, 7)], 1); [k.net(P + (0, d, 0), 'Wood', g=.55, flip=d > 0) for d in (-.014, .014)]; k.tube(P[:, -1], .018, 'Wood', 7, .7); [k.tube([(x * .2, y, .13), (x * .2, y, .06)], .022, 'Wood', 7) for x in (-1, 1)]
    for x in (-1, 1): [k.plank((x * (.215 + .035 * i), -.4, .17 + .115 * i), (x * (.215 + .035 * i), .4, .17 + .115 * i), .112, .02, up=(x, 0, -.3)) for i in range(4)]; k.tube([(x * .335, -.41, .585), (x * .335, .41, .585)], .017, 'Wood', 8)
    k.plank((0, -.4, .12), (0, .4, .12), .4, .02); u, v = np.meshgrid(np.linspace(-1, 1, 33), np.linspace(0, 1, 33), indexing='ij'); z = .4 + .11 * np.exp(-(u / .5) ** 2) * ss(0, .35, v) + .012 * np.sin(u * 13) * np.cos(v * 15); P = np.stack([u * .27, -.38 + .52 * v, z], -1); i, j = np.meshgrid(np.arange(32), np.arange(32), indexing='ij'); woven(k, P, np.where((i // 4 + j // 4) % 2 == 0, 'ClothD', 'Linen')); u_ = np.linspace(-.27, .27, 14); k.tube([(x, .14, .41 + .11 * math.exp(-(x / .135) ** 2)) for x in u_], .025, 'Linen', 8); cushion(k, (0, .26, .43), .4, .22, .13, 'Linen', (8, 0, 0), 'ClothC')
    [k.ball(c, r, m, n, g) for c, r, m, n, g in (((.0, .22, .55), .058, 'Bread', 14, .4), ((0, .165, .54), (.026, .024, .021), 'Linen', 10, .9), ((0, .142, .546), (.009, .007, .007), 'Void', 7, 0), ((-.05, .225, .597), (.024, .014, .024), 'Bread', 9, .4), ((.05, .225, .597), (.024, .014, .024), 'Bread', 9, .4), ((-.021, .168, .566), .0065, 'Void', 7, 0), ((.021, .168, .566), .0065, 'Void', 7, 0), ((0, .2, .47), (.055, .05, .055), 'Bread', 12, .4), ((-.07, .15, .5), (.022, .035, .02), 'Bread', 9, .4), ((.07, .15, .5), (.022, .035, .02), 'Bread', 9, .4))]; k.ring((0, .205, .51), .04, .009, 'ClothA', 16, 6, .6); t = np.linspace(-1.9, 1.9, 17); k.tube([(.0 + cos(q) * .055, -.43, .56 + sin(q) * .055) for q in t], .018 * np.cos(t / 1.95 * pi / 2) ** .8 + .001, 'Gold', 8, .7, flat=.7)
@piece('furniture')
def chair_cushion(k):
    """1.05 m high, straw seat hidden by a cushion"""
    [turned(k, (x * .2, -.19, 0), (x * .2, -.19, .46), .026) for x in (-1, 1)]; [k.tube(spline([(x * .19, .2, 0), (x * .19, .19, .45), (x * .2, .23, .8), (x * .21, .27, 1.02)], 12), .022, 'Wood', 9, .5) for x in (-1, 1)]; [k.ball((x * .21, .272, 1.04), .032, 'Wood', 10) for x in (-1, 1)]; [k.plank((-.09 + .09 * i - .0, -.21, .45), (-.09 + .09 * i, .2, .45), .088, .022) for i in range(3)]; [k.plank((x * .19, -.21, .45), (x * .19, .2, .45), .1, .026) for x in (-1, 1)]; [k.tube([(x * .2, -.18, z), (x * .19, .19, z)], .011, 'Wood', 7) for x in (-1, 1) for z in (.14, .28)]; [k.tube([(-.2, y, z), (.2, y, z)], .011, 'Wood', 7) for y, z in ((-.19, .2), (.195, .22), (.195, .34))]
    for z, h in ((.92, .11), (.75, .08), (.6, .07)): y = .2 + (z - .45) * .125; x = np.linspace(-.205, .205, 17); c = -.03 * np.cos(x / .205 * pi / 2) * -1; t = h / 2 * (1 + .35 * np.cos(x / .205 * pi / 2)); P = np.stack([np.stack([x, y + c + d, z + s * t], 1) for d, s in ((-.01, -1), (-.01, 1), (.01, 1), (.01, -1))], 1); k.net(P, 'Wood', False, True, g=.5, flip=True)
    k.ball((0, .245, .94), (.03, .012, .03), 'Gold', 10); cushion(k, (0, -.0, .5), .41, .4, .13, 'ClothA'); k.ball((0, 0, .563), .014, 'Gold', 8); [k.tube([(x * .19, .19, .49), (x * .21, .23, .47), (x * .215, .24, .33)], .006, 'Gold', 5) for x in (-1, 1)]
@piece('furniture')
def mirror_stand(k):
    """1.75 m tall mirror that tilts in its frame"""
    [turned(k, (x * .36, 0, .1), (x * .36, 0, 1.45), .03) for x in (-1, 1)]; [k.ball((x * .36, 0, 1.49), .042, 'Gold', 12) for x in (-1, 1)]; k.beam((-.36, 0, .2), (.36, 0, .2), .05); [k.tube(spline([(x * .36, 0, .16), (x * .36, y * .16, .1), (x * .36, y * .28, .05), (x * .36, y * .33, .02)], 9), np.linspace(.036, .022, 9), 'Wood', 9) for x in (-1, 1) for y in (-1, 1)]
    with k.at((0, 0, .95), (-9, 0, 0)):
        a = np.linspace(0, T, 57)[:-1]; o = np.stack([np.cos(a) * .27, a * 0, np.sin(a) * .62], 1); k.net(np.stack([o * 0 + (0, -.012, 0), o * .5 + (0, -.012, 0), o + (0, -.012, 0)], 1), 'Mirror', True, g=.6); k.net(np.stack([o * 0 + (0, .02, 0), o + (0, .02, 0)], 1), 'Wood', True, g=.4, flip=True); k.tube(o * 1.03, .034, 'Wood', 10, .5, closed=True); k.tube(o * .97 + (0, -.026, 0), .011, 'Gold', 7, .8, closed=True); [k.ball(p * 1.035 + (0, -.036, 0), (.013, .008, .013), 'Gold', 6) for p in o[::2]]
        for s in (-1, 1): k.tube(spline([(0, -.03, .66), (s * .06, -.035, .74), (s * .13, -.03, .72), (s * .11, -.03, .67)], 12), np.linspace(.022, .009, 12), 'Gold', 8); k.tube([(s * .28, 0, 0), (s * .36, 0, 0)], .014, 'Gold', 8)
        k.ball((0, -.035, .7), (.035, .02, .045), 'Gold', 12); k.gem((0, -.055, .7), .02, 'Ruby', 8, look((0, -1, 0)), .5)
    def P(u, v): z = 1.42 - v * .62 + .0 * u; return np.stack([.36 + np.cos(u * T) * (.036 + .03 * v) * (1 + .22 * np.cos(u * T * 5)), np.sin(u * T) * (.036 + .03 * v) * (1 + .22 * np.cos(u * T * 5)), z + .02 * np.sin(u * 9)], -1)
    k.sheet(P, 41, 14, 'ClothB', flip=True)
@piece('furniture')
def loom(k):
    """standing loom 1.5 x 1.85 m with half a cloth on it"""
    [(k.beam((x * .72, 0, 0), (x * .72, .12, 1.8), .085), k.beam((x * .72, -.33, .03), (x * .72, .45, .03), .08), k.beam((x * .72, .42, .05), (x * .72, .08, 1.15), .055)) for x in (-1, 1)]; k.tube([(-.84, .1, 1.72), (.84, .1, 1.72)], .05, 'Wood', 12, .6); [k.ring((x * .8, .1, 1.72), .075, .02, 'Wood', 16, 7, .5, look((1, 0, 0))) for x in (-1, 1)]; k.beam((-.72, .02, .32), (.72, .02, .32), .07); k.tube([(-.78, -.17, 1.02), (.78, -.17, 1.02)], .017, 'Wood', 9); [k.tube([(x * .72, .05, 1.0), (x * .72, -.2, 1.02)], .018, 'Wood', 7) for x in (-1, 1)]; k.beam((-.76, -.18, 1.24), (.76, -.18, 1.24), .04)
    n = 60; xs = np.linspace(-.58, .58, n); y = lambda z: .1 - (1.72 - z) * .12 - .035
    for i, x in enumerate(xs): f = -.05 if i % 2 else .0; k.tube([(x, y(1.05), 1.02), (x, y(1.0) + f * 1.2, .9), (x, y(.3) + f, .14)], .0028, 'Linen', 4)
    nu, nv = 59, 56; u, v = np.meshgrid(np.linspace(-.59, .59, nu), np.linspace(1.7, .98, nv), indexing='ij'); d = .0035 * np.cos((np.arange(nu)[:, None] + np.arange(nv)[None, :]) * pi); P = np.stack([u + .008 * np.sin(v * 30) * np.sign(u) * (np.abs(u) > .55), y(v) - .004 + d, v], -1); i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1), indexing='ij'); q = np.abs(i % 14 - 7) + np.abs(j % 20 - 10); p = np.full(i.shape, 'ClothA', object); p[q < 6] = 'ClothD'; p[q < 3] = 'ClothC'; p[(j % 20 < 2)] = 'Linen'; p[(i < 3) | (i > nu - 5)] = 'ClothB'; woven(k, P[:, ::-1], p[:, ::-1])
    for i in range(12): x = -.56 + .102 * i; k.ring((x, y(.1) - .025, .115), .034, .017, 'Clay', 14, 7, None, look((0, 1, 0)))
    with k.at((.1, -.2, .985), (0, 0, 8)): k.tube([(-.13, 0, 0), (-.08, 0, 0), (0, 0, 0), (.08, 0, 0), (.13, 0, 0)], [.003, .016, .021, .016, .003], 'Wood', 8, .8); k.tube([(-.05, 0, .012), (.05, 0, .012)], .015, 'ClothA', 8)
    for i in range(6): k.ball((-.35 + .13 * i, -.42 - .05 * (i % 2), .055), .055, (DYE + ('Linen', 'ClothA'))[i], 12, dent=lambda u: 1 + .05 * np.sin(np.arctan2(u[..., 1], u[..., 0]) * 9 + u[..., 2] * 9))
# ---------------------------------------------------------------- hearth and work
@piece('hearth')
def fireplace(k):
    """2.0 m wide, 2.45 high, back at y = +0.45, burning"""
    arch = lambda z: [(-.5, .5)] if z < .72 else ([(-c, c)] if z < 1.02 and (c := .5 * math.sqrt(max(0, 1 - ((z - .72) / .32) ** 2))) > .05 else []); k.rows(-.92, .92, .1, 1.32, -.3, .3, course=.17, ratio=1.8, hole=arch, gap=.012, bev=.018, cell=.09, chip=1.2, rough=.006, out=.012, skip='+y'); [k.rows(-.92, .92, 1.32 + .0, 1.32, 0)]
    k.core(-.9, .9, .1, 1.32, -.22, .42, arch, step=.1); k.box((0, .4, .6), (1.1, .06, 1.1), 'Void', g=.3); [k.box((x * .56, .1, .55), (.1, .6, 1.0), 'Stone', g=.1, dark=.3) for x in (-1, 1)]
    for x in (-1, 1):
        with k.at((x * .92, .06, 0), (0, 0, 90 * x)): k.rows(-.36, .36, .1, 1.32, 0, .1, course=.17, ratio=1.8, gap=.012, bev=.018, cell=.12, rough=.006, out=.008)
    k.wedge_ring((0, -.33, .72), .5, .63, .16, 9, a0=.0, key=.05, bev=.015, cell=.06, rough=.004); k.rows(-1.0, 1.0, 0, .1, -.72, 1.16, 'Floor', .1, 3.4, gap=.012, bev=.02, cell=.12, skip='-z', chip=2, rough=.005); k.plank((-1.05, -.22, 1.38), (1.05, -.22, 1.38), .44, .1, chip=4, grain=.007, fine=.04); [k.block((x * .8, -.36, 1.27), (.13, .2, .13), 'Trim', bev=.02, cell=.06, chip=1, rough=.004) for x in (-1, 1)]
    with k.at((0, .1, 0)): [k.rows(-.6 + .1 * i, .6 - .1 * i, 1.43 + .2 * i, 1.63 + .2 * i, -.32 + .05 * i, .62 - .05 * i, course=.2, gap=.012, bev=.02, cell=.12, rough=.006, skip='') for i in range(5)]
    for x in (-.24, .24): k.tube(spline([(x, -.42, .1), (x, -.38, .24), (x, -.42, .4), (x, -.36, .46)], 10), .016, 'Iron', 8, .5); k.ball((x, -.36, .47), .028, 'Copper', 10); k.beam((x, -.36, .18), (x, .25, .18), .025, m='Iron', grain=0)
    for i, (y, z, r, a) in enumerate(((-.12, .25, .07, 4), (.06, .25, .08, -5), (-.03, .37, .065, 9), (.12, .38, .055, -12))): log(k, (-.36 * cos(rad(a)), y - .36 * sin(rad(a)), z), (.36 * cos(rad(a)), y + .36 * sin(rad(a)), z + .01 * i), r, .4)
    [k.rock((k.r.uniform(-.36, .36), k.r.uniform(-.25, .25), .12), (.04, .035, .03), 'Ember' if i % 3 else 'Void', 1) for i in range(34)]; fire(k, (0, 0, .3), .24, .5, 10); candle(k, (-.82, -.25, 1.43), .035, .2); candle(k, (-.7, -.29, 1.43), .028, .12); jar(k, (.78, -.24, 1.43), .07, .2, 'ClothC'); plate(k, (.45, -.17, 1.53), .11, 'Copper', (75, 0, 0)); book(k, (.6, -.32, 1.43), .15, .21, .04, 'ClothA')
    for i, x in enumerate((.8, .88, .95)): k.tube([(x, -.45, .1), (x - .02, -.33, .95)], .008, 'Iron', 6); (k.ring((x, -.455, .15), .035, .008, 'Iron', 10, 5, None, look((0, 1, 0))) if i == 1 else k.block((x, -.45, .16), (.08, .012, .12), 'Iron', bev=.004, cell=.04, rough=.001)); k.ball((x - .02, -.33, .96), .017, 'Copper', 8)
def log(k, a, b, r, dark=1.0):
    """bark round, light wood with rings at both ends"""
    a = np.asarray(a, float); b = np.asarray(b, float); o = k.r.uniform(0, 50); n = 14; t = np.arange(n) * T / n; d = unit(b - a); q = look(d); s = np.linspace(0, 1, 7); rr = r * (1 + .07 * nz(np.stack([np.cos(t) * 2 + o, np.sin(t) * 2, t * 0], 1), 3)); P = np.stack([a + (b - a) * u + (np.outer(np.cos(t), q[:, 0]) + np.outer(np.sin(t), q[:, 1])) * (rr * (1 + .08 * nz(np.stack([np.cos(t) * 5, np.sin(t) * 5, t * 0 + u * 3 + o], 1), 4) + .035 * np.cos(np.arange(n) * pi)))[:, None] for u in s], 0); k.net(P, 'Bark', False, True, g=.5, flip=True, dark=dark)
    for e, sg, c in ((P[0], -1, a), (P[-1], 1, b)): R = np.stack([c + (e - c) * f + d * sg * h for f, h in ((1, 0), (.96, .004), (.72, .001), (.68, .004), (.42, .001), (.38, .004), (.0, .003))], 0); k.net(R, 'Wood', False, True, g=.9, flip=sg < 0, dark=dark)
@piece('hearth')
def cooking_pot(k):
    """cauldron on a tripod, 1.45 m, with a small fire below"""
    top = A(0, 0, 1.38); [k.tube([(cos(a) * .55, sin(a) * .55, 0), top * .5 + A(cos(a), sin(a), 0) * .28, top + A(cos(a), sin(a), 0) * -.03 + (0, 0, .06)], .018, 'Iron', 8, .5) for a in (.6, 2.7, 4.8)]; k.ring(top, .045, .012, 'Iron', 16, 7); k.chain([top - (0, 0, .03), (0, 0, .93)], .075, .045, .0075, n=14, k=6); R = .27
    k.lathe([(.05, .3), (.17, .33), (.25, .42), (R, .53), (.25, .64), (.225, .69), (.25, .73), (.262, .745), (.24, .75), (.215, .69), (.235, .62), (.01, .62)], m='Iron', n=34, g=.5, wob=lambda a, z: 1 + .006 * nz(np.stack([np.cos(a) * 6, np.sin(a) * 6, z * 12], -1), 2)); k.ring((0, 0, .53), R + .002, .009, 'Iron', 34, 6, .8); [k.tube([(cos(a) * .17, sin(a) * .17, .35), (cos(a) * .2, sin(a) * .2, .25)], [.025, .012], 'Iron', 7) for a in (0, 2.1, 4.2)]; k.tube(spline([(-.255, 0, .72), (-.2, 0, .88), (0, 0, .94), (.2, 0, .88), (.255, 0, .72)], 18), .009, 'Iron', 7); [k.ring((x * .262, 0, .7), .024, .008, 'Iron', 12, 6, .5, look((0, 1, 0))) for x in (-1, 1)]
    a, t = np.meshgrid(np.arange(30) * T / 30, np.linspace(0, 1, 9), indexing='ij'); x, y = np.cos(a) * t * .225, np.sin(a) * t * .225; k.net(np.stack([x, y, .665 + .008 * nz(np.stack([x * 14, y * 14, x * 0], -1), 3)], -1), 'Cheese', True, g=.1, flip=True, dark=.8); [k.ball((cos(i * 2.4) * .19 * math.sqrt(i / 22), sin(i * 2.4) * .19 * math.sqrt(i / 22), .668), k.r.uniform(.013, .026), k.r.choice(('Apple', 'Leaf', 'Cheese', 'Bread')), 8) for i in range(22)]; k.tube(spline([(-.08, -.05, .66), (-.02, -.18, .82), (.02, -.28, .98), (.02, -.31, .97)], 12), .009, 'Wood', 7)
    for i in range(5): a = i * T / 5 + .3; log(k, (cos(a) * .36, sin(a) * .36, .045), (cos(a) * .06, sin(a) * .06, .09), .04, .6)
    [k.rock((cos(a) * .46, sin(a) * .46, .04), (.085, .07, .06), 'Stone', 2, rot=(0, 0, 57 * a)) for a in np.arange(13) * T / 13]; [k.rock((k.r.gauss(0, .11), k.r.gauss(0, .11), .04), (.035, .03, .025), 'Ember', 1) for _ in range(16)]; fire(k, (0, 0, .06), .16, .27, 8)
@piece('hearth')
def washing_tub(k):
    """0.85 m tub, board, a shirt over the edge, soap"""
    n = 18; hs = []
    for i in range(n): a = T * i / n; h = .42 + (.1 if i in (0, 9) else k.r.uniform(-.006, .006)); hs.append(h); q = eul((0, 0, math.degrees(a) + 90)) @ eul((7, 0, 0)); k.block((cos(a) * .375, sin(a) * .375, h / 2), (T * .375 / n * 1.06, .028, h), 'Wood', turn=q, bev=.005, cells=(.03, .03, .1), grain=.003, chip=1)
    [k.lathe([(r - .002, z - .02), (r + .008, z - .018), (r + .011, z + .018), (r + .002, z + .02)], m='Iron', n=40, g=.5) for r, z in ((.372, .08), (.405, .34))]; [k.ball((x * .425, 0, .47), (.012, .035, .018), 'Void', 8) for x in (-1, 1)]; a, t = np.meshgrid(np.arange(36) * T / 36, np.linspace(0, 1, 12), indexing='ij'); x, y = np.cos(a) * t * .385, np.sin(a) * t * .385; k.net(np.stack([x, y, .33 + .006 * np.sin(t * 22 - a)], -1), 'Mirror', True, g=.4, flip=True); [k.ball((k.r.gauss(-.08, .12), k.r.gauss(.08, .11), .335), k.r.uniform(.012, .042), 'Linen', 9, .95) for _ in range(46)]
    with k.at((.1, -.22, .3), (-24, 0, 6)):
        [k.beam((x * .15, 0, -.1), (x * .15, 0, .42), .03) for x in (-1, 1)]; z = np.linspace(-.05, .3, 57); xs = np.linspace(-.14, .14, 4); k.net(np.array([[(x, -.004 + .008 * sin(q * 125), q) for q in z] for x in xs]), 'Copper', g=.6); k.plank((-.16, 0, .37), (.16, 0, .37), .09, .025, up=(0, -1, 0))
    def P(u, v): w = .3 * (1 + .1 * v); a = -2.5 + (u - .5) * .75; r = np.where(v < .3, .33 + v * .3, .44 + .012 * np.sin(u * 20) * v); z = np.where(v < .3, .36 + .1 * np.sin(v / .3 * pi * .75), .435 - (v - .3) * .5); return np.stack([np.cos(a) * r, np.sin(a) * r, z + .008 * np.sin(u * 22)], -1)
    k.sheet(P, 24, 20, 'ClothA', g=lambda u, v: .5 + .4 * np.sin(u * 22)); k.block((.52, -.2, .025), (.1, .065, .045), 'Wax', bev=.015, cell=.03, rough=.002, rot=(0, 0, 25)); k.tube([(.38, -.42, .03), (.6, -.38, .03)], .022, 'Wood', 8)
def barrel(k, L, r, tap=False):
    """lies along Y, front at -Y"""
    n = 16; t = np.linspace(-1, 1, 9)
    for i in range(n): a0 = T * i / n + .012; a1 = T * (i + 1) / n - .012; a = np.linspace(a0, a1, 4); rr = r * (1 - .17 * t ** 2); P = np.stack([np.stack([np.cos(q) * rr * (1 - .012 * (abs(j - 1.5) > 1)), t * L / 2, np.sin(q) * rr * (1 - .012 * (abs(j - 1.5) > 1))], 1) for j, q in enumerate(a)], 0); k.net(P, 'Wood', g=k.r.random(), flip=True)
    k.lathe([(r * .97, -L * .44), (r * .97, L * .44)], m='Wood', n=20, g=.0, dark=.3, rot=(90, 0, 0)) if False else None
    for y in (-.92, -.55, .55, .92): q = r * (1 - .17 * y * y); k.lathe([(q, -.018), (q + .009, -.016), (q + .009, .016), (q, .018)], (0, y * L / 2, 0), 'Iron', 26, .5, rot=(90, 0, 0))
    for sg in (-1, 1): [k.plank((-math.sqrt(max(.001, (r * .82) ** 2 - z * z)), sg * L * .47, z), (math.sqrt(max(.001, (r * .82) ** 2 - z * z)), sg * L * .47, z), r * .31, .015, up=(0, sg, 0), chip=0) for z in np.linspace(-.66, .66, 5) * r]
    if tap: k.tube([(0, -L * .47, -r * .5), (0, -L * .47 - .11, -r * .5)], [.02, .015], 'Copper', 9); k.tube([(0, -L * .47 - .08, -r * .5), (0, -L * .47 - .085, -r * .5 - .05)], .012, 'Copper', 8); k.tube([(0, -L * .47 - .06, -r * .5), (0, -L * .47 - .06, -r * .5 + .05)], .007, 'Copper', 7); k.block((0, -L * .47 - .06, -r * .5 + .055), (.055, .012, .014), 'Copper', bev=.003, cell=.03, rough=0); k.tube([(0, 0, r * 1.0), (0, 0, r * 1.05)], .022, 'Bread', 8)
@piece('hearth')
def barrel_shelf(k):
    """rack 1.7 m wide with five small barrels, mugs on top"""
    [k.beam((x * .82, y, 0), (x * .82, y, 1.32), .08) for x in (-1, 1) for y in (-.24, .24)]; [k.beam((-.86, y, z), (.86, y, z), .07) for y in (-.24, .24) for z in (.2, .78)]; [k.beam((x * .82, -.27, z), (x * .82, .27, z), .06) for x in (-1, 1) for z in (.13, .71, 1.28)]; [k.plank((-.88, -.2 + .135 * i, 1.33), (.88, -.2 + .135 * i, 1.33), .13, .03) for i in range(4)]
    for i, (x, z) in enumerate(((-.52, .46), (0, .46), (.52, .46), (-.4, 1.02), (.25, 1.02))):
        with k.at((x, 0, z), (0, k.r.uniform(-6, 6), 0)): barrel(k, .62, .225 if i < 3 else .21, True)
        [k.add([(x + s * .2, y, z - .23), (x + s * .1, y, z - .23), (x + s * .2, y, z - .1), (x + s * .2, y + .05, z - .23), (x + s * .1, y + .05, z - .23), (x + s * .2, y + .05, z - .1)], [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], 'Wood', .4, smooth=False) for s in (-1, 1) for y in (-.25, .2)]
    [mug(k, (-.7 + .13 * i, -.1 + .08 * (i % 2), 1.345), .042, .1, ('Clay', 'Copper')[i % 3 == 0], 40 * i) for i in range(6)]; jar(k, (.35, 0, 1.345), .08, .24); candle(k, (.62, -.05, 1.345), .035, .15); bowl(k, (.55, -.1, .0), .12, 'Copper')
@piece('hearth')
def firewood_stack(k):
    """1.5 m wide, split logs between two posts, an axe in a block"""
    [k.beam((x * .72, y, 0), (x * .74, y, 1.0), .06, m='Bark', grain=0) for x in (-1, 1) for y in (-.13, .15)]; [k.beam((-.76, y, .04), (.76, y, .04), .07) for y in (-.13, .15)]; z = .14; row = 0
    while z < .92:
        x = -.62 + .05 * (row % 2)
        while x < .64:
            r = k.r.uniform(.055, .085)
            if k.r.random() < .5: log(k, (x, -.24 + k.r.uniform(-.03, .03), z), (x + k.r.uniform(-.01, .01), .24, z), r * .92)
            else:   # split: a wedge with one round side
                a = k.r.uniform(0, 360); t = np.linspace(0, pi * .7, 6); pr = np.array([(0, 0)] + [(cos(q) * r * 1.35, sin(q) * r * 1.35) for q in t]) - (r * .35, r * .5); y0, y1 = -.24 + k.r.uniform(-.03, .03), .24
                with k.at((x, 0, z), (0, a, 0)): v = [(p[0], y, p[1]) for y in (y0, y1) for p in pr]; m = len(pr); k.add(v, [tuple(range(m)), tuple(range(m, 2 * m))[::-1], (0, m, m + 1, 1), (m - 1, 2 * m - 1, m, 0)], 'Wood', k.r.uniform(.6, 1), smooth=False); k.add(v, [(j, j + m, j + m + 1, j + 1) for j in range(1, m - 1)], 'Bark', .4)
            x += r * 2.02
        z += .135; row += 1
    with k.at((1.15, -.1, 0)): log(k, (0, 0, 0), (0, 0, .38), .2); axe(k, (.02, -.02, .45), 1.0, (0, 62, 20))
    [k.block((k.r.gauss(.95, .2), k.r.gauss(-.35, .1), .01), (.07, .03, .012), 'Wood', rot=(k.r.uniform(-20, 20), 0, k.r.uniform(0, 360)), bev=.002, cell=.05, rough=.001) for _ in range(14)]
def axe(k, at, s=1.0, rot=(0, 0, 0)):
    """head at the origin, handle down along -Z, edge to +X"""
    with k.at(at, rot, s): k.tube(spline([(0, 0, .05), (0, 0, -.1), (-.012, 0, -.35), (.01, 0, -.6), (-.015, 0, -.68)], 12), [.016, .017, .016, .015, .015, .015, .015, .016, .017, .018, .021, .02], 'Wood', 8, .6, flat=.7); x = np.array([-.045, -.01, .03, .08, .125, .15]); h = np.array([.028, .032, .032, .05, .078, .095]); t = np.array([.02, .023, .02, .012, .006, .0005]); c = np.array([0, 0, 0, -.004, -.012, -.016]); P = np.stack([np.stack([x + .012 * abs(q) * -1 * (x > .1), s2 * t, c + q * h], 1) for q, s2 in ((-1, -1), (0, -1), (1, -1), (1, 1), (0, 1), (-1, 1))], 1); k.net(P, 'Steel', False, True, g=np.linspace(.2, 1, 6)[:, None] * np.ones(6), smooth=False)
@piece('hearth')
def weapon_rack(k):
    """1.6 m wide: swords, axe, spears, a shield"""
    [(k.beam((x * .72, -.25, 0), (x * .72, .02, 1.25), .07), k.beam((x * .72, .32, 0), (x * .72, .02, 1.2), .06), k.beam((x * .72, -.16, .4), (x * .72, .2, .4), .045)) for x in (-1, 1)]; k.plank((-.8, -.03, 1.12), (.8, -.03, 1.12), .11, .045, up=(0, -.9, .2)); k.plank((-.8, -.2, .3), (.8, -.2, .3), .16, .045, up=(0, -.2, 1)); [k.rivets([(x * .72, -.09, z) for z in (1.09, 1.15)], .014) for x in (-1, 1)]
    for i, (x, L, h) in enumerate(((-.58, 1.0, 'Gold'), (-.36, 1.12, 'Iron'), (.06, .95, 'Copper'))): sword(k, (x, -.055, .33 + L), L, (180 + 9, 0, 0), hilt=h); [k.tube([(x + s * .03, -.03, 1.1), (x + s * .03, -.13, 1.11)], .008, 'Iron', 6) for s in (-1, 1)]
    axe(k, (-.14, -.12, 1.16), 1.15, (-9, 0, 0))
    for x, m in ((.3, 'Steel'), (.62, 'Copper')): k.tube([(x, -.24, .33), (x, .06, 1.75)], .015, 'Wood', 8, .7); q = look((0, .3, 1.42)); z = np.array([0, .05, .1, .3]); w = np.array([.018, .02, .05, .001]); P = np.stack([np.stack([a * w, b * w * .3, z], 1) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], 1) @ q.T + (x, .06, 1.75); k.net(P, m, False, True, g=.7, smooth=False, flip=True); k.tube([(x, .035, 1.63), (x, .055, 1.72)], .024, 'ClothA', 8)
    shield(k, (.47, -.3, .68), .62, (68, 0, 0), 'ClothA'); helmet(k, (-.45, .02, 1.17), 1.0, (0, 0, 14)) if False else None; k.lathe([(.12, 0), (.135, .02), (.13, .3), (.14, .32), (.12, .32), (.11, .05), (.001, .05)], (-1.02, 0, 0), 'Leather', 16); [k.tube([(-1.02 + cos(a) * .05, sin(a) * .05, .06), (-1.02 + cos(a) * .09, sin(a) * .09, .72)], .007, 'Wood', 5) for a in np.arange(9) * 2.4]; [[k.add([p, p + (0, 0, .12), p + (cos(b) * .028, sin(b) * .028, .13), p + (cos(b) * .028, sin(b) * .028, .03)], [(0, 1, 2, 3)], ('Linen', 'ClothA')[int(a * 2) % 2], .6) for b in (0, 2.1, 4.2)] for a in np.arange(9) * 2.4 for p in [A(-1.02 + cos(a) * .088, sin(a) * .088, .6)]]
# ---------------------------------------------------------------- small and pretty
@piece('small')
def potted_plants(k):
    """five pots, 1.2 m wide"""
    R = k.r; pot(k, (-.38, .05, 0), .17, .26); pot(k, (.0, .14, 0), .14, .22, 'ClothC'); pot(k, (.36, .06, 0), .16, .24); pot(k, (-.12, -.2, 0), .1, .15, 'Copper'); pot(k, (.17, -.22, 0), .09, .13)
    for i in range(24): leaf(k, (-.38, .05, .22), i * 2.4, R.uniform(.28, .46), .055, 1.5 - .035 * i, 1.0, n=8)   # broad leaves
    for i in range(6):   # small rose tree
        a = i * 1.05; e = A(cos(a) * .12, .14 + sin(a) * .12, .52 + .1 * (i % 3)); k.tube([(0, .14, .18), (0 + cos(a) * .03, .14 + sin(a) * .03, .35), e], [.012, .008, .004], 'Bark', 6); [leaf(k, e - (0, 0, R.uniform(0, .14)), R.uniform(0, T), .075, .022, .6, .7, n=5) for _ in range(9)]
        for j in range(9): b = j * 2.4; q = .006 + .0045 * j; k.ball(e + (cos(b) * q, sin(b) * q, .02 - .0022 * j), (.013, .013, .016), 'ClothA', 6, .4 + .06 * j)
    for i in range(46): a = i * 2.4; t = (i / 46) ** .5; k.tube(spline([(.36 + cos(a) * .1 * t, .06 + sin(a) * .1 * t, .2), (.36 + cos(a) * .13 * t, .06 + sin(a) * .13 * t, .42), (.36 + cos(a) * (.13 + .15 * t), .06 + sin(a) * (.13 + .15 * t), .6 - .28 * t)], 6), [.004, .005, .004, .003, .002, .0005], 'Leaf', 4, b=.4)
    for i in range(3): k.ball((-.12 + .05 * (i - 1), -.2 + .02 * (i % 2), .19 + .03 * (i == 1)), (.042, .042, .055 + .02 * (i == 1)), 'Leaf', 16, .3, dent=lambda u: 1 + .1 * np.cos(np.arctan2(u[..., 1], u[..., 0]) * 8)); k.ball((-.12 + .05 * (i - 1), -.2 + .02 * (i % 2), .25 + .05 * (i == 1)), .014, 'ClothA', 8)
    for i in range(16): a = i * 2.4; [leaf(k, (.17 + cos(a) * (.02 + .02 * j), -.22 + sin(a) * (.02 + .02 * j), .12 + .02 * (3 - j)), a + .5 * (-1) ** j, .05, .014, .5, 1.2, n=4) for j in range(3)]
    vine = [spline([(.17 + cos(a) * .07, -.22 + sin(a) * .07, .13), (.17 + cos(a) * .12, -.22 + sin(a) * .12, .12), (.17 + cos(a) * .13, -.22 + sin(a) * .13, .03), (.17 + cos(a) * .22, -.22 + sin(a) * .22, .012)], 10) for a in (-2.2, -1.1, -.3, .6)]; [(k.tube(v, .003, 'Leaf', 4), [leaf(k, p, R.uniform(0, T), .045, .014, .3, .6, n=4) for p in v[2:]]) for v in vine]
@piece('small')
def candle_holder(k):
    """five arms, 0.55 m, copper"""
    k.lathe([(.12, 0), (.125, .012), (.09, .03), (.035, .045), (.02, .07), (.028, .09), (.016, .12), (.014, .22), (.026, .24), (.016, .27), (.014, .34), (.03, .355)], m='Copper', n=26, g=.6); k.ring((0, 0, .014), .118, .007, 'Copper', 28, 6, .9)
    for i in range(5):
        a = i * T / 4; r = .17 if i < 4 else 0; z = .36 if i < 4 else .42; c = A(cos(a) * r, sin(a) * r, z); i < 4 and (k.tube(spline([(0, 0, .25), (cos(a) * .07, sin(a) * .07, .21), (cos(a) * .15, sin(a) * .15, .25), c], 14), .0085, 'Copper', 8, .5), k.tube(spline([(cos(a) * .07, sin(a) * .07, .215), (cos(a) * .1, sin(a) * .1, .27), (cos(a) * .075, sin(a) * .075, .29), (cos(a) * .06, sin(a) * .06, .265)], 9), .005, 'Copper', 6, .7)); k.lathe([(.01, -.01), (.045, .0), (.05, .01), (.022, .008), (.024, .04), (.018, .04), (.001, .03)], c, 'Copper', 18, .7); candle(k, c + (0, 0, .03), .0165, k.r.uniform(.07, .14), True, 4)
    k.tube([(0, 0, .35), (0, 0, .42)], .012, 'Copper', 8)
@piece('small')
def chandelier_small(k):
    """iron ring 1.1 m with eight candles; hangs from z = 1.15"""
    k.low = -3; z = .22; k.ring((0, 0, z), .5, .024, 'Iron', 48, 8, .5, wob=.01); k.ring((0, 0, z + .0), .2, .016, 'Iron', 28, 7, .5); [k.tube([(cos(a) * .2, sin(a) * .2, z), (cos(a) * .5, sin(a) * .5, z)], .013, 'Iron', 7) for a in np.arange(8) * T / 8]; k.lathe([(.001, .02), (.03, .05), (.05, .1), (.03, .15), (.015, .2), (.012, .62), (.035, .66), (.02, .7)], m='Iron', n=16, g=.5); k.ball((0, 0, .02), .022, 'Copper', 10)
    [k.tube([(cos(a) * .04, sin(a) * .04, .13), (cos(a) * .2, sin(a) * .2, z)], .01, 'Iron', 6) for a in np.arange(4) * T / 4]
    for i in range(8):
        a = i * T / 8; c = A(cos(a) * .5, sin(a) * .5, z + .02); k.lathe([(.012, 0), (.06, .012), (.068, .03), (.03, .022), (.034, .055), (.028, .055), (.001, .04)], c, 'Copper', 16, .6); candle(k, c + (0, 0, .04), .024, k.r.uniform(.07, .16), True, 5); k.tube(spline([(cos(a) * .52, sin(a) * .52, z), (cos(a) * .58, sin(a) * .58, z - .03), (cos(a) * .57, sin(a) * .57, z - .08), (cos(a) * .53, sin(a) * .53, z - .06)], 9), np.linspace(.012, .005, 9), 'Iron', 7)
    [k.chain([(cos(a) * .48, sin(a) * .48, z + .02), (0, 0, .97)], .07, .042, .007, n=12, k=5) for a in (.39, .39 + T / 3, .39 + 2 * T / 3)]; k.ring((0, 0, .99), .035, .01, 'Iron', 16, 6, .5, look((1, 0, 0))); k.chain([(0, 0, 1.01), (0, 0, 1.17)], .07, .042, .0075, n=12, k=6)
@piece('small')
def toy_horse(k):
    """rocking horse, 0.95 m long"""
    [(k.tube([(sin(t) * .95, y, .97 - cos(t) * .95) for t in np.linspace(-.56, .56, 19)], .022, 'Wood', 8, .5, up=(0, 1, 0))) for y in (-.15, .15)]; [k.tube([(x, -.17, .085), (x, .17, .085)], .015, 'Wood', 7) for x in (-.28, .28)]
    def f(q):
        m = 'Wood'; q.tube([(.3, 0, .5), (.1, 0, .47), (-.12, 0, .47), (-.28, 0, .5)], [.1, .115, .11, .1], m, 16); q.ball((.32, 0, .5), .1, m, 14); q.ball((-.3, 0, .5), .1, m, 14); q.tube(spline([(-.3, 0, .52), (-.4, 0, .68), (-.44, 0, .82)], 8), np.linspace(.1, .062, 8), m, 12, flat=.75); q.tube([(-.42, 0, .84), (-.53, 0, .78), (-.61, 0, .72)], [.066, .05, .038], m, 12); q.ball((-.62, 0, .715), .04, m, 10); [q.tube([(-.415, y * .035, .86), (-.405, y * .042, .92), (-.395, y * .05, .975)], [.03, .026, .01], m, 7) for y in (-1, 1)]; [q.tube([(x, y * .06, .45), (x + dx * .5, y * .11, .28), (x + dx, y * .15, .09)], [.055, .036, .03], m, 10) for x, dx in ((-.27, -.06), (.3, .07)) for y in (-1, 1)]
    k.sculpt(f, .0085, 'Wood', 5200, 3, g=.65); [k.ball((-.485, y * .052, .845), .011, 'Void', 8) for y in (-1, 1)]; [k.tube(spline([(.4, y * .01, .55), (.5, y * .03, .53), (.53, y * .035, .38), (.5, y * .03, .26)], 9), np.linspace(.02, .004, 9), 'Linen', 6) for y in (-2, -1, 0, 1, 2)]
    for i in range(15): t = i / 14; p = A(-.43 + .155 * t, 0, .905 - .3 * t); [k.tube(spline([p + (.0, y * .008, 0), p + (.045, y * .035, .012), p + (.06, y * .062, -.07)], 6), [.012, .013, .011, .009, .006, .002], 'Linen', 5) for y in (-1, 1)]
    a = np.linspace(-1.9, 1.9, 21); [k.tube([(x, sin(t) * .122, .475 + cos(t) * .125) for t in a], .012, 'Leather', 6, flat=.5) for x in (.02, -.13)]; u, v = np.meshgrid(np.linspace(-1, 1, 15), np.linspace(-1.2, 1.2, 17), indexing='ij'); k.net(np.stack([-.05 + u * .13, np.sin(v) * .13, .475 + np.cos(v) * .13 + .035 * u ** 2 * np.cos(v)], -1), 'ClothA', g=.5); [k.tube([(-.05 + .13 * s, sin(t) * .13, .475 + cos(t) * .13 + .035 * cos(t)) for t in np.linspace(-1.2, 1.2, 15)], .007, 'Gold', 6) for s in (-1, 1)]
    k.ring((-.535, 0, .775), .053, .007, 'ClothA', 18, 5, .5, look((1, 0, .55))); k.ring((-.46, 0, .83), .073, .007, 'ClothA', 20, 5, .5, look((1, 0, .2))); [k.tube(spline([(-.535, y * .055, .775), (-.42, y * .1, .7), (-.2, y * .05, .63)], 10), .006, 'ClothA', 5) for y in (-1, 1)]; k.tube([(-.42, -.16, .76), (-.42, .16, .76)], .013, 'Wood', 8, .9)
@piece('small')
def basket_apples(k):
    """woven basket, 0.5 m, a cloth and apples"""
    n = 25; H = .24; rz = lambda z: .17 + .065 * (z / H) ** .8; k.lathe([(.16, .004), (.17, .012), (.001, .014)], m='Wood', n=24, g=.2)
    for i in range(n): a = i * T / n; k.tube([(cos(a) * rz(z), sin(a) * rz(z), z) for z in np.linspace(0, H, 5)], .0055, 'Wood', 5, .3)
    for j in range(13): z = .01 + j * .0182; a = np.arange(n * 3) * T / (n * 3); w = .0075 * np.cos(a * n / 2 * 1 + j * pi); r = rz(z) + w; k.tube(np.stack([np.cos(a) * r, np.sin(a) * r, a * 0 + z], 1), .009, 'Wood', 5, .45 + .5 * k.r.random(), closed=True)
    for s in (0, pi / 2, pi, 3 * pi / 2): a = np.arange(70) * T / 70; k.tube(np.stack([np.cos(a) * (.24 + .01 * np.cos(a * 12 + s)), np.sin(a) * (.24 + .01 * np.cos(a * 12 + s)), H + .01 * np.sin(a * 12 + s)], 1), .007, 'Wood', 5, .4 + .1 * s, closed=True)
    [k.tube([(cos(t) * .235, .012 * sin(t * 14 + s), H + sin(t) * .24) for t in np.linspace(0, pi, 34)], .009, 'Wood', 6, .5 + .3 * (s > 0)) for s in (0, pi)]
    for j, (m, r, z) in enumerate(((10, .165, H - .01), (6, .095, H + .025), (1, 0, H + .055))): [apple(k, (cos(i * T / m + j) * r, sin(i * T / m + j) * r, z), .044, 'Apple' if k.r.random() < .8 else 'Cheese') for i in range(m)]
    def P(u, v): a = -2.3 + (u - .5) * 1.3; r = np.where(v < .35, .15 + v * .28, ( .272 + .01 * np.sin(u * 17) * v)); return np.stack([np.cos(a) * r, np.sin(a) * r, np.where(v < .35, H + .02 + .025 * np.sin(v / .35 * pi * .8), H + .03 - (v - .35) * .2)], -1)
    k.sheet(P, 26, 14, 'ClothC', g=lambda u, v: .5 + .4 * np.sign(np.sin(u * 40) * np.sin(v * 25))); apple(k, (.32, -.14, .04), .042); apple(k, (.26, -.24, .04), .04)
# ---------------------------------------------------------------- loot on the ground: a bit bigger than life, simple outlines, tilted to the camera
@piece('loot')
def loot_scroll(k):
    """the scroll of the home town: half open, a candle painted on it"""
    k.reach = .25
    with k.at((0, 0, .055), (0, 0, -14)):
        def roll(y, turns, r, sg): t = np.linspace(0, turns * T, 34); q = r * (.45 + .55 * t / t[-1]); x = np.linspace(-.17, .17, 5); return np.array([[(v, y + sg * sin(a) * p, cos(a) * p + (.0)) for a, p in zip(t, q)] for v in x])
        for y, r in ((.13, .045), (-.13, .038)): k.net(roll(y, 2.0, r, 1), 'Paper', g=.7); k.tube([(-.225, y, 0), (.225, y, 0)], .013, 'Wood', 8, .4); [(k.lathe([(.013, 0), (.027, .006), (.03, .018), (.018, .03), (.024, .042), (.001, .06)], (x * .172, y, 0), 'Gold', 14, .7, rot=(0, 90 * x, 0)), k.ring((x * .165, y, 0), r * .86, .005, 'Gold', 16, 5, .7, look((1, 0, 0)))) for x in (-1, 1)]
        zf = lambda x, y: -.034 + .068 * np.abs(y / .13) ** 3.2 + .003 * nz(np.stack([x * 12, y * 12, x * 0], -1), 4); u, v = np.meshgrid(np.linspace(-.165, .165, 26), np.linspace(-.13, .13, 26), indexing='ij'); k.net(np.stack([u, v, zf(u, v)], -1), 'Paper', g=np.clip(.6 + .4 * nz(np.stack([u * 14, v * 14, u * 0], -1), 6) - 1.5 * np.clip(np.abs(u) - .14, 0, 1) * 8, .05, 1))
        def ink(pts, w, m, up=.002, g=.5): q = np.asarray(pts, float); k.tube(np.stack([q[:, 0], q[:, 1], zf(q[:, 0], q[:, 1]) + up], 1), w, m, 6, g, flat=.35, up=(0, 0, 1))
        t = np.linspace(0, T, 41); ink(np.stack([np.cos(t) * .09, np.sin(t) * .09 + .005], 1), .0045, 'ClothA'); [ink([(cos(a) * .1, sin(a) * .1 + .005), (cos(a) * .118, sin(a) * .112 + .005)], [.0055, .001], 'ClothA') for a in np.arange(12) * T / 12]; ink([(0, -.055), (0, -.02), (0, .012)], [.017, .016, .016], 'ClothA', .002, .2); ink([(-.045, -.06), (0, -.063), (.045, -.06)], [.003, .007, .003], 'ClothA', .003, .2); ink([(0, .018), (.002, .033), (-.002, .05), (.001, .072)], [.009, .016, .01, .001], 'Ember', .004, .9)
        for s in (-1, 1): Y = np.linspace(-.1, .1, 14); ink(np.stack([Y * 0 + s * .148, Y], 1), .003, 'ClothC'); [ink([(s * .134, y - .006), (s * .134, y + .006)], .0045, 'ClothC') for y in np.linspace(-.085, .085, 9)]
        k.lathe([(.036, 0), (.038, .008), (.03, .012), (.028, .008), (.001, .008)], (.1, -.135, .032), 'Ruby', 18, .3, rot=(18, 0, 0), wob=lambda a, z: 1 + .07 * np.cos(a * 5)); [k.sheet(lambda u, v, s=s: np.stack([.1 + s * .02 + (u - .5) * .022 + s * .02 * v, -.15 - .09 * v, .035 - .065 * np.sin(v * pi / 2) + .006 * np.sin(v * 9)], -1), 3, 9, 'ClothA') for s in (-1, 1)]
def flask(k, liquid, shape):
    with k.at((0, 0, .015), (-8, 14, 0)):
        k.lathe([(r, z) for r, z in shape], m=liquid, n=30, g=np.repeat(np.linspace(.2, .9, len(shape))[None, :], 30, 0)); r, z = shape[-1]; k.lathe([(r, z), (r * 1.02, z + .05), (r * 1.6, z + .06), (r * 1.65, z + .08), (r * 1.05, z + .085)], m='Copper', n=22, g=.7); k.lathe([(r * .95, z + .07), (r * 1.15, z + .12), (r * .9, z + .13), (.001, z + .13)], m='Bark', n=14, g=.8); k.ring((0, 0, z + .01), r * 1.25, r * .28, 'Linen', 18, 6, .7); k.ring((0, 0, .012), shape[1][0] * .95, .012, 'Copper', 28, 7, .6)
        z0 = max(shape, key=lambda q: q[0]); k.ring((0, 0, z0[1]), z0[0] * 1.01, .008, 'Copper', 34, 6, .6); return z0
@piece('loot')
def loot_potion_red(k):
    """round flask of health, a heart on it"""
    k.reach = .25; r, z = flask(k, 'Ruby', [(.001, 0), (.075, .003), (.115, .04), (.135, .1), (.12, .165), (.08, .205), (.045, .23), (.038, .27)])
    with k.at((0, 0, .015), (-8, 14, 0)): z_ = np.linspace(.03, .235, 12); r_ = np.interp(z_, [0, .003, .04, .1, .165, .205, .23, .27], [0, .075, .115, .135, .12, .08, .045, .038]) + .003; [k.tube(np.stack([cos(a) * r_, sin(a) * r_, z_], 1), .007, 'Copper', 6, .7) for a in (.6, 2.2, 3.7, 5.6)]; q = look((-.35, -1, .15)); c = A(-.045, -.132, .1); t = np.linspace(0, T, 31)[:-1]; h = np.stack([.0026 * 16 * np.sin(t) ** 3, .0026 * (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)), t * 0], 1); k.net(np.stack([np.stack([h[:, 0] * f, h[:, 1] * f, h[:, 2] + d], 1) for f, d in ((1, -.01), (1, .008), (.75, .016), (.02, .019))], 1) @ q.T + c, 'Gold', True, g=.8, flip=True)
@piece('loot')
def loot_potion_blue(k):
    """tall bottle of mana, a star on it"""
    k.reach = .25; flask(k, 'Sapphire', [(.001, 0), (.1, .003), (.115, .03), (.1, .1), (.072, .17), (.05, .22), (.038, .26), (.034, .3)])
    with k.at((0, 0, .015), (-8, 14, 0)): t = np.linspace(0, 1, 60); [k.tube(np.stack([np.cos(t * T * 1.1 + s) * np.interp(t, [0, .1, .33, .57, 1], [.115, .118, .103, .076, .04]), np.sin(t * T * 1.1 + s) * np.interp(t, [0, .1, .33, .57, 1], [.115, .118, .103, .076, .04]), .01 + t * .28], 1), .006, 'Copper', 6, .7) for s in (0, pi)]; q = look((-.35, -1, .3)); c = A(-.036, -.1, .1); a = np.arange(8) * T / 8 + pi / 2; r = np.where(np.arange(8) % 2 == 0, .045, .017); h = np.stack([np.cos(a) * r, np.sin(a) * r, a * 0], 1); k.net(np.stack([h - (0, 0, .01), h + (0, 0, .008), h * .02 + (0, 0, .022)], 1) @ q.T + c, 'Gold', True, g=.85, smooth=False, flip=True)
@piece('loot')
def loot_ring(k):
    """a ring as big as a plate, so you see it; leans on its stone"""
    k.reach = .25
    with k.at((0, 0, .13), (58, 0, 24)):
        t = np.arange(56) * T / 56; w = 1 + .55 * np.exp(-((t - pi / 2) / .5) ** 2); k.tube(np.stack([np.cos(t) * .115, np.sin(t) * .115, t * 0], 1), .02 * w, 'Gold', 12, .6, closed=True, flat=1.0); [k.tube(np.stack([np.cos(t) * .131, np.sin(t) * .131, .012 * np.sin(t * 9 + s)], 1) * (1.03, 1.03, 1), .006, 'Gold', 6, .95, closed=True) for s in (0, pi)]; k.lathe([(.035, .0), (.055, .02), (.06, .036), (.052, .04), (.001, .03)], (0, .125, 0), 'Gold', 20, .7, rot=(-90, 0, 0)); k.gem((0, .172, 0), .052, 'Ruby', 8, look((0, 1, 0)), tall=.6); [k.tube(spline([(cos(a) * .056, .155, sin(a) * .056), (cos(a) * .056, .178, sin(a) * .056), (cos(a) * .042, .19, sin(a) * .042)], 6), .008, 'Gold', 6, .9) for a in np.arange(4) * T / 4 + pi / 4]; [k.gem((x * .058, .118, 0), .017, 'Sapphire', 6, look((x * .5, 1, 0)), .6) for x in (-1, 1)]
@piece('loot')
def loot_amulet(k):
    """a sun of gold with an eye stone, its chain in a loop"""
    k.reach = .25
    with k.at((0, -.06, .035), (12, 0, 0)):
        k.lathe([(.1, -.012), (.104, .0), (.092, .012), (.07, .01), (.062, .022), (.05, .024), (.001, .018)], m='Gold', n=36, g=.6); [k.add([(cos(a - .12) * .1, sin(a - .12) * .1, 0), (cos(a + .12) * .1, sin(a + .12) * .1, 0), (cos(a) * (.145 if i % 2 else .125), sin(a) * (.145 if i % 2 else .125), .0), (cos(a) * .105, sin(a) * .105, .014)], [(0, 2, 3), (2, 1, 3), (0, 1, 2)], 'Gold', .85, smooth=False) for i, a in enumerate(np.arange(16) * T / 16)]; k.ball((0, 0, .02), (.045, .045, .024), 'Emerald', 20, .6); k.block((0, 0, .045), (.008, .05, .006), 'Void', bev=.002, cell=.02, rough=0, chip=0); [k.ball((cos(a) * .081, sin(a) * .081, .014), .007, 'Gold', 7, .95) for a in np.arange(16) * T / 16]; k.ring((0, .125, .004), .018, .006, 'Gold', 14, 6, .7, look((1, 0, 0)))
    k.chain([(0, .085, .03), (.09, .13, .012), (.17, .2, .01), (.1, .29, .01), (-.06, .28, .01), (-.17, .2, .01), (-.09, .12, .012), (0, .085, .03)], .034, .021, .0042, 'Gold', 5, 12, 0)
@piece('loot')
def loot_helmet(k): k.reach = .25; helmet(k, (0, .03, .03), 1.2, (-9, 6, -10), horns=True)
@piece('loot')
def loot_chest_armour(k): k.reach = .25; breastplate(k, (0, .1, .1), .78, (-42, 0, -8))
@piece('loot')
def loot_gloves(k):
    """a pair of plated gauntlets"""
    k.reach = .25
    for q, at, r in ((1, (-.1, 0, .05), 12), (-1, (.11, -.03, .05), -16)):
        with k.at(at, (0, 0, r), (q, 1, 1)):
            k.lathe([(.075, .0), (.08, .008), (.066, .05), (.052, .11), (.047, .15)], (0, .17, 0), 'Steel', 22, .5, rot=(90, 0, 0)); k.ring((0, .168, 0), .077, .007, 'Gold', 24, 6, .7, eul((90, 0, 0))); [k.ring((0, y, 0), r_, .0055, 'Gold', 22, 5, .6, eul((90, 0, 0))) for y, r_ in ((.1, .059), (.045, .052))]; k.lathe([(.07, 0), (.001, .002)], (0, .165, 0), 'Void', 16, 0, rot=(-90, 0, 0)); k.ball((0, -.035, -.004), (.058, .068, .036), 'Leather', 16, .5)
            for i in range(4): k.lathe([(.056, -.016), (.058, -.004), (.05, .01), (.044, .012)], (0, .015 - .027 * i, .004), 'Steel', 16, .85 - .15 * i, rot=(80, 0, 0), a0=0, a1=pi)
            for i in range(4):
                x = -.039 + .026 * i; L = (.075, .09, .086, .066)[i]; p = spline([(x, -.085, .006), (x * 1.15, -.085 - L * .5, .012), (x * 1.2, -.085 - L * .85, -.008), (x * 1.2, -.085 - L, -.03)], 9); k.tube(p, [.013, .0135, .013, .0125, .0125, .012, .0115, .01, .005], 'Leather', 8, .5); [k.ball(p[j] + (0, 0, .005), (.0145, .015, .0125), 'Steel', 8, .5 + .1 * j) for j in (1, 3, 5)]; k.ball((x, -.082, .02), .012, 'Gold', 8, .8)
            k.tube(spline([(.05, -.01, -.005), (.085, -.045, .0), (.088, -.085, -.01)], 7), [.018, .017, .016, .015, .014, .012, .006], 'Leather', 8, .5); k.ball((.082, -.04, .008), (.018, .02, .013), 'Steel', 8)
@piece('loot')
def loot_boots(k):
    """a pair of tall boots, buckles, one fell over"""
    k.reach = .25
    for q, at, r in ((1, (-.09, 0, 0), (0, 0, 14)), (-1, (.1, -.02, 0), (0, 0, -12))):
        with k.at(at, r, (q, 1, 1)):
            ctr = spline([(0, .05, .36), (0, .055, .26), (0, .05, .16), (0, .035, .085), (0, -.05, .055), (0, -.13, .042), (0, -.175, .035)], 22); rr = np.interp(np.linspace(0, 1, 22), [0, .3, .5, .62, .8, .93, 1], [.068, .06, .05, .053, .045, .036, .012]) * (1 + .03 * np.sin(np.arange(22) * 1.9)); k.tube(ctr, rr, 'Leather', 16, .55, up=(1, 0, 0)); u = np.linspace(-1, 1, 18); y = -.055 + u * .13; w = .042 * np.sqrt(np.clip(1 - np.abs(u) ** 3, 0, 1)) + .004; k.net(np.stack([np.stack([s * w, y, y * 0 + z], 1) for s, z in ((-1.1, 0), (-1.15, .02), (-.6, .024), (.6, .024), (1.15, .02), (1.1, 0))], 1), 'Bark', g=.15, flip=True); k.block((0, .06, .012), (.075, .055, .03), 'Bark', bev=.006, cell=.03, rough=.001, g=.1)
            k.ring((0, .05, .36), .072, .014, 'Linen', 24, 7, .7, wob=.05); k.lathe([(.062, 0), (.001, .001)], (0, .05, .362), 'Void', 16, 0); [(k.ring((0, .053, z), a, .011, 'Leather', 22, 6, .95, flat=.5), k.ring((-.0, .053 - a - .006, z), .015, .004, 'Gold', 12, 5, .8, look((0, 1, 0)))) for z, a in ((.29, .064), (.2, .057), (.125, .055))]; k.ball((0, -.135, .045), (.044, .05, .034), 'Steel', 14, .6); k.rivets([(x * .03, -.105 - .01 * (x == 0), .076 - .008 * abs(x)) for x in (-1, 0, 1)], .006, 'Gold', (0, 0, 1)); [k.block((0, .053 - .062 + .0, .06), (.001, .001, .001), 'Leather')] if False else None
@piece('loot')
def loot_belt(k):
    """rolled belt with a big buckle and a pouch"""
    k.reach = .25; t = np.linspace(0, 1, 90); a = t * T * 1.75 + .9; r = .1 + .075 * t; q = np.stack([np.cos(a) * r, np.sin(a) * r, 0 * t], 1); e = np.array([q[-1] + unit(q[-1] - q[-2]) * d + (0, 0, 0) for d in np.linspace(.01, .17, 12)]); q = np.concatenate([q, e]); n = np.stack([np.gradient(q[:, 1]), -np.gradient(q[:, 0]), q[:, 0] * 0], 1); n = unit(n); W = .036; lift = .045 + .006 * np.sin(np.arange(len(q)) * .3); P = np.stack([q + n * d + np.stack([lift * 0, lift * 0, lift + z], 1) for d, z in ((-.005, -W), (.005, -W), (.007, 0), (.005, W), (-.005, W), (-.007, 0))], 1); k.net(P, 'Leather', False, True, g=.6); [k.tube(q[2:-1] + n[2:-1] * .0075 + np.stack([lift[2:-1] * 0, lift[2:-1] * 0, lift[2:-1] + z], 1), .002, 'Gold', 4, .6) for z in (-.026, .026)]; [k.rivets([q[i] + n[i] * .007 + (0, 0, lift[i])], .009, 'Gold', n[i], 8) for i in range(6, len(q) - 14, 5)]
    d = unit(q[-1] - q[-3]); c = q[-1] + d * .03 + (0, 0, .05); sd = np.cross(d, A(0, 0, 1)); sd = sd * (1 if sd[1] < 0 else -1); y_ = unit(A(0, 0, .55) - sd * .85); m = np.stack([d, y_, np.cross(d, y_)], 1); f = np.arange(40) * T / 40; s = np.stack([np.sign(np.cos(f)) * np.abs(np.cos(f)) ** .5 * .052, np.sign(np.sin(f)) * np.abs(np.sin(f)) ** .5 * .056, f * 0], 1); k.tube(s @ m.T + c, .0105, 'Gold', 9, .7, closed=True); k.tube([c - d * .05, c + d * .055], .006, 'Gold', 7, .9); [k.gem(c + m @ A(x * .052, y * .055, 0) - m[:, 2] * -.012 * 0 + m[:, 2] * z, .013, 'Ruby', 6, look(m[:, 2] * np.sign(z)), .5) for x in (-1, 1) for y in (-1, 1) for z in (-.01, .01)]
    k.ball((-.17, .085, .055), (.05, .038, .052), 'Leather', 16, .3); k.ball((-.178, .085, .08), (.053, .042, .035), 'Leather', 16, .8); k.ball((-.226, .085, .06), .011, 'Gold', 8)
@piece('loot')
def loot_shield(k): k.reach = .25; shield(k, (0, .02, .1), .5, (20, -8, 0), 'ClothA'); k.rock((.02, .17, .05), (.07, .06, .055), 'Stone', 2, rot=(0, 0, 20))
@piece('loot')
def loot_coins(k):
    """a small purse that fell open"""
    k.reach = .2; R = k.r; P = [(R.gauss(0, .075), R.gauss(-.05, .06)) for _ in range(46)]; Q = np.array([(x, y, .008 + .075 * math.exp(-((x / .07) ** 2 + ((y + .05) / .06) ** 2)) * R.uniform(.3, 1)) for x, y in P] + [(cos(a) * .19 * q, -.03 + sin(a) * .17 * q, .007) for a, q in [(i * 2.4, .75 + .3 * R.random()) for i in range(10)]]); N = np.array([(R.gauss(0, .4), R.gauss(0, .4), 1) for _ in P] + [(0, 0, 1)] * 10); k.coins(Q, N, .036, n=16, thick=.17); k.coins(Q + unit(N) * .0045, N, .013, n=8, thick=.25)
    with k.at((.02, .13, .075), (62, 0, -14)): k.lathe([(.001, -.09), (.06, -.085), (.1, -.05), (.105, .0), (.08, .05), (.046, .085), (.043, .095), (.07, .13), (.062, .13), (.036, .095), (.001, .08)], m='Leather', n=30, g=.6, wob=lambda a, z: 1 + (.03 + .09 * (z > .06)) * np.cos(a * 9)); k.ring((0, 0, .09), .046, .008, 'Gold', 22, 6, .7); [k.tube(spline([(.046, 0, .09), (.09, s * .02, .08), (.11, s * .05, .03)], 7), .0045, 'Gold', 5) for s in (-1, 1)]
@piece('loot')
def loot_gem(k):
    """a big cut stone with two small ones on a scrap of cloth"""
    k.reach = .25; x, y = np.meshgrid(np.linspace(-.2, .2, 19), np.linspace(-.17, .17, 17), indexing='ij'); r = np.hypot(x, y); k.net(np.stack([x + .012 * np.sin(y * 30), y + .012 * np.sin(x * 26), .01 + .009 * np.sin(x * 34 + y * 11) * ss(.03, .16, r) + .012 * nz(np.stack([x * 12, y * 12, x * 0], -1), 3).clip(0)], -1), 'ClothB', g=.5)
    def big(c, s, m, rot, n=10):
        a = np.arange(n) * T / n; rows = [(.001, -.95, 0), (.62, -.42, .5), (1, 0, 0), (1, .1, 0), (.74, .36, .5), (.48, .5, 0), (.001, .5, 0)]; P = np.stack([np.stack([np.cos(a + o * T / n) * q, np.sin(a + o * T / n) * q, a * 0 + z], 1) for q, z, o in rows], 1) @ eul(rot).T * s + c; f = strip(n, len(rows), True); t = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); w = P.reshape(-1, 3)[t].reshape(-1, 3); k.add(w, np.arange(len(w)).reshape(-1, 3), m, np.repeat([k.r.uniform(.05, 1) for _ in range(len(t))], 3), smooth=False)
    big((0, .01, .115), .125, 'Emerald', (34, 20, 0), 12); big((-.13, -.08, .05), .05, 'Ruby', (50, -10, 0), 8); big((.12, -.09, .045), .045, 'Sapphire', (-40, 30, 0), 8)
if __name__ == '__main__':
    G = F.GAME; F.main(MAKE, GROUPS, os.path.join(G, 'Assets', 'Game', 'Models', 'Home'), os.path.join(G, 'Temp', 'home'), dict(rooms=(11, .3), furniture=(9.5, .3), hearth=(9.5, .35), small=(5, .2), loot=(4.2, .12)), .45, 10000)
