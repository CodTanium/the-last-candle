"""The auction stage, the trunk of the train trader, the gate of tomorrow, statues and artifacts (Blender 5.3, no window). Kit and materials: fortress.py, homeware.py, facade.py, farm.py.
Metres, front = -Y, ground at z = 0.     blender -b -P tools/blender/realm.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Realm/<name>.fbx, pictures in src/game/Temp/realm. Own work, free to share."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, A, T, pi, cos, sin, rad, nz, unit, spline, eul, candle, rope, flame, wheel, sword, skull
from homeware import turned, jar
import facade as D
import farm as W
A = lambda p, *_: np.array(p, float); lantern = W.lantern
MAKE = {}; GROUPS = {}
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
def gear(k, c, r, n, t, m, turn, hub='Gold', spokes=5):
    """a toothed wheel lying in its own XY plane"""
    with k.at(c, turn=turn): k.ring((0, 0, 0), r * .86, r * .10, m, 40, 6, flat=t / (r * .2)); [k.box((cos(a) * r, sin(a) * r, 0), (r * .16, r * .15, t), m, (0, 0, math.degrees(a))) for a in np.arange(n) * T / n]; [k.beam((0, 0, 0), (cos(a) * r * .82, sin(a) * r * .82, 0), r * .11, t * .6, m) for a in np.arange(spokes) * T / spokes]; k.lathe([(.001, -t * .8), (r * .2, -t * .8), (r * .2, t * .8), (.001, t * .8)], m=hub, n=14)

# ---------------------------------------------------------------- the market
@piece('market')
def ah_stage(k):
    """the auction stage: two steps up, a desk with the hammer, the board with today's lots, a scale, crates and two lamps"""
    k.box((0, .2, .22), (4.4, 2.6, .40), 'Bark', g=.3); [k.plank((-2.2 + .275 * i + .137, -1.12, .45), (-2.2 + .275 * i + .137, 1.52, .45), .262, .06, 'Wood', g=k.r.uniform(.3, .95)) for i in range(16)]; [k.plank((-2.25, -1.13, z), (2.25, -1.13, z), .19, .05, 'Wood', up=(0, 1, 0), g=k.r.uniform(.3, .8)) for z in (.12, .33)]; k.box((-1.35, -1.38, .13), (1.1, .5, .24), 'Bark', g=.6); k.plank((-1.92, -1.38, .26), (-.78, -1.38, .26), .5, .05, 'Wood')
    # the desk, seen from the front as a shield of dark wood with a gold coin
    k.box((.35, -.55, .98), (1.05, .55, 1.0), 'Wood', g=.25); [k.beam((.35 + s * .55, y, .48), (.35 + s * .55, y, 1.5), .10, m='Bark') for s in (-1, 1) for y in (-.82, -.28)]; k.plank((-.32, -.60, 1.53), (1.02, -.60, 1.53), .78, .07, 'Bark'); k.lathe([(.27, 0), (.28, .03), (.23, .05), (.21, .03), (.001, .03)], (.35, -.83, 1.0), 'Gold', 32, rot=(90, 0, 0)); candle(k, (.35, -.90, .885), .035, .14, True, 3)
    with k.at((.62, -.66, 1.61), (0, 0, 28)): k.lathe([(.085, -.14), (.10, -.12), (.075, -.08), (.075, .08), (.10, .12), (.085, .14), (.001, .14)], (0, 0, .09), 'Wood', 18, rot=(0, 90, 0)); k.lathe([(.001, -.14), (.085, -.14)], (0, 0, .09), 'Wood', 18, rot=(0, 90, 0)); k.tube([(0, 0, .09), (0, -.42, .05)], [.020, .028], 'Wood', 9); k.lathe([(.13, 0), (.14, .03), (.001, .035)], (0, .24, -.04), 'Bark', 20)
    k.box((.08, -.62, 1.60), (.42, .32, .05), 'Leather', (8, 0, 0)); k.box((.08, -.63, 1.63), (.38, .29, .02), 'Paper', (8, 0, 0))
    # the board
    [k.beam((s * 1.55, 1.25, .4), (s * 1.55, 1.25, 3.55), .15, m='Bark') for s in (-1, 1)]; k.box((0, 1.27, 2.35), (3.0, .07, 1.75), 'Wood', g=.2); k.box((0, 1.22, 2.35), (2.8, .05, 1.55), 'Slate', g=.1); [k.beam((-1.42, 1.18, z), (1.42, 1.18, z), .07, .05, 'Bark') for z in (1.52, 3.18)]; [W.shingles(k, 3.7, 1.25 + s * .52, 3.45, 1.25, 3.85, 'RoofRed', .2, .24) for s in (-1, 1)]
    for r in range(5): z = 2.92 - .27 * r; k.beam((-1.25, 1.185, z), (-.35 + .12 * (r % 3), 1.185, z), .025, .008, 'Linen'); [k.beam((x, 1.185, z), (x + w, 1.185, z), .025, .008, 'Linen') for x, w in ((.15, .28), (.62, .2))]; k.lathe([(.05, 0), (.001, .012)], (1.15, 1.19, z), 'Gold', 12, rot=(90, 0, 0))
    [k.box((x, 1.17, z), (.26, .012, .33), 'Paper', (0, q, 0), g=.8) for x, z, q in ((-1.6, 2.4, 4), (1.62, 2.75, -5), (1.6, 2.2, 3))]; [lantern(k, (s * 1.55, 1.05, 2.95)) for s in (-1, 1)]
    # what goes under the hammer today
    D.crate(k, (-1.7, .55, .48), .75, .55, .5, 8); D.crate(k, (-1.55, .62, .98), .5, .4, .36, -12); sword(k, (-1.0, .9, .52), 1.15, (-14, 6, 0)); jar(k, (1.75, .7, .48), .2, .55, 'Clay'); jar(k, (1.35, .85, .48), .14, .36, 'ClothD'); k.lathe([(.25, 0), (.33, .16), (.31, .17), (.23, .02), (.001, .02)], (1.72, -.35, .48), 'Straw', 22); [k.gem((1.72 + cos(i * 2.4) * .17 * math.sqrt(i / 9), -.35 + sin(i * 2.4) * .17 * math.sqrt(i / 9), .66), .055, ('Ruby', 'Sapphire', 'Emerald')[i % 3], 7) for i in range(9)]
    k.lathe([(.13, 0), (.04, .04), (.028, .5), (.05, .52)], (-.35, -.35, 1.57), 'Gold', 14); k.box((-.62, .2, .95), (.02, .02, .02), 'Gold'); k.tube([(-.68, -.35, 2.10), (-.02, -.35, 2.02)], .014, 'Gold', 6); [(k.lathe([(.001, 0), (.10, .02), (.12, .05), (.001, .02)], (x, -.35, z), 'Gold', 16), [k.tube([(x + cos(a) * .11, -.35 + sin(a) * .11, z + .05), (x, -.35, z + .32)], .004, 'Gold', 3) for a in (0, 2.1, 4.2)]) for x, z in ((-.68, 1.78), (-.02, 1.70))]
