"""The hero's armour (Blender 5.3, no window): an old king in blue steel with gold edges, a candle flame as his sign.
Every plate is a thin shell around the body with a rolled gold edge and raised scrolls, tied to the bones of the Warden's own skeleton.
  blender -b -P tools/blender/hero.py -- [--draft]      --draft = quick small pictures
Out: pictures and knight.blend in src/game/Temp/hero. Not in the game yet: baking and export to Assets/Game/Models/Hero come after the look is approved.
The plates, crown, hair, beard and cloth are made here (own work). Head, hands and the suit under the plates come from the CC0 Quaternius bodies the game already uses."""
import bpy, sys, os, math, random, time
import numpy as np
from mathutils import Vector as V, Matrix, noise
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); GAME = os.path.join(ROOT, 'src', 'game')
OUT = os.path.join(GAME, 'Assets', 'Game', 'Models', 'Hero'); PICS = os.path.join(GAME, 'Temp', 'hero'); PACK = os.path.join(GAME, 'Assets', 'ThirdParty')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; DRAFT = '--draft' in ARGS
sin, cos, pi, T = math.sin, math.cos, math.pi, math.tau; rad = math.radians; C = bpy.context; RND = random.Random(5)
def lerp(a, b, t): return a + (b - a) * t
def sm(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def table(rows, x):
    """smooth line through rows of (x, a, b, ...)"""
    if x <= rows[0][0]: return rows[0][1:]
    for p, q in zip(rows, rows[1:]):
        if x <= q[0]: t = sm(p[0], q[0], x) * .5 + .5 * (x - p[0]) / (q[0] - p[0]); return tuple(lerp(a, b, t) for a, b in zip(p[1:], q[1:]))
    return rows[-1][1:]

# ------------------------------------------------------------------ mesh store: one pile, a material and bone weights for every point
class Pile:
    def __init__(s): s.v = []; s.f = []; s.m = []; s.w = []; s.wear = []; s.mats = []
    def add(s, vs, fs, m, w, wear=0.0):
        if m not in s.mats: s.mats.append(m)
        o = len(s.v); s.v += [V(p) for p in vs]; s.f += [tuple(i + o for i in f) for f in fs]; s.m += [s.mats.index(m)] * len(fs); s.w += [w(V(p)) if callable(w) else {w: 1.0} for p in vs]; s.wear += list(wear) if hasattr(wear, '__len__') else [wear] * len(vs)
    def mirror(s, start):
        """copies everything since 'start' to the other side; bones _r become _l"""
        vs, fs, ms, ws, we = s.v[start[0]:], s.f[start[1]:], s.m[start[1]:], s.w[start[0]:], s.wear[start[0]:]; o = len(s.v); d = o - start[0]
        s.v += [V((-p.x, p.y, p.z)) for p in vs]; s.f += [tuple(i + d for i in f[::-1]) for f in fs]; s.m += ms; s.wear += we; s.w += [{(k[:-2] + '_l' if k.endswith('_r') else k): x for k, x in w.items()} for w in ws]
    def mark(s): return len(s.v), len(s.f)
    def build(s, name, mats):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in s.v], [], s.f); me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', [True] * len(s.f)); [me.materials.append(mats[m]) for m in s.mats]
        a = me.attributes.new('wear', 'FLOAT', 'POINT'); a.data.foreach_set('value', s.wear); me.update(); o = bpy.data.objects.new(name, me); C.collection.objects.link(o); gs = {}
        for i, w in enumerate(s.w):
            t = sum(w.values())
            for k, x in w.items():
                if x / t > .01: gs.setdefault(k, o.vertex_groups.get(k) or o.vertex_groups.new(name=k)).add([i], x / t, 'REPLACE')
        return o
P = Pile()

def tube(pts, r, m, w, n=5, flat=1.0, wear=.6, close=False):
    pts = [V(p) for p in pts]; k = len(pts); vs = []; last = None; we = []
    for i, p in enumerate(pts):
        a, b = (pts[i - 1], pts[(i + 1) % k]) if close else (pts[max(i - 1, 0)], pts[min(i + 1, k - 1)]); d = (b - a).normalized(); x = last - d * last.dot(d) if last else d.orthogonal(); x.normalize(); last = x; y = d.cross(x); q = r[i] if hasattr(r, '__len__') else r
        vs += [p + (x * cos(j * T / n) + y * sin(j * T / n) * flat) * q for j in range(n)]; we += [wear] * n
    fs = [(i * n + j, i * n + (j + 1) % n, ((i + 1) % k) * n + (j + 1) % n, ((i + 1) % k) * n + j) for i in range(k if close else k - 1) for j in range(n)]
    if not close: fs += [tuple(range(n))[::-1], tuple(range((k - 1) * n, k * n))]
    P.add(vs, fs, m, w, we)

