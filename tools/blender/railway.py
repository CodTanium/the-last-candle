"""The night line and the caravan of Candlepeak (Blender 5.3, no window): engine, cars, track, viaduct, tunnel, station; tents, stalls and wagons of the travelling bazaar.
Uses the kit of fortress.py and the gothic words of castle.py. Things that roll: forward = +X, top of the rail = z 0, the side for the camera = -Y. Wheels and rods are own pieces, the game turns them.
  blender -b -P tools/blender/railway.py -- [names | group names] [--draft] [--pic]
Out: src/game/Assets/Game/Models/Railway/<name>.fbx, pictures in src/game/Temp/railway. All shapes are made here by code: own work, free to share."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import castle as C, fortress as F, bpy
from castle import L, S, lancet, gap, gaps, moulding, finial, pinnacle, slates, gable_roof, cresting, wall_blocks, shieldarms, shaft, rose
from fortress import A, T, pi, cos, sin, rad, nz, ss, spline, look, eul, unit, corbels, merlons, rope, GAME
F.LOOK.update(Enamel=((.03, .07, .20), (.06, .13, .32), None, 1, .82, 0), EnamelRed=((.30, .02, .03), (.46, .05, .05), None, 1, .8, 0), Coal=((.015, .015, .02), (.05, .05, .06), None, 1, .35, 0), Teal=((.03, .34, .36), (.08, .52, .5), None, 1, .06, 0), Saffron=((.80, .42, .06), (.98, .62, .16), None, 1, .06, 0), Plum=((.24, .05, .26), (.40, .10, .40), None, 1, .06, 0))
F.SOFT.update(Teal=.4, Saffron=.4, Plum=.4)
MAKE = {}; GROUPS = {}
def piece(group, tris=60000):
    def d(f):
        def g(k): k.limit = tris; k.reach = 2.2; f(k)
        MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
Y = eul((90, 0, 0)); ALONG = (0, 90, 0)     # a lathe or ring whose axis is the y axis / the x axis
Z = lambda k, z0=0, z1=.12, rx=0, ry=0, r=1, **kw: None
def drum(k, x0, x1, r, z, m, n=40, y=0, g=None, dome=0.0):
    """a cylinder lying along x"""
    p = [(.001, x0), (r - .03, x0), (r, x0 + .03), (r, x1 - .03), (r - .03, x1), (.001, x1 + dome)] if not dome else [(.001, x0), (r - .03, x0), (r, x0 + .03), (r, x1)] + [(r * cos(a), x1 + dome * sin(a)) for a in np.linspace(.2, pi / 2, 7)]
    k.lathe(p, (0, y, z), m, n, g, rot=ALONG)
def band(k, x, r, z, w=.05, m='Gold', y=0, n=44): k.lathe([(r - .01, x - w / 2), (r + .022, x - w / 2 + .01), (r + .022, x + w / 2 - .01), (r - .01, x + w / 2)], (0, y, z), m, n, .7, rot=ALONG)
def bar(k, a, b, r, m='Gold', n=8): k.tube([a, b], r, m, n, .7)
def panel(k, x0, x1, z0, z1, y, m='Gold', r=.018):
    """a thin gold line round a field"""
    e = .07; p = [(x0 + e, y, z0), (x1 - e, y, z0), (x1, y, z0 + e), (x1, y, z1 - e), (x1 - e, y, z1), (x0 + e, y, z1), (x0, y, z1 - e), (x0, y, z0 + e)]; k.tube(p, r, m, 5, .8, closed=True)
def text(k, s, at, size, m='Gold', deep=.03):
    """letters, middle at 'at', read from -Y"""
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = size; c.extrude = deep; c.bevel_depth = size * .02; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(o); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    v = np.array([q.co[:] for q in me.vertices]); f = [tuple(q.vertices) for q in me.polygons]; k.add(np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1) + A(*at), f, m, .8, smooth=False); bpy.data.objects.remove(o)
def lantern(k, at, s=1.0, glass='GlassGold', hang=False):
    with k.at(at, size=s):
        k.lathe([(.12, 0), (.15, .02), (.12, .06), (.1, .07)], m='Iron', n=6, g=.6, smooth=False); k.lathe([(.09, .07), (.125, .3), (.0, .31)], m=glass, n=6, g=.8, smooth=False); [k.tube([(cos(a) * .1, sin(a) * .1, .06), (cos(a) * .135, sin(a) * .135, .31)], .012, 'Iron', 5, .6) for a in np.arange(6) * T / 6]
        k.lathe([(.19, .3), (.17, .33), (.07, .43), (.05, .47), (.02, .52), (.001, .54)], m='Iron', n=6, g=.7, smooth=False); k.ring((0, 0, .57), .035, .01, 'Iron', 12, 5, .7, Y)
def rug(k, at, w, h, seed, ms, rot=(0, 0, 0), sag=None, nx=22):
    """a woven rug lying flat (or turned): stripes, diamonds, fringe; every knot its own colour"""
    nz_ = max(8, int(h / w * nx)); r = np.random.RandomState(seed); a, b, c, d = [ms[i % len(ms)] for i in r.permutation(max(4, len(ms)))[:4]]; q1, q2 = r.randint(5, 9), r.randint(2, 4); f = sag or (lambda x, y: 0)
    with k.at(at, rot):
        cells = {}
        for i in range(nx):
            for j in range(nz_):
                u, v = min(i, nx - 1 - i), min(j, nz_ - 1 - j); e = min(u, v); x, y = abs(i - (nx - 1) / 2), j % (2 * q1) - q1; m = a if e < 1 else (b if (i + j) % 2 else c) if e < 2 else a if e < 3 else d if abs(int(x + abs(y))) % q1 < q2 - 1 else c if int(x + abs(y)) % q1 == q2 else b; cells.setdefault(m, []).append((i, j))
        for m, cs in cells.items():
            vs = []; fs = []
            for i, j in cs:
                x0, x1, y0, y1 = [(-.5 + i / nx) * w, (-.5 + (i + 1) / nx) * w, (-.5 + j / nz_) * h, (-.5 + (j + 1) / nz_) * h]; n = len(vs); vs += [(x, y, f(x, y)) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]; fs.append((n, n + 1, n + 2, n + 3))
            k.add(vs, fs, m, np.repeat(r.uniform(.2, .8, len(cs)), 4), smooth=False)
        [k.tube([(x, q * h / 2, f(x, q * h / 2)), (x + r.uniform(-.02, .02), q * (h / 2 + .09), f(x, q * h / 2) - .01)], .007, 'Linen', 3, .7) for q in (-1, 1) for x in np.linspace(-w / 2 + .02, w / 2 - .02, int(w / .05))]
def crate(k, at, s=(.8, .7, .6), rot=0, m='Wood'):
    x, y, z = [q / 2 for q in s]
    with k.at(at, (0, 0, rot)):
        n = max(2, int(s[2] / .16)); [k.box((0, q * y, (i + .5) * s[2] / n), (s[0], .03, s[2] / n - .012), m) for i in range(n) for q in (-1, 1)]; [k.box((q * x, 0, (i + .5) * s[2] / n), (.03, s[1], s[2] / n - .012), m) for i in range(n) for q in (-1, 1)]; k.box((0, 0, s[2] - .02), (s[0], s[1], .04), m)
        [k.box((a * x, b * (y + .015), z), (.09, .05, s[2] + .02), m, g=.2) for a in (-1, 1) for b in (-1, 1)]; [k.box((0, b * (y + .02), h), (s[0], .03, .07), 'Iron', g=.4) for b in (-1, 1) for h in (.08, s[2] - .08)]
def barrel(k, at, r=.32, h=.85, rot=(0, 0, 0)):
    with k.at(at, rot): p = [(r * (.82 + .18 * sin(pi * t)), h * t) for t in np.linspace(0, 1, 8)]; k.lathe([(.01, 0)] + p + [(r * .74, h - .02), (.01, h - .03)], m='Wood', n=18, g=lambda v: .3 + .5 * ((np.arctan2(v[:, 1], v[:, 0]) * 9 / pi) % 1)); [k.ring((0, 0, h * t), r * (.825 + .18 * sin(pi * t)), .016, 'Iron', 20, 5, .5) for t in (.08, .3, .7, .92)]
def sack(k, at, s=1.0, m='Linen', full=None):
    with k.at(at, size=s): k.lathe([(.01, 0), (.26, .01), (.33, .12), (.33, .3), (.26, .46), (.21, .5), (.25, .55), (.22, .56), (.18, .5)], m=m, n=20, g=.5, wob=lambda a, z: F.sack_round(a, z, at[0] * 9)); k.lathe([(.22, .5), (.12, .58), (.01, .62)], m=full or m, n=14, g=.7)
def trunk(k, at, s=(.9, .5, .42), rot=0, m='Leather'):
    with k.at(at, (0, 0, rot)): k.block((0, 0, s[2] / 2), s, m, bev=.04, chip=0, cell=.15); [k.box((q * s[0] * .3, 0, s[2] / 2), (.05, s[1] + .03, s[2] + .03), 'Wood', g=.2) for q in (-1, 1)]; k.box((0, -s[1] / 2 - .015, s[2] * .62), (.1, .03, .1), 'Gold'); [k.ball((a * s[0] / 2, b * s[1] / 2, c), .045, 'Gold', 8, .7) for a in (-1, 1) for b in (-1, 1) for c in (.03, s[2] - .03)]

# ------------------------------------------------------------------ the engine
@piece('train', 90000)
def rw_loco(k):
    """The Eventide: a night-blue engine with gold bands, a crown on the chimney and a great lamp. Its wheels are rw_wheel_d / rw_wheel_s, its rods rw_rod / rw_main"""
    z = 2.2; R = .86
    for y in (-.62, .62): k.box((-.1, y, .86), (8.6, .09, .5), 'EnamelRed', g=.3); panel(k, -4.2, 4.1, .7, 1.02, y + (-.055 if y < 0 else .055))
    drum(k, -1.6, 3.0, R, z, 'Enamel', 48, g=.55); drum(k, 2.95, 4.15, R + .05, z, 'Iron', 48, g=.35); [band(k, x, R, z) for x in (-1.45, -.45, .55, 1.65, 2.75)]; band(k, 3.0, R + .05, z, .09); band(k, 4.08, R + .05, z, .09)
    k.lathe([(.82, 4.15), (.83, 4.2), (.7, 4.29), (.4, 4.37), (.001, 4.4)], (0, 0, z), 'Iron', 40, .45, rot=ALONG); k.rivets([(4.17, cos(a) * .86, z + sin(a) * .86) for a in np.arange(26) * T / 26], .022, 'Gold', (1, 0, 0)); [k.box((4.3, .3, z + h), (.05, .95, .09), 'Gold') for h in (-.32, .32)]
    k.ring((4.5, 0, z), .19, .022, 'Gold', 24, 7, .8, look((1, 0, 0))); [bar(k, (4.5, 0, z), (4.5, cos(a) * .19, z + sin(a) * .19), .014) for a in np.arange(6) * T / 6]
    # chimney with a crown, domes, whistle
    k.lathe([(.5, z + .74), (.42, z + .84), (.3, z + .95), (.27, z + 1.2), (.3, z + 1.62), (.42, z + 1.86), (.44, z + 1.93), (.3, z + 1.94), (.24, z + 1.5)], (3.52, 0, 0), 'Iron', 32, .5); k.ring((3.52, 0, z + 1.9), .43, .035, 'Gold', 36, 8, .8); k.ring((3.52, 0, z + .97), .31, .03, 'Gold', 32, 7, .7)
    for a in np.arange(9) * T / 9: k.tube(spline([(3.52 + cos(a) * .43, sin(a) * .43, z + 1.9), (3.52 + cos(a) * .5, sin(a) * .5, z + 2.06), (3.52 + cos(a) * .44, sin(a) * .44, z + 2.24)], 6), [.05, .055, .045, .03, .015, .002], 'Gold', 6, .8)
    k.lathe([(.5, z + .7), (.44, z + .82), (.4, z + .9), (.4, z + 1.22), (.36, z + 1.36), (.22, z + 1.46), (.08, z + 1.5), (.06, z + 1.58), (.001, z + 1.6)], (1.1, 0, 0), 'Gold', 36, .75); k.lathe([(.46, z + .72), (.4, z + .84), (.36, z + 1.02), (.3, z + 1.18), (.12, z + 1.28), (.001, z + 1.29)], (2.2, 0, 0), 'Enamel', 32, .5); k.ring((2.2, 0, z + .86), .4, .024, 'Gold', 32, 6)
    k.lathe([(.2, z + .8), (.16, z + .9), (.14, z + 1.08), (.18, z + 1.12), (.001, z + 1.14)], (0, 0, 0), 'Gold', 20); [k.lathe([(.05, z + 1.1), (.05, z + 1.34), (.075, z + 1.36), (.07, z + 1.5), (.001, z + 1.54)], (0, y, 0), 'Gold', 12, .9) for y in (-.09, .09)]
    # the great lamp on the smokebox and two small ones on the beam
    k.block((4.2, 0, z + .98), (.5, .5, .08), 'Iron', bev=.02, chip=0); k.block((4.2, 0, z + 1.28), (.46, .52, .54), 'Enamel', bev=.03, chip=0); k.lathe([(.27, 4.42), (.29, 4.5), (.24, 4.52)], (0, 0, z + 1.28), 'Gold', 28, .8, rot=ALONG); k.lathe([(.25, 4.47), (.18, 4.53), (.001, 4.56)], (0, 0, z + 1.28), 'GlassGold', 24, 1, rot=ALONG); finial(k, (4.2, 0, z + 1.55), .26); [lantern(k, (4.55, y, 1.32), 1.15) for y in (-.95, .95)]
    # firebox and cab
    k.block((-2.25, 0, 2.05), (1.5, 2.02, 2.3), 'Enamel', bev=.16, chip=0, rough=0, wear=0, cell=.2); [band(k, x, 0, 0, .01) for x in ()]; [panel(k, -2.85, -1.65, 1.5, 2.95, q * 1.03) for q in (-1, 1)]; k.rivets([(x, -1.02, zz) for x in (-2.75, -2.45, -2.1, -1.75) for zz in (1.7, 2.1, 2.5)], .026, 'Gold')
    for q in (-1, 1):
        ho = gap(-3.75, .42, 2.45, 2.95, .62, .0); y = q * 1.32
        for i in range(15):
            z0 = 1.3 + i * .17; h = ho(z0 + .085); s = [(-4.5, -3.0)] if not h else [(-4.5, h[0][0]), (h[0][1], -3.0)]; [k.box(((a + b) / 2, y, z0 + .085), (b - a, .07, .172), 'Enamel', g=.55) for a, b in s]
        moulding(k, (-3.75, y - q * .02 + q * .05, 2.95), .42, .62, .035, 'Gold', 12, .5); bar(k, (-4.2, y + q * .05, 2.43), (-3.3, y + q * .05, 2.43), .04); panel(k, -4.42, -3.08, 1.42, 2.3, y + q * .045); [bar(k, (x, y + q * .09, 1.2), (x, y + q * .09, 2.5), .022) for x in (-4.6,)]; [k.box((-4.75, q * 1.15, h), (.4, .5, .05), 'Iron') for h in (.55, .95)]
    text(k, 'EVENTIDE', (-3.75, -1.38, 1.86), .27)
    k.box((-3.0, 0, 2.6), (.06, 2.6, 2.6), 'Enamel', g=.4); k.box((-3.04, 0, 1.75), (.05, .5, .5), 'Fire', g=.4); [k.ring((-2.965, q * .75, 3.3), .2, .03, 'Gold', 24, 6, .8, look((1, 0, 0))) for q in (-1, 1)]; [k.lathe([(.19, 0), (.001, .02)], (-2.97, q * .75, 3.3), 'GlassGold', 20, .9, rot=ALONG) for q in (-1, 1)]
    u = np.linspace(-1, 1, 15); P = lambda dz, w: np.stack([np.stack([np.full(15, x), u * w, 3.86 + .34 * np.sqrt(np.clip(1 - (u * .93) ** 2, 0, 1)) + dz], 1) for x in np.linspace(-5.0, -2.8, 6)]); k.net(P(0, 1.5), 'RoofBlue', g=.4, flip=True); k.net(P(-.06, 1.48), 'Iron', g=.2); [k.tube(P(.0, 1.5)[i], .04, 'Gold', 6, .7) for i in (0, -1)]; [bar(k, (-5.0, q * 1.5, 3.99), (-2.8, q * 1.5, 3.99), .035) for q in (-1, 1)]; [finial(k, (x, 0, 4.2), .2) for x in (-4.95, -3.9, -2.85)]
    # running plates, wheel covers, cylinders, pipes
    for q in (-1, 1):
        k.box((.7, q * 1.12, 1.62), (7.1, .5, .06), 'Iron', g=.5); k.box((.7, q * 1.38, 1.6), (7.1, .035, .14), 'EnamelRed', g=.6); bar(k, (-2.8, q * 1.4, 1.68), (4.2, q * 1.4, 1.68), .02)
        for x in (1.6, 0, -1.6): k.lathe([(.80, -.16), (.86, -.16), (.86, .16), (.80, .16)], (x, q * 1.02, .75), 'Enamel', 24, .5, a0=0, a1=pi, rot=(90, 0, 0)); a = np.linspace(0, pi, 20); k.tube(np.stack([x + np.cos(a) * .86, a * 0 + q * 1.19, .75 + np.sin(a) * .86], 1), .025, 'Gold', 6)
        drum(k, 2.35, 3.45, .36, .85, 'EnamelRed', 28, q * 1.2, .5); [band(k, x, .36, .85, .07, y=q * 1.2, n=28) for x in (2.4, 2.9, 3.4)]; k.lathe([(.3, 3.45), (.2, 3.5), (.07, 3.52), (.06, 3.62), (.001, 3.63)], (0, q * 1.2, .85), 'Gold', 20, rot=ALONG); drum(k, 2.5, 3.3, .2, 1.32, 'Iron', 20, q * 1.2); [k.box((1.95, q * 1.2, .85 + h), (1.0, .07, .05), 'Steel') for h in (-.17, .17)]
        k.tube(spline([(2.9, q * 1.1, 1.5), (3.1, q * 1.05, 2.0), (3.35, q * .9, 2.5)], 12), .11, 'Iron', 12, .5); k.tube(spline([(-1.5, q * .95, 2.3), (.0, q * .97, 2.24), (2.6, q * .97, 2.3), (3.0, q * .98, 2.5)], 16), .03, 'Copper', 7); bar(k, (-1.5, q * .92, 2.72), (4.0, q * .97, 2.72), .024); [k.ball((x, q * .93, 2.72), .045, 'Gold', 8) for x in np.linspace(-1.4, 3.9, 7)]
        k.tube(spline([(.3, q * .3, 3.0), (.35, q * .8, 2.7), (.35, q * .98, 2.1), (.35, q * 1.0, 1.66)], 14), .045, 'Copper', 8); drum(k, -.9, -.1, .19, 1.92, 'Copper', 18, q * 1.12, .6); [band(k, x, .19, 1.92, .04, y=q * 1.12, n=20) for x in (-.8, -.2)]
    # the front: beam, buffers, plough of bars
    k.block((4.4, 0, 1.12), (.16, 2.6, .5), 'EnamelRed', bev=.02, chip=0); panel_y = [(4.49, -1.2, .95), (4.49, 1.2, .95), (4.49, 1.2, 1.3), (4.49, -1.2, 1.3)]; k.tube(panel_y, .018, 'Gold', 5, .8, closed=True)
    for q in (-1, 1): k.lathe([(.12, 4.48), (.12, 4.6), (.08, 4.62), (.08, 4.8), (.22, 4.82), (.24, 4.86), (.1, 4.9), (.001, 4.91)], (0, q * .8, 1.12), 'Steel', 22, .6, rot=ALONG)
    for i in range(13): y = -1.15 + i * 2.3 / 12; bar(k, (4.45, y * .72, .9), (5.05 - abs(y) * .5, y, .14), .035, 'Iron', 6)
    k.tube([(4.48, -1.15, .14), (5.08, 0, .14), (4.48, 1.15, .14)], .055, 'EnamelRed', 6); k.box((0, 0, 1.0), (7.6, 1.1, .12), 'Iron', g=.2)
    shieldarms(k, (4.52, 0, 1.13), .2)
def spoked(k, r, w, n, m='EnamelRed', crank=0.0):
    for q in (-1, 1):
        y = q * .75
        with k.at((0, y, 0), (90, 0, 0)):
            k.lathe([(r - .1, -.05), (r - .02, -.06), (r, -.05), (r, .05), (r - .02, .06), (r - .1, .05), (r - .1, -.05)], m='Steel', n=40, g=.6); k.ring((0, 0, 0), r - .12, .045, m, 40, 8, .6); k.lathe([(.01, -.1), (.15, -.1), (.16, 0), (.15, .1), (.01, .11)], m=m, n=18, g=.5); k.lathe([(.01, -.12), (.07, -.12), (.07, .13), (.01, .14)], m='Gold', n=14)
            for i in range(n): a = T * (i + .5) / n; k.tube([(cos(a) * .1, sin(a) * .1, 0), (cos(a) * (r - .12), sin(a) * (r - .12), 0)], [.05, .032], m, 6, .55)
            if crank: k.lathe([(.01, -.07), (.13, -.07), (.13, .07), (.01, .08)], (crank, 0, 0), m, 16, .5); a = np.linspace(pi - .6, pi + .6, 9); [k.net(np.stack([np.stack([np.cos(a) * rr, np.sin(a) * rr, a * 0 + h], 1) for rr in (r * .55, r - .13)]), m, g=.4, flip=h > 0) for h in (-.06, .06)]
        if crank: k.lathe([(.01, -.16), (.065, -.16), (.065, .16), (.01, .17)], (crank, y + q * .16, 0), 'Steel', 14, .8, rot=(90, 0, 0))
    bar(k, (0, -.75, 0), (0, .75, 0), .07, 'Iron')
@piece('train', 20000)
def rw_wheel_d(k): spoked(k, .75, .12, 14, crank=.32)
@piece('train', 12000)
def rw_wheel_s(k): spoked(k, .42, .1, 9)
@piece('train', 6000)
def rw_rod(k):
    """coupling rod of the three great wheels; origin = pin of the middle one"""
    for q in (-1, 1): y = q * 1.0; k.box((0, y, 0), (3.2, .05, .11), 'Steel', g=.8); k.box((0, y + q * .027, 0), (2.9, .01, .045), 'EnamelRed'); [k.lathe([(.01, -.05), (.12, -.05), (.12, .05), (.07, .06), (.06, .08), (.01, .09)], (x, y, 0), 'Steel', 18, .8, rot=(90 * q, 0, 0)) for x in (-1.6, 0, 1.6)]; [k.ball((x, y + q * .08, 0), .035, 'Gold', 8) for x in (-1.6, 0, 1.6)]
@piece('train', 6000)
def rw_main(k):
    """the driving rod, 2.2 m: origin = pin of the wheel, the other end (+x) sits on the piston"""
    for q in (-1, 1): y = q * 1.1; k.tube([(0, y, 0), (2.2, y, 0)], [.06, .045], 'Steel', 8, .8, flat=.6); [k.lathe([(.01, -.05), (r, -.05), (r, .05), (.01, .06)], (x, y, 0), 'Steel', 18, .8, rot=(90 * q, 0, 0)) for x, r in ((0, .13), (2.2, .1))]; k.box((2.2, q * 1.2, 0), (.24, .12, .26), 'Gold')
@piece('train', 40000)
def rw_tender(k):
    """coal and water, 4.4 m. Three axles at x -1.4, 0, 1.4"""
    k.box((0, 0, .98), (4.5, 1.9, .22), 'Iron', g=.3)
    for q in (-1, 1): k.box((0, q * .98, .82), (4.3, .06, .34), 'EnamelRed', g=.5); [k.lathe([(.01, -.06), (.13, -.06), (.13, .06), (.01, .09)], (x, q * 1.02, .42), 'Iron', 14, .6, rot=(90 * q, 0, 0)) for x in (-1.4, 0, 1.4)]; [k.box((x, q * 1.0, .58), (.3, .05, .5), 'Iron', g=.5) for x in (-1.4, 0, 1.4)]; k.box((0, q * 1.22, 1.7), (4.4, .07, 1.3), 'Enamel', g=.55); panel(k, -2.05, 2.05, 1.2, 2.15, q * 1.262); bar(k, (-2.2, q * 1.23, 2.38), (2.2, q * 1.23, 2.38), .05); k.rivets([(x, q * 1.26, 2.26) for x in np.linspace(-2.1, 2.1, 22)], .02, 'Gold', (0, q, 0))
    for x in (-2.18, 2.18): k.box((x, 0, 1.7), (.07, 2.4, 1.3), 'Enamel', g=.5)
    k.box((0, 0, 1.9), (4.2, 2.3, .1), 'Coal'); [k.rock(((k.r.uniform(-1.9, 1.9)), k.r.uniform(-.95, .95), 2.1 + .38 * (1 - (abs(i % 40 - 20) / 20)) + k.r.uniform(0, .2)), k.r.uniform(.14, .3), 'Coal', 1) for i in range(170)]; [k.rock((k.r.uniform(-1.6, 1.6), k.r.uniform(-.8, .3), 2.45 + k.r.uniform(0, .12)), k.r.uniform(.08, .14), 'Ember', 1) for _ in range(9)]
    shieldarms(k, (0, -1.27, 1.68), .5); lantern(k, (-2.2, -1.0, 2.42), 1.1)
def under(k, half, axles):
    k.box((0, 0, 1.0), (half * 2, 2.2, .16), 'Iron', g=.3)
    for q in (-1, 1): k.box((0, q * 1.05, .92), (half * 2, .08, .26), 'Iron', g=.4); k.tube([(-half * .45, q * .95, .85), (-half * .2, q * .95, .5), (half * .2, q * .95, .5), (half * .45, q * .95, .85)], .025, 'Iron', 5); [(k.box((x, q * .93, .55), (.34, .07, .42), 'Iron', g=.6), k.lathe([(.01, -.05), (.1, -.05), (.1, .05), (.01, .08)], (x, q * .97, .42), 'Gold', 12, rot=(90 * q, 0, 0))) for x in axles]
    for e in (-1, 1): [k.lathe([(.07, half), (.07, half + .2), (.19, half + .22), (.2, half + .27), (.001, half + .3)], (0, q * .75, 1.0), 'Steel', 16, .5, rot=(0, 90 * e, 0)) for q in (-1, 1)]
def arched_roof(k, x0, x1, w, z, h, m='RoofBlue', trim=True):
    u = np.linspace(-1, 1, 17); X = np.linspace(x0, x1, max(4, int((x1 - x0) / .6))); P = lambda dz, q: np.stack([np.stack([np.full(17, x), u * w * q, z + h * np.sqrt(np.clip(1 - (u * .95) ** 2, 0, 1)) + dz], 1) for x in X]); k.net(P(0, 1), m, g=.45, flip=True); k.net(P(-.05, .98), 'Iron', g=.2)
    if trim: [k.tube(P(.0, 1)[i], .035, 'Gold', 6, .7) for i in (0, -1)]; [k.tube(P(.01, 1)[i], .014, 'Iron', 5, .5) for i in range(1, len(X) - 1)]; [bar(k, (x0, q * w, z + h * .31), (x1, q * w, z + h * .31), .035) for q in (-1, 1)]
@piece('train', 80000)
def rw_coach(k):
    """a passenger coach, 10.6 m: wine red and night blue, pointed windows with light, balconies at both ends. Axles at x +-2.7, +-4.1"""
    under(k, 5.2, (-4.1, -2.7, 2.7, 4.1)); X = [-3.6 + i * .9 for i in range(9)]; X = [x for x in X if abs(x) > .2]
    for q in (-1, 1):
        y = q * 1.28; k.box((0, y, 1.55), (8.9, .07, .95), 'EnamelRed', g=.55); [panel(k, x - .4, x + .4, 1.2, 1.88, y + q * .045, r=.013) for x in X]; bar(k, (-4.45, y + q * .03, 2.03), (4.45, y + q * .03, 2.03), .035); ho = gaps(*[gap(x, .27, 2.1, 2.72, .42, .0) for x in X])
        for i in range(12):
            z0 = 2.03 + i * .11; h = [(-9, -4.45)] + ho(z0 + .055) + [(4.45, 9)]; [k.box(((a[1] + b[0]) / 2, y, z0 + .055), (b[0] - a[1], .07, .112), 'Enamel', g=.5) for a, b in zip(h, h[1:]) if b[0] > a[1]]
        for i, x in enumerate(X): moulding(k, (x, y + q * .04, 2.72), .27, .42, .022, 'Gold', 9, .6); k.add([(x - .27, y - q * .03, 2.1), (x + .27, y - q * .03, 2.1), (x + .27, y - q * .03, 2.75), (x, y - q * .03, 3.1), (x - .27, y - q * .03, 2.75)], [(0, 1, 2, 3, 4) if q < 0 else (4, 3, 2, 1, 0)], 'GlassGold', (.75, .9, .6, .95, .8, .7, .9, .85)[i], smooth=False); bar(k, (x, y - q * .01, 2.1), (x, y - q * .01, 3.05), .012, 'Iron', 5); k.box((x, y - q * .01, 2.62), (.54, .02, .02), 'Iron'); [k.sheet(lambda u, v, s=s, x=x: np.stack([x + s * (.27 - .13 * u), y - q * (.045) + 0 * u, 2.95 - v * .8 + 0 * u], -1), 3, 5, 'Banner', g=.6, flip=(s * q) > 0) for s in (-1, 1)]
        k.box((0, y + q * .02, 2.35), (.62, .06, 2.1), 'Enamel', g=.8); panel(k, -.25, .25, 1.4, 2.0, y + q * .055); lancet_y = y + q * .06; moulding(k, (0, lancet_y, 2.85), .22, .36, .022, 'Gold', 9, .6); k.add([(-.22, lancet_y, 2.25), (.22, lancet_y, 2.25), (.22, lancet_y, 2.88), (0, lancet_y, 3.16), (-.22, lancet_y, 2.88)], [(0, 1, 2, 3, 4) if q < 0 else (4, 3, 2, 1, 0)], 'GlassBlue', .8, smooth=False); k.ball((.23, lancet_y, 2.1), .035, 'Gold', 8); k.box((0, q * 1.5, .62), (.8, .3, .05), 'Iron'); lantern(k, (.0, y + q * .1, 3.22), .7)
    for e in (-1, 1): k.box((e * 4.42, 0, 2.2), (.07, 2.56, 2.3), 'Enamel', g=.4); k.box((e * 4.46, 0, 2.1), (.05, .7, 1.9), 'EnamelRed', g=.5); k.box((e * 4.49, 0, 2.6), (.03, .45, .6), 'GlassGold', g=.8); k.box((e * 4.85, 0, 1.13), (.8, 2.3, .08), 'Wood'); [bar(k, (e * 5.18, y, 1.15), (e * 5.18, y, 2.05), .02, 'Iron', 6) for y in np.linspace(-1.1, 1.1, 12) if abs(y) > .35]; [bar(k, (e * 5.18, q * .35, 2.05), (e * 5.18, q * 1.12, 2.05), .035) for q in (-1, 1)]; [bar(k, (e * 5.18, q * 1.12, 1.1), (e * 5.18, q * 1.12, 3.4), .04) for q in (-1, 1)]; lantern(k, (e * 5.0, -.95, 2.75), .8)
    arched_roof(k, -5.35, 5.35, 1.5, 3.32, .42); arched_roof(k, -4.3, 4.3, .75, 3.74, .3); [k.box((x, q * .74, 3.78), (.62, .03, .16), 'GlassGold', g=.7) for x in np.linspace(-3.8, 3.8, 9) for q in (-1, 1)]; [finial(k, (x, 0, 4.03), .2) for x in (-4.25, 0, 4.25)]; text(k, 'CANDLE  NIGHT  LINE', (-2.1, -1.36, 1.99), .2); shieldarms(k, (2.1, -1.33, 1.56), .33)
@piece('train', 60000)
def rw_wagon(k):
    """an open goods wagon, 7.4 m: crates, barrels, a crystal in chains. Axles at x +-2.4"""
    under(k, 3.7, (-2.4, 2.4)); [k.plank((x, -1.25, 1.13), (x, 1.25, 1.13), .3, .07) for x in np.linspace(-3.55, 3.55, 24)]
    for q in (-1, 1): [k.plank((-3.7, q * 1.25, 1.3 + .24 * i), (3.7, q * 1.25, 1.3 + .24 * i), .22, .06, up=(0, 1, 0)) for i in range(3)]; [k.box((x, q * 1.3, 1.55), (.1, .06, .85), 'Iron', g=.6) for x in np.linspace(-3.5, 3.5, 7)]
    for x in (-3.7, 3.7): [k.plank((x, -1.25, 1.3 + .24 * i), (x, 1.25, 1.3 + .24 * i), .22, .06, up=(1, 0, 0)) for i in range(3)]
    for at, s, r in (((-2.9, .3, 1.17), (1.1, 1.0, .9), 4), ((-2.9, .35, 2.08), (.8, .8, .7), 18), ((-1.7, -.5, 1.17), (.9, .8, .7), -6), ((2.9, .4, 1.17), (1.1, 1.2, 1.0), 3), ((2.8, .4, 2.18), (.8, .8, .6), -14)): crate(k, at, s, r)
    [barrel(k, at) for at in ((-1.7, .6, 1.17), (-1.0, .75, 1.17), (3.0, -.75, 1.17), (2.3, -.8, 1.17))]; [sack(k, at) for at in ((-2.7, -.75, 1.17), (-3.2, -.7, 1.17), (-.95, -.65, 1.17), (1.75, .7, 1.17), (1.8, .2, 1.17))]
    for i in range(9): a = i * 2.4; r = .06 + .055 * (i % 4); h = 1.5 - .12 * i; k.lathe([(.11 + .1 * (1 - i / 9), 0), (.15 + .13 * (1 - i / 9), h * .55), (.001, h)], (.5 + cos(a) * r * 2.4, sin(a) * r * 2.4, 1.15), 'GlassBlue', 6, .4 + .06 * i, rot=(sin(a) * -i * 3.2, cos(a) * i * 3.2, i * 30), smooth=False)
    for p in (((-.25, -1.25, 1.9), (.3, -.2, 2.4), (1.2, 1.25, 1.9)), ((1.3, -1.25, 1.9), (.7, -.2, 2.3), (-.2, 1.25, 1.9))): k.chain(spline(p, 40), .13, .085, .017)
@piece('train', 50000)
def rw_van(k):
    """the guard's van, 6.4 m, with a stove pipe and a red lamp. Axles at x +-2"""
    under(k, 3.2, (-2, 2))
    for q in (-1, 1):
        y = q * 1.2; [k.plank((-1.9, y, 1.2 + .2 * i), (3.0, y, 1.2 + .2 * i), .19, .06, 'EnamelRed', up=(0, 1, 0), g=.5 + .08 * (i % 3)) for i in range(11)]
        for x in (-.9, .55, 2.0): k.box((x, y + q * .02, 2.35), (.7, .07, .8), 'Gold'); k.box((x, y + q * .04, 2.35), (.6, .06, .7), 'GlassGold', g=.75); [k.box((x + d, y + q * .075, 2.35), (.03, .02, .7), 'Iron') for d in (-.15, .15)]; k.box((x, y + q * .08, 2.35), (.6, .02, .03), 'Iron')
        [bar(k, (x, q * 1.12, 1.1), (x, q * 1.12, 3.4), .04) for x in (-3.1, -1.95)]; [bar(k, (x, q * 1.12, 1.15), (x, q * 1.12, 2.0), .02, 'Iron', 6) for x in np.linspace(-3.0, -2.0, 7)]; bar(k, (-3.1, q * 1.12, 2.0), (-1.95, q * 1.12, 2.0), .035)
    k.box((3.0, 0, 2.25), (.06, 2.4, 2.2), 'EnamelRed'); k.box((-1.9, 0, 2.25), (.06, 2.4, 2.2), 'EnamelRed'); k.box((-1.94, 0, 2.1), (.05, .7, 1.8), 'Enamel'); [bar(k, (-3.1, y, 1.15), (-3.1, y, 2.0), .02, 'Iron', 6) for y in np.linspace(-1.1, 1.1, 12)]; bar(k, (-3.1, -1.12, 2.0), (-3.1, 1.12, 2.0), .035); k.box((-2.5, 0, 1.13), (1.3, 2.3, .07), 'Wood')
    arched_roof(k, -3.3, 3.15, 1.4, 3.35, .4); k.lathe([(.1, 3.6), (.1, 4.4), (.17, 4.42), (.001, 4.62)], (1.6, .3, 0), 'Iron', 14); lantern(k, (-3.2, -1.0, 2.05), 1.3, 'GlassRose'); lantern(k, (-3.2, 1.0, 2.05), 1.3, 'GlassRose'); text(k, 'GUARD', (.55, -1.27, 1.66), .3)

