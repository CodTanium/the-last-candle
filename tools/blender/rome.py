"""The people and the desert round the colosseum: three flocks (army, senate, people), the court of Julius Caesar, prisoners with their guards, the ruins of a dead city in the sand, the lamps of the night games (Blender 5.3, no window).
Metres, front = -Y, ground at z = 0; a person sits at z 0 with the feet at -.42 (as in colosseum.py).     blender -b -P tools/blender/rome.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Realm/{soul,des,cap,col}_*.fbx, pictures in src/game/Temp/colosseum. Own work, free to share.
What it is made after: the seating law of Augustus (senators on the podium, knights behind them, the toga for citizens, dark cloaks high up); the dictator's twenty-four lictors with rods and axes, the Spanish guard, the purple and gold dress and the
laurel that the Senate gave Caesar; the lorica segmentata, the crosswise crest of the centurion and the skins of the standard bearers on Trajan's column; the condemned on the mosaic of Zliten; the great colonnade, the arch and the tower tombs of Palmyra; the head of Constantine.
soul_<who>_<pose>_<detail>: the pose letter tells Unity where the shoulders are (ColosseumBuilder.Fan); three details: 0 near, 1 middle, 2 far. Unity puts them together to flocks."""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import colosseum as C, fortress as F
from colosseum import A, fan, STAND, _c, cloth_net, sword, helmet, shield, breastplate, skull, bone, flame, vase, relief
from fortress import np, T, pi, cos, sin, unit, spline, eul, nz, fbm
MAKE = {}; GROUPS = {}
F.LOOK.update(FSteel=_c((.32, .33, .36), (.62, .64, .68), .6), FWhite=_c((.80, .77, .70), (.98, .96, .90)), FPurple=_c((.26, .03, .30), (.48, .08, .50)), FGold=_c((.62, .40, .10), (.95, .70, .26), .6), FRed=_c((.42, .03, .03), (.68, .08, .06)), FDark=_c((.12, .09, .07), (.28, .21, .15)), FBread=_c((.42, .2, .06), (.66, .38, .15)), FGlow=_c((1, .5, .1), (1, .8, .3), 0, 2.4), CoSand=_c((.70, .52, .32), (.92, .72, .46)))
def piece(group, tris=60000):
    def d(f):
        def g(k): k.limit = tris; f(k)
        g.__doc__ = f.__doc__; MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
def dressed(k, m):
    """from here on these surfaces are others"""
    old = type(k).add; k.add = lambda vs, fs, q, *a, **w: old(k, vs, fs, m.get(q, q), *a, **w)
STILL = dict(FArm='FSkin', FSleeve='FCloth')                 # arms that hold something do not fly up with the crowd

# ================================================================ what they wear and hold. L = detail 0..2, J = the joints of the body
def n_(L, a=10): return (a, max(5, a - 3), 5)[L]
def segments(k, J, L, m='FSteel'):
    """lorica segmentata: hoops round the body, plates on the shoulders, red scarf"""
    h, c, n = J['hip'], J['ch'], J['nk']; N = n_(L, 14)
    for i in range((5, 3, 0)[L]): t = i / 4 if L == 0 else i / 2; p = h + (c + (0, 0, .06) - h) * t; k.lathe([(.158 + .02 * t, -.045), (.182 + .02 * t, -.03), (.180 + .02 * t, .03), (.155 + .02 * t, .045)], p, m, N, g=.35 + .1 * (i % 2), wob=lambda a, z: 1 - .24 * np.sin(a) ** 2)
    if L == 2: k.tube([h, c, n - (0, 0, .08)], [.18, .20, .14], m, 6, flat=.76); return
    for s in (-1, 1): [k.tube([n + (s * (.10 + .045 * i), -.10, -.055 - .035 * i), n + (s * (.11 + .05 * i), .0, -.015 - .035 * i), n + (s * (.10 + .045 * i), .10, -.055 - .035 * i)], .034, m, 6, flat=.45, g=.6) for i in range(3 if L == 0 else 1)]
    k.tube([n + (-.09, .02, -.02), n + (0, -.09, -.05), n + (.09, .02, -.02)], .04, 'FRed', 7); L == 0 and [k.ball(c + (s * .05, -.165, .06 - .05 * j), .012, 'FGold', 6) for s in (-1, 1) for j in range(3)]
def galea(k, J, L, crest=None, m='FSteel'):
    """helmet with cheek guards, neck guard and brow; crest: None, 'long' (front to back) or 'cross' (a centurion)"""
    h = J['hd']; k.ball(h + (0, .012, .045), (.112, .122, .112), m, n_(L, 14)); 
    if L == 2: crest and k.ball(h + (0, .02, .18), (.13, .03, .07) if crest == 'cross' else (.03, .14, .07), 'FTrim', 6); return
    k.tube([h + (cos(q) * .118, sin(q) * .128 + .012, .035) for q in np.linspace(pi, T, 9)], .013, 'FGold', 5); k.tube([h + (cos(q) * .13, sin(q) * .16 + .02, -.035) for q in np.linspace(.35, pi - .35, 7)], .03, m, 5, flat=.35)
    for s in (-1, 1): k.tube([h + (s * .10, -.02, .02), h + (s * .098, -.055, -.05), h + (s * .062, -.092, -.10)], [.034, .036, .016], m, 6, flat=.4)
    if crest:
        q = np.linspace(-1.35, 1.35, (15, 7)[L]); d = (lambda a, r: h + (sin(a) * r, .02, .05 + cos(a) * r)) if crest == 'cross' else (lambda a, r: h + (0, .015 + sin(a) * r, .05 + cos(a) * r))
        for a in q: k.tube([d(a, .115), d(a, .165), d(a, .225)], [.017, .024, .012] if L == 0 else [.03, .04, .02], 'FTrim', 4, g=.3 + .5 * (a % .3 > .15))
        k.tube([d(a, .122) for a in q], .012, 'FGold', 5)
def scutum(k, at, L, turn=0, m='FRed'):
    """the big curved shield: wings and lightning in gold round a boss"""
    with k.at(at, (0, 0, turn)):
        f = lambda u, v: np.stack([np.sin((u - .5) * 1.5) * .37, -.10 * np.cos((u - .5) * 3) + .08, v * 1.02], -1); k.slab(f, (11, 6, 4)[L], (7, 3, 2)[L], .03, m); L < 2 and [k.tube(f(np.linspace(0, 1, 9), np.full(9, v)), .016, 'FGold', 4) for v in (0, 1)]; k.ball((0, -.06, .51), (.075, .06, .075), 'FGold', n_(L))
        if L == 0: [k.tube([f(np.array([.5 + s * .10]), np.array([.55 + t * .06]))[0] + (0, -.012, 0), f(np.array([.5 + s * .24]), np.array([.62 + t * .16]))[0] + (0, -.012, 0), f(np.array([.5 + s * .42]), np.array([.60 + t * .30]))[0] + (0, -.012, 0)], [.016, .013, .003], 'FGold', 4) for s in (-1, 1) for t in (-1, 0, 1)]; [k.tube([f(np.array([.5 + (.03 if i % 2 else -.03)]), np.array([.5 + s * (.12 + .09 * i)]))[0] + (0, -.012, 0) for i in range(5)], .010, 'FGold', 4) for s in (-1, 1)]
def pole(k, at, h, L, m='FDark', r=.016): k.tube([A(at), A(at) + (0, 0, h)], r, m, n_(L, 7))
def spear(k, at, h, L): pole(k, at, h, L); p = A(at) + (0, 0, h); k.lathe([(.012, 0), (.034, .06), (.02, .15), (.001, .24)], p, 'FSteel', 5)
def beard(k, J, L, m='FHair', long=0): L < 2 and k.ball(J['hd'] + (0, -.062, -.085 - long * .04), (.062, .045, .05 + long * .05), m, n_(L, 9))
def laurel(k, J, L):
    h = J['hd']; [k.ball(h + (cos(q) * .108, sin(q) * .118 + .01, .055 + .012 * (i % 2)), (.026, .012, .016), 'FGold', 6) for i, q in enumerate(np.linspace(pi * 1.12, pi * 2.88, (16, 9, 5)[L]))]
