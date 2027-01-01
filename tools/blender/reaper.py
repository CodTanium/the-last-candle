"""The 9th Messenger: a small, happy reaper beside the great candle (Blender 5.3, no window).
  blender -b -P tools/blender/reaper.py -- [--draft] [--shots=front,side,game,face]
Out: src/game/Assets/Game/Models/Reaper/reaper.fbx, pictures in src/game/Temp/reaper.
Uses the kit of tools/blender/portals.py (which uses ruins.py). No textures; colour R = shade in corners (baked), G = shade, B = wind to the hem.
Drawn 9 m high (easy numbers) and put down at a quarter of that in PortalBuilder.Ninth. Front looks to -Y, stands on z = 0. No skeleton: every moving part is its own object with its origin on the point it turns round, under the empty 'Reaper'.
Made for children: big head, big shining eyes, a smile with four small teeth, warm cheeks, a scarf, flowers, slippers. Our own design: own work, free to share."""
import os
_src = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'portals.py')
exec(compile(open(_src, encoding='utf-8').read().split('\nnames = [')[0], 'portals.py', 'exec'), globals())
OUT = os.path.join(ROOT, 'src', 'game', 'Assets', 'Game', 'Models', 'Reaper'); PICS = os.path.join(ROOT, 'src', 'game', 'Temp', 'reaper')
_c = lambda a, b, sm=.1, me=0, gl=0: (a, b, None, 1, 0, sm, me, gl, 0)
MAT.update(Shroud=_c((.02, .02, .03), (.15, .145, .19), .12), EyeGlow=_c((.1, .75, 1), (.6, .95, 1), 0, 0, 2.2), Rope=_c((.2, .14, .08), (.5, .38, .22)), Bone=_c((.66, .58, .44), (.92, .86, .72), .3), Paper=_c((.55, .43, .26), (.9, .8, .6)), Iron=_c((.05, .048, .05), (.2, .19, .19), .45, .6), Glass=_c((.75, .3, .06), (1, .72, .3), 0, 0, 1.25), SealWax=_c((.26, .015, .012), (.6, .05, .03), .6),
    Plum=_c((.14, .03, .16), (.32, .07, .34)), Saffron=_c((.62, .28, .04), (.9, .5, .1)), Teal=_c((.02, .2, .2), (.06, .44, .43)), Cream=_c((.8, .72, .58), (1, .96, .84)), Swan=_c((.8, .8, .82), (1, 1, .98), .3), EnamelRed=_c((.2, .015, .02), (.4, .035, .04), .5), Leather=_c((.14, .07, .03), (.3, .15, .07), .3), Coal=_c((.01, .01, .014), (.045, .045, .055), .8), Coral=_c((.62, .1, .1), (.95, .36, .25), .25), JPink=_c((.66, .06, .3), (1, .48, .68), .3), Petal=_c((.8, .5, .05), (1, .82, .2), .3), Rose=_c((.5, .02, .1), (.95, .2, .34), .25), SkyBlue=_c((.06, .2, .45), (.16, .42, .74), .3), MoonGlow=_c((.5, .8, 1), (.75, .95, 1), 0, 0, 1.6), Green=_c((.14, .28, .05), (.32, .52, .14)), Emerald=_c((.04, .6, .3), (.32, .92, .55), .9, 0, .4))
PARTS = {}
def part(name, pivot, parent='Reaper', seed=1): k = Kit(seed); k.pivot = np.float32(pivot); k.parent = parent; PARTS[name] = k; return k
P3 = lambda *a: np.float32(a)
def bez(P, n):
    """soft line through points (Catmull-Rom)"""
    P = np.float32(P); Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); t = np.linspace(0, len(P) - 1, n); i = np.minimum(t.astype(int), len(P) - 2); u = (t - i)[:, None]; a, b, c, d = Q[i], Q[i + 1], Q[i + 2], Q[i + 3]; return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)
def rot(axis, a): c, s = cos(a), sin(a); x, y, z = unit(axis); return np.float32([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])
def frames(P): t = unit(np.gradient(P, axis=0)); u = np.float32((0, 0, 1)) - t * t[:, 2:]; s = np.linalg.norm(u, axis=1); u = np.where((s < .25)[:, None], np.cross(t, (1, 0, 0)), u); u = unit(u); return t, u, np.cross(t, u)


# ------------------------------------------------------------------ small things
def frame(n): n = unit(n); x = unit(np.cross((0, 0, 1), n)) if abs(n[2]) < .97 else P3(1, 0, 0); return x, np.cross(n, x), n
def shape2(k, p, n, xy, h, m, g=.6, turn=0.0):
    """a flat figure with a soft middle: xy = outline round (0, 0)"""
    x, y, n = frame(n); c, s = cos(turn), sin(turn); q = np.float32(xy); q = np.stack([q[:, 0] * c - q[:, 1] * s, q[:, 0] * s + q[:, 1] * c], 1); w = len(q); p = P3(*p); ring = lambda f, z: p + (x * q[:, :1] + y * q[:, 1:]) * f + n * z; grid(k, np.stack([ring(1, -h * .3), ring(1, h * .4), ring(.8, h), ring(.02, h * 1.3)]), m, np.repeat([.3, g, g + .2, g + .3], w), wrap=True)
