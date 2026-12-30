"""The mini submarine of an Indian maharaja, its screw, the maharaja himself (a Bengal tiger) on a peacock throne, and the marble landing stage in the river (Blender 5.3, no window).
Metres, front = -Y, ground at z = 0.     blender -b -P tools/blender/royal.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups] [--draft]
Out: src/game/Assets/Game/Models/Realm/<name>.fbx, pictures in src/game/Temp/royal. Own work, free to share.
What it is made after (looked at, not copied): the state barge of the Maharaja of Benares as an inkstand, 1870s (prow = peacock, stern = makara, a sea animal; Royal Collection); turban ornaments of gold, emeralds and pearls; Mughal and Rajput portraits
(white jama with gold flowers, gold sash, strands of pearls, a rose in the hand, a katar in the sash); the chhatri: a dome with lotus petals and a kalash on columns, eaves on brackets; the Turtle of 1775, the first submarine for one person."""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, T, pi, cos, sin, rad, nz, unit, spline, eul, candle, rope, flame, look
import facade as D, farm as W
A = lambda p, *_: np.array(p, float)
_P = {'__file__': os.path.join(HERE, 'portals.py'), '__name__': 'portal_kit'}; exec(compile(open(_P['__file__'], encoding='utf-8').read().split('\nnames = [')[0], 'portals.py', 'exec'), _P); Carved = _P['Carved']
_c = lambda a, b, sm=.1, gl=0: (a, b, None, 1, sm, gl)
F.LOOK.update(Enamel=_c((.03, .07, .20), (.06, .13, .32), .85), EnamelRed=_c((.30, .02, .03), (.46, .05, .05), .8), Coal=_c((.015, .015, .02), (.05, .05, .06), .35), Teal=_c((.03, .34, .36), (.08, .52, .5), .3), Saffron=_c((.80, .42, .06), (.98, .62, .16)), Plum=_c((.24, .05, .26), (.40, .10, .40)), Swan=_c((.8, .8, .82), (1, 1, .98), .5), Cream=_c((.86, .80, .66), (1, .96, .84), .3), JPink=_c((.66, .06, .3), (1, .48, .68), .3), Rose=_c((.5, .02, .1), (.95, .2, .34), .2), GlassGold=_c((1, .42, .08), (1, .78, .36), 0, 1.6), Turquoise=_c((.03, .3, .34), (.1, .55, .55), .8), Orange=_c((.72, .27, .05), (.95, .45, .1), .15), Petal=_c((.9, .6, .08), (1, .82, .2), .5), Sandstone=((1.25, .85, .55), (1.75, 1.25, .82), 'Rock030', .42, .15, 0))
MAKE = {}; GROUPS = {}
def piece(group, tris=90000):
    def d(f):
        def g(k): k.limit = tris; f(k)
        g.__doc__ = f.__doc__; MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
UP = eul((90, 0, 0)); ALONG = eul((0, 90, 0))    # a flat ring that looks to -Y / that stands round the x axis

# ---------------------------------------------------------------- small parts
def pearl(k, p, r=.03, m='Swan'): k.ball(p, r, m, 8)
def pearls(k, pts, r=.022, m='Swan', gap=1.02):
    """a string of pearls along points"""
    p = spline([A(x) for x in pts], 90) if len(pts) > 2 else np.linspace(A(pts[0]), A(pts[1]), 60); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); [k.ball([np.interp(s, d, p[:, a]) for a in range(3)], r, m, 7) for s in np.arange(r, d[-1], 2 * r * gap)]
def petal(k, at, out_, up, L, w, m, curl=.35, t=.02, g=.5, rim=None):
    """one lotus petal: a pointed, hollow leaf. at = foot, up = the way it grows, out_ = the way its back looks"""
    at = A(at); up = unit(A(up)); o = unit(A(out_) - up * np.dot(A(out_), up)); s = np.cross(up, o)
    def f(u, v): x = u * 2 - 1; W_ = w / 2 * np.sin(np.clip(v * .93 + .07, 0, 1) * pi) ** .62 * (1 - .25 * v); return at + s * (x * W_)[..., None] + up * (v * L)[..., None] + o * (.18 * w * (1 - x ** 2) + curl * L * v ** 2.2)[..., None]
    k.slab(f, 7, 9, t, m, g=g); q = np.linspace(0, 1, 9); rim and [k.tube(f(np.full(9, e), q), t * .7, rim, 5) for e in (0, 1)]
def lotus(k, at, n, r, L, w, m='JPink', turn=None, tilt=.55, rim='Gold', off=0.0, curl=.2):
    """a ring of petals round the own z axis"""
    with k.at(at, turn=turn): [petal(k, (cos(a) * r, sin(a) * r, 0), (cos(a), sin(a), 0), (cos(a) * tilt, sin(a) * tilt, 1), L, w, m, curl, .016, .35 + .3 * (i % 2), rim) for i, a in enumerate(np.arange(n) * T / n + off)]
def rosette(k, at, r, turn=None, m='Gold', mid='Ruby', n=8):
    with k.at(at, turn=turn): [k.ball((cos(a) * r * .62, sin(a) * r * .62, 0), (r * .36, r * .20, r * .16), m, 8, rot=(0, 0, math.degrees(a))) for a in np.arange(n) * T / n]; k.ring((0, 0, 0), r, r * .08, m, 24, 6); k.gem((0, 0, r * .04), r * .30, mid, 8)
def cusped(k, at, r, turn, m='Gold', n=9, thick=.035, glass='GlassGold'):
    """a round window with a many-lobed golden frame, glass that is lit from inside, and a net of brass"""
    with k.at(at, turn=turn):
        k.lathe([(r * .98, -.02), (r * .5, .015), (.001, .025)], m=glass, n=24); t = np.linspace(0, T, 145)[:-1]; q = r * (1 - .13 * np.abs(np.cos(n * t / 2)) ** .5); k.tube(np.stack([np.cos(t) * q, np.sin(t) * q, t * 0 + .03], 1), thick * .7, m, 7, closed=True); k.ring((0, 0, .02), r * 1.12, thick, m, 40, 8); k.rivets([(cos(a) * r * 1.12, sin(a) * r * 1.12, .045) for a in np.arange(12) * T / 12], .02, m, (0, 0, 1))
        k.ring((0, 0, .035), r * .40, .010, m, 24, 5); [k.tube([(cos(a) * r * .40, sin(a) * r * .40, .035), (cos(a) * r * .9, sin(a) * r * .9, .03)], .009, m, 5) for a in np.arange(n) * T / n + pi / n]
def kalash(k, at, s=1.0, m='Gold'): k.lathe([(.10, 0), (.16, .02), (.05, .05), (.12, .10), (.15, .16), (.10, .22), (.035, .25), (.075, .29), (.08, .32), (.03, .36), (.045, .40), (.02, .46), (.001, .60)], at, m, 18) if s == 1 else k.lathe(A([(.10, 0), (.16, .02), (.05, .05), (.12, .10), (.15, .16), (.10, .22), (.035, .25), (.075, .29), (.08, .32), (.03, .36), (.045, .40), (.02, .46), (.001, .60)]) * s, at, m, 18)
def garland(k, a, b, sag, r=.045, n=26):
    """marigolds on a thread"""
    a, b = A(a), A(b); [k.ball(a + (b - a) * t - (0, 0, 4 * sag * t * (1 - t)), r * k.r.uniform(.85, 1.12), ('Saffron', 'Orange', 'Petal')[i % 3 if i % 5 else 2], 7, dent=lambda u: 1 + .16 * np.sin(np.arctan2(u[:, :, 1] if u.ndim == 3 else u[:, 1], u[:, :, 0] if u.ndim == 3 else u[:, 0]) * 6)) for i, t in enumerate(np.linspace(0, 1, n))]
def feather_eye(k, at, turn, s=1.0):
    """the eye of a peacock feather: gold, emerald, turquoise, sapphire"""
    with k.at(at, turn=turn, size=s): k.ball((0, 0, 0), (.115, .150, .014), 'Gold', 14); k.ball((0, -.008, .008), (.092, .122, .014), 'Emerald', 14); k.ball((0, -.016, .016), (.066, .084, .014), 'Turquoise', 12); k.ball((0, -.022, .024), (.040, .048, .016), 'Sapphire', 12)
