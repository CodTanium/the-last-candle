"""The 9th Messenger: a giant reaper beside the great candle (Blender 5.3, no window).
  blender -b -P tools/blender/reaper.py -- [--draft] [--shots=front,side,game,face]
Out: src/game/Assets/Game/Models/Reaper/reaper.fbx, pictures in src/game/Temp/reaper.
Uses the kit of tools/blender/portals.py (which uses ruins.py). Same rules: no textures; colour R = shade in corners (baked), G = shade, B = wind to the hem.
Hood 9 m high, front looks to -Y, stands on z = 0 at the middle. No skeleton: every moving part is its own object with its origin on the point it turns round, under the empty 'Reaper'.
Our own design; all shapes are made here: own work, free to share."""
import os
_src = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'portals.py')
exec(compile(open(_src, encoding='utf-8').read().split('\nnames = [')[0], 'portals.py', 'exec'), globals())
OUT = os.path.join(ROOT, 'src', 'game', 'Assets', 'Game', 'Models', 'Reaper'); PICS = os.path.join(ROOT, 'src', 'game', 'Temp', 'reaper')
MAT.update(
    Shroud=((.012, .012, .016), (.115, .112, .13), None, 1, 0, .12, 0, 0, 1), EyeGlow=((.1, .75, 1), (.6, .95, 1), None, 1, 0, 0, 0, 4, 0), Rope=((.2, .14, .08), (.5, .38, .22), None, 1, 0, .1, 0, 0, 0), Bone=((.5, .42, .29), (.78, .69, .52), None, 1, 0, .25, 0, 0, 0), Paper=((.55, .43, .26), (.8, .68, .46), None, 1, 0, .1, 0, 0, 1),
    Iron=((.05, .048, .05), (.2, .19, .19), None, 1, 0, .45, .6, 0, 0), Glass=((.75, .3, .06), (1, .72, .3), None, 1, 0, 0, 0, 1.25, 0), SealWax=((.26, .015, .012), (.6, .05, .03), None, 1, 0, .6, 0, 0, 0))
PARTS = {}
def part(name, pivot, parent='Reaper', seed=1): k = Kit(seed); k.pivot = np.float32(pivot); k.parent = parent; PARTS[name] = k; return k
P3 = lambda *a: np.float32(a)
def bez(P, n):
    """soft line through points (Catmull-Rom)"""
    P = np.float32(P); Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); t = np.linspace(0, len(P) - 1, n); i = np.minimum(t.astype(int), len(P) - 2); u = (t - i)[:, None]; a, b, c, d = Q[i], Q[i + 1], Q[i + 2], Q[i + 3]; return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)
def rot(axis, a): c, s = cos(a), sin(a); x, y, z = unit(axis); return np.float32([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])
def frames(P): t = unit(np.gradient(P, axis=0)); u = np.float32((0, 0, 1)) - t * t[:, 2:]; s = np.linalg.norm(u, axis=1); u = np.where((s < .25)[:, None], np.cross(t, (1, 0, 0)), u); u = unit(u); return t, u, np.cross(t, u)

# ------------------------------------------------------------------ the robe as a formula, so belt, lanterns and strips can lie on it
_z = np.float32([.2, 1.5, 3.0, 4.0, 4.4, 4.9, 5.8, 6.5, 6.9, 7.2, 7.4]); _rx = np.float32([2.15, 1.72, 1.36, 1.08, 1.0, 1.08, 1.3, 1.36, 1.2, .72, .5]); _ry = np.float32([1.95, 1.52, 1.16, .9, .82, .88, .98, .94, .82, .56, .42]); _cy = np.float32([.3, .3, .28, .24, .2, .14, .0, -.12, -.2, -.32, -.42])
def prof(z, y): z = np.asarray(z, np.float32); return sum(np.interp(z + d, _z, y) for d in (-.22, -.1, 0, .1, .22)) / 5
def folds(a, z):
    """heavy cloth: round ridges with sharp valleys, deep at the hem, tight at the belt"""
    C = np.stack([np.cos(a) * 1.2, np.sin(a) * 1.2, z * .32], -1).reshape(-1, 3); w = a + .2 * perlin(C, 1, 3).reshape(a.shape); v = perlin(C, 1.3, 8).reshape(a.shape); d = np.interp(z, [0, 1.5, 3.2, 4.2, 4.5, 5.2, 6.4, 7.2], [.125, .1, .06, .022, .02, .035, .035, .02]); f = np.abs(np.cos(8 * w + .8)) * (.75 + .5 * v) + .55 * np.abs(np.cos(13 * w + 2 + z * .25)) * (.6 - .5 * v); return d * (f - .8), np.clip(f / 1.3, 0, 1)
def robe(a, z, off=0.0): a, z = np.broadcast_arrays(np.asarray(a, np.float32), np.asarray(z, np.float32)); f, r = folds(a, z); return np.stack([np.cos(a) * (prof(z, _rx) * (1 + f) + off), prof(z, _cy) + np.sin(a) * (prof(z, _ry) * (1 + f) + off), z], -1), r