def star(k, p, n, r, m='Gold', h=.03, turn=0.0, pt=5): shape2(k, p, n, [(sin(i * pi / pt) * (r if i % 2 == 0 else r * .48) * -1, cos(i * pi / pt) * (r if i % 2 == 0 else r * .48)) for i in range(pt * 2)], h, m, .6, turn)
def heart(k, p, n, r, m='Rose', h=.04): t = np.arange(22) * T / 22; shape2(k, p, n, np.stack([-np.sin(t) ** 3, (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 16], 1) * r, h, m)
def moon(k, p, n, r, m='Gold', h=.03): a = np.linspace(.6, T - .6, 16); b = np.linspace(T - .75, .75, 12); shape2(k, p, n, np.concatenate([np.stack([np.cos(a), np.sin(a)], 1) * r - (r * .55, 0), np.stack([np.cos(b) * .72 + .28, np.sin(b) * .72], 1) * r - (r * .55, 0)]), h, m)
def flower(k, p, n, r, m='Swan', mid='Petal', pt=7):
    x, y, n = frame(n); p = P3(*p); a0 = k.r.uniform(0, 1)
    for i in range(pt): a = a0 + i * T / pt; d = x * cos(a) + y * sin(a); D, F = ico(1); v = D * P3(r * .62, r * .36, r * .13); k.put(p + d * r * .62 + n * r * .1 + v[:, :1] * d + v[:, 1:2] * np.cross(n, d) + v[:, 2:] * n + n * (np.maximum(0, v[:, :1] / r) ** 2 * r * .35), F, m, .55 + .3 * (i % 2))
    k.ball((p + n * r * .16).tolist(), r * .30, mid, 8, .7)
def leaf(k, p, d, n, L, m='Green'):
    d = unit(d); s = unit(np.cross(n, d)); u = np.linspace(0, 1, 6); w = np.sin(u * pi) ** .8 * L * .3; C = P3(*p) + d * (u * L)[:, None] + unit(n) * (np.sin(u * pi) * L * .18)[:, None]; S = np.stack([C - s * w[:, None] + unit(n) * w[:, None] * .4, C, C + s * w[:, None] + unit(n) * w[:, None] * .4], 1); grid(k, S, m, np.tile([.7, .25, .8], 6)); grid(k, S - unit(n) * .01, m, .2, flip=True)
def bell(k, p, r): k.lathe([(0, r * 1.05), (r * .35, r * .95), (r * .75, r * .6), (r, 0), (r * .8, -r * .65), (r * .3, -r * .98), (0, -r)], list(map(float, p)), 'Gold', 12, .6); k.torus(list(map(float, P3(*p) + P3(0, 0, r * 1.15))), r * .22, r * .08, 'Gold', 10, 5, .7); k.torus(list(map(float, p)), r * 1.0, r * .09, 'Gold', 14, 5, .9, 'Z'); k.ball((float(p[0]), float(p[1]) - r * .8, float(p[2]) - r * .45), r * .16, 'Coal', 6, .2)
def stitches(k, P, m='Cream', r=.016, on=.6):
    """a row of stitches along points"""
    P = np.float32(P)
    for a, b in zip(P[:-1], P[1:]): k.tube([(a + (b - a) * u).tolist() for u in (.5 - on / 2, .5, .5 + on / 2)], r, m, 4, .7)

# ------------------------------------------------------------------ the robe as a formula, so everything can lie on it
_z = np.float32([.0, .5, 1.2, 2.0, 3.0, 3.8, 4.4, 4.9]); _rx = np.float32([2.12, 2.06, 1.95, 1.78, 1.50, 1.24, 1.02, .72]); _ry = np.float32([1.9, 1.86, 1.76, 1.6, 1.36, 1.12, .92, .66])
def prof(z, y): z = np.asarray(z, np.float32); return sum(np.interp(z + d, _z, y) for d in (-.22, -.1, 0, .1, .22)) / 5
def folds(a, z): w = a + .12 * np.sin(z * 1.3 + 2 * a); d = np.interp(z, [0, 1.5, 3.2, 4.4], [.085, .06, .03, .01]); f = np.abs(np.cos(6 * w + .8)) * .8 + .4 * np.abs(np.cos(11 * w + 2)); return d * (f - .8), np.clip(f / 1.2, 0, 1)
def robe(a, z, off=0.0): a, z = np.broadcast_arrays(np.asarray(a, np.float32), np.asarray(z, np.float32)); f, r = folds(a, z); return np.stack([np.cos(a) * (prof(z, _rx) * (1 + f) + off), np.sin(a) * (prof(z, _ry) * (1 + f) + off), z], -1), r
def onrobe(a, z, off=.03): a, z = float(a), float(z); p = robe(a, z, off)[0]; u = robe(a + .02, z, off)[0] - robe(a - .02, z, off)[0]; w = robe(a, z + .03, off)[0] - robe(a, z - .03, off)[0]; return p, unit(np.cross(u, w))
def patch(k, a, z, w, h, m, seed):
    """a square of other cloth, sewn on by hand"""
    n = 7; r = random.Random(seed); t = r.uniform(-.25, .25); u, v = np.meshgrid(np.linspace(-1, 1, n), np.linspace(-1, 1, n), indexing='ij'); aa = a + (u * w * cos(t) - v * h * sin(t)) / 1.9; zz = z + u * w * sin(t) + v * h * cos(t); S = robe(aa, zz, .045)[0]; S[0] -= (S[0] - robe(aa, zz, -.01)[0][0]); S[-1] = robe(aa, zz, -.01)[0][-1]; S[:, 0] = robe(aa, zz, -.01)[0][:, 0]; S[:, -1] = robe(aa, zz, -.01)[0][:, -1]; f, g = folds(aa, zz); grid(k, S, m, np.clip(.35 + .4 * g + .1 * ((np.arange(n)[:, None] + np.arange(n)[None]) % 2), 0, 1), flip=True); 
    e = [(-1, x) for x in np.linspace(-1, 1, 6)] + [(x, 1) for x in np.linspace(-1, 1, 6)[1:]] + [(1, x) for x in np.linspace(1, -1, 6)[1:]] + [(x, -1) for x in np.linspace(1, -1, 6)[1:]]
    for x, y in e:
        L = [robe(a + (x * q * w * cos(t) - y * q * h * sin(t)) / 1.9, z + x * q * w * sin(t) + y * q * h * cos(t), .06)[0] for q in (.86, 1.0, 1.14)]; k.tube([p.tolist() for p in L], .018, 'Cream', 4, .7)

def make_robe():
    k = part('Robe', (0, 0, 0), seed=3); R = k.r; n = 220; a = np.arange(n) * T / n
    hem = .30 + .14 * np.abs(np.cos(a * 9)) ** .7; Z = 4.95 + (hem[None] - 4.95) * np.linspace(0, 1, 60)[:, None]; S, r = robe(a[None], Z); t = np.clip((4 - Z) / 4, 0, 1); S[..., 1] += .35 * t ** 3 * np.maximum(0, np.sin(a))[None]; fine = perlin(S.reshape(-1, 3), 2.6, 9).reshape(r.shape); grid(k, S, 'Shroud', np.clip(.22 + .55 * r + .2 * fine, 0, 1), .5 * t ** 2, wrap=True, flip=True)
    I = S * P3(.95, .95, 1); grid(k, I[24:], 'Plum', .35, .4 * t[24:] ** 2, wrap=True)
    E = S[-1] + P3(0, 0, .02); k.tube(np.concatenate([E, E[:1]]).tolist(), .05, 'Gold', 6, .6, .5)                                                                  # gold cord on the scallops
    L = robe(a, hem + .34, .02)[0]; L[:, 1] += .30 * np.maximum(0, np.sin(a)); k.tube(np.concatenate([L, L[:1]]).tolist(), .022, 'Gold', 5, .6, .45)
    for i in range(18):                                                                                                                                       # sun, moon and stars between the cords
        x = (i + .5) * T / 18; p, nn = onrobe(x, .50 + .1 * (i % 2), .05); p[1] += .30 * max(0, sin(x)); (moon if i % 3 == 0 else star)(k, p, nn, .15 if i % 3 == 0 else .13, 'Gold' if i % 3 else 'Silver')
    for i in range(34): x = i * 2.39996; z = 1.0 + 2.5 * ((i * .618) % 1); p, nn = onrobe(x, z, .03); star(k, p, nn, R.uniform(.045, .085), 'Silver' if i % 3 else 'Gold', .02, R.uniform(0, 1), 5 if i % 2 else 4)
    for i, (x, z, w, h, m) in enumerate(((-2.25, 1.35, .34, .30, 'Plum'), (-.75, 1.05, .30, .34, 'Teal'), (.55, 1.7, .36, .3, 'Saffron'), (2.3, 1.3, .36, .36, 'EnamelRed'), (-1.75, 2.35, .20, .19, 'Saffron'))): patch(k, x, z, w, h, m, i)
    p, nn = onrobe(-.75, 1.05, .085); heart(k, p, nn, .17, 'Rose')
    # belt with a moon buckle
    A = np.linspace(0, T, 90); b0 = robe(A, 2.92, .02)[0]; S = np.stack([robe(A, z, o)[0] for z, o in ((2.76, .0), (2.77, .07), (2.92, .09), (3.07, .07), (3.08, .0))]); grid(k, S, 'Leather', np.repeat([.2, .8, .5, .8, .2], 90), flip=False); [stitches(k, robe(np.linspace(0, T, 71), z, .085)[0], 'Saffron', .012) for z in (2.81, 3.03)]
    c, nn = onrobe(-pi / 2, 2.92, .1); disc(k, c, nn, .30, .07, 'Gold'); moon(k, c + nn * .08 + P3(.03, 0, 0), nn, .19, 'Silver', .04); star(k, c + nn * .08 + P3(.09, 0, .02), nn, .07, 'Petal', .04)
    # three wooden toggles on the front
    for i, z in enumerate((2.45, 2.05, 1.65)): p, nn = onrobe(-pi / 2 + .02, z, .06); k.tube([(p + P3(x, 0, 0)).tolist() for x in (-.13, -.08, .08, .13)], [.03, .05, .05, .03], 'Wood', 9, .7); [k.torus((p + P3(s * .2, .02, 0)).tolist(), .09, .016, 'Gold', 14, 5, .6) for s in (-1, 1)]
    # short cape with a scalloped, golden edge and bells
    n = 180; a = np.arange(n) * T / n; u = np.linspace(0, 1, 18)
    def cape(uu, aa, off=0.0): x = np.interp(uu, (0, .25, .5, .75, 1), (.78, 1.18, 1.46, 1.66, 1.80)); z = np.interp(uu, (0, .25, .5, .75, 1), (4.95, 4.72, 4.36, 3.94, 3.52)); f = np.abs(np.cos(7 * aa + .4)); d = 1 + .07 * uu ** 1.5 * (f - .5); return np.stack([np.cos(aa) * (x * d + off), np.sin(aa) * (x * .92 * d + off), z], -1), f
    drop = .86 + .14 * np.abs(np.sin(a * 6)) ** .7; U = u[:, None] * drop[None]; S, f = cape(U, a[None].repeat(18, 0)); grid(k, S, 'Shroud', np.clip(.3 + .45 * f + .15 * perlin(S.reshape(-1, 3), 2.5, 4).reshape(f.shape), 0, 1), .2 * U ** 3, wrap=True, flip=True); S2, _ = cape(U * .99, a[None].repeat(18, 0), -.05); grid(k, S2[6:], 'Plum', .5, .2, wrap=True)
    E = cape(drop, a, .015)[0]; k.tube(np.concatenate([E, E[:1]]).tolist(), .045, 'Gold', 6, .6, .2); E = cape(drop * .90, a, .02)[0]; k.tube(np.concatenate([E, E[:1]]).tolist(), .018, 'Gold', 4, .6, .15)
    for i in range(12):
        x = (i + .5) * T / 12; p = cape(np.float32(1), np.float32(x), .02)[0]; bell(k, p - P3(0, 0, .12), .085); q, _ = cape(np.float32(.68), np.float32(x), .03); star(k, q, unit(q * P3(1, 1, 0) + P3(0, 0, .9)), .11, 'Silver' if i % 2 else 'Gold')
    # the striped scarf, twice round, with an end that hangs down in front
    N = 40; col = ('Saffron', 'Cream', 'EnamelRed', 'Cream')
    for ring_, (z, rr, rad_, tilt) in enumerate(((4.92, 1.06, .27, .05), (5.10, .98, .24, -.06))):
        for i in range(N): t = np.linspace(i, i + 1.04, 5) * T / N; k.tube(np.stack([np.cos(t) * rr, np.sin(t) * rr * .95 - .06, z + tilt * np.cos(t)], 1).tolist(), [rad_ * f for f in (.95, 1.03, 1.05, 1.03, .95)], col[(i // 2) % 4], 12, .45 + .25 * (i % 2))
    for e, (x0, z1, w0) in enumerate(((.66, 3.25, .25), (.34, 3.62, .23))):
        m = 16; zz = np.linspace(4.9, z1, m + 1); C = np.stack([x0 + .10 * np.sin(zz * 2 + e), np.full(m + 1, 0.), zz], 1); C[:, 1] = -(np.interp(zz, (2.5, 3.4, 3.6, 4.4, 4.9), (1.80, 1.86, 1.94, 1.62, 1.34)) + .07 * (1 - e)) + .10 * x0
        for i in range(m): w = np.linspace(-1, 1, 9); row = lambda q, o: q + np.stack([w * w0, -o * (1 - np.abs(w) ** 4) + .02 * np.cos(w * 14), w * 0], 1); f = np.stack([row(C[i], .06), row((C[i] + C[i + 1]) / 2, .09), row(C[i + 1], .06)]); grid(k, f, col[(i // 2) % 4], .5 + .3 * (np.arange(27) % 2), .25 * i / m, flip=True); grid(k, f + P3(0, .10, 0), col[(i // 2) % 4], .3, .25 * i / m)
        for j in range(9): p = C[-1] + P3((j / 4 - 1) * w0 * .92, -.03, 0); k.tube([p.tolist(), (p + P3(R.uniform(-.03, .03), -.02, -.14)).tolist(), (p + P3(R.uniform(-.06, .06), 0, -.27)).tolist()], [.03, .026, .012], col[j % 3], 5, .6, [.3] * 5 + [.4] * 5 + [.5] * 5)
    # the mail bag on its strap, letters, and a kitten that looks out
    B = P3(-1.62, -1.02, 2.15); M = rotm((0, 0, -32))
    def bx(p): return (np.float32(p) @ M.T + B)
    t = np.linspace(0, 1, 26); front = np.stack([0.84 - 2.37 * t, -1.10 - .56 * np.sin(t * pi) ** .8 - .14 * np.sin(t * pi) ** 3, 4.72 - 2.05 * t], 1); S = np.stack([front + P3(.09, 0, .10), front + P3(.05, -.05, .05), front + P3(-.05, -.05, -.05), front + P3(-.09, 0, -.10)], 1); grid(k, S, 'Leather', np.tile([.3, .8, .8, .3], 26)); stitches(k, front + P3(.0, -.06, .0), 'Cream', .013)
    w, h = 12, 9; q = np.arange(28) * T / 28; sq = lambda e: np.stack([np.sign(np.cos(q)) * np.abs(np.cos(q)) ** e, np.sign(np.sin(q)) * np.abs(np.sin(q)) ** e], 1); prf = ((.02, -.62), (.52, -.62), (.60, -.54), (.63, -.2), (.61, .22), (.56, .30), (.50, .28), (.02, .1)); grid(k, np.stack([bx(np.concatenate([sq(.45) * (r_, r_ * .52), np.full((28, 1), z)], 1)) for r_, z in prf]), 'Leather', np.repeat([.3, .5, .8, .6, .7, .9, .3, .0], 28), wrap=True, flip=False)
    u, v = np.meshgrid(np.linspace(-1, 1, 11), np.linspace(0, 1, 9), indexing='ij'); fl = bx(np.stack([u * .60, -.335 - .05 * np.sin(v * pi), .24 - v * (.52 - .16 * np.abs(u) ** 2.5)], -1).reshape(-1, 3)).reshape(11, 9, 3); grid(k, fl, 'Leather', .7 + .2 * (v > .9)); nb = unit(P3(0, -1, 0) @ M.T); heart(k, bx((0, -.41, -.02)), nb, .14, 'Gold', .03); stitches(k, bx([(x, -.36, .26 - .52 + .16 * abs(x / .6) ** 2.5 + .045) for x in np.linspace(-.55, .55, 14)]), 'Cream', .012)
    for i, (x, y, tilt, m) in enumerate(((-.40, .10, -9, 'Paper'), (-.28, -.02, 6, 'Cream'), (.40, .12, 10, 'Paper'), (-.12, .14, -3, 'Swan'))): L = rotm((8, tilt, 0)); r_ = [(-.22, 0, -.2), (.22, 0, -.2), (.22, 0, .30), (-.22, 0, .30)]; f = bx(np.float32(r_) @ L.T + P3(x, y, .33)); bk = f - nb * .02; k.put(np.concatenate([f, bk]), [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], m, .7, 0, False); c = bx(P3(0, -.005, .14) @ L.T + P3(x, y, .33)); k.tube([f[3].tolist(), c.tolist(), f[2].tolist()], .010, 'Leather', 4, .4); heart(k, c, nb, .055, 'SealWax', .02)
    kc = bx((.14, -.10, .52)); D, F = ico(3); v = D * P3(.27, .23, .23); k.put(v @ M.T + kc, F, 'Coal', .6 + .4 * D[:, 2]); K = lambda *p: (P3(*p) @ M.T + kc)
    for s in (-1, 1):
        k.put(np.stack([K(s * .24, -.02, .10), K(s * .06, -.05, .20), K(s * .21, -.03, .40), K(s * .15, .08, .16)]), [(0, 1, 2), (1, 3, 2), (3, 0, 2), (0, 3, 1)] if s < 0 else [(1, 0, 2), (3, 1, 2), (0, 3, 2), (3, 0, 1)], 'Coal', .8, 0, False); k.put(np.stack([K(s * .205, -.045, .14), K(s * .10, -.065, .19), K(s * .195, -.05, .33)]), [(0, 1, 2) if s < 0 else (1, 0, 2)], 'JPink', .6, 0, False)
        k.ball(K(s * .105, -.195, .045).tolist(), .062, 'Emerald', 10, .8); k.ball(K(s * .10, -.248, .045).tolist(), .028, 'Void', 8, .1); k.ball(K(s * .10 - .02, -.262, .068).tolist(), .012, 'Swan', 6, 1); [k.tube([K(s * .07, -.225, -.055).tolist(), K(s * .22, -.235, -.05 + z).tolist(), K(s * .34, -.20, -.05 + z * 2).tolist()], .005, 'Swan', 3, 1) for z in (-.03, .005, .04)]; k.ball(K(s * .16, -.24, -.20).tolist(), .085, 'Coal', 9, .8, 0, (1.0, .9, .8)); [k.ball(K(s * .16 + q_, -.31, -.19).tolist(), .018, 'JPink', 5, .7) for q_ in (-.035, 0, .035)]; k.ball(K(s * .036, -.225, -.07).tolist(), .045, 'Swan', 8, .8)
    k.ball(K(0, -.262, -.035).tolist(), .024, 'JPink', 7, .7)
    # slippers with ears
    for s in (-1, 1):
        D, F = ico(3); c = P3(s * .62, -1.86, .27); k.put(D * P3(.40, .56, .29) * (1 - .12 * np.clip(-D[:, 2:], 0, 1)) + c, F, 'Swan', np.clip(.6 + .4 * D[:, 2] + .1 * perlin(D, 9, 3), 0, 1)); k.ball((c + P3(0, -.56, .06)).tolist(), .055, 'JPink', 8, .8); [(k.ball((c + P3(e * .15, -.46, .17)).tolist(), .048, 'Coal', 8, .4), k.ball((c + P3(e * .15 - .014, -.50, .19)).tolist(), .014, 'Swan', 5, 1), k.ball((c + P3(e * .24, -.42, .04)).tolist(), .06, 'Coral', 8, .9, 0, (1, .5, .7))) for e in (-1, 1)]
        for e in (-1, 1): P = bez([c + P3(e * .14, -.18, .26), c + P3(e * .19, -.10, .55), c + P3(e * .30, -.12, .78), c + P3(e * .42, -.30, .80 if e == s else .62)], 9); k.tube(P.tolist(), [.05, .085, .10, .11, .11, .105, .09, .06, .02], 'Swan', 9, .7); k.tube((P[1:-1] + P3(0, -.06, .0)).tolist(), [.03, .05, .06, .06, .055, .04, .01], 'JPink', 7, .6)
    return k
def disc(k, c, n, r, h, m, g=.6, e=28): x, y, n = frame(n); a = np.arange(e) * T / e; c = np.float32(c); grid(k, np.stack([c + (x * np.cos(a)[:, None] + y * np.sin(a)[:, None]) * r * f + n * h * z for f, z in ((1, -.4), (1.0, .5), (.93, .95), (.84, 1), (.8, .7), (.35, .75), (.02, .8))]), m, np.repeat([.3, .7, .9, .8, .25, g, g], e), wrap=True)

# ------------------------------------------------------------------ head
HEAD = P3(0, -.22, 6.42); SK = 1.42; NECK = P3(0, 0, 5.0)
def out(P): return pts(P) * SK + HEAD
def ell(P, c, r): r = np.float32(r); return (np.linalg.norm((P - np.float32(c)) / r, axis=1) - 1) * r.min()
def smax(a, b, k): return -smin(-a, -b, k)
top = lambda x: -.385 + .40 * x * x; low = lambda x: np.minimum(-.60 + 2.3 * x * x, -.338)
def face(P):
    M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = ell(M, (0, .12, .20), (.98, .96, .90)); d = smin(d, ell(M, (0, -.30, -.50), (.66, .60, .44)), .30); d = smin(d, ell(M, (.47, -.55, -.27), (.25, .22, .17)), .20); return d
def make_head():
    k = part('Hood', NECK, seed=5); R = k.r; q = k.q
    def field(P): return face(P), np.zeros(len(P), int)
    def detail(P, d, i):
        M = P.copy(); M[:, 0] = np.abs(M[:, 0]); d = smax(d, -ell(M, (.385, -.90, .05), (.262, .24, .312)), .06); d = smax(d, -np.minimum(ell(M, (.042, -.95, -.125), (.046, .16, .05)), ell(M, (0, -.95, -.165), (.036, .16, .042))), .03)
        m = np.maximum(np.maximum(P[:, 2] - top(P[:, 0]), low(P[:, 0]) - P[:, 2]), P[:, 1] + .34); d = smax(d, -m, .035); j = np.maximum(P[:, 2] - low(P[:, 0]) + .012, P[:, 1] + .12); d = smax(d, -j, .02)
        d = d + .010 * (1 - step(0, .022, np.abs(P[:, 0] - .33 - .10 * np.sin(P[:, 2] * 13)))) * (P[:, 2] > .55) * (P[:, 1] < .3); return d - .004 * fbm(P, 5, 3, 2)
    c = Carved((-1.15, -1.1, -1.1), (1.15, 1.2, 1.25), .024, field, detail, 15000, 9); raw = c.v.copy(); M = np.abs(raw[:, 0]); blush = np.exp(-(((M - .60) / .17) ** 2 + ((raw[:, 2] + .20) / .11) ** 2)) * (raw[:, 1] < 0); k.put(out(raw), c.f, 'Bone', np.clip(.86 + .16 * fbm(raw, 3, 3, 7) - .25 * step(.1, .7, raw[:, 1]), 0, 1))
    # soft red cheeks: thin shells that lie on the bone
    for s in (-1, 1):
        a = np.arange(22) * T / 22; P = np.concatenate([[(s * .640, 0, -.235)], np.stack([s * .640 + np.cos(a) * .095, a * 0, -.235 + np.sin(a) * .06], 1), np.stack([s * .640 + np.cos(a) * .165, a * 0, -.235 + np.sin(a) * .105], 1)]).astype(np.float32); y = np.linspace(-1.1, 0, 240); ys = np.array([y[np.argmax(face(np.stack([np.full(240, p[0]), y, np.full(240, p[2])], 1).astype(np.float32)) < 0)] for p in P]); P[:, 1] = ys - np.concatenate([[.022], np.full(22, .018), np.full(22, -.006)]); n = np.cross(P[2] - P[0], P[1] - P[0]); fl = 1 if n[1] > 0 else -1; cg = np.concatenate([[1], np.full(22, .9), np.full(22, .75)]); [k.put(out(P), [f[::fl] for f in F], 'Coral', cg) for F in ([(0, i + 1, (i + 1) % 22 + 1) for i in range(22)], [(i + 1, i + 23, (i + 1) % 22 + 23, (i + 1) % 22 + 1) for i in range(22)])]
        # the eye: dark and shining like a button
        k.ball(out((s * .385, -.655, .05))[0].tolist(), SK * .24, 'Coal', 22, .5, 0, (1.0, .72, 1.18))
    k.ball(out((0, -.44, -.44))[0].tolist(), SK * .5, 'Wine' if 'Wine' in MAT else 'SealWax', 18, .1, 0, (.80, .72, .40))
    for x in (-.055, .055): D, F = ico(2); k.put(out(D * P3(.054, .036, .050) @ rotm((0, 0, math.degrees(x * 1.1))).T + P3(x, -.86, top(x) - .008)), F, 'Swan', np.clip(.75 + .2 * D[:, 2], 0, 1))
    # the ends of the smile
    for s in (-1, 1):
        L = []
        for t in np.linspace(0, 1, 9): x = s * (.30 + .13 * t); z = -.350 + .075 * t ** 1.6; y = np.linspace(-1.1, 0, 300); f = face(np.stack([np.full(300, x), y, np.full(300, z)], 1).astype(np.float32)); L.append(out((x, y[np.argmax(f < 0)] - .004, z))[0].tolist())
        k.tube(L, [SK * q for q in (.020, .020, .019, .018, .017, .016, .015, .014, .008)], 'Leather', 7, .3)
    # hood: a round night cap with a tip that falls over, warm inside
    tip = ((0, .25, 1.05), (.06, .50, 1.72), (.48, .52, 2.08), (.98, .36, 1.86), (1.22, .18, 1.42)); rr = (.62, .36, .25, .17, .09)
    def shape(P, e):
        d = ell(P, (0, .20, .14), (1.27 - e, 1.20 - e, 1.22 - e)); d = smin(d, ell(P, (0, .25, -.62), (1.10 - e, .98 - e, .60)), .3)
        for i in range(4): d = smin(d, seg(P, tip[i], tip[i + 1], (rr[i] + rr[i + 1]) / 2 - e * .8), .30 - .05 * i)
        return d
    def pleat(P): return .020 * np.abs(np.sin(np.arctan2(P[:, 0], P[:, 1] + .3) * 5 + P[:, 2] * 1.4)) * step(-.2, .5, P[:, 1]) + .022 * np.abs(np.sin(P[:, 2] * 8 + P[:, 0] * 3)) * step(1.2, 1.7, P[:, 2]) + .012 * perlin(P, 2, 2)
    hole = lambda P: ell(P, (0, -1.30, -.09), (.95, 1.18, 1.02))
    def hood(P): o = shape(P, 0) - pleat(P); i = shape(P, .09); d = np.maximum(o, -i); h = hole(P); d = smax(d, -h, .05); lip = np.maximum(np.abs(h) - .045, np.abs(o + .02) - .06); d = smin(d, lip, .05); d = np.maximum(d, -.98 - P[:, 2]); return d, (np.abs(i) < np.abs(o)).astype(int)
    c = Carved((-1.5, -1.2, -1.05), (1.5, 1.6, 2.5), .034, hood, lambda P, d, i: d, 15000, 9); raw = c.v.copy(); mid = raw[c.f].mean(1); nrm = np.cross(raw[c.f[:, 1]] - raw[c.f[:, 0]], raw[c.f[:, 2]] - raw[c.f[:, 0]]); cen = P3(0, .2, .1); inn = ((nrm * (mid - cen)).sum(1) < 0) & (mid[:, 2] < 1.1); V_ = out(raw); g = np.clip(.3 + 12 * np.maximum(0, pleat(raw)) + .15 * perlin(raw, 2.5, 3), 0, 1)
    for m, s in (('Shroud', ~inn), ('Plum', inn)): u, i = np.unique(c.f[s], return_inverse=True); k.put(V_[u], i.reshape(-1, 3), m, g[u] if m == 'Shroud' else .6, 0)
    def skin(d, off=.0):
        """the outside of the hood in this direction"""
        d = unit(d); t = np.linspace(.6, 1.9, 200); P = cen + d * t[:, None]; f = shape(P.astype(np.float32), 0); i = np.argmax(f > 0); p = P[i]; e = .02; G = np.array([shape(np.float32([p + e * a]), 0)[0] - shape(np.float32([p - e * a]), 0)[0] for a in np.eye(3)]); return out(p)[0] + unit(G) * off * SK, unit(G)
    # golden cord round the face, stars on the cloth
    a = np.linspace(-2.75, 2.75, 90); cord = []
    for x in a:
        t = np.linspace(-1.05, .6, 260); r_ = np.interp(np.abs(x), (0, 3.2), (1.05, 1.02)); P = np.stack([np.full(260, sin(x) * r_), t, np.full(260, -.09 + cos(x) * r_ * 1.05)], 1).astype(np.float32); f = np.maximum(shape(P, 0), -hole(P)); i = np.argmax(f < 0) if (f < 0).any() else 0; cord.append(out(P[i] + P3(0, -.05, 0))[0] if (f < 0).any() else None)
    cord = [p for p in cord if p is not None]; k.tube([p.tolist() for p in cord], .040, 'Gold', 7, .6)
    L = []
    for x in np.linspace(-pi, pi, 121):
        y = np.linspace(-1.05, .7, 500); P = np.stack([np.full(500, sin(x) * .955), y, np.full(500, -.09 + cos(x) * 1.0)], 1).astype(np.float32); f = shape(P, .03); i = np.argmax(f < 0); L.append(out(P[i] + P3(0, .02, 0))[0].tolist())
    P = np.float32(L[:-1]); P = sum(np.roll(P, i, 0) for i in range(-3, 4)) / 7; k.tube(np.concatenate([P, P[:1]]).tolist(), .105, 'Plum', 9, .75)
    for i in range(30):
        x = i * 2.39996; z = 1 - 2 * (i + .5) / 30; d = P3(cos(x) * math.sqrt(1 - z * z), sin(x) * math.sqrt(1 - z * z), z)
        if d[1] < -.35 or z < -.55 or z > .8: continue
        p, n = skin(d, .012); star(k, p, n, .075 + .05 * (i % 3 == 0), 'Gold' if i % 2 else 'Silver', .02, i, 5)
    for x, z in ((.92, .42), (-.86, .66), (.55, 1.08)): p, n = skin((x, -.42, z), .014); star(k, p, n, .15, 'Gold', .03, .2)
    e = out(P3(1.24, .16, 1.30))[0]; bell(k, e, .19); star(k, out(P3(1.23, .05, 1.52))[0], (0.3, -1, 0), .12, 'Silver')
    # the wreath of flowers
    for i, x in enumerate(np.linspace(-1.12, 1.12, 15)):
        d = P3(sin(x), -.30 - .12 * cos(x), .10 + 1.05 * cos(x)); p, n = skin(d, .05); tg = P3(cos(x), 0, -sin(x)); [leaf(k, p - n * .03, tg * s + n * .35 + P3(0, R.uniform(-.4, .4), 0), n, R.uniform(.24, .34), 'Green' if (i + s) % 3 else 'Leaf') for s in (-1, 1)]
        m, md, r_, pt = (('Swan', 'Petal', .19, 8), ('JPink', 'Petal', .16, 6), ('Petal', 'Saffron', .15, 6), ('SkyBlue', 'Swan', .13, 5))[(i * 3) % 4]; flower(k, p, unit(n + P3(0, -.5, 0)), r_ * (1.15 if i in (3, 7, 11) else 1), m, md, pt); i % 2 and k.ball((p + n * .06 + tg * .16).tolist(), .035, 'EnamelRed', 6, .8)
    # jaw: the same bone below the smile
    jp = out((0, .05, -.30))[0]; j = part('Jaw', jp, 'Hood', 6)
    def jaw(P): d = face(P); d = smax(d, np.maximum(P[:, 2] - low(P[:, 0]) + .022, P[:, 1] + .13), .035); return smax(d, -ell(P, (0, -.40, -.42), (.34, .42, .20)), .03), np.zeros(len(P), int)
    c = Carved((-.8, -1.05, -1.0), (.8, .02, -.15), .020, jaw, lambda P, d, i: d, 4500, 9); raw = c.v.copy(); j.put(out(raw), c.f, 'Bone', np.clip(.84 + .16 * fbm(raw, 3, 3, 7), 0, 1)); D, F = ico(3); j.put(out(D * P3(.15, .16, .060) + P3(0, -.72, -.55)), F, 'JPink', np.clip(.5 + .4 * D[:, 2], 0, 1))
    e = part('Eyes', out((0, -.7, .05))[0], 'Hood', 7)
    for s in (-1, 1): e.ball(out((s * .380, -.790, -.035))[0].tolist(), SK * .168, 'EyeGlow', 32, .35, 0, (1, .36, 1.12)); e.ball(out((s * .378, -.832, .030))[0].tolist(), SK * .150, 'Void', 28, .1, 0, (1, .30, 1.14)); e.ball(out((s * .385 - .070, -.862, .135))[0].tolist(), SK * .070, 'MoonGlow', 16, 1, 0, (1, .4, 1.15)); e.ball(out((s * .385 + .065, -.862, -.055))[0].tolist(), SK * .034, 'MoonGlow', 10, 1, 0, (1, .5, 1))
    return k

# ------------------------------------------------------------------ arms, the letter, the moon scythe
def sleeve(k, P, r0, mouth, seed=1):
    n, w = 26, 48; C = bez(P, n); t, u, s = frames(C); a = np.arange(w) * T / w; v = np.linspace(0, 1, n); r = np.interp(v, [0, .1, .3, .6, .85, 1], [r0 * .55, r0 * .95, r0, r0 * 1.08, mouth * .9, mouth]); f = np.abs(np.cos(4 * a + seed)) * .7 + .3 * np.abs(np.cos(7 * a)); rr = r[:, None] * (1 + (.03 + .07 * v ** 2)[:, None] * (f[None] - .6)) + .02 * np.abs(np.sin(v[:, None] * 17 + np.cos(a)[None])); S = C[:, None] + u[:, None] * np.cos(a)[None, :, None] * rr[..., None] + s[:, None] * np.sin(a)[None, :, None] * rr[..., None]; drop = (np.clip((v - .45) / .55, 0, 1) ** 1.5)[:, None] * np.clip(C[:, None, 2] - S[..., 2], 0, None) * .55; S[..., 2] -= drop
    grid(k, S, 'Shroud', np.clip(.28 + .5 * f[None] + .15 * perlin(S.reshape(-1, 3), 2.4, 6).reshape(n, w), 0, 1), .2 * v[:, None].repeat(w, 1) ** 2, wrap=True, flip=True); I = C[:, None] + (S - C[:, None]) * .90; I[-1] = S[-1]; grid(k, I[12:], 'Plum', .55, .2, wrap=True); k.tube(np.concatenate([S[-1], S[-1][:1]]).tolist(), .045, 'Gold', 6, .6, .2); L = S[-4] + unit(S[-4] - C[-4]) * .01; k.tube(np.concatenate([L, L[:1]]).tolist(), .018, 'Gold', 4, .6, .15)
    for i in range(6): j = i * 8; p = S[-7, j]; star(k, p + unit(p - C[-7]) * .02, unit(p - C[-7]), .08, 'Silver' if i % 2 else 'Gold', .02)
def paw(k, W, F, N, X, curl, s=1.0):
    """a round bone hand: soft palm, four short fingers, a thumb. F fingers point, N the palm looks, X towards the thumb"""
    F, X, N = unit(F), unit(X), unit(N); W = np.float32(W); D, I = ico(2); v = D * P3(.24, .22, .13) * s; k.put(W + F * .20 * s + X * v[:, :1] + F * v[:, 1:2] + N * v[:, 2:], I, 'Bone', np.clip(.8 + .15 * D[:, 1], 0, 1))
    for i, x in enumerate((.17, .06, -.06, -.17)):
        p = W + F * .36 * s + X * x * s; t = 0; f = unit(F + X * x * .9)
        for j, (l, r) in enumerate(((.17, .070), (.15, .066), (.13, .062))): t += math.radians(curl[j]); e = f * cos(t) + N * sin(t); p2 = p + e * l * s; k.tube([(p + (p2 - p) * u).tolist() for u in (0, .15, .5, .85, 1)], [r * s * q for q in (.7, 1.08, .84, 1.08, .6 if j < 2 else .5)], 'Bone', 8, .85); p = p2
    p = W + F * .16 * s + X * .20 * s; d = unit(X * .7 + F * .6 + N * .45); p2 = p + d * .20 * s; e = unit(d + N * .6 + F * .4 - X * .25); p3 = p2 + e * .17 * s; [k.tube([(a + (b - a) * u).tolist() for u in (0, .15, .5, .85, 1)], [.075 * s * q for q in (.7, 1.05, .84, 1.05, .55)], 'Bone', 8, .85) for a, b in ((p, p2), (p2, p3))]
def make_arms():
    # its left hand gives you a letter
    S = P3(1.12, -.10, 4.45); E = P3(1.72, -.55, 3.72); W = P3(1.50, -1.62, 3.62); k = part('ArmL', S, seed=8); sleeve(k, [S + P3(-.35, .1, .1), (S + E) / 2 + P3(.08, 0, .05), E, E * .35 + W * .65], .46, .60, 3); k.tube([E.tolist(), W.tolist()], .10, 'Bone', 9, .8); paw(k, W, (-.05, -1, .05), (0, -.1, 1), (-1, 0, 0), (12, 18, 16), 1.35)
    c = P3(1.42, -2.28, 4.02); L = rotm((-32, 6, 8)); e = lambda *p: P3(*p) @ L.T + c; w, h = .56, .38; f = np.stack([e(-w, 0, -h), e(w, 0, -h), e(w, 0, h), e(-w, 0, h)]); nn = unit(P3(0, -1, 0) @ L.T); k.put(np.concatenate([f, f - nn * .05]), [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'Cream', .8, 0, False); fl = np.stack([e(-w, -.015, h), e(w, -.015, h), e(0, -.03, -.06)]); k.put(fl, [(0, 1, 2)], 'Paper', .8, 0, False); k.tube([fl[0].tolist(), fl[2].tolist(), fl[1].tolist()], .016, 'Gold', 5, .6); [k.tube([e(s * w, -.01, -h).tolist(), e(s * .12, -.02, -.02).tolist()], .010, 'Paper', 4, .3) for s in (-1, 1)]; heart(k, e(0, -.03, -.05), nn, .15, 'SealWax', .05); star(k, e(.42, -.005, -.25), nn, .07, 'Gold', .02)
    # its right hand holds the scythe
    S = P3(-1.12, -.10, 4.45); E = P3(-1.82, -.40, 3.70); G = P3(-2.12, -1.42, 3.95); W = G + P3(.12, .36, -.02); k = part('ArmR', S, seed=9); sleeve(k, [S + P3(.35, .1, .1), (S + E) / 2 + P3(-.08, 0, .05), E, E * .35 + W * .65], .46, .60, 5); k.tube([E.tolist(), W.tolist()], .10, 'Bone', 9, .8); up = unit((-.05, .03, 1)); paw(k, W, (-.30, -1, 0), (-1, .30, 0), up, (48, 72, 62), 1.35); scythe(k, G, up)
def scythe(k, G, up):
    R = k.r; base = G - up * (G[2] - .10) / up[2]; L = 7.7; at = lambda h: base + up * h + P3(.07 * sin(h * 1.1), 0, 0) * min(1, abs(h - 3.9) / 1.2); H = np.linspace(0, L, 70); w = np.arange(12) * T / 12; side = unit(np.cross(up, (0, 1, 0))); fw = np.cross(side, up); r = .105 + .012 * np.sin(H * 5) + .010 * perlin(np.stack([H, H * 0, H * 0], 1), 2, 5); S = np.stack([at(h) + (side * np.cos(w)[:, None] + fw * np.sin(w)[:, None]) * q for h, q in zip(H, r)]); grid(k, S, 'Wood', np.clip(.6 + .5 * perlin(S.reshape(-1, 3), (6, 6, .8), 2).reshape(70, 12), 0, 1), wrap=True, flip=True)
    M = np.stack([side, -fw, up], 1)
    def ring(h, prf, m, g=.6, n=16): o = len(k.v); k.lathe(prf, (0, 0, 0), m, n, g); c = at(h); k.v[o:] = [(M @ np.float32(p) + c).tolist() for p in k.v[o:]]
    ring(0, [(0, -.09), (.12, -.04), (.17, .06), (.17, .26), (.13, .32), (.10, .34)], 'Gold'); [ring(h, [(.09, -.07), (.14, -.055), (.155, 0), (.14, .055), (.09, .07)], 'Gold', .7) for h in (1.5, 3.2, 4.75, 6.1)]; t = np.linspace(0, 1, 120); k.tube(np.stack([at(3.3 + 1.35 * x) + (side * cos(x * T * 13) + fw * sin(x * T * 13)) * .115 for x in t]).tolist(), .036, 'EnamelRed', 5, .6)
    # the blade: a sleeping moon, nothing on it is sharp
    c = at(7.0) + P3(-1.22, 0, -.42); a = np.linspace(.12, 2.72, 46); outer = np.stack([np.cos(a) * 1.52, a * 0, np.sin(a) * 1.42], 1); b = np.linspace(-.18, 2.86, 46); inner = np.stack([np.cos(b) * 1.18 + .18, b * 0, np.sin(b) * .90 - .02], 1); inner[-1] = outer[-1]; mid = (outer + inner) / 2; th = .13 * np.sin(np.linspace(.9, pi - .12, 46)) ** .7; ring_ = []
    for x in (0, .12, .35, .65, .88, 1): q = np.sqrt(max(.04, 1 - (2 * x - 1) ** 4)); ring_.append((outer * (1 - x) + inner * x, th * q))
    F = np.stack([c + p + P3(0, -1, 0) * h[:, None] for p, h in ring_], 1); B = np.stack([c + p + P3(0, 1, 0) * h[:, None] for p, h in ring_], 1); g = np.tile([1, .75, .55, .6, .8, 1], 46); grid(k, F, 'Silver', g, flip=True); grid(k, B, 'Silver', g); [grid(k, np.stack([F[:, i], B[:, i]], 1), 'Silver', .9, flip=i == 5) for i in (0, 5)]; k.tube((c + outer).tolist(), .055, 'Gold', 7, .6)
    fc = lambda i, x, o=.02: (F[i, 2] * (1 - x) + F[i, 3] * x + P3(0, -o, 0)); e1, e2 = fc(25, .2), fc(18, .25)                                                         # its little sleeping face
    for e in (e1, e2): k.tube([(e + P3(x, 0, -.045 * cos(x * 16))).tolist() for x in np.linspace(-.09, .09, 7)], .016, 'Coal', 5, .3); [k.tube([(e + P3(x, 0, -.045 * cos(x * 16))).tolist(), (e + P3(x * 1.35, -.01, -.085)).tolist()], .010, 'Coal', 4, .3) for x in (-.06, 0, .06)]
    m_ = (e1 + e2) / 2 + P3(0, 0, -.20); k.tube([(m_ + P3(x, 0, .30 * x * x * 6 - .03)).tolist() for x in np.linspace(-.10, .10, 8)], .015, 'Coal', 5, .3); [k.ball((e + P3(s * .10, .02, -.15)).tolist(), .055, 'Coral', 8, .9, 0, (1, .3, .7)) for e, s in ((e1, -1), (e2, 1))]
    for i in (31, 36, 41): p = fc(i, .5); star(k, p, (0, -1, 0), .10 - .01 * (i - 31) / 3, 'Gold', .025, i)
    ring(6.95, [(.10, -.34), (.17, -.30), (.19, -.1), (.21, 0), (.19, .1), (.17, .30), (.10, .34)], 'Gold', .6, 18); tp = at(L); star(k, tp + P3(0, -.05, .22), (0, -1, 0), .30, 'Gold', .09); star(k, tp + P3(0, .05, .22), (0, 1, 0), .30, 'Gold', .09)
    # a lantern hangs from the tip of the moon, vines and flowers climb up the stick
    p = c + outer[-1]; chain(k, [p + P3(.03, 0, .03), p + P3(.03, 0, -.42)], .020, 'Gold', .13); lamp(k, k, p + P3(.03, 0, -.80), 1.05, 0)
    t = np.linspace(0, 1, 90); V_ = np.stack([at(.5 + 2.6 * x) + (side * cos(x * T * 3.2) + fw * sin(x * T * 3.2)) * .13 for x in t]); k.tube(V_.tolist(), .024, 'Green', 5, .5)
    for i in range(3, 90, 5): d = unit(V_[i] - at(.5 + 2.6 * t[i])); leaf(k, V_[i], d + up * R.uniform(-.2, .7), up, R.uniform(.17, .25), 'Green' if i % 2 else 'Leaf'); i % 3 == 0 and flower(k, V_[i] + d * .05, d, .11, ('Swan', 'JPink', 'Petal')[i % 9 // 3], 'Petal' if i % 9 < 6 else 'Saffron', 6)
    # a bow
    b = at(5.0) + P3(0, -.14, 0)
    for s in (-1, 1): Q = bez([b, b + P3(s * .22, -.05, .20), b + P3(s * .46, 0, .12), b + P3(s * .40, 0, -.10), b + P3(s * .16, -.03, -.05), b], 20); grid(k, np.stack([Q + P3(0, -.09, .0), Q + P3(0, .09, .0)], 1), 'Rose', .7); grid(k, np.stack([Q + P3(0, -.09, .0), Q + P3(0, .09, .0)], 1) * 1.0, 'Rose', .4, flip=True); Q = bez([b, b + P3(s * .14, -.04, -.30), b + P3(s * .30, 0, -.62)], 10); [grid(k, np.stack([Q + P3(-.07, 0, 0), Q + P3(.07, 0, .02)], 1), 'Rose', .6, .3, flip=f) for f in (0, 1)]
    k.ball(b.tolist(), .085, 'Rose', 9, .9)
    # a small bird sits on the moon
    p = c + outer[24] + P3(0, -.02, .20); D, I = ico(3); k.put(D * P3(.20, .17, .165) + p, I, 'SkyBlue', np.clip(.6 + .4 * D[:, 2], 0, 1)); k.put(D * P3(.15, .14, .13) + p + P3(-.04, -.045, -.03), I, 'Saffron', np.clip(.8 + .2 * D[:, 2], 0, 1)); h = p + P3(-.13, -.03, .19); k.put(D * .135 + h, I, 'SkyBlue', np.clip(.7 + .3 * D[:, 2], 0, 1)); [(k.ball((h + P3(x, y, .025)).tolist(), .024, 'Coal', 7, .2), k.ball((h + P3(x - .008, y - .016, .036)).tolist(), .008, 'Swan', 5, 1)) for x, y in ((-.095, -.085), (-.02, -.13))]; k.tube([(h + P3(-.10, -.10, -.01)).tolist(), (h + P3(-.17, -.17, -.025)).tolist()], [.032, .003], 'Petal', 6, .6); [k.tube([(p + P3(.12, y, .02)).tolist(), (p + P3(.30, y * 1.4, .06)).tolist(), (p + P3(.46, y * 2, .10)).tolist()], [.07, .055, .02], 'SkyBlue', 6, .3) for y in (-.05, .05)]; [k.tube([(p + P3(x, -.02, -.13)).tolist(), (p + P3(x, -.02, -.21)).tolist()], .012, 'Petal', 4, .5) for x in (-.06, .06)]; W = D * P3(.13, .035, .09) + p + P3(.05, -.155, .02); k.put(W, I, 'SkyBlue', .25)

# ------------------------------------------------------------------ lanterns and ribbons on the belt
def lamp(k, e, c, s, i):
    c = np.float32(c); L = c.tolist(); k.lathe([(0, -.27 * s), (.13 * s, -.27 * s), (.17 * s, -.23 * s), (.15 * s, -.19 * s), (0, -.18 * s)], L, 'Gold', 14, .6); k.lathe([(0, .17 * s), (.17 * s, .16 * s), (.18 * s, .19 * s), (.10 * s, .27 * s), (.04 * s, .32 * s), (0, .33 * s)], L, 'Gold', 14, .7); k.torus((c + P3(0, 0, .37 * s)).tolist(), .05 * s, .014 * s, 'Gold', 12, 5, .7)
    for j in range(4): t = j * T / 4 + .4; k.tube([(c + P3(cos(t) * r_, sin(t) * r_, z) * s).tolist() for r_, z in ((.14, -.2), (.185, -.08), (.185, .06), (.15, .17))], .014 * s, 'Gold', 4, .6)
    e.lathe([(.02 * s, -.19 * s), (.13 * s, -.17 * s), (.165 * s, -.05 * s), (.16 * s, .06 * s), (.12 * s, .15 * s), (.02 * s, .17 * s)], L, 'Glass', 14, .35); e.ball((c + P3(0, 0, -.04 * s)).tolist(), .075 * s, 'Fire', 8, .6, 0, (1, 1, 1.5))
def make_lanterns():
    k = part('Lanterns', (0, 0, 2.95), seed=10); e = part('LanternGlow', (0, 0, 2.95), 'Lanterns', 11)
    for i, (a, h, s) in enumerate(((-.62, 2.02, 1.15), (-.22, 2.25, .95), (.35, 1.95, 1.15), (.95, 2.2, 1.0), (1.55, 1.95, 1.15), (2.15, 2.25, .95), (2.75, 2.0, 1.1))):
        c = robe(a, h, .30)[0]; low_ = robe(a, h - .3, .24)[0]; c[:2] = np.where(np.abs(low_[:2]) > np.abs(c[:2]), low_[:2], c[:2]); t0 = robe(a, 2.95, .10)[0]; chain(k, [t0, (t0 + c) / 2 + P3(0, 0, .22) + unit(c * P3(1, 1, 0)) * .04, c + P3(0, 0, .40 * s)], .015, 'Gold', .10); lamp(k, e, c, s, i)
def make_shreds():
    """ribbons in the colours of the patches, a bell on every end"""
    for i, (a, L, m) in enumerate(((-1.05, 1.0, 'Teal'), (-.42, 1.25, 'Rose'), (.08, 1.1, 'Saffron'), (.66, 1.3, 'Plum'), (1.25, 1.1, 'Teal'), (1.85, 1.3, 'EnamelRed'), (2.45, 1.05, 'Saffron'), (-2.95, 1.2, 'Rose'))):
        top_ = robe(a, 2.80, .10)[0]; k = part(f'Shred_{i + 1}', top_, seed=50 + i); n = 14; t = np.linspace(0, 1, n); z = 2.80 - L * t; C = robe(np.full(n, a), z, .12)[0]; o = P3(cos(a), sin(a), 0); sd = P3(-sin(a), cos(a), 0); C = np.maximum.accumulate(np.abs(C), 0) * np.sign(C) * P3(1, 1, 0) + C * P3(0, 0, 1); C += o * (.03 * np.sin(t * 7 + i))[:, None]; x = np.linspace(-1, 1, 5); W = .11 * (1 - .15 * t); S = C[:, None] + sd * (x[None] * W[:, None])[..., None] + o * (.012 * np.cos(x * 5))[None, :, None]; S[-1, 2, 2] += .10
        for f in (0, 1): grid(k, S, m, np.clip(.45 + .4 * np.abs(x)[None].repeat(n, 0), 0, 1), .3 * t[:, None].repeat(5, 1), flip=f)
        [k.tube(S[:, j].tolist(), .012, 'Gold', 4, .6, .2) for j in (0, 4)]; bell(k, S[-1, 2] - P3(0, 0, .16), .075)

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
        leafy = np.zeros(c, bool); [leafy.__setitem__(list(f), True) for f, m in zip(k.f, k.m) if k.mats[m] in ('Shroud', 'Paper')]; ao = np.where(leafy, np.maximum(ao, .1), ao); lin = np.zeros(c, bool); [lin.__setitem__(list(f), True) for f, m in zip(k.f, k.m) if k.mats[m] in ('Plum', 'JPink', 'SealWax')]; ao = np.where(lin, .45 + .55 * ao, ao); paint(o, k, ao)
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
    me = bpy.data.meshes.new('g'); me.from_pydata([(-90, -90, 0), (90, -90, 0), (90, 90, 0), (-90, 90, 0)], [], [(0, 1, 2, 3)]); me.materials.append(plain((.30,.27,.22))); link(bpy.data.objects.new('g', me)); h = Kit(1); h.ball((3.1, -2.6, 1.62), .2, 'Clay', 12, .9); h.tube([(3.1, -2.6, 0), (3.1, -2.6, .9), (3.1, -2.6, 1.35)], [.18, .26, .2], 'Clay', 12, .5); hb = build('human', h, 'x'); paint(hb, h, np.ones(len(h.v))); tmp.append(hb)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value = (.35, .42, .55, 1); bg.inputs[1].default_value = .55; light('SUN', 3.6, (1, .86, .68), rot_=(48, 0, -38)); 
    cd = bpy.data.cameras.new('c'); cam = link(bpy.data.objects.new('c', cd)); sc.camera = cam; cd.clip_end = 300; pitch, yaw, dist, look, fov = dict(front=(6, 0, 27, (-.6, 0, 4.4), 24), side=(6, 62, 27, (-.3, -.3, 4.4), 24), game=(42, 22, 30, (-.6, -.2, 4.2), 24), face=(16, 8, 11, (0, -1, 6.3), 24), back=(20, 160, 27, (-.3, 0, 4.4), 24))[kind]; cd.angle = math.radians(fov); e = Euler((math.radians(90 - pitch), 0, math.radians(yaw))); cam.rotation_euler = e; cam.location = V(look) + e.to_matrix() @ V((0, 0, dist)); sc.render.resolution_x, sc.render.resolution_y = 900, 900
    p = os.path.join(PICS, f'reaper_{kind}.png'); sc.cycles.samples = 40; sc.cycles.max_bounces = 4; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = 0; sc.render.filepath = p; bpy.ops.render.render(write_still=True); bloom(p, .8, False); [bpy.data.objects.remove(x) for x in tmp]

bpy.ops.wm.read_factory_settings(use_empty=True)
try: make_robe(); make_head(); make_arms(); make_lanterns(); make_shreds(); finish_all()
except Exception: import traceback; print('REAPER FAILED'); traceback.print_exc()