class Plate:
    """f(u, v) gives a point of the plate and the point inside the body it looks away from"""
    def __init__(s, f, nu, nv, w, m='Steel', trim='uUvV', r=.0042, lift=.0, bump=None, tm='Gold', lip=.007):
        s.f = f; s.bump = bump; s.lift = lift; s.w = w; vs = []; we = []; G = {}
        for i in range(nu + 1):
            for j in range(nv + 1): G[i, j] = len(vs); vs.append(s.at(i / nu, j / nv)); we.append(.7 if min(i, nu - i, j, nv - j) == 0 else .12 + (min(1, abs(bump(i / nu, j / nv)) * 30) * .2 if bump else 0))
        c = s.f(.5, .5); nrm = s.nor(.5, .5); fs = []
        for i in range(nu):
            for j in range(nv): fs.append((G[i, j], G[i + 1, j], G[i + 1, j + 1], G[i, j + 1]))
        q = fs[(nu // 2) * nv + nv // 2]; n = (vs[q[1]] - vs[q[0]]).cross(vs[q[2]] - vs[q[0]]); fs = fs if n.dot(nrm) > 0 else [x[::-1] for x in fs]
        for key, line in dict(u=[(0, j / nv) for j in range(nv + 1)], U=[(1, j / nv) for j in range(nv + 1)], v=[(i / nu, 0) for i in range(nu + 1)], V=[(i / nu, 1) for i in range(nu + 1)]).items():
            if key in trim: tube([s.at(*p) + s.nor(*p) * r * .3 for p in line], r, tm, w, flat=1)
            elif lip:   # the plain edge folds inwards, so the sheet looks thick
                b = len(vs); ids = [G[round(p[0] * nu), round(p[1] * nv)] for p in line]; vs += [vs[i] - s.nor(*p) * lip for i, p in zip(ids, line)]; we += [.9] * len(ids)
                for i in range(len(ids) - 1): fs.append((ids[i], ids[i + 1], b + i + 1, b + i))
        P.add(vs, fs, m, w, we)
    def nor(s, u, v):
        e = .004; a = s.f(min(1, u + e), v)[0] - s.f(max(0, u - e), v)[0]; b = s.f(u, min(1, v + e))[0] - s.f(u, max(0, v - e))[0]; n = a.cross(b); p, c = s.f(u, v); n = n if n.length > 1e-9 else p - c; n.normalize(); return n if n.dot(p - c) > 0 else -n
    def at(s, u, v, up=0): p, _ = s.f(u, v); return p + s.nor(u, v) * (s.lift + up + (s.bump(u, v) if s.bump else 0))
    def line(s, pts, r=.0032, m='Gold', up=.0014, taper=True):
        k = len(pts); r *= 1.25; tube([s.at(max(0, min(1, u)), max(0, min(1, v)), up) for u, v in pts], [r * (.35 + .65 * sin(pi * min(1, .12 + i / (k - 1) * .88)) if taper else 1) for i in range(k)], m, s.w, 4)
    def curl(s, u, v, su, sv, a0=0, turn=1.35, r=.0034, n=16):
        """a scroll: a leaf line that rolls up"""
        s.line([(u + su * cos(rad(a0) + t * turn * T) * (1 - t) ** .75, v + sv * sin(rad(a0) + t * turn * T) * (1 - t) ** .75) for t in (i / n for i in range(n + 1))], r)
    def rivets(s, pts, r=.0045):
        for u, v in pts: ball(s.at(u, v), (r, r, r), 'Gold', s.w, 6, 4)

def ball(c, r, m, w, n=12, k=8, rot=None, wear=.5):
    vs = []; c = V(c)
    for i in range(k + 1):
        for j in range(n): a = pi * i / k; b = T * j / n; q = V((r[0] * sin(a) * cos(b), r[1] * sin(a) * sin(b), r[2] * cos(a))); vs.append(c + (rot @ q if rot else q))
    P.add(vs, [(i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n) for i in range(k) for j in range(n)], m, w, wear)

def flame(c, right, up, out, h, w, m='Gold', lean=0.0, fat=.35, ridge=True):
    """a pointed drop of fire, thick in the middle, bent to one side"""
    c, right, up, out = V(c), V(right).normalized(), V(up).normalized(), V(out).normalized(); vs = []; n = 14; k = 8; we = []
    for i in range(n + 1):
        t = i / n; b = (sin(pi * t ** .62)) ** .9 * (1 - .25 * t) * w / 2; x = lean * h * (sin(t * 4.4) * .16 * t + .1 * t * t)
        for j in range(k + 1): s = j / k * 2 - 1; vs.append(c + up * (t * h) + right * (x + s * b) + out * (fat * b * (1 - abs(s) ** (1.25 if ridge else 2)))); we.append(.9 if abs(s) < .1 else .15)
    fs = [(i * (k + 1) + j, i * (k + 1) + j + 1, (i + 1) * (k + 1) + j + 1, (i + 1) * (k + 1) + j) for i in range(n) for j in range(k)]
    if right.cross(up).dot(out) < 0: fs = [f[::-1] for f in fs]
    P.add(vs, fs, m, w_, we)
w_ = 'spine_03'
def sign(c, right, up, out, size, w):
    """the sign of the hero: a candle flame with side tongues before a round disc of rays"""
    global w_
    w_ = w; c, right, up, out = V(c), V(right).normalized(), V(up).normalized(), V(out).normalized(); rot = Matrix((right, up, out)).transposed(); s = size
    ball(c, (s * .5, s * .5, s * .13), 'Dark', w, 24, 8, rot); tube([c + (right * cos(a) + up * sin(a)) * s * .5 + out * s * .02 for a in (i * T / 28 for i in range(28))], s * .045, 'Gold', w, 6, close=True)
    for i in range(16): a = i * T / 16; d = right * cos(a) + up * sin(a); flame(c + d * s * .47, up.cross(d) if False else out.cross(d), d, out, s * (.2 if i % 2 else .13), s * .1, fat=.5)
    b = c - up * s * .36 + out * s * .07
    flame(b, right, up, out, s * .86, s * .4, lean=.5, fat=.75); flame(b - right * s * .1 + up * s * .02, right * .9 - up * .35, up - right * .45, out, s * .5, s * .22, lean=-.5, fat=.6); flame(b + right * s * .1 + up * s * .02, right * .9 + up * .35, up + right * .45, out, s * .5, s * .22, lean=.5, fat=.6)
    flame(b + out * s * .12 + up * s * .05, right, up, out, s * .42, s * .17, 'Ember', lean=.4, fat=.6)

# ------------------------------------------------------------------ the body the plates sit on
TORSO = [(.90, .195, .140, .150, -.03), (.98, .188, .135, .145, -.03), (1.06, .172, .126, .130, -.026), (1.13, .160, .122, .120, -.02), (1.22, .170, .142, .128, -.018), (1.32, .200, .166, .148, -.022), (1.42, .218, .166, .160, -.034), (1.50, .200, .135, .145, -.044), (1.56, .150, .105, .112, -.045), (1.62, .110, .1, .1, -.035)]
def ring(z, a, off=0.0, pw=2.35):
    """a = way around the body: 0 front, 90 right side, 180 back"""
    w, f, b, cy = table(TORSO, z); s, c = sin(a), cos(a); k = (abs(s) ** pw + abs(c) ** pw) ** (-1 / pw); return V(((w + off) * s * k, cy + ((f if c > 0 else b) + off) * c * k, z)), V((0, cy, z))
def torso_w(p):
    r = [('pelvis', .98), ('spine_01', 1.10), ('spine_02', 1.22), ('spine_03', 1.36)]
    for (a, x), (b, y) in zip(r, r[1:]):
        if p.z < y: t = sm(x, y, p.z); return {a: 1 - t, b: t + 1e-4}
    return {'spine_03': 1.0}
ARM = [(.192, -.065), (.443, -.073), (.683, -.065), (.80, -.065)]; AZ = 1.455
def arm(x, a, r, ry=None): y = table(ARM, x)[0]; return V((x, y + sin(a) * (ry or r), AZ + cos(a) * r)), V((x, y, AZ))      # a: 0 = outside when the arm hangs, 90 = front
LEG = [(.0, -.09), (.087, -.087), (.542, -.036), (.97, -.036)]
def leg(z, a, r, ry=None): y = table(LEG, z)[0]; return V((.091 + sin(a) * r, y + cos(a) * (ry or r), z)), V((.091, y, z))   # a: 0 = front, 90 = outside

# ------------------------------------------------------------------ the plates
def cuirass():
    def front(u, v): z = lerp(1.165, 1.525, v); s = u * 2 - 1; half = lerp(98, 40, sm(.52, 1, v)); return ring(z - .05 * (1 - v) ** 2 * (1 - abs(s)) + .012 * v * v * abs(s), rad(s * half), .018)
    def fb(u, v): s = u * 2 - 1; return .016 * math.exp(-(s / .07) ** 2) * sin(pi * min(1, v * 1.1)) + .014 * math.exp(-((abs(s) - .36) / .22) ** 2 - ((v - .68) / .2) ** 2) - .005 * math.exp(-((abs(s) - .74) / .05) ** 2) * sm(0, .3, v)
    p = Plate(front, 44, 26, torso_w, bump=fb, r=.0055)
    for s in (-1, 1):
        U = lambda x: .5 + s * x
        p.line([(U(.40 - .10 * sin(t * pi)), .06 + t * .86) for t in (i / 24 for i in range(25))], .003); p.line([(U(.06 + .30 * t), .10 + .17 * t ** 1.6) for t in (i / 14 for i in range(15))], .003)
        p.curl(U(.30), .42, s * .06, .10, 200); p.curl(U(.24), .27, s * .05, .08, 20); p.curl(U(.33), .60, s * .04, .07, 90); p.curl(U(.10), .22, s * .035, .06, 0); p.line([(U(.05 + .16 * t), .93 - .10 * sin(t * pi / 2)) for t in (i / 10 for i in range(11))], .003); p.curl(U(.15), .80, s * .05, .055, 90)
        p.rivets([(U(.47), .1 + .08 * i) for i in range(5)])
    c = V((0, ring(1.36, 0, .018)[0].y + .02, 1.365)); sign(c, (1, 0, 0), (0, .06, 1), (0, 1, -.06), .152, 'spine_03')
    def back(u, v): z = lerp(1.15, 1.53, v); s = u * 2 - 1; half = lerp(88, 44, sm(.5, 1, v)); return ring(z, pi + rad(s * half), .016)
    p = Plate(back, 32, 18, torso_w, bump=lambda u, v: -.008 * math.exp(-((u - .5) / .05) ** 2) + .012 * math.exp(-((abs(u - .5) - .22) / .1) ** 2 - ((v - .7) / .2) ** 2), r=.005)
    for s in (-1, 1): p.curl(.5 + s * .22, .6, s * .09, .14, 0); p.curl(.5 + s * .3, .32, s * .06, .1, 180)
    # belly: two lames that point up in the middle, under the breast
    for i in range(2):
        z0 = 1.075 + i * .045
        Plate(lambda u, v, z0=z0, i=i: ring(z0 + .062 * v + .018 * (1 - abs(u * 2 - 1)) * v, rad((u * 2 - 1) * 172), .012 + .003 * i + .004 * (1 - v)), 44, 4, torso_w, trim='V', r=.0036)
    # belt
    Plate(lambda u, v: ring(1.055 + .036 * v, u * T * .9999, .022), 48, 3, 'pelvis', 'Leather', 'vV', .004)
    b = V((0, ring(1.073, 0, .03)[0].y, 1.073)); ball(b, (.045, .012, .034), 'Gold', 'pelvis', 20, 10); ball(b + V((0, .011, 0)), (.02, .008, .016), 'Ember', 'pelvis', 14, 8); tube([b + V((cos(a) * .046, .003, sin(a) * .035)) for a in (i * T / 24 for i in range(24))], .0045, 'Gold', 'pelvis', close=True)
    for i in range(14):
        a = i * T / 14
        if i: ball(ring(1.073, a, .024)[0], (.009, .009, .009), 'Gold', 'pelvis', 8, 6)
    # skirt of lames
    for i in range(3): Plate(lambda u, v, i=i: ring(1.062 - .048 * i - .058 * (1 - v), rad((u * 2 - 1) * 176), .020 + .012 * i + .012 * (1 - v)), 48, 4, lambda p: {'pelvis': 1.0}, trim='v', r=.0038)

def gorget():
    def w(p): t = sm(1.53, 1.62, p.z); return {'spine_03': 1 - t * .6, 'neck_01': t * .6}
    def coll(z0, z1, r0, r1, off): return lambda u, v: (lambda a, z, r: (V((sin(a) * r, -.032 + cos(a) * r * (1.0 if cos(a) > 0 else .95) + off * cos(a), z + .012 * abs(cos(a)) * (1 if cos(a) < 0 else -.6))), V((0, -.032, z))))(u * T, lerp(z0, z1, v), lerp(r0, r1, v ** .7))
    Plate(coll(1.495, 1.545, .168, .118, .006), 40, 5, w, trim='vV', r=.0045); Plate(coll(1.525, 1.575, .132, .100, .004), 36, 5, w, trim='V', r=.0042); p = Plate(coll(1.56, 1.625, .100, .112, .004), 36, 5, w, trim='V', r=.005)
    for i in range(12): p.curl(i / 12 + .04, .5, .022, .28, 0 if i % 2 else 180, 1.1, .002, 12)

def shoulder():
    c = V((.222, -.062, 1.452)); K = 'clavicle_r'
    # big shell: a way round the shoulder (front to back over the outside), b from the neck side down to the arm
    def shell(r, a0, a1, b0, b1, sx=1.0, tip=0.0, drop=0.0):
        def f(u, v):
            a = rad(lerp(a0, a1, u)); b = rad(lerp(b0, b1, v) + tip * (1 - abs(u * 2 - 1)) * v); d = V((sin(b) * sx, cos(b) * sin(a) * -1, cos(b) * cos(a))); return c + V((0, 0, -drop)) + V((d.x * r, d.y * r * 1.06, d.z * r)), c + V((0, 0, -drop))
        return f
    p = Plate(shell(.142, 126, -126, -52, 74, tip=24), 34, 16, K, bump=lambda u, v: .012 * math.exp(-((u - .5) / .05) ** 2) * v + .006 * sin(v * pi), r=.0062)
    for s in (-1, 1): p.curl(.5 + s * .27, .66, s * .10, .16, 180, 1.5, .0042, 24); p.curl(.5 + s * .2, .42, s * .07, .14, 0, 1.2, .003); p.line([(.5 + s * (.06 + .3 * t), .86 - .10 * t - .1 * sin(t * pi)) for t in (i / 14 for i in range(15))], .0034); p.rivets([(.5 + s * .44, .2 + .15 * i) for i in range(5)])
    q = p.at(.5, .70); n = p.nor(.5, .70); sign(q + n * .004, n.cross(V((0, 0, 1))) * -1, V((0, 0, 1)) - n * n.z, n, .098, K)
    p2 = Plate(shell(.153, 108, -108, -66, -2, tip=12), 30, 7, K, r=.0056, bump=lambda u, v: .008 * math.exp(-((u - .5) / .06) ** 2))
    for s in (-1, 1): p2.curl(.5 + s * .22, .5, s * .08, .3, 0, 1.3, .003)
    # standing guard beside the neck
    def fin(u, v): a = rad(lerp(74, -74, u)); h = (.036 + .058 * cos(a * .95) ** 1.2) * v; return V((.156 + .034 * v + .02 * (1 - cos(a)) , c.y - sin(a) * .142, 1.548 + .040 * cos(a) - .03 + h)), V((.30, c.y, 1.5))
    q = Plate(fin, 26, 6, K, r=.0052, lip=0); q.line([(.12 + .76 * t, .5 + .2 * sin(t * pi)) for t in (i / 20 for i in range(21))], .003)
    # lames down the upper arm move with the arm
    for i in range(3):
        x0 = .272 + .036 * i; r0 = .112 - .013 * i
        l = Plate(lambda u, v, x0=x0, r0=r0: arm(x0 + .052 * v + .014 * (1 - abs(u * 2 - 1)) * v, rad((u * 2 - 1) * 128), r0 - .006 * v + .004), 26, 4, 'upperarm_r', trim='V', r=.0042)
    l.curl(.36, .5, .05, .3, 0, 1.2, .0026); l.curl(.64, .5, -.05, .3, 0, 1.2, .0026)

def arms():
    U, L, H = 'upperarm_r', 'lowerarm_r', 'hand_r'
    Plate(lambda u, v: arm(lerp(.30, .432, v), u * T * .9999, lerp(.066, .059, v)), 24, 5, U, trim='V', r=.0036)
    # elbow: a cup at the back with a fan to the outside
    def cop(u, v): a = rad(lerp(-215, 95, u)); t = v * 2 - 1; r = .060 + .020 * cos(t * pi / 2) * (0.6 + .4 * cos(a + rad(65))); return arm(.443 + t * .058, a, r)
    p = Plate(cop, 26, 10, L, r=.0044, bump=lambda u, v: .006 * math.exp(-((v - .5) / .09) ** 2)); p.curl(.5, .5, .1, .3, 0, 1.4, .003)
    def fan(u, v): a = u * T * .9999; r = v * (.052 + .009 * cos(a * 5)); return V((.443 + cos(a) * r, -.069 + sin(a) * r * .9, AZ + .073 + .016 * (1 - v * v))), V((.443, -.069, AZ))
    f = Plate(fan, 40, 5, L, trim='V', r=.004, lip=0); ball((.443, -.069, AZ + .09), (.013, .013, .008), 'Gold', L, 12, 6)
    # forearm: flares to the elbow, ridge on the outside
    v = Plate(lambda u, v: arm(lerp(.478, .660, v), u * T * .9999, lerp(.063, .043, sm(0, 1, v)) + .004 * sin(v * pi)), 28, 10, L, trim='vV', r=.0042, bump=lambda u, v: .006 * math.exp(-(min(u, 1 - u) / .05) ** 2))
    for s in (.14, .86): v.curl(s, .35, .08 if s < .5 else -.08, .16, 0, 1.4, .0028); v.curl(s, .7, .07 if s < .5 else -.07, .12, 180, 1.2, .0026)
    # glove: flared cuff, back of the hand, knuckles
    g = Plate(lambda u, v: arm(lerp(.625, .700, v), u * T * .9999, lerp(.060, .037, v ** .7), lerp(.064, .042, v ** .7)), 26, 5, lambda p: {L: .5, H: .5}, trim='v', r=.0046); ball((.655, -.065, AZ + .056), (.015, .015, .008), 'Ember', L, 12, 6)
    for i in range(3): Plate(lambda u, v, i=i: (V((.692 + .027 * i + .032 * v, -.068 + (u * 2 - 1) * (.047 - .002 * i), AZ + .024 - .016 * abs(u * 2 - 1) ** 2.2 + .004 * v)), V((.72, -.066, AZ - .05))), 12, 3, H, trim='V', r=.003)

def fingers(bones):
    """three small plates over every finger bone, along the bone itself"""
    for n, (h, t) in bones.items():
        if not n.endswith('_r') or not any(k in n for k in ('index', 'middle', 'ring', 'pinky', 'thumb')) or 'leaf' in n: continue
        d = t - h; L = d.length
        if L < .008: continue
        d.normalize(); up = V((0, 0, 1)); up = (up - d * up.dot(d)).normalized(); sd = d.cross(up); r = .0125 if 'thumb' in n else .0112
        Plate(lambda u, v: (h + d * L * (.04 + .92 * v) + (up * cos(rad((u * 2 - 1) * 105)) + sd * sin(rad((u * 2 - 1) * 105))) * r * (1.12 - .2 * v), h + d * L * v - up * .004), 8, 3, n, trim='V', r=.0018, lip=.003)

def legs():
    TH, CA, FO, BA = 'thigh_r', 'calf_r', 'foot_r', 'ball_r'
    hip = lambda p: (lambda t: {'pelvis': 1 - t, TH: t})(.25 + .6 * sm(1.0, .85, p.z))
    # hanging plates before the thigh and at the side
    for i in range(3):
        t = Plate(lambda u, v, i=i: leg(.965 - .058 * i - .075 * (1 - v) - .022 * (1 - abs(u * 2 - 1)) * (1 - v), rad(lerp(-46, 74, u)), .112 + .006 * i + .010 * (1 - v), .118 + .006 * i + .010 * (1 - v)), 20, 5, hip, trim='uUv', r=.0044)
    t.curl(.3, .5, .1, .22, 0, 1.4, .003); t.curl(.7, .5, -.1, .22, 0, 1.4, .003)
    s = Plate(lambda u, v: leg(lerp(.80, .965, v) - .03 * (1 - abs(u * 2 - 1)) * (1 - v), rad(lerp(72, 150, u)), .124 + .016 * (1 - v)), 14, 9, hip, trim='uUv', r=.0046); s.curl(.5, .45, .22, .2, 90, 1.4, .0032); s.curl(.5, .75, -.16, .13, 0, 1.2, .003)
    # thigh
    c = Plate(lambda u, v: leg(lerp(.585, .90, v), rad((u * 2 - 1) * 150), lerp(.078, .100, v), lerp(.084, .110, v)), 28, 12, TH, trim='uUv', r=.0042, bump=lambda u, v: .010 * math.exp(-((u - .5) / .05) ** 2))
    for q in (-1, 1): c.curl(.5 + q * .16, .35, q * .07, .1, 180, 1.4, .003); c.line([(.5 + q * (.05 + .22 * t), .16 + .1 * sin(t * pi)) for t in (i / 10 for i in range(11))], .003)
    # knee: cup, two lames, fan outside, the sign in front
    def cup(u, v): a = rad((u * 2 - 1) * 105); t = v * 2 - 1; return leg(.538 + t * .066 + .010 * cos(a), a, .064 + .012 * cos(t * pi / 2), .066 + .030 * cos(t * pi / 2) * cos(a * .8))
    k = Plate(cup, 26, 10, CA, r=.0050); y = cup(.5, .5)[0].y; sign((.091, y + .012, .548), (1, 0, 0), (0, 0, 1), (0, 1, 0), .088, CA)
    Plate(lambda u, v: leg(.59 + .035 * v, rad((u * 2 - 1) * 112), .074, .083 - .004 * v), 20, 3, TH, trim='V', r=.0036); Plate(lambda u, v: leg(.448 + .035 * v, rad((u * 2 - 1) * 112), .068 + .004 * v, .070 + .010 * v), 20, 3, CA, trim='v', r=.0036)
    def fan(u, v): a = u * T * .9999; r = v * (.055 + .010 * cos(a * 5)); return V((.091 + .078 + .014 * (1 - v * v), -.036 + cos(a) * r, .54 + sin(a) * r)), V((.091, -.036, .54))
    Plate(fan, 40, 5, CA, trim='V', r=.004, lip=0); ball((.187, -.036, .54), (.008, .013, .013), 'Gold', CA, 12, 6)
    # shin
    g = Plate(lambda u, v: leg(lerp(.105, .475, v), u * T * .9999, table([(0, .050), (.2, .046), (.7, .064), (1, .062)], v)[0], table([(0, .056), (.2, .052), (.62, .074), (1, .066)], v)[0]), 32, 16, CA, trim='vV', r=.0046, bump=lambda u, v: .012 * math.exp(-(min(u, 1 - u) / .045) ** 2) * sin(pi * (.1 + .8 * v)))
    for q in (0, 1):
        S = lambda x: x if q == 0 else 1 - x; d = 1 if q == 0 else -1
        g.line([(S(.06 + .16 * sin(t * pi)), .15 + .75 * t) for t in (i / 24 for i in range(25))], .003); g.curl(S(.12), .72, d * .06, .08, 0, 1.4, .003); g.curl(S(.12), .45, d * .05, .07, 180, 1.4, .003); g.curl(S(.10), .24, d * .04, .05, 0, 1.2, .0028)
    # shoe: lames from the ankle to the gold toe
    FOOT = [(-.165, .036, .060), (-.13, .050, .098), (-.08, .054, .122), (-.02, .054, .112), (.04, .056, .088), (.10, .060, .066), (.16, .058, .050), (.205, .040, .036), (.222, .016, .024)]
    def shoe(y, a, o=0): w, h = table(FOOT, y); return V((.093 + sin(a) * (w + o), y, .004 + max(0, cos(a)) ** .85 * (h + o))), V((.093, y, 0))
    Plate(lambda u, v: shoe(lerp(-.165, .03, v), rad((u * 2 - 1) * 90)), 20, 10, FO, trim='V', r=.0038)
    for i in range(4): Plate(lambda u, v, i=i: shoe(.018 + .034 * i + .046 * v + .008 * (1 - abs(u * 2 - 1)) * v, rad((u * 2 - 1) * 90), .006 - .001 * i + .003 * v), 18, 3, FO if i < 2 else BA, trim='V', r=.003)
    Plate(lambda u, v: shoe(lerp(.150, .222, v), rad((u * 2 - 1) * 90), .004), 18, 7, BA, 'Gold', 'uU', .003, bump=lambda u, v: .003 * sin(u * pi * 7) ** 2 * (1 - v))
    P.add([V((.093 + x * table(FOOT, y)[0], y, .004)) for y in (-.165, -.1, 0, .1, .2, .222) for x in (-1, 1)], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(5)], 'Leather', FO)

# ------------------------------------------------------------------ head: crown, hair, beard
HC = V((0, -.005, 1.735))
def crown():
    H = 'Head'; R = lambda a, z=0, o=0: HC + V((sin(a) * (.088 + o), cos(a) * (.108 + o) - .012, .062 + z - .012 * cos(a)))
    Plate(lambda u, v: (R(u * T * .9999, .026 * v, .004 + .003 * v), HC), 48, 3, H, 'Gold', 'vV', .0032)
    global w_
    w_ = H; tall = [(0, .085, .034)] + [(s * a, h, w) for s in (-1, 1) for a, h, w in ((22, .058, .026), (42, .115, .034), (64, .062, .026), (90, .085, .03), (118, .05, .026), (146, .062, .028))] + [(180, .05, .028)]
    for a, h, w in tall:
        a = rad(a); o = V((sin(a), cos(a), .0)); r = o.cross(V((0, 0, 1))); s = 1 if sin(a) >= 0 else -1
        for d in (1, -1): flame(R(a, .018, .006), r * d, V((0, 0, 1)) + o * .22, o * d, h, w, lean=-.9 * s * d, fat=.4)
    for i in range(9):
        a = rad(-72 + 18 * i); ball(R(a, .013, .009), (.0052, .0052, .0052) if i != 4 else (.011, .007, .012), 'Ember' if i % 2 == 0 else 'Gold', H, 10, 6)

def lock(pts, r, w, flat=.42, m='Hair'):
    """a tuft: wide in the middle, pointed, with fine grooves"""
    pts = [V(p) for p in pts]; out = []; k = 12
    for i in range(k + 1):
        t = i / k * (len(pts) - 1); j = min(int(t), len(pts) - 2); q = t - j; a, b, c, d = pts[max(j - 1, 0)], pts[j], pts[j + 1], pts[min(j + 2, len(pts) - 1)]; out.append(.5 * ((2 * b) + (c - a) * q + (2 * a - 5 * b + 4 * c - d) * q * q + (3 * b - a - 3 * c + d) * q ** 3))
    n = 9; vs = []; we = []; last = None
    for i, p in enumerate(out):
        d = (out[min(i + 1, k)] - out[max(i - 1, 0)]).normalized(); o = (p - (HC + V((0, -.02, -.02)))); o = (o - d * o.dot(d)).normalized(); s = d.cross(o); t = i / k; q = r * (.35 + .65 * sin(pi * min(1, .2 + t * .8)) ** .8) * (1 - t ** 5 * .9)
        for j in range(n): a = j * T / n; g = 1 + .22 * (-1) ** j * (j > 0); vs.append(p + (s * cos(a) + o * sin(a) * flat) * q * g); we.append(.8 if j % 2 else .1)
    P.add(vs, [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(k) for j in range(n)] + [tuple(range(k * n, k * n + n))], m, w, we)

def hair():
    H = 'Head'; r = RND; S = lambda a, e, o=0.0: HC + V((0, -.012, 0)) + V((sin(a) * cos(e) * (.080 + o), cos(a) * cos(e) * (.102 + o), sin(e) * (.098 + o)))
    # combed back over the skull, falling on the neck
    for row, (e0, n) in enumerate(((58, 11), (38, 15), (20, 17))):
        for i in range(n):
            a = rad(lerp(-150, 150, i / (n - 1))) if row else rad(lerp(-170, 170, i / (n - 1))); f = abs(math.degrees(a)) < 62
            if f and row: continue
            b = pi if a >= 0 else -pi; q = lambda t: lerp(a, b, t * .55); lock([S(a, rad(e0), .002), S(q(.35), rad(e0 * .5), .010), S(q(.6), rad(-14 - 8 * row), .012 + r.uniform(0, .006)), S(q(.8), rad(-44), .018) + V((0, 0, -.012 - .012 * r.random())), S(q(.9), rad(-58), .022) + V((r.uniform(-.01, .01), -.004, -.045 - .025 * r.random()))], .021, lambda p: {H: 1.0} if p.z > 1.64 else {H: .55, 'neck_01': .45})
    for i in range(9): a = rad(lerp(-60, 60, i / 8)); lock([S(a, rad(34), .001), S(a * .9, rad(55), .008), S(a * .7, rad(82), .010), S(a * .6 + (pi if abs(a) < .01 else 0), rad(97), .008), S(pi - a * .6, rad(60), .009)], .023, H)
    # beard: from the cheeks down, long on the chin; brows; moustache
    J = lambda a, z, o=0.0: V((sin(a) * (.066 + o), -.005 + cos(a) * (.092 + o), z)); BW = lambda p: {H: 1.0} if p.z > 1.60 else {H: .8, 'spine_03': .2}
    for row, (z, n, L, o) in enumerate(((1.652, 15, .165, -.004), (1.668, 15, .125, .003), (1.684, 11, .070, .004))):
        for i in range(n):
            s = i / (n - 1) * 2 - 1; a = rad(s * (82 if row < 2 else 88)); m = 1 - abs(s) ** 1.6
            if row == 2 and abs(s) < .55: continue
            l = L * (.45 + .75 * m) * r.uniform(.85, 1.15); z0 = z + .035 * abs(s) ** 2; p = J(a, z0, o); e = V((p.x * .62 + r.uniform(-.012, .012), p.y + .030 * m + .004 * row, z0 - l)); lock([p, p.lerp(e, .3) + V((0, .010, 0)), p.lerp(e, .65) + V((r.uniform(-.005, .005), .012, 0)), e], .0180, BW)
    for s in (-1, 1):
        for i in range(4): lock([V((s * (.003 + .007 * i), .101 - .003 * i, 1.668 - .001 * i)), V((s * (.018 + .008 * i), .102 - .004 * i, 1.662 - .004 * i)), V((s * (.034 + .006 * i), .092 - .004 * i, 1.644 - .006 * i)), V((s * (.043 + .004 * i), .088 - .004 * i, 1.612 - .008 * i))], .0085, H)

# ------------------------------------------------------------------ cloth: its own mesh, so the game can let it swing
def cloth():
    def cape(u, v):
        s = u * 2 - 1; z = lerp(1.505, .10, v) + .012 * sin(u * 23) * v; w = lerp(.225, .38, v ** .8); f = sin(s * 14 + 1.2 * v + .8 * sin(s * 5)) * (.010 + .040 * sm(.03, .8, v)) + sin(s * 31 + 2 * v) * .010 * sm(.05, .7, v); y = -.222 - .045 * sm(0, .25, v) - .10 * v + .085 * abs(s) ** 2.2 * (1 - .4 * v) + f
        return V((s * w, y, z)), V((s * w * .5, .4, z))
    def cw(p): t = sm(1.40, .9, p.z); k = sm(.95, .4, p.z) * .35; sd = sm(-.12, .12, p.x); return {'spine_03': 1 - t + 1e-4, 'pelvis': t * (1 - k), 'thigh_r': t * k * sd, 'thigh_l': t * k * (1 - sd)}
    Plate(cape, 44, 44, cw, 'Cloth', '', lip=.004)
    p = Plate(lambda u, v: (cape(u, .955 + .045 * v)[0] + V((0, -.004, 0)), V((0, .4, .1))), 44, 1, cw, 'ClothGold', '', lip=0)
    def flap(x, w, z1, y0):
        def f(u, v): s = u * 2 - 1; z = lerp(1.045, z1, v); return V((x + s * w * (1 + .15 * v) , y0 + .062 * sm(0, .25, v) - .035 * v * v + sin(s * 5 + x * 40) * .008 * v, z)), V((x, 0, z))
        fw = lambda p: (lambda t, sd: {'pelvis': 1 - t, 'thigh_r': t * sd + 1e-4, 'thigh_l': t * (1 - sd) + 1e-4})(sm(.98, .7, p.z) * .55, sm(-.08, .08, p.x)); q = Plate(f, 12, 20, fw, 'Cloth', '', lip=.004); Plate(lambda u, v: (f(u, .945 + .055 * v)[0] + V((0, .004, 0)), V((x, 0, .7))), 12, 1, fw, 'ClothGold', '', lip=0)
        for i in range(7): b = f(i / 6, 1)[0]; tube([b, b + V((0, .002, -.022)), b + V((0, .001, -.05))], [.0035, .0062, .0045], 'ClothGold', fw, 6)
    flap(-.052, .034, .60, .142); flap(.050, .032, .66, .146)

# ------------------------------------------------------------------ materials: everything is worked out here and baked into three pictures
def material(name, a, b, metal, rough, wearcol, dirt=(.03, .022, .015), scratch=.5, bump=.12, scale=9.0, weave=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; bs = next(x for x in n if x.type == 'BSDF_PRINCIPLED')
    def N(t, **k):
        x = n.new('ShaderNode' + t)
        for q, w in k.items(): setattr(x, q, w)
        return x
    def ramp(s, lo, hi): x = N('MapRange'); x.interpolation_type = 'SMOOTHSTEP'; x.inputs[1].default_value = lo; x.inputs[2].default_value = hi; l.new(s, x.inputs[0]); return x.outputs[0]
    def mul(p, q, op='MULTIPLY'):
        x = N('Math', operation=op); x.use_clamp = True
        for i, s in enumerate((p, q)): l.new(s, x.inputs[i]) if not isinstance(s, (int, float)) else setattr(x.inputs[i], 'default_value', s)
        return x.outputs[0]
    def mix(p, q, f):
        x = N('Mix', data_type='RGBA')
        for i, s in ((6, p), (7, q)): l.new(s, x.inputs[i]) if not isinstance(s, tuple) else setattr(x.inputs[i], 'default_value', (*s, 1))
        l.new(f, x.inputs[0]) if not isinstance(f, (int, float)) else setattr(x.inputs[0], 'default_value', f); return x.outputs[2]
    tc = N('TexCoord').outputs['Object']
    def noise_(s, d=5, st=(1, 1, 1)): mp = N('Mapping'); mp.inputs['Scale'].default_value = st; l.new(tc, mp.inputs[0]); x = N('TexNoise'); x.inputs['Scale'].default_value = s; x.inputs['Detail'].default_value = d; l.new(mp.outputs[0], x.inputs['Vector']); return x.outputs[0]
    big, fine = noise_(scale), noise_(scale * 9, 8); at = N('Attribute', attribute_name='wear').outputs['Fac']; ao = N('AmbientOcclusion'); ao.inputs['Distance'].default_value = .05; ao.samples = 8; occ = ao.outputs['AO']
    col = mix(b, a, ramp(big, .35, .65)); sc = ramp(noise_(55, 4, (1, .12, .9)), .62, .70); sc2 = ramp(noise_(48, 4, (.14, 1, 1)), .63, .71); scr = mul(mul(sc, sc2, 'ADD'), scratch); worn = mul(ramp(mul(at, ramp(fine, .25, .7)), .16, .75), 1.0); tone = ramp(fine, .3, .7)
    col = mix(col, tuple(c * .72 for c in b), mul(tone, .35)); col = mix(col, wearcol, mul(mul(worn, scr, 'ADD'), .85)); grime = mul(ramp(occ, .80, .30), ramp(noise_(14, 6), .25, .6)); col = mix(col, dirt, mul(grime, .85))
    if weave: w = N('TexWave', wave_type='BANDS'); w.inputs['Scale'].default_value = weave; l.new(tc, w.inputs[0]); fold = ramp(noise_(30, 3), .3, .7); col = mix(col, tuple(c * .55 for c in b), mul(fold, .4))
    r = N('Mix', data_type='FLOAT'); r.inputs[2].default_value = rough; r.inputs[3].default_value = min(1, rough + .32); l.new(mul(mul(grime, 1.0), mul(tone, .35), 'ADD'), r.inputs[0]); me = N('Mix', data_type='FLOAT'); me.inputs[2].default_value = metal; me.inputs[3].default_value = metal * .25; l.new(grime, me.inputs[0])
    bu = N('Bump'); bu.inputs['Strength'].default_value = bump; bu.inputs['Distance'].default_value = .004; h = mul(fine, mul(scr, -.6), 'ADD'); l.new(h, bu.inputs['Height']); l.new(bu.outputs[0], bs.inputs['Normal'])
    l.new(col, bs.inputs['Base Color']); l.new(r.outputs[0], bs.inputs['Roughness']); l.new(me.outputs[0], bs.inputs['Metallic']); m['tint'] = a; m.use_backface_culling = False
    return m
def picture(name, tex, rough=.55, tint=(1, 1, 1), metal=0.0, nrm=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; bs = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(tex); x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x.inputs[7].default_value = (*tint, 1); l.new(t.outputs[0], x.inputs[6]); l.new(x.outputs[2], bs.inputs['Base Color']); bs.inputs['Roughness'].default_value = rough; bs.inputs['Metallic'].default_value = metal; return m
def materials():
    steel = (.115, .145, .235); gold = (.62, .40, .13)
    return dict(Steel=material('Steel', (.27, .30, .38), (.13, .155, .225), 1.0, .38, (.58, .60, .64)), Dark=material('Dark', (.05, .06, .10), (.03, .035, .06), 1.0, .45, (.10, .12, .17)), Gold=material('Gold', gold, (.36, .215, .06), 1.0, .32, (.95, .72, .34), (.05, .03, .012), .25, .1, 14),
        Leather=material('Leather', (.075, .045, .028), (.035, .02, .013), 0, .62, (.2, .13, .08), scale=16, bump=.4), Cloth=material('Cloth', (.24, .014, .012), (.15, .009, .010), 0, .85, (.42, .06, .04), scratch=0, bump=.35, scale=22, weave=60), ClothGold=material('ClothGold', (.55, .34, .10), (.33, .19, .05), .35, .55, (.8, .6, .3), scratch=0, bump=.4, scale=30),
        Hair=material('Hair', (.74, .72, .68), (.42, .40, .37), 0, .5, (.95, .94, .90), (.12, .10, .085), 0, .3, 20), Ember=material('Ember', (.95, .30, .03), (.6, .10, .01), 0, .12, (1, .6, .2), scratch=0, bump=0), Suit=material('Suit', (.045, .042, .045), (.022, .02, .022), .3, .6, (.1, .1, .1), scratch=0, bump=.6, scale=40))

# ------------------------------------------------------------------ the scene
def bring(path):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(PACK, path)); return [o for o in bpy.data.objects if o not in old]
def drop(o): bpy.data.objects.remove(o)
def cut(o, keep):
    import bmesh
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not keep(o.matrix_world @ v.co)], context='VERTS'); b.to_mesh(o.data); b.free()

