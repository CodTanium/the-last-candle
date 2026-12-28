"""Small things that fill the halls (name hall_...): books, candles, bones, pots, cloth. Front = -Y, standing on z = 0, metres; things for the wall have their back at y = 0.
Placed by Editor/DepthsClutter.cs."""
import math, random
from mathutils import Vector as V
from objects import *
from objects import OBJ, B, T, cos, sin, obj, ring, stone, wood, wax, fire, mat, metal, lift, dim, bone, horn, steel, gold, leather, cloth, glow, mouth, skull, slab, leafm

SPINES = ((.30, .05, .035), (.05, .11, .20), (.07, .16, .07), (.24, .15, .05), (.13, .05, .17), (.10, .075, .06), (.36, .24, .10))
def page(): return mat('page', (.62, .53, .36), (.38, .29, .17), 30, .9, stretch=(1, 8, 1))
def rust(): return mat('rust iron', (.13, .085, .065), (.05, .03, .022), 14, .75, .6, edge=(.36, .25, .18), spots=((.28, .10, .03), 1.1, .35))

def candle(k, w, f, c, h, r, b):
    """a candle with a soft top, a wick, a drop that ran down and a small flame"""
    c = V(c); k.lathe([(0, 0), (r * 1.08, 0), (r, h * .5), (r * .98, h * .94), (r * .85, h), (r * .5, h - r * .25), (0, h - r * .3)], c, w, b, 18, fold=.05, folds=4); k.ball(c + V((r * .7, -r * .5, h * .72)), (r * .32, r * .32, h * .22), w, b, seg=8)
    n = min(.014, r * .5); k.tube([c + V((0, 0, h - r * .3)), c + V((0, 0, h + .012))], .002, leather((.02, .015, .012)), b, 5); k.ball(c + V((0, 0, h + .016)), (n, n, n * 1.1), f, b, seg=12); k.spike(c + V((0, 0, h + .018)), c + V((0, 0, h + .020 + n * 3.4)), n * .97, f, b, n=10)

def book(k, at, size, m, p, rot=(0, 0, 0), stand=True, lite=False):
    """standing: spine to -Y (size = thick, deep, high); lying: size = wide, deep, thick"""
    from mathutils import Euler
    q = Euler([math.radians(a) for a in rot]).to_matrix(); at = V(at); w, d, h = size
    if lite:
        c = at + q @ V((0, 0, h / 2)); parts = [k.box(c + q @ V((0, .008, 0)), (w * .8, d - .012, h - .016), p, B, rot=rot, bevel=0), k.box(c, (w, d - .03, h) if stand else (w, d - .03, h), m, B, rot=rot, bevel=.003), k.box(c + q @ V((0, -d / 2, 0)), (w * .94, .012, h * .995), m, B, rot=rot, bevel=.003)]
        if stand: parts += [k.box(c + q @ V((0, -d / 2 - .006, z * h)), (w * .96, .005, .009), gold(), B, rot=rot, bevel=0) for z in (-.32, .3)]
        for o in parts: o['raw'] = 1
        return
    if stand: c = at + q @ V((0, 0, h / 2)); k.box(c + q @ V((0, .008, 0)), (w * .74, d - .012, h - .018), p, B, rot=rot, bevel=0); [k.box(c + q @ V((x * w * .42, 0, 0)), (w * .16, d, h), m, B, rot=rot, bevel=.002) for x in (-1, 1)]; k.box(c + q @ V((0, -d / 2, 0)), (w, .012, h), m, B, rot=rot, bevel=.004); [k.box(c + q @ V((0, -d / 2 - .006, z * h)), (w * 1.04, .006, .008), gold(), B, rot=rot, bevel=0) for z in (-.32, .3)]
    else: c = at + q @ V((0, 0, h / 2)); k.box(c + q @ V((0, .006, 0)), (w - .014, d - .012, h * .74), p, B, rot=rot, bevel=0); [k.box(c + q @ V((0, 0, x * h * .42)), (w, d, h * .16), m, B, rot=rot, bevel=.002) for x in (-1, 1)]; k.box(c + q @ V((0, -d / 2, 0)), (w, .012, h), m, B, rot=rot, bevel=.004)