@piece('market')
def tr_trunk(k):
    """a cabin trunk that stands open like a book, full of small things nobody else has, and a folding table with a dark cloth"""
    for s in (-1, 1):
        with k.at((s * .04, .25, 0), (0, 0, s * 28)):
            c = s * .45; k.box((c, .22, .78), (.86, .05, 1.5), 'Leather', g=.3); [k.box((c + q * .42, .02, .78), (.05, .44, 1.5), 'Leather', g=.4) for q in (-1, 1)]; [k.box((c, .02, z), (.88, .44, .05), 'Leather', g=.5) for z in (.05, 1.53)]; [k.box((c + q * .42, .02, z), (.08, .47, .10), 'Gold', g=.6) for q in (-1, 1) for z in (.06, 1.52)]; k.box((c, .19, .78), (.76, .02, 1.4), 'ClothA', g=.25)
            if s < 0: [(k.box((c, .02, .2 + .24 * i), (.76, .38, .21), 'Wood', g=.3 + .1 * i), k.ball((c, -.19, .2 + .24 * i), .022, 'Gold', 8)) for i in range(3)]; k.box((c, .02, .86), (.78, .38, .03), 'Bark'); jar(k, (c - .2, 0, .88), .08, .22, 'ClothD'); W.lantern(k, (c + .1, 0, .88), .9); k.gem((c + .28, -.02, .98), .07, 'Sapphire', 7)
            else: k.tube([(c - .38, .04, 1.36), (c + .38, .04, 1.36)], .014, 'Gold', 6); P = np.stack([np.stack([c - .28 + .3 * u + .02 * np.sin(np.linspace(0, 9, 9) + u * 5), .04 + .05 * np.cos(np.linspace(0, 7, 9) + u * 9), 1.34 - np.linspace(0, .9, 9)], 1) for u in np.linspace(0, 1, 9)]); D.cloth(k, P, 'ClothB'); P = P + (.36, .02, 0); D.cloth(k, P, 'ClothC'); k.box((c, .02, .22), (.6, .34, .28), 'Wood', g=.8)
    for x, z, m, q in ((-.7, 1.2, 'Paper', 12), (.72, .9, 'ClothC', -9), (.5, 1.25, 'Paper', 6)): pass
    # the table in front
    [k.beam((-.55 + x * .5 - .1, -1.05 + y, 0), (-.55 + (1 - x) * .5 + .4, -1.05 + y, .82), .045, m='Bark') for x in (0, 1) for y in (0, .45)]; k.box((-.15, -.82, .84), (1.25, .62, .04), 'Wood')
    v = np.linspace(0, 1, 7); [D.cloth(k, np.stack([np.stack([-.80 + 1.3 * u + 0 * v, -1.145 - .025 * np.sin(u * 40) * v, .865 - .34 * v - .03 * np.sin(u * 31) * v], 1) for u in np.linspace(0, 1, 26)]), 'ClothB')]; k.box((-.15, -.83, .868), (1.30, .64, .012), 'ClothB', g=.4); k.lathe([(.075, 0), (.02, .03), (.014, .16), (.05, .20)], (-.6, -.8, .875), 'Gold', 14); k.ball((-.6, -.8, 1.13), .075, 'Sapphire', 18); k.coins(A([(.3 + k.r.uniform(-.09, .09), -.92 + k.r.uniform(-.07, .07), .88 + .007 * i) for i in range(16)]), A([(0, 0, 1.)] * 16), .03); k.box((-.2, -.86, .90), (.3, .22, .05), 'Leather', (0, 0, 12)); k.ring((-.2, -.86, .95), .035, .009, 'Gold', 18, 7); k.gem((-.2, -.895, .955), .018, 'Ruby', 6); k.box((.3, -.68, .93), (.16, .12, .12), 'Wood', (0, 0, -15), g=.9)