# ------------------------------------------------------------------ the line
@piece('line', 30000)
def rw_track(k):
    """8 m of track: ballast, sleepers, rails"""
    k.sheet(lambda u, v: np.stack([(u - .5) * 8, (v - .5) * 4.0, -.22 - .16 * ss(.34, .5, np.abs(v - .5)) + .05 * nz(np.stack([u * 40, v * 20, u * 0], -1), 3)], -1), 70, 34, 'Rock', g=lambda u, v: .4 + .4 * nz(np.stack([u * 30, v * 15, u * 0], -1), 8))
    [k.rock((k.r.uniform(-4, 4), k.r.choice((-1, 1)) * k.r.uniform(.1, 1.75), -.21), k.r.uniform(.05, .11), 'Rock', 1) for _ in range(190)]; [k.block((x, k.r.uniform(-.03, .03), -.2), (.26, 2.5, .17), 'Wood', rot=(0, 0, k.r.uniform(-1.5, 1.5)), grain=.007, bev=.02, chip=1.5, cells=(.09, .16, .08)) for x in np.arange(-3.65, 4, .73)]
    for y in (-.75, .75): k.box((0, y, -.02), (8, .075, .045), 'Steel', g=.8); k.box((0, y, -.065), (8, .03, .06), 'Iron', g=.5); k.box((0, y, -.105), (8, .15, .03), 'Iron', g=.4); [k.box((x, y + q * .09, -.095), (.12, .06, .05), 'Iron', g=.7) for x in np.arange(-3.65, 4, .73) for q in (-1, 1)]