def pour(k, v, f, names, g):
    """triangles with a name each -> the pile"""
    for n in np.unique(names): s = f[names == n]; u, i = np.unique(s, return_inverse=True); k.add(v[u], i.reshape(-1, 3), str(n), np.asarray(g)[u])

# ---------------------------------------------------------------- the hull as a formula: x along the ship, a round it (a = 0 the side of the camera, pi/2 the keel ... )
XS = A([-3.05, -2.7, -2.2, -1.4, -.4, .6, 1.5, 2.2, 2.7, 3.0]); RS = A([.20, .36, .56, .80, .94, .95, .82, .58, .36, .20]); ZS = A([.34, .25, .12, .02, -.02, -.02, .03, .16, .32, .46])
R_ = lambda x: sum(np.interp(np.asarray(x, float) + d, XS, RS) for d in (-.2, -.1, 0, .1, .2)) / 5; Z_ = lambda x: sum(np.interp(np.asarray(x, float) + d, XS, ZS) for d in (-.2, -.1, 0, .1, .2)) / 5
def hull(x, a, off=0.0):
    """a = angle from the top; negative = the side of the camera"""
    x, a = np.broadcast_arrays(np.asarray(x, float), np.asarray(a, float)); r = R_(x) * (1 + .018 * np.abs(np.cos(a * 8))) + off; return np.stack([x, np.sin(a) * r, Z_(x) + np.cos(a) * r * np.where(np.cos(a) > 0, .92, 1.0)], -1)
def on_hull(x, a, off=0.0): p = hull(x, a, off); n = unit(np.cross(hull(x + .02, a, off) - hull(x - .02, a, off), hull(x, a + .02, off) - hull(x, a - .02, off))); n = n if np.dot(n, p - A((x, 0, float(Z_(x))))) > 0 else -n; y = unit(A((1, 0, 0)) - n * n[0]); return p, np.stack([np.cross(y, n), y, n], 1)

