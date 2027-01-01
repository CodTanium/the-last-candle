"""Litter: very small, very light things that lie on floors by the thousand (GPU instancing): bones, shards, chips, candles, ash, grass, flowers, leaves.
Uses the kits of fortress.py and jungle_kit.py. HARD rules: 40-350 triangles, at most 2 materials, one mesh, pivot on the floor in the middle, front = -Y, real metres.
Colour attribute: R = shade in corners (baked), G = this block (one number per part on photo surfaces), B = moss or wind, A = 1.
  blender -b -P tools/blender/litter.py -- [names | halls fortress green] [--draft]          then  -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Jungle/lt_<name>.fbx, pictures in src/game/Temp/litter. All shapes are made here by code: own work, free to share."""
import sys, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import jungle_kit as J, fortress as F
from fortress import A, T, pi, cos, sin, nz, spline, look, eul, unit, GAME
from jungle_kit import tpl, leaves, flower
F.LOOK.setdefault('Slab', ((.40, .44, .52), (.60, .63, .69), 'PavingStones126A', .22, .46, 0)); F.LOOK['LAsh'] = ((.17, .165, .17), (.56, .55, .53), None, 1, .05, 0); F.SOFT.update(LAsh=.55, Coal=.3)
MAKE = {}; GROUPS = {}
def piece(group, sink=.012):
    """sink = how deep the lowest point goes into the floor; None = the piece knows itself"""
    def d(f):
        def g(k):
            k.limit = 350; k.reach = .6; k.sharp = 42; k.R = np.random.RandomState(k.seed); f(k); t = k.tris(); assert len(k.mats) <= 2, k.mats
            if sink is not None: z = min(v[:, 2].min() for v in k.v); k.v = [v - A(0, 0, z + sink) for v in k.v]
            print(f'RAW {f.__name__} {t}{"  OVER" if t > 350 else "  UNDER" if t < 40 else ""}')
        MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
# ---------------------------------------------------------------- small parts
def bone(k, a, b, r, g=.6, n=6):
    """a long bone: thin in the middle, two knuckles at each end"""
    a, b = A(*a), A(*b); x = unit(b - a); y = unit(np.cross(A(0, 0, 1), x)); z = np.cross(x, y); L = np.linalg.norm(b - a); t = np.arange(n) * T / n; P = []
    for u, q, lobe in ((-.01, .75, .3), (.05, 1.25, .42), (.2, .62, .05), (.8, .58, .05), (.95, 1.2, .42), (1.01, .7, .3)): s = r * q * (1 + lobe * np.cos(2 * t)); P.append(a + x * L * u + np.outer(np.cos(t) * s, y) + np.outer(np.sin(t) * s, z))
    P = np.array(P); k.net(P, 'Bone', False, True, g=g, flip=True); j = np.arange(1, n - 1); k.add(np.concatenate([P[0], P[-1]]), np.concatenate([np.stack([0 * j, j + 1, j], 1), np.stack([0 * j, j, j + 1], 1) + n]), 'Bone', g)
def prism(k, poly, z0, z1, m, g=.5, b=0.0, bev=.014, tilt=(0, 0, 0), at=(0, 0, 0), top=True):
    """a flat stone from an outline (counter-clockwise), upper edge worn off"""
    p = np.array(poly, float); n = len(p); c = p.mean(0); q = c + (p - c) * (1 - bev / np.maximum(np.linalg.norm(p - c, axis=1), .01))[:, None]; j = np.arange(n); J_ = (j + 1) % n; v = np.concatenate([np.c_[p, np.full(n, z0)], np.c_[p, np.full(n, z1 - bev)], np.c_[q, np.full(n, z1)]]) - A(c[0], c[1], 0); i = np.arange(1, n - 1)
    with k.at(A(c[0], c[1], 0) + A(*at), tilt): k.add(v, [tuple(f) for f in np.concatenate([np.stack([j, J_, J_ + n, j + n], 1), np.stack([j + n, J_ + n, J_ + 2 * n, j + 2 * n], 1)])] + [tuple(f) for f in np.stack([0 * i, i, i + 1], 1) + 2 * n], m, g, b)
