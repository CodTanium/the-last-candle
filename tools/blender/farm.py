"""The farmland of Candlepeak: great barn, kitchen house, windmill, moon garden, market stand, tools, beds and fourteen crops (Blender 5.3, no window). Kit and materials: fortress.py, homeware.py, facade.py, castle.py.
Metres, front = -Y, ground at z = 0.     blender -b -P tools/blender/farm.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Farm/<name>.fbx, pictures in src/game/Temp/farm. Own work, free to share."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, A, T, pi, cos, sin, rad, nz, unit, spline, eul, look, strip, candle, rope, flame, wheel
from homeware import leaf, pot, apple, loaf, turned, jar
import facade as D
A = lambda p, *_: np.array(p, float)
def tap(k, pts, n, r0, r1, m, sides): p = spline(pts, n); k.tube(p, np.linspace(r0, r1, len(p)), m, sides)
F.LOOK.update(DeepWater=((.02, .09, .10), (.06, .2, .22), None, 1, .95, 0), Straw=((.62, .46, .2), (.9, .74, .4), None, 1, .08, 0), Soil=((.12, .075, .045), (.25, .165, .10), None, 1, .05, 0), Wheat=((.66, .47, .15), (.95, .76, .34), None, 1, .15, 0), Orange=((.72, .25, .04), (.95, .45, .10), None, 1, .4, 0), Green=((.10, .27, .05), (.32, .52, .14), None, 1, .25, 0), Pale=((.42, .58, .26), (.72, .82, .5), None, 1, .3, 0),
    Berry=((.55, .02, .04), (.92, .12, .10), None, 1, .6, 0), Grape=((.13, .04, .25), (.38, .16, .52), None, 1, .6, 0), Petal=((.95, .6, .05), (1, .82, .2), None, 1, .2, 0), MoonGlow=((.35, .7, 1), (.75, .95, 1), None, 1, 0, 1.6), EmberGlow=((1, .25, .04), (1, .55, .15), None, 1, 0, 1.6), StarGlow=((1, .75, .25), (1, .95, .6), None, 1, 0, 1.8), Frost=((.5, .75, .9), (.85, .97, 1), None, 1, .7, .15),
    RoofRed=((.42, .12, .06), (.66, .24, .12), 'Rock030', .8, .3, 0), Plaster=((.78, .70, .56), (.98, .92, .78), None, 1, .05, 0), GlassMoon=((.18, .45, .75), (.5, .8, 1), None, 1, 0, .55))
F.LOOK.update(Marble=((.70, .67, .62), (.95, .93, .90), None, 1, .5, 0), Dough=((.62, .36, .14), (.92, .66, .34), None, 1, .15, 0), Broth=((.50, .16, .04), (.80, .36, .10), None, 1, .7, 0), Ice=((.55, .80, .95), (.92, .99, 1), None, 1, .8, .1), Wine=((.20, .02, .08), (.45, .06, .16), None, 1, .8, 0), Milk=((.55, .70, .95), (.85, .93, 1), None, 1, .7, .3), Pale2=((.45, .60, .20), (.70, .80, .38), None, 1, .8, 0))
F.SOFT.update(Straw=.3, Green=.35, Pale=.35, Wheat=.4, Petal=.4, GlassMoon=1, MoonGlow=1, EmberGlow=1, StarGlow=1)
MAKE = {}; GROUPS = {}
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
# ---------------------------------------------------------------- shared
def half(make, top, rule=None):
    """a house in two files: the lower half you walk in, and roof + front, which fade when the hero is inside. Things made with k.keep stay in the lower half"""
    def f(k):
        add = F.Pile.add; k.keep = False
        def part(*a, **q):
            n = len(k.v); m = len(k.f); add(k, *a, **q); v = k.v[-1]; c = v.mean(0); up = not k.keep and (rule(c) if rule else c[2] > 3.4 or (c[2] > 2.9 and abs(c[1]) > 4.35) or (c[1] < -4.0 and c[2] > 1.45))
            if up != top: k.n -= len(v); del k.v[n:], k.g[n:], k.b[n:], k.d[n:], k.f[m:]
        k.add = part; make(k); used = sorted({m for _, m, _ in k.f}); k.f = [(f, used.index(m), q) for f, m, q in k.f]; k.mats = [k.mats[m] for m in used]
    f.__name__ = make.__name__ + ('_top' if top else ''); return f
def house(make): piece('houses')(half(make, False)); piece('houses')(half(make, True)); return make
def shingles(k, w, y0, z0, y1, z1, m='RoofRed', row=.42, wide=.34, t=.045):
    """one side of a roof from the low edge (y0, z0) to the high edge (y1, z1), w wide"""
    L = math.hypot(y1 - y0, z1 - z0); d = A((0, (y1 - y0) / L, (z1 - z0) / L)); up = A((0, -d[2], d[1])) * (1 if (y1 - y0) > 0 else -1); n = max(2, int(L / row)); k.net(np.stack([np.stack([A((x, y0, z0)) + d * s - up * .05 for s in (0, L)]) for x in (-w / 2, w / 2)]), 'Bark'); k.net(np.stack([np.stack([A((x, y0, z0)) + d * s - up * .07 for s in (0, L)]) for x in (-w / 2, w / 2)]), 'Bark', flip=True)
    for i in range(n):
        s = L * i / n; c = int(w / wide); o = .5 * (i % 2)
        for j in range(c + 1):
            x = -w / 2 + (j + o) * w / c
            if x > w / 2 + .05: continue
            q = k.r.uniform; a = A((x + q(-.02, .02), y0, z0)) + d * (s - .05 + q(-.02, .02)); b = a + d * (row * 1.35); W = w / c * .93; h = up * (t + q(0, .02)); V = [a - (W / 2, 0, 0) + h, a + (W / 2, 0, 0) + h, b + (W / 2, 0, 0) + up * .01, b - (W / 2, 0, 0) + up * .01, a - (W / 2, 0, 0), a + (W / 2, 0, 0)]; k.add(A(V), [(0, 1, 2, 3), (4, 5, 1, 0)], m, q(.15, .95), 0, False)
def frame(k, a, b, w=.22, m='Wood'): k.beam(a, b, w, m=m)
def planks_wall(k, x0, x1, z0, z1, y, m='Wood', wide=.3, hole=None, t=.06, top=None):
    """upright boards; hole(x) = (z0, z1) left open, top(x) = height there"""
    n = int(round((x1 - x0) / wide))
    for i in range(n):
        x = x0 + (i + .5) * (x1 - x0) / n; h = top(x) if top else z1; o = hole(x) if hole else None
        for a, b in ([(z0, h)] if not o else [(z0, o[0]), (o[1], h)]):
            if b - a > .12: k.plank((x, y, a), (x, y, b), (x1 - x0) / n * .95, t, m, up=(0, 1, 0), g=k.r.uniform(.2, .9), fine=.3)
def planks_side(k, y0, y1, z0, z1, x, m='Wood', wide=.3, top=None):
    n = int(round((y1 - y0) / wide)); [k.plank((x, y0 + (i + .5) * (y1 - y0) / n, z0), (x, y0 + (i + .5) * (y1 - y0) / n, z1), (y1 - y0) / n * .95, .06, m, up=(1, 0, 0), g=k.r.uniform(.2, .9), fine=.3) for i in range(n)]
def lantern(k, at, s=1.0, m='Glass'):
    with k.at(at, (0, 0, 0), s): k.lathe([(.001, .42), (.05, .40), (.12, .32), (.13, .30), (.001, .29)], m='Iron', n=8, g=.6); k.lathe([(.12, 0), (.13, .02), (.10, .05)], m='Iron', n=8, g=.6); k.lathe([(.085, .05), (.10, .16), (.085, .29)], m=m, n=8, g=.9); [k.tube([(cos(a) * .11, sin(a) * .11, .03), (cos(a) * .115, sin(a) * .115, .3)], .009, 'Iron', 5) for a in np.arange(4) * T / 4 + .4]; k.ring((0, 0, .45), .035, .008, 'Iron', 10, 5, turn=eul((90, 0, 0)))
def sheaf(k, at, h=.9, n=46, r=.10, rot=(0, 0, 0)):
    """a bound bundle of wheat"""
    with k.at(at, rot):
        for i in range(n): a = i * 2.4; q = r * math.sqrt((i + .5) / n); b = A((cos(a) * q * 1.4, sin(a) * q * 1.4, 0)); c = A((cos(a) * q * .7, sin(a) * q * .7, h * .5)); e = A((cos(a) * q * 2.2, sin(a) * q * 2.2, h)); k.tube([b, c, e], .008, 'Straw', 4, k.r.uniform(.2, .9)); k.ball(e, (.018, .018, .055), 'Wheat', 6, k.r.uniform(.4, 1))
        k.ring((0, 0, h * .5), r * .85, .02, 'Bark', 18, 6)
def hay(k, c, r, h, m='Straw', n=260):
    """a heap: a soft body with loose stalks"""
    with k.at(c):
        k.lathe([(r, 0), (r * .93, h * .3), (r * .7, h * .65), (r * .35, h * .92), (.001, h)], m=m, n=26, g=.35, wob=lambda a, z: 1 + .10 * nz(np.stack([np.cos(a) * 2, np.sin(a) * 2, z * 3], -1), 3))
        for i in range(n): a = k.r.uniform(0, T); u = k.r.uniform(.02, .95); q = r * (1 - u) ** .6 * 1.02; p = A((cos(a) * q, sin(a) * q, h * u)); d = A((cos(a) + k.r.uniform(-1, 1), sin(a) + k.r.uniform(-1, 1), k.r.uniform(-.6, .4))); k.tube([p, p + unit(d) * k.r.uniform(.12, .32)], .006, m, 3, k.r.uniform(.3, 1), caps=False)

# ---------------------------------------------------------------- the two big houses
@house
def farm_barn(k):
    """14 x 9 m: stone foot, board walls, timber frame, gambrel roof with a hay door and a crane, a wide gate"""
    W, H, DY = 7, 4.2, 4.5; gate = lambda x: (0, 3.5) if abs(x) < 1.9 else None
    for y, s in ((-DY, 1), (DY, -1)):
        with k.at((0, 0, 0), (0, 0, 0 if s > 0 else 180)): k.rows(-W, W, 0, .8, -DY, .5, 'Stone', .4, 1.9, hole=(lambda z: [(-1.95, 1.95)]) if s > 0 else None); planks_wall(k, -W, W, .8, H, -DY, hole=gate if s > 0 else None); 
    for s in (-1, 1):
        with k.at((0, 0, 0), (0, 0, 90 * s)): k.rows(-DY, DY, 0, .8, -W, .5, 'Stone', .4, 1.9)
        planks_side(k, -DY, DY, .8, H, s * W)
    prof = [(-5.15, 3.9), (-3.0, 6.9), (0, 8.35), (3.0, 6.9), (5.15, 3.9)]
    for s in (-1, 1):
        for a, b in zip(prof[:2], prof[1:3]): shingles(k, 15.2, a[0] * -s, a[1], b[0] * -s, b[1])
        # gable walls of upright boards that follow the roof
        roof = lambda y: float(np.interp(abs(y), [0, 3.0, 5.15], [8.35, 6.9, 3.9])) - .12
        n = 30; [k.plank((s * W, -DY + (i + .5) * 9 / n, H), (s * W, -DY + (i + .5) * 9 / n, roof(-DY + (i + .5) * 9 / n)), .285, .06, 'Wood', up=(1, 0, 0), g=k.r.uniform(.2, .9), fine=.3) for i in range(n)]
        [k.beam((s * 7.62, a[0], a[1] + .04), (s * 7.62, b[0], b[1] + .04), .2, .3, 'Bark') for a, b in zip(prof, prof[1:])]
    k.beam((-7.7, 0, 8.45), (7.7, 0, 8.45), .26, .2, 'Bark')
    # the frame shows inside and outside
    for x in (-6.9, -3.6, 3.6, 6.9):
        for y in (-4.38, 4.38): frame(k, (x, y, 0), (x, y, 4.3), .3, 'Bark')
        frame(k, (x, -4.4, 4.25), (x, 4.4, 4.25), .28, 'Bark'); [frame(k, (x, s * 4.3, 2.9), (x, s * 2.9, 4.2), .18, 'Bark') for s in (-1, 1)]; frame(k, (x, 0, 4.3), (x, 0, 8.2), .22, 'Bark')
    [frame(k, (-7, y, 4.25), (7, y, 4.25), .26, 'Bark') for y in (-4.6, 4.6)]; [frame(k, (s * 2.0, -4.68, 0), (s * 2.0, -4.68, 3.7), .3, 'Bark') for s in (-1, 1)]; frame(k, (-2.3, -4.7, 3.65), (2.3, -4.7, 3.65), .32, 'Bark')
    [frame(k, (s * x, -4.62, a), (s * y, -4.62, b), .17, 'Bark') for s in (-1, 1) for x, a, y, b in ((2.2, .85, 4.5, 4.1), (6.9, .85, 4.7, 4.1))]
    # gate wings, open
    k.keep = True
    for s in (-1, 1):
        with k.at((s * 2.05, -4.8, .05), (0, 0, s * 22)):
            planks_wall(k, s * .04 if s > 0 else -1.9, 1.9 if s > 0 else -.04, 0, 3.35, 0, 'Wood', .27); [k.beam((s * .05, -.07, z), (s * 1.88, -.07, z), .2, .07, 'Bark') for z in (.35, 1.7, 3.0)]; k.beam((s * .1, -.09, .4), (s * 1.8, -.09, 2.95), .16, .06, 'Bark'); [k.tube([(s * .02, -.12, z), (s * .8, -.13, z)], .03, 'Iron', 6) for z in (.35, 3.0)]
    k.keep = False
    # hay dormer with crane over the gate
    for s in (-1, 1): k.net(A([[(s * 1.3, -5.1, 4.3), (s * 1.3, -5.1, 6.2)], [(s * 1.3, -2.8, 4.3), (s * 1.3, -2.8, 6.2)]], float), 'Wood', flip=s > 0); frame(k, (s * 1.3, -5.15, 4.2), (s * 1.3, -5.15, 6.25), .18, 'Bark')
    planks_wall(k, -1.3, 1.3, 4.25, 6.2, -5.08, hole=lambda x: (4.5, 5.85) if abs(x) < .75 else None, top=lambda x: 7.2 - abs(x) * .85)
    for s in (-1, 1):
        for i in range(5): z = 6.05 + i * .28; X = 1.65 - i * .33; [k.plank((s * X, y, z), (s * X, y + .42, z), .40, .05, 'RoofRed', up=(s * .65, 0, .76), g=k.r.uniform(.2, .9), fine=.3) for y in np.arange(-5.4, -2.6, .42)]
    k.beam((0, -6.6, 7.05), (0, -3.5, 7.05), .2, .24, 'Bark'); k.tube([(0, -6.4, 6.95), (0, -6.4, 5.4)], .025, 'Straw', 6); k.lathe([(.12, 0), (.14, .04), (.12, .08)], (0, -6.46, 6.85), 'Iron', 14, rot=(90, 0, 0)); sheaf(k, (0, -6.4, 4.55), .85, 40); hay(k, (0, -4.0, 4.35), 1.0, 1.1, n=160)
    # sign: a wheat ear over the gate, lanterns, wheel, sheaves
    k.box((0, -4.92, 4.05), (1.6, .08, .62), 'Wood', g=.8); [k.ball((q * (.05 + .02 * i) + 0, -4.99, 3.9 + .07 * i), (.035, .02, .05), 'Gold', 7) for i in range(6) for q in (-1, 1)]; k.tube([(0, -4.98, 3.78), (0, -4.98, 4.32)], .014, 'Gold', 6)
    [lantern(k, (s * 2.35, -5.0, 2.7), 1.2) for s in (-1, 1)]; [k.tube([(s * 2.35, -4.75, 3.35), (s * 2.35, -5.0, 3.35), (s * 2.35, -5.0, 3.22)], .02, 'Iron', 6) for s in (-1, 1)]
    k.keep = True; wheel(k, (-5.2, -4.98, .75), .72, (78, 0, 0)); [sheaf(k, (4.4 + i * .42, -5.05 - .1 * (i % 2), 0), .95, 40, rot=(8, 0, 40 * i)) for i in range(4)]
    # floor of worn boards
    [k.plank((-6.9, -4.3 + i * .42, .03), (6.9, -4.3 + i * .42, .03), .40, .06, 'Wood', g=k.r.uniform(.1, .7), fine=.5) for i in range(21)]

@house
def farm_kitchen(k):
    """12 x 8.5 m: field stone and plaster between timber, a steep roof, a great chimney, a copper still hood and herbs under the eaves"""
    W, H, DY = 6, 3.6, 4.2; door = lambda z: [(-1.3, 1.3)]
    for s in (1, -1):
        with k.at((0, 0, 0), (0, 0, 0 if s > 0 else 180)):
            k.rows(-W, W, 0, 1.3, -DY, .55, 'Stone', .38, 1.7, hole=door if s > 0 else None)
            for a, b in (((-W, -1.35), (1.35, W)) if s > 0 else ((-W, W),)): k.box(((a + b) / 2, -DY, 2.45), (b - a, .3, 2.3), 'Plaster', g=.6)
            for x in ((-5.9, -4.1, -1.5, 1.5, 4.1, 5.9) if s > 0 else (-5.9, -3, 0, 3, 5.9)): frame(k, (x, -DY - .17, 1.2), (x, -DY - .17, 3.3), .24, 'Bark')
            frame(k, (-6.1, -DY - .17, 1.3), (-1.35 if s > 0 else 6.1, -DY - .17, 1.3), .22, 'Bark'); s > 0 and frame(k, (1.35, -DY - .17, 1.3), (6.1, -DY - .17, 1.3), .22, 'Bark'); frame(k, (-6.2, -DY - .12, 3.28), (6.2, -DY - .12, 3.28), .24, 'Bark')
            if s > 0:
                for x in (-2.8, 2.8):   # leaded windows with a flower box
                    k.box((x, -DY - .14, 2.4), (1.35, .1, 1.3), 'Glass', g=.9); [frame(k, (x + q * .72, -DY - .22, 1.7), (x + q * .72, -DY - .22, 3.2), .12) for q in (-1, 1)]; [frame(k, (x - .8, -DY - .22, z), (x + .8, -DY - .22, z), .12) for z in (1.72, 3.18)]; [k.tube([(x + q, -DY - .21, 1.78), (x + q, -DY - .21, 3.12)], .014, 'Iron', 4) for q in (-.36, 0, .36)]; [k.tube([(x - .66, -DY - .21, z), (x + .66, -DY - .21, z)], .014, 'Iron', 4) for z in (2.15, 2.5, 2.85)]
                    k.box((x, -DY - .42, 1.5), (1.5, .34, .28), 'Wood', g=.6); D.bush(k, (x, -DY - .42, 1.6), .65, .12, .22, 22, .6, .07)
    for s in (-1, 1):
        with k.at((0, 0, 0), (0, 0, 90 * s)): k.rows(-DY, DY, 0, 1.3, -W, .55, 'Stone', .38, 1.7); k.box((0, -W, 2.45), (8.4, .3, 2.3), 'Plaster', g=.6); [frame(k, (y, -W - .17, 1.2), (y, -W - .17, 3.65), .22, 'Bark') for y in (-2, 2)]; [frame(k, (-q * 4, -W - .17, 1.4), (-q * 2.1, -W - .17, 3.5), .16, 'Bark') for q in (-1, 1)]
        V = [(s * W, -4.3, 3.6), (s * W, 4.3, 3.6), (s * W, 0, 7.55)]; k.add(A(V), [(0, 1, 2) if s > 0 else (1, 0, 2)], 'Plaster', .6, 0, False); k.add(A(V) - (s * .2, 0, 0), [(1, 0, 2) if s > 0 else (0, 1, 2)], 'Plaster', .5, 0, False); frame(k, (s * 6.15, 0, 3.6), (s * 6.15, 0, 7.4), .22, 'Bark'); [frame(k, (s * 6.15, q * 2.1, 3.6), (s * 6.15, q * .2, 5.6), .18, 'Bark') for q in (-1, 1)]; [k.beam((s * 6.55, q * 5.0, 3.0), (s * 6.55, 0, 7.75), .2, .28, 'Bark') for q in (-1, 1)]
        shingles(k, 13.2, -s * 4.95, 3.05, 0, 7.72, 'RoofRed', .4, .32)
    k.beam((-6.7, 0, 7.8), (6.7, 0, 7.8), .24, .2, 'Bark')
    [frame(k, (x, -4.1, 3.6), (x, 4.1, 3.6), .24, 'Bark') for x in (-3, 0, 3)]
    # chimney
    with k.at((3.9, 3.0, 0)): 
        for s in range(4):
            with k.at((0, 0, 0), (0, 0, 90 * s)): k.rows(-.85, .85, 3.6, 9.2, -.85, .3, 'Stone', .4, 1.5)
        k.box((0, 0, 9.3), (2.0, 2.0, .25), 'Trim'); [k.lathe([(.22, 0), (.26, .05), (.2, .5), (.25, .56), (.15, .56), (.15, .1)], (q * .42, 0, 9.4), 'Clay', 16) for q in (-1, 1)]
    # door frame, half door, bell, pots, herbs
    [frame(k, (s * 1.42, -4.42, 0), (s * 1.42, -4.42, 3.1), .28, 'Bark') for s in (-1, 1)]; frame(k, (-1.7, -4.42, 3.05), (1.7, -4.42, 3.05), .3, 'Bark')
    k.keep = True
    with k.at((1.35, -4.5, .06), (0, 0, 68)): planks_wall(k, -1.25, -.03, 0, 2.8, 0, 'Wood', .25); [k.beam((-1.22, -.06, z), (-.05, -.06, z), .16, .06, 'Bark') for z in (.3, 1.45, 2.5)]
    k.keep = False
    k.lathe([(.17, 0), (.15, .03), (.10, .14), (.07, .2), (.001, .22)], (-1.9, -4.75, 2.55), 'Gold', 18, .8); k.tube([(-1.9, -4.4, 2.9), (-1.9, -4.75, 2.9), (-1.9, -4.75, 2.76)], .02, 'Iron', 6)
    for i in range(9):
        x = -5.4 + i * .42 if i < 6 else 4.6 + (i - 6) * .42; k.tube([(x, -4.62, 3.35), (x, -4.66, 3.1)], .008, 'Straw', 4); [leaf(k, (x, -4.66, 3.1), 60 * j, .24, .06, -1.0, .6, ('Leaf', 'Straw', 'Green')[i % 3], n=5) for j in range(9)]
    [pot(k, (x, -5.0, 0), r, h) for x, r, h in ((-5.2, .26, .4), (-4.6, .18, .3), (5.3, .28, .45))]; [leaf(k, (x, -5.0, h), j * .7, .5, .11, .9, 1.0, 'Leaf', n=6) for x, h in ((-5.2, .4), (-4.6, .3), (5.3, .45)) for j in range(9)]; D.barrel(k, (4.5, -4.95, 0)); D.sack(k, (3.9, -4.95, 0)); [lantern(k, (s * 1.75, -4.85, 2.0 if s > 0 else 1.6), 1.1) for s in (1,)]
    k.box((0, -5.12, 2.78), (1.7, .08, .62), 'Wood', g=.8); [k.tube([(q, -5.1, 3.05), (q, -4.95, 3.2)], .02, 'Iron', 5) for q in (-.7, .7)]; k.lathe([(.05, 0), (.16, .06), (.2, .16), (.19, .24), (.21, .26), (.001, .26)], (-.35, -5.2, 2.6), 'Copper', 18); k.lathe([(.06, 0), (.12, .06), (.12, .14), (.04, .2), (.04, .3), (.06, .32), (.001, .32)], (.4, -5.2, 2.6), 'Emerald', 16)
    [k.plank((-5.8, -4.0 + i * .5, .03), (5.8, -4.0 + i * .5, .03), .48, .06, 'Slate', g=k.r.uniform(.1, .8), fine=.6) for i in range(17)]

@piece('houses')
def farm_mill(k):
    """windmill: round tower of stone, plaster above, a turning cap; the sails are farm_sails"""
    k.lathe([(2.9, 0), (2.8, .3), (2.55, 3.0)], m='Stone', n=44, g=.5, wob=lambda a, z: 1 + .012 * nz(np.stack([np.cos(a) * 9, np.sin(a) * 9, z * 4], -1), 3))
    for r in range(8):
        n = 22; [k.block((cos(a) * (2.88 - r * .045), sin(a) * (2.88 - r * .045), .2 + r * .37), (.72, .2, .33), 'Stone', (0, 0, math.degrees(a) + 90), cell=.3) for a in (np.arange(n) + .5 * (r % 2)) * T / n if not (r < 6 and abs(((a - 1.5 * pi) + pi) % T - pi) < .32)]
    k.lathe([(2.5, 3.0), (2.0, 7.2)], m='Plaster', n=44, g=.6); [k.ring((0, 0, z), r, .10, 'Bark', 44, 7, .5) for z, r in ((3.05, 2.55), (5.1, 2.29), (7.2, 2.06))]; [k.beam((cos(a) * 2.55, sin(a) * 2.55, 3.05), (cos(a) * 2.05, sin(a) * 2.05, 7.2), .16, m='Bark') for a in np.arange(8) * T / 8 + .39]
    k.lathe([(2.35, 7.2), (2.3, 7.45), (1.9, 8.6), (1.1, 9.5), (.001, 9.9)], m='RoofRed', n=36, g=.4)
    for i in range(7): 
        z = 7.3 + i * .37; R = float(np.interp(z, [7.2, 8.6, 9.5, 9.9], [2.36, 1.95, 1.15, .2])); R2 = float(np.interp(z + .5, [7.2, 8.6, 9.5, 9.9], [2.36, 1.95, 1.15, .06])) + .03; n = max(6, int(R * 13)); [k.add(A([(cos(b - .5 * T / n) * (R + .07), sin(b - .5 * T / n) * (R + .07), z), (cos(b + .46 * T / n) * (R + .07), sin(b + .46 * T / n) * (R + .07), z), (cos(b + .46 * T / n) * R2, sin(b + .46 * T / n) * R2, z + .5), (cos(b - .5 * T / n) * R2, sin(b - .5 * T / n) * R2, z + .5)]), [(0, 1, 2, 3)], 'RoofRed', k.r.uniform(.1, .95), 0, False) for b in (np.arange(n) + .5 * (i % 2)) * T / n]
    k.lathe([(.06, 0), (.12, .1), (.03, .2), (.16, .4), (.03, .6), (.001, .9)], (0, 0, 9.85), 'Gold', 14); k.beam((0, -3.3, 8.0), (0, 1.5, 8.0), .34, m='Bark')
    # door, steps, windows, balcony, sacks
    k.box((0, -2.82, 1.15), (1.2, .16, 2.2), 'Wood', g=.4); [k.beam((s * .7, -2.92, 0), (s * .7, -2.92, 2.4), .2, m='Bark') for s in (-1, 1)]; k.beam((-.85, -2.92, 2.4), (.85, -2.92, 2.4), .24, m='Bark'); [k.block((0, -3.1 - .3 * i, .1), (1.6, .34, .2 - .06 * i), 'Trim') for i in range(2)]
    for z, a in ((4.2, 270), (4.4, 200), (4.4, 340), (6.0, 270)): r = float(np.interp(z, [3, 7.2], [2.52, 2.0])); c = A((cos(rad(a)) * r, sin(rad(a)) * r, z)); k.box(c, (.62, .16, .8), 'Glass', (0, 0, a + 90), g=.9); [k.box(c + (cos(rad(a)) * .06, sin(rad(a)) * .06, q * .45), (.86, .16, .12), 'Bark', (0, 0, a + 90)) for q in (-1, 1)]
    [D.sack(k, (1.5 + .45 * i, -3.0 + .12 * i, 0), .22, .5) for i in range(3)]; D.sack(k, (1.75, -2.95, .42), .2, .45, (0, 60, 10)); lantern(k, (-1.0, -3.1, 1.9))
@piece('parts')
def farm_sails(k):
    """four sails round the middle; turns round Y"""
    k.lathe([(.001, -.5), (.2, -.45), (.3, -.2), (.3, .2), (.001, .22)], m='Bark', n=18, rot=(90, 0, 0))
    for q in range(4):
        with k.at((0, 0, 0), (0, 90 * q, 0)):
            k.beam((0, 0, .1), (0, 0, 5.4), .2, m='Bark'); [k.beam((-.1, 0, z), (1.25, .16, z), .06, m='Wood') for z in np.arange(1.0, 5.4, .44)]; k.beam((1.25, .16, 1.0), (1.25, .16, 5.35), .07, m='Wood'); k.beam((-.35, 0, 1.0), (-.35, 0, 5.35), .06, m='Wood')
            u = np.linspace(0, 1, 9); v = np.linspace(0, 1, 13); P = np.stack([np.stack([.06 + 1.12 * a + 0 * v, .04 + .13 * a - .10 * np.sin(a * pi) * np.sin(v * pi), 1.02 + 4.3 * v], 1) for a in u]); D.cloth(k, P, 'Linen' if q % 2 else 'ClothA')

# ---------------------------------------------------------------- inside: the places of work
@piece('work')
def farm_quern(k):
    """mill stones with a hopper: grain becomes flour (the upper stone is farm_stone)"""
    k.lathe([(.95, 0), (1.0, .06), (.95, .5), (1.05, .55), (1.05, .7), (.001, .7)], m='Stone', n=36, wob=lambda a, z: 1 + .02 * nz(np.stack([np.cos(a) * 5, np.sin(a) * 5, z * 5], -1), 3)); [k.beam((s * 1.15, y, 0), (s * .55, y * .5, 2.3), .12, m='Wood') for s in (-1, 1) for y in (-.5, .5)]; k.beam((-.75, 0, 2.3), (.75, 0, 2.3), .16, m='Bark')
    k.net(np.stack([np.stack([A((x * w, y * w, z)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for z, w in ((1.5, .14), (2.15, .5))], 1), 'Wood', cu=True); k.lathe([(.36, 0), (.2, .1), (.001, .13)], (0, 0, 1.98), 'Wheat', 16); k.lathe([(.18, 0), (.5, .02), (.6, .18), (.55, .2), (.001, .1)], (1.25, -.5, 0), 'Wood', 18); k.lathe([(.42, 0), (.25, .1), (.001, .16)], (1.25, -.5, .1), 'Linen', 16); [D.sack(k, (-1.3 + .1 * i, -.6 + .55 * i, 0), .22, .55) for i in range(2)]
@piece('parts')
def farm_stone(k): k.lathe([(.86, 0), (.9, .04), (.88, .26), (.8, .3), (.16, .3), (.14, .1), (.001, .1)], m='Trim', n=34, wob=lambda a, z: 1 + .012 * nz(np.stack([np.cos(a) * 7, np.sin(a) * 7, z * 9], -1), 3)); k.tube([(.7, 0, .28), (.7, 0, .62)], .035, 'Wood', 8); [k.beam((cos(a) * .2, sin(a) * .2, .31), (cos(a) * .8, sin(a) * .8, .31), .05, m='Iron') for a in (0, pi)]
@piece('work')
def farm_thresh(k):
    """a threshing floor: sheaves lie spread, two flails, a winnowing basket, a heap of grain"""
    k.box((0, 0, .03), (3.4, 2.4, .06), 'Linen', g=.4); [k.tube([p := A((k.r.uniform(-1.5, 1.5), k.r.uniform(-1.0, 1.0), .08 + k.r.uniform(0, .1))), p + A((cos(a), sin(a), k.r.uniform(-.05, .1))) * k.r.uniform(.3, .6)], .008, 'Straw', 3, k.r.uniform(.2, 1), caps=False) for a in np.linspace(0, 40, 420)]
    [sheaf(k, (-1.2 + .6 * i, .7, .18), .9, 34, rot=(-82, 0, 14 * (i % 3 - 1))) for i in range(4)]; k.lathe([(.5, 0), (.34, .14), (.001, .26)], (1.1, -.55, .05), 'Wheat', 22)
    for x, r in ((-.6, 30), (.2, -20)): k.tube([(x, -1.4, .12), (x + .3, -.2, .12)], .025, 'Wood', 7); k.tube([(x + .3, -.2, .13), (x + .34, -.08, .14)], .012, 'Leather', 5); k.tube([(x + .34, -.08, .13), (x + .34 + .5 * sin(rad(r)), .42, .13)], .036, 'Bark', 8)
    k.lathe([(.42, 0), (.55, .16), (.52, .17), (.4, .03), (.001, .03)], (-1.2, -.7, .06), 'Straw', 24)
@piece('work')
def farm_oven(k):
    """bread oven of brick with a fire and loaves"""
    k.rows(-1.1, 1.1, 0, .95, -.9, .5, 'Stone', .32, 1.7); [k.rows(-.9, .9, 0, .95, -1.1, .4, 'Stone', .32, 1.7) if False else None for _ in (0,)]; k.box((0, 0, .47), (2.16, 1.7, .9), 'Stone'); k.box((0, -.1, 1.0), (2.4, 2.0, .12), 'Trim')
    k.lathe([(1.0, 1.05), (.98, 1.4), (.78, 1.85), (.4, 2.1), (.001, 2.16)], m='Clay', n=32, wob=lambda a, z: 1 + .02 * nz(np.stack([np.cos(a) * 3, np.sin(a) * 3, z * 3], -1), 3)); k.wedge_ring((0, -.96, 1.1), .42, .62, .2, 9, 'Trim'); k.ball((0, -.86, 1.25), (.42, .16, .36), 'Void', 14); k.ball((0, -.95, 1.12), (.34, .1, .06), 'Ember', 10); [flame(k, (x, -.98, 1.12), .24) for x in (-.16, .05, .2)]
    k.lathe([(.2, 2.0), (.2, 3.4), (.28, 3.45), (.16, 3.5)], (.1, .3, 0), 'Clay', 16); [loaf(k, (x, -.92, 1.12), .3, .1) for x in (-.85, .8)]; k.tube([(1.0, -1.15, 0), (1.15, -.9, 2.0)], .025, 'Wood', 7); k.box((1.16, -.88, 2.1), (.3, .03, .4), 'Wood', (8, 0, 0)); [k.tube([(-.5 + .2 * i, -.95, .1), (-.45 + .2 * i, -.95, .55)], .06, 'Bark', 7) for i in range(4)]
@piece('work')
def farm_hearth(k):
    """the great cooking place: a cauldron on a crane over the fire, pans, spoons, a table with vegetables"""
    k.rows(-1.5, 1.5, 0, 2.4, .1, .4, 'Stone', .36, 1.7, hole=lambda z: [(-1.05, 1.05)] if z < 1.6 else []); k.box((0, .55, 1.2), (3.0, .3, 2.4), 'Stone', g=.2); k.box((0, .1, 2.45), (3.3, .8, .16), 'Bark'); k.box((0, .1, .08), (2.4, 1.1, .16), 'Trim'); [k.tube([(x, -.25, .22), (x * .4, .25, .3)], .08, 'Bark', 8) for x in (-.5, -.2, .2, .5)]; [flame(k, (x, 0, .3), .42) for x in (-.3, -.1, .12, .3)]; k.ball((0, .05, .25), (.5, .22, .08), 'Ember', 12)
    k.lathe([(.12, 0), (.36, .08), (.47, .28), (.44, .5), (.38, .58), (.42, .62), (.37, .62), (.36, .52), (.001, .5)], (0, -.05, .78), 'Iron', 26); k.lathe([(.36, 0), (.001, .02)], (0, -.05, 1.29), 'Orange', 20); k.tube(spline([(-.38, -.05, 1.38), (0, -.05, 1.72), (.38, -.05, 1.38)], 12), .014, 'Iron', 6); k.tube([(0, -.05, 1.7), (0, -.05, 2.3)], .018, 'Iron', 6); [k.ball((q * .16, -.12 + .1 * abs(q), 1.31), .05, m, 8) for q, m in ((-1, 'Orange'), (.4, 'Green'), (1, 'Berry'))]
    for i, m in enumerate(('Copper', 'Iron', 'Copper', 'Iron')): x = -1.2 + .32 * i; k.lathe([(.001, 0), (.13, .01), (.14, .05), (.12, .04), (.001, .02)], (x, -.2, 2.0), m, 18, rot=(90, 0, 0)); k.beam((x, -.18, 2.1), (x, -.18, 2.36), .03, .015, m)
    for i in range(5): jar(k, (.35 + .27 * i, .05, 2.53), .085, .2, ('Clay', 'ClothC', 'Clay', 'ClothD', 'Clay')[i])
@piece('work')
def farm_still(k):
    """copper still for potions and medicine: pot, swan neck, coil barrel, bottles"""
    k.lathe([(.55, 0), (.6, .1), (.55, .5), (.45, .55), (.001, .55)], (-.7, 0, 0), 'Stone', 20); [flame(k, (-.7 + x, -.5, .12), .2) for x in (-.15, .08)]; k.ball((-.7, -.52, .1), (.24, .08, .05), 'Ember', 8); k.lathe([(.3, 0), (.52, .12), (.56, .4), (.45, .7), (.2, .85), (.16, 1.0), (.26, 1.12), (.22, 1.3), (.001, 1.4)], (-.7, 0, .55), 'Copper', 30); [k.ring((-.7, 0, z), r, .018, 'Gold', 30, 6) for z, r in ((.98, .57), (1.42, .2))]
    tap(k, [(-.7, 0, 1.9), (-.62, 0, 2.15), (-.2, 0, 2.2), (.35, 0, 1.8), (.7, 0, 1.45)], 20, .11, .045, 'Copper', 12); D.barrel(k, (.8, 0, 0), .42, 1.25, lid=False); k.lathe([(.38, 0), (.001, .01)], (.8, 0, 1.12), 'Sapphire', 20); t = np.linspace(0, 3 * T, 60); k.tube(np.stack([.8 + .27 * np.cos(t), .27 * np.sin(t), 1.4 - t * .02], 1), .03, 'Copper', 8); k.tube([(.8, -.42, .4), (.8, -.62, .34)], .03, 'Copper', 8)
    k.box((1.75, 0, .42), (.8, .7, .84), 'Wood'); [k.lathe([(.05, 0), (.09, .03), (.095, .14), (.03, .22), (.03, .3), (.045, .31), (.001, .3)], (1.5 + .17 * i, -.12 + .12 * (i % 2), .84), m, 14) for i, m in enumerate(('Emerald', 'Ruby', 'Sapphire', 'Emerald'))]
@piece('work')
def farm_seeds(k):
    """seed chest: forty drawers with little signs, jars and scales on top"""
    k.box((0, 0, .75), (2.2, .5, 1.5), 'Wood', g=.3); [(k.box((-.96 + .275 * i, -.27, .2 + .27 * j), (.25, .05, .24), 'Wood', g=k.r.uniform(.4, .95)), k.ball((-.96 + .275 * i, -.31, .17 + .27 * j), .018, 'Gold', 7), k.box((-.96 + .275 * i, -.297, .25 + .27 * j), (.11, .01, .06), 'Paper')) for i in range(8) for j in range(5)]; k.box((0, 0, 1.53), (2.35, .6, .07), 'Bark'); [jar(k, (-.95 + .24 * i, .05, 1.57), .085, .22, ('Clay', 'ClothA', 'ClothD')[i % 3]) for i in range(5)]; k.lathe([(.14, 0), (.04, .04), (.03, .4), (.05, .42)], (.6, 0, 1.57), 'Gold', 14); k.tube([(.28, 0, 2.0), (.92, 0, 1.96)], .014, 'Gold', 6); [(k.lathe([(.001, 0), (.11, .02), (.13, .05), (.001, .02)], (x, 0, z), 'Gold', 16), [k.tube([(x + cos(a) * .12, sin(a) * .12, z + .05), (x, 0, z + .3)], .004, 'Gold', 3) for a in (0, 2.1, 4.2)]) for x, z in ((.28, 1.70), (.92, 1.66))]; k.ball((.28, 0, 1.75), (.07, .07, .03), 'Wheat', 10)
@piece('work')
def farm_stand(k):
    """the player's own market stand: striped roof, counter with baskets, a money box, a slate for prices"""
    k.box((0, -.5, .5), (3.0, .8, .9), 'Wood', g=.4); [k.plank((-1.5 + .3 * i + .15, -.92, .06), (-1.5 + .3 * i + .15, -.92, .94), .28, .05, 'Wood', up=(0, 1, 0), g=k.r.uniform(.3, .95), fine=.3) for i in range(10)]; k.box((0, -.55, .98), (3.3, 1.05, .08), 'Bark'); [k.beam((x, y, 0), (x, y, h), .12, m='Bark') for x in (-1.6, 1.6) for y, h in ((-.95, 2.35), (.85, 2.9))]
    v = np.linspace(0, 1, 9)
    for i in range(11): x0, x1 = -1.9 + i * 3.8 / 11, -1.9 + (i + 1) * 3.8 / 11; P = np.stack([np.stack([x + 0 * v, 1.0 - 2.35 * v, 3.0 - .72 * v - .12 * np.sin(v * pi)], 1) for x in (x0, x1)]); D.cloth(k, P, 'ClothD' if i % 2 else 'Linen'); c = (x0 + x1) / 2; a = np.linspace(0, pi, 7); k.add(np.concatenate([[(x0, -1.36, 2.28), (x1, -1.36, 2.28)], np.stack([c + np.cos(a) * (x1 - x0) / 2, 0 * a - 1.37, 2.28 - np.sin(a) * .22], 1)]), [tuple([1] + list(range(2, 9)) + [0])], 'ClothD' if i % 2 else 'Linen', .6, .3, False)
    for x, m, n in ((-1.1, 'Orange', 9), (-.35, 'Berry', 12), (.4, 'Green', 7)):
        k.lathe([(.24, 0), (.32, .16), (.30, .17), (.22, .02), (.001, .02)], (x, -.6, 1.02), 'Straw', 20); [k.ball((x + cos(i * 2.4) * .2 * math.sqrt(i / n), -.6 + sin(i * 2.4) * .2 * math.sqrt(i / n), 1.17), .07, m, 9, k.r.uniform(.3, 1)) for i in range(n)]
    k.box((1.15, -.5, 1.12), (.42, .3, .2), 'Wood', g=.8); [k.box((1.15 + s * .16, -.5, 1.12), (.04, .32, .22), 'Iron') for s in (-1, 1)]; k.coins(A([(1.15 + k.r.uniform(-.14, .14), -.72 + k.r.uniform(-.05, .05), 1.03 + .008 * i) for i in range(12)]), A([(0, 0, 1.)] * 12), .035); k.box((0, .9, 2.0), (1.4, .05, .7), 'Bark'); k.box((0, .87, 2.0), (1.25, .04, .56), 'Slate', g=.1); [k.beam((-.5, .84, 2.15 - .14 * i), (.1 + .1 * (i % 2), .84, 2.15 - .14 * i), .02, .01, 'Linen') for i in range(3)]; [D.crate(k, (x, .55, 0), .7, .5, .4, y) for x, y in ((-1.0, 5), (.9, -8))]; lantern(k, (-1.6, -1.12, 1.75)); lantern(k, (1.6, -1.12, 1.75))