def make_robe():
    k = part('Robe', (0, 0, 0), seed=3); R = k.r; q = k.q; n = 240; a = np.arange(n) * T / n; circ = np.stack([np.cos(a), np.sin(a), a * 0], 1)
    hem = .42 + .3 * perlin(circ, 3.1, 4) + .16 * perlin(circ, 11, 6) + .12 * np.abs(((a * 31 / T) % 1) - .5)
    for _ in range(23): c = R.uniform(0, T); w = R.uniform(.022, .06); L = R.uniform(.35, 1.0) * R.choice((1, 1, 1.9)); d = np.abs((a - c + pi) % T - pi); hem = np.maximum(hem, .3 + L * np.maximum(0, 1 - d / w) ** .8)   # torn open from below
    hem = np.maximum(hem, .16); up = np.linspace(7.38, 4.4, 24); dn = np.linspace(0, 1, 54)[1:] ** .93; Z = np.concatenate([np.repeat(up[:, None], n, 1), 4.4 + (hem[None] - 4.4) * dn[:, None]]); S, r = robe(a[None], Z); t = np.clip((4.4 - Z) / 4.1, 0, 1); S[..., 1] += .28 * t ** 3 * np.maximum(0, np.sin(a))[None]   # a short train
    fine = perlin(S.reshape(-1, 3), 2.6, 9).reshape(r.shape); g = np.clip(.12 + .5 * r + .22 * fine + .28 * step(1.5, .2, Z) * (.4 + fine), 0, 1); f0 = len(k.f); grid(k, S, 'Shroud', g, .85 * t ** 1.7, wrap=True, flip=True)
    m = perlin(S.reshape(-1, 3), (3.2, 3.2, 1.7), 21).reshape(r.shape); hole = (m > .62 - .18 * step(1.7, .4, Z)) & (Z < 2.6) & (Z > hem + .12); n0 = S.shape[1]; keep = [i for i in range(f0, len(k.f)) if not hole.ravel()[k.f[i][0]] or not hole.ravel()[k.f[i][2]]]; k.f = [k.f[i] for i in keep]; k.m = [k.m[i] for i in keep]; k.sm = [k.sm[i] for i in keep]   # moth holes
    b = np.arange(72) * T / 72; z = np.linspace(3.6, .42, 9)[:, None] + .1 * perlin(np.stack([np.cos(b), np.sin(b), b * 0], 1), 5, 3)[None] * np.linspace(0, 1, 9)[:, None]; S, r = robe(b[None], z, -.2); grid(k, S, 'Shroud', .05, .3 * np.linspace(0, 1, 9)[:, None].repeat(72, 1), wrap=True, flip=True)   # dark under-robe
    # shoulder mantle with worn silver
    n = 208; a = np.arange(n) * T / n; circ = np.stack([np.cos(a), np.sin(a), a * 0], 1); u = np.linspace(0, 1, 20); prf = np.stack([np.interp(u, np.linspace(0, 1, 6), c) for c in ((.5, .92, 1.42, 1.72, 1.88, 1.98), (.42, .68, .98, 1.24, 1.42, 1.54), (7.42, 7.22, 6.92, 6.45, 5.9, 5.35), (-.46, -.34, -.2, -.1, -.06, -.04))], 1)
    front = np.abs((a + pi / 2 + pi) % T - pi); drop = 1 - .5 * np.exp(-(front / .2) ** 2) + .07 * perlin(circ, 4, 2) - .1 * np.abs(np.cos(4.5 * a + .5)); 
    def cape(uu, aa, off=0.0): x, y, z, c = [np.interp(uu, u, prf[:, i]) for i in range(4)]; w = aa + .15 * perlin(np.stack([np.cos(aa), np.sin(aa), uu], -1).reshape(-1, 3), 1.6, 5).reshape(aa.shape); f = np.abs(np.cos(9 * w)) * .7 + .4 * np.abs(np.cos(14 * w + 1)); d = 1 + (.075 * uu ** 1.5 + .012) * (f - .6); return np.stack([np.cos(aa) * (x * d + off), c + np.sin(aa) * (y * d + off), z], -1), f
    U = u[:, None] * drop[None]; S, f = cape(U, a[None].repeat(20, 0)); grid(k, S, 'Shroud', np.clip(.16 + .5 * f + .15 * perlin(S.reshape(-1, 3), 2.5, 4).reshape(f.shape), 0, 1), .25 * U ** 3, wrap=True, flip=True); S2, _ = cape(U * .985, a[None].repeat(20, 0), -.07); grid(k, S2[10:], 'Void', .1, .2, wrap=True)
    A = np.arange(312) * T / 312; D = np.interp(A, np.append(a, T), np.append(drop, drop[0])); worn = perlin(np.stack([np.cos(A), np.sin(A), A * 0], 1), 6, 12) < .4
    for lo, hi, off in ((.9, .965, .022), (.855, .87, .02)):
        S, _ = cape(np.stack([lo * D, (lo + hi) / 2 * D, hi * D]), A[None].repeat(3, 0), off); S[1] += unit(S[1] * P3(1, 1, 0)) * .016; i = np.arange(312); j = (i + 1) % 312; ok = worn & (np.roll(worn, 3) | (off > .021)); i, j = i[ok], j[ok]; F = np.concatenate([np.stack([i + (r + 1) * 312, j + (r + 1) * 312, j + r * 312, i + r * 312], 1) for r in (0, 1)]); k.put(S.reshape(-1, 3), F, 'Silver', np.clip(.5 + .5 * perlin(S.reshape(-1, 3), 5, 6), 0, 1))
    for i in range(45):
        x = T * (i + .5) / 45; s, _ = cape(np.float32([[.932 * np.interp(x, a, drop)]]), np.float32([[x]]), .045); p = s[0, 0]; o = unit(p * P3(1, 1, .0) - P3(0, -.05, 0))
        if i % 3: k.ball(p.tolist(), .038, 'Silver', 7, .8)
        else: k.q.random() < .85 and flame(k, p + o * .01, o, .085)
    # clasp: a disc with nine marks, one of them dark, and a chain
    c = P3(0, -1.32, 6.38); disc(k, c, (0, -.96, .28), .27, .07, 'Silver'); N = unit((0, -.96, .28)); X = P3(1, 0, 0); Y = np.cross(N, X) * -1
    for i in range(9): t = T * i / 9 + pi / 2; k.ball((c + N * .075 + (X * cos(t) + Y * sin(t)) * .19).tolist(), .032, 'Iron' if i == 0 else 'Fire', 7, .5)
    flame(k, c + N * .08, N, .12, 'Iron'); [chain(k, [(s * .25, -1.3, 6.4), (s * .5, -1.33, 6.22), (s * .78, -1.2, 6.42)], .018, 'Silver', .11) for s in (-1, 1)]
    # rope belt: three strands, twice round, an end that hangs with a knot
    for turn, (h, tilt) in enumerate(((4.42, .05), (4.28, -.06))):
        t = np.linspace(0, T, 97); mid, _ = robe(t, h + tilt * np.cos(t), .055)
        for s in range(3): ph = t * 26 + s * T / 3; o = unit(np.stack([np.cos(t), np.sin(t), t * 0], 1)); k.tube((mid + o * (.05 * np.cos(ph))[:, None] + P3(0, 0, 1) * (.05 * np.sin(ph))[:, None]).tolist(), .05, 'Rope', 4, .35 + .2 * s)
    kn, _ = robe(-1.25, 4.34, .12); [k.torus((kn + P3(0, -.03, z)).tolist(), .1, .045, 'Rope', 12, 6, .5, ax) for z, ax in ((0, 'Y'), (.03, 'Z'), (-.05, 'Z'))]
    for x, L in ((-1.2, 1.5), (-1.32, 1.1)):
        zz = np.linspace(4.3, 4.3 - L, 22); mid, _ = robe(np.full(22, x) + .03 * np.sin(zz * 3), zz, .1)
        for s in range(3): ph = zz * 20 + s * T / 3; k.tube((mid + np.stack([.035 * np.cos(ph), .035 * np.sin(ph), ph * 0], 1)).tolist(), .036, 'Rope', 5, .3 + .2 * s)
        e = mid[-1]; k.ball(e.tolist(), .085, 'Rope', 9, .5); [k.tube([e.tolist(), (e + P3(q.normal(0, .04), q.normal(0, .04), -.14)).tolist(), (e + P3(q.normal(0, .09), q.normal(0, .08), -.3)).tolist()], [.014, .011, .004], 'Rope', 3, .7, .3) for _ in range(9)]
    # the letter tube on the hip, sealed, one letter hangs out
    a0, a1 = P3(-1.38, -1.12, 4.0), P3(-.62, -1.5, 2.55); d = unit(a1 - a0); L = np.linalg.norm(a1 - a0); M = np.stack([unit(np.cross(d, (0, 1, 0))), np.cross(d, unit(np.cross(d, (0, 1, 0)))), d], 1)
    def tb(prof_, m, g=.5, n=22, wob=None): o = len(k.v); k.lathe(prof_, (0, 0, 0), m, n, g, wob=wob); k.v[o:] = [(M @ np.float32(p) + a0).tolist() for p in k.v[o:]]
    tb([(0, .06), (.19, .06), (.2, .1), (.2, L - .1), (.19, L - .06), (0, L - .06)], 'Wood', .45, 26, lambda t, z: 1 + .012 * sin(t * 13)); [tb([(.2, z), (.235, z + .015), (.235, z + w), (.2, z + w + .015)], 'Silver', .6) for z, w in ((.05, .13), (L * .5 - .05, .06), (L - .2, .13))]; tb([(.2, L - .05), (.12, L + .05), (.05, L + .08), (.06, L + .13), (0, L + .16)], 'Silver', .6)
    for r in (.155, .12, .085, .05): tb([(r, -.2 - .3 * (.155 - r)), (r, .1), (r - .012, .1), (r - .012, -.2 - .3 * (.155 - r))], 'Paper', .4 + 2 * (.155 - r), 20)
    for z in (.25, L - .3): p = a0 + d * z; b, _ = robe(math.atan2(p[1] - .2, p[0] * .85), 4.35, .08); o = p + M[:, 1] * .0; k.tube([(o + unit(b - o) * .2).tolist(), ((o + b) / 2 + P3(0, -.08, 0)).tolist(), b.tolist()], .03, 'Rope', 6, .5); t = np.arange(15) * T / 14; k.tube([(p + M[:, 0] * cos(x) * .225 + M[:, 1] * sin(x) * .225).tolist() for x in t], .026, 'Rope', 5, .4)
    # letter with a red seal
    w, h = 9, 16; x = np.linspace(-.24, .24, w); s = np.linspace(0, 1, h); top = P3(-.33, 0, 3.72); A = robe(np.full(h, -1.93), np.linspace(3.75, 2.45, h), .17)[0]; torn = .05 * perlin(np.stack([x * 9, x * 0, x * 0], 1), 1, 3); S = A[:, None] + np.stack([x[None].repeat(h, 0), .05 * np.cos(x * 6)[None] * np.sin(s * 9)[:, None] - .03, (s[:, None] ** 8) * torn[None]], -1); grid(k, S, 'Paper', np.clip(.6 + .2 * np.sin(s * 30)[:, None] * 0 + .3 * perlin(S.reshape(-1, 3), 4, 3).reshape(h, w) - .5 * (np.abs(x) > .2)[None], 0, 1), .35 * s[:, None].repeat(w, 1), flip=True)
    for j in range(9): y0 = 2 + j; l = R.uniform(.12, .18); p = S[y0 + 1, 4] + P3(0, -.025, .02); k.tube([(p + P3(-l, 0, 0)).tolist(), (p + P3(0, 0, .008)).tolist(), (p + P3(l * R.uniform(.3, 1), 0, 0)).tolist()], .007, 'Iron', 3, 0, .3 * j / 14)
    p = S[13, 4] + P3(0, -.03, 0); o = len(k.v); k.lathe([(0, .07), (.055, .07), (.07, .05), (.075, .075), (.1, .07), (.125, .03), (.13, 0)], (0, 0, 0), 'SealWax', 20, .6, wob=lambda t, z: 1 + .07 * sin(t * 3 + 1) + .05 * sin(t * 7)); k.v[o:] = [(p + P3(v[0], -v[2], v[1])).tolist() for v in k.v[o:]]; flame(k, p + P3(0, -.07, 0), (0, -1, 0), .05, 'SealWax'); [grid(k, np.stack([p + P3(s * (.03 + .1 * t), .01 + .02 * sin(t * 6), -.1 - .42 * t) + P3(w_, 0, 0) for t in np.linspace(0, 1, 7) for w_ in (-.035, .035)]).reshape(7, 2, 3), 'SealWax', .35, .3) for s in (-1, 1)]
    return k