@obj
def hall_bookcase(k):
    w = wood((.17, .095, .045)); p = page(); q = random.Random(11); L = [leather(tuple(v * .42 for v in c)) for c in SPINES]; W, D, H = 1.5, .42, 2.45
    [k.box((x * (W / 2 - .035), 0, H / 2), (.07, D, H), w, B, bevel=.01) for x in (-1, 1)]; k.box((0, D / 2 - .015, H / 2), (W - .1, .03, H - .1), w, B, bevel=0); k.box((0, 0, .06), (W + .06, D + .05, .12), w, B, bevel=.015); k.box((0, 0, H - .03), (W + .12, D + .09, .08), w, B, bevel=.02); k.box((0, -.01, H + .05), (W * .7, D * .7, .1), w, B, bevel=.03)
    zs = [.14 + .455 * i for i in range(5)]; [k.box((0, 0, z), (W - .13, D - .04, .035), w, B, bevel=.005) for z in zs[1:]]; [k.ball((x * (W / 2 - .035), -D / 2, z), .022, gold(), B, seg=10) for x in (-1, 1) for z in (.3, 1.2, 2.1)]
    for n, z in enumerate(zs):
        x = -W / 2 + .1; z += .018
        while x < W / 2 - .13:
            r = q.random(); t = q.uniform(.026, .062); h = q.uniform(.24, .37)
            if r < .10: x += q.uniform(.05, .16); continue
            if r < .17 and x < W / 2 - .42: [book(k, (x + .13, -.02, z + .05 * j), (.23, .30, .048), q.choice(L), p, rot=(0, 0, q.uniform(-12, 12)), stand=False, lite=True) for j in range(q.randint(2, 4))]; x += .28; continue
            book(k, (x + t / 2, q.uniform(-.05, -.01), z), (t, q.uniform(.24, .30), h), q.choice(L), p, rot=(0, q.choice((0, 0, 0, 0, 9, -7)), 0), lite=True); x += t + .004
    k.q = .7; skull(k, V((.36, -.05, zs[3] + .10)), .62, bone(), mouth(), 0, B, None); k.q = 1

@obj
def hall_book_pile(k):
    p = page(); q = random.Random(5); L = [leather(c) for c in SPINES]; z = 0
    for j in range(9): t = q.uniform(.045, .085); book(k, (q.uniform(-.04, .04), q.uniform(-.04, .04), z), (.30 - j * .008, .38 - j * .01, t), q.choice(L), p, rot=(0, 0, q.uniform(-35, 35)), stand=False); z += t
    z = 0
    for j in range(4): t = q.uniform(.045, .07); book(k, (.46 + q.uniform(-.03, .03), .12, z), (.27, .34, t), q.choice(L), p, rot=(0, 0, q.uniform(-60, 60)), stand=False); z += t
    book(k, (.30, -.38, 0), (.25, .33, .06), L[0], p, rot=(0, 0, 40), stand=False); book(k, (-.42, -.16, .0), (.24, .32, .055), L[1], p, rot=(0, 0, -25), stand=False); book(k, (-.27, -.05, .02), (.05, .28, .34), L[3], p, rot=(0, -58, 0)); w = wax(); f = fire(); candle(k, w, f, (.0, 0, sum((.0,)) + .56), .13, .03, B)
    for a in range(7): x, y = q.uniform(-.7, .75), q.uniform(-.7, -.3); k.box((x, y, .006 + a * .001), (.2, .27, .003), p, B, rot=(q.uniform(-3, 3), 0, q.uniform(0, 90)), bevel=0)