# ---------------------------------------------------------------- the gate of tomorrow
@piece('gate')
def gate_tomorrow(k):
    """a fifth gate next to the candle: a clock without hands. Marble ring, a golden ring with twelve hours, nine seats for nine lights, wheels that wait, and an iris of nine blades that is not yet open. The middle is at z = 2.75, free radius 1.65"""
    C = 2.75; [k.block((0, 0, z), (w, d, h), 'Trim', chip=.6) for w, d, h, z in ((6.2, 3.0, .22, .11), (5.0, 2.3, .22, .33))]; [k.block((s * 2.3, 0, .82), (1.05, 1.15, .78), 'Marble', chip=.5) for s in (-1, 1)]; [k.block((s * 2.3, 0, 1.27), (1.22, 1.3, .14), 'Trim', chip=.4) for s in (-1, 1)]
    n = 24
    for i in range(n):
        a = (i + .5) * T / n; q = 2.36
        k.block((cos(a) * q, 0, C + sin(a) * q), (.60, .74 + .08 * (i % 2), .60), 'Marble' if i % 2 else 'Trim', (0, -math.degrees(a), 0), chip=.5, wear=.4)
    R = eul((90, 0, 0)); k.ring((0, -.40, C), 2.06, .055, 'Gold', 72, 10, turn=R); k.ring((0, -.42, C), 2.60, .05, 'Gold', 72, 10, turn=R); k.ring((0, 0, C), 1.90, .12, 'Copper', 72, 10, turn=R)
    for i in range(12): a = i * T / 12; c = A((cos(a) * 2.33, -.43, C + sin(a) * 2.33)); k.box(c, (.32 if i % 3 == 0 else .20, .05, .055), 'Gold', (0, -math.degrees(a), 0)); i % 3 == 0 and k.gem(c + (0, -.05, 0), .085, 'Sapphire', 8, turn=R)
    # nine seats for nine lights on the outer edge
    for i in range(9):
        a = rad(18 + 144 * i / 8); c = A((cos(a) * 2.80, 0, C + sin(a) * 2.80))
        with k.at(c, (0, 90 - math.degrees(a), 0)): k.lathe([(.16, -.06), (.17, .02), (.09, .05), (.13, .10), (.14, .13), (.001, .11)], m='Gold', n=16); candle(k, (0, 0, .11), .055, .20 + .05 * (i % 3), i != 8, 3)
    # the iris: nine blades, a dark star is left open in the middle
    for i in range(9): a = i * T / 9; p = [(cos(a + q) * r, .05 + .012 * i, C + sin(a + q) * r) for q, r in ((0, 1.86), (.42, 1.84), (.80, 1.80), (1.20, 1.10), (1.95, .42), (1.15, .50), (.35, .95))]; k.add(A(p + [A(x) + (0, .03, 0) for x in p]), [tuple(range(6, -1, -1)), tuple(range(7, 14))] + [(j, (j + 1) % 7, 7 + (j + 1) % 7, 7 + j) for j in range(7)], 'Copper', .25 + .08 * i, .2, False); k.tube([p[0], p[6], p[5], p[4]], .016, 'Gold', 5); k.ball(p[1], (.05, .03, .05), 'Gold', 9)
    k.ball((0, .14, C), (.46, .04, .46), 'GlassMoon', 24)
    # the wheels that would open it
    gear(k, (-2.62, -.62, 1.98), .52, 16, .10, 'Copper', R); gear(k, (-2.05, -.66, 1.42), .30, 10, .09, 'Gold', R, 'Copper', 4); gear(k, (2.66, -.62, 1.94), .44, 14, .10, 'Gold', R, 'Copper'); gear(k, (2.12, -.66, 1.46), .33, 11, .09, 'Copper', R); [k.tube([(s * 2.5, -.55, 1.3), (s * 2.5, -.2, 1.3)], .05, 'Iron', 8) for s in (-1, 1)]
    k.block((0, -1.42, .62), (1.5, .16, .42), 'Marble', (-18, 0, 0), chip=.3); [k.beam((-.55, -1.51 + .02 * i, .70 - .09 * i), (.55 - .2 * (i % 2), -1.51 + .02 * i, .70 - .09 * i), .02, .01, 'Gold') for i in range(3)]

