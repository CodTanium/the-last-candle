"""The body of Vharoth, second making: he lies like a lion in the mouth of his cave, chest up, two great paws on the sill, wings folded at his sides, fire in the seams of his chest.
Same space, skin and method as the head (tools/blender/vharoth.py, dragon.py) and the tools of dragon_body.py.
  blender -b -P tools/blender/vharoth_body.py -- [--draft] [--shots game,talk,side] [--final]
Out: src/game/Assets/Game/Models/Dragon/dragon_body.fbx + _Color/_Normal/_Mask/_Glow.png. Own work.
The head is lifted and nods: its own space is turned by TILT degrees round the tip of the snout and raised by LIFT; FortressBuilder.cs uses the same two numbers."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import vharoth as H
import dragon_body as B
from dragon import np, bpy, A, F32, unit, sm, lerp, mixc, fbm, noise3, V, C, TAU
D = H.D; TILT, LIFT = 14.0, 2.6; ca, sa = math.cos(math.radians(TILT)), math.sin(math.radians(TILT))
def up(y, z): return y * ca - z * sa, y * sa + z * ca + LIFT        # from the space of the head to the space of the cave
D.NAME = 'dragon_body'; D.YMAX = 99; D.BASE_TRIS = 80000; D.SCARS = [([(-2.6, 23.4, 9.5), (-3.2, 23.0, 7.6), (-3.0, 22.8, 5.6)], .14)]; D.LOW_MIN = .30
n0, n1 = up(16.6, 2.95), up(19.2, 3.0)
B.SPINE[:] = [(0, *n0, 1.72), (0, *n1, 1.95), (0, 21.2, 10.35, 2.25), (0, 23.6, 9.1, 2.95), (0, 26.4, 7.5, 3.9), (0, 30.5, 6.6, 4.9), (0, 36, 7.0, 5.0), (0, 42, 6.6, 4.9), (-3, 47, 5.2, 4.0), (-9, 47.6, 3.4, 2.9), (-14, 43, 2.3, 2.1), (-16, 36, 1.6, 1.5), (-15.4, 29, 1.1, 1.05), (-13.4, 23, .8, .75), (-11.6, 18, .55, .5), (-10.8, 14, .4, .3)]
ARM = [(5.0, 28.0, 7.4, 2.7), (7.5, 26.5, 4.8, 2.25), (8.3, 21.5, 2.7, 1.65), (7.2, 15.5, 1.75, 1.35), (6.2, 9.6, 1.25, 1.25)]
FING = [[(6.0, 9.4, 1.15, .85), (5.0, 7.2, 1.3, .62), (4.45, 5.5, .80, .50), (4.2, 4.5, .46, .42)], [(6.2, 9.4, 1.15, .85), (5.95, 6.6, 1.5, .68), (5.85, 4.6, .90, .54), (5.8, 3.4, .50, .46)], [(6.5, 9.4, 1.15, .85), (7.0, 6.9, 1.35, .64), (7.3, 5.1, .80, .51), (7.4, 4.1, .46, .42)], [(6.8, 10.2, 1.05, .72), (8.0, 9.0, .85, .52), (8.6, 8.2, .48, .38)]]
flip = lambda r: [(-x, *q) for x, *q in r]
ARMS = [ARM, flip(ARM)]; FINGERS = FING + [flip(r) for r in FING]
class Body(B.Body):
    def __init__(s, h): s.h = h; s.lo = A(-19, 1.0, -1); n = np.ceil((A(12, 53.5, 15.5) - s.lo) / h).astype(int); s.n = n; s.ax = [s.lo[i] + h * np.arange(n[i]) for i in range(3)]; s.g = np.full(tuple(n), 5.0, F32)
def sculpt(h):
    f = D.FLD = Body(h)
    for i, r in enumerate([B.SPINE] + ARMS + FINGERS): a = np.array(r, float); f.rope(a[:, :3], a[:, 3], .9 if i == 0 else 1.0 if i < 3 else .28); P, R = B.line(r); B.AX.append(np.concatenate([P, unit(np.gradient(P, axis=0)), R[:, None]], 1))
    for s in (1, -1):
        f.ball((3.9 * s, 29.5, 9.0), (2.7, 3.6, 3.2), 1.4); f.ball((2.1 * s, 25.0, 6.2), (2.0, 1.9, 2.6), 1.2)                                     # shoulder, chest muscle
        f.rope([(5.6 * s, 26.2, 7.2), (7.5 * s, 24.4, 5.2), (8.5 * s, 21.8, 3.6)], [.9, 1.0, .5], .8); f.rope([(8.6 * s, 21.0, 3.2), (8.1 * s, 17.5, 2.7), (7.0 * s, 13.6, 2.2)], [.6, .62, .35], .6)
        for a, b in ((n0, n1),): f.rope([(1.75 * s, a[0], a[1] + .4), (2.0 * s, b[0], b[1] + .2), (2.3 * s, 22.0, 9.6), (3.0 * s, 25.0, 8.6)], [.4, .42, .5, .6], .6)
        for r in FING: q = r[1]; f.ball((q[0] * s, q[1], q[2] + .22), (.55, .62, .45), .3)                                                       # knuckles
    f.ball((-6.0, 44, 5.5), (4.5, 5.5, 4.6), 1.4)
    P, R = B.line(B.SPINE, 14); d = unit(np.gradient(P, axis=0))
    for i in range(12, 72, 6): p, r = P[i], R[i]; u = unit(np.cross(A(1, 0, 0), d[i])); u = u if u[2] > 0 else -u; s = np.cross(d[i], u); f.rope([p + s * r * math.cos(a) + u * r * math.sin(a) for a in np.linspace(math.pi * .9, math.pi * 2.1, 11)], [.17 * math.sqrt(r / 3)] * 11, .7)
    X, Y, Z = np.meshgrid(*[a[::4] for a in f.ax], indexing='ij'); n = fbm(np.stack([X, Y, Z], -1), .5, 3).astype(F32) * .20; n = np.repeat(np.repeat(np.repeat(n, 4, 0), 4, 1), 4, 2)[:f.n[0], :f.n[1], :f.n[2]]
    for a in range(3):
        for _ in range(3): n = (np.roll(n, 1, a) + n + np.roll(n, -1, a)) / 3
    f.g += n * np.clip((f.ax[2][None, None, :] + 1) / 3, .2, 1).astype(F32); D.EYE['c'] = A(0, -90, 0); D.EYE['r'] = .5; D.NOSE.update(c=A(0, -90, 0)); D.say('body', f.g.shape); return f
def hidden(p):
    n = D.FLD.normal(p); return ((p[:, 2] < -.15) | (p[:, 1] > 34) & (n[:, 1] > .5) | (p[:, 1] > 38) | (p[:, 1] < n0[0] + .1) & (p[:, 2] > 6) | (n[:, 2] < -.8) & (p[:, 2] < 4)).astype(float)
def neckness(p): a = B.near(p); return a, sm(4.5, 2.5, np.abs(p[:, 0]) - .3 * a[:, 6]) * (p[:, 1] > 14) * (p[:, 1] < 34) * (p[:, 2] > 1.5)
def fire(p, n):
    """the seams of throat and chest: strongest in the middle, dying out to the shoulders"""
    q = 1 - np.abs(noise3(p, .55, 7)) * 2.4 + .25 * noise3(p, 2.0, 3); vein = sm(.35, .95, q); a, k = neckness(p); front = sm(.10, -.55, n[:, 2] * .8 + n[:, 1] * .75 + .3 * noise3(p, .35, 5)); return np.clip(k * front * (.30 + .70 * vein) * sm(1.4, 3.4, p[:, 2]), 0, 1)
def tone(p, n):
    q = fbm(p, .22, 3, 9); u = n[:, 2] + .35 * q; c = mixc(np.broadcast_to(D.BRONZE, p.shape), D.COAL, sm(-.3, .6, u)); c = mixc(c, A(.030, .052, .072), .7 * sm(.05, .45, fbm(p, .35, 3, 21)) * sm(-.1, .5, u)); a, k = neckness(p); low = k * sm(.10, -.6, n[:, 2] * .8 + n[:, 1] * .75); c = mixc(c, D.EMBER, .7 * low); return mixc(c, A(.105, .100, .098), .45 * sm(12, 5, p[:, 1]))
def scale_size(p, n): s = np.clip(.115 * B.near(p)[:, 6], .11, .46); return s * (1 + .35 * noise3(p, .5, 31))
def rows(f):
    P, R = B.line(B.SPINE, 14); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); d = unit(np.gradient(P, axis=0)); g = lambda y: [A(*[np.interp(y, L, q[:, i]) for i in range(3)]) for q in (P, d)] + [np.interp(y, L, R)]; out = []
    def side(y, sg): p, dd, r = g(y); u = unit(np.cross(A(1, 0, 0), dd)); u = u if u[2] > 0 else -u; return p, unit(np.cross(dd, u)), u * sg, r
    y = 2.2; pts = [[], []]; ss = []
    while y < L[-1] - 1.5:
        p, s, u, r = side(y, 1); z = .17 * r + .06; [pts[k].append(p + s * q * z * 1.25 + u * r) for k, q in enumerate((-1, 1))]; ss.append(z); y += z * 1.62 * 1.2
    out += [(f.snap(np.array(k), 5), np.array(ss), .40, .65, .5, 1.2) for k in pts]; y = 2.0; pts = []; ss = []
    while y < 17: p, s, u, r = side(y, -1); z = .42 * r ** .75; pts.append(p + u * r); ss.append(z); y += z * 1.62 * .5             # broad plates of throat and chest
    out.append((f.snap(np.array(pts), 6), np.array(ss), .24, 0., -.12, .55)); return out
D.inside = hidden; D.scale_size = scale_size; D.rows = rows; D.skin_tone = tone; H.FIRE = fire; H.GAP, H.RIM, H.WARM = .30, .74, .06; D.weights_at = lambda p, n=None: {'root': np.ones(len(p), F32), 'jaw': np.zeros(len(p), F32)}; D.flow = B.flow; D.lip = lambda y: np.full(np.shape(y), 99.); D.eye_d = D.nose_d = lambda p: np.full(len(p), 99.); D.sculpt = sculpt
B.MEM0, B.MEM1, B.BONE = A(.030, .010, .012), A(.105, .020, .016), A(.030, .030, .036)
W1 = {'root': 1.0}
def make(h):
    bpy.ops.wm.read_factory_settings(use_empty=True); f = sculpt(h); v, q = f.mesh(); D.say('skin', len(q)); n = f.normal(v)
    if np.einsum('ij,ij->i', n[q[:, 0]], np.cross(v[q[:, 1]] - v[q[:, 0]], v[q[:, 2]] - v[q[:, 0]])).sum() < 0: q = q[:, ::-1]
    q = q[(v[q][:, :, 2].max(1) > -.1) & (v[q][:, :, 1].min(1) < 47)]; used = np.unique(q); m = np.full(len(v), -1); m[used] = np.arange(len(used)); v = v[used]; q = m[q]; n = n[used]; g = D.scar(v); D.HI.add(v - n * (.06 * g)[:, None], q, mixc(tone(v, n) * .55, A(.20, .10, .09), g * .7), .60, 0, v * 1.4, D.weights_at(v), moss=fire(v, n))
    if D.FINAL: D.low_skin(v, q)
    if '--bare' in D.ARGS: return
    D.dress(f, v, q); P, R = B.line(B.SPINE, 14); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); d = unit(np.gradient(P, axis=0)); y = 2.6; i = 0
    while y < L[-1] - .6:   # blades along the back, like the ones on the neck
        p, dd = [A(*[np.interp(y, L, q_[:, a]) for a in range(3)]) for q_ in (P, d)]; r = np.interp(y, L, R); u = unit(np.cross(A(1, 0, 0), dd)); u = (u if u[2] > 0 else -u) if y < 32 else A(0, 0, 1); b = f.snap((p + u * r)[None], 6)[0]; hh = min(1.9, .55 * r + .35) * (1 + .15 * math.sin(i * 2.3)); w = .13 * hh + .05
        D.tube([b - u * .25, b + u * hh * .45 + dd * hh * .30, b + u * hh * .75 + dd * hh * .8, b + u * hh * .82 + dd * hh * 1.3], [w * 1.2, w, w * .55, .012], D.horn_shape(40 + i), D.horn_col(40 + i), .45, W1, lo=(8, 7), hi=(70, 28), flat=2.0, up=u); y += hh * .95; i += 1
    for j, r in enumerate(FINGERS):   # claws
        a, b = A(*r[-2][:3]), A(*r[-1][:3]); e = unit((b - a) * A(1, 1, 0)); w = r[-1][3]; D.tube([b - e * .25 + A(0, 0, .16), b + e * .55 + A(0, 0, .34), b + e * 1.35 + A(0, 0, .12), b + e * 1.95 + A(0, 0, -.44)], [w * .9, w * .78, w * .45, .02], D.horn_shape(70 + j, 14, .05), D.horn_col(70 + j, .5), .28, W1, lo=(14, 10), hi=(100, 40))
    for s in (1, -1):   # thorns on the forearm and the elbow
        for i, (x, y, z, l) in enumerate(((9.6, 23.6, 5.4, 1.5), (9.9, 21.0, 4.0, 1.2), (9.2, 18.0, 3.2, .95), (8.5, 15.4, 2.7, .75), (7.7, 13.0, 2.4, .55))): b = f.snap(A(x * s, y, z)[None], 6)[0]; e = unit(A(.55 * s, .75, .45)); w = .20 * l; D.tube([b - e * .2, b + e * l * .5, b + e * l + A(0, .1, .15) * l], [w * 1.2, w * .8, .012], D.horn_shape(120 + i, 6, .07), D.horn_col(20 + i), .46, W1, lo=(8, 7), hi=(60, 28))
        B.wing(f, (8.3 * s, 22.8, 13.6), [(14.6 * s, 26.5, 1.0), (14.8 * s, 32, 4.0), (13.0 * s, 38, 8.5), (9.5 * s, 43, 11.5), (4.5 * s, 46, 12.4)], (9.6 * s, 32.5, 13.4), (4.2 * s, 30.5, 11.0), 5 + s)
    H.dark(); D.say('high', D.HI.tris(), 'low', D.LO.tris())
def guests():
    """the head itself, lifted and turned as in the game"""
    bpy.ops.import_scene.fbx(filepath=os.path.join(D.OUT, 'dragon_head.fbx'), use_anim=False); hub = bpy.data.objects.new('hub', None); C.collection.objects.link(hub)
    for o in list(bpy.context.selected_objects):
        if o.parent is None: o.parent = hub
        if o.type != 'MESH': continue
        def pic(m, n, data=False): t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(D.OUT, f'dragon_head_{n}.png')); t.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return t.outputs[0]
        for i, s in enumerate(o.data.materials):
            m = bpy.data.materials.new('h'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; l = m.node_tree.links; k = s.name.lower(); l.new(pic(m, 'Eye' if 'eye' in k else 'Color'), b.inputs['Base Color'])
            if 'eye' in k: l.new(pic(m, 'Eye'), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2
            elif 'glow' in k: b.inputs['Emission Color'].default_value = (1, .3, .05, 1); b.inputs['Emission Strength'].default_value = 6
            else: l.new(pic(m, 'Glow'), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3; b.inputs['Roughness'].default_value = .42; nm = m.node_tree.nodes.new('ShaderNodeNormalMap'); l.new(pic(m, 'Normal', True), nm.inputs['Color']); l.new(nm.outputs[0], b.inputs['Normal'])
            o.data.materials[i] = m
    hub.rotation_euler = (math.radians(TILT), 0, 0); hub.location = (0, 0, LIFT)
def main():
    make(.16 if D.DRAFT else .085); high = D.HI.build('high', [H.hide()]); D.studio(); D.CAMS.update(game=((0, -34, 12), (0, 8, 6.4), 42, (1400, 900)), talk=((-5, -17, 5), (0, 9, 6.6), 32, (1400, 900)), side=((-34, 2, 14), (0, 20, 6), 36, (1400, 900)), neck=((-9, 8, 22), (0, 20, 10), 40, (1200, 900))); shots = D.SHOTS if '--shots' in D.ARGS else ['game', 'talk']
    for l in [o for o in C.scene.objects if o.type == 'LIGHT']: l.location.y += 4; l.data.energy *= 2.2; l.data.size *= 2
    if D.FINAL:
        for m in bpy.data.materials: m.name += '_high'
        size = 1024 if D.DRAFT else 4096; mats = []
        for n in ('Dragon', 'Dummy1', 'Dummy2'): m = bpy.data.materials.new(n); m.use_nodes = True; mats.append(m)
        low = D.LO.build('dragon_body', mats, False); D.active(low); low.modifiers.new('t', 'TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); D.say('low', len(low.data.polygons)); D.unwrap(low); hide_ = [o for o in C.scene.objects if o not in (high, low)]; [setattr(o, 'hide_render', True) for o in hide_]
        D.bake(high, low, size); bpy.data.objects.remove(high); [setattr(o, 'hide_render', False) for o in hide_]; C.scene.cycles.use_denoising = True; D.active(low); low.data.materials.pop(index=2); low.data.materials.pop(index=1)
        bpy.ops.export_scene.fbx(filepath=os.path.join(D.OUT, 'dragon_body.fbx'), use_selection=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
    guests(); [D.shoot(s, 'body_' + s) for s in shots]; D.say('done')
if __name__ == '__main__': main()
