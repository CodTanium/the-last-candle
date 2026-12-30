"""The colosseum under the candle: sixteen curved sectors (podium, seats, arcade), the things in the arena, the well of healing, and the audience (Blender 5.3, no window).
Metres, ground at z = 0. A sector is drawn flat (x along the wall, y outwards, z up) and bent round the middle of the arena, R0 = 15 m to the face of the podium; its middle looks along +Y. Other things: front = -Y.
    blender -b -P tools/blender/colosseum.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Realm/<name>.fbx, pictures in src/game/Temp/colosseum. Own work, free to share.
What it is made after: the Flavian Amphitheatre (podium of marble with a net of bronze and ivory rollers before the best seats; three zones of seats cut by stairs and vomitoria; walls (baltei) between them; a portico of Corinthian columns on top;
masts and sails (velarium) worked by sailors; lifts and trapdoors from the hypogeum; the box of the emperor on the short axis), the tropaeum (arms hung on a post), the lararium and the fountains of Pompeii, the staff of Asclepius.
Three levels of depth: 1 = arena, podium, objects (every edge worn, carvings); 2 = the seats and the crowd; 3 = arcade, sails (big shapes only). The spectators exist in three details as well: _0 near, _1 middle, _2 far."""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import royal as Y, fortress as F
from fortress import np, T, pi, cos, sin, rad, nz, fbm, unit, spline, eul, ss, sword, helmet, shield, breastplate, skull, bone, rope, flame, vase, relief, crown
from royal import petal, lotus, rosette, garland
A = lambda p, *_: np.array(p, float)
_c = lambda a, b, sm=.1, gl=0: (a, b, None, 1, sm, gl)
F.LOOK.update(FSkin=_c((.55, .36, .24), (.80, .56, .40), .2), FArm=_c((.55, .36, .24), (.80, .56, .40), .2), FCloth=_c((.72, .68, .60), (.95, .92, .85)), FSleeve=_c((.72, .68, .60), (.95, .92, .85)), FTrim=_c((.45, .05, .12), (.6, .1, .2)), FHair=_c((.10, .06, .03), (.25, .15, .08)), FProp=_c((.6, .4, .1), (.9, .7, .3), .4), Bronze=_c((.28, .17, .07), (.62, .42, .18), .55), Healing=_c((.05, .5, .55), (.3, 1, .95), 0, 1.4), Sand=F.LOOK['Sandstone'])
def cloth_net(w, h, folds, deep, seed): Q = F.cloth_net(w, h, folds, deep, seed); u, v = np.meshgrid(np.linspace(0, 1, 25), np.linspace(0, 1, 21), indexing='ij'); return Q(u, v).reshape(-1, 3), F.strip(25, 21)
MAKE = {}; GROUPS = {}
def piece(group, tris=90000):
    def d(f):
        def g(k): k.limit = tris; f(k)
        g.__doc__ = f.__doc__; MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
R0 = 15.0; W = R0 * T / 16; H = W / 2                    # width of one sector along the podium
ROUND = lambda p: np.stack([np.sin(p[:, 0] / R0) * (R0 + p[:, 1]), np.cos(p[:, 0] / R0) * (R0 + p[:, 1]), p[:, 2]], 1)
STAND = eul((90, 0, 0)); PZ = 3.0                        # PZ = height of the podium

# ================================================================ level 1: the podium
def cut(n, x0=-H, x1=H): e = np.linspace(x0, x1, n + 1); return [((a + b) / 2, b - a) for a, b in zip(e, e[1:])]
def course(k, n, y, d, z, h, m='Marble', x0=-H, x1=H, **kw): [k.block((x, y + d / 2, z + h / 2), (w - .012, d, h - .012), m, cell=kw.get('cell', .3), chip=kw.get('chip', .5), bev=kw.get('bev', .02), g=k.r.uniform(.25, .8)) for x, w in cut(n, x0, x1)]
def moulding(k, z, y=0.0, m='Marble', s=1.0, x0=-H, x1=H):
    """a cornice: a profile pulled along the wall"""
    P = A([(.02, 0), (-.05, .02), (-.05, .06), (-.10, .10), (-.13, .16), (-.20, .18), (-.20, .25), (-.16, .27), (.10, .27)]) * s; xs = np.linspace(x0, x1, 25); k.net(np.stack([[(x, y + a, z + b) for a, b in P] for x in xs]), m, g=.5, smooth=False, flip=True)
def grille(k, x0=-H, x1=H, y=.16, z=PZ, h=.95):
    """the net of bronze before the best seats, with rollers of ivory on top so that no beast gets a grip"""
    for x in np.linspace(x0 + .02, x1 - .02, max(3, int((x1 - x0) / 1.18) + 1)): k.lathe([(.055, 0), (.06, .05), (.035, .10), (.035, h - .08), (.06, h - .04), (.05, h + .02), (.08, h + .07), (.05, h + .13), (.001, h + .16)], (x, y, z), 'Bronze', 9)
    n = int((x1 - x0) / .2); xs = np.linspace(x0, x1, n + 1)
    for a, b in zip(xs, xs[1:]): k.tube([(a, y, z + .10), (b, y, z + h - .18)], .010, 'Bronze', 4); k.tube([(b, y, z + .10), (a, y, z + h - .18)], .010, 'Bronze', 4); k.ball(((a + b) / 2, y - .008, z + (h - .08) / 2), .022, 'Gold', 6)
    for q in (.09, h - .18): k.tube([(x, y, z + q) for x in np.linspace(x0, x1, 13)], .018, 'Bronze', 6)
    k.tube([(x, y, z + h - .04) for x in np.linspace(x0, x1, 25)], .055, 'Bone', 10, shape=None); [k.tube([(x - .02, y, z + h - .04), (x + .02, y, z + h - .04)], .066, 'Gold', 10) for x in np.linspace(x0 + .3, x1 - .3, 6)]
def thrones(k, xs, y=1.35, z=PZ):
    """marble seats of the senators, with red cushions"""
    for x in xs: k.block((x, y, z + .22), (.62, .56, .44), 'Marble', bev=.03, cell=.2, chip=.3); k.block((x, y + .26, z + .62), (.62, .12, .62), 'Marble', bev=.04, cell=.2, chip=.3); [k.tube([(x + s * .29, y - .27, z + .60), (x + s * .29, y + .22, z + .62)], .05, 'Marble', 8) for s in (-1, 1)]; [k.ball((x + s * .29, y - .28, z + .58), .07, 'Marble', 9) for s in (-1, 1)]; k.ball((x, y - .03, z + .47), (.25, .24, .07), ('EnamelRed', 'Plum')[k.r.random() < .4], 12)