@piece('line', 60000)
def rw_viaduct(k):
    """12 m of the viaduct: one tall arch on slim piers, 30 m down. Rail bed = z 0"""
    r = 4.5; z0 = -6.4; hole = lambda z: [(-r - (.0 if z > z0 else .0), r)] if z < z0 else [(-math.sqrt(r * r - (z - z0) ** 2), math.sqrt(r * r - (z - z0) ** 2))] if z - z0 < r - .05 else []
    for q in (-1, 1):
        with k.at(rot=(0, 0, 0 if q < 0 else 180)): k.wedge_ring((0, -2.35, z0), r, r + .8, .8, 19, S, key=.35, cell=.4, bev=.05); k.rows(-6, 6, z0 - 2, -.6, -2.2, .7, L, .7, 1.8, hole=lambda z: [(a - .8, b + .8) for a, b in (hole(z) if z > z0 else [(-r, r)])] or ([(-math.sqrt(max(0, (r + .8) ** 2 - (z - z0) ** 2)), math.sqrt(max(0, (r + .8) ** 2 - (z - z0) ** 2)))] if z - z0 < r + .8 else []), cells=(.6, .5, .5), bev=.05, chip=.7); k.rows(-6, 6, -.6, -.3, -2.5, .9, S, .3, 5, cells=(.6, .5, .3), bev=.05); corbels(k, [-5.6 + .8 * i for i in range(15)], -2.2, -1.0, .35, S); k.rows(-6, 6, -.3, .55 if q > 0 else .15, -2.4, .4, L, .43, 2.4, skip='', cells=(.6, .4, .3)); k.rows(-6, 6, .55 if q > 0 else .15, .7 if q > 0 else .3, -2.46, .52, S, .15, 9, skip='', cells=(.6, .5, .2))
        for s in (-1, 1): x0, x1 = (4.5, 6) if s > 0 else (-6, -4.5); [None for _ in ()]
    for s in (-1, 1): k.rows(min(s * 4.5, s * 6), max(s * 4.5, s * 6), -30, z0, -2.35, .5, L, .9, 1.4, cells=(.7, .5, .7), bev=.06); k.box((s * 5.28, 0, -18), (1.44, 4.0, 24), L, g=.2, dark=.7); k.block((s * 5.2, 0, z0 - .1), (1.9, 5.1, .4), S, bev=.08, cell=.6); k.rows(min(s * 5.4, s * 6), max(s * 5.4, s * 6), -26, -1.2, -2.9, .8, S, .9, 1, cells=(.6, .5, .6), bev=.06)
    a = np.linspace(0, pi, 24); k.net(np.stack([np.stack([np.cos(a) * r, a * 0 + y, z0 + np.sin(a) * r], 1) for y in (-1.6, 1.6)]), L, g=.3, dark=.7); k.box((0, 0, -.55), (12, 4.0, .5), L, g=.2)