@piece('work')
def farm_well(k):
    n = 16
    for r in range(4): [k.block((cos(a) * .95, sin(a) * .95, .14 + .23 * r), (.38, .26, .21), 'Stone', (0, 0, math.degrees(a) + 90)) for a in (np.arange(n) + .5 * (r % 2)) * T / n]
    k.ring((0, 0, .95), .95, .13, 'Trim', 32, 8, flat=.6); k.lathe([(.8, 0), (.001, .01)], (0, 0, .55), 'DeepWater', 24); [k.beam((s * 1.0, 0, .3), (s * 1.0, 0, 2.3), .15, m='Bark') for s in (-1, 1)]; k.tube([(-1.1, 0, 1.9), (1.25, 0, 1.9)], .09, 'Wood', 10); t = np.linspace(0, 5 * T, 80); k.tube(np.stack([-.25 + t * .017, np.cos(t) * .11, 1.9 + np.sin(t) * .11], 1), .02, 'Straw', 5); k.tube([(.1, -.11, 1.9), (.1, -.11, 1.25)], .018, 'Straw', 5); k.lathe([(.12, 0), (.16, .26), (.14, .26), (.11, .03), (.001, .03)], (.1, -.11, .96), 'Wood', 16); [shingles(k, 2.7, s * 1.05, 2.15, 0, 2.95, 'RoofRed', .3, .24) for s in (-1, 1)]; k.tube([(1.25, 0, 1.9), (1.25, 0, 1.6), (1.45, 0, 1.6)], .025, 'Iron', 6)