def cloak(k, J, L, m='FRed', long=.55):
    n = J['nk']; P = [[n + (x * (.17 + .05 * v), .10 + .06 * sin(v * 2.6) + .02 * cos(x * 9) * v, -.05 - v * long) for v in np.linspace(0, 1, (7, 4, 2)[L])] for x in np.linspace(-1, 1, (13, 7, 4)[L])]; k.net(A(P), m, g=.5); k.net(A(P) - (0, .012, 0), m, g=.35, flip=True); L < 2 and k.tube([n + (-.15, .05, -.04), n + (-.08, -.08, -.06), n + (.08, -.08, -.06), n + (.15, .05, -.04)], .035, m, 6)
    L == 0 and k.ball(n + (.10, -.09, -.06), .024, 'FGold', 8)
def stripes(k, J, L, m='FPurple', w=.012):
    """the two purple stripes of a knight"""
    if L < 2: [k.tube([J['nk'] + (s * .07, -.05, -.02), J['ch'] + (s * .07, -.155, .02), J['hip'] + (s * .07, -.14, .08)], w, m, 4) for s in (-1, 1)]
def curls(k, J, L, m='FHair'):
    h = J['hd']; [k.ball(h + (cos(q) * .088, .03 + sin(q) * .075, .082 + .025 * sin(i * 2.4)), .03, m, 6) for i, q in enumerate(np.linspace(pi, T + pi, 14)[:-1])] if L == 0 else k.ball(h + (0, .03, .06), (.105, .10, .09), m, n_(L, 8))
def bun(k, J, L): h = J['hd']; k.ball(h + (0, .10, .09), (.06, .06, .055), 'FHair', n_(L, 8)); L < 2 and k.tube([h + (cos(q) * .10, sin(q) * .11 + .01, .07) for q in np.linspace(pi * .95, pi * 2.05, 9)], .013, 'FGold', 5)
def jewels(k, J, L):
    n = J['nk']; L < 2 and [k.ball(n + (sin(q) * .10, -cos(q) * .125 + .01, -.075 - .02 * cos(q)), .014 if i % 2 else .02, 'FGold', 6) for i, q in enumerate(np.linspace(-1.2, 1.2, 9 if L == 0 else 5))]
def feathers(k, at, L, r=.24, m='FTrim', turn=0):
    """a fan of feathers"""
    with k.at(at, (0, 0, turn)):
        for i, q in enumerate(np.linspace(-1.1, 1.1, (9, 5, 3)[L])): d = A((sin(q), 0, cos(q))); k.tube([d * .05, d * r * .6, d * r], [.012, .04, .02] if L == 0 else [.02, .06, .03], m if i % 2 else 'FCloth', 5, flat=.25, up=(0, 1, 0)); L == 0 and k.ball(d * r * .82 + (0, -.012, 0), (.02, .008, .026), 'FGold', 6)
def baby(k, at, L): at = A(at); k.ball(at, (.17, .085, .08), 'FCloth', n_(L, 10), g=.9); k.ball(at + (.14, -.03, .035), .062, 'FSkin', n_(L, 9)); L < 2 and k.ball(at + (.155, -.01, .05), (.060, .062, .055), 'FHair', 7); L == 0 and [k.tube([at + (x, -.085, -.03), at + (x + .05, -.088, .06)], .012, 'FTrim', 4) for x in (-.10, -.04, .02)]
def oil(k, at, L):
    """a small lamp of clay with its flame"""
    at = A(at); k.ball(at, (.055, .045, .028), 'FBread', n_(L, 9)); k.tube([at + (0, -.03, 0), at + (0, -.085, .012)], .017, 'FBread', 5); k.lathe([(.001, 0), (.020, .025), (.014, .055), (.001, .10)], at + (0, -.085, .015), 'FGlow', n_(L, 7))
def stick(k, a, b, L, r=.018): k.tube([a, (A(a) + b) / 2 + (.012, 0, 0), b], r, 'FDark', n_(L, 6))
def fasces(k, at, L):
    """the rods and the axe of a lictor"""
    at = A(at)
    if L == 2: k.tube([at, at + (0, 0, .95)], .05, 'FBread', 5); return
    [k.tube([at + (cos(q) * .034, sin(q) * .034, 0), at + (cos(q) * .034, sin(q) * .034, .95 + .02 * (i % 3))], .014, 'FBread', 5, g=.3 + .4 * (i % 2)) for i, q in enumerate(np.arange(8) * T / 8)]; [k.tube([at + (0, 0, z - .025), at + (0, 0, z + .025)], .056, 'FRed', 9) for z in (.12, .36, .60, .84)]
    P = [at + (0, -.04, .70), at + (0, -.20, .80), at + (0, -.22, .62), at + (0, -.17, .48)]; k.add([p + (s * .008, 0, 0) for s in (-1, 1) for p in P], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3)], 'FSteel', smooth=False)

# ================================================================ the souls: (pose, body, surfaces, what they carry)
def H(J, i): return J['hand'][i]
def soldier(crest=None, m='FSteel'): return lambda k, J, L: (segments(k, J, L, m), galea(k, J, L, crest, m))
def more(*fs): return lambda k, J, L: [f(k, J, L) for f in fs]
RED = dict(FCloth='FRed', FSleeve='FRed'); TOGA = dict(FCloth='FWhite', FSleeve='FWhite', FTrim='FPurple', FProp='FHair')
def signifer(k, J, L):
    p = H(J, 1) + (0, -.03, -1.15); pole(k, p, 2.6, L, 'FBread', .02); z = 1.55
    for i in range(4): k.lathe([(.001, -.02), (.10 - .008 * i, -.012), (.10 - .008 * i, .012), (.001, .02)], p + (0, 0, z + i * .22), 'FGold', n_(L, 14), rot=(90, 0, 0)); L == 0 and k.ball(p + (0, -.02, z + i * .22), .035, 'FGold', 8)
    k.ball(p + (0, 0, 2.62), (.07, .03, .10), 'FGold', 8); [k.tube([p + (0, 0, 2.62), p + (s * .12, 0, 2.74), p + (s * .22, 0, 2.66)], [.03, .035, .008], 'FGold', 5, flat=.4) for s in (-1, 1)]
    h = J['hd']; k.ball(h + (0, .03, .075), (.125, .135, .10), 'FBread', n_(L, 11)); k.ball(h + (0, -.085, .125), (.055, .07, .045), 'FBread', n_(L, 8)); [k.ball(h + (s * .08, .02, .16), .028, 'FBread', 6) for s in (-1, 1)]; cloak(k, J, L, 'FBread', .5)
def imago(k, J, L):
    """a red flag of the cavalry, with a golden fringe"""
    p = H(J, 1) + (0, -.03, -1.15); pole(k, p, 2.7, L, 'FBread', .018); k.tube([p + (-.26, 0, 2.55), p + (.26, 0, 2.55)], .014, 'FGold', 5); f = lambda u, v: np.stack([(u - .5) * .48, .03 * np.sin(u * 9) * v, 2.54 - v * .55], -1) + p; k.slab(f, (9, 5, 3)[L], (5, 3, 2)[L], .012, 'FRed'); k.tube(f(np.linspace(0, 1, 9), np.ones(9)), .018, 'FGold', 5); k.ball(p + (0, -.025, 2.28), (.085, .015, .085), 'FGold', n_(L, 12)); k.lathe([(.012, 0), (.034, .06), (.001, .2)], p + (0, 0, 2.7), 'FGold', 6)
def ally(k, J, L):
    """a horseman from Gaul: long hair, big moustache, a ring of gold round the neck, a chequered cloak"""
    h = J['hd']; k.tube([h + (0, .06, .06), h + (0, .10, -.05), J['nk'] + (0, .11, -.10)], [.10, .10, .05], 'FHair', n_(L, 9)); L < 2 and [k.tube([h + (s * .008, -.10, -.032), h + (s * .05, -.095, -.05), h + (s * .062, -.085, -.095)], [.014, .014, .004], 'FHair', 5) for s in (-1, 1)]; k.ring(J['nk'] + (0, -.005, -.03), .075, .014, 'FGold', 12, 5); cloak(k, J, L, 'FTrim', .5)
def hood(k, J, L):
    """the dark cloak of the poor, with its pointed hood"""
    h, n = J['hd'], J['nk']; k.ball(h + (0, .04, .03), (.118, .11, .14), 'FDark', n_(L, 11)); k.tube([h + (0, .08, .12), h + (0, .14, .16)], [.06, .015], 'FDark', 6); k.tube([n + (0, .02, .02), J['ch'] + (0, .0, .02), J['hip'] + (0, 0, .06)], [.13, .205, .215], 'FDark', n_(L, 12), flat=.78)