@piece('line', 90000)
def rw_tunnel(k):
    """the mouth of the mountain: a pointed gate between two round towers, a dragon over it. The track comes out to -Y"""
    w = 2.35; sp = 3.2; R = 3.2; wall_blocks(k, -6, 6, -.8, 8.6, -1.2, gap(0, w, -1, sp, R), deep=1.4); C.arch(k, (0, -1.5, sp), w, R, .6, 1.4, 8); [k.block((q * (w + .3), -.8, z), (.6 + .1 * (i % 2), 1.4, .78), S, bev=.05) for q in (-1, 1) for i, z in enumerate(np.arange(-.4, sp, .8))]; moulding(k, (0, -1.6, sp), w + .75, R + .75, .12, 'Gold', 26, 3.6)
    k.box((0, 1.2, 3), (6.4, .2, 8), 'Void'); [k.box((q * 2.6, .4, 2), (.4, 2.4, 6), 'Void') for q in (-1, 1)]; corbels(k, [-5.6 + .8 * i for i in range(15)], -1.2, 8.1, .5, S); k.rows(-6, 6, 8.6, 9.0, -1.75, 2.2, S, .4, 4, cells=(.7, .6, .3)); merlons(k, np.arange(-5.2, 5.3, 1.6), .95, 9.0, 1.1, -1.7, .6, L, .04); F.dragon_mask(k, (0, -1.7, 7.1), 1.15, S)
    for q in (-1, 1):
        with k.at((q * 7.4, -.2, 0)): k.lathe([(2.0, -1), (1.95, .4), (1.8, .8), (1.75, 8.8), (1.9, 9.1)], m=L, n=28, g=.4); n = 13; [k.block((cos(a) * 1.74, sin(a) * 1.74, z), (.8, .3, .56), L, rot=(0, 0, a * 360 / T + 90), bev=.04, chip=.5, skip='') for j, z in enumerate(np.arange(.9, 8.7, .6)) for a in (np.arange(n) + .5 * (j % 2)) * T / n if sin(a) < .3]; k.ring((0, 0, 9.1), 1.95, .16, S, 32, 8); slates(k, [(2.25, 9.1), (1.6, 10.6), (.8, 12.8), (.02, 15.4)], 30); finial(k, (0, 0, 15.2), .8)
        lantern(k, (q * 3.5, -1.95, 3.2), 2.2); k.tube(spline([(q * 3.5, -1.2, 4.0), (q * 3.5, -1.7, 4.55), (q * 3.5, -1.95, 4.4)], 8), .05, 'Iron')
