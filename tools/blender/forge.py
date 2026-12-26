"""Model workshop (Blender 5.3, no window): sculpts the monsters of The Last Candle from simple parts, bakes colour, relief and shadow into
textures and gives them a skeleton that Unity reads as a human, so every move of the game works on them.
  blender -b -P tools/blender/forge.py -- goblin treant ...      (no names = all)   options: --draft (no baking, quick picture only)
Out: src/game/Assets/Game/Models/Forge/<name>/<name>.fbx + _Color/_Normal/_Mask.png, pictures in work/forge/<name>.png
All shapes are made here: own work, free to share."""
import bpy, sys, os, math, random, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector as V, Matrix, Euler, noise, Quaternion
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'src', 'game', 'Assets', 'Game', 'Models', 'Forge'); PICS = os.path.join(ROOT, 'work', 'forge')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; DRAFT = '--draft' in ARGS
C = bpy.context

# ------------------------------------------------------------------ materials (all procedural, baked later)
def mat(name, base, dark, scale=9.0, rough=0.75, metal=0.0, edge=None, spots=None, glow=0.0, bump=0.25, stretch=(1, 1, 1)):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; n.clear()
    out = n.new('ShaderNodeOutputMaterial'); b = n.new('ShaderNodeBsdfPrincipled'); l.new(b.outputs[0], out.inputs[0])
    m['metal'] = metal; m['rough'] = rough; m['glow'] = glow
    if glow > 0:
        b.inputs['Base Color'].default_value = (*base, 1); b.inputs['Emission Color'].default_value = (*base, 1); b.inputs['Emission Strength'].default_value = glow; m.diffuse_color = (*base, 1); return m
    tc = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch; l.new(tc.outputs['Object'], mp.inputs[0])
    big = n.new('ShaderNodeTexNoise'); big.inputs['Scale'].default_value = scale * 0.45; big.inputs['Detail'].default_value = 5; l.new(mp.outputs[0], big.inputs['Vector'])
    fine = n.new('ShaderNodeTexNoise'); fine.inputs['Scale'].default_value = scale * 6; fine.inputs['Detail'].default_value = 8; l.new(mp.outputs[0], fine.inputs['Vector'])
    r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = 0.36; r.color_ramp.elements[1].position = 0.64; r.color_ramp.elements[0].color = (*dark, 1); r.color_ramp.elements[1].color = (*base, 1); l.new(big.outputs[0], r.inputs[0]); col = r.outputs[0]
    def mix(a, f, c2, mode='MIX'):
        x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = mode; l.new(a, x.inputs[6]); l.new(f, x.inputs[0]) if not isinstance(f, float) else setattr(x.inputs[0], 'default_value', f)
        if isinstance(c2, tuple): x.inputs[7].default_value = (*c2, 1)
        else: l.new(c2, x.inputs[7])
        return x.outputs[2]
    def ramp(src, a, b2):
        q = n.new('ShaderNodeValToRGB'); q.color_ramp.elements[0].position = a; q.color_ramp.elements[1].position = b2; l.new(src, q.inputs[0]); return q.outputs[0]
    col = mix(col, 0.45, ramp(fine.outputs[0], 0.25, 0.8), 'OVERLAY')
    if spots:
        vo = n.new('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = scale * spots[1]; l.new(mp.outputs[0], vo.inputs['Vector']); col = mix(col, ramp(vo.outputs['Distance'], spots[2], spots[2] - 0.12), spots[0])
    ge = n.new('ShaderNodeNewGeometry'); pt = ge.outputs['Pointiness']
    col = mix(col, ramp(pt, 0.5, 0.42), tuple(c * 0.28 for c in dark)); e = edge or tuple(min(1, c * 1.55 + 0.03) for c in base); col = mix(col, ramp(pt, 0.52, 0.6), e)
    l.new(col, b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; m['col'] = col.node.name
    bu = n.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = bump; bu.inputs['Distance'].default_value = 0.01; l.new(fine.outputs[0], bu.inputs['Height']); l.new(bu.outputs[0], b.inputs['Normal'])
    m.diffuse_color = (*base, 1); return m

# ------------------------------------------------------------------ building blocks
class Kit:
    def __init__(s): s.q = 1.0; s.body = []; s.parts = []; s.J = {}; s.B = []
    def mesh(s, name, v, f, m=None, bone=None, smooth=True):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], f); me.update(); o = bpy.data.objects.new(name, me); C.collection.objects.link(o)
        for p in me.polygons: p.use_smooth = smooth
        if m: me.materials.append(m)
        if bone is None: s.body.append(o)
        else: o['bone'] = bone; s.parts.append(o)
        return o
    def tube(s, pts, rad, m=None, bone=None, n=12, flat=1.0, up=V((0, 0, 1)), smooth=True, close=True):
        n = max(4 if n < 6 else 5, round(n * s.q))
        """a skin around a line of points; flat < 1 = thinner in one direction"""
        pts = [V(p) for p in pts]; vs = []; fs = []; k = len(pts); last = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, k - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(up); a = d.cross(V((0, 1, 0.01))) if a.length < 0.05 else a; a.normalize()
            if last and a.dot(last) < 0: a = -a
            last = a; b = d.cross(a).normalized(); r = rad[i] if hasattr(rad, '__len__') else rad
            for j in range(n): t = j * math.tau / n; vs.append(p + a * math.cos(t) * r + b * math.sin(t) * r * flat)
        for i in range(k - 1):
            for j in range(n): q = (j + 1) % n; fs.append((i * n + j, i * n + q, (i + 1) * n + q, (i + 1) * n + j))
        if close: fs.append(tuple(reversed(range(n)))); fs.append(tuple(range((k - 1) * n, k * n)))
        return s.mesh('tube', vs, fs, m, bone, smooth)
    def ball(s, c, r, m=None, bone=None, rot=(0, 0, 0), seg=20, cut=None):
        seg = max(8, round(seg * s.q))
        """ellipsoid; cut = keep only the part where cut(point) is true (shell for armour)"""
        r = (r, r, r) if not hasattr(r, '__len__') else r; q = Euler([math.radians(a) for a in rot]).to_matrix(); vs = []; fs = []; rings = seg // 2; c = V(c)
        for i in range(rings + 1):
            a = math.pi * i / rings
            for j in range(seg): t = math.tau * j / seg; vs.append(c + q @ V((r[0] * math.sin(a) * math.cos(t), r[1] * math.sin(a) * math.sin(t), r[2] * math.cos(a))))
        for i in range(rings):
            for j in range(seg):
                k = (j + 1) % seg; f = (i * seg + j, (i + 1) * seg + j, (i + 1) * seg + k, i * seg + k)
                if cut is None or all(cut(vs[x] - c) for x in f): fs.append(f)
        o = s.mesh('ball', vs, fs, m, bone)
        if cut: md = o.modifiers.new('t', 'SOLIDIFY'); md.thickness = 0.012; md.offset = 1
        return o
    def limb(s, a, b, ra, rb, m=None, bone=None, bulge=0.0, at=0.35, n=14):
        a = V(a); b = V(b); k = 9 if s.q >= 1 else 4; pts = [a.lerp(b, i / (k - 1)) for i in range(k)]; rad = [ra + (rb - ra) * i / (k - 1) + bulge * math.exp(-((i / (k - 1) - at) / 0.22) ** 2) for i in range(k)]; s.ball(a, ra, m, bone); s.ball(b, rb, m, bone); return s.tube(pts, rad, m, bone, n)
    def spike(s, a, b, r, m, bone, bend=(0, 0, 0), n=8, k=7):
        a = V(a); b = V(b); bend = V(bend); pts = [a.lerp(b, i / (k - 1)) + bend * math.sin(math.pi * i / (k - 1)) for i in range(k)]; return s.tube(pts, [max(0.0015, r * (1 - i / (k - 1)) ** 0.8) for i in range(k)], m, bone, n)
    def lathe(s, prof, c, m, bone, n=40, fold=0.0, folds=9, sq=(1, 1), seed=0, thick=0.0, jag=0.0):
        """turned shape: list of (radius, height); folds make cloth"""
        vs = []; fs = []; k = len(prof); c = V(c); rnd = random.Random(seed); ph = rnd.random() * 9; jg = [rnd.random() for _ in range(n)]
        for i, (r, z) in enumerate(prof):
            w = (i / (k - 1)) ** 1.3 if fold else 0
            for j in range(n): t = math.tau * j / n; q = r * (1 + fold * w * (math.sin(folds * t + ph) + 0.5 * math.sin((folds * 2 + 1) * t + ph * 2))); vs.append(c + V((math.cos(t) * q * sq[0], math.sin(t) * q * sq[1], z - (jag * jg[j] if i == k - 1 else 0))))
        for i in range(k - 1):
            for j in range(n): q = (j + 1) % n; fs.append((i * n + j, (i + 1) * n + j, (i + 1) * n + q, i * n + q))
        o = s.mesh('lathe', vs, fs, m, bone)
        if thick: md = o.modifiers.new('t', 'SOLIDIFY'); md.thickness = thick; md.offset = 1
        return o
    def box(s, c, size, m, bone, rot=(0, 0, 0), bevel=0.006):
        q = Euler([math.radians(a) for a in rot]).to_matrix(); h = V(size) / 2; vs = [V(c) + q @ V((x * h.x, y * h.y, z * h.z)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]; o = s.mesh('box', vs, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, bone, False)
        if bevel <= 0: return o
        md = o.modifiers.new('b', 'BEVEL'); md.width = bevel; md.segments = 2; return o
    def ring(s, c, r, t, m, bone, axis='Z', n=36, arc=(0, 360), sq=(1, 1)):
        pts = []; a0, a1 = math.radians(arc[0]), math.radians(arc[1]); full = arc[1] - arc[0] >= 360; c = V(c)
        for i in range(n + 1): a = a0 + (a1 - a0) * i / n; x, y = math.cos(a) * r * sq[0], math.sin(a) * r * sq[1]; pts.append(c + (V((x, y, 0)) if axis == 'Z' else V((x, 0, y)) if axis == 'Y' else V((0, x, y))))
        return s.tube(pts, t, m, bone, 8, close=not full)
    def both(s, fn):
        for sd, x in (('L', 1), ('R', -1)): fn(sd, x)

    # -------------------------------------------------------------- skeleton: 1.8 m tall, looks to -Y, arms straight out
    def rig(s, leg=0.9, hipw=0.1, torso=0.52, shw=0.2, arm=0.56, neck=0.09, headr=0.12, hunch=0.03, hand=0.17):
        h = leg + 0.03; J = s.J; J['Hips'] = V((0, 0, h)); J['Spine'] = V((0, 0, h + torso * 0.2)); J['Chest'] = V((0, -hunch * 0.2, h + torso * 0.52)); J['Neck'] = V((0, -hunch * 0.75, h + torso)); J['Head'] = V((0, -hunch, h + torso + neck)); J['Top'] = J['Head'] + V((0, 0, headr * 2))
        def side(sd, x):
            sh = h + torso * 0.86; y = -hunch * 0.55; J['Shoulder.' + sd] = V((0.04 * x, y, sh)); J['UpperArm.' + sd] = V((shw * x, y, sh)); J['LowerArm.' + sd] = V(((shw + arm * 0.5) * x, y + 0.012, sh)); J['Hand.' + sd] = V(((shw + arm) * x, y, sh)); J['HandEnd.' + sd] = V(((shw + arm + hand) * x, y, sh))
            J['UpperLeg.' + sd] = V((hipw * x, 0, leg)); J['LowerLeg.' + sd] = V((hipw * x * 1.05, -0.012, leg * 0.52)); J['Foot.' + sd] = V((hipw * x * 1.1, 0.02, 0.085)); J['Toes.' + sd] = V((hipw * x * 1.12, -0.12, 0.03)); J['ToesEnd.' + sd] = V((hipw * x * 1.12, -0.2, 0.03))
        s.both(side); ch = [('Hips', 'Spine', None), ('Spine', 'Chest', 'Hips'), ('Chest', 'Neck', 'Spine'), ('Neck', 'Head', 'Chest'), ('Head', 'Top', 'Neck')]
        for d in 'LR': ch += [(f'Shoulder.{d}', f'UpperArm.{d}', 'Chest'), (f'UpperArm.{d}', f'LowerArm.{d}', f'Shoulder.{d}'), (f'LowerArm.{d}', f'Hand.{d}', f'UpperArm.{d}'), (f'Hand.{d}', f'HandEnd.{d}', f'LowerArm.{d}'), (f'UpperLeg.{d}', f'LowerLeg.{d}', 'Hips'), (f'LowerLeg.{d}', f'Foot.{d}', f'UpperLeg.{d}'), (f'Foot.{d}', f'Toes.{d}', f'LowerLeg.{d}'), (f'Toes.{d}', f'ToesEnd.{d}', f'Foot.{d}')]
        s.B = ch; return J

    # -------------------------------------------------------------- flesh
    def flesh(s, bulk=1.0, belly=0.0, muscle=1.0, legs=1.0, arms=1.0, chest=1.0, claws=None, feet=1.0, fingers=3):
        J = s.J; H = J['Hips']; Ch = J['Chest']; N = J['Neck']; k = bulk; wide = abs(J['UpperArm.L'].x)
        s.ball(H + V((0, 0.005, 0.02)), (0.15 * k, 0.115 * k, 0.11)); s.ball((H + Ch) / 2 + V((0, -0.01, 0)), (0.13 * k, 0.1 * k, 0.17)); s.ball(Ch + V((0, 0, 0.05)), (0.19 * k * chest * wide / 0.2, 0.125 * k * chest, 0.17)); s.ball(Ch.lerp(N, 0.75), (0.17 * wide / 0.2, 0.09 * k, 0.075)); s.limb(N + V((0, 0.01, -0.03)), J['Head'] + V((0, 0, 0.02)), 0.075 * k, 0.062 * k)
        if belly: s.ball(H + V((0, -0.05 - belly * 0.3, 0.13)), (0.17 * k + belly * 0.4, 0.13 + belly * 0.6, 0.19))
        def side(d, x):
            U, E, W, Q = (J[b + d] for b in ('UpperArm.', 'LowerArm.', 'Hand.', 'HandEnd.')); a = arms; s.ball(U + V((-0.01 * x, 0, 0.005)), 0.078 * a * muscle); s.limb(U, E, 0.062 * a, 0.046 * a, bulge=0.02 * muscle * a, at=0.45); s.limb(E, W, 0.05 * a, 0.033 * a, bulge=0.016 * muscle * a, at=0.25)
            s.ball(W.lerp(Q, 0.3), (0.055 * a, 0.045 * a, 0.03 * a))
            for i in range(fingers + 1):
                if i == fingers: p0 = W.lerp(Q, 0.15) + V((0, -0.035 * a, 0)); d1 = V((0.5 * x, -0.8, -0.35)).normalized()
                else: p0 = W.lerp(Q, 0.5) + V((0, (i - (fingers - 1) / 2) * 0.03 * a, 0)); d1 = V((1 * x, (i - (fingers - 1) / 2) * 0.12, -0.25)).normalized()
                L = (0.045 if i < fingers else 0.035) * a; p1 = p0 + d1 * L; p2 = p1 + (d1 + V((0, 0, -0.9))).normalized() * L; s.limb(p0, p1, 0.016 * a, 0.014 * a, n=8); s.limb(p1, p2, 0.014 * a, 0.01 * a, n=8)
                if claws: s.spike(p2 - V((0, 0, -0.005)), p2 + (d1 * 0.5 + V((0, 0, -1))).normalized() * 0.045 * a, 0.0095 * a, claws, 'Hand.' + d, n=6)
            if muscle > 0.9: s.ball(Ch + V((0.085 * x * k, -0.085 * k * chest, 0.06)), (0.09 * k, 0.05 * k, 0.07)); s.ball(Ch + V((0.1 * x * k, 0.07 * k, 0.05)), (0.085 * k, 0.05 * k, 0.12))
            T, K, F, O, OE = (J[b + d] for b in ('UpperLeg.', 'LowerLeg.', 'Foot.', 'Toes.', 'ToesEnd.')); g = legs; s.limb(T + V((0, 0, 0.0)), K, 0.092 * g, 0.055 * g, bulge=0.014 * g * muscle, at=0.3); s.limb(K, F, 0.055 * g, 0.036 * g, bulge=0.022 * g * muscle, at=0.28); s.ball(K + V((0, -0.02, 0)), 0.05 * g); s.ball(F + V((0, 0.02, -0.03)), (0.04 * g * feet, 0.05 * g, 0.045))
            for i in range(3):
                off = V(((i - 1) * 0.03 * g * feet, 0, 0)); s.limb(F + V((0, -0.02, -0.03)), O + off + V((0, 0, 0.005)), 0.036 * g, 0.024 * g, n=8); s.limb(O + off, OE + off * 1.3 + V((0, 0.02, -0.004)), 0.022 * g, 0.016 * g, n=8)
                if claws: s.spike(OE + off * 1.3 + V((0, 0.015, 0.0)), OE + off * 1.4 + V((0, -0.045, -0.018)), 0.011 * g, claws, 'Toes.' + d, n=6)
        s.both(side)
    def eyes(s, at, r, m, lid=True):
        for x in (1, -1): s.ball((at[0] * x, at[1], at[2]), r, m, 'Head', seg=12)
    def tatters(s, z, r, length, m, bone='Hips', n=11, seed=1, sq=(1, 0.8), gap=0.12, c=(0, 0)):
        rnd = random.Random(seed)
        for i in range(n):
            a = math.tau * i / n; w = math.tau * r / n * (0.62 + 0.3 * rnd.random()); L = length * (0.55 + 0.6 * rnd.random()); vs = []; fs = []; ks = 6; t = V((-math.sin(a), math.cos(a), 0)); o = V((math.cos(a) * sq[0], math.sin(a) * sq[1], 0))
            for k in range(ks + 1):
                f = k / ks; q = V((c[0], c[1], z)) + o * (r * (1 + 0.25 * f) + 0.012 * math.sin(k * 1.7 + i)) + V((0, 0, -L * f)); ww = w * (1 - 0.55 * f ** 2) * (1 + 0.15 * math.sin(k * 2 + i)); vs += [q - t * ww, q + t * ww]
            for k in range(ks): fs.append((k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2))
            x = s.mesh('rag', vs, fs, m, 'near'); md = x.modifiers.new('t', 'SOLIDIFY'); md.thickness = 0.008
    def blade(s, d, L, w, m, grip, guard=None, off=0.0, kind='sword'):
        """weapon in a fist: points forwards (-Y) while the arms are straight out"""
        J = s.J; b = 'Hand.' + d; x = 1 if d == 'L' else -1; p = J[b].lerp(J['HandEnd.' + d], 0.55) + V((0, 0, -0.03)); f = V((0, -1, 0)); s.tube([p - f * 0.12, p + f * 0.1], 0.013, grip, b, 8); s.ball(p - f * 0.13, 0.021, guard or m, b, seg=10)
        if kind == 'sword' or kind == 'dagger' or kind == 'cleaver':
            if guard: s.box(p + f * 0.105, (0.03, 0.025, 0.15 if kind != 'dagger' else 0.09), guard, b)
            n = 9; vs = []; fs = []
            for i in range(n + 1):
                t = i / n; ww = w * (1 - 0.25 * t if t < 0.8 else (1 - t) / 0.2 * 0.8 + 0.001); ww = w * (0.7 + 0.6 * t) * (1 if t < 0.93 else 0.5) if kind == 'cleaver' else ww; y = p + f * (0.11 + L * t) + V((0, 0, (0.05 * math.sin(t * 2.4) if kind == 'dagger' else 0))); vs += [y + V((0, 0, ww)), y + V((0.009 * (1 - t * 0.6), 0, 0)), y - V((0, 0, ww)), y - V((0.009 * (1 - t * 0.6), 0, 0))]
            for i in range(n):
                for j in range(4): q = (j + 1) % 4; fs.append((i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + q, i * 4 + q))
            fs += [(0, 1, 2, 3), (n * 4 + 3, n * 4 + 2, n * 4 + 1, n * 4)]; s.mesh('blade', vs, fs, m, b, False)
        return p, f, b

def fur(s, m, pts, L, r, seed=3):
    rnd = random.Random(seed)
    for (p, d, b, k) in pts:
        d = V(d).normalized(); q = V((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * 0.35; s.spike(V(p) - d * 0.015, V(p) + (d + q).normalized() * L * k * rnd.uniform(0.7, 1.2), r * k, m, b, bend=(0, 0, -0.01), n=5, k=4)

def shape_noise(o, amp, scale, ridge=0.0, squash=(1, 1, 1), fine=0.0):
    me = o.data; me.calc_loop_triangles(); no = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, no):
        p = V((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2])) * scale; a = noise.fractal(p, 1.0, 2.0, 5) * amp
        if ridge: a += (1 - abs(noise.noise(p * 1.7)) * 2) ** 3 * ridge - ridge * 0.4
        if fine: a += noise.noise(p * 9) * fine
        v.co += n * a

from creatures import MAKE, BODY   # noqa: E402  (the list of monsters)
import cast, table, objects   # noqa: E402,F401  (undead, beasts, bosses: adds to the same list)

# ------------------------------------------------------------------ finish: join, weights, bake, export
def active(o, more=()):
    bpy.ops.object.select_all(action='DESELECT')
    for x in more: x.select_set(True)
    o.select_set(True); C.view_layer.objects.active = o
def flat(o):
    active(o)
    for md in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
def join(objs, name):
    for o in objs: flat(o)
    active(objs[0], objs); bpy.ops.object.join() if len(objs) > 1 else None; o = C.view_layer.objects.active; o.name = name; return o
def seg_dist(p, a, b):
    d = b - a; t = max(0, min(1, (p - a).dot(d) / max(1e-9, d.length_squared))); return (p - a - d * t).length

def weights(o, k, soft, names=None):
    """every point follows the nearest bones; soft = how wide the joints blend"""
    J = k.J; segs = [(b, J[b], J[e]) for b, e, _ in k.B if names is None or b.split('.')[0] in names]; g = {b: o.vertex_groups.new(name=b) for b, _, _ in k.B}
    for v in o.data.vertices:
        ds = sorted((max(0.004, seg_dist(v.co, a, b)), n) for n, a, b in segs)[:4]; d0 = ds[0][0]; w = [((d0 / d) ** soft, n) for d, n in ds]; t = sum(x for x, _ in w)
        for x, n in w:
            if x / t > 0.03: g[n].add([v.index], x / t, 'REPLACE')

def image(name, size, data=False):
    im = bpy.data.images.new(name, size, size, alpha=False); im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return im

def gpu(sc):
    try:
        pr = C.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)