@piece('work')
def farm_board(k):
    """the board of the farm: tasks and the season"""
    [k.beam((s * .85, 0, 0), (s * .85, 0, 2.2), .14, m='Bark') for s in (-1, 1)]; k.box((0, 0, 1.4), (1.7, .08, 1.1), 'Wood', g=.4); [shingles(k, 2.1, s * .32, 2.1, 0, 2.42, 'RoofRed', .2, .2) for s in (-1, 1)]; [k.box((x, -.06, z), (.36, .01, .44), 'Paper', (0, r, 0), g=g) for x, z, r, g in ((-.55, 1.55, 4, .9), (-.1, 1.5, -5, .6), (.45, 1.6, 3, .8), (-.4, 1.1, -3, .7), (.3, 1.08, 6, .95))]; [k.ball((x, -.075, z), .02, 'Ruby', 6) for x, z in ((-.55, 1.73), (-.1, 1.68), (.45, 1.78), (-.4, 1.28), (.3, 1.26))]; sheaf(k, (.95, -.15, 0), .8, 30)
@piece('work')
def farm_arch(k):
    """the way in: a wooden arch with wheat, a pumpkin and a sign"""
    for s in (-1, 1): k.beam((s * 2.4, 0, 0), (s * 2.4, 0, 3.6), .28, m='Bark'); [k.block((s * 2.4, 0, .2 + .3 * i), (.7 - .06 * i, .7 - .06 * i, .28), 'Stone') for i in range(2)]; k.beam((s * 2.4, 0, 2.6), (s * 1.3, 0, 3.7), .16, m='Bark'); sheaf(k, (s * 2.75, -.35, 0), 1.2, 50); lantern(k, (s * 1.9, -.12, 2.75))
    p = spline([(-2.7, 0, 3.6), (-1.4, 0, 4.1), (0, 0, 4.3), (1.4, 0, 4.1), (2.7, 0, 3.6)], 14); [k.beam(a, b, .26, m='Bark') for a, b in zip(p, p[1:])]; k.box((0, -.05, 3.55), (2.6, .1, .7), 'Wood', g=.8); [k.tube([(x, 0, 3.9), (x, 0, 4.2)], .02, 'Iron', 5) for x in (-1.1, 1.1)]; k.tube([(0, -.12, 3.28), (0, -.12, 3.82)], .016, 'Gold', 6); [k.ball((q * (.05 + .02 * i), -.12, 3.42 + .07 * i), (.035, .02, .05), 'Gold', 7) for i in range(6) for q in (-1, 1)]; [(k.lathe([(.12, 0), (.24, .1), (.24, .22), (.1, .32), (.001, .3)], (s * .85, -.14, 3.4), 'Orange', 20, wob=lambda a, z: 1 - .09 * np.abs(np.sin(a * 5))), k.tube([(s * .85, -.14, 3.7), (s * .88, -.14, 3.8)], .02, 'Bark', 5)) for s in (-1, 1)]
