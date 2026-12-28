"""Rebuilds the pieces of tools/blender (houses, fortress, ruins, portals) with finer shapes; the recipes there stay as they are.
  blender -b -P tools/remodel/rich_pieces.py -- home|fortress|ruins|portals [names | --list] [--draft]        (pieces.sh runs all of them side by side)
What is better: boxes get worn edges, turned things and tubes are rounder with soft corners, stones are hewn with knocked off corners; colour A = 1 minus wear on edges (Shaders/Carved.shader lights them up).
Every random number is used up exactly as before, so each stone, leaf and coin stays in its place. Out: Models/Remodel/Pieces/<name>.fbx; the game takes them before the old ones."""
import bpy, bmesh, sys, os, math, random, inspect, time
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); BL = os.path.join(HERE, '..', 'blender'); sys.path.insert(0, BL); sys.dont_write_bytecode = True
ARGS = sys.argv[sys.argv.index('--') + 1:]; KIND = ARGS[0]; NAMES = [a for a in ARGS[1:] if not a.startswith('--')]; DRAFT = '--draft' in ARGS; GAME = os.path.abspath(os.path.join(HERE, '..', '..', 'src', 'game')); OUT = os.path.join(GAME, 'Temp', 'pieces') if DRAFT else os.path.join(GAME, 'Assets', 'Game', 'Models', 'Remodel', 'Pieces'); PICS = os.path.join(GAME, 'Temp', 'pieces')
sys.argv = [sys.argv[0], '--'] + (['--draft'] if DRAFT else [])
import fortress as F

def edges(me):
    """1 minus wear for every point: sharp corners that stick out are worn"""
    bm = bmesh.new(); bm.from_mesh(me); w = np.zeros(len(me.vertices))
    for e in bm.edges:
        if len(e.link_faces) == 2:
            a = e.calc_face_angle_signed(0)
            if a > .55:
                q = min(1, (a - .55) / .5)
                for v in e.verts: w[v.index] = max(w[v.index], q)
    bm.free(); return (1 - w).astype(np.float32)
plain = lambda x: not hasattr(x, '__len__')
def soften(prof):
    """a turned shape gets small round corners"""
    p = np.asarray(prof, float); o = [p[0]]
    for i in range(1, len(p) - 1):
        a, b, c = p[i - 1], p[i], p[i + 1]; u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        if lu < 1e-6 or lv < 1e-6 or len(p) > 24 or abs(np.dot(u, v) / lu / lv) > .985: o.append(b); continue
        e = min(.3 * lu, .3 * lv, .02); o += [b + u / lu * e, b + (u / lu + v / lv) * e * .22, b + v / lv * e]
    return o + [p[-1]]
def finer(pts, r, *more):
    """twice as many points on a soft bow; a bow with hard corners stays"""
    p = np.asarray([tuple(q) for q in pts], float); k = len(p); keep = (pts, r, *more)
    if k < 3 or k > 40: return keep
    d = np.diff(p, axis=0); l = np.linalg.norm(d, axis=1)
    if l.min() < 1e-6 or (np.sum(d[1:] * d[:-1], 1) / l[1:] / l[:-1]).min() < .72 or any(not plain(q) and len(q) != k for q in more): return keep
    t = np.linspace(0, k - 1, 2 * k - 1); s = lambda q: q if plain(q) else np.interp(t, np.arange(k), np.asarray(q, float)); return (F.spline(p, 2 * k - 1), s(r), *[s(q) for q in more])

# ---------------------------------------------------------------- the kit of fortress.py and homeware.py
def patch_fortress():
    P = F.Pile; box, lathe, tube, ball, ring = P.box, P.lathe, P.tube, P.ball, P.ring; up = lambda n, k=1.5: int(math.ceil(n * k)) if n >= 6 else n
    def box2(s, c, size, m, rot=(0, 0, 0), g=None, b=0.0, dark=1.0, turn=None):
        if dark != 1.0 or min(size) < .008 or max(size) < .03 or callable(g) or m in ('Void', 'Glass', 'Fire', 'Ember', 'Paper'): return box(s, c, size, m, rot, g, b, dark, turn)
        g = s.r.random() if g is None else g; st = s.r.getstate(); e = min(.014, min(size) * .16); P.block(s, c, size, m, rot=rot, turn=turn, bev=e, cells=(9, 9, 9), chip=0, rough=0, wear=.35, g=g, b=b); s.r.setstate(st)
    def lathe2(s, prof, c=(0, 0, 0), m='Stone', n=24, g=None, b=0.0, wob=None, a0=0.0, a1=F.T, smooth=True, rot=(0, 0, 0), dark=1.0): ok = all(plain(q) for q in (g, b, dark)); return lathe(s, soften(prof) if ok else prof, c, m, up(n) if ok else n, g, b, wob, a0, a1, smooth, rot, dark)
    def tube2(s, pts, r, m, n=8, g=None, b=0.0, flat=1.0, closed=False, caps=True, up_=None, smooth=True, shape=None, dark=1.0, **kw):
        up_ = kw.get('up', up_); g = None if g is None else g
        if not closed: g0 = 0.0 if g is None else g; pts, r, g1, b, dark = finer(pts, r, g0, b, dark); g = None if g is None else g1
        return tube(s, pts, r, m, up(n, 1.6) if shape is None else n, g, b, flat, closed, caps, up_, smooth, shape, dark)
    def ball2(s, c, r, m, n=12, g=None, b=0.0, rot=(0, 0, 0), dent=None): return ball(s, c, r, m, up(n) if plain(g) and plain(b) else n, g, b, rot, dent)
    def ring2(s, c, R, r, m, n=24, k=8, g=None, turn=None, b=0.0, flat=1.0, wob=0.0): return ring(s, c, R, r, m, up(n), up(k), g, turn, b, flat, wob)
    P.box, P.lathe, P.tube, P.ball, P.ring = box2, lathe2, tube2, ball2, ring2
    t = inspect.getsource(F.bake_out); a = 'val[:, 1], np.ones(n)]'; assert a in t; F.edges = edges; exec(t.replace(a, 'val[:, 1], edges(me)]'), F.__dict__)