@piece('royal', 160000)
def royal_sub(k):
    """the mini submarine: one velvet seat under a golden dome, a peacock at the prow whose tail runs back along the hull, a makara at the stern that holds the screw in its mouth"""
    # skin: blue and turquoise fields between golden ribs
    ribs = A([-2.75, -2.2, -1.55, -.85, -.15, .55, 1.25, 1.9, 2.5]); edge = np.concatenate([[-3.05], ribs, [3.0]]); a = np.arange(96) * T / 96
    for i in range(len(edge) - 1): x = np.linspace(edge[i], edge[i + 1], 8); k.net(hull(x[:, None], a[None]), 'Enamel' if i % 2 else 'Teal', cv=True, g=np.clip(.35 + .45 * np.abs(np.cos(a * 8)), 0, 1)[None].repeat(8, 0), flip=True)
    for i, x in enumerate(ribs): k.tube(hull(np.full(96, x), a, .012), .040 if i % 2 else .052, 'Gold', 8, closed=True, flat=1.3); [k.rivets([hull(x + s * .085, q, .004) for q in np.arange(28) * T / 28 if np.cos(q) > -.6], .015, 'Gold', (0, -.7, .7)) for s in (-1, 1)]
    for q in (.62, 1.16, 1.72): [k.tube(hull(np.linspace(-2.75, 2.5, 60), np.full(60, s * q), .010), .022, 'Gold', 6) for s in (-1, 1)]
    for i in range(len(ribs) - 1):                                                                              # inlaid flowers in every field
        x = (ribs[i] + ribs[i + 1]) / 2
        for s in (-1, 1):
            for q, r in ((.89, .105), (1.95, .11)): p, M = on_hull(x, s * q, .012); rosette(k, p, r, M, 'Gold', ('Ruby', 'Emerald', 'Sapphire')[i % 3], 8)
            if i not in (2, 5): p, M = on_hull(x, s * 1.44, .012); rosette(k, p, .13, M, 'Gold', ('Emerald', 'Ruby')[i % 2], 10)
    for x in (-1.20, .90): [cusped(k, *(lambda q: (q[0], .27, q[1]))(on_hull(x, s * 1.36, .02))) for s in (-1, 1)]    # the big windows
    for (x, n, L, w, m, tl, o) in ((2.42, 14, .62, .24, 'JPink', -.12, 0), (2.55, 12, .55, .20, 'Cream', -.10, .13)): lotus(k, (x, 0, float(Z_(x))), n, float(R_(x)) + .02, L, w, m, eul((0, -90, 0)), .32 if m == 'JPink' else .16, 'Gold', o, .10)     # lotus petals hold the prow
    lotus(k, (-2.35, 0, float(Z_(-2.35))), 14, float(R_(-2.35)) + .02, .60, .22, 'JPink', eul((0, 90, 0)), .30, 'Gold', 0, .08)
    k.box((-.2, 0, -.98), (3.6, .16, .22), 'Gold', g=.4)                                                         # keel
    # the peacock
    N = spline([A(p) for p in ((2.75, 0, .42), (3.15, 0, .62), (3.38, 0, .98), (3.30, 0, 1.40), (3.24, 0, 1.70), (3.36, 0, 1.94))], 40); t = np.linspace(0, 1, 40); k.tube(N, np.interp(t, (0, .2, .45, .75, .9, 1), (.30, .31, .21, .125, .11, .10)), 'Enamel', 20, g=np.interp(t, (0, 1), (.2, 1)), caps=True); h = A((3.42, 0, 2.02)); k.ball(h, (.165, .118, .125), 'Enamel', 18, g=.9)
    for j in range(5): r0 = np.interp(.12 + .13 * j, t, np.interp(t, (0, .2, .45, .75, .9, 1), (.30, .31, .21, .125, .11, .10))); i = int((.12 + .13 * j) * 39); d = unit(N[i + 1] - N[i]); k.ring(N[i], r0 * 1.03, .020, 'Gold', 28, 7, turn=look(d))
    for i in range(7, 26, 2):                                                                                    # scales of enamel on the breast
        d = unit(N[i + 1] - N[i]); M = np.asarray(look(d)); r0 = np.interp(t[i], (0, .2, .45, .75, .9, 1), (.30, .31, .21, .125, .11, .10))
        for q in np.arange(9) * T / 9 + (i % 4) * .17: o = M @ A((cos(q), sin(q), 0)); petal(k, N[i] + o * (r0 + .004), o, -d, .13, .10, 'Turquoise' if i % 4 == 1 else 'Emerald', .12, .008, k.r.uniform(.3, .9))
    k.tube([h + (.12, 0, .01), h + (.24, 0, -.02), h + (.31, 0, -.08)], [.055, .035, .004], 'Gold', 9); [(k.ball(h + (.055, s * .098, .03), .036, 'Swan', 10), k.ball(h + (.065, s * .122, .03), .022, 'Void', 9), k.ball(h + (.075, s * .140, .042), .008, 'Swan', 5), k.tube([h + (-.04, s * .108, .07), h + (.05, s * .112, .085), h + (.12, s * .075, .06)], .012, 'Swan', 5)) for s in (-1, 1)]
    for q in np.linspace(-.7, .7, 7): e = h + (-.04 - .10 * abs(q), sin(q) * .22, .12 + .24 * cos(q)); k.tube([h + (0, 0, .10), (h + e) / 2 + (.02, 0, .06), e], .008, 'Gold', 5); k.gem(e + (0, 0, .01), .036, 'Sapphire', 7); k.ball(e - (0, 0, .03), .018, 'Gold', 7)
    pearls(k, [N[24] + (0, sin(q) * .18, .02) + A((cos(q) * .18, 0, -.10 * (cos(q) + 1))) for q in np.linspace(0, T, 15)], .022); k.gem(N[24] + (.20, 0, -.26), .055, 'Emerald', 8, turn=ALONG)
    for s in (-1, 1):                                                                                            # the train of the peacock: feathers laid back over the hull
        for i, q in enumerate(np.linspace(.30, 1.62, 9)):
            x1 = 1.05 + .42 * ((i * 2) % 3) + (.25 if i in (0, 8) else 0); x = np.linspace(2.62, x1, 16); w = np.linspace(.75, q, 16) if q > .75 else np.linspace(.62, q, 16); P = hull(x, s * w, .035); k.tube(P, np.linspace(.020, .010, 16), 'Gold', 5)
            for j in range(3, 15): p, M = on_hull(float(x[j]), s * float(w[j]), .030); d = unit(P[j] - P[j - 1]); sd = np.cross(M[:, 2], d); [petal(k, p, M[:, 2], d * .8 + sd * e * .75, .115, .035, 'Emerald' if j % 2 else 'Turquoise', .05, .006, .3 + .05 * j) for e in (-1, 1)]
            p, M = on_hull(float(x1), s * float(w[-1]), .045); d = unit(P[-1] - P[-2]); y = unit(d - M[:, 2] * np.dot(d, M[:, 2])); feather_eye(k, p, np.stack([np.cross(-y, M[:, 2]), -y, M[:, 2]], 1), .92)
    # the makara
    c = A((-3.0, 0, .34))
    def f(q, m): q.ball(c, (.40, .30, .30), m, 20); q.ball(c + (-.30, 0, .13), (.34, .20, .13), m, 18); q.ball(c + (-.28, 0, -.17), (.30, .17, .085), m, 16); q.tube(spline([c + (-.52, 0, .18), c + (-.72, 0, .26), c + (-.80, 0, .44), c + (-.70, 0, .58), c + (-.58, 0, .52)], 16), np.linspace(.13, .055, 16), m, 12); [(q.ball(c + (-.12, s * .22, .20), (.12, .09, .10), m, 12), q.tube([c + (.05, s * .22, .14), c + (.20, s * .40, .30), c + (.42, s * .42, .42)], [.10, .08, .02], m, 9), q.tube([c + (.0, s * .16, .24), c + (.12, s * .20, .46), c + (.30, s * .20, .60)], [.07, .05, .012], m, 9)) for s in (-1, 1)]
    k.sculpt(lambda q: f(q, 'Gold'), .016, 'Gold', 9000, 2, lambda p, n: .010 * np.abs(np.sin(p[:, 0] * 38 + 5 * np.abs(p[:, 1]))) * (p[:, 0] > c[0] - .1) + .004 * nz(p * 14, 3), g=.6)
    for s in (-1, 1): k.ball(c + (-.16, s * .285, .22), .052, 'Ruby', 10); k.ring(c + (-.16, s * .275, .22), .060, .012, 'Copper', 18, 6, turn=UP); [k.tube([c + (-.24 - .10 * j, s * .13, .045), c + (-.25 - .10 * j, s * .135, -.035)], [.022, .003], 'Swan', 7) for j in range(4)]; [k.tube([c + (-.27 - .10 * j, s * .12, -.12), c + (-.27 - .10 * j, s * .12, -.05)], [.018, .003], 'Swan', 7) for j in range(3)]; [petal(k, c + (.30, s * (.20 + .04 * j), .10 - .16 * j), (0, s, .2), (.9, s * .35, .25 - .3 * j), .40, .13, 'Teal', .10, .012, .5, 'Gold') for j in range(3)]
    k.tube([c + (0, 0, -.02), c + (-.86, 0, -.02)], .055, 'Copper', 12); [k.ring(c + (x, 0, -.02), .075, .018, 'Gold', 20, 7, turn=ALONG) for x in (-.45, -.60, -.78)]
    # fins like the leaves of a fan
    def fin(at, d, up, L, w, m, n=7):
        at, d, up = A(at), unit(A(d)), unit(A(up)); nn = np.cross(d, up); tip = []
        for i, q in enumerate(np.linspace(-.62, .62, n)): v = d * cos(q) + up * sin(q); LL = L * (1 - .16 * abs(q)); petal(k, at, nn, v, LL, w, m if i % 2 else 'Gold', .02, .022, .5, 'Gold'); tip.append(at + v * (LL + .02))
        [pearl(k, p, .026, 'Gold') for p in tip]; k.ball(at, .10, 'Gold', 12)
    fin((-2.45, 0, .62), (-.55, 0, .85), (.85, 0, .55), .92, .20, 'Teal'); fin((-2.45, 0, -.42), (-.6, 0, -.8), (.8, 0, -.6), .62, .17, 'Teal', 5)
    for s in (-1, 1): fin((-2.1, s * .50, .10), (-.45, s * .88, -.05), (.88, s * .45, .1), .70, .17, 'JPink', 6); fin((1.55, s * .74, -.12), (-.30, s * .92, -.18), (.92, s * .30, 0), .58, .15, 'JPink', 5)
    # deck of dark wood, a golden rail round the cockpit
    z0 = .84; u = np.linspace(-1.55, 1.35, 12)
    for i, y in enumerate(np.linspace(-.36, .36, 7)): h_ = lambda x: float(Z_(x) + .92 * np.sqrt(max(.01, R_(x) ** 2 - y * y))) + .03; [k.plank((x0, y, h_(x0)), (x1, y, h_(x1)), .10, .035, 'Bark', g=.3 + .5 * ((i * 3) % 5) / 5) for x0, x1 in ((-1.75, -1.2), (-1.2, -.80), (.80, 1.2), (1.2, 1.6))]
    k.lathe([(.80, -.18), (.82, 0), (.86, .06), (.80, .13), (.74, .10), (.70, 0), (.70, -.18)], (0, 0, z0), 'Gold', 48); k.lathe([(.70, .10), (.66, -.40), (.001, -.42)], (0, 0, z0), 'EnamelRed', 40); [k.gem((cos(q) * .855, sin(q) * .855, z0 + .05), .036, ('Ruby', 'Emerald', 'Sapphire')[i % 3], 7, turn=look((cos(q), sin(q), 0))) for i, q in enumerate(np.arange(24) * T / 24)]; pearls(k, [(cos(q) * .83, sin(q) * .83, z0 + .115) for q in np.linspace(0, T, 41)], .020)
    # the seat: red velvet with buttons, a wheel, dials, two levers
    k.ball((-.20, 0, z0 - .10), (.34, .36, .16), 'Banner', 22); k.ball((-.46, 0, z0 + .22), (.13, .36, .36), 'Banner', 22); [k.ball((-.335 + .02 * abs(y) * 9, y * .24, z0 + .22 + z * .15), .022, 'Gold', 7) for y in (-1, 0, 1) for z in (-1, 0, 1)]; k.tube([(-.46, cos(q) * .37, z0 + .22 + sin(q) * .37) for q in np.linspace(-.6, pi + .6, 26)], .030, 'Gold', 8); kalash(k, (-.46, 0, z0 + .59), .32)
    W_ = eul((0, -62, 0)); k.tube([(.50, 0, z0 - .30), (.34, 0, z0 + .14)], .030, 'Gold', 9); k.ring((.33, 0, z0 + .16), .19, .017, 'Bark', 30, 8, turn=W_); [k.tube([(.33, 0, z0 + .16), A((.33, 0, z0 + .16)) + W_ @ A((cos(q) * .19, sin(q) * .19, 0))], .010, 'Gold', 6) for q in np.arange(8) * T / 8]; k.ball((.33, 0, z0 + .16), .035, 'Gold', 9)
    [(k.lathe([(.085, 0), (.09, .03), (.075, .035), (.001, .035)], (.54, y, z0 + .06), 'Gold', 18, rot=(0, -60, 0)), k.lathe([(.07, .036), (.001, .042)], (.54, y, z0 + .06), 'GlassGold', 16, rot=(0, -60, 0))) for y in (-.24, .24)]; [(k.tube([(.05, s * .46, z0 - .1), (.12, s * .47, z0 + .18)], .014, 'Copper', 7), k.ball((.12, s * .47, z0 + .20), .036, 'Ruby', 9)) for s in (-1, 1)]
    # the chhatri: eight thin columns with lobed arches, wide eaves with pearls, lotus petals, a golden dome
    H = z0 + 1.10; B = np.arange(8) * T / 8 + T / 16; col = [A((cos(q) * .74, sin(q) * .74, 0)) for q in B]
    for q, p in zip(B, col): k.lathe([(.060, .08), (.062, .14), (.036, .18), (.030, .55), (.034, .95), (.055, 1.0), (.060, 1.06)], p + (0, 0, z0), 'Gold', 12); k.ring(p + (0, 0, z0 + .60), .040, .012, 'Ruby', 14, 6); lotus(k, p + (0, 0, z0 + .92), 6, .030, .13, .07, 'Cream', None, .45, None, 0, .3)
    for i in range(8):                                                                                            # lobed arches between the columns
        a0, a1 = B[i], B[i] + T / 8; s = np.linspace(0, 1, 37); q = a0 + (a1 - a0) * s; z = z0 + .74 + .26 * np.sin(s * pi) ** .7 - .055 * np.abs(np.cos(s * pi * 3.5)); k.tube(np.stack([np.cos(q) * .745, np.sin(q) * .745, z], 1), .020, 'Gold', 6); [k.add(np.concatenate([np.stack([np.cos(q) * r, np.sin(q) * r, z], 1), np.stack([np.cos(q) * r, np.sin(q) * r, z * 0 + H + .02], 1)]), [((j, j + 1, 38 + j, 37 + j) if r > .74 else (j + 1, j, 37 + j, 38 + j)) for j in range(36)], 'Enamel', .5, 0, False) for r in (.75, .73)]; m_ = a0 + T / 16; k.gem((cos(m_) * .76, sin(m_) * .76, z0 + 1.075), .040, 'Ruby' if i % 2 else 'Emerald', 7, turn=look((cos(m_), sin(m_), 0)))
    k.lathe([(.70, H), (1.10, H - .13), (1.13, H - .115), (1.10, H - .09), (.78, H + .07), (.74, H + .10), (.001, H + .10)], m='Gold', n=48); k.lathe([(1.08, H - .125), (.72, H - .005), (.001, H)], m='EnamelRed', n=48, rot=(0, 0, 0)); k.ring((0, 0, H - .115), 1.12, .022, 'Copper', 64, 7); [k.tube([(cos(q) * .77, sin(q) * .77, H - .11), (cos(q) * .92, sin(q) * .92, H - .15), (cos(q) * 1.03, sin(q) * 1.03, H - .11)], .018, 'Gold', 6) for q in B]
    for i, q in enumerate(np.arange(40) * T / 40): L = .13 if i % 2 else .08; p = A((cos(q) * 1.10, sin(q) * 1.10, H - .135)); [pearl(k, p - (0, 0, .034 * j), .016) for j in range(1, 1 + int(L / .034))]; k.ball(p - (0, 0, L + .02), (.018, .018, .028), 'Emerald' if i % 4 == 1 else 'Gold', 7)
    k.lathe([(.62, H + .09), (.66, H + .15), (.62, H + .24), (.60, H + .26)], m='Enamel', n=48); [rosette(k, (cos(q) * .655, sin(q) * .655, H + .17), .055, look((cos(q), sin(q), 0)), 'Gold', 'Ruby' if i % 2 else 'Sapphire', 6) for i, q in enumerate(np.arange(16) * T / 16)]
    ph = np.linspace(0, 1, 26); pr = np.stack([np.interp(ph, (0, .12, .3, .5, .68, .82, .92, 1), (.60, .72, .80, .74, .55, .32, .15, .07)), H + .25 + .92 * ph], 1); k.lathe(pr, m='Gold', n=64, wob=lambda aa, z: 1 + .030 * np.abs(np.cos(aa * 8)) ** .6, g=lambda v: np.clip(.35 + .5 * np.abs(np.cos(np.arctan2(v[:, 1], v[:, 0]) * 8)), 0, 1))
    lotus(k, (0, 0, H + .23), 16, .63, .40, .24, 'JPink', None, .38, 'Gold', 0, -.06); lotus(k, (0, 0, H + .22), 16, .66, .27, .20, 'Cream', None, .50, 'Gold', T / 32, -.04); lotus(k, (0, 0, H + 1.12), 8, .07, .17, .11, 'JPink', None, 1.0, 'Gold', 0, .4); k.lathe([(.10, 0), (.17, .03), (.18, .07), (.10, .10)], (0, 0, H + 1.18), 'Copper', 24, wob=lambda aa, z: 1 + .10 * np.abs(np.cos(aa * 6))); kalash(k, (0, 0, H + 1.27), .95)
    # periscope, lamps, flag, garlands
    P = spline([A(p) for p in ((-1.05, .20, .8), (-1.05, .20, 1.9), (-1.05, .20, 2.35), (-.98, .18, 2.52), (-.80, .14, 2.54))], 30); k.tube(P, .055, 'Copper', 14); [k.ring(P[i], .068, .018, 'Gold', 20, 7) for i in (3, 9, 15, 20)]; k.lathe([(.085, 0), (.10, .10), (.085, .11), (.001, .10)], P[-1] - (.02, 0, 0), 'Gold', 18, rot=(0, 90, -10)); k.ball(P[-1] + (.08, -.015, 0), (.02, .07, .07), 'GlassGold', 14)
    k.tube([(-1.95, 0, .6), (-2.02, 0, 2.15)], [.028, .018], 'Gold', 9); kalash(k, (-2.02, 0, 2.12), .30); v = np.linspace(0, 1, 12); D.cloth(k, np.stack([np.stack([-2.04 - .95 * v, .07 * np.sin(v * 7 + z * 2) * v, 2.05 - .46 * z * (1 - v * .62) - .12 * v], 1) for z in np.linspace(0, 1, 7)]), 'Saffron'); rosette(k, (-2.26, -.05, 1.79), .09, UP, 'Gold', 'Ruby', 10)
    [W.lantern(k, p) for p in ((1.62, -.34, .98), (-1.70, -.34, .92), (1.62, .34, .98))]
    for s in (-1, 1): xs = np.linspace(-1.55, 1.95, 6); [garland(k, hull(xs[i], s * .74, .04), hull(xs[i + 1], s * .74, .04), .17, .040, 17) for i in range(5)]