# ---------------------------------------------------------------- statues: people carved in one stone
def plinth(k, w=1.3, h=.7, m='Stone'): k.block((0, 0, .10), (w * 1.28, w * 1.28, .2), 'Trim', chip=.8); k.block((0, 0, .2 + h / 2), (w, w, h), m, chip=.8); k.block((0, 0, .27 + h), (w * 1.16, w * 1.16, .14), 'Trim', chip=.7); k.box((0, -w / 2 - .012, .2 + h * .5), (w * .62, .03, h * .42), 'Copper', g=.3); [k.beam((-w * .22, -w / 2 - .035, .2 + h * (.6 - .1 * i)), (w * (.22 - .07 * (i % 2)), -w / 2 - .035, .2 + h * (.6 - .1 * i)), .018, .008, 'Gold') for i in range(3)]; return .34 + h
def folds(n, deep, z1, z0=0.0, seed=0):
    """cloth that hangs: deep folds at the hem, none at the shoulders"""
    def f(p, nn): a = np.arctan2(p[:, 1], p[:, 0]); w = np.clip((z1 - p[:, 2]) / (z1 - z0), 0, 1); return deep * w * np.sin(a * n + 1.6 * np.sin(p[:, 2] * 3 + seed)) * (np.abs(nn[:, 2]) < .85) + .010 * nz(p * 9, 3)
    return f
def body(q, m, hem=.42, waist=.21, chest=.27, h=1.55, lean=0.0): q.lathe([(.001, 0), (hem, 0), (hem * .92, .12), (hem * .68, h * .42), (waist, h * .62), (chest, h * .84), (chest * .86, h * .95), (.10, h * 1.03), (.09, h * 1.12), (.001, h * 1.13)], m=m, n=36)
def head(q, c, m, r=.115): c = A(c); q.ball(c, (r * .84, r, r * 1.14), m, 20); q.ball(c + (0, -r * .74, -r * .28), (r * .50, r * .36, r * .52), m, 14); q.ball(c + (0, -r * 1.02, -r * .02), (r * .13, r * .24, r * .26), m, 10); q.ball(c + (0, -r * .84, r * .26), (r * .62, r * .2, r * .11), m, 12); q.tube([c - (0, -.01, r * .8), c - (0, -.02, r * 1.9)], r * .48, m, 12)
def limb(q, pts, r0, r1, m): p = spline([A(x) for x in pts], 14); q.tube(p, np.linspace(r0, r1, len(p)), m, 14)
def hand(q, c, m, s=1.0): q.ball(c, (.055 * s, .05 * s, .06 * s), m, 12)
def hood(q, c, m, r=.17): c = A(c); P = [(r * 1.02, -.20), (r * 1.10, -.02), (r * 1.0, .12), (r * .62, .22), (.001, .27)]; q.lathe(P, c, m, 28); q.lathe([(.36, -.36), (.30, -.24), (r * 1.05, -.12)], c, m, 28)
def statue(k, z, fill, deep=.03, n=11, top=1.5, m='Marble', vox=.020, tris=16000, size=1.35, rot=0):
    with k.at((0, 0, z), (0, 0, rot), size): k.sculpt(lambda q: fill(q, m), vox, m, tris, 2, folds(n, deep, top), g=.6)
@piece('statues')
def st_warden(k):
    """the first warden: on one knee, both hands on the sword, a candle burns on the blade's cross"""
    z = plinth(k, 1.45, .55)
    def f(q, m): limb(q, [(-.20, .05, .72), (-.24, -.38, .66), (-.22, -.42, .30), (-.22, -.44, .04)], .17, .10, m); q.ball((-.22, -.52, .05), (.10, .19, .06), m, 12); limb(q, [(.20, .08, .70), (.24, -.12, .28), (.23, .10, .12), (.24, .48, .08)], .18, .09, m); q.lathe([(.001, .52), (.26, .55), (.22, .78), (.30, 1.10), (.27, 1.26), (.10, 1.36), (.09, 1.45), (.001, 1.47)], (0, .04, 0), m, 28); [q.ball((s * .33, .02, 1.22), (.16, .16, .13), m, 16) for s in (-1, 1)]; [limb(q, [(s * .36, .02, 1.18), (s * .40, -.18, .92), (s * .20, -.42, .98), (0, -.52, 1.02)], .10, .06, m) for s in (-1, 1)]; head(q, (0, -.05, 1.52), m, .125); q.lathe([(.145, -.03), (.15, .06), (.11, .14), (.001, .17)], (0, -.04, 1.52), m, 22); P = np.stack([np.stack([x + 0 * np.linspace(0, 1, 9), .24 + .30 * np.linspace(0, 1, 9) ** 1.4 + .03 * np.sin(x * 22), 1.24 - 1.2 * np.linspace(0, 1, 9)], 1) for x in np.linspace(-.36, .36, 15)]); q.net(P, m); q.net(P + (0, .07, 0), m, flip=True); hand(q, (0, -.52, 1.04), m, 1.5)
    statue(k, z, f, .012, 7, 1.0); s = 1.35; k.box((0, -.72, z + .72), (.085, .03, 1.44), 'Steel', g=.8); k.box((0, -.72, z + 1.42), (.62, .07, .07), 'Gold'); k.tube([(0, -.72, z + 1.42), (0, -.72, z + 1.72)], .03, 'Leather', 8); [candle(k, (x, -.72, z + 1.455), .035, h, True, 3) for x, h in ((-.24, .16), (.24, .11))]