def pebble(k, c, s, m, g=None, b=0.0): k.rock(c, (s * k.R.uniform(.9, 1.4), s * k.R.uniform(.7, 1.1), s * k.R.uniform(.6, .85)), m, 1, g=g, b=b, rot=(k.R.uniform(-18, 18), k.R.uniform(-18, 18), k.R.uniform(0, 360)))
def scatter(k, n, r, inner=0.0): a = np.arange(n) * 2.399963 + k.R.uniform(0, 6); q = inner + (r - inner) * np.sqrt((np.arange(n) + .5) / n) * k.R.uniform(.8, 1.1, n); return np.stack([np.cos(a) * q, np.sin(a) * q], 1)
def candle(k, x, y, r, h, lit=True):
    n = 8; w = k.R.uniform(0, 9); k.lathe([(r * 1.9, 0), (r * 1.15, .012), (r, h * .5), (r * .98, h), (r * .55, h * .97), (.002, h * .94)], (x, y, 0), 'Wax', n, .65, wob=lambda a, z: 1 + .16 * nz(np.stack([np.cos(a) * 1.5 + w, np.sin(a) * 1.5, z * 3], -1), 2))
    if lit: k.lathe([(.002, 0), (.017, .022), (.010, .052), (.001, .088)], (x, y, h * .95), 'GlassGold', 5, .8)
def stick(k, p, r0, r1, m, g=.5, n=4, b=0.0): p = np.asarray(p, float); k.tube(p, np.linspace(r0, r1, len(p)), m, n, g, b)
BLADE = tpl((0, .5, 1), (.75, 1, 0), .15, .42); STEM = tpl((0, .5, 1), (1, .8, .0), .1, .0); PET = tpl((0, .62, 1), (.12, 1, .0), .12, .05); ROUND = tpl((0, .62, 1), (.05, 1, .55), .1, .06); FALL = tpl((0, .3, .7, 1), (.05, .9, .75, 0), .16, .22)

# ---------------------------------------------------------------- the halls
@piece('halls')
def lt_bones_a(k): bone(k, (-.27, -.08, .03), (.20, .10, .035), .026, .7); bone(k, (-.10, .22, .03), (.17, -.20, .07), .022, .5); bone(k, (.14, .24, .02), (.35, .17, .02), .016, .8); bone(k, (-.33, .16, .02), (-.20, .26, .02), .015, .6); [pebble(k, (x, y, .01), .022, 'Bone', .6) for x, y in ((-.28, -.24), (.3, -.1))]
@piece('halls')
def lt_bones_b(k):
    bone(k, (-.24, .15, .03), (.12, -.17, .03), .025, .55); bone(k, (.05, .12, .025), (.31, .19, .025), .019, .75)
    for x, y, a, s in ((-.12, -.20, .5, 1), (.22, -.02, 2.3, .85)): t = np.linspace(0, 2.0, 6); k.tube(np.stack([x + cos(a) * .15 * s * np.sin(t) + sin(a) * .15 * s * np.cos(t), y + sin(a) * .15 * s * np.sin(t) - cos(a) * .15 * s * np.cos(t), .015 + .03 * np.sin(t * 1.5)], 1), np.array([.016, .013, .012, .012, .010, .006]) * s, 'Bone', 4, .7)
    [pebble(k, (x, y, .012), .024, 'Bone', .5) for x, y in ((-.30, -.02), (-.26, -.09), (.02, .26))]