@piece('royal')
def royal_screw(k):
    """the screw: five petals of brass round a lotus bud. Turns round the x axis, its middle is at 0"""
    k.lathe([(.001, -.12), (.10, -.10), (.13, 0), (.10, .10), (.055, .16), (.001, .26)], m='Gold', n=18, rot=(0, -90, 0))
    for i in range(5):
        q = i * T / 5; d = A((0, cos(q), sin(q))); s = A((0, -sin(q), cos(q)))
        def f(u, v): x = u * 2 - 1; w = .17 * np.sin(np.clip(v * .9 + .1, 0, 1) * pi) ** .55; tw = .75 - .45 * v; return d * (.08 + .46 * v)[..., None] + (s * cos(.6) + A((1, 0, 0)) * sin(.6)) * (x * w)[..., None] + A((1, 0, 0)) * (.05 * x * tw)[..., None]
        k.slab(f, 7, 10, .022, 'Copper', g=.6); e = np.linspace(0, 1, 10); [k.tube(f(np.full(10, x), e), .013, 'Gold', 5) for x in (0, 1)]

# ---------------------------------------------------------------- the maharaja
def ell(P, c, r): r = A(r); return (np.linalg.norm((P - A(c)) / r, axis=1) - 1) * r.min()
seg, smin = _P['seg'], _P['smin']; smax = lambda a, b, h: -smin(-a, -b, h)
def cone(P, a, b, r0, r1): a, b = A(a), A(b); u = b - a; t = np.clip((P - a) @ u / (u @ u), 0, 1); return np.linalg.norm(P - a - t[:, None] * u, axis=1) - (r0 + (r1 - r0) * t)
def carve(k, field, lo, hi, h, tris, colour, shade=None, at=None):
    """skin of a distance field; colour(p) gives every triangle its name"""
    c = Carved(lo, hi, h, lambda P: (field(P), np.zeros(len(P), int)), lambda P, d, i: d, tris, 9); v = np.asarray(c.v, float); f = np.asarray(c.f); m = v[f].mean(1); g = np.clip((shade(v) if shade else .6) + .10 * nz(v * 30, 3) - .05, 0, 1) * np.ones(len(v)); n = colour(m); v = at(v) if at else v; pour(k, v, f, n, g)