def dial(k, at, R):
    """a clock with a lit face"""
    c = A(*at); k.lathe([(R, 0), (.001, .02)], c, 'GlassGold', 40, .95, rot=(90, 0, 0)); k.ring(c + (0, -.04, 0), R, R * .09, 'Gold', 44, 8, .8, Y); k.ring(c + (0, -.05, 0), R * .72, R * .02, 'Iron', 40, 5, .3, Y)
    for i in range(12): a = T * i / 12; q = .8 if i % 3 else .76; k.tube([c + (cos(a) * R * q, -.05, sin(a) * R * q), c + (cos(a) * R * .93, -.05, sin(a) * R * .93)], R * (.022 if i % 3 else .045), 'Iron', 5, .2)
    for a, l, w in ((pi * .28, .74, .03), (pi * .86, .5, .045)): k.tube([c + (-cos(a) * R * .14, -.08, -sin(a) * R * .14), c + (cos(a) * R * l, -.08, sin(a) * R * l)], [R * w, R * .008], 'Iron', 5, .2)
    k.ball(c + (0, -.08, 0), R * .07, 'Gold', 10)
@piece('station', 120000)
def rw_station(k):
    """the station of Candlepeak: hall 15 x 7 m with pointed windows, a gate under a gable, a clock tower. Front = -Y"""
    X = (-5.6, -3.6, 3.4); ho = gaps(gap(-.2, 1.35, -.1, 2.4, 1.9), *[gap(x, .55, 1.3, 3.0, 1.0) for x in X]); wall_blocks(k, -7, 4.9, 0, 1.0, -3.65, lambda z: [(-1.7, 1.3)], course=.5, deep=.7); wall_blocks(k, -7, 4.9, 1.0, 5.2, -3.5, ho, course=.55); k.box((-3.9, 0, 2.6), (6, 6.4, 5.2), L, g=.1, dark=.7); k.box((3, 0, 2.6), (3.6, 6.4, 5.2), L, g=.1, dark=.7); k.box((-.2, .4, 2.8), (3.4, 5.4, 5), L, g=.1, dark=.6)
    for x in X: lancet(k, x, 1.3, 3.0, .55, -3.5, 1.0); moulding(k, (x, -3.62, 3.0), .92, 1.5, .06, S, 18, 1.6)
    C.arch(k, (-.2, -3.85, 2.4), 1.35, 1.9, .4, .9, 7); [k.block((-.2 + q * 1.55, -3.4, .4 + .6 * i), (.4 + .07 * (i % 2), .9, .58), S, bev=.04) for q in (-1, 1) for i in range(4)]; k.box((-.2, -2.72, 1.3), (2.7, .1, 2.7), 'Wood', g=.3); [k.plank((-.2 + x, -2.82, 0), (-.2 + x, -2.82, 2.45 + .9 * (1 - (abs(x) / 1.35) ** 1.6)), .3, .07, up=(0, 1, 0)) for x in np.arange(-1.17, 1.3, .335)]; [k.box((-.2 + q * .68, -2.88, z), (1.25, .05, .11), 'Iron') for q in (-1, 1) for z in (.55, 1.9)]; bar(k, (-.2, -2.9, 0), (-.2, -2.9, 3.4), .035, 'Iron'); [k.ring((-.2 + q * .2, -2.92, 1.2), .1, .02, 'Gold', 16, 6, .8, Y) for q in (-1, 1)]
    corbels(k, np.arange(-6.6, 4.8, .8), -3.5, 4.9, .38, S); k.rows(-7.1, 5, 5.2, 5.45, -3.95, 1.0, S, .25, 5, cells=(.6, .5, .2)); k.block((-7.05, -3.5, 2.7), (.8, .9, 5.4), S, bev=.07, chip=2, cell=.4)
    with k.at((-1.0, 0, 0), (0, 0, 90)): gable_roof(k, 3.7, -6.0, 6.4, 5.4, 9.0)       # the long roof, ridge along x
    with k.at((-.2, 0, 0)):      # the front gable with its rose
        k.rows(-2.6, 2.6, 5.2, 8.7, -4.15, .6, L, .5, 1.7, hole=lambda z: gap(0, 0, 0, 0, 1)(z) if abs(z - 6.5) > .95 else [(-math.sqrt(max(0, .9 - (z - 6.5) ** 2)) - .1, math.sqrt(max(0, .9 - (z - 6.5) ** 2)) + .1)], top=lambda x: 8.7 - abs(x) * 1.33, cells=(.5, .5, .5)); rose(k, (0, -4.3, 6.5), .72, 8); k.box((0, -3.85, 6.5), (2.2, .1, 2.2), 'Void'); [k.tube([(q * 2.9, -4.35, 4.95), (0, -4.35, 8.95)], .16, S, 7) for q in (-1, 1)]; finial(k, (0, -4.35, 8.95), .8); gable_roof(k, 2.5, -4.2, 0, 5.3, 8.75); [pinnacle(k, (q * 2.75, -4.2, 4.9), 2.4, .45) for q in (-1, 1)]
    text(k, 'CANDLEPEAK', (-.2, -4.42, 5.42), .52)
    # the clock tower
    with k.at((7.0, -.9, 0)):
        w = 2.15; tg = gaps(gap(0, .5, 1.4, 3.6, .9)); wall_blocks(k, -w, w, 0, 11.2, -w, lambda z: tg(z) or gaps(gap(-.75, .32, 5.0, 6.6, .55), gap(.75, .32, 5.0, 6.6, .55))(z), course=.6, deep=.6); [k.rows(-w, w, 4, 11.2, -w, .5, L, .6, 1.8, cells=(.6, .6, .5)) if 0 else k.box((q * (w - .2), 0, 5.6), (.4, w * 2 - .1, 11.2), L, g=.5) for q in (-1, 1)]; k.box((0, .2, 5.6), (w * 2 - .3, w * 2 - .9, 11.2), L, g=.1, dark=.7); lancet(k, 0, 1.4, 3.6, .5, -w, .9, glass='GlassBlue'); [lancet(k, x, 5.0, 6.6, .32, -w, .55, frame=.17) for x in (-.75, .75)]
        for q in (-1, 1): [k.block((q * w, -w, .5 + z), (.62, .62, .98), S, bev=.05, chip=1) for z in np.arange(0, 11, 1.0)]
        for z in (4.4, 7.6, 11.2): k.block((0, -w + .4, z), (w * 2 + .7, 1.3, .26), S, bev=.06, cell=.4)
        k.block((0, -w - .05, 9.4), (2.9, .5, 2.9), S, bev=.08, cell=.5); dial(k, (0, -w - .34, 9.4), 1.22); [pinnacle(k, (a * (w + .1), b * (w + .1), 11.2), 3.0, .5) for a in (-1, 1) for b in (-1, 1)]; cresting(k, -w, w, -w - .1, 11.3, .7)
        slates(k, [(2.0, 11.4), (1.5, 12.8), (.8, 15.4), (.02, 18.6)], 8, facets=8); finial(k, (0, 0, 18.4), 1.0); [bar(k, (q * .3, -1.75, 11.9), (q * .3, -1.75, 13.0), .06, 'Gold') for q in (-1, 1)]; k.box((0, -1.7, 12.4), (.55, .1, 1), 'GlassGold', g=.9)
    [lantern(k, (x, -4.0, 2.6), 1.6) for x in (-2.4, 2.0)]; [k.tube(spline([(x, -3.5, 3.3), (x, -3.85, 3.7), (x, -4.0, 3.5)], 8), .035, 'Iron') for x in (-2.4, 2.0)]
    k.block((-4.6, -4.2, .28), (2.6, .5, .1), 'Wood', grain=.005, chip=0); [k.block((-4.6 + q * 1.1, -4.2, .13), (.12, .45, .26), 'Iron', chip=0, bev=.02) for q in (-1, 1)]
@piece('station', 50000)
def rw_canopy(k):
    """8 m of glass roof over a platform: slim columns, iron leaves, pointed boards. Open side = -Y"""
    for x in (-4, 0, 4)[1:2] if 0 else (-2, 2):
        k.lathe([(.26, 0), (.26, .18), (.19, .28), (.22, .36), (.12, .5), (.1, 1.4), (.13, 1.46), (.1, 1.52), (.085, 3.3), (.13, 3.4), (.17, 3.62), (.2, 3.66), (.08, 3.7), (.08, 4.5)], (x, 0, 0), 'Enamel', 16, .6); [k.ring((x, 0, z), r, .02, 'Gold', 18, 6) for z, r in ((.29, .2), (1.46, .13), (3.42, .13), (3.66, .2))]
        for d in ((-1, 0), (1, 0), (0, -1)):
            e = A(d[0], d[1], 0); f = lambda a, h: A(x, 0, 0) + e * a + (0, 0, h); k.tube(spline([f(.1, 3.3), f(.35, 3.9), f(.95, 4.3), f(1.6, 4.4)], 14), .04, 'Enamel', 7); t = np.linspace(0, 4.6, 26); k.tube([f(.62 + .3 * (1 - q / 5.4) * cos(q + 2), 4.0 + .28 * (1 - q / 5.4) * sin(q + 2)) for q in t], .022, 'Gold', 6)
        lantern(k, (x, -1.75, 3.45), 1.3); bar(k, (x, -1.75, 4.2), (x, -1.75, 4.45), .015, 'Iron')
    k.box((0, 0, 4.5), (8, .12, .16), 'Enamel', g=.5); k.box((0, -3.0, 4.72), (8, .1, .2), 'Enamel', g=.6); bar(k, (-4, -3.06, 4.83), (4, -3.06, 4.83), .03); k.box((0, .9, 4.62), (8, .1, .16), 'Enamel', g=.4)
    for i in range(17): x = -4 + i * .5; k.box((x, -1.05, 4.72), (.045, 4.0, .07), 'Iron', rot=(-2.9, 0, 0), g=.5)
    for i in range(16):
        for j in range(4): x = -3.75 + i * .5; y = -2.6 + j * 1.0; k.add([(x - .24, y - .48, 4.83 - (y - .48 + 3) * .05), (x + .24, y - .48, 4.83 - (y - .48 + 3) * .05), (x + .24, y + .48, 4.83 - (y + .48 + 3) * .05), (x - .24, y + .48, 4.83 - (y + .48 + 3) * .05)], [(0, 1, 2, 3)], 'Mirror' if (i * 3 + j) % 7 else 'GlassBlue', k.r.uniform(.2, .8), smooth=False)
    for i in range(32): x = -3.875 + i * .25; h = .42 if i % 2 else .3; k.add([(x - .115, -3.08, 4.66), (x + .115, -3.08, 4.66), (x + .115, -3.08, 4.66 - h * .6), (x, -3.08, 4.66 - h), (x - .115, -3.08, 4.66 - h * .6)], [(4, 3, 2, 1, 0)], 'EnamelRed' if i % 2 else 'Linen', .6, smooth=False)
    with k.at((0, -.05, 3.0)): k.lathe([(.01, 0), (.2, .05), (.28, .2), (.27, .22)], m='Bark', n=14); [k.ball((k.r.uniform(-.25, .25), k.r.uniform(-.25, .25), .25 + k.r.uniform(-.1, .12)), k.r.uniform(.05, .09), k.r.choice(('Rose', 'Hedge', 'Hedge')), 7) for _ in range(60)]; [bar(k, (cos(a) * .27, sin(a) * .27, .22), (0, 0, 1.4), .008, 'Iron', 4) for a in (0, 2.1, 4.2)]