@piece('halls')
def lt_skull(k):
    """lies a little on its side and looks to the front; the jaw has fallen off"""
    with k.at((0, .03, .085), (12, 14, 16)):
        k.ball((0, .035, .035), (.086, .105, .080), 'Bone', 10, .72, dent=lambda u: 1 - .10 * (u[..., 1] < -.5) * (u[..., 2] < .2)); k.net(np.stack([np.stack([sx * w * np.array([1, 1, .6, -.6, -1, -1]) * 1.0, y + np.array([.05, .0, -.022, -.022, 0, .05]), np.full(6, z)], 1) for sx, w, y, z in ((1, .076, -.062, .030), (1, .072, -.060, -.008), (1, .052, -.062, -.036), (1, .043, -.056, -.066))]), 'Bone', g=.6, flip=True)
        for e in (-1, 1): k.lathe([(.027, 0), (.018, .009), (.001, .011)], (e * .034, -.080, .008), 'Void', 7, .2, rot=(96, 0, e * 14))
        k.lathe([(.013, 0), (.001, .007)], (0, -.083, -.026), 'Void', 3, .2, rot=(90, 0, 0)); [k.box((x, -.078 + abs(x) * .35, -.071), (.013, .012, .020), 'Bone', g=.95) for x in (-.027, -.009, .009, .027)]
    t = np.linspace(-1.35, 1.35, 7); k.tube(np.stack([.17 + .062 * np.sin(t), -.04 - .085 * np.cos(t), .02 + .022 * np.abs(t) ** 2], 1), .013, 'Bone', 4, .55)
@piece('halls')
def lt_ribs(k):
    x = np.linspace(-.36, .34, 9); k.tube(np.stack([x, .02 * np.sin(x * 6), .03 + 0 * x], 1), .024 * (1 + .28 * (np.arange(9) % 2)), 'Bone', 4, .5)
    for i, px in enumerate((-.25, -.12, .01, .14, .26)):
        s = (.80, 1.0, 1.05, .95, .72)[i]
        for e in (-1, 1):
            m = 4 if (i, e) in ((3, 1), (1, -1)) else 5; t = np.linspace(.15, 2.45, 5)[:m]; k.tube(np.stack([px + .05 * t * .6, e * .19 * s * np.sin(t) ** .8, .03 + .135 * s * (1 - np.cos(t))], 1), np.linspace(.0155, .009, 5)[:m], 'Bone', 3, .55 + .1 * (i % 3))
@piece('halls', .004)
def lt_shards(k):
    R = k.R
    def pot(a0, a1, n, top, at, rot, s=1.0):
        a = np.linspace(a0, a1, n); pr = A((.055, 0), (.125, .07), (.15, .16), (.12, .25), (.075, .30)).reshape(-1, 2)[:top] * s; jag = R.uniform(-.03, .02, n) * s; P = np.array([[(cos(q) * r, sin(q) * r, z + (jag[i] if j == top - 1 else 0)) for j, (r, z) in enumerate(pr)] for i, q in enumerate(a)])
        with k.at(at, rot): k.net(P, 'Clay', g=.62); k.net(P * (.90, .90, 1) + A(0, 0, .006), 'Clay', g=.12, flip=True); band = np.array([[(cos(q) * pr[2][0] * w, sin(q) * pr[2][0] * w, pr[2][1] + dz) for w, dz in ((1.0, -.022 * s), (1.03, 0), (1.0, .022 * s))] for q in a]) if top > 3 else None; band is not None and k.net(band, 'Saffron', g=.7)
    pot(-.3, 3.1, 8, 5, (-.05, .10, .13), (74, 0, 28)); pot(0, T, 8, 2, (.24, -.10, 0), (0, 0, 0), .9)
    for x, y in scatter(k, 9, .36, .16): s = R.uniform(.035, .07); a = R.uniform(0, T); u = np.arange(4) * T / 4 + a + R.uniform(-.4, .4, 4); prism(k, np.stack([x + np.cos(u) * s, y + np.sin(u) * s * .75], 1), 0, .014, 'Clay', R.uniform(.35, .8), bev=.004, tilt=(R.uniform(-16, 16), R.uniform(-16, 16), 0))