@obj
def hall_candles(k):
    w = wax(); f = fire(); q = random.Random(3); spots = [(0, 0)] + [(cos(a) * r, sin(a) * r) for a, r in [(j * 2.4, .11 + .035 * j) for j in range(11)]]
    for i, (x, y) in enumerate(spots): h = q.uniform(.06, .34) * (1.25 - .07 * i); r = q.uniform(.028, .05); candle(k, w, f, (x, y, 0), max(.05, h), r, B); k.lathe([(0, .016), (r * 1.6, .012), (r * 2.5, .003), (r * 2.6, 0)], (x, y, 0), w, B, 16, fold=.16, folds=5)
    k.lathe([(0, .008), (.42, .006), (.55, 0)], (0, 0, 0), w, B, 30, fold=.12, folds=7)

@obj
def hall_bones(k):
    m = bone(); q = random.Random(8)
    for j in range(17): a, r = q.uniform(0, T), q.uniform(.05, .62); p = V((cos(a) * r, sin(a) * r, .03)); d = V((cos(a * 3 + j), sin(a * 3 + j), q.uniform(-.02, .14))) * q.uniform(.13, .32); k.limb(p, p + d, .026, .022, m, B, bulge=-.009, at=.5, n=9); [k.ball(p + d + V((.012 * s, .01 * s, .004)), .024, m, B, seg=8) for s in (-1, 1)]
    skull(k, V((.08, -.12, .0)), .8, m, mouth(), 0, B, None); skull(k, V((-.34, .16, .0)), .72, m, mouth(), .02, B, None)
    for j in range(6): k.ring((.32, .22 + .055 * j, .10), .12 - .008 * j, .010, m, B, axis='Y', arc=(-10, 190), n=18)
    k.tube([V((.32, .2, .215)), V((.32, .38, .235)), V((.32, .52, .19))], .021, m, B, 8)

@obj
def hall_pots(k):
    c = mat('clay', (.34, .17, .09), (.13, .06, .03), 9, .7, edge=(.5, .3, .18)); d = mat('dark clay', (.13, .12, .12), (.05, .045, .045), 9, .55, edge=(.3, .28, .27)); q = random.Random(6); pot = lambda s: [(0, 0), (.12 * s, 0), (.21 * s, .12 * s), (.24 * s, .27 * s), (.17 * s, .43 * s), (.11 * s, .48 * s), (.14 * s, .54 * s), (.115 * s, .54 * s), (.085 * s, .47 * s), (.14 * s, .40 * s), (0, .36 * s)]
    k.lathe(pot(1.35), (0, .1, 0), c, B, 34); k.lathe(pot(1.0), (.42, -.08, 0), d, B, 30); k.lathe(pot(.8), (-.4, .06, 0), c, B, 28); [k.ring((0, .1, z), r, .011, d, B, n=34) for z, r in ((.30, .322), (.42, .312))]
    k.lathe([(.12, 0), (.2, .1), (.23, .22), (.215, .3)], (.06, -.44, .0), c, B, 26, jag=.13, seed=3, thick=.018); [k.box((q.uniform(-.55, .6), q.uniform(-.75, -.2), .02), (q.uniform(.06, .14), q.uniform(.05, .11), .016), c if q.random() < .7 else d, B, rot=(q.uniform(-25, 25), q.uniform(-25, 25), q.uniform(0, 180)), bevel=.003) for _ in range(16)]

@obj
def hall_rubble(k):
    s = stone((.30, .28, .25)); d = stone((.22, .21, .2)); q = random.Random(14); m = leafm((.13, .2, .06))
    for j in range(34): r = abs(q.gauss(0, .42)); a = q.uniform(0, T); f = max(.05, .24 - r * .16) * q.uniform(.6, 1.3); k.box((cos(a) * r, sin(a) * r * .8, f * .4 + max(0, .26 - r * .5) * q.random()), (f * 1.3, f, f * .8), s if j % 3 else d, B, rot=[q.uniform(0, 180) for _ in 'xyz'], bevel=f * .13)
    k.lathe([(.23, 0), (.23, .05), (.19, .09), (.19, .42), (.0, .42)], (.05, .1, .22), s, B, 16); [k.ball((q.uniform(-.5, .5), q.uniform(-.4, .4), q.uniform(.12, .3)), (.12, .1, .03), m, B, seg=10) for _ in range(5)]

