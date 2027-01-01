"""The royal airship of Candlepeak: envelope, swan boat, fan wings, the long wooden bridge and its landing (Blender 5.3, no window). Kit: fortress.py, facade.py, farm.py.
After the balloons of 1783: sky blue and gold, fleur-de-lis, suns with faces, swags with tassels, a crown (Versailles, Cooper Hewitt, Royal Society; links in docs/BALLOON.md).
Metres, front = -Y (the swan looks that way), the deck of the boat is z = 0.     blender -b -P tools/blender/balloon.py -- [names | groups] [--draft] [--pic]     ... -- --sheet [groups]
Out: src/game/Assets/Game/Models/Balloon/<name>.fbx, pictures in src/game/Temp/balloon. Own work, free to share."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F
from fortress import np, T, pi, cos, sin, rad, nz, unit, spline, eul, flame, ss
import facade as D
from farm import A, tap, lantern, frame, planks_wall, shingles
F.LOOK.update(SkyBlue=((.05, .20, .46), (.16, .42, .74), None, 1, .35, 0), Cream=((.80, .72, .55), (1, .96, .84), None, 1, .3, 0), Swan=((.82, .82, .80), (1, 1, .98), None, 1, .45, 0), Bronze=((.28, .17, .07), (.55, .36, .16), None, 1, .5, 0), Marble=((.70, .67, .62), (.95, .93, .90), None, 1, .5, 0), Slab=((.34, .33, .31), (.55, .53, .50), 'Rock030', .6, .2, 0))
F.SOFT.update(SkyBlue=.25, Cream=.25, Swan=.2)
MAKE = {}; GROUPS = {}
def piece(group):
    def d(f): MAKE[f.__name__] = f; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d
# ---------------------------------------------------------------- the envelope: a pear, 16 gores that belly out between gold ribs
PZ = np.array([5.3, 5.7, 6.4, 7.5, 9.0, 10.6, 12.0, 13.3, 14.4, 15.1, 15.35]); PR = np.array([1.05, 1.25, 1.95, 3.05, 4.15, 4.6, 4.45, 3.75, 2.55, 1.2, .02]); GORES = 16
_t = np.linspace(0, len(PZ) - 1, 400); _c = np.stack([PZ, PR], 1); _s = spline(_c, 400); SZ, SR = _s[:, 0], np.maximum(_s[:, 1], .02)
_len = np.concatenate([[0], np.cumsum(np.hypot(np.diff(SZ), np.diff(SR)))])
def at_len(l): return np.interp(l, _len, SZ), np.interp(l, _len, SR)
def len_at(z): i = np.argmin(np.abs(SZ - z)); return _len[i]
def skin(a, l, off=0.0):
    """angle + way along the profile -> a point on the cloth"""
    a = np.asarray(a, float); l = np.asarray(l, float); z, r = at_len(l); z2, r2 = at_len(l + .02); n = unit(np.stack([z2 - z, -(r2 - r)], -1) + 1e-9); belly = 1 + .028 * np.abs(np.sin(a * GORES / 2)) ** .8; R = r * belly + n[..., 0] * off; Z = z + n[..., 1] * off; return np.stack([np.cos(a) * R, np.sin(a) * R, Z], -1)
def sewn(k, a0, l0, pts, wid, m, off=.05, g=.7, puff=.02):
    """a flat shape sewn on the cloth: a line in metres (right, up) round (a0, l0) with a width, a little raised in the middle"""
    p = A(pts); d = unit(np.gradient(p, axis=0)); n = np.stack([d[:, 1], -d[:, 0]], 1) * np.broadcast_to(np.asarray(wid, float), (len(p),))[:, None] / 2; q = np.stack([p - n, p, p + n], 1); z, r = at_len(l0 + q[..., 1]); o = np.array([0, puff, 0]) + off; k.net(skin(a0 + q[..., 0] / np.maximum(r, .3), l0 + q[..., 1], o[None, :]), m, g=g, flip=True); k.net(skin(a0 + q[..., 0] / np.maximum(r, .3), l0 + q[..., 1], o[None, :]), m, g=g)
def lily(k, a, l, s, m='Gold'):
    """fleur-de-lis"""
    t = np.linspace(0, 1, 12); w = np.sin(pi * np.clip(t, .02, .985)) ** .8
    sewn(k, a, l, np.stack([0 * t, -.25 * s + 1.15 * s * t], 1), .34 * s * w, m)
    for q in (-1, 1): sewn(k, a, l, spline(A([(0, -.12), (.14 * q, .2), (.38 * q, .42), (.55 * q, .30), (.50 * q, .10)]) * s, 14), np.interp(np.linspace(0, 1, 14), [0, .5, 1], [.08, .20, .05]) * s, m); sewn(k, a, l, spline(A([(0, -.18), (.12 * q, -.32), (.26 * q, -.42)]) * s, 8), np.linspace(.12, .03, 8) * s, m)
    sewn(k, a, l, A([(-.27, -.12), (0, -.12), (.27, -.12)]) * s, .10 * s, m, .075)
def sun(k, a, l, r):
    """a gold sun with a face"""
    t = np.linspace(0, T, 40); sewn(k, a, l, np.stack([np.cos(t) * r * .32, np.sin(t) * r * .32], 1), r * .64, 'Gold', .05, .8, 0)
    for i in range(16): q = i * T / 16; e = np.linspace(0, 1, 8); L = r * (.72 if i % 2 else .5); bend = .10 * r * np.sin(e * pi * 2) * (i % 2 == 0); sewn(k, a, l, np.stack([np.cos(q) * (r * .66 + L * e) - np.sin(q) * bend, np.sin(q) * (r * .66 + L * e) + np.cos(q) * bend], 1), r * .24 * (1 - e) ** .8 + .004, 'Gold', .045, .6)
    for q in (-1, 1): sewn(k, a, l, spline(A([(q * .40, .16), (q * .25, .25), (q * .10, .17)]) * r, 8), .055 * r, 'Bronze', .085, .3); sewn(k, a, l, spline(A([(q * .34, .06), (q * .24, .11), (q * .14, .05)]) * r, 8), .07 * r, 'Bronze', .085, .1)
    sewn(k, a, l, A([(0, .12), (.02, -.02), (.05, -.12)]) * r, A([.05, .08, .12]) * r, 'Gold', .10, 1); sewn(k, a, l, spline(A([(-.22, -.22), (0, -.32), (.22, -.22)]) * r, 9), .07 * r, 'Bronze', .085, .2)
@piece('ship')
def balloon_envelope(k):
    k.limit = 52000; L = _len[-1]; nl = 74; na = GORES * 8; a = np.linspace(0, T, na, endpoint=False); lz = lambda z: len_at(z)
    bands = [(5.2, 6.35, 'Cream'), (6.35, 9.05, 'SkyBlue'), (9.05, 11.9, 'Cream'), (11.9, 15.3, 'SkyBlue')]
    for z0, z1, m in bands: l = np.linspace(lz(z0) if z0 > 5.3 else 0, lz(z1), 24); P = np.stack([skin(q, l) for q in a]); k.net(P, m, cu=True, g=.55 + .25 * nz(P * .6, 3)); k.net(P * (.985, .985, 1), m, cu=True, g=.2, flip=True)
    for i in range(GORES): l = np.linspace(.0, L - .35, 60); k.tube(skin(np.full(60, i * T / GORES), l, .03), .045, 'Gold', 6, .7)
    for z, r in ((6.35, .07), (9.05, .09), (11.9, .09), (5.35, .09)): t = np.linspace(0, T, 160); k.tube(skin(t, np.full(160, lz(z)), .04), r, 'Gold', 8, .8)
    for z in (9.2, 11.75): t = np.linspace(0, T, 160); k.tube(skin(t, np.full(160, lz(z)), .03), .035, 'Ruby', 6, .5)
    # suns and lilies on the broad band, lilies above and below
    for i in range(8):
        b = (i + .25) * T / 8 - pi / 2 - T / 32
        if i % 2 == 0: sun(k, b, lz(10.5), .95)
        else: lily(k, b, lz(10.35), 1.55)
    for i in range(GORES): b = (i + .5) * T / GORES; lily(k, b, lz(13.05), .72); lily(k, b, lz(7.75), .62)
    # swags with tassels under the band
    for i in range(GORES):
        b0, b1 = i * T / GORES, (i + 1) * T / GORES; t = np.linspace(0, 1, 13); s0 = lz(9.0)
        for q, m, w in ((0, 'Ruby', .30), (.24, 'Gold', .06)): d = .95 * np.sin(t * pi) ** .8 + q * .9; k.net(np.stack([skin(b0 + (b1 - b0) * t, s0 - d * (1 if e else .55) - (w if e else 0), .10 + .06 * e) for e in (0, .5, 1)], 1), m, g=.35 + .4 * (np.arange(39) % 3 / 2).reshape(13, 3).ravel(), flip=True)
        p = skin(b0, s0, .16); k.ball(p, .15, 'Gold', 10); k.tube([p, p - (0, 0, .5)], .025, 'Gold', 5); k.lathe([(.001, 0), (.10, .02), (.075, .32), (.05, .4), (.001, .44)], p - (0, 0, .92), 'Gold', 9)
    # crown
    with k.at((0, 0, 15.15)):
        k.lathe([(.95, 0), (1.0, .08), (.98, .28), (1.02, .36), (.9, .36), (.9, .05)], m='Gold', n=40, g=.7); [k.gem((cos(q) * 1.0, sin(q) * 1.0, .2), .1, ('Ruby', 'Sapphire', 'Emerald')[i % 3], 8) for i, q in enumerate(np.arange(12) * T / 12)]; k.lathe([(.88, .3), (.8, .75), (.45, 1.05), (.001, 1.1)], m='Ruby', n=30, g=.4)
        for i in range(8): q = i * T / 8; c = A((cos(q), sin(q), 0)); tap(k, [c * .97 + (0, 0, .34), c * 1.05 + (0, 0, .8), c * .6 + (0, 0, 1.25), c * .05 + (0, 0, 1.2)], 14, .06, .045, 'Gold', 7); [k.ball(c * (1.03 - .02 * j) + (0, 0, .45 + .14 * j), .05, 'Swan', 7) for j in range(3)]
        k.ball((0, 0, 1.38), .2, 'Sapphire', 14); k.ring((0, 0, 1.38), .2, .03, 'Gold', 22, 6); k.beam((0, 0, 1.55), (0, 0, 1.95), .06, m='Gold'); k.beam((-.13, 0, 1.8), (.13, 0, 1.8), .06, m='Gold')
    # load ring and net lines to the boat
    k.ring((0, 0, 5.0), 1.15, .07, 'Bark', 40, 8); [k.tube([skin(q, .1, .05), (cos(q) * 1.15, sin(q) * 1.15, 5.0)], .02, 'Linen', 5) for q in np.arange(16) * T / 16]
    for i in range(12): q = i * T / 12 + .13; y = -sin(q) * 2.75; x = cos(q) * WIDE(y / 3.4); k.tube(spline([(cos(q) * 1.15, -sin(q) * 1.15, 5.0), ((x + cos(q) * 1.15) / 2, (y - sin(q) * 1.15) / 2, 3.0), (x, y, GUN(y / 3.4))], 9), .022, 'Linen', 5)
# ---------------------------------------------------------------- the boat
def WIDE(t): return 1.45 * max(0, 1 - abs(t) ** 2.8) ** .62
def GUN(t): return .92 + .75 * abs(t) ** 3
def feather(k, at, d, up, L, w, m, g=None):
    """one carved feather from a point along d"""
    d = unit(A(d)); up = unit(A(up)); s = np.cross(d, up); t = np.linspace(0, 1, 9); wd = w * np.sin(pi * np.clip(t * .8 + .16, 0, .985)) ** .7; mid = A(at) + np.outer(t * L, d) + np.outer(.10 * L * np.sin(t * pi), up); P = np.stack([mid - np.outer(wd, s), mid + np.outer(np.full(9, .025), up), mid + np.outer(wd, s)], 1); k.net(P, m, g=g); k.net(P - up * .02, m, g=g, flip=True)
@piece('ship')
def balloon_boat(k):
    k.limit = 46000; ts = np.linspace(-1, 1, 41); H = 7
    def hull(t, j, inn=0.0): w = max(0, WIDE(t) - inn); f = j / H; g = GUN(t); bot = -.85 + .9 * abs(t) ** 3.2; ang = f * pi / 2; return A((w * sin(ang) ** .75, t * 3.4, bot + (g - bot) * (1 - cos(ang)) ** .9))
    for s in (-1, 1):
        for j in range(H):   # planks that overlap
            P = np.stack([np.stack([hull(t, j) * (s, 1, 1) + (s * .035, 0, 0), hull(t, j + .5) * (s, 1, 1) + (s * .02, 0, 0), hull(t, j + 1) * (s, 1, 1)]) for t in ts]); k.net(P, 'Wood' if j != H - 1 else 'SkyBlue', g=.25 + .1 * j + .15 * nz(P * (3, 1, 3), j), flip=s > 0)
        P = np.stack([np.stack([hull(t, j, .06) * (s, 1, 1) for j in np.linspace(3.6, H, 5)]) for t in ts]); k.net(P, 'Wood', g=.3, flip=s < 0)
        k.tube(np.stack([hull(t, H) * (s, 1, 1) + (0, 0, .03) for t in ts]), .075, 'Gold', 9, .8); k.tube(np.stack([hull(t, H - 1) * (s, 1, 1) + (s * .03, 0, 0) for t in ts]), .035, 'Gold', 7, .7)
        [k.ball(hull(t, H - .5) * (s, 1, 1) + (s * .03, 0, 0), (.05, .09, .09), 'Gold', 8) for t in np.linspace(-.75, .75, 13)]
        # folded carved wings along the sides
        for row, (n, L, z) in enumerate(((9, 1.5, .55), (8, 1.15, .72), (6, .8, .88))):
            for i in range(n): t = -.72 + i * .105 + .04 * row; p = hull(t, 5.4 + .5 * row) * (s, 1, 1) + (s * (.07 + .035 * row), 0, 0); feather(k, p, (s * .18, 1, .16 - .035 * i + .1 * row), (s, 0, .2), L * (1 - .03 * i), .16 - .02 * row, 'Swan' if row != 1 else 'Gold', .5 + .05 * i)
    # deck, benches
    for i in range(17):
        y = -2.8 + i * .35; w = max(.1, WIDE(y / 3.4) - .1); k.plank((-w, y, -.03), (w, y, -.03), .33, .06, 'Wood', g=k.r.uniform(.3, .9), fine=.3)
    for y in (-2.2, 2.2): w = WIDE(y / 3.4) - .08; k.box((0, y, .42), (2 * w, .42, .06), 'Bark', g=.7); k.box((0, y, .48), (2 * w - .1, .38, .09), 'Ruby', g=.6)
    # swan neck and head in front, tail behind
    tap(k, [(0, -3.15, .95), (0, -3.65, 1.6), (0, -3.55, 2.5), (0, -3.35, 3.05), (0, -3.6, 3.55), (0, -4.0, 3.55), (0, -4.2, 3.35)], 40, .36, .15, 'Swan', 14); k.ball((0, -4.08, 3.5), (.17, .27, .18), 'Swan', 14, .8); k.lathe([(.1, 0), (.09, .15), (.05, .32), (.001, .4)], (0, -4.28, 3.42), 'Gold', 12, rot=(108, 0, 0)); [k.ball((q * .14, -4.17, 3.56), .035, 'Void', 8) for q in (-1, 1)]; k.ring((0, -3.44, 2.8), .235, .05, 'Gold', 20, 8); k.lathe([(.15, 0), (.17, .05), (.14, .06)], (0, -3.95, 3.66), 'Gold', 14); [k.tube([(cos(q) * .15, -3.95 + sin(q) * .15, 3.7), (cos(q) * .18, -3.95 + sin(q) * .18, 3.88)], .02, 'Gold', 5) for q in np.arange(6) * T / 6]
    [feather(k, (q * .26, -3.35 + .1 * i, 1.3 + .26 * i), (q * .5, .5, .8), (q, -.4, 0), .55, .13, 'Swan', .7) for q in (-1, 1) for i in range(4)]; lantern(k, (0, -3.62, 2.05), 1.2)
    [feather(k, (.0, 3.1, 1.5), (q * .28, .55, 1), (0, 1, -.3), 1.7 - .12 * abs(q), .2, 'Swan' if i % 2 == 0 else 'Gold', .7) for i, q in enumerate(np.linspace(-3, 3, 9))]
    # stern lantern, wheel, brazier with fire
    k.tube(spline([(0, 3.1, 1.6), (0, 3.7, 2.3), (0, 3.75, 2.75)], 8), .04, 'Gold', 7); lantern(k, (0, 3.75, 2.25), 1.4); k.beam((0, 1.6, 0), (0, 1.6, .95), .12, m='Bark'); k.ring((0, 1.5, 1.1), .36, .035, 'Bark', 26, 7, turn=eul((90, 0, 0))); [k.tube([(cos(q) * -.46, 1.5, 1.1 + sin(q) * -.46), (cos(q) * .46, 1.5, 1.1 + sin(q) * .46)], .02, 'Gold', 5) for q in np.arange(4) * pi / 4]
    for q in np.arange(4) * T / 4 + pi / 4: k.tube([(cos(q) * 1.02, sin(q) * 1.02, .0 + .5), (cos(q) * .5, sin(q) * .5, 2.45)], .03, 'Gold', 7)
    k.lathe([(.05, 2.3), (.3, 2.36), (.46, 2.55), (.5, 2.72), (.42, 2.72), (.3, 2.5), (.001, 2.46)], m='Bronze', n=24); k.ring((0, 0, 2.72), .49, .035, 'Gold', 26, 7); [k.ball((cos(q) * .25, sin(q) * .25, 2.68), .12, 'Ember', 7) for q in np.arange(6)]; F.fire(k, (0, 0, 2.7), .3, 1.1, 10)
    # sandbags, anchor, shields
    for s in (-1, 1): [D.sack(k, (s * (WIDE(y / 3.4) + .12), y, .1), .12, .3) for y in (1.3, 1.75, 2.15)]
    k.tube([(1.62, -1.75, .75), (1.62, -1.75, -.2)], .035, 'Iron', 7); k.tube(spline([(1.62, -2.1, .05), (1.62, -1.98, -.2), (1.62, -1.75, -.28), (1.62, -1.52, -.2), (1.62, -1.4, .05)], 12), .035, 'Iron', 7); k.ring((1.62, -1.75, .83), .08, .02, 'Iron', 14, 6, turn=eul((0, 90, 0)))
@piece('ship')
def balloon_wing(k):
    """a fan wing: root at the middle, goes out along +X; beats round Y"""
    ang = np.linspace(-34, 40, 8); L = [2.4, 2.9, 3.3, 3.5, 3.5, 3.3, 2.9, 2.4]; tip = lambda a, l, f=1.0: A((cos(rad(a)) * l * f, sin(rad(a)) * l * f, .35 * f * (1 - f) * 4))
    k.ball((0, 0, 0), .16, 'Gold', 12); [k.tube([tip(a, l, f) for f in np.linspace(0, 1, 8)], .032, 'Gold', 6) or k.ball(tip(a, l), .07, 'Gold', 8) for a, l in zip(ang, L)]
    for i in range(7):
        t = np.linspace(.12, .96, 12); P = np.stack([np.stack([tip(ang[i] + (ang[i + 1] - ang[i]) * u, (L[i] + (L[i + 1] - L[i]) * u) * (1 - .10 * sin(u * pi)), f) - A((0, 0, .10 * sin(u * pi))) for f in t]) for u in np.linspace(0, 1, 5)]); D.cloth(k, P, 'SkyBlue' if i % 2 else 'Cream')
# ---------------------------------------------------------------- the way to it
@piece('dock')
def balloon_bridge(k):
    """4 m of bridge along Y, 3 m wide, walk on z = 0"""
    [k.plank((-1.55 + k.r.uniform(-.05, .05), -1.84 + i * .334, -.05), (1.55 + k.r.uniform(-.05, .05), -1.84 + i * .334, -.05), .31, .09, 'Wood', g=k.r.uniform(.15, .95), fine=.14) for i in range(12)]; [k.beam((s * 1.2, -2, -.24), (s * 1.2, 2, -.24), .26, .3, 'Bark') for s in (-1, 0, 1)]
    for s in (-1, 1):
        k.beam((s * 1.55, 0, -.35), (s * 1.55, 0, 1.2), .17, m='Bark'); k.lathe([(.13, 0), (.10, .06), (.04, .12), (.09, .22), (.001, .32)], (s * 1.55, 0, 1.2), 'Gold', 10); k.beam((s * 1.55, -2, 1.0), (s * 1.55, 2, 1.0), .11, .09, 'Wood'); [k.beam((s * 1.55, -2 if q else 0, .15 if q else .95), (s * 1.55, 0 if q else 2, .95 if q else .15), .07, m='Bark') for q in (0, 1)]; k.beam((s * 1.55, -2, .14), (s * 1.55, 2, .14), .08, m='Wood'); k.tube(spline([(s * 1.62, -2, 1.12), (s * 1.66, -1, .86), (s * 1.62, 0, 1.12), (s * 1.66, 1, .86), (s * 1.62, 2, 1.12)], 30), .03, 'Linen', 6)
@piece('dock')
def balloon_trestle(k):
    """4 m of tower under the bridge, z -4 .. 0; stacks"""
    for x in (-1.25, 1.25):
        for y in (-.9, .9): k.beam((x, y, -4), (x, y, 0), .26, m='Bark'); 
    for z in (-3.9, -.15): [k.beam((-1.5, y, z), (1.5, y, z), .2, m='Bark') for y in (-.9, .9)]; [k.beam((x, -1.1, z), (x, 1.1, z), .18, m='Bark') for x in (-1.25, 1.25)]
    for y in (-1.02, 1.02): [k.beam((-1.25 * s, y, -3.8), (1.25 * s, y, -.25), .13, m='Wood') for s in (-1, 1)]; k.lathe([(.12, 0), (.12, .06), (.001, .08)], (0, y, -2.02), 'Iron', 12, rot=(90 if y < 0 else -90, 0, 0))
    for x in (-1.36, 1.36): [k.beam((x, -.9 * s, -3.8), (x, .9 * s, -.25), .11, m='Wood') for s in (-1, 1)]
@piece('dock')
def balloon_stairs(k):
    """from y = -9 at z = -5.2 up to y = 0 at z = 0, 3 m wide"""
    n = 26; [k.plank((-1.45, -9 + (i + .5) * 9 / n, -5.2 + (i + 1) * 5.2 / n - .05), (1.45, -9 + (i + .5) * 9 / n, -5.2 + (i + 1) * 5.2 / n - .05), .37, .09, 'Wood', g=k.r.uniform(.2, .95), fine=.15) for i in range(n)]
    for s in (-1, 1): k.beam((s * 1.5, -9.1, -5.35), (s * 1.5, 0, -.12), .16, .42, 'Bark'); k.beam((s * 1.55, -9, -4.15), (s * 1.55, 0, 1.03), .11, .09, 'Wood'); [k.beam((s * 1.55, y, -5.2 + (y + 9) * 5.2 / 9 - .2), (s * 1.55, y, -5.2 + (y + 9) * 5.2 / 9 + 1.2), .15, m='Bark') for y in (-9, -6.75, -4.5, -2.25, 0)]; [k.beam((s * 1.2, y, -5.2), (s * 1.2, y, -5.2 + (y + 9) * 5.2 / 9 - .2), .22, m='Bark') for y in (-4.5, -2.2, -.2)]; k.beam((s * 1.2, -4.5, -5.0), (s * 1.2, -.2, -.6), .13, m='Wood'); lantern(k, (s * 1.55, -9, -3.95), 1.3)
    k.block((0, -9.3, -5.16), (3.8, .7, .16), 'Trim')
@piece('dock')
def balloon_landing(k):
    """round deck, 13 m across, walk on z = 0, a wind rose in the middle"""
    R = 6.5; k.limit = 50000; oct_ = [(cos(q) * R, sin(q) * R) for q in np.arange(16) * T / 16 + T / 32]
    for i in range(39):
        x = -6.33 + i * .333; h = math.sqrt(max(0, 6.42 ** 2 - x * x)); q = k.r.uniform(-1.5, 1.5) if h > 3 else 0; [k.plank((x, a, -.05), (x, b, -.05), .315, .09, 'Wood', up=(0, 0, 1), g=k.r.uniform(.15, .95), fine=.25) for a, b in ((-h, q - .01), (q + .01, h))]
    for (x0, y0), (x1, y1) in zip(oct_, oct_[1:] + oct_[:1]): k.beam((x0, y0, -.16), (x1, y1, -.16), .3, .36, 'Bark'); k.beam((x0, y0, .01), (x1, y1, .01), .2, .05, 'Gold')
    [k.beam((-5.6, y, -.32), (5.6, y, -.32), .3, m='Bark') for y in (-3, 0, 3)]; [k.beam((x, -5.6, -.55), (x, 5.6, -.55), .3, m='Bark') for x in (-3, 0, 3)]
    for i in range(16):
        q = i * T / 16; L = 2.6 if i % 4 == 0 else 1.9 if i % 2 == 0 else 1.25; w = .34 if i % 4 == 0 else .24; d = A((cos(q), sin(q), 0)); s = A((-sin(q), cos(q), 0)); b = d * .55
        for e, m in ((-1, 'Gold'), (1, 'SkyBlue' if i % 2 == 0 else 'Bronze')): k.add(A([d * .1 + (0, 0, .012), b + s * w * e + (0, 0, .012), d * L + (0, 0, .012)]), [(0, 1, 2) if e < 0 else (0, 2, 1)], m, .7, 0, False)
    [k.ring((0, 0, .01), r, .05, 'Gold', 60, 6, flat=.3) for r in (.55, 2.75)]
@piece('dock')
def balloon_rail(k):
    """3 m of rail along X with a small blue flag"""
    [k.beam((x, 0, -.3), (x, 0, 1.2), .16, m='Bark') for x in (-1.25, 1.25)]; [k.lathe([(.12, 0), (.09, .06), (.04, .12), (.08, .22), (.001, .32)], (x, 0, 1.2), 'Gold', 10) for x in (-1.25, 1.25)]; [k.beam((-1.3, 0, z), (1.3, 0, z), .1, .08, 'Wood') for z in (.5, 1.02)]; [k.beam((x, 0, .1), (x, 0, 1.0), .06, m='Bark') for x in np.linspace(-.9, .9, 6)]
    for i in range(5): x = -.95 + i * .475; k.add(A([(x - .17, -.06, .98), (x + .17, -.06, .98), (x, -.08, .55)]), [(0, 1, 2), (0, 2, 1)], 'SkyBlue' if i % 2 else 'Cream', .6, 0, False)
@piece('dock')
def balloon_gate(k):
    """royal arch over the start of the bridge: 3 m free, crown, sun, long banners"""
    for s in (-1, 1): k.block((s * 2.1, 0, .35), (.9, .9, .7), 'Marble'); k.beam((s * 2.1, 0, .6), (s * 2.1, 0, 4.6), .34, m='Bark'); [k.ring((s * 2.1, 0, z), .22, .05, 'Gold', 18, 7) for z in (.9, 2.6, 4.3)]; k.lathe([(.26, 0), (.3, .06), (.12, .16), (.2, .4), (.001, .75)], (s * 2.1, 0, 4.6), 'Gold', 14); lantern(k, (s * 1.62, -.25, 2.7), 1.3); k.tube([(s * 2.1, -.25, 3.35), (s * 1.62, -.25, 3.4), (s * 1.62, -.25, 3.28)], .025, 'Gold', 6); u = np.linspace(-.34, .34, 9); v = np.linspace(0, 2.6, 15); [D.cloth(k, np.stack([np.stack([s * 2.62 + x + 0 * v, -.1 + .05 * np.sin(v * 3 + x * 9), 4.2 - v * (1 if e == 0 else 1) - (0 if e == 0 else 0) - .22 * (v / 2.6) * (1 - abs(x) / .34)], 1) for x in u]), 'SkyBlue') for e in (0,)]; k.beam((s * 2.2, -.1, 4.22), (s * 3.05, -.1, 4.22), .07, m='Gold')
    p = spline([(-2.1, 0, 4.2), (-1.2, 0, 4.9), (0, 0, 5.2), (1.2, 0, 4.9), (2.1, 0, 4.2)], 15); [k.beam(a, b, .28, m='Bark') for a, b in zip(p, p[1:])]; k.tube(p + (0, -.18, .02), .045, 'Gold', 7)
    with k.at((0, -.2, 4.72)): k.lathe([(.001, .1), (.4, .06), (.46, 0)], m='Gold', n=30, rot=(90, 0, 0)); [k.add(A([(cos(q - .11) * .46, 0, sin(q - .11) * .46), (cos(q + .11) * .46, 0, sin(q + .11) * .46), (cos(q) * (.85 - .12 * (i % 2)), -.02, sin(q) * (.85 - .12 * (i % 2)))]), [(0, 1, 2), (0, 2, 1)], 'Gold', .7, 0, False) for i, q in enumerate(np.arange(16) * T / 16)]; [k.ball((q * .14, -.1, .08), (.045, .02, .03), 'Void', 8) for q in (-1, 1)]; k.tube(spline([(-.16, -.1, -.12), (0, -.11, -.2), (.16, -.1, -.12)], 8), .02, 'Bronze', 5)
@piece('dock')
def balloon_booth(k):
    """the desk of the flight master: a map table under a small striped tent roof, telescope, chest of parcels"""
    [k.beam((x, y, 0), (x, y, 2.3), .13, m='Bark') for x in (-1.4, 1.4) for y in (-.9, .9)]
    for i in range(12):
        q0, q1 = i * T / 12, (i + 1) * T / 12; f = lambda q: A((np.clip(cos(q) * 1.5, -1, 1) * 1.75, np.clip(sin(q) * 1.5, -1, 1) * 1.25, 2.45)); t = np.linspace(0, 1, 8); P = np.stack([np.stack([(f(q0) * (1 - u) + f(q1) * u) * (1 - e) + A((0, 0, 3.55)) * e - A((0, 0, .3 * sin(e * pi))) for e in t]) for u in np.linspace(0, 1, 5)]); D.cloth(k, P, 'SkyBlue' if i % 2 else 'Cream'); k.add(A([f(q0), f(q1), (f(q0) + f(q1)) / 2 - (0, 0, .32)]), [(0, 1, 2), (0, 2, 1)], 'Gold', .6, 0, False)
    k.lathe([(.07, 0), (.12, .08), (.04, .2), (.001, .45)], (0, 0, 3.5), 'Gold', 12); k.box((0, -.55, .82), (2.4, .9, .08), 'Bark', g=.7); [k.beam((x, y, 0), (x, y, .8), .1, m='Bark') for x in (-1.1, 1.1) for y in (-.9, -.2)]; k.box((0, -.55, .87), (1.7, .7, .012), 'Paper', g=.8); tap(k, [(-.6, -.75, .885), (-.2, -.45, .885), (.2, -.65, .885), (.6, -.4, .885)], 20, .012, .012, 'Ruby', 4); [k.gem((x, y, .93), .045, m, 6) for x, y, m in ((-.6, -.75, 'Ruby'), (-.05, -.5, 'Sapphire'), (.6, -.4, 'Emerald'))]; k.tube([(1.0, -.7, .86), (1.0, -.7, .9)], .09, 'Gold', 12)
    k.tube([(.95, .5, 1.25), (1.35, .3, 1.55)], .05, 'Gold', 9); k.tube([(.75, .6, 1.1), (.95, .5, 1.25)], .07, 'Bronze', 9); [k.tube([(1.0, .48, 1.27), (1.0 + cos(q) * .35, .48 + sin(q) * .35, 0)], .025, 'Bark', 5) for q in (0, 2.1, 4.2)]; [D.crate(k, (x, .55, z), .6, .45, .36, y) for x, z, y in ((-.95, 0, 5), (-.9, .37, -9), (-.25, 0, -4))]; D.sack(k, (-.2, .5, .37)); lantern(k, (-1.4, -1.05, 1.7), 1.2)
@piece('dock')
def balloon_mast(k):
    """a landing place: stone ring with a gold sun, a mast with lantern, wind sock and mooring rope"""
    n = 26
    for i in range(n): q = i * T / n; k.block((cos(q) * 3.3, sin(q) * 3.3, .08), (.76, .5, .2), 'Trim', (0, 0, math.degrees(q) + 90), cell=.3)
    k.lathe([(3.1, .09), (.001, .10)], m='Slab', n=48, g=.4); [k.add(A([(cos(q - .12) * .8, sin(q - .12) * .8, .115), (cos(q + .12) * .8, sin(q + .12) * .8, .115), (cos(q) * (2.5 - .6 * (i % 2)), sin(q) * (2.5 - .6 * (i % 2)), .115)]), [(0, 1, 2)], 'Gold', .7, 0, False) for i, q in enumerate(np.arange(16) * T / 16)]; k.lathe([(.7, .115), (.001, .13)], m='Gold', n=30, g=.6)
    with k.at((3.9, 1.2, 0)): k.block((0, 0, .3), (.9, .9, .6), 'Stone'); k.beam((0, 0, .5), (0, 0, 6.2), .26, m='Bark'); [k.ring((0, 0, z), .19, .04, 'Gold', 16, 7) for z in (.8, 3, 5.9)]; k.lathe([(.18, 0), (.22, .05), (.06, .2), (.001, .7)], (0, 0, 6.2), 'Gold', 12); k.beam((0, 0, 4.6), (-1.2, 0, 4.9), .12, m='Bark'); lantern(k, (-1.15, 0, 4.2), 1.6); a = np.linspace(0, T, 13); D.cloth(k, np.stack([np.stack([A((.2 + 1.7 * e, .04 * sin(e * 6), 5.75 - .5 * e * e)) + A((0, cos(q), sin(q))) * (.26 - .16 * e) for e in np.linspace(0, 1, 10)]) for q in a]), 'SkyBlue'); t = np.linspace(0, 4 * T, 60); k.tube(np.stack([np.cos(t) * .22, np.sin(t) * .22, 1.1 + t * .012], 1), .03, 'Linen', 5)
if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(F.GAME, 'Assets', 'Game', 'Models', 'Balloon'), os.path.join(F.GAME, 'Temp', 'balloon'), dict(ship=(26, 2), dock=(44, 2)))