def farm_dome(k):
    """the moon house: a glass dome on carved stone, ribs of silver and gold, a crescent on top, an open door"""
    R = 4.4; seg = 16
    for r in range(3): n = 34; [k.block((cos(a) * R, sin(a) * R, .17 + .32 * r), (.78, .42, .3), 'Slate', (0, 0, math.degrees(a) + 90)) for a in (np.arange(n) + .5 * (r % 2)) * T / n if abs(((a - 1.5 * pi) + pi) % T - pi) > .30]
    prof = lambda t: (R * cos(t), 1.05 + 4.3 * sin(t)); ts = np.linspace(0, pi / 2 * .985, 8); door = lambda i: i == 11 or i == 12
    for i in range(seg):
        a0, a1 = i * T / seg, (i + 1) * T / seg; mid = (a0 + a1) / 2; isdoor = abs(((mid - 1.5 * pi) + pi) % T - pi) < .22
        k.tube([(prof(t)[0] * cos(a0), prof(t)[0] * sin(a0), prof(t)[1]) for t in ts], .055, 'Gold' if i % 2 else 'Steel', 8)
        for j in range(7):
            if (isdoor or abs(((mid - 1.5 * pi) + pi) % T - pi) < .42) and j < 3: continue
            P = np.stack([np.stack([A((prof(t)[0] * .995 * cos(a), prof(t)[0] * .995 * sin(a), prof(t)[1])) for t in ts[j:j + 2]]) for a in (a0, a1)]); k.net(P, 'GlassMoon', g=k.r.uniform(.2, .9), smooth=False)
    for t in ts[1:-1]:
        r, z = prof(t); pts = [(cos(a) * r, sin(a) * r, z) for a in np.linspace(1.5 * pi + .42, 1.5 * pi + T - .42, 60)] if z < 3.9 else [(cos(a) * r, sin(a) * r, z) for a in np.linspace(0, T, 60)]; k.tube(pts, .035, 'Steel', 6)
    [k.beam((s * 1.55, -4.35, 0), (s * 1.55, -4.35, 3.0), .26, m='Marble') for s in (-1, 1)]; k.wedge_ring((0, -4.35, 2.9), 1.4, 1.8, .3, 11, 'Marble', key=.12); a = np.linspace(.5, T - .5, 26); k.tube(np.stack([np.cos(a + pi / 2) * .5, 0 * a, 6.1 + np.sin(a + pi / 2) * .5], 1), .11 * np.sin(np.linspace(0, pi, 26)) + .012, 'Gold', 9); k.lathe([(.3, 0), (.12, .1), (.08, .4)], (0, 0, 5.3), 'Gold', 14); k.ball((0, 0, 6.12), .15, 'MoonGlow', 14); [k.lathe([(4.1, 0), (.001, .01)], (0, 0, .02), 'Slate', 40, g=.3)]
    for i, a in enumerate(np.linspace(1.5 * pi + .7, 1.5 * pi + T - .7, 9)): p = A((cos(a) * 3.75, sin(a) * 3.75, 0)); [k.gem(p + A((.12 * q, .1 * q, .28 + .1 * q)), .13, 'MoonGlow' if i % 2 else 'Sapphire', 6, tall=2.4 + q) for q in (-1, 0, 1)]
