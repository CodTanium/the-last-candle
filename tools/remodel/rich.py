"""Rich (Blender 5.3, no window): the monsters and objects of tools/blender again, with the same design, skeleton and height, but better made:
real skin, bone, leather, cloth and metal; muscles, eyelids, rolled armour edges, rivets, folds, worn edges; pictures of 2048 instead of 1024.
  blender -b --factory-startup -P tools/remodel/rich.py -- goblin tomb_guard ... [--draft]        monsters
  blender -b --factory-startup -P tools/remodel/rich.py -- --objects crypt_urn ... [--draft]      objects
The recipes are not copied: creatures.py, cast.py, table.py and objects.py run on the better building blocks of this file.
Extra parts for one monster: EXTRA in rich_extras.py.
Out: src/game/Temp/rich/<name>/ (raw pictures, photos) and src/game/Assets/Game/Models/Remodel/<name>/<name>.fbx. rich.sh does the rest."""
import bpy, bmesh, sys, os, math, random, time, json, zlib
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); WORKSHOP = os.path.join(HERE, '..', 'blender'); sys.path[:0] = [HERE, WORKSHOP]
import remodel as R   # noqa: E402   the material engine of the hero
_src = open(os.path.join(WORKSHOP, 'forge.py'), encoding='utf-8').read(); _cut = _src.index('from creatures import MAKE'); _end = _src.index("if '--objects' in ARGS")
exec(compile(_src[:_cut], 'forge.py', 'exec'), globals())          # the kit, unchanged; below it gets better
from mathutils.bvhtree import BVHTree   # noqa: E402
RAW = os.path.join(R.GAME, 'Temp', 'rich'); MODELS = os.path.join(R.GAME, 'Assets', 'Game', 'Models', 'Remodel'); sin, cos, tau = math.sin, math.cos, math.tau
Plain = Kit; plain_mat = mat

# ------------------------------------------------------------------ materials
WORDS = [('wood', 'bark wood root branch stem stalk coffin straw hay'), ('stone', 'stone coal clay char tiles packed'), ('ice', 'ice crystal glass star water frozen'), ('scale', 'scale fish'), ('shell', 'chitin carapace shell'), ('horn', 'horn tusk antler dagger'), ('bone', 'bone teeth eyeball white eye mask dial'),
         ('fur', 'fur hair mane pelt hide feather'), ('plant', 'leaf moss petal weed cap pumpkin'), ('wax', 'wax honey snow'), ('leather', 'leather sack belt'), ('skin', 'skin flesh membrane mouth'), ('cloth', 'cloth robe mantle hood cape rag page trim')]
def kind_of(name, rough, metal):
    n = name.lower()
    if metal >= .5: return 'metal'
    if n == 'white cloth' or n == 'dark cloth': return 'cloth'
    if n == 'frozen skin': return 'skin'
    for k, w in WORDS:
        if any(x in n.split() or x + 's' in n.split() for x in w.split()): return k
    return 'cloth' if rough >= .88 else 'plain'

def mat(name, base, dark, scale=9.0, rough=0.75, metal=0.0, edge=None, spots=None, glow=0.0, bump=0.25, stretch=(1, 1, 1)):
    if glow > 0: return plain_mat(name, base, dark, glow=glow)
    kd = kind_of(name, rough, metal); hi = edge or tuple(min(1, c * 1.55 + .03) for c in base); base = tuple(base); dark = tuple(dark)
    def setup(s):
        A, M, S = (lambda a, b: s.math('ADD', a, b)), (lambda a, b: s.math('MULTIPLY', a, b)), (lambda a, b: s.math('SUBTRACT', a, b)); dirty = lambda f, c: setattr(s, 'color', s.mix(s.color, c, f)); up = lambda x, k: setattr(s, 'h', A(s.h, M(x, k)))
        def bent(sc, k=.06):
            """a position that is pushed around by noise: lines in it look grown, not drawn"""
            n = s.N('TexNoise'); n.inputs['Scale'].default_value = sc; s.link(s.pos, n.inputs['Vector']); v = s.N('VectorMath', operation='MULTIPLY_ADD'); s.link(n.outputs[1], v.inputs[0]); v.inputs[1].default_value = (k, k, k); s.link(s.pos, v.inputs[2]); return v.outputs[0]
        def lines(sc, at, w):
            x = s.N('TexVoronoi', feature='DISTANCE_TO_EDGE'); x.inputs['Scale'].default_value = sc; s.link(at, x.inputs['Vector']); return s.map(x.outputs[0], w, 0)
        nz = s.N('SeparateXYZ'); s.link(s.N('NewGeometry').outputs['Normal'], nz.inputs[0])
        if spots:
            x = s.N('TexVoronoi'); x.inputs['Scale'].default_value = scale * spots[1] * 1.3; s.link(bent(9, .09), x.inputs['Vector']); f = s.map(x.outputs['Distance'], spots[2] + .10, spots[2] - .10); f = M(f, s.map(s.noise(scale * .8, 4), .34, .50)); dirty(M(f, .30 if kd == 'metal' else .8), spots[0]); s.rough = A(s.rough, M(f, .25 if kd == 'metal' else 0)); s.metal = S(s.metal, M(f, .5)) if kd == 'metal' else s.metal
        if kd == 'skin':
            back = s.map(s.raw('ADD', nz.outputs[1], s.raw('MULTIPLY', nz.outputs[2], .6)), -.7, 1.0); dirty(M(S(1.0, back), .20), hi); dirty(M(back, .62), dark)                                        # light belly, dark back
            v = M(lines(11, bent(6, .10), .035), s.map(s.noise(5, 3), .45, .62)); up(v, .55); dirty(M(v, .38), tuple(c * .55 + x for c, x in zip(dark, (.02, .0, .03))))                              # veins
            w = s.map(s.noise(24, 6), .36, .60); up(w, .60); dirty(M(S(1.0, w), .50), tuple(c * .5 for c in dark)); bl = s.map(s.noise(4.5, 4), .46, .62); dirty(M(bl, .45), dark); p = s.map(s.cells(150), .0, .12); up(p, .35)                        # wrinkles, pores
            c = s.map(s.noise(34, 2, (1, .05, .5)), .70, .76); up(c, -.0); dirty(M(c, .55), tuple(min(1, x * 1.25 + y) for x, y in zip(base, (.13, .04, .04)))); s.rough = S(s.rough, M(s.map(s.noise(7, 3), .5, .7), .14))   # old scars, damp places
        elif kd == 'scale':
            x = s.N('TexVoronoi'); x.inputs['Scale'].default_value = 46; s.link(bent(5, .03), x.inputs['Vector']); d = s.map(x.outputs['Distance'], .62, .12); up(d, 1.2); dirty(M(S(1.0, d), .75), tuple(c * .45 for c in dark)); dirty(M(s.map(x.outputs['Distance'], .3, .0), .35), hi); s.rough = S(s.rough, M(d, .15))
        elif kd == 'fur':
            f = s.noise(70, 4, (1, 1, .10)); f = s.map(f, .36, .64); up(f, 1.1); dirty(M(S(1.0, f), .65), tuple(c * .6 for c in dark)); dirty(M(s.map(s.noise(22, 3, (1, 1, .2)), .52, .70), .5), hi)
        elif kd in ('bone', 'horn'):
            c = M(lines(13, bent(7, .12), .022), s.map(s.noise(4, 3), .48, .62)); up(S(1.0, c), .8); dirty(M(c, .85), tuple(x * .22 for x in dark)); g = s.noise(26, 5, (1, 1, .16) if kd == 'horn' else (.7, .7, .35)); up(s.map(g, .3, .7), .5); dirty(M(s.map(g, .55, .36), .5), dark); p = s.map(s.cells(95, 'F1'), .10, .25); up(p, .3)
        elif kd == 'wood':
            q = s.noise(16, 6, tuple(x * 1.5 for x in stretch) if stretch != (1, 1, 1) else (2.4, 2.4, .3)); r = s.map(q, .38, .60); up(r, 1.3); dirty(M(S(1.0, r), .75), tuple(c * .45 for c in dark)); dirty(M(s.map(q, .60, .74), .45), hi)
        elif kd == 'stone':
            c = M(lines(7, bent(5, .16), .03), s.map(s.noise(3, 3), .42, .58)); up(S(1.0, c), 1.0); dirty(M(c, .8), tuple(x * .3 for x in dark)); up(s.map(s.cells(48, 'F1'), .08, .35), .45); dirty(M(s.map(nz.outputs[2], .35, .9), M(s.map(s.noise(8, 4), .45, .62), .45)), hi)
        elif kd == 'ice':
            c = lines(9, bent(4, .20), .05); dirty(M(c, .7), (.86, .95, 1)); up(c, .5); dirty(M(s.map(nz.outputs[2], .3, .95), .55), (.88, .94, .98)); s.rough = A(s.rough, M(s.map(nz.outputs[2], .4, .9), .35))
        elif kd == 'shell':
            c = lines(9, bent(5, .08), .05); up(S(1.0, c), .9); dirty(M(c, .7), tuple(x * .4 for x in dark)); dirty(M(s.map(s.noise(6, 3), .5, .68), .35), hi)
        elif kd == 'plant':
            c = lines(24, bent(9, .05), .06); up(c, .7); dirty(M(c, .4), hi); dirty(M(s.map(s.noise(12, 4), .5, .66), .5), dark)
        elif kd == 'cloth':
            q = s.N('SeparateXYZ'); s.link(s.pos, q.inputs[0]); f = 820.0; a = s.raw('SINE', s.raw('MULTIPLY', s.raw('ADD', q.outputs[0], q.outputs[1]), f)); b = s.raw('SINE', s.raw('MULTIPLY', q.outputs[2], f)); w = s.map(s.raw('MULTIPLY', a, b), -.8, .8); up(w, .55); dirty(M(S(1.0, w), .22), tuple(c * .5 for c in dark))
            dirty(M(s.map(s.noise(5, 5), .50, .68), .45), hi); dirty(M(s.map(s.noise(9, 5, (1, 1, .5)), .56, .70), .5), (.05, .035, .022)); up(s.map(s.noise(14, 4, (1, 1, .35)), .3, .7), .9)      # faded and stained
        elif kd == 'leather':
            h = s.map(s.cells(140), .0, .13); up(h, .7); dirty(M(S(1.0, h), .4), tuple(c * .4 for c in dark)); up(s.map(s.noise(30, 5, (1, 1, 2.2)), .35, .62), .6); dirty(M(s.map(s.noise(6, 4), .5, .68), .4), hi)
        elif kd == 'wax':
            up(s.map(s.noise(18, 4, (1.6, 1.6, .3)), .35, .65), 1.0); dirty(M(s.map(s.noise(12, 3, (1.6, 1.6, .3)), .60, .42), .4), dark)
        if name == 'metal':      # a body of metal: bent plates with seams and rivets
            q = s.N('SeparateXYZ'); s.link(bent(3, .02), q.inputs[0]); a = s.raw('ABSOLUTE', s.raw('SINE', s.raw('MULTIPLY', q.outputs[2], 34.0))); b = s.raw('ABSOLUTE', s.raw('SINE', s.raw('MULTIPLY', q.outputs[0], 27.0))); g = A(s.map(a, .07, .0), s.map(b, .05, .0)); up(S(1.0, g), 1.6); dirty(M(g, .85), tuple(c * .25 for c in dark)); n = M(s.map(s.raw('ABSOLUTE', s.raw('SUBTRACT', a, .30)), .07, .0), s.map(s.raw('ABSOLUTE', s.raw('SINE', s.raw('MULTIPLY', q.outputs[0], 108.0))), .86, .95)); up(n, .9); dirty(M(n, .6), hi)
    metal_ = kd == 'metal'; dark = tuple(d * .45 + b * .55 for d, b in zip(dark, base)) if metal_ else dark; base = tuple(c * (.66 if kd == 'skin' else .52 if metal_ else 1) for c in base); dark = tuple(c * (.75 if kd == 'skin' else .7 if metal_ else 1) for c in dark); worn = hi if metal_ else tuple(min(1, c * .8 + .02) for c in hi) if kd in ('leather', 'wood', 'bone', 'horn', 'shell', 'stone') else None
    m = R.Mat(name, base, dark, metal=min(1.0, metal * 1.05) if metal_ else metal, rough=(rough + .01) if metal_ else rough, worn=worn, wear=.85, grain='metal' if metal_ else None, scratch=tuple(c * .6 for c in hi), bump=.40 if metal_ else min(1.0, .45 + bump * .9), scale=scale * (.7 if metal_ else 1.35), mud=.55 if kd in ('cloth', 'leather', 'metal') else .25 if kd in ('skin', 'fur') else 0, setup=setup, edge=(.515, .60))
    m.m['kind'] = kd; m.m.diffuse_color = (*base, 1); return m.m