# ---------------------------------------------------------------- the kit of ruins.py and portals.py
def patch_ruins(P, most=1500):
    from mathutils import Vector as V, Euler
    block, lathe, tube, ball, torus = P.block, P.lathe, P.tube, P.ball, P.torus; up = lambda n, k=1.5: int(math.ceil(n * k)) if n >= 6 else n
    def block2(s, c, size, m='Stone', rot=(0, 0, 0), bev=.035, wear=.014, g=None, b=0.0, turn=None):
        o = len(s.v), len(s.f); block(s, c, size, m, rot, bev, wear, g, b, turn); s.blocks = getattr(s, 'blocks', 0) + 1
        if s.blocks > most or min(size) < .03: return
        g, k = s.g[o[0]], s.m[o[1]]; [setattr(s, a, getattr(s, a)[:o[i]]) for a, i in (('v', 0), ('g', 0), ('b', 0), ('f', 1), ('m', 1), ('sm', 1))]
        q = F.Pile(s.blocks); T = np.array(Euler([math.radians(a) for a in rot]).to_matrix()); T = np.array(turn) @ T if turn is not None else T; big = max(size); F.Pile.block(q, tuple(c), size, 'Stone', turn=T, bev=min(.05, bev * 1.25), cell=max(.42, big / 5), chip=1.1 if m in ('Stone', 'Floor', 'Trim', 'Rock') else 0, rough=.014 if m != 'Wood' else .004, wear=.8, g=g)
        vs = np.concatenate(q.v); n = len(s.v); s.v += [V(p) for p in vs]; s.g += [g] * len(vs); s.b += [b if plain(b) else b[0]] * len(vs)
        for f, _, _ in q.f: s.f += [tuple(int(i) + n for i in a) for a in f]; s.m += [k] * len(f); s.sm += [True] * len(f)
    def lathe2(s, prof, c, m, n=24, g=None, b=0.0, smooth=True, wob=None, a0=0, a1=math.tau): ok = plain(b); return lathe(s, [tuple(p) for p in soften(prof)] if ok else prof, c, m, up(n) if ok else n, g, b, smooth, wob, a0, a1)
    def tube2(s, pts, rad, m, n=8, g=None, b=0.0, smooth=True):
        if not plain(b): return tube(s, pts, rad, m, n, g, b, smooth)
        pts, rad = finer(pts, rad); return tube(s, [tuple(p) for p in pts], rad if plain(rad) else [float(q) for q in rad], m, up(n, 1.6), g, b, smooth)
    def ball2(s, c, r, m, n=12, g=None, b=0.0, squash=(1, 1, 1)): return ball(s, c, r, m, up(n) if plain(b) else n, g, b, squash)
    def torus2(s, c, R, r, m, n=20, k=6, g=.6, axis='Y'): return torus(s, c, R, r, m, up(n), up(k), g, axis)
    P.block, P.lathe, P.tube, P.ball, P.torus = block2, lathe2, tube2, ball2, torus2
def source(name, swap):
    t = open(os.path.join(BL, name), encoding='utf-8').read().split('\nnames = [')[0]
    for a, b in swap: assert a in t, a; t = t.replace(a, b)
    ns = {'__file__': os.path.join(BL, name), '__name__': 'pieces', 'edges': edges}; exec(compile(t, name, 'exec'), ns); ns['OUT'] = OUT; ns['PICS'] = PICS; return ns

def run(make, build):
    if '--list' in ARGS: [print('PIECE LIST', n) for n in make]; return
    for n in NAMES or list(make):
        try: t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); build(n); print(f'PIECE OK {n} {os.path.getsize(os.path.join(OUT, n + ".fbx")) // 1024} KB {time.time() - t:.0f} s', flush=True)
        except Exception: import traceback; print('PIECE FAILED', n, flush=True); traceback.print_exc(limit=-5)
if KIND in ('home', 'fortress'):
    patch_fortress()
    if KIND == 'fortress': make = F.MAKE; reach = None; limit = None
    else: import homeware, facade; make = {**homeware.MAKE, **facade.MAKE}; reach = .45; limit = 17000
    def build(n): k = F.Pile(sum(map(ord, n))); k.reach = reach or k.reach; k.limit = limit or k.limit; make[n](k); k.limit = int(k.limit * (1 if limit and k.limit == limit else 1.6)); F.bake_out(n, k, OUT, DRAFT)
    run(make, build)
elif KIND == 'ruins':
    ns = source('ruins.py', [('np.array(k.b, np.float32), np.ones(n, np.float32)]', 'np.array(k.b, np.float32), edges(me)]')]); patch_ruins(ns['Pile']); ns['shoot'] = lambda *a: None
    run(ns['MAKE'], lambda n: (lambda k: (ns['MAKE'][n](k), ns['bake_out'](n, k)))(ns['Pile'](sum(map(ord, n)))))
elif KIND == 'portals':
    ns = source('portals.py', [('np.clip(k.b, 0, 1), np.ones(len(ao))]', 'np.clip(k.b, 0, 1), edges(o.data)]')]); patch_ruins(ns['Pile']); ns['SHOTS'] = []
    run(ns['MAKE'], lambda n: (lambda k: (ns['MAKE'][n](k), ns['finish'](n, k)))(ns['Kit'](sum(map(ord, n)))))
