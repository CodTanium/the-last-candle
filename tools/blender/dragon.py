"""The Old Dragon of the fortress: only his face comes out of the cave (Blender 5.3, no window).
Everything is made here from code (own work, own design): the head is sculpted as a distance field, thousands of single scales grow on it, each cut to fit
its neighbours; then horns, teeth, lids, wax and gold; then colour, relief and shadow are baked into 4096 px pictures.
  blender -b -P tools/blender/dragon.py -- [--draft] [--shots front,game,side,eye,open,closed,top,mouth] [--final]
     --draft = coarse and quick, pictures only      --final = game mesh, UV, bake, bones, FBX, and pictures of the finished game model
Out: src/game/Assets/Game/Models/Dragon/dragon_head.fbx + dragon_head_Color/_Normal/_Mask.png + dragon_head_Eye.png; pictures in src/game/Temp/dragon

Size: metres. The snout tip is at y = 0 and looks to -Y, chin on the ground z = 0, centre x = 0. His left side (_l) is +X.
Bones and poses (degrees; Blender bone axes, right-hand turn). 'jaw_open' and 'eyes_closed' are also in the FBX as clips, so nobody has to guess signs:
  jaw       hinge (0, 9.9, 2.95), points to the chin: turn around local X by -25 = open 25 (world: the left-right axis, chin goes down)
  head      SAME hinge as the jaw, points to the nose: local X +a lifts the skull. Chin rests on the ground, so to talk use head +a together with
            jaw -a: the jaw stays still on the ground and the skull rises. a = 4-10 for talking, 25 for a roar
  lid_up_*  point along the lid hinge: turn around local Y by +40 = closed      lid_low_*  turn around local Y by -17 = closed      (same signs left and right)
  eye_*     point along the line of sight: local X/Z up to 12 to look around     nostrils  scale 1.05-1.08 = breathing in     tongue  local X +-10
"""
import bpy, sys, os, math, random, time
import numpy as np
from mathutils import Vector as V, Matrix
from mathutils.kdtree import KDTree
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); GAME = os.path.join(ROOT, 'src', 'game')
OUT = os.path.join(GAME, 'Assets', 'Game', 'Models', 'Dragon'); PICS = os.path.join(GAME, 'Temp', 'dragon')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; DRAFT = '--draft' in ARGS; FINAL = '--final' in ARGS
SHOTS = ARGS[ARGS.index('--shots') + 1].split(',') if '--shots' in ARGS else ['game', 'side']
C = bpy.context; F32 = np.float32; rng = np.random.default_rng(11); T0 = time.time(); TAU = math.tau
def say(*a): print(f'DRAGON {time.time() - T0:5.0f}s', *a, flush=True)
def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
def A(*a): return np.array(a, dtype=float)

# ------------------------------------------------------------------ smooth random numbers in space (value noise)
_tab = np.random.default_rng(5).random(4096).astype(F32) * 2 - 1
def noise3(p, s=1.0, seed=0):
    p = np.asarray(p, dtype=np.float64) * s + 100.0 + seed * 7.31; i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = _tab[((i[..., 0] + dx) * 1619 + (i[..., 1] + dy) * 31337 + (i[..., 2] + dz) * 6971 + (((i[..., 0] + dx) * (i[..., 1] + dy)) ^ (i[..., 2] + dz)) * 13) & 4095]
                out = out + h * (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
    return out
def fbm(p, s=1.0, o=4, seed=0): return sum(noise3(p, s * 2 ** k, seed + k) * .5 ** k for k in range(o)) / 1.6

# ------------------------------------------------------------------ the shape of the head: tables along y
def curve(rows, soft=.35):
    r = np.array(rows, float); yy = np.linspace(-2, 23, 1251); k = np.exp(-np.linspace(-3, 3, max(3, int(soft * 150)) | 1) ** 2); k /= k.sum(); m = len(k) // 2; cols = []
    for c in range(1, r.shape[1]): q = np.interp(yy, r[:, 0], r[:, c]); cols.append(np.convolve(np.pad(q, m, mode='edge'), k, 'valid'))
    return lambda y: [np.interp(y, yy, q) for q in cols]
LIP = curve([(-1, 1.62), (0, 1.55), (.7, 1.42), (1.6, 1.70), (2.6, 2.0), (3.8, 1.78), (5.0, 1.92), (6.2, 2.05), (7.4, 2.32), (8.6, 2.85), (9.4, 3.2), (11, 3.3), (24, 3.3)], .3)
def lip(y): return LIP(y)[0]
CORNER = 8.7; HINGE = A(0, 9.9, 2.95)
#          y    half width, top, bottom, taper to the top
SKULL = curve([(-2, .02, 2.45, 2.3, 0), (0.0, .10, 2.6, 2.1, 0), (.12, .85, 2.98, 1.45, .1), (.5, 1.22, 3.3, 1.2, .16), (1.2, 1.62, 3.52, 1.1, .22), (2.3, 1.80, 3.50, 1.2, .25), (3.6, 1.70, 3.32, 1.2, .28), (5.0, 1.86, 3.55, 1.2, .30), (6.4, 2.30, 4.15, 1.3, .30), (7.8, 2.85, 5.05, 1.5, .22), (9.2, 3.25, 5.9, 1.7, .14), (10.8, 3.45, 6.25, 1.7, .10), (12.5, 3.4, 6.1, 1.5, .10), (15, 3.35, 5.85, 1.2, .15), (18, 3.5, 6.1, .8, .1), (23, 3.6, 6.4, .6, .1)], .16)
JAW = curve([(-2, .02, 1.2, 1.1, 0), (.25, .10, 1.3, 1.0, 0), (.4, .70, 1.95, .45, 0), (.9, 1.12, 2.2, .10, 0), (1.8, 1.46, 2.3, .0, 0), (3.4, 1.50, 2.3, .02, 0), (5.2, 1.72, 2.4, .02, 0), (7.0, 2.25, 2.7, .0, 0), (8.8, 2.95, 3.3, .0, 0), (10.6, 3.3, 3.6, .0, 0), (13, 3.2, 3.8, .0, 0), (23, 3.3, 3.8, .0, 0)], .16)

class Field:
    """half of the head (x >= 0) as numbers in a box; below 0 = inside"""
    def __init__(s, h):
        s.h = h; s.lo = A(-h, -.8, -.5); n = np.ceil((A(6.0, 20.0, 8.6) - s.lo) / h).astype(int); s.n = n; s.ax = [s.lo[i] + h * np.arange(n[i]) for i in range(3)]; s.g = np.full(tuple(n), 5.0, F32)
    def box(s, lo, hi):
        a = np.clip(np.floor((A(*lo) - s.lo) / s.h).astype(int), 0, s.n); b = np.clip(np.ceil((A(*hi) - s.lo) / s.h).astype(int) + 1, 0, s.n); sl = tuple(slice(i, j) for i, j in zip(a, b))
        return sl, s.ax[0][sl[0]][:, None, None].astype(F32), s.ax[1][sl[1]][None, :, None].astype(F32), s.ax[2][sl[2]][None, None, :].astype(F32)
    def put(s, lo, hi, fn, k, op='add'):
        sl, x, y, z = s.box(lo, hi); g = s.g[sl]
        if 0 in g.shape: return
        d = np.asarray(fn(x, y, z), F32)
        if op == 'cut': d = -d; q = np.maximum(k - np.abs(g - d), 0) / k; s.g[sl] = np.maximum(g, d) + q * q * k * .25
        elif op == 'move': s.g[sl] = g + d
        else: q = np.maximum(k - np.abs(g - d), 0) / k; s.g[sl] = np.minimum(g, d) - q * q * k * .25
    def loft(s, tab, p=2.6, k=.1, y0=0.0):
        def fn(x, y, z):
            w, zt, zb, tp = [np.asarray(q, F32) for q in tab(y)]; zc = (zt + zb) / 2; hh = (zt - zb) / 2; t = np.clip((z - zc) / hh, -1, 1); w2 = w * (1 - tp * t)
            return ((np.abs(x / w2) ** p + np.abs((z - zc) / hh) ** p) ** (1 / p) - 1) * np.maximum(np.minimum(w2, hh), .3) + np.maximum(y0 - y, 0) * 2
        s.put((0, -1, -1), (6, 21, 9), fn, k)
    def ball(s, c, r, k=.3, op='add', rot=None):
        c, r = A(*c), A(*r); m = r.max() + k + .1
        def fn(x, y, z):
            q = [x - c[0], y - c[1], z - c[2]]
            if rot is not None: q = [q[0] * rot[i][0] + q[1] * rot[i][1] + q[2] * rot[i][2] for i in range(3)]
            return (np.sqrt((q[0] / r[0]) ** 2 + (q[1] / r[1]) ** 2 + (q[2] / r[2]) ** 2) - 1) * r.min()
        s.put(c - m, c + m, fn, k, op)
    def rope(s, pts, r, k=.3, op='add'):
        """a round rope through points with its own thickness everywhere"""
        P, R = smooth_line(pts, r, 5)
        for a, b, ra, rb in zip(P, P[1:], R, R[1:]):
            m = max(ra, rb) + k + .05; d = b - a; L = max(1e-6, d @ d)
            def fn(x, y, z):
                t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1] + (z - a[2]) * d[2]) / L, 0, 1); return np.sqrt((x - a[0] - d[0] * t) ** 2 + (y - a[1] - d[1] * t) ** 2 + (z - a[2] - d[2] * t) ** 2) - (ra + (rb - ra) * t)
            s.put(np.minimum(a, b) - m, np.maximum(a, b) + m, fn, k, op)
    def ring(s, c, n, R, r, k=.2, op='add', squash=1.0):
        c, n = A(*c), unit(A(*n)); m = R + r + k + .1
        def fn(x, y, z):
            q = (x - c[0], y - c[1], z - c[2]); h = q[0] * n[0] + q[1] * n[1] + q[2] * n[2]; rr = np.sqrt(np.maximum(q[0] ** 2 + q[1] ** 2 + q[2] ** 2 - h * h, 0)); return np.sqrt((rr - R) ** 2 + (h * squash) ** 2) - r
        s.put(c - m, c + m, fn, k, op)
    # ---- reading the field at any points
    def at(s, p, g=None):
        q = np.abs(p[:, 0]); u = [np.clip((v - l) / s.h, 0, n - 1.001) for v, l, n in zip((q, p[:, 1], p[:, 2]), s.lo, s.n)]; i = [v.astype(np.int32) for v in u]; f = [(v - j).astype(F32) for v, j in zip(u, i)]; g = s.g if g is None else g; o = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): o = o + g[i[0] + a, i[1] + b, i[2] + c] * (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
        return o
    def grad(s, p, e=None):
        e = e or s.h * 1.2; return np.stack([s.at(p + d) - s.at(p - d) for d in np.eye(3) * e], 1) / (2 * e)
    def snap(s, p, it=3):
        for _ in range(it): g = s.grad(p); L2 = np.maximum((g * g).sum(1), .02); p = p - g * np.clip(s.at(p) / L2, -.35, .35)[:, None]
        return p
    def normal(s, p, e=None): return unit(s.grad(p, e))
    def ray(s, a, d, far=8.0):
        t = np.arange(0, far, s.h * .4); q = a[None] + d[None] * t[:, None]; f = s.at(q); i = np.argmax(f < 0); return q[i]
    def mesh(s):
        import openvdb as vdb
        full = np.concatenate([s.g[:1:-1], s.g[1:]], 0); g = vdb.FloatGrid(5.0); g.copyFromArray(full); v, q = g.convertToQuads(0.0); del full
        nx = s.g.shape[0]; v = v.astype(float) * s.h; v[:, 0] -= (nx - 2) * s.h; v[:, 1] += s.lo[1]; v[:, 2] += s.lo[2]; return v, q

def smooth_line(pts, r, sub=8):
    """a soft line (Catmull-Rom) through points"""
    P = np.array(pts, float); R = np.array(r, float) if np.ndim(r) else np.full(len(P), float(r)); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); o = []; w = []
    for i in range(len(P) - 1):
        a, b, c, d = Q[i:i + 4]
        for j in range(sub): t = j / sub; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)); w.append(lerp(R[i], R[i + 1], t))
    return np.array(o + [P[-1]]), np.array(w + [R[-1]])