@obj
def hall_rug(k):
    r = cloth((.26, .035, .03), 'rug'); g = cloth((.42, .28, .09), 'rug gold'); d = cloth((.07, .045, .07), 'rug dark'); q = random.Random(2)
    def sheet(w, l, z, m, hole=0):
        n, kz = 18, 26; vs = []; fs = []
        for i in range(kz + 1):
            for j in range(n + 1): x = (j / n - .5) * w; y = (i / kz - .5) * l; vs.append(V((x * (1 + .012 * sin(y * 5)), y, z + .012 * sin(x * 4 + y * 2.6) ** 2 + .010 * sin(y * 7 + x) ** 2)))
        for i in range(kz):
            for j in range(n): a = i * (n + 1) + j; fs.append((a, a + 1, a + n + 2, a + n + 1)) if not (hole and (i - 20) ** 2 + (j - 14) ** 2 < 5) else None
        o = k.mesh('rug', vs, fs, m, B); o.modifiers.new('t', 'SOLIDIFY').thickness = .012
    sheet(2.0, 3.2, .012, r, 1); sheet(1.72, 2.9, .0165, g, 1); sheet(1.6, 2.78, .021, d, 1); sheet(1.05, 2.1, .0255, g); sheet(.96, 2.0, .030, r)
    [k.tube([V((x, s * 1.6, .02)), V((x + q.uniform(-.02, .02), s * 1.68, .012)), V((x + q.uniform(-.03, .03), s * 1.76, .006))], .007, g, B, 5) for s in (-1, 1) for x in [-.97 + .068 * j for j in range(29)]]; k.ring((0, 0, .045), .30, .018, g, B, n=34); [k.box((cos(a) * .3, sin(a) * .3, .042), (.13, .13, .012), g, B, rot=(0, 0, math.degrees(a) + 45), bevel=0) for a in [j * T / 8 for j in range(8)]]

@obj
def hall_banner(k):
    c = cloth((.23, .03, .028), 'banner'); g = cloth((.45, .30, .09), 'banner gold'); i = rust(); w = wood(); k.tube([(-.56, -.10, 2.55), (.56, -.10, 2.55)], .024, i, B, 10); [k.spike((x * .56, -.10, 2.55), (x * .70, -.10, 2.55), .042, i, B, n=8) for x in (-1, 1)]; [k.tube([(x * .3, 0, 2.63), (x * .3, -.06, 2.63), (x * .3, -.10, 2.57)], .012, i, B, 6) for x in (-1, 1)]
    def flag(w0, z0, z1, y, m, tail, seed):
        q = random.Random(seed); n, r = 16, 26; vs = []; fs = []; cut = [q.uniform(0, .16) for _ in range(n + 1)]
        for a in range(r + 1):
            f = a / r
            for j in range(n + 1): u = j / n - .5; z = z0 + (z1 - z0) * f; z -= tail * f * (1 - abs(abs(u) * 4 - 1)) + (cut[j] * f ** 6); vs.append(V((u * w0 * (1 - .05 * sin(f * 3)), y - .035 * sin(u * 13 + f * 2.2) * (.3 + f) - .02 * sin(f * 5), z)))
        for a in range(r):
            for j in range(n):
                b = a * (n + 1) + j
                if not (seed and (a - 17) ** 2 / 9 + (j - 11) ** 2 < 2.2): fs.append((b, b + n + 1, b + n + 2, b + 1))
        o = k.mesh('flag', vs, fs, m, B); o.modifiers.new('t', 'SOLIDIFY').thickness = .008
    flag(1.0, 2.55, .75, -.115, g, .22, 4); flag(.88, 2.52, .82, -.128, c, .22, 4); k.ball((0, -.155, 1.72), (.085, .012, .16), g, B, seg=20); k.spike((0, -.155, 1.86), (0, -.155, 2.12), .05, g, B, bend=(.03, 0, 0), n=10); [k.box((0, -.15, z), (.34 - .1 * j, .008, .025), g, B, bevel=0) for j, z in enumerate((1.48, 1.42))]