def disc(k, c, n, r, h, m, g=.6, e=28): n = unit(n); u = unit(np.cross(n, (.1, .2, 1))); w = np.cross(n, u); a = np.arange(e) * T / e; c = np.float32(c); grid(k, np.stack([c + (u * np.cos(a)[:, None] + w * np.sin(a)[:, None]) * r * f + n * h * z for f, z in ((1, -.4), (1.0, .5), (.93, .95), (.84, 1), (.8, .7), (.35, .75), (.02, .8))]), m, np.repeat([.3, .7, .9, .8, .25, g, g], e), wrap=True)
def flame(k, p, n, s, m='Silver'):
    """small relief of a candle flame, looks to n"""
    n = unit(n); x = unit(np.cross((0, 0, 1), n)); y = np.cross(n, x); t = np.arange(12) * T / 12; r = .55 + .0 * t; X = np.cos(t) * .5 * (1 - .75 * np.clip(np.sin(t), 0, 1)); Y = np.where(np.sin(t) > 0, np.sin(t) * 1.25, np.sin(t) * .6); p = np.float32(p); ring = lambda f, h: p + (x * X[:, None] + y * Y[:, None]) * s * f + n * h * s; grid(k, np.stack([ring(1, 0), ring(.7, .32), ring(.05, .42)]), m, np.repeat([.4, .8, 1], 12), wrap=True)