def ray(field, x, z, y0=-1.6, y1=.6, n=500): y = np.linspace(y0, y1, n); P = np.stack([np.full(n, x), y, np.full(n, z)], 1); f = field(P); i = int(np.argmax(f < 0)); return A((x, y[i], z)) if (f < 0).any() else None
@piece('royal', 170000)
def maharaja(k):
    """a Bengal tiger, maharaja of the river: white jama with golden flowers, sash and katar, strands of pearls, a turban with emeralds and a plume, a rose in his paw; he sits on a low throne in front of a golden peacock's tail"""
    S = .50                                                                                                       # the seat
    # throne
    k.block((0, .06, .10), (1.95, 1.42, .14), 'Marble', chip=.3); k.box((0, .06, .19), (1.80, 1.28, .06), 'Gold', g=.4); k.box((0, .06, .30), (1.62, 1.12, .18), 'EnamelRed', g=.4); k.box((0, .06, .41), (1.80, 1.28, .06), 'Gold', g=.6)
    for s in (-1, 1): [rosette(k, (x, .06 - .565, .30), .070, UP, 'Gold', ('Emerald', 'Ruby', 'Sapphire')[i % 3], 8) for i, x in enumerate(np.linspace(-.70, .70, 8))] if s < 0 else None; [rosette(k, (s * .815, y, .30), .070, look((s, 0, 0)), 'Gold', 'Ruby', 8) for y in (-.35, -.08, .19, .46)]; [(k.lathe([(.10, 0), (.13, .04), (.07, .09), (.11, .16), (.10, .24)], (s * .88, y, 0), 'Gold', 16), k.lathe([(.07, 0), (.09, .03), (.05, .06), (.085, .12), (.07, .17), (.02, .20), (.001, .26)], (s * .84, y, .43), 'Gold', 16), k.gem((s * .84, y, .72), .040, 'Ruby', 7)) for y in (-.52, .64)]
    pearls(k, [(-.88, -.60, .385), (0, -.60, .385), (.88, -.60, .385)], .018)
    k.block((0, .02, .50), (1.50, 1.08, .15), 'Banner', bev=.07, chip=0, wear=0, rough=.004); [k.tube([(-.72, y, .50), (.72, y, .50)], .016, 'Gold', 6) for y in (-.525, .565)]; [k.tube([(s * .755, -.50, .50), (s * .755, .54, .50)], .016, 'Gold', 6) for s in (-1, 1)]
    for sx in (-1, 1): k.ball((sx * .76, -.53, .49), .045, 'Gold', 9); [k.tube([(sx * .76, -.53, .47), (sx * (.77 + .02 * j), -.555, .36)], .007, 'Gold', 4) for j in range(-2, 3)]; k.lathe([(.001, -.02), (.09, 0), (.155, .04), (.165, .28), (.155, .52), (.09, .56), (.001, .58)], (sx * .60, .52 - .56 * 0, .70), 'Teal', 20, rot=(90, 0, sx * 14)); k.ring((sx * .60 + (.0), -.03, .70), .10, .012, 'Gold', 20, 6, turn=UP)
    k.lathe([(.001, -.02), (.10, 0), (.19, .05), (.20, .5), (.19, .95), (.10, 1.0), (.001, 1.02)], (-.50, .47, .78), 'Banner', 24, rot=(0, 90, 0)); [k.ring((x, .47, .78), .198, .014, 'Gold', 28, 6, turn=ALONG) for x in (-.42, -.2, 0, .2, .42)]
    # the back: a peacock's tail of gold
    c = A((0, .66, .62)); k.ball(c + (0, .02, .20), (.66, .05, .66), 'Enamel', 32)
    for ring_, (n, L, off, s) in enumerate(((13, 1.62, 0, 1.25), (12, 1.28, .5, 1.05), (11, .98, 0, .9))):
        for i in range(n):
            q = pi * (i + .5 + off * .0) / n * 1.06 - .03 * pi if ring_ != 1 else pi * (i + .5) / n; d = A((cos(q), 0, sin(q))); y = -.018 * ring_; k.tube([c + d * .30 + (0, y, 0), c + d * (L - .10) + (0, y, 0)], [.022, .012], 'Gold', 6); M = np.stack([np.cross(-d, A((0, -1, 0))), -d, A((0, -1, 0))], 1); feather_eye(k, c + d * L + (0, y - .02, 0), M, s * 1.12)
            for j in range(10): r = .42 + (L - .60) * j / 9; [petal(k, c + d * r + (0, y - .004, 0), (0, -1, 0), d * .8 + np.cross(d, A((0, 1, 0))) * e * .7, .15 * s, .045, ('Emerald', 'Turquoise', 'Gold')[(j + ring_) % 3], .06, .006, k.r.uniform(.3, .9)) for e in (-1, 1)]
    t = np.linspace(-.03 * pi, 1.03 * pi, 60); k.tube(np.stack([np.cos(t) * 1.86 * 1.0, t * 0 + .68, .62 + np.sin(t) * 1.86], 1), .030, 'Gold', 8); [k.gem((cos(q) * 1.86, .65, .62 + sin(q) * 1.86), .045, ('Ruby', 'Emerald')[i % 2], 7, turn=UP) for i, q in enumerate(np.linspace(0, pi, 19))]; [pearl(k, (cos(q) * 1.93, .67, .62 + sin(q) * 1.93), .026) for q in np.linspace(-.02 * pi, 1.02 * pi, 74)]
    kalash(k, (0, .67, 2.50), .55)
    # the coat (jama) with sleeves and the crossed legs under its skirt
    def coat(P):
        d = ell(P, (0, .10, S + .52), (.255, .205, .34)); d = smin(d, ell(P, (0, .02, S + .34), (.285, .245, .22)), .12); d = smin(d, ell(P, (0, .10, S + .74), (.30, .15, .115)), .10); M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = smin(d, cone(M, (.10, .04, S + .20), (.52, -.16, S + .185), .165, .125), .10); d = smin(d, cone(M, (.52, -.16, S + .175), (.12, -.44, S + .15), .125, .085), .06); d = smin(d, ell(P, (0, -.14, S + .13), (.46, .34, .075)), .09)
        d = smin(d, cone(P, (-.28, .10, S + .73), (-.45, -.04, S + .46), .105, .085), .05); d = smin(d, cone(P, (-.45, -.04, S + .46), (-.26, -.27, S + .55), .082, .062), .03); d = smin(d, cone(P, (.28, .10, S + .73), (.47, -.02, S + .47), .105, .085), .05); d = smin(d, cone(P, (.47, -.02, S + .47), (.45, -.29, S + .33), .082, .062), .03)
        a = np.arctan2(P[:, 0], -P[:, 1] + .1); w = np.clip((S + .36 - P[:, 2]) / .28, 0, 1); return d - .012 * w * np.sin(a * 26) - .004 * np.sin(P[:, 2] * 60 + 4 * P[:, 0]) * (np.abs(P[:, 0]) > .30) * (P[:, 2] > S + .36)
    def dress(p): r = np.full(len(p), 'Cream', dtype=object); open_ = (np.abs(p[:, 0] - .05 * (p[:, 2] - S - .6)) < .012) & (p[:, 2] > S + .50) & (p[:, 1] < 0); r[open_] = 'Gold'; r[(p[:, 2] < S + .085) & (p[:, 1] < .25)] = 'Gold'; r[np.abs(p[:, 2] - S - .115) < .010] = 'Gold'; return r.astype(str)
    carve(k, coat, (-.75, -.62, S - .02), (.75, .42, S + .92), .0125, 30000, dress, lambda v: .72)
    for i in range(120):                                                                                          # golden flower sprays all over the cloth
        x = -.62 + 1.24 * ((i * .618) % 1); z = S + .16 + .62 * ((i * .3819 + .1) % 1); p = ray(coat, x, z)
        if p is None or abs(x) < .06 and z > S + .45: continue
        [k.ball(p + (cos(q) * .013, -.003, sin(q) * .013), (.0085, .004, .0085), 'Gold', 6) for q in np.arange(5) * T / 5]; k.ball(p - (0, .005, 0), .006, 'Ruby', 5); k.tube([p - (0, 0, .012), p - (.004, 0, .034)], .0028, 'Emerald', 4)
    # sash with two ends, and the katar
    a = np.linspace(-pi, 0, 26); w = lambda q, z: ray(lambda P: coat(np.stack([P[:, 0], P[:, 1], P[:, 2]], 1)), cos(q) * .275, z); 
    for j, z in enumerate(np.linspace(S + .335, S + .435, 5)): k.tube([(cos(q) * .305, .05 + sin(q) * .285, z + .010 * sin(q * 3 + j)) for q in np.linspace(-pi - .3, .3, 40)], .026, 'Saffron' if j % 2 else 'BannerGold', 8)
    for s, L in ((-1, .30), (1, .36)):
        v = np.linspace(0, 1, 14); P = [ray(coat, .03 + s * .055 + s * .035 * q, S + .36 - L * q * .75) for q in v]; P = np.array([p if p is not None else (0, -.5, S + .1) for p in P]); P[:, 1] = np.minimum.accumulate(P[:, 1]) - .022; D.cloth(k, np.stack([P + (x * .055, -.006 * cos(x * 6), 0) for x in np.linspace(-1, 1, 9)]), 'Saffron'); [k.tube(P + (x * .055, -.004, 0), .005, 'Gold', 4) for x in (-1, 1)]; [k.tube([P[-1] + (x, 0, 0), P[-1] + (x * 1.1, -.012, -.045)], .005, 'Gold', 4) for x in np.linspace(-.05, .05, 9)]; rosette(k, P[-3] + (0, -.012, 0), .034, UP, 'Gold', 'Ruby', 6)
    with k.at((-.13, -.275, S + .45), (0, 24, 0)): [k.tube([(x, 0, 0), (x, 0, .17)], .011, 'Gold', 7) for x in (-.045, .045)]; [k.tube([(-.045, 0, z), (.045, 0, z)], .010, 'Gold', 7) for z in (.045, .075)]; k.box((0, 0, -.005), (.12, .03, .025), 'Gold'); k.gem((0, -.02, 0), .018, 'Emerald', 7, turn=UP); k.lathe([(.001, -.20), (.020, -.17), (.045, -.02)], (0, 0, 0), 'EnamelRed', 12)
    # pearls and emeralds on the breast
    for j, (r, dz) in enumerate(((.13, .17), (.165, .26), (.20, .36))):
        P = []
        for q in np.linspace(-1, 1, 21): p = ray(coat, r * math.sin(q * pi / 2) * (1 + .10 * j), S + .80 - dz * (1 - abs(q) ** 2.2)); p is not None and P.append(p - (0, .014, 0))
        pearls(k, P, .0125 + .0015 * j); p = ray(coat, 0, S + .80 - dz); k.gem(p - (0, .022, .030), .030 + .006 * j, 'Emerald' if j != 1 else 'Ruby', 7, turn=UP); k.ring(p - (0, .018, .030), .036 + .006 * j, .006, 'Gold', 18, 5, turn=UP); pearl(k, p - (0, .025, .085 + .008 * j), .013)
    # collar, cuffs
    k.ring((0, .07, S + .855), .118, .022, 'Gold', 30, 8, turn=eul((-12, 0, 0))); [(k.ring(A(p), .070, .014, 'Gold', 24, 7, turn=look(d)), k.ring(A(p) + unit(A(d)) * .03, .068, .010, 'Swan', 24, 6, turn=look(d))) for p, d in (((-.28, -.25, S + .545), (.19, -.23, .09)), ((.452, -.265, S + .345), (-.02, -.27, -.14)))]
    # head
    H = A((0, -.01, S + 1.10)); q_ = .240; hd = lambda p: H + A(p) * q_
    def face(P):
        M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = ell(M, (0, .08, .10), (.96, .92, .88)); d = smin(d, ell(M, (.52, -.34, -.28), (.46, .44, .40)), .30); d = smin(d, cone(M, (0, -.62, .22), (0, -1.12, -.10), .24, .17), .20); d = smin(d, ell(M, (0, -.86, -.30), (.42, .36, .27)), .16); d = smin(d, ell(M, (.185, -1.08, -.33), (.215, .18, .175)), .06); d = smin(d, ell(M, (0, -.86, -.66), (.27, .25, .17)), .12); d = smin(d, ell(M, (.86, .02, -.36), (.26, .30, .46)), .16); d = smin(d, seg(M, (.22, -.74, .34), (.62, -.60, .40), .07), .12)
        d = smin(d, ell(M, (1.02, .02, .50), (.30, .14, .32)), .10); d = smax(d, -ell(M, (1.04, -.12, .53), (.20, .13, .22)), .04); d = smin(d, seg(M, (0, .12, -.6), (0, .16, -1.25), .50), .20); d = smax(d, -ell(M, (.40, -.86, .16), (.20, .16, .125)), .05); d = smax(d, -seg(M, (0, -1.24, -.42), (0, -1.10, -.58), .022), .03); d = smax(d, -seg(M, (.0, -1.12, -.54), (.30, -.98, -.50), .022), .03); d = smax(d, -seg(M, (.30, -.98, -.50), (.44, -.86, -.40), .018), .03); return d - .012 * nz(P * (9, 9, 5), 2) * (np.abs(P[:, 0]) > .5)
    def fur(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]; r = np.full(len(p), 'Orange', dtype=object); w = .10 * nz(p * 5, 7); wh = (np.hypot(x / .52, (z + .36) / .33) < 1) & (y < -.55) | (z < -.50 + w) & (y < .2) | (np.hypot((x - .42) / .30, (z - .33) / .13) < 1) & (y < -.4) | (x > .62) & (z < -.16 + w) & (y < .1) | (np.hypot((x - 1.04) / .20, (z - .53) / .22) < 1) & (y < .0); r[wh] = 'Swan'
        st = (np.sin(z * 15 + x * 5 + 6 * w) > .52) & (x > .58) & (y < .55) & (z < .55) | (np.sin((z - .35 * x) * 19) > .42) & (z > .42) & (x < .42) & (y < -.1) | (np.sin(z * 13 + 3 * y) > .45) & (y > .3) | (x > .80) & (z > .25) & (y > .0); r[st] = 'Coal'; r[(x < .155 + .2 * (z + .10)) & (y < -1.18) & (z > -.215) & (z < -.02)] = 'JPink'; r[(x < .03) & (y < -1.12) & (z < -.20) & (z > -.45)] = 'Coal'; r[(np.hypot(x / .46, (z + .50) / .05) < 1) & (y < -.84)] = 'Coal'; r[(np.hypot((x - .40) / .235, (z - .16) / .155) < 1) & (y < -.55)] = 'Coal'; return r.astype(str)
    carve(k, face, (-1.5, -1.45, -1.3), (1.5, 1.15, 1.15), .036, 40000, fur, lambda v: .62, lambda v: H + v * q_)
    for s in (-1, 1):
        k.ball(hd((s * .395, -.70, .155)), q_ * .150, 'Petal', 18); k.ball(hd((s * .385, -.826, .150)), (q_ * .060, q_ * .03, q_ * .080), 'Void', 12); k.ball(hd((s * .385 - .04, -.850, .195)), q_ * .028, 'Swan', 7); k.tube([hd((s * .22, -.82, .235)), hd((s * .40, -.835, .300)), hd((s * .60, -.70, .245))], q_ * .035, 'Coal', 6)                                                  # amber eyes under heavy lids
        k.tube(spline([hd((s * .08, -1.26, -.27)), hd((s * .30, -1.27, -.36)), hd((s * .60, -1.10, -.34)), hd((s * .84, -.90, -.12)), hd((s * .84, -.84, .10)), hd((s * .70, -.90, .10))], 22), np.interp(np.linspace(0, 1, 22), (0, .3, .8, 1), (.012, .021, .009, .002)), 'Coal', 9)      # the proud moustache
        [k.tube([hd((s * .26, -1.20, -.30 + z)), hd((s * .75, -1.22, -.34 + z * 2.2)), hd((s * 1.20, -1.00, -.42 + z * 4))], [.0022, .0018, .0008], 'Swan', 3) for z in (-.08, -.02, .04)]; k.tube([hd((s * .20, -1.10, -.50)), hd((s * .20, -1.13, -.65))], [.0085, .001], 'Swan', 7)
        k.ring(hd((s * 1.18, -.05, .22)), .026, .005, 'Gold', 18, 5, turn=UP); pearl(k, hd((s * 1.18, -.05, .04)), .015); k.gem(hd((s * 1.18, -.05, -.07)), .014, 'Emerald', 7)
    [k.tube([hd((x * .4, -1.0, -.80)), hd((x * .55, -1.02, -1.02)), hd((x * .30, -.96, -1.22))], [.010, .009, .002], 'Swan', 6) for x in (-.35, -.18, 0, .18, .35)]                     # chin beard
    # turban
    tb = hd((0, .16, .80)); tilt = eul((-9, 0, 5)); at = lambda p: tb + tilt @ A(p)
    with k.at(tb, turn=tilt): k.ball((0, 0, .055), (.185, .20, .125), 'Rose', 26); k.ball((.02, .06, .15), (.12, .13, .10), 'Rose', 20)
    for i in range(9): f_ = i / 8; r = .222 - .010 * abs(f_ - .4) * 6; s = 1 if i % 2 else -1; q = np.linspace(0, T, 49)[:-1]; k.tube([at((cos(a_) * r, sin(a_) * r * 1.06, -.025 + .155 * f_ + s * .030 * cos(a_) - .030 * sin(a_) * (f_ - .3))) for a_ in q], .0245 - .006 * abs(f_ - .4), ('Rose', 'Rose', 'Saffron')[i % 3], 9, closed=True)
    v = np.linspace(0, 1, 10); P = np.stack([np.stack([.10 + .13 * v + .05 * u, .17 + .10 * np.sin(v * 2) + 0 * v, 1.74 - .45 * v ** 1.2 + 0 * v], 1) for u in np.linspace(-1, 1, 6)]) + (0, .03, S - .50); D.cloth(k, P, 'Rose')
    e = at((0, -.235, .085)); k.ring(e, .044, .009, 'Gold', 24, 7, turn=UP); k.gem(e - (0, .008, 0), .038, 'Emerald', 8, turn=UP); [k.gem(e + (cos(a_) * .062, .002, sin(a_) * .062), .0125, 'Ruby' if i % 2 else 'Sapphire', 6, turn=UP) for i, a_ in enumerate(np.arange(12) * T / 12)]; pearl(k, e - (0, .004, .098), .020); k.ring(e, .078, .007, 'Gold', 30, 6, turn=UP)
    petal(k, e + (0, .008, .06), (0, -1, 0), (.12, .10, 1), .20, .095, 'Gold', -.10, .010, .7, 'Gold'); k.gem(e + (.012, -.012, .13), .022, 'Ruby', 7, turn=UP); k.gem(e + (.020, .000, .19), .014, 'Emerald', 7, turn=UP)
    pearls(k, [at((cos(a_) * .235, sin(a_) * .245, .010 + .035 * cos(2 * a_))) for a_ in np.linspace(pi + .25, T - .25, 20)], .012)
    for i in range(26): q = k.r.uniform(-.5, .5); L = k.r.uniform(.22, .36); b = e + (.02, .012, .17); k.tube([b, b + (q * .10 + .02, .03, L * .5), b + (q * .30 + .06, .10 + .04 * abs(q), L)], [.0035, .003, .001], 'Swan', 4)                  # egret plume
    for q, L in ((-.32, .30), (.05, .38), (.38, .31)): b = e + (.02, .02, .15); d = unit(A((q, .22, 1))); k.tube([b, b + d * L], .005, 'Gold', 5); feather_eye(k, b + d * (L + .02), np.stack([np.cross(-d, A((0, -1, .2))), -d, unit(A((0, -1, .2)))], 1), .42)
    # paws: one holds a rose, one rests on the knee
    def paw(c, F_, N_, curl, s):
        c, F_, N_ = A(c), unit(A(F_)), unit(A(N_)); X = np.cross(F_, N_); f = lambda P: smin(smin(ell(P @ np.stack([X, F_, N_], 1).T.T - 0, c @ np.stack([X, F_, N_], 1), (.062, .066, .046)), np.minimum.reduce([smin(seg(P, c + X * x + F_ * .045, c + X * x * 1.15 + F_ * (.045 + .050 * cos(curl)) + N_ * .050 * sin(curl), .026), seg(P, c + X * x * 1.15 + F_ * (.045 + .050 * cos(curl)) + N_ * .050 * sin(curl), c + X * x * 1.1 + F_ * (.045 + .050 * cos(curl) + .030 * cos(curl * 2)) + N_ * (.050 * sin(curl) + .030 * sin(curl * 2)), .024), .01) for x in (-.045, -.015, .015, .045)]), .018), seg(P, c + X * s * .050, c + X * s * .070 + F_ * .035 + N_ * .045, .023), .015); lo = c - .17; carve(k, f, lo, c + .17, .0062, 7000, lambda p: np.where(np.sin(p @ F_ * 95) > .55, 'Coal', 'Orange').astype(str) if True else None, lambda v: .62)
        [k.ring(c + X * x * 1.05 + F_ * .062 + N_ * .012 * (curl > .5), .027, .006, 'Gold', 16, 6, turn=look(F_)) for x in (-.045, .015)]; k.gem(c + X * .015 + F_ * .062 - N_ * .030, .014, 'Ruby', 6, turn=look(-N_)); k.gem(c - X * .047 + F_ * .062 - N_ * .030, .014, 'Sapphire', 6, turn=look(-N_))
    paw((-.222, -.318, S + .565), (.55, -.55, .30), (.45, .62, .35), 1.05, 1); paw((.45, -.335, S + .310), (-.10, -.92, -.30), (0, -.30, -1), .30, -1)
    r = A((-.185, -.385, S + .60)); k.tube(spline([r - (.02, 0, .14), r, r + (.03, -.01, .13)], 10), .006, 'Leaf', 6); [petal(k, r + (.03, -.01, .13), (cos(a_), sin(a_), 0), (cos(a_) * w_, sin(a_) * w_, 1), .055, .045, 'Rose', .25, .004, k.r.uniform(.4, .9)) for n_, w_ in ((4, .15), (6, .55), (7, 1.0)) for a_ in np.arange(n_) * T / n_ + w_]; [W.leaf(k, r + (0, 0, z), a_, .055, .012, .7, .3, 'Leaf', n=4) for z, a_ in ((-.06, 3.6), (.04, 5.6))]
    # shoes that curl up, the tail with its rings
    for s in (-1, 1): P = spline([A((s * .30, -.47, S + .13)), A((s * .16, -.545, S + .125)), A((s * .05, -.60, S + .14)), A((s * .01, -.625, S + .20)), A((s * .045, -.610, S + .235))], 18); P = P + (0, -.03 * (s < 0), .012 * (s < 0)); k.tube(P, np.interp(np.linspace(0, 1, 18), (0, .3, .65, .85, 1), (.070, .068, .045, .018, .012)), 'EnamelRed', 12); k.tube(P + (0, -.012, .012), np.interp(np.linspace(0, 1, 18), (0, .3, .65, .85, 1), (.062, .060, .038, .016, .012)), 'Gold', 6); k.ball(P[-1], .020, 'Gold', 8)
    P = spline([A(p) for p in ((.34, .34, S + .16), (.72, .30, S + .10), (.98, .02, .34), (1.04, -.34, .16), (.86, -.66, .10), (.62, -.74, .18), (.60, -.70, .33))], 90); r = np.interp(np.linspace(0, 1, 90), (0, .8, 1), (.050, .046, .030)); [k.tube(P[i:i + 6], r[i:i + 6] * 1.02 ** (i // 5 % 2), 'Coal' if (i // 5) % 3 == 2 or i > 80 else 'Orange', 12) for i in range(0, 85, 5)]
    # velvet cloak with white fur over the shoulders
    u, v = np.linspace(0, 1, 25), np.linspace(0, 1, 13); sh = np.array([[(cos(a_) * (.27 + .17 * w_ ** .8), .10 + (.12 + .20 * w_) * max(0, sin(a_)) ** .8 + .03 * w_ * sin(a_ * 9) * .4, S + .84 - .70 * w_ - .05 * abs(cos(a_)) ** 3) for a_ in -.35 + u * (pi + .70)] for w_ in v]); D.cloth(k, sh, 'Plum'); [k.tube(sh[:, j] + (0, -.01, 0), .034, 'Swan', 9) for j in (0, -1)]; [k.ball(sh[i, j] + (0, -.036, .0), (.008, .008, .016), 'Coal', 6) for i in range(1, 13, 2) for j in (0, -1)]; k.tube(sh[-1], .030, 'Swan', 8)

@piece('royal')
def royal_ghat(k):
    """the landing stage: a marble terrace on carved piles with steps into the water, a carpet, lotus lamps, two parasols and garlands. Top at z = 1.1, 7 wide, 5 deep; the free side is the front"""
    Z1 = 1.10; [k.block((x, y, .20), (.55, .55, 1.4), 'Sandstone', chip=.5) for x in (-3.0, -1.0, 1.0, 3.0) for y in (-1.9, 2.0)]; k.block((0, .05, Z1 - .22), (7.0, 4.9, .30), 'Sandstone', cell=.5, chip=1)
    for i in range(10):
        for j in range(7): k.block((-3.15 + .70 * i, -2.05 + .70 * j, Z1 - .035), (.685, .685, .09), 'Marble' if (i + j) % 2 else 'Sandstone', bev=.012, cell=.35, chip=.25, wear=.3, skip='-z')
    for i in range(3): k.block((0, -2.62 - .36 * i, Z1 - .28 - .27 * i), (5.2 - .3 * i, .42, .30), 'Marble' if i % 2 == 0 else 'Sandstone', cell=.4, chip=.6)
    for x in np.linspace(-3.2, 3.2, 17): petal(k, (x, -2.44, Z1 - .10), (0, -1, 0), (0, -.10, -1), .24, .36, 'Marble', .02, .03, .5) if abs(x) > 2.6 else None
    # carpet
    k.box((0, -.35, Z1 + .018), (3.4, 3.6, .030), 'Banner', g=.4); [k.box((0, y, Z1 + .036), (3.2, .07, .010), 'BannerGold', g=.6) for y in (-1.98, -1.78, 1.10, 1.30)]; [k.box((s * x, -.34, Z1 + .036), (.07, 3.36, .010), 'BannerGold', g=.6) for s in (-1, 1) for x in (1.36, 1.56)]; [k.ball((x, y, Z1 + .036), (.06, .06, .012), ('BannerGold', 'Teal')[i % 2], 8) for i, (x, y) in enumerate([(x, y) for x in np.linspace(-1.2, 1.2, 9) for y in (-1.88, 1.20)] + [(s * 1.46, y) for s in (-1, 1) for y in np.linspace(-1.7, 1.0, 10)])]; [k.tube([(x, s2, Z1 + .02), (x + .01, s2 + e, Z1 + .008)], .010, 'BannerGold', 4) for x in np.linspace(-1.66, 1.66, 48) for s2, e in ((-2.15, -.10), (1.45, .10))]
    with k.at((0, -1.10, Z1 + .034)): [k.ball((cos(q) * .42, sin(q) * .42, 0), (.20, .075, .010), 'BannerGold' if i % 2 else 'Teal', 8, rot=(0, 0, math.degrees(q))) for i, q in enumerate(np.arange(16) * T / 16)]; k.ball((0, 0, 0), (.22, .22, .012), 'BannerGold', 20)
    # posts with lotus lamps, a fence of carved stone at the back and the sides
    posts = [(-3.25, -2.2), (3.25, -2.2), (-3.25, 2.2), (3.25, 2.2), (-1.1, 2.2), (1.1, 2.2)]
    for x, y in posts: k.block((x, y, Z1 + .42), (.36, .36, .84), 'Marble', chip=.3); k.block((x, y, Z1 + .88), (.46, .46, .10), 'Trim', chip=.4); lotus(k, (x, y, Z1 + .92), 9, .09, .24, .17, 'JPink', None, .75, 'Gold', 0, .30); lotus(k, (x, y, Z1 + .92), 7, .05, .24, .13, 'Cream', None, .40, None, .2, .22); k.ball((x, y, Z1 + 1.12), .095, 'GlassGold', 14); [rosette(k, (x, y - .185, Z1 + z), .09, UP, 'Gold', 'Ruby', 8) for z in (.30, .60)]
    def fence(a, b):
        a, b = A(a), A(b); L = np.linalg.norm(b - a); n = max(3, int(L / .20)); d = (b - a) / L; k.beam(a + (0, 0, .62), b + (0, 0, .62), .14, .10, 'Marble', grain=0); k.beam(a + (0, 0, .10), b + (0, 0, .10), .12, .10, 'Marble', grain=0); M = np.stack([d, np.cross(A((0, 0, 1)), d) * 1.0, A((0, 0, 1))], 1); R = np.stack([d, A((0, 0, 1)), np.cross(d, A((0, 0, 1)))], 1)
        for i in range(n): c = a + d * (L * (i + .5) / n) + (0, 0, .36); k.ring(c, .092, .020, 'Marble', 16, 5, turn=R); [k.tube([c + d * sx * .09 + (0, 0, sz * .09), c + d * sx * .02 + (0, 0, sz * .21)], .018, 'Marble', 5) for sx in (-1, 1) for sz in (-1, 1)]; i % 2 and k.ball(c, .030, 'Gold', 7)
    fence((-3.05, 2.2, Z1), (-1.3, 2.2, Z1)); fence((-.9, 2.2, Z1), (.9, 2.2, Z1)); fence((1.3, 2.2, Z1), (3.05, 2.2, Z1)); [fence((s * 3.25, .55, Z1), (s * 3.25, 2.0, Z1)) for s in (-1, 1)]
    garland(k, (-3.25, 2.1, Z1 + .80), (-1.1, 2.1, Z1 + .80), .30, .05, 34); garland(k, (-1.1, 2.1, Z1 + .80), (1.1, 2.1, Z1 + .80), .30, .05, 34); garland(k, (1.1, 2.1, Z1 + .80), (3.25, 2.1, Z1 + .80), .30, .05, 34)
    # two parasols of silk
    for s, m in ((-1, 'Saffron'), (1, 'Rose')):
        c = A((s * 2.45, 1.45, Z1)); k.block(c + (0, 0, .10), (.5, .5, .2), 'Marble', chip=.3); k.tube([c + (0, 0, .15), c + (0, 0, 2.75)], .032, 'Gold', 10); q = np.arange(48) * T / 48
        P = np.stack([np.stack([c[0] + np.cos(q) * r * (1 - .035 * np.abs(np.sin(q * 6)) * (r > .5)), c[1] + np.sin(q) * r * (1 - .035 * np.abs(np.sin(q * 6)) * (r > .5)), c[2] + z - .05 * np.abs(np.sin(q * 6)) * (r / 1.1) ** 2], 1) for r, z in ((.03, 2.80), (.35, 2.72), (.70, 2.55), (.98, 2.32), (1.10, 2.16), (1.10, 1.98))]); k.net(P, m, cv=True, g=np.where((np.arange(48) // 4) % 2, .9, .3)[None].repeat(6, 0)); k.net(P * (1, 1, 1) - (0, 0, .012), 'Cream', cv=True, flip=True)
        [k.tube(np.concatenate([P[i], P[i][:1]]), .018, 'Gold', 5) for i in (3, 4)]; [k.tube(P[:5, j], .012, 'Gold', 5) for j in range(0, 48, 4)]; [(k.tube([P[5, j], P[5, j] - (0, 0, .07)], .010, 'Gold', 4), pearl(k, P[5, j] - (0, 0, .09), .022, 'Gold')) for j in range(0, 48, 2)]; kalash(k, c + (0, 0, 2.78), .62); [k.tube([c + (0, 0, 2.05), c + (cos(a_) * .70, sin(a_) * .70, 2.52)], .010, 'Gold', 4) for a_ in np.arange(8) * T / 8]
    # small things of a prince: a tray of sweets, a hookah, a chest, a gramophone horn
    c = A((2.15, -.35, Z1)); k.lathe([(.24, 0), (.26, .03), (.09, .06), (.06, .20), (.30, .26), (.32, .30), (.001, .28)], c, 'Gold', 26); [k.ball(c + (cos(q) * r, sin(q) * r, .335 + h_), .045, m_, 9) for r, h_, m_, n_ in ((.18, 0, 'Saffron', 9), (.10, .05, 'JPink', 5), (.0, .10, 'Cream', 1)) for q in np.arange(n_) * T / n_]
    c = A((-2.2, -.2, Z1)); k.lathe([(.16, 0), (.20, .05), (.21, .16), (.12, .27), (.05, .31), (.04, .42), (.07, .46), (.03, .52), (.03, .78), (.09, .84), (.10, .92), (.001, .90)], c, 'Turquoise', 24); [k.ring(c + (0, 0, z), r_, .012, 'Gold', 24, 6) for z, r_ in ((.10, .212), (.27, .122), (.46, .072), (.84, .092))]; k.tube(spline([c + (.05, -.02, .50), c + (.32, -.15, .62), c + (.45, -.30, .20), c + (.20, -.52, .04), c + (-.15, -.45, .04), c + (-.28, -.62, .10)], 40), .018, 'EnamelRed', 8); F.chest(k, (2.55, .55, Z1), .62, (0, 0, -28), 62)
if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Realm'), os.path.join(F.GAME, 'Temp', 'royal'), dict(royal=(14, 3.0)))