@obj
def hall_chains(k):
    i = rust(); q = random.Random(4); k.box((0, -.03, 2.5), (1.3, .06, .12), i, B, bevel=.012); [k.ball((x, -.07, 2.5), .025, i, B, seg=10) for x in (-.55, 0, .55)]
    for x, n, end in ((-.5, 17, 'cuff'), (-.12, 24, 'hook'), (.22, 13, 'cuff'), (.52, 20, 'cage')):
        z = 2.45
        for j in range(n): k.ring((x + .012 * sin(j * .7), -.09, z), .032, .0085, i, B, axis='Y' if j % 2 else 'X', n=14, sq=(.72, 1.25)); z -= .062
        if end == 'cuff': k.ring((x, -.09, z - .04), .062, .015, i, B, n=20); k.ring((x, -.09, z - .005), .06, .012, i, B, n=20)
        if end == 'hook': k.tube([V((x, -.09, z + .02)), V((x, -.09, z - .1)), V((x + .05, -.09, z - .16)), V((x + .1, -.09, z - .11)), V((x + .1, -.09, z - .05))], [.014, .014, .013, .010, .002], i, B, 8)
        if end == 'cage': [k.ring((x, -.13, z - h), .10, .008, i, B, n=20) for h in (.02, .16, .30)]; [k.tube([V((x + cos(a) * .1, -.13 + sin(a) * .1, z - .02)), V((x + cos(a) * .115, -.13 + sin(a) * .115, z - .16)), V((x + cos(a) * .1, -.13 + sin(a) * .1, z - .30))], .006, i, B, 6) for a in ring8]; k.ball((x, -.13, z - .22), (.055, .06, .065), bone(), B, seg=14)
ring8 = [j * T / 8 for j in range(8)]

@obj
def hall_dead_guard(k):
    m = bone(); i = rust(); c = cloth((.10, .10, .13), 'rags'); L = leather(); k.q = .8; k.limb((0, -.10, .10), (0, -.02, .24), .11, .10, c, B); [k.ring((0, -.04 + .012 * j, .30 + .055 * j), .125 - .004 * abs(j - 2), .010, m, B, sq=(1, .72), n=22) for j in range(6)]; k.tube([V((0, .03, .16)), V((0, .06, .4)), V((0, .02, .68)), V((.04, -.02, .80))], .024, m, B, 8); [k.tube([V((0, -.10, .60)), V((x * .09, -.08, .625)), V((x * .17, -.03, .62))], .013, m, B, 7) for x in (-1, 1)]; k.box((0, -.125, .50), (.045, .02, .19), m, B, bevel=.006)
    skull(k, V((.05, -.06, .70)), .92, m, mouth(), .05, B, None); k.ball((.05, -.045, .845), (.105, .122, .10), i, B, seg=24, cut=lambda p: p.z > -.01); k.ring((.05, -.045, .838), .108, .010, i, B, sq=(1, 1.1), n=26)
    for x in (-1, 1):
        k.limb((x * .10, -.10, .10), (x * .17, -.50, .22 if x > 0 else .06), .042, .034, c, B, n=10); k.limb((x * .17, -.50, .22 if x > 0 else .06), (x * .19, -.88, .05), .03, .022, m, B, n=8); k.limb((x * .19, -.88, .06), (x * .21, -1.02, .10), .045, .032, L, B, n=10); k.ball((x * .17, -.02, .61), (.085, .085, .06), i, B, seg=18, cut=lambda p: p.z > -.02)
        k.limb((x * .17, -.03, .58), (x * .27, -.08, .32), .022, .018, m, B, n=8); k.limb((x * .27, -.08, .32), (x * .24, -.34, .10), .018, .015, m, B, n=8); [k.limb((x * .24, -.34, .09), (x * .24 + (f - 1) * .02, -.43, .03), .009, .006, m, B, n=6) for f in range(3)]
    k.box((.44, -.42, .03), (.055, .82, .012), i, B, rot=(0, 0, 20), bevel=.003); k.box((.30, -.80, .035), (.2, .03, .03), i, B, rot=(0, 0, 20), bevel=.005); k.tube([V((.30, -.80, .035)), V((.24, -.96, .035))], .015, L, B, 8); k.lathe([(0, .05), (.14, .045), (.29, .012), (.30, 0), (0, -.005)], (-.46, -.30, .02), wood(), B, 26); k.ring((-.46, -.30, .03), .295, .016, i, B, n=28); k.ball((-.46, -.30, .06), (.07, .07, .035), i, B, seg=16)