def rider(k, J, L):
    """a child on the shoulders of its father"""
    n = J['nk']; b = n + (0, .06, .10); k.tube([b, b + (0, -.02, .16), b + (0, -.02, .27)], [.085, .085, .04], 'FTrim', n_(L, 9)); [k.tube([b + (s * .06, 0, -.01), b + (s * .10, -.15, -.02), b + (s * .09, -.17, -.22)], [.045, .038, .025], 'FSkin', 6) for s in (-1, 1)]; h = b + (0, -.03, .36); k.ball(h, (.078, .085, .095), 'FSkin', n_(L, 10)); k.ball(h + (0, .02, .03), (.084, .083, .085), 'FHair', n_(L, 9))
    [k.tube([b + (s * .07, -.02, .20), b + (s * .16, -.05, .32), b + (s * .15, -.06, .50)], [.03, .025, .02], 'FArm', 5) for s in (-1, 1)]; L == 0 and [k.ball(h + (s * .03, -.078, .01), .009, 'Coal', 6) for s in (-1, 1)]
def breadman(k, J, L):
    """he sells bread, eggs and figs from a tray that hangs on his neck"""
    c = J['ch'] + (0, -.32, -.20); k.box(c, (.52, .32, .03), 'FDark'); [k.box(c + (0, s * .16, .03), (.52, .015, .05), 'FDark') for s in (-1, 1)]; [k.tube([c + (s * .25, .14, .02), J['nk'] + (s * .09, .02, .0)], .012, 'FTrim', 4) for s in (-1, 1)]; r = k.r
    [k.ball(c + (-.18 + .12 * i, -.07 + .13 * j, .05), (.055, .055, .035), 'FBread', n_(L, 8), g=r.uniform(.2, 1)) for i in range(4) for j in range(2)]; L < 2 and k.ball(J['hd'] + (0, .01, .08), (.13, .13, .04), 'FBread', 9)
def twig(k, J, L): h = H(J, 1); stick(k, h + (0, 0, -.10), h + (.03, -.03, .38), L, .012); k.lathe([(.001, 0), (.028, .03), (.03, .3), (.001, .34)], h + (.03, -.03, .3), 'FBread', 5) if False else None
def wooden(k, J, L): h = H(J, 1); k.tube([h + (0, 0, -.05), h + (.03, -.06, .42)], [.016, .022], 'FBread', 5, flat=.4); k.tube([h + (-.07, -.012, .06), h + (.09, -.012, .06)], .014, 'FBread', 5)
def wreathe(k, J, L): laurel(k, J, L)
def elder(k, J, L): beard(k, J, L, 'FWhite', 1); h = J['hd']; k.ball(h + (0, .03, .02), (.099, .092, .09), 'FWhite', n_(L, 9)); stick(k, H(J, 1) + (0, -.02, .12), H(J, 1) + (.03, -.12, -.62), L)
def cicero(k, J, L): h = H(J, 1); k.tube([h + (-.05, -.03, 0), h + (.09, -.03, .02)], .022, 'FBread', 6)
def cup(k, J, L): k.lathe([(.035, 0), (.012, .02), (.012, .05), (.045, .10), (.048, .13)], H(J, 1) + (0, -.04, -.01), 'FGold', n_(L, 9))
def fanbearer(k, J, L): p = H(J, 1) + (0, -.02, -.8); pole(k, p, 1.9, L, 'FGold', .014); feathers(k, p + (0, 0, 1.9), L, .42)
def lictor(k, J, L): cloak(k, J, L, 'FRed', .6); fasces(k, H(J, 1) + (.0, -.02, -.32), L)
def iberian(k, J, L):
    """the Spanish guard: scale armour, round helmet with a horsehair tail, oval shield, spear"""
    segments(k, J, L, 'FGold' if False else 'FSteel'); galea(k, J, L, 'long'); spear(k, H(J, 1) + (0, -.03, -1.15), 2.2, L); q = H(J, 0) + (-.04, -.06, -.1); k.slab(lambda u, v: np.stack([(u - .5) * .56 * np.sqrt(np.clip(1.02 - (2 * v - 1) ** 2, 0, 1)), -.07 * np.cos((u - .5) * 3) * np.sin(v * pi), (v - .5) * 1.05], -1) + q, (9, 5, 4)[L], (9, 5, 4)[L], .025, 'FPurple'); k.ball(q + (0, -.09, 0), (.07, .05, .07), 'FGold', 9)
    L == 0 and [k.tube([q + (cos(a) * .10, -.085, sin(a) * .16), q + (cos(a) * .20, -.06, sin(a) * .36)], .012, 'FGold', 5) for a in np.arange(8) * T / 8]
def caesar(k, J, L):
    """purple and gold, the laurel that hides the thin hair, the palm of victory on the breast, the lean face"""
    laurel(k, J, L); h = J['hd']; [k.tube([h + (s * .035, -.10, -.02), h + (s * .046, -.09, -.05)], .006, 'FSkin', 4, g=.1) for s in (-1, 1)]; k.ball(h + (0, -.115, -.008), (.012, .024, .03), 'FSkin', 7); q = J['ch']; [k.tube([q + (.0, -.168, -.10), q + (s * .04 * i, -.172, -.04 + .04 * i)], .006, 'FGold', 4) for s in (-1, 1) for i in range(1, 4)]
    [k.tube([J['kn'][i] + (0, -.05, .0), J['ft'][i] + (0, -.10, .06)], .03, 'FGold', 5, flat=.3) for i in (0, 1)]; p = H(J, 0); k.tube([p + (0, 0, -.1), p + (0, -.03, .42)], .014, 'Bone', 7); k.ball(p + (0, -.035, .46), (.05, .03, .045), 'FGold', 8)
    for i, a in enumerate(np.linspace(0, T, 25)[:-1]): k.ball(J['nk'] + (cos(a) * .10, sin(a) * .085, -.03), .016, 'FGold', 5)
def cleopatra(k, J, L):
    """black hair cut straight, the vulture crown with its snake, a broad collar in three colours"""
    h = J['hd']; k.ball(h + (0, .035, .03), (.112, .10, .115), 'Coal', 13); [k.tube([h + (s * .085, .02, .06), h + (s * .105, .015, -.04), h + (s * .10, .0, -.17)], [.045, .05, .045], 'Coal', 8) for s in (-1, 1)]; k.tube([h + (0, .08, .04), h + (0, .10, -.15)], [.09, .10], 'Coal', 10); k.tube([h + (cos(q) * .115, sin(q) * .12 + .01, .065) for q in np.linspace(pi, T, 12)], .016, 'FGold', 6); k.tube([h + (0, -.115, .06), h + (0, -.15, .12), h + (0, -.12, .16)], [.014, .016, .008], 'FGold', 6)
    [k.tube([h + (s * .05, .0, .115), h + (s * .12, .02, .07), h + (s * .135, .03, -.03)], [.03, .034, .012], 'FGold', 6, flat=.4) for s in (-1, 1)]; [k.tube([J['nk'] + (sin(q) * (.09 + .03 * i), -cos(q) * (.09 + .034 * i) + .01, -.055 - .02 * i) for q in np.linspace(-1.5, 1.5, 13)], .017, ('FGold', 'FTrim', 'FGold')[i], 5) for i in range(3)]
def antony(k, J, L):
    """a general without a helmet: breastplate of bronze with a lion, curls, red cloak"""
    k.tube([J['hip'] + (0, 0, .04), J['ch'], J['nk'] - (0, 0, .08)], [.175, .20, .15], 'FGold', 16, flat=.76); [k.ball(J['ch'] + (s * .07, -.13, .05), (.07, .04, .06), 'FGold', 10) for s in (-1, 1)]; k.ball(J['ch'] + (0, -.165, -.06), .04, 'FSteel', 9); [k.box(J['hip'] + (x, -.16, -.01), (.045, .02, .16), 'FDark') for x in np.linspace(-.13, .13, 6)]; cloak(k, J, L, 'FRed', .6); curls(k, J, L)
def chain(k, a, b, L, sag=.12, m='FSteel'):
    n = (15, 7, 3)[L]; p = A([A(a) + (A(b) - a) * t - (0, 0, sag * 4 * t * (1 - t)) for t in np.linspace(0, 1, n)])
    [k.tube([p[i], p[i + 1]], .014 if i % 2 else .009, m, 4) for i in range(n - 1)]