# ------------------------------------------------------------------ head
HEAD = P3(0, -1.32, 7.74); SK = 1.1; TILT = rotm((5, 0, 3)); NECK = P3(0, -.5, 7.15)
def out(P, s=SK * 1.12): return (pts(P) + (0, .02, 0)) @ TILT.T * s + HEAD
def place(c, s=SK * 1.12): c.v = out(c.v, s); c.n, c.a = normals(c.v, c.f); return c
def ell(P, c, r): r = np.float32(r); return (np.linalg.norm((P - np.float32(c)) / r, axis=1) - 1) * r.min()
def smax(a, b, k): return -smin(-a, -b, k)
def make_head():
    k = part('Hood', NECK, seed=5); R = k.r; q = k.q
    # skull
    def field(P):
        M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = ell(M, (0, .12, .22), (.44, .56, .46)); d = smin(d, ell(M, (0, -.2, .05), (.33, .31, .34)), .14); d = smin(d, seg(M, (.02, -.485, .115), (.29, -.4, .13), .062), .09); d = smin(d, seg(M, (.3, -.4, .12), (.36, -.31, -.05), .042), .05)
        d = smin(d, ell(M, (0, -.34, -.27), (.175, .2, .18)), .09); d = smin(d, ell(M, (.24, -.41, -.17), (.115, .1, .075)), .07); d = smin(d, seg(M, (.27, -.4, -.16), (.42, -.12, -.13), .045), .05); d = smin(d, seg(M, (.42, -.12, -.13), (.43, .08, -.1), .04), .05); d = smin(d, seg(M, (0, -.5, .06), (0, -.565, -.07), .035), .06); d = smin(d, seg(M, (0, -.44, -.42), (.13, -.4, -.42), .055), .06)
        d = smax(d, -ell(M, (.5, -.17, .03), (.15, .18, .18)), .06); d = smax(d, -ell(M, (.33, -.36, -.36), (.13, .2, .12)), .06); return d, np.zeros(len(P), int)
    def detail(P, d, i):
        M = P.copy(); M[:, 0] = np.abs(M[:, 0]); S = M - P3(.178, -.52, -.035); S = S @ rotm((0, 9, 0)); d = smax(d, -ell(S, (0, 0, 0), (.146, .24, .128)), .022); n = np.minimum(seg(M, (.008, -.62, -.075), (.06, -.6, -.215), .038), seg(M, (.055, -.6, -.2), (.05, -.42, -.2), .042)); d = smax(d, -n, .015); d = smax(d, -ell(M, (0, -.1, -.45), (.12, .2, .12)), .05)
        d = d + .022 * (1 - step(0, .02, np.abs(P[:, 1] - .02 + .05 * np.sin(P[:, 0] * 23) + .02 * np.sin(P[:, 0] * 61)))) * (P[:, 2] > .3); w = P + .08 * np.stack([perlin(P, 3, 4), perlin(P, 3, 5), perlin(P, 3, 6)], 1); d = d + .028 * (1 - step(0, .025, np.abs(w[:, 0] - .15 - .28 * (w[:, 2] - .1) + .03 * np.sin(w[:, 2] * 40)))) * (P[:, 1] < -.1) * step(.12, .2, P[:, 2]) * step(.62, .5, P[:, 2]); cr = 1 - step(0, .05, worley(w, 2.1, 3)); d = d + .014 * cr * step(.0, .3, perlin(P, 1.6, 9))
        T_ = np.abs((P[:, 0] * 12.5) % 1 - .5); d = d - .012 * np.cos(np.clip(P[:, 0], -.17, .17) * 78.5) * step(-.3, -.36, P[:, 2]) * (P[:, 1] < -.3); return d - .008 * fbm(P, 6, 3, 2)
    c = Carved((-.58, -.72, -.62), (.58, .8, .78), .0175, field, detail, 11500, 9); raw = c.v.copy(); deep = np.exp(-np.abs(c.dist(raw)) * 0); place(c)
    hollow = np.exp(-(((np.abs(raw[:, 0]) - .178) / .15) ** 2 + ((raw[:, 2] + .035) / .13) ** 2)) * step(-.5, -.38, raw[:, 1]) + np.exp(-((raw[:, 0] / .09) ** 2 + ((raw[:, 2] + .16) / .1) ** 2)) * step(-.56, -.46, raw[:, 1]); stain = np.clip(.78 + .3 * fbm(raw, 3, 3, 7) - .75 * hollow - .25 * step(-.1, -.5, raw[:, 2]) * step(.2, -.1, raw[:, 1]) - .3 * step(.1, .5, raw[:, 1]), 0, 1); k.gloom = (len(k.v), 1 - .72 * np.clip(hollow, 0, 1)); k.put(c.v, c.f, 'Bone', stain)
    def teeth(k, z0, sgn, n, R_, y0, dy, miss=()):
        for i in range(n):
            if i in miss: continue
            t = (i - (n - 1) / 2) / ((n - 1) / 2); a = t * 1.12; p = P3(sin(a) * R_, y0 + dy * (1 - cos(a)), z0); mid = abs(t); w = .029 if mid < .35 else .024 if mid < .55 else .032; h = (.082 if mid < .6 else .062) * R.uniform(.88, 1.1); D, F = ico(2); v = D * P3(w, .026, h); v[:, :2] *= (1 - .3 * np.clip(-sgn * D[:, 2], -.2, 1) * -1)[:, None] ** (1 if mid < .6 else 0); v = v @ rotm((R.uniform(-4, 4), R.uniform(-5, 5), math.degrees(a))).T + p; k.put(out(v), F, 'Bone', np.clip(.72 + .25 * -sgn * D[:, 2] * -1 + R.uniform(-.15, .1), 0, 1))
    teeth(k, -.475, -1, 14, .178, -.505, .3, (11,))
    for i in range(5): t = i / 4; p = P3(0, -.62, 6.85) * (1 - t) + P3(0, -1.08, 7.35) * t; k.stone(p.tolist(), (.17, .16, .085), 30 + i, 'Bone', 2, (35, 0, 0), g=.3, b=0)
    # hood: heavy cloth with a pointed crown that hangs back
    face = -.74
    def shape(P, r):
        s = 1 + .42 * step(-.35, -1.15, P[:, 2]); x = np.abs(P[:, 0]) / s + .22; y = (P[:, 1] - .12) / s; z = P[:, 2] - .03; d = np.sqrt(x * x + (y * np.where(y < 0, .74, 1.0)) ** 2 + (z * np.where(z > 0, .9 + .28 * step(-.3, -.8, P[:, 1]), .62)) ** 2) - r; e = .98 - r; a = seg(P, (0, .12, .66), (0, .72, .74), .37 - e); b = seg(P, (0, .72, .74), (0, 1.2, .38), .22 - e); c = seg(P, (0, 1.2, .38), (0, 1.5, -.5), .08 - e * .75); return smin(smin(smin(d, a, .4), b, .32), c, .22)
    def pleat(P): a = np.arctan2(P[:, 0], -P[:, 1] + .4); W = .75 * perlin(P, .9, 8); k1 = np.abs(np.sin((P[:, 1] * 1.25 + np.abs(P[:, 0]) * .35 - P[:, 2] * .75 + W) * 5.2)); return .045 * k1 * step(-.72, -.3, P[:, 1]) * (.5 + step(-.2, .3, perlin(P, 1.2, 12))) + .06 * np.abs(np.sin(a * 6 + W * 2)) * step(-.3, -.9, P[:, 2]) + .02 * perlin(P, 3, 2)
    def hood(P): f = pleat(P); lip = np.exp(-((P[:, 1] - face) / .075) ** 2); o = shape(P, .985) - f - .035 * lip; i = shape(P, .9) - f * .6 + .02 * lip; d = np.maximum(o, -i); wob = .05 * perlin(P, 1.7, 5) + .025 * perlin(P, 6, 6); d = np.maximum(d, face + wob + .1 * np.abs(P[:, 0]) + .1 * step(.35, .8, P[:, 2]) - P[:, 1]); d = np.maximum(d, -1.12 + .1 * perlin(P, 2.2, 7) - P[:, 2]); return d, (np.abs(i) < np.abs(o)).astype(int)
    c = Carved((-1.45, -1.05, -1.3), (1.45, 1.65, 1.35), .031, hood, lambda P, d, i: d, 14000, 9); raw = c.v.copy(); mid = raw[c.f].mean(1); dark = (c.id == 1) & (mid[:, 1] > -.5); place(c, SK); g = np.clip(.12 + 5.5 * np.maximum(0, pleat(raw)) + .15 * perlin(raw, 2.5, 3) + .2 * np.exp(-((raw[:, 1] - face) / .1) ** 2), 0, 1)
    for m, s in (('Shroud', ~dark), ('Void', dark)): u, i = np.unique(c.f[s], return_inverse=True); k.put(c.v[u], i.reshape(-1, 3), m, g[u], .12 * step(-.6, -1.1, raw[u][:, 2]))
    # jaw
    j = part('Jaw', out((0, .02, -.17))[0], 'Hood', 6); JO = rotm((-7, 0, 0)); jp = P3(0, .02, -.17)
    def jaw(P):
        M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = seg(M, (.365, .02, -.18), (.335, .0, -.5), .05); d = smin(d, seg(M, (.36, -.12, -.24), (.33, -.06, -.5), .035), .08); d = smin(d, seg(M, (.335, -.0, -.52), (.2, -.33, -.62), .068), .07); d = smin(d, seg(M, (.2, -.33, -.62), (.07, -.47, -.645), .064), .07); d = smin(d, seg(M, (.0, -.48, -.7), (.09, -.47, -.695), .046), .06); d = smin(d, seg(M, (.0, -.47, -.61), (.17, -.35, -.58), .05), .04); return d + .012 * (1 - step(0, .02, np.abs(P[:, 0] - .02 * np.sin(P[:, 2] * 50)))) - .008 * fbm(P, 6, 3, 5) - .008 * np.cos(np.clip(P[:, 0], -.17, .17) * 78.5) * (P[:, 1] < -.25) * (P[:, 2] > -.62), np.zeros(len(P), int)
    c = Carved((-.5, -.62, -.82), (.5, .14, -.08), .0165, jaw, lambda P, d, i: d, 4000, 9); raw = c.v.copy(); c.v = (c.v - jp) @ JO.T + jp; place(c); j.put(c.v, c.f, 'Bone', np.clip(.62 + .3 * fbm(raw, 3, 3, 7) - .3 * step(-.3, .0, raw[:, 1]), 0, 1)); o = len(j.v); teeth(j, -.535, 1, 14, .168, -.49, .3, (3, 9)); inv = lambda p: (np.float32(p) - HEAD) @ TILT / (SK * 1.12) - P3(0, .02, 0); j.v[o:] = out((inv(j.v[o:]) - jp) @ JO.T + jp).tolist()
    e = part('Eyes', out((0, -.43, -.05))[0], 'Hood', 7)
    for s in (-1, 1):
        p = out((s * .172, -.435, -.055))[0]; e.ball(p.tolist(), .04, 'EyeGlow', 12, .9); a = np.arange(12) * T / 12; e.put(np.concatenate([[p], out(np.stack([s * .172 + np.cos(a) * .068, np.full(12, -.41), -.055 + np.sin(a) * .06], 1))]), [(0, i + 1, (i + 1) % 12 + 1) for i in range(12)], 'EyeGlow', np.concatenate([[.45], np.zeros(12)]), 0, False)
    return k

