"""Things for the outside of the houses of Candlepeak: signs, awnings, flower boxes, washing, barrels, roof things (Blender 5.3, no window). Kit and materials come from fortress.py and homeware.py.
Metres, front = -Y. Wall pieces have their back at y = 0 and their lowest point at z = 0.
  blender -b -P tools/blender/facade.py -- [names | group names] [--draft] [--pic]        blender -b -P tools/blender/facade.py -- --sheet [group names] [--draft]
Out: src/game/Assets/Game/Models/Home/<name>.fbx, pictures in src/game/Temp/facade. Own work, free to share."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, A, T, pi, cos, sin, nz, unit, spline, eul, look, strip, candle, rope, shield
from homeware import leaf, pot, apple, loaf, mug, cushion, turned
MAKE = {}; GROUPS = {}
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
FLOWERS = ('ClothA', 'ClothB', 'Linen', 'ClothC')
def bloom(k, p, r, m):
    """a head of flowers: small balls round a point"""
    [k.ball(A(*p) + (cos(j * 2.4) * r * .7 * math.sqrt(j / 7), sin(j * 2.4) * r * .7 * math.sqrt(j / 7), r * (.5 - .5 * j / 7)), r * .42, m, 6, k.r.uniform(.3, 1)) for j in range(7)]
def bush(k, c, w, d, h, n, flowers=.5, size=.075, kinds=FLOWERS):
    """a low plant with leaves on all sides and flowers on top"""
    R = k.r
    for i in range(n):
        x, y = R.uniform(-w, w), R.uniform(-d, d); e = 1 - .5 * (x / w) ** 2; p = A(*c) + (x, y, h * e * R.uniform(.25, 1)); [leaf(k, p, R.uniform(0, T), size * R.uniform(.8, 1.4), size * .3, .8, 1.0, n=5) for _ in range(3)]
        if R.random() < flowers: k.tube([p - (0, 0, .05), p + (0, 0, .05)], .004, 'Leaf', 4); bloom(k, p + (0, 0, .06), size * .42, kinds[i % len(kinds)])
def barrel(k, at, r=.29, h=.8, rot=(0, 0, 0), lid=True):
    with k.at(at, rot):
        prof = [(r * .86, 0), (r * .93, h * .12), (r * 1.0, h * .35), (r * 1.02, h * .5), (r * 1.0, h * .65), (r * .93, h * .88), (r * .86, h), (r * .78, h), (r * .78, h * .95), (.001, h * .95)] if lid else [(r * .86, 0), (r * .95, h * .3), (r, h), (r * .9, h), (r * .86, h * .8), (.001, h * .8)]
        k.lathe(prof, m='Wood', n=40, g=.5, wob=lambda a, z: 1 - .02 * (np.abs(np.sin(a * 8)) < .12) + .006 * nz(np.stack([np.cos(a) * 5, np.sin(a) * 5, z * 6], -1), 3)); [k.ring((0, 0, h * z), r * q, .013, 'Iron', 40, 6, .5, flat=2.0) for z, q in ((.1, .935), (.3, 1.0), (.7, 1.0), (.9, .935))]
def crate(k, at, w=.6, d=.45, h=.34, yaw=0.0):
    with k.at(at, (0, 0, yaw)):
        for i in range(3):
            z = h * (.17 + .33 * i); [k.plank((-w / 2, s * d / 2, z), (w / 2, s * d / 2, z), h * .28, .02, up=(0, 1, 0)) for s in (-1, 1)]; [k.plank((s * w / 2, -d / 2, z), (s * w / 2, d / 2, z), h * .28, .02, up=(1, 0, 0)) for s in (-1, 1)]
        [k.beam((x * (w / 2 - .02), y * (d / 2 - .02), 0), (x * (w / 2 - .02), y * (d / 2 - .02), h), .035) for x in (-1, 1) for y in (-1, 1)]; k.box((0, 0, h * .3), (w - .04, d - .04, .02), 'Wood')
def sack(k, at, r=.2, h=.45, rot=(0, 0, 0), m='Linen'):
    with k.at(at, rot): k.lathe([(r * .7, 0), (r * 1.0, h * .12), (r * 1.05, h * .4), (r * .85, h * .7), (r * .35, h * .84), (r * .3, h * .88), (r * .55, h * .99), (r * .3, h * .95), (.001, h * .9)], m=m, n=26, wob=lambda a, z: 1 + (.03 + .1 * (z > h * .7)) * np.cos(a * 7 + z * 5) + .04 * nz(np.stack([np.cos(a) * 2, np.sin(a) * 2, z * 5], -1), 3)); k.ring((0, 0, h * .86), r * .34, .012, 'Bark', 16, 5)
def cloth(k, P, m, b=0.0): k.net(P, m, g=.45 + .3 * nz(P * 6, 2), b=b); k.net(P + (0, .006, 0), m, g=.4, flip=True, b=b)
# ---------------------------------------------------------------- on the wall
@piece('wall')
def window_box(k):
    """flower box under a window, 1.45 m wide"""
    k.limit = 14000; [k.beam((x, .0, .1), (x, -.26, .1), .06) for x in (-.5, .5)]; [k.tube([(x, -.02, -.0), (x, -.1, .02), (x, -.22, .1)], .02, 'Iron', 7, .5) for x in (-.5, .5)]
    [k.plank((-.72, y, .23), (.72, y, .23), .22, .025, up=(0, 1, 0)) for y in (-.05, -.29)]; [k.plank((x, -.05, .23), (x, -.29, .23), .22, .025, up=(1, 0, 0)) for x in (-.71, .71)]; k.box((0, -.17, .3), (1.4, .22, .03), 'Bark'); [k.ball((x, -.31, .23), .022, 'Iron', 8) for x in (-.5, 0, .5)]
    bush(k, (0, -.17, .3), .66, .1, .26, 46, .75, .085)
    for i in range(9): x = -.64 + .16 * i; v = spline([(x, -.27, .32), (x + .03, -.36, .28), (x - .02, -.36, .1 - .08 * (i % 3)), (x + .02, -.35, -.02 - .1 * (i % 3))], 9); k.low = -3; k.tube(v, .005, 'Leaf', 4); [leaf(k, p, k.r.uniform(0, T), .07, .022, .3, .7, n=4) for p in v[2:]]; bloom(k, v[-3], .03, FLOWERS[i % 4]) if i % 2 else None
@piece('wall')
def awning(k):
    """striped cloth on a wooden frame over a door, 2.7 m wide, 1.25 m deep"""
    k.limit = 12000; W = 1.35; y, z = -1.25, .28; [k.beam((x, 0, 1.0), (x, y, z + .02), .06) for x in (-W + .05, 0, W - .05)]; [k.beam((x, 0, .0), (x, y * .72, z + .22), .06) for x in (-W + .05, W - .05)]; k.beam((-W, y, z), (W, y, z), .06); k.beam((-W, -.03, 1.0), (W, -.03, 1.0), .07); [k.beam((x, -.03, -.05), (x, -.03, 1.0), .07) for x in (-W + .05, W - .05)]
    n = 10
    for i in range(n):
        x0, x1 = -W + 2 * W * i / n, -W + 2 * W * (i + 1) / n; u, v = np.meshgrid(np.linspace(0, 1, 7), np.linspace(0, 1, 13), indexing='ij'); X = x0 + (x1 - x0) * u; f = np.clip(v / .84, 0, 1); drop = np.clip((v - .84) / .16, 0, 1); sag = -.05 * np.sin(pi * f) * (1 + .3 * np.cos(X * 4.6)); Y = -.04 + (y - .02) * f - .02 * drop; Z = 1.06 + (z + .05 - 1.06) * f + sag - .2 * drop * (.55 + .45 * np.sin(pi * u) ** .6); cloth(k, np.stack([X, Y, Z], -1), 'ClothA' if i % 2 else 'Linen')
    k.low = -1
def signboard(k, f, m='Wood'):
    """an iron arm with a round board; f(k) puts the emblem on both sides"""
    k.limit = 9000; k.low = -1; k.block((0, -.03, 1.0), (.12, .06, .5), 'Iron', bev=.012, cell=.08, rough=.002); k.tube([(0, -.04, 1.16), (0, -1.05, 1.16)], .022, 'Iron', 9, .5); k.ball((0, -1.07, 1.16), .04, 'Iron', 10); k.tube(spline([(0, -.05, .82), (0, -.3, .84), (0, -.5, 1.0), (0, -.72, 1.14)], 14), .016, 'Iron', 8, .5); t = np.linspace(0, 1, 26); k.tube(np.stack([t * 0, -.3 + .13 * (1 - t * .8) * np.cos(t * 8), 1.03 + .1 * (1 - t * .8) * np.sin(t * 8)], 1), .011, 'Iron', 7, .5)
    [k.chain([(0, y, 1.14), (0, y, .9)], .07, .045, .008, k=6, n=12) for y in (-.42, -.92)]
    with k.at((0, -.67, .46), (0, 0, 90)):
        a = np.arange(48) * T / 48; k.net(np.stack([np.stack([np.cos(a) * r * .5, a * 0 + y, np.sin(a) * r * .46], 1) for r, y in ((.001, -.03), (.93, -.03), (1.0, -.02), (1.0, .02), (.93, .03), (.001, .03))], 1), m, True, g=.55, flip=True); k.ring((0, 0, 0), .47, .028, 'Iron', 48, 8, .6, eul((90, 0, 0))); [k.ball((q, 0, .42), .02, 'Iron', 8) for q in (-.25, .25)]
        for s in (0, 180):
            with k.at((0, 0, 0), (0, 0, s)): f(k)
def flat(k, pts, m='Gold', r=.022, closed=False): k.tube(np.stack([[p[0] for p in pts], [-.045] * len(pts), [p[1] for p in pts]], 1), r, m, 7, .7, closed=closed, flat=.7, up=(0, 1, 0))
def emblem_mug(k): k.lathe([(.13, 0), (.15, .02), (.14, .15), (.15, .3), (.12, .3), (.11, .2), (.001, .2)], (-.03, -.04, -.17), 'Copper', 22, .6); k.tube(spline([(.1, -.05, .08), (.24, -.05, .07), (.23, -.05, -.1), (.1, -.05, -.12)], 12), .022, 'Copper', 8, .7); [k.ball((-.12 + .06 * i, -.06, .15 + .02 * (i % 2)), .045, 'Linen', 10) for i in range(4)]
def emblem_spool(k): [k.lathe([(.14, 0), (.15, .02), (.14, .045), (.001, .045)], (0, -.04, z), 'Wood', 22, .9) for z in (-.2, .15)]; [k.ring((0, -.04, -.14 + .025 * i), .1, .014, 'ClothA', 22, 6, .3 + .06 * (i % 4)) for i in range(12)]; k.tube([(.16, -.07, .24), (-.18, -.08, -.22)], [.004, .009], 'Iron', 6, 1); flat(k, spline([(.1, -.1), (.2, -.16), (.14, -.24), (.02, -.24)], 10), 'ClothA', .009)
def emblem_shield(k): shield(k, (0, -.05, 0), .3, (90, 0, 0), 'ClothA'); [flat(k, [(-.24 * q, -.24), (.22 * q, .24)], 'Iron', .016) for q in (-1, 1)]
def emblem_bread(k): [loaf(k, (0, -.07, z), L, .07) for z, L in ((-.16, .4), (-.02, .34))]; k.ring((0, -.06, .16), .08, .032, 'Bread', 22, 9, .7, eul((90, 0, 0)))
def emblem_bow(k): flat(k, spline([(.02, -.3), (.16, -.2), (.2, 0), (.16, .2), (.02, .3)], 22), 'Copper', .02); flat(k, [(.02, -.3), (.02, .3)], 'Linen', .006); flat(k, [(-.24, 0), (.24, 0)], 'Wood', .012); k.tube([(-.24, -.045, 0), (-.33, -.045, 0)], [.04, .002], 'Iron', 6, 1)
def emblem_leaf(k): k.lathe([(.07, 0), (.08, .02), (.05, .05), (.12, .11), (.17, .24), (.15, .24), (.09, .12), (.001, .11)], (0, -.04, -.27), 'Copper', 24, .7); k.tube([(.02, -.05, -.06), (.16, -.06, .22)], [.03, .014], 'Copper', 8, .8); [flat(k, spline([(-.02, -.04), (-.08 - .05 * i, .08), (-.06 - .1 * i, .24 - .05 * i)], 8), 'Leaf', .03 - .006 * i) for i in range(3)]
def emblem_pick(k): flat(k, [(-.16, -.27), (.12, .2)], 'Wood', .022); flat(k, spline([(-.2, .16), (.02, .27), (.14, .2), (.27, .02)], 16), 'Iron', .03); k.lathe([(.07, 0), (.08, .02), (.06, .1), (.05, .14), (.001, .15)], (.18, -.05, -.25), 'Copper', 14)
def emblem_wheat(k): [(flat(k, spline([(.02 * q, -.28), (.05 * q, -.05), (.13 * q, .2)], 12), 'Gold', .010), [k.ball((q * (.055 + .028 * i) + s * .028, -.055, -.02 + .062 * i), (.018, .018, .034), 'Gold', 8) for i in range(5) for s in (-1, 1)]) for q in (-1, 0, 1)]; k.ring((0, -.05, -.1), .045, .014, 'ClothA', 16, 6, .6)
def emblem_anvil(k): k.beam((-.14, -.05, .03), (.18, -.05, .03), .09); [k.block((x, -.05, z), s, 'Iron', bev=.012, cell=.06, rough=.002) for x, z, s in ((.02, .03, (.30, .07, .11)), (.02, -.08, (.13, .06, .12)), (.02, -.17, (.26, .07, .07)))]; k.tube([(-.12, -.05, .05), (-.29, -.05, .07)], [.05, .008], 'Iron', 10, .5); flat(k, [(-.02, .12), (.2, .27)], 'Wood', .016); k.block((-.05, -.06, .12), (.14, .06, .07), 'Iron', bev=.01, cell=.05, rough=.002)
for _n, _f in dict(wheat=emblem_wheat, anvil=emblem_anvil, mug=emblem_mug, spool=emblem_spool, shield=emblem_shield, bread=emblem_bread, bow=emblem_bow, leaf=emblem_leaf, pick=emblem_pick).items():
    def _g(k, f=_f): signboard(k, f)
    _g.__name__ = 'sign_' + _n; piece('signs')(_g)
@piece('wall')
def rose_trellis(k):
    """a wooden grid with climbing roses, 1.7 m wide, 2.7 m high"""
    k.limit = 22000; R = k.r; [k.beam((x, -.05, 0), (x, -.05, 2.6), .045) for x in (-.8, -.27, .27, .8)]; [k.beam((-.85, -.09, z), (.85, -.09, z), .04) for z in (.35, .9, 1.45, 2.0, 2.5)]
    for i in range(9):
        x = R.uniform(-.7, .7); v = spline([(x * .3, -.12, 0), (x * .6, -.13, .6), (x + R.uniform(-.3, .3), -.13, 1.3), (x + R.uniform(-.25, .25), -.14, 1.9), (x * 1.1, -.15, R.uniform(2.2, 2.75))], 26); k.tube(v, np.linspace(.022, .005, 26), 'Bark', 6, .4); [leaf(k, p + (R.uniform(-.09, .09), -.03, 0), R.uniform(pi, T), R.uniform(.09, .14), .035, .5, .8, n=5) for p in v[2:] for _ in range(3)]; [bloom(k, p + (R.uniform(-.1, .1), -.07, 0), .05, ('ClothA', 'ClothA', 'Linen')[i % 3]) for p in v[5::4]]
@piece('wall')
def ladder(k):
    """leans against a wall, 3.6 m"""
    top = A(0, -.05, 3.45); [k.tube([(x, -.95, .0), (x * .9, top[1] - .02, top[2])], .035, 'Wood', 9) for x in (-.24, .24)]; [k.tube([(-.24 + .02, -.95 + .9 * t, 3.45 * t), (.24 - .02, -.95 + .9 * t, 3.45 * t)], .02, 'Wood', 7) for t in np.linspace(.07, .95, 11)]
# ---------------------------------------------------------------- in front of the house
@piece('yard')
def barrel_stack(k):
    """barrels, a crate of apples and sacks, 2 m wide"""
    k.limit = 16000; barrel(k, (-.66, .1, 0)); barrel(k, (-.05, .16, 0)); barrel(k, (-.36, .12, 1.09), rot=(0, 90, 8), r=.25, h=.7); crate(k, (.58, .05, 0), yaw=6); crate(k, (.6, .08, .35), .54, .42, .28, -8); R = k.r; [apple(k, (.6 + R.uniform(-.2, .2), .08 + R.uniform(-.14, .14), .57 + R.uniform(0, .07)), .045) for _ in range(26)]; sack(k, (.25, -.33, 0)); sack(k, (-.35, -.38, .0), .18, .4, (0, 0, 60)); sack(k, (1.02, -.2, 0), .19, .42, (0, 12, 0)); mug(k, (-.05, .1, .78), .045, .11, 'Clay', 40)
@piece('yard')
def market_crates(k):
    """pumpkins, cabbages and carrots, 1.9 m wide"""
    k.limit = 22000; R = k.r; crate(k, (-.6, .1, 0), .62, .5, .3, 5); crate(k, (.1, .14, 0), .62, .5, .3, -4); crate(k, (.72, .02, 0), .5, .45, .26, 12)
    pump = lambda c, r: (k.ball(c, (r, r, r * .74), 'Apple' if R.random() < .15 else 'Copper', 30, R.uniform(.5, 1), dent=lambda u: 1 - .1 * np.abs(np.cos(np.arctan2(u[..., 1], u[..., 0]) * 5)) ** .5 - .2 * np.exp(-((u[..., 2] - 1) / .2) ** 2)), k.tube(spline([A(*c) + (0, 0, r * .5), A(*c) + (.01, 0, r * .85), A(*c) + (.05, .01, r * 1.0)], 6), np.linspace(.03, .02, 6), 'Leaf', 6, .1)); [pump((-.6 + x, .1 + y, z), r) for x, y, z, r in ((-.16, .07, .3, .15), (.13, .1, .3, .14), (0, -.12, .32, .15), (.02, .05, .47, .13))]; [pump(c, r) for c, r in (((-.95, -.35, .15), .2), ((-.52, -.42, .12), .16))]
    for x, y, z in ((-.17, .08, .3), (.1, .12, .3), (.2, -.08, .29), (-.05, -.1, .31), (.03, .04, .45)):
        c = A(.1 + x, .14 + y, z); k.ball(c, .085, 'Leaf', 14, .9); [leaf(k, c - (0, 0, .06), j * 2.4, .15, .075, 1.5 - .06 * j, .7, g=.4 + .03 * j, n=6) for j in range(12)]
    for i in range(22): c = A(.72 + R.uniform(-.18, .18), .02 + R.uniform(-.08, .08), .24 + .06 * R.random()); a = R.uniform(-.3, .3) + (pi if i % 2 else 0); d = A(cos(a), sin(a), .1); k.tube([c - d * .1, c, c + d * .11], [.022, .018, .002], 'Apple' if i % 5 == 0 else 'Copper', 7, .9); [leaf(k, c - d * .1, a + pi + R.uniform(-.5, .5), .13, .016, .5, .5, n=4) for _ in range(4)]
@piece('yard')
def wheelbarrow(k):
    """an old barrow full of flowers"""
    k.limit = 20000; F.wheel(k, (0, -.78, .27), .27, (0, 0, 90)); [k.beam((x * .25, -.8, .27), (x * .36, .85, .52), .05) for x in (-1, 1)]; [k.beam((x * .33, .3, .42), (x * .36, .36, 0), .045) for x in (-1, 1)]; [k.plank((x * .33, -.42, .56), (x * .36, .42, .62), .3, .025, up=(1, 0, .3)) for x in (-1, 1)]; [k.plank((-.33, y, .57), (.33, y, .57), .3, .025, up=(0, 1, .2)) for y in (-.43, .42)]; [k.plank((x, -.42, .42), (x, .42, .46), .17, .02) for x in (-.24, -.08, .08, .24)]; k.box((0, 0, .62), (.6, .78, .04), 'Bark'); bush(k, (0, 0, .62), .29, .38, .3, 60, .8, .085)
@piece('yard')
def tree_tub(k):
    """a round clipped tree in half a barrel, 1.9 m high"""
    k.limit = 24000; R = k.r; barrel(k, (0, 0, 0), .36, .45, lid=False); k.ball((0, 0, .37), (.3, .3, .05), 'Bark', 14, .1); k.tube(spline([(0, 0, .36), (.02, .01, .7), (-.01, 0, 1.1), (0, 0, 1.4)], 10), .035, 'Bark', 8, .5); k.ball((0, 0, 1.42), .36, 'Leaf', 16, .1)
    for i in range(300): t = math.acos(1 - 2 * (i + .5) / 300); a = i * 2.4; d = A(sin(t) * cos(a), sin(t) * sin(a), cos(t)); leaf(k, A(0, 0, 1.42) + d * .36, a + R.uniform(-.5, .5), .12, .034, .4 + d[2], .6, n=4)
    [apple(k, A(0, 0, 1.42) + unit(A(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))) * .43, .038) for _ in range(12)]; bush(k, (0, 0, .4), .26, .26, .12, 22, .9, .06)
@piece('yard')
def house_bench(k):
    """bench with two cushions, 1.7 m"""
    [k.plank((-.85, y, .45), (.85, y, .45), .15, .04) for y in (-.32, -.16)]; [k.beam((x, y, 0), (x, y, .43), .07) for x in (-.7, .7) for y in (-.36, -.1)]; [k.plank((-.85, -.03, z), (.85, .02, z + .01), .13, .03, up=(0, 1, 0)) for z in (.68, .86)]; [k.beam((x, -.06, .4), (x, .0, .98), .06) for x in (-.7, .7)]; cushion(k, (-.45, -.22, .54), .42, .36, .12, 'ClothA', (0, 0, 8)); cushion(k, (-.05, -.12, .66), .4, .36, .12, 'ClothB', (62, 0, -6)); pot(k, (.55, -.22, .47), .11, .17); [leaf(k, (.55, -.22, .6), i * 2.4, .2, .03, 1.3 - .04 * i, 1) for i in range(16)]; [bloom(k, (.55 + cos(i * 2.1) * .08, -.22 + sin(i * 2.1) * .08, .78), .035, 'Linen') for i in range(5)]
def shirt(k, x, y, z, m, w=.42, h=.55, seed=0):
    u, v = np.meshgrid(np.linspace(-1, 1, 17), np.linspace(0, 1, 13), indexing='ij'); wd = np.where(v < .3, 1.0, .62) * w; P = np.stack([x + u * wd * .5 * (1 + .04 * np.sin(v * 9)), y + .035 * np.sin(u * 6 + seed) * v + .05 * v * np.sin(seed), z - v * h + .02 * np.abs(u) * (v < .1) - .16 * np.clip(np.abs(u) - .6, 0, 1) * (v < .3)], -1); cloth(k, P, m)
@piece('yard')
def washing_line(k):
    """two poles and the washing, 4.2 m wide"""
    k.limit = 12000; [(k.beam((x, 0, 0), (x, 0, 2.15), .08), k.beam((x, -.28, 2.02), (x, .28, 2.02), .06)) for x in (-2.05, 2.05)]
    for y, s in ((-.22, 0), (.22, 3)): rope(k, spline([(-2.05, y, 2.05), (0, y, 1.88), (2.05, y, 2.05)], 20), .01, n=90); L = lambda x: 2.05 - .17 * (1 - (x / 2.05) ** 2); [shirt(k, x, y, L(x), m, w, h, i + s) if w < .6 else cloth(k, (lambda u, v: np.stack([x + u * w * .5, y + .05 * np.sin(u * 7 + i) * v, L(x) - v * h], -1))(*np.meshgrid(np.linspace(-1, 1, 21), np.linspace(0, 1, 9), indexing='ij')), m) for i, (x, m, w, h) in enumerate(((-1.45, 'Linen', .8, .9), (-.65, 'ClothA', .45, .6), (.0, 'ClothC', .45, .62), (.95, 'Linen', .95, .8)) if s == 0 else ((-1.3, 'ClothB', .45, .6), (-.35, 'Linen', .9, .85), (.65, 'ClothD', .42, .5), (1.4, 'ClothA', .7, .75)))]
# ---------------------------------------------------------------- roofs and between the houses
@piece('roof')
def weather_vane(k):
    """a copper cock on an iron rod, 1.7 m"""
    k.tube([(0, 0, 0), (0, 0, 1.25)], [.03, .014], 'Iron', 8, .5); k.ball((0, 0, .62), .055, 'Copper', 12, .8); [(k.tube([-d * .42 + (0, 0, .8), d * .42 + (0, 0, .8)], .011, 'Iron', 6, .5), k.ball(d * .42 + (0, 0, .8), .03, 'Copper', 8)) for d in (A(1, 0, 0), A(0, 1, 0))]; k.tube([(-.55, 0, 1.12), (.5, 0, 1.12)], .013, 'Iron', 6, .5); k.tube([(-.55, 0, 1.12), (-.72, 0, 1.12)], [.07, .002], 'Copper', 5, .8)
    out = spline([(-.3, 1.3), (-.4, 1.34), (-.34, 1.43), (-.24, 1.47), (-.17, 1.36), (-.05, 1.28), (.12, 1.3), (.22, 1.44), (.36, 1.56), (.5, 1.5), (.52, 1.34), (.4, 1.2), (.22, 1.16), (.05, 1.13), (-.14, 1.16), (-.24, 1.23)], 60); c = A(.02, 1.3); k.net(np.stack([np.stack([c[0] + (out[:, 0] - c[0]) * f, out[:, 0] * 0 + y, c[1] + (out[:, 1] - c[1]) * f], 1) for f, y in ((.001, -.035), (.8, -.03), (1, 0), (.8, .03), (.001, .035))], 1), 'Copper', True, g=.75); [k.ball((-.3 + .045 * i, 0, 1.49 + .02 * (i % 2)), .035, 'ClothA', 8) for i in range(4)]
@piece('roof')
def stork_nest(k):
    """a wide nest of sticks for a chimney, a stork stands in it, 1.9 m high"""
    k.limit = 16000; R = k.r
    for i in range(170): a = R.uniform(0, T); r = R.uniform(.38, .68); z = R.uniform(0, .32); d = a + pi / 2 + R.uniform(-.5, .5); c = A(cos(a) * r, sin(a) * r, z); L = R.uniform(.2, .42); k.tube([c - A(cos(d), sin(d), R.uniform(-.2, .2)) * L, c + A(cos(d), sin(d), R.uniform(-.2, .2)) * L], [.012, .005], 'Bark', 4, R.random())
    k.lathe([(.5, .0), (.62, .16), (.55, .28), (.34, .2), (.001, .16)], m='Bark', n=22, g=.2, wob=lambda a, z: 1 + .08 * np.cos(a * 9 + z * 20)); [k.tube([(x, 0, .18), (x * .8, .02, .5), (x * .6, 0, .82)], .014, 'Apple', 6) for x in (-.07, .07)]
    k.ball((0, .06, .98), (.17, .33, .17), 'Linen', 18, .8, rot=(-14, 0, 0)); [k.ball((x * .13, .16, 1.0), (.05, .28, .12), 'Iron', 12, .3, rot=(-20, 0, 0)) for x in (-1, 1)]; n = spline([(0, -.18, 1.08), (0, -.3, 1.25), (0, -.26, 1.45), (0, -.3, 1.62)], 14); k.tube(n, np.interp(np.linspace(0, 1, 14), [0, .4, 1], [.1, .05, .045]), 'Linen', 10, .8); k.ball((0, -.33, 1.64), (.06, .085, .058), 'Linen', 12, .8); k.tube([(0, -.39, 1.64), (0, -.72, 1.56)], [.026, .003], 'Apple', 7, .8); [k.ball((x * .05, -.36, 1.66), .011, 'Void', 6) for x in (-1, 1)]
@piece('roof')
def cat_asleep(k):
    """a cat rolled up in the sun, 0.5 m"""
    t = np.linspace(0, 1, 26); a = t * T * .78; r = .16; k.tube(np.stack([np.cos(a) * r, np.sin(a) * r, .085 + .015 * np.sin(t * pi)], 1), np.interp(t, [0, .12, .4, .75, 1], [.05, .085, .1, .1, .055]), 'Clay', 14, .7); k.ball((.17, -.09, .09), (.075, .085, .065), 'Clay', 16, .8); [k.tube([(.17 + x * .045, -.075, .13), (.17 + x * .055, -.07, .2)], [.028, .002], 'Clay', 5, .6) for x in (-1, 1)]; k.ball((.17, -.165, .075), (.03, .03, .024), 'Linen', 10); k.tube(spline([(-.02, -.16, .05), (.08, -.2, .035), (.2, -.2, .03), (.28, -.12, .03)], 14), np.linspace(.035, .018, 14), 'Clay', 8, .3); k.net(np.stack([np.stack([np.cos(q) * r * f, np.sin(q) * r * f, q * 0 + .1], 1) for q in [np.linspace(0, T, 20)] for f in (.01, .8)], 1), 'Clay', g=.4)
@piece('roof')
def pennants(k):
    """a rope with flags, 10 m long, hangs through by 0.9 m; ends at z = 0 (middle = lowest)"""
    k.limit = 9000; k.low = -2; f = lambda x: .9 * (x / 5) ** 2; x = np.linspace(-5, 5, 40); rope(k, np.stack([x, x * 0, f(x)], 1), .012, n=150)
    for i in range(23): c = -4.75 + .43 * i; u, v = np.meshgrid(np.linspace(-1, 1, 5), np.linspace(0, 1, 7), indexing='ij'); X = c + u * .15 * (1 - v * .97); cloth(k, np.stack([X, .05 * np.sin(v * 3 + i) * v, f(c + u * .15) - .4 * v], -1), ('ClothA', 'Linen', 'ClothB', 'ClothC', 'ClothD')[i % 5])
if __name__ == '__main__':
    G = F.GAME; F.main(MAKE, GROUPS, os.path.join(G, 'Assets', 'Game', 'Models', 'Home'), os.path.join(G, 'Temp', 'facade'), dict(wall=(7, 3), signs=(8.5, .8), yard=(10, .6), roof=(12, 1)), .45, 10000)
