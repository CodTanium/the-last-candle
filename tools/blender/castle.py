"""Highcandle, the castle of the old guard, south of Candlepeak (Blender 5.3, no window). Uses the kit of fortress.py: hewn blocks, names of materials, baked shade in the colour attribute.
Pale limestone, blue slate, gold and coloured glass: the cool answer to the brown village. The camera always looks north, so every piece has its best side at the front (-Y).
  blender -b -P tools/blender/castle.py -- [names | group names] [--draft] [--pic]
Out: src/game/Assets/Game/Models/Castle/<name>.fbx, pictures in src/game/Temp/castle. All shapes are made here by code: own work, free to share."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
import inspect; exec(inspect.getsource(F.merlons).replace("'Trim'", "'Ashlar'"), F.__dict__)   # caps of the teeth in our own stone
from fortress import A, T, pi, cos, sin, rad, nz, fbm, ss, spline, look, eul, unit, corbels, merlons, bend_round, flame, rope, GAME
F.LOOK.update(Slab=((.62, .66, .74), (.98, 1, 1.04), 'Marble006', .16, .5, 0), SlabWarm=((.7, .64, .56), (1.05, .98, .88), 'Marble006', .2, .5, 0), Limestone=((.78, .81, .88), (1.34, 1.35, 1.37), 'Rock030', .32, .2, 0), Ashlar=((.86, .84, .82), (1.45, 1.40, 1.32), 'Rock030', .4, .24, 0), RoofBlue=((.10, .19, .40), (.24, .40, .68), 'Rock030', .8, .42, 0),
    GlassBlue=((.08, .30, 1), (.35, .75, 1), None, 1, 0, 1.4), GlassRose=((1, .10, .32), (1, .45, .55), None, 1, 0, 1.4), GlassGold=((1, .45, .10), (1, .80, .38), None, 1, 0, 1.5), BannerBlue=((.05, .09, .30), (.10, .18, .48), None, 1, .08, 0), Rose=((.55, .03, .12), (.95, .22, .34), None, 1, .2, 0), Hedge=((.05, .15, .05), (.17, .32, .09), None, 1, .15, 0))
F.SOFT.update(BannerBlue=.4, Hedge=.3, Rose=.5, GlassBlue=1, GlassRose=1, GlassGold=1)
MAKE = {}; GROUPS = {}
def piece(group, tris=60000):
    def d(f):
        def g(k): k.limit = tris; k.reach = 3.0; f(k)
        MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
L, S = 'Limestone', 'Ashlar'; BIG = dict(cells=(.6, .6, .5), chip=.7, rough=.014, bev=.05)

# ------------------------------------------------------------------ gothic words
def half(z, w, spring, R):
    """half the width of a pointed arch at height z"""
    if z < spring: return w
    q = R * R - (z - spring) ** 2; return max(0, w - R + math.sqrt(q)) if q > 0 else 0
def apex(w, spring, R): return spring + math.sqrt(max(0, R * R - (R - w) ** 2))
def gap(x, w, z0, spring, R, more=.06): return lambda z: [(x - q - more, x + q + more)] if z > z0 and (q := half(z, w, spring, R)) > .08 else []
def gaps(*g): return lambda z: sorted(sum([f(z) for f in g], []))
def arch(k, c, w, R, thick, deep, n=7, m=S, **kw):
    """the stones of a pointed arch; c = middle of its foot line at spring height, front at c.y"""
    c = np.asarray(c, float); a1 = math.acos((R - w) / R); kw = dict(dict(chip=.8, bev=.04, cell=.22), **kw)
    for q in (-1, 1):
        for i in range(n):
            a = a1 * (i + .5) / n; x = w - R + cos(a) * (R + thick / 2); z = sin(a) * (R + thick / 2); t = A(-sin(a) * q, 0, cos(a)); o = A(cos(a) * q, 0, sin(a)); k.block(c + (q * x, deep / 2 + k.r.uniform(-.012, .012), z), (a1 * (R + thick / 2) / n - .015, deep, thick), m, turn=np.stack([t, np.cross(o, t), o], 1), **kw)
    k.block(c + (0, deep / 2 - .06, apex(w, 0, R) + thick * .55), (thick * .9, deep + .14, thick * 1.5), m, chip=1, bev=.05, cell=.2)
def moulding(k, c, w, R, r, m=S, n=22, foot=0.0):
    """a thin round bar that follows the arch (foot = how far it runs down)"""
    c = np.asarray(c, float); a1 = math.acos((R - w) / R); a = np.linspace(0, a1, n); p = np.stack([w - R + np.cos(a) * R, a * 0, np.sin(a) * R], 1); l = np.concatenate([[(-w, 0, -foot)] if foot else np.zeros((0, 3)), p * (-1, 1, 1), p[::-1][1:], [(w, 0, -foot)] if foot else np.zeros((0, 3))]); k.tube(l + c, r, m, 7, .7)
GL = ('GlassBlue', 'GlassRose', 'GlassGold')
def lancet(k, x, z0, spring, w, y, R=None, glass='GlassGold', sill=True, deep=.6, frame=.24, bars=True):
    """a tall window: worked frame, coloured glass in lead, a sill. Its hole is gap(x, w, z0, spring, R)"""
    R = R or w * 1.7; top = apex(w, spring, R); arch(k, (x, y - .08, spring), w, R, frame, deep, max(3, int(R * 2.2))); n = max(1, int((spring - z0) / .7)); h = (spring - z0) / n
    [k.block((x + q * (w + frame / 2), y - .08 + deep / 2, z0 + h * (i + .5)), (frame + .07 * (i % 2), deep, h - .015), S, chip=.6, bev=.035, cell=.3) for q in (-1, 1) for i in range(n)]
    if sill: k.block((x, y - .02, z0 - .11), (w * 2 + frame * 2 + .3, deep + .3, .2), S, chip=1, bev=.05, cell=.3, rot=(4, 0, 0))
    moulding(k, (x, y + .16, spring), w - .03, R - .03, .035, 'Iron', 12, spring - z0); rows = max(3, int((top - z0) / max(.32, w * .5))); g = y + deep * .55
    for i in range(rows):
        a = z0 + (top - z0) * i / rows; b = z0 + (top - z0) * (i + 1) / rows; wa, wb = half(a, w, spring, R), half(b, w, spring, R) + .001; col = max(2, int(w * 2 / .3))
        for j in range(col): u0, u1 = j / col * 2 - 1, (j + 1) / col * 2 - 1; m = glass if (i * 3 + j * 5) % 7 else GL[(i + j) % 3]; k.add([(x + u0 * wa, g, a), (x + u1 * wa, g, a), (x + u1 * wb, g, b), (x + u0 * wb, g, b)], [(0, 1, 2, 3)], m, k.r.uniform(.25, 1), smooth=False)
        k.box((x, g - .03, a), (wa * 2, .04, .035), 'Iron', g=.4)
    if bars: [k.tube([(x + u * w, g - .03, z0), (x + u * w, g - .03, spring + (top - spring) * (.92 if u == 0 else .5))], .035 if u == 0 else .02, S if u == 0 else 'Iron', 6, .7) for u in ((0, -.5, .5) if w > .5 else (0,))]
def rose(k, c, R, petals=12):
    """the rose window: stone wheel, two rings of petals, coloured glass"""
    c = np.asarray(c, float); turn = eul((90, 0, 0)); g = lambda r, a, y=.0: c + (cos(a) * r, y, sin(a) * r)
    for r0, r1, t, d in ((R, R + .42, S, .75), (R + .42, R + .7, L, .5)): n = int(T * r1 / .8); k.wedge_ring(c + (0, -.18, 0), r0, r1, d, n, t, 0, T, chip=.6, cell=.24, bev=.04)
    for r, q in ((R - .02, .1), (R * .62, .09), (R * .24, .09), (R * .3, .04)): k.ring(c, r, q, S, 56, 8, .7, turn)
    for i in range(petals):
        a = T * i / petals; b = a + T / petals / 2; k.tube([g(R * .24, a), g(R * .62, a)], .07, S, 7, .8); k.tube([g(R * .62, a), g(R, a)], .06, S, 7, .7); k.ring(g(R * .82, b), R * .145, .055, S, 18, 6, .8, turn); k.ring(g(R * .52, b), R * .088, .04, S, 14, 6, .8, turn)
        for r0, r1, m in ((R * .24, R * .44, 'GlassGold'), (R * .44, R * .62, 'GlassBlue' if i % 2 else 'GlassRose'), (R * .62, R * .8, 'GlassBlue'), (R * .8, R, 'GlassRose' if i % 3 == 0 else 'GlassBlue')):
            for h in range(2): p0, p1 = a + T / petals * h / 2, a + T / petals * (h + 1) / 2; k.add([g(r0, p0, .1), g(r0, p1, .1), g(r1, p1, .1), g(r1, p0, .1)], [(0, 3, 2, 1)], m, k.r.uniform(.3, 1), smooth=False)
        [k.ball(g(R * .62, a, -.05), .09, 'Gold', 8, .8)]
    for i in range(16): p0, p1 = T * i / 16, T * (i + 1) / 16; k.add([g(.001, p0, .1), g(R * .24, p1, .1), g(R * .24, p0, .1)], [(0, 1, 2)], 'GlassGold', .9, smooth=False)
    k.ball(c + (0, -.02, 0), R * .09, 'Gold', 14, .8)
def finial(k, at, s=1.0, m='Gold'):
    with k.at(at, size=s): k.lathe([(.16, 0), (.2, .08), (.09, .2), (.07, .36), (.2, .5), (.22, .6), (.12, .74), (.05, .9), (.09, 1.0), (.04, 1.12), (.012, 1.9), (.001, 1.92)], m=m, n=12, g=.75); [k.tube(spline([(cos(a) * .06, sin(a) * .06, .85), (cos(a) * .26, sin(a) * .26, .95), (cos(a) * .3, sin(a) * .3, 1.15), (cos(a) * .2, sin(a) * .2, 1.22)], 8), .024, m, 5, .7) for a in np.arange(4) * T / 4]
def pinnacle(k, at, h=3.4, w=.62):
    """a small stone spire with leaves on its edges"""
    with k.at(at):
        k.block((0, 0, h * .18), (w, w, h * .36), S, bev=.05, chip=1, cell=.3); k.block((0, 0, h * .38), (w * 1.35, w * 1.35, .16), S, bev=.05, chip=1, cell=.3); z0 = h * .4
        for i in range(4): a = i * pi / 2 + pi / 4; k.add([(cos(a) * w * .66, sin(a) * w * .66, z0), (cos(a + pi / 2) * w * .66, sin(a + pi / 2) * w * .66, z0), (0, 0, h)], [(0, 1, 2)], L, .6, smooth=False); [k.ball((cos(a) * w * .66 * (1 - t) * 1.12, sin(a) * w * .66 * (1 - t) * 1.12, z0 + (h - z0) * t), .075 * (1.25 - t), S, 7, .8, dent=None) for t in (.12, .32, .52, .72)]
        k.ball((0, 0, h + .02), .1, 'Gold', 9, .8)
def slates(k, prof, n=36, c=(0, 0, 0), a0=0.0, a1=T, row=.42, m='RoofBlue', facets=0):
    """a round (or many sided) roof of slates over a profile (r, z) from the eaves to the top"""
    p = np.asarray(prof, float); L_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); N = int(L_[-1] / row); c = np.asarray(c, float); fr = lambda a: 1 / math.cos((a + pi / facets) % (T / facets) - pi / facets) if facets else 1
    k.lathe([(max(.01, r - .06), z - .05) for r, z in prof], c, m, facets or 28, .05, smooth=False, a0=pi / facets if facets else 0, a1=T + (pi / facets if facets else 0), dark=.6)
    for j in range(N):
        s = (j + .1) * row; r, z = np.interp(s, L_, p[:, 0]), np.interp(s, L_, p[:, 1]); r2, z2 = np.interp(s + row * 1.35, L_, p[:, 0]), np.interp(s + row * 1.35, L_, p[:, 1]); cnt = max(6, int((a1 - a0) * max(r, .15) / .42)); g0 = .35 + .25 * sin(j * 1.7)
        for i in range(cnt):
            a = a0 + (a1 - a0) * (i + .5 * (j % 2)) / cnt; d = (a1 - a0) / cnt * .48; e = lambda q, rr, zz, up: (cos(q) * (rr + up) * fr(q), sin(q) * (rr + up) * fr(q), zz + up * .4); lift = .05 + k.r.uniform(0, .025); g = min(1, max(0, g0 + k.r.uniform(-.3, .4)))
            v = [e(a - d, r, z, lift), e(a + d, r, z, lift), e(a + d, r2, z2, .015), e(a - d, r2, z2, .015), e(a - d, r, z - .02, .0), e(a + d, r, z - .02, .0)]; k.add(np.array(v) + c, [(0, 1, 2, 3), (4, 5, 1, 0)], m, g, smooth=False)
def gable_roof(k, w, y0, y1, z0, z1, m='RoofBlue', over=.35):
    """two slopes of slates, ridge along y with gold"""
    n = int(math.hypot(w, z1 - z0) / .42); cy = int((y1 - y0) / .46)
    for q in (-1, 1):
        k.add([(q * (w + over), y0, z0 - .1), (q * (w + over), y1, z0 - .1), (0, y1, z1 - .06), (0, y0, z1 - .06)], [(0, 1, 2, 3)] if q > 0 else [(3, 2, 1, 0)], m, .05, smooth=False, dark=.6)
        for j in range(n):
            t0, t1 = j / n, min(1, (j + 1.4) / n); f = lambda t, up: (q * ((w + over) * (1 - t) + up * .7), z0 + (z1 - z0) * t + up)
            for i in range(cy): y = y0 + (i + .5 * (j % 2)) * (y1 - y0) / cy; d = (y1 - y0) / cy * .95; u = .05 + k.r.uniform(0, .03); (xa, za), (xb, zb), (xc, zc) = f(t0, u), f(t1, .01), f(t0, -.02); v = [(xa, y, za), (xa, min(y + d, y1), za), (xb, min(y + d, y1), zb), (xb, y, zb), (xc, y, zc), (xc, min(y + d, y1), zc)]; k.add(v, [(0, 1, 2, 3), (4, 5, 1, 0)] if q > 0 else [(3, 2, 1, 0), (0, 1, 5, 4)], m, min(1, max(0, .45 + .2 * sin(j * 1.3) + k.r.uniform(-.3, .35))), smooth=False)
    k.tube([(0, y0 - .1, z1 + .05), (0, y1 + .1, z1 + .05)], .12, 'Gold', 8, .6); y = y0 + .5
    while y < y1: k.tube([(0, y, z1 + .1), (0, y, z1 + .55)], [.05, .005], 'Gold', 6, .8); y += .8
def cresting(k, x0, x1, y, z, h=.7, m=S):
    """pierced stone railing: a row of small pointed arches"""
    n = max(1, round((x1 - x0) / .8)); d = (x1 - x0) / n; k.block(((x0 + x1) / 2, y, z + .07), (x1 - x0, .34, .14), m, bev=.03, cell=.5, chip=.5); k.block(((x0 + x1) / 2, y, z + h), (x1 - x0, .36, .15), m, bev=.05, cell=.4, chip=1.5)
    for i in range(n + 1): k.block((x0 + d * i, y, z + h / 2), (.13, .2, h - .2), m, bev=.03, cell=.3, chip=.3)
    for i in range(n): cx = x0 + d * (i + .5); moulding(k, (cx, y, z + h * .45), d / 2 - .06, d * .72, .04, m, 9, h * .3); k.ring((cx, y, z + h * .74), .07, .022, m, 10, 5, .7, eul((90, 0, 0)))
def niche_saint(k, at, h=2.6):
    """a robed stone figure under a small roof"""
    with k.at(at, size=h / 2.6):
        k.lathe([(.5, 0), (.55, .1), (.4, .22), (.42, .3)], m=S, n=10, g=.7); a = lambda a_, z: 1 + .09 * np.sin(a_ * 9 + z * 1.5) * (z < 1.7); k.lathe([(.33, .3), (.36, .4), (.27, 1.0), (.24, 1.35), (.31, 1.72), (.27, 1.9), (.1, 1.98), (.01, 1.99)], m=L, n=30, g=.75, wob=a); k.ball((0, -.03, 2.13), (.13, .15, .17), L, 12, .85); k.lathe([(.2, 1.98), (.21, 2.12), (.15, 2.32), (.02, 2.42)], (0, .04, 0), L, 14, .55); [k.tube(spline([(x * .27, 0, 1.75), (x * .33, -.1, 1.4), (x * .1, -.31, 1.32)], 7), .085, L, 8, .65) for x in (-1, 1)]
        k.tube([(0, -.33, .45), (0, -.33, 1.62)], .03, 'Gold', 6, .7); k.tube([(-.15, -.33, 1.42), (.15, -.33, 1.42)], .03, 'Gold', 6, .7)
def shieldarms(k, at, s=1.0):
    """the arms of the old guard: a candle between two wings"""
    with k.at(at, size=s):
        t = np.linspace(0, 1, 9); w = np.interp(t, [0, .45, .8, 1], [.75, .72, .4, .02]); pts = [(x, .0, .8 - 1.7 * q) for q, x in zip(t, w)] + [(-x, 0, .8 - 1.7 * q) for q, x in list(zip(t, w))[::-1]]; n = len(pts); k.add(pts + [(x * .9, -.16, z * .9) for x, _, z in pts], [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)], 'Gold', .6, smooth=False); k.add([(x * .9, -.16, z * .9) for x, _, z in pts], [tuple(range(n))], 'BannerBlue', .5, smooth=False)
        k.tube([(0, -.2, -.45), (0, -.2, .22)], .1, 'Gold', 9, .9); k.tube(spline([(0, -.2, .24), (.05, -.2, .36), (0, -.2, .58)], 6), [.05, .1, .09, .06, .03, .002], 'GlassGold', 8, .9); [k.tube(spline([(x * .12, -.18, -.2), (x * (.4 + .04 * i), -.18, -.05 + .16 * i), (x * (.62 - .03 * i), -.18, .1 + .17 * i)], 7), np.linspace(.06, .012, 7), 'Gold', 6, .8) for x in (-1, 1) for i in range(3)]
def shaft(k, at, h, r=.16, m=S):
    with k.at(at): k.lathe([(r * 2, 0), (r * 2, .12), (r * 1.4, .22), (r * 1.55, .3), (r, .38), (r, h - .42), (r * 1.2, h - .38), (r * 1.1, h - .3), (r * 1.9, h - .06), (r * 2, 0 + h)], m=m, n=12, g=.65)
def wall_blocks(k, x0, x1, z0, z1, y, hole=None, m=L, course=.8, deep=.6, **kw): k.rows(x0, x1, z0, z1, y, deep, m, course, 1.9, hole=hole, b=lambda x, z: max(0, .22 - z * .03), out=.018, gap=.022, **{**BIG, **kw})

# ------------------------------------------------------------------ walls
@piece('walls', 26000)
def cs_wall(k):
    """8 m of the great wall, 9 m high: two tall blind arches, windows in them, a crown"""
    X = (-2, 2); ho = gaps(*[gap(x, .52, 3.0, 5.0, 1.0) for x in X]); wall_blocks(k, -4, 4, 0, 1.4, -1.35, deep=.9, course=.7); k.rows(-4, 4, 1.4, 1.65, -1.22, .7, S, .25, 6, bev=.07, cells=(.6, .6, .2)); wall_blocks(k, -4, 4, 1.65, 8.0, -.75, ho); k.box((0, .35, 4.0), (8, 1.4, 8.0), L, g=.08, dark=.7)
    for x in X: lancet(k, x, 3.0, 5.0, .52, -.75, 1.0); moulding(k, (x, -.86, 5.2), 1.45, 2.3, .1, S, 20, 3.5); moulding(k, (x, -.8, 5.2), 1.62, 2.5, .06, L, 20, 3.5)
    for x in (-4, 0, 4): k.block((x, -1.0, 3.4), (.7, .8, 3.6), S, bev=.05, chip=1.5, cell=.5); k.block((x, -.95, 6.2), (.56, .6, 2.2), S, bev=.05, chip=1, cell=.5); k.block((x, -1.1, 5.3), (.8, .9, .24), S, bev=.08, cell=.3, rot=(12, 0, 0))
    corbels(k, [-3.7 + .67 * i for i in range(12)], -.75, 7.55, .4, S); k.rows(-4, 4, 8.06, 8.3, -1.22, 1.0, S, .24, 5, bev=.06, cells=(.6, .5, .2)); k.rows(-4, 4, 8.3, 8.75, -1.16, .5, L, .45, 2.4, skip='', cells=(.6, .4, .4)); merlons(k, (-3.2, -1.6, 0, 1.6, 3.2), .92, 8.75, 1.1, -1.16, .5, L, .04); k.box((0, .1, 8.16), (8, 1.8, .24), S, g=.4)
@piece('walls', 12000)
def cs_rail(k):
    """4 m balustrade, 1.15 m high"""
    k.block((0, 0, .12), (4, .62, .24), L, bev=.05, cell=.4, chip=2); cresting(k, -1.72, 1.72, 0, .22, .86)
    for x in (-2, 2): k.block((x, 0, .62), (.52, .56, 1.24), S, bev=.05, chip=1.5, cell=.3); k.block((x, 0, 1.3), (.68, .72, .16), S, bev=.06, chip=1.5, cell=.25); k.lathe([(.2, 1.38), (.12, 1.46), (.24, 1.6), (.27, 1.76), (.18, 1.93), (.04, 2.02), (.01, 2.1)], (x, 0, 0), S, 14, .8)
@piece('walls', 24000)
def cs_deep(k):
    """8 m x 14 m under a terrace: a strong foot, a deep arch, buttresses. Its top is at 0"""
    k.low = -14; ho = gap(0, 2.0, -13, -7.0, 3.0, .1); z0 = -14
    k.rows(-4, 4, z0, -.5, -.6, .8, L, 1.0, 1.7, hole=ho, b=.3, out=.04, gap=.03, cells=(.8, .8, .6), chip=.9); arch(k, (0, -.72, -7), 2.0, 3.0, .5, .9, 8); k.box((0, 1.6, -7), (8, .4, 14), L, g=.05, dark=.35)
    for x in (-1, 1): k.add([(x * 2.1, .1, -14), (x * 2.1, 1.5, -14), (x * 2.1, 1.5, -7), (x * 2.1, .1, -7)], [(0, 1, 2, 3)] if x < 0 else [(3, 2, 1, 0)], L, .2, dark=.6)
    for x in (-4, 4): [k.block((x, -1.0 - .45 * i, z0 + 2.2 * (3 - i)), (1.3, 1.6 + .9 * i, 4.4 * (3 - i)), L if i % 2 else S, bev=.08, chip=3, cell=.9, b=.3) for i in range(3)]
    k.rows(-4, 4, -.5, -.05, -.95, 1.2, S, .45, 4, bev=.09, cells=(.7, .5, .3)); corbels(k, [-3.6 + .8 * i for i in range(10)], -.6, -1.05, .3, S)
@piece('walls', 22000)
def cs_low(k):
    """8 m of the wall under the court, 6 m high: a blind arch with a lion that spits water. Its top is at 0"""
    k.low = -6; ho = gap(0, 1.7, -7, -3.2, 2.3, .1); k.rows(-4, 4, -6, -5.0, -.85, .9, L, 1.0, 2, hole=ho, **{**BIG, 'cells': (.7, .6, .5)}); k.rows(-4, 4, -5.0, -.5, -.6, .7, L, .8, 1.9, hole=ho, b=.12, **BIG); k.box((0, .5, -3), (8, .5, 6), L, g=.1, dark=.6); arch(k, (0, -.8, -3.2), 1.7, 2.3, .34, .7, 8); [shaft(k, (x * 1.95, -.85, -6), 2.8, .16) for x in (-1, 1)]; moulding(k, (0, -.85, -3.2), 2.2, 2.8, .09, 'Gold', 22)
    for x in (-4, 4): [k.block((x, -.95 - .3 * i, -6 + h / 2), (1.1, .9 + .6 * i, h), S if i == 0 else L, bev=.08, chip=2, cell=.7) for i, h in enumerate((5.6, 3.4))]
    k.rows(-4, 4, -.5, -.05, -.95, 1.3, S, .45, 4, bev=.09, cells=(.7, .5, .3)); corbels(k, [-3.6 + .8 * i for i in range(10)], -.6, -1.05, .3, S)
    def f(q): q.ball((0, 0, 0), (.62, .35, .62), S, 20); q.ball((0, -.22, .02), (.38, .3, .4), S, 18); q.tube([(0, -.4, -.05), (0, -.62, -.1)], [.24, .2], S, 12); [q.tube([(cos(a) * .4, -.05, sin(a) * .4), (cos(a) * .78, -.02, sin(a) * .78)], [.16, .05], S, 7) for a in np.arange(13) * T / 13]; [q.ball((x * .17, -.48, .12), .08, S, 8) for x in (-1, 1)]; q.ball((0, -.62, -.28), (.17, .14, .1), S, 10)
    with k.at((0, .1, -3.0), size=1.15): k.sculpt(f, .035, S, 4500, 2, g=.8); k.ball((0, -.66, -.17), (.12, .1, .07), 'Void', 9, 0)
    k.lathe([(1.35, -6), (1.4, -5.8), (1.3, -5.7), (1.35, -5.15), (1.5, -5.05), (1.5, -4.95), (1.25, -4.95), (1.2, -5.5), (.01, -5.5)], (0, -.9, 0), S, 30, .65)
@piece('walls', 26000)
def cs_arcade(k):
    """4 m of a covered walk: a pointed arch on paired shafts, a vault behind it, a slate roof"""
    w, R, sp = 1.55, 2.3, 2.6; k.block((0, .1, .2), (4, .9, .4), L, bev=.05, cell=.5, chip=1.5); ho = gap(0, w, 0, sp, R, .1); k.rows(-2, 2, sp, 5.6, -.2, .5, L, .6, 1.8, hole=ho, **{**BIG, 'cells': (.4, .5, .35)}); arch(k, (0, -.3, sp), w, R, .3, .62, 7); moulding(k, (0, -.34, sp), w + .34, R + .34, .06, S, 18)
    for x in (-1, 1): [shaft(k, (x * (w + .22 + .2 * j), -.05 + .24 * (j == 0), .4), sp - .4, .11) for j in (0, 1)]; k.block((x * 1.9, .05, sp + .05), (.62, .9, .16), S, bev=.04, cell=.3)
    # tracery in the arch: two small arches and a flower
    for x in (-1, 1): moulding(k, (x * w / 2, 0, sp), w / 2, w * .75, .06, S, 12)
    shaft(k, (0, 0, .4), sp - .35, .08); k.ring((0, 0, sp + 1.2), .42, .06, S, 22, 7, .8, eul((90, 0, 0))); [k.ring((cos(a) * .2, 0, sp + 1.2 + sin(a) * .2), .15, .035, S, 12, 5, .8, eul((90, 0, 0))) for a in np.arange(4) * T / 4 + pi / 4]
    k.box((0, 3.6, 2.8), (4, .3, 5.6), L, g=.25, dark=.7); moulding(k, (0, 3.4, sp), w, R, .09, S, 16, sp - .4); k.block((0, 1.7, .12), (4, 3.4, .24), 'Slab', bev=.02, cell=.9)
    k.rows(-2, 2, 5.6, 5.85, -.5, .9, S, .25, 5, bev=.06, cells=(.5, .4, .2)); n = 11
    for j in range(n):
        y0, z0 = -.62 + 4.3 * j / n, 5.85 + 2.2 * j / n; y1, z1 = y0 + 4.3 * 1.4 / n, z0 + 2.2 * 1.4 / n
        for i in range(9): x = -2 + 4 / 9 * (i + .5 * (j % 2)); x2 = min(2, x + .42); k.add([(x, y0, z0 + .06), (x2, y0, z0 + .06), (x2, y1, z1 + .01), (x, y1, z1 + .01), (x, y0, z0), (x2, y0, z0)], [(0, 1, 2, 3), (4, 5, 1, 0)], 'RoofBlue', k.r.uniform(.1, .9), smooth=False)

# ------------------------------------------------------------------ towers
def crown(k, R, z, n, out=.5, teeth=True):
    Rc = R + out
    with k.at(bend=bend_round(Rc)):
        W = pi * Rc; corbels(k, [-W + 2 * W * (i + .5) / n for i in range(n)], .48, z, .5, S); k.rows(-W, W, z + .53, z + .78, -.05, 1.2, S, .25, 4.5, bev=.06, cells=(.5, .7, .2))
        if teeth: k.rows(-W, W, z + .78, z + 1.35, 0, .45, L, .57, 2.3, skip='', cells=(.5, .5, .4)); m = n // 2; merlons(k, [-W + 2 * W * (i + .5) / m for i in range(m)], 1.15, z + 1.35, 1.15, 0, .45, L, .03)
@piece('towers', 60000)
def cs_tower(k):
    """round tower, 4 m radius: wall to 17 m, roof to 31 m"""
    R = 4.0; H = 17.0; win = [(a, z) for z, l in ((4.2, (-.5, .5)), (8.4, (0, -1.05, 1.05)), (12.6, (-.5, .5, 1.6, -1.6))) for a in l]; ho = gaps(*[gap(R * a, .42, z, z + 1.7, .8) for a, z in win])
    with k.at(bend=bend_round(R + .45)): W = pi * (R + .45); wall_blocks(k, -W, W, 0, 1.8, 0, course=.9, deep=.8)
    with k.at(bend=bend_round(R + .25)): W = pi * (R + .25); [k.rows(-W, W, z, z + .28, 0, .6, S, .28, 5, bev=.08, cells=(.6, .6, .2)) for z in (1.8, 7.0, 11.4, 15.6)]
    with k.at(bend=bend_round(R)): W = pi * R; wall_blocks(k, -W, W, 2.08, H, 0, ho, deep=.5); [lancet(k, R * a, z, z + 1.7, .42, 0, .8, glass=GL[2] if j % 3 else GL[0], bars=False) for j, (a, z) in enumerate(win)]; [moulding(k, (R * a, -.12, z + 1.75), .85, 1.35, .07, S, 14, 1.9) for a, z in win]
    k.lathe([(R - .1, 0), (R - .1, H + .6), (0, H + .6)], m=L, n=36, g=.08, dark=.6); crown(k, R, H - .3, 28)
    # eight ribs up the wall
    for i in range(8): a = i * T / 8 + T / 16; k.tube([(cos(a) * (R + .05), sin(a) * (R + .05), 1.8), (cos(a) * (R + .05), sin(a) * (R + .05), H - .3)], .17, S, 7, .7)
    r0 = 3.75; slates(k, [(r0 + .3, H + 1.9), (r0 - .25, H + 2.6), (r0 * .74, H + 4.6), (r0 * .46, H + 7.6), (r0 * .2, H + 11), (.06, H + 13.6)]); k.lathe([(r0 + .25, H + 1.2), (r0 + .42, H + 1.7), (r0 + .3, H + 1.9)], m=S, n=32, g=.6); finial(k, (0, 0, H + 13.3), 1.35)
    for a in (-pi / 2, -pi / 2 + 1.25, -pi / 2 - 1.25):   # small lit windows in the roof
        with k.at((cos(a) * 2.75, sin(a) * 2.75, H + 3.1), (0, 0, math.degrees(a) + 90)): k.box((0, .5, .6), (1.0, 1.4, 1.3), S, g=.5); lancet(k, 0, .1, .85, .3, -.22, .5, 'GlassGold', False, .2, .12, False); [k.add([(q * .75, -.45, 1.05), (q * .75, 1.6, 1.05), (0, 1.6, 2.0), (0, -.45, 2.0)], [(0, 1, 2, 3)] if q > 0 else [(3, 2, 1, 0)], 'RoofBlue', .5, smooth=False) for q in (-1, 1)]; k.tube([(-.75, -.45, 1.05), (0, -.45, 2.0), (.75, -.45, 1.05)], .06, 'Gold', 6, .7); finial(k, (0, -.45, 2.0), .4)
@piece('towers', 60000)
def cs_spire(k):
    """slim eight-sided tower with an open lantern where a candle burns: 30 m of wall and light, 45 m in all"""
    R = 2.3; H = 21.0
    for i in range(8):
        w = R * math.tan(pi / 8); win = [(z, z + 2.3) for z in ((4.0, 10.0, 16.0) if i % 2 == 0 else (7.0, 13.0))]; ho = gaps(*[gap(0, .34, a, b, .7) for a, b in win])
        with k.at(rot=(0, 0, 45 * i)):
            wall_blocks(k, -w - .1, w + .1, 0, 1.5, -R - .3, deep=.6, course=.75); k.rows(-w, w, 1.5, H, -R, .45, L, .75, 1.7, hole=ho, b=.05, out=.015, **BIG); [lancet(k, 0, a, b, .34, -R, .7, glass=GL[i % 2 * 2], bars=False, frame=.18) for a, b in win]; [k.rows(-w - .08, w + .08, z, z + .22, -R - .14, .5, S, .22, 6, bev=.06, cells=(.5, .5, .2)) for z in (1.5, 6.4, 12.4, 18.4)]
            corbels(k, (-.55, 0, .55), -R, H - .5, .45, S); k.rows(-w - .28, w + .28, H, H + .28, -R - .5, 1.0, S, .28, 5, bev=.06); cresting(k, -w - .2, w + .2, -R - .32, H + .28, .8)
            # the lantern: arches all round
            r = 1.75; q = r * math.tan(pi / 8); arch(k, (0, -r, H + 3.4), q - .16, .95, .2, .4, 4); shaft(k, (-q, -r + .05, H + .28), 3.1, .12); k.rows(-q, q, H + 4.4, H + 5.0, -r, .4, L, .6, 2, cells=(.4, .4, .3)); k.rows(-q - .1, q + .1, H + 5.0, H + 5.25, -r - .2, .6, S, .25, 5)
        a = i * T / 8 + T / 16; k.tube([(cos(a) * R / cos(pi / 8), sin(a) * R / cos(pi / 8), 0), (cos(a) * R / cos(pi / 8), sin(a) * R / cos(pi / 8), H)], .13, S, 7, .75); pinnacle(k, (cos(a) * 2.75, sin(a) * 2.75, H + .3), 2.6, .4)
    k.lathe([(R - .1, 0), (R - .1, H + .28), (0, H + .28)], m=L, n=8, g=.08, a0=pi / 8, a1=T + pi / 8, smooth=False, dark=.6)
    k.lathe([(.75, H + .3), (.8, H + .5), (.55, H + .6), (.52, H + 2.3), (.4, H + 2.4), (.01, H + 2.35)], m='Wax', n=18, g=.8); flame(k, (0, 0, H + 2.3), 1.9, .9)
    slates(k, [(2.15, H + 5.2), (1.75, H + 6.0), (1.2, H + 8.8), (.7, H + 13), (.28, H + 17.5), (.05, H + 21)], facets=8, row=.45); finial(k, (0, 0, H + 20.8), 1.3)
    for i in range(8):
        a = i * T / 8 + T / 16; [k.ball((cos(a) * r / cos(pi / 8), sin(a) * r / cos(pi / 8), z), .13, 'Gold', 7, .8) for r, z in ((1.5, H + 7.4), (1.05, H + 10), (.72, H + 13), (.45, H + 16))]
@piece('towers', 60000)
def cs_gate(k):
    """the gate: a pointed arch 6 m wide and 8 m high through a front of 11 x 14 m (towers stand beside it)"""
    w, sp, R, D, X = 3.0, 4.2, 4.6, 2.6, 5.6; up = [(-3.4, 9.0), (3.4, 9.0)]; ho = gap(0, w, -1, sp, R, .3)
    for i in (0, 1):
        with k.at(rot=(0, 0, 180 * i)):
            h2 = gaps(ho, *[gap(x, .5, z, z + 1.6, .95) for x, z in up]); wall_blocks(k, -X, X, 0, 1.5, -D - .25, ho, deep=.8, course=.75); wall_blocks(k, -X, X, 1.5, 12.4, -D, h2); [lancet(k, x, z, z + 1.6, .5, -D, .95) for x, z in up]
            for j, (t, d, m) in enumerate(((.5, .9, S), (.4, .55, L), (.3, .3, S))): o = sum(q[0] for q in ((.5,), (.4,), (.3,))[:j]); arch(k, (0, -D - .1 - .22 * j, sp), w + o, R + o, t, d, 11, m)
            moulding(k, (0, -D - .75, sp), w + 1.28, R + 1.28, .1, 'Gold', 30); [shaft(k, (x * (w + .3 + .4 * j), -D - .45 - .2 * j, 0), sp, .15) for x in (-1, 1) for j in range(3)]
            shieldarms(k, (0, -D - .45, 10.2), 1.35); [k.block((x * 5.2, -D - .35, 6), (.8, 1.0, 12), S, bev=.07, chip=2, cell=.8) for x in (-1, 1)]; [pinnacle(k, (x * 5.2, -D - .35, 12.0), 4.2, .8) for x in (-1, 1)]
            corbels(k, [-4.8 + .64 * j for j in range(16)], -D, 12.0, .45, S); k.rows(-X, X, 12.55, 12.8, -D - .5, 1.1, S, .25, 5, bev=.06, cells=(.6, .5, .2)); cresting(k, -4.7, 4.7, -D - .3, 12.8, 1.0)
    k.core(-X, X, 0, 12.6, -D + .1, D - .1, lambda z: [(-q - .3, q + .3)] if (q := half(z, w, sp, R)) > .05 else [], L, .4)
    for x in (-1, 1):
        with k.at((x * (w + .05), 0, 0), (0, 0, -90 * x)): wall_blocks(k, -D, D, 0, sp, 0, deep=.3)
    for y in (-1.7, 0, 1.7): moulding(k, (0, y, sp), w - .05, R - .05, .22, S, 24, sp)
    a1 = math.acos((R - w) / R); a = np.linspace(0, a1, 14)
    for q in (-1, 1): P = np.array([[(q * (w - R + cos(t) * (R + .1)), y, sp + sin(t) * (R + .1)) for y in (-D, 0, D)] for t in a]); k.net(P, L, g=.3, dark=.6, flip=q > 0)
    gable_roof(k, 3.6, -1.5, 1.5, 12.9, 17.2); [k.add([(-3.6, y, 12.9), (3.6, y, 12.9), (0, y, 17.1)], [(0, 1, 2)] if y < 0 else [(2, 1, 0)], L, .4, smooth=False) for y in (-1.45, 1.45)]; lancet(k, 0, 13.3, 14.6, .6, -1.5, 1.05, 'GlassBlue', True, .3); finial(k, (0, -1.5, 17.2), 1.0); finial(k, (0, 1.5, 17.2), 1.0)
    for i in range(11): x = -2.75 + .55 * i; z = sp + .1 + (apex(w, 0, R) - .6) * (1 - (x / 3) ** 2) ** .5; k.block((x, -.6, 7.2), (.12, .12, 3.0), 'Iron', bev=.02, cell=.6, rough=.004) if abs(x) < 1.7 else 0; k.tube([(x, -.6, 5.75), (x, -.6, 5.4)], [.08, .004], 'Gold', 4, .7) if abs(x) < 1.7 else 0
    [k.box((0, -.6, z), (3.6, .09, .12), 'Iron', g=.5) for z in (5.9, 6.6)]

# ------------------------------------------------------------------ the great fronts
@piece('fronts', 90000)
def cs_keep(k):
    """the front of the keep: 24 m wide, 26 m to the top of its gable; portal, rose window, five tall windows, kings in their niches"""
    w, sp, R = 2.4, 5.2, 4.2; Y = 0; side = [(x, 4.6, 9.6) for x in (-9.0, 9.0)]; high = [(x, 13.4, 16.6) for x in (-9.0, 9.0)]; rz = 15.6; rr = 3.4
    rh = lambda z: [(-q, q)] if abs(z - rz) < rr + .35 and (q := math.sqrt(max(0, (rr + .35) ** 2 - (z - rz) ** 2))) > .1 else []
    ho = gaps(gap(0, w + 1.3, -1, sp, R + 1.3), rh, *[gap(x, .95, a, b, 1.7) for x, a, b in side], *[gap(x, .8, a, b, 1.4) for x, a, b in high]); wall_blocks(k, -12, 12, 0, 2.0, Y - .5, gap(0, w + 1.3, -1, sp, R + 1.3), deep=1.1, course=1.0); k.rows(-12, 12, 2.0, 2.3, Y - .35, .8, S, .3, 6, hole=gap(0, w + 1.3, -1, sp, R + 1.3), bev=.08, cells=(.7, .6, .25)); wall_blocks(k, -12, 12, 2.3, 20, Y, ho, course=.95)
    # the gable
    for i in range(9): z = 20 + .85 * i; q = 7.0 * (1 - i / 9); wall_blocks(k, -q, q, z, z + .85, Y, gap(0, .7, 20.8, 22.4, 1.3) if i < 6 else None, course=.85)
    lancet(k, 0, 20.8, 22.4, .7, Y, 1.3, 'GlassBlue'); [k.beam((q * 7.5, Y - .15, 19.9), (0, Y - .15, 28.0), .55, .7, S, chip=2) for q in (-1, 1)]; [k.ball(A(q * (7.5 * (1 - t) + .2), Y - .2, 20.0 + 8.1 * t + .35), (.24, .24, .3), S, 9, .8) for q in (-1, 1) for t in np.arange(.06, .96, .09)]; finial(k, (0, Y - .1, 28.0), 1.9)
    k.box((0, 1.2, 10), (24, 1.2, 20), L, g=.06, dark=.4)
    # the portal: five steps of arches, gold doors
    for j in range(5): arch(k, (0, Y - .55 + .26 * j, sp), w + 1.2 - .25 * j, R + 1.2 - .25 * j, .32, .6, 12, S if j % 2 == 0 else L); [shaft(k, (x * (w + 1.35 - .25 * j), Y - .35 + .26 * j, .3), sp - .3, .13, S if j % 2 == 0 else 'Gold') for x in (-1, 1)]
    arch(k, (0, Y - .85, sp), w + 1.6, R + 1.6, .35, .5, 13); [k.beam((q * 5.0, Y - .9, 5.6), (0, Y - .9, 12.0), .4, .5, S, chip=1) for q in (-1, 1)]; [k.ball((q * (5 * (1 - t) + .15), Y - .95, 5.9 + 6.4 * t), .2, S, 8, .8) for q in (-1, 1) for t in np.arange(.08, .95, .12)]; finial(k, (0, Y - .9, 12.0), 1.0); shieldarms(k, (0, Y - .7, 10.0), .85)
    for i in range(12):
        x = -w + w * 2 * (i + .5) / 12; h = sp + (apex(w, 0, R)) * max(0, 1 - (abs(x) / w) ** 1.6) * .98; k.plank((x, Y + .85, .3), (x, Y + .85, h), .38, .12, 'Wood', up=(0, -1, 0), chip=.5, g=.15 + .1 * (i % 3))
    for z in (1.3, 3.2, 5.1): [k.block((x * 1.2, Y + .76, z), (2.2, .05, .22), 'Gold', bev=.015, cell=.3, rough=.004) for x in (-1, 1)]; k.rivets([(-2.2 + .4 * i, Y + .73, z) for i in range(12)], .05, 'Gold')
    [k.ring((x * .35, Y + .68, 2.6), .2, .035, 'Gold', 20, 7, .8, look((0, -1, .15))) for x in (-1, 1)]; k.block((0, Y + .7, 2.7), (.9, .2, .9), 'Wax', bev=.2, cell=.12, chip=0, rough=.02); [k.tube([(k.r.uniform(-.4, .4), Y + .62, 2.4), (k.r.uniform(-.4, .4), Y + .62, 1.2 + k.r.uniform(0, .8))], [.09, .05], 'Wax', 6, .8) for _ in range(7)]   # sealed with wax: the next episode
    [k.block((0, Y - 1.3 - .45 * i, .15 - .1 * i + .0), (9.5 + i * .9, 1.4 + .5 * i, .3 - .1 * i + .02), S, bev=.05, cell=.6, chip=3) for i in range(2)]
    rose(k, (0, Y + .1, rz), rr); [lancet(k, x, a, b, .95, Y, 1.7, 'GlassBlue' if x < 0 else 'GlassRose', frame=.32, deep=.8) for x, a, b in side]; [lancet(k, x, a, b, .8, Y, 1.4, frame=.3) for x, a, b in high]
    for x in (-5.4, 5.4, -12, 12):   # buttresses that step back, with spires
        [k.block((x, Y - 1.1 + .28 * i, z0 + h / 2), (1.5 - .15 * i, 2.2 - .5 * i, h), S if i % 2 else L, bev=.08, chip=2, cell=.9) for i, (z0, h) in enumerate(((0, 6), (6, 6.5), (12.5, 7)))]; [k.block((x, Y - 1.25 + .28 * i, z), (1.8 - .15 * i, 2.5 - .5 * i, .3), S, bev=.1, cell=.4, rot=(10, 0, 0)) for i, z in ((0, 6), (1, 12.5))]; pinnacle(k, (x, Y - .5, 19.4), 6.4, 1.15)
    for x in (-5.4, 5.4): k.block((x, Y - 2.0, 6.9), (1.3, .9, .3), S, bev=.08, cell=.3); niche_saint(k, (x, Y - 1.75, 7.0), 3.0); k.lathe([(.7, 10.3), (.75, 10.5), (.5, 10.9), (.05, 12.0)], (x, Y - 1.75, 0), S, 8, .7)
    for i in range(7): x = -3.9 + 1.3 * i; k.block((x, Y - .2, 12.9), (1.0, .5, .12), S, bev=.03, cell=.3) if abs(x) > 3.5 else 0
    k.rows(-12, 12, 19.6, 20.0, Y - .4, 1.0, S, .4, 4, bev=.08, cells=(.7, .5, .3)); [cresting(k, a, b, Y - .2, 20.0, 1.1) for a, b in ((-11.3, -7.6), (7.6, 11.3))]
@piece('fronts', 50000)
def cs_nave(k):
    """10 m of the hall behind the front, 16 m wide: high windows, flying arches, slate roof. Runs along y from 0 to 10"""
    for q in (-1, 1):
        with k.at((q * 8, 5, 0), (0, 0, 90 * q)):
            X = (-2.5, 2.5); wall_blocks(k, -5, 5, 0, 18, 0, gaps(*[gap(x, .95, 6, 12, 1.7) for x in X]), course=1.0); [lancet(k, x, 6, 12, .95, 0, 1.7, GL[i], frame=.3) for i, x in enumerate(X)]; k.rows(-5, 5, 17.6, 18, -.4, .9, S, .4, 4, bev=.08); cresting(k, -5, 5, -.2, 18, 1.0)
            for x in (-5, 0, 5): k.block((x, -3.4, 5.5), (1.0, 1.4, 11), L, bev=.08, cell=.9, chip=2); pinnacle(k, (x, -3.4, 11), 4.6, .9); a = np.linspace(0, 1, 9); [k.block((x, -3.0 + 3.0 * (t + .06), 10.6 + 4.2 * math.sin((t + .06) * pi / 2)), (.6, .7, .8), S, bev=.05, cell=.5) for t in a[:-1]]
    k.box((0, 5, 9), (15.2, 10, 18), L, g=.06, dark=.4); gable_roof(k, 7.6, 0, 10, 18.6, 27.0)
@piece('fronts', 70000)
def cs_chapel(k):
    """the chapel of the ninth flame: 13 m wide, a rose window over an open door full of light"""
    w, sp, R = 1.5, 3.4, 2.7; rz, rr = 9.6, 2.3; rh = lambda z: [(-q, q)] if abs(z - rz) < rr + .35 and (q := math.sqrt(max(0, (rr + .35) ** 2 - (z - rz) ** 2))) > .1 else []; X = 4.7; dh = gap(0, w + .8, -1, sp, R + .8)
    wall_blocks(k, -6.5, 6.5, 0, 1.5, -.35, dh, deep=.9, course=.75); wall_blocks(k, -6.5, 6.5, 1.5, 12.6, 0, gaps(dh, rh, *[gap(x, .6, 3.4, 6.8, 1.1) for x in (-X, X)]))
    for i in range(8): q = 6.0 * (1 - i / 8); z = 12.6 + .8 * i; wall_blocks(k, -q, q, z, z + .8, 0)
    [lancet(k, x, 3.4, 6.8, .6, 0, 1.1, GL[i]) for i, x in enumerate((-X, X))]; rose(k, (0, .1, rz), rr, 10); [k.beam((q * 6.9, -.15, 12.4), (0, -.15, 19.4), .45, .6, S, chip=2) for q in (-1, 1)]; [k.ball((q * (6.9 * (1 - t) + .2), -.2, 12.6 + 7 * t + .3), .2, S, 8, .8) for q in (-1, 1) for t in np.arange(.06, .95, .1)]; finial(k, (0, -.1, 19.4), 1.5)
    for j in range(3): arch(k, (0, -.4 + .28 * j, sp), w + .7 - .3 * j, R + .7 - .3 * j, .34, .6, 9, S if j % 2 == 0 else L); [shaft(k, (x * (w + .85 - .3 * j), -.2 + .28 * j, .2), sp - .2, .12, S if j != 1 else 'Gold') for x in (-1, 1)]
    k.add([(-w, .95, 0), (w, .95, 0), (w, .95, sp), (0, .95, apex(w, sp, R)), (-w, .95, sp)], [(0, 1, 2, 3, 4)], 'GlassGold', .35, smooth=False); k.box((0, 1.6, 6.3), (13, 1.2, 12.6), L, g=.05, dark=.4); [k.tube([(x, .85, 0), (x, .85, sp + 1.2)], .03, 'Iron', 5, .4) for x in (-1, -.5, 0, .5, 1)]; [k.box((0, .85, z), (3, .05, .06), 'Iron', g=.4) for z in (1.2, 2.4, 3.6)]
    for x in (-6.5, 6.5): [k.block((x, -.7 + .25 * i, z0 + h / 2), (1.2 - .15 * i, 1.6 - .4 * i, h), S if i else L, bev=.07, chip=2, cell=.7) for i, (z0, h) in enumerate(((0, 5), (5, 7.6)))]; pinnacle(k, (x, -.45, 12.6), 4.6, .95)
    k.block((0, -1.1, .1), (6, 1.8, .22), S, bev=.05, cell=.6, chip=3); niche_saint(k, (0, -.35, 13.3), 2.6)
    for q in (-1, 1): k.box((q * 6.3, 6, 6.3), (.6, 9, 12.6), L, g=.5)
    gable_roof(k, 6.3, .3, 10.5, 12.8, 19.0)

# ------------------------------------------------------------------ ways
@piece('ways', 40000)
def cs_stair(k):
    """the great stair: 12 m wide, 6 m down in 12 m, two landings of gold; top edge at y = 0, z = 0, it falls to the front"""
    n = 30; hz = 6 / n; dy = 12 / n; k.low = -6
    for i in range(n):
        y = -12 + dy * i; x = -6; z = -6 + hz * (i + 1)
        while x < 5.98: w = k.r.uniform(1.3, 2.3); w = 6 - x if 6 - x - w < 1 else w; k.block((x + w / 2, y + dy * .6, z - .12), (w - .014, dy * 1.25, .24), S if i % 10 == 9 else L, bev=.03, cells=(.45, .3, .2), chip=1.4, rough=.01, skip='+y-z', g=.95 if i % 10 == 9 else None); x += w
        if i % 10 == 9: k.box((0, y + .05, z + .005), (11.4, .07, .02), 'Gold', g=.7)
    k.add([(x, y, z) for x in (-6, 6) for y, z in ((-11.7, -6), (0, -6), (0, -.2))], [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], L, .06, smooth=False, dark=.8)
    for q in (-1, 1):
        X = q * 6.6
        for j in range(4): y1 = -3 * j; z = -1.5 * j; wall_blocks(k, X - .55, X + .55, -6, z + .15, y1 - 3, deep=3.0, course=.8); k.block((X, y1 - 1.5, z + .25), (1.35, 3.15, .24), S, bev=.07, chip=3, cell=.5); [k.block((X, y, z + .8), (.9 if y == y1 - 2.7 else .3, .5 if y == y1 - 2.7 else .2, .9), S, bev=.05, cell=.4) for y in (y1 - 2.7, y1 - 1.9, y1 - 1.1, y1 - .3)]; k.block((X, y1 - 1.5, z + 1.32), (.75, 3.1, .18), S, bev=.06, chip=2, cell=.4)
        k.block((X, -13.0, -5.2), (1.9, 1.9, 1.6), S, bev=.08, chip=3, cell=.4); k.block((X, -13.0, -4.3), (2.2, 2.2, .26), S, bev=.09, chip=2, cell=.4); lion(k, (X, -13.0, -4.17), 1.25)
def lion(k, at, s):
    """a winged lion that sits and holds a candle between its paws"""
    def f(q):
        q.ball((0, .28, .5), (.34, .42, .42), L, 18); q.tube(spline([(0, .2, .6), (0, -.05, .95), (0, -.18, 1.25)], 8), np.linspace(.34, .3, 8), L, 16); q.ball((0, -.24, 1.42), (.27, .28, .27), L, 18); q.tube([(0, -.42, 1.38), (0, -.62, 1.33)], [.16, .12], L, 12); q.ball((0, -.1, 1.38), (.4, .26, .42), L, 18)
        for x in (-1, 1): q.tube([(x * .2, -.1, 1.0), (x * .22, -.3, .5), (x * .22, -.38, .1)], [.16, .12, .11], L, 12); q.ball((x * .22, -.48, .08), (.13, .18, .09), L, 10); q.ball((x * .34, .2, .28), (.17, .36, .28), L, 14); q.ball((x * .34, -.14, .08), (.12, .2, .09), L, 10); q.ball((x * .2, -.14, 1.7), (.07, .05, .09), L, 8); [q.tube(spline([(x * .2, .15, .95), (x * (.45 + .05 * i), .4 + .12 * i, 1.35 - .1 * i), (x * (.5 + .05 * i), .75 + .1 * i, 1.75 - .28 * i)], 8), np.linspace(.12, .05, 8), L, 8, flat=.6) for i in range(4)]
        q.tube(spline([(0, .6, .3), (.3, .75, .15), (.5, .5, .1)], 8), .06, L, 8)
    with k.at(at, size=s): k.sculpt(f, .035, L, 6500, 2, lambda p, n: .02 * np.sin(p[:, 0] * 30 + nz(p * 5, 3) * 3) * ((p[:, 2] > 1.05) & (p[:, 1] > -.4)), g=.75); [k.ball((x * .1, -.5, 1.48), .035, 'Gold', 7, .9) for x in (-1, 1)]; k.tube([(0, -.52, 0), (0, -.52, .62)], .09, 'Wax', 10, .8); flame(k, (0, -.52, .6), .5, .9)
@piece('ways', 7000)
def cs_floor(k):
    """8 x 8 m of large pale slabs in a frame of darker stone"""
    [k.block((-3 + 2 * i, -3 + 2 * j, -.09), (1.96, 1.96, .18), 'Slab' if (i + j) % 2 else 'SlabWarm', bev=.02, cells=(.9, .9, .2), chip=1.2, rough=.006, skip='-z', g=.35 + .4 * k.r.random()) for i in range(4) for j in range(4)]; [k.block((-4 + 2 * i, -4 + 2 * j, -.04), (.34, .34, .16), S, turn=eul((0, 0, 45)), bev=.02, cell=.4, chip=.3, skip='-z', g=.8) for i in range(5) for j in range(5)]
@piece('ways', 30000)
def cs_star(k):
    """a round floor picture, 11 m: the ninth flame in gold and blue stone"""
    R = 5.4; k.lathe([(R + .3, -.1), (R + .3, .03), (R, .045), (R - .05, .02), (.01, .02)], m='Slab', n=64, g=.8)
    def fan(r0, r1, a0, a1, m, z, n=5): a = np.linspace(a0, a1, n); k.net(np.array([[(cos(t) * r, sin(t) * r, z) for r in (r1, r0)] for t in a]), m, g=k.r.uniform(.3, .9), smooth=False)
    for i in range(48): a = T * i / 48; fan(4.6, 5.25, a + .006, a + T / 48 - .006, 'RoofBlue' if i % 2 else L, .035); fan(3.9, 4.55, a + .006, a + T / 48 - .006, L if i % 2 else S, .034)
    [k.ring((0, 0, .03), r, .035, 'Gold', 72, 5, .7) for r in (5.3, 4.58, 3.86, 1.5)]
    for L_, w, z, m in ((3.8, .62, .04, 'RoofBlue'), (3.8, .62, .05, L)):
        for i in range(8): a = T * i / 8 + (T / 16 if m == 'RoofBlue' else 0); d = A(cos(a), sin(a), 0); s = A(-sin(a), cos(a), 0); p = [d * 1.2, d * 1.9 + s * w, d * L_, d * 1.9 - s * w]; [k.add([p[0] + (0, 0, z + .03), p[1] + (0, 0, z), p[2] + (0, 0, z)] if q else [p[0] + (0, 0, z + .03), p[2] + (0, 0, z), p[3] + (0, 0, z)], [(2, 1, 0)] if q else [(2, 1, 0)], m, .9 if q else .35, smooth=False) for q in (0, 1)]
    k.lathe([(1.45, .03), (1.4, .06), (.01, .06)], m='RoofBlue', n=40, g=.3); t = spline([(0, -1.0, 0), (-.55, -.35, 0), (-.3, .3, 0), (.05, .55, 0), (0, 1.2, 0), (.45, .5, 0), (.6, -.25, 0), (0, -1.0, 0)], 40)[:-1]; k.add(t + (0, 0, .075), [tuple(range(len(t)))[::-1]], 'Gold', .8, smooth=False)

# ------------------------------------------------------------------ art that stands free
@piece('art', 60000)
def cs_guardian(k):
    """a guardian of 14 m: hood without a face, both hands on a great sword, a crown of burning candles"""
    k.block((0, 0, .6), (5.4, 5.0, 1.2), L, bev=.1, chip=5, cell=.6); k.block((0, 0, 1.4), (4.8, 4.4, .45), S, bev=.12, chip=4, cell=.5); k.block((0, 0, 1.85), (4.3, 3.9, .5), L, bev=.1, chip=3, cell=.5); shieldarms(k, (0, -2.5, .75), .75); L0 = L
    def f(q):
        fold = lambda a, z: 1 + .085 * np.sin(a * 11 + .8 * np.sin(z * .7)) * np.clip((8.6 - z) / 5, 0, 1) + .03 * np.sin(a * 23 + z)
        q.lathe([(.01, 1.9), (1.9, 1.95), (2.0, 2.0), (1.95, 2.4), (1.6, 4.6), (1.35, 6.6), (1.25, 7.8), (1.45, 9.4), (1.45, 10.1), (1.1, 10.8), (.5, 11.2), (.01, 11.25)], m=L0, n=66, wob=fold)
        q.lathe([(.01, 1.9), (2.15, 1.95), (2.25, 2.0), (2.15, 3), (1.75, 7), (1.75, 9.6), (1.5, 10.5), (.6, 11.1), (.01, 11.1)], (0, .35, 0), L0, 60, wob=lambda a, z: 1 + .06 * np.sin(a * 9 + z * .4), a0=0, a1=T)
        q.ball((0, -.05, 11.75), (.85, .95, 1.05), L0, 24); q.tube(spline([(-.8, -.75, 10.9), (-.88, -.85, 11.7), (-.45, -.95, 12.55), (0, -.95, 12.75), (.45, -.95, 12.55), (.88, -.85, 11.7), (.8, -.75, 10.9)], 26), .17, L0, 10)
        for x in (-1, 1): q.ball((x * 1.45, -.05, 10.05), (.62, .75, .5), L0, 18); q.tube(spline([(x * 1.55, -.1, 9.95), (x * 1.8, -.6, 8.5), (x * 1.2, -1.65, 7.65), (x * .42, -2.05, 7.72)], 16), np.interp(np.arange(16), [0, 5, 11, 13, 15], [.5, .52, .74, .7, .3]), L0, 16); q.ball((x * .28, -2.12, 7.72 + .12 * x), (.34, .3, .26), L0, 12)
    k.sculpt(f, .085, L, 30000, 3, lambda p, n: .02 * fbm(p * 2.2, 3, 3), g=lambda v: .35 + .5 * np.clip((v[:, 2] - 2) / 10, 0, 1)); k.ball((0, -.62, 11.65), (.62, .5, .8), 'Void', 18, 0); [k.ball((x * .22, -1.12, 11.8), .07, 'GlassBlue', 8, 1) for x in (-1, 1)]
    z = np.array([2.1, 2.7, 6.7]); w = np.array([.02, .36, .42]); P = np.stack([np.stack([x * w, -2.15 + y * .13 * w / .4, z], 1) for x, y in ((-1, 0), (-.3, -1), (.3, -1), (1, 0), (.3, 1), (-.3, 1))]); k.net(P, 'Steel', True, g=np.repeat(np.array([[.3], [.9], [.6], [.3], [.8], [.5]]), 3, 1), smooth=False); k.tube(spline([(-1.5, -2.15, 7.1), (-.7, -2.15, 6.85), (0, -2.15, 6.8), (.7, -2.15, 6.85), (1.5, -2.15, 7.1)], 15), [.2, .14, .13, .13, .14, .16, .19, .22, .19, .16, .14, .13, .13, .14, .2], 'Gold', 10, .7); k.tube([(0, -2.15, 6.9), (0, -2.15, 8.5)], .13, 'Leather', 10, .5); k.ball((0, -2.15, 8.6), .27, 'Gold', 14, .8)
    k.tube(spline([(cos(a) * .8, sin(a) * .85 - .02, 12.42) for a in np.linspace(0, T, 24)], 30), .1, 'Gold', 8, .7)
    for i in range(9): a = T * i / 9 + pi / 2; h = .55 + .25 * (i % 2); c = (cos(a) * .8, sin(a) * .85 - .02, 12.45); k.tube([c, A(*c) + (0, 0, h)], .11, 'Wax', 9, .8); flame(k, A(*c) + (0, 0, h - .03), .55, .9)
    for x in (-1, 1): k.chain([(x * 1.1, -1.5, 9.6), (x * .6, -1.75, 9.1), (0, -1.8, 8.95)], .3, .18, .035, 'Gold'); k.ball((0, -1.86, 8.9), .2, 'GlassBlue', 10, .9)
@piece('art', 40000)
def cs_fountain(k):
    """three bowls, four lions, a flame of glass on top; the water comes from the game"""
    a8 = dict(n=48); k.lathe([(4.4, 0), (4.4, .25), (4.2, .3), (4.05, .8), (4.25, .95), (4.25, 1.08), (3.8, 1.08), (3.75, .4), (.01, .4)], m=L, g=.6, wob=lambda a, z: 1 + .02 * np.abs(np.cos(a * 4)), **a8); k.ring((0, 0, 1.09), 4.03, .06, 'Gold', 64, 6, .7)
    k.lathe([(1.2, .4), (1.1, .6), (.62, .9), (.5, 1.5), (.7, 1.9), (.55, 2.05), (1.6, 2.5), (2.15, 2.85), (2.2, 3.0), (2.0, 3.0), (1.5, 2.72), (.01, 2.68)], m=S, g=.7, wob=lambda a, z: 1 + .045 * np.abs(np.cos(a * 8)) * ((z > 2.1) & (z < 2.9)), **a8); k.lathe([(.42, 2.68), (.36, 3.0), (.26, 3.5), (.4, 3.9), (.9, 4.2), (1.15, 4.4), (1.02, 4.42), (.7, 4.28), (.01, 4.25)], m=S, g=.75, **a8); k.lathe([(.2, 4.25), (.16, 4.7), (.3, 4.95), (.01, 5.0)], m='Gold', n=20, g=.7); flame(k, (0, 0, 4.9), 1.5, .9)
    for i in range(4):
        with k.at(rot=(0, 0, 90 * i + 45)): k.block((0, -4.35, .5), (1.2, 1.0, 1.0), S, bev=.07, cell=.4, chip=2); lion(k, (0, -4.35, 1.0), .72)
    for i in range(8): a = T * i / 8; k.ball((cos(a) * 2.2, sin(a) * 2.2, 2.92), .12, 'Gold', 8, .8)
@piece('art', 14000)
def cs_lamp(k):
    """a lamp post with a blue-white fairy light in a gothic cage, 4.6 m"""
    k.block((0, 0, .2), (.8, .8, .4), S, bev=.06, chip=2, cell=.25); k.lathe([(.3, .4), (.32, .55), (.16, .75), (.12, 1.0), (.16, 1.1), (.09, 1.25), (.075, 3.2), (.14, 3.3), (.08, 3.4)], m='Iron', n=12, g=.7); [k.ring((0, 0, z), .12, .03, 'Gold', 16, 6, .8) for z in (1.1, 3.3)]
    for i in range(6): a = T * i / 6; k.tube(spline([(0, 0, 3.35), (cos(a) * .34, sin(a) * .34, 3.55), (cos(a) * .36, sin(a) * .36, 4.1), (cos(a) * .2, sin(a) * .2, 4.4), (0, 0, 4.6)], 12), .025, 'Iron', 6, .6)
    k.ring((0, 0, 3.6), .35, .03, 'Gold', 24, 6, .8); k.ring((0, 0, 4.1), .36, .03, 'Gold', 24, 6, .8); k.ball((0, 0, 3.85), (.16, .16, .24), 'GlassBlue', 14, .95); finial(k, (0, 0, 4.5), .45); [k.tube(spline([(0, 0, 2.6 + .1 * q), (.45 * q, 0, 2.9), (.7 * q, 0, 2.75), (.6 * q, 0, 2.6)], 10), .028, 'Iron', 6, .6) for q in (-1, 1)]
@piece('art', 9000)
def cs_banner(k):
    """a banner of 7 m on a gold bar: the ninth flame on deep blue"""
    H, W = 7.0, 1.0; wave = lambda x, z: .1 * np.sin(x * 4 + z * .8) * (.25 + (7 - z) * .12) + .05 * np.sin(z * 2.1 + x)
    def cloth(m, ins, off):
        def f(u, v): x = (u * 2 - 1) * (W - ins); z = H - ins - (H - 2 * ins) * v * (1 - .11 * np.abs(u * 2 - 1) * -1 if False else 1); z = z - (.75 * (1 - np.abs(u * 2 - 1))) * v ** 6; return np.stack([x, wave(x, z) - off, z], -1)
        k.sheet(f, 13, 40, m, b=lambda u, v: v, g=lambda u, v: .4 + .4 * np.sin(u * 9) ** 2)
    cloth('BannerGold', 0, 0); cloth('BannerBlue', .12, .02); fl = spline([(0, 0, 2.6), (-.5, 0, 3.4), (-.3, 0, 4.1), (.05, 0, 4.4), (0, 0, 5.2), (.4, 0, 4.4), (.52, 0, 3.5), (0, 0, 2.6)], 30)[:-1]; fl[:, 1] = wave(fl[:, 0], fl[:, 2]) - .05; k.add(fl, [tuple(range(len(fl)))], 'BannerGold', .9, .4, smooth=False); fl2 = (fl - (0, 0, 3.3)) * (.45, 1, .5) + (0, -.02, 3.2); k.add(fl2, [tuple(range(len(fl2)))], 'BannerBlue', .9, .4, smooth=False)
    k.tube([(-1.25, 0, H + .05), (1.25, 0, H + .05)], .06, 'Gold', 9, .7); [k.ball((q * 1.3, 0, H + .05), .13, 'Gold', 9, .8) for q in (-1, 1)]
@piece('art', 30000)
def cs_roses(k):
    """a bed of 4 x 2 m: cut hedge round roses"""
    R = k.r; cards = lambda c, n, s, m: [k.add((eul((R.uniform(-50, 50), R.uniform(-50, 50), R.uniform(0, 360))) @ (A([-s, 0, 0], [0, -s * .55, .01], [s, 0, 0], [0, s * .55, .01])).T).T + A(*c()), [(0, 1, 2, 3)], m, R.random(), .25, False) for _ in range(n)]
    for y in (-.85, .85): k.box((0, y, .34), (4, .28, .62), 'Hedge', g=.05); cards(lambda: (R.uniform(-2, 2), y + R.choice((-1, 1)) * R.uniform(.1, .2), R.uniform(.05, .72)), 900, .075, 'Hedge'); cards(lambda: (R.uniform(-2, 2), y + R.uniform(-.2, .2), .68), 260, .075, 'Hedge')
    for x in (-1.86, 1.86): k.box((x, 0, .34), (.28, 1.6, .62), 'Hedge', g=.05); cards(lambda: (x + R.choice((-1, 1)) * R.uniform(.1, .2), R.uniform(-.8, .8), R.uniform(.05, .72)), 340, .075, 'Hedge')
    k.box((0, 0, .1), (3.5, 1.5, .2), 'Bark', g=.1); cards(lambda: (R.uniform(-1.6, 1.6), R.uniform(-.6, .6), R.uniform(.3, .75)), 800, .09, 'Hedge')
    for _ in range(85): c = A(R.uniform(-1.6, 1.6), R.uniform(-.6, .6), R.uniform(.6, .95)); [k.lathe([(.012, 0), (r, .02 + .01 * j), (r * 1.1, .06 + .012 * j)], c, 'Rose', 6, .3 + .25 * j + R.uniform(0, .2), rot=(R.uniform(-25, 25), R.uniform(-25, 25), 30 * j)) for j, r in enumerate((.085, .055, .028))]

if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(GAME, 'Assets', 'Game', 'Models', 'Castle'), os.path.join(GAME, 'Temp', 'castle'), dict(walls=(34, 1.2), towers=(60, 2), fronts=(90, 3), ways=(44, 1.5), art=(40, 1.5)))