def ragged(k, J, L): beard(k, J, L, 'FHair', 1); [k.ball(H(J, i), (.05, .05, .022), 'FSteel', 8) for i in (0, 1)]; chain(k, H(J, 0), H(J, 1), L, .06); k.ring(J['nk'] + (0, 0, -.01), .066, .014, 'FSteel', 12, 5); k.ball(J['hd'] + (0, .06, .0), (.105, .08, .12), 'FHair', 9)
def proud(k, J, L): ragged(k, J, L); [k.tube([J['ch'] + (x, -.15, .06), J['ch'] + (x + .07, -.155, -.04)], .007, 'FRed', 4) for x in (-.09, -.03)]
SOUL = dict(
    # the army and its friends
    legioA=('c', 2, RED, soldier()), legioB=('g', 2, {**RED}, soldier('long')), legioC=('k', 2, {**RED, **STILL, 'FSleeve': 'FRed'}, more(soldier(), lambda k, J, L: (scutum(k, H(J, 0) + (-.10, -.16, -.42), L, -6), spear(k, H(J, 1) + (0, -.03, -1.0), 1.75, L)))),
    centurio=('h', 2, {**RED, 'FTrim': 'FWhite'}, more(soldier('cross'), lambda k, J, L: ([k.ball(J['ch'] + (x, -.19, z), (.036, .014, .036), 'FGold', 8) for x in (-.07, .07) for z in (-.06, .04)] if L < 2 else 0, stick(k, H(J, 1) + (0, .05, -.05), H(J, 1) + (0, -.35, .14), L)))),
    signifer=('k', 2, {**RED, **STILL, 'FSleeve': 'FRed'}, more(lambda k, J, L: segments(k, J, L), signifer)), vexill=('k', 2, {**RED, **STILL, 'FSleeve': 'FRed'}, more(soldier('long'), imago)), veteran=('i', 2, {'FHair': 'FWhite'}, more(lambda k, J, L: cloak(k, J, L, 'FRed', .4), lambda k, J, L: beard(k, J, L, 'FWhite'))),
    gaul=('b', 2, {'FHair': 'FBread'}, ally), numida=('c', 2, {'FCloth': 'FWhite'}, lambda k, J, L: (k.ball(J['hd'] + (0, .02, .07), (.125, .125, .075), 'FTrim', n_(L, 11)), beard(k, J, L), cloak(k, J, L, 'FTrim', .5))),
    # the senate and the money
    senatorA=('a', 0, TOGA, lambda k, J, L: None), senatorB=('d', 0, TOGA, lambda k, J, L: beard(k, J, L, 'FWhite')), senatorC=('h', 0, {**TOGA, 'FHair': 'FWhite'}, cicero), eques=('f', 2, dict(FCloth='FWhite', FSleeve='FWhite'), more(stripes, curls)), equesB=('i', 2, dict(FCloth='FWhite', FSleeve='FWhite'), more(stripes, cup, lambda k, J, L: cloak(k, J, L, 'FTrim', .5))),
    matrona=('a', 1, {'FTrim': 'FHair'}, more(bun, jewels, lambda k, J, L: feathers(k, H(J, 1) + (.02, -.06, .02), L))), vestal=('d', 1, dict(FCloth='FWhite', FSleeve='FWhite', FTrim='FWhite'), lambda k, J, L: [k.tube([J['hd'] + (cos(q) * .114, sin(q) * .11 + .03, z) for q in np.linspace(pi, T, 9)], .012, 'FRed', 5) for z in (.075, .10)] if L < 2 else None),
    fanner=('k', 2, {**STILL, 'FCloth': 'FBread', 'FSleeve': 'FBread'}, fanbearer),
    # the people
    mother=('a', 1, STILL, lambda k, J, L: baby(k, J['ch'] + (.0, -.20, -.08), L)), father=('b', 2, {}, rider), childA=('g', 2, {}, wooden), childB=('b', 1, {'FTrim': 'FHair'}, bun), poor=('f', 2, dict(FCloth='FDark', FSleeve='FDark'), hood), poorB=('c', 2, dict(FCloth='FDark', FSleeve='FDark'), hood), granny=('d', 1, dict(FTrim='FDark'), lambda k, J, L: None), elder=('a', 2, {**STILL}, elder),
    baker=('h', 2, {}, breadman), lamp=('k', 2, STILL, lambda k, J, L: oil(k, H(J, 1) + (0, -.05, .03), L)), lampB=('k', 1, STILL, lambda k, J, L: oil(k, H(J, 1) + (0, -.05, .03), L)),
    # Caesar and those closest to him
    caesar=('j', 0, dict(FCloth='FPurple', FSleeve='FPurple', FTrim='FGold', FProp='FGold', FHair='FBread'), caesar), calpurnia=('a', 1, dict(FCloth='FWhite', FSleeve='FWhite', FTrim='FHair'), more(bun, jewels, lambda k, J, L: feathers(k, H(J, 1) + (.02, -.06, .02), L, .24, 'FPurple'))), cleopatra=('f', 1, dict(FCloth='FWhite', FSleeve='FSkin', FTrim='FGreen'), cleopatra),
    antony=('d', 2, dict(FCloth='FWhite', FSleeve='FWhite'), antony), octavian=('a', 0, {**TOGA, 'FHair': 'FBread'}, curls), brutus=('f', 0, {**TOGA}, lambda k, J, L: beard(k, J, L)), cassius=('h', 0, {**TOGA, 'FHair': 'Coal'}, lambda k, J, L: None), lictor=('k', 2, {**STILL, 'FCloth': 'FWhite', 'FSleeve': 'FWhite'}, lictor), iberian=('k', 2, {**STILL, 'FCloth': 'FPurple', 'FSleeve': 'FPurple'}, iberian),
    # the condemned and who watches them
    captiveA=('l', 2, dict(FCloth='FDark', FSleeve='FSkin', FArm='FSkin'), ragged), captiveB=('l', 2, dict(FCloth='FBread', FSleeve='FSkin', FArm='FSkin'), proud), captiveC=('a', 2, dict(FCloth='FDark', FSleeve='FSkin', FArm='FSkin'), ragged), captiveD=('a', 1, dict(FCloth='FDark', FSleeve='FDark', FArm='FSkin', FTrim='FHair'), lambda k, J, L: (k.ring(J['nk'] + (0, 0, -.01), .066, .014, 'FSteel', 12, 5), chain(k, H(J, 0), H(J, 1), L, .06))),
    guard=('k', 2, {**RED, **STILL, 'FSleeve': 'FRed'}, more(soldier(), lambda k, J, L: (spear(k, H(J, 1) + (0, -.03, -1.0), 1.95, L), scutum(k, H(J, 0) + (-.10, -.16, -.42), L, -6)))))
F.LOOK['FGreen'] = _c((.03, .34, .30), (.10, .56, .46), .3)
PL = dict(a='lap', b='cheer', c='fist', d='clap', e='wave', f='lean', g='stand', h='point', i='drink', j='hail', k='hold', l='bound'); ONE = {'caesar', 'calpurnia', 'cleopatra', 'antony', 'octavian', 'brutus', 'cassius', 'captiveA', 'captiveB', 'captiveC', 'captiveD', 'guard'}
def soul(who, L):
    pose, body, m, gear = SOUL[who]
    def f(k): k.limit = (14000 if who in ONE else 6500, 1500, 420)[L]; dressed(k, m); fan(PL[pose], body, L, ord(who[-1]) + ord(who[0]))(k); (gear(k, k.J, L) if gear else None)
    f.__doc__ = who; return f
for w_ in SOUL:
    for l_ in (0,) if w_ in ONE else (0, 1, 2): q_ = f'soul_{w_}_{SOUL[w_][0]}_{l_}'; MAKE[q_] = soul(w_, l_); GROUPS.setdefault('souls' if l_ == 0 else 'souls_far', []).append(q_)