def figure(X, Z, x, z, s, arm, lunge=1):
    """one fighter in low relief: 1 = raised. x, z = foot, s = size"""
    u = (X - x) / s * lunge; w = (Z - z) / s; d = lambda ax, az, bx, bz, r: (lambda t: np.clip(1 - np.hypot(u - ax - (bx - ax) * t, w - az - (bz - az) * t) / r, 0, 1))(np.clip(((u - ax) * (bx - ax) + (w - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2 + 1e-9), 0, 1))
    P = [d(-.20, 0, -.10, .26, .055), d(-.10, .26, .0, .50, .075), d(.22, 0, .20, .25, .055), d(.20, .25, .0, .50, .075), d(0, .5, .05, .80, .125), d(.05, .97, .06, .99, .085), d(.05, .80, -.18, .70, .05), d(.05, .82, *arm[0], .05), d(*arm[0], *arm[1], .025 if arm[2] else .045)]
    P.append(np.where(np.hypot(u - .26, (w - .62) * .8) < .15, .75 + .25 * (np.hypot(u - .26, (w - .62) * .8) < .05), 0)) if arm[3] else P.append(np.clip(1 - np.abs(u + .1 + .05 * np.sin(w * 9)) / .09, 0, 1) * (w > .15) * (w < .75)); return np.sqrt(np.maximum.reduce(P))
def fights(seed):
    r = np.random.RandomState(seed)
    def f(X, Z):
        o = 0
        for i in range(2): x = -.40 + i * .80; o = np.maximum(o, figure(X, Z, x - .17, -.62, 1.15, ((.24, .98), (.46, 1.12 - .5 * r.rand()), 1, i % 2), 1)); o = np.maximum(o, figure(X, Z, x + .19, -.62, 1.12, ((.22, .80), (.46, .84), 1, (i + 1) % 2), -1))
        return .085 * o
    return f
def beasts(seed):
    def f(X, Z):
        o = 0
        for i, x in enumerate((-.22,)):
            u = X - x; w = Z + .55; body = np.clip(1 - ((u / .46) ** 2 + ((w - .62) / .22) ** 2), 0, 1) ** .5; head = np.clip(1 - np.hypot(u - .52, w - .78) / .17, 0, 1) ** .5; mane = .75 * np.clip(1 - np.hypot(u - .42, w - .74) / .27, 0, 1) ** .5 * (1 + .2 * np.sin(np.arctan2(w - .74, u - .42) * 16)); legs = np.maximum.reduce([np.clip(1 - np.abs(u - a - (.55 - w) * b) / .06, 0, 1) * (w < .62) * (w > 0) for a, b in ((-.34, -.35), (-.26, .15), (.28, -.1), (.36, .45))]); tail = np.clip(1 - np.abs(w - .72 - .24 * np.sin((u + .45) * -4)) / .03, 0, 1) * (u < -.42) * (u > -.8); o = np.maximum.reduce([o + 0 * u, body, head, mane, legs * .8, tail * .6])
        return .09 * np.maximum(o, figure(X, Z, .56, -.62, 1.15, ((-.24, .98), (-.40, .70), 1, seed % 2), -1))
    return f
def podium_wall(k, panels, door=None):
    course(k, 5, -.02, .5, 0, .34, 'Sandstone', chip=1); moulding(k, .30, 0, s=.55)
    for x, w in cut(3): 
        if door and abs(x) < .1: continue
        k.block((x, .28, 1.48), (w + .01, .42, 2.24), 'Marble', cell=.35, chip=.4); [k.block((x + s * (w / 2 - .085), .03, 1.50), (.165, .10, 2.12), 'Marble', cell=.3, bev=.015, chip=.3) for s in (-1, 1)]
    for (x, w), f in zip(cut(3), panels):
        if f: relief(k, (x, .012, .69), w - .32, 1.62, (lambda X, Z, f=f: f(X, Z - .81)), 130, 120, 'Trim'); [k.tube([(x + a, .02, 1.5 - .84), (x + b, .02, 1.5 - .84)], .03, 'Gold', 6) or k.tube([(x + a, .02, 1.5 + .84), (x + b, .02, 1.5 + .84)], .03, 'Gold', 6) for a, b in ((-w / 2 + .2, w / 2 - .2),)]
    moulding(k, 2.55, 0, s=1.5); course(k, 6, .1, 2.35, PZ - .14, .16, 'Marble', cell=.5)
def lion(k, at, s=.5, m='Bronze'):
    """a lion's head that spits: water by day, fire when somebody pulls the lever"""
    at = A(at); k.ring(at, s * 1.05, s * .10, 'Gold', 28, 7, turn=STAND)
    for i, q in enumerate(np.arange(22) * T / 22): r = s * (.78 + .2 * (i % 2)); k.tube([at + (cos(q) * s * .42, -.10 * s, sin(q) * s * .42), at + (cos(q) * r * .8, -.34 * s, sin(q) * r * .8), at + (cos(q + .16) * r * 1.05, -.12 * s, sin(q + .16) * r * 1.05)], [s * .13, s * .11, s * .02], m, 7)
    k.ball(at + (0, -.30 * s, .08 * s), (.46 * s, .40 * s, .46 * s), m, 18); k.ball(at + (0, -.66 * s, -.10 * s), (.27 * s, .26 * s, .19 * s), m, 14); k.ball(at + (0, -.90 * s, .0), (.11 * s, .06 * s, .07 * s), 'Coal', 9); k.ball(at + (0, -.64 * s, -.42 * s), (.19 * s, .20 * s, .07 * s), m, 12); k.ball(at + (0, -.70 * s, -.27 * s), (.17 * s, .19 * s, .12 * s), 'Void', 12)
    for q in (-1, 1): k.ball(at + (q * .19 * s, -.62 * s, .20 * s), .06 * s, 'GlassGold', 8); k.tube([at + (q * .06 * s, -.70 * s, .24 * s), at + (q * .2 * s, -.66 * s, .32 * s), at + (q * .33 * s, -.52 * s, .26 * s)], .05 * s, m, 6); k.ball(at + (q * .36 * s, -.22 * s, .44 * s), (.11 * s, .06 * s, .13 * s), m, 9); [k.tube([at + (q * x * s, -.80 * s, -.18 * s), at + (q * x * s, -.80 * s, -.32 * s)], [.03 * s, .004 * s], 'Bone', 5) for x in (.06, .13)]
def bent(f):
    def g(k):
        with k.at(bend=ROUND): f(k)
    g.__name__ = f.__name__; g.__doc__ = f.__doc__; return g
@piece('podium', 80000)
@bent
def col_podium_a(k): podium_wall(k, (fights(1), beasts(2), fights(3))); grille(k); thrones(k, (-2.2, -1.32, -.44, .44, 1.32, 2.2)); lamp_pair(k)
@piece('podium', 80000)
@bent
def col_podium_b(k): podium_wall(k, (beasts(4), None, beasts(5))); lion(k, (0, .02, 1.5), .62); grille(k); thrones(k, (-2.2, -1.32, -.44, .44, 1.32, 2.2)); lamp_pair(k)
@piece('podium', 80000)
@bent
def col_podium_c(k):
    """under the box of Caesar: no net and no seats where the box stands"""
    podium_wall(k, (fights(1), beasts(2), fights(3))); grille(k, -H, -2.3); grille(k, 2.3, H); thrones(k, (-2.62, 2.62)); lamp_pair(k)
def lamp_pair(k):
    for s in (-1, 1):
        x = s * (H - .0); k.block((x, .02, 1.5), (.34, .22, 2.3), 'Marble', chip=.4, cell=.3) if s < 0 else None
        if s < 0: k.lathe([(.02, 0), (.05, .06), (.03, .2), (.05, .26), (.16, .36), (.18, .42), (.15, .42), (.001, .38)], (x, -.22, 1.75), 'Bronze', 14); k.tube([(x, .0, 1.7), (x, -.16, 1.62), (x, -.22, 1.78)], .03, 'Bronze', 7); flame(k, (x, -.22, 2.14), .34)
@piece('podium', 80000)
@bent
def col_gate(k):
    """a gate: arch of marble, eagle and laurel above, a dark passage behind"""
    podium_wall(k, (None, None, None), True); w = .98
    for s in (-1, 1): k.block((s * 1.42, .1, 1.35), (.46, .62, 2.7), 'Marble', cell=.35, chip=.4); k.lathe([(.24, 0), (.24, .08), (.19, .12), (.21, .17), (.165, .22), (.155, 1.3), (.145, 2.05), (.19, 2.1), (.17, 2.14), (.25, 2.32), (.27, 2.36), (.27, 2.44)], (s * 1.42, -.32, .14), 'Trim', 20, wob=lambda a, z: 1 - .05 * (np.abs(np.sin(a * 7)) < .35) * (z > .24) * (z < 2.03)); [petal(k, (s * 1.42 + cos(q) * .16, -.32 + sin(q) * .16, 2.24), (cos(q), sin(q), 0), (cos(q) * .2, sin(q) * .2, 1), .24, .15, 'Gold', .5, .015) for q in np.arange(8) * T / 8]
    k.wedge_ring((0, -.06, 1.62), .98, 1.36, .62, 11, 'Marble', key=.12, chip=.3); [k.block((s * 1.17, .24, .81), (.38, .62, 1.62), 'Marble', chip=.4) for s in (-1, 1)]
    k.net(np.stack([[(cos(q) * .98, y, 1.62 + sin(q) * .98) for q in np.linspace(0, pi, 15)] for y in (.0, 1.2, 2.45)]), 'Sandstone', g=.2, dark=.5); [k.box((s * 1.0, 1.3, .81), (.06, 2.5, 1.62), 'Sandstone', dark=.5, g=.2) for s in (-1, 1)]; k.box((0, 2.5, 1.3), (2.2, .06, 2.7), 'Void'); k.box((0, 1.2, .015), (1.96, 2.6, .03), 'Sandstone', dark=.6, g=.3)
    # the eagle over the arch
    e = A((0, -.22, 3.02)); k.ball(e + (0, 0, .16), (.12, .11, .20), 'Gold', 12); k.ball(e + (.05, -.05, .42), .075, 'Gold', 10); k.tube([e + (.09, -.09, .43), e + (.16, -.13, .41), e + (.17, -.13, .37)], [.03, .02, .004], 'Gold', 6)
    for s in (-1, 1):
        for i in range(8): q = .12 + i * .11; k.tube([e + (s * .08, .0, .26), e + (s * (.30 + .28 * i / 7), .02, .34 + .20 * sin(q * 2.2)), e + (s * (.42 + .42 * i / 7), .03, .60 - .075 * i)], [.05, .045, .008], 'Gold', 6, flat=.4)
    k.ring((0, -.20, 3.02), .20, .035, 'Gold', 22, 6, turn=STAND); grille(k, -H, -1.6); grille(k, 1.6, H); thrones(k, (-2.35, 2.35))
@piece('podium', 14000)
def col_portcullis(k):
    """the grille of a gate, it goes up when a wave begins"""
    for x in np.linspace(-.92, .92, 8): h = 1.62 + math.sqrt(max(.02, .97 ** 2 - x * x)); k.tube([(x, 0, .10), (x, 0, h)], .032, 'Iron', 7); k.lathe([(.001, -.02), (.05, .12), (.034, .2)], (x, 0, 0), 'Iron', 7)
    for z in (.35, .85, 1.35, 1.85): k.block((0, 0, z), (1.92, .05, .07), 'Iron', cell=.2, bev=.008); [k.ball((x, -.035, z), .03, 'Bronze', 7) for x in np.linspace(-.92, .92, 8)]
    lion(k, (0, -.06, 1.35), .26)
@piece('podium', 60000)
@bent
def col_near(k):
    """the side of the camera: a low wall, so that nobody stands in the picture"""
    course(k, 5, 0, .5, 0, .30, 'Sandstone', chip=1); course(k, 4, .06, .5, .30, .60, 'Marble'); moulding(k, .82, .06, s=.8); course(k, 6, .0, 2.0, .92, .13, 'Marble', cell=.5)
    for x, w in cut(4): k.ring((x, .045, .60), .15, .025, 'Gold', 20, 6, turn=STAND); k.ball((x, .05, .6), (.09, .03, .09), 'Bronze', 10)
    k.tube([(x, .16, 1.22) for x in np.linspace(-H, H, 25)], .045, 'Bone', 9); [k.lathe([(.04, 0), (.025, .06), (.025, .15), (.045, .19)], (x, .16, 1.03), 'Bronze', 8) for x in np.linspace(-H, H, 9)]
    rows(k, 6, 2.0, 1.05, .82, .30, stairs=True)
def rows(k, n, y, z, d, h, stairs=True, m='Sandstone', hole=None):
    """seats: every row a bench with a rounded lip, worn in the middle; in the middle of the sector the narrow stairs"""
    for i in range(n):
        yy = y + i * d; zz = z + i * h; seg = [(-H, -.42), (.42, H)] if stairs else [(-H, H)]
        for a, b in seg:
            if hole and i < hole and a > 0: a = .42
            c = max(3, int((b - a) * (R0 + yy) / R0 / 1.1)); [k.block((x, yy + d / 2, zz + h / 2 - .25), (w - .012, d, h + .5), m if k.r.random() < .8 else 'Marble', cell=.45, chip=.7, bev=.035, g=k.r.uniform(.2, .9), skip='-z') for x, w in cut(c, a, b)]
        if stairs: [k.block((0, yy + d * (.25 + .5 * j), zz + h * (.25 + .25 * j) - .2 - (.0 if j else h * .0)), (.82, d / 2 + .02, h * (.5 + .5 * j) + .4), 'Trim', cell=.35, chip=.8, bev=.02) for j in (0, 1)]
# ================================================================ level 2: the seats
def broken(k, n, y, z, d, h, top):
    """the seats where the building has come down: every stone goes to the ground, the last ones are cracked and lie about"""
    for i in range(n):
        yy = y + i * d; c = max(4, int(W * (R0 + yy) / R0 / 1.0))
        for x, w in cut(c):
            t = top(x) + k.r.uniform(-.9, .9)
            if i < t: hh = (i + 1) * h + .5 - (k.r.uniform(.05, .3) if i + 1.6 > t else 0); k.block((x, yy + d / 2, z - .5 + hh / 2), (w - .015, d, hh), 'Sandstone' if k.r.random() < .8 else 'Marble', cell=.55, chip=1.6 if i + 2 > t else .8, bev=.04, g=k.r.uniform(.2, .9), skip='-z')
            elif i < t + 3 and k.r.random() < .4: s = k.r.uniform(.3, .7); k.block((x + k.r.uniform(-.3, .3), yy + d / 2, z - .1 + s * .3), (s * 1.3, s, s * .8), 'Marble' if k.r.random() < .4 else 'Sandstone', rot=tuple(k.r.uniform(-25, 25) for _ in "xyz"), cell=.3, chip=2)
def cavea(k, top=None):
    """first and second zone with a wall of niches between, a vomitorium with its little door"""
    course(k, 4, 2.3, .3, PZ, .62, 'Marble', chip=.3); rows(k, 8, 2.6, PZ + .50, .80, .42); y, z = 9.0, PZ + .5 + 8 * .42
    course(k, 5, y, 1.1, z - .3, .42, 'Marble', cell=.6); course(k, 6, y + 1.1, .5, z, 1.7, 'Trim', cell=.5); moulding(k, z + 1.55, y + 1.1, s=1.1)
    for x, w in cut(3):
        k.net(np.stack([[(x + cos(q) * .34 * f, y + 1.09 + .30 * sin(q) * (f > .5) * 0 - (.02 if f > .9 else -.16), z + .75 + np.clip(sin(q), -.0, 1) * .34 * f - (.55 if sin(q) < 0 else 0) * f) for q in np.linspace(0, T, 25)] for f in (1, .0)]), 'Void', flip=True); k.tube([(x + cos(q) * .36, y + 1.08, z + .75 + sin(q) * .36) for q in np.linspace(0, pi, 13)], .045, 'Marble', 6)
        k.lathe([(.13, 0), (.10, .1), (.08, .35), (.14, .55), (.10, .66), (.04, .70), (.085, .78), (.08, .88), (.001, .94)], (x, y + 1.0, z + .20), ('Marble', 'Bronze')[int(abs(x) < .1)], 12)
    if top is None: rows(k, 9, 10.6, z + 1.7, .78, .46); return
    broken(k, 9, 10.6, z + 1.7, .78, .46, top)
for _n, _at in (('1', 45.0), ('2', 67.5), ('3', 90.0)):
    for _s, _t in ((1, 'r'), (-1, 'l')):
        def _f(k, at=_at, s=_s): cavea(k, lambda x: np.interp(at + s * x / R0 * 180 / pi, [34, 60, 84], [9.6, 4.5, -.8]))
        MAKE[f'col_cavea_{_n}{_t}'] = (lambda g: (lambda k: (setattr(k, 'limit', 60000), g(k))[1]))(bent(_f)); GROUPS.setdefault('broken', []).append(f'col_cavea_{_n}{_t}')
@piece('cavea', 60000)
@bent
def col_cavea(k): cavea(k)
@piece('cavea', 30000)
@bent
def col_pulvinar(k):
    """the box of the emperor: steps, a throne, purple cloth on golden poles, eagles"""
    course(k, 5, .3, 5.2, PZ - .05, .60, 'Marble', x0=-2.2, x1=2.2, cell=.5); course(k, 4, 1.4, 3.8, PZ + .5, .30, 'Marble', x0=-1.7, x1=1.7, cell=.5); [k.block((0, .95 + .0 * i, PZ + .6 - .1 * i), (1.6, .5, .2), 'Marble', cell=.3) for i in (0,)]
    z = PZ + .80; k.box((0, 2.2, z + .012), (1.5, 2.6, .024), 'Plum', g=.6); [k.box((s * .7, 2.2, z + .022), (.07, 2.6, .02), 'BannerGold', g=.7) for s in (-1, 1)]
    k.block((0, 3.0, z + .30), (1.1, .8, .6), 'Marble', chip=.2); k.block((0, 3.42, z + 1.1), (1.2, .14, 1.7), 'Gold', chip=.2, cell=.2); k.ball((0, 2.95, z + .64), (.46, .36, .09), 'EnamelRed', 14); rosette(k, (0, 3.33, z + 1.6), .28, STAND); [lionet(k, (s * .62, 2.72, z)) for s in (-1, 1)]
    for sx in (-1, 1):
        for y in (.7, 4.5): k.lathe([(.12, 0), (.09, .08), (.05, .14), (.045, 2.7), (.08, 2.78), (.03, 2.9), (.09, 2.98), (.001, 3.12)], (sx * 1.85, y, PZ + .55), 'Gold', 12)
    def roof(u, v): x = (u - .5) * 4.0; y = .55 + v * 4.1; return np.stack([x, y, PZ + 3.35 + .75 * (1 - np.abs(u - .5) * 2) ** .8 - .07 * np.abs(np.sin(u * 8 * pi)) - .10 * np.sin(v * pi)], -1)
    k.slab(roof, 49, 13, .02, 'Plum', g=.5); u = np.linspace(0, 1, 49); k.tube(roof(u, u * 0), .03, 'Gold', 6)
    for i in range(16): a, b = i / 16, (i + 1) / 16; m = (a + b) / 2; p, q, c = (roof(np.array([t]), np.array([0.]))[0] for t in (a, b, m)); k.add([p, q, c - (0, 0, .42), p + (0, .01, 0), q + (0, .01, 0), c - (0, -.01, .42)], [(0, 2, 1), (3, 4, 5)], 'BannerGold' if i % 2 else 'Plum', g=.6, smooth=False); k.ball(c - (0, 0, .44), .03, 'Gold', 6)
    for s in (-1, 1): P, f = cloth_net(1.0, 2.5, 4, .07, 3); k.add(P * (.62, 1, 1) + (s * 1.72, .62, PZ + 3.3), f, 'Plum', g=.5); k.add(P * (.62, 1, 1) + (s * 1.72, .64, PZ + 3.3), f[:, ::-1], 'Plum', g=.4)
def lionet(k, at): at = A(at); k.ball(at + (0, .05, .28), (.10, .24, .16), 'Gold', 12); k.ball(at + (0, -.16, .48), .12, 'Gold', 11); k.ball(at + (0, -.13, .46), (.16, .09, .17), 'Bronze', 11); k.ball(at + (0, -.27, .44), (.06, .06, .05), 'Gold', 8); [k.tube([at + (s * .07, -.12, .3), at + (s * .07, -.16, .03)], .04, 'Gold', 7) for s in (-1, 1)]
# ================================================================ level 3: arcade and sails
@piece('podium', 9000)
def col_sella(k):
    """the folding chair of ivory for those who rule: crossed legs, gold, a red cushion"""
    for y in (-.2, .2):
        for t in (-1, 1): k.tube([(t * .28, y, 0), (t * .16, y, .10), (-t * .16, y, .30), (-t * .28, y, .40)], [.035, .028, .028, .035], 'Bone', 8); k.ball((t * .29, y, .02), .045, 'Gold', 8)
        k.ball((0, y * 1.1, .20), .05, 'Gold', 9)
    k.box((0, 0, .385), (.62, .52, .04), 'Gold'); k.ball((0, 0, .425), (.29, .24, .06), 'EnamelRed', 14)
@piece('arcade', 34000)
@bent
def col_arcade(k):
    y = 18.4; z = PZ + .5 + 8 * .42 + 1.7 + 9 * .46; course(k, 4, y - .8, 2.6, z - .4, .5, 'Marble', cell=1); course(k, 5, y + 1.6, .4, z, 5.0, 'Trim', cell=1)
    for x, w in cut(3):
        X = x - w / 2; k.lathe([(.36, 0), (.36, .12), (.27, .2), (.30, .27), (.24, .34), (.225, 2.2), (.20, 3.5), (.26, 3.56), (.22, 3.62), (.34, 4.0), (.40, 4.05), (.40, 4.2)], (X, y, z + .1), 'Marble', 14); [petal(k, (X + cos(q) * .2, y + sin(q) * .2, z + 3.72), (cos(q), sin(q), 0), (cos(q) * .3, sin(q) * .3, 1), .40, .26, 'Trim', .5, .03) for q in np.arange(8) * T / 8]
        k.net(np.stack([[(x + cos(q) * .46 * f, y + 1.57, z + 1.9 + sin(q) * (.46 if sin(q) > 0 else 1.5) * f) for q in np.linspace(0, T, 21)] for f in (1, 0)]), 'Void', flip=True); k.tube([(x + cos(q) * .5, y + 1.55, z + 1.9 + sin(q) * .5) for q in np.linspace(0, pi, 11)], .07, 'Marble', 6)
        with k.at((x, y + .9, z + .1), size=1.25): statue(k, int(x * 3) % 3)
    course(k, 3, y - .45, 2.2, z + 4.3, .55, 'Marble', cell=1); moulding(k, z + 4.75, y - .45, s=1.8); course(k, 4, y + .1, 1.4, z + 5.2, 1.7, 'Sandstone', cell=1); moulding(k, z + 6.8, y + .1, s=1.5)
    for x, w in cut(3): k.ring((x, y + .06, z + 6.05), .42, .06, 'Gold', 24, 6, turn=STAND); k.ball((x, y + .08, z + 6.05), (.32, .06, .32), 'Bronze', 14)
    for s in (-.5, .5): x = s * W * .5; k.tube([(x, y + .8, z + 6.9), (x, y + .8, z + 12)], [.12, .08], 'Wood', 8); k.tube([(x, y + .8, z + 11.6), (x, y - 3.5, z + 11.2)], .06, 'Wood', 7); k.ball((x, y + .8, z + 12.05), .14, 'Gold', 9)
def statue(k, kind):
    """a figure in a niche: big folds, no small things"""
    m = ('Marble', 'Bronze', 'Marble')[kind]; k.block((0, 0, .15), (.6, .5, .3), 'Marble', cell=.4); k.lathe([(.26, 0), (.21, .5), (.17, .85), (.22, 1.15), (.20, 1.35), (.08, 1.46)], (0, 0, .3), m, 18, wob=lambda a, z: 1 + .09 * np.sin(a * 8 + z * 3) * (z < 1.1)); k.ball((0, -.01, 1.9), (.105, .115, .14), m, 12); k.tube([(-.2, 0, 1.6), (-.32, -.05, 1.3), (-.24, -.2, 1.15)], .06, m, 7)
    k.tube([(.2, 0, 1.6), (.36, -.08, 1.75 if kind else 1.35), (.42, -.12, 2.05 if kind else 1.15)], .06, m, 7); kind == 1 and k.tube([(.42, -.12, .35), (.42, -.12, 2.5)], .025, m, 6); kind == 2 and k.ring((.42, -.12, 2.15), .13, .03, 'Gold', 16, 6, turn=STAND)
@piece('arcade', 20000)
@bent
def col_velarium(k):
    """one sail of the roof over the seats: linen strips, sewn, on ropes"""
    z = PZ + .5 + 8 * .42 + 1.7 + 9 * .46 + 11.2; f = lambda u, v: np.stack([(u - .5) * W * .985, 18.8 - v * 11.5, z - .3 - v * 2.6 - 1.1 * np.sin(v * pi) - .22 * np.sin(u * pi) - .05 * np.abs(np.sin(u * 6 * pi))], -1)
    for i in range(6): u0, u1 = i / 6, (i + 1) / 6; k.slab(lambda u, v: f(u0 + (u1 - u0) * u, v), 6, 24, .02, ('Linen', 'EnamelRed', 'Linen', 'Saffron')[i % 4] if i % 2 else 'Linen', g=.5)
    v = np.linspace(0, 1, 25); [k.tube(f(v * 0 + u, v) + (0, 0, .04), .035, 'Bark', 5) for u in (0, .5, 1)]; u = np.linspace(0, 1, 13); k.tube(f(u, u * 0 + 1), .05, 'Bark', 6)

# ================================================================ things in the arena
def boards(k, w, d, z, n, m='Wood'): [k.plank((-w / 2, y, z), (w / 2, y, z), d / n - .015, .08, m) for y in np.linspace(-d / 2 + d / n / 2, d / 2 - d / n / 2, n)]
@piece('things', 26000)
def col_trap(k):
    """the frame of a lift, level with the sand"""
    for s in (-1, 1): k.block((s * 1.72, 0, -.06), (.30, 3.74, .22), 'Trim', chip=1); k.block((0, s * 1.72, -.06), (3.74, .30, .22), 'Trim', chip=1); k.box((s * 1.56, 0, -1.6), (.04, 3.14, 3.1), 'Sandstone', dark=.4); k.box((0, s * 1.56, -1.6), (3.14, .04, 3.1), 'Sandstone', dark=.4)
    for x in (-1, 1): [k.ring((x * 1.72, y * 1.72, .06), .10, .02, 'Bronze', 14, 5) for y in (-1, 1)]; k.box((0, 0, -3.1), (3.2, 3.2, .05), 'Void')
@piece('things', 26000)
def col_lift(k):
    """the platform that brings them up: oak, iron, a cage of ropes below"""
    boards(k, 3.06, 3.06, -.05, 9); [k.block((x, 0, .0), (.12, 3.06, .03), 'Iron', cell=.2) for x in (-1.2, 0, 1.2)]; k.rivets([(x, y, .02) for x in (-1.2, 0, 1.2) for y in np.linspace(-1.4, 1.4, 9)], .03, 'Iron', (0, 0, 1)); [k.beam((a, b, -.15), (a, b, -3.0), .16) for a in (-1.4, 1.4) for b in (-1.4, 1.4)]; k.ring((0, 0, .03), .5, .03, 'Bronze', 28, 6); k.ring((0, 0, .02), .16, .05, 'Bronze', 18, 7)
@piece('things', 60000)
def col_trophy(k):
    """a tropaeum: the arms of the beaten on a post, on a drum of marble with a relief"""
    k.lathe([(1.0, 0), (1.0, .14), (.86, .20), (.80, .26), (.80, .92), (.88, .98), (.96, 1.05), (.96, 1.18), (.001, 1.18)], (0, 0, 0), 'Marble', 48); garland(k, (-.6, -.62, .85), (.6, -.62, .85), .22, .05, 16); [k.ball((cos(q) * .81, sin(q) * .81, .6), (.10, .10, .13), 'Bronze', 9) for q in np.arange(8) * T / 8]
    rope(k, [(cos(q) * .84, sin(q) * .84, .32) for q in np.linspace(0, T, 40)], .035); k.tube([(0, 0, 1.1), (.03, 0, 2.4), (0, 0, 3.6)], [.13, .10, .08], 'Bark', 10); k.tube([(-.9, 0, 2.75), (.9, 0, 2.82)], [.06, .06], 'Bark', 9)
    breastplate(k, (0, -.10, 2.05), 1.35, m='Bronze'); helmet(k, (0, -.02, 3.25), 1.35, m='Bronze', trim='Gold')
    for i in range(15): q = (i - 7) * .17; k.tube([(0, .02 + sin(q) * .3, 3.72 + cos(q) * .16), (0, .02 + sin(q) * .62, 3.72 + cos(q) * .46)], [.05, .02], 'EnamelRed', 6, flat=.35)
    for s, f in ((-1, 'EnamelRed'), (1, 'Teal')): shield(k, (s * .78, -.12, 2.25), 1.15, (0, s * 8, s * 14), f, 'Bronze', 'Gold')
    for i, (x, r) in enumerate(((-.55, 24), (.55, -24), (-.35, 12), (.35, -12))): 
        with k.at((x * .6, .12, 1.15), (0, -r * .9, 0)): k.tube([(0, 0, 0), (0, 0, 2.9)], .025, 'Wood', 7); k.lathe([(.03, 0), (.07, .12), (.001, .42)], (0, 0, 2.88), 'Steel', 4)
    for i in range(7): q = k.r.uniform(0, T); sword(k, (cos(q) * .55, sin(q) * .55, 1.24), .8, (90, k.r.uniform(-20, 20), math.degrees(q)), 'Steel', 'Bronze')
    helmet(k, (.45, -.55, 1.18), 1.05, (0, 25, 30), 'Bronze'); skull(k, (-.42, -.6, 1.2), 1.0, (0, 0, -20))
@piece('things', 36000)
def col_column(k):
    """a broken column with its fallen drum: cover"""
    fl = lambda a, z: 1 - .055 * (np.sin(a * 20) > .1); k.block((0, 0, .15), (1.9, 1.9, .30), 'Marble', chip=1); k.lathe([(.86, .3), (.90, .42), (.80, .52), (.84, .62), (.74, .70)], m='Marble', n=40); prof = [(.72, z) for z in np.linspace(.70, 2.5, 9)]
    k.lathe(prof + [(.62, 2.62), (.3, 2.72), (.001, 2.6)], m='Marble', n=80, wob=lambda a, z: fl(a, z) * (1 - .25 * ss(2.0 + .5 * np.sin(a + 1), 2.6 + .5 * np.sin(a + 1), z)))
    with k.at((1.75, -.55, .70), (90, 0, 62)): k.lathe([(.001, -.6), (.70, -.6), (.70, .6), (.001, .6)], m='Marble', n=80, wob=fl)
    k.block((-1.3, -.9, .22), (.7, .5, .42), 'Marble', (12, 6, 34), chip=1.5); F.rubble(k, (.4, -.6, 0), (1.0, 1.0), 26, (.08, .26), 'Marble')
@piece('things', 50000)
def col_chariot(k):
    """a chariot that lost: one wheel off, the pole up"""
    with k.at((0, 0, .55), (0, 13, 0)):
        boards(k, 1.5, 1.1, 0, 6); f = lambda u, v: np.stack([np.cos((u - .5) * 3.5 + pi) * .82 + .1, np.sin((u - .5) * 3.5 + pi) * -.62, v * (.55 + .4 * np.cos((u - .5) * 3.0))], -1); k.slab(f, 37, 9, .05, 'EnamelRed', g=.5); u = np.linspace(0, 1, 37); k.tube(f(u, u * 0 + 1), .045, 'Gold', 8); k.tube(f(u, u * 0 + .05), .035, 'Gold', 7)
        [rosette(k, f(np.array([q]), np.array([.55]))[0] * (1.06, 1.06, 1), .13, eul((90, 0, 90 + (q - .5) * -200))) for q in (.3, .5, .7)]; k.tube([(-.6, 0, 0), (-1.8, 0, .1), (-2.7, .1, .55)], .055, 'Wood', 9); k.tube([(-2.6, -.6, .5), (-2.65, 0, .62), (-2.6, .6, .5)], .05, 'Wood', 8)
    F.wheel(k, (.25, -.80, .62), .62, (90, 0, 0)); F.wheel(k, (1.3, 1.25, .12), .62, (6, 8, 0), True); F.rubble(k, (.4, 0, 0), (.8, .8), 12, (.05, .14), 'Wood')
@piece('things', 60000)
def col_bones(k):
    """what was left of the elephant"""
    sp = spline([(-1.6, 0, .5), (-.8, 0, 1.35), (.2, 0, 1.6), (1.2, 0, 1.15), (1.8, .1, .35)], 26); [k.ball(p, (.12, .11, .13), 'Bone', 9) for p in sp]
    for i in range(3, 20):
        p = sp[i]; L = .55 + .75 * sin((i - 3) / 16 * pi)
        for s in (-1, 1):
            if (i * 7 + s) % 11 == 0: continue
            k.tube(spline([p, p + (0, s * L * .75, -.05), p + (0, s * L * .95, -p[2] * .55), p + (.05, s * L * .55, -p[2] + .04)], 12), np.linspace(.055, .03, 12), 'Bone', 7)
    c = A((-2.45, 0, .55)); k.ball(c, (.52, .46, .50), 'Bone', 20); k.ball(c + (-.15, 0, .36), (.40, .38, .28), 'Bone', 16); [k.ball(c + (-.38, s * .25, .10), (.13, .13, .15), 'Void', 10) for s in (-1, 1)]; k.ball(c + (-.50, 0, -.05), (.08, .13, .12), 'Void', 9)
    for s in (-1, 1): k.tube(spline([c + (-.35, s * .22, -.2), c + (-.9, s * .36, -.42), c + (-1.45, s * .40, -.25), c + (-1.8, s * .30, .25)], 18), np.linspace(.10, .015, 18), 'Swan', 10)
    [bone(k, (x, y, .07), (x + dx, y + dy, .09), .07) for x, y, dx, dy in ((.4, -1.1, .8, .1), (-.9, 1.2, .5, .5), (1.9, -.7, .1, .8))]; skull(k, (.9, -1.4, 0), 1.0)
@piece('things', 26000)
def col_rack(k):
    """weapons of the school: swords, tridents, a net, shields"""
    for s in (-1, 1): k.beam((s * 1.2, 0, 0), (s * 1.2, 0, 1.8), .12); k.block((s * 1.2, 0, .05), (.2, .8, .1), 'Wood', grain=.01)
    for z in (.55, 1.55): k.beam((-1.3, 0, z), (1.3, 0, z), .09)
    for i, x in enumerate((-1.0, -.72, -.44)): k.tube([(x, -.12, .05), (x, -.04, 2.1)], .022, 'Wood', 7); [k.tube([(x, -.04, 2.05), (x + s * .1, -.04, 2.15), (x + s * .1, -.04, 2.45)], [.016, .016, .003], 'Steel', 6) for s in (-1, 0, 1)]
    [sword(k, (x, -.10, 1.62), .8, (180, 0, 0), 'Steel', 'Bronze') for x in (-.1, .15, .4)]; shield(k, (.85, -.16, 1.0), 1.1, (0, 0, 0), 'EnamelRed', 'Bronze'); shield(k, (-.75, -.35, .45), .95, (-18, 0, 12), 'Teal', 'Bronze'); helmet(k, (0, 0, 1.62), 1.0, m='Bronze')
    P = [[(.1 + .6 * u, -.2 - .12 * sin(v * 3), .52 - .5 * v + .06 * sin(u * 6)) for v in np.linspace(0, 1, 9)] for u in np.linspace(0, 1, 9)]; [rope(k, q, .010) for q in P]; [rope(k, [p[j] for p in P], .010) for j in range(9)]
@piece('things', 22000)
def col_brazier(k):
    """a tripod of bronze with lion feet and a fire"""
    for q in np.arange(3) * T / 3 + pi / 2: d = A((cos(q), sin(q), 0)); k.tube(spline([d * .52 + (0, 0, .04), d * .42 + (0, 0, .3), d * .30 + (0, 0, .8), d * .44 + (0, 0, 1.25)], 14), .04, 'Bronze', 8); k.ball(d * .55 + (0, 0, .05), (.09, .09, .05), 'Bronze', 9); lionet_head(k, d * .46 + A((0, 0, 1.28)), q)
    k.ring((0, 0, .55), .36, .02, 'Bronze', 24, 6); k.lathe([(.05, 1.02), (.3, 1.08), (.52, 1.25), (.58, 1.42), (.62, 1.44), (.62, 1.48), (.54, 1.47), (.48, 1.32), (.001, 1.26)], m='Bronze', n=30); [k.rock((k.r.uniform(-.3, .3), k.r.uniform(-.3, .3), 1.40), .1, 'Coal') for _ in range(14)]
    for q, h in ((0, .8), (2, .6), (4, .65)): flame(k, (cos(q) * .16, sin(q) * .16, 1.42), h)
def lionet_head(k, at, q): k.ball(at, .085, 'Bronze', 9); k.ball(at + A((cos(q), sin(q), -.2)) * .07, .045, 'Gold', 8)
@piece('things', 60000)
def col_gong(k):
    """the gong that calls the next wave: strike it"""
    k.block((0, .05, .12), (3.4, 1.2, .24), 'Marble', chip=.6); k.block((0, .05, .32), (3.0, .9, .18), 'Trim', chip=.6)
    for s in (-1, 1): k.lathe([(.20, 0), (.20, .1), (.14, .16), (.13, 2.6), (.17, 2.68), (.14, 2.74), (.22, 2.9), (.22, 2.98)], (s * 1.25, .05, .40), 'Bronze', 20, wob=lambda a, z: 1 - .06 * (np.sin(a * 10) > 0) * (z > .2) * (z < 2.6)); k.ball((s * 1.25, .05, 3.5), .16, 'Gold', 12); [k.ball((s * 1.25, .05, 1.0 + i * .6), (.17, .17, .05), 'Gold', 12) for i in range(3)]
    k.tube([(-1.5, .05, 3.2), (0, .05, 3.42), (1.5, .05, 3.2)], .10, 'Bronze', 10); c = A((0, .05, 1.92)); r = np.linspace(0, .98, 12); [k.lathe([(max(q, .001), z) for q, z in zip(r[::-1] if s < 0 else r, 0 * r)] if False else [(.98, -.05), (1.0, 0), (.98, .05), (.90, .055), (.86, .03), (.62, .045), (.60, .07), (.56, .045), (.30, .06), (.28, .12), (.001, .16)], c, 'Gold', 56, rot=(90, 0, 0)) for s in (1,)]; k.lathe([(.98, 0), (.001, .02)], c + (0, .05, 0), 'Bronze', 40, rot=(-90, 0, 0))
    for i, q in enumerate(np.arange(24) * T / 24): k.ball(c + (cos(q) * .75, -.05, sin(q) * .75), (.07 if i % 2 else .04, .03, .07 if i % 2 else .04), 'Bronze', 8)
    [rope(k, [(s * .6, .05, 3.35), (s * .62, .05, 2.72)], .035) for s in (-1, 1)]
    with k.at((1.62, -.35, .35), (14, -10, 0)): k.tube([(0, 0, 0), (0, 0, 1.5)], .035, 'Wood', 8); k.ball((0, 0, 1.58), (.17, .17, .15), 'EnamelRed', 14); k.ring((0, 0, 1.5), .12, .02, 'Gold', 16, 5)
    for s in (-1, 1): P, f = cloth_net(.62, 1.9, 3, .05, 5 + s); [k.add(P + (s * 1.25, -.18, 3.12), ff, 'EnamelRed', g=.5) for ff in (f, f[:, ::-1])]
@piece('things', 40000)
def col_lever(k):
    """the winch of the fire lions: chains go into the wall"""
    k.block((0, 0, .15), (1.5, 1.1, .3), 'Trim', chip=1); [k.beam((s * .55, 0, .25), (s * .55, 0, 1.35), .16) for s in (-1, 1)]; k.tube([(-.75, 0, 1.1), (.75, 0, 1.1)], .13, 'Wood', 14); [k.ring((x, 0, 1.1), .15, .025, 'Iron', 18, 6, turn=eul((0, 90, 0))) for x in (-.4, .4)]; [k.ring((x, 0, 1.1), .16, .028, 'Iron', 16, 6, turn=eul((0, 90, 0))) for x in np.linspace(-.28, .28, 8)]
    for s in (-1, 1): [k.tube([(s * .72, 0, 1.1), (s * .72, cos(q) * .55, 1.1 + sin(q) * .55)], .028, 'Wood', 7) for q in np.arange(4) * T / 4 + .4]; k.ball((s * .74, 0, 1.1), .08, 'Bronze', 10)
    k.chain([(0, .15, 1.1), (0, .8, .9), (0, 1.5, .25)], .16, .10, .018); lion(k, (0, -.42, .62), .24); k.box((0, -.30, .62), (.6, .2, .6), 'Marble')
@piece('things', 90000)
def col_well(k):
    """the well of Asclepius: a round basin, his staff with the snake, water that heals"""
    [k.lathe([(r, z), (r, z + .15), (r - .08, z + .19), (r - .4, z + .19)], m='Marble', n=64) for r, z in ((2.3, 0), (2.0, .16))]; k.lathe([(1.62, .32), (1.70, .40), (1.58, .48), (1.55, .86), (1.72, .96), (1.74, 1.06), (1.50, 1.08), (1.42, 1.0), (1.40, .6), (.001, .55)], m='Marble', n=72); k.lathe([(1.43, .93), (.001, .945)], m='Healing', n=48)
    for i, q in enumerate(np.arange(16) * T / 16):
        with k.at((cos(q) * 1.57, sin(q) * 1.57, .67), (0, 0, math.degrees(q) + 90)): (rosette(k, (0, -.01, 0), .15, STAND, 'Gold', 'Emerald') if i % 2 else k.ball((0, 0, 0), (.13, .05, .13), 'Trim', 12))
    k.lathe([(.50, .5), (.44, .9), (.30, 1.02), (.26, 1.5), (.34, 1.6), (.70, 1.72), (.86, 1.90), (.90, 1.92), (.86, 1.96), (.60, 1.84), (.001, 1.80)], m='Marble', n=48, wob=lambda a, z: 1 + .04 * np.abs(np.sin(a * 8)) * (z > 1.62)); k.lathe([(.80, 1.90), (.001, 1.91)], m='Healing', n=36)
    k.tube([(0, 0, 1.8), (.02, 0, 3.0), (0, 0, 4.0)], [.075, .06, .07], 'Gold', 12); k.ball((0, 0, 4.05), .13, 'Gold', 12); q = np.linspace(0, 1, 90); k.tube(np.stack([np.cos(q * 5.2 * T / 1.6) * (.20 - .05 * q), np.sin(q * 5.2 * T / 1.6) * (.20 - .05 * q), 1.9 + q * 1.85], 1), .015 + .055 * np.sin(np.clip(q * 1.02, 0, 1) * pi) ** .4, 'Emerald', 10); e = A((.12, -.20, 3.86)); k.ball(e, (.09, .15, .07), 'Emerald', 12); [k.ball(e + (s * .05, -.07, .045), .022, 'Ruby', 7) for s in (-1, 1)]; k.tube([e + (0, -.14, -.01), e + (0, -.24, -.04)], .008, 'Ruby', 5)
    for q in np.arange(4) * T / 4 + pi / 4: d = A((cos(q), sin(q), 0)); k.tube(spline([d * .84 + (0, 0, 1.90), d * 1.02 + (0, 0, 1.80), d * 1.12 + (0, 0, 1.35), d * 1.16 + (0, 0, .95)], 12), [.045] * 6 + [.035] * 6, 'Healing', 8)
    for i, q in enumerate((-2.2, -1.6, -1.0, .4, 2.4)): vase(k, (cos(q) * 2.02, sin(q) * 2.02, .35), (.42, .3, .5, .36, .45)[i], ('Clay', 'Teal')[i % 2])
    [petal(k, (cos(q) * 1.15 + .0, sin(q) * 1.15, .95), (cos(q + j), sin(q + j), 0), (cos(q + j) * .5, sin(q + j) * .5, 1), .16, .09, 'JPink', .3, .008) for q in (.3, 2.5, 4.4) for j in np.arange(7) * T / 7]
@piece('things', 90000)
def col_corner(k):
    """the corner of the two who live here: an awning of red stripes, a table with scales, amphorae, bandages, a cage"""
    for x, y, h in ((-2.4, -1.2, 2.5), (2.4, -1.2, 2.5), (-2.4, 1.3, 3.1), (2.4, 1.3, 3.1)): k.lathe([(.12, 0), (.09, .1), (.05, .15), (.045, h - .1), (.08, h), (.001, h + .16)], (x, y, 0), 'Bronze', 12)
    f = lambda u, v: np.stack([(u - .5) * 5.1, 1.45 - v * 3.0, 3.12 - v * .62 - .16 * np.sin(v * pi) - .05 * np.abs(np.sin(u * 5 * pi))], -1)
    for i in range(10): k.slab(lambda u, v: f((i + u) / 10, v), 5, 15, .02, 'EnamelRed' if i % 2 else 'Linen', g=.5); c = f(np.array([(i + .5) / 10]), np.array([1.]))[0]; k.add([c + (-.25, 0, 0), c + (.25, 0, 0), c + (0, 0, -.36), c + (-.25, .01, 0), c + (.25, .01, 0), c + (0, .01, -.36)], [(0, 2, 1), (3, 4, 5)], 'Linen' if i % 2 else 'EnamelRed', smooth=False)
    k.block((-1.05, .55, .86), (2.1, .85, .09), 'Marble', chip=.3); [k.lathe([(.16, 0), (.10, .1), (.07, .4), (.13, .75), (.16, .82)], (x, .55, 0), 'Bronze', 14) for x in (-1.8, -.3)]; [k.block((x, .95, 1.4), (.06, .3, 0.0001 + .02), 'Wood') for x in ()]
    z = .91; k.lathe([(.12, 0), (.03, .05), (.025, .5), (.001, .52)], (-1.5, .5, z), 'Gold', 12); k.tube([(-1.85, .5, z + .46), (-1.15, .5, z + .50)], .014, 'Gold', 6); [(k.lathe([(.001, 0), (.10, .02), (.13, .05), (.10, .04), (.001, .02)], (x, .5, z + .16), 'Gold', 14), [k.tube([(x, .5, z + h), (x + cos(q) * .12, .5 + sin(q) * .12, z + .2)], .004, 'Gold', 4) for q in (0, 2, 4)]) for x, h in ((-1.85, .46), (-1.15, .50))]; k.coins(A([(-1.0 + .3 * k.r.random(), .4 + .4 * k.r.random(), z + .01 * i) for i in range(16)]), A([(0, 0, 1)] * 16), .035)
    [k.lathe([(.05, 0), (.055, .1), (.02, .15), (.03, .2)], (-.55 + .13 * i, .7, z), m, 10) for i, m in enumerate(('Ruby', 'Emerald', 'Sapphire', 'Healing'))]; [k.tube([(-.6 + .16 * i, .35, z + .05), (-.48 + .16 * i, .35, z + .05)], .05, 'Linen', 10) for i in range(3)]; vase(k, (-1.75, .75, z), .3, 'Teal')
    for i, (x, y, h) in enumerate(((.55, 1.05, .95), (.95, 1.15, 1.05), (1.35, 1.0, .9), (.75, .65, .7), (2.0, .9, 1.1))): vase(k, (x, y, 0), h, 'Clay', (0, 4 - 2 * i, 0))
    k.block((1.55, .15, .24), (1.3, .5, .1), 'Wood', grain=.01); [k.block((x, .15, .1), (.1, .45, .2), 'Wood') for x in (1.05, 2.05)]; k.ball((1.55, .15, .33), (.6, .22, .06), 'EnamelRed', 14); k.sheet(lambda u, v: np.stack([-2.4 + u * 4.8, -1.3 + v * 1.4, 0 * u + .02 + .01 * np.sin(u * 20) * v], -1), 30, 8, 'Banner'); F.chest(k, (-2.0, -.55, .02), .8, (0, 0, 24)); shield(k, (2.35, -.9, .55), .9, (-14, 0, -20), 'EnamelRed', 'Bronze')
@piece('things', 60000)
def col_victory(k):
    """winged Victory on her globe, wreath in the hand"""
    k.block((0, 0, .2), (1.5, 1.5, .4), 'Marble', chip=.5); k.block((0, 0, .95), (1.15, 1.15, 1.1), 'Marble', chip=.4); [k.block((0, 0, z), (1.35, 1.35, .12), 'Trim', chip=.4) for z in (.46, 1.54)]; relief(k, (0, -.59, .97), .95, .85, lambda X, Z: .05 * np.maximum((np.abs(np.hypot(X, Z) - .30) < .05) * (1 + .3 * np.sin(np.arctan2(Z, X) * 24)), (np.hypot(X, Z) < .16) * .9), 70, 60, 'Gold'); k.ball((0, 0, 1.95), .36, 'Bronze', 22); k.ring((0, 0, 1.95), .37, .03, 'Gold', 30, 6, turn=eul((20, 14, 0)))
    b = 2.28; wind = lambda a, z: 1 + (.11 * np.sin(a * 9 + z * 5) + .05 * np.sin(a * 17 - z * 4)) * np.clip(1.25 - z, 0, 1); k.lathe([(.36, .02), (.31, .3), (.25, .6), (.185, .88), (.15, 1.02), (.185, 1.2), (.19, 1.34), (.15, 1.46), (.06, 1.53)], (0, 0, b), 'Marble', 60, wob=wind); k.ring((0, 0, b + 1.0), .16, .022, 'Gold', 26, 6); k.tube([(0, -.02, b + 1.5), (0, -.03, b + 1.62)], .055, 'Marble', 10); h = A((0, -.04, b + 1.74)); k.ball(h, (.095, .11, .13), 'Marble', 18); k.ball(h + (0, -.105, -.01), (.018, .03, .03), 'Marble', 8); [k.ball(h + (cos(q) * .085, .03 + sin(q) * .07, .06 + .03 * sin(q * 3)), .05, 'Marble', 9) for q in np.arange(10) * T / 10]; k.ball(h + (0, .13, .03), .06, 'Marble', 10)
    k.tube(spline([(.17, 0, b + 1.40), (.36, -.12, b + 1.45), (.50, -.3, b + 1.72), (.52, -.36, b + 1.95)], 14), np.linspace(.06, .032, 14), 'Marble', 10); w = A((.52, -.38, b + 2.16)); [k.ball(w + (cos(q) * .17, 0, sin(q) * .17), (.05, .02, .025), 'Gold', 7, rot=(0, -math.degrees(q) + 50, 0)) for q in np.arange(26) * T / 26]
    k.tube(spline([(-.17, 0, b + 1.40), (-.32, .02, b + 1.12), (-.30, -.18, b + .95)], 12), np.linspace(.058, .032, 12), 'Marble', 10); k.tube([(-.31, -.2, b + .7), (-.29, -.2, b + 1.6), (-.27, -.16, b + 2.0)], [.016, .016, .01], 'Gold', 6); [k.tube([(-.28, -.18, b + 1.5 + .05 * i), (-.28 + s * .16, -.18, b + 1.68 + .05 * i)], [.02, .004], 'Gold', 5, flat=.4) for i in range(8) for s in (-1, 1)]
    for s in (-1, 1):
        for row, (n, L, w_, y) in enumerate(((13, 1.15, .085, .24), (11, .72, .075, .20), (9, .42, .06, .165))):
            for i in range(n): t = i / (n - 1); r = A((s * (.10 + .62 * t ** .8), y + .05 * t, b + 1.36 + .62 * t - .1 * t * t)); d = unit(A((s * (.10 + .55 * t), .12, -1 + 1.25 * t))); petal(k, r, (0, 1, 0), d, L * (.75 + .5 * t), w_ * 2, 'Marble', .06, .016, .3 + .4 * (i % 2))
        k.tube(spline([(s * .06, .14, b + 1.30), (s * .34, .20, b + 1.75), (s * .74, .24, b + 1.92)], 12), np.linspace(.07, .035, 12), 'Marble', 9)
@piece('things', 26000)
def col_standard(k):
    """a vexillum: eagle, wreaths, a red cloth with gold"""
    k.lathe([(.32, 0), (.32, .1), (.22, .16), (.12, .3), (.05, .34)], m='Bronze', n=20); k.tube([(0, 0, .3), (0, 0, 3.7)], .032, 'Wood', 9); k.tube([(-.55, 0, 3.05), (.55, 0, 3.05)], .025, 'Gold', 8); [k.ball((s * .57, 0, 3.05), .05, 'Gold', 9) for s in (-1, 1)]; P, f = cloth_net(1.0, 1.35, 2.5, .05, 4); [k.add(P + (0, -.05, 3.03), ff, 'EnamelRed', g=.6) for ff in (f, f[:, ::-1])]; rosette(k, (0, -.13, 2.45), .24, STAND); [k.ball((x, -.06, 1.66), .03, 'Gold', 6) for x in np.linspace(-.48, .48, 11)]; [k.ring((0, 0, z), .13, .035, 'Gold', 18, 6, turn=STAND) for z in (1.3, 1.0)]
    e = A((0, 0, 3.75)); k.ball(e + (0, 0, .12), (.08, .08, .13), 'Gold', 10); k.ball(e + (0, -.05, .28), .05, 'Gold', 8); k.tube([e + (0, -.09, .28), e + (0, -.14, .25)], [.02, .003], 'Gold', 5); [k.tube([e + (s * .05, 0, .18), e + (s * (.2 + .02 * i), .02, .34), e + (s * (.26 + .03 * i), .03, .52 - .06 * i)], [.03, .03, .005], 'Gold', 5, flat=.4) for s in (-1, 1) for i in range(5)]
@piece('things', 30000)
def col_spikes(k):
    """a plate of iron that hides thirteen spikes (they are col_spike)"""
    k.block((0, 0, -.02), (2.0, 2.0, .10), 'Iron', cell=.2, chip=.3); [k.block((s * .98, 0, .03), (.12, 2.08, .08), 'Bronze', cell=.2) or k.block((0, s * .98, .03), (2.08, .12, .08), 'Bronze', cell=.2) for s in (-1, 1)]
    for x in (-.66, 0, .66): [k.ring((x, y, .035), .10, .022, 'Bronze', 14, 5) for y in (-.66, 0, .66)]; [k.ball((x, y, .02), (.085, .085, .02), 'Void', 9) for y in (-.66, 0, .66)]
@piece('things', 6000)
def col_spike(k): [k.lathe([(.055, -.9), (.05, .35), (.075, .42), (.001, .95)], (x, y, 0), 'Steel', 8) for x in (-.66, 0, .66) for y in (-.66, 0, .66)]

# ================================================================ the stair under the candle and the cave
@piece('cave', 90000)
def cave_stair(k):
    """nineteen steps down (2.6 wide, 6.8 long, 4.2 deep; top edge at y = -3.4), walls of old Roman stone, a rim with two lions, an arch at the foot"""
    n = 19; run = 6.8 / n; h = 4.2 / n
    for i in range(n): k.block((0, -3.4 + run * (i + .5), -h * (i + 1) - .3 + h), (2.62, run + .02, .6), 'Trim', cell=.22, chip=1.6, bev=.03, wear=1, dent=lambda p: p - np.stack([p[:, 0] * 0, p[:, 0] * 0, .05 * np.exp(-(p[:, 0] / .5) ** 2) * (p[:, 2] > 0)], 1))
    for s in (-1, 1):
        for j in range(8):
            z = -.02 - .52 * (j + 1)
            y0 = max(-3.4, -3.4 + (-z - .7) / 4.2 * 6.8)
            y = y0
            while y < 3.35: w = min(k.r.uniform(.6, 1.3), 3.4 - y); k.block((s * 1.52, y + w / 2, z + .26), (.42, w - .015, .505), 'Stone' if k.r.random() < .8 else 'Trim', cell=.22, chip=1, rough=.02); y += w
        course_y = [(-3.55 + i * .99) for i in range(8)]; [k.block((s * 1.62, y + .5, .16), (.56, .96, .38), 'Marble', chip=1, cell=.25) for y in course_y if y < 3.6]
        k.block((s * 1.62, -3.75, .45), (.7, .7, .95), 'Marble', chip=.8)
        with k.at((s * 1.62, -3.75, .92), size=1.7): lionet(k, (0, 0, 0))
        with k.at((s * 1.30, 1.2, -2.0), size=.8): flame(k, (0, 0, .25), .36); k.lathe([(.02, 0), (.05, .06), (.12, .2), (.14, .24), (.001, .2)], m='Bronze', n=12); k.tube([(s * .25, 0, .05), (0, 0, .02)], .03, 'Bronze', 6)
        k.tube([(s * 1.27, -3.3, .1), (s * 1.27, 2.6, -3.3)], .03, 'Bronze', 7)
    k.wedge_ring((0, 3.2, -2.75), 1.02, 1.42, .5, 11, 'Marble', key=.15); k.block((0, 3.62, .16), (3.8, .5, .38), 'Marble', chip=1); [k.block((x, 3.45, -.55), (w, .4, 1.2), 'Stone', chip=1) for x, w in ((-.9, .9), (0, .85), (.9, .9))]
    lion(k, (0, 3.24, -.75), .36, 'Trim')
def rocky(k, P, m='Rock', amp=.5, seed=3, g=None, **kw):
    """a net pushed in and out like broken rock"""
    P = np.asarray(P, float); s = P.shape; q = P.reshape(-1, 3); du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1); N = unit(np.cross(du, dv)).reshape(-1, 3); d = F.crag(q, 1.9, seed) * amp if False else amp * (.9 * fbm(q * .55, seed, 5) + .35 * np.abs(nz(q * 1.7, seed + 4)) + .12 * nz(q * 5, seed + 9)); k.net((q + N * d[:, None]).reshape(s), m, g=g, **kw)