# places that several parts share; filled by sculpt()
EYE = dict(look=unit(A(.60, -.68, .40)), r=.80); NOSE = {}
FLD = None
def sculpt(h):
    global FLD
    f = FLD = Field(h); f.loft(SKULL, 2.5)
    # cheekbone, jaw muscle, ridge from nostril over the eye to the crown
    f.rope([(1.9, 5.4, 2.75), (2.75, 7.4, 3.25), (3.45, 9.0, 3.75), (3.75, 10.6, 4.0), (3.6, 12.4, 4.1)], [.25, .5, .72, .8, .6], .6)
    f.rope([(1.0, 1.9, 3.28), (1.16, 3.4, 3.22), (1.42, 5.0, 3.62), (1.95, 6.5, 4.5), (2.5, 7.7, 5.55), (2.95, 9.0, 6.0), (2.95, 10.6, 6.1), (2.6, 12.0, 5.9)], [.26, .28, .36, .46, .60, .74, .74, .5], .35)
    f.rope([(0, 1.6, 3.42), (0, 3.6, 3.28), (0, 6.0, 3.95), (0, 8.4, 5.3), (0, 10.5, 6.05), (0, 14, 6.0)], [.18, .2, .24, .32, .4, .4], .4)
    # nose: a proud bulb around each nostril, and a hooked upper lip
    f.ball((.88, .95, 3.05), (.78, .95, .72), .45); f.ball((0, .30, 1.95), (.62, .42, .70), .3); f.rope([(0, .02, 1.5), (0, .02, 2.2), (0, .30, 2.95), (0, 1.0, 3.45)], [.22, .20, .20, .22], .3); f.ball((.80, .02, 2.15), (.42, .40, .42), .35, 'cut')
    f.loft(JAW, 2.7, .12, .3); f.ball((0, .95, .75), (1.05, .75, .72), .4)
    f.ball((3.0, 10.9, 2.1), (1.25, 2.5, 1.9), .7)                                             # jaw muscle
    f.rope([(1.35, 2.2, .55), (1.62, 4.6, .55), (2.35, 7.2, .7), (3.3, 9.4, 1.0), (3.7, 11.2, 1.7)], [.25, .3, .38, .5, .55], .4)   # jaw bone
    f.ball((2.75, 9.9, 4.75), (.95, 2.0, .9), .7)                                              # temple
    f.ball((3.0, 8.75, 4.0), (.75, 1.0, .75), .7)
    # folds of an old neck
    for i, y in enumerate((12.9, 13.9, 15.1, 16.5, 18.1)): f.rope([(0, y + .2, 6.05), (2.4, y, 5.6), (3.65, y - .3, 3.4), (3.3, y - .1, 1.0), (0, y, .15)], [.3, .42, .5, .45, .3], .5)
    # ---- eye: find the skin along the line of sight, sink the ball, build the rims
    L = EYE['look']; hit = f.ray(A(2.05, 7.75, 4.55) + L * 4, -L); r = EYE['r']; c = hit - L * r * .50; EYE['c'] = c; Up = unit(A(0, 0, 1) - L * L[2]); Up = unit(Up + .30 * np.cross(L, Up)); EYE['up'] = Up; EYE['ax'] = np.cross(Up, L)
    f.ball(c, (r * 1.30,) * 3, .55); f.ring(c + L * r * .52, L, r * 1.12, .14, .25)
    ax, up = EYE['ax'], EYE['up']
    f.rope([c + L * r * .66 + ax * r * s * 1.75 + up * r * (1.08 + q) for s, q in ((-1.05, -.55), (-.55, -.06), (0, .24), (.5, .42), (1.1, .42))], [.20, .31, .36, .36, .28], .22)  # brow roll
    for q, w in ((1.32, .10), (1.62, .11), (1.95, .10)): f.rope([c + L * r * (.62 - .30 * (q - 1)) + ax * r * s * q + up * r * q * (-math.sqrt(max(0, 1 - s * s * .92))) for s in (-.92, -.6, -.2, .2, .6, .92)], [.04, w, w, w, w, .04], .16)  # bags under the eye
    f.ball(c, (r * 1.10,) * 3, .05, 'cut'); f.ball(c + L * r * .80, (r * .90,) * 3, .10, 'cut')
    # ---- nostril: rim and a comma-shaped hole
    d = unit(A(.62, -.55, .56)); hit = f.ray(A(.98, .85, 3.0) + d * 3, -d); NOSE.update(c=hit, d=d); s_ = unit(np.cross(d, A(0, 0, 1))); u_ = np.cross(s_, d); NOSE['s'] = s_
    f.rope([hit + s_ * a + u_ * b - d * .09 for a, b in ((-.42, -.12), (-.30, .22), (.05, .34), (.42, .22), (.56, -.06), (.30, -.26), (-.1, -.28), (-.42, -.12))], .13, .40)
    f.rope([hit + s_ * .30 + u_ * .06 + d * .3, hit + s_ * .18 - d * .25, hit - s_ * .1 - d * .75 - A(.1, -.3, 0)], [.24, .21, .22], .10, 'cut'); f.rope([hit - s_ * .26 + u_ * .02 + d * .15, hit + s_ * .1 - d * .22], [.12, .18], .1, 'cut')
    f.pre = f.g.copy()
    # ---- mouth: a thin cut along the lips and a hollow behind it
    f.put((0, -1, .8), (6, CORNER + .5, 4.4), lambda x, y, z: np.maximum(np.abs(z - lip(y).astype(F32)) - .07 * (1 - .5 * sm(6, CORNER, y)), y - CORNER), .10, 'cut')
    up_, lo_ = SKULL, JAW
    def hollow(x, y, z):
        w = np.maximum(up_(y)[0] - .62 - .5 * sm(7.5, 10.5, y), .05).astype(F32); l = lip(y).astype(F32); t = z - l; hh = np.where(t > 0, .68 - .2 * sm(3, 1, y), .62).astype(F32); return np.maximum((np.sqrt((x / w) ** 2 + (t / hh) ** 2) - 1) * .5, np.maximum(1.0 - y, y - 10.2))
    f.put((0, .5, .5), (3.4, 10.6, 4.6), hollow, .25, 'cut'); f.ball((0, 10.2, 3.1), (1.35, 1.3, .8), .4, 'cut')
    # old skin: soft lumps everywhere, wrinkles at the corner of the mouth
    X, Y, Z = np.meshgrid(*[a[::3] for a in f.ax], indexing='ij'); n = fbm(np.stack([X, Y, Z], -1), .8, 3).astype(F32) * .11; n = np.repeat(np.repeat(np.repeat(n, 3, 0), 3, 1), 3, 2)[:f.n[0], :f.n[1], :f.n[2]]
    for a in range(3): n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3; n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3
    f.g += n; f.pre += n; del n, X, Y, Z
    f.put((1.5, 8.0, 1), (6, 11.6, 5), lambda x, y, z: .07 * np.sin((np.sqrt((y - CORNER) ** 2 + (z - 2.95) ** 2) * 8.5)) * np.exp(-(((y - CORNER - .7) / .9) ** 2 + ((z - 2.95) / 1.1) ** 2)), 1, 'move')
    EYE['skin'] = c + L * r; say('sculpted', f.g.shape); return f

def inside(p):
    """1 in the mouth, 0 on the outer skin"""
    return sm(-.10, -.24, FLD.at(p, FLD.pre)) * (np.abs(p[:, 2] - lip(p[:, 1])) < 1.1) * (p[:, 1] < 12)
def jaw_w(p, n=None):
    """how much a point follows the jaw: hard at the lips, soft behind the corner of the mouth"""
    y = p[:, 1]; z = p[:, 2] - (n[:, 2] * .05 if n is not None else 0); d = lip(y) - z; b = .012 + 1.7 * sm(CORNER - .5, 11.5, y); return sm(-b, b, d) * (1 - sm(10.6, 13.6, y + .25 * np.abs(p[:, 0]) - .5))
def eye_d(p): q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1); return np.linalg.norm(q - EYE['c'], axis=1) / EYE['r']
def nose_d(p): q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1); return np.linalg.norm(q - NOSE['c'], axis=1)
def weights_at(p, n=None):
    """bone weights of the skin: dict bone -> numbers"""
    nk = sm(12.2, 17.5, p[:, 1]); j = jaw_w(p, n); nz = .85 * sm(.95, .25, nose_d(p)); return dict(neck=nk * (1 - j), jaw=j, nostrils=nz * (1 - j) * (1 - nk), head=(1 - nk) * (1 - j) * (1 - nz))

# ------------------------------------------------------------------ store for points, faces, colours: a 'high' pile (for the bake) and a 'low' pile (for the game)
PART = 0   # parts with different numbers are moved apart while baking, so they cannot print on each other
class Pile:
    def __init__(s): s.v, s.f, s.a, s.w, s.uv, s.o, s.j, s.ex = [], [], [], [], [], 0, [], []
    def add(s, v, f, col=None, rough=.6, metal=0., st=None, w=None, mat=0, moss=1.0, uv=None):
        global PART
        n = len(v); full = lambda x, k: np.broadcast_to(np.asarray(x, F32).reshape((-1, k) if k > 1 or np.ndim(x) else (1,)) if k > 1 else np.asarray(x, F32), (n, k) if k > 1 else (n,))
        s.v.append(np.asarray(v, F32)); s.f += [(np.asarray(q, np.int32) + s.o, mat) for q in (f if isinstance(f, list) else [f]) if len(q)]
        s.a.append((full(col if col is not None else (.5, .5, .5), 3), full(rough, 1), full(metal, 1), np.asarray(st if st is not None else v, F32), full(moss, 1))); s.w.append(w if s is LO else None); s.j.append(np.broadcast_to(np.asarray((w or {}).get('jaw', 0), F32) + np.asarray((w or {}).get('tongue', 0), F32), (n,))); s.ex.append(np.full(n, PART, F32)); s.uv.append(uv if uv is not None else np.full((n, 2), -1, F32)); s.o += n
    def build(s, name, mats, attrs=True):
        v = np.concatenate(s.v); me = bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); lt = np.concatenate([np.full(len(q), q.shape[1], np.int32) for q, _ in s.f]); idx = np.concatenate([q.ravel() for q, _ in s.f])
        me.loops.add(len(idx)); me.loops.foreach_set('vertex_index', idx); me.polygons.add(len(lt)); me.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(lt)[:-1]]).astype(np.int32)); [me.materials.append(m) for m in mats]
        me.polygons.foreach_set('material_index', np.concatenate([np.full(len(q), m, np.int32) for q, m in s.f])); me.polygons.foreach_set('use_smooth', np.ones(len(lt), bool)); me.update(calc_edges=True)
        if attrs:
            for i, (k, t) in enumerate((('col', 'FLOAT_VECTOR'), ('rough', 'FLOAT'), ('metal', 'FLOAT'), ('st', 'FLOAT_VECTOR'), ('moss', 'FLOAT'))): a = me.attributes.new(k, t, 'POINT'); a.data.foreach_set('vector' if 'VEC' in t else 'value', np.concatenate([x[i] for x in s.a]).ravel().astype(F32))
        o = bpy.data.objects.new(name, me); C.collection.objects.link(o); return o
    def apart(s):
        """the points as they stand for the bake: mouth open, small parts moved away"""
        v = np.concatenate(s.v).astype(float); a = np.radians(28) * np.concatenate(s.j); y, z = v[:, 1] - HINGE[1], v[:, 2] - HINGE[2]; v[:, 1] = HINGE[1] + y * np.cos(a) - z * np.sin(a); v[:, 2] = HINGE[2] + y * np.sin(a) + z * np.cos(a); v[:, 0] += 60 * np.concatenate(s.ex); return v.astype(F32)
    def tris(s): return sum(len(q) * (q.shape[1] - 2) for q, _ in s.f)
HI, LO = Pile(), Pile()