@piece('halls')
def lt_stones_a(k): R = k.R; k.rock((-.05, .03, .05), (.15, .11, .08), 'Stone', 2, .5, .2); [pebble(k, (x, y, .015), s, 'Stone', R.uniform(.25, .85), .15) for (x, y), s in zip(scatter(k, 13, .40, .17), np.linspace(.065, .02, 13))]
@piece('halls')
def lt_stones_b(k): R = k.R; k.rock((.11, .05, .035), (.11, .085, .065), 'JStone', 2, .6, .6); k.rock((-.14, -.04, .03), (.10, .11, .06), 'JStone', 1, .4, .5); [pebble(k, (x, y, .012), s, 'JStone', R.uniform(.25, .85), .4) for (x, y), s in zip(scatter(k, 9, .42, .2), np.linspace(.055, .02, 9))]
@piece('halls', .01)
def lt_slab(k):
    R = k.R; c = A(.05, -.04); rim = A((-.36, -.34), (.10, -.36), (.35, -.33), (.36, .13), (.34, .35), (-.13, .35), (-.36, .33), (-.35, .06)).reshape(-1, 2); crack = [c + (rim[i] - c) * u + A(-(rim[i] - c)[1], (rim[i] - c)[0]) * w for i, u, w in ((1, .5, .16), (3, .45, -.22), (5, .55, .18), (7, .5, -.14))]
    for i in range(4):   # four pieces, the breaks between them are jagged
        a, d = rim[1 + 2 * i], rim[(3 + 2 * i) % 8]; q = np.array([c, crack[i], a, rim[(2 + 2 * i) % 8], d, crack[(i + 1) % 4]]); m = q.mean(0); prism(k, m + (q - m) * .965 + unit(m) * (.012, .045, .015, .030)[i], 0, .06, 'Slab', (.45, .75, .3, .6)[i], .2, tilt=((3, -4, 0), (-7, 5, 4), (2, 2, -2), (8, -5, 5))[i], at=(0, 0, (0, .02, 0, .025)[i]))
    [pebble(k, (x, y, .02), s, 'Slab', R.uniform(.3, .8)) for x, y, s in ((.04, .02, .035), (.46, -.12, .045), (-.45, .16, .04), (.12, -.44, .035), (.40, .43, .03), (-.12, .1, .025), (-.42, -.42, .025))]
@piece('halls', .002)
def lt_candles(k): candle(k, -.05, .03, .042, .17); candle(k, .08, .05, .036, .10); candle(k, .015, -.075, .040, .06)
@piece('halls', .004)
def lt_arrows(k):
    for (x, y), a, L, whole in (((-.05, .10), .25, .66, True), ((.06, -.08), -.45, .52, True), ((-.20, -.16), 1.1, .34, False)):
        with k.at((x, y, .018), (0, 0, np.degrees(a))):
            k.tube([(-L / 2, 0, 0), (L / 2, 0, .006)], .0095, 'Wood', 4, .6); [k.add([(-L / 2 + .01, 0, 0), (-L / 2 + .15, 0, 0), (-L / 2 + .11, cos(q) * .04, sin(q) * .04), (-L / 2 - .02, cos(q) * .04, sin(q) * .04)], np.array([(0, 1, 2, 3)]), 'Bone', .85) for q in (.5, 2.64, 4.71)]
            if whole: h = L / 2; k.add([(h - .02, 0, .02), (h - .03, .032, .005), (h - .02, 0, -.01), (h - .03, -.032, .005), (h + .085, 0, .006)], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], 'Bone', .3, smooth=False)
            else: [k.tube([(L / 2 - .01, 0, .004), (L / 2 + .05, e * .016, .02 + e * .01)], (.006, .001), 'Wood', 3, .95) for e in (-1, 1)]
@piece('halls')
def lt_chain(k): k.chain([(-.42, -.10, .035), (-.20, .14, .035), (.04, .02, .035), (.10, -.18, .035), (.32, -.10, .035), (.34, .03, .035)], .165, .098, .017, 'Iron', 3, 6, 0)
@piece('halls', .006)
def lt_mush(k):
    for x, y, h, r in ((0, .02, .13, .062), (.085, -.03, .085, .046), (-.085, -.01, .10, .050), (.03, -.09, .055, .034), (-.05, .09, .07, .036), (.11, .07, .05, .028), (-.13, -.08, .04, .024)): lx = x * .25; k.tube([(x, y, 0), (x + lx, y, h)], (r * .26, r * .18), 'JCream', 4, .6, caps=False); k.lathe([(r * .3, -r * .12), (r, -.0), (r * .72, r * .46), (.001, r * .66)], (x + lx, y, h), 'JGlow', 7, lambda v, z=h: np.clip(.15 + (v[:, 2] - z) * 9, .05, .8))