def bake_all(high, low, name, size, folder):
    sc = C.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.use_denoising = False
    gpu(sc)
    slots = [m for m in low.data.materials]; res = {}; bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = 0.022; bk.max_ray_distance = 0.06; bk.margin = 8
    solid = [i for i, m in enumerate(slots) if m and m.get('glow', 0) == 0]; tm = bpy.data.materials.new(name); tm.use_nodes = True; nt = tm.node_tree; tex = nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active = tex
    for i in solid: low.data.materials[i] = tm
    glow = []
    for i, m in enumerate(slots):
        if i not in solid: q = m.copy(); q.use_nodes = True; t = q.node_tree.nodes.new('ShaderNodeTexImage'); t.image = image('x', 16); q.node_tree.nodes.active = t; low.data.materials[i] = q; glow.append((i, m))
    def emit(mode):
        """show colour / shine / metal as pure light so the bake takes it exactly"""
        for m in {x for x in high.data.materials if x}:
            n = m.node_tree.nodes; l = m.node_tree.links; out = next(x for x in n if x.type == 'OUTPUT_MATERIAL'); e = n.get('BakeE') or n.new('ShaderNodeEmission'); e.name = 'BakeE'; l.new(e.outputs[0], out.inputs[0]); [l.remove(q) for q in e.inputs[0].links]
            if mode == 'col' and m.get('col'): l.new(n[m['col']].outputs[2], e.inputs[0])
            elif mode == 'col': e.inputs[0].default_value = (*m.diffuse_color[:3], 1)
            else: e.inputs[0].default_value = (m.get('metal', 0), m.get('metal', 0), m.get('metal', 0), 1) if mode == 'metal' else ((1 - m.get('rough', 0.7)),) * 3 + (1,)
    def normal_out():
        for m in {x for x in high.data.materials if x}:
            n = m.node_tree.nodes; l = m.node_tree.links; out = next(x for x in n if x.type == 'OUTPUT_MATERIAL'); l.new(next(x for x in n if x.type == 'BSDF_PRINCIPLED').outputs[0], out.inputs[0])
    def run(kind, key, data, samples=1):
        im = image(name + key, size, data); tex.image = im; sc.cycles.samples = samples; active(low, [high]); bpy.ops.object.bake(type=kind); res[key] = im
    normal_out(); run('NORMAL', '_Normal', True); run('AO', '_ao', True, 24); emit('col'); run('EMIT', '_Color', False); emit('metal'); run('EMIT', '_metal', True); emit('gloss'); run('EMIT', '_gloss', True); normal_out()
    import numpy as np
    def arr(k): a = np.empty(size * size * 4, dtype=np.float32); res[k].pixels.foreach_get(a); return a.reshape(-1, 4)
    ao, me, gl, co = arr('_ao'), arr('_metal'), arr('_gloss'), arr('_Color'); co[:, :3] *= (0.45 + 0.55 * ao[:, :1]); res['_Color'].pixels.foreach_set(co.ravel()); mk = np.stack([me[:, 0], ao[:, 0], np.zeros(len(me), np.float32), gl[:, 0]], 1); mi = bpy.data.images.new(name + '_Mask', size, size, alpha=True); mi.colorspace_settings.name = 'Non-Color'; mi.alpha_mode = 'CHANNEL_PACKED'; mi.pixels.foreach_set(mk.ravel()); res['_Mask'] = mi
    for k in ('_Color', '_Normal', '_Mask'): im = res[k]; im.filepath_raw = os.path.join(folder, name + k + '.png'); im.file_format = 'PNG'; im.save()
    b = nt.nodes['Principled BSDF']; tex.image = res['_Color']; nt.links.new(tex.outputs[0], b.inputs['Base Color']); nn = nt.nodes.new('ShaderNodeTexImage'); nn.image = res['_Normal']; nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(nn.outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = 0.65
    for i, m in glow: low.data.materials[i] = m

def light_and_shoot(name, tall):
    sc = C.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; gpu(sc)   # Cycles: the quick renderer crashed the driver next to Unity
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.05, 0.045, 0.05, 1)
    for a, e, c in (((52, 0, -38), 4.0, (1, 0.88, 0.74)), ((60, 0, 150), 3.0, (0.55, 0.7, 1)), ((70, 0, 60), 1.0, (1, 0.7, 0.5))):
        l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.color = c; o = bpy.data.objects.new('l', l); o.rotation_euler = [math.radians(x) for x in a]; C.collection.objects.link(o)
    cam = bpy.data.cameras.new('c'); cam.lens = 60; co = bpy.data.objects.new('c', cam); C.collection.objects.link(co); sc.camera = co; sc.render.resolution_x = 560; sc.render.resolution_y = 560; sc.view_settings.view_transform = 'Standard'; os.makedirs(PICS, exist_ok=True)
    for tag, an in (('front', 24), ('back', 205)):
        a = math.radians(an); d = V((math.sin(a), -math.cos(a), 0.22)).normalized(); mid = V((0, 0, tall * 0.5)); co.location = mid + d * tall * 2.15; co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(PICS, f'{name}_{tag}.png'); bpy.ops.render.render(write_still=True)

