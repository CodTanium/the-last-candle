"""The body of the Old Dragon, asleep in his cave: rolled up like a cat, chin and one claw in the doorway, tail round his gold (Blender 5.3, no window).
Same space, same skin and same method as the head (tools/blender/dragon.py, whose functions are used here): shape as a distance field, single scales, bake.
  blender -b -P tools/blender/dragon_body.py -- [--draft] [--shots game,talk,top] [--final]
Out: src/game/Assets/Game/Models/Dragon/dragon_body.fbx + _Color/_Normal/_Mask.png. The head's neck ends at y = 19.7; this neck starts inside it. Own work."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import dragon as D
from dragon import np, bpy, A, F32, unit, sm, lerp, mixc, fbm, V, C, TAU
D.NAME = 'dragon_body'; D.YMAX = 99; D.BASE_TRIS = 52000; D.SCARS = [([(-6, 33, 14), (-3, 32.5, 13), (0, 33, 11.5), (2, 33, 9.5)], .22)]
#            x     y    z    radius: neck, shoulders, back, hips, tail
SPINE = [(0, 16.8, 3.0, 2.7), (0, 19.4, 3.1, 3.2), (.6, 22.5, 3.7, 3.55), (3.2, 26.5, 4.6, 3.9), (7.2, 30.5, 5.8, 4.7), (9.5, 35.5, 7.0, 6.2), (6, 41, 7.6, 7.6), (-2, 43, 7.4, 7.8), (-9.5, 40, 6.4, 6.6), (-14, 34, 4.8, 4.7), (-14.2, 27, 3.2, 3.3), (-11.2, 20.5, 2.3, 2.45), (-7.8, 14.5, 1.8, 1.85), (-6.5, 8.5, 1.45, 1.45), (-6.1, 3, 1.1, 1.1), (-6.3, -1.2, .8, .8), (-8, -4.2, .55, .56), (-10.8, -5.2, .38, .36), (-13.2, -4.2, .26, .2)]
ARM = [(11.5, 31, 5.2, 3.0), (12.2, 24.5, 3.6, 2.1), (9.6, 17.5, 2.2, 1.65), (7.3, 11.5, 1.45, 1.25), (6.6, 7.8, 1.15, 1.2)]
FINGERS = [[(6.4, 7.6, 1.1, .8), (5.5, 5.6, 1.25, .62), (5.0, 4.0, .75, .5), (4.8, 3.0, .45, .42)], [(6.6, 7.6, 1.1, .8), (6.35, 5.0, 1.45, .66), (6.25, 3.1, .85, .52), (6.2, 1.9, .48, .45)], [(6.9, 7.6, 1.1, .8), (7.4, 5.3, 1.3, .62), (7.7, 3.6, .75, .5), (7.8, 2.6, .45, .42)], [(7.0, 8.4, 1.0, .7), (8.2, 7.2, .8, .5), (8.8, 6.4, .45, .38)]]
class Body(D.Field):
    """like the head's field, but a whole one: left and right are different"""
    def __init__(s, h):
        s.h = h; s.lo = A(-19, -6.5, -1); n = np.ceil((A(18, 52.5, 16.5) - s.lo) / h).astype(int); s.n = n; s.ax = [s.lo[i] + h * np.arange(n[i]) for i in range(3)]; s.g = np.full(tuple(n), 5.0, F32)
    def at(s, p, g=None):
        u = [np.clip((p[:, a] - s.lo[a]) / s.h, 0, s.n[a] - 1.001) for a in range(3)]; i = [v.astype(np.int32) for v in u]; f = [(v - j).astype(F32) for v, j in zip(u, i)]; o = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): o = o + s.g[i[0] + a, i[1] + b, i[2] + c] * (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
        return o
    def mesh(s):
        import openvdb as vdb
        g = vdb.FloatGrid(5.0); g.copyFromArray(s.g); v, q = g.convertToQuads(0.0); return v.astype(float) * s.h + s.lo, q
def line(rows, sub=10): r = np.array(rows, float); return D.smooth_line(r[:, :3], r[:, 3], sub)
AX = []   # points on all middle lines: place, direction, thickness
def sculpt(h):
    f = D.FLD = Body(h); parts = [SPINE, ARM] + FINGERS
    for i, r in enumerate(parts): a = np.array(r, float); f.rope(a[:, :3], a[:, 3], .9 if i == 0 else 1.1 if i == 1 else .3); P, R = line(r); d = unit(np.gradient(P, axis=0)); AX.append(np.concatenate([P, d, R[:, None]], 1))
    f.ball((10.5, 32.5, 8.2), (4.0, 4.6, 4.8), 1.6); f.ball((-11.8, 34.5, 5.2), (5.2, 6.4, 6.0), 1.4); f.ball((-12.5, 29, 2.2), (2.8, 4.5, 2.2), 1.2)   # shoulder blade, thigh, knee
    P, R = line(SPINE, 14); t = np.linspace(0, 1, len(P))
    for i in range(20, 78, 7): p, r = P[i], R[i]; d = unit(np.gradient(P, axis=0))[i]; s = unit(np.cross(d, A(0, 0, 1))); f.rope([p + s * r * math.cos(a) * 1.0 + A(0, 0, r * math.sin(a)) for a in np.linspace(-.5, math.pi + .5, 11)], [.2 * math.sqrt(r / 3)] * 11, .9)   # folds of the neck, ribs under the skin
    X, Y, Z = np.meshgrid(*[a[::4] for a in f.ax], indexing='ij'); n = fbm(np.stack([X, Y, Z], -1), .35, 3).astype(F32) * .28; n = np.repeat(np.repeat(np.repeat(n, 4, 0), 4, 1), 4, 2)[:f.n[0], :f.n[1], :f.n[2]]
    for a in range(3):
        for _ in range(3): n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3
    f.g += n * np.clip((f.ax[2][None, None, :] + 1) / 3, .2, 1).astype(F32); D.EYE['c'] = A(0, -90, 0); D.EYE['r'] = .5; D.NOSE.update(c=A(0, -90, 0)); D.say('body', f.g.shape); return f
def near(p):
    a = np.concatenate(AX); o = np.empty(len(p), np.int32)
    for i in range(0, len(p), 20000): q = p[i:i + 20000]; o[i:i + 20000] = np.argmin(np.linalg.norm(q[:, None] - a[None, :, :3], axis=2) / np.maximum(a[None, :, 6], .3), 1)
    return a[o]
def hidden(p):
    """what no camera sees: under the belly, the far side of the back"""
    n = D.FLD.normal(p); return ((p[:, 2] < -.15) | (p[:, 1] > 30) & (n[:, 1] > .55) | (p[:, 1] > 47) | (n[:, 2] < -.75)).astype(float)
def flow(p, n): d = near(p)[:, 3:6]; d = d - n * (d * n).sum(1, keepdims=True); return unit(d + A(0, 0, 1e-4))
def scale_size(p, n): s = np.clip(.19 * near(p)[:, 6], .16, .95); return s * (1 - .15 * sm(-.1, -.7, n[:, 2]))
def rows(f):
    P, R = line(SPINE, 14); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); out = []; d = unit(np.gradient(P, axis=0)); y = 3.0; pts = [[], []]; ss = []
    while y < L[-1] - 1.5:
        p = A(*[np.interp(y, L, P[:, i]) for i in range(3)]); r = np.interp(y, L, R); dd = A(*[np.interp(y, L, d[:, i]) for i in range(3)]); s = unit(np.cross(dd, A(0, 0, 1))); z = .22 * r + .06; [pts[k].append(p + s * q * z * 1.15 + A(0, 0, r)) for k, q in enumerate((-1, 1))]; ss.append(z); y += z * 1.62
    for k in pts: q = f.snap(np.array(k), 5); out.append((q, np.array(ss), .34, .55, .35, 1.12))
    return out