# ------------------------------------------------------------------ colours (linear light)
COAL, BRONZE, EMBER, RIM, BELLY = A(.034, .030, .032), A(.110, .046, .021), A(.30, .085, .018), A(.46, .27, .12), A(.40, .22, .10)
HORN0, HORN1, WAX, GOLD, GUM, TOOTH = A(.060, .045, .036), A(.42, .32, .20), A(.80, .68, .46), A(.78, .46, .13), A(.24, .055, .045), A(.70, .58, .38)
def mixc(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + b * t
def skin_tone(p, n):
    """where he is dark, bronze or warm: dark along the back, embers on the sides, warm below"""
    q = fbm(p, .33, 3, 9); up = n[:, 2] + .30 * q; t = sm(-.35, .75, up); c = mixc(np.broadcast_to(BRONZE * 1.35, p.shape), COAL * 1.25, t)
    c = mixc(c, EMBER, .55 * sm(.0, .5, fbm(p, .55, 3, 21)) * (1 - .55 * t)); low = sm(1.5, .2, p[:, 2]) * sm(.5, -.3, n[:, 2]); return mixc(c, BELLY, .75 * low)

# ------------------------------------------------------------------ scars: long old cuts; the scales there are pressed in and pale
SCARS = [([(-1.75, 3.0, 2.6), (-1.5, 3.7, 3.25), (-.9, 4.5, 3.7), (-.1, 5.3, 3.95), (.6, 5.9, 4.1)], .13), ([(-1.9, 3.6, 2.5), (-1.6, 4.3, 3.35), (-.95, 5.2, 3.85), (-.2, 6.1, 4.2)], .10), ([(1.6, 6.4, 5.2), (2.5, 6.9, 5.2), (3.0, 7.6, 4.1), (3.3, 8.3, 3.3), (3.6, 9.2, 2.6)], .10), ([(-3.0, 9.6, 6.9), (-3.5, 9.4, 5.6), (-3.9, 9.3, 4.3)], .12)]
def scar(p):
    o = np.zeros(len(p))
    for pts, w in SCARS:
        P, R = smooth_line(pts, w, 6); d = np.full(len(p), 9.0); m = np.all((p > P.min(0) - .6) & (p < P.max(0) + .6), 1); q = p[m]; e = d[m]
        for i, (a, b) in enumerate(zip(P, P[1:])): t = np.clip(((q - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); k = (i + .5) / len(P); e = np.minimum(e, np.linalg.norm(q - a - (b - a) * t[:, None], axis=1) / (.35 + .65 * math.sin(math.pi * k) ** .6))
        d[m] = e; o = np.maximum(o, np.exp(-(d / w) ** 2))
    return o

# ------------------------------------------------------------------ scales
def scale_size(p, n):
    """how big the scales are here"""
    y, z, x = p[:, 1], p[:, 2], np.abs(p[:, 0]); s = np.full(len(p), .20); top = sm(.35, .8, n[:, 2]); s = lerp(s, .25, top * sm(2.5, 5, y)); s = lerp(s, .38, sm(10.8, 13.5, y)); s = lerp(s, .70, sm(13.5, 17, y)); s = lerp(s, .5, sm(1.0, .2, z) * sm(1, 4, y))
    chk = np.exp(-(((y - 9.3) / 1.7) ** 2 + ((z - 3.3) / 1.0) ** 2)); s = s * (1 - .28 * chk); e = eye_d(p); s = np.minimum(s, .115 + .13 * np.maximum(0, e - 1.25)); nd = nose_d(p); s = np.minimum(s, .13 + .22 * np.maximum(0, nd - .5)); s = np.minimum(s, .17 + .09 * np.abs(z - lip(y)) + np.where(y > CORNER, 9, 0)); return s
def flow(p, n):
    """the way scales point: back from the snout, away from the eye and the nostril"""
    d = np.tile(A(0, 1, 0), (len(p), 1)); sx = np.where(p[:, 0] < 0, -1, 1)[:, None]; d = d + (p - A(0, 5, 3)) * A(.05, 0, .05)
    for c, k, r in ((EYE['c'], 1.6, 1.5), (NOSE['c'], .9, .8)): m = c * np.concatenate([sx, np.ones_like(sx), np.ones_like(sx)], 1); q = p - m; L = np.linalg.norm(q, axis=1, keepdims=True); d = d + q / L * k * np.exp(-(L / r) ** 2)
    d = d - n * (d * n).sum(1, keepdims=True); return unit(d)

def rows(f):
    """hand-placed rows of big plates: (points, size, thickness, keel, pointed)"""
    R = []
    def row(line, y0, y1, size, side=(1, -1), **k):
        y = y0; pts = []; ss = []
        while y < y1: s = size(y) if callable(size) else size; pts.append(line(y)); ss.append(s); y += s * k.get('gap', 1.62)
        for sd in side: p = f.snap(np.array(pts, float), 6) * A(sd, 1, 1) ; R.append((p, np.array(ss), k.get('thick', .26), k.get('keel', .0), k.get('point', .1), k.get('asp', 1.0)))
    top = curve([(0, .3, 3.1), (1, .3, 3.5), (3.5, .4, 3.5), (6, .5, 4.2), (8, .6, 5.3), (10.5, .7, 6.3), (14, .8, 6.3), (23, .9, 6.5)])
    row(lambda y: (0, y, top(y)[1]), .75, 19.5, lambda y: .30 + .024 * y, (1,), thick=.42, keel=.75, point=.35, asp=1.12)
    row(lambda y: (top(y)[0] + .16, y, top(y)[1]), 1.7, 19.5, lambda y: .25 + .022 * y, thick=.30, keel=.35, point=.25, asp=1.1)
    ridge = curve([(1, .95, 3.6), (1.9, 1.05, 3.7), (3.4, 1.25, 3.6), (5, 1.55, 4.1), (6.5, 2.1, 5.1), (7.7, 2.65, 6.2), (9, 3.1, 6.8), (10.6, 3.1, 6.9), (12, 2.8, 6.6), (14, 2.7, 6.5)])
    row(lambda y: (*[ridge(y)[0]], y, ridge(y)[1]), 2.1, 13.5, lambda y: .24 + .034 * min(y, 9.5), thick=.40, keel=.55, point=.35, asp=1.15)
    row(lambda y: (SKULL(y)[0] + .1, y, lip(y) + .24), .5, CORNER - .5, lambda y: .20 + .010 * y, thick=.20, asp=.95, point=-.1, gap=1.5)
    row(lambda y: (JAW(y)[0] + .1, y, lip(y) - .24), .8, CORNER - .5, lambda y: .19 + .012 * y, thick=.20, asp=.95, point=-.1, gap=1.5)
    jl = curve([(1, 1.4, .6), (2.2, 1.7, .6), (4.6, 2.0, .6), (7.2, 2.8, .75), (9.4, 3.8, 1.1), (11.2, 4.3, 1.8), (13, 4.2, 2.4)])
    row(lambda y: (jl(y)[0], y, jl(y)[1]), 1.6, 12.6, lambda y: .27 + .018 * y, thick=.36, keel=.5, point=.35, asp=1.1)
    ck = curve([(5.4, 2.4, 2.75), (7.4, 3.3, 3.3), (9, 4.2, 3.85), (10.6, 4.6, 4.1), (12.4, 4.2, 4.2)])
    row(lambda y: (ck(y)[0], y, ck(y)[1]), 6.0, 12.2, lambda y: .20 + .020 * y, thick=.34, keel=.45, point=.3, asp=1.1)
    a = np.linspace(0, TAU, 25)[:-1]; c, r = EYE['c'], EYE['r']; pe = c + EYE['look'] * r * .62 + (EYE['ax'] * np.cos(a)[:, None] + EYE['up'] * np.sin(a)[:, None]) * r * 1.30; pe = f.snap(pe, 5)
    for sd in (1, -1): R.append((pe * A(sd, 1, 1), np.full(24, .125), .42, .0, .0, 1.0))
    return R

def seeds(f, v, q):
    tri = v[q]; ar = np.linalg.norm(np.cross(tri[:, 2] - tri[:, 0], tri[:, 3] - tri[:, 1]), axis=1); ce = tri.mean(1); nr = f.normal(ce); s = scale_size(ce, nr); dens = ar / (s * s); k = min(260000, int(26 * dens.sum())); pick = rng.choice(len(q), k, p=dens / dens.sum()); t = rng.random((k, 2)); T = tri[pick]
    c = (T[:, 0] * (1 - t[:, :1]) + T[:, 1] * t[:, :1]) * (1 - t[:, 1:]) + (T[:, 3] * (1 - t[:, :1]) + T[:, 2] * t[:, :1]) * t[:, 1:]; c = c[inside(c) < .5]; ALL = c.astype(F32); cn = f.normal(c); cs = scale_size(c, cn) * (.90 + .22 * rng.random(len(c)))
    P, S, K = [], [], []; alive = np.ones(len(c), bool)
    for pts, ss, th, ke, po, asp in rows(f):
        for p, s in zip(pts, ss):
            if P and np.min(np.linalg.norm(np.array(P) - p, axis=1) - .55 * np.array(S)) < .30 * s: continue
            P.append(p); S.append(s); K.append((th, ke, po, asp, 1)); alive &= np.linalg.norm(c - p, axis=1) > .80 * (s + cs)
    m = len(P); c, cn, cs = c[alive], cn[alive], cs[alive]; free = np.ones(len(c), bool); order = np.argsort(-cs + .25 * rng.random(len(c)))
    c, cs = c[order].astype(F32), cs[order].astype(F32); live = np.ones(len(c), bool); far = float(cs.max()) if len(c) else 0; tree = KDTree(len(c)); [tree.insert(x, i) for i, x in enumerate(c.tolist())]; tree.balance()
    for i, x in enumerate(c.tolist()):   # throw darts: keep a point, remove all later ones that are too near
        if not live[i]: continue
        for _, j, d in tree.find_range(x, .76 * (float(cs[i]) + far)):
            if j > i and d <= .76 * (cs[i] + cs[j]): live[j] = False
    c, cs = c[live], cs[live]
    P = np.vstack([np.array(P), c]); S = np.concatenate([S, cs]); K = np.vstack([np.array(K), np.zeros((len(c), 5))])
    for _ in range(4):   # let the small ones settle, so they lie in order like real scales
        tree = KDTree(len(P)); [tree.insert(x, i) for i, x in enumerate(P.tolist())]; tree.balance(); near = [tree.find_n(x, 6) for x in ALL.tolist()]; ix = np.array([[q[1] for q in n] for n in near]); own = ix[np.arange(len(ALL)), np.argmin(np.array([[q[2] for q in n] for n in near]) / S[ix], 1)]
        cnt = np.bincount(own, minlength=len(P)); ce = np.stack([np.bincount(own, ALL[:, i], len(P)) for i in range(3)], 1) / np.maximum(cnt, 1)[:, None]; mv = cnt > 3; mv[:m] = False; P[mv] = f.snap(ce[mv], 2)
    return P, S, K, m

def dress(f, v, q):
    """grows the scales: every outline is cut by its neighbours, the back edge lies over the next scale"""
    P, S, K, m = seeds(f, v, q); P = f.snap(P, 2); N = f.normal(P); D = flow(P, N); B = np.cross(N, D); n = len(P); e = eye_d(P); nd = nose_d(P)
    hollow = (e < 1.30) & (f.at(P + N * .0) < 9) & (np.linalg.norm(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - EYE['c'] - EYE['look'] * .5 * EYE['r'], axis=1) < 1.0 * EYE['r']); ghost = hollow | (nd < .47) | (inside(P) > .3) | (np.abs(P[:, 2] - lip(P[:, 1])) < .07) & (P[:, 1] < CORNER) | (P[:, 1] > YMAX) | (P[:, 2] < -.2)
    rnd = rng.random((n, 4)); free = K[:, 4] == 0; up = sm(.3, .9, N[:, 2]); K[free, 0] = (.15 + .05 * rnd[:, 0])[free]; K[free, 1] = (.20 + .25 * rnd[:, 1] * sm(1, 6, P[:, 1]))[free]; K[free, 2] = (.18 + .22 * sm(1.0, 7, P[:, 1]))[free]; K[free, 3] = 1.16 + .08 * rnd[free, 2]
    sc = scar(P); K[:, 0] *= 1 - .6 * sc; asp = K[:, 3]; NB = 16; th = np.arange(64) * TAU / 64; Rr = np.empty((n, 64))
    for a in range(0, n, 400):
        i = np.arange(a, min(n, a + 400)); d = P[None] - P[i][:, None]; L = np.linalg.norm(d, axis=2); L[np.arange(len(i)), i] = 99; L += 9 * ((N[i] @ N.T) < .15); j = np.argpartition(L / (S[None] + S[i][:, None]), NB, axis=1)[:, :NB]; dj = np.take_along_axis(d, j[..., None], 1); u = (dj * D[i][:, None]).sum(2) / asp[i][:, None]; w = (dj * B[i][:, None]).sum(2); l = np.maximum(np.hypot(u, w), 1e-6); true = np.linalg.norm(dj, axis=2); k = true / l; bis = l * np.minimum(k, 1.3) * S[i][:, None] / (S[i][:, None] + S[j])
        cs_ = (u / l)[..., None] * np.cos(th) + (w / l)[..., None] * np.sin(th); inv = np.maximum(cs_, 0) / bis[..., None]; Rr[i] = ((inv ** 9).sum(1) + (1 / (1.45 * S[i][:, None])) ** 9) ** (-1 / 9)
    P, S, K, N, D, B, Rr, rnd, sc, asp = [x[~ghost] for x in (P, S, K, N, D, B, Rr, rnd, sc, asp)]; n = len(P); say('scales', n, 'rows', m); W = weights_at(P, N)
    big = S > np.quantile(S, .80); small = S < np.quantile(S, .45)
    tone = skin_tone(P, N); tone = tone * (.80 + .40 * rnd[:, 3:4]); ember = (rnd[:, 1] > .93); tone[ember] = lerp(tone[ember], EMBER, .25)
    for grp, (ah, rh), (al, rl) in ((big, (44, 12) if not DRAFT else (28, 7), (15, (0, .5, .86, 1))), (small, (22, 7) if not DRAFT else (14, 4), (8, (0, .62, 1))), (~big & ~small, (32, 9) if not DRAFT else (20, 5), (11, (0, .6, 1)))):
        ix = np.nonzero(grp)[0]
        for pile, na, rho in ((HI, ah, np.concatenate([np.linspace(0, 1, rh) ** .72, [1.0, 1.02]])), (LO, al, np.array(rl + (1.0,)))):
            if pile is LO and not FINAL: continue
            if pile is LO and LOW_MIN: ix = ix[S[ix] > LOW_MIN]
            if not len(ix): continue
            plate(f, pile, ix, na, rho, P, S, K, N, D, B, Rr, rnd, sc, asp, tone, W, pile is HI)

def plate(f, pile, ix, na, rho, P, S, K, N, D, B, Rr, rnd, sc, asp, tone, W, hi):
    n = len(ix); th = np.arange(na) * TAU / na; R = Rr[ix][:, np.round(th / TAU * 64).astype(int) % 64]; s = S[ix][:, None]; ct, st = np.cos(th), np.sin(th); back = np.maximum(ct, 0)
    R = R * (1.0 + (.27 + K[ix][:, 2:3]) * back ** 3 * .9) * (1 - .10 * K[ix][:, 2:3] * np.abs(st) * back) * .985
    if hi or True:   # worn and chipped edges, the same in both piles
        e = np.stack([np.broadcast_to(ct * 1.7, R.shape), np.broadcast_to(st * 1.7, R.shape), np.broadcast_to(rnd[ix][:, :1] * 90, R.shape)], -1); R = R * (1 + .025 * noise3(e)) * (1 - .20 * (rnd[ix][:, 1:2] > .55) * sm(.45, .62, noise3(e, 1.9, 3)))
    nr = len(rho); m = nr - (1 if not hi else 2); r = rho[None, :, None] * np.ones((n, 1, na)); r[:, m:] = 1.0; u = r * R[:, None] * ct * asp[ix][:, None, None]; w = r * R[:, None] * st
    p = P[ix][:, None, None] + D[ix][:, None, None] * u[..., None] + B[ix][:, None, None] * w[..., None]; sh = p.shape; p = f.snap(p.reshape(-1, 3), 2); no = f.normal(p, .10); p = p.reshape(sh); no = no.reshape(sh); no = unit(no + .8 * N[ix][:, None, None])
    ss = s[:, :, None]; thick = K[ix][:, 0][:, None, None] * ss; ur = u / (ss * asp[ix][:, None, None]); wr = w / ss; keel = K[ix][:, 1][:, None, None]
    h = thick * (.62 + .38 * (1 - r ** 4)) + ss * .215 * (ur + .55) * (.6 + .6 * rnd[ix][:, 2][:, None, None]) + keel * ss * .30 * np.exp(-(wr / .17) ** 2) * sm(-1.0, .5, ur) * (1 - .55 * r ** 4)
    if hi: q = np.stack([ur, wr, np.broadcast_to(rnd[ix][:, 0][:, None, None] * 50, ur.shape)], -1); h = h + ss * (.013 * np.sin(r * 34 + 3 * noise3(q, 2.0)) * sm(.25, .6, r) * (1 - sm(.93, 1, r)) + .014 * noise3(q, 2.4, 2) + .008 * noise3(q, 8, 4)); 
    h[:, m:] = -.03 if not hi else np.array([-.0, -.05])[None, :, None]
    if hi: h[:, m] = h[:, m - 1] * .55
    ps = p.reshape(-1, 3); g = scar(ps).reshape(h.shape) if sc[ix].max() > .001 else np.zeros_like(h); h = h * (1 - .55 * g) - .05 * g; p = p + no * h[..., None]
    # colour: dark root, own tint, worn bright rim at the back
    c = np.broadcast_to(tone[ix][:, None, None], sh) * (.62 + .48 * sm(-1.0, .6, ur))[..., None]; rim = sm(.80, .98, r) * sm(-.35, .7, ur) * (.45 + .55 * noise3(np.stack([ur, wr, np.broadcast_to(rnd[ix][:, 3][:, None, None] * 70, ur.shape)], -1), 2.5)); c = mixc(c, tone[ix][:, None, None] * 1.1 + RIM * .55, np.clip(rim, 0, 1) * .75); c = mixc(c, RIM * .8, np.clip(keel * 1.0 * np.exp(-(wr / .10) ** 2) * sm(-.3, .8, ur), 0, .55))
    c = c.copy(); c[:, m:] *= .45; c = mixc(c, A(.46, .25, .19), .75 * g); rg = .46 + .18 * rnd[ix][:, 2][:, None, None] - .10 * rim
    i = np.arange(n)[:, None, None] * (nr * na) + (np.arange(nr - 1)[None, :, None] * na) + np.arange(na)[None, None]; jn = (np.arange(na) + 1) % na; j = np.arange(n)[:, None, None] * (nr * na) + (np.arange(nr - 1)[None, :, None] * na) + jn[None, None]
    fq = np.stack([i, i + na, j + na, j], -1)[:, 1:].reshape(-1, 4); ft = np.stack([i[:, 0], i[:, 0] + na, j[:, 0] + na], -1).reshape(-1, 3)
    uv = np.stack([u, w], -1).reshape(-1, 2) if not hi else None; isl = None
    if not hi: uv = uv.reshape(n, nr, na, 2); uv[:, -1] *= 1.22; uv = np.concatenate([uv.reshape(-1, 2), np.repeat(ix, nr * na)[:, None]], 1)
    pile.add(p.reshape(-1, 3), [fq, ft], c.reshape(-1, 3), np.broadcast_to(rg, h.shape).reshape(-1), .10, np.stack([ur * .9, wr * 3.2, np.broadcast_to(rnd[ix][:, 0][:, None, None] * 60, ur.shape)], -1).reshape(-1, 3), {k: np.repeat(x[ix], nr * na) for k, x in W.items()}, uv=uv if not hi else None)

# ------------------------------------------------------------------ tubes: horns, spikes, teeth, wax, gold
def grid_faces(k, n, o=0): i = (np.arange(k - 1)[:, None] * n + np.arange(n)[None]); j = (np.arange(k - 1)[:, None] * n + (np.arange(n) + 1)[None] % n); return np.stack([i, j, j + n, i + n], -1).reshape(-1, 4) + o
def outward(v, f, c):
    """turns faces so that they look away from c"""
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); return f if (n * (v[f[:, 0]] - c)).sum() > 0 else f[:, ::-1]
def frames(P, up=None):
    d = np.gradient(P, axis=0); d = unit(d); x = np.empty_like(P); a = np.cross(d[0], A(0, 0, 1) if up is None else up); a = a if np.linalg.norm(a) > .05 else np.cross(d[0], A(1, 0, 0)); x[0] = unit(a)
    for i in range(1, len(P)): x[i] = unit(x[i - 1] - d[i] * (x[i - 1] @ d[i]))
    return d, x, np.cross(d, x)
def tube(pts, rad, shape, col, rough, w, lo=(16, 10), hi=(120, 48), metal=0.0, flat=1.0, up=None, moss=1.0, st=(2, 1), sub=16, mat=0):
    """shape(t, a, seed-free) -> push outward as part of the radius; the high and the low mesh follow the same function. Ends closed by a point."""
    P0, R0 = smooth_line(pts, rad, sub); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P0, axis=0), axis=1))]); total = L[-1]; L /= total
    for pile, (k, n) in ((HI, hi), (LO, lo)):
        if pile is LO and not FINAL: continue
        if DRAFT: k, n = max(12, k // 2), max(10, n // 2)
        t = np.linspace(0, 1, k); P = np.stack([np.interp(t, L, P0[:, i]) for i in range(3)], 1); R = np.interp(t, L, R0); d, x, y = frames(P, up); a = np.arange(n) * TAU / n; tt, aa = np.meshgrid(t, a, indexing='ij'); g = 1 + (shape(tt, aa) if shape else np.zeros_like(tt))
        q = P[:, None] + (x[:, None] * np.cos(aa)[..., None] + y[:, None] * np.sin(aa)[..., None] * flat) * (R[:, None] * g)[..., None]; v = np.vstack([q.reshape(-1, 3), P[:1] - d[:1] * R[0] * .1, P[-1:] + d[-1:] * R[-1] * .5]); f4 = grid_faces(k, n); i = np.arange(n); j = (i + 1) % n; e0, e1 = len(v) - 2, len(v) - 1; f3 = np.vstack([np.stack([np.full(n, e0), j, i], 1), np.stack([np.full(n, e1), (k - 1) * n + i, (k - 1) * n + j], 1)])
        cc = np.vstack([col(tt.ravel(), aa.ravel(), g.ravel()), col(A(0), A(0), A(1)), col(A(1), A(0), A(1))]); s = np.stack([tt.ravel() * total * st[0], np.cos(aa).ravel() * R[:, None].repeat(n, 1).ravel() * 3 * st[1], np.sin(aa).ravel() * R[:, None].repeat(n, 1).ravel() * 3 * st[1]], 1); s = np.vstack([s, s[:1], s[-1:]]) + P0[0] * 3
        pile.add(v, [f4, f3], cc, rough, metal, s, ({b: np.full(len(v), z) for b, z in w.items()} if isinstance(w, dict) else w(v)), mat=mat, moss=moss)
    return P0, R0
def along(P, t): L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); return A(*[np.interp(t * L[-1], L, P[:, i]) for i in range(3)])
def horn_shape(seed, rings=26, ridge=.085, chip=.16):
    def g(t, a):
        q = np.stack([t * 9, np.cos(a) * 1.3, np.sin(a) * 1.3], -1); ph = t ** .85 * rings + .55 * noise3(q, .8, seed) + .25 * np.cos(a); r = ph - np.floor(ph); out = ridge * (r ** 2.2 - .35) * (1 - sm(.62, .92, t)); out = out + .05 * noise3(q, 1.2, seed + 3) + .02 * np.sin(a * 9 + 3 * noise3(q, 1, seed + 8)); return out - chip * sm(.38, .62, noise3(q * A(1.0, 1, 1), 1.05, seed + 5))
    return g