@piece('statues')
def st_ferryman(k):
    """the ferryman: a hooded man with an oar and a bell, no face under the hood"""
    z = plinth(k, 1.25, .5)
    def f(q, m): body(q, m, .40, .22, .27, 1.55); hood(q, (0, -.02, 1.70), m); q.ball((0, -.02, 1.66), .13, m, 14); limb(q, [(.26, 0, 1.38), (.42, -.12, 1.18), (.44, -.34, 1.22)], .11, .085, m); hand(q, (.44, -.38, 1.24), m, 1.2); limb(q, [(-.26, 0, 1.38), (-.40, -.08, 1.10), (-.36, -.34, .92)], .11, .10, m); hand(q, (-.35, -.38, .92), m, 1.1); [q.lathe([(.10, 0), (.16, -.26), (.14, -.27), (.001, -.1)], (x, y, zz), m, 16, rot=(rx, 0, 0)) for x, y, zz, rx in ((.44, -.24, 1.24, 20), (-.37, -.24, .98, 24))]
    statue(k, z, f, .034, 12, 1.45); s = 1.35; k.ball((0, -.245, z + 1.665 * s), (.14, .05, .19), 'Void', 16); k.tube([(.60, -.56, z), (.60, -.56, z + 3.0)], .035, 'Wood', 10); k.box((.60, -.56, z + 3.28), (.26, .05, .75), 'Wood', g=.6); k.tube([(-.47, -.56, z + 1.22), (-.47, -.56, z + 1.02)], .012, 'Iron', 6); k.lathe([(.15, 0), (.12, .06), (.09, .16), (.04, .21), (.001, .22)], (-.47, -.56, z + .80), 'Copper', 20); k.ball((-.47, -.56, z + .80), .03, 'Iron', 8)
@piece('statues')
def st_queen(k):
    """the queen of the empty throne: her crown is broken, she holds a small flame against her chest"""
    z = plinth(k, 1.35, .6)
    def f(q, m): body(q, m, .50, .17, .235, 1.60); head(q, (0, -.02, 1.90), m, .115); limb(q, [(0, .06, 1.98), (.02, .16, 1.75), (-.02, .20, 1.40), (.04, .22, 1.05)], .10, .05, m); q.ball((0, .06, 1.95), (.12, .12, .14), m, 16); [limb(q, [(s * .24, 0, 1.46), (s * .34, -.06, 1.18), (s * .16, -.25, 1.22), (s * .05, -.30, 1.30)], .085, .045, m) for s in (-1, 1)]; [hand(q, (s * .055, -.31, 1.32), m, .9) for s in (-1, 1)]; q.lathe([(.001, 1.36), (.33, 1.36), (.30, 1.46), (.16, 1.60), (.13, 1.72), (.10, 1.76), (.001, 1.76)], (0, .02, 0), m, 28)
    statue(k, z, f, .042, 14, 1.35); s = 1.35; c = A((0, -.02 * s, z + 2.00 * s)); [k.tube([c + (cos(a) * .165, sin(a) * .165, 0), c + (cos(a) * .20, sin(a) * .20, .22 if i % 2 else .14)], [.02, .004], 'Gold', 6) for i, a in enumerate(np.arange(10) * T / 13 + .9)]; t = np.linspace(.8, .8 + T * .78, 30); k.tube(np.stack([c[0] + np.cos(t) * .168, c[1] + np.sin(t) * .168, c[2] + 0 * t], 1), .022, 'Gold', 7); flame(k, (0, -.31 * s, z + 1.36 * s), .20); k.ball((0, -.31 * s, z + 1.36 * s), .05, 'Wax', 10)