@piece('station', 26000)
def rw_edge(k):
    """8 m of platform edge, 1.05 m high; the face looks to -Y"""
    k.rows(-4, 4, -1.4, -.2, -.25, .5, L, .6, 1.7, cells=(.5, .5, .4)); k.rows(-4, 4, -.2, 0, -.42, 1.1, S, .2, 6, cells=(.6, .4, .2), bev=.05); k.box((0, .82, -.06), (8, .1, .125), 'Saffron', g=.4)
@piece('station', 14000)
def rw_lamp(k):
    """a platform lamp with two arms, 4.2 m"""
    k.lathe([(.32, 0), (.32, .14), (.2, .24), (.24, .34), (.12, .5), (.08, .9), (.12, .96), (.07, 1.05), (.055, 3.4), (.1, 3.5), (.06, 3.6), (.04, 4.1), (.001, 4.4)], m='Enamel', n=16, g=.6); [k.ring((0, 0, z), r, .018, 'Gold', 16, 6) for z, r in ((.25, .22), (.97, .12), (3.5, .1))]
    for q in (-1, 1): k.tube(spline([(0, 0, 3.2), (q * .4, 0, 3.75), (q * .85, 0, 3.8), (q * .95, 0, 3.55)], 14), .03, 'Enamel', 7); lantern(k, (q * .95, 0, 2.85), 1.25)
    finial(k, (0, 0, 4.2), .3); k.box((0, -.1, 2.35), (1.1, .05, .34), 'Enamel'); text(k, 'CANDLEPEAK', (0, -.13, 2.35), .16); panel(k, -.53, .53, 2.2, 2.5, -.13, r=.012)
@piece('station', 16000)
def rw_signal(k):
    """a signal mast, 7 m; the arm is a piece of its own (rw_arm) at z 5.9"""
    k.lathe([(.4, 0), (.38, .3), (.14, .5), (.1, 6.8), (.13, 6.9), (.001, 7.0)], m='Linen', n=12, g=.5); k.lathe([(.4, 0), (.41, .32), (.3, .4)], m='Iron', n=12); finial(k, (0, 0, 6.85), .55); [bar(k, (-.25, .12, z), (.25, .12, z), .02, 'Iron', 5) for z in np.arange(.8, 5.6, .4)]; [bar(k, (q * .25, .12, .3), (q * .25, .12, 5.8), .025, 'Iron', 5) for q in (-1, 1)]; k.box((-.35, -.1, 5.9), (.3, .2, .36), 'Iron'); k.lathe([(.11, 0), (.001, .06)], (-.35, -.21, 5.98), 'GlassRose', 14, 1, rot=(90, 0, 0)); k.box((0, .1, 5.2), (1.0, .7, .05), 'Iron')
@piece('station', 3000)
def rw_arm(k): k.block((.75, -.18, 0), (1.5, .05, .26), 'EnamelRed', bev=.01, chip=0); k.box((1.25, -.21, 0), (.13, .02, .26), 'Linen'); k.ball((0, -.18, 0), .11, 'Gold', 12); k.box((-.32, -.18, .05), (.3, .04, .3), 'Iron')
@piece('station', 26000)
def rw_crane(k):
    """a water crane beside the track, 4 m"""
    k.lathe([(.5, 0), (.5, .2), (.34, .32), (.38, .5), (.24, .7), (.2, 3.0), (.28, 3.1), (.28, 3.3), (.2, 3.4), (.2, 3.7), (.12, 3.85), (.001, 3.9)], m='EnamelRed', n=20, g=.5); [k.ring((0, 0, z), r, .03, 'Gold', 20, 6) for z, r in ((.33, .36), (.72, .24), (3.2, .29))]; k.tube(spline([(0, 0, 3.2), (0, .6, 3.4), (0, 2.0, 3.45), (0, 2.5, 3.3)], 14), .12, 'EnamelRed', 12, .5); k.tube(spline([(0, 2.45, 3.35), (0, 2.6, 2.9), (0, 2.55, 2.3)], 10), [.12, .13, .14, .13, .14, .13, .14, .13, .14, .12], 'Leather', 12); bar(k, (0, 0, 3.85), (0, 2.0, 3.55), .02, 'Iron'); k.ring((0, -.45, 1.5), .26, .03, 'Gold', 24, 7, .8, Y); [bar(k, (0, -.45, 1.5), (cos(a) * .26, -.45, 1.5 + sin(a) * .26), .018) for a in np.arange(5) * T / 5]; bar(k, (0, -.45, 1.5), (0, -.15, 1.5), .04, 'Iron'); lantern(k, (0, 0, 3.86), 1.0)
@piece('station', 50000)
def rw_tank(k):
    """a water tower on iron legs, 8 m"""
    for a in np.arange(6) * T / 6 + .3: k.tube([(cos(a) * 1.7, sin(a) * 1.7, 0), (cos(a) * 1.35, sin(a) * 1.35, 4.4)], .1, 'Enamel', 8, .5); b = a + T / 6; [k.tube([(cos(a) * 1.65, sin(a) * 1.65, z0), (cos(b) * 1.45, sin(b) * 1.45, z1)], .025, 'Iron', 5) for z0, z1 in ((.6, 3.9), (3.9, .6))]; k.block((cos(a) * 1.7, sin(a) * 1.7, .1), (.6, .6, .3), S, rot=(0, 0, a * 57.3))
    k.lathe([(1.8, 4.3), (1.8, 4.5), (.01, 4.5)], m='Iron', n=28); n = 26; [k.plank((cos(a) * 1.62, sin(a) * 1.62, 4.5), (cos(a) * 1.68, sin(a) * 1.68, 6.9), .4, .08, up=(cos(a), sin(a), 0)) for a in np.arange(n) * T / n]; [k.ring((0, 0, z), 1.69 + (z - 4.5) * .025, .035, 'Iron', 40, 6) for z in (4.7, 5.4, 6.1, 6.75)]; slates(k, [(2.0, 6.9), (1.2, 7.8), (.02, 9.2)], 24); finial(k, (0, 0, 9.1), .6); k.tube(spline([(0, 0, 4.4), (0, 0, 3), (0, -.2, 1.5), (0, 0, 0)], 12), .13, 'Iron', 10); [bar(k, (-.2 + q * .2, -1.95, .1), (-.2 + q * .2, -1.85, 6.9), .025, 'Iron', 5) for q in (0, 2)]; [bar(k, (-.2, -1.95 + z * .014, z), (.2, -1.95 + z * .014, z), .018, 'Iron', 5) for z in np.arange(.4, 6.9, .35)]
@piece('station', 26000)
def rw_trolley(k):
    """a luggage barrow, piled up by somebody in love with travelling"""
    [k.plank((-1.0, y, .52), (1.0, y, .52), .17, .05) for y in np.linspace(-.42, .42, 6)]; [bar(k, (-1.0, q * .5, .48), (1.0, q * .5, .48), .035, 'Iron') for q in (-1, 1)]; [F.wheel(k, (x, q * .56, .3), .3, w=.06) for x in (-.65, .65) for q in (-1, 1)]; [bar(k, (1.0, y, .5), (1.12, y, 1.35), .022, 'Iron') for y in np.linspace(-.45, .45, 5)]; bar(k, (1.12, -.5, 1.35), (1.12, .5, 1.35), .035)
    trunk(k, (-.35, 0, .55), (1.0, .7, .5), 3); trunk(k, (.55, .05, .55), (.7, .6, .42), -8, 'ClothC'); trunk(k, (-.3, -.02, 1.06), (.8, .5, .34), -6, 'EnamelRed'); trunk(k, (.5, .05, .98), (.55, .42, .3), 14, 'Leather'); trunk(k, (-.36, 0, 1.41), (.5, .36, .24), 16, 'Teal'); k.lathe([(.16, 0), (.17, .02), (.17, .2), (.001, .21)], (.5, .05, 1.29), 'Plum', 20); k.ring((.5, .05, 1.47), .17, .012, 'Gold', 20, 5)
@piece('station', 20000)
def rw_bench(k):
    """a platform bench, 2 m"""
    for x in (-.85, .85): k.tube(spline([(x, -.35, 0), (x, -.3, .25), (x, -.34, .44), (x, .2, .42), (x, .32, .9)], 18), .03, 'Enamel', 7); k.tube(spline([(x, .28, 0), (x, .15, .25), (x, .2, .42)], 8), .03, 'Enamel', 7); k.tube(spline([(x, -.34, .44), (x, -.38, .66), (x, .1, .68), (x, .25, .7)], 12), .025, 'Gold', 6)
    [k.plank((-1, y, .46), (1, y, .46), .1, .035) for y in np.linspace(-.3, .15, 5)]; [k.plank((-1, .22 + .035 * i, .56 + .1 * i), (1, .22 + .035 * i, .56 + .1 * i), .085, .03, up=(0, -1, .3)) for i in range(4)]

# ------------------------------------------------------------------ the caravan
CLOTHS = (('Teal', 'Saffron'), ('Plum', 'BannerGold'), ('Banner', 'Linen'), ('BannerBlue', 'Saffron'))
def awning(k, w, d, z0, z1, ms, sag=.18, y0=0, stripes=10, scallop=.28):
    """striped cloth from the back (z1) down to the front (z0)"""
    for i in range(stripes):
        f = lambda u, v, i=i: np.stack([(-.5 + (i + u) / stripes) * w, y0 - v * d, z1 + (z0 - z1) * v - sag * np.sin(v * pi) * (.6 + .4 * np.cos((i + u) / stripes * T * 1.5)) + .02 * np.sin((i + u) * 5 + v * 6)], -1); k.sheet(f, 5, 12, ms[i % 2], g=.55, flip=True, b=lambda u, v: v * .4); k.sheet(lambda u, v, f=f: f(u, v) - (0, 0, .015), 5, 12, ms[i % 2], g=.2)
        h = lambda u, v, i=i: np.stack([(-.5 + (i + u) / stripes) * w, y0 - d - .02 + 0 * u, z0 + .02 - v * scallop * np.sin(np.clip(u, .02, .98) * pi) ** .5], -1); k.sheet(h, 9, 4, ms[(i + 1) % 2], g=.7, b=lambda u, v: .5 + v * .5); k.ball(((-.5 + (i + .5) / stripes) * w, y0 - d - .03, z0 - scallop), .035, 'Gold', 7)