@obj
def hall_weapons(k):
    i = steel(); r = rust(); w = wood(); L = leather(); q = random.Random(9)
    for x, y, a, n in ((-.2, 0, 15, .9), (.25, .12, 70, .85), (.05, -.35, -40, .8)):
        c = V((x, y, .022)); d = V((cos(math.radians(a)), sin(math.radians(a)), 0)); k.box(c, (n, .055, .011), i if a > 0 else r, B, rot=(0, 0, a), bevel=.003); e = c - d * (n / 2); k.box(e, (.035, .22, .03), r, B, rot=(0, 0, a), bevel=.006); k.tube([e, e - d * .17], .015, L, B, 8); k.ball(e - d * .19, .025, r, B, seg=12)
    k.tube([V((-.75, -.4, .03)), V((.8, .42, .03))], .019, w, B, 8); k.spike((.78, .41, .03), (1.06, .56, .03), .045, i, B, n=4); k.tube([V((-.5, .5, .03)), V((.2, .36, .03))], .021, w, B, 8); k.box((.17, .30, .035), (.22, .26, .022), r, B, rot=(0, 0, -10), bevel=.007); k.lathe([(0, .06), (.16, .05), (.31, .012), (.32, 0), (0, -.005)], (-.62, .12, .0), w, B, 28); k.ring((-.62, .12, .012), .315, .017, r, B, n=30)
    [k.tube([V((x, y, .012)), V((x + cos(a) * .6, y + sin(a) * .6, .012))], .006, w, B, 5) for x, y, a in ((.5, -.5, .4), (.55, -.42, .7), (.45, -.45, .1), (-.1, .7, 2.9))]

@obj
def hall_feast(k):
    w = wood((.19, .105, .05)); d = wood((.10, .06, .035)); g = metal('silver'); y = gold(); c = mat('meat', (.42, .17, .07), (.17, .06, .025), 11, .45, edge=(.6, .3, .13)); b = mat('bread', (.52, .32, .13), (.28, .14, .05), 12, .85); f = fire(); x_ = wax(); q = random.Random(7)
    [k.box((0, -.40 + .2 * j, .80), (2.4, .19, .06), w, B, rot=(0, 0, q.uniform(-.4, .4)), bevel=.008) for j in range(5)]; [(k.box((x * .92, 0, .74), (.1, .9, .07), d, B, bevel=.01), [k.limb((x * .92, z * .3, .74), (x * .98, z * .4, .02), .05, .055, d, B, n=8) for z in (-1, 1)]) for x in (-1, 1)]; k.box((0, 0, .25), (1.9, .07, .09), d, B, bevel=.01)
    k.lathe([(0, .01), (.23, .015), (.30, .05), (.31, .045), (.24, 0), (0, 0)], (-.1, .02, .83), g, B, 34, sq=(1.35, 1)); k.ball((-.1, .02, .95), (.22, .15, .11), c, B, seg=24); [k.limb((-.1 + s * .16, -.04, .95), (-.1 + s * .30, -.10, 1.0), .05, .02, c, B, n=10) for s in (-1, 1)]; [k.ball((-.1 + s * .315, -.105, 1.007), .02, bone(), B, seg=8) for s in (-1, 1)]
    for x, z in ((-.85, -.22), (.62, .2), (.95, -.25), (-.6, .28)): k.lathe([(0, .01), (.10, .012), (.14, .03), (.145, .025), (.10, 0), (0, 0)], (x, z, .83), g, B, 26); k.lathe([(0, 0), (.045, 0), (.012, .02), (.012, .07), (.045, .10), (.05, .16), (.043, .16), (.03, .1), (0, .09)], (x + .19, z + .02, .83), y, B, 20)
    [k.ball((.35 + .07 * j, -.12 + .05 * (j % 2), .875), (.09, .06, .045), b, B, rot=(0, 0, 40 * j), seg=16) for j in range(3)]; k.lathe([(0, 0), (.07, 0), (.085, .12), (.05, .22), (.055, .27), (.045, .27), (.04, .2), (0, .05)], (-.98, .24, .83), g, B, 22); [k.ball((.9 + .05 * cos(a), .22 + .05 * sin(a), .865), .034, mat('apple', (.5, .05, .03), (.3, .12, .02), 8, .3), B, seg=12) for a in (0, 2, 4)]
    k.tube([(.12, .3, .83), (.12, .3, 1.08)], .014, y, B, 8); [candle(k, x_, f, (.12 + s * .12, .3, 1.10 - abs(s) * .03), .10, .017, B) for s in (-1, 0, 1)]; k.tube([V((0, .3, 1.07)), V((.06, .3, 1.02)), V((.12, .3, 1.06)), V((.18, .3, 1.02)), V((.24, .3, 1.07))], .010, y, B, 8); k.lathe([(0, 0), (.07, 0), (.05, .02)], (.12, .3, .83), y, B, 20)