@piece('statues')
def st_twins(k):
    """day and night: two sisters back to back, one holds a sun of gold, the other a moon"""
    z = plinth(k, 1.4, .55)
    def one(q, m, y): 
        s = 1 if y < 0 else -1; q.lathe([(.001, 0), (.36, 0), (.32, .2), (.24, .7), (.155, 1.0), (.21, 1.28), (.18, 1.42), (.08, 1.54), (.075, 1.66)], (0, y, 0), m, 30); c = A((0, y - .02 * s, 1.76)); q.ball(c, (.095, .11, .13), m, 18); q.ball(c - (0, s * .08, .03), (.05, .04, .06), m, 12); q.ball(c - (0, s * .11, 0), (.014, .026, .03), m, 8); q.ball(c + (0, s * .05, .04), (.12, .10, .13), m, 14)
        [limb(q, [(x * .20, y, 1.36), (x * .36, y - s * .10, 1.62), (x * .27, y - s * .16, 1.98), (x * .12, y - s * .15, 2.16)], .075, .04, m) for x in (-1, 1)]; [hand(q, (x * .10, y - s * .15, 2.18), m, .8) for x in (-1, 1)]
    statue(k, z, lambda q, m: (one(q, m, -.20), one(q, m, .20)), .030, 13, 1.25, tris=20000); s = 1.35; y = -.35 * s; h = z + 2.36 * s
    k.ball((0, y, h), .19, 'Gold', 20); [k.tube([(cos(a) * .22, y, h + sin(a) * .22), (cos(a) * (.40 if i % 2 else .33), y, h + sin(a) * (.40 if i % 2 else .33))], [.035, .004], 'Gold', 6) for i, a in enumerate(np.arange(12) * T / 12)]
    t = np.linspace(-1.9, 1.9, 21); P = np.stack([np.stack([np.sin(t) * .29, .35 * s + v * .07 * np.cos(t / 1.9 * pi / 2), h - np.cos(t) * .29 * 1.0], 1) for v in (-1, 0, 1)]); k.tube(np.stack([np.sin(t) * .27, .35 * s + 0 * t, h - np.cos(t) * .27], 1), .012 + .07 * np.cos(t / 1.9 * pi / 2), 'Steel', 12)
@piece('statues')
def st_hand(k):
    """a hand as tall as a man comes out of the ground and holds up a light"""
    [k.rock((cos(a) * r, sin(a) * r, .1), (.5, .42, .3), 'Stone', 2, rot=(0, 0, a * 57)) for a, r in ((.3, 1.1), (1.5, 1.2), (2.6, 1.05), (3.9, 1.2), (5.2, 1.1))]
    def f(q, m):
        limb(q, [(0, .10, -.2), (0, .08, .5), (0, 0, 1.05)], .40, .34, m); q.ball((0, -.02, 1.35), (.44, .22, .46), m, 20); q.ball((-.20, -.14, 1.18), (.18, .15, .26), m, 14)
        for i, (x, L, b) in enumerate(((-.32, .74, .30), (-.11, .88, .34), (.11, .84, .34), (.32, .66, .30))): limb(q, [(x, 0, 1.66), (x * 1.18, .06, 1.66 + L * .5), (x * 1.16, -b * .55, 1.66 + L * .92), (x * .98, -b * 1.25, 1.66 + L * .98)], .115, .075, m)
        limb(q, [(-.34, -.05, 1.12), (-.62, -.20, 1.42), (-.52, -.44, 1.72), (-.32, -.56, 1.88)], .15, .085, m)
    with k.at((0, 0, 0), (0, 0, 0), 1.2): k.sculpt(lambda q: f(q, 'Marble'), .022, 'Marble', 15000, 3, lambda p, n: .016 * nz(p * 5, 4), g=.5)
    candle(k, (-.05, -.42, 1.85), .20, .55, True, 12); [k.ring((0, .09, h), .47, .035, 'Copper', 40, 8, wob=.05) for h in (.72, .84)]; k.chain(spline([(.46, .0, .74), (.8, -.3, .3), (1.1, -.8, .05), (1.4, -1.1, .04)], 14), .14, .09, .018, 'Iron')
@piece('statues')
def st_listener(k):
    """a giant head lies with one ear on the ground and listens; grass grows on it, somebody left candles"""
    def f(q, m): q.ball((0, 0, .72), (.98, .74, .70), m, 26); q.ball((-.62, -.30, .52), (.46, .42, .42), m, 20); q.ball((-.34, -.74, .60), (.18, .17, .13), m, 14); limb(q, [(.12, -.62, .60), (-.18, -.80, .60), (-.40, -.92, .60)], .10, .13, m); [q.ball((.08, -.66, .60 + s * .28), (.13, .16, .19), m, 14) for s in (-1, 1)]; [limb(q, [(.20, -.58, .60 + s * .12), (.24, -.70, .60 + s * .30), (.16, -.62, .60 + s * .50)], .06, .05, m) for s in (-1, 1)]; [q.tube(spline([(-.62, -.62, .60 + s * .05 - .16), (-.64, -.74, .60 + s * .05), (-.62, -.62, .60 + s * .05 + .16)], 9), .055, m, 10) for s in (-.6, .6)]; q.ring((.18, .05, 1.36), .17, .055, m, 24, 8, flat=.8); limb(q, [(-.9, .1, .45), (-1.3, .3, .35), (-1.7, .4, .15)], .42, .46, m)
    with k.at((0, 0, -.08), (0, 0, 0), 1.25): k.sculpt(lambda q: f(q, 'Stone'), .028, 'Stone', 17000, 3, lambda p, n: .022 * nz(p * 3.2, 4), g=.55)
    [candle(k, p, r, h) for p, r, h in (((-1.15, -1.15, 0), .07, .22), ((-.9, -1.32, 0), .05, .34), ((-1.36, -.98, 0), .06, .14))]; [k.rock(p, (.3, .24, .18), 'Stone', 2) for p in ((1.35, -.5, .05), (1.2, .7, .05), (-.4, 1.15, .05))]; [W.leaf(k, (.3 + .25 * cos(i * 2.4), .1 + .2 * sin(i * 2.4), 1.60), i * 2.4, .36, .05, .9, .8, 'Pale', n=5) for i in range(12)]
