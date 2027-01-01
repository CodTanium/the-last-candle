"""Vharoth, Lord of Cinderhold, second making: a long black wedge of a head with a crown of horns, fire between the scales of his throat (Blender 5.3, no window).
The method (distance field, one scale at a time, bake to 4096) is the one of dragon.py, whose tools are used here; the shape, the colours and the light are new. Own work, own design.
  blender -b -P tools/blender/vharoth.py -- [--draft] [--shots front,game,side,eye,open,closed,top,mouth] [--final]
Out: src/game/Assets/Game/Models/Dragon/dragon_head.fbx + _Color/_Normal/_Mask/_Glow/_Eye.png. Same bones, same signs and same space as before (see dragon.py).
What was learned from people who sculpt dragons (links in docs/DRAGON.md): big shapes first (skull, brow, jaw), then few very big and many very small scales, never one size;
small round scales at eyes and lips, long plates on ridges, broad plates under the throat; skin folds where it bends; dark skin that shines, so the edges draw him."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import dragon as D
from dragon import np, bpy, A, F32, unit, sm, lerp, mixc, fbm, noise3, V, C, TAU
c_ = D.curve
D.SKIN_UV = 1.0; D.LOW_MIN = .15; D.TONGUE = .60; D.TOOTH_OUT = .03; D.ROOTED = True; D.BASE_TRIS = 90000
D.COAL, D.BRONZE, D.EMBER, D.RIM, D.BELLY = A(.030, .036, .050), A(.052, .050, .058), A(.115, .022, .014), A(.20, .22, .26), A(.150, .040, .022)
D.HORN0, D.HORN1, D.GUM, D.TOOTH = A(.022, .020, .022), A(.30, .265, .22), A(.17, .028, .026), A(.62, .54, .40)
D.SCARS = [([(-1.35, 3.2, 2.7), (-.95, 4.0, 3.2), (-.3, 4.9, 3.5), (.35, 5.7, 3.8)], .075), ([(1.2, 5.6, 4.3), (1.9, 6.1, 4.2), (2.2, 6.6, 3.3), (2.3, 7.3, 2.8)], .06)]
D.LIP = c_([(-1, 1.50), (0, 1.42), (.6, 1.36), (1.5, 1.72), (2.5, 1.98), (3.7, 1.74), (5.0, 1.80), (6.3, 2.05), (7.4, 2.45), (8.6, 3.05), (9.4, 3.3), (11, 3.3), (24, 3.3)], .3)
#               y    half width, top, bottom, taper to the top
D.SKULL = c_([(-2, .02, 2.3, 2.2, 0), (0, .10, 2.4, 2.0, 0), (.12, .60, 2.65, 1.40, .2), (.5, .88, 2.92, 1.15, .3), (1.2, 1.04, 3.00, 1.1, .32), (2.3, 1.06, 2.98, 1.2, .34), (3.6, 1.16, 3.15, 1.2, .36), (5.0, 1.42, 3.58, 1.2, .36), (6.4, 1.86, 4.25, 1.3, .32), (7.8, 2.32, 4.95, 1.5, .28), (9.2, 2.58, 5.35, 1.7, .26), (10.8, 2.40, 5.25, 1.6, .24), (12.5, 1.95, 4.65, 1.25, .2), (15, 1.80, 4.55, 1.0, .15), (18, 1.95, 4.75, .85, .1), (23, 2.3, 5.2, .5, .1)], .16)
D.JAW = c_([(-2, .02, 1.2, 1.1, 0), (.25, .10, 1.3, 1.0, 0), (.4, .48, 1.8, .62, 0), (.9, .74, 2.05, .38, 0), (1.8, .86, 2.2, .45, 0), (3.4, .96, 2.2, .58, 0), (5.2, 1.25, 2.3, .58, 0), (7.0, 1.75, 2.7, .50, 0), (8.8, 2.30, 3.2, .45, 0), (10.6, 2.20, 3.4, .70, 0), (13, 1.65, 3.3, 1.0, 0), (23, 2.1, 3.6, .5, 0)], .16)
D.EYE.update(look=unit(A(.80, -.56, .24)), r=.47)
SKULL, JAW, lip, CORNER, EYE, NOSE = D.SKULL, D.JAW, D.lip, D.CORNER, D.EYE, D.NOSE

def sculpt(h):
    f = D.FLD = D.Field(h); f.loft(SKULL, 2.15)
    # the blade over the eye runs from the nose to the horns; below it a hollow, then the cheekbone: these three lines make the face
    f.rope([(.50, 1.7, 2.92), (.64, 3.2, 3.02), (.92, 4.6, 3.48), (1.34, 5.7, 4.12), (1.80, 6.7, 4.72), (2.08, 7.8, 5.12), (2.02, 9.2, 5.38), (1.70, 10.8, 5.2)], [.09, .13, .20, .30, .37, .42, .42, .30], .34)
    f.rope([(1.10, 3.2, 2.25), (1.50, 4.9, 2.42), (2.02, 6.4, 2.72), (2.55, 7.9, 3.15), (2.95, 9.3, 3.60), (2.75, 10.8, 3.95), (2.2, 12.2, 4.0)], [.08, .20, .32, .42, .50, .46, .25], .28)
    f.rope([(0, 1.0, 2.95), (0, 3.4, 2.98), (0, 5.6, 3.55), (0, 8.2, 4.62), (0, 10.4, 4.95), (0, 13, 4.7)], [.10, .13, .17, .24, .32, .30], .28)
    f.ball((1.62, 4.7, 3.02), (.42, 1.30, .32), .35, 'cut'); f.ball((2.55, 8.9, 4.42), (.50, 1.15, .40), .40, 'cut'); f.ball((.72, 6.7, 4.95), (.34, 1.5, .34), .45, 'cut')
    # nose: narrow, high nostrils, a beak that hooks over the lower lip
    f.ball((.50, .95, 2.66), (.40, .85, .36), .32); f.ball((0, .22, 1.80), (.42, .34, .62), .25); f.rope([(0, -.02, 1.35), (0, -.04, 1.9), (0, .18, 2.55), (0, .8, 3.0)], [.13, .16, .16, .15], .25); f.ball((.60, -.02, 1.95), (.30, .32, .34), .28, 'cut')
    f.loft(JAW, 2.4, .10, .3); f.ball((0, .85, .85), (.68, .60, .50), .3); f.rope([(0, .80, .55), (0, .75, .36), (0, 1.0, .20)], [.22, .13, .04], .22)          # chin with a small spur
    f.ball((2.25, 10.6, 2.3), (.95, 1.9, 1.45), .6)                                             # jaw muscle
    f.rope([(.80, 1.8, .72), (1.02, 4.2, .82), (1.62, 6.6, .80), (2.35, 8.8, .95), (2.80, 10.4, 1.55)], [.13, .18, .25, .36, .42], .28)
    # neck: two long sinews on every side, folds between them, a soft throat
    f.rope([(2.3, 10.8, 4.2), (1.95, 13.0, 3.9), (1.85, 16.0, 3.4), (2.0, 20.0, 3.2)], [.45, .42, .40, .45], .55); f.rope([(2.0, 11.0, 1.6), (1.45, 13.5, 1.5), (1.35, 17, 1.4), (1.5, 20, 1.3)], [.45, .36, .34, .4], .5)
    for i, y in enumerate((12.4, 13.1, 13.9, 14.8, 15.8, 16.9, 18.1, 19.3)): f.rope([(0, y - .1, .95), (1.2, y, 1.25), (1.95, y + .35, 2.6), (1.9, y + .75, 3.9)], [.16, .19, .15, .05], .30)
    # ---- eye
    L, r = EYE['look'], EYE['r']; k = r / .8; hit = f.ray(A(1.55, 7.02, 3.86) + L * 4, -L); c = hit - L * r * .62; EYE['c'] = c; Up = unit(A(0, 0, 1) - L * L[2]); Up = unit(Up - .42 * np.cross(Up, L)); EYE['up'] = Up; EYE['ax'] = np.cross(Up, L); ax, up = EYE['ax'], EYE['up']
    f.ball(c, (r * 1.34,) * 3, .40); f.ring(c + L * r * .50, L, r * 1.14, .09, .16)
    f.rope([c + L * r * .82 + ax * r * s * 1.9 + up * r * (1.02 + q) for s, q in ((-1.25, -.42), (-.6, .0), (0, .16), (.6, .26), (1.25, .30))], [.12, .20, .235, .24, .18], .14)       # hard edge that hangs over the eye
    for q, w in ((1.34, .055), (1.66, .06), (2.02, .055)): f.rope([c + L * r * (.62 - .30 * (q - 1)) + ax * r * s * q + up * r * q * (-math.sqrt(max(0, 1 - s * s * .92))) for s in (-.92, -.6, -.2, .2, .6, .92)], [.02, w, w, w, w, .02], .09)
    f.ball(c, (r * 1.10,) * 3, .03, 'cut'); f.ball(c + L * r * .85, (r * .92,) * 3, .06, 'cut')
    # ---- nostril: a slanted slit with a rim
    d = unit(A(.80, -.42, .42)); hit = f.ray(A(.52, .82, 2.62) + d * 3, -d); NOSE.update(c=hit, d=d); s_ = unit(np.cross(d, A(0, 0, 1))); u_ = np.cross(s_, d); NOSE['s'] = s_; q = .50
    f.rope([hit + (s_ * a + u_ * b) * q - d * .05 for a, b in ((-.50, -.16), (-.32, .18), (.05, .30), (.46, .26), (.66, .02), (.30, -.22), (-.1, -.28), (-.50, -.16))], .055, .18)
    f.rope([hit + s_ * .22 + u_ * .05 + d * .2, hit + s_ * .10 - d * .16, hit - s_ * .08 - d * .50 + A(-.06, .2, 0)], [.12, .12, .12], .05, 'cut'); f.rope([hit - s_ * .20 - u_ * .02 + d * .1, hit + s_ * .06 - d * .16], [.07, .11], .06, 'cut')
    f.pre = f.g.copy()
    f.put((0, -1, .8), (6, CORNER + .5, 4.4), lambda x, y, z: np.maximum(np.abs(z - lip(y).astype(F32)) - .05 * (1 - .5 * sm(6, CORNER, y)), y - CORNER), .06, 'cut')
    def hollow(x, y, z):
        w = np.maximum(np.minimum(SKULL(y)[0], JAW(y)[0] + .12) - .36 - .5 * sm(7.0, 10.0, y), .05).astype(F32); l = lip(y).astype(F32); t = z - l; hh = np.where(t > 0, .55 - .2 * sm(3, 1, y), .55).astype(F32); return np.maximum((np.sqrt((x / w) ** 2 + (t / hh) ** 2) - 1) * .4, np.maximum(.8 - y, y - 10.2))
    f.put((0, .4, .5), (3.4, 10.6, 4.6), hollow, .18, 'cut'); f.ball((0, 10.2, 3.05), (1.0, 1.2, .72), .35, 'cut')
    X, Y, Z = np.meshgrid(*[a[::3] for a in f.ax], indexing='ij'); n = fbm(np.stack([X, Y, Z], -1), 1.0, 3).astype(F32) * .055; n = np.repeat(np.repeat(np.repeat(n, 3, 0), 3, 1), 3, 2)[:f.n[0], :f.n[1], :f.n[2]]
    for a in range(3): n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3; n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3
    f.g += n; f.pre += n; del n, X, Y, Z
    f.put((1.2, 8.0, 1), (6, 11.6, 5), lambda x, y, z: .05 * np.sin((np.sqrt((y - CORNER) ** 2 + (z - 3.05) ** 2) * 11)) * np.exp(-(((y - CORNER - .6) / .8) ** 2 + ((z - 3.0) / .9) ** 2)), 1, 'move')
    EYE['skin'] = c + L * r; D.say('sculpted', f.g.shape); return f

# ------------------------------------------------------------------ colours: black with a blue shine, ash on the snout, dried blood below, fire in the throat
def tone(p, n):
    q = fbm(p, .35, 3, 9); up = n[:, 2] + .35 * q; c = mixc(np.broadcast_to(D.BRONZE, p.shape), D.COAL, sm(-.3, .6, up)); c = mixc(c, A(.030, .052, .072), .7 * sm(.05, .45, fbm(p, .5, 3, 21)) * sm(-.1, .5, up))
    c = mixc(c, A(.105, .100, .098), .55 * sm(3.2, .3, p[:, 1] + 1.6 * q)); low = sm(.15, -.65, n[:, 2] + .3 * q); c = mixc(c, D.EMBER, .75 * low); return mixc(c, D.BELLY, .6 * low * sm(9, 12, p[:, 1]))
def fire(p, n):
    """how much light comes out between the scales: the throat, up to the corner of the mouth"""
    q = 1 - np.abs(noise3(p, .75, 7)) * 2.4 + .25 * noise3(p, 3.0, 3); vein = sm(.35, .95, q); z = sm(9.4, 12.4, p[:, 1]) * sm(.15, -.75, n[:, 2] + .35 * noise3(p, .5, 5)); return np.clip(z * (.35 + .75 * vein), 0, 1)
def scale_size(p, n):
    y, z = p[:, 1], p[:, 2]; s = np.full(len(p), .088); top = sm(.35, .8, n[:, 2]); s = lerp(s, .105, top * sm(1.5, 4, y)); s = lerp(s, .14, sm(8.5, 10.5, y)); s = lerp(s, .24, sm(10.8, 14.0, y)); s = s * (1 + .45 * noise3(p, .9, 31)) 
    e = D.eye_d(p); s = np.minimum(s, .050 + .032 * np.maximum(0, e - 1.25)); nd = D.nose_d(p); s = np.minimum(s, .055 + .10 * np.maximum(0, nd - .35)); return np.maximum(np.minimum(s, .070 + .07 * np.abs(z - lip(y)) + np.where(y > CORNER, 9, 0)), .048)
def flow(p, n):
    d = np.tile(A(0, 1, 0), (len(p), 1)); sx = np.where(p[:, 0] < 0, -1, 1)[:, None]; d = d + (p - A(0, 5, 3)) * A(.10, 0, .10)
    for c, k, r in ((EYE['c'], 1.6, 1.0), (NOSE['c'], .9, .5)): m = c * np.concatenate([sx, np.ones_like(sx), np.ones_like(sx)], 1); q = p - m; L = np.linalg.norm(q, axis=1, keepdims=True); d = d + q / L * k * np.exp(-(L / r) ** 2)
    d = d - n * (d * n).sum(1, keepdims=True); return unit(d)
def rows(f):
    R = []
    def row(line, y0, y1, size, side=(1, -1), **k):
        y = y0; pts = []; ss = []
        while y < y1: s = size(y) if callable(size) else size; pts.append(line(y)); ss.append(s); y += s * k.get('gap', 1.62) * k.get('asp', 1.0)
        for sd in side: R.append((f.snap(np.array(pts, float), 6) * A(sd, 1, 1), np.array(ss), k.get('thick', .26), k.get('keel', 0.), k.get('point', .1), k.get('asp', 1.0)))
    top = lambda y: float(SKULL(y)[1]) + .3
    row(lambda y: (0, y, top(y)), .7, 19.6, lambda y: .13 + .017 * y, (1,), thick=.45, keel=.8, point=.55, asp=1.25)
    row(lambda y: (.24 + .035 * y, y, top(y)), 9.5, 19.6, lambda y: .13 + .015 * y, thick=.36, keel=.6, point=.5, asp=1.25)
    rg = c_([(1.7, .60, 3.15), (3.2, .78, 3.2), (4.6, 1.02, 3.80), (5.7, 1.45, 4.55), (6.7, 1.92, 5.2), (7.8, 2.2, 5.65), (9.2, 2.15, 5.9), (10.8, 1.8, 5.7)])
    row(lambda y: (rg(y)[0], y, rg(y)[1]), 2.0, 10.2, lambda y: .11 + .022 * y, thick=.50, keel=.8, point=.55, asp=1.3)
    ck = c_([(3.2, 1.2, 2.3), (4.9, 1.75, 2.45), (6.4, 2.4, 2.75), (7.9, 3.0, 3.2), (9.3, 3.5, 3.65), (10.8, 3.3, 4.0), (12.2, 2.6, 4.1)])
    row(lambda y: (ck(y)[0], y, ck(y)[1]), 4.2, 12.4, lambda y: .09 + .016 * y, thick=.42, keel=.6, point=.5, asp=1.25)
    row(lambda y: (float(SKULL(y)[0]) + .1, y, float(lip(y)) + .16), .5, CORNER - .3, lambda y: .100 + .006 * y, thick=.24, asp=.95, point=-.1, gap=1.5)
    row(lambda y: (float(JAW(y)[0]) + .1, y, float(lip(y)) - .16), .7, CORNER - .3, lambda y: .095 + .006 * y, thick=.24, asp=.95, point=-.1, gap=1.5)
    jl = c_([(1.8, 1.0, .7), (4.2, 1.25, .8), (6.6, 1.95, .8), (8.8, 2.8, .95), (10.4, 3.3, 1.5), (12, 2.9, 1.9)])
    row(lambda y: (jl(y)[0], y, jl(y)[1]), 2.0, 11.8, lambda y: .11 + .015 * y, thick=.42, keel=.6, point=.5, asp=1.2)
    row(lambda y: (0, y, -.4 + float(JAW(min(y, 11))[2]) * .5), 8.6, 19.6, lambda y: .52 + .028 * (y - 8), (1,), thick=.26, keel=0, point=-.12, asp=.55)                      # broad plates under the throat
    a = np.linspace(0, TAU, 27)[:-1]; c, r = EYE['c'], EYE['r']; pe = f.snap(c + EYE['look'] * r * .62 + (EYE['ax'] * np.cos(a)[:, None] + EYE['up'] * np.sin(a)[:, None]) * r * 1.32, 5)
    for sd in (1, -1): R.append((pe * A(sd, 1, 1), np.full(26, .068), .42, 0., 0., 1.0))
    return R
D.skin_tone, D.scale_size, D.flow, D.rows = tone, scale_size, flow, rows

# the glow travels in the column that dragon.py calls 'moss'
_plate, _dress = D.plate, D.dress
def plate(f, pile, ix, na, rho, P, S, K, N, D_, B, Rr, rnd, sc, asp, tn, W, hi):
    g = FIRE(P, N); Rr = Rr * (1 - GAP * g)[:, None]; _plate(f, pile, ix, na, rho, P, S, K, N, D_, B, Rr, rnd, sc, asp, tn, W, hi)
    if hi: a = list(pile.a[-1]); r = np.repeat(np.repeat(rho[None], len(ix), 0).ravel(), na); a[4] = (np.repeat(g[ix], len(rho) * na) * np.maximum(sm(RIM, 1.0, r) * .8, WARM)).astype(F32); a[1] = np.clip(a[1] - .10, .2, 1).astype(F32); pile.a[-1] = tuple(a); LIT.add(len(pile.a) - 1)
D.plate = plate; FIRE = fire; LIT = {0}; GAP, RIM, WARM = .13, .90, 0.   # how far the plates stand apart over the fire, where their edge starts to glow, how much the whole plate glows; which pieces carry fire: the skin (first) and the scales

def horns(f):
    HW = D.HEADW; tube, hs, hc = D.tube, D.horn_shape, D.horn_col; wa = lambda v: D.weights_at(v)
    for sd in (1, -1):
        s = A(sd, 1, 1)
        # the crown: a long pair that sweeps back and out and lifts its tips, a second pair below it, a third behind the cheeks
        tube([A(*p) * s for p in ((1.40, 8.9, 4.7), (1.90, 9.9, 5.95), (2.75, 11.4, 7.15), (3.85, 13.4, 7.85), (4.95, 15.6, 8.1), (5.75, 17.7, 8.5), (6.05, 19.3, 9.5))], [.66, .64, .56, .45, .32, .18, .02], hs(3 + sd, 34, .075, .08), hc(3 + sd, .9), .42, HW, (54, 16), (460, 104), st=(.6, 2))
        tube([A(*p) * s for p in ((2.25, 9.5, 4.3), (2.95, 10.6, 5.0), (3.95, 12.2, 5.5), (5.05, 14.0, 5.6), (5.95, 15.6, 6.0))], [.44, .42, .33, .20, .02], hs(13 + sd, 24, .075, .08), hc(14, .9), .44, HW, (34, 13), (300, 80), st=(.7, 2))
        for i, (a, b, c, d, w) in enumerate((((2.55, 10.0, 3.9), (3.5, 11.2, 4.1), (4.7, 12.7, 4.1), (5.6, 13.9, 4.4), .31), ((2.6, 10.3, 3.0), (3.5, 11.3, 2.8), (4.6, 12.5, 2.6), (5.4, 13.4, 2.7), .27), ((2.45, 10.2, 2.1), (3.2, 11.0, 1.7), (4.05, 11.9, 1.35), (4.7, 12.6, 1.3), .23), ((2.2, 9.7, 1.3), (2.75, 10.4, .8), (3.35, 11.1, .4), (3.8, 11.7, .25), .19))):
            tube([A(*q) * s for q in (a, b, c, d)], [w * 1.1, w * .85, w * .48, w * .05], hs(20 + i * 3 + sd, 13, .08), hc(9 + i), .46, HW if i < 2 else wa, (18, 9), (150, 52), st=(.8, 2))
        # thorns on the brow, small to large, all pointing back
        for i, (y, L, w) in enumerate(((5.3, .30, .085), (5.85, .42, .11), (6.45, .58, .14), (7.1, .80, .175), (7.85, 1.10, .21), (8.7, 1.35, .24))):
            p = rows_ridge(y); b = f.snap(A(p[0], y, p[1])[None], 6)[0]; d = unit(A(.30, .80, .52)); q = [b - d * .16, b + d * L * .5, b + d * L * .85 + A(0, .05, .06) * L, b + d * L * 1.15 + A(0, .16, .20) * L]; tube([x * s for x in q], [w * 1.2, w * .82, w * .42, w * .05], hs(40 + i + 7 * sd, 6, .08), hc(4 + i), .46, HW, (9, 7), (70, 34), st=(1, 2))
        # thorns along the jaw
        for i, y in enumerate((2.0, 2.9, 3.9, 5.0, 6.1, 7.2, 8.3, 9.3)):
            L = .28 + .13 * i; w = .075 + .017 * i; b = f.snap(A(np.interp(y, (2, 4, 6.6, 9), (.95, 1.1, 1.7, 2.6)), y, .62)[None], 6)[0]; d = unit(A(.52, .85, -.22)); q = [b - A(.12, .06, 0), b + d * L * .5, b + d * L + A(0, .20, .10) * L]; tube([x * s for x in q], [w * 1.2, w * .8, w * .06], hs(60 + i + 9 * sd, 5, .08), hc(5 + i), .48, wa, (7, 6), (56, 28), st=(1, 2))
        for i, (y, L) in enumerate(((7.2, .35), (8.0, .50), (8.8, .65))):   # cheek
            b = f.snap(A(np.interp(y, (7, 9), (2.6, 3.4)), y, np.interp(y, (7, 9), (2.95, 3.5)))[None], 6)[0]; d = unit(A(.62, .78, .10)); w = .10 + .03 * i; tube([x * s for x in (b - d * .12, b + d * L * .5, b + d * L + A(0, .1, .05))], [w * 1.2, w * .8, w * .06], hs(80 + i, 5, .08), hc(8 + i), .48, HW, (7, 6), (50, 26), st=(1, 2))
    for i, y in enumerate((8.6, 9.5, 10.5, 11.6, 12.8, 14.1, 15.5, 17.0, 18.6)):   # blades from the crown down the neck
        L = (.55, .8, 1.05, 1.3, 1.5, 1.6, 1.65, 1.6, 1.5)[i]; b = f.snap(A(0, y, 5.4)[None], 6)[0]; tube([b - A(0, 0, .2), b + A(0, .45, .50) * L, b + A(0, 1.05, .78) * L, b + A(0, 1.6, .85) * L], [.21 + .012 * i, .17 + .012 * i, .09, .012], hs(80 + i, 7, .06), hc(6 + i), .45, wa, (10, 8), (90, 40), flat=2.0, up=A(0, 0, 1), st=(1, 2))
    for y, L in ((.95, .55), (1.65, .36), (2.3, .24)): b = f.snap(A(0, y, 3.3)[None], 6)[0]; tube([b - A(0, .05, .15), b + A(0, .16, .45) * L, b + A(0, .55, .85) * L, b + A(0, 1.1, 1.05) * L], [L * .42, L * .30, L * .15, .01], hs(95, 6, .07), hc(2), .42, HW, (10, 9), (90, 44), st=(1, 2))
    return {}
def rows_ridge(y): return (float(np.interp(y, (4.6, 5.7, 6.7, 7.8, 9.2), (1.02, 1.45, 1.95, 2.25, 2.2))), float(np.interp(y, (4.6, 5.7, 6.7, 7.8, 9.2), (3.8, 4.55, 5.2, 5.6, 5.85))))
D.sculpt, D.horns, D.gifts = sculpt, horns, lambda f, H: None

def hide():
    """dark skin: colours of the points, grain, black cracks, pale worn edges; the shine changes from scale to scale"""
    m = bpy.data.materials.new('High'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']
    def N(t, **k):
        x = n.new('ShaderNode' + t); [setattr(x, a, v) for a, v in k.items()]; return x
    def at(name, i): x = N('Attribute'); x.attribute_name = name; return x.outputs[i]
    def tex(vec, scale, det=5, kind='TexNoise'): x = N(kind); x.inputs['Scale'].default_value = scale; l.new(vec, x.inputs['Vector']); ('Detail' in x.inputs) and setattr(x.inputs['Detail'], 'default_value', det); return x.outputs[0]
    def rmp(s, a, b_, lo=0., hi=1.): x = N('MapRange'); x.interpolation_type = 'SMOOTHSTEP'; l.new(s, x.inputs[0]); [setattr(x.inputs[i], 'default_value', v) for i, v in ((1, a), (2, b_), (3, lo), (4, hi))]; return x.outputs[0]
    def mth(op, a, b_): x = N('Math', operation=op); [l.new(q, x.inputs[i]) if not isinstance(q, (int, float)) else setattr(x.inputs[i], 'default_value', q) for i, q in enumerate((a, b_))]; return x.outputs[0]
    def mix(a, b_, f, mode='MIX'): x = N('Mix', data_type='RGBA', blend_type=mode); l.new(a, x.inputs[6]); (l.new(b_, x.inputs[7]) if not isinstance(b_, tuple) else setattr(x.inputs[7], 'default_value', (*b_, 1))); (l.new(f, x.inputs[0]) if not isinstance(f, float) else setattr(x.inputs[0], 'default_value', f)); return x.outputs[2]
    st, glow = at('st', 1), N('Attribute'); glow.attribute_name = 'moss'; pos = N('NewGeometry'); P, pt = pos.outputs['Position'], pos.outputs['Pointiness']; streak, grain, peb, big = tex(st, 2.4, 6), tex(P, 22, 8), tex(P, 24, kind='TexVoronoi'), tex(P, 1.4, 6)
    c = mix(at('col', 1), streak, .40, 'OVERLAY'); c = mix(c, grain, .45, 'OVERLAY'); c = mix(c, (.004, .004, .005), mth('MULTIPLY', rmp(pt, .485, .40), .8)); c = mix(c, (.27, .28, .31), mth('MULTIPLY', rmp(pt, .53, .62), mth('MULTIPLY', .45, rmp(grain, .4, .62)))); c = mix(c, (.16, .15, .145), mth('MULTIPLY', rmp(big, .52, .72), .22)); l.new(c, b.inputs['Base Color'])
    ro = mth('ADD', at('rough', 2), mth('ADD', mth('MULTIPLY', mth('SUBTRACT', grain, .5), .55), mth('MULTIPLY', mth('SUBTRACT', big, .5), .5))); ro = mth('MAXIMUM', ro, .16); l.new(ro, b.inputs['Roughness']); me = mth('MULTIPLY', at('metal', 2), 1.0); l.new(me, b.inputs['Metallic'])
    h = mth('ADD', mth('MULTIPLY', streak, .008), mth('ADD', mth('MULTIPLY', grain, .006), mth('MULTIPLY', peb, mth('MULTIPLY', rmp(at('rough', 2), .57, .61), .016)))); bu = N('Bump'); bu.inputs['Strength'].default_value = .8; bu.inputs['Distance'].default_value = 1.0; l.new(h, bu.inputs['Height']); l.new(bu.outputs[0], b.inputs['Normal'])
    b.inputs['Emission Color'].default_value = (1, .22, .03, 1); l.new(mth('MULTIPLY', glow.outputs[2], 2.2), b.inputs['Emission Strength']); m['col'], m['rough'], m['metal'], m['glow'] = c.node.name, ro.node.name, me.node.name, glow.name; return m
D.hide = hide

def dark(): D.HI.a[:] = [a if i in LIT else (*a[:4], np.zeros_like(a[4])) for i, a in enumerate(D.HI.a)]
def make():
    bpy.ops.wm.read_factory_settings(use_empty=True); f = sculpt(.06 if D.DRAFT else .04); v, q = f.mesh(); D.say('skin', len(q), 'faces', v.min(0).round(2), v.max(0).round(2)); n = f.normal(v); ins = D.inside(v); col = tone(v, n) * .55; roof = np.abs(np.sin(v[:, 1] * 6.5 + 1.2 * np.abs(v[:, 0]))); col = mixc(col, mixc(np.broadcast_to(D.GUM, v.shape), A(.05, .012, .014), sm(3, 9, v[:, 1])) * (.65 + .35 * roof)[:, None], ins); nd = D.nose_d(v); col = mixc(col, A(.03, .006, .005), sm(.34, .16, nd)); e = D.eye_d(v); col = mixc(col, A(.05, .014, .012), sm(1.25, 1.1, e)); g = D.scar(v); col = mixc(col, A(.20, .10, .09), g * .7)
    gl = np.maximum(fire(v, n) * (1 - ins), .9 * ins * sm(8.6, 10.6, v[:, 1])); D.HI.add(v - n * (.04 * g + .025 * ins * roof)[:, None], q, col, np.where(ins > .5, .22, .60), 0, v * 1.4, D.weights_at(v, n), moss=gl)
    if D.FINAL: D.low_skin(v, q)
    if '--bare' in D.ARGS: return f, v, q
    D.dress(f, v, q); horns(f); D.PART = 1; D.teeth(f); D.PART = 2; D.tongue(); D.lids(); D.PART = 0
    dark()
    D.say('high', D.HI.tris(), 'low', D.LO.tris()); return f, v, q
D.CAMS.update(front=((0, -19, 3.4), (0, 6, 3.4), 55, (1200, 800)), hero=((-5.5, -13, .4), (0, 6.5, 3.4), 45, (1400, 900)), eye=((7.5, -.8, 5.4), None, 85, (1100, 800)), side=((26, 7.5, 5), (0, 9.0, 4.2), 46, (1400, 760)))
def studio():
    _studio(); C.scene.world.node_tree.nodes['Background'].inputs[1].default_value = .5
    for o in C.scene.objects:
        if o.type == 'LIGHT': o.data.energy *= 1.5
_studio = D.studio; D.studio = studio
if __name__ == '__main__':
    f, v, q = make(); im = D.iris(); D.HI.f = [x for x in D.HI.f if x[1] == 0] if D.FINAL else D.HI.f; high = D.HI.build('high', [hide(), D.eye_mat(im), D.glow_mat()]); D.HI.f = D.HI.a = D.HI.uv = None; D.say('built'); D.studio()
    if D.FINAL: D.final(f, v, q, high, im)
    else: [D.shoot(s) for s in D.SHOTS]
    D.say('done')