@piece('cave', 160000)
def cave_hall(k):
    """the cave: 15 x 13 m, floor at z = 0, stair foot at (0, -6.5). A Roman street came down here with the rock: columns, a mosaic, a boat of stone"""
    q = np.linspace(-.42 * pi - pi * 0, 1.42 * pi, 150); wall = np.stack([[(cos(a) * (7.4 + .5 * sin(a * 5)) * (1 - .10 * t * t), sin(a) * (6.4 + .4 * cos(a * 4)) * (1 - .10 * t * t), t * (5.6 if sin(a) > -.1 else 5.6 + 2.6 * (sin(a) + .1))) for t in np.linspace(-.05, 1, 46)] for a in q]); rocky(k, wall, amp=.95, flip=True, dark=.85)
    X, Yy = np.meshgrid(np.linspace(-8, 8, 110), np.linspace(-7.2, 7.2, 100), indexing='ij'); flat = np.exp(-(X / 1.5) ** 2) * (Yy < 1.5); r = np.hypot(X, Yy - 1.8); Z = (.10 * fbm(np.stack([X, Yy, X * 0], -1).reshape(-1, 3) * .9, 7, 4).reshape(X.shape) + .02) * (1 - np.maximum(flat, r < 2.6)) - .02; k.net(np.stack([X, Yy, Z], -1), 'Rock', flip=False, g=.4)
    for i in range(14):    # the old street
        for j in range(3): k.block((-.85 + .85 * j + k.r.uniform(-.03, .03), -6.6 + .62 * i, .0), (.82, .59, .14), 'Trim' if (i + j) % 5 else 'Marble', (k.r.uniform(-1.5, 1.5), k.r.uniform(-1.5, 1.5), k.r.uniform(-2, 2)), chip=1.4, cell=.2) if k.r.random() > .10 else None
    for R, n, m in ((2.5, 44, 'Trim'), (2.1, 40, 'Marble'), (1.72, 34, 'EnamelRed'), (1.36, 28, 'Marble'), (1.0, 20, 'Coal'), (.64, 14, 'Marble')):      # a round mosaic: here the bubble stands
        for a in np.arange(n) * T / n: k.block((cos(a) * R, 1.8 + sin(a) * R, .045), (T * R / n - .015, .35, .07), m if k.r.random() > .12 else 'Trim', (0, 0, math.degrees(a) + 90), cell=.2, chip=.6, bev=.01) if k.r.random() > .05 else None
    for x, y, h, t in ((-3.6, 3.6, 4.2, 0), (3.6, 3.7, 2.6, 4), (-4.4, -.4, 1.5, -7), (4.5, .3, 3.6, 3)):
        with k.at((x, y, 0), (0, t, 0)): k.block((0, 0, .12), (1.1, 1.1, .3), 'Marble', chip=1.2); k.lathe([(.46, .27), (.50, .36), (.42, .44), (.45, .5), (.38, .56)] + [(.37, z) for z in np.linspace(.6, h - .2, 6)] + [(.30, h), (.001, h - .12)], m='Marble', n=48, wob=lambda a, z: 1 - .06 * (np.sin(a * 16) > .1) * (z > .58)); h > 4 and [petal(k, (cos(q_) * .3, sin(q_) * .3, h - .25), (cos(q_), sin(q_), 0), (cos(q_) * .3, sin(q_) * .3, 1), .5, .3, 'Trim', .5, .03) for q_ in np.arange(8) * T / 8]
    with k.at((2.4, -2.6, .36), (90, 0, 25)): k.lathe([(.001, -.8), (.36, -.8), (.36, .8), (.001, .8)], m='Marble', n=48, wob=lambda a, z: 1 - .06 * (np.sin(a * 16) > .1))
    for i in range(34): a = k.r.uniform(-.35 * pi, 1.35 * pi); r = k.r.uniform(.72, .92); h = k.r.uniform(.4, 1.7) * (1 if sin(a) > 0 else .5); p = A((cos(a) * 7 * r, sin(a) * 6 * r, -.1)); k.lathe([(.30 * h ** .5, 0), (.20 * h ** .5, h * .3), (.10 * h ** .5, h * .7), (.001, h)], p, 'Rock', 12, wob=lambda t, z: 1 + .14 * np.sin(t * 3 + z * 6))
    for x, y, s in ((-5.4, 2.2, 1.0), (5.5, 2.8, 1.2), (-2.0, 5.2, .9), (1.6, 5.4, .7), (5.6, -2.4, .7), (-5.6, -2.2, .8)):
        for i in range(8): d = unit(A((k.r.uniform(-.7, .7), k.r.uniform(-.7, .3), 1))); L = s * k.r.uniform(.4, 1.3); b = A((x + k.r.uniform(-.4, .4), y + k.r.uniform(-.3, .3), -.1)); w = L * .11; k.tube([b, b + d * L * .72, b + d * L], [w, w * .9, .004], 'Night', 6, smooth=False)
    for i, (x, y, h) in enumerate(((-3.0, -4.0, .7), (-3.4, -3.6, .55), (-2.7, -3.4, .4), (3.4, -4.3, .8), (3.9, -3.9, .5))): vase(k, (x, y, 0), h, 'Clay', (0, 8 * (i % 3 - 1), 0))
    skull(k, (-2.3, -1.2, 0), 1, (0, 0, 40)); [bone(k, (-2.6 + .3 * i, -.9, .05), (-2.2 + .3 * i, -.6 - .3 * i, .05), .035) for i in range(3)]; helmet(k, (-2.0, -.75, .02), 1, (0, 40, 20), 'Bronze'); shield(k, (4.2, 1.6, .5), 1.0, (-25, 0, -30), 'EnamelRed', 'Bronze'); F.torch(k, (-1.9, -5.0, 1.4)) if False else None
    with k.at((-5.2, .9, 0), (0, 0, 60), .85): statue(k, 1)
    with k.at((.0, 5.0, 0), (0, 0, 0), 1.15): statue(k, 0)