D.inside = hidden; D.flow = flow; D.scale_size = scale_size; D.rows = rows; D.eye_d = D.nose_d = lambda p: np.full(len(p), 99.); D.lip = lambda y: np.full(np.shape(y), 99.); D.weights_at = lambda p, n=None: {'root': np.ones(len(p), F32), 'jaw': np.zeros(len(p), F32)}; W1 = {'root': 1.0}
MEM0, MEM1, BONE = A(.085, .022, .016), A(.24, .060, .026), A(.060, .040, .036)
def net(P, col, thick=.07):
    """a skin with two sides, high and low the same shape"""
    for pile, st in ((D.HI, 1), (D.LO, 3)):
        if pile is D.LO and not D.FINAL: continue
        Q, c = P[::st, ::st], col[::st, ::st]; a, b = Q.shape[:2]; n = unit(np.cross(np.gradient(Q, axis=0), np.gradient(Q, axis=1))); i = (np.arange(a - 1)[:, None] * b + np.arange(b - 1)[None]); q = np.stack([i, i + b, i + b + 1, i + 1], -1).reshape(-1, 4)
        for s in (1, -1): v = (Q + n * thick * s).reshape(-1, 3); pile.add(v, q if s > 0 else q[:, ::-1], c.reshape(-1, 3), .62, 0, v * .6, W1, moss=.5)