def horn_col(seed, tip=1.0):
    def c(t, a, g): q = np.stack([t * 9, np.cos(a) * 1.3, np.sin(a) * 1.3], -1); b = mixc(np.broadcast_to(HORN0, (len(t), 3)), HORN1, np.clip(sm(.25, 1.0, t) * tip * .85 + .22 * noise3(q, 1.5, seed), 0, 1)); b = b * (.35 + .65 * sm(.90, 1.06, g))[:, None]; return mixc(b, A(.55, .45, .32), .5 * sm(.35, .6, noise3(q, 1.05, seed + 5)))
    return c
HEADW = dict(head=1.0)

def horns(f):
    out = {}
    for sd in (1, -1):
        s = A(sd, 1, 1); full = sd > 0
        main = [A(1.85, 9.9, 5.7), A(2.35, 10.7, 6.9), A(3.2, 11.9, 8.2), A(4.3, 13.4, 9.2), A(5.1, 15.0, 9.9), A(5.4, 16.4, 11.0), A(5.1, 17.3, 12.6)]; r = [1.0, .95, .84, .68, .48, .27, .05]
        if not full: main = main[:5] + [A(5.3, 15.7, 10.35)]; r = r[:5] + [.36]                      # the right horn broke long ago
        P, R = tube([p * s for p in main], r, horn_shape(3 + sd, 30 if full else 26), horn_col(3 + sd, 1 if full else .6), .48, HEADW, (54, 18), (420, 112), st=(.6, 2)); out[sd] = (P, R)
        for i, (a, b, c, d, w) in enumerate((((3.2, 10.9, 5.1), (4.0, 12.2, 5.6), (4.9, 13.9, 5.8), (5.6, 15.4, 6.5), .52), ((3.6, 11.4, 3.9), (4.5, 12.4, 4.0), (5.3, 13.6, 4.0), (5.9, 14.8, 4.4), .42), ((3.7, 11.3, 2.7), (4.4, 12.1, 2.5), (5.0, 13.1, 2.4), (5.4, 14.0, 2.6), .34), ((3.3, 10.6, 1.4), (4.0, 11.4, 1.1), (4.5, 12.2, 1.0), (4.8, 12.9, 1.1), .26))):
            tube([A(*q) * s for q in (a, b, c, d)], [w, w * .85, w * .52, w * .06], horn_shape(20 + i * 3 + sd, 13, .09), horn_col(9 + i), .5, HEADW if i < 2 else (lambda v: weights_at(v)), (18, 10), (150, 56), st=(.8, 2))
        # brow horns: small to large over the eye
        for i, (y, L, w) in enumerate(((6.9, .55, .17), (7.6, .85, .23), (8.45, 1.25, .30), (9.4, 1.0, .27))):
            x = np.interp(y, (6.9, 7.7, 9, 10.6), (2.15, 2.55, 3.05, 3.1)); b = f.snap(A(x, y, np.interp(y, (6.9, 7.7, 9), (5.3, 6.1, 6.8)))[None], 6)[0]; n = f.normal(b[None], .25)[0]; d = unit(A(.28, .75, .62) + n * .5); q = [b - n * .22, b + d * L * .45, b + d * L * .8 + A(.02, .10, .12) * L, b + d * L * 1.05 + A(0, .25, .32) * L]
            tube([p * s for p in q], [w * 1.15, w * .85, w * .45, w * .07], horn_shape(40 + i + 7 * sd, 7, .09), horn_col(4 + i), .5, HEADW, (9, 8), (80, 40), st=(1, 2))
        # beard: spikes along the lower jaw, swept back and out
        for i, y in enumerate((1.3, 2.3, 3.5, 4.8, 6.2, 7.6, 9.0)):
            L = .55 + .10 * i + .12 * (i % 2); w = .15 + .016 * i; b = f.snap(A(np.interp(y, (1, 2, 5, 7, 9), (1.4, 1.7, 1.9, 2.6, 3.5)), y, .42 + .04 * i)[None], 6)[0]; d = unit(A(.62, .80, -.05)); q = [b - A(.2, .1, 0), b + d * L * .5, b + d * L + A(0, .25, .16) * L]
            tube([p * s for p in q], [w * 1.2, w * .8, w * .08], horn_shape(60 + i + 9 * sd, 5, .09), horn_col(5 + i), .52, lambda v: weights_at(v), (7, 7), (60, 32), st=(1, 2))
    # crest: spines in the middle, from the crown over the neck; and one low horn on the nose
    for i, y in enumerate((8.9, 9.9, 11.0, 12.2, 13.5, 14.9, 16.4, 18.0)):
        L = (.7, 1.0, 1.35, 1.6, 1.75, 1.8, 1.7, 1.5)[i]; b = f.snap(A(0, y, 6.3)[None], 6)[0]; q = [b - A(0, 0, .25), b + A(0, .42, .55) * L, b + A(0, .95, .85) * L, b + A(0, 1.35, .95) * L]; tube(q, [.36 + .02 * i, .28 + .02 * i, .15, .02], horn_shape(80 + i, 8, .07), horn_col(6 + i), .5, lambda v: weights_at(v), (10, 9), (90, 44), flat=1.7, up=A(0, 0, 1), st=(1, 2))
    b = f.snap(A(0, 1.35, 3.9)[None], 6)[0]; tube([b - A(0, .1, .3), b + A(0, .12, .35), b + A(0, .42, .62), b + A(0, .8, .78)], [.42, .30, .16, .02], horn_shape(95, 8, .08), horn_col(2), .45, HEADW, (12, 12), (110, 56), flat=1.0, st=(1, 2))
    return out