# ------------------------------------------------------------------ arms and hands
def bone(k, a, b, r, n=8, g=.6, ends=1.0): a, b = np.float32(a), np.float32(b); u = np.float32([0, .07, .2, .5, .8, .93, 1]); f = np.float32([.75, 1.32, .92, .68, .88, 1.28, .7]); f = 1 + (f - 1) * ends; k.tube((a + (b - a) * u[:, None]).tolist(), (f * r).tolist(), 'Bone', n, float(np.clip(g + k.q.uniform(-.15, .15), 0, 1)))
def hand(k, W, F, N, X, curls, s=1.0, spread=.13, thumb=(.5, .5, .35)):
    """W wrist, F the way the fingers point, N the way the palm looks, X towards the thumb; curls = 4 x 3 angles in degrees"""
    F, X = unit(F), unit(X); N = unit(N); W = np.float32(W); q = k.q; [k.stone((W + X * x + F * y + N * q.uniform(-.02, .02)).tolist(), (.062 * s,) * 3, 40 + i, 'Bone', 2, g=.45, b=0) for i, (x, y) in enumerate(((-.1 * s, .03), (-.03 * s, .0), (.05 * s, .02), (.11 * s, .06), (-.07 * s, .11), (.0, .12), (.07 * s, .12), (.02, .06)))]
    for i, (x, L, c) in enumerate(zip((.13, .045, -.045, -.13), (1.0, 1.1, 1.02, .82), curls)):
        a = W + X * x * .7 * s + F * .15 * s; d = unit(F + X * (x * 1.1)); b = a + d * .42 * s * (.96 + .04 * L); bone(k, a, b, .042 * s); f = unit(F + X * (x / .13 * spread)); ax = np.cross(f, N); t = 0
        for j, (l, r) in enumerate(((.33, .04), (.23, .035), (.2, .03))):
            t += math.radians(c[j]); e = f * cos(t) + N * sin(t); b2 = b + e * l * L * s
            if j < 2: bone(k, b, b2, r * s)
            else: k.tube([(b + e * l * L * s * u + N * 0).tolist() for u in (0, .1, .3, .65, 1)], [r * s * v for v in (.9, 1.3, .85, .62, .08)], 'Bone', 8, .75)
            b = b2
    a = W + X * .12 * s + F * .08 * s; d = unit(X * .8 + F * .62 + N * .3); b = a + d * .3 * s; bone(k, a, b, .044 * s); e = unit(X * thumb[0] + F * .8 + N * thumb[1]); b2 = b + e * .27 * s; bone(k, b, b2, .041 * s); e = unit(X * thumb[2] * .3 + F * .7 + N * thumb[1] * 1.6); k.tube([(b2 + e * .22 * s * u).tolist() for u in (0, .1, .3, .65, 1)], [.036 * s * v for v in (.9, 1.3, .85, .6, .08)], 'Bone', 8, .75)
def sleeve(k, P, r0, mouth, drop, seed=1):
    """wide cloth along the arm; it falls away from the hand"""
    n, w = 32, 60; C = bez(P, n); t, u, s = frames(C); a = np.arange(w) * T / w; v = np.linspace(0, 1, n); r = np.interp(v, [0, .07, .2, .35, .55, .8, 1], [r0 * .1, r0 * .6, r0 * .92, r0 * .92, r0 * 1.04, mouth * .85, mouth]); W = a[None] + .25 * perlin(np.stack([np.cos(a)[None].repeat(n, 0), np.sin(a)[None].repeat(n, 0), v[:, None].repeat(w, 1) * 2], -1).reshape(-1, 3), 1.2, seed).reshape(n, w); f = np.abs(np.cos(5 * W)) * .7 + .45 * np.abs(np.cos(8 * W + 1)); rr = r[:, None] * (1 + (.05 + .13 * v ** 2)[:, None] * (f - .6)) + .028 * np.abs(np.sin(v[:, None] * 21 + 1.4 * np.cos(a)[None])) * step(.9, .3, v)[:, None]
    up = np.cos(a); S = C[:, None] + u[:, None] * (up * 1)[None, :, None] * rr[..., None] + s[:, None] * (np.sin(a) * .8)[None, :, None] * rr[..., None]; low = np.clip(-S[..., 2] + C[:, None, 2], 0, None) / np.maximum(r[:, None], .1); fall = drop * (np.clip((v - .42) / .58, 0, 1) ** 1.6)[:, None] * np.clip(low, 0, 1.2) ** 1.4; S[..., 2] -= fall; rag = .1 * perlin(np.stack([np.cos(a), np.sin(a), a * 0], 1), 4, seed) + .09 * np.abs(((a * 17 / T) % 1) - .5); S[-1] += t[-1] * rag[:, None]; S[-1, :, 2] -= rag * low[-1] * 2.2; S[-2] += t[-1] * rag[:, None] * .5
    b = np.clip(fall / max(drop, .1), 0, 1) * .75; g = np.clip(.12 + .5 * f + .15 * perlin(S.reshape(-1, 3), 2.4, 6).reshape(n, w), 0, 1); grid(k, S, 'Shroud', g, b, wrap=True); I = C[:, None] + (S - C[:, None]) * .94; I[-1] = S[-1] - t[-1] * .02; grid(k, I[12:], 'Void', .1, b[12:], wrap=True, flip=True)