def poles(k, w, d, z0, z1, y0=0, m='Wood'):
    for q in (-1, 1): k.beam((q * w / 2, y0 - d, 0), (q * w / 2, y0 - d, z0 + .15), .09, m=m); k.beam((q * w / 2, y0, 0), (q * w / 2, y0, z1 + .1), .1, m=m); k.ball((q * w / 2, y0 - d, z0 + .2), .075, 'Gold', 9); k.ball((q * w / 2, y0, z1 + .16), .085, 'Gold', 9)
def counter(k, w, d, h, ms, y=0):
    k.box((0, y, h - .04), (w, d, .08), 'Wood', g=.5); f = lambda u, v: np.stack([(u - .5) * (w + .1), y - d / 2 - .03 - .03 * np.sin(u * 40) * v, h + .01 - v * h * .8], -1); k.sheet(f, 60, 8, ms[0], g=lambda u, v: .4 + .3 * np.sin(u * 40), b=lambda u, v: v * .4); k.sheet(lambda u, v: np.stack([(u - .5) * (w + .1), y - d / 2 - .045 - .03 * np.sin(u * 40), h - .1 - v * .09], -1), 60, 2, ms[1], g=.7); k.sheet(lambda u, v: np.stack([(u - .5) * (w + .1), y - d / 2 - .03 + v * (d + .05), 0 * u + h + .012], -1), 4, 4, ms[0], g=.6)
def back_cloth(k, w, z, y, m): k.sheet(lambda u, v: np.stack([(u - .5) * w, y - .07 * np.sin(u * 24) * v, z * (1 - v) + .03], -1), 50, 8, m, g=lambda u, v: .35 + .3 * np.sin(u * 24), b=lambda u, v: v * .3)
@piece('caravan', 70000)
def cv_spices(k):
    """the spice dealer: pointed heaps in bowls, sacks, jars, scales"""
    ms = ('Saffron', 'Banner'); awning(k, 4.4, 2.6, 2.35, 3.2, ms, y0=.9); poles(k, 4.2, 2.6, 2.35, 3.2, .9); back_cloth(k, 4.1, 2.9, .9, 'Banner'); counter(k, 3.8, 1.0, .9, ('Plum', 'BannerGold'), -.4)
    cols = ('Saffron', 'Banner', 'Emerald', 'Ember', 'Plum', 'ClothD', 'Teal', 'Ruby', 'Bark'); [(k.lathe([(.08, 0), (.17, .04), (.21, .12), (.19, .13)], (x, y, .92), 'Copper', 16), k.lathe([(.18, .1), (.1, .24), (.001, .42)], (x, y, .92), cols[(i * 4 + j) % 9], 16, .7)) for i, x in enumerate(np.linspace(-1.55, .9, 6)) for j, y in enumerate((-.65, -.2))]
    bar(k, (1.45, -.4, .92), (1.45, -.4, 1.55), .02); bar(k, (1.15, -.4, 1.5), (1.75, -.4, 1.5), .014); [(k.lathe([(.01, 0), (.1, .02), (.12, .05)], (x, -.4, 1.08), 'Gold', 14), [bar(k, (x + cos(a) * .11, -.4 + sin(a) * .11, 1.13), (x, -.4, 1.5), .004, 'Gold', 4) for a in (0, 2.1, 4.2)]) for x in (1.17, 1.73)]
    [sack(k, (x, -1.35 + .2 * (i % 2), 0), 1.05, 'Linen', cols[i]) for i, x in enumerate((-2.3, -1.7, 1.6, 2.2, 2.45))]; [k.lathe([(.16, 0), (.22, .16), (.2, .36), (.1, .46), (.12, .52), (.001, .54)], (x, .55, .0 if x > 5 else 1.5), 'Clay', 14, k.r.random()) for x in np.linspace(-1.7, 1.7, 7)]; k.box((0, .6, 1.46), (3.9, .4, .06), 'Wood'); [k.tube([(x, -1.5, 2.35), (x, -1.5, 1.9)], .008, 'Iron', 4) for x in (-1, 0, 1)]; [lantern(k, (x, -1.5, 1.45), .9, g) for x, g in ((-1, 'GlassGold'), (0, 'GlassRose'), (1, 'GlassBlue'))]; [k.tube(spline([(x, .3, 2.72), (x + .02, .3, 2.45), (x, .3, 2.15)], 6), [.01, .05, .08, .07, .05, .01], 'Banner', 7) for x in np.linspace(-1.8, 1.8, 12)]
@piece('caravan', 80000)
def cv_rugs(k):
    """the rug seller: rugs on a frame, on the ground, rolled up"""
    ms = ('Teal', 'Linen'); awning(k, 4.8, 2.4, 2.6, 3.5, ms, y0=1.0); poles(k, 4.6, 2.4, 2.6, 3.5, 1.0); W = ['Banner', 'Saffron', 'BannerBlue', 'Linen', 'Teal', 'Plum', 'ClothD']; [rug(k, (x, .85, 1.75), 1.25, 2.4, s, W[s % 3:] + W[:s % 3], (90, 0, 0)) for x, s in ((-1.5, 3), (0, 11), (1.5, 24))]; bar(k, (-2.3, .9, 3.02), (2.3, .9, 3.02), .04, 'Wood')
    rug(k, (-.9, -1.0, .03), 1.7, 2.6, 7, W[1:], (0, 0, 8)); rug(k, (1.2, -1.3, .035), 1.5, 2.3, 15, W[2:] + W[:2], (0, 0, -9)); [k.tube([(x0, y, z), (x0 + 1.7, y + .05, z)], .14, W[i], 12, .5) for i, (x0, y, z) in enumerate(((-2.4, .45, .14), (-2.35, .15, .14), (-2.4, .3, .38), (.9, .45, .14), (.9, .16, .14), (.95, .32, .39)))]
    [k.ring((x0 + 1.7, y, z), q, .012, 'Linen', 14, 4, .6, look((1, 0, 0))) for x0, y, z in ((-2.4, .3, .38), (.95, .32, .39)) for q in (.05, .1)]; [k.block((x, -.3 + .3 * i, .11), (.6, .6, .2), m, bev=.09, chip=0, cell=.1, rough=.01, rot=(0, 0, i * 20)) for i, (x, m) in enumerate(((.15, 'Plum'), (.3, 'Saffron'), (2.2, 'Teal')))]; [lantern(k, (x, -1.35, 1.9), 1.0, g) for x, g in ((-1.4, 'GlassRose'), (1.4, 'GlassGold'))]; [k.tube([(x, -1.35, 2.45), (x, -1.35, 2.6)], .008, 'Iron', 4) for x in (-1.4, 1.4)]