def teeth(f):
    def one(b, d, bend, L, w, wd, broken=False, seed=0, gold=False, root=None):
        q = [b - d * L * .28, b + d * L * .25, b + d * L * .65 + bend * L * .5, b + d * L + bend * L]; r = [w * .92, w, w * .62, w * .06]
        if broken: q = q[:3]; r = [w * .92, w, w * .72]
        if root is not None: q[0] = b - d * L * .10 + root; r[0] = w * .7
        def sh(t, a): z = np.stack([t * 5, np.cos(a), np.sin(a)], -1); return .05 * noise3(z, 1.7, seed) + .02 * np.sin(a * 7 + seed) - .14 * sm(.42, .6, noise3(z, 1.5, seed + 2)) * (t > .4)
        def cl(t, a, g): z = np.stack([t * 6, np.cos(a), np.sin(a)], -1); return (mixc(mixc(np.broadcast_to(TOOTH, (len(t), 3)), A(.30, .17, .075), np.clip(sm(.55, .18, t) + .35 * noise3(z, 2, seed), 0, 1)), A(.12, .06, .03), .7 * sm(.35, .6, noise3(z * A(.4, 3, 3), 1.6, seed + 6)))) if not gold else np.broadcast_to(GOLD, (len(t), 3))
        tube(q, r, sh, cl, .28, wd, (9, 8), (44, 28), metal=1.0 if gold else 0.0, moss=0, st=(1, 3)); g = np.linspace(0, TAU, 9)[:-1]; e = unit(np.cross(d, A(0, 1, .1))); h = np.cross(d, e); c = b - d * .09 if root is None else b + root * .9 - d * .02
        tube([c + (e * math.cos(x) + h * math.sin(x)) * w * 1.02 for x in np.append(g, g[0])], w * .32, lambda t, a: .15 * np.sin(t * TAU * 3 + seed), lambda t, a, g: np.broadcast_to(GUM, (len(t), 3)), .22, wd, (9, 4), (40, 14), moss=0)
    def rooted(b, L, w):   # how far a point over an upper tooth must go inwards until it is under the lip: the fang stays outside, its root bends in
        k = 0.
        while k < .45 and b[0] - k > .1 and f.at(b[None] + A(-k, 0, L * .10), f.pre)[0] > -w * .8: k += .02
        return k
    # upper row hangs outside the lower lip; lower row stands inside and shows where the snout is narrow
    U = [(.42, .75), (.95, .95), (1.55, .62), (2.15, 1.15), (2.75, .85), (3.95, .50), (4.55, .66), (5.1, .95), (5.65, .7), (6.15, .85), (6.65, .55), (7.1, .62), (7.55, .42), (7.95, .36)]; Lw = [(.75, .6), (1.25, .8), (1.85, .5), (2.45, .62), (3.35, .95), (4.25, .8), (4.85, .5), (5.4, .62), (5.95, .5), (6.45, .56), (6.95, .42), (7.45, .36)]
    r2 = random.Random(4)
    for sd in (1, -1):
        s = A(sd, 1, 1)
        for i, (y, L) in enumerate(U):
            y += r2.uniform(-.07, .07); L *= r2.uniform(.85, 1.15); x = max(.2, SKULL(y)[0] - .19 + TOOTH_OUT - (.26 if y < 1 else 0)); n = unit(A(.9, -.35 if y < 2 else -.05, 0)); b = A(x, y, lip(y) + .05); k = rooted(b, L, .085 + .115 * L) if ROOTED else 0; b = b - A(min(k * .35, .08), 0, .05 if k > .1 else 0); one(b * s, unit(A(.16 * n[0], .5 * n[1] * .4, -1)) * s, A(-.04, .20, .02) * s, L, .085 + .115 * L, HEADW, broken=(sd, i) in ((-1, 3), (1, 8)), seed=i + 20 * sd, gold=(sd, i) == (1, 4), root=A(-k, 0, 0) * s if ROOTED else None)
        for i, (y, L) in enumerate(Lw):
            y += r2.uniform(-.07, .07); L *= r2.uniform(.85, 1.15); x = max(.15, JAW(y)[0] + TOOTH_OUT - (.30 if L < .9 or ROOTED else .02 + TOOTH_OUT)); b = A(x, y, lip(y) - .06); one(b * s, unit(A(.12 if L < .9 or ROOTED else .42, -.05, 1)) * s, A(.02, .16, -.02) * s, L, .08 + .11 * L, dict(jaw=1.0), broken=(sd, i) == (1, 6), seed=i + 50 * sd)

def tongue():
    zf = lambda y: lip(y) - .52 + .16 * np.sin(np.clip((y - 1.6) / 8, 0, 1) * math.pi); ys = np.linspace(1.55, 10.4, 12); w = np.interp(ys, (1.55, 2.0, 3.5, 6, 9, 10.4), (.22, .52, .78, .95, 1.1, 1.0)) * TONGUE
    def sh(t, a): z = np.stack([t * 22, np.cos(a) * 2.2, np.sin(a) * 2.2], -1); up = np.maximum(np.sin(a), 0); return -.16 * np.exp(-(np.cos(a) / .13) ** 2) * up + .05 * noise3(z, 1.5) + .03 * noise3(z, 5, 2)
    tube([(0, y, float(zf(y))) for y in ys], w, sh, lambda t, a, g: mixc(np.broadcast_to(A(.30, .075, .07), (len(t), 3)), A(.10, .03, .035), sm(.3, 1, t)) * (.6 + .4 * sm(.85, 1.0, g))[:, None], .24, lambda v: dict(tongue=sm(8.8, 6.5, v[:, 1]), jaw=1 - sm(8.8, 6.5, v[:, 1])), (26, 14), (180, 72), flat=.30, up=A(0, 0, 1), moss=0, st=(3, 2))
    # the fire he keeps: a glowing wall deep in the throat
    a = np.linspace(0, TAU, 25)[:-1]; v = np.vstack([np.stack([np.cos(a) * 1.15 * TONGUE, np.full(24, 10.95), 3.12 + np.sin(a) * .62], 1), [(0, 11.25, 3.12)]]); i = np.arange(24); fc = np.stack([np.full(24, 24), (i + 1) % 24, i], 1)
    for pile in (HI, LO): pile.add(v, fc, A(1, .35, .06), .5, 0, mat=2, w=weights_at(v), moss=0)