def make(name):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(7); k = Kit(); opt = dict(voxel=0.011, smooth=5, amp=0.006, scale=9, ridge=0.0, squash=(1, 1, 1), fine=0.0012, tris=9000, size=1024, soft=5.0, skin=None); opt.update(MAKE[name](k) or {})
    body = None
    if k.body:
        body = join(k.body, 'body'); active(body); md = body.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = opt['voxel']; md.use_smooth_shade = True; ms = body.modifiers.new('s', 'SMOOTH'); ms.factor = 0.5; ms.iterations = opt['smooth']; flat(body); shape_noise(body, opt['amp'], opt['scale'], opt['ridge'], opt['squash'], opt['fine']); body.data.materials.clear(); body.data.materials.append(opt['skin']); [setattr(p, 'use_smooth', True) for p in body.data.polygons]
    lows = []
    if body:
        lo = body.copy(); lo.data = body.data.copy(); C.collection.objects.link(lo); d = lo.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, opt['tris'] / max(1, len(lo.data.polygons) * 2)); flat(lo); weights(lo, k, opt['soft']); lows.append(lo)
    for o in k.parts:
        flat(o); q = o.copy(); q.data = o.data.copy(); C.collection.objects.link(q); b = o['bone']
        if b == 'near': weights(q, k, 3.0, opt.get('cloth', ('Hips', 'UpperLeg', 'LowerLeg', 'Spine')))
        else:
            for n, _, _ in k.B: q.vertex_groups.new(name=n)
            q.vertex_groups[b].add(list(range(len(q.data.vertices))), 1, 'REPLACE')
        lows.append(q)
    low = join(lows, name); cap = opt.get('cap', 15000); nt = sum(len(p.vertices) - 2 for p in low.data.polygons)
    if nt > cap: active(low); md = low.modifiers.new('c', 'DECIMATE'); md.ratio = cap / nt; bpy.ops.object.modifier_apply(modifier='c')
    high = join(([body] if body else []) + k.parts, 'high'); tall = max(v.co.z for v in low.data.vertices); folder = os.path.join(OUT, name); os.makedirs(folder, exist_ok=True)
    if not DRAFT:
        active(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.004); bpy.ops.object.mode_set(mode='OBJECT'); bake_all(high, low, name, opt['size'], folder)
    bpy.data.objects.remove(high); ar = bpy.data.armatures.new('Rig'); ro = bpy.data.objects.new('Rig', ar); C.collection.objects.link(ro); active(ro); bpy.ops.object.mode_set(mode='EDIT')
    for b, e, p in k.B:
        eb = ar.edit_bones.new(b); eb.head = k.J[b]; eb.tail = k.J[e] if (k.J[e] - k.J[b]).length > 0.01 else k.J[b] + V((0, 0, 0.05))
        if p: eb.parent = ar.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT'); low.parent = ro; am = low.modifiers.new('Armature', 'ARMATURE'); am.object = ro
    if opt.get('anim'): opt['anim'](ro, k)
    # one material for the skin, one for what glows
    ntri = sum(len(p.vertices) - 2 for p in low.data.polygons)
    if not DRAFT:
        active(low); C.view_layer.objects.active = low; bpy.ops.object.material_slot_remove_unused(); names = [m.name for m in low.data.materials]
        active(ro, [low]); bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + '.fbx'), use_selection=True, add_leaf_bones=False, bake_anim=bool(opt.get('anim')), bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0.0, mesh_smooth_type='FACE', object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
    light_and_shoot(name, tall); print(f'FORGE {name}: {ntri} triangles, {len(low.data.materials)} materials, {tall:.2f} m, {time.time() - t0:.0f} s')

