"""The jungle behind the Gate of Tides (Blender 5.3, no window): giant trees, palms, leaves, flowers, vines, wet cliffs, the ruins of the river people and a lost camp.
Uses the kit of fortress.py: no textures, the colour attribute carries R = shade in corners (baked), G = light or dark of this leaf / stone, B = wind (leaves) or moss (stone). Materials go by name.
Metres, pivot on the ground in the middle, front = -Y. Hanging things (jg_vine_hang_*, jg_canopy) have their pivot at the TOP; jg_log_bridge has z 0 on the walking surface.
  blender -b -P tools/blender/jungle_kit.py -- [names | group names] [--draft] [--pic]
Out: src/game/Assets/Game/Models/Jungle/<name>.fbx, pictures in src/game/Temp/jungle. All shapes are made here by code: own work, free to share."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import fortress as F, bpy
from mathutils.bvhtree import BVHTree
from fortress import A, T, pi, cos, sin, rad, nz, fbm, ss, spline, look, eul, unit, rope, GAME

# first tint, second tint, photo, photos per metre, smooth, glow   (the game: PortalBuilder.Looks)
NEW = dict(JLeaf=((.02, .12, .045), (.13, .37, .08), None, 1, .42, 0), JLime=((.13, .31, .03), (.50, .70, .12), None, 1, .4, 0), JTeal=((.012, .14, .105), (.08, .40, .25), None, 1, .5, 0), JWine=((.14, .02, .09), (.50, .10, .24), None, 1, .45, 0),
    JPink=((.66, .06, .30), (1, .48, .68), None, 1, .3, 0), JOrange=((.80, .12, .02), (1, .56, .10), None, 1, .4, 0), JViolet=((.24, .07, .52), (.66, .42, .96), None, 1, .3, 0), JCream=((.72, .58, .30), (1, .95, .78), None, 1, .3, 0),
    JBark=((.50, .48, .38), (1.02, .95, .74), 'Rock061', .55, .22, 0), JPale=((.80, .82, .72), (1.40, 1.38, 1.14), 'Rock061', .5, .2, 0), JRock=((.36, .45, .45), (.78, .88, .80), 'Rocks011', .3, .5, 0), JStone=((.50, .60, .54), (1.04, 1.10, .92), 'Rock030', .4, .3, 0), JMud=((.40, .28, .19), (.80, .58, .40), 'Rock030', .35, .5, 0),
    JGlow=((.0, .50, .36), (.22, 1, .66), None, 1, 0, 1.5), JGlyph=((.02, .55, .70), (.20, .95, 1), None, 1, 0, 1.0), JNight=((.36, .04, .92), (1, .30, .82), None, 1, 0, 1.6))
MOSS = dict(JBark=.75, JPale=.55, JRock=.9, JStone=.95, JMud=.4, Wood=.6)
F.LOOK.update(NEW); F.SOFT.update(JLeaf=.32, JLime=.36, JTeal=.32, JWine=.32, JPink=.45, JOrange=.45, JViolet=.45, JCream=.45, Straw=.3, Kelp=.3)
F.LOOK.setdefault('Straw', ((.45, .34, .14), (.72, .57, .26), None, 1, .1, 0)); F.LOOK.setdefault('Moss', ((.1, .14, .025), (.27, .32, .06), None, 1, .05, 0))
_show = F.show_mat
def show_mat(n):
    """the picture also shows the moss of Carved.shader"""
    m = _show(n)
    if n in MOSS:
        N = m.node_tree.nodes; ln = m.node_tree.links.new; b = N['Principled BSDF']; src = b.inputs['Base Color'].links[0].from_socket; at = N.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; sp = N.new('ShaderNodeSeparateColor'); ln(at.outputs[0], sp.inputs[0]); ge = N.new('ShaderNodeNewGeometry'); xy = N.new('ShaderNodeSeparateXYZ'); ln(ge.outputs['Normal'], xy.inputs[0]); no = N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = .9; ln(ge.outputs['Position'], no.inputs['Vector'])
        def ma(op, a, c): q = N.new('ShaderNodeMath'); q.operation = op; [ln(v, q.inputs[i]) if hasattr(v, 'is_linked') else setattr(q.inputs[i], 'default_value', v) for i, v in enumerate((a, c))]; return q.outputs[0]
        s = ma('ADD', ma('ADD', ma('MULTIPLY', xy.outputs[2], .42), ma('MULTIPLY', sp.outputs[2], .42)), ma('MULTIPLY', ma('SUBTRACT', no.outputs[0], .5), 1.1)); r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = .44; r.inputs[2].default_value = .72; r.inputs[4].default_value = MOSS[n]; ln(s, r.inputs[0]); x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; ln(r.outputs[0], x.inputs[0]); ln(src, x.inputs[6]); x.inputs[7].default_value = (.05, .085, .012, 1); ln(x.outputs[2], b.inputs['Base Color'])
    return m
F.show_mat = show_mat
_close = F.close_up
F.close_up = lambda n, o, pics: _close(n, o, pics, float(os.environ.get('PITCH', 38)), float(os.environ.get('YAW', -22)))      # YAW=0 PITCH=15: from the front
MAKE = {}; GROUPS = {}
def piece(group, tris=60000, low=0.0, reach=2.2):
    def d(f):
        def g(k): k.limit = tris; k.reach = reach; k.low = low; k.R = np.random.RandomState(k.seed); f(k)
        MAKE[f.__name__] = g; GROUPS.setdefault(group, []).append(f.__name__); return f
    return d

# ================================================================= leaves
def basis(D, U):
    """for every leaf: x along it, z its upper side"""
    D = unit(D); Y = np.cross(U, D); n = np.linalg.norm(Y, axis=-1, keepdims=True); Y = np.where(n > 1e-3, Y / np.maximum(n, 1e-9), A(0, 1, 0)); return np.stack([D, Y, np.cross(D, Y)], -1)
def tpl(rows, widths, fold=.18, droop=.35, cup=0.0):
    """a small leaf, 1 long, 1 wide at its widest: spine and two sides. rows = where, widths = how wide there"""
    v = []; g = []; f = []
    for x, w in zip(rows, widths): z = -droop * x * x; v += [(x, -w / 2, z, fold * w), (x, 0, z, 0), (x, w / 2, z, fold * w)]; g += [-.10, .16, -.04]
    for i in range(len(rows) - 1):
        a = i * 3; f += [(a, a + 3, a + 4), (a, a + 4, a + 1), (a + 1, a + 4, a + 5), (a + 1, a + 5, a + 2)]
    f = [t for t in f if len({tuple(np.round(v[i], 6)) for i in t}) == 3]; return np.array(v, float), np.array(f), np.array(g)
OVAL = tpl((0, .3, .68, 1), (.02, .9, .8, .0)); LANCE = tpl((0, .35, 1), (.05, 1, .0), .22, .3); THIN = tpl((0, .4, 1), (.4, 1, .05), .05, .5); HEART = tpl((0, .12, .45, 1), (.3, 1, .86, 0), .14, .45); PETAL = tpl((0, .55, 1), (.12, .9, .5), .2, -.35)
def fan(n=6, w=.24, droop=.45, spread=200):
    """a hand of n fingers, as the kapok has"""
    V = []; Fc = []; G = []; r = A(0, .4, 1)
    for i in range(n):
        a = rad(-spread / 2 + spread * i / (n - 1)); L = 1 - .35 * abs(i / (n - 1) * 2 - 1); o = len(V)
        for x, q in ((.0, .1), (.55, 1), (1, .0)): p = A(x * L, 0, -droop * x * x); e = w * q / 2; V += [(p[0] * cos(a) + e * sin(a), p[0] * sin(a) - e * cos(a), p[2], .05 * q), (p[0] * cos(a) - e * sin(a), p[0] * sin(a) + e * cos(a), p[2], .05 * q)]; G += [-.1 + .1 * (i % 2), .14 - .1 * (i % 2)]
        Fc += [(o, o + 2, o + 3), (o, o + 3, o + 1), (o + 2, o + 4, o + 3)]
    return np.array(V, float), np.array(Fc), np.array(G)
HAND = fan()
def leaves(k, P, D, U, L, W, t, m, g=None, b=None, dark=1.0, wild=.13):
    """many leaves at once. P foot, D way it grows, U its upper side, L long, W wide; b = wind at the foot (the tip moves more)"""
    P = np.asarray(P, float); n = len(P)
    if n == 0: return
    R = k.R; V, Fc, G = t; q = basis(np.broadcast_to(np.asarray(D, float), (n, 3)), np.broadcast_to(np.asarray(U, float), (n, 3))); L = np.broadcast_to(np.asarray(L, float), (n,)); W = np.broadcast_to(np.asarray(W, float), (n,)); s = np.stack([np.broadcast_to(V[:, 0], (n, len(V))) * L[:, None], V[:, 1] * W[:, None], V[:, 2] * L[:, None] + V[:, 3] * W[:, None]], -1); p = np.einsum('nij,nvj->nvi', q, s) + P[:, None]
    g = R.uniform(.3, .75, n) if g is None else np.broadcast_to(np.asarray(g, float), (n,)); gg = g[:, None] + G + R.uniform(-wild, wild, (n, 1)); b = .5 if b is None else b; bb = np.broadcast_to(np.asarray(b, float), (n,))[:, None] + .3 * V[:, 0]; f = (Fc[None] + (np.arange(n) * len(V))[:, None, None]).reshape(-1, 3); k.add(p.reshape(-1, 3), f, m, gg.ravel(), bb.ravel(), True, np.repeat(np.broadcast_to(np.asarray(dark, float), (n,)), len(V)))
def ball_dirs(R, n, low=-.25):
    """directions spread evenly over a ball, from height low up"""
    i = np.arange(n) + .5; z = 1 - (1 - low) * i / n; a = i * 2.399963 + R.uniform(0, 6); r = np.sqrt(np.clip(1 - z * z, 0, 1)); return np.stack([np.cos(a) * r, np.sin(a) * r, z], 1)
def pad(k, c, r, n, m='JLeaf', t=OVAL, L=1.0, W=.5, m2=None, share=.25, core=True, low=-.2, g0=.28, g1=.85, flat=None):
    """a cushion of leaves: dark inside, leaves on it that hang over each other like roof tiles; light on top"""
    c = np.asarray(c, float); r = np.ones(3) * r; R = k.R
    if core: k.ball(c, r * (.80, .80, .72), 'JLeaf', 14, g=lambda v: .05 + .12 * (v[:, 2] > c[2]), b=.45, dent=lambda u: 1 + .16 * nz(u * 2.1 + c * .7, 3))
    d = ball_dirs(R, n, low); d = unit(d + R.normal(0, .13, (n, 3))); bump = 1 + .15 * nz(d * 2.1 + c * .7, 3); P = c + d * r * (bump * R.uniform(.80, 1.0, n))[:, None]; N = unit(d / r); out = unit(N * (1, 1, .2) + R.normal(0, .35, (n, 3)) - A(0, 0, .28)); g = g0 + (g1 - g0) * np.clip(d[:, 2] * .55 + .45 + .16 * nz(P * .8, 5), 0, 1); two = R.uniform(0, 1, n) < share if m2 else np.zeros(n, bool); LL = L * R.uniform(.7, 1.25, n)
    for q, mm in ((~two, m), (two, m2)):
        if q.any(): leaves(k, P[q], out[q], N[q] + A(0, 0, .4), LL[q], W * LL[q] / L, t, mm, g[q], .42)
def bigleaf(k, at, D, U, L, W, m, shape='heart', nu=9, nv=7, droop=.35, wave=.05, veins=7, fold=.12, g=.5, b=.45, stripe=.22, curl=0.0):
    """one big leaf with a light midrib and side veins. shape: heart, oval, long"""
    q = basis(np.asarray(D, float)[None], np.asarray(U, float)[None])[0]; o = k.R.uniform(0, 9)
    def f(u, v):
        s = v * 2 - 1; w = {'heart': np.sin(np.clip(u * .93 + .07, 0, 1) ** .52 * pi) ** .8, 'oval': np.sin(np.clip(u * .97 + .03, 0, 1) ** .85 * pi) ** .75, 'long': np.sin(np.clip(u * .98 + .02, 0, 1) ** .7 * pi) ** .55}[shape] * W / 2; back = (.22 * L * (np.abs(s) ** 1.4) * (1 - u) ** 5) if shape == 'heart' else 0; x = u * L - back
        return np.stack([x * (1 - .12 * droop * u), s * w, -droop * L * u ** 2.1 + fold * np.abs(s) * w * 2 - curl * W * np.abs(s) ** 3 + wave * L * np.sin(u * 15 + o + np.sign(s)) * np.abs(s) ** 2], -1)
    def gg(u, v): s = np.abs(v * 2 - 1); vein = np.cos((u * veins - s * 1.5) * T); return np.clip(g + stripe * vein * (s > .05) + .24 * np.exp(-(s / .12) ** 2) - .10 * s, 0, 1)
    with k.at(at, turn=q): k.sheet(f, nu, nv, m, g=gg, b=lambda u, v: np.clip(b + .35 * u, 0, 1))
def cutleaf(k, at, D, U, L, W, m, lobes=8, slit=.35, close=.55, droop=.3, g=.5, b=.45, shape='long', torn=0.0, sag=.0, rib='JLime'):
    """a leaf cut from its edge towards the rib (monstera) or torn by the wind (banana): every lobe is its own strip. slit = where the cut begins, close = how narrow the lobe ends"""
    R = k.R; q = basis(np.asarray(D, float)[None], np.asarray(U, float)[None])[0]; wide = lambda x: {'heart': np.sin(np.clip(x * .92 + .08, 0, 1) ** .55 * pi) ** .7, 'long': np.sin(np.clip(x * .98 + .02, 0, 1) ** .75 * pi) ** .5}[shape] * W / 2; z = lambda x: -droop * L * x ** 2; vs = []; fs = []; gs = []; bs = []
    for s in (-1, 1):
        x = np.linspace(.02, 1, lobes + 1)
        if torn: x[1:-1] += R.uniform(-.35, .35, lobes - 1) / lobes
        for i in range(lobes):
            a, c = x[i], x[i + 1]; mid = (a + c) / 2; w = wide(mid); dz = R.uniform(-1, .3) * torn * w * .5; e = 1 - torn * R.uniform(0, .25); o = len(vs); gi = np.clip(g + R.uniform(-.16, .16), .05, .95); lean = .18 * (1 - mid) + .05
            for t_, sh in ((0, 0), (slit, 0), (.72, close * .35), (1.0, close)):
                a2, c2 = a + (mid - a) * sh, c - (c - mid) * sh; y = s * w * t_ * e; zz = z(mid) + .10 * w * math.sin(t_ * pi) - (sag * w + max(0, -dz)) * t_ ** 2 + max(0, dz) * t_; vs += [(a2 * L + lean * L * t_ * .5, y, zz + z(a2) - z(mid)), (mid * L + lean * L * t_ * .5 + (.03 * L if t_ == 1 else 0), y * 1.03, zz + .02 * w), (c2 * L + lean * L * t_ * .5, y, zz + z(c2) - z(mid))]; gs += [gi - .10, gi + .12, gi - .06]; bs += [np.clip(b + .2 * mid + .25 * t_, 0, 1)] * 3
            for j in range(3):
                for h in (0, 1): p = o + j * 3 + h; f_ = (p, p + 1, p + 4, p + 3); fs.append(f_ if s > 0 else f_[::-1])
    with k.at(at, turn=q): k.add(vs, np.array(fs), m, np.array(gs), np.array(bs)); u = np.linspace(-.02, .97, 7); k.tube(np.stack([u * L, 0 * u, z(np.abs(u)) + .012 * L], 1), np.linspace(.018, .004, 7) * L, rib, 4, .75, np.clip(b + .2 * u, 0, 1))
def stem(k, a, c, r=.02, m='JLeaf', bow=.2, n=6, g=.5, b0=.0, b1=.45):
    a = np.asarray(a, float); c = np.asarray(c, float); L = np.linalg.norm(c - a); mid = (a + c) / 2 + A(0, 0, bow * L); p = spline([a, a * .5 + mid * .5 + A(0, 0, bow * L * .2), mid * .5 + c * .5 + A(0, 0, bow * L * .3), c], n); k.tube(p, np.linspace(r, r * .55, n), m, 5, g, np.linspace(b0, b1, n)); return p
def frond(k, P, n, L, w, m, up=(0, 0, 1), t=THIN, lean=.55, sag=.35, r=.03, rib='JLime', g=None, b0=.2, b1=.7, start=.12, vee=.25):
    """a feather leaf: spine along P, leaflets on both sides. L(t) = how long there"""
    P = np.asarray(P, float); k.tube(P, np.linspace(r, r * .25, len(P)), rib, 5, .55, np.linspace(b0, b1, len(P)), caps=False); u = np.linspace(start, 1, n); idx = u * (len(P) - 1); p = np.stack([np.interp(idx, np.arange(len(P)), P[:, i]) for i in range(3)], 1); d = unit(np.gradient(p, axis=0)); up = np.asarray(up, float); s = unit(np.cross(d, np.broadcast_to(up, d.shape))); nn = np.cross(s, d); g0 = k.R.uniform(.35, .65) if g is None else g
    for q in (-1, 1): D = unit(s * q + d * (lean + .9 * u[:, None] ** 3) + nn * vee - A(0, 0, sag) * (.5 + .5 * u[:, None])); ln = L(u) * k.R.uniform(.9, 1.1, n); leaves(k, p, D, nn, ln, ln * w, t, m, np.clip(g0 + .16 * np.cos(np.arange(n) * pi) * .6 + .15 * u, 0, 1), b0 + (b1 - b0) * u, wild=.05)
def flower(k, at, D, r, m, n=6, heart='JOrange', t=PETAL, open_=.5, g=.6, b=.6, layers=1):
    at = np.asarray(at, float); q = look(D)
    for j in range(layers): a = np.arange(n) * T / n + j * pi / n; o = open_ * (1 + .8 * j); d = np.stack([np.cos(a), np.sin(a), 0 * a + o], 1) @ q.T; u = np.stack([-np.cos(a) * o, -np.sin(a) * o, 0 * a + 1], 1) @ q.T; leaves(k, np.repeat(at[None], n, 0), d, u, r * (1 - .2 * j), r * .75, t, m, g + .12 * j, b)
    if heart: k.ball(at + np.asarray(unit(D)) * r * .12, r * .16, heart, 6, .8, b)

# ================================================================= wood
def limb(k, pts, r0, r1, m='JBark', n=10, seg=14, g=.5, moss=.5, rough=.10, power=.8, b=None):
    """a living branch: uneven, darker from below, mossy on top"""
    p = spline(pts, seg); t = np.linspace(0, 1, seg); r = r0 + (r1 - r0) * t ** power; L = np.linalg.norm(p[-1] - p[0]); p[1:-1] += .03 * L * np.stack([nz(p[1:-1] * .7 + i * 9, 3 + i) for i in range(3)], 1) * .5; base = k.n; k.tube(p, r * (1 + rough * nz(p * 1.7, 7)), m, n, g, moss, shape=lambda a: 1 + rough * np.sin(a * 3 + r0 * 40) + rough * .6 * np.sin(a * 5 + 1)); return p
def trunk(k, H, r0, r1, fins, seed, m='JBark', lean=(0, 0), nu=64, nv=26, flare=.4, g=.5, base=0.0):
    """trunk with buttress roots. fins = [(angle, how far out, how high, how thick)]"""
    v = np.linspace(0, 1, nv) ** 1.35; a = np.arange(nu) * T / nu; aa, vv = np.meshgrid(a, v, indexing='ij'); z = vv * H; r = r0 + (r1 - r0) * vv ** .7 + flare * r0 * np.exp(-z / (H * .06)); r = r * (1 + .07 * np.sin(aa * 5 + z * .35 + seed) + .05 * np.sin(aa * 9 - z * .5) + .06 * nz(np.stack([np.cos(aa) * 2, np.sin(aa) * 2, z * .35 + seed], -1), 4)); cx = lean[0] * vv ** 1.6 + .25 * np.sin(vv * 4 + seed) * vv; cy = lean[1] * vv ** 1.6 + .2 * np.sin(vv * 3.1 + seed * 2) * vv
    P = np.stack([np.cos(aa) * r + cx, np.sin(aa) * r + cy, z - .15 + base], -1); k.net(P, m, True, False, g=g, b=.35 + .35 * np.exp(-z / 3), flip=False)
    for a0, out, hi, th in fins: fin(k, a0, out, hi, th, r0 * .75, m, g)
    return lambda t: A(lean[0] * t ** 1.6 + .25 * sin(t * 4 + seed) * t, lean[1] * t ** 1.6 + .2 * sin(t * 3.1 + seed * 2) * t, t * H + base)
def fin(k, a0, out, hi, th, r0, m='JBark', g=.5, nu=22, nv=13):
    """one buttress root: a high board at the trunk that runs out over the ground like a snake"""
    o = k.R.uniform(0, 50); u = np.linspace(0, 1, nu); s = r0 * .3 + (out - r0 * .3) * u; sway = (.10 * out * np.sin(u * 5 + o) + .06 * out * np.sin(u * 9 + o * 2)) * u ** 1.2; d = A(cos(a0), sin(a0), 0); q = A(-sin(a0), cos(a0), 0); v = np.linspace(-1, 1, nv); uu, vv = np.meshgrid(np.arange(nu), v, indexing='ij'); h = hi * (1 - u) ** 2.3 + th * .75 * (1 - u ** 3) + .02; w = th * (.55 + .6 * u) * (1 - .75 * u ** 4); H = h[uu]; av = np.abs(vv); z = H * (1 - av ** 2.6); y = np.sign(vv) * w[uu] * (.30 + .70 * (1 - z / np.maximum(H, .01)) ** 2) * np.minimum(1, av * 2.2); P = A(0, 0, 0) + d * s[uu][..., None] + q * (sway[uu] + y)[..., None]; P[..., 2] = z - .12 * u[uu] ** 3; P += .05 * th * nz(P * 2.2 + o, 5)[..., None]
    k.net(P, m, g=np.clip(g + .16 * nz(P * .8 + o, 8), 0, 1), b=.3 + .5 * (1 - av) ** 2, flip=False)
    e = P[-1, nv // 2]
    for j in range(2): a1 = a0 + k.R.uniform(-.7, .7); L = k.R.uniform(.5, 1.2) * out * .35; k.tube(spline([e - d * .25 * out + A(0, 0, .05), e + A(0, 0, .03), e + A(cos(a1), sin(a1), 0) * L * .5 + A(0, 0, .02), e + A(cos(a1), sin(a1), 0) * L - A(0, 0, .12)], 7), np.linspace(th * .42, th * .12, 7), m, 6, g, .4)
def liana(k, a, c, sag, r=.05, m='JBark', leaf=None, n=12, every=.5, b=.0):
    """a hanging vine between two points"""
    a = np.asarray(a, float); c = np.asarray(c, float); t = np.linspace(0, 1, n); p = a + (c - a) * t[:, None] - A(0, 0, 1) * (sag * 4 * t * (1 - t))[:, None]; p[1:-1] += .12 * np.stack([nz(p[1:-1] * .9 + i * 7, i) for i in range(3)], 1); k.tube(p, r * (1 + .2 * np.sin(t * 22)), m, 5, .45, b + .35 * np.sin(t * pi))
    if leaf: twine(k, p, leaf, every, .28)
def twine(k, p, m, every=.4, L=.3, t=HEART, b=.5, g=None, both=True):
    """leaves along a line, hanging"""
    p = np.asarray(p, float); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); n = max(1, int(d[-1] / every)); s = (np.arange(n) + k.R.uniform(0, 1, n)) * every; q = np.stack([np.interp(s, d, p[:, i]) for i in range(3)], 1); a = k.R.uniform(0, T, n); D = np.stack([np.cos(a), np.sin(a), -.55 + 0 * a], 1); leaves(k, q, D, (0, 0, 1), L * k.R.uniform(.7, 1.3, n), L * .8, t, m, g, b)
def tree_top(k, base, tips, r, m='JBark', n=8, fork=2, rise=.5, seg=10):
    """branches from one point to where the cushions sit"""
    for c in tips:
        c = np.asarray(c, float); d = c - base; limb(k, [base - A(0, 0, .6), base + d * (.35, .35, .2) + A(0, 0, .4), base + d * (.75, .75, .62), c], r * k.R.uniform(.8, 1.1), r * .28, m, n, seg)
        for _ in range(fork): e = c + k.R.uniform(-1, 1, 3) * (2.2, 2.2, .6) + A(0, 0, .5); limb(k, [base + d * (.7, .7, .55), (base + d * .8 + e) / 2, e], r * .3, r * .1, m, 5, 6)
def world(k):
    """the pieces made so far, to shoot rays at"""
    v = np.concatenate(k.v); f = [tuple(q) for t, _, _ in k.f for q in t]; return BVHTree.FromPolygons([tuple(q) for q in v], f)
def drop(tree, x, y, z=60.0):
    h, n, _, _ = tree.ray_cast((x, y, z), (0, 0, -1)); return (None, None) if h is None else (np.array(h), np.array(n))
ARCH = tpl((0, .3, .65, 1), (.45, 1, .75, 0), .25, .62); ARCHO = tpl((0, .35, .75, 1), (.25, .95, .85, 0), .15, .5)
def tuft(k, at, N=(0, 0, 1), s=.4, m='JLeaf', n=7, t=LANCE, W=.28, g=None, b=.35):
    """a rosette that arches: outer leaves low and dark, inner ones upright and light"""
    q = look(N); n = int(n * 1.7); W = W * .62 if t is LANCE else W * .8; t = ARCH if t is LANCE else ARCHO if t is OVAL else t; i = np.arange(n) / n; a = np.arange(n) * 2.399963 + k.R.uniform(0, 6); e = .35 + 1.75 * i + k.R.uniform(-.15, .15, n); D = np.stack([np.cos(a), np.sin(a), e], 1) @ q.T; U = np.stack([-np.cos(a) * e, -np.sin(a) * e, 0 * a + 1], 1) @ q.T; ln = s * k.R.uniform(.75, 1.25, n) * (1.1 - .35 * i); leaves(k, np.repeat(np.asarray(at, float)[None], n, 0), D, U, ln, ln * W, t, m, (.28 + .45 * i) if g is None else g, b)
def overgrow(k, box, n, s=.35, ms=('JLeaf', 'JLime', 'JTeal'), flat=.35, tree=None, z=60.0, low=-9.0):
    """plants settle on what looks up"""
    tr = tree or world(k); done = 0
    for _ in range(n * 6):
        if done >= n: break
        x, y = k.R.uniform(box[0], box[1]), k.R.uniform(box[2], box[3]); p, N = drop(tr, x, y, z)
        if p is None or abs(N[2]) < flat or p[2] < low: continue
        N = N * np.sign(N[2]); tuft(k, p - N * .02, unit(N + A(0, 0, 1)), s * k.R.uniform(.6, 1.4), ms[k.R.randint(len(ms))], k.R.randint(5, 9), t=(LANCE, OVAL, HEART)[k.R.randint(3)], W=k.R.uniform(.25, .55)); done += 1

# ================================================================= the trees
def aerial(k, top, foot, r=.05, b=.1): p = spline([top, (top * .6 + foot * .4) + A(*k.R.uniform(-.25, .25, 2), 0), (top * .25 + foot * .75) + A(*k.R.uniform(-.25, .25, 2), 0), foot], 9); k.tube(p, r * np.array([1, .9, .85, .8, .8, .85, .95, 1.2, 1.7]), 'JBark', 5, k.R.uniform(.3, .7), b); return p
@piece('trees', 64000, reach=3.2)
def jg_fig(k):
    """the strangler fig: a cage of grown-together roots, boards of root to walk between, curtains of hanging roots, a wide crown"""
    R = k.R; H = 13.5; core = trunk(k, H, 1.05, .7, [(a, o, h * 1.25, th) for a, o, h, th in ((-1.95, 4.6, 3.4, .42), (-1.05, 4.2, 2.8, .38), (-.1, 4.7, 3.6, .45), (.8, 4.3, 3.0, .4), (1.75, 4.6, 3.6, .44), (2.75, 4.3, 2.7, .38), (3.55, 4.6, 3.3, .4))], 3, nu=40, nv=18, flare=.3)
    for i in range(15):   # the roots of the strangler wind round the old trunk
        a0 = T * i / 15 + R.uniform(-.1, .1); turn = R.uniform(-1.1, 1.1); n = 20; t = np.linspace(0, 1, n); rr = 1.25 - .45 * t + .75 * np.exp(-t * 14) + .10 * np.sin(t * 13 + i); a = a0 + turn * t + .16 * np.sin(t * 9 + i * 2); c = np.array([core(q) for q in t]); p = np.stack([c[:, 0] + np.cos(a) * rr, c[:, 1] + np.sin(a) * rr, t * (H - .3) - .1], 1); k.tube(p, (.17 + .12 * np.exp(-t * 9)) * R.uniform(.7, 1.35) * (1 + .15 * nz(p * 1.4, 3)), 'JBark', 7, R.uniform(.35, .75), .4 + .3 * np.exp(-t * 5))
    top = core(1.0); pads = [(0, 0, 20.0, 4.0, 1.9)] + [(cos(a) * d, sin(a) * d, z, r, r * .40) for a, d, z, r in ((-1.7, 6.6, 16.2, 3.3), (-.75, 7.6, 17.9, 3.2), (.15, 6.9, 16.0, 3.3), (1.1, 7.6, 18.3, 3.3), (2.05, 6.8, 16.4, 3.2), (3.0, 7.7, 17.7, 3.3), (3.85, 6.9, 15.8, 3.1))] + [(cos(a) * 3.2, sin(a) * 3.2, 19.4, 2.7, 1.5) for a in (-1.2, .5, 2.4)]
    tree_top(k, top, [p[:3] for p in pads], .55, n=9, fork=2, seg=10)
    for x, y, z, r, h in pads: pad(k, (x, y, z), (r, r, h), int(330 * (r / 3.5) ** 2), 'JLeaf', OVAL, .78, .40, 'JTeal' if R.uniform() < .4 else 'JLime', .22)
    for i in range(46):   # hanging roots, some reach the ground and hold the crown
        x, y, z, r, h = pads[R.randint(len(pads))]; a, q = R.uniform(0, T), r * R.uniform(.2, .8); tp = A(x + cos(a) * q, y + sin(a) * q, z - h * .4); d = math.hypot(tp[0], tp[1]); ground = i < 9 and d > 4.6; aerial(k, tp, A(tp[0] + R.uniform(-.4, .4), tp[1] + R.uniform(-.4, .4), -.1 if ground else tp[2] - R.uniform(4, 10)), .15 if ground else R.uniform(.022, .05), .05 if ground else np.linspace(.1, .8, 9))
    for i in range(7): x, y, z, r, h = pads[1 + i % 7]; p = np.array([core(.75)[0], core(.75)[1], 9.5]) + A(*R.uniform(-1, 1, 3)); liana(k, p, (x, y, z - h * .5), R.uniform(1.5, 3.5), .05, leaf='JLime' if i % 2 else 'JTeal')
    for _ in range(16): t = R.uniform(.12, .85); a = R.uniform(0, T); c = core(t); d = A(cos(a), sin(a), .35); tuft(k, c + d * (1.30 - .45 * t), d, R.uniform(.6, 1.1), ('JLime', 'JTeal', 'JLeaf', 'JWine')[R.randint(4)], 8, LANCE, .24)
    for _ in range(9): t = R.uniform(.15, .7); a = R.uniform(-2.6, -.4); c = core(t); d = A(cos(a), sin(a), .3); flower(k, c + d * (1.42 - .45 * t), d, .3, 'JPink' if _ % 3 else 'JViolet', 5)
def kapok(k, H, seed, lean, crown, pal, buds=0):
    R = k.R; fins = [(T * i / 5 + R.uniform(-.25, .25) + .4, R.uniform(2.3, 3.4), R.uniform(2.6, 4.4), R.uniform(.26, .36)) for i in range(5)]; core = trunk(k, H, .72, .42, fins, seed, 'JPale', lean, 32, 18, .35); top = core(1.0); pads = [tuple(top + A(x, y, z)) + (r, h) for x, y, z, r, h in crown]; tree_top(k, core(.94), [p[:3] for p in pads], .34, 'JPale', 7, 1, seg=8)
    for i, (x, y, z, r, h) in enumerate(pads): pad(k, (x, y, z), (r, r, h), int((125 if i % 2 else 215) * (r / 3) ** 2), pal[0], HAND if i % 2 else OVAL, .95 if i % 2 else .80, .95 if i % 2 else .42, pal[1], .28)
    for i in range(9): x, y, z, r, h = pads[R.randint(len(pads))]; a = R.uniform(0, T); tp = A(x + cos(a) * r * .7, y + sin(a) * r * .7, z - h * .3); p = aerial(k, tp, tp - A(0, 0, R.uniform(4, 9)), .035, np.linspace(.1, .8, 9)); twine(k, p, 'JLime', .7, .4)
    for _ in range(9): t = R.uniform(.2, .9); a = R.uniform(0, T); d = A(cos(a), sin(a), .4); tuft(k, core(t) + d * .62, d, R.uniform(.5, .9), ('JLime', 'JTeal', 'JWine')[R.randint(3)], 7, LANCE, .22)
    if buds:
        for x, y, z, r, h in pads:
            for d in ball_dirs(R, buds, .25): flower(k, A(x, y, z) + d * (r, r, h) * 1.02, d, .34, pal[2], 5, None, open_=.9)
@piece('trees', 27000, reach=3)
def jg_kapok_a(k): kapok(k, 16.5, 2, (.8, .5), ((0, 0, 4.0, 3.5, 1.3), (5.6, -1.4, 1.6, 2.9, 1.0), (-5.0, -2.4, 2.6, 2.9, 1.0), (-2.7, 4.7, .9, 2.9, 1.0), (3.3, 4.6, 2.9, 2.7, 1.0), (1.2, -5.2, .3, 2.6, .9)), ('JLeaf', 'JLime', 'JPink'))
@piece('trees', 27000, reach=3)
def jg_kapok_b(k): kapok(k, 14.0, 7, (-1.4, .4), ((0, 0, 3.6, 3.1, 1.2), (4.9, 1.9, 1.0, 2.8, .95), (-5.0, 1.0, 2.4, 2.9, 1.0), (-1.0, -4.8, 1.0, 2.7, .95), (1.0, 5.0, 2.2, 2.6, .95)), ('JTeal', 'JLeaf', 'JOrange'), 16)
def palm(k, H, bow, n, L, seed, m, m2, nuts=True):
    R = k.R; t = np.linspace(0, 1, 30); p = np.stack([bow[0] * t ** 1.7, bow[1] * t ** 1.7, H * t - .1], 1); k.tube(p, (.17 - .06 * t + .15 * np.exp(-t * 16)) * (1 + .13 * (np.arange(30) % 2)), 'JPale', 9, .45 + .2 * (np.arange(30) % 2), .3, smooth=True); c = p[-1]
    for i in range(12): a = R.uniform(0, T); k.tube([(cos(a) * .15, sin(a) * .15, .12), (cos(a) * .45, sin(a) * .45, .0), (cos(a) * .7, sin(a) * .7, -.1)], (.05, .04, .02), 'JBark', 5, .4, .3)
    for i in range(n):
        a = i * 2.399963 + .2; e = 1.15 - 1.55 * (i / n) ** .9 + R.uniform(-.1, .1); ll = L * R.uniform(.88, 1.08); s = np.linspace(0, 1, 9); r = np.cos(e) * s * ll * (1 - .16 * s); z = np.sin(e) * s * ll - .42 * ll * s ** 2.3; w = .12 * ll * np.sin(s * 2) * R.uniform(-1, 1); P = c + np.stack([np.cos(a) * r - np.sin(a) * w, np.sin(a) * r + np.cos(a) * w, z + .1], 1); frond(k, P, 21, lambda u: ll * (.30 * np.sin(np.clip(u * .88 + .12, 0, 1) * pi) ** .6 + .03), .115, m if i % 4 else m2, sag=.55, r=.045, start=.14, vee=.3)
    k.lathe([(.13, -.5), (.19, -.2), (.16, .15), (.05, .5), (.01, .9)], c, 'JLime', 9, .5)
    if nuts: [k.ball(c + A(cos(a) * .28, sin(a) * .28, -.32 - .16 * (i % 2)), (.13, .13, .16), 'JOrange' if i % 3 else 'JLime', 8, .5) for i, a in enumerate(np.arange(8) * T / 8)]
@piece('trees', 9000)
def jg_palm_a(k): palm(k, 7.0, (1.3, -.3), 15, 3.3, 1, 'JLime', 'JLeaf')
@piece('trees', 9000)
def jg_palm_b(k): palm(k, 5.3, (-1.0, .5), 14, 2.9, 4, 'JTeal', 'JLeaf'); 
@piece('trees', 7000)
def jg_banana(k):
    R = k.R
    for (x, y, h, n, s) in ((0, 0, 1.5, 8, 1.0), (.75, .45, .9, 5, .68)):
        k.tube([(x, y, -.05), (x + .03, y, h * .5), (x, y, h)], (.17 * s, .13 * s, .10 * s), 'JLime', 10, lambda v: .35 + .3 * np.sin(np.arctan2(v[:, 1] - y, v[:, 0] - x) * 5), .1)
        for i in range(n):
            a = i * 2.399963 + x * 2; e = R.uniform(.75, 1.25) - .55 * i / n; L = 1.95 * s * R.uniform(.85, 1.1); D = A(cos(a) * cos(e), sin(a) * cos(e), sin(e)); p = stem(k, (x, y, h * .85), A(x, y, h) + D * .45 * s, .045 * s, 'JLime', .05, 4, .7, .1, .3); cutleaf(k, p[-1], D, (-cos(a) * sin(e), -sin(a) * sin(e), cos(e)), L, L * .40, ('JLime', 'JLeaf', 'JLime')[i % 3], 11, .22, .30, .52, R.uniform(.4, .65), .3, torn=.55, sag=.18)
    p = stem(k, (0, 0, 1.5), (.55, -.62, 1.25), .05, 'JLime', .35, 8, .6); e = p[-1]; [k.tube(spline([e + A(cos(a) * .06, sin(a) * .06, .3 - .16 * j), e + A(cos(a) * .17, sin(a) * .17, .33 - .16 * j), e + A(cos(a) * .19, sin(a) * .19, .45 - .16 * j)], 5), (.02, .035, .037, .03, .01), 'JLime', 5, .85) for j in range(3) for a in np.arange(7) * T / 7 + j * .4]; k.tube([e, e - A(0, 0, .3)], .018, 'JLime', 5, .5); k.ball(e - A(0, 0, .42), (.10, .10, .19), 'JWine', 10, .6)
@piece('trees', 9000)
def jg_treefern(k):
    R = k.R; t = np.linspace(0, 1, 16); p = np.stack([.25 * np.sin(t * 2), .1 * t, 2.7 * t - .1], 1); k.tube(p, .13 + .09 * np.exp(-t * 8) + .02 * (np.arange(16) % 2), 'JBark', 9, .3, .7); c = p[-1]
    for i in range(26): a = R.uniform(0, T); z = R.uniform(.2, 2.5); q = p[int(z / 2.7 * 15)]; leaves(k, [q + A(cos(a), sin(a), 0) * .12], [A(cos(a), sin(a), -1.2)], A(cos(a), sin(a), 1), .35, .09, THIN, 'Straw', .4, .3)
    for i in range(15):
        a = i * 2.399963; e = .95 - .95 * i / 15; L = 2.0 * R.uniform(.88, 1.1); s = np.linspace(0, 1, 8); r = np.cos(e) * s * L; z = np.sin(e) * s * L - .40 * L * s ** 2.4; frond(k, c + np.stack([np.cos(a) * r, np.sin(a) * r, z], 1), 19, lambda u: L * (.26 * np.sin(np.clip(u * .8 + .2, 0, 1) * pi) ** .8 + .015), .27, 'JLime' if i % 3 == 0 else 'JLeaf', t=LANCE, lean=.25, sag=.18, r=.028, start=.1, vee=.1)
    for i in range(5): a = i * T / 5 + .3; u = np.linspace(0, 1, 16); th = u * 7; rr = .16 * (1 - u) ** .8 * (u > .35) + 0; q = c + np.stack([np.cos(a) * (.1 + .25 * u), np.sin(a) * (.1 + .25 * u), .75 * np.minimum(u * 1.8, 1) - 0 * u], 1); q += np.stack([np.cos(a) * np.sin(th) * rr, np.sin(a) * np.sin(th) * rr, np.cos(th) * rr], 1); k.tube(q, np.linspace(.03, .012, 16), 'JLime', 5, .7, .3)
def dead_log(k, L, r, m='JBark', seed=1, flat=False, hollow=True, nu=54, nv=22):
    """a fallen trunk along x"""
    u = np.linspace(0, 1, nu); a = np.arange(nv) * T / nv; uu, aa = np.meshgrid(u, a, indexing='ij'); x = (uu - .5) * L; rr = r * (1.12 - .24 * uu) * (1 + .07 * np.sin(aa * 7 + x * .5) + .09 * nz(np.stack([x * .6, np.cos(aa) * 1.8, np.sin(aa) * 1.8 + seed], -1), 3)); y = np.cos(aa) * rr; z = np.sin(aa) * rr
    if flat: top = r * .52; z = np.where(z > top, top + .06 * nz(np.stack([x * 1.3, y * 1.5, x * 0], -1), 5), z)
    y = y + .35 * np.sin(uu * 3 + seed) * (L / 18); return np.stack([x, y, z], -1)
def ring_end(k, P, x, sgn, m='Wood'):
    c = P.mean(0); [k.add(np.concatenate([(c + (P - c) * f0 + A(sgn * d0, 0, 0)), (c + (P - c) * f1 + A(sgn * d1, 0, 0))]), np.stack([np.arange(len(P)), (np.arange(len(P)) + 1) % len(P), (np.arange(len(P)) + 1) % len(P) + len(P), np.arange(len(P)) + len(P)], 1)[:, ::1 if sgn > 0 else -1], m, g, 0.05) for f0, f1, d0, d1, g in ((1, .8, 0, .04, .4), (.8, .55, .04, .02, .75), (.55, .3, .02, -.12, .3), (.3, .02, -.12, -.5, .05))]
@piece('trees', 17000)
def jg_log_bridge(k):
    P = dead_log(k, 18, 1.45, flat=True, nu=80, nv=26); P[..., 2] -= 1.45 * .52; top = P[..., 2] > -.12; k.net(P, 'JBark', False, True, g=np.where(top, .62, .4), b=np.where(top, .45, .5), flip=True); [ring_end(k, P[i], 0, s) for i, s in ((0, -1), (-1, 1))]; k.low = -2.4; R = k.R
    for i in range(9): a = i * T / 9 + .2; c = P[0].mean(0); d = A(-.55, cos(a), sin(a)); limb(k, [c + d * (.2, 1.1, 1.1), c + d * (1.2, 1.9, 1.7), c + d * (1.6, 2.3 + R.uniform(0, .8), 1.9 + R.uniform(-.3, .4)) - A(0, 0, .5)], .28, .06, n=7, seg=8, moss=.6)
    for x, s in ((5.2, 1), (7.4, -1), (1.5, 1)): y = P[int((x / 18 + .5) * 79)][:, 1].mean(); limb(k, [(x, y + s * 1.1, -.7), (x + .5, y + s * 1.9, -.4), (x + 1.0, y + s * 2.6, .4), (x + 1.2, y + s * 3.0, 1.3)], .24, .05, n=7, seg=8)
    for i in range(20): x = R.uniform(-8.5, 8.5); y = P[int((x / 18 + .5) * 79)][:, 1].mean(); s = R.choice((-1, 1)); tuft(k, (x, y + s * R.uniform(1.15, 1.4), R.uniform(-.35, -.05)), (0, s * .8, 1), R.uniform(.4, .8), ('JLime', 'JLeaf', 'JTeal')[i % 3], 7, LANCE, .25)
    for i in range(16): x = R.uniform(-8.5, 8.5); y = P[int((x / 18 + .5) * 79)][:, 1].mean(); s = R.choice((-1, 1)); p = A(x, y + s * 1.42, -.5) + np.stack([.1 * np.sin(np.arange(7)), 0 * np.arange(7), -.32 * np.arange(7) * R.uniform(.5, 1.1)], 1); k.tube(p, .02, 'JLeaf', 4, .4, np.linspace(0, .6, 7)); twine(k, p, 'JLime' if i % 2 else 'JTeal', .28, .26)
    for i in range(9): x = R.uniform(-8, 8); y = P[int((x / 18 + .5) * 79)][:, 1].mean() - 1.35; [k.lathe([(.01, .0), (.16, .0), (.17, .03), (.10, .07), (.01, .08)], (x + j * .14, y, -.5 - j * .15), 'JOrange', 10, .7) for j in range(3)]
@piece('trees', 7000)
def jg_log(k):
    P = dead_log(k, 5, .48, seed=5, nu=34, nv=18); P[..., 2] += .40; k.net(P, 'JBark', False, True, g=.45, b=.55, flip=True); [ring_end(k, P[i], 0, s) for i, s in ((0, -1), (-1, 1))]; R = k.R; limb(k, [(.8, -.2, .6), (1.2, -.7, .9), (1.4, -1.2, 1.5)], .16, .04, n=6, seg=7); [k.lathe([(.01, 0), (.15, 0), (.17, .025), (.1, .06), (.01, .07)], (R.uniform(-2, 2), -.45 + R.uniform(-.04, .06), R.uniform(.3, .6)), 'JOrange', 10, R.uniform(.5, .9)) for _ in range(14)]; overgrow(k, (-2.2, 2.2, -.4, .4), 10, .38); [k.lathe([(.02, 0), (.015, .1), (.07, .11), (.05, .16), (.01, .18)], (R.uniform(-2, 2), R.uniform(-.2, .15), .82), 'JGlow', 8, .6) for _ in range(7)]
@piece('trees', 7000)
def jg_stump(k):
    R = k.R; trunk(k, 1.5, .62, .55, [(i * T / 6 + R.uniform(-.2, .2), R.uniform(1.2, 1.9), .8, .2) for i in range(6)], 5, nu=36, nv=9); q = k.v[0].reshape(36, 9, 3)[:, -1] + A(0, 0, 0); a = np.arange(36); q = q + np.stack([0 * a, 0 * a, .22 * np.abs(nz(np.stack([np.cos(a * T / 36) * 3, np.sin(a * T / 36) * 3, a * 0], 1), 3))], 1); k.add(np.concatenate([k.v[0].reshape(36, 9, 3)[:, -1], q]), np.stack([a, (a + 1) % 36, (a + 1) % 36 + 36, a + 36], 1), 'JBark', .5, .4); c = q.mean(0); [k.add(np.concatenate([c + (q - c) * f0 - A(0, 0, d0), c + (q - c) * f1 - A(0, 0, d1)]), np.stack([np.arange(36), (np.arange(36) + 1) % 36, (np.arange(36) + 1) % 36 + 36, np.arange(36) + 36], 1), 'Wood', g) for f0, f1, d0, d1, g in ((1, .8, 0, .05, .5), (.8, .4, .05, .12, .8), (.4, .01, .12, .4, .2))]; overgrow(k, (-1.4, 1.4, -1.4, 1.4), 9, .4, flat=.2); [k.lathe([(.03, 0), (.02, .16), (.12, .17), (.09, .25), (.01, .29)], (cos(a) * .75, sin(a) * .75 , .25), 'JGlow', 9, .6) for a in (-2.2, -1.9, -1.6)]

# ================================================================= the plants
@piece('plants', 5000)
def jg_fern_big(k):
    for i in range(13): a = i * 2.399963; e = 1.2 - .85 * i / 13; L = 1.45 * k.R.uniform(.85, 1.1); s = np.linspace(0, 1, 7); r = np.cos(e) * s * L; z = np.sin(e) * s * L - .42 * L * s ** 2.2; frond(k, np.stack([np.cos(a) * r, np.sin(a) * r, z + .05], 1), 16, lambda u: L * (.25 * np.sin(np.clip(u * .78 + .22, 0, 1) * pi) ** .8 + .015), .3, ('JLime', 'JLeaf', 'JLeaf')[i % 3], t=LANCE, lean=.2, sag=.12, r=.016, start=.14, vee=.1)
@piece('plants', 5000)
def jg_monstera(k):
    R = k.R
    for i in range(11): a = i * 2.399963; e = 1.25 - .85 * i / 11; h = R.uniform(.7, 1.05) * (1.15 - .4 * i / 11); p = stem(k, (cos(a) * .06, sin(a) * .06, 0), (cos(a) * cos(e) * h * 1.2, sin(a) * cos(e) * h * 1.2, sin(e) * h + .1), .022, 'JLeaf', .12, 6); L = R.uniform(.62, .85); cutleaf(k, p[-1], (cos(a), sin(a), -.25 + .35 * e), (-cos(a) * .2, -sin(a) * .2, 1), L, L * .92, 'JLeaf' if i % 3 else 'JLime', 6, .42, .5, .32, R.uniform(.4, .7), .4, 'heart')
@piece('plants', 5000)
def jg_calathea(k):
    R = k.R
    for i in range(15): a = i * 2.399963; e = 1.3 - .8 * i / 15; h = R.uniform(.35, .6) * (1.2 - .4 * i / 15); p = stem(k, (cos(a) * .05, sin(a) * .05, 0), (cos(a) * cos(e) * h * 1.2, sin(a) * cos(e) * h * 1.2, sin(e) * h + .05), .014, 'JWine', .1, 5, .6); L = R.uniform(.45, .62); bigleaf(k, p[-1], (cos(a), sin(a), .1 + .5 * e), (-cos(a) * .4, -sin(a) * .4, 1), L, L * .52, 'JWine' if i % 5 == 4 else 'JTeal' if i % 2 else 'JLime', 'oval', 11, 7, .3, .02, 6, .16, .5, .4, .34)
@piece('plants', 5000)
def jg_elephant_ear(k):
    R = k.R
    for i in range(8): a = i * 2.399963 + .5; h = (2.0, 1.75, 1.6, 1.4, 1.25, 1.0, .8, .6)[i]; o = (.35, .7, .8, .95, 1.0, .95, .8, .7)[i]; p = stem(k, (cos(a) * .08, sin(a) * .08, 0), (cos(a) * o, sin(a) * o, h), .04, 'JLime', .16, 7, .6, 0, .4); L = (1.7, 1.6, 1.5, 1.4, 1.2, 1.0, .85, .7)[i]; bigleaf(k, p[-1] , (cos(a), sin(a), -.35), (cos(a) * .3, sin(a) * .3, 1), L, L * .82, ('JLeaf', 'JTeal', 'JLime')[i % 3], 'heart', 12, 11, .28, .025, 6, .10, .48, .42, .16)
@piece('plants', 5000)
def jg_heliconia(k):
    R = k.R
    for i in range(8): a = i * 2.399963; h = R.uniform(.5, .9); D = A(cos(a) * .5, sin(a) * .5, 1); p = stem(k, (cos(a) * .1, sin(a) * .1, 0), A(cos(a) * .3, sin(a) * .3, h), .025, 'JLime', .05, 5, .5); L = R.uniform(.8, 1.1); bigleaf(k, p[-1], D, (-cos(a), -sin(a), .5), L, L * .34, 'JLeaf' if i % 2 else 'JLime', 'long', 9, 5, .45, .02, 8, .2, .5, .35, .2)
    for j, (x, y, h) in enumerate(((0, -.05, 1.75), (.28, .1, 1.45), (-.27, .0, 1.3))):
        t = np.linspace(0, 1, 9); p = np.stack([x + x * .5 * t, y - .32 * np.maximum(t - .5, 0) ** 1.4 * 2, h * np.minimum(t * 1.35, 1.0) - .5 * np.maximum(t - .72, 0) ** 1.2], 1); k.tube(p, .02, 'JOrange', 5, .3, np.linspace(0, .5, 9)); a0 = R.uniform(0, 3)
        for i in range(7): u = .52 + .075 * i; c = np.array([np.interp(u, t, p[:, q]) for q in range(3)]); s = 1 if i % 2 else -1; d = A(s * cos(a0), s * sin(a0) * .6, .55 - .1 * i); L = .34 - .025 * i; leaves(k, [c, c + A(0, 0, .015)], [d, d + A(0, 0, .25)], [A(0, 0, 1)] * 2, [L, L * .8], [L * .42, L * .3], tpl((0, .3, 1), (.7, 1, 0), .5, -.1), 'JOrange', [.35, .9], .5)
@piece('plants', 5000)
def jg_orchid(k):
    R = k.R; tuft(k, (0, 0, 0), (0, 0, 1), .5, 'JLeaf', 9, OVAL, .3, .55)
    for i, a in enumerate((-2.3, -1.2, -.2, 1.6)):
        L = R.uniform(.7, .95); p = spline([(0, 0, 0), (cos(a) * .15, sin(a) * .15, L * .65), (cos(a) * .4, sin(a) * .4, L), (cos(a) * .72, sin(a) * .72, L * .78)], 12); k.tube(p, .011, 'JLime', 4, .5, np.linspace(0, .7, 12)); m = 'JPink' if i % 2 else 'JViolet'
        for j in range(5, 12, 1): d = unit(A(cos(a) * .4, sin(a) * .4 - .7, .55)); flower(k, p[j] + d * .03, d, .13, m, 5, 'JCream', PETAL, .25, .55, .6)
@piece('plants', 5000)
def jg_bromeliad(k):
    R = k.R
    for j, (n, e, L, g) in enumerate(((11, .35, .62, .3), (10, .75, .58, .55), (8, 1.15, .46, .8))): a = np.arange(n) * T / n + j; D = np.stack([np.cos(a) * cos(e), np.sin(a) * cos(e), 0 * a + sin(e)], 1); U = np.stack([-np.cos(a) * sin(e), -np.sin(a) * sin(e), 0 * a + cos(e)], 1); leaves(k, np.stack([np.cos(a) * .06, np.sin(a) * .06, .05 + 0 * a], 1), D, U, L * R.uniform(.9, 1.1, n), .13, tpl((0, .25, .55, .8, 1), (.8, 1, .85, .55, 0), .3, .5), ('JTeal', 'JWine', 'JPink')[j], g, .3)
    k.lathe([(.001, .0), (.11, .001)], (0, 0, .30), 'JGlow', 12, .8); [flower(k, (cos(a) * .07, sin(a) * .07, .36), (cos(a) * .6, sin(a) * .6, 1), .1, 'JViolet', 4, 'JCream') for a in np.arange(4) * T / 4]
@piece('plants', 6000)
def jg_pitcher(k):
    """pitcher plants: jugs that eat flies, 1.4 m"""
    R = k.R
    for i, (x, y, h, a, m) in enumerate(((0, 0, 1.35, -1.6, 'JWine'), (.42, .2, .95, -.7, 'JLime'), (-.42, .1, 1.05, -2.5, 'JWine'), (.1, -.42, .65, -1.4, 'JLime'))):
        n = 18; prof = np.array([(.03, 0), (.06, .12), (.14, .34), (.19, .55), (.18, .72), (.13, .84), (.15, .92), (.19, .95)]) * (h * .75, h); aa, j = np.meshgrid(np.arange(n) * T / n, np.arange(8), indexing='ij'); r = prof[j, 0]; z = prof[j, 1]; bend = .16 * h * (z / h) ** 2; P = np.stack([x + np.cos(aa) * r + cos(a) * bend, y + np.sin(aa) * r + sin(a) * bend, z + (np.cos(aa - a) * -.07 * h) * (z / h) ** 6], -1); k.net(P, m, True, False, g=np.clip(.35 + .35 * (z / h) + .22 * np.sin(aa * 6 + z * 14), 0, 1), b=.35 * (z / h)); k.net(P * (1, 1, 1) + (P.mean(0, keepdims=True) - P) * (.12, .12, 0), 'JWine', True, False, g=.15, flip=True, dark=.6); k.tube(P[:, 7], .035 * h, 'JPink', 6, .75, .35, closed=True)
        c = P[:, 7].mean(0); d = A(cos(a), sin(a), 0); bigleaf(k, c - d * .19 * h * .75, d * .8 + A(0, 0, .75), A(0, 0, 1) - d * .5, .42 * h, .36 * h, m, 'oval', 7, 7, .55, .02, 4, .1, .7, .35, .25); k.lathe([(.001, 0), (.11 * h, .001)], c - A(0, 0, .16 * h), 'JGlow', 10, .55)
    tuft(k, (0, 0, .02), (0, 0, 1), .7, 'JLeaf', 10, LANCE, .2); tuft(k, (.2, -.1, .02), (0, 0, 1), .5, 'JLime', 8, LANCE, .2)
def shroom(k, at, h, r, m='JGlow', lean=(0, 0), stemm='JCream'):
    at = np.asarray(at, float); c = at + A(lean[0], lean[1], h); k.tube(spline([at, at + A(lean[0] * .2, lean[1] * .2, h * .5), c], 5), np.linspace(r * .24, r * .13, 5), stemm, 7, .5, .0); k.lathe([(r * .3, -.02 * r), (r * .82, -.10 * r), (r, -.06 * r), (r * .95, .12 * r), (r * .72, .38 * r), (r * .35, .55 * r), (.001, .6 * r)], c, m, 16, lambda v: np.clip(.35 + .5 * nz(v * 14, 2) + .3 * (v[:, 2] - c[2] < 0), 0, 1), .0); 
@piece('plants', 5000)
def jg_mush_glow(k):
    R = k.R; [shroom(k, (x, y, -.02), h, r, 'JGlow' if i % 4 else 'JNight', (R.uniform(-.1, .1), R.uniform(-.12, .04))) for i, (x, y, h, r) in enumerate(((.0, .05, .85, .34), (.38, -.06, .55, .24), (-.36, -.02, .62, .27), (.15, -.35, .34, .17), (-.18, -.36, .26, .13), (.55, -.32, .22, .11), (-.6, -.26, .3, .14), (-.5, .32, .42, .19), (.45, .34, .45, .2), (.0, -.55, .15, .08)))]; tuft(k, (.2, .2, 0), (0, 0, 1), .4, 'JTeal', 7); tuft(k, (-.3, .1, 0), (0, 0, 1), .35, 'JLeaf', 7)
@piece('plants', 5000)
def jg_glowflower(k):
    """opens at night: petals with their own light"""
    R = k.R
    for i, (x, y, h, r) in enumerate(((0, 0, 1.15, .36), (.42, .1, .85, .27), (-.4, .15, .75, .28), (.18, -.4, .52, .22), (-.3, -.3, .4, .16))):
        d = unit(A(x * .8, y * .5 - .45, 1)); p = stem(k, (x * .3, y * .3, 0), (x, y, h), .02, 'JTeal', .1, 7, .5, 0, .5); flower(k, p[-1], d, r, 'JNight' if i % 2 == 0 else 'JGlow', 7, None, PETAL, .45, .55, .6, 2); k.lathe([(.02, -.05), (.06, .02), (.07, .09)], p[-1], 'JTeal', 8, .5); a = np.arange(5) * T / 5; [k.tube([p[-1], p[-1] + d * r * .8 + A(cos(q), sin(q), 0) * .05], (.006, .012), 'JCream', 4, .9, .7) for q in a]
        bigleaf(k, p[2], (cos(i * 2.4), sin(i * 2.4), .35), (0, 0, 1), .5, .24, 'JTeal', 'oval', 8, 5, .4, .03, 5, .15, .4)
    tuft(k, (0, 0, 0), (0, 0, 1), .6, 'JTeal', 9, OVAL, .35)
@piece('plants', 4000)
def jg_reeds(k):
    R = k.R; n = 60; a = R.uniform(0, T, n); r = np.sqrt(R.uniform(0, 1, n)) * .75; P = np.stack([np.cos(a) * r * 1.3, np.sin(a) * r * .7, 0 * a - .1], 1); leaves(k, P, np.stack([np.cos(a) * .22, np.sin(a) * .22, 0 * a + 1], 1), np.stack([-np.cos(a), -np.sin(a), 0 * a + .2], 1), R.uniform(1.0, 2.0, n), .06, tpl((0, .4, .75, 1), (.7, 1, .7, 0), .2, .25), 'JLime', R.uniform(.25, .8, n), .15)
    for i in range(9): x, y = R.uniform(-.8, .8), R.uniform(-.4, .4); h = R.uniform(1.4, 1.95); q = A(x * 1.15, y * 1.1, h); k.tube([(x, y, -.1), (x * 1.05, y, h * .6), q], .012, 'JLime', 4, .5, (0, .3, .5)); k.lathe([(.012, 0), (.04, .03), (.04, .24), (.012, .27), (.004, .4)], q, 'Leather', 7, .6, .5)
@piece('plants', 5000)
def jg_lily(k):
    """river lilies: pads you could sit on, a flower"""
    R = k.R
    for i, (x, y, r) in enumerate(((0, 0, 1.0), (1.55, .55, .7), (-1.3, .75, .62), (.75, -1.25, .5), (-1.0, -.95, .42))):
        o = R.uniform(0, T); f = lambda u, v, o=o, r=r, x=x, y=y: np.stack([x + np.cos(o + .06 + u * (T - .12)) * v * r * (1 - .02 * (v > .96)), y + np.sin(o + .06 + u * (T - .12)) * v * r * (1 - .02 * (v > .96)), .015 + .13 * r * ss(.9, 1.0, v) * (r > .55) + .015 * np.sin(u * 40) * v ** 3], -1); v0 = lambda u, v: np.clip(.42 + .25 * (np.cos(u * T * 14) > .8) * (v < .9) + .12 * np.cos(v * 26) * .4 - .2 * (v > .95), 0, 1)
        k.sheet(f, 57 if r > .65 else 41, 8, 'JLime' if i % 2 else 'JTeal', b=.08, g=v0)
    flower(k, (.75, .05, .05), (.1, -.15, 1), .32, 'JPink', 9, 'JOrange', PETAL, .35, .6, .1, 3); flower(k, (-.55, -.75, .04), (0, -.2, 1), .2, 'JCream', 8, 'JOrange', PETAL, .5, .7, .1, 2); k.ball((.2, .95, .05), (.07, .07, .13), 'JPink', 8, .5)
@piece('plants', 3000)
def jg_grass(k):
    R = k.R; n = 95; a = R.uniform(0, T, n); r = np.sqrt(R.uniform(0, 1, n)) * .6; leaves(k, np.stack([np.cos(a) * r, np.sin(a) * r, 0 * a - .03], 1), np.stack([np.cos(a) * .6, np.sin(a) * .6, R.uniform(.7, 1.6, n)], 1), (0, 0, 1), R.uniform(.35, .85, n), .045, tpl((0, .35, .7, 1), (.8, 1, .7, 0), .2, .55), 'JLime', R.uniform(.15, .75, n), .15); tuft(k, (.1, 0, 0), (0, 0, 1), .45, 'JLeaf', 8, LANCE, .3); [flower(k, (cos(q) * .4, sin(q) * .4, .42 + .1 * i), (0, -.4, 1), .07, ('JViolet', 'JCream')[i % 2], 5) for i, q in enumerate((.4, 2.2, 3.9, 5.1))]; [k.tube([(cos(q) * .35, sin(q) * .35, 0), (cos(q) * .4, sin(q) * .4, .42 + .1 * i)], .006, 'JLime', 3, .5, (0, .4)) for i, q in enumerate((.4, 2.2, 3.9, 5.1))]
def curtain(k, W, n, lo, hi, m, m2, fl, deep=.5):
    R = k.R; k.low = -9; x = np.linspace(-W / 2, W / 2, n) + R.uniform(-.12, .12, n); y = R.uniform(-deep, deep, n); base = spline([(-W / 2 - .4, .1, -.05), (-W / 4, -.12, -.22), (0, .1, -.1), (W / 4, -.1, -.25), (W / 2 + .4, .05, -.05)], 26); k.tube(base, .05 * (1 + .3 * np.sin(np.arange(26))), 'JBark', 6, .4, .1); k.tube(base[::-1] + .08 * np.stack([0 * base[:, 0], np.sin(base[:, 0] * 5), np.cos(base[:, 0] * 5)], 1), .03, 'JBark', 5, .6, .1); twine(k, base, m, .12, .42)
    for i in range(n):
        L = R.uniform(lo, hi) * (.65 + .35 * cos(x[i] / W * pi)); s = np.linspace(0, 1, 9); p = np.stack([x[i] + .12 * np.sin(s * 6 + i), y[i] * (.3 + .7 * s) + .08 * np.sin(s * 8 + i * 2), -.12 - L * s], 1); k.tube(p, .013, 'JBark', 3, .4, .1 + .75 * s, caps=False); twine(k, p, m if i % 3 else m2, .24, .30, HEART if i % 2 else LANCE, .55)
        if i % 4 == 1: [flower(k, p[j], (R.uniform(-1, 1), -1, .2), .13, fl, 5, 'JCream') for j in (4, 6, 8)]
@piece('plants', 6000, low=-9)
def jg_vine_hang_a(k): curtain(k, 5.0, 17, 3.2, 6.0, 'JLeaf', 'JLime', 'JPink')
@piece('plants', 6000, low=-9)
def jg_vine_hang_b(k): curtain(k, 3.2, 12, 2.4, 6.0, 'JTeal', 'JLeaf', 'JOrange', .35)
@piece('plants', 12000)
def jg_vine_arch(k):
    """vines grown over a path, 7 m free, 5 m high"""
    R = k.R
    for i in range(8):
        y = R.uniform(-.8, .8); t = np.linspace(0, 1, 26); a = pi * t; w = 4.0 + R.uniform(-.25, .35); h = 5.1 + R.uniform(-.35, .4); p = np.stack([-np.cos(a) * w, y * np.cos(t * 5 + i) + .3 * np.sin(t * 9 + i * 2), np.sin(a) ** .72 * h - .1], 1); k.tube(p, (.14 if i < 3 else .07) * (1 + .7 * np.exp(-np.minimum(t, 1 - t) * 18)), 'JBark', 7, R.uniform(.3, .6), .55); twine(k, p[2:-2], ('JLeaf', 'JLime', 'JTeal')[i % 3], (.17 if i < 5 else .26), .55, OVAL if i % 2 else HEART, .4)
    for i in range(30): x = R.uniform(-3.5, 3.5); z = 5.0 * (1 - (x / 4.1) ** 2) ** .4; L = R.uniform(.7, 1.9) * (1.2 if abs(x) > 1.8 else .75); s = np.linspace(0, 1, 6); p = np.stack([x + .06 * np.sin(s * 7), R.uniform(-.7, .7) + 0 * s, z - L * s], 1); k.tube(p, .012, 'JBark', 3, .4, .1 + .6 * s, caps=False); twine(k, p, 'JLime' if i % 2 else 'JLeaf', .22, .28); i % 3 == 0 and flower(k, p[-1], (0, -.6, -.5), .16, ('JViolet', 'JPink')[i % 2], 5)
    [tuft(k, (s * 4.0 + R.uniform(-.5, .5), R.uniform(-.8, .8), 0), (0, 0, 1), .9, m, 9, LANCE, .25) for s in (-1, 1) for m in ('JLeaf', 'JLime', 'JTeal')]
@piece('plants', 6000, low=-6)
def jg_canopy(k):
    """a piece of crown that hangs into the picture, 8 x 4 m, pivot in the middle on top"""
    k.low = -6; R = k.R; p = limb(k, [(-4.0, .3, -.25), (-1.6, -.1, -.1), (1.2, .2, -.3), (4.0, -.1, -.7)], .13, .04, n=6, seg=12)
    for i in range(12): u = R.uniform(.05, 1); c = p[int(u * 11)]; a = R.choice((-1, 1)) * R.uniform(.5, 1.4); e = c + A(cos(a) * .9, sin(a) * 1.7, R.uniform(-.7, .1)); limb(k, [c, (c + e) / 2 + A(0, 0, .15), e], .045, .015, n=4, seg=5); n = 24; q = c + (e - c) * R.uniform(.15, 1.1, n)[:, None] + R.normal(0, .3, (n, 3)) * (1, 1, .45); d = np.stack([R.normal(0, 1, n), R.normal(0, 1, n), 0 * q[:, 0] - .35], 1); leaves(k, q, d + unit(e - c), (0, 0, 1), R.uniform(.6, 1.1, n), .42, HAND if i % 4 == 0 else OVAL, ('JLeaf', 'JLeaf', 'JLime', 'JTeal')[i % 4], None, .45)

# ================================================================= wet stone
def renamed(k, a, b): k.mats[:] = [b if m == a else m for m in k.mats]
def jcliff(k, w, d, h, seed, nu, nv, lean, roots, ferns):
    """a wet wall with roots that hold it, ferns on the ledges and curtains of leaves over the edge"""
    F.cliff(k, w, d, h, seed, nu, nv, lean, 5); renamed(k, 'Rock', 'JRock'); R = k.R; P = k.v[0].reshape(nu, nv, 3); N = unit(np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1))); N = N * np.sign((N * (P - A(0, d, h * .4))).sum(-1, keepdims=True) + 1e-9); k.b[0] = np.clip(k.b[0] + .25 * (nz(P * .35, 4).ravel() > .05), 0, 1)
    def on(u, v): i = int(np.clip(u, 0, 1) * (nu - 1)); j = int(np.clip(v, 0, 1) * (nv - 1)); return P[i, j], N[i, j]
    for i in range(roots):
        u = R.uniform(.16, .84); n = 20; v = np.linspace(R.uniform(.88, .97), R.uniform(.02, .45), n); q = u + np.cumsum(R.normal(0, .009, n)) + .02 * np.sin(v * 14 + i); r0 = R.uniform(.07, .24); L = [on(a, b) for a, b in zip(q, v)]; p = np.array([c + m * r0 * .4 for c, m in L]); p[1:-1] = (p[:-2] + p[1:-1] * 2 + p[2:]) / 4; k.tube(p, np.linspace(r0, r0 * .3, n) * (1 + .15 * np.sin(np.arange(n) * 1.3)), 'JBark', 7, R.uniform(.35, .7), .5)
        if i % 2: j = R.randint(6, 13); m = 8; a = np.linspace(0, 1, m); w2 = [on(q[j] + s_ * .06 * R.uniform(.6, 1.6), v[j] - .22 * s_) for s_ in a]; k.tube(np.array([c + mm * r0 * .2 for c, mm in w2]), np.linspace(r0 * .55, r0 * .15, m), 'JBark', 5, .5, .5)
    n = 0
    while n < ferns:
        c, m = on(R.uniform(.12, .88), R.uniform(.05, .97)); steep = m[2] < .35
        if steep and R.uniform() < .55: continue
        tuft(k, c, unit(m + A(0, 0, .9)), R.uniform(.45, 1.15), ('JLeaf', 'JLime', 'JTeal', 'JLeaf', 'JWine')[R.randint(5)], R.randint(6, 10), (LANCE, OVAL, HEART)[R.randint(3)], R.uniform(.22, .5)); n += 1
    for i in range(ferns // 3): u = R.uniform(.15, .85); c, m = on(u, R.uniform(.72, .9)); L = R.uniform(1.2, 3.2); s_ = np.linspace(0, 1, 7); v = R.uniform(.55, .9); p = np.array([(lambda q: q[0] + q[1] * .12)(on(u + .01 * sin(j * 9), v - j * L / h)) for j in s_]); k.tube(p, .015, 'JLeaf', 3, .4, .1, caps=False); twine(k, p, ('JLime', 'JLeaf', 'JTeal')[i % 3], .2, .34, HEART, .3)
    [flower(k, c + m * .15, m + A(0, -.3, .4), .22, ('JPink', 'JOrange', 'JViolet')[i % 3], 5) for i in range(7) for c, m in [on(R.uniform(.2, .8), R.uniform(.2, .8))]]; k.sharp = 34; k.reach = 3
@piece('stone', 38000)
def jg_cliff_a(k): jcliff(k, 12, 5, 10.8, 23, 116, 84, .14, 12, 46)
@piece('stone', 38000)
def jg_cliff_b(k): jcliff(k, 12.5, 5.5, 11.6, 57, 116, 84, .24, 9, 52)
def boulder(k, size, seed, nu=64, nv=40):
    size = np.array(size); a = np.arange(nu) * T / nu; t = np.linspace(.0, pi * .72, nv); aa, tt = np.meshgrid(a, t, indexing='ij'); u = np.stack([np.cos(aa) * np.sin(tt), np.sin(aa) * np.sin(tt), np.cos(tt)], -1); u = np.sign(u) * np.abs(u) ** .85; P = u * size / 2; D, sh = F.skin(P, u, seed, size.min() / 3.4, ((2.4, .95), (1.1, .8), (.5, .7))); P = P + u * D[..., None]; P[..., 2] += size[2] * .30; k.net(P, 'JRock', True, False, g=.5, b=np.clip(u[..., 2], 0, 1) * .75, dark=sh, flip=True); k.sharp = 32
@piece('stone', 7000)
def jg_boulder_a(k): boulder(k, (3.4, 2.8, 2.9), 21); overgrow(k, (-1.3, 1.3, -1.1, 1.1), 9, .42); [k.rock((x, y, .1), .5 * s_, 'JRock', 2, b=.4) for x, y, s_ in ((1.7, -.9, 1), (-1.6, -1.1, .8), (1.2, -1.5, .6))]
@piece('stone', 7000)
def jg_boulder_b(k): boulder(k, (2.2, 1.9, 1.5), 44, 52, 30); R = k.R; [boulder_small(k, c, r_) for c, r_ in (((1.3, -.4, .2), .75), ((-1.1, -.7, .15), .6), ((.4, -1.2, .1), .45))]; overgrow(k, (-1.2, 1.4, -1, .9), 8, .36)
def boulder_small(k, c, r): k.rock(c, (r * 1.2, r, r * .9), 'JRock', 3, b=.5)
@piece('stone', 18000, low=-2.9)
def jg_bank(k):
    """8 m of river bank, the edge at y 0 (z 0), the water side at -Y going down 2.5 m. Both ends fit the next one"""
    k.low = -2.9; R = k.R; nu, nv = 66, 36; x = np.linspace(-4, 4, nu); w = np.linspace(0, 1, nv); X, W = np.meshgrid(x, w, indexing='ij'); per = lambda q, s_: nz(np.stack([np.cos(X * T / 8) * q * 1.27, np.sin(X * T / 8) * q * 1.27, W * q * 3 + s_], -1), int(s_)); Y = 1.6 - W * 5.0; edge = .30 * per(1.3, 3) + .15 * per(3, 5); Z = -2.6 * ss(1.0 + 0, 4.6, (W * 5.0) - .9 + edge) - .55 * ss(1.5, 1.95, W * 5.0 + edge) ; Z = Z + (.10 * per(4, 7) + .05 * per(9, 9)) * ss(.0, .25, W); Y = Y + .16 * per(5, 11) * ss(1.2, 2.4, W * 5) ; k.net(np.stack([X, Y, Z], -1), 'JMud', g=np.clip(.55 + .25 * per(2.2, 13) - .25 * ss(-.6, -2, Z), 0, 1), b=np.clip(.75 + Z * .55, 0, 1), flip=True); tr = world(k)
    for i in range(16):
        x0 = R.uniform(-3.6, 3.6); n = 12; t = np.linspace(0, 1, n); y = 1.2 - t * R.uniform(2.4, 4.2); xx = x0 + .35 * np.sin(t * 5 + i) + R.uniform(-.7, .7) * t; r0 = R.uniform(.05, .17); p = []
        for a, b in zip(xx, y): h, _ = drop(tr, float(np.clip(a, -3.95, 3.95)), b); p.append((np.clip(a, -3.9, 3.9), b, (h[2] if h is not None else -2.6) + r0 * .45))
        p = np.array(p); p[1:-1] = (p[:-2] + p[1:-1] * 2 + p[2:]) / 4; k.tube(p, np.linspace(r0, r0 * .25, n) * (1 + .15 * np.sin(np.arange(n) * 1.7)), 'JBark', 6, R.uniform(.35, .7), .45)
    for i in range(26): x0, y = R.uniform(-3.7, 3.7), R.uniform(-3.1, .2); h, _ = drop(tr, x0, y); s_ = R.uniform(.15, .7) * (1 if y < -1 else .6); h is not None and k.rock(h + A(0, 0, s_ * .1), (s_ * 1.3, s_, s_ * .7), 'JRock', 2 if s_ < .5 else 3, b=.35)
    overgrow(k, (-3.6, 3.6, -.5, 1.5), 20, .5, tree=tr)
    for i in range(12): x0 = R.uniform(-3.7, 3.7); h, _ = drop(tr, x0, -.15); n = 6; p = h + np.stack([.05 * np.sin(np.arange(n)), -.09 * np.arange(n), -.16 * np.arange(n) + .1], 1); k.tube(p, .014, 'JLeaf', 3, .4, .2, caps=False); twine(k, p, 'JLime' if i % 2 else 'JLeaf', .13, .24, HEART, .3)

# ================================================================= the river people: frog and jaguar in one god, water lines that shine
def etch(k, tree, lines, r=.02, m='JGlyph', y0=-30.0, g=.6):
    """lines (x, z) thrown from the front on what stands there"""
    for q in lines:
        run = []
        for x, z in spline(q, min(34, max(14, len(q) * 3))) if len(q) > 2 else np.linspace(q[0], q[1], 8):
            h, n, _, _ = tree.ray_cast((float(x), y0, float(z)), (0, 1, 0))
            if h is None or (run and abs(h[1] - run[-1][1]) > .22): len(run) > 2 and k.tube(run, r, m, 5, g); run = []
            if h is not None: run.append(np.array(h) + np.array(n) * np.sign(-n[1]) * r * .1)
        len(run) > 2 and k.tube(run, r, m, 5, g)
def spiral(x, z, r, turns=2.2, a0=0.0, s=1, n=22): t = np.linspace(0, 1, n); a = a0 + s * turns * T * t; q = r * (1 - .88 * t); return [(x + c * cos(b), z + c * sin(b)) for b, c in zip(a, q)]
def circ(x, z, r, n=14, a0=0.0, a1=T): return [(x + r * cos(a), z + r * sin(a)) for a in np.linspace(a0, a1, n)]
def god(k, at, s, tris=16000, voxel=.055, line=.022, neck=True):
    """the head: frog mouth and eyes, jaguar nose, ears and fangs. 4 m high at s = 1"""
    at = np.asarray(at, float); R = k.R
    def fill(q):
        q.ball((0, .25, 1.95), (1.65, 1.35, 1.60), 'JStone', 26); q.ball((0, -.45, .80), (1.80, 1.15, .66), 'JStone', 26); q.ball((0, -.35, .30), (1.35, 1.0, .5), 'JStone', 20)
        for e in (-1, 1): q.ball((e * .60, -.95, 1.98), (.90, .78, .42), 'JStone', 22); q.ball((e * 1.06, -.70, 2.78), (.62, .58, .60), 'JStone', 22); q.tube(spline([(e * .35, -1.25, 2.55), (e * .75, -1.25, 3.05), (e * 1.35, -.98, 3.28), (e * 1.80, -.45, 2.95)], 12), (.14, .17, .19, .20, .21, .21, .20, .2, .18, .16, .14, .1), 'JStone', 9); q.ball((e * 1.45, .10, 3.50), (.46, .22, .66), 'JStone', 16, rot=(0, e * 26, 0)); q.tube(spline([(e * .02, -1.78, 1.72), (e * .8, -1.62, 1.62), (e * 1.55, -1.05, 1.68), (e * 1.90, -.35, 1.95)], 12), .15, 'JStone', 9); q.tube(spline([(e * .02, -1.66, .98), (e * .9, -1.50, .98), (e * 1.62, -.95, 1.16), (e * 1.92, -.35, 1.6)], 12), .15, 'JStone', 9)
        q.ball((0, -1.66, 2.22), (.50, .32, .28), 'JStone', 16); q.tube([(0, -1.35, 2.2), (0, -1.05, 2.9), (0, -.6, 3.5)], (.26, .22, .16), 'JStone', 10); q.block((0, .45, .2), (2.9, 2.0, .9), 'JStone')
        for a in np.linspace(-1.1, 1.1, 7): q.ball((sin(a) * 1.35, -cos(a) * .75 + .15, 3.42 + .16 * cos(a)), (.24, .24, .30), 'JStone', 10)
    def bump(p, n): return .035 * fbm(p * 1.6, 5, 4) - .05 * np.clip(nz(p * .9, 8) - .25, 0, 1) - .018 * (np.abs(nz(p * (3, 3, 3), 12)) < .05)
    with k.at(at, size=s):
        k.sculpt(fill, voxel, 'JStone', tris, 3, bump, g=lambda v: np.clip(.5 + .22 * nz(v * .9, 3), 0, 1), b=lambda v: np.clip(.35 + .35 * nz(v * .5, 9), 0, 1))
        for e in (-1, 1): k.ball((e * 1.10, -1.02, 2.80), (.40, .32, .40), 'Coal', 18, .5); k.ball((e * 1.13, -1.27, 2.80), (.09, .10, .27), 'JGlyph', 10, .9); [k.lathe([(.12 * w, 0), (.115 * w, .15 * w), (.07 * w, .42 * w), (.01, .66 * w)], (e * x, y, 1.60), 'Bone', 9, .6, .1, rot=(180, 0, 0)) for x, y, w in ((.50, -1.66, 1.15), (.85, -1.52, .55), (1.14, -1.36, .55), (1.42, -1.10, .5), (.16, -1.70, .45))]; [k.lathe([(.11 * w, 0), (.10 * w, .13), (.01, .42 * w)], (e * x, y, 1.06), 'Bone', 8, .5, .1) for x, y, w in ((.76, -1.50, .95), (.24, -1.62, .45), (1.10, -1.32, .5), (1.42, -1.08, .45))]; k.ball((e * .20, -1.93, 2.18), (.09, .06, .07), 'Coal', 8, .2)
        k.ball((0, -.62, 1.32), (1.62, .80, .26), 'Void', 20, .1)
    L = [spiral(0, 3.12, .26, 1.9, pi / 2)] + [q for e in (-1, 1) for q in (circ(e * 1.10, 2.80, .56, 20), spiral(e * 1.22, 2.02, .20, 1.7, pi / 2, e), [(e * .42, 2.02), (e * .68, 2.10), (e * .95, 2.08)], [(e * .40, 1.90), (e * .68, 1.95), (e * .95, 1.90)], [(e * .2, .62), (e * .75, .50), (e * 1.35, .72)], [(e * .15, .40), (e * .7, .28), (e * 1.2, .45)], spiral(e * 1.28, 3.52, .20, 1.4, 0, e))]; etch(k, world(k), [[(at[0] + x * s, at[2] + z * s) for x, z in q] for q in L], line * s, y0=at[1] - 6 * s)
def grown(k, box, n, s=.4, roots=(), m='JBark'):
    tr = world(k); overgrow(k, box, n, s, tree=tr); R = k.R
    for i in range(len(roots)): p = np.array(roots[i], float); q = spline(p, 18); r0 = R.uniform(.05, .11); k.tube(q + .04 * np.stack([nz(q * 2 + 5 * j, j) for j in range(3)], 1), np.linspace(r0, r0 * .4, 18), m, 6, .5, .5); twine(k, q[3:], ('JLime', 'JLeaf', 'JTeal')[i % 3], .3, .28)
@piece('ruins', 32000)
def jg_idol(k):
    god(k, (0, 0, .35), .92); [k.block((x, y, .16), (w, d, .36), 'JStone', bev=.05, chip=2, b=.4) for x, y, w, d in ((-1.0, -.35, 1.9, 2.9), (1.0, -.3, 1.9, 2.9), (0, 1.35, 3.6, .8), (-1.6, -1.95, 1.1, .7), (.9, -2.0, 1.4, .6))]
    grown(k, (-1.8, 1.8, -1.4, 1.2), 22, .42, [[(-.9, .6, 3.9), (-1.3, -.7, 3.62), (-1.62, -1.0, 2.3), (-1.75, -1.0, 1.2), (-1.9, -1.4, .1)], [(.6, .8, 3.95), (.5, -.3, 3.95), (1.72, -.55, 3.2), (1.85, -.75, 1.6), (2.1, -1.2, .1)]]); [k.rock((x, y, .1), z, 'JStone', 2, b=.5) for x, y, z in ((-2.1, -1.8, .5), (2.2, -1.6, .4), (1.9, -2.3, .25))]
def column(k, h, broken=False):
    R = k.R; k.block((0, 0, .2), (1.5, 1.5, .42), 'JStone', bev=.05, chip=2, b=.4); k.block((0, 0, .52), (1.2, 1.2, .26), 'JStone', bev=.05, b=.3); z = .65; i = 0
    while z < h - .2:
        dz = min(R.uniform(.62, .8), h - z); tw = R.uniform(-3, 3); r = .47 - .014 * i
        with k.at((R.uniform(-.015, .015), R.uniform(-.015, .015), z), (0, 0, tw)): cut = broken and z + dz >= h - .25; k.lathe([(.01, 0), (r - .03, 0), (r, .03), (r, dz * .3), (r - .035, dz * .36), (r - .035, dz * .64), (r, dz * .7), (r, dz - .035), (r - .03, dz - .01), (.01, dz - .01)], m='JStone', n=40, g=R.uniform(.35, .75), b=.35, wob=lambda a, q: 1 + .035 * np.cos(a * 8) + .025 * nz(np.stack([np.cos(a) * 3, np.sin(a) * 3, q * 3 + z * 7], -1), 4) - (.35 * ss(.3, 1.2, np.cos(a - 1) + q / dz) if cut else 0))
        z += dz; i += 1
    return z
@piece('ruins', 14000)
def jg_pillar(k):
    z = column(k, 4.1); [k.block((0, 0, z + dz), (w, w, h), 'JStone', bev=.05, chip=2, b=.5) for dz, w, h in ((.12, 1.1, .24), (.42, 1.45, .36), (.72, 1.2, .26))]; tr = world(k); etch(k, tr, [spiral(0, 2.45, .22, 1.8, 1.5), circ(0, 2.45, .30), [(-.38, 1.35), (-.2, 1.5), (0, 1.35), (.2, 1.5), (.38, 1.35)], [(-.38, 1.2), (-.2, 1.35), (0, 1.2), (.2, 1.35), (.38, 1.2)], [(-.36, 3.4), (-.18, 3.55), (0, 3.4), (.18, 3.55), (.36, 3.4)], [(-.55, z + .42), (-.2, z + .5), (.2, z + .34), (.55, z + .42)]], .02)
    grown(k, (-.7, .7, -.7, .7), 9, .4, [[(.3, .3, z + .9), (.72, -.4, z + .5), (.4, -.52, 3.3), (-.35, -.5, 2.2), (-.5, -.35, 1.1), (-.7, -.7, .1)], [(-.4, .2, z + .85), (-.78, -.3, z + .3), (-.52, .1, 3.0), (-.6, .3, 2.0)]])
@piece('ruins', 10000)
def jg_pillar_broken(k):
    column(k, 2.1, True); etch(k, world(k), [spiral(0, 1.55, .2, 1.7, 1.5), [(-.38, .95), (0, 1.05), (.38, .95)]], .02)
    with k.at((1.55, -.6, .42), (90, 0, 62)): k.lathe([(.01, -.7), (.41, -.7), (.44, -.6), (.44, -.2), (.40, -.15), (.40, .2), (.44, .25), (.44, .6), (.36, .72), (.01, .66)], m='JStone', n=36, g=.6, b=.5, wob=lambda a, q: 1 + .035 * np.cos(a * 8) + .03 * nz(np.stack([np.cos(a) * 3, np.sin(a) * 3, q * 3], -1), 4))
    [k.rock((x, y, .1), z, 'JStone', 2, b=.5) for x, y, z in ((-.9, -.95, .4), (.6, -1.3, .3), (-1.2, .3, .3), (2.2, -1.3, .3))]; grown(k, (-1, 2.2, -1.1, .8), 11, .42, [[(-.3, .1, 2.0), (-.5, -.3, 1.7), (-.2, -.52, 1.2), (.3, -.55, .7), (.8, -1.0, .06)]])
@piece('ruins', 20000)
def jg_stairs(k):
    """6 m wide, 2 m up over 3 m; the foot is at y -1.5, the top at y 1.5"""
    R = k.R; n = 8
    for i in range(n):
        x = -3 + .55
        while x < 2.44: w = min(R.uniform(.7, 1.3), 2.45 - x); w = 2.45 - x if 2.45 - x - w < .45 else w; h = 2.0 / n; k.block((x + w / 2, -1.5 + 3 * (i + .5) / n + .12, h * (i + .5) + R.uniform(-.015, .015) - .01), (w - .012, 3.0 / n + .24, h), 'JStone', (R.uniform(-.8, .8), 0, R.uniform(-.5, .5)), bev=.04, cell=.2, chip=1.4, b=R.uniform(.25, .7), skip='+y'); x += w
    for e in (-1, 1): [k.block((e * 2.75, -1.5 + 3 * (j + .5) / 4, .34 + .5 * j * .98), (.58, .8, .72 + .02 * j), 'JStone', bev=.05, chip=2, b=.5) for j in range(4)]; [k.block((e * 2.75, -1.5 + 3 * (j + .5) / 4, .0 + .25 * j), (.56, .78, .5 * j + .2), 'JStone', b=.4) for j in range(1, 4)]; k.block((e * 2.75, -1.75, .5), (.8, .7, 1.0), 'JStone', bev=.06, chip=2, b=.5)
    etch(k, world(k), [q for e in (-1, 1) for q in (spiral(e * 2.75, .55, .24, 1.8, 1.5, e), circ(e * 2.75, .55, .31))], .02); grown(k, (-2.9, 2.9, -1.4, 1.4), 24, .36, [[(-2.6, 1.4, 2.1), (-2.2, .8, 1.75), (-2.4, .1, 1.25), (-1.7, -.6, .72), (-1.9, -1.5, .1)], [(2.9, 1.2, 2.2), (2.2, .5, 1.5), (2.35, -.4, .95), (1.7, -1.2, .35)]])
def glyphs(x0, x1, z, step=.75, s=1.0): return [q for i, x in enumerate(np.arange(x0 + step / 2, x1 - step * .3, step)) for q in ((spiral(x, z, .22 * s, 1.7, 1.5, 1 if i % 2 else -1),) if i % 3 != 2 else (circ(x, z + .06, .15 * s), [(x - .22 * s, z - .2 * s), (x, z - .1 * s), (x + .22 * s, z - .2 * s)]))]
@piece('ruins', 20000)
def jg_wall_a(k):
    """4 m wide, 3.6 m high"""
    kw = dict(m='JStone', ratio=1.5, b=.35, chip=1.3); k.rows(-2, 2, 0, .5, -.62, 1.24, course=.5, skip='', **kw); k.rows(-2, 2, .5, 1.9, -.45, .9, course=.47, skip='', **kw); k.rows(-2, 2, 1.9, 2.6, -.40, .8, course=.7, skip='', **kw); k.rows(-2, 2, 2.6, 3.1, -.55, 1.1, course=.5, skip='', **kw); [k.block((x, 0, 3.36), (.62, .95, .52), 'JStone', bev=.06, chip=2, b=.6) for x in (-1.5, -.5, .5, 1.5)]; k.core(-1.98, 1.98, 0, 2.9, -.38, .38, m='JStone'); etch(k, world(k), glyphs(-2, 2, 2.24) + [[(-1.95, 1.80), (-1, 1.86), (0, 1.80), (1, 1.86), (1.95, 1.80)]], .02); grown(k, (-1.9, 1.9, -.6, .6), 16, .42, [[(-1.2, .3, 3.7), (-1.0, -.6, 3.3), (-1.3, -.5, 2.2), (-.8, -.55, 1.2), (-1.1, -.75, .3)], [(.9, .3, 3.7), (1.05, -.62, 3.2), (.6, -.5, 2.0), (1.1, -.55, .9), (.8, -.9, .06)]])
@piece('ruins', 18000)
def jg_wall_broken(k):
    top = lambda x: 1.2 + 1.5 * ss(-.3, -1.5, x) + .35 * np.sin(x * 4) - .6 * ss(.8, 2, x); kw = dict(m='JStone', ratio=1.5, b=.4, chip=1.6); k.rows(-2, 2, 0, .5, -.62, 1.24, course=.5, skip='', **kw); k.rows(-2, 2, .5, 2.9, -.45, .9, course=.47, skip='', top=top, **kw); k.core(-1.98, 1.98, 0, 2.6, -.36, .36, top=lambda x: top(x) - .25, m='JStone'); R = k.R; [k.block((x, y, z), (w, .55, .42), 'JStone', (R.uniform(-20, 20), R.uniform(-20, 20), R.uniform(0, 180)), bev=.05, chip=2, b=.6) for x, y, z, w in ((.8, -1.15, .18, .8), (1.6, -1.5, .15, .6), (-.3, -1.3, .16, .7), (1.2, -1.0, .52, .6))]; [k.rock((R.uniform(-1.5, 2.2), -R.uniform(.9, 2), .06), R.uniform(.15, .4), 'JStone', 2, b=.5) for _ in range(12)]; etch(k, world(k), glyphs(-1.9, -.4, 1.72), .02); grown(k, (-1.9, 2.1, -1.6, .6), 20, .42, [[(-1.6, .2, 2.9), (-1.4, -.55, 2.4), (-1.0, -.52, 1.3), (-1.3, -.8, .3)], [(.4, .1, 1.2), (.7, -.6, 1.0), (.5, -.9, .4), (1.0, -1.7, .08)]])
@piece('ruins', 46000)
def jg_gate(k):
    """7 m wide, the way through 4 m wide and 3.9 m high, a god over it"""
    kw = dict(m='JStone', ratio=1.4, b=.35, chip=1.3); R = k.R
    for e in (-1, 1): x0, x1 = sorted((e * 2.0, e * 3.5)); k.rows(x0 - (.12 if e > 0 else .25), x1 + (.25 if e > 0 else .12), 0, .55, -.95, 1.9, course=.55, skip='', **kw); k.rows(x0, x1, .55, 3.9, -.75, 1.5, course=.56, skip='', **kw); k.core(x0 + .05, x1 - .05, 0, 3.9, -.68, .68, m='JStone')
    k.block((0, 0, 4.22), (7.3, 1.75, .66), 'JStone', bev=.07, chip=5, cell=.22, b=.4); [k.block((x, 0, 4.82), (1.36, 1.5, .56), 'JStone', bev=.06, chip=2, b=.5) for x in (-2.75, -1.4, 1.4, 2.75)]; [k.block((e * 2.6, .1, 5.32), (1.1, 1.1, .46), 'JStone', (0, 0, 3 * e), bev=.06, chip=2, b=.6) for e in (-1, 1)]; god(k, (0, -.15, 4.30), .50, 9000, .07, .032)
    tr = world(k); etch(k, tr, [q for e in (-1, 1) for z in (1.15, 2.05, 2.95) for q in (spiral(e * 2.75, z, .30, 2, 1.5, e), circ(e * 2.75, z, .40))] + glyphs(-3.5, -1.1, 4.24, .7) + glyphs(1.1, 3.5, 4.24, .7), .024)
    grown(k, (-3.6, 3.6, -.9, .8), 34, .5, [[(-3.1, .4, 5.6), (-2.6, -.85, 4.9), (-2.2, -.95, 4.0), (-2.05, -.86, 2.5), (-2.5, -.95, 1.2), (-2.2, -1.5, .06)], [(3.3, .5, 5.4), (3.5, -.9, 4.5), (3.62, -.86, 3.0), (3.2, -.86, 1.6), (3.7, -1.5, .06)], [(1.2, .2, 5.3), (1.7, -.95, 4.6), (1.95, -.9, 3.6), (1.88, -.7, 2.4)]])
    for i in range(10): x = R.uniform(-1.8, 1.8); L = R.uniform(.4, 1.25); p = A(x, R.uniform(-.8, .3), 3.92) - A(0, 0, 1) * (np.linspace(0, L, 6)[:, None]); k.tube(p, .012, 'JLeaf', 3, .4, np.linspace(0, .5, 6), caps=False); twine(k, p, 'JLime' if i % 2 else 'JLeaf', .14, .22)
@piece('ruins', 14000)
def jg_altar(k):
    """a bowl of still, shining water on a stepped stone"""
    [k.rows(-w / 2, w / 2, z, z + h, -d / 2, d, 'JStone', h, 1.6, skip='', b=.4, chip=1.4) for w, d, z, h in ((3.0, 2.2, 0, .32), (2.4, 1.7, .32, .34))]; k.block((0, 0, .86), (1.7, 1.1, .42), 'JStone', bev=.05, cell=.14, chip=2, b=.3); k.lathe([(.5, 1.06), (.62, 1.12), (.78, 1.34), (.76, 1.40), (.66, 1.40), (.56, 1.24), (.01, 1.20)], m='JStone', n=36, g=.6, b=.3); k.lathe([(.62, 1.325), (.01, 1.335)], m='JGlow', n=24, g=lambda v: .02 + .10 * np.abs(nz(v * 5, 3))); etch(k, world(k), [spiral(-.55, .86, .13, 1.6, 1.5), spiral(.55, .86, .13, 1.6, 1.5, -1), circ(0, .86, .12), [(-1.1, .5), (-.4, .56), (.3, .48), (1.1, .52)]], .016); [F.candle(k, (x, y, z), r_, h, lit=False) for x, y, z, r_, h in ((-.95, -.6, .66, .06, .2), (1.0, -.55, .66, .07, .15))]; F.skull(k, (.72, -.75, .66), 1.1, (0, 0, 20)); F.goblet(k, (-.6, -.78, .66), .22); grown(k, (-1.4, 1.4, -1, 1), 15, .36, [[(1.1, .9, .75), (1.25, .2, .72), (1.45, -.5, .4), (1.2, -1.2, .06)]])
@piece('ruins', 34000)
def jg_totem(k):
    """three faces, one on the other, 4 m"""
    k.block((0, 0, .18), (1.7, 1.6, .38), 'JStone', bev=.06, chip=2, b=.4); [god(k, (0, 0, z), s_, 6500, .085, .034) for z, s_ in ((.30, .42), (1.72, .36), (2.95, .30))]; grown(k, (-.8, .8, -.7, .7), 9, .34, [[(.3, .4, 4.0), (.62, -.1, 3.2), (.5, -.55, 2.2), (.75, -.4, 1.2), (.9, -.9, .06)]])

# ================================================================= those who came before
@piece('camp', 9000)
def jg_canoe(k):
    """dugout, 4.4 m, forward = +X, painted ends, drawn on land"""
    nu, nv = 44, 17; u = np.linspace(0, 1, nu); v = np.linspace(-1, 1, nv); U, W = np.meshgrid(u, v, indexing='ij'); w = .46 * np.sin(np.clip(U, .004, .996) * pi) ** .55; rise = .42 * np.abs(U * 2 - 1) ** 3.2
    for sc, fl, g0 in ((1.0, False, .5), (.86, True, .25)): a = W * pi / 2; P = np.stack([(U - .5) * 4.4 * (.985 if fl else 1), np.sin(a) * w * sc, .46 * (1 - np.cos(a) * (1 if not fl else .84)) + rise + .015 * nz(np.stack([U * 9, W * 3, U * 0 + sc], -1), 3)], -1); k.net(P, 'Wood', g=np.where(np.abs(U - .5) > .40, .15, g0 + .2 * nz(np.stack([U * 3, W * 9, U * 0], -1), 5)), b=.25, flip=not fl)
    for e in (-1, 1): k.tube(np.stack([(u - .5) * 4.4, e * .46 * np.sin(np.clip(u, .004, .996) * pi) ** .55 * .95, .47 + .42 * np.abs(u * 2 - 1) ** 3.2], 1), .035, 'Wood', 6, .7, .2); [k.sheet(lambda a, b, e=e, x=x: np.stack([x + .10 * (a - .5) + 0 * b, e * (.47 * np.sin((x / 4.4 + .5) * pi) ** .55 * np.sin(b * pi / 2) + .012), .46 * (1 - np.cos(b * pi / 2)) + .42 * abs(x / 2.2) ** 3.2], -1), 3, 9, m, g=.6, flip=e < 0) for x, m in ((1.55, 'Saffron'), (1.38, 'Teal'), (-1.55, 'Saffron'), (-1.38, 'Teal'))]
    [k.plank((x, -.40, .40), (x, .40, .40), .2, .035) for x in (-.8, .7)]; k.plank((-.9, .1, .5), (.8, -.25, .52), .05, .04); k.block((1.0, -.29, .53), (.55, .18, .03), 'Wood', rot=(0, 0, -11)); overgrow(k, (-1.7, 1.7, -.3, .3), 7, .34); rope(k, [(2.05, 0, .82), (2.3, -.2, .35), (2.5, -.5, .04), (2.9, -.4, .03)], .018)
@piece('camp', 16000)
def jg_tent_rotten(k):
    """a ridge tent that the jungle has taken: torn canvas, sagging, moss"""
    R = k.R; h, hw, L = 1.9, 1.35, 2.9; k.beam((-L / 2, 0, 0), (-L / 2 + .06, 0, h + .1), .07); k.beam((L / 2, 0, 0), (L / 2 - .15, .1, h - .1), .07); ridge = lambda u: h - .12 * u - .20 * np.sin(u * pi)
    hole = lambda q: (lambda u, v: nz(np.stack([u * 5 + q * 9, v * 5, u * 0], -1), 4) + .35 * v > .62)
    for e in (-1, 1): [k.sheet(lambda u, v, e=e, o=o: np.stack([(u - .5) * L, e * (hw * v + .10 * np.sin(v * pi) * -1) , ridge(u) * (1 - v) + .03 + .05 * np.sin(u * 14) * v * (1 - v) - .16 * np.sin(v * pi) * np.sin(u * pi) - o], -1), 66, 40, m_, b=.4, g=lambda u, v: np.clip(.45 - .35 * v + .25 * nz(np.stack([u * 4, v * 4, u * 0 + e], -1), 6), 0, 1), holes=hole(e), flip=(e < 0) ^ (o > 0)) for m_, o in (('Linen', 0),)]
    k.sheet(lambda u, v: np.stack([-L / 2 + .02 - .30 * u * v, (u * .9 + .08) * hw * v * 1.0, ridge(0) * (1 - v) + .02], -1), 9, 12, 'Linen', g=.35); [k.tube([(x, e * hw, .06), (x * 1.12, e * (hw + .65), .02)], .012, 'Rope', 4) for x in (-L / 2, L / 2) for e in (-1, 1)]; [k.tube([(x * 1.12, e * (hw + .65), -.05), (x * 1.14, e * (hw + .72), .22)], .022, 'Wood', 5) for x in (-L / 2, L / 2) for e in (-1, 1)]
    k.lathe([(.01, .0), (.18, .01), (.20, .10), (.17, .18), (.01, .19)], (-1.75, -.55, 0), 'Leather', 14, .6); k.tube([(-1.2, .1, .1), (.9, .1, .1)], (.18, .2), 'Banner', 9, .3); overgrow(k, (-1.4, 1.4, -1.3, 1.3), 15, .36, flat=.25); [tuft(k, (x, y, 0), (0, 0, 1), .6, m, 8, LANCE, .25) for x, y, m in ((-1.6, 1.2, 'JLeaf'), (1.6, -1.2, 'JLime'), (1.5, 1.1, 'JTeal'), (-.4, -1.5, 'JLime'))]
def chest_box(k, at, s, rot=0, lid=True):
    x, y, z = s
    with k.at(at, (0, 0, rot)):
        n = max(2, round(z / .16)); [k.plank((-x / 2, q * (y / 2 - .015), z * (i + .5) / n), (x / 2, q * (y / 2 - .015), z * (i + .5) / n), z / n - .008, .03, up=(0, q, 0), fine=.3) for i in range(n) for q in (-1, 1)]; [k.plank((q * (x / 2 - .015), -y / 2, z * (i + .5) / n), (q * (x / 2 - .015), y / 2, z * (i + .5) / n), z / n - .008, .03, up=(q, 0, 0), fine=.3) for i in range(n) for q in (-1, 1)]; [k.box((a * x / 2, b_ * y / 2, z / 2), (.07, .07, z + .02), 'Wood', g=.2, b=.3) for a in (-1, 1) for b_ in (-1, 1)]; [k.box((0, q * (y / 2 + .004), h), (x, .012, .045), 'Iron', g=.4) for q in (-1, 1) for h in (.08, z - .08)]
        if lid: m = max(2, round(y / .2)); [k.plank((-x / 2 - .02, -y / 2 + y * (j + .5) / m, z + .012), (x / 2 + .02, -y / 2 + y * (j + .5) / m, z + .012), y / m - .01, .035, fine=.3) for j in range(m)]
@piece('camp', 20000)
def jg_crates(k):
    """what an expedition left: crates, a broken one full of bottles, a lantern, a rolled map"""
    R = k.R; chest_box(k, (0, .2, 0), (1.0, .8, .75), 6); chest_box(k, (.12, .22, .79), (.75, .6, .5), -14); chest_box(k, (1.05, -.1, 0), (.8, .7, .6), 28, False); chest_box(k, (-.95, -.25, 0), (.7, .6, .45), -20)
    for i in range(9): a, q = R.uniform(0, T), R.uniform(0, .22); k.lathe([(.05, 0), (.055, .02), (.055, .2), (.02, .26), (.02, .34), (.001, .345)], (1.05 + cos(a) * q, -.1 + sin(a) * q, .28), ('Emerald', 'Sapphire', 'JOrange')[i % 3], 9, .5, rot=(R.uniform(-14, 14), R.uniform(-14, 14), 0))
    k.box((1.05, -.1, .15), (.7, .6, .28), 'Straw', g=.4); k.box((-.95, -.72, .015), (.5, .4, .008), 'Paper', (0, 0, 12), g=.7); k.tube([(-1.2, -.35, .52), (-.7, -.2, .52)], .045, 'Paper', 9, .6); k.lathe([(.10, 0), (.11, .03), (.05, .06), (.05, .08)], (-.55, -.85, 0), 'Copper', 12); k.lathe([(.05, .08), (.08, .15), (.08, .26), (.05, .32)], (-.55, -.85, 0), 'GlassGold' if 'GlassGold' in F.LOOK else 'Glass', 12); k.lathe([(.06, .32), (.09, .34), (.03, .40), (.001, .41)], (-.55, -.85, 0), 'Copper', 12); overgrow(k, (-1.3, 1.5, -.5, .6), 14, .34); [tuft(k, (x, y, 0), (0, 0, 1), .55, m, 8, LANCE, .25) for x, y, m in ((-1.4, .3, 'JLeaf'), (1.6, .4, 'JLime'), (.5, -.6, 'JTeal'))]
F.LOOK.setdefault('Coal', ((.012, .012, .016), (.045, .045, .055), None, 1, .4, 0)); F.LOOK.setdefault('Teal', ((.02, .26, .28), (.06, .44, .43), None, 1, .08, 0)); F.LOOK.setdefault('Saffron', ((.68, .30, .03), (.90, .50, .10), None, 1, .08, 0)); F.LOOK.setdefault('Rope', ((.2, .14, .08), (.5, .38, .22), None, 1, .1, 0)); F.LOOK.setdefault('GlassGold', ((1, .42, .08), (1, .78, .36), None, 1, 0, 1.6))
@piece('camp', 30000)
def jg_hut(k):
    """a fisher's hut on stilts: floor at 1.6 m, open to -Y, a roof of palm leaves, 5.2 m high"""
    R = k.R; fz = 1.6; X, Y = 1.9, 1.6
    for x in (-X, 0, X):
        for y in (-Y, Y): limb(k, [(x * 1.12, y * 1.15, -.1), (x * 1.04, y * 1.05, fz), (x, y, 3.5)], .11, .08, 'Wood', 8, 8, R.uniform(.3, .7), .35, .04)
    for a, b in (((-X, -Y), (X, -Y)), ((-X, Y), (X, Y)), ((-X, -Y), (-X, Y)), ((X, -Y), (X, Y))): [k.tube([(a[0] * 1.06, a[1] * 1.06, z), (b[0] * 1.06, b[1] * 1.06, z)], .06, 'Wood', 7, .4, .3) for z in (fz - .1, 3.45)]
    k.tube([(-X, Y, .2), (0, Y, 1.4)], .04, 'Wood', 6); k.tube([(X, Y, .2), (0, Y, 1.4)], .04, 'Wood', 6); n = 17; [k.plank((-X - .15, -Y - .75 + (2 * Y + .9) * (i + .5) / n, fz + R.uniform(-.01, .015)), (X + R.uniform(-.2, .3), -Y - .75 + (2 * Y + .9) * (i + .5) / n, fz + R.uniform(-.01, .015)), .215, .05, chip=1) for i in range(n) if i != 3]
    for side in ('l', 'r', 'b'):
        m = 24 if side == 'b' else 20
        for i in range(m):
            t = (i + .5) / m
            if side == 'b' and .56 < t < .78: continue
            p = {'l': (-X, -Y + 2 * Y * t), 'r': (X, -Y + 2 * Y * t), 'b': (-X + 2 * X * t, Y)}[side]; h = 3.4 - R.uniform(0, .12); h = fz + .9 if side == 'l' and .35 < t < .7 else h; k.tube([(p[0], p[1], fz), (p[0] + R.uniform(-.02, .02), p[1], h)], .055, 'Straw', 6, R.uniform(.2, .8), .1)
    [k.tube([(-X, -Y, z), (-X, Y, z)], .025, 'Rope', 5) for z in (2.4, 3.2)]; [k.tube([(X, -Y, z), (X, Y, z)], .025, 'Rope', 5) for z in (2.4, 3.2)]
    rz = 5.1; k.tube([(-1.1, 0, rz), (1.1, 0, rz)], .07, 'Wood', 7); [k.tube([(np.sign(x) * min(1.1, abs(x)), 0, rz), (x * 1.32, y * 1.42, 3.1)], .045, 'Wood', 6) for x in (-X, 0.01, X) for y in (-Y, Y)]
    for lay in range(7):   # the thatch, from the edge up, layer on layer
        t = lay / 6.6; z = 3.05 + (rz - 3.0) * t; hx, hy = 2.62 * (1 - t) + 1.12 * t, 2.35 * (1 - t) + .05 * t; per = 2 * (2 * hx + 2 * hy); c = int(per / .155); u = (np.arange(c) + R.uniform(0, .8, c)) / c * per; x = np.where(u < 2 * hx, u - hx, np.where(u < 2 * hx + 2 * hy, hx, np.where(u < 4 * hx + 2 * hy, 3 * hx + 2 * hy - u, -hx))); y = np.where(u < 2 * hx, -hy, np.where(u < 2 * hx + 2 * hy, u - 2 * hx - hy, np.where(u < 4 * hx + 2 * hy, hy, 4 * hx + 3 * hy - u))); o = np.stack([np.where(np.abs(x) >= hx - .01, np.sign(x), 0) * 1.0 + .15 * x / hx, np.where(np.abs(y) >= hy - .01, np.sign(y), 0) * 1.0 + .1 * y / max(hy, .1), 0 * x], 1); o = unit(o); slope = .95; D = unit(o - A(0, 0, slope) + R.normal(0, .08, (c, 3))); U = o * slope + A(0, 0, 1); leaves(k, np.stack([x, y, 0 * x + z], 1) - D * .55, D, U, R.uniform(.95, 1.35, c), .30, tpl((0, .5, .85, 1), (.6, 1, .8, .15), .15, .12), 'Straw', np.clip(.25 + .5 * t + R.normal(0, .14, c), 0, 1), .10)
    f = lambda e: (lambda u, v: np.stack([(u - .5) * (2 * (2.45 * (1 - v) + 1.1 * v)), e * (2.2 * (1 - v)), 3.02 + (rz - 3.06) * v], -1)); [k.sheet(f(e), 8, 6, 'Straw', g=.12, flip=e > 0) for e in (-1, 1)]; [k.sheet(lambda u, v, e=e: np.stack([e * (2.45 * (1 - v) + 1.1 * v), (u - .5) * 4.4 * (1 - v), 3.02 + (rz - 3.06) * v], -1), 8, 6, 'Straw', g=.12, flip=e < 0) for e in (-1, 1)]
    a = np.linspace(-1.35, 1.35, 26); leaves(k, np.stack([a, 0 * a, 0 * a + rz + .10], 1), np.stack([R.normal(0, .3, 26), np.where(np.arange(26) % 2, 1, -1), 0 * a - .75], 1), (0, 0, 1), .75, .3, tpl((0, .5, .85, 1), (.6, 1, .8, .15), .15, .12), 'Straw', R.uniform(.5, .9, 26), .1)
    [k.tube([(x, -Y - 1.55, -.05), (x, -Y - .72, fz)], .05, 'Wood', 7, .5) for x in (-.35, .35)]; [k.tube([(-.42, -Y - 1.55 + .83 * t, fz * t), (.42, -Y - 1.55 + .83 * t, fz * t)], .035, 'Wood', 6, .6) for t in (.16, .34, .52, .70, .88)]
    k.lathe([(.05, 0), (.17, .05), (.2, .2), (.13, .34), (.10, .38), (.13, .42)], (-1.3, -1.0, fz + .03), 'Clay', 14); k.lathe([(.05, 0), (.13, .04), (.15, .15), (.1, .25), (.11, .3)], (-.95, -1.25, fz + .03), 'Clay', 12); k.sheet(lambda u, v: np.stack([-.9 + 1.7 * u + 0 * v, .5 + .75 * v, fz + .05 + .02 * np.sin(u * 20)], -1), 8, 5, 'Saffron'); liana(k, (X, -Y - .2, 3.35), (X + .3, -Y - 1.0, 1.9), .2, .02, 'Rope'); overgrow(k, (-2.5, 2.5, -2.3, 2.3), 13, .42, tree=None, low=3.0); [twine(k, p, 'JLime', .22, .28) for p in [liana_line((-2.4, -2.0, 3.2), 1.6), liana_line((2.5, -1.2, 3.2), 2.2), liana_line((1.9, -2.3, 3.1), 1.0)] if k.tube(p, .015, 'JLeaf', 3, .4, .2, caps=False) is None]
def liana_line(a, L): t = np.linspace(0, 1, 7); return np.asarray(a, float) + np.stack([.08 * np.sin(t * 7), .05 * np.sin(t * 5), -L * t], 1)

if __name__ == '__main__': F.main(MAKE, GROUPS, os.path.join(GAME, 'Assets', 'Game', 'Models', 'Jungle'), os.path.join(GAME, 'Temp', 'jungle'), dict(trees=(60, 2), plants=(20, 1), stone=(50, 2), ruins=(40, 2), camp=(30, 2)))