# ------------------------------------------------------------------ eyes and lids
LID_UP = dict(open=17, back=158, turn=40); LID_LOW = dict(open=-34, back=-150, turn=-17)
def lids():
    for sd, tag in ((1, 'l'), (-1, 'r')):
        s = A(sd, 1, 1); c, r, L, U, X = EYE['c'], EYE['r'], EYE['look'], EYE['up'], EYE['ax']
        def patch(R, a0, a1, bone, lo, hi, fold, seed):
            for pile, (nu, nv) in ((HI, hi), (LO, lo)):
                if pile is LO and not FINAL: continue
                u = np.linspace(-1, 1, nu); t = np.linspace(-.045, 1, nv) if pile is HI else np.concatenate([[-.045, 0, .035], np.linspace(.12, 1, nv - 3)]); uu, tt = np.meshgrid(u, t, indexing='ij'); la = np.radians(uu * 86); sg = 1 if a1 > a0 else -1; ph = np.radians(a0 + (a1 - a0) * np.maximum(tt, 0) + sg * (0 if bone.startswith('fix') else 5 * uu ** 2))
                q = np.stack([uu * 3, tt * 5, np.full_like(uu, seed)], -1); k = np.maximum(tt, 0); bump = .040 * np.exp(-((k - .035) / .03) ** 2) + fold * (np.abs(np.sin(k * 15 + .9 * noise3(q, .8) + uu * uu * 2)) ** .7 - .5) * sm(.05, .14, k) * (1 - uu ** 6); fine = .012 * noise3(q, 7, 3) + .010 * noise3(q * A(3, 1, 1), 5, 5) if pile is HI else 0
                RR = r * (R + bump + fine); RR = np.where(tt < 0, r * 1.012, RR); p = c + (X * np.sin(la)[..., None] + (L * np.cos(ph)[..., None] + U * np.sin(ph)[..., None]) * np.cos(la)[..., None]) * RR[..., None]; p = p.reshape(-1, 3) * s
                fc = (np.arange(nu - 1)[:, None] * nv + np.arange(nv - 1)[None]).reshape(-1); fq = np.stack([fc, fc + 1, fc + nv + 1, fc + nv], 1); fq = outward(p, fq, c * s)
                co = mixc(np.broadcast_to(A(.20, .085, .045), uu.shape + (3,)), A(.055, .035, .032), sm(-.02, .02, bump - .02) * 0 + (1 - sm(-.03, .03, bump + .4 * fine)) * .8); co = mixc(co, A(.34, .13, .08), np.exp(-((k - .02) / .035) ** 2) * .8); w = {bone: 1.0} if not bone.startswith('fix') else dict(head=1.0)
                pile.add(p, fq, co.reshape(-1, 3), np.where(k < .05, .25, .55).ravel(), 0, q.reshape(-1, 3) * 1.5, {b: np.full(len(p), z) for b, z in w.items()}, moss=.25)
        global PART
        PART = 3; patch(1.050, LID_UP['open'], LID_UP['back'], 'lid_up_' + tag, (15, 12), (120, 110), .050, 1); PART = 4; patch(1.045, LID_LOW['open'], LID_LOW['back'], 'lid_low_' + tag, (15, 10), (120, 90), .045, 2)
        PART = 5; patch(1.135, 60, 130, 'fix' + tag, (15, 8), (120, 70), .040, 3)
        PART = 7
        for e in (1, -1):   # skin in both corners of the eye, so no dark gap is left
            for pile, (na, nt) in ((HI, (96, 40)), (LO, (18, 5))):
                if pile is LO and not FINAL: continue
                tt, aa = np.meshgrid(np.linspace(.02, 1, nt), np.arange(na) * TAU / na, indexing='ij'); th = np.radians(33 if e < 0 else 30) * tt; RR = r * np.where(tt > .98, 1.0, 1.032 + .014 * np.exp(-((tt - .90) / .07) ** 2) + .012 * np.sin(tt * 26 + np.sin(aa * 5)) * (tt < .8)); p = (c + (X * e * np.cos(th)[..., None] + (L * np.cos(aa)[..., None] + U * np.sin(aa)[..., None]) * np.sin(th)[..., None]) * RR[..., None]).reshape(-1, 3) * s
                co = mixc(np.broadcast_to(A(.20, .075, .045), (len(p), 3)), A(.30, .075, .055), sm(.7, .95, tt).ravel()); pile.add(p, outward(p, grid_faces(nt, na), c * s), co, .28, 0, p * 3, dict(head=np.ones(len(p))), moss=0)
        # the ball itself: the picture is laid on from the front, so the iris is round
        for pile in (HI, LO):
            if pile is LO and not FINAL: continue
            nu, nv = (48, 32) if pile is HI else (28, 18); la, lo_ = np.meshgrid(np.linspace(0, math.pi, nv), np.arange(nu) * TAU / nu, indexing='ij'); d = L * np.cos(la)[..., None] + (X * np.cos(lo_)[..., None] + U * np.sin(lo_)[..., None]) * np.sin(la)[..., None]; v = (c + d * (r * (1 + .035 * np.exp(-(la / .5) ** 2)))[..., None]).reshape(-1, 3) * s; fq = outward(v, grid_faces(nv, nu), c * s)
            uv = np.stack([.5 + .5 * np.sin(np.minimum(la, 1.5)) * np.cos(lo_), .5 + .5 * np.sin(np.minimum(la, 1.5)) * np.sin(lo_)], -1).reshape(-1, 2); pile.add(v, fq, A(1, .5, .1), .1, 0, np.concatenate([uv, uv[:, :1] * 0], 1), {'eye_' + tag: np.ones(len(v))}, mat=1, moss=0, uv=np.concatenate([uv, np.full((len(uv), 1), -9)], 1))

def iris(size=1024):
    """amber eye: slit pupil, fibres like fire, dark ring"""
    y, x = np.mgrid[0:size, 0:size]; x = (x + .5) / size * 2 - 1; y = (y + .5) / size * 2 - 1; r = np.hypot(x, y); a = np.arctan2(y, x); R = .90; k = r / R; q = np.stack([np.cos(a) * 9, np.sin(a) * 9, r * 1.6], -1); fib = noise3(q, 1.3) * .5 + noise3(q, 3.1, 2) * .5; q2 = np.stack([x * 4, y * 4, 0 * x], -1); blot = fbm(q2, 1.4, 4, 3)
    slit = np.abs(x) / (.115 * np.sqrt(np.maximum(1 - (y / .80) ** 2, 1e-4)) + .004 + .006 * noise3(np.stack([y * 14, x * 0, x * 0], -1))); pupil = 1 - sm(.85, 1.12, np.where(np.abs(y) > .80, 9, slit)); glow = np.exp(-np.maximum(slit - 1, 0) * .33) * (np.abs(y) < .8)
    c = mixc(np.broadcast_to(A(.42, .085, .006), x.shape + (3,)), A(.82, .25, .014), np.clip(sm(1.0, .25, k) + .75 * fib + .25 * blot, 0, 1)); c = mixc(c, A(1, .50, .06), np.clip(glow * .45 + .3 * np.maximum(fib, 0) * glow, 0, 1)); c = mixc(c, A(.16, .02, .004), .85 * sm(.78, .99, k + .04 * fib)); white = mixc(np.broadcast_to(A(.20, .08, .03), c.shape), A(.12, .02, .01), np.clip(sm(.35, .6, 1 - np.abs(noise3(np.stack([x * 3 + noise3(q2, 2), y * 3, x * 0], -1), 2.2, 7)) * 2.2) + sm(.9, 1.0, r) * .7, 0, 1)); c = mixc(c, white, sm(.98, 1.03, k)); c = c * (1 - .995 * pupil[..., None])
    im = bpy.data.images.new('dragon_head_Eye', size, size); c = np.clip(c, 0, 1) ** (1 / 2.2); im.pixels.foreach_set(np.concatenate([c, np.ones((size, size, 1))], -1).astype(F32).ravel()); os.makedirs(OUT if FINAL else PICS, exist_ok=True); im.filepath_raw = os.path.join(OUT if FINAL else PICS, 'dragon_head_Eye.png'); im.file_format = 'PNG'; im.save(); return im

# ------------------------------------------------------------------ candles, wax and gold: gifts of the people who came to talk to him
CANDLES = []
def gifts(f, H):
    r2 = random.Random(8); waxc = lambda t, a, g: mixc(np.broadcast_to(WAX, (len(t), 3)), A(.50, .34, .17), np.clip(.5 + .5 * noise3(np.stack([t * 5, np.cos(a), np.sin(a)], -1), 1.6), 0, 1) * .6)
    def candle(b, h, w, wd=HEADW):
        tube([b - A(0, 0, .12), b + A(0, 0, h * .5), b + A(0, 0, h * .95), b + A(0, 0, h)], [w * 1.25, w, w * .96, w * .6], lambda t, a: .11 * noise3(np.stack([t * 1.5, np.cos(a) * 1.6, np.sin(a) * 1.6], -1), 1.3, h * 9) + .10 * sm(.72, .85, t) * (1 - sm(.93, 1, t)), waxc, .38, wd, (5, 9), (40, 32), moss=0, up=A(1, 0, 0)); tube([b + A(0, 0, h - .02), b + A(.015, .02, h + .12)], .016, None, lambda t, a, g: np.broadcast_to(A(.01, .01, .01), (len(t), 3)), .9, wd, (2, 4), (6, 8), moss=0, up=A(1, 0, 0)); CANDLES.append(tuple(round(float(x), 2) for x in b + A(.015, .02, h + .14)))
    def drip(P, R, t, side, L, w):
        """wax runs from the top of the horn around its side and hangs in a drop"""
        p, r, d = along(P, t), np.interp(t, np.linspace(0, 1, len(R)), R), unit(along(P, min(1, t + .02)) - along(P, t - .02)); up = unit(A(0, 0, 1) - d * d[2]); sx = np.cross(d, up) * side; an = np.linspace(0, min(2.5, L), 9); q = [p + (up * math.cos(x) + sx * math.sin(x)) * r * (1.0 - .02 * x) + d * .05 * math.sin(3 * x + t * 40) for x in an]; q.append(q[-1] - A(0, 0, .22 + w)); q.append(q[-1] - A(0, 0, w * .9))
        tube(q, [w * 1.7, w * 1.5, w * 1.2, w, w * .9, w * .85, w * .8, w * .85, w, w * 1.15, w * .4], None, waxc, .36, HEADW, (9, 6), (60, 20), moss=0)
    for sd, spots in ((1, (.17, .235, .30, .47)), (-1, (.20, .27, .42, .50))):
        P, R = H[sd]
        for i, t in enumerate(spots):
            p, r = along(P, t), np.interp(t, np.linspace(0, 1, len(R)), R); d = unit(along(P, t + .02) - along(P, t - .02)); up = unit(A(0, 0, 1) - d * d[2]); b = p + up * r * .95; candle(b, (.55, .85, .4, .65)[i] * r2.uniform(.85, 1.2), .15 + .05 * (i % 2))
            f_ = [b + (d * math.cos(x) + np.cross(d, up) * math.sin(x)) * .30 - up * .10 for x in np.linspace(0, TAU, 7)]; tube(f_, .15, lambda t, a: .3 * np.sin(t * 25), waxc, .36, HEADW, (9, 5), (50, 16), moss=0)
            for j in range(5): drip(P, R, t + r2.uniform(-.045, .045), r2.choice((1, -1)), r2.uniform(.6, 2.6), r2.uniform(.03, .10))
    for x, y, h, w in ((.62, 9.75, .5, .17), (.98, 10.05, .85, .2), (.55, 10.35, .35, .15), (-.75, 10.1, .6, .18), (-1.1, 9.8, .35, .15), (.55, 2.35, .30, .13), (.80, 2.62, .5, .15)):   # some stand on his crown and one pair on the snout
        b = f.snap(A(abs(x), y, 6.4 if y > 5 else 3.7)[None], 6)[0] * A(1 if x > 0 else -1, 1, 1); b[2] += .12; candle(b, h, w); tube([b + A(math.cos(q) * w * 1.7, math.sin(q) * w * 1.7, -.07) for q in np.linspace(0, TAU, 8)], w * .95, lambda t, a: .25 * np.sin(t * 30), waxc, .36, HEADW, (9, 5), (50, 16), moss=0)
        for j in range(3): q = r2.uniform(0, TAU); g = np.array([b + A(math.cos(q), math.sin(q), 0) * w * (1.2 + k * .9) for k in range(5)]); g[:, 0] = np.abs(g[:, 0]); g = f.snap(g, 5) + f.normal(g) * .08; g[:, 0] *= 1 if x > 0 else -1; tube(g, [.09, .08, .07, .07, .09], None, waxc, .36, HEADW, (6, 5), (40, 14), moss=0)
    gold = lambda t, a, g: mixc(np.broadcast_to(GOLD, (len(t), 3)), A(.10, .055, .025), np.clip(1 - sm(.93, 1.03, g) + .3 * np.maximum(0, noise3(np.stack([t * 6, np.cos(a) * 3, np.sin(a) * 3], -1), 2)), 0, 1))
    def band(P, R, t, wide, eng=14):
        p, r, d = along(P, t), np.interp(t, np.linspace(0, 1, len(R)), R), unit(along(P, min(1, t + .01)) - along(P, t - .01)); w = wide / 2
        def sh(tt, a): k = np.abs(tt - .5) * 2; return .10 * sm(.70, .80, k) * (1 - sm(.93, 1, k)) + .055 * (np.abs(np.sin(a * eng / 2)) > np.abs(tt - .5) * 3.2) * (k < .6) - .25 * sm(.94, 1, k)
        tube([p - d * w, p - d * w * .33, p + d * w * .33, p + d * w], [r * 1.10] * 4, sh, gold, .34, HEADW, (12, 20), (90, 180), metal=1.0, moss=.35)
    band(*H[1], .385, .50); band(*H[1], .60, .30, 10); band(*H[1], .665, .16, 8); band(*H[-1], .34, .34, 12); band(*H[-1], .62, .46, 14)
    # a big ring through the brow roll on his right side
    c = EYE['c'] + EYE['ax'] * 1.55 + EYE['up'] * .55 + EYE['look'] * .62; q = [(c + (EYE['ax'] * math.cos(x) * .0 + unit(EYE['look']) * math.cos(x) + unit(A(0, 0, 1)) * math.sin(x)) * .34) * A(-1, 1, 1) for x in np.linspace(0, TAU, 17)]; tube(q, .06, lambda t, a: .06 * np.sin(t * 90), gold, .3, HEADW, (18, 6), (90, 18), metal=1.0, moss=0)