def thin(o, d):
    no = [v.normal.copy() for v in o.data.vertices]
    for v, n in zip(o.data.vertices, no): v.co -= n * d

def pose(rig, on=True):
    from mathutils import Quaternion
    for b in rig.pose.bones: b.matrix_basis = Matrix()
    if not on: return
    C.view_layer.update()
    def turn(name, axis, deg):
        axis = rig.matrix_world.inverted().to_3x3() @ V(axis)
        b = rig.pose.bones[name]; h = b.head.copy(); R = Matrix.Translation(h) @ Matrix.Rotation(rad(deg), 4, axis.normalized()) @ Matrix.Translation(-h); b.matrix = R @ b.matrix; C.view_layer.update()
    for s, x in (('r', 1), ('l', -1)):
        turn('upperarm_' + s, (0, 1, 0), 66 * x); turn('lowerarm_' + s, (1, 0, 0), 16); turn('lowerarm_' + s, (0, 1, 0), 8 * x); turn('thigh_' + s, (0, 1, 0), -7 * x); turn('foot_' + s, (0, 1, 0), 7 * x)
        for b in rig.pose.bones:
            if b.name.endswith('_' + s) and any(k in b.name for k in ('index', 'middle', 'ring', 'pinky')) and 'leaf' not in b.name: turn(b.name, (0, 1, 0), 24 * x)