for _t in (False, True): piece('houses')(half(farm_dome, _t, lambda c: c[2] > 1.02 and math.hypot(c[0], c[1]) < 4.7))
@piece('work')
def farm_fence(k): [k.block((x, 0, .55), (.16, .16, 1.15), 'Bark', cell=.4) for x in (-2, 0, 2)] if False else [k.beam((x, 0, 0), (x, 0, 1.15), .14, m='Bark') for x in (-2, 0, 2)]; [k.beam((-2.1, -.02, z), (2.1, -.02 + .02 * i, z + .03 * (-1) ** i), .13, .06, 'Wood') for i, z in enumerate((.42, .9))]
def clods(k, n):
    """lumps of earth, small stones and old straw"""
    R = k.r; [k.ball((R.uniform(-1.85, 1.85), R.uniform(-1.35, 1.35), .10), R.uniform(.02, .075), 'Soil', 6, R.uniform(0, 1)) for _ in range(n)]; [k.ball((R.uniform(-1.85, 1.85), R.uniform(-1.35, 1.35), .11), R.uniform(.015, .045), 'Rock', 6, R.uniform(.2, .9)) for _ in range(26)]; [leaf(k, (R.uniform(-1.8, 1.8), R.uniform(-1.3, 1.3), .12), R.uniform(0, T), R.uniform(.12, .26), .012, .05, .1, 'Straw', n=3) for _ in range(34)]