# ------------------------------------------------------------------ better building blocks
def smooth_line(pts, k):
    """a soft curve through the points (Catmull-Rom), k steps between two"""
    P = [pts[0] * 2 - pts[1]] + list(pts) + [pts[-1] * 2 - pts[-2]]; out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for j in range(k): t = j / k; out.append(((b * 2) + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) / 2)
    return out + [pts[-1]]

class Kit(Plain):
    """same calls as the kit in forge.py. 'high' = only drawn in the pictures (rivets, seams): it costs no triangles in the game"""
    def __init__(s): super().__init__(); s.high = False; s.rnd = random.Random(11)
    q = property(lambda s: max(.8, s._q), lambda s, x: setattr(s, '_q', x))
    def mesh(s, name, v, f, m=None, bone=None, smooth=True):
        o = super().mesh(name, v, f, m, bone, smooth)
        if s.high and bone is not None: o['high'] = 1
        return o
    def tube(s, pts, rad, m=None, bone=None, n=12, flat=1.0, up=V((0, 0, 1)), smooth=True, close=True):
        pts = [V(p) for p in pts]; k = len(pts)
        if m and n > 5 and 3 <= k <= 8 and not s.high:
            r = list(rad) if hasattr(rad, '__len__') else [rad] * k; pts = smooth_line(pts, 3); rad = [r[min(i // 3, k - 1)] + (r[min(i // 3 + 1, k - 1)] - r[min(i // 3, k - 1)]) * (i % 3) / 3 for i in range(len(pts))]
        elif m and n > 5 and k == 2 and (pts[1] - pts[0]).length > .08:      # extra rings near the ends: without them the smoothing turns a straight log into a spindle
            r = list(rad) if hasattr(rad, '__len__') else [rad] * 2; e = min(.08, .3 * max(r) / (pts[1] - pts[0]).length); T = (0, e * .25, e, .25, .5, .75, 1 - e, 1 - e * .25, 1); rad = [r[0] + (r[1] - r[0]) * t for t in T]; pts = [pts[0].lerp(pts[1], t) for t in T]
        return super().tube(pts, rad, m, bone, n if n <= 5 or s.high else max(8, round(n * 1.3)), flat, up, smooth, close)
    def limb(s, a, b, ra, rb, m=None, bone=None, bulge=0.0, at=0.35, n=14):
        if not (m and bone and m.get('kind') == 'metal' and min(ra, rb) > .034): return super().limb(a, b, ra, rb, m, bone, bulge, at, n)
        a = V(a); b = V(b); d = (b - a).normalized(); L = (b - a).length; prof = [(.0, 1.10), (.05, 1.16), (.10, 1.02), (.30, 1.03), (.55, .97), (.88, 1.0), (.94, 1.13), (1.0, 1.08)]      # a flared plate with cuffs, not a capsule
        o = Plain.tube(s, [a + d * L * t for t, _ in prof], [(ra + (rb - ra) * t) * f for t, f in prof], m, bone, 22); x = d.cross(V((0, 0, 1)) if abs(d.z) < .7 else V((1, 0, 0))).normalized(); y = x.cross(d); front = y if (y.z if abs(d.z) < .7 else -y.y) > 0 else -y
        Plain.tube(s, [a + d * L * t + front * (ra + (rb - ra) * t) * (1.03 if t < .9 else .99) for t in (.10, .3, .5, .7, .88)], [.004, .008, .009, .008, .004], m, bone, 8); s.high = True
        for t in (.075, .915):
            for i in range(10): q = tau * i / 10; c = a + d * L * t + (x * cos(q) + y * sin(q)) * (ra + (rb - ra) * t) * 1.13; Plain.ball(s, c, .0055, m, bone, seg=10)['wear'] = .7
        s.high = False; return o
    def spike(s, a, b, r, m, bone, bend=(0, 0, 0), n=8, k=7):
        if m is None or n <= 5 or r < .012: return super().spike(a, b, r, m, bone, bend, n, k)
        a = V(a); b = V(b); bend = V(bend); k = 19; ring = .10 if m.get('kind') in ('horn', 'bone') else 0; T = [i / (k - 1) for i in range(k)]
        return Plain.tube(s, [a.lerp(b, t) + bend * sin(math.pi * t) for t in T], [max(.0012, r * (1 - t) ** .8 * (1 + ring * (1 - t) * (i % 2 * 2 - 1) * .5)) for i, t in enumerate(T)], m, bone, max(9, n))
    def ball(s, c, r, m=None, bone=None, rot=(0, 0, 0), seg=20, cut=None):
        if cut is None: return super().ball(c, r, m, bone, rot, seg)
        q = s._q; s._q = 1; o = super().ball(c, r, m, bone, rot, max(56, seg * 2), cut); s._q = q; o['shell'] = 1; return o      # a fine grid, so the cut edge is not a staircase
    def lathe(s, prof, c, m, bone, n=40, fold=0.0, folds=9, sq=(1, 1), seed=0, thick=0.0, jag=0.0):
        P = [V((r, z, 0)) for r, z in prof]; soft = fold and len(P) > 3; P = smooth_line(P, 3) if soft else P; o = super().lathe([(max(.002, p.x), p.y) for p in P], c, m, bone, round(n * (1.7 if fold else 1.3)), fold, folds, sq, seed, thick, jag)
        if fold and thick:   # a hem: the last row again as a thin roll
            nn = round(n * (1.7 if fold else 1.3)); v = o.data.vertices; row = [v[len(v) - nn + i].co.copy() for i in range(nn)]; Plain.tube(s, row + row[:1], .0065, m, bone, 6, close=False)
        return o
    def eyes(s, at, r, m, lid=True):
        super().eyes(at, r, m, lid); dark = mouth(); a = V(at)
        for x in (1, -1):
            c = V((a.x * x, a.y, a.z)); s.ball(c + V((0, -r * .80, 0)), (r * .20, r * .32, r * .62), dark, 'Head', seg=10)      # the pupil
            if r < .011: continue
            for sg, z in ((1, .30), (-1, -.55)):       # eyelids; the upper one slopes to the nose: angry
                o = Plain.ball(s, c, (r * 1.22, r * 1.22, r * 1.22), dark, 'Head', (0, sg * 16 * x, 0), 28, (lambda p, sg=sg, z=z, x=x: (p.z * .97 + p.x * x * -.26) * sg > r * abs(z))); o['skin'] = 1; o.modifiers[0].thickness = r * .16
    def flesh(s, bulk=1.0, belly=0.0, muscle=1.0, legs=1.0, arms=1.0, chest=1.0, claws=None, feet=1.0, fingers=3):
        super().flesh(bulk, belly, muscle, legs, arms, chest, claws, feet, fingers); J = s.J; H = J['Hips']; Ch = J['Chest']; N = J['Neck']; k = bulk; wide = abs(J['UpperArm.L'].x) / .2; mu = max(.6, min(1.08, muscle))
        for i in range(9): t = i / 8; p = H.lerp(N, t); s.ball(p + V((0, (.098 + .022 * sin(math.pi * t)) * k * (chest if t > .5 else 1), .02)), (.017, .017, .013))      # the spine shows
        if not belly and muscle >= .9:
            for i in range(3): z = H.z + .075 + i * .052; [s.ball((x * .034 * k, -.094 * k, z), (.031 * k, .020, .024)) for x in (1, -1)]
        if muscle < .9 and not belly:
            for i in range(5): z = Ch.z + .10 - i * .034; [s.tube([V((sin(a) * .178 * k * chest * wide * x, -cos(a) * .118 * k * chest, z - a * .010)) for a in (.25, .7, 1.15, 1.6, 2.1)], .0085, n=6) for x in (1, -1)]
        def side(d, x):
            U, E, W, Q = (J[b + d] for b in ('UpperArm.', 'LowerArm.', 'Hand.', 'HandEnd.')); a = arms; s.limb(V((.022 * x, N.y - .062 * k, U.z + .012)), U + V((-.02 * x, -.03, .035)), .013, .012, n=8); s.limb(J['Head'] + V((.02 * x, .02, 0)), U + V((-.03 * x, .02, .03)), .036 * k, .034 * k, n=10)
            s.ball(U + V((.03 * x, 0, .022)), (.066 * a * mu, .058 * a * mu, .050 * a * mu)); s.ball(U.lerp(E, .50) + V((0, -.024 * a, .010)), (.070 * a, .030 * a * mu, .034 * a * mu)); s.ball(U.lerp(E, .48) + V((0, .026 * a, -.006)), (.078 * a, .028 * a * mu, .036 * a * mu)); s.ball(E + V((0, .028 * a, 0)), (.022 * a, .018 * a, .020 * a)); s.ball(E.lerp(W, .28) + V((0, -.010 * a, .016 * a)), (.072 * a, .034 * a * mu, .026 * a * mu))
            for i in range(fingers): p = W.lerp(Q, .5) + V((0, (i - (fingers - 1) / 2) * .03 * a, .008)); s.ball(p, (.012 * a, .012 * a, .010 * a)); s.limb(W.lerp(Q, .1) + V((0, (i - (fingers - 1) / 2) * .012 * a, .022 * a)), p, .0055 * a, .006 * a, n=6)
            T, K, F = (J[b + d] for b in ('UpperLeg.', 'LowerLeg.', 'Foot.')); g = legs; s.ball(T.lerp(K, .40) + V((.030 * x * g, -.034 * g, 0)), (.045 * g, .044 * g * mu, .13)); s.ball(T.lerp(K, .45) + V((-.028 * x * g, -.028 * g, -.02)), (.038 * g, .040 * g * mu, .11)); s.ball(T + V((.0, .055 * g, -.02)), (.085 * g, .060 * g, .085)); s.ball(K + V((0, -.038 * g, .005)), (.031 * g, .022 * g, .036 * g))
            [s.ball(K.lerp(F, .30) + V((y * .024 * x * g, .026 * g, 0)), (.027 * g, .030 * g * mu, .085)) for y in (1, -1)]; s.limb(K.lerp(F, .62) + V((0, .034 * g, 0)), F + V((0, .040 * g, -.01)), .012 * g, .013 * g, n=6); [s.ball(F + V((.034 * y * g, .004, .012)), (.012 * g, .014 * g, .014 * g)) for y in (1, -1)]
        s.both(side)
    def tatters(s, z, r, length, m, bone='Hips', n=11, seed=1, sq=(1, 0.8), gap=0.12, c=(0, 0)):
        rnd = random.Random(seed)
        for layer, (rr, ll, off) in enumerate(((r, 1.0, 0), (r * 1.05, .72, .5))):      # two layers of torn strips with folds and a frayed end
            for i in range(n):
                a = tau * (i + off) / n; w = tau * rr / n * (.62 + .3 * rnd.random()); L = length * ll * (.55 + .6 * rnd.random()); t = V((-sin(a), cos(a), 0)); o = V((cos(a) * sq[0], sin(a) * sq[1], 0)); ks, kw = 10, 7; vs = []; fs = []; ph = rnd.random() * 9; end = [rnd.uniform(-.16, .10) for _ in range(kw)]
                for k in range(ks + 1):
                    f = k / ks; ww = w * (1 - .45 * f ** 2) * (1 + .12 * sin(k * 1.3 + i))
                    for j in range(kw): u = j / (kw - 1) * 2 - 1; vs.append(V((c[0], c[1], z)) + o * (rr * (1 + .25 * f) + .012 * sin(k * 1.1 + i) + .014 * f * sin(u * 4.5 + ph + f * 1.5)) + t * u * ww + V((0, 0, -L * f * (1 + end[j] * f ** 4))))
                fs = [(k * kw + j, k * kw + j + 1, (k + 1) * kw + j + 1, (k + 1) * kw + j) for k in range(ks) for j in range(kw - 1)]; x = s.mesh('rag', vs, fs, m, 'near'); md = x.modifiers.new('t', 'SOLIDIFY'); md.thickness = .006
    def blade(s, d, L, w, m, grip, guard=None, off=0.0, kind='sword'):
        J = s.J; b = 'Hand.' + d; p = J[b].lerp(J['HandEnd.' + d], .55) + V((0, 0, -.03)); f = V((0, -1, 0)); g = guard or m; s.tube([p - f * .12, p + f * .1], .0125, grip, b, 8); s.ball(p - f * .13, (.020, .020, .024), g, b, seg=16); s.ring(p - f * .108, .015, .005, g, b, 'Y', 16)
        Plain.tube(s, [p + V((cos(i * .9) * .0135, 0, sin(i * .9) * .0135)) + f * (-.095 + .185 * i / 64) for i in range(65)], .0028, grip, b, 5)      # the wire round the grip
        if kind not in ('sword', 'dagger', 'cleaver'): return p, f, b
        if guard:
            h = .078 if kind != 'dagger' else .048; Plain.tube(s, [p + f * (.100 + .022 * abs(t) ** 2.2) + V((0, 0, h * t)) for t in [i / 8 - 1 for i in range(17)]], [.010 + .004 * abs(abs(i / 8 - 1) - .0) for i in range(17)], guard, b, 10); [s.ball(p + f * .122 + V((0, 0, h * t)), .0155, guard, b, seg=14) for t in (1, -1)]; s.ball(p + f * .104, (.019, .019, .021), guard, b, seg=16)
        n = 34; vs = []; fs = []; rnd = random.Random(zlib.crc32(f'{L}{w}'.encode())); nick = {rnd.randrange(4, n - 3): rnd.uniform(.05, .14) for _ in range(5)}; ring = 12
        for i in range(n + 1):
            t = i / n; ww = w * (1 - .25 * t if t < .8 else max(.02, (1 - t) / .2 * .8)); ww = w * (.7 + .6 * t) * (1 if t < .93 else 1 - (t - .93) / .07 * .5) if kind == 'cleaver' else ww; th = .0085 * (1 - t * .55); y = p + f * (.11 + L * t) + V((0, 0, .05 * sin(t * 2.4) if kind == 'dagger' else 0)); e = ww * (1 - nick.get(i, 0)); gr = .45 if t < .72 and kind != 'cleaver' else 1.0
            for x, z in ((0, e), (th * .62, ww * .62), (th, ww * .30), (th * gr, ww * .16), (th * gr, -ww * .16), (th, -ww * .30), (th * .62, -ww * .62), (0, -ww), (-th * .62, -ww * .62), (-th, -ww * .30), (-th * gr, 0), (-th, ww * .30)): vs.append(y + V((x, 0, z)))
        for i in range(n):
            for j in range(ring): q = (j + 1) % ring; fs.append((i * ring + j, (i + 1) * ring + j, (i + 1) * ring + q, i * ring + q))
        fs += [tuple(range(ring)), tuple(reversed(range(n * ring, n * ring + ring)))]; s.mesh('blade', vs, fs, m, b, False); return p, f, b

def fur(s, m, pts, L, r, seed=3):
    """tufts: three thin bent hairs instead of one thick thorn"""
    rnd = random.Random(seed); many = 3 if len(pts) < 160 else 2
    for (p, d, b, k) in pts:
        d = V(d).normalized()
        for i in range(many): q = V((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))); e = (d + q * .45).normalized() * L * k * rnd.uniform(.65, 1.2); a = V(p) - d * .015 + q * r * .9; o = Plain.spike(s, a, a + e, r * k * (.80 if many == 3 else .9), m, b, bend=(0, 0, -.12 * e.length), n=4, k=4); o['raw'] = 1

exec(compile(_src[_cut:_end], 'forge2.py', 'exec'), globals())      # the recipes and the finishing tools of forge.py, now on this kit
import creatures   # noqa: E402
import jungle   # noqa: E402   the monsters behind the Gate of Tides

def _belt(k, m, metal, z, r, sq=(1, 0.8), y=0.0):
    """belt with a real buckle, holes, a hanging end, pouches and small finds"""
    _old_belt(k, m, metal, z, r, sq, y); g = k.rnd; at = lambda a, o=0.0: V((sin(a) * (r + o) * sq[0], y - cos(a) * (r + o) * sq[1], z)); fy = y - r * sq[1] - .040
    for a, b in (((-.038, .036), (.038, .036)), ((.038, .036), (.038, -.036)), ((.038, -.036), (-.038, -.036)), ((-.038, -.036), (-.038, .036))): k.tube([V((a[0], fy, z - .006 + a[1])), V((b[0], fy, z - .006 + b[1]))], .0065, metal, 'Hips', 8)
    k.tube([V((-.036, fy - .004, z - .006)), V((.030, fy - .006, z - .006))], .0042, metal, 'Hips', 6); a0 = .42; e = at(a0, .030); k.tube([e, e + V((.006, -.006, -.05)), e + V((.012, 0, -.12)), e + V((.010, .006, -.17))], [.014, .016, .015, .010], m, 'Hips', 8, .35)
    for a in (.75 + g.random() * .3, -.8 - g.random() * .4):
        p = at(a, .048) + V((0, 0, -.045)); q = k.box(p, (.075, .046, .072), m, 'Hips', rot=(0, 0, math.degrees(a)), bevel=.014); k.box(p + V((sin(a) * .006, -cos(a) * .006, .022)), (.082, .050, .036), m, 'Hips', rot=(0, 0, math.degrees(a)), bevel=.012); k.ball(p + V((sin(a) * .030, -cos(a) * .030, .006)), .008, metal, 'Hips', seg=10)
    a = 1.75 if g.random() < .5 else -1.8; p = at(a, .034); pick = g.randrange(3); k.tube([p, p + V((0, 0, -.06))], .0035, m, 'Hips', 6)
    if pick == 0: k.ring(p + V((0, 0, -.075)), .017, .003, metal, 'Hips', 'X', 16); [k.tube([p + V((0, y0 * .4, -.09)), p + V((0, y0, -.15))], .0045, metal, 'Hips', 6) for y0 in (-.018, 0, .018)]       # keys
    elif pick == 1: b = bone(); c = p + V((0, 0, -.085)); k.ball(c, (.026, .028, .026), b, 'Hips', seg=16); k.ball(c + V((sin(a) * .010, -cos(a) * .010, -.020)), (.017, .017, .014), b, 'Hips', seg=12); d = mouth(); [k.ball(c + V((sin(a) * .022 + cos(a) * .010 * x, -cos(a) * .022 + sin(a) * .010 * x, -.002)), .0075, d, 'Hips', seg=10) for x in (1, -1)]   # a small skull
    else: k.lathe([(.004, .0), (.020, -.004), (.024, -.022), (.021, -.045), (.009, -.056), (.009, -.070), (.012, -.072)][::-1], p + V((0, 0, -.055)), mat('clay flask', (.24, .13, .07), (.10, .05, .03), 12, .5), 'Hips', 18)
def _pauldron(k, m, rim, d, x, r=0.12, spikes=None, layers=2, up=0.03):
    _old_pauldron(k, m, rim, d, x, r, spikes, layers, up); U = k.J['UpperArm.' + d]; c = U + V((.02 * x, 0, up)); q = V((.42 * x, 0, .90)); k.tube([c + V((x * r * cos(t) * .98, 0, r * .85 * sin(t) * 1.02)) for t in [math.radians(6 + 12 * i) for i in range(10)]], .0072, rim, 'UpperArm.' + d, 8)
    if not spikes: k.ball(c + V((q.x * r, 0, q.z * r * .9)), (.024, .024, .016), rim, 'UpperArm.' + d, rot=(0, 25 * x, 0), seg=16)
_old_belt, _old_pauldron = creatures.belt, creatures.pauldron
for _m in (creatures, cast, table, objects):
    for _n, _f in (('belt', _belt), ('pauldron', _pauldron)):
        if hasattr(_m, _n): setattr(_m, _n, _f)
mouth, bone, horn, steel, gold, leather, cloth, glow, teeth = (getattr(creatures, x) for x in 'mouth bone horn steel gold leather cloth glow teeth'.split())
# the loose weapons for the hand and the ground: stand on their grip end, wide side along x (ObjectBuilder.cs makes Characters/W_<kind> of them)
def _haft(k, L, r, wrap0, wrap1, wood, le, metal_):
    k.tube([(0, 0, L * i / 9) for i in range(10)], [r * (1 + .10 * sin(i * 1.7)) for i in range(10)], wood, 'x', 14); k.lathe([(0, -.004), (r * 1.35, .0), (r * 1.55, .018), (r * 1.3, .034), (r * .9, .036)], (0, 0, 0), metal_, 'x', 18)
    n = int((wrap1 - wrap0) / .011); Plain.tube(k, [V((cos(i * .7) * r * 1.13, sin(i * .7) * r * 1.13, wrap0 + (wrap1 - wrap0) * i / (n * 9))) for i in range(n * 9)], .0062, le, 'x', 6); [k.ring((0, 0, z), r * 1.22, .0065, metal_, 'x') for z in (wrap0 - .004, wrap1 + .004)]
def _moon(k, side, z, x0, x1, h0, h1, th, m, bow=.10):
    """half moon blade: thin at the edge, thick at the socket, with a hollow behind the edge"""
    U, W = 14, 22; f = lambda u, v, s: V((side * (x0 + (x1 - x0) * u + bow * u * (1 - v * v) - bow * .6 * u), s * th * (max(0, 1 - u) ** .75 * (.62 if .30 < u < .66 else 1) + .02), z + v * (h0 + (h1 - h0) * u ** 1.7) + .012 * u * v * v)); vs = [f(i / U, j / W * 2 - 1, s) for s in (-1, 1) for i in range(U + 1) for j in range(W + 1)]; I = lambda s, i, j: s * (U + 1) * (W + 1) + i * (W + 1) + j; fs = []
    for i in range(U):
        for j in range(W): a, b, c, d = (i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1); q = [I(0, *a), I(0, *b), I(0, *c), I(0, *d)]; p = [I(1, *d), I(1, *c), I(1, *b), I(1, *a)]; fs += [tuple(q), tuple(p)] if side > 0 else [tuple(q[::-1]), tuple(p[::-1])]
    rim = [(i, 0) for i in range(U + 1)] + [(U, j) for j in range(1, W + 1)] + [(i, W) for i in range(U - 1, -1, -1)] + [(0, j) for j in range(W - 1, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]): q = (I(0, *b), I(0, *a), I(1, *a), I(1, *b)); fs.append(q if side > 0 else q[::-1])
    k.mesh('blade', vs, fs, m, 'x', False)
def weapon_axe(k):
    w, le, st, g = objects.wood(), leather(), steel((.30, .31, .34)), gold(); _haft(k, .93, .0165, .05, .27, w, le, st); [_moon(k, s, .76, .012, .27, .055, .165, .021, st) for s in (1, -1)]; k.lathe([(.021, .665), (.034, .69), (.034, .83), (.021, .855)], (0, 0, 0), st, 'x', 20); [k.ring((0, 0, z), .034, .007, g, 'x') for z in (.695, .825)]; k.spike((0, 0, .90), (0, 0, 1.03), .017, st, 'x', n=10); [k.ball((x * .055, y * .020, .76), .009, g, 'x', seg=10) for x in (1, -1) for y in (1, -1)]
def weapon_club(k):
    w, le, st = objects.wood((.24, .135, .065)), leather(), steel((.20, .20, .22)); k.tube([(.0, 0, 0), (.004, 0, .2), (-.006, 0, .42), (.004, 0, .62), (0, 0, .80), (0, 0, .90)], [.018, .020, .031, .058, .070, .046], w, 'x', 18); k.ball((0, 0, 0), (.027, .027, .022), st, 'x'); Plain.tube(k, [V((cos(i * .7) * .0225, sin(i * .7) * .0225, .04 + .20 * i / 170)) for i in range(171)], .0062, le, 'x', 6)
    [k.ring((0, 0, z), r, .009, st, 'x') for z, r in ((.50, .046), (.66, .066), (.82, .071))]; [k.spike((cos(a) * .058, sin(a) * .058, z), (cos(a) * .148, sin(a) * .148, z + .012), .017, st, 'x', n=7) for i, z in enumerate((.58, .74, .865)) for a in [i * .52 + j * math.tau / 6 for j in range(6)]]; [k.ball((cos(a) * .072, sin(a) * .072, .66), .0065, st, 'x', seg=8) for a in [j * math.tau / 10 for j in range(10)]]
def weapon_dagger(k):
    le, st, g = leather((.10, .03, .025)), steel((.36, .37, .40)), gold(); _haft(k, .20, .0135, .03, .165, le, le, g); k.ball((0, 0, -.004), (.024, .018, .020), g, 'x'); Plain.tube(k, [V((x * .092, 0, .195 + .020 * abs(x) ** 2)) for x in [i / 8 - 1 for i in range(17)]], [.0075 + .004 * abs(i / 8 - 1) for i in range(17)], g, 'x', 10); [k.ball((s * .094, 0, .216), .0125, g, 'x', seg=12) for s in (1, -1)]; k.ball((0, -.013, .195), (.013, .008, .013), mat('ruby', (.45, .015, .02), (.18, .004, .006), 6, .1), 'x', seg=12)
    n = 26; ring = [(1, 0), (.55, .8), (.2, .45), (-.2, .45), (-.55, .8), (-1, 0), (-.55, -.8), (-.2, -.45), (.2, -.45), (.55, -.8)]; vs = [V((x * .031 * (1 - .18 * t + .22 * sin(t * 3)) * min(1, (1.02 - t) / .28) + .010 * sin(t * 5), y * .0078 * (1 - .5 * t), .205 + .52 * t)) for t in [i / n for i in range(n + 1)] for x, y in ring]; q = len(ring); k.mesh('blade', vs, [(i * q + j, i * q + (j + 1) % q, (i + 1) * q + (j + 1) % q, (i + 1) * q + j) for i in range(n) for j in range(q)] + [tuple(range(q))[::-1], tuple(range(n * q, n * q + q))], st, 'x', False)
def weapon_spear(k):
    w, le, st, g = objects.wood((.23, .14, .07)), leather(), steel((.32, .33, .36)), gold(); _haft(k, 1.62, .0155, .62, .98, w, le, st); k.lathe([(.017, 1.48), (.024, 1.50), (.0235, 1.58), (.028, 1.60), (.020, 1.66), (.012, 1.72)], (0, 0, 0), st, 'x', 18); [k.ring((0, 0, z), .025, .0055, g, 'x') for z in (1.505, 1.59)]
    n = 26; ring = [(1, 0), (.5, .55), (.13, .7), (0, 1.0), (-.13, .7), (-.5, .55), (-1, 0), (-.5, -.55), (-.13, -.7), (0, -1.0), (.13, -.7), (.5, -.55)]; vs = [V((x * (.014 + .046 * sin(min(1, t * 1.9) * math.pi / 2) * (1 - t) ** .8), y * .0135 * (1 - .75 * t), 1.66 + .33 * t)) for t in [i / n for i in range(n + 1)] for x, y in ring]; q = len(ring); k.mesh('blade', vs, [(i * q + j, i * q + (j + 1) % q, (i + 1) * q + (j + 1) % q, (i + 1) * q + j) for i in range(n) for j in range(q)] + [tuple(range(q))[::-1], tuple(range(n * q, n * q + q))], st, 'x', False)
    [_moon(k, s, 1.635, .012, .075, .014, .030, .009, st, .02) for s in (1, -1)]; red = cloth((.36, .03, .025)); [k.tube([V((cos(a) * .020, sin(a) * .020, 1.50)), V((cos(a) * .040, sin(a) * .040, 1.44)), V((cos(a) * .034, sin(a) * .034, 1.35 + .02 * (i % 3)))], [.0045, .0065, .002], red, 'x', 5) for i, a in enumerate([j * math.tau / 16 for j in range(16)])]
def _disc(k, r, dome, th, m, n=64, rings=10, out=lambda a: 1.0, cy=.5):
    """a domed plate that stands upright and looks to -y; out(angle) = its outline"""
    vs = [V((0, -dome, cy)), V((0, -dome + th, cy))]; fs = []
    for s in (0, 1):
        for i in range(1, rings + 1):
            for j in range(n): a = math.tau * j / n; u = i / rings; q = r * u * out(a); vs.append(V((cos(a) * q, -dome * (1 - u * u) + s * th, cy + sin(a) * q)))
    I = lambda s, i, j: 2 + s * rings * n + (i - 1) * n + j % n
    for s in (0, 1):
        for j in range(n): t = (s, I(s, 1, j), I(s, 1, j + 1)); fs.append(t if s == 0 else t[::-1])
        for i in range(1, rings):
            for j in range(n): q = (I(s, i, j), I(s, i + 1, j), I(s, i + 1, j + 1), I(s, i, j + 1)); fs.append(q if s == 0 else q[::-1])
    fs += [(I(0, rings, j), I(1, rings, j), I(1, rings, j + 1), I(0, rings, j + 1)) for j in range(n)]; return k.mesh('plate', vs, fs, m, 'x', True)
def weapon_shield1(k):
    w, st, le = objects.wood((.27, .16, .08)), steel((.27, .28, .30)), leather(); _disc(k, .47, .075, .022, w); [k.box((x, -.071 + .30 * x * x, .5), (.006, .014, 2 * (.45 ** 2 - x * x) ** .5), mat('gap', (.05, .03, .02), (.02, .012, .008), 9), 'x') for x in (-.33, -.22, -.11, .11, .22, .33)]
    k.ring((0, -.004, .5), .465, .017, st, 'x', axis='Y', n=60); k.ball((0, -.075, .5), (.105, .058, .105), st, 'x', seg=30); k.ring((0, -.070, .5), .118, .010, st, 'x', axis='Y', n=30); [k.ball((cos(a) * .465, -.022, .5 + sin(a) * .465), .0105, st, 'x', seg=10) for a in [math.tau * i / 18 for i in range(18)]]; [k.ball((cos(a) * .135, -.078, .5 + sin(a) * .135), .009, st, 'x', seg=10) for a in [math.tau * i / 6 for i in range(6)]]
    [k.tube([V((cos(a) * r, -.082 + .32 * r * r, .5 + sin(a) * r)) for r in (.13, .22, .32, .45)], [.020, .017, .014, .012], st, 'x', 8, flat=.45, up=V((0, 1, 0))) for a in [math.tau * i / 4 + math.pi / 4 for i in range(4)]]; k.tube([V((-.16, .02, .5)), V((0, .075, .5)), V((.16, .02, .5))], .016, le, 'x', 10)
def weapon_shield2(k):
    st, g, bl, le = steel((.33, .34, .37)), gold(), cloth((.30, .03, .03)), leather(); out = lambda a: (1.0 if sin(a) >= 0 else 1 + .42 * (-sin(a)) ** 3) * (.80 + .20 * abs(sin(a)) if sin(a) < .3 else min(1.05, .82 / max(.60, abs(cos(a))) if abs(cos(a)) > .72 else .93 / max(.7, sin(a)))) * .92
    _disc(k, .47, .085, .016, st, 72, 12, out, .56); rim = [V((cos(a) * .47 * out(a), -.006, .56 + sin(a) * .47 * out(a))) for a in [math.tau * i / 72 for i in range(73)]]; Plain.tube(k, rim, .0135, g, 'x', 10); inn = [V((cos(a) * .40 * out(a), -.030, .56 + sin(a) * .40 * out(a))) for a in [math.tau * i / 72 for i in range(73)]]; Plain.tube(k, inn, .0055, g, 'x', 8)
    k.tube([V((0, -.045, .20)), V((0, -.080, .40)), V((0, -.092, .58)), V((0, -.052, .88))], [.014, .024, .030, .018], g, 'x', 10, flat=.5, up=V((0, 1, 0))); k.tube([V((-.29, -.050, .66)), V((-.12, -.086, .66)), V((.12, -.086, .66)), V((.29, -.050, .66))], [.016, .026, .026, .016], g, 'x', 10, flat=.5, up=V((1, 0, 0))); k.ball((0, -.104, .66), (.036, .022, .036), mat('ruby', (.45, .015, .02), (.18, .004, .006), 6, .1), 'x', seg=18); [k.ball((cos(a) * .435 * out(a), -.022, .56 + sin(a) * .435 * out(a)), .008, g, 'x', seg=10) for a in [math.tau * i / 20 for i in range(20)]]; k.tube([V((-.16, .02, .56)), V((0, .075, .56)), V((.16, .02, .56))], .016, le, 'x', 10)
def _sword(k, L, w0, w1, th, guard, grip, m, le, g, curve=0.0, waves=0.0, fuller=True):
    _haft(k, grip, .0145, .03, grip - .03, le, le, g); k.ball((0, 0, -.006), (.026, .018, .026), g, 'x', seg=18); z0 = grip + .012; Plain.tube(k, [V((x * guard, 0, z0 - .004 + .028 * abs(x) ** 2.4)) for x in [i / 9 - 1 for i in range(19)]], [.0085 + .005 * abs(i / 9 - 1) ** 2 for i in range(19)], g, 'x', 12); [k.ball((s * guard, 0, z0 + .026), .0145, g, 'x', seg=14) for s in (1, -1)]; k.box((0, 0, z0 + .006), (.050, .032, .036), g, 'x', bevel=.007)
    n = 44; ring = [(1, 0), (.62, .72), (.24, 1.0), (.10, .45 if fuller else 1.05), (-.10, .45 if fuller else 1.05), (-.24, 1.0), (-.62, .72), (-1, 0), (-.62, -.72), (-.24, -1.0), (-.10, -.45 if fuller else -1.05), (.10, -.45 if fuller else -1.05), (.24, -1.0), (.62, -.72)]; q = len(ring); vs = []
    for i in range(n + 1):
        t = i / n; w = (w0 + (w1 - w0) * t) * min(1, ((1.0 - t) / .11) ** .7 if t > .89 else 1) + 1e-4; mid = curve * t * t + waves * sin(t * 19) * (1 - t)
        for x, y in ring: yy = y if t < .74 or abs(x) > .11 or not fuller else y * (1 + min(1, (t - .74) / .06) * 1.1); vs.append(V((mid + x * w, yy * th * (1 - .55 * t), z0 + .012 + L * t)))
    k.mesh('blade', vs, [(i * q + j, i * q + (j + 1) % q, (i + 1) * q + (j + 1) % q, (i + 1) * q + j) for i in range(n) for j in range(q)] + [tuple(range(q))[::-1], tuple(range(n * q, n * q + q))], m, 'x', False)
def weapon_sword(k): _sword(k, .86, .030, .021, .0062, .115, .19, steel((.38, .39, .42)), leather((.12, .05, .03)), steel((.24, .23, .22)))
def weapon_greatsword(k): _sword(k, 1.12, .044, .030, .0075, .175, .30, steel((.30, .32, .36)), leather((.05, .05, .07)), gold()); st = steel((.30, .32, .36)); [k.spike((s * .035, 0, .40), (s * .10, 0, .47), .016, st, 'x', n=8) for s in (1, -1)]
def weapon_flame(k): _sword(k, .95, .038, .024, .0068, .13, .21, steel((.33, .27, .25)), leather((.20, .04, .03)), gold(), waves=.022); k.ball((0, -.018, .222), (.016, .010, .016), glow((1, .35, .05), 6), 'x', seg=14)
def weapon_curved(k): _sword(k, .80, .030, .034, .0062, .07, .18, steel((.40, .40, .40)), leather((.03, .10, .10)), gold(), curve=.13, fuller=False)
def weapon_katana(k): _sword(k, .92, .019, .016, .0060, .055, .26, steel((.44, .45, .48)), leather((.03, .03, .05)), steel((.12, .11, .11)), curve=-.075, fuller=False)
def weapon_hammer(k):
    w, le, st, g = objects.wood((.20, .12, .06)), leather(), steel((.26, .27, .30)), gold(); _haft(k, .90, .0175, .05, .30, w, le, st); k.box((0, 0, .80), (.27, .105, .115), st, 'x', bevel=.014); [k.box((s * .145, 0, .80), (.045, .135, .145), st, 'x', bevel=.012) for s in (1, -1)]; [k.box((s * .085, 0, .80), (.014, .113, .123), g, 'x', bevel=.004) for s in (1, -1)]; k.box((0, 0, .80), (.055, .116, .126), g, 'x', bevel=.006); k.spike((0, 0, .86), (0, 0, .99), .021, st, 'x', n=10); [k.ball((s * .172, y * .040, .80 + z * .044), .0085, st, 'x', seg=8) for s in (1, -1) for y in (1, -1) for z in (1, -1)]
def weapon_staff(k):
    w, le, g = objects.wood((.17, .11, .07)), leather((.10, .05, .12)), gold(); k.tube([(0, 0, 0), (.008, 0, .3), (-.006, .004, .7), (.008, 0, 1.1), (0, 0, 1.45)], [.019, .017, .0175, .019, .024], w, 'x', 14); Plain.tube(k, [V((cos(i * .7) * .0195, sin(i * .7) * .0195, .42 + .36 * i / 300)) for i in range(301)], .0055, le, 'x', 6); [k.ring((0, 0, z), .024, .006, g, 'x') for z in (.41, .79, 1.36)]
    for i in range(4): a = i * math.tau / 4; k.tube([V((cos(a) * .015, sin(a) * .015, 1.40)), V((cos(a) * .085, sin(a) * .085, 1.50)), V((cos(a) * .088, sin(a) * .088, 1.62)), V((cos(a) * .030, sin(a) * .030, 1.72))], [.013, .012, .010, .004], w, 'x', 10)
    k.ball((0, 0, 1.575), .056, glow((.55, .35, 1), 6), 'x', seg=22)
objects.OBJ.update({f.__name__: f for f in (weapon_axe, weapon_club, weapon_dagger, weapon_spear, weapon_shield1, weapon_shield2, weapon_sword, weapon_greatsword, weapon_flame, weapon_curved, weapon_katana, weapon_hammer, weapon_staff)})
exec(compile(open(os.path.join(WORKSHOP, 'weapons.py'), encoding='utf-8').read(), 'weapons.py', 'exec'), globals())      # the second, better set and the legendary ones; OLDARMS=1 = the set above
# monsters that were borrowed mannequins before (same columns as bestiary.txt); GameData.cs gives them to the enemies husk and archer
NEW = """hollow_husk|Hollow Husk|M|crypt|norm|flesh:ash|ghoul|orange|rags:brown,leather:brown|none|none|physical
gloam_archer|Gloam Archer|R|crypt|thin|flesh:pale|skull|green|leather:brown,rags:black,cape:black,mantle:brown,hood:brown|none|bow|physical"""
creatures.MAKE.update(dict(table.monster(l) for l in NEW.split('\n')))
try: from rich_extras import EXTRA
except ImportError: EXTRA = {}

# ------------------------------------------------------------------ every part: a fine version for the pictures, a light version for the game
DENT = dict(metal=(.0016, 9), leather=(.0022, 16), bone=(.0014, 18), horn=(.0012, 14), wood=(.0035, 14), stone=(.0050, 11), ice=(.0035, 9), skin=(.0022, 16), wax=(.0030, 14), scale=(.0015, 14), shell=(.0014, 12), plant=(.0020, 18), fur=(.0020, 20))
def put_mesh(o, bm): bm.to_mesh(o.data); bm.free(); o.data.update()
def baked_mesh(o):
    """apply every modifier without the slow operator"""
    C.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(C.evaluated_depsgraph_get())); o.modifiers.clear(); old = o.data; o.data = me; bpy.data.meshes.remove(old)
def loops_of(bm):
    left = {e for e in bm.edges if len(e.link_faces) == 1}; out = []
    while left:
        e = left.pop(); a, b = e.verts; chain = [a, b]
        while True:
            n = next((x for x in chain[-1].link_edges if x in left), None)
            if n is None: break
            left.discard(n); chain.append(n.other_vert(chain[-1]))
        out.append(chain)
    return out
def edge_work(k, o, bm):
    """the rim of a shell: made smooth, rolled, with rivets (metal) or stitches (leather, cloth) just inside"""
    m = o.data.materials[0]; kd = m.get('kind'); b = o['bone']
    if kd not in ('metal', 'leather', 'cloth'): return
    for ch in loops_of(bm):
        ring = ch[0] is ch[-1]; ch = ch[:-1] if ring else ch; n = len(ch)
        if n < 12: continue
        for _ in range(14):
            new = [(ch[i - 1].co + ch[i].co * 2 + ch[(i + 1) % n].co) / 4 if ring or 0 < i < n - 1 else ch[i].co.copy() for i in range(n)]
            for v, p in zip(ch, new): v.co = p
        bm.normal_update(); P = [v.co.copy() for v in ch]; N = [v.normal.copy() for v in ch]; IN = []
        for v in ch: c = sum((f.calc_center_median() for f in v.link_faces), V()) / max(1, len(v.link_faces)); IN.append(c - v.co)
        for _ in range(6): IN = [(IN[i - 1] + IN[i] * 2 + IN[(i + 1) % n]) / 4 for i in range(n)]
        IN = [q.normalized() for q in IN]; L = sum((P[i] - P[i - 1]).length for i in range(1, n)); r = min(.0085, .0045 + L * .004) if kd == 'metal' else .0045; line = P[::max(1, n // 48)]; x = Plain.tube(k, line + line[:1] if ring else line, r, m, b, 8, close=not ring); x['wear'] = .55
        k.high = True; d = 0; step = .055 if kd == 'metal' else .013; tree = BVHTree.FromBMesh(bm)
        for i in range(1, n):
            d += (P[i] - P[i - 1]).length
            if d < step: continue
            d = 0; q = tree.find_nearest(P[i] + IN[i] * (.022 if kd == 'metal' else .012))
            if q[0] is None: continue
            nor = q[1] if q[1].dot(N[i]) > 0 else -q[1]
            if kd == 'metal': x = Plain.ball(k, q[0] + nor * .010, .0062, m, b, seg=10); x['wear'] = .7
            else: t = (P[i] - P[i - 1]).normalized() * .0045; w = q[0] + nor * .0105; Plain.tube(k, [w - t, w + nor * .001, w + t], [.001, .0016, .001], THREAD[0], b, 5)
        k.high = False
THREAD = [None]; NEAR = []
def engrave(k, o, bm):
    """a breastplate gets a keel and curved raised lines (pictures only)"""
    m = o.data.materials[0]; tree = BVHTree.FromBMesh(bm); X = [v.co.x for v in bm.verts]; Z = [v.co.z for v in bm.verts]; mid, w = (max(X) + min(X)) / 2, (max(X) - min(X)) / 2; z0, z1 = min(Z), max(Z); h = z1 - z0; k.high = True
    def line(pts, r):
        out = []
        for u, v in pts:
            q = tree.ray_cast(V((mid + u * w, -2, z0 + v * h)), V((0, 1, 0)))
            if q[0] is None: continue
            out.append(q[0] + V((0, -.0125, 0)))
        if len(out) > 3: Plain.tube(k, out, [r * (.3 + .7 * sin(math.pi * min(1, .1 + i / (len(out) - 1) * .85))) for i in range(len(out))], m, o['bone'], 6)['wear'] = .6
    T = [i / 22 for i in range(23)]; line([(0, .06 + .88 * t) for t in T], .0075)
    for x in (1, -1):
        line([(x * (.10 + .62 * t), .88 - .30 * t ** 2) for t in T], .0045); line([(x * (.10 + .55 * t), .18 + .22 * t ** 2) for t in T], .0045)
        line([(x * (.42 + .20 * (1 - t) ** .7 * cos(t * 8.5)), .50 + .20 * (1 - t) ** .7 * sin(t * 8.5)) for t in T], .0042)      # a scroll
    k.high = False
def refine(o, k):
    """high = fine, dented, folded; low = the same shape with few triangles"""
    m = o.data.materials[0]; kd = m.get('kind', 'plain'); solid = next((x.thickness for x in o.modifiers if x.type == 'SOLIDIFY'), 0); bev = next((x.width for x in o.modifiers if x.type == 'BEVEL'), 0); o.modifiers.clear(); flatd = not o.data.polygons[0].use_smooth; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
    if o.get('shell') and solid:
        edge_work(k, o, bm)
        if o['bone'] == 'Chest' and kd == 'metal' and max(v.co.x for v in bm.verts) - min(v.co.x for v in bm.verts) > .26: engrave(k, o, bm)
    tris0 = sum(len(f.verts) - 2 for f in bm.faces) * (2 if solid else 1); el = sum(e.calc_length() for e in bm.edges) / max(1, len(bm.edges)); size = max((max(v.co[i] for v in bm.verts) - min(v.co[i] for v in bm.verts)) for i in range(3)) if bm.verts else 0; put_mesh(o, bm)
    if o.get('raw') or not o.data.polygons: lo = o.copy(); lo.data = o.data.copy(); C.collection.objects.link(lo); return lo
    if flatd: x = o.modifiers.new('b', 'BEVEL'); x.width = bev or .0016; x.segments = 3; x.limit_method = 'ANGLE'; x.angle_limit = math.radians(24)
    lv = 0; faces = len(o.data.polygons); goal = .006 if size < .5 else .009
    while lv < 4 and el / 2 ** lv > goal and faces * 4 ** (lv + 1) < 60000: lv += 1
    lv = max(lv, 1 if not o.get('high') and faces < 9000 else 0)
    if lv: x = o.modifiers.new('s', 'SUBSURF'); x.levels = x.render_levels = lv; x.subdivision_type = 'SIMPLE' if flatd else 'CATMULL_CLARK'
    if o.modifiers: baked_mesh(o)
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); me = o.data
    if not o.get('high') and size > .03 and not (flatd and kd == 'metal'):
        no = [v.normal.copy() for v in me.vertices]; amp, sc = DENT.get(kd, (.0012, 14)); amp *= min(1, size / .12)
        if kd == 'cloth':
            amp = .0075 * min(1, size / .3)
            for v, n in zip(me.vertices, no): p = v.co; f = noise.noise(V((p.x * 11, p.y * 11, p.z * 2.6))); v.co += n * amp * ((1 - abs(f) * 2) ** 2 * .9 - .3 + .35 * noise.noise(p * 26))
        else:
            for v, n in zip(me.vertices, no): v.co += n * amp * noise.fractal(v.co * sc, 1.0, 2.0, 3)
    sheet = None
    if solid:       # the light version loses its triangles while it is still one sheet, then gets its thickness: the two sides never cross
        sheet = o.copy(); sheet.data = o.data.copy(); C.collection.objects.link(sheet); x = o.modifiers.new('t', 'SOLIDIFY'); x.thickness = solid; x.offset = 1; baked_mesh(o)
    if o.get('wear'): o.data.attributes.new('wear', 'FLOAT', 'POINT').data.foreach_set('value', [o['wear']] * len(o.data.vertices))
    if o.get('high'):
        if sheet: bpy.data.objects.remove(sheet)
        return None
    if o.get('lo'):       # a blade brings its own light version (weapons.py)
        if sheet: bpy.data.objects.remove(sheet)
        return bpy.data.objects[o['lo']]
    lo = sheet or o.copy()
    if not sheet: lo.data = o.data.copy(); C.collection.objects.link(lo)
    now = sum(len(p.vertices) - 2 for p in lo.data.polygons); area = sum(p.area for p in lo.data.polygons); want = max(30, min(tris0 * (1.15 if tris0 < 1500 else .75), 3200), min(area * 700, 1800)) if not o.get('raw') else now; want = want * .5 if sheet else want
    if now > want: x = lo.modifiers.new('d', 'DECIMATE'); x.ratio = want / now; baked_mesh(lo)
    if sheet and o['bone'] == 'near' and NEAR: weights(lo, k, 3.0, NEAR[0]); lo['weighed'] = 1       # both sides of a cloth follow the bones in the same way
    if sheet: x = lo.modifiers.new('t', 'SOLIDIFY'); x.thickness = solid; x.offset = 1; baked_mesh(lo)
    return lo

def important(o, x): o.data.attributes.new('imp', 'FLOAT', 'FACE').data.foreach_set('value', x if hasattr(x, '__len__') else [x] * len(o.data.polygons))
def share_space(low):
    """the face gets more of the picture than the rags"""
    a = low.data.attributes.get('imp')
    if a is None: return
    n = len(low.data.polygons); f = np.zeros(n, np.float32); a.data.foreach_get('value', f); f[f == 0] = 1; ln = np.zeros(n, np.int32); low.data.polygons.foreach_get('loop_total', ln); uv = np.zeros(len(low.data.loops) * 2, np.float32); L = low.data.uv_layers[0].data; L.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    bm = bmesh.new(); bm.from_mesh(low.data); lay = bm.loops.layers.uv.active; seen = [False] * n; bm.faces.ensure_lookup_table(); key = lambda l: (l.vert.index, round(l[lay].uv.x, 5), round(l[lay].uv.y, 5))
    for f0 in bm.faces:      # one size for a whole island
        if seen[f0.index]: continue
        isl = [f0]; seen[f0.index] = True; i = 0
        while i < len(isl):
            for l in isl[i].loops:
                for g in l.edge.link_faces:
                    if seen[g.index]: continue
                    mine = {key(l), key(l.link_loop_next)}
                    if mine <= {key(q) for q in g.loops}: seen[g.index] = True; isl.append(g)
            i += 1
        k = float(np.mean([f[g.index] for g in isl]))
        for g in isl:
            for l in g.loops: l[lay].uv *= k
    bm.to_mesh(low.data); bm.free(); active(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0010, shape_method='CONVEX'); bpy.ops.object.mode_set(mode='OBJECT'); low.data.attributes.remove(low.data.attributes['imp'])

def life(k, body, skin):
    """what a body went through: sewn wounds on flesh (pictures only), hanging drips on wax"""
    kd = skin.get('kind'); J = k.J; g = k.rnd
    if kd == 'skin':
        tree = BVHTree.FromPolygons([v.co for v in body.data.vertices], [p.vertices for p in body.data.polygons]); wound = mat('wound flesh', (.26, .035, .030), (.09, .010, .012), 24, .35); k.high = True
        for _ in range(g.randint(4, 7)):
            where = g.choice(('Chest', 'Chest', 'Spine', 'UpperArm.L', 'UpperArm.R', 'LowerArm.L', 'UpperLeg.L', 'UpperLeg.R')); c = J[where] + V((g.uniform(-.08, .08), 0, g.uniform(-.05, .12) if where in ('Chest', 'Spine') else 0)) + ((J[where.replace('Upper', 'Lower')] - J[where]) * g.uniform(.3, .7) if where.startswith('Upper') else V()); side = V((0, g.choice((-1, -1, 1)), 0)); a = g.uniform(0, math.pi); d = V((cos(a), 0, sin(a))); L = g.uniform(.06, .15); line = []; nor = []
            for i in range(13):
                t = i / 12 - .5; q = tree.ray_cast(c + d * L * t + V((sin(t * 7) * .006, 0, 0)) + side * .5, -side, .6)
                if q[0]: line.append(q[0]); nor.append(q[1])
            if len(line) < 9 or max((line[i] - line[i - 1]).length for i in range(1, len(line))) > .03: continue
            Plain.tube(k, [p + n * .0005 for p, n in zip(line, nor)], [.0045 * sin(math.pi * (.08 + .84 * i / (len(line) - 1))) for i in range(len(line))], wound, 'Chest', 8)
            if g.random() < .65: [Plain.tube(k, [line[i] - x * .011 + nor[i] * .001, line[i] + nor[i] * .0055, line[i] + x * .011 + nor[i] * .001], .0014, THREAD[0], 'Chest', 5) for i in range(1, len(line) - 1, 2) for x in [(line[i + 1] - line[i - 1]).normalized().cross(nor[i])]]
        k.high = False
    if kd == 'wax':
        drip = lambda p, L, r_, b: (Plain.tube(k, [p + V((0, 0, .02)), p - V((0, 0, L * .4)), p - V((0, 0, L * .8)), p - V((0, 0, L))], [r_, r_ * .75, r_ * .5, r_ * .62], skin, b, 8), k.ball(p - V((0, 0, L)), (r_ * .72, r_ * .72, r_), skin, b, seg=10))
        for d in 'LR':
            for i in range(9): t = (i + .5) / 9; b = 'UpperArm.' if t < .5 else 'LowerArm.'; drip(J['UpperArm.' + d].lerp(J['Hand.' + d], t) + V((0, g.uniform(-.02, .02), -.030)), g.uniform(.04, .15), g.uniform(.007, .013), b + d)
        z = J['Hips'].z + .02
        for i in range(26): a = tau * i / 26; drip(V((cos(a) * .150, sin(a) * .115, z)), g.uniform(.10, .30), g.uniform(.012, .022), 'Hips')

# ------------------------------------------------------------------ bake: colour, relief, metal, shine, shadow
def bake_rich(high, low, name, size, folder, reach=.008):
    sc = C.scene; R.gpu(); sc.cycles.use_denoising = False; mats = [R.Mat.all[m.name] for m in high.data.materials if m and m.name in R.Mat.all]; bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = reach; bk.max_ray_distance = reach * 2.8; bk.margin = 10; bk.normal_space = 'TANGENT'
    tm = bpy.data.materials.new('Target'); tm.use_nodes = True; nt = tm.node_tree; tex = nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active = tex; low.data.materials.clear(); low.data.materials.append(tm); low.data.polygons.foreach_set('material_index', [0] * len(low.data.polygons)); got = {}
    def run(kind, key, samples):
        im = bpy.data.images.new(name + key, size, size, float_buffer=True, is_data=True); tex.image = im; sc.cycles.samples = samples; active(low, [high]); bpy.ops.object.bake(type=kind); a = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(a); got[key] = a.reshape(size, size, 4); bpy.data.images.remove(im)
    for key, n in (('color', 6), ('metal', 2), ('rough', 2), ('ao', 20)): [m.show(key) for m in mats]; run('EMIT', key, n)
    [m.show(None) for m in mats]; run('NORMAL', 'normal', 6); one = np.ones((size, size, 1), np.float32); L = lambda k: got[k][..., :1]; ao = np.clip((L('ao') - .3) / .7, 0, 1); col = got['color'][..., :3] * (.58 + .42 * ao)
    for tag, a in (('Color', np.concatenate((R.srgb(col), one), 2)), ('Normal', np.concatenate((got['normal'][..., :3], one), 2)), ('Mask', np.concatenate((L('metal'), ao, one * 0, 1 - L('rough')), 2))): R.save_png(os.path.join(folder, f'{name}_{tag}.png'), a)
    bpy.data.materials.remove(tm)

def photos(name, tall, tags=(('front', 205), ('back', 25)), wide=2.3):
    """T-pose pictures on a grey wall, same light as the hero"""
    if name.startswith('weapon_'): return weapon_photos(name, tall)
    s = max(tall, .3); R.shoot(os.path.join(RAW, name), [(t, a, s * .52, s * 3.6 * max(1, wide / 2.3), s * .28) for t, a in tags] + ([('high', 215, s * .50, s * 3.0, s * 2.45)] if name in jungle.NAMES else []), (760, 760), 24)

def scale_lights(tall):
    """the lamps of the hero stand for 1.8 m: move them with the size"""
    f = tall / 1.8
    for o in bpy.data.objects:
        if o.type == 'LIGHT': o.location *= f; o.data.energy *= f * f; o.data.size *= f

def pictures_of(name, tall, wide=2.3):
    old = R.C.scene.camera; hook = bpy.app.handlers.render_pre; done = []
    def fit(*_):
        if not done: done.append(1); scale_lights(tall)
    hook.append(fit); photos(name, tall, wide=wide); hook.remove(fit)

def finish(k, name, opt, cap, size, moving):
    """parts -> high + low, baked and joined. Gives (low, tall)"""
    skin = opt.get('skin'); THREAD[0] = mat('thread trim', (.42, .34, .22), (.2, .15, .09), 20, .9); body = None
    if k.body:
        body = join(k.body, 'body'); md = body.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = opt['voxel'] * .62; md.use_smooth_shade = True; ms = body.modifiers.new('s', 'SMOOTH'); ms.factor = .5; ms.iterations = round(opt['smooth'] * 1.7); baked_mesh(body)
        shape_noise(body, opt['amp'], opt['scale'], opt['ridge'], opt['squash'], opt['fine']); body.data.materials.clear(); body.data.materials.append(skin); body.data.polygons.foreach_set('use_smooth', [True] * len(body.data.polygons)); body.data.polygons.foreach_set('material_index', [0] * len(body.data.polygons))
    highs, lows, glows = [], [], []; NEAR[:] = [opt.get('cloth', ('Hips', 'UpperLeg', 'LowerLeg', 'Spine'))] if moving else []
    if body: lo = body.copy(); lo.data = body.data.copy(); C.collection.objects.link(lo); d = lo.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, opt['tris'] * 1.35 / max(1, len(lo.data.polygons) * 2)); baked_mesh(lo); weights(lo, k, opt['soft']) if moving else None; lows.append(lo); highs.append(body)
    if body and moving: hz = k.J['Head'].z - .03; hx = abs(k.J['Hand.L'].x) - .03; important(lo, [2.1 if p.center.z > hz and abs(p.center.x) < .4 else 1.7 if abs(p.center.x) > hx else 1.35 for p in lo.data.polygons])
    if body and moving: life(k, body, skin)
    i = 0
    while i < len(k.parts):       # the list grows: rims and rivets are added on the way
        o = k.parts[i]; i += 1
        if o.get('skin') and skin: o.data.materials.clear(); o.data.materials.append(skin)
        shine = o.data.materials and o.data.materials[0].get('glow', 0) > 0; lo = refine(o, k); b = o['bone']
        if lo is None: highs.append(o); continue
        if moving:
            if lo.get('weighed'): pass
            elif b == 'near': weights(lo, k, 3.0, opt.get('cloth', ('Hips', 'UpperLeg', 'LowerLeg', 'Spine')))
            else: [lo.vertex_groups.new(name=n) for n, _, _ in k.B]; lo.vertex_groups[b].add(list(range(len(lo.data.vertices))), 1, 'REPLACE')
        important(lo, .5 if o.get('raw') else 1.9 if b == 'Head' else .72 if b == 'near' else 1.15) if moving else None; (glows if shine else lows).append(lo)
        if shine: bpy.data.objects.remove(o)
        else: highs.append(o)
    def limit(o, most):
        n = R.triangles(o)
        if n > most: active(o); d = o.modifiers.new('c', 'DECIMATE'); d.ratio = most / n; bpy.ops.object.modifier_apply(modifier='c')
    tall = max(v.co.z for o in lows + glows for v in o.data.vertices); gl = join(glows, 'glow') if glows else None
    if gl: limit(gl, opt.get('glow', 4000))
    folder = os.path.join(RAW, name); os.makedirs(folder, exist_ok=True)
    if not lows: return gl, tall
    low = join(lows, name); limit(low, cap); high = join(highs, 'high'); print(f'RICH {name}: fine {R.triangles(high)} triangles, light {R.triangles(low)}', flush=True)
    if DRAFT: bpy.data.objects.remove(low); low = high
    else:
        [low.data.uv_layers.remove(x) for x in list(low.data.uv_layers)]; active(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.0016); bpy.ops.object.mode_set(mode='OBJECT'); low.data.uv_layers[0].name = 'UVMap'
        share_space(low); bake_rich(high, low, name, size, folder, .008 if moving else max(.008, min(.03, tall * .010))); bpy.data.objects.remove(high); R.baked_look(low, name, folder)
        if gl: gl.data.uv_layers.new(name='UVMap') if not gl.data.uv_layers else None
    return (join([low, gl], name) if gl else low), tall

BOSS = {l.split('|')[0] for l in open(os.path.join(R.GAME, 'Assets', 'Game', 'Resources', 'Data', 'bestiary.txt'), encoding='utf-8') if l.count('|') > 5 and l[0] != '#' and l.split('|')[2] == 'X'} | {'ashen_abbot', 'rime_abbess', 'antlered_elder', 'hollow_signal', 'furnace_saint', 'rootking', 'iron_leviathan'}
def make_rich(name):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); R.Mat.all.clear(); random.seed(7); k = Kit(); k.rnd = random.Random(zlib.crc32(name.encode())); opt = dict(voxel=.011, smooth=5, amp=.006, scale=9, ridge=0.0, squash=(1, 1, 1), fine=.0012, tris=9000, size=1024, soft=5.0, skin=None); opt.update(MAKE[name](k) or {})
    if name in EXTRA: EXTRA[name](k, sys.modules['__main__'])
    boss = name in BOSS; low, tall = finish(k, name, opt, opt.get('light', 38000 if boss else 24000), 4096 if opt.get('size') == 4096 else 2048, True)
    ar = bpy.data.armatures.new('Rig'); ro = bpy.data.objects.new('Rig', ar); C.collection.objects.link(ro); active(ro); bpy.ops.object.mode_set(mode='EDIT')
    for b, e, p in k.B:
        eb = ar.edit_bones.new(b); eb.head = k.J[b]; eb.tail = k.J[e] if (k.J[e] - k.J[b]).length > .01 else k.J[b] + V((0, 0, .05))
        if p: eb.parent = ar.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    if not DRAFT:
        low.parent = ro; low.modifiers.new('Armature', 'ARMATURE').object = ro
        if opt.get('anim'): opt['anim'](ro, k)
        active(low); bpy.ops.object.material_slot_remove_unused(); folder = os.path.join(MODELS, name); os.makedirs(folder, exist_ok=True); active(ro, [low])
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + '.fbx'), use_selection=True, add_leaf_bones=False, bake_anim=bool(opt.get('anim')), bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0.0, mesh_smooth_type='FACE', object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
    n = R.triangles(low); R.gpu(); pictures_of(name, tall); print(f'RICH OK {name}: {n} triangles, {len(low.data.materials)} materials, {tall:.2f} m, {time.time() - t0:.0f} s', flush=True)