@piece('halls', .012)
def lt_roots(k):
    R = k.R
    for i, (a, L, r) in enumerate(((.2, .62, .030), (1.5, .46, .022), (2.7, .58, .026), (4.0, .50, .024), (5.2, .42, .018))): t = np.linspace(0, 1, 7); q = a + .55 * np.sin(t * 5 + i * 2) * t; stick(k, np.stack([np.cos(q) * L * t, np.sin(q) * L * t, .018 + .03 * np.sin(t * 7 + i) * (1 - t) - .02 * t], 1), r, r * .2, 'JBark', (.35, .6, .5, .7, .45)[i], b=.4)
@piece('halls', .002)
def lt_books(k):
    with k.at((-.15, .06, 0), (0, 0, 24)): k.box((0, 0, .006), (.21, .29, .012), 'Leather', g=.7); k.box((.004, 0, .032), (.19, .27, .042), 'Paper', g=.55); k.box((0, .004, .058), (.21, .29, .012), 'Leather', (0, 0, 3), g=.85); k.box((-.103, 0, .032), (.012, .29, .06), 'Leather', g=.5)
    with k.at((.17, -.05, 0), (0, 0, -20)):
        k.box((0, 0, .005), (.40, .28, .010), 'Leather', g=.8)
        for e in (-1, 1): k.sheet(lambda u, v, e=e: np.stack([e * (.004 + .185 * u), (v - .5) * .26 * (1 - .06 * e * np.sin(u * 9) * (np.abs(v - .5) > .4)), .012 + .045 * np.sin(u * pi * .9) ** .7 * (1 - .3 * u)], -1), 6, 3, 'Paper', g=lambda u, v, e=e: .55 + .35 * u, flip=e < 0)
    for x, y, a in ((-.02, -.24, 15), (.12, .20, -40), (-.33, -.16, 70), (.40, .17, 8)):
        with k.at((x, y, .004), (0, 0, a)): k.sheet(lambda u, v: np.stack([(u - .5) * .17, (v - .5) * .23 + .02 * np.sin(u * 8) * (v > .9), .035 * u ** 3 + .012 * v ** 2], -1), 4, 3, 'Paper', g=.8)
@piece('halls', .003)
def lt_coins(k):
    R = k.R; n = 6; t = np.arange(n) * T / n
    for i, (x, y) in enumerate(scatter(k, 21, .25) * np.linspace(.35, 1.1, 21)[:, None]):
        r = .034; z = .004 + max(0, .055 - np.hypot(x, y) * .42) * R.uniform(.3, 1); q = look(unit(A(*R.normal(0, .30, 2), 1))); a = t + R.uniform(0, 1); P = np.concatenate([np.stack([np.cos(a) * r, np.sin(a) * r, 0 * a + h], 1) for h in (0, .009)]) @ q.T + A(x, y, z); j = np.arange(n); c = np.arange(1, n - 1); k.add(P, [tuple(f) for f in np.stack([j, (j + 1) % n, (j + 1) % n + n, j + n], 1)] + [tuple(f) for f in np.stack([0 * c, c, c + 1], 1) + n], 'Gold', R.uniform(.25, 1))

# ---------------------------------------------------------------- the fortress
@piece('fortress', .01)
def lt_ash(k):
    R = k.R; nu, nv = 11, 6; a, v = np.meshgrid(np.arange(nu) * T / nu, np.linspace(0, 1, nv), indexing='ij'); c = np.stack([np.cos(a) * 1.6, np.sin(a) * 1.6, v * 2], -1); r = .40 * v * (1 + .30 * nz(c * (1.3, 1.3, .4), 3)); z = .105 * (1 - v ** 1.7) * (1 + .8 * nz(c * 1.7, 5) * F.ss(0, .5, v)); k.net(np.stack([np.cos(a) * r, np.sin(a) * r, z], -1), 'LAsh', True, False, g=np.clip(.85 - .75 * v + .25 * nz(c * 2, 9), 0, 1), flip=True)
    for i, (x, y) in enumerate(scatter(k, 11, .36, .05)): d = np.hypot(x, y); pebble(k, (x, y, max(.015, .125 - d * .30)), R.uniform(.032, .058), 'Coal', R.uniform(.4, 1))
    [stick(k, p, .024, .015, 'Coal', .9) for p in (((-.27, -.13, .02), (-.05, -.02, .11), (.08, .05, .13)), ((.28, -.12, .02), (.08, .02, .12)))]