F.LOOK.setdefault('Night', _c((.16, .06, .32), (.55, .25, 1), .5, 1.2))

# ================================================================ the audience: seated at the origin (seat at z 0, feet at -.42), looking to -Y
POSES = dict(a='lap', b='cheer', c='fist', d='clap', e='wave', f='lean', g='stand', h='point', i='drink')
def fan(pose, kind, lod, seed):
    """kind 0 = toga, 1 = stola and veil, 2 = tunic, 3 = soldier. FArm and FSleeve are what the shader lifts when the crowd goes wild"""
    n = (12, 8, 5)[lod]; up = pose in ('stand', 'wave', 'hold', 'bound')
    def f(k):
        r = k.r; hip = A((0, .10, .10)) if not up else A((0, -.10, .42)); lean = {'lean': -.20, 'cheer': -.04, 'point': -.10}.get(pose, 0); ch = hip + (0, lean * .7, .34); nk = hip + (0, lean, .53); hd = nk + (0, -.02 + lean * .15, .155); kn = [A((s * .13, -.30, .06)) if not up else A((s * .10, -.14, .02)) for s in (-1, 1)]; ft = [A((s * .12, -.28, -.40)) if not up else A((s * .11, -.10, -.40)) for s in (-1, 1)]
        ws = [hip + (0, 0, -.06), hip + (0, 0, .10), ch, nk - (0, 0, .07), nk]; fold = (lambda t: 1 + .07 * np.sin(t * 5 + seed)) if lod < 2 else None; k.tube(ws, [.165, .15, .175, .13, .05], 'FCloth', n + 4 if lod < 2 else n, flat=.72, shape=fold, up=(0, 1, 0), g=.5)
        long_ = kind < 2
        for i in (0, 1):
            k.tube([hip + ((-.07, .07)[i], 0, -.01), kn[i]], [.085, .068], 'FCloth', n, g=.45)
            k.tube([kn[i], (kn[i] + ft[i]) / 2, ft[i] + (0, 0, .05)], [.066, .075 if long_ else .05, .085 if long_ else .034], 'FCloth' if long_ else 'FSkin', n, g=.5); lod < 2 and k.ball(ft[i] + (0, -.05, .025), (.04, .09, .03), 'FHair', n)
        if lod < 2 and long_: P = [[hip + (x * .17, -.02, .03 + .02 * cos(x * 9)), (kn[0] + kn[1]) / 2 + (x * .21, -.05, .055 + .015 * cos(x * 12 + 1)), (ft[0] + ft[1]) / 2 + (x * (.23 + .02 * cos(x * 10)), -.10 + .03 * cos(x * 14), .07)] for x in np.linspace(-1, 1, 15 if lod == 0 else 9)]; k.net(A(P), 'FCloth', g=.6, flip=True)
        if lod < 2 and kind == 0: k.tube(spline([hip + (.15, -.05, -.02), ch + (.05, -.15, -.10), ch + (-.10, -.13, .10), nk + (-.13, .02, -.05), ch + (-.08, .14, .0)], 16), [.05] * 8 + [.06] * 8, 'FCloth', n, flat=.5, g=.8); k.tube(spline([hip + (.12, -.09, .0), ch + (.03, -.165, -.06), nk + (-.11, -.06, -.04)], 12), .012, 'FTrim', 5)
        if kind == 3 and lod < 2: k.tube([hip + (0, 0, .06), ch, nk - (0, 0, .08)], [.17, .19, .14], 'FProp', n + 2, flat=.74, g=.5)
        # head
        k.tube([nk - (0, 0, .03), hd], .05, 'FSkin', max(5, n - 2), g=.42); k.ball(hd, (.088, .10, .118), 'FSkin', n + 4 if lod == 0 else n, g=.5)
        if lod == 0: k.ball(hd + (0, -.10, -.012), (.014, .022, .026), 'FSkin', 7, g=.5); [k.ball(hd + (s * .034, -.088, .018), (.014, .010, .011), 'Swan', 7) for s in (-1, 1)]; [k.ball(hd + (s * .034, -.097, .017), .0062, 'Coal', 6) for s in (-1, 1)]; k.ball(hd + (0, -.090, -.052), (.027, .008, .015 if pose in ('cheer', 'fist', 'stand', 'wave') else .006), 'EnamelRed', 8); [k.ball(hd + (s * .09, 0, 0), (.014, .024, .032), 'FSkin', 7) for s in (-1, 1)]; [k.tube([hd + (s * .018, -.098, .046), hd + (s * .036, -.093, .054), hd + (s * .054, -.082, .046)], .005, 'FHair', 4) for s in (-1, 1)]
        if kind == 1: k.ball(hd + (0, .035, .02), (.112, .105, .135), 'FTrim', n + 2, g=.7); lod < 2 and k.tube([hd + (0, .10, .0), nk + (0, .13, -.05), ch + (0, .15, -.1)], [.09, .13, .15], 'FCloth', n, flat=.4, g=.7)
        elif kind == 3: k.ball(hd + (0, .012, .04), (.108, .118, .112), 'FProp', n + 2); lod < 2 and [k.tube([hd + (0, .05 + sin(q) * .09, .09 + cos(q) * .07), hd + (0, .05 + sin(q) * .17, .09 + cos(q) * .15)], [.02, .008], 'FTrim', 4) for q in np.linspace(-1.2, 1.5, 9 if lod == 0 else 5)]
        else: k.ball(hd + (0, .028, .034), (.096, .094, .104), 'FHair', n); kind == 0 and lod < 2 and [k.ball(hd + (cos(q) * .10, sin(q) * .11 + .01, .045), (.022, .012, .018), 'FProp', 5) for q in np.arange(12 if lod == 0 else 7) * T / (12 if lod == 0 else 7)]
        # arms: shoulder, elbow, hand
        sh = [nk + (s * .165, .0, -.075) for s in (-1, 1)]; J = dict(lap=[(-.05, -.10, -.22), (.10, -.26, -.27)], cheer=[(-.10, -.06, .20), (-.06, -.08, .46)], fist=[(-.10, -.10, .10), (-.03, -.12, .36)], clap=[(-.05, -.16, -.16), (.13, -.36, -.03)], wave=[(-.12, -.02, .20), (-.16, -.05, .47)], lean=[(.02, -.20, -.20), (.12, -.17, .02)], stand=[(-.12, -.05, .18), (-.14, -.08, .44)], point=[(-.02, -.24, -.02), (.02, -.50, .02)], hail=[(-.10, -.16, .10), (-.08, -.26, .36)], hold=[(-.07, -.08, -.20), (-.02, -.26, -.08)], bound=[(-.03, .10, -.22), (.15, .16, -.36)], drink=[(-.05, -.20, -.14), (.09, -.22, .10)])[pose]
        k.J = dict(hip=hip, ch=ch, nk=nk, hd=hd, kn=kn, ft=ft, hand=[], elbow=[])
        for i, s in enumerate((-1, 1)):
            q = J if i == 1 or pose in ('cheer', 'clap', 'stand', 'lean', 'lap', 'bound') else [(-.05, -.10, -.22), (.10, -.26, -.27)]; m = lambda p: A((-p[0] * s * -1 if False else p[0] * -s, p[1], p[2])); e, h = sh[i] + m(q[0]), sh[i] + m(q[1]); k.tube([sh[i], (sh[i] + e) / 2, e], [.068, .072, .052], 'FSleeve', n, g=.55); k.tube([e, h], [.040, .028], 'FArm', max(5, n - 2), g=.5); k.ball(h + unit(h - e) * .035, (.034, .030, .042), 'FArm', max(5, n - 3), g=.5); k.J['hand'].append(h); k.J['elbow'].append(e)
            if i == 1 and pose == 'wave' and lod < 2: P = np.stack([[h + (.02 + u * .34, .03 * sin(u * 7), .10 - v * .24 + .05 * sin(u * 6)) for v in np.linspace(0, 1, 4)] for u in np.linspace(0, 1, 9)]); k.net(P, 'FArm' if False else 'FTrim'); k.net(P, 'FTrim', flip=True)
            if i == 1 and pose == 'drink' and lod < 2: k.lathe([(.03, 0), (.01, .03), (.04, .08), (.045, .12)], h + (0, -.04, 0), 'FProp', 8)
    return f
KIND = dict(a=(0, 1), b=(2, 0), c=(2, 3), d=(1, 0), e=(1, 2), f=(0, 2), g=(2, 0), h=(0, 3), i=(2, 1))
for p_, w_ in POSES.items():
    for v_ in (0, 1):
        for l_ in (0, 1, 2): MAKE[f'fan_{p_}{v_}_{l_}'] = (lambda q=w_, z=KIND[p_][v_], l=l_, s=ord(p_) + v_: (lambda k: (setattr(k, 'limit', (9000, 900, 220)[l]), fan(q, z, l, s)(k))[1]))(); GROUPS.setdefault('fans', []).append(f'fan_{p_}{v_}_{l_}')
if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Realm'), os.path.join(F.GAME, 'Temp', 'colosseum'), dict(podium=(20, 2), cavea=(24, 3), arcade=(24, 4), things=(26, 2.5), cave=(30, 4), fans=(14, .5)))