@piece('caravan', 90000)
def cv_lamps(k):
    """the lamp seller: forty lanterns of coloured glass"""
    ms = ('BannerBlue', 'BannerGold'); awning(k, 4.2, 2.6, 2.7, 3.5, ms, y0=.9); poles(k, 4.0, 2.6, 2.7, 3.5, .9); back_cloth(k, 3.9, 3.2, .9, 'BannerBlue'); counter(k, 3.4, .8, .8, ('BannerBlue', 'BannerGold'), -.1); G = ('GlassGold', 'GlassRose', 'GlassBlue')
    for i in range(24): x = -1.7 + (i % 8) * .49; y = (-1.5, -.8, .2)[i // 8]; h = 2.1 - .35 * ((i * 5) % 3) + .1 * (i // 8); lantern(k, (x, y, h), (.7, .95, .8)[i % 3], G[(i * 2 + i // 8) % 3]); bar(k, (x, y, h + .5), (x, y, 3.5 - .8 * (.9 - y) / 2.6 - .2), .005, 'Iron', 4)
    [lantern(k, (x, -.1, .82), 1.0 + .3 * (i % 2), G[i % 3]) for i, x in enumerate(np.linspace(-1.4, 1.4, 6))]; [lantern(k, (x, -1.5 + abs(x) * .1, 0), 1.7, G[i % 3]) for i, x in enumerate((-2.2, -1.75, 1.8, 2.25))]
@piece('caravan', 80000)
def cv_arms(k):
    """far weapons: curved blades on a rack, shields, spears, a chest"""
    ms = ('Banner', 'Linen'); awning(k, 4.4, 2.6, 2.6, 3.4, ms, y0=.9); poles(k, 4.2, 2.6, 2.6, 3.4, .9); back_cloth(k, 4.1, 3.1, .9, 'Plum'); [k.beam((-1.9, .75, z), (1.9, .75, z), .07) for z in (1.0, 2.2)]
    for i, x in enumerate(np.linspace(-1.7, 1.7, 9)): t = np.linspace(0, 1, 14); c = .16 * np.sin(t * pi * .75); w = np.interp(t, [0, .7, .85, 1], [.03, .045, .05, .002]); P = np.stack([np.stack([x + c + q * w, .64 + e + 0 * t, 1.15 + t * 1.0], 1) for q, e in ((-1, 0), (0, -.012), (1, 0), (0, .012))], 1); k.net(P, 'Steel', False, True, g=.8); k.tube([(x - .09, .64, 1.14), (x + .1, .64, 1.16)], .02, 'Gold', 6); k.tube([(x, .64, 1.14), (x - .03, .64, .95)], .02, 'Leather', 6); k.ball((x - .04, .64, .93), .032, 'Gold', 8)
    [F.shield(k, (x, .55, .55), .8, rot=(-8, 0, 0), face=f) for x, f in ((-1.3, 'BannerBlue'), (0, 'Banner'), (1.3, 'Teal'))]; counter(k, 1.9, .75, .85, ('Plum', 'BannerGold'), -.85); [F.sword(k, (x, -.85, .9), .75, rot=(90, 0, 90 + 8 * i), hilt='Gold') for i, x in enumerate((-.3, -.1))]; F.helmet(k, (.65, -.85, .95), 1.0, horns=True); F.chest(k, (-1.75, -.9, 0), .9, rot=(0, 0, 20)); [k.tube([(1.5 + .12 * i, -.8 + .1 * i, 0), (1.9 + .07 * i, .4, 2.6 + .1 * i)], .022, 'Wood', 6) for i in range(4)]; [k.lathe([(.02, 0), (.05, .08), (.001, .34)], (1.9 + .07 * i, .4, 2.58 + .1 * i), 'Steel', 6, rot=(-24, 8, 0)) for i in range(4)]
@piece('caravan', 100000)
def cv_pavilion(k):
    """the great tent of the caravan master: twelve gores of plum and gold, open to -Y, cushions, a water pipe"""
    n = 16; ms = ('Plum', 'BannerGold'); r, z1, z2 = 3.6, 2.5, 5.4
    for i in range(n):
        a0, a1 = T * i / n, T * (i + 1) / n; m = ms[i % 2]; am = (a0 + a1) / 2; f = lambda u, v: np.stack([np.cos(a0 + (a1 - a0) * u) * (r * (1 - v) ** 1.0 + .05) * (1 - .035 * np.sin(u * pi) * (1 - v)), np.sin(a0 + (a1 - a0) * u) * (r * (1 - v) + .05) * (1 - .035 * np.sin(u * pi) * (1 - v)), z1 + (z2 - z1) * v ** 1.5 * .9 + .29 * v], -1); k.sheet(f, 7, 18, m, g=.55); k.sheet(f, 7, 18, m, g=.2, flip=True)
        k.sheet(lambda u, v: np.stack([np.cos(a0 + (a1 - a0) * u) * (r + .06), np.sin(a0 + (a1 - a0) * u) * (r + .06), z1 + .05 - v * .42 * np.sin(np.clip(u, .03, .97) * pi) ** .5], -1), 9, 4, ms[(i + 1) % 2], g=.7, flip=False, b=lambda u, v: v); k.ball((cos(am) * (r + .07), sin(am) * (r + .07), z1 - .38), .045, 'Gold', 8)
        if sin(am) > -.72: h = lambda u, v: np.stack([np.cos(a0 + (a1 - a0) * u) * (r - .1 + .05 * np.sin(u * T * 2)), np.sin(a0 + (a1 - a0) * u) * (r - .1 + .05 * np.sin(u * T * 2)), z1 * (1 - v)], -1); k.sheet(h, 14, 6, m if i % 4 else 'Teal', g=.4); k.sheet(h, 14, 6, m, g=.25, flip=True)
        k.beam((cos(a0) * (r - .12), sin(a0) * (r - .12), 0), (cos(a0) * (r - .12), sin(a0) * (r - .12), z1), .07)
    k.lathe([(.09, 0), (.09, 5.4)], m='Wood', n=10); finial(k, (0, 0, 5.4), .9); [k.sheet(lambda u, v, q=q: np.stack([q * (1.5 + .95 * v ** .5 * np.sin(np.clip(v, 0, 1) * pi * .5) + .25 * u * (1 - .5 * v)), -3.1 + .5 * v * .9 - .05 * np.sin(u * 15), z1 - v * 2.3], -1), 14, 14, 'Saffron', g=lambda u, v: .4 + .4 * np.sin(u * 15), flip=q > 0) for q in (-1, 1)]
    rug(k, (0, -1.0, .03), 3.6, 4.0, 5, ['Banner', 'Saffron', 'BannerBlue', 'Linen'], nx=34); [k.lathe([(.01, 0), (.3, .02), (.38, .12), (.32, .22), (.01, .26)], (cos(a) * 1.75, sin(a) * 1.75, .04), m, 16, .6, wob=lambda a, z: 1 + .06 * np.cos(a * 4)) for a, m in zip(np.linspace(.2, pi - .2, 8), ('Teal', 'Saffron', 'Banner', 'BannerBlue') * 2)]
    k.lathe([(.55, 0), (.55, .05), (.1, .08), (.08, .3), (.62, .36), (.62, .4), (.001, .41)], (0, -.75, .03), 'Copper', 28); k.lathe([(.12, 0), (.17, .1), (.12, .25), (.04, .32), (.03, .62), (.09, .66), (.07, .74), (.001, .76)], (.18, -.75, .44), 'Sapphire', 16); k.tube(spline([(.18, -.75, .85), (.5, -.9, .7), (.6, -1.1, .3), (.95, -1.0, .1), (1.2, -.7, .12)], 24), .02, 'Banner', 6); [F.goblet(k, (x, y, .44), .2) for x, y in ((-.25, -.6), (-.3, -.95), (-.05, -1.1))]; [lantern(k, (x, -2.6, 1.75), 1.1, g) for x, g in ((-1.2, 'GlassGold'), (1.2, 'GlassRose'))]; [bar(k, (x, -2.6, 2.35), (x, -2.6, 2.9), .008, 'Iron', 4) for x in (-1.2, 1.2)]
@piece('caravan', 90000)
def cv_wagon(k):
    """a living wagon, 4.2 m, forward = +X: carved wood, round roof, shutters, a stair at the back. Four wheels are rw_cart"""
    for q in (-1, 1): k.beam((-1.9, q * .5, .85), (1.9, q * .5, .85), .14); [k.plank((x, q * (.98 + .08 * (h / 2)), 1.0), (x, q * (1.02 + .2), 2.75), .235, .06, 'Teal' if i % 2 else 'Teal', up=(0, q, 0), g=.5 + .15 * (i % 2)) for i, x in enumerate(np.linspace(-1.75, 1.75, 16)) for h in (0,)]
    for q in (-1, 1):
        y = q * 1.17; [k.box((x, y + q * .03, 1.95), (.78, .08, .8), 'Saffron') for x in (-.85, .85)]; [k.box((x, y + q * .06, 1.95), (.6, .06, .62), 'GlassGold', g=.8) for x in (-.85, .85)]; [(k.box((x, y + q * .1, 1.95), (.6, .02, .035), 'Wood'), k.box((x, y + q * .1, 1.95), (.035, .02, .62), 'Wood')) for x in (-.85, .85)]; [k.box((x + s * .55, y + q * .09, 1.95), (.26, .05, .76), 'Banner') for x in (-.85, .85) for s in (-1, 1)]; [bar(k, (-1.9, q * w, z), (1.9, q * w, z), .035) for w, z in ((1.02, 1.0), (1.23, 2.75))]; panel(k, -.27, .27, 1.3, 2.4, y + q * .05); k.block((0, y + q * .04, 1.42), (3.4, .05, .1), 'Saffron', chip=0, bev=.015); [k.ball((x, y + q * .08, 1.42), .04, 'Gold', 7) for x in np.linspace(-1.6, 1.6, 17)]
        k.box((-.85, y + q * .2, 1.48), (.8, .22, .14), 'Wood'); [k.ball((-.85 + k.r.uniform(-.36, .36), y + q * (.2 + k.r.uniform(-.08, .08)), 1.58 + k.r.uniform(0, .1)), .055, k.r.choice(('Rose', 'Hedge')), 7) for _ in range(26)]
    for e in (-1, 1): [k.plank((e * 1.86, y, 1.0), (e * 1.86, y, 2.75 + .5 * math.sqrt(max(0, 1 - (y / 1.3) ** 2))), .23, .06, 'Teal', up=(e, 0, 0)) for y in np.linspace(-1.05, 1.05, 10)]
    k.box((0, 0, .97), (3.8, 2.1, .1), 'Wood'); arched_roof(k, -2.25, 2.4, 1.42, 2.72, .62, 'Saffron'); k.lathe([(.1, 3.2), (.1, 3.8), (.18, 3.84), (.001, 4.0)], (.8, .4, 0), 'Iron', 12); [k.plank((-2.0 - .24 * i, -.4, .82 - .24 * i), (-2.0 - .24 * i, .4, .82 - .24 * i), .24, .05) for i in range(3)]; k.box((-1.9, 0, 1.75), (.06, .75, 1.4), 'Banner'); [lantern(k, (x, -1.32, 2.2), .8) for x in (-2.1, 2.2)]; k.box((2.1, 0, 1.05), (.6, 1.7, .08), 'Wood'); [k.tube([(2.0, q * .35, .8), (4.4, q * .5, .85)], .05, 'Wood', 7) for q in (-1, 1)]; [trunk(k, (x, 0, 3.35), (.7, .5, .32), 10 * x) for x in (-.9, 0)]
@piece('caravan', 12000)
def rw_cart(k): [F.wheel(k, (0, y, 0), .5, w=.09) for y in (-1.05, 1.05)]; k.beam((0, -1.05, 0), (0, 1.05, 0), .09)
@piece('caravan', 40000)
def cv_arch(k):
    """the arch of the caravan court: two posts, a bow of cloth, lamps. 6 m wide, front = -Y"""
    for q in (-1, 1): k.rows(q * 3.4 - .5, q * 3.4 + .5, 0, 1.2, -.5, 1.0, S, .4, 1.5, skip='', cells=(.3, .3, .3)); k.beam((q * 3.4, 0, 1.2), (q * 3.4, 0, 5.0), .26); [k.ring((q * 3.4, 0, z), .17, .04, 'Gold', 16, 6) for z in (1.35, 3.2, 4.9)]; finial(k, (q * 3.4, 0, 5.0), .7); lantern(k, (q * 2.75, -.1, 3.3), 1.6, 'GlassRose' if q > 0 else 'GlassGold'); bar(k, (q * 3.4, -.1, 4.3), (q * 2.7, -.1, 4.3), .04, 'Iron'); k.sheet(lambda u, v, q=q: np.stack([q * 3.4 + (u - .5) * .8, -.2 - .04 * np.sin(u * 9 + v * 5), 4.5 - v * 2.6 * (1 - .2 * np.abs(u - .5) * 2)], -1), 9, 16, 'Plum', g=.5, b=lambda u, v: v)
    for i, (m, dz) in enumerate((('Saffron', 0), ('Plum', -.42), ('Teal', -.8))): k.sheet(lambda u, v: np.stack([(u - .5) * 6.8, -.1 - .05 * i + 0 * u, 5.0 + dz * .6 - .75 * np.sin(u * pi) * (1 - .3 * i) - v * (.55 + .1 * np.sin(u * 60))], -1), 80, 5, m, g=lambda u, v: .5 + .3 * np.sin(u * 60), b=lambda u, v: v * .5)
    k.block((0, -.35, 3.35), (2.9, .1, .72), 'Wood', grain=.006, chip=1); text(k, 'BAZAAR', (0, -.43, 3.35), .52); [k.chain([(x, -.35, 3.7), (x, -.35, 4.6)], .1, .06, .012) for x in (-1.2, 1.2)]
@piece('caravan', 30000)
def cv_load(k):
    """what a camel carries; origin = middle of the ground under the camel, forward = +X (back at z 1.75)"""
    rug(k, (0, 0, 2.12), 1.0, 1.9, 9, ['Banner', 'Saffron', 'Teal', 'Linen'], sag=lambda x, y: -.75 * abs(y) ** 1.3 * 1.3, nx=16)
    for q in (-1, 1): crate(k, (0, q * .72, 1.3), (.85, .4, .55)); sack(k, (.1, q * .5, 1.9), .7); k.tube([(-.5, q * .55, 2.1), (.5, q * .55, 2.1)], .14, 'Plum' if q > 0 else 'Teal', 10); rope(k, [(-.3, 0, 2.45), (-.32, q * .75, 2.0), (-.3, q * .95, 1.4)], .02); rope(k, [(.3, 0, 2.45), (.32, q * .75, 2.0), (.3, q * .95, 1.4)], .02)
    trunk(k, (0, 0, 2.2), (.7, .5, .32), 90); lantern(k, (.5, -.6, 1.55), .8); [k.ball((x, q * (.98), 1.15), .035, 'Gold', 6) for x in np.linspace(-.45, .45, 9) for q in (-1, 1)]

if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(GAME, 'Assets', 'Game', 'Models', 'Railway'), os.path.join(GAME, 'Temp', 'railway'), dict(train=(60, 2), line=(60, 2), station=(60, 2), caravan=(50, 2)))