def make_arms():
    # open hand (its left): held out low, palm up
    S = P3(1.22, -.12, 6.72); E = P3(1.98, -.12, 5.35); W = P3(1.78, -1.75, 4.95); k = part('ArmL', S, seed=8); sleeve(k, [S + P3(-.2, 0, -.05), (S + E) / 2 + P3(.05, .1, -.05), E, E * .45 + W * .55 + P3(0, 0, .02)], .5, .62, 1.35, 3); [bone(k, E + o, W + o * .6, r, 10, .5) for o, r in ((P3(-.07, 0, .05), .062), (P3(.09, 0, -.03), .052))]
    hand(k, W, (-.12, -1, -.06), (0, -.06, 1), (1, -.12, 0), ((14, 16, 14), (20, 22, 18), (25, 28, 22), (32, 34, 26)), 1.5, .3, (.9, .25, .4))
    # the hand that holds the scythe
    S = P3(-1.22, -.12, 6.72); E = P3(-2.05, .0, 5.4); G = P3(-2.42, -1.75, 5.7); lean = unit((-.05, .035, 1)); s = 1.3; W = G - P3(-.05, -1, 0) * .5 * s - P3(1, 0, 0) * .17; k = part('ArmR', S, seed=9); sleeve(k, [S + P3(.2, 0, -.05), (S + E) / 2 + P3(-.05, .1, -.05), E, E * .42 + W * .58], .5, .62, 1.35, 5); [bone(k, E + o, W + o * .6, r, 10, .5) for o, r in ((P3(0, 0, .08), .062), (P3(0, 0, -.08), .052))]
    hand(k, W, (-.05, -1, 0), (1, -.05, 0), lean, ((42, 88, 62), (45, 90, 62), (47, 90, 62), (50, 90, 60)), s, .06, (.35, .75, .1)); scythe(k, G, lean); return
def scythe(k, G, up):
    """old carved shaft of 10 m, notched blade with nine signs"""
    R = k.r; q = k.q; base = G - up * (G[2] - .12) / up[2]; L = 9.9; n, w = 150, 14; v = np.linspace(0, 1, n); side = unit(np.cross(up, (0, 1, 0))); fw = np.cross(side, up); C = base + up * (v * L)[:, None] + side * (.05 * np.sin(v * 5) + .05 * perlin(np.stack([v * 5, v * 0, v * 0], 1), 1, 3))[:, None]; C -= (np.array([np.interp((G[2] - base[2]) / up[2] / L, v, C[:, i]) for i in range(3)]) - G) * np.exp(-((v * L - 5.6) / 2) ** 2)[:, None]; a = np.arange(w) * T / w; z = v * L; r = .088 + .012 * perlin(np.stack([z, z * 0, z * 0], 1), .9, 5)
    cut = ((z > 1.0) & (z < 3.4)) | ((z > 6.6) & (z < 8.9)); tw = .15 * np.abs(np.sin((a[None] - z[:, None] * 3.2) * 1.5)) ** .6 * cut[:, None] + .08 * np.maximum(0, perlin(np.stack([np.cos(a)[None].repeat(n, 0) * 2, np.sin(a)[None].repeat(n, 0) * 2, z[:, None].repeat(w, 1) * .8], -1).reshape(-1, 3), 1.2, 4).reshape(n, w)); rr = r[:, None] * (1.05 - tw * 1.6); S = C[:, None] + (side * np.cos(a)[:, None] + fw * np.sin(a)[:, None])[None] * rr[..., None]; grid(k, S, 'Wood', np.clip(.75 - 3.2 * tw + .2 * perlin(S.reshape(-1, 3), (6, 6, .8), 2).reshape(n, w), 0, 1), wrap=True, flip=True)
    M = np.stack([side, fw, up], 1); at = lambda h: np.array([np.interp(h, z, C[:, i]) for i in range(3)])
    def ring(h, prf, m, g=.6, n=16): o = len(k.v); k.lathe(prf, (0, 0, 0), m, n, g); c = at(h); k.v[o:] = [(M @ np.float32(p) + c).tolist() for p in k.v[o:]]
    ring(0, [(0, -.12), (.03, .0), (.07, .1), (.115, .16), (.115, .42), (.095, .46)], 'Iron', .6)
    for h in (.95, 3.45, 4.7, 6.55, 8.95): ring(h, [(.09, -.07), (.125, -.055), (.135, 0), (.125, .055), (.09, .07)], 'Silver', .7)
    t = np.linspace(0, 1, 150); H = 4.85 + 1.55 * t; c = np.stack([at(h) for h in H]); ph = t * T * 17; k.tube((c + (side * np.cos(ph)[:, None] + fw * np.sin(ph)[:, None]) * .1).tolist(), .03, 'Rope', 5, .4)   # grip
    for i in range(3): p = at(4.72 - .0 * i); d = side * R.uniform(-.1, .1) + fw * -.1; k.tube([(p + d).tolist(), (p + d * 1.6 - up * .35).tolist(), (p + d * 1.3 - up * R.uniform(.7, 1.0)).tolist()], [.02, .018, .008], 'Rope', 4, .5, [0] * 4 + [.2] * 4 + [.5] * 4)
    # blade
    out_ = unit(side - fw * .3); out_ = unit(out_ - up * (out_ @ up)); nrm = np.cross(out_, up); top = at(9.45); m = 130; u = np.linspace(0, 1, m); ang = np.linspace(.28, -1.12, m); st = 3.75 / m; line = np.cumsum(np.stack([np.cos(ang) * st, np.sin(ang) * st], 1), 0) - P3(.25, .0, 0)[:2]; wide = .76 * (1 - u) ** .62 * (1 - .32 * np.exp(-(u / .07) ** 2)) + .004; nor = np.stack([-np.sin(ang), np.cos(ang)], 1); nick = np.zeros(m)
    for _ in range(13): c0 = R.uniform(.08, .92); ww = R.uniform(.006, .016); nick = np.maximum(nick, R.uniform(.04, .15) * np.maximum(0, 1 - np.abs(u - c0) / ww))
    B = lambda x, y=0: top + out_ * x[..., None] + up * y[..., None]; V_ = np.float32([0, .06, .16, .2, .5, .76, .84, 1]); th = np.float32([.05, .062, .055, .03, .026, .022, .012, .0015]); rows = []
    for sd in (1, -1):
        X = line[:, None, 0] - nor[:, None, 0] * wide[:, None] * V_[None] * (1 - nick[:, None] * V_[None] ** 6); Y = line[:, None, 1] - nor[:, None, 1] * wide[:, None] * V_[None] * (1 - nick[:, None] * V_[None] ** 6); Sg = B(X, Y) + nrm * (sd * th[None] * (1 - .75 * u[:, None]))[..., None]; g = np.clip(np.float32([.45, .6, .5, .25, .5, .6, 1, 1])[None] + .16 * perlin(Sg.reshape(-1, 3), 5, 3).reshape(m, 8), 0, 1); grid(k, Sg, 'Silver', g, flip=sd < 0)
        rows.append(Sg)
    grid(k, np.stack([rows[0][:, 0], rows[1][:, 0]], 1), 'Silver', .4); grid(k, np.stack([rows[0][0], rows[1][0]], 1), 'Silver', .3); grid(k, np.stack([rows[0][-1], rows[1][-1]], 1), 'Silver', .3)
    def on(uu, vv, sd): i = np.clip(np.asarray(uu) * (m - 1), 0, m - 1.01); j = i.astype(int); f = (i - j); lx = line[j] * (1 - f)[:, None] + line[j + 1] * f[:, None]; nx = nor[j]; ww = np.interp(uu, u, wide); p = lx - nx * (ww * vv)[:, None]; return B(p[:, 0], p[:, 1]) + nrm * (sd * (np.interp(vv, V_, th) * (1 - .75 * uu) + .003))[:, None]
    for sd in (1, -1):
        x = np.linspace(.05, .9, 60); [k.tube(on(x, np.full(60, y), sd).tolist(), .007, 'Iron', 4, .1) for y in (.26, .7)]
        for i in range(9):   # nine signs, the ninth is left empty
            c0 = .1 + .078 * i; hh = .16; sx = .02
            for st_ in ([[(-1, -1), (-1, 1)], [(-1, 1), (1, -.2)]], [[(0, -1), (0, 1)], [(-1, .3), (1, .3)]], [[(-1, -1), (0, 1), (1, -1)]], [[(-1, 1), (1, 1), (-1, -1), (1, -1)]], [[(0, -1), (0, 1)], [(0, 0), (1, 1)], [(0, 0), (-1, 1)]], [[(-1, -.6), (1, .6)], [(-1, .6), (1, -.6)]], [[(-1, 0), (0, 1), (1, 0), (0, -1), (-1, 0)]], [[(-1, -1), (-1, 1), (1, 1), (1, -1)]], [[(-1, 0), (-.5, .8), (.5, .8), (1, 0), (.5, -.8), (-.5, -.8), (-1, 0)]])[i]: pa = np.float32(st_); k.tube(on(c0 + pa[:, 0] * sx, .48 + pa[:, 1] * hh, sd).tolist(), .013, 'Iron', 4, .1)
    # where shaft and blade meet: iron socket, wedge, a small lantern-like finial
    ring(9.45, [(.1, -.42), (.15, -.38), (.17, -.2), (.2, 0), (.17, .2), (.15, .36), (.1, .42)], 'Iron', .5, 18); [ring(9.45 + h, [(.15, -.03), (.2, 0), (.15, .03)], 'Silver', .8) for h in (-.4, .38)]; ring(9.9, [(.09, -.02), (.12, .04), (.05, .1), (.09, .2), (.07, .32), (.0, .55)], 'Silver', .7)
    for s in (-1, 1): p = top + nrm * s * .13; [k.ball((p + out_ * x + up * (.05 + .04 * x)).tolist(), .045, 'Iron', 8, .8) for x in (.12, .3)]