@piece('statues')
def st_empty(k):
    """nine stone chairs' little sister: a plinth with two carved feet and nothing on them. The plate has a name that was cut out"""
    z = plinth(k, 1.45, .8)
    def f(q, m): [(q.ball((s * .17, -.10, .07), (.10, .22, .07), m, 16), limb(q, [(s * .17, .04, .06), (s * .17, .05, .22), (s * .165, .04, .40)], .085, .10, m)) for s in (-1, 1)]
    with k.at((0, 0, z), (0, 0, 0), 1.35): k.sculpt(lambda q: f(q, 'Marble'), .018, 'Marble', 6000, 2, lambda p, n: .010 * nz(p * 8, 3), g=.6)
    [k.rock((cos(a) * r, sin(a) * r, h), (s, s * .8, s * .7), 'Marble', 2, rot=(a * 40, a * 70, 0)) for a, r, h, s in ((.4, 1.15, .06, .24), (1.9, 1.2, .05, .16), (3.6, 1.1, .08, .30), (4.6, 1.3, .04, .14), (5.6, 1.25, .06, .2))]; candle(k, (.45, -.45, z), .06, .2); k.box((-.35, -.42, z + .02), (.22, .16, .02), 'Paper', (0, 0, 20))

# ---------------------------------------------------------------- artifacts: old things that remember
def foot(k, h=.95): k.block((0, 0, .08), (.82, .82, .16), 'Trim', chip=.7); k.lathe([(.30, .16), (.33, .22), (.22, .32), (.19, .55), (.21, h - .16), (.32, h - .08), (.34, h), (.001, h)], m='Stone', n=12, smooth=False); return h
@piece('artifacts')
def af_tablet(k):
    """a slate broken in two; the crack glows"""
    h = foot(k)
    for s in (-1, 1):
        with k.at((s * .03, 0, h + .56), (-10, s * 5, 0)): z = np.linspace(-.48, .48, 9); e = .05 * np.sin(z * 14) + .02; P = [(s * (.03 + q), -.05, w) for q, w in zip(e, z)] + [(s * .36, -.05, .44), (s * .38, -.05, -.44)]; n = len(P); k.add(A(P + [(x, .05, w) for x, _, w in P]), [tuple(range(n)) if s < 0 else tuple(range(n - 1, -1, -1)), tuple(range(2 * n - 1, n - 1, -1)) if s < 0 else tuple(range(n, 2 * n))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) if s < 0 else (i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], 'Slate', .5, .2, False); [k.beam((s * .10, -.056, .32 - .11 * i), (s * (.30 - .05 * (i % 3)), -.056, .32 - .11 * i), .022, .012, 'Gold') for i in range(6)]
    k.tube([(.05 * sin(q * 14) * .6, 0, h + .56 + q) for q in np.linspace(-.44, .44, 13)], .022, 'MoonGlow', 6)
@piece('artifacts')
def af_orrery(k):
    """a sky of brass: the sun is a candle, one planet too many"""
    h = foot(k, .8); k.lathe([(.12, 0), (.05, .05), (.03, .3), (.05, .34)], (0, 0, h), 'Gold', 14); c = A((0, 0, h + .52)); candle(k, c - (0, 0, .17), .05, .2)
    for i, (r, q, m, s) in enumerate(((.22, 14, 'Copper', .035), (.34, -11, 'Sapphire', .05), (.46, 20, 'Ruby', .045), (.58, -6, 'Emerald', .06), (.70, 9, 'Void', .075))): R = eul((q, q * .7, 0)); k.ring(c, r, .010, 'Gold', 64, 6, turn=R); a = i * 2.1; p = c + np.asarray(R) @ A((cos(a) * r, sin(a) * r, 0)); k.ball(p, s, m, 16)