@obj
def hall_alchemy(k):
    w = wood((.15, .085, .045)); i = rust(); p = page(); r = glow((.75, .07, .05), .8); e = glow((.14, .62, .2), .8); u = glow((.12, .24, .75), .8); gl = mat('bottle glass', (.35, .48, .42), (.16, .25, .21), 5, .06, .1, edge=(.9, 1, .95)); y = gold(); cork = wood((.30, .19, .10)); q = random.Random(12)
    k.box((0, 0, .86), (1.7, .72, .07), w, B, bevel=.012); [k.box((x * .74, z * .27, .42), (.09, .09, .84), w, B, bevel=.012) for x in (-1, 1) for z in (-1, 1)]; k.box((0, .02, .30), (1.5, .6, .045), w, B, bevel=.008); k.box((0, .32, 1.28), (1.7, .05, .06), w, B, bevel=.008); k.box((0, .24, 1.50), (1.66, .22, .04), w, B, bevel=.006); [k.box((x * .8, .30, 1.20), (.05, .07, .66), w, B, bevel=.008) for x in (-1, 1)]
    def flask(c, s, m, tall=False): k.lathe([(0, 0), (.05 * s, 0), (.085 * s, .05 * s), (.08 * s, .11 * s), (0, .112 * s)], c, m, B, 22); k.lathe([(.081 * s, .108 * s), (.025 * s, .17 * s), (.02 * s, (.30 if tall else .24) * s), (.032 * s, (.315 if tall else .255) * s), (.0, (.31 if tall else .25) * s)], c, gl, B, 22); k.ball(V(c) + V((0, 0, (.325 if tall else .265) * s)), (.02 * s, .02 * s, .022 * s), cork, B, seg=10)
    flask((-.55, -.05, .895), 1.5, e); flask((-.28, .12, .895), 1.15, r, True); flask((.60, .08, .895), 1.3, u); [flask((-.62 + .21 * j, .24, 1.52), .8 + .3 * ((j * 7) % 3) / 3, (r, e, u)[j % 3], j % 2) for j in range(7)]
    k.tube([V((.15, .1, .9)), V((.15, .1, 1.25)), V((.2, .1, 1.35)), V((.4, .1, 1.3)), V((.55, .09, 1.24))], .013, y, B, 8); k.ball((.15, .1, 1.0), (.10, .10, .11), y, B, seg=22); k.ring((.15, .1, .9), .11, .014, i, B, n=22); k.lathe([(0, .02), (.06, .015), (.115, .06), (.13, .10), (.115, .10), (.08, .04), (0, .035)], (-.02, -.18, .895), stone((.3, .3, .29)), B, 24); k.limb((-.02, -.18, .95), (.06, -.22, 1.08), .022, .014, stone((.3, .3, .29)), B, n=10)
    [k.box((.34 + s * .105, -.2, .905), (.21, .29, .022), p, B, rot=(0, s * -7, 6), bevel=.003) for s in (-1, 1)]; skull(k, V((-.70, .02, 1.0)), .62, bone(), mouth(), 0, B, None); [candle(k, wax(), fire(), (x, z, .895), h, .024, B) for x, z, h in ((.76, -.22, .16), (.70, -.14, .09), (-.12, .22, .12))]; [k.lathe([(0, 0), (.10, 0), (.13, .12), (.10, .22), (.07, .24), (0, .24)], (-.4 + .38 * j, 0, .325), (i, stone(), leather())[j], B, 20) for j in range(3)]