def make_thing(name):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); R.Mat.all.clear(); random.seed(7); k = Kit(); k.rnd = random.Random(zlib.crc32(name.encode())); skin = objects.OBJ[name](k); opt = dict(voxel=.011, smooth=5, amp=.006, scale=9, ridge=0.0, squash=(1, 1, 1), fine=.0008, tris=9000); living = isinstance(skin, dict)
    if name in EXTRA: EXTRA[name](k, sys.modules['__main__'])
    if living: opt.update(skin)       # an animal: the body stays one skin
    else:
        for o in k.body: o['bone'] = 'Hips'
        k.parts += k.body; k.body = []
    low, tall = finish(k, name, opt if living else {}, {'village_flower_cart': 22000, 'brass_gear_pile': 18000, 'crypt_bone_pile': 18000}.get(name, CAPS.get(name, 12000)), 2048 if name.startswith('weapon_lg_') else 1024, False); w = max(max(abs(v.co.x), abs(v.co.y)) for v in low.data.vertices) * 2
    if not DRAFT:
        active(low); bpy.ops.object.material_slot_remove_unused(); folder = os.path.join(MODELS, name); os.makedirs(folder, exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + '.fbx'), use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    n = R.triangles(low); R.gpu(); pictures_of(name, max(tall, w * .75)); print(f'RICH OK {name}: {n} triangles, {time.time() - t0:.0f} s', flush=True)

if __name__ == '__main__':
    things = '--objects' in ARGS; every = list(objects.OBJ if things else MAKE)
    if '--list' in ARGS: print('RICH LIST ' + ' '.join(every)); sys.exit()
    for n in [a for a in ARGS if not a.startswith('--')] or every:
        try: (make_thing if things else make_rich)(n)
        except Exception as e: import traceback; print(f'RICH FAILED {n}: {type(e).__name__} {e}', flush=True); traceback.print_exc(limit=-3)