@piece('artifacts')
def af_mask(k):
    """the mask that smiles on one side only"""
    h = foot(k); k.tube([(0, .05, h), (0, .04, h + .35)], .03, 'Iron', 8)
    def f(q, m): q.ball((0, 0, 0), (.25, .11, .34), m, 22); q.ball((0, -.10, -.02), (.035, .06, .10), m, 10); [q.ball((s * .10, -.085, .09), (.075, .03, .02), m, 10) for s in (-1, 1)]; limb(q, [(-.10, -.085, -.17), (0, -.11, -.16), (.13, -.075, -.10)], .016, .016, m)
    with k.at((0, 0, h + .52), (-6, 0, 0)): k.sculpt(lambda q: f(q, 'Gold'), .010, 'Gold', 5000, 2, None, g=.7); [k.ball((s * .095, -.108, .055), (.045, .018, .02), 'Void', 12) for s in (-1, 1)]; [k.tube([(s * .16, -.02, .28), (s * .30, .02, .48), (s * .26, .03, .70)], [.03, .02, .004], 'Gold', 8) for s in (-1, 1)]; k.gem((0, -.12, .22), .045, 'Ruby', 7, turn=eul((90, 0, 0))); k.tube([(-.095, -.115, .03), (-.10, -.10, -.08)], .010, 'MoonGlow', 6)
@piece('artifacts')
def af_hourglass(k):
    """an hourglass whose sand falls upwards"""
    h = foot(k); [k.lathe([(.26, 0), (.28, .03), (.24, .06), (.001, .06)], (0, 0, z), 'Gold', 24) for z in (h, h + .80)]; [turned(k, (cos(a) * .21, sin(a) * .21, h + .05), (cos(a) * .21, sin(a) * .21, h + .81), .02, 'Gold', 9) for a in np.arange(3) * T / 3 + .5]; k.lathe([(.05, .06), (.15, .10), (.17, .22), (.12, .34), (.022, .43), (.12, .52), (.17, .64), (.15, .76), (.05, .80)], (0, 0, h), 'Glass', 24); k.lathe([(.022, .43), (.10, .53), (.145, .66), (.001, .68)], (0, 0, h), 'EmberGlow', 20); k.tube([(0, 0, h + .10), (0, 0, h + .45)], .008, 'EmberGlow', 5)
@piece('artifacts')
def af_bell(k):
    """a bell from a drowned tower, green, with shells; its clapper was taken out"""
    [k.beam((s * .5, 0, 0), (s * .42, 0, 1.75), .13, m='Bark') for s in (-1, 1)]; k.beam((-.62, 0, 1.72), (.62, 0, 1.72), .14, m='Bark'); [k.block((s * .52, 0, .1), (.4, .5, .2), 'Stone') for s in (-1, 1)]; k.lathe([(.40, 0), (.42, .03), (.36, .10), (.29, .25), (.26, .45), (.22, .58), (.10, .66), (.001, .68)], (0, 0, .86), 'Copper', 36, g=.2); k.lathe([(.38, .01), (.27, .25), (.20, .55), (.001, .6)], (0, 0, .86), 'Void', 24); [k.ring((0, 0, z), r, .012, 'Copper', 40, 6, g=.8) for z, r in ((1.02, .345), (1.38, .245))]; k.ring((0, 0, 1.60), .07, .025, 'Iron', 18, 7, turn=eul((90, 0, 0))); [k.ball((cos(a) * r, sin(a) * r, z), (.045, .045, .03), 'Bone', 10) for a, r, z in ((4.2, .38, .97), (4.5, .33, 1.12), (4.9, .385, .95), (5.4, .29, 1.25), (3.7, .37, .99))]
@piece('artifacts')
def af_heart(k):
    """a heart of copper and glass that still beats; tubes go into the stone and nobody knows where they end"""
    h = foot(k, .85); c = A((0, 0, h + .48))
    def f(q, m): q.ball((-.11, 0, .08), (.19, .16, .19), m, 18); q.ball((.12, 0, .07), (.17, .15, .18), m, 18); q.ball((.01, 0, -.10), (.19, .15, .20), m, 18); q.ball((.02, 0, -.26), (.09, .08, .12), m, 14)
    with k.at(c): k.sculpt(lambda q: f(q, 'Copper'), .013, 'Copper', 5000, 3, None, g=.5); k.ball((.02, -.125, -.02), (.10, .05, .12), 'EmberGlow', 16); k.ring((.02, -.15, -.02), .12, .018, 'Gold', 28, 7, turn=eul((82, 0, 0))); [k.tube(spline([A(a), A(b), A(d)], 12), r, 'Copper', 10, g) for a, b, d, r, g in (((-.12, 0, .22), (-.16, 0, .42), (-.34, .05, .40), .05, .8), ((.08, 0, .22), (.10, 0, .46), (.32, .06, .46), .06, .3), ((-.34, .05, .40), (-.48, .08, .1), (-.30, .1, -.5), .05, .8), ((.32, .06, .46), (.50, .1, .1), (.30, .1, -.5), .06, .3))]; [k.rivets([(cos(a) * .12 + .02, -.17, sin(a) * .12 - .02) for a in np.arange(8) * T / 8], .012, 'Gold')]
if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Realm'), os.path.join(F.GAME, 'Temp', 'realm'), dict(market=(12, 1.6), gate=(9, 2.6), statues=(24, 1.4), artifacts=(12, .8)))