@piece('work')
def farm_bed(k):
    """a bed of 4 x 3 m in a frame of logs"""
    [k.tube([(-2.05, y, .1), (2.05, y, .1)], .1, 'Bark', 9) for y in (-1.5, 1.5)]; [k.tube([(x, -1.6, .13), (x, 1.6, .13)], .1, 'Bark', 9) for x in (-2, 2)]; [k.beam((x, y, 0), (x, y, .42), .13, m='Wood') for x in (-2, 2) for y in (-1.5, 1.5)]; u = np.linspace(-1.95, 1.95, 110); v = np.linspace(-1.45, 1.45, 84); P = np.stack([np.stack([x + 0 * v, v, .08 + .035 * nz(np.stack([x * 2 + 0 * v, v * 2, 0 * v], -1), 3) + .03 * nz(np.stack([x * 7 + 0 * v, v * 7, 0 * v], -1), 2)], 1) for x in u]); k.net(P, 'Soil'); clods(k, 150)
@piece('work')
def farm_rows(k):
    """the same bed ploughed: five ridges"""
    u = np.linspace(-1.9, 1.9, 120); v = np.linspace(-1.4, 1.4, 110); P = np.stack([np.stack([x + 0 * v, v, .11 + .13 * np.cos(v / 2.8 * T * 5) + .04 * nz(np.stack([x * 5 + 0 * v, v * 5, 0 * v], -1), 3) + .02 * nz(np.stack([x * 13 + 0 * v, v * 13, 0 * v], -1), 2)], 1) for x in u]); k.net(P, 'Soil'); [k.ball((k.r.uniform(-1.8, 1.8), k.r.uniform(-1.3, 1.3), .14), k.r.uniform(.02, .06), 'Soil', 5, k.r.uniform(0, 1)) for _ in range(70)]
@piece('work')
def farm_weeds(k): [leaf(k, (x, y, .08), a, k.r.uniform(.12, .3), .03, .9, .9, ('Leaf', 'Straw', 'Green')[i % 3], n=4) for i in range(110) for x, y, a in [(k.r.uniform(-1.8, 1.8), k.r.uniform(-1.3, 1.3), k.r.uniform(0, T))]]

@piece('work')
def farm_compost(k):
    """three bays of dark soil with straw, a fork in it"""
    [k.beam((x, y, 0), (x, y, 1.0), .12, m='Bark') for x in (-1.5, -.5, .5, 1.5) for y in (-.55, .55)]; [k.beam((-1.55, .6, z), (1.55, .6, z), .16, .05, 'Wood') for z in (.2, .45, .7, .92)]; [k.beam((x, -.55, z), (x, .55, z), .16, .05, 'Wood') for x in (-1.5, -.5, .5, 1.5) for z in (.2, .45, .7)]
    for x, h, m in ((-1, .75, 'Soil'), (0, .6, 'Soil'), (1, .5, 'Straw')): hay(k, (x, 0, 0), .5, h, m, 60)
    k.tube([(-.2, -.3, .4), (-.5, -.6, 1.75)], .022, 'Wood', 7); [k.tube([(-.2 + q, -.3, .45), (-.12 + q, -.2, .12)], .01, 'Iron', 5) for q in (-.08, 0, .08)]
@piece('work')
def farm_hay(k): hay(k, (0, 0, 0), 1.5, 2.3, n=420); k.tube([(0, 0, 2.0), (0, 0, 2.75)], .05, 'Bark', 7); k.tube([(1.2, -.9, 0), (.9, -.5, 1.8)], .025, 'Wood', 7)
@piece('work')
def farm_scarecrow(k):
    k.beam((0, 0, 0), (0, 0, 1.9), .09, m='Bark'); k.beam((-.85, 0, 1.45), (.85, 0, 1.45), .07, m='Bark'); k.lathe([(.30, .75), (.33, 1.0), (.27, 1.35), (.16, 1.55), (.001, 1.56)], m='ClothA', n=18, wob=lambda a, z: 1 + .07 * np.sin(a * 5 + z * 6)); [k.tube([(s * .2, 0, 1.45), (s * .72, 0, 1.45)], [.13, .11], 'ClothA', 10) for s in (-1, 1)]; [k.tube([(s * .72, 0, 1.45), (s * .72 + s * .2 * cos(a), sin(a) * .1, 1.45 + .1 * sin(a * 3))], .008, 'Straw', 4) for s in (-1, 1) for a in np.linspace(-1, 1, 9)]
    k.lathe([(.14, 1.6), (.22, 1.72), (.22, 1.86), (.1, 1.97), (.001, 1.95)], m='Orange', n=30, wob=lambda a, z: 1 - .08 * np.abs(np.sin(a * 5))); [k.ball((q * .08, -.2, 1.82), (.035, .03, .035), 'EmberGlow', 7) for q in (-1, 1)]; tap(k, [(-.1, -.19, 1.73), (0, -.215, 1.70), (.1, -.19, 1.73)], 9, .014, .014, 'EmberGlow', 5); k.lathe([(.42, 1.93), (.40, 1.96), (.2, 1.97), (.17, 2.18), (.001, 2.2)], m='Straw', n=22); k.ring((0, 0, 2.0), .2, .02, 'ClothD', 20, 6)