# ------------------------------------------------------------------ one clever material: reads the colours of the points, adds grain, cracks, dust and moss
def hide():
    m = bpy.data.materials.new('High'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']
    def N(t, **k):
        x = n.new('ShaderNode' + t)
        for a, v in k.items(): setattr(x, a, v)
        return x
    def at(name, i): x = N('Attribute'); x.attribute_name = name; return x.outputs[i]
    def tex(vec, scale, det=5, kind='TexNoise', out=0): x = N(kind); x.inputs['Scale'].default_value = scale; (l.new(vec, x.inputs['Vector']) if vec else None); ('Detail' in x.inputs) and setattr(x.inputs['Detail'], 'default_value', det); return x.outputs[out]
    def rmp(s, a, b_, lo=0., hi=1.): x = N('MapRange'); x.interpolation_type = 'SMOOTHSTEP'; l.new(s, x.inputs[0]); [setattr(x.inputs[i], 'default_value', v) for i, v in ((1, a), (2, b_), (3, lo), (4, hi))]; return x.outputs[0]
    def mth(op, a, b_): x = N('Math', operation=op); [l.new(q, x.inputs[i]) if not isinstance(q, (int, float)) else setattr(x.inputs[i], 'default_value', q) for i, q in enumerate((a, b_))]; return x.outputs[0]
    def mix(a, b_, f, mode='MIX'):
        x = N('Mix', data_type='RGBA', blend_type=mode); l.new(a, x.inputs[6]); (l.new(b_, x.inputs[7]) if not isinstance(b_, tuple) else setattr(x.inputs[7], 'default_value', (*b_, 1))); (l.new(f, x.inputs[0]) if not isinstance(f, float) else setattr(x.inputs[0], 'default_value', f)); return x.outputs[2]
    st, moss = at('st', 1), at('moss', 2); pos = N('NewGeometry'); P, pt = pos.outputs['Position'], pos.outputs['Pointiness']; sep = N('SeparateXYZ'); l.new(pos.outputs['Normal'], sep.inputs[0]); up = sep.outputs[2]
    streak = tex(st, 2.2, 5); grain = tex(P, 14, 8); big = tex(P, .9, 5); peb = tex(P, 11, kind='TexVoronoi')
    c = at('col', 1); c = mix(c, streak, .34, 'OVERLAY'); c = mix(c, grain, .45, 'OVERLAY'); cav = rmp(pt, .485, .40); c = mix(c, (.010, .008, .008), mth('MULTIPLY', cav, .75)); edge = rmp(pt, .525, .60); c = mix(c, (.50, .33, .19), mth('MULTIPLY', edge, mth('MULTIPLY', .42, rmp(grain, .4, .62))))
    flat = rmp(up, .15, .85); low = rmp(pt, .515, .46); dust = mth('MULTIPLY', mth('MULTIPLY', flat, rmp(tex(P, 2.6, 8), .46, .66)), moss); c = mix(c, (.30, .27, .235), mth('MULTIPLY', dust, .40))
    ms = mth('MULTIPLY', mth('MULTIPLY', rmp(up, -.05, .5), rmp(big, .50, .60)), mth('MULTIPLY', rmp(tex(P, 6, 8), .42, .58), moss)); ms = mth('MULTIPLY', ms, mth('ADD', mth('MULTIPLY', low, .75), .25)); c = mix(c, mix(tex(P, 30, 4, out='Color') if False else at('col', 1), (.085, .125, .028), .93), ms); l.new(c, b.inputs['Base Color'])
    ro = mth('ADD', at('rough', 2), mth('MULTIPLY', mth('SUBTRACT', grain, .5), .5)); ro = mth('MAXIMUM', ro, mth('MULTIPLY', mth('MAXIMUM', dust, ms), .92)); l.new(ro, b.inputs['Roughness']); me = mth('MULTIPLY', at('metal', 2), rmp(mth('MAXIMUM', dust, ms), .6, .2)); l.new(me, b.inputs['Metallic'])
    h = mth('ADD', mth('MULTIPLY', streak, .010), mth('ADD', mth('MULTIPLY', grain, .007), mth('MULTIPLY', peb, mth('MULTIPLY', rmp(at('rough', 2), .57, .61), .022)))); h = mth('ADD', h, mth('MULTIPLY', ms, .05)); bu = N('Bump'); bu.inputs['Strength'].default_value = .8; bu.inputs['Distance'].default_value = 1.0; l.new(h, bu.inputs['Height']); l.new(bu.outputs[0], b.inputs['Normal'])
    m['col'], m['rough'], m['metal'] = c.node.name, ro.node.name, me.node.name; return m
def eye_mat(im, uvname=None):
    m = bpy.data.materials.new('Eye'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = im
    if uvname is None: a = n.new('ShaderNodeAttribute'); a.attribute_name = 'st'; l.new(a.outputs[1], t.inputs[0])
    l.new(t.outputs[0], b.inputs['Base Color']); l.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .35; b.inputs['Roughness'].default_value = .06; b.inputs['Coat Weight'].default_value = 1; return m
def glow_mat():
    m = bpy.data.materials.new('Glow'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (1, .3, .05, 1); b.inputs['Emission Color'].default_value = (1, .27, .04, 1); b.inputs['Emission Strength'].default_value = 9; return m

# ------------------------------------------------------------------ light and camera
def studio():
    sc = C.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24 if DRAFT else 64; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
    try: pr = C.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: say('no gpu', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.10, .11, .14, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    for at, e, c, s in (((-13, -9, 15), 5200, (1, .90, .76), 5), ((14, -3, 9), 2300, (.62, .75, 1), 6), ((5, 17, 17), 4200, (1, .72, .45), 6), ((1, -14, 5), 900, (1, .85, .7), 8)):
        d = bpy.data.lights.new('l', 'AREA'); d.energy = e; d.color = c; d.size = s; o = bpy.data.objects.new('l', d); o.location = at; o.rotation_euler = (V((0, 7, 3)) - V(at)).to_track_quat('-Z', 'Y').to_euler(); C.collection.objects.link(o)
    bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, 0)); g = C.object; m = bpy.data.materials.new('ground'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.075, .07, .068, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; g.data.materials.append(m)
    bpy.ops.mesh.primitive_cylinder_add(radius=.27, depth=1.5, location=(-2.2, -1.6, .75)); a = C.object; bpy.ops.mesh.primitive_uv_sphere_add(radius=.17, location=(-2.2, -1.6, 1.63)); m2 = m.copy(); m2.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.15, .28, .5, 1); a.data.materials.append(m2); C.object.data.materials.append(m2)   # the hero, for size
    cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); C.collection.objects.link(co); sc.camera = co; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .3
CAMS = dict(front=((0, -21, 4.2), (0, 6, 3.6), 50, (1200, 800)), game=((-7.0, -14.5, 24.0), (0, 8.0, 3.0), 40, (1200, 900)), side=((26, 5.5, 5), (0, 7.8, 4.2), 46, (1400, 760)), eye=((8.2, 0.2, 7.2), None, 75, (1100, 800)), open=((-13, -13, 7), (0, 5.5, 3.2), 50, (1200, 800)), closed=((9.0, -4.5, 8.6), (2.0, 7.3, 4.6), 55, (1100, 800)), top=((0, -9, 23), (0, 7, 2), 45, (1000, 1100)), mouth=((-1.5, -11, 4.2), (0, 4, 2.6), 55, (1200, 800)))
def shoot(tag, name=None):
    sc = C.scene; p, t, lens, res = CAMS[tag]; t = t if t is not None else tuple(EYE['c']); co = sc.camera; co.data.lens = lens; co.location = p; co.rotation_euler = (V(t) - V(p)).to_track_quat('-Z', 'Y').to_euler(); k = .8 if DRAFT else 1; sc.render.resolution_x, sc.render.resolution_y = int(res[0] * k), int(res[1] * k); os.makedirs(PICS, exist_ok=True); sc.render.filepath = os.path.join(PICS, f'{name or tag}.png'); bpy.ops.render.render(write_still=True); say('picture', name or tag)

# ------------------------------------------------------------------ the game model: light mesh, UV, bake, bones, FBX
BASE_TRIS = 44000; NAME = 'dragon_head'; YMAX = 19.7; SKIN_UV = .62; LOW_MIN = 0; TONGUE = 1.0; ROOTED = False; TOOTH_OUT = 0.0   # room for the skin in the picture, the smallest scale the game model gets as a shape, width of the tongue, teeth further out; dragon_body.py sets its own
def active(o, more=()):
    bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in more]; o.select_set(True); C.view_layer.objects.active = o
def low_skin(v, q):
    me = bpy.data.meshes.new('t'); me.from_pydata(v.tolist(), [], q.tolist()); o = bpy.data.objects.new('t', me); C.collection.objects.link(o); active(o); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = BASE_TRIS / (2 * len(q)); bpy.ops.object.modifier_apply(modifier='d'); me = o.data; me.calc_loop_triangles()
    w = np.empty(len(me.vertices) * 3, F32); me.vertices.foreach_get('co', w); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t); bpy.data.objects.remove(o); w = w.reshape(-1, 3).astype(float); t = t.reshape(-1, 3); W = weights_at(w, FLD.normal(w)); j = W['jaw'][t]
    bridge = (w[t][:, :, 1].min(1) < CORNER - .7) & (j.max(1) - j.min(1) > .5); say('lip bridges cut', int(bridge.sum())); LO.add(w, t[~bridge], w=W)