def out_of(f, p, gap):
    for _ in range(14): d = f.at(p); m = d < gap; g = unit(f.grad(p, .5)); g[:, 2] += .15; p = np.where(m[:, None], p + unit(g) * np.maximum(gap - d, 0)[:, None] * .8, p)
    return p
def wing(f, wrist, tips, elbow, shoulder, seed):
    """folded: the wrist stands up in front, long fingers lie over the back, loose skin between them"""
    rng = np.random.default_rng(seed); W = A(*wrist); k = 91; t = np.linspace(0, 1, k); F = []
    for T in tips: p = W + (A(*T) - W) * t[:, None] + A(0, 0, 1) * (np.sin(t * math.pi) * 2.2)[:, None]; F.append(out_of(f, p, .42))
    for p, T in zip(F, tips): d = p[::9]; D.tube(d, np.linspace(.40, .09, len(d)), lambda t, a: .10 * np.sin(t * 60) * .3 + .16 * np.exp(-((t - .34) / .03) ** 2) + .16 * np.exp(-((t - .66) / .03) ** 2), lambda t, a, g: mixc(np.broadcast_to(BONE, (len(t), 3)), D.EMBER * .6, .35 * sm(.2, 1, t)), .5, W1, lo=(26, 7), hi=(180, 28))
    for i in range(len(F) - 1):
        m = 40; u = np.linspace(0, 1, m); P = F[i][:, None] * (1 - u[None, :, None]) + F[i + 1][:, None] * u[None, :, None]; wid = np.linalg.norm(F[i] - F[i + 1], axis=1)[:, None]; hang = np.sin(u * math.pi)[None] * wid; P = P - A(0, 0, 1) * (hang * .10)[..., None]; edge = sm(.8, 1, t)[:, None] * np.sin(u * math.pi)[None]; P = P + (W - P) * (edge * .16)[..., None]; pl = .07 * np.sin(u[None] * 34 + 5 * t[:, None] + seed) * np.sin(u * math.pi)[None] * sm(.05, .4, t)[:, None]
        q = out_of(f, P.reshape(-1, 3), .16).reshape(P.shape); q[..., 2] += pl; c = fbm(q, .5, 4, 3); v = np.abs(np.sin(u[None] * 9 + 4 * c + t[:, None] * 3)) ** 14; col = mixc(np.broadcast_to(MEM0, q.shape), MEM1, np.clip(.45 + .7 * c, 0, 1)); col = mixc(col, MEM0 * .5, .6 * v); net(q, col)
    arm = [shoulder, elbow, wrist]; pts = [lerp(A(*shoulder), A(*elbow), x) for x in (0, .5, 1)] + [lerp(A(*elbow), W, x) for x in (.35, .7, 1)]; D.tube(pts, [1.25, .95, .85, .72, .6, .55], lambda t, a: .05 * np.sin(t * 40) + .06 * np.sin(a * 3 + t * 9), lambda t, a, g: np.broadcast_to(BONE * 1.4, (len(t), 3)), .5, W1, lo=(18, 9), hi=(120, 40))
    D.tube([W, W + A(.2, -.5, .9), W + A(.1, -1.5, 1.5), W + A(0, -2.5, 1.5)], [.42, .34, .2, .02], D.horn_shape(seed), D.horn_col(seed), .42, W1, lo=(12, 7), hi=(90, 30))