def make_object(name):
    """a thing without bones: joined, baked, saved as FBX in Models/Objects/<name>"""
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(7); k = Kit(); objects.OBJ[name](k); lows = []
    for o in k.parts: flat(o); q = o.copy(); q.data = o.data.copy(); C.collection.objects.link(q); lows.append(q)
    low = join(lows, name); nt = sum(len(p.vertices) - 2 for p in low.data.polygons); folder = os.path.join(OUT, '..', 'Objects', name)
    cap = {'village_flower_cart': 15000, 'brass_gear_pile': 12000, 'crypt_bone_pile': 12000}.get(name, 7500)
    if nt > cap: active(low); md = low.modifiers.new('c', 'DECIMATE'); md.ratio = cap / nt; bpy.ops.object.modifier_apply(modifier='c')
    high = join(k.parts, 'high'); tall = max(max(v.co.z for v in low.data.vertices), max(max(abs(v.co.x), abs(v.co.y)) for v in low.data.vertices) * 1.9, .5); os.makedirs(folder, exist_ok=True)
    if not DRAFT:
        active(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.004); bpy.ops.object.mode_set(mode='OBJECT'); bake_all(high, low, name, 512, folder)
    bpy.data.objects.remove(high)
    if not DRAFT: active(low); bpy.ops.object.material_slot_remove_unused(); bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + '.fbx'), use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    light_and_shoot(name, tall); print(f'FORGE {name}: {nt} triangles, {time.time() - t0:.0f} s')

if '--objects' in ARGS: MAKE = objects.OBJ; make = make_object; OUT_ = os.path.join(OUT, '..', 'Objects')
else: OUT_ = OUT
names = [a for a in ARGS if not a.startswith('--')] or (list(table.TABLE) if '--table' in ARGS else list(MAKE))
if '--missing' in ARGS: names = [n for n in names if not os.path.exists(os.path.join(OUT_, n, n + '.fbx'))]
for n in names:
    try: make(n)
    except Exception as e: import traceback; print(f'FORGE FAILED {n}: {type(e).__name__} {e}'); traceback.print_exc(limit=-2)