def unwrap(o):
    me = o.data; uvl = me.uv_layers.new(name='UVMap'); nl = len(me.loops); vi = np.empty(nl, np.int32); me.loops.foreach_get('vertex_index', vi); U = np.concatenate([u if u.shape[1] == 3 else np.concatenate([u, np.full((len(u), 1), -1, F32)], 1) for u in LO.uv]); lu = U[vi]; uvl.data.foreach_set('uv', lu[:, :2].astype(F32).ravel())
    fv = vi.reshape(-1, 3); kind = U[fv[:, 0], 2]; mi = np.empty(len(fv), np.int32); me.polygons.foreach_get('material_index', mi); rest = (kind == -1) & (mi == 0)
    def select(m): active(o); me.polygons.foreach_set('select', m); me.update(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE')
    C.scene.tool_settings.use_uv_select_sync = False; bpy.ops.object.mode_set(mode='OBJECT') if o.mode != 'OBJECT' else None
    e = np.zeros(len(me.edges), bool); me.edges.foreach_set('select', e); me.vertices.foreach_set('select', np.zeros(len(me.vertices), bool)); select(rest); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0); bpy.ops.object.mode_set(mode='OBJECT')
    uvl = me.uv_layers['UVMap']; w = np.empty(nl * 2, F32); uvl.data.foreach_get('uv', w); w = w.reshape(-1, 3, 2).astype(float); co = np.concatenate(LO.v)[fv]; a3 = np.linalg.norm(np.cross(co[:, 1] - co[:, 0], co[:, 2] - co[:, 0]), axis=1); d1, d2 = w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]; a2 = np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0])
    nb = len(LO.v[0]); skin = rest & (fv[:, 0] < nb); w[rest] *= math.sqrt(a3[rest].sum() / a2[rest].sum()); w[skin] *= SKIN_UV; w += .5 * 0
    cz = co[:, :, 2].mean(1); cy = co[:, :, 1].mean(1); sc_ = kind >= 0; ids = kind[sc_].astype(int); k = np.ones(ids.max() + 1); cnt = np.bincount(ids); mz = np.bincount(ids, cz[sc_]) / np.maximum(cnt, 1); my = np.bincount(ids, cy[sc_]) / np.maximum(cnt, 1); k *= np.where(mz < .28, .4, 1) * np.where(my > 14, .6, 1); w[sc_] *= k[ids][:, None, None]; w[sc_] += np.stack([ids % 64, ids // 64], 1)[:, None] * 4.0 + 50
    uvl.data.foreach_set('uv', w.astype(F32).ravel()); me.edges.foreach_set('select', np.zeros(len(me.edges), bool)); me.vertices.foreach_set('select', np.zeros(len(me.vertices), bool)); select(mi == 0); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, rotate_method='CARDINAL', scale=True, margin_method='FRACTION', margin=.0008, shape_method='CONVEX'); bpy.ops.object.mode_set(mode='OBJECT')
    uvl = me.uv_layers['UVMap']; uvl.data.foreach_get('uv', (z := np.empty(nl * 2, F32))); z = z.reshape(-1, 3, 2)[mi == 0]; d1, d2 = z[:, 1] - z[:, 0], z[:, 2] - z[:, 0]; say('uv', z.min().round(3), z.max().round(3), 'used', round(float(np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum() / 2), 2))
def fill(a, ok):
    """spots the bake missed (and the empty space between the islands) take the colour of what lies around them"""
    if ok.all() or a.shape[0] < 2: return a
    w = ok.astype(F32)[..., None]; h = a.shape[0] // 2; s = lambda x: x.reshape(h, 2, h, 2, -1).sum((1, 3)); n = s(w); b = fill(s(a * w) / np.maximum(n, 1), n[..., 0] > 0); m = ~ok; i, j = np.nonzero(m); a[i, j] = b[i // 2, j // 2]; return a
def bake(high, low, size):
    for o, p in ((high, HI), (low, LO)): o.data.vertices.foreach_set('co', p.apart().ravel()); o.data.update()
    sc = C.scene; sc.cycles.use_denoising = False; bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = .07; bk.max_ray_distance = .22; bk.margin = 6 * size // 4096 + 2; m = high.data.materials[0]; n = m.node_tree.nodes; l = m.node_tree.links; out = next(x for x in n if x.type == 'OUTPUT_MATERIAL'); b = n['Principled BSDF']; e = n.new('ShaderNodeEmission')
    tm = low.data.materials[0]; nt = tm.node_tree; tex = nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active = tex; dummy = bpy.data.images.new('x', 8, 8)
    for k in (1, 2): q = low.data.materials[k].node_tree.nodes; t = q.new('ShaderNodeTexImage'); t.name = 'dummy'; t.image = dummy; q.active = t
    res = {}
    def run(kind, key, data, s):
        im = bpy.data.images.new('b_' + key, size, size, alpha=False); im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; tex.image = im; sc.cycles.samples = s; active(low, [high]); bpy.ops.object.bake(type=kind); res[key] = im; say('baked', key)
    run('NORMAL', 'Normal', True, 4); run('AO', 'ao', True, 48); l.new(e.outputs[0], out.inputs[0])
    for k, i, d in (('col', 2, False), ('rough', 0, True), ('metal', 0, True)): [l.remove(x) for x in list(e.inputs[0].links)]; l.new(n[m[k]].outputs[i], e.inputs[0]); run('EMIT', k, d, 4)
    if 'glow' in m:   # light between the scales: from deep red to yellow
        [l.remove(x) for x in list(e.inputs[0].links)]; l.new(n[m['glow']].outputs[2], e.inputs[0]); run('EMIT', 'glow', True, 8); a = np.empty(size * size * 4, F32); res['glow'].pixels.foreach_get(a); a = a.reshape(-1, 4)[:, :1]; g = np.concatenate([np.clip(a * 1.5, 0, 1), np.clip(a - .12, 0, 1) ** 1.3 * .62, np.clip(a - .5, 0, 1) * .35, np.ones_like(a)], 1); im = bpy.data.images.new(NAME + '_Glow', size, size, alpha=False); im.pixels.foreach_set(g.astype(F32).ravel()); im.filepath_raw = os.path.join(OUT, f'{NAME}_Glow.png'); im.file_format = 'PNG'; im.save(); del a, g
    l.new(b.outputs[0], out.inputs[0]); arr = lambda k: (a := np.empty(size * size * 4, F32), res[k].pixels.foreach_get(a))[0].reshape(-1, 4); c = arr('col'); ok = (c[:, :3].max(1) > .012).reshape(size, size); sq = lambda a: fill(a.reshape(size, size, -1), ok); c[:, :3] = sq(c[:, :3].copy()).reshape(-1, 3); ao = sq(arr('ao')[:, :1].copy()).reshape(-1); lin = .55 + .45 * ao; c[:, :3] *= lin[:, None] ** (1 / 2.2) if False else lin[:, None]
    def save(name, px, data, alpha):
        im = bpy.data.images.new(NAME + '_' + name, size, size, alpha=alpha); im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
        if alpha: im.alpha_mode = 'CHANNEL_PACKED'
        im.pixels.foreach_set(px.ravel()); im.filepath_raw = os.path.join(OUT, f'{NAME}_{name}.png'); im.file_format = 'PNG'; im.save(); return im
    C_ = save('Color', c, False, False); del c; r = sq(arr('rough')[:, :1].copy()).reshape(-1); mt = arr('metal')[:, 0].copy(); M_ = save('Mask', np.stack([mt, ao, np.zeros_like(ao), 1 - np.clip(r, 0, 1)], 1), True, True); del r, mt, ao; nn_ = arr('Normal'); nn_[~ok.ravel(), :3] = (.5, .5, 1); N_ = save('Normal', nn_, True, False); [bpy.data.images.remove(x) for x in res.values()]
    low.data.vertices.foreach_set('co', np.concatenate(LO.v).ravel()); low.data.update()
    # dress the game model with its pictures, the way Unity will show it
    b = nt.nodes['Principled BSDF']; tex.image = C_; L = nt.links; L.new(tex.outputs[0], b.inputs['Base Color']); a = nt.nodes.new('ShaderNodeTexImage'); a.image = N_; nm = nt.nodes.new('ShaderNodeNormalMap'); L.new(a.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal']); a = nt.nodes.new('ShaderNodeTexImage'); a.image = M_; sp = nt.nodes.new('ShaderNodeSeparateColor'); L.new(a.outputs[0], sp.inputs[0]); L.new(sp.outputs[0], b.inputs['Metallic']); iv = nt.nodes.new('ShaderNodeInvert'); L.new(a.outputs[1], iv.inputs['Color']); L.new(iv.outputs[0], b.inputs['Roughness'])
    for k in (1, 2): q = low.data.materials[k].node_tree.nodes; q.remove(q['dummy'])
def rig(low):
    ar = bpy.data.armatures.new('Rig'); ro = bpy.data.objects.new('Rig', ar); C.collection.objects.link(ro); active(ro); bpy.ops.object.mode_set(mode='EDIT'); c, L, X = EYE['c'], EYE['look'], EYE['ax']; H = HINGE
    def bone(n, a, b, p): e = ar.edit_bones.new(n); e.head = V(a); e.tail = V(b); e.align_roll(V((0, 0, 1))); e.parent = ar.edit_bones[p] if p else None
    bone('root', (0, 19.5, .1), (0, 18, .1), None); bone('neck', (0, 18, 3.2), H + A(0, .6, .1), 'root'); bone('head', H, (0, 1.2, 3.3), 'neck'); bone('jaw', H, (0, .6, 1.0), 'head'); bone('nostrils', (0, 1.0, 3.0), (0, .2, 3.0), 'head'); bone('tongue', (0, 8.2, 2.05), (0, 1.8, 1.4), 'jaw')
    for s, t in ((1, 'l'), (-1, 'r')): m = A(s, 1, 1); bone('eye_' + t, c * m, (c + L * .9) * m, 'head'); bone('lid_up_' + t, c * m, c * m + X * m * s * .8, 'head'); bone('lid_low_' + t, c * m, c * m + X * m * s * .6, 'head')
    bpy.ops.object.mode_set(mode='OBJECT'); names = [b.name for b in ar.bones]; g = {b: low.vertex_groups.new(name=b) for b in names}; o = 0
    for vs, w in zip(LO.v, LO.w):
        tot = sum(np.asarray(x, float) for x in w.values()); n = len(vs)
        for b, x in w.items():
            x = np.round(np.broadcast_to(np.asarray(x, float) / np.maximum(tot, 1e-9), (n,)), 2)
            for z in np.unique(x[x > .004]): g[b].add((np.nonzero(x == z)[0] + o).tolist(), float(z), 'REPLACE')
        o += n
    low.parent = ro; low.modifiers.new('Armature', 'ARMATURE').object = ro
    for b in ro.pose.bones: b.rotation_mode = 'XYZ'
    return ro
POSES = dict(rest={}, jaw_open={'jaw': (-25, 0, 0)}, eyes_closed={**{'lid_up_' + s: (0, LID_UP['turn'], 0) for s in 'lr'}, **{'lid_low_' + s: (0, LID_LOW['turn'], 0) for s in 'lr'}}, talk={'jaw': (-25, 0, 0), 'head': (25, 0, 0)})
def pose(ro, name): [setattr(b, 'rotation_euler', [math.radians(x) for x in POSES[name].get(b.name, (0, 0, 0))]) for b in ro.pose.bones]; C.view_layer.update()
def clips(ro):
    ro.animation_data_create()
    for n in ('jaw_open', 'eyes_closed'):
        a = bpy.data.actions.new(n); a.use_fake_user = True; ro.animation_data.action = a
        for fr, p in ((1, 'rest'), (16, n), (31, 'rest')): pose(ro, p); [b.keyframe_insert('rotation_euler', frame=fr) for b in ro.pose.bones if b.name in POSES[n]]
    ro.animation_data.action = None; pose(ro, 'rest')
def final(f, v, q, high, im):
    for m in bpy.data.materials: m.name += '_high'   # the clean names Dragon, Eye, Glow belong to the game model
    size = 1024 if DRAFT else 4096; os.makedirs(OUT, exist_ok=True); tm = bpy.data.materials.new('Dragon'); tm.use_nodes = True; low = LO.build('dragon_head', [tm, eye_mat(im, 'uv'), glow_mat()], False); me = low.data
    active(low); md = low.modifiers.new('t', 'TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); say('low', len(low.data.polygons), 'triangles, size', np.round(low.dimensions, 2)); unwrap(low); hide_ = [o for o in C.scene.objects if o not in (high, low)]; [setattr(o, 'hide_render', True) for o in hide_]
    bake(high, low, size); bpy.data.objects.remove(high); [setattr(o, 'hide_render', False) for o in hide_]; ro = rig(low); C.scene.cycles.use_denoising = True; C.scene.cycles.samples = 24 if DRAFT else 64
    if '--shots' in ARGS or not DRAFT:
        for s in SHOTS if '--shots' in ARGS else list(CAMS): pose(ro, dict(open='talk', mouth='talk', closed='eyes_closed', jaw='jaw_open').get(s, 'rest')); ro.location.z = 0; shoot(s)
    clips(ro); active(ro, [low]); bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'dragon_head.fbx'), use_selection=True, add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0.0, mesh_smooth_type='FACE', object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
    say('model', sum(len(p.vertices) - 2 for p in low.data.polygons), 'triangles,', len(low.data.vertices), 'points; box', *[tuple(round(fn(x[i] for x in low.bound_box), 2) for i in range(3)) for fn in (min, max)])
    say('CANDLES (x, y, z of the wicks)', CANDLES); say('EYE', EYE['c'].round(2), 'NOSTRIL', NOSE['c'].round(2))

def make():
    bpy.ops.wm.read_factory_settings(use_empty=True); f = sculpt(.075 if DRAFT else .05); v, q = f.mesh(); say('skin', len(q), 'faces', v.min(0).round(2), v.max(0).round(2)); vol = np.einsum('ij,ij->i', v[q[:, 0]], np.cross(v[q[:, 1]], v[q[:, 2]])).sum(); say('skin turned right:', vol > 0); n = f.normal(v); ins = inside(v); col = skin_tone(v, n) * .55; roof = np.abs(np.sin(v[:, 1] * 5.5 + 1.2 * np.abs(v[:, 0]))); col = mixc(col, mixc(np.broadcast_to(GUM, v.shape), A(.09, .022, .024), sm(3, 9, v[:, 1])) * (.65 + .35 * roof)[:, None], ins); nd = nose_d(v); col = mixc(col, A(.05, .012, .010), sm(.42, .2, nd) * (f.at(v + n * .3) < .25)); e = eye_d(v); col = mixc(col, A(.12, .04, .03), sm(1.25, 1.1, e)); g = scar(v); col = mixc(col, A(.42, .20, .15), g * .7)
    vh = v - n * (.05 * g + .035 * ins * roof)[:, None]; HI.add(vh, q, col, np.where(ins > .5, .22, .62), 0, v * 1.4, weights_at(v, n), moss=1 - ins)
    if FINAL: low_skin(v, q)
    if DRAFT and '--bare' in ARGS: return f, v, q
    global PART
    dress(f, v, q); H = horns(f); PART = 1; teeth(f); PART = 2; tongue(); lids(); PART = 6; gifts(f, H); PART = 0; say('high', HI.tris(), 'triangles'); return f, v, q

if __name__ == '__main__':
    f, v, q = make(); im = iris(); HI.f = [x for x in HI.f if x[1] == 0] if FINAL else HI.f; high = HI.build('high', [hide(), eye_mat(im), glow_mat()]); HI.f = HI.a = HI.uv = None; say('built'); studio()
    if FINAL: final(f, v, q, high, im)
    else: [shoot(s) for s in SHOTS]
    say('done')