def make(h):
    bpy.ops.wm.read_factory_settings(use_empty=True); f = sculpt(h); v, q = f.mesh(); D.say('skin', len(q)); n = f.normal(v)
    if np.einsum('ij,ij->i', n[q[:, 0]], np.cross(v[q[:, 1]] - v[q[:, 0]], v[q[:, 2]] - v[q[:, 0]])).sum() < 0: q = q[:, ::-1]
    keep = (v[q][:, :, 2].max(1) > -.1); q = q[keep]; used = np.unique(q); m = np.full(len(v), -1); m[used] = np.arange(len(used)); v = v[used]; q = m[q]; n = n[used]; g = D.scar(v); D.HI.add(v - n * (.08 * g)[:, None], q, mixc(D.skin_tone(v, n) * .55, A(.42, .20, .15), g * .7), .62, 0, v * 1.4, D.weights_at(v))
    if D.FINAL: D.low_skin(v, q)
    D.dress(f, v, q)
    P, R = line(SPINE, 14); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); d = unit(np.gradient(P, axis=0)); y = 3.6; i = 0
    while y < L[-1] - .6:   # spikes along the back
        p = A(*[np.interp(y, L, P[:, a]) for a in range(3)]); r = np.interp(y, L, R); dd = A(*[np.interp(y, L, d[:, a]) for a in range(3)]); b = f.snap((p + A(0, 0, r))[None], 6)[0]; s = .16 * r + .10; H = s * (3.4 + 1.0 * math.sin(i * 2.3)); D.tube([b - A(0, 0, .25), b + A(0, 0, H * .45) + dd * H * .12, b + A(0, 0, H * .8) + dd * H * .42, b + A(0, 0, H * .95) + dd * H * .85], [s, s * .72, s * .4, .02], D.horn_shape(40 + i), D.horn_col(40 + i), .45, W1, lo=(7, 6), hi=(60, 24), flat=.55, up=np.cross(dd, A(0, 0, 1))); y += s * 3.1; i += 1
    for j, r in enumerate(FINGERS):   # claws
        a, b = A(*r[-2][:3]), A(*r[-1][:3]); e = unit((b - a) * A(1, 1, 0)); w = r[-1][3]; D.tube([b - e * .2 + A(0, 0, .12), b + e * .45 + A(0, 0, .22), b + e * 1.05 + A(0, 0, .02), b + e * 1.5 + A(0, 0, -.38)], [w * .85, w * .72, w * .42, .02], D.horn_shape(70 + j), D.horn_col(70 + j, .8), .35, W1, lo=(12, 9), hi=(90, 36))
    tip = A(*SPINE[-1][:3]); [D.tube([tip + A(.5, -.1, 0), tip + A(-.1, .45 * q, .05), tip + A(-.9, .55 * q, .1), tip + A(-1.7, .1 * q, .12)], [.12, .20, .14, .02], D.horn_shape(90), D.horn_col(90), .45, W1, lo=(8, 6), hi=(50, 20)) for q in (-1, 1)]
    wing(f, (5.2, 29.2, 14.6), [(-15.5, 28.5, 1.6), (-13.5, 33, 7), (-11, 37, 12), (-7, 42, 14.8), (1, 45, 15.2)], (12.5, 38, 14.5), (10, 34.5, 11.5), 5)
    D.say('high', D.HI.tris(), 'low', D.LO.tris()); return f, v, q
CAMS = dict(game=((0, -30, 14.5), (0, 8, 6), 32, (1400, 900)), talk=((-4, -15, 8), (0, 12, 5), 28, (1400, 900)), top=((0, 15, 62), (0, 20, 0), 45, (900, 1100)), side=((-24, -6, 18), (-2, 26, 5), 34, (1300, 900)), right=((26, 2, 14), (2, 26, 5), 34, (1300, 900)))
def guests():
    """the head itself, to see both together"""
    p = os.path.join(D.OUT, 'dragon_head.fbx'); bpy.ops.import_scene.fbx(filepath=p, use_anim=False)
    for o in bpy.context.selected_objects:
        if o.type != 'MESH': continue
        m = bpy.data.materials.new('h'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(D.OUT, 'dragon_head_Color.png')); m.node_tree.links.new(t.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs['Base Color']); o.data.materials[0] = m
def main():
    f, v, q = make(.16 if D.DRAFT else .09); high = D.HI.build('high', [D.hide()]); D.studio(); D.CAMS.update(CAMS); sh = [s for s in (D.SHOTS if '--shots' in D.ARGS else ['game', 'talk', 'top'])]
    for l in [o for o in C.scene.objects if o.type == 'LIGHT']: l.location.y += 12; l.data.energy *= 4; l.data.size *= 2
    if D.FINAL:
        for m in bpy.data.materials: m.name += '_high'
        size = 1024 if D.DRAFT else 4096; mats = []
        for n in ('Dragon', 'Dummy1', 'Dummy2'): m = bpy.data.materials.new(n); m.use_nodes = True; mats.append(m)
        low = D.LO.build('dragon_body', mats, False); D.active(low); low.modifiers.new('t', 'TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); D.say('low', len(low.data.polygons)); D.unwrap(low); hide_ = [o for o in C.scene.objects if o not in (high, low)]; [setattr(o, 'hide_render', True) for o in hide_]
        D.bake(high, low, size); bpy.data.objects.remove(high); [setattr(o, 'hide_render', False) for o in hide_]; C.scene.cycles.use_denoising = True; D.active(low); low.data.materials.pop(index=2); low.data.materials.pop(index=1)
        bpy.ops.export_scene.fbx(filepath=os.path.join(D.OUT, 'dragon_body.fbx'), use_selection=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
    guests(); [D.shoot(s, 'body_' + s) for s in sh]; D.say('done')
if __name__ == '__main__': main()