@piece('fortress', .012)
def lt_cinder(k):
    R = k.R
    for x, y, s, a, h in ((-.13, .04, 1.0, 25, .13), (.19, -.07, .72, -50, .09)):   # a stone split in two, embers in the split
        with k.at((x, y, 0), (0, 0, a), s): prism(k, [(-.15, -.05), (-.07, -.13), (-.018, -.12), (-.004, 0), (-.026, .12), (-.10, .10)], 0, h, 'Coal', .8, bev=.035); prism(k, [(.030, -.12), (.10, -.09), (.15, .02), (.09, .11), (.018, .12), (.036, 0)], 0, h * .86, 'Coal', .5, bev=.035); k.add([(-.05, -.105, h * .45), (.06, -.105, h * .45), (.06, .105, h * .45), (-.05, .105, h * .45), (0, 0, h * .80)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'Ember', .75)
    [pebble(k, (x, y, .02), s, 'Coal', R.uniform(.4, 1)) for (x, y), s in zip(scatter(k, 9, .40, .26), np.linspace(.065, .025, 9))]; [pebble(k, (x, y, .008), .016, 'Ember', .8) for x, y in ((.03, .10), (-.02, -.16), (.31, .07))]
@piece('fortress', None)
def lt_blade(k):
    def blade(z, w): return np.array([[(q * wi, y * .010, zi) for q, y in ((-1, 0), (0, -1), (1, 0), (0, 1))] for zi, wi in zip(z, w)])
    with k.at((-.04, .04, 0), (13, -15, 22)):
        k.net(blade((-.10, .20, .44), (.034, .038, .040)), 'Steel', False, True, g=.8, smooth=False, flip=True); k.tube([(-.13, 0, .425), (-.06, 0, .445), (.06, 0, .445), (.13, 0, .425)], (.020, .014, .014, .020), 'Gold', 5, .7); k.lathe([(.015, .45), (.019, .51), (.014, .57)], m='Gold', n=6, g=.15); k.lathe([(.012, .565), (.033, .595), (.012, .63), (.001, .632)], m='Gold', n=7, g=.85)
    with k.at((.20, -.17, .012), (0, 90, 35)): P = blade((-.15, .02, .11, .20), (.039, .038, .034, .001)); P[0, :, 2] += (.03, .0, -.035, 0); k.net(P[:, :, [1, 0, 2]], 'Steel', False, True, g=.9, smooth=False)
    [k.add(A((x, y, .004), (x + .05, y + .01, .006), (x + .02, y + .035, .012)).reshape(-1, 3), np.array([(0, 1, 2)]), 'Steel', .9) for x, y in ((.05, -.12), (.02, .16), (-.22, -.08))]
@piece('fortress', .01)
def lt_helmet(k):
    nu, nv = 12, 5; a = np.arange(nu) * T / nu - pi / 2; t = np.linspace(0, pi / 2 * .97, nv)
    with k.at((0, 0, .13), (-24, 32, -28)):
        P = np.array([[(cos(q) * .115 * cos(s), sin(q) * .138 * cos(s), .155 * sin(s)) for s in t] for q in a]); low = P[:, :1] - A(0, 0, .085); full = np.concatenate([low, P], 1); f = F.strip(nu, nv + 1, True); hole = (f // (nv + 1)); face = np.array([(set(h) <= {11, 0, 1}) and (set(q % (nv + 1)) == {0, 1}) for h, q in zip(hole, f)]); k.add(full.reshape(-1, 3), f[~face], 'Steel', .7)
        k.tube(P[:, 0] * (1.03, 1.03, 1), .010, 'Gold', 3, .7, closed=True); k.box((0, -.139, -.025), (.022, .014, .075), 'Gold', g=.8); s = np.linspace(.25, pi - .35, 7); k.add(np.concatenate([np.stack([0 * s, -np.cos(s) * r1, np.sin(s) * r2], 1) for r1, r2 in ((.136, .152), (.166, .196))]), np.stack([np.arange(6), np.arange(1, 7), np.arange(1, 7) + 7, np.arange(6) + 7], 1), 'Gold', .55); [k.ball((e * .117, 0, .01), (.012, .022, .022), 'Gold', 5, .9) for e in (-1, 1)]
@piece('fortress', .002)
def lt_cloth(k):
    nu, nv = 13, 8; u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); R = k.R; x = (u - .5) * .95; y = (v - .5) * .60; q = np.stack([x * 4, y * 4, 0 * x], -1); z = .008 + .055 * np.clip(np.sin(x * 11 + y * 7 + 1.3 * nz(q, 2)), 0, 1) ** 1.5; x = x + .05 * nz(q * .7, 4); y = y + .06 * nz(q * .7, 6); x[1:-1] += R.normal(0, .009, (nu - 2, nv)); y[1:-1] += R.normal(0, .010, (nu - 2, nv)); x[-1] += R.uniform(-.13, .05, nv); x[-2] += np.linspace(-.02, .02, nv); y[:, 0] += R.uniform(-.01, .02, nu); f = F.strip(nu, nv); ids = np.arange(nu * nv).reshape(nu, nv); holes = {ids[4, 3], ids[9, 5]}; keep = np.array([not (set(c) & holes) for c in f]); keep[[f_ for f_ in range(len(f)) if f[f_][0] in (ids[5, 1], ids[7, 5], ids[11, 2])]] = False; gold = np.isin(f % nv, (6, 7)).all(1) & keep; P = np.stack([x, y, z], -1).reshape(-1, 3); g = np.clip(.25 + z * 12, 0, 1).ravel(); k.add(P, f[keep & ~gold], 'Banner', g); k.add(P, f[gold], 'BannerGold', g)

# ---------------------------------------------------------------- town and jungle
def blades(k, n, r, h0, h1, w, m, out=.55, g0=.15, g1=.85): R = k.R; p = scatter(k, n, r); a = np.arctan2(p[:, 1], p[:, 0]) + R.normal(0, .5, n); q = np.hypot(p[:, 0], p[:, 1]) / r; s = out * (.04 + 1.15 * q); leaves(k, np.c_[p, np.full(n, -.01)], np.stack([np.cos(a) * s, np.sin(a) * s, np.ones(n)], 1), np.stack([-np.cos(a), -np.sin(a), 0 * a + .4], 1), R.uniform(h0, h1, n) * (1.1 - .35 * q), w, BLADE, m, g0 + (g1 - g0) * R.uniform(0, 1, n), 0.0, wild=.05)
@piece('green', None)
def lt_tuft_a(k): blades(k, 40, .11, .22, .42, .022, 'JLime', .7); blades(k, 16, .07, .25, .40, .024, 'JLeaf', .4, .4, .95)
@piece('green', None)
def lt_tuft_b(k): blades(k, 26, .15, .12, .24, .030, 'JLeaf', 1.0, .3, .95); blades(k, 24, .13, .16, .30, .020, 'JLime', .8, .1, .7)
def bunch(k, m, pts, petals, r, green='JLime'):
    for i, (x, y, h, s) in enumerate(pts): d = unit(A(x * 1.2, y * 1.2 - .25, 1)); q = A(x * 1.25, y * 1.25, h); f0 = A(x * .7, y * .7, -.01); leaves(k, [f0], [q - f0], (0, -1, .1), np.linalg.norm(q - f0), .012, STEM, green, .6, 0.0); flower(k, q, d, r * s, m, petals, None, PET, .28, .55 + .1 * (i % 3), .3)
@piece('green', None)
def lt_flowers_a(k): bunch(k, 'JCream', ((-.09, .05, .24, 1), (.10, .07, .20, .9), (.01, -.08, .17, 1.05), (.15, -.07, .13, .8), (-.16, -.07, .15, .85), (0, .15, .28, .9)), 6, .068); blades(k, 14, .15, .08, .15, .038, 'JLime', 1.2)
@piece('green', None)
def lt_flowers_b(k): bunch(k, 'JViolet', ((-.07, .06, .27, 1), (.08, .05, .23, 1), (.02, -.08, .19, .95), (.15, -.05, .15, .8), (-.15, -.05, .17, .85), (.03, .15, .31, .85), (-.05, -.16, .11, .7)), 5, .062, 'JLeaf'); blades(k, 14, .15, .10, .19, .034, 'JLeaf', 1.0, .4, .95)
def fallen(k, n, r, ms, L=(.075, .13)):
    R = k.R; p = scatter(k, n, r); a = R.uniform(0, T, n); two = np.arange(n) % 5 < 2; D = np.stack([np.cos(a), np.sin(a), R.uniform(.02, .28, n)], 1); U = np.c_[R.normal(0, .22, (n, 2)), np.ones(n)]; ln = R.uniform(*L, n); [leaves(k, np.c_[p, np.full(n, .010)][q], D[q], U[q], ln[q], ln[q] * .52, FALL, m, R.uniform(.15, .9, n)[q], -1.0) for q, m in ((~two, ms[0]), (two, ms[1]))]
@piece('green', .002)
def lt_leaves_a(k): fallen(k, 28, .44, ('JOrange', 'Straw'))
@piece('green', .002)
def lt_leaves_b(k): fallen(k, 28, .44, ('JLeaf', 'JWine'), (.085, .15))
@piece('green', .006)
def lt_twigs(k):
    R = k.R
    for i, (x, y, a, L, r) in enumerate(((-.05, .07, .3, .56, .013), (.08, -.08, 2.6, .44, .011), (-.18, -.13, 1.2, .30, .009), (.24, .12, 1.9, .26, .008))):
        d = A(cos(a), sin(a), 0); s = A(-sin(a), cos(a), 0); t = np.linspace(-.5, .5, 4); p = A(x, y, .014) + np.outer(t * L, d) + np.outer(.025 * np.sin(t * 9 + i), s); stick(k, p, r, r * .45, 'JBark', (.6, .8, .5, .75)[i]); [stick(k, [p[j], p[j] + (d * .8 + s * e) * L * .20 + A(0, 0, .02)], r * .6, r * .25, 'JBark', .7, 3) for j, e in ((1, .8), (2, -.8))[:2 if i < 3 else 1]]
    fallen_ = scatter(k, 7, .34, .1); a = R.uniform(0, T, 7); leaves(k, np.c_[fallen_, np.full(7, .012)], np.stack([np.cos(a), np.sin(a), .15 + 0 * a], 1), (0, 0, 1), .085, .045, FALL, 'JLeaf', R.uniform(.3, .9, 7), -1.0)
@piece('green', None)
def lt_clover(k):
    R = k.R; n = 12; p = scatter(k, n, .19); h = R.uniform(.045, .10, n)
    for i in range(n): a = np.arange(3) * T / 3 + R.uniform(0, 2); L = R.uniform(.045, .062); leaves(k, np.repeat(A(p[i, 0], p[i, 1], h[i])[None], 3, 0), np.stack([np.cos(a), np.sin(a), 0 * a + .12], 1), (0, 0, 1), L, L * .95, ROUND, 'JLime', R.uniform(.05, .75), .15)
    [pebble(k, (x, y, z), .021, 'JCream', .7, .3) for x, y, z in ((.05, .05, .125), (-.10, -.03, .11), (.10, -.11, .115))]

if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(GAME, 'Assets', 'Game', 'Models', 'Jungle'), os.path.join(GAME, 'Temp', 'litter'), dict(halls=(4.6, .28), fortress=(3, .3), green=(3.6, .3)))