# ================================================================ the condemned: wagon with a cage, a post with chains
@piece('night')
def cap_cage(k):
    """a wagon with an iron cage: four can sit in it"""
    for s in (-1, 1):
        for x in (-.95, .95): k.ring((x, s * .82, .52), .46, .06, 'Wood', 24, 6, turn=STAND); k.ring((x, s * .82, .52), .51, .025, 'Iron', 24, 5, turn=STAND); [k.tube([(x, s * .82, .52), (x + cos(q) * .45, s * .82, .52 + sin(q) * .45)], .028, 'Wood', 5) for q in np.arange(8) * T / 8]; k.ball((x, s * .86, .52), (.10, .07, .10), 'Iron', 10)
        k.beam((-1.5, s * .62, .72), (1.5, s * .62, .72), .14)
    [k.plank((-1.45, y, .84), (1.45, y, .84), .24, .07) for y in np.linspace(-.62, .62, 6)]; [k.beam((x, -.7, .92), (x, .7, .92), .10) for x in (-1.4, 0, 1.4)]; z0, z1 = .92, 2.35
    for x in np.linspace(-1.4, 1.4, 12): [k.tube([(x, s * .68, z0), (x, s * .68, z1)], .020, 'Iron', 6) for s in (-1, 1)]
    for y in np.linspace(-.68, .68, 7)[1:-1]: [k.tube([(s * 1.4, y, z0), (s * 1.4, y, z1)], .020, 'Iron', 6) for s in (-1, 1)]
    for z in (z0 + .06, 1.65, z1): [k.box((0, s * .68, z), (2.86, .05, .06), 'Iron') for s in (-1, 1)]; [k.box((s * 1.4, 0, z), (.05, 1.4, .06), 'Iron') for s in (-1, 1)]
    for x in np.linspace(-1.4, 1.4, 9): k.tube([(x, -.68, z1), (x, 0, z1 + .10), (x, .68, z1)], .018, 'Iron', 5)
    [k.box((0, y, 1.10), (2.7, .30, .40), 'Straw', g=.4) for y in (-.46, .46)]
    k.box((.45, -.73, 1.62), (.14, .07, .18), 'Bronze'); k.ring((.45, -.73, 1.74), .05, .015, 'Iron', 12, 5, turn=STAND); [k.add([(x + d, y + e, .885) for d, e in ((-.2, -.08), (.2, -.03), (.16, .07), (-.18, .05))], [(0, 1, 2, 3)], 'Straw', g=k.r.random()) for x in np.linspace(-1.2, 1.2, 9) for y in (-.4, 0, .4)]
    [k.beam((1.5, s * .3, .74), (3.0, s * .22, .30), .10) for s in (-1, 1)]; k.beam((2.8, -.5, .36), (2.8, .5, .36), .09)
@piece('night')
def cap_post(k):
    """a post with iron rings, chains that run out to the sides, straw, a jug and a bowl"""
    k.block((0, 0, .12), (1.0, 1.0, .26), 'Sandstone', chip=1.5); k.lathe([(.17, 0), (.16, 1.0), (.14, 1.9), (.18, 1.95), (.18, 2.08), (.001, 2.14)], (0, 0, .24), 'Wood', 12); [k.lathe([(.175, 0), (.175, .10)], (0, 0, z), 'Iron', 12) for z in (.7, 1.35, 1.9)]
    for q in (.5, 1.7, 3.6, 5.4): p = A((cos(q) * .19, sin(q) * .19, 1.42)); k.ring(p, .07, .016, 'Iron', 12, 5, turn=STAND); e = A((cos(q) * 1.25, sin(q) * 1.05, .05)); m = (p + e) / 2 - (0, 0, .35); c = spline([p, m, e], 26); [k.tube([c[i], c[i + 1]], .022 if i % 2 else .013, 'Iron', 5) for i in range(25)]
    vase(k, (.8, -.55, 0), .42, 'Clay'); k.lathe([(.05, 0), (.14, .07), (.15, .09), (.12, .08), (.001, .03)], (.45, -.8, 0), 'Clay', 12)
    for i in range(60): a, r = k.r.uniform(0, T), k.r.uniform(.4, 1.7); p = A((cos(a) * r, sin(a) * r, .015 + .02 * k.r.random())); d = k.r.uniform(0, T); k.tube([p, p + (cos(d) * .2, sin(d) * .2, .015)], .007, 'Straw', 3, caps=False)

# ================================================================ the light of the night games
@piece('night')
def col_cresset(k):
    """a tall iron basket of fire on a marble foot, lions round it"""
    k.block((0, 0, .15), (.9, .9, .3), 'Marble', bev=.05); k.block((0, 0, .42), (.66, .66, .24), 'Marble', bev=.04); k.lathe([(.11, 0), (.07, .12), (.055, .4), (.05, 2.1), (.09, 2.2), (.05, 2.3), (.12, 2.42)], (0, 0, .54), 'Bronze', 12); [k.tube([(0, 0, .60), (cos(q) * .25, sin(q) * .25, .66), (cos(q) * .30, sin(q) * .30, .54)], .035, 'Bronze', 7) for q in np.arange(3) * T / 3]
    for q in np.arange(10) * T / 10: k.tube([(cos(q) * r, sin(q) * r, z) for r, z in ((.10, 2.92), (.28, 3.0), (.36, 3.24), (.33, 3.5))], .018, 'Iron', 5)
    [k.ring((0, 0, z), r, .02, 'Iron', 24, 5) for r, z in ((.31, 3.05), (.36, 3.26), (.33, 3.5))]; [k.beam((cos(q) * .22, sin(q) * .22, 3.0), (-cos(q) * .18, -sin(q) * .18, 3.42), .09, m='Bark') for q in (.3, 1.6, 2.7, 4.2)]; [flame(k, (cos(q) * .13 * (i > 0), sin(q) * .13 * (i > 0), 3.18), (.62, .42, .36, .40, .34)[i]) for i, q in enumerate(np.arange(5) * 1.4)]
@piece('night')
@C.bent
def col_lamps(k):
    """a chain of hanging oil lamps over the best seats, one sector long"""
    z = C.PZ + 4.2; y = 2.2; xs = np.linspace(-C.H, C.H, 5)
    for a, b in zip(xs, xs[1:]): k.tube([(a + (b - a) * t, y, z - 4 * .28 * t * (1 - t)) for t in np.linspace(0, 1, 9)], .014, 'Linen', 5)
    for x in (xs[:-1] + xs[1:]) / 2:
        p = A((x, y, z - .28)); [k.tube([p, p + (cos(q) * .16, sin(q) * .16, -.32)], .008, 'Bronze', 4) for q in np.arange(3) * T / 3]; k.lathe([(.001, -.08), (.12, -.05), (.17, .0), (.16, .02), (.001, -.01)], p - (0, 0, .34), 'Bronze', 14)
        for q in np.arange(5) * T / 5: d = A((cos(q), sin(q), 0)); k.tube([p - (0, 0, .35) + d * .15, p - (0, 0, .33) + d * .23], .024, 'Bronze', 6); k.lathe([(.001, 0), (.024, .03), (.016, .07), (.001, .13)], p - (0, 0, .33) + d * .23, 'Ember', 6)
    for x in (-C.H + .02,): k.lathe([(.05, 0), (.03, .1), (.026, 3.7), (.05, 3.74), (.001, 3.85)], (x, y, C.PZ + .5), 'Bronze', 8)
@piece('night')
def col_eagle(k):
    """the eagle of Rome with open wings on a wreath, on a column of porphyry"""
    k.block((0, 0, .3), (1.2, 1.2, .6), 'Marble', bev=.06); k.lathe([(.42, 0), (.44, .08), (.34, .16), (.32, .24), (.30, 2.6), (.33, 2.7), (.44, 2.85), (.46, 3.0)], (0, 0, .6), 'EnamelRed', 20); k.block((0, 0, 3.7), (1.0, 1.0, .2), 'Marble', bev=.04); k.ball((0, 0, 3.95), .22, 'Gold', 16); b = A((0, 0, 4.5))
    k.tube([b + (0, .16, -.42), b + (0, .05, -.12), b + (0, -.02, .2), b + (0, -.05, .42)], [.08, .22, .18, .09], 'Gold', 14); k.ball(b + (0, -.10, .52), (.10, .13, .10), 'Gold', 12); k.tube([b + (0, -.20, .53), b + (0, -.30, .50), b + (0, -.31, .43)], [.045, .032, .005], 'Bronze', 7); [k.ball(b + (s * .07, -.17, .55), .018, 'Ruby', 7) for s in (-1, 1)]
    for s in (-1, 1):
        k.tube([b + (s * .08, 0, .22), b + (s * .45, .02, .55), b + (s * .85, .0, .62), b + (s * 1.05, -.02, .50)], [.10, .09, .06, .03], 'Gold', 8)
        for i in range(13): t = i / 12; p = b + (s * (.18 + .86 * t), 0, .36 + .28 * sin(t * 2.2)); k.tube([p, p + (s * (.04 + .22 * t), .02, -.30 - .20 * sin(t * 2.6)), p + (s * (.06 + .40 * t), .0, -.52 - .32 * sin(t * 2.6))], [.045, .055, .012], 'Gold', 5, flat=.25, up=(0, 1, 0), g=.3 + .5 * (i % 2))
        k.tube([b + (s * .09, 0, -.2), b + (s * .11, -.05, -.40)], .04, 'Gold', 6)
    [k.tube([b + (x * .4, .16, -.35), b + (x, .20, -.75)], [.05, .06], 'Gold', 5, flat=.25, up=(0, 1, 0)) for x in np.linspace(-.22, .22, 6)]; [k.ball((cos(q) * .46, -.51 + 0 * q, .3 + sin(q) * .20), (.06, .02, .035), 'Gold', 7) for q in np.arange(14) * T / 14]