# ------------------------------------------------------------------ nine lanterns, loose strips
def make_lanterns():
    k = part('Lanterns', (0, .2, 4.35), seed=10); e = part('LanternGlow', (0, .2, 4.35), 'Lanterns', 11); R = k.r
    A = (-.1, -.42, -.74, -1.02, -1.42, -1.98, -2.62, -2.98, .3); H = (3.05, 2.35, 3.2, 2.2, 2.95, 2.05, 2.3, 3.2, 2.5)
    for i, (a, h) in enumerate(zip(A, H)):
        lit = i != 4; s = R.uniform(.92, 1.12) * 1.18; c = robe(a, h, .3)[0]; low = robe(a, max(h - .35, .5), .22)[0]; c[:2] = np.where(np.abs(low[:2]) > np.abs(c[:2]), low[:2], c[:2]); zz = np.linspace(4.3, h + .42 * s, 7); P = robe(np.full(7, a), zz, .12)[0]; P[-1] = c + P3(0, 0, .42 * s); P[-2] = (P[-2] + P[-1]) / 2 + P3(0, 0, .1); chain(k, P, .014, 'Iron', .115); hex_ = np.arange(6) * T / 6 + R.uniform(0, 1); r = .15 * s; g = .6 if lit else .1
        k.lathe([(0, -.3 * s), (.1 * s, -.3 * s), (.19 * s, -.27 * s), (.19 * s, -.235 * s), (.0, -.23 * s)], c.tolist(), 'Iron', 12, g, smooth=False); k.lathe([(.0, .15 * s), (.2 * s, .14 * s), (.2 * s, .17 * s), (.1 * s, .28 * s), (.045 * s, .31 * s), (.055 * s, .35 * s), (0, .37 * s)], c.tolist(), 'Iron', 12, g, smooth=False); k.torus((c + P3(0, 0, .4 * s)).tolist(), .045 * s, .014, 'Iron', 12, 5, .6)
        for t in hex_: d = P3(cos(t), sin(t), 0) * r; k.tube([(c + d + P3(0, 0, -.24 * s)).tolist(), (c + d * 1.1 + P3(0, 0, -.05 * s)).tolist(), (c + d + P3(0, 0, .15 * s)).tolist()], .014 * s, 'Iron', 4, g)
        k.torus((c - P3(0, 0, .05 * s)).tolist(), r * 1.1, .009, 'Iron', 18, 4, g, 'Z'); hc = (.2 if lit else .07) * s; k.lathe([(.075 * s, -.23 * s), (.068 * s, -.23 * s + hc * .8), (.055 * s, -.23 * s + hc), (0, -.235 * s + hc)], c.tolist(), 'Wax', 11, .8, wob=lambda t, z: 1 + .08 * sin(t * 4 + i)); top = c + P3(0, 0, -.235 * s + hc)
        if lit:
            f = np.linspace(0, 1, 7); e.tube([(top + P3(.012 * sin(x * 5 + i), .008 * sin(x * 4), .005 + .2 * s * x)).tolist() for x in f], [max(.004, .052 * s * sin(pi * min(1, x ** .6 * .97 + .03))) for x in f], 'Fire', 8, .4 + .06 * (i % 5)); p = np.stack([c + P3(cos(t), sin(t), 0) * r * .93 + P3(0, 0, z * s) for z in (-.23, -.05, .14) for t in hex_]).reshape(3, 6, 3); grid(e, p[:, [0, 1, 2, 3, 4, 5]], 'Glass', np.repeat([.06, .2, .02], 6), wrap=True)
        else: k.tube([top.tolist(), (top + P3(.01, 0, .035)).tolist(), (top + P3(.03, 0, .05)).tolist()], .006, 'Iron', 4, 0); p = [c + P3(cos(t), sin(t), 0) * r * .93 for t in hex_[:3]]; k.put(np.stack([p[0] + P3(0, 0, -.23 * s), p[1] + P3(0, 0, -.23 * s), p[1] + P3(0, 0, .02), p[0] + P3(0, 0, .12 * s), p[2] + P3(0, 0, -.23 * s), p[2] + P3(0, 0, -.12)]), [(0, 1, 2), (0, 2, 3), (1, 4, 5), (1, 5, 2)], 'Void', .8, 0, False)