@obj
def hall_crates(k):
    w = wood((.21, .125, .06)); i = rust(); st = mat('straw', (.55, .41, .15), (.28, .19, .06), 20, .95); q = random.Random(10)
    def crate(c, s, a, open_=False):
        c = V(c); x = V((cos(a), sin(a), 0)); y = V((-sin(a), cos(a), 0)); g = math.degrees(a)
        for side, n in ((x, y), (-x, y), (y, x), (-y, x)): [k.box(c + side * s * .48 + V((0, 0, s * (.13 + .25 * j))), ((.035, s, s * .235) if abs(side.dot(x)) > .5 else (s, .035, s * .235)), w, B, rot=(0, 0, g), bevel=.006) for j in range(4)]
        [k.box(c + x * u * s * .49 + y * v * s * .49 + V((0, 0, s / 2)), (.075, .075, s + .02), w, B, rot=(0, 0, g), bevel=.008) for u in (-1, 1) for v in (-1, 1)]; k.box(c + V((0, 0, .03)), (s * .95, s * .95, .04), w, B, rot=(0, 0, g), bevel=0)
        if not open_: [k.box(c + y * (v * .25 - .375) * s + V((0, 0, s + .012)), (s * 1.02, s * .24, .03), w, B, rot=(0, 0, g), bevel=.006) for v in range(4)]
        else: k.ball(c + V((0, 0, s * .72)), (s * .42, s * .42, s * .14), st, B, seg=20); [k.tube([c + V((q.uniform(-.3, .3) * s, q.uniform(-.3, .3) * s, s * .8)), c + V((q.uniform(-.5, .5) * s, q.uniform(-.5, .5) * s, s * 1.0))], .004, st, B, 5) for _ in range(22)]; k.box(c + x * s * .72 + V((0, 0, s * .36)), (.04, s, s * .9), w, B, rot=(0, 24, g), bevel=.008)
    crate((-.32, .1, 0), .72, .12); crate((-.28, .12, .75), .5, .55); crate((.52, -.05, 0), .6, -.3, True); [k.ring((.05, -.62, .02 + .022 * j), .16 - .012 * j, .017, mat('rope', (.42, .32, .18), (.2, .14, .07), 40, .95), B, n=26) for j in range(4)]

@obj
def hall_cobweb(k):
    s = mat('web', (.62, .62, .64), (.42, .42, .45), 20, .9); c = V((0, -.02, 2.2)); ends = [V((-1.15, -.02, 2.25)), V((-1.0, -.10, 1.75)), V((-.62, -.22, 1.35)), V((0, -.16, 1.05)), V((.55, -.3, 1.45)), V((.95, -.5, 1.8)), V((1.1, -.6, 2.3))]
    [k.tube([c, c.lerp(e, .5) + V((0, 0, -.04)), e], .0045, s, B, 5) for e in ends]
    for r in (.18, .32, .46, .6, .75, .9): [k.tube([c.lerp(ends[j], r), (c.lerp(ends[j], r) + c.lerp(ends[j + 1], r)) / 2 + (c - (ends[j] + ends[j + 1]) / 2) * .05 + V((0, 0, -.02)), c.lerp(ends[j + 1], r)], .0032, s, B, 5) for j in range(len(ends) - 1)]