@piece('night')
def col_long(k):
    """a long red cloth that hangs down a wall: eagle, wreath, golden edge"""
    P, f = cloth_net(1.5, 4.2, 5, .10, 5); P = P - (0, 0, P[:, 2].max()) + (0, 0, 4.4); k.add(P, f, 'EnamelRed', g=.6); k.add(P + (0, .03, 0), f[:, ::-1], 'EnamelRed', g=.4); k.tube([(-.85, 0, 4.42), (.85, 0, 4.42)], .05, 'Gold', 9); [k.ball((s * .9, 0, 4.42), .09, 'Gold', 9) for s in (-1, 1)]; y = P[:, 1].min() - .03
    [k.ball((cos(q) * .46, y, 2.7 + sin(q) * .46), (.10, .025, .055), 'Gold', 7) for q in np.arange(16) * T / 16]; k.ball((0, y, 2.66), (.07, .04, .16), 'Gold', 9); k.ball((0, y, 2.88), .055, 'Gold', 8); [k.tube([(s * .04, y, 2.74), (s * .18, y, 2.86), (s * .31, y, 2.72)], [.05, .07, .015], 'Gold', 6, flat=.4) for s in (-1, 1)]; [k.tube([(x, y + .03, .28), (x, y + .03, .10)], .035, 'Gold', 5) for x in np.linspace(-.7, .7, 12)]