def make_shreds():
    A = (-2.75, -2.2, -1.75, -1.2, -.72, -.15, .55, 1.25, 2.0, 2.65)
    for i, a in enumerate(A):
        rr = random.Random(40 + i); zt = rr.uniform(1.5, 2.15); L = min(zt - .1, rr.uniform(1.25, 1.95)); top = robe(a, zt, .05)[0]; k = part(f'Shred_{i + 1}', top, seed=50 + i); n, w = 22, 8; t = np.linspace(0, 1, n); z = zt - L * t; W = rr.uniform(.2, .34) * (1 - .55 * t ** 1.5); x = np.linspace(-1, 1, w); M = robe(np.full(n, a), z, .06)[0]; sd = P3(-sin(a), cos(a), 0); o = P3(cos(a), sin(a), 0); ph = rr.uniform(0, 6); edge = 1 + .28 * perlin(np.stack([t * 9, t * 0 + i, t * 0], 1), 1, 3)[:, None] * np.abs(x)[None]; S = M[:, None] + sd * (x[None] * W[:, None] * edge + .1 * np.sin(t * 4 + ph)[:, None] * t[:, None])[..., None] + o * (.05 * np.abs(np.cos(x * 4 + ph))[None] * (1 + t)[:, None] + .1 * t[:, None] * np.sin(t * 7 + ph)[:, None] + .02)[..., None]; S[-1, :, 2] += .24 * (perlin(np.stack([x * 4, x * 0 + i, x * 0], 1), 1, 5)) + .1 * (np.arange(w) % 2); S[..., 2] = np.maximum(S[..., 2], .06); f = np.abs(np.cos(x * 4 + ph)); grid(k, S, 'Shroud', np.clip(.15 + .45 * f[None] + .2 * perlin(S.reshape(-1, 3), 3, 2).reshape(n, w) + .15 * t[:, None], 0, 1), t[:, None].repeat(w, 1) ** 1.4, flip=True)

# ------------------------------------------------------------------ bake, export, pictures
def finish_all():
    t0 = time.time(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; glow = ('Eyes', 'LanternGlow')
    try: pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)
    root = bpy.data.objects.new('Reaper', None); sc.collection.objects.link(root); obj = {'Reaper': root}; tri = {}
    for n, k in PARTS.items(): tri[n] = sum(len(f) - 2 for f in k.f); k.world = np.array([list(p) for p in k.v], np.float32); k.v = (k.world - k.pivot).tolist(); o = build(n, k, 'reaper'); o.location = k.pivot.tolist(); obj[n] = o; o.hide_render = n in glow
    bpy.context.view_layer.update()
    if not DRAFT:
        w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = 1.6; sc.cycles.samples = 48; sc.render.bake.target = 'VERTEX_COLORS'
    for n, k in PARTS.items():
        o = obj[n]; c = len(k.v); ao = np.ones(c, np.float32)
        if not DRAFT and n not in glow: bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='AO'); a = np.empty(c * 4, np.float32); o.data.color_attributes['Col'].data.foreach_get('color', a); ao = a.reshape(-1, 4)[:, 0]
        if hasattr(k, 'gloom'): i, d = k.gloom; ao[i:i + len(d)] *= d   # eye holes and nose stay dark in any light
        leafy = np.zeros(c, bool); [leafy.__setitem__(list(f), True) for f, m in zip(k.f, k.m) if k.mats[m] in ('Shroud', 'Paper')]; ao = np.where(leafy, np.maximum(ao, .1), ao); paint(o, k, ao)
    for n, k in PARTS.items(): o = obj[n]; o.hide_render = False; o.parent = obj[k.parent]; o.location = (k.pivot - (PARTS[k.parent].pivot if k.parent in PARTS else 0)).tolist()
    bpy.context.view_layer.update(); os.makedirs(OUT, exist_ok=True); os.makedirs(PICS, exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obj.values()]; bpy.context.view_layer.objects.active = root
    # the exporter's own 'bake_space_transform' puts children of children in the wrong place: turn z-up into y-up here and export as it is
    Y = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); turn = lambda m: [(o.type == 'MESH' and o.data.transform(m), setattr(o, 'location', m @ o.location)) for o in obj.values()]; turn(Y); bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'reaper.fbx'), use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH', 'EMPTY'}, colors_type='LINEAR', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', use_space_transform=False, bake_space_transform=False); turn(Y.inverted()); bpy.context.view_layer.update()
    P = np.concatenate([k.world for k in PARTS.values()]); print('REAPER', sum(tri.values()), 'triangles', tri); print('REAPER from', P.min(0).round(2), 'to', P.max(0).round(2), 'hood top', PARTS['Hood'].world[:, 2].max().round(2)); [print('REAPER pivot', n, k.pivot.round(2), 'under', k.parent, k.mats) for n, k in PARTS.items() if not n.startswith('Shred') or n == 'Shred_1']
    for s in SHOTS if SHOTS is not None else ('front', 'side', 'game', 'face'): snap(s, P)
    print(f'REAPER done in {time.time() - t0:.0f} s')
def snap(kind, P):
    sc = bpy.context.scene; tmp = []
    def link(x): sc.collection.objects.link(x); tmp.append(x); return x
    def light(t, e, c, at=(0, 0, 9), rot_=(0, 0, 0), size=.03): d = bpy.data.lights.new('l', t); d.energy = e; d.color = c; x = link(bpy.data.objects.new('l', d)); x.location = at; x.rotation_euler = [math.radians(a) for a in rot_]; (setattr(d, 'angle', size) if t == 'SUN' else setattr(d, 'shadow_soft_size', size))
    def plain(c): m = bpy.data.materials.new('p'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = .9; return m
    me = bpy.data.meshes.new('g'); me.from_pydata([(-90, -90, 0), (90, -90, 0), (90, 90, 0), (-90, 90, 0)], [], [(0, 1, 2, 3)]); me.materials.append(plain((.2, .175, .14))); link(bpy.data.objects.new('g', me)); h = Kit(1); h.ball((3.1, -2.6, 1.62), .2, 'Clay', 12, .9); h.tube([(3.1, -2.6, 0), (3.1, -2.6, .9), (3.1, -2.6, 1.35)], [.18, .26, .2], 'Clay', 12, .5); hb = build('human', h, 'x'); paint(hb, h, np.ones(len(h.v))); tmp.append(hb)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value = (.35, .42, .55, 1); bg.inputs[1].default_value = .55; light('SUN', 3.6, (1, .86, .68), rot_=(48, 0, -38)); [light('POINT', 14, (1, .55, .2), (robe(a, z, .75)[0]).tolist(), size=.2) for a, z in ((-.5, 2.5), (-1.5, 2.6), (-2.5, 2.3))]
    cd = bpy.data.cameras.new('c'); cam = link(bpy.data.objects.new('c', cd)); sc.camera = cam; cd.clip_end = 300; pitch, yaw, dist, look, fov = dict(front=(4, 0, 30, (-1.6, 0, 5.1), 24), side=(4, 78, 30, (-.6, -.3, 5.1), 24), game=(42, 22, 33, (-1.6, -.2, 4.9), 24), face=(42, 10, 9.5, (0, -1.4, 7.6), 24))[kind]; cd.angle = math.radians(fov); e = Euler((math.radians(90 - pitch), 0, math.radians(yaw))); cam.rotation_euler = e; cam.location = V(look) + e.to_matrix() @ V((0, 0, dist)); sc.render.resolution_x, sc.render.resolution_y = 900, 900
    p = os.path.join(PICS, f'reaper_{kind}.png'); sc.cycles.samples = 40; sc.cycles.max_bounces = 4; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = 0; sc.render.filepath = p; bpy.ops.render.render(write_still=True); bloom(p, .8, False); [bpy.data.objects.remove(x) for x in tmp]

bpy.ops.wm.read_factory_settings(use_empty=True)
try: make_robe(); make_head(); make_arms(); make_lanterns(); make_shreds(); finish_all()
except Exception: import traceback; print('REAPER FAILED'); traceback.print_exc()