def shoot(shots, size=(760, 1000), samples=40):
    sc = C.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    try:
        pr = C.preferences.addons['cycles'].preferences
        for k in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
            try: pr.compute_device_type = k; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; sc.cycles.device = 'GPU'; break
            except Exception: pass
    except Exception: pass
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; gr = w.node_tree.nodes.new('ShaderNodeTexGradient'); gr.gradient_type = 'SPHERICAL'; bg.inputs[0].default_value = (.17, .17, .19, 1); bg.inputs[1].default_value = .9
    for at, e, c, s in (((-2.2, 2.6, 3.0), 190, (1, .93, .84), 1.2), ((2.6, 1.2, 1.8), 70, (.7, .8, 1), 1.6), ((1.2, -2.8, 2.8), 170, (.8, .88, 1), 1.0), ((-2.4, -1.8, 2.0), 90, (1, .8, .6), 1.0)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.color = c; l.size = s; o = bpy.data.objects.new('l', l); o.location = at; o.rotation_euler = (V((0, 0, 1.05)) - V(at)).to_track_quat('-Z', 'Y').to_euler(); C.collection.objects.link(o)
    cam = bpy.data.cameras.new('c'); cam.lens = 85; co = bpy.data.objects.new('c', cam); C.collection.objects.link(co); sc.camera = co; sc.render.resolution_x, sc.render.resolution_y = size; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; os.makedirs(PICS, exist_ok=True)
    for tag, an, z, d, h in shots:
        a = rad(an); co.location = V((sin(a) * d * .86, cos(a) * d * .86, z + h)); co.rotation_euler = (V((0, 0, z)) - co.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(PICS, f'knight_{tag}.png'); bpy.ops.render.render(write_still=True)

def main():
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); M = materials(); base = bring('quaternius-outfits-fantasy/Male_Ranger.fbx'); rig = next(o for o in base if o.type == 'ARMATURE'); mw = rig.matrix_world; bones = {b.name: (mw @ b.head_local, mw @ b.tail_local) for b in rig.data.bones}
    keep = []
    for o in base:
        if o.type != 'MESH': continue
        if o.name in ('Male_Ranger_Arms', 'Male_Ranger_Legs', 'Male_Ranger_Body'): o.data.materials.clear(); o.data.materials.append(M['Suit']); keep.append(o); thin(o, {'Male_Ranger_Legs': .020, 'Male_Ranger_Body': .022}.get(o.name, .004))
        else: drop(o)
    head = bring('quaternius-universal-base-characters/Superhero_Male_FullBody.fbx'); TX = os.path.join(PACK, 'quaternius-universal-base-characters'); arm2 = next(o for o in head if o.type == 'ARMATURE')
    for o in head:
        if o.type != 'MESH': continue
        if o.name.startswith('SuperHero'): cut(o, lambda p: p.z > 1.55 and abs(p.x) < .14); o.data.materials.clear(); o.data.materials.append(picture('Skin', os.path.join(TX, 'T_Superhero_Male_Ligh.png'), .5, (.98, .84, .78)))
        else:
            for i, m in enumerate(o.data.materials): o.data.materials[i] = picture('Eye', os.path.join(TX, 'T_Eye_Brown.png'), .2) if 'Eyes' in m.name else M['Hair']
        for md in o.modifiers:
            if md.type == 'ARMATURE': md.object = rig
    cuirass(); gorget(); m = P.mark(); shoulder(); arms(); fingers(bones); legs(); P.mirror(m); crown(); hair(); knight = P.build('Knight', M)
    P.__init__(); cloth(); cape = P.build('Knight_Cloth', M)
    for o in (knight, cape): md = o.modifiers.new('Armature', 'ARMATURE'); md.object = rig
    tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons); print(f'HERO plates {tri(knight)} triangles, cloth {tri(cape)}, {time.time() - t0:.0f} s'); pose(rig)
    shoot([('front', 20, .93, 5.6, .25), ('side', 80, .93, 5.6, .25), ('back', 200, .93, 5.6, .25), ('close', 14, 1.45, 2.5, .12)], samples=14 if DRAFT else 200, size=(570, 750) if DRAFT else (900, 1180))
    if not DRAFT: bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PICS, 'knight.blend')); print(f'HERO done {time.time() - t0:.0f} s')
main()