# ---------------------------------------------------------------- pictures for the backpack: dishes, bottles, sacks
def _bowl(k, m, bits, dish='Clay'): k.lathe([(.12, 0), (.16, .02), (.30, .16), (.33, .24), (.30, .24), (.27, .17), (.001, .15)], m=dish, n=30, g=.6); k.lathe([(.285, 0), (.001, .012)], (0, 0, .205), m, 28, .7); [k.ball((cos(i * 2.4) * .2 * math.sqrt(i / len(bits)), sin(i * 2.4) * .2 * math.sqrt(i / len(bits)), .215), .042, b, 9, k.r.uniform(.3, 1)) for i, b in enumerate(bits)]
def _pie(k, m, top='Dough'): k.lathe([(.26, 0), (.33, .10), (.34, .12), (.31, .12), (.30, .09), (.001, .09)], m='Clay', n=34); k.lathe([(.31, 0), (.001, .02)], (0, 0, .10), m, 30); [k.box((q * .11, 0, .135), (.045, .58 * math.sqrt(1 - (q * .36) ** 2), .02), top, (0, 0, 30), g=.5 + .1 * q) for q in (-2, -1, 0, 1, 2)]; [k.box((0, q * .11, .15), (.58 * math.sqrt(1 - (q * .36) ** 2), .045, .02), top, (0, 0, 30), g=.6) for q in (-2, -1, 0, 1, 2)]; [k.ball((cos(a) * .32, sin(a) * .32, .13), (.04, .04, .025), top, 7) for a in np.arange(24) * T / 24]
def _flask(k, m, gold=False, tall=1.0): k.lathe([(.10, 0), (.19, .05), (.21, .16 * tall), (.16, .27 * tall), (.06, .34 * tall), (.055, .44 * tall), (.08, .45 * tall), (.08, .48 * tall), (.001, .48 * tall)], m=m, n=28, g=.7); k.lathe([(.05, .47 * tall), (.055, .55 * tall), (.001, .56 * tall)], m='Bark', n=14); k.ring((0, 0, .36 * tall), .062, .014, 'Gold' if gold else 'Straw', 20, 7); gold and [k.ring((0, 0, z * tall), r, .012, 'Gold', 28, 6) for z, r in ((.07, .20), (.24, .185))]
def _sackful(k, m): D.sack(k, (0, 0, 0), .24, .42); k.lathe([(.16, 0), (.001, .06)], (0, 0, .37), m, 18); k.ball((.26, -.18, .02), (.09, .09, .04), m, 10)
PICS = {
    'good_grain': lambda k: _sackful(k, 'Wheat'), 'good_flour': lambda k: _sackful(k, 'Linen'), 'good_meal': lambda k: _sackful(k, 'Petal'), 'good_oil': lambda k: _flask(k, 'Petal'),
    'dish_loaf': lambda k: (loaf(k, (0, 0, 0), .62, .17, 20), loaf(k, (.05, -.28, 0), .5, .14, -8)), 'dish_soup': lambda k: _bowl(k, 'Broth', ['Orange', 'Green', 'Orange', 'Pale', 'Orange', 'Green', 'Pale']), 'dish_berrypie': lambda k: _pie(k, 'Berry'), 'dish_cornbread': lambda k: (k.block((0, 0, .1), (.5, .36, .2), 'Petal'), [k.ball((q * .13, .05 * q, .2), (.03, .05, .02), 'EmberGlow', 7) for q in (-1, 0, 1)]), 'dish_pumpkinpie': lambda k: _pie(k, 'Orange'), 'dish_stew': lambda k: _bowl(k, 'Orange', ['Dough', 'Orange', 'Green', 'Dough', 'Pale', 'Orange'], 'Iron'), 'dish_dragon': lambda k: (_bowl(k, 'EmberGlow', ['Berry', 'Green', 'Berry', 'Pale', 'Berry'], 'Iron'), [flame(k, (q * .1, .02, .22), .14) for q in (-1, 0, 1)]), 'dish_wine': lambda k: _flask(k, 'Wine', False, 1.25),
    'dish_feast': lambda k: (k.lathe([(.46, 0), (.5, .03), (.001, .03)], m='Gold', n=34), loaf(k, (-.2, .1, .03), .36, .11, 30), k.lathe([(.001, .03), (.12, .05), (.12, .13), (.001, .2)], (.18, .14, 0), 'Orange', 24, wob=lambda a, z: 1 - .09 * np.abs(np.sin(a * 5))), [k.ball((.1 + .06 * cos(i * 2.4) * (1 - i / 16), -.22 + .06 * sin(i * 2.4), .06 + .008 * i), .034, 'Grape', 8) for i in range(14)], [k.ball((-.24 + .07 * i, -.2, .07), .05, 'Berry', 9) for i in range(3)]), 'dish_sorbet': lambda k: (_bowl(k, 'Ice', ['Berry'], 'Slate'), [k.ball((q * .09, .03 * q, .26 + .05 * (q == 0)), .1, 'Ice', 14) for q in (-1, 0, 1)], k.gem((0, 0, .44), .05, 'Frost', 6, tall=2)), 'dish_starwine': lambda k: _flask(k, 'StarGlow', True, 1.25),
    'med_yarrow': lambda k: _flask(k, 'Pale2'), 'med_cordial': lambda k: _flask(k, 'Berry'), 'med_moon': lambda k: _flask(k, 'Milk', True), 'med_frost': lambda k: (k.lathe([(.18, 0), (.2, .03), (.2, .16), (.22, .18), (.2, .2), (.001, .2)], m='Slate', n=26), k.lathe([(.17, 0), (.001, .05)], (0, 0, .2), 'Ice', 20)), 'oil_ember': lambda k: _flask(k, 'EmberGlow'), 'oil_moon': lambda k: _flask(k, 'MoonGlow'), 'med_ninth': lambda k: (_flask(k, 'StarGlow', True), [candle(k, (cos(a) * .3, sin(a) * .3, 0), .03, .12 + .05 * (i % 3)) for i, a in enumerate(np.arange(8) * T / 8)])}
SEEDCOL = dict(carrot='Orange', wheat='Wheat', cabbage='Green', corn='Petal', berry='Berry', herb='Pale', pepper='EmberGlow', pumpkin='Dough', sunflower='Bark', moonlily='Milk', grape='Grape', frostmelon='Frost', starfruit='StarGlow', candletree='Wax')
def _seedbag(m):
    def f(k): D.sack(k, (0, 0, 0), .22, .4, m='Linen'); k.lathe([(.14, 0), (.001, .05)], (0, 0, .35), m, 16); [k.ball((.25 + k.r.uniform(-.12, .10), -.2 + k.r.uniform(-.1, .12), .025), (.035, .025, .022), m, 8, k.r.uniform(.3, 1), rot=(0, 0, k.r.uniform(0, 180))) for _ in range(11)]; k.box((0, -.235, .2), (.16, .01, .13), 'Paper', (-6, 0, 0)); k.ball((0, -.245, .2), (.04, .01, .04), m, 8)
    return f
def icons(out):
    """every picture for the backpack: 128 x 128 with an empty background"""
    import bpy; from fortress import Pile, bake_out, stage, camera, close_up; todo = {('farm_seed_' + s): _seedbag(m) for s, m in SEEDCOL.items()}; todo.update({('farm_crop_' + s): MAKE['crop_' + s] for s in SEEDCOL}); todo.update({('farm_' + n): f for n, f in PICS.items()}); os.makedirs(out, exist_ok=True); asked = [a for a in F.ARGS if not a.startswith('--')]
    for n, f in todo.items():
        if asked and n not in asked: continue
        bpy.ops.wm.read_factory_settings(use_empty=True); k = F.Pile(7); f(k); o = F.bake_out(n, k, os.path.join(F.GAME, 'Temp', 'farm', 'icons'), True); bb = np.array([q[:] for q in o.bound_box]); size = np.linalg.norm(bb.max(0) - bb.min(0)); F.stage(size); F.camera((bb.max(0) + bb.min(0)) / 2, size * 1.62, 28, -28, 34); bpy.data.objects.remove(bpy.data.objects['Plane']); sc = bpy.context.scene; sc.render.film_transparent = True; F.snap(os.path.join(F.GAME, 'Temp', 'farm', 'x.jpg'), 128, 128, 2); sc.cycles.samples = 48; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = os.path.join(out, n + '.png'); bpy.ops.render.render(write_still=True); print('ICON', n, flush=True)
# ---------------------------------------------------------------- the crops: one plant each, grown up
def stems(k, n, r, f):
    for i in range(n): a = i * 2.4; q = r * math.sqrt((i + .3) / n); f(i, A((cos(a) * q, sin(a) * q, 0)), a)
@piece('crops')
def crop_sprout(k): [leaf(k, (0, 0, .02), a, .16, .05, .7, .8, 'Pale', n=4) for a in (0, 2.1, 4.2)]; k.tube([(0, 0, 0), (0, 0, .07)], .008, 'Green', 5)
@piece('crops')
def crop_wheat(k):
    def f(i, p, a): h = k.r.uniform(.75, .98); e = p + A((cos(a) * .07, sin(a) * .07, h)); k.tube([p, p + (0, 0, h * .5), e], .006, 'Straw', 3, .5, caps=False); d = A((cos(a) * .05, sin(a) * .05, .13)); k.ball(e + d * .5, (.02, .02, .075), 'Wheat', 6, k.r.uniform(.4, 1)); [k.tube([e + d * q, e + d * q + A((cos(a + o) * .05, sin(a + o) * .05, .12))], .002, 'Wheat', 3, .9, caps=False) for q in (.3, .9) for o in (0, 2, 4)]; i % 3 == 0 and leaf(k, p + (0, 0, h * .3), a, .3, .022, .8, 1.3, 'Straw', n=5)
    stems(k, 16, .16, f)
@piece('crops')
def crop_corn(k):
    k.tube([(0, 0, 0), (.02, 0, 1.0), (0, 0, 1.95)], [.028, .022, .01], 'Green', 8); [leaf(k, (0, 0, .25 + .2 * i), i * 2.6, .75, .075, .9, 1.35, 'Green', n=8) for i in range(8)]
    for a, z in ((.6, .85), (3.4, 1.15)): d = A((cos(a) * .35, sin(a) * .35, 1)); c = A((cos(a) * .05, sin(a) * .05, z)); k.tube([c, c + d * .13, c + d * .27], [.035, .045, .016], 'Petal', 10); [k.ball(c + d * (.05 + .03 * j) + A((cos(q) * .043, sin(q) * .043, 0)), .013, 'Petal', 5, k.r.uniform(.4, 1)) for j in range(6) for q in np.arange(6) * T / 6 + j]; [leaf(k, c, a + o, .26, .05, 1.2, .5, 'Pale', n=5) for o in (-1.1, 0, 1.1)]
    [k.tube([(0, 0, 1.92), (cos(a) * .12, sin(a) * .12, 2.2)], .005, 'Wheat', 4) for a in np.arange(7) * T / 7]