# ================================================================ the dead city in the sand
def drum(k, x, y, z, r, h, m='Sandstone', rot=(0, 0, 0)): k.lathe([(.001, 0), (r * .96, 0), (r, .03), (r, h - .03), (r * .96, h), (.001, h)], (x, y, z), m, 20, wob=lambda a, zz: 1 - .045 * np.abs(np.sin(a * 8)), rot=rot)
def column(k, x, y, h, full=8.0, r=.52, cap=True):
    """a column of drums; h = how much of it still stands"""
    k.block((x, y, .2), (r * 2.7, r * 2.7, .5), 'Sandstone', cell=.5); k.ring((x, y, .5), r * 1.12, .10, 'Sandstone', 20, 7); z = .56; i = 0
    while z < h - .1: d = min(k.r.uniform(1.1, 1.7), h - z); t = 1 - .16 * z / full; j = .02 if z + d < h else .06; drum(k, x + k.r.uniform(-j, j), y + k.r.uniform(-j, j), z, r * t, d - .02, 'Marble' if (int(x * 7) + i // 4) % 5 == 0 else 'Sandstone'); z += d; i += 1
    if cap and h >= full - .2: k.lathe([(r * .82, 0), (r * .95, .25), (r * 1.25, .75), (r * 1.4, .95)], (x, y, z), 'Marble', 18); [k.tube([(x + cos(q) * r * .9, y + sin(q) * r * .9, z + .1), (x + cos(q) * r * 1.2, y + sin(q) * r * 1.2, z + .5), (x + cos(q) * r * 1.5, y + sin(q) * r * 1.5, z + .62)], [.13, .12, .03], 'Marble', 6, flat=.5) for q in np.arange(10) * T / 10]; k.block((x, y, z + 1.06), (r * 2.9, r * 2.9, .24), 'Marble', cell=.4); return z + 1.18
    return z
def litter_(k, n, R, s=(.3, 1.0)):
    for _ in range(n): a = k.r.uniform(0, T); d = k.r.uniform(.4, 1) * R; q = k.r.uniform(*s); k.block((cos(a) * d, sin(a) * d * .6, q * .15), (q * 1.4, q, q * .8), 'Sandstone' if k.r.random() < .7 else 'Marble', rot=tuple(k.r.uniform(-25, 25) for _ in 'xyz'), cell=.35, chip=2)
def heap(k, R, h, seed=1, squash=.6):
    """sand that has blown against things"""
    P = [[(cos(q) * R * f * (1 + .12 * sin(q * 3 + seed)), sin(q) * R * squash * f * (1 + .1 * cos(q * 2 + seed)), h * (1 - f * f) ** 1.6 * (.8 + .2 * sin(q * 2 + seed + f * 3)) - .12) for q in np.linspace(0, T, 41)[:-1]] for f in np.linspace(1, .02, 9)]; k.net(A(P), 'CoSand', cv=True, flip=True)
@piece('desert')
def des_columns(k):
    """the street of columns: five feet, three whole ones with their beam, the rest broken"""
    xs = np.arange(5) * 3.6 - 7.2; hs = (8.0, 8.0, 8.0, 4.6, 2.3); [k.block((x + .9 * s, 0, -.1), (1.78, 2.2, .5), 'Sandstone', cell=.6) for x in xs for s in (-1, 1)]; t = [column(k, x, 0, h) for x, h in zip(xs, hs)][0]
    for a, b in ((0, 1), (1, 2)): x0, x1 = xs[a], xs[b]; k.block(((x0 + x1) / 2, 0, t + .45), (3.58, 1.1, .9), 'Marble', cell=.5, chip=1.4); k.block(((x0 + x1) / 2, 0, t + 1.15), (3.58, 1.0, .46), 'Sandstone', cell=.5); k.block(((x0 + x1) / 2, 0, t + 1.5), (3.7, 1.5, .28), 'Marble', cell=.6, chip=1.6)
    drum(k, 5.6, -1.7, .55, .5, 1.5, rot=(90, 0, 35)); drum(k, 7.6, -2.3, .5, .48, 1.2, 'Marble', rot=(88, 0, -20)); litter_(k, 12, 8); heap(k, 7, .9, 2, .4)
@piece('desert')
def des_temple(k):
    """the front of a temple: steps, six columns, half of the gable, the wall behind it open to the stars"""
    for i in range(4): [k.block((x, i * .5 - .2, .2 + i * .36), (w - .02, 7 - i, .38), 'Sandstone', cell=.7, chip=1.4) for x, w in C.cut(7, -8.6 + i * .5, 8.6 - i * .5)]
    xs = np.linspace(-6.6, 6.6, 6)
    with k.at((0, -1.0, 1.4)):
        t = max(column(k, x, 0, h) for x, h in zip(xs, (8, 8, 8, 8, 5.2, 3.0))); [k.block(((a + b) / 2, 0, t + .5), (b - a - .02, 1.2, 1.0), 'Marble', cell=.6, chip=1.3) for a, b in zip(xs[:3], xs[1:4])]; k.block((-2.6, 0, t + 1.15), (9.6, 1.6, .32), 'Marble', cell=.8, chip=1.6)
        for i in range(7): w = 8.2 - i * 1.15; k.block((-6.9 + w / 2 + i * 1.15 * .95, .1, t + 1.6 + i * .5), (w * (.98 - .05 * i), .7, .5), 'Sandstone', cell=.6, chip=1.6)
        k.ring((-3.0, -.32, t + 2.4), .75, .10, 'Marble', 28, 7, turn=STAND)
    for i in range(9): h = (7.5, 8.6, 8.8, 7.0, 4.5, 5.2, 3.0, 2.2, 1.2)[i]; x = -6.4 + i * 1.6; [k.block((x + .1 * (j % 2), 4.2, 1.2 + j * .9), (1.58, .8, .88), 'Sandstone', cell=.6, chip=1.4) for j in range(int(h / .9))]
    litter_(k, 16, 9, (.5, 1.3)); heap(k, 9, 1.3, 4, .6)
@piece('desert')
def des_arch(k):
    """the great arch where two streets cross: three doors, one of them has lost its roof"""
    def leg(x, w, h): [k.block((x + (.04 if j % 2 else -.04), 0, .45 + j * .9), (w, 3.0, .88), 'Sandstone' if j % 4 else 'Marble', cell=.7, chip=1.3) for j in range(int(h / .9))]
    leg(-5.6, 1.8, 9.6); leg(-2.6, 1.6, 9.6); leg(2.6, 1.6, 9.6); leg(5.6, 1.8, 5.2); k.wedge_ring((0, 0, 6.2), 1.8, 2.7, 3.1, 11, 'Marble'); k.wedge_ring((-4.1, 0, 4.4), .75, 1.35, 3.1, 7, 'Marble')
    [k.block((x, 0, 9.3), (w - .02, 3.1, .9), 'Sandstone', cell=.7, chip=1.5) for x, w in C.cut(7, -6.6, 3.4)]; [k.block((x, 0, 9.95), (w - .02, 3.7, .4), 'Marble', cell=.8, chip=1.6) for x, w in C.cut(6, -6.8, 3.2)]; [k.block((x, 0, 10.8), (w - .02, 2.6, 1.3), 'Sandstone', cell=.8, chip=1.7) for x, w in C.cut(4, -5.8, .6)]; k.block((-4.1, 0, 7.6), (1.6, 2.6, 2.6), 'Sandstone', cell=.7)
    for x in (-5.6, -2.6, 2.6): k.lathe([(.36, 0), (.30, .2), (.27, 5.6), (.42, 6.2)], (x, -1.8, .9), 'Marble', 14); k.block((x, -1.8, .45), (1.0, 1.0, .9), 'Marble', cell=.5); k.block((x, -1.8, 7.3), (1.0, 1.0, .4), 'Marble', cell=.5)
    [k.ring((x, -1.56, 8.0), .5, .08, 'Marble', 20, 6, turn=STAND) for x in (-1.3, 1.3)]; litter_(k, 14, 8, (.5, 1.4)); heap(k, 8, 1.1, 6, .5)
@piece('desert')
def des_aqueduct(k):
    """the water road: four arches on tall legs, the last one has fallen"""
    xs = np.arange(5) * 6.0 - 12
    for i, x in enumerate(xs): h = 9 if i < 4 else 5; [k.block((x, 0, .45 + j * .9), (1.7 - .03 * j, 2.0, .88), 'Sandstone', cell=.7, chip=1.4) for j in range(int(h / .9))]
    for i in range(3): k.wedge_ring((xs[i] + 3, 0, 8.6), 2.25, 3.05, 1.9, 13, 'Sandstone'); [k.block((xs[i] + 3 + s * 2.6, 0, 10.7), (1.2, 1.8, 1.5), 'Sandstone', cell=.6) for s in (-1, 1)]
    k.wedge_ring((xs[3] + 3, 0, 8.6), 2.25, 3.05, 1.9, 6, 'Sandstone', a0=pi * .55, a1=pi); [k.block((x, 0, 12.1), (w - .02, 2.2, .8), 'Marble' if k.r.random() < .3 else 'Sandstone', cell=.7, chip=1.7) for x, w in C.cut(10, -13, 7.6)]; [k.block((x, s * .8, 12.8), (w - .02, .45, .7), 'Sandstone', cell=.6, chip=1.9) for x, w in C.cut(9, -13, 5) for s in (-1, 1)]; litter_(k, 14, 12, (.6, 1.6)); heap(k, 12, 1.2, 3, .35)
@piece('desert', 70000)
def des_head(k):
    """the head of a forgotten emperor, five metres high, tilted, half in the sand"""
    with k.at((0, 0, 2.35), (-6, -13, 10), 1.0):
        n = 150; u = np.linspace(-pi, pi, n + 1)[:-1]; u = u - .62 * np.sin(u); v = np.linspace(-1.35, 1.5, 100); U, V = np.meshgrid(u, v, indexing='ij'); X = np.cos(V) * np.sin(U); Y = -np.cos(V) * np.cos(U); Z = np.sin(V); R = np.ones_like(X); g = lambda x, z, sx, sz: np.exp(-((X - x) / sx) ** 2 - ((Z - z) / sz) ** 2) * (Y < 0)
        R = 1 - .10 * np.clip(-Z, 0, 1) * np.abs(X) + .06 * g(0, -.62, .30, .16)
        for s in (-1, 1): R += -.075 * g(s * .33, .10, .17, .10) + .060 * g(s * .33, .10, .115, .055) + .085 * g(s * .33, .27, .24, .055) + .05 * g(s * .44, -.22, .20, .18) - .04 * g(s * .25, -.36, .07, .16) + .022 * g(s * .33, .150, .15, .020) + .018 * g(s * .33, .045, .13, .018) - .020 * g(s * .33, .10, .035, .035)
        R += .26 * g(0, -.05, .095, .20) * np.clip(1.15 - (Z + .25) * 1.2, 0, 1) + .10 * g(0, .16, .07, .18) + .07 * g(0, -.40, .19, .045) + .06 * g(0, -.49, .15, .045) - .05 * g(0, -.445, .19, .014) + .06 * g(0, .30, .30, .05)
        R += .02 * np.sin(X * 31 + 3 * np.sin(Z * 17)) * np.sin(Z * 29 + Y * 11) * ((Z > .42) | (Y > .12)) + .05 * ((Z > .42) | (Y > .12)); P = np.stack([X * R * 1.78, Y * R * 2.05, Z * R * 2.55], -1); k.net(P, 'Marble', cu=True, flip=True, g=lambda q: .5 + .4 * fbm(q * 1.3)); [k.ring((s * 1.72, .15, .05), .36, .15, 'Marble', 20, 8, turn=eul((0, 90, s * 14)), flat=1.0) for s in (-1, 1)]
        for i, q in enumerate(np.linspace(-2.6, 2.6, 34)): p = A((sin(q) * 1.66, -cos(q) * 1.84, 1.32 + .18 * np.abs(sin(q)))); d = A((cos(q), sin(q), 0)) * (1 if q < 0 else -1); k.tube([p, p + d * .22 + (0, 0, .26), p + d * .16 + (0, 0, .56)], [.05, .15, .02], 'Bronze', 6, flat=.3, up=(sin(q), -cos(q), 0), g=.3 + .4 * (i % 2))
        k.tube([(sin(q) * 1.64, -cos(q) * 1.82, 1.34 + .18 * np.abs(sin(q))) for q in np.linspace(-2.6, 2.6, 40)], .07, 'Bronze', 7)
    litter_(k, 9, 4, (.4, 1.1)); heap(k, 4.6, 1.5, 5, .8)
@piece('desert')
def des_hand(k):
    """his hand, two fingers up as a speaker does when he asks for silence"""
    k.tube([(0, 0, -.5), (0, 0, 1.2), (0, -.1, 2.4)], [.75, .70, .95], 'Marble', 20, flat=.62); k.ball((0, -.12, 2.7), (1.05, .62, .95), 'Marble', 20)
    for i, x in enumerate((-.72, -.24, .26, .74)):
        L = (2.2, 2.5, .0, .0)[i]; p = A((x, -.1, 3.35))
        if L: k.tube(spline([p, p + (.0, -.05, L * .5), p + (.02, .0, L)], 9), [.30, .29, .27, .27, .28, .25, .24, .22, .10], 'Marble', 12); k.ball(p + (.02, -.18, L - .18), (.13, .06, .18), 'Marble', 9)
        else: k.tube(spline([p, p + (0, -.35, .55), p + (0, -.95, .35), p + (0, -.95, -.25)], 9), [.29, .29, .28, .28, .27, .26, .25, .24, .12], 'Marble', 12)
    k.tube(spline([(.95, -.1, 2.3), (1.2, -.5, 2.8), (.7, -1.0, 3.0), (.1, -1.15, 3.0)], 9), [.32, .32, .30, .29, .28, .27, .26, .24, .12], 'Marble', 12); litter_(k, 6, 2.6); heap(k, 3, .9, 2, .8)
@piece('desert')
def des_obelisk(k):
    """a needle of stone from an older land: rows of signs, it has begun to lean"""
    with k.at((0, 0, -.3), (4, 7, 20)):
        P = [[(sx * w, sy * w, z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, z in ((.95, 0), (.62, 11.0))]; k.add(sum(P, []), [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'Trim', smooth=False, g=lambda q: .4 + .4 * fbm(q)); k.add(P[1] + [(0, 0, 12.4)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'Gold', smooth=False)
        for j in range(15):
            z = 1.0 + j * .66; w = .95 - .33 * z / 11; q = k.r.randrange(5)
            for face in (0, 90, 270):
                with k.at((0, 0, z), (0, 0, face)): y = -w - .005; [k.ring((0, y, 0), .18, .035, 'Bronze', 14, 5, turn=STAND), k.ball((0, y, 0), (.10, .03, .10), 'Bronze', 8), [k.box((x, y, 0), (.07, .05, .36), 'Bronze') for x in (-.2, 0, .2)], k.tube([(-.25 + .125 * i, y, .08 * (-1) ** i) for i in range(5)], .032, 'Bronze', 5), k.ball((0, y, .02), (.22, .03, .07), 'Bronze', 9)][q] if False else (k.ring((0, y, 0), .18, .035, 'Bronze', 14, 5, turn=STAND) if q == 0 else k.ball((0, y, 0), (.13, .03, .16), 'Bronze', 8) if q == 1 else [k.box((x, y, 0), (.07, .05, .36), 'Bronze') for x in (-.2, 0, .2)] if q == 2 else k.tube([(-.25 + .125 * i, y, .08 * (-1) ** i) for i in range(5)], .032, 'Bronze', 5) if q == 3 else k.ball((0, y, .02), (.22, .03, .07), 'Bronze', 9))
    [k.block((x, y, .3), (1.6, 1.6, .9), 'Sandstone', cell=.5, chip=1.6) for x, y in ((-1.5, 0), (1.5, .2), (0, 1.6))]; heap(k, 3.4, 1.0, 1, .9)
@piece('desert')
def des_ribs(k):
    """the ribs of something that was bigger than the arena's lions"""
    for i in range(9):
        x = i * 1.15 - 4.6; h = 3.6 * sin((i + 1.6) / 10.6 * pi) + .5
        for s in (-1, 1):
            if (i, s) in ((2, 1), (6, -1)): continue
            k.tube(spline([(x, s * .2, .5), (x + .15, s * h * .52, h * .42), (x + .35, s * h * .45, h * .85), (x + .7, s * h * .12, h * 1.04)], 13), [.17, .18, .18, .17, .16, .16, .15, .14, .13, .12, .10, .07, .02], 'Bone', 9)
        k.ball((x, 0, .42), (.42, .26, .30), 'Bone', 11); k.tube([(x, 0, .5), (x - .1, 0, 1.05)], [.14, .04], 'Bone', 7)
    with k.at((6.6, 0, .55), (0, 0, 90), 4.2): skull(k, (0, 0, .08))
    heap(k, 7, .75, 4, .45)
@piece('desert')
def des_camp(k):
    """people of the desert: two low tents of dark wool, carpets, a fire, jars, a lamp on a pole"""
    for ox, oy, r, m in ((-3.0, 1.2, 12, 'Plum'), (2.9, 1.6, -16, 'EnamelRed')):
        with k.at((ox, oy, 0), (0, 0, r)):
            f = lambda u, v: np.stack([(u - .5) * 5.0, (v - .5) * 3.6, 2.25 - 1.5 * np.abs(v - .35) ** 1.1 * 1.5 - .5 * np.abs(np.sin(u * 2 * pi + pi / 2 * 0)) * .5 + .32 * np.cos(u * 4 * pi) - .25], -1); k.slab(f, 33, 13, .04, 'FDark'); [k.tube(f(np.linspace(0, 1, 33), np.full(33, v)) + (0, 0, .03), .035, m, 5) for v in (.02, .2, .5, .8, .98)]
            for x in (-2.4, 0, 2.4): k.tube([(x, -1.75, 0), (x, -1.7, 1.75)], .045, 'Wood', 7); [k.tube([(x, s * 1.75, 1.5 if s < 0 else 1.0), (x * 1.15, s * 3.0, .02)], .014, 'Linen', 4) for s in (-1, 1)]
            k.box((0, -.3, .02), (3.6, 2.4, .035), m); [k.box((0, y, .042), (3.5, .10, .012), 'BannerGold') for y in (-1.3, -.8, .2, .7)]; [k.ball((x, .55, .2), (.38, .22, .17), ('Saffron', 'Teal', 'EnamelRed')[i], 11) for i, x in enumerate((-1.2, -.2, .9))]
    for i, q in enumerate(np.arange(9) * T / 9): k.block((cos(q) * .55, -1.9 + sin(q) * .55, .1), (.28, .22, .22), 'Sandstone', rot=(0, 0, q * 57), cell=.2, chip=1.6)
    [k.beam((cos(q) * .38, -1.9 + sin(q) * .38, .08), (0, -1.9, .42), .09, m='Bark') for q in np.arange(5) * T / 5]; [flame(k, (cos(q) * .1 * (i > 0), -1.9 + sin(q) * .1 * (i > 0), .18), (.75, .5, .45)[i]) for i, q in enumerate((0, 1, 3.4))]
    [vase(k, (x, y, 0), h, 'Clay') for x, y, h in ((-.6, .6, .8), (-.1, .9, .65), (.4, .5, .5))]; k.tube([(0, 2.8, 0), (0, 2.8, 2.9)], .05, 'Wood', 7); k.ball((0, 2.8, 2.9), (.15, .15, .2), 'Ember', 10)
@piece('desert')
def des_camel(k):
    """a camel that lies in the sand and thinks badly of everybody"""
    m = 'Bread'; k.tube(spline([(0, 1.15, .75), (0, .6, .95), (0, 0, 1.0), (0, -.6, .9), (0, -.95, .75)], 13), [.12, .3, .40, .45, .47, .48, .48, .47, .45, .42, .38, .30, .18], m, 16); k.ball((0, .1, 1.45), (.30, .42, .38), m, 14)
    n = spline([(0, -.85, .85), (0, -1.35, .75), (0, -1.6, 1.15), (0, -1.62, 1.75), (0, -1.7, 1.95)], 13); k.tube(n, [.27, .25, .22, .20, .18, .17, .16, .15, .145, .14, .14, .14, .14], m, 12); k.ball((0, -1.85, 2.02), (.15, .28, .16), m, 13); k.ball((0, -2.10, 1.95), (.10, .13, .10), m, 10); [k.ball((s * .10, -1.62, 2.18), (.035, .03, .08), m, 7) for s in (-1, 1)]; [k.ball((s * .125, -1.86, 2.08), .024, 'Coal', 7) for s in (-1, 1)]
    for s in (-1, 1): k.tube([(s * .33, -.7, .7), (s * .42, -1.05, .22), (s * .40, -.45, .12)], [.17, .11, .08], m, 9); k.tube([(s * .34, .6, .7), (s * .52, .15, .25), (s * .48, .85, .14)], [.22, .12, .08], m, 9); k.ball((s * .40, -.36, .08), (.10, .15, .07), m, 8)
    k.tube([(0, 1.15, .75), (.1, 1.35, .4), (.08, 1.4, .2)], [.05, .035, .05], m, 6); P = [[(x * .56, y, 1.02 + .72 * np.sqrt(max(0, 1 - x * x * .9)) * (.62 + .38 * np.exp(-((y - .1) / .4) ** 2)) - .12) for y in np.linspace(-.45, .75, 9)] for x in np.linspace(-1, 1, 15)]; k.net(A(P), 'EnamelRed', g=.5, flip=True); k.net(A(P) + (0, 0, .02), 'EnamelRed', g=.5); [k.tube([p[j] + (0, 0, .02) for p in A(P)], .025, 'BannerGold', 5) for j in (0, 4, 8)]; [k.ball(A(P)[i][j] - (0, 0, .06), .04, 'BannerGold', 6) for i in (0, 14) for j in range(0, 9, 2)]
@piece('desert')
def des_tower(k):
    """a tower of graves, as they stand west of Palmyra: windows without light"""
    for j in range(15):
        h = j * .85; w = 5.2 - .05 * j; miss = max(0, j - 10) * .9
        for face in (0, 90, 180, 270):
            with k.at((0, 0, 0), (0, 0, face)): [k.block((x, -w / 2 + .3, h + .42), (q - .02, .6, .83), 'Sandstone', cell=.7, chip=1.5) for x, q in C.cut(4, -w / 2, w / 2) if not (face in (0, 90) and x > w / 2 - miss) and not (face == 0 and abs(x) < .7 and j in (0, 1, 6, 7))]
    k.box((0, 0, 5.5), (4.0, 4.0, 11), 'Void'); [k.block((0, -2.5, z), (1.9, .5, .35), 'Marble') for z in (1.95, 7.1)]; litter_(k, 14, 5, (.5, 1.3)); heap(k, 5.4, 1.2, 7, .9)
if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Realm'), os.path.join(F.GAME, 'Temp', 'colosseum'), dict(souls=(26, .9), souls_far=(26, .9), night=(20, 4), desert=(60, 20)))