@piece('crops')
def crop_carrot(k): k.lathe([(.035, .0), (.05, .03), (.04, .07), (.001, .075)], m='Orange', n=14); [(k.tube([(0, 0, .06), (cos(a) * .05, sin(a) * .05, .2), (cos(a) * .13, sin(a) * .13, .34)], .005, 'Green', 4), [leaf(k, (cos(a) * (.05 + .02 * j), sin(a) * (.05 + .02 * j), .17 + .04 * j), a + o, .10, .025, .6, .7, 'Green', n=4) for j in range(4) for o in (-1, 1)]) for a in np.arange(9) * 2.4]
@piece('crops')
def crop_cabbage(k): k.ball((0, 0, .17), (.15, .15, .14), 'Pale', 16); [leaf(k, (cos(a) * .05, sin(a) * .05, .05), a, .32 - .06 * (i // 6), .19, .55 + .35 * (i // 6), .9, 'Green' if i < 7 else 'Pale', n=7) for i, a in enumerate(np.arange(16) * 2.4)]
@piece('crops')
def crop_pumpkin(k):
    k.lathe([(.05, .02), (.2, .03), (.29, .14), (.27, .27), (.12, .36), (.001, .33)], (.12, 0, 0), 'Orange', 60, wob=lambda a, z: 1 - .10 * np.abs(np.sin(a * 5)) ** .6); k.tube([(.12, 0, .33), (.14, 0, .42), (.2, .03, .46)], [.035, .022, .025], 'Bark', 7); k.tube(spline([(.2, .03, .46), (0, .25, .12), (-.3, .15, .1), (-.4, -.2, .06)], 14), .012, 'Green', 5); [(k.tube([p, p + A((0, 0, .2))], .008, 'Green', 4), leaf(k, p + A((0, 0, .2)), a, .32, .2, .2, .7, 'Green', n=6)) for p, a in ((A((0, .25, .1)), 1.0), (A((-.3, .15, .08)), 2.6), (A((-.4, -.2, .05)), 4.0), (A((-.1, -.25, .05)), 5.0))]
@piece('crops')
def crop_berry(k):
    [(k.tube([(0, 0, .02), (cos(a) * .12, sin(a) * .12, .16)], .006, 'Green', 4), [leaf(k, (cos(a) * .12, sin(a) * .12, .16), a + o, .13, .075, .4, .7, 'Green', n=5) for o in (-.9, 0, .9)]) for a in np.arange(9) * 2.4]
    for i, a in enumerate(np.arange(7) * T / 7 + .3): c = A((cos(a) * .21, sin(a) * .21, .07)); k.lathe([(.001, -.045), (.022, -.02), (.034, .01), (.025, .035), (.001, .04)], c, 'Berry', 10); [leaf(k, c + (0, 0, .04), a + o, .035, .014, .2, .6, 'Green', n=3) for o in (0, 2, 4)]
@piece('crops')
def crop_herb(k): [(k.tube([(0, 0, 0), (cos(a) * .06, sin(a) * .06, .25), (cos(a) * .12, sin(a) * .12, .5)], .006, 'Green', 4), [leaf(k, (cos(a) * (.02 + .02 * j), sin(a) * (.02 + .02 * j), .08 + .075 * j), a + o, .12, .05, .7, .8, 'Pale', n=4) for j in range(6) for o in (-1.3, 1.3)], D.bloom(k, (cos(a) * .12, sin(a) * .12, .5), .035, 'Linen')) for a in np.arange(6) * 2.4]
@piece('crops')
def crop_sunflower(k):
    k.tube([(0, 0, 0), (.03, 0, .8), (0, -.02, 1.55), (0, -.1, 1.68)], [.025, .02, .016, .016], 'Green', 8); [leaf(k, (.02, 0, .3 + .2 * i), i * 2.4, .36, .17, .5, 1.0, 'Green', n=6) for i in range(6)]
    with k.at((0, -.12, 1.7), (68, 0, 0)): k.lathe([(.16, 0), (.17, .02), (.1, .045), (.001, .04)], m='Bark', n=24); [k.ball((cos(i * 2.4) * .15 * math.sqrt(i / 60), sin(i * 2.4) * .15 * math.sqrt(i / 60), .045), .011, 'Wheat', 4, k.r.uniform(0, .8)) for i in range(60)]; [leaf(k, (cos(a) * .14, sin(a) * .14, .01 * (i % 2)), a, .2, .055, .12, .3, 'Petal', n=5) for i, a in enumerate(np.arange(30) * T / 30)]
@piece('crops')
def crop_grape(k):
    [k.beam((x, 0, 0), (x, 0, 1.6), .07, m='Bark') for x in (-.6, .6)]; [k.tube([(-.7, 0, z), (.7, 0, z)], .012, 'Straw', 5) for z in (.8, 1.45)]; k.tube(spline([(0, 0, 0), (.06, .03, .5), (-.04, 0, 1.0), (.0, 0, 1.45)], 12), .035, 'Bark', 7); [k.tube(spline([(0, 0, z), (s * .3, .04, z + .1), (s * .65, 0, z)], 9), .015, 'Bark', 5) for z in (.78, 1.42) for s in (-1, 1)]; [leaf(k, (k.r.uniform(-.65, .65), k.r.uniform(-.06, .06), z + k.r.uniform(-.05, .16)), k.r.uniform(0, T), .2, .16, .5, .8, 'Green', n=5) for z in (.8, 1.45) for _ in range(17)]
    for x, z in ((-.45, .75), (.4, .72), (-.2, 1.38), (.25, 1.36), (.55, 1.4)): [k.ball((x + cos(i * 2.4) * .06 * (1 - i / 26), -.06 + sin(i * 2.4) * .06 * (1 - i / 26), z - .012 * i), .026, 'Grape', 7, k.r.uniform(.2, 1)) for i in range(24)]
@piece('crops')
def crop_pepper(k): k.tube([(0, 0, 0), (.01, 0, .3), (0, 0, .5)], .015, 'Green', 6); [leaf(k, (0, 0, .15 + .045 * i), i * 2.4, .24, .08, .7, 1.0, 'Green', n=5) for i in range(9)]; [tap(k, [(cos(a) * .1, sin(a) * .1, z), (cos(a) * .19, sin(a) * .19, z + .01), (cos(a) * .23, sin(a) * .23, z - .08), (cos(a) * .21, sin(a) * .21, z - .16)], 8, .034, .004, 'EmberGlow', 8) for a, z in ((.4, .36), (1.7, .44), (2.9, .34), (4.1, .42), (5.3, .37))]
@piece('crops')
def crop_moonlily(k):
    [leaf(k, (0, 0, .02), a, .5, .05, 1.0, 1.1, 'Pale', n=7) for a in np.arange(8) * 2.4]
    for a, h in ((.2, .72), (2.3, .6), (4.3, .66)): p = A((cos(a) * .14, sin(a) * .14, h)); k.tube([(0, 0, 0), p * (.5, .5, .6), p], .01, 'Pale', 5); [leaf(k, p, a + o, .2, .07, .75, .9, 'Linen', n=6) for o in np.arange(6) * T / 6]; k.ball(p + (0, 0, .05), (.03, .03, .05), 'MoonGlow', 9)
@piece('crops')
def crop_frostmelon(k): k.lathe([(.05, .01), (.2, .04), (.26, .17), (.2, .3), (.05, .36), (.001, .35)], (.1, 0, 0), 'Frost', 32, wob=lambda a, z: 1 - .04 * np.abs(np.sin(a * 6))); [k.gem((.1 + cos(a) * .2, sin(a) * .2, .32), .04, 'Frost', 6, tall=2.6) for a in np.arange(6) * T / 6]; k.tube(spline([(.1, 0, .36), (-.1, .2, .2), (-.35, 0, .06)], 10), .012, 'Green', 5); [leaf(k, p, a, .28, .17, .5, .8, 'Pale', n=6) for p, a in (((-.1, .2, .2), 1.5), ((-.35, 0, .06), 3.1), ((-.2, -.15, .04), 4.4))]
@piece('crops')
def crop_starfruit(k):
    tap(k, [(0, 0, 0), (.05, 0, .5), (-.03, .02, 1.0), (0, 0, 1.4)], 10, .05, .02, 'Bark', 8); [leaf(k, (cos(i * 2.4) * .3 * (i % 5) / 5, sin(i * 2.4) * .3 * (i % 5) / 5, 1.0 + .028 * i), i * 2.4, .3, .1, .6, .9, 'Leaf', n=5) for i in range(28)]
    for a, z, r in ((.3, 1.05, .34), (1.8, 1.25, .36), (3.0, .98, .36), (4.4, 1.3, .34), (5.5, 1.1, .38)): 
        c = A((cos(a) * r, sin(a) * r, z)); k.tube([(0, 0, z + .15), c + (0, 0, .12)], .008, 'Bark', 4); q = np.arange(10) * T / 10; R = np.where(np.arange(10) % 2 == 0, .1, .045); V = [(c + A((cos(t) * u, 0, sin(t) * u))) for t, u in zip(q, R)] + [c + (0, -.05, 0), c + (0, .05, 0)]; k.add(A(V), [(i, (i + 1) % 10, 10) for i in range(10)] + [((i + 1) % 10, i, 11) for i in range(10)], 'StarGlow', .8, 0, False)
@piece('crops')
def crop_candletree(k):
    """legendary: a small white tree that carries burning candles"""
    tap(k, [(0, 0, 0), (.08, .02, .5), (-.05, 0, 1.0), (0, 0, 1.5)], 12, .09, .035, 'Bone', 10); [tap(k, [(0, 0, .05), (cos(a) * .2, sin(a) * .2, .03), (cos(a) * .4, sin(a) * .4, .0)], 7, .05, .008, 'Bone', 6) for a in np.arange(5) * T / 5]
    for i in range(9): a = i * 2.4; z = .75 + .09 * i; r = .55 - .03 * i; e = A((cos(a) * r, sin(a) * r, z + .32)); tap(k, [(0, 0, z), (cos(a) * r * .6, sin(a) * r * .6, z + .1), e], 8, .03, .012, 'Bone', 6); k.lathe([(.028, 0), (.03, .1), (.024, .11), (.001, .1)], e, 'Wax', 9); k.ball(e + (0, 0, .16), (.016, .016, .045), 'StarGlow', 7); [leaf(k, e - (0, 0, .03), a + o, .13, .05, .3, .9, 'Petal', n=4) for o in (-1.2, 0, 1.2)]
if __name__ == '__main__': icons(os.path.join(F.GAME, 'Assets', 'Game', 'Resources', 'UI', 'Items')) if '--icons' in F.ARGS else F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Farm'), os.path.join(F.GAME, 'Temp', 'farm'), dict(houses=(48, 3), parts=(14, 1), work=(44, 1.2), crops=(12, .5)))
