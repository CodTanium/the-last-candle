"""The old stone of Candlepeak (Blender 5.3, no window): temple front, round terrace, steps, broken arches, walls, moss rocks, palms, stall.
Every block is its own shape. No textures: the colour attribute carries  R = shade in corners (baked), G = shade of this block, B = moss / wind.
Unity puts photo stone on it from three sides (Shaders/Carved.shader).
  blender -b -P tools/blender/ruins.py -- [names] [--draft]        Out: src/game/Assets/Game/Models/Ruins/<name>.fbx, pictures in src/game/Temp/ruins
All shapes are made here: own work, free to share."""
import bpy, sys, os, math, random, time
from mathutils import Vector as V, Euler, noise
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ROOT, 'src', 'game', 'Assets', 'Game', 'Models', 'Ruins'); PICS = os.path.join(ROOT, 'src', 'game', 'Temp', 'ruins')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; DRAFT = '--draft' in ARGS
T = math.tau; cos, sin, pi = math.cos, math.sin, math.pi
SHOW = dict(Stone=(.34, .30, .23), Trim=(.36, .21, .14), Floor=(.33, .28, .22), Rock=(.2, .2, .18), Wood=(.16, .09, .05), Iron=(.05, .05, .055), Leaf=(.1, .26, .04), Hedge=(.05, .15, .05), Bark=(.25, .18, .11), ClothA=(.42, .13, .07), ClothB=(.17, .12, .2), Clay=(.4, .2, .11), Fire=(1, .42, .08), Glass=(1, .6, .15), Void=(.01, .01, .012))
MAKE = {}
def piece(f): MAKE[f.__name__] = f; return f

class Pile:
    def __init__(s, seed=1): s.v = []; s.f = []; s.m = []; s.sm = []; s.g = []; s.b = []; s.r = random.Random(seed); s.mats = []
    def mat(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def out(s, vs, fs):
        """faces look outward (closed shapes) or up (flat ones)"""
        mid = sum((V(p) for p in vs), V()) / len(vs); vol = 0; up = 0
        for f in fs:
            a = V(vs[f[0]]) - mid
            for i in range(1, len(f) - 1): n = (V(vs[f[i]]) - V(vs[f[0]])).cross(V(vs[f[i + 1]]) - V(vs[f[0]])); vol += a.dot(n); up += n.z
        return fs if (up > 0 if abs(vol) < 1e-7 else vol > 0) else [f[::-1] for f in fs]
    def add(s, vs, fs, m, g=None, b=0.0, smooth=False):
        o = len(s.v); g = s.r.uniform(0, 1) if g is None else g; s.v += [V(p) for p in vs]; s.g += [g] * len(vs); s.b += list(b) if hasattr(b, '__len__') else [b] * len(vs)
        k = s.mat(m); s.f += [tuple(i + o for i in f) for f in fs]; s.m += [k] * len(fs); s.sm += [smooth] * len(fs)
    def block(s, c, size, m='Stone', rot=(0, 0, 0), bev=.035, wear=.014, g=None, b=0.0, turn=None):
        """a hewn block: bevelled box with worn corners"""
        h = [x / 2 for x in size]; e = min(bev, min(h) * .7); q = Euler([math.radians(a) for a in rot]).to_matrix(); c = V(c); vs = []; ix = {}
        if turn is not None: q = turn @ q
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    j = V([s.r.uniform(-wear, wear) for _ in range(3)]); chip = 1 + (s.r.random() < .12) * s.r.uniform(.5, 1.6)
                    for a in range(3): d = [e * chip] * 3; d[a] = 0; ix[(a, sx, sy, sz)] = len(vs); vs.append(c + q @ (V((sx * (h[0] - d[0]), sy * (h[1] - d[1]), sz * (h[2] - d[2]))) + j))
        I = lambda a, x, y, z: ix[(a, x, y, z)]; fs = []
        for k in (-1, 1):
            fs += [(I(0, k, -1, -1), I(0, k, 1, -1), I(0, k, 1, 1), I(0, k, -1, 1)), (I(1, -1, k, -1), I(1, -1, k, 1), I(1, 1, k, 1), I(1, 1, k, -1)), (I(2, -1, -1, k), I(2, 1, -1, k), I(2, 1, 1, k), I(2, -1, 1, k))]
            for r in (-1, 1):
                fs += [(I(0, k, r, -1), I(0, k, r, 1), I(1, k, r, 1), I(1, k, r, -1)), (I(0, k, -1, r), I(0, k, 1, r), I(2, k, 1, r), I(2, k, -1, r)), (I(1, -1, k, r), I(1, 1, k, r), I(2, 1, k, r), I(2, -1, k, r))] + [(I(0, k, r, u), I(1, k, r, u), I(2, k, r, u)) for u in (-1, 1)]
        out = []
        for f in fs:
            n = (vs[f[1]] - vs[f[0]]).cross(vs[f[2]] - vs[f[0]]); mid = sum((vs[i] for i in f), V()) / len(f); out.append(f if n.dot(mid - c) > 0 else f[::-1])
        s.add(vs, out, m, g, b)
    def lathe(s, prof, c, m, n=24, g=None, b=0.0, smooth=True, wob=None, a0=0, a1=T):
        c = V(c); full = abs(a1 - a0 - T) < 1e-4; k = n if full else n + 1; vs = []
        for r, z in prof:
            for i in range(k): a = a0 + (a1 - a0) * i / n; q = r * (wob(a, z) if wob else 1); vs.append(c + V((cos(a) * q, sin(a) * q, z)))
        fs = [(j * k + i, j * k + (i + 1) % k, (j + 1) * k + (i + 1) % k, (j + 1) * k + i) for j in range(len(prof) - 1) for i in range(n)]
        s.add(vs, s.out(vs, fs), m, g, b, smooth)
    def tube(s, pts, rad, m, n=8, g=None, b=0.0, smooth=True):
        pts = [V(p) for p in pts]; vs = []; k = len(pts); last = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, k - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(V((0, 0, 1))); a = d.cross(V((0, 1, .01))) if a.length < .05 else a; a.normalize(); a = -a if last and a.dot(last) < 0 else a; last = a; w = d.cross(a); r = rad[i] if hasattr(rad, '__len__') else rad
            vs += [p + a * cos(j * T / n) * r + w * sin(j * T / n) * r for j in range(n)]
        fs = [(i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n) for i in range(k - 1) for j in range(n)] + [tuple(range(n))[::-1], tuple(range((k - 1) * n, k * n))]; s.add(vs, s.out(vs, fs), m, g, b, smooth)
    def ball(s, c, r, m, n=12, g=None, b=0.0, squash=(1, 1, 1)):
        c = V(c); rows = max(4, n // 2); vs = [c + V((sin(pi * j / rows) * cos(T * i / n) * squash[0], sin(pi * j / rows) * sin(T * i / n) * squash[1], cos(pi * j / rows) * squash[2])) * r for j in range(rows + 1) for i in range(n)]
        s.add(vs, s.out(vs, [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(rows) for i in range(n)]), m, g, b, True)
    def wall(s, x0, x1, z0, z1, y, deep=.5, m='Stone', course=.52, hole=None, top=None, turn=None, org=V(), rough=.035, b=0.0):
        """courses of blocks; hole(z) = list of (a, b) where nothing stands; top(x) = broken height"""
        z = z0; q = turn
        while z < z1 - .08:
            h = min(course * s.r.uniform(.82, 1.18), z1 - z); h = z1 - z if z1 - z - h < .2 else h; gaps = sorted(hole(z + h * .5) if hole else []); x = x0; segs = []
            for a, e in gaps:
                if a > x: segs.append((x, min(a, x1)))
                x = max(x, e)
            if x < x1: segs.append((x, x1))
            for a, e in segs:
                while a < e - .02:
                    w = s.r.uniform(.62, 1.35) * (course / .52); w = e - a if e - a - w < .4 else w; mid = a + w / 2
                    if not top or z + h * .5 < top(mid):
                        d = deep + s.r.uniform(-rough, rough) * 2; p = V((mid, y, z + h / 2)); p = org + (q @ p if q else p); s.block(p, (w - .018, d, h - .018), m, rot=(s.r.uniform(-.5, .5), s.r.uniform(-.4, .4), s.r.uniform(-.6, .6)), turn=q, b=b)
                    a += w
            z += h
    def arch_ring(s, c, prof, r0, legs, m, n=40, g=.5, y=0.0):
        """a moulding round an arch: prof = (out from r0, forward) ; legs = straight part down"""
        path = [(-1, 0, -legs), (-1, 0, -legs * .5)] + [(cos(pi - pi * i / n), sin(pi * i / n), 0) for i in range(n + 1)] + [(1, 0, -legs * .5), (1, 0, -legs)]; c = V(c); k = len(prof); vs = [c + V((x * (r0 + o), y - f, sz * (r0 + o) + dz)) for x, sz, dz in path for o, f in prof]
        s.add(vs, [(i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1) for i in range(len(path) - 1) for j in range(k - 1)], m, g, 0, False)
    def twist(s, c, h, r, m='Trim', turns=3.0):
        c = V(c); s.block(c + V((0, 0, .17)), (r * 3.1, r * 3.1, .34), m, bev=.05); s.lathe([(r * 1.5, .34), (r * 1.55, .42), (r * 1.25, .5), (r * 1.3, .58), (r, .66)], c, m, 20, .5); a = .66; e = h - .6; rows = 60; n = 26; vs = []
        for j in range(rows + 1):
            z = a + (e - a) * j / rows
            for i in range(n): t = T * i / n; q = r * (.86 + .22 * abs(cos(1.5 * (t - turns * T * j / rows)))); vs.append(c + V((cos(t) * q, sin(t) * q, z)))
        s.add(vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(rows) for i in range(n)], m, .5, 0, True)
        s.lathe([(r, e), (r * 1.3, e + .07), (r * 1.1, e + .14), (r * 1.55, e + .34)], c, m, 20, .5); s.block(c + V((0, 0, h - .13)), (r * 3.3, r * 3.3, .26), m, bev=.05)
    def frieze(s, x0, x1, z, y, h=.42, m='Trim'):
        """carved band: turned discs and leaves, one after the other"""
        s.wall(x0, x1, z, z + h * .28, y - .1, .5, m, h * .28); s.wall(x0, x1, z + h * .28, z + h, y, .5, m, h * .72, rough=.008); s.wall(x0, x1, z + h, z + h * 1.35, y - .16, .62, m, h * .35); n = max(1, round((x1 - x0) / (h * .92)))
        for i in range(n):
            x = x0 + (x1 - x0) * (i + .5) / n; f = y - .27; zc = z + h * .64
            if i % 2: s.torus((x, f, zc), h * .24, .035, m); s.ball((x, f, zc), .07, m, 8, .6)
            else: [s.ball((x + cos(a) * h * .15, f, zc + sin(a) * h * .15), h * .13, m, 8, .6, squash=(1, .5, 1)) for a in (.8, 2.35, 3.9, 5.5)]
    def torus(s, c, R, r, m, n=20, k=6, g=.6, axis='Y'):
        c = V(c); f = (lambda a, q, w: V((cos(a) * q, w, sin(a) * q))) if axis == 'Y' else (lambda a, q, w: V((cos(a) * q, sin(a) * q, w))); vs = [c + f(T * i / n, R + cos(T * j / k) * r, sin(T * j / k) * r) for i in range(n) for j in range(k)]
        s.add(vs, s.out(vs, [(i * k + j, i * k + (j + 1) % k, ((i + 1) % n) * k + (j + 1) % k, ((i + 1) % n) * k + j) for i in range(n) for j in range(k)]), m, g, 0, True)
    def rock(s, c, size, seed, m='Rock', sub=4, flute=.0, b=.6, flat=.0):
        import bmesh
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); o = V((seed * 3.7, seed * 1.3, seed * 2.1)); c = V(c); vs = []
        for v in bm.verts:
            p = v.co.copy(); big = noise.noise(p * .9 + o) * .38; cell = noise.voronoi(p * 1.5 + o)[0]; crack = min(.16, cell[1] - cell[0]); d = 1 + big + crack * 1.1 + noise.fractal(p * 3.2 + o, 1, 2, 4) * .07
            if flute: d += flute * (abs(noise.noise(V((math.atan2(p.y, p.x) * 2.6, seed, p.z * .3)))) - .25)
            q = V((p.x * d * size[0], p.y * d * size[1], p.z * d * size[2])); lim = size[2] * (.72 - flat); q.z = lim + (q.z - lim) * .3 if q.z > lim else q.z; vs.append(c + q)
        s.add(vs, [tuple(v.index for v in f.verts) for f in bm.faces], m, s.r.random(), b, True); bm.free()
    def frond(s, at, yaw, L, rise, droop, wide, n=20, m='Leaf', w=.055):
        """a palm or fern leaf: a bent spine with leaflets on both sides"""
        at = V(at); d = V((cos(yaw), sin(yaw), 0)); side = V((-sin(yaw), cos(yaw), 0)); P = lambda t: at + d * L * (t - .12 * t * t) + V((0, 0, rise * L * t - droop * L * t * t)); g = s.r.uniform(.1, .9)
        s.tube([P(i / 7) for i in range(8)], [.03 * L / 3 * (1.15 - i / 7) + .004 for i in range(8)], m, 4, .9, [min(1, .25 + i / 7) for i in range(8) for _ in range(4)])
        for i in range(n):
            t = .1 + .9 * (i + .5) / n; p = P(t); fw = (P(min(1, t + .02)) - P(t - .02)).normalized(); l = wide * L * (sin(pi * min(1, t * .85 + .16)) ** .7) * s.r.uniform(.85, 1.1)
            for k in (1, -1):
                o = (side * k * .84 + fw * .55).normalized(); tip = p + o * l + V((0, 0, -l * s.r.uniform(.28, .55))); mid = p + o * l * .5 + V((0, 0, l * .03)); u = fw * w * L * .36
                s.add([p - u * .5, p + u * .5, mid + u, mid - u, tip], [(0, 1, 2, 3), (3, 2, 4)], m, min(1, max(0, g + s.r.uniform(-.15, .15))), [t * .8, t * .8, t, t, 1], False)

def bake_out(name, k, ground=True):
    t0 = time.time(); me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in k.v], [], k.f); me.update(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    for n in k.mats:
        m = bpy.data.materials.new(n); m.use_nodes = True; m.diffuse_color = (*SHOW[n], 1); b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .85; at = m.node_tree.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; sep = m.node_tree.nodes.new('ShaderNodeSeparateColor'); mu = m.node_tree.nodes.new('ShaderNodeMix'); mu.data_type = 'RGBA'; mu.blend_type = 'MULTIPLY'; mu.inputs[0].default_value = 1; mu.inputs[6].default_value = (*SHOW[n], 1)
        m.node_tree.links.new(at.outputs[0], sep.inputs[0]); m.node_tree.links.new(sep.outputs[0], mu.inputs[7]); m.node_tree.links.new(mu.outputs[2], b.inputs['Base Color'])
        if n in ('Fire', 'Glass'): b.inputs['Emission Color'].default_value = (*SHOW[n], 1); b.inputs['Emission Strength'].default_value = 4
        me.materials.append(m)
    me.polygons.foreach_set('material_index', k.m); me.polygons.foreach_set('use_smooth', k.sm); col = me.color_attributes.new('Col', 'BYTE_COLOR', 'POINT'); me.color_attributes.active_color = col
    import numpy as np
    n = len(me.vertices); ao = np.ones(n, np.float32); sc = bpy.context.scene; sc.render.engine = 'CYCLES'
    try: pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)
    pl = None
    if ground: bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, getattr(k, 'low', 0) - .01)); pl = bpy.context.object
    if not DRAFT:
        w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = 2.2; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; sc.cycles.samples = 48; sc.render.bake.target = 'VERTEX_COLORS'; bpy.ops.object.bake(type='AO')
        a = np.empty(n * 4, np.float32); col.data.foreach_get('color', a); ao = a.reshape(-1, 4)[:, 0]
    for f, m in zip(k.f, k.m):
        if k.mats[m] in ('Leaf', 'Hedge', 'ClothA', 'ClothB'):
            for i in f: ao[i] = max(ao[i], .28 + .3 * k.b[i] if k.mats[m] == 'Leaf' else .34 + .4 * k.b[i] if k.mats[m] == 'Hedge' else .4)
    c = np.stack([ao, np.array(k.g, np.float32), np.array(k.b, np.float32), np.ones(n, np.float32)], 1); col.data.foreach_set('color', c.ravel()); me.update()
    if pl: bpy.data.objects.remove(pl)
    os.makedirs(OUT, exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, bake_anim=False, mesh_smooth_type='FACE', object_types={'MESH'}, colors_type='LINEAR', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    tris = sum(len(f) - 2 for f in k.f); shoot(name, o); print(f'RUINS {name}: {tris} triangles, size {o.dimensions.x:.1f} x {o.dimensions.y:.1f} x {o.dimensions.z:.1f}, ao {ao.min():.2f}..{ao.mean():.2f}, {time.time() - t0:.0f} s')

def shoot(name, o):
    sc = bpy.context.scene; os.makedirs(PICS, exist_ok=True); bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, 0)); g = bpy.context.object; gm = bpy.data.materials.new('g'); gm.diffuse_color = (.25, .22, .18, 1); gm.use_nodes = True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.2, .17, .13, 1); g.data.materials.append(gm)
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground'); bg.inputs[0].default_value = (.35, .42, .55, 1); bg.inputs[1].default_value = .5
    l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = 4; l.data.color = (1, .85, .65); l.data.angle = .02; l.rotation_euler = (math.radians(48), 0, math.radians(-62)); sc.collection.objects.link(l)
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.type = 'ORTHO'; bb = [V(b) for b in o.bound_box]; mid = sum(bb, V()) / 8; size = max((a - b).length for a in bb for b in bb); cd.ortho_scale = size * .95; cam.rotation_euler = (math.radians(52), 0, math.radians(-38)); cam.location = mid + cam.rotation_euler.to_matrix() @ V((0, 0, 60)); cd.clip_end = 300
    sc.render.resolution_x = sc.render.resolution_y = 640; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'; sc.render.filepath = os.path.join(PICS, name + '.png'); bpy.ops.render.render(write_still=True)

# ================================================================= the pieces (front = -Y)
def niche_fire(k, x, z, y):
    """iron fire basket in a niche"""
    k.lathe([(.05, 0), (.62, .1), (.78, .3), (.7, .32), (.3, .16)], (x, y, z), 'Trim', 20, .4); k.lathe([(0, .28), (.6, .28)], (x, y, z), 'Fire', 12, .3)
    for i in range(9): a = i * T / 9; k.tube([(x + cos(a) * .6, y + sin(a) * .6, z + .3), (x + cos(a) * .62, y + sin(a) * .62, z + 1.1), (x + cos(a + .25) * .34, y + sin(a + .25) * .34, z + 1.55), (x + cos(a + .5) * .1, y + sin(a + .5) * .1, z + 1.75)], .032, 'Iron', 5, .5)
    [k.torus((x, y, z + h), r, .03, 'Iron', 18, 5, .5, 'Z') for h, r in ((.55, .63), (1.1, .63))]
    for i in range(7): a = i * 2.4; r = .28 * (i % 3) / 2; h = 1.05 - r; k.tube([(x + cos(a) * r, y + sin(a) * r, z + .25), (x + cos(a) * r * 1.3, y + sin(a) * r * 1.3, z + .25 + h * .45), (x + cos(a) * r * .5 + .05, y + sin(a) * r * .5, z + .25 + h)], [.16, .13, .01], 'Fire', 7, .2 + .1 * (i % 5))

@piece
def temple(k):
    R = k.r; W = 13.0; H = 11.6; NX = 8.0
    def door(z): return [(-2.0, 2.0)] if z < 3.6 else ([(-math.sqrt(max(0, 4.0 - (z - 3.6) ** 2)),) * 1 + (math.sqrt(max(0, 4.0 - (z - 3.6) ** 2)),)] if z < 5.55 else [])
    def arc(x, z0, r, h, z):
        if z < z0 or z > z0 + h + r: return []
        d = r if z < z0 + h else math.sqrt(max(0, r * r - (z - z0 - h) ** 2)); return [(x - d, x + d)] if d > .05 else []
    holes = lambda z: arc(-NX, 1.5, 1.05, 1.9, z) + arc(-NX, 7.0, .95, 1.8, z) + arc(NX, 1.5, 1.05, 1.9, z) + arc(NX, 7.0, .95, 1.8, z)
    broken = lambda x: 11.7 + 1.1 * noise.noise(V((x * .5, 3, 0))) - (1.6 if x > 9.8 else 0)
    k.wall(-W, -4.4, 0, 12.6, 0, .7, hole=holes, top=broken); k.wall(4.4, W, 0, 12.6, 0, .7, hole=holes, top=broken); k.block((0, 1.15, 5.2), (2 * W - .3, 1.5, 10.4), 'Stone', g=.2, bev=.02)   # body behind, closes every gap
    k.wall(-4.5, 4.5, 0, 9.9, -1.1, .7, hole=door)   # the gate house steps forward
    for x in (-4.5, 4.5): q = Euler((0, 0, pi / 2)).to_matrix(); k.wall(-1.2, .3, 0, 9.9, 0, .6, turn=q, org=V((x - .25 * (1 if x > 0 else -1), 0, 0)))
    k.block((0, 1.0, 3), (4.6, .3, 6), 'Void', g=0); k.wall(-W, W, -1.9, 0, -.25, 1.1, course=.5, b=.4); k.low = -1.9
    # portal: four carved rings, one behind the other
    for i, (o, f) in enumerate(((0, .28), (.32, .4), (.66, .52), (1.02, .66))): k.arch_ring((0, -1.4, 3.6), [(o, -.7), (o, f - .1), (o + .05, f), (o + .24, f), (o + .3, f - .08), (o + .34, f - .16)], 2.0, 3.6, 'Trim', g=.35 + .12 * i)
    for i in range(27): a = pi * (i + .5) / 27; k.ball((cos(a) * 2.48, -1.86, 3.6 + sin(a) * 2.48), .1, 'Trim', 8, .7)
    for i in range(21): a = pi * (i + .5) / 21; c = V((cos(a) * 3.2, -2.1, 3.6 + sin(a) * 3.2)); k.torus(c, .15, .035, 'Trim', 12, 5); k.ball(c, .06, 'Trim', 6, .7)
    for x in (-3.0, 3.0): k.twist((x, -2.35, 0), 4.3, .34); k.wall(x - .62, x + .62, 4.3, 4.75, -2.2, 1.0, 'Trim', .45)
    k.wall(-3.7, 3.7, 7.1, 7.45, -1.62, .6, 'Trim', .35); k.frieze(-4.5, 4.5, 9.9, -1.2, .55); k.wall(-4.0, 4.0, 10.65, 11.5, -1.0, .8, course=.42); k.wall(-2.6, 2.6, 11.5, 12.4, -.95, .8, course=.45); k.wall(-1.2, 1.2, 12.4, 13.2, -.9, .8, course=.4)
    # the medallion: a flame in a ring of rays
    c = V((0, -1.5, 8.62)); disc = lambda r, d, n=36: k.add([c + V((cos(T * i / n) * r, -d, sin(T * i / n) * r)) for i in range(n)] + [c + V((cos(T * i / n) * r, .3, sin(T * i / n) * r)) for i in range(n)], [tuple(range(n))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], 'Trim', .45); disc(1.12, .05); k.torus(c + V((0, -.1, 0)), 1.06, .1, 'Trim', 40, 8); k.torus(c + V((0, -.08, 0)), .6, .05, 'Trim', 32, 6)
    for i in range(16): a = T * i / 16; k.tube([c + V((cos(a + s) * r, -.09, sin(a + s) * r)) for r, s in ((.66, 0), (.78, .07), (.9, -.05), (.98, 0))], [.05, .045, .03, .012], 'Trim', 6, .7)
    k.tube([c + V((x, -.12, z)) for x, z in ((0, -.42), (.04, -.2), (-.03, .1), (.05, .46))], [.1, .2, .14, .01], 'Trim', 8, .8); k.torus(c + V((0, -.08, -.42)), .16, .04, 'Trim', 14, 5)
    for s in (-1, 1):
        x = NX * s
        for z0, h, r in ((1.5, 1.9, 1.05), (7.0, 1.8, .95)): k.arch_ring((x, -.35, z0 + h), [(-.02, -.9), (-.02, .06), (.05, .16), (.26, .16), (.34, .05), (.36, -.1)], r, h, 'Trim', 24); k.wall(x - r - .45, x + r + .45, z0 - .34, z0, -.3, 1.0, 'Trim', .34)
        k.block((x, .62, 3.2), (2.3, .3, 3.6), 'Trim', g=.15); niche_fire(k, x, 1.52, -.12)
        # coloured glass: small panes between lead
        g0 = 7.0
        for i in range(5):
            for j in range(9):
                xa = x - .95 + .38 * i; za = g0 + .31 * j; q = [(xa, za), (xa + .38, za), (xa + .38, za + .31), (xa, za + .31)]; jt = [(px + .09 * noise.noise(V((px * 9, pz * 9, 1))), pz + .09 * noise.noise(V((px * 9, pz * 9, 7)))) for px, pz in q]; k.add([V((px, .02, pz)) for px, pz in jt], [(0, 1, 2, 3)], 'Glass'); k.tube([V((jt[0][0], -.0, jt[0][1])), V((jt[1][0], -.0, jt[1][1]))], .018, 'Iron', 4, .5); k.tube([V((jt[0][0], -.0, jt[0][1])), V((jt[3][0], -.0, jt[3][1]))], .018, 'Iron', 4, .5)
        for bx, bh in ((5.3, 10.6), (10.8, 9.2)):
            a = bx * s; k.wall(a - .55, a + .55, 0, .9, -.75, 1.3, 'Stone', .45); k.wall(a - .45, a + .45, .9, bh * .56, -.65, 1.0); k.wall(a - .55, a + .55, bh * .56, bh * .56 + .3, -.7, 1.2, 'Trim', .3); k.wall(a - .4, a + .4, bh * .56 + .3, bh, -.55, .85); k.wall(a - .55, a + .55, bh, bh + .35, -.6, 1.15, 'Trim', .35)
        k.frieze(4.6 if s > 0 else -W, W if s > 0 else -4.6, 5.75, -.1, .5); k.wall(4.5 if s > 0 else -W, W if s > 0 else -4.5, 0, .7, -.45, .7, 'Trim', .35)

@piece
def terrace(k):
    """half round stage, 1.8 high, with a gap for the steps at the front; middle of the door = origin"""
    R = k.r; H = 1.8; r0 = 7.6; gap = 2.75
    def spot(a): return cos(a) * r0, -sin(a) * r0
    n = 27
    for i in range(n):
        a = pi * (i + .5) / n; x, y = spot(a); w = pi * r0 / n
        if abs(x) < gap and y < 0: continue
        q = Euler((0, 0, -a - pi / 2)).to_matrix()
        z = 0
        for h in (.5, .46, .44, .4): k.block((x, y, z + h / 2), (w * 1.05, .75 + R.uniform(-.06, .06), h - .015), 'Stone', turn=q, rot=(0, 0, R.uniform(-1.5, 1.5)), b=.35); z += h
        k.block((x, y, H + .11), (w * 1.04, 1.0, .22), 'Trim', turn=q, b=.1)
        if i % 9 != 4 or R.random() < .4: k.block((x, y, H + .5), (w * 1.03, .55, .56), 'Stone', turn=q); k.block((x, y, H + .86), (w * 1.05, .72, .18), 'Trim', turn=q, b=.15)
    for x in (-gap - .1, gap + .1):   # round headed posts beside the steps
        y = -math.sqrt(r0 * r0 - gap * gap) - .1; k.wall(x - .55, x + .55, 0, H + .8, y, 1.1, course=.44, b=.2); k.block((x, y, H + .92), (1.35, 1.35, .24), 'Trim'); k.lathe([(.55, H + 1.04), (.6, H + 1.12), (.5, H + 1.26), (.25, H + 1.36), (0, H + 1.38)], (x, y, 0), 'Trim', 20); k.torus((x, y, H + 1.12), .58, .05, 'Trim', 22, 6, .5, 'Z')
    # floor: worn slabs, with rings of cut stone round the door
    z = H
    for ring, (ra, rb) in enumerate(((1.0, 1.7), (1.72, 2.5), (2.52, 3.4), (3.42, 4.0))):
        m = max(5, int(pi * (ra + rb) / 2 / .75))
        for i in range(m): a = pi * (i + .5) / m; q = Euler((0, 0, -a - pi / 2)).to_matrix(); r = (ra + rb) / 2; k.block((cos(a) * r, -sin(a) * r - .6, z + (.1 if ring < 3 else .06) + R.uniform(-.008, .008)), (pi * r / m - .02, rb - ra, .24), 'Trim', turn=q, g=R.uniform(.3, 1))
    y = -.3
    while y > -r0 + .3:
        d = R.uniform(.7, 1.1); lim = math.sqrt(max(0, (r0 - .3) ** 2 - (y - d / 2) ** 2)); x = -lim
        while x < lim:
            w = R.uniform(.7, 1.5); w = min(w, lim - x)
            if w > .15 and math.hypot(x + w / 2, y - d / 2 + .6) > 3.7: k.block((x + w / 2, y - d / 2, z - .06 + R.uniform(-.012, .012)), (w - .025, d - .025, .2), 'Floor', rot=(R.uniform(-.6, .6), R.uniform(-.6, .6), R.uniform(-1, 1)), b=.1)
            x += w
        y -= d
    k.lathe([(0, z - .1), (r0, z - .1)], (0, 0, 0), 'Floor', 40, .1, a0=pi, a1=T, smooth=False)

@piece
def steps(k):
    """ten worn steps, 1.8 up over 4.4 m; top edge at y = 0, going down to -Y"""
    R = k.r
    for i in range(10):
        z = 1.8 - .18 * i; y = -.44 * i; x = -2.75
        while x < 2.7: w = min(R.uniform(.7, 1.6), 2.75 - x); w = 2.75 - x if 2.75 - x - w < .4 else w; k.block((x + w / 2, y - .22 + R.uniform(-.03, .03), z / 2 - .1 + R.uniform(-.012, .012)), (w - .02, .52, z + .02), 'Floor', rot=(R.uniform(-.8, .8), R.uniform(-.5, .5), R.uniform(-1.2, 1.2)), bev=.05, b=.75 if abs(x + w / 2) > 1.4 else .45); x += w
    for s in (-1, 1):
        for i in range(6): t = i / 5; k.rock((s * (3.35 + R.uniform(-.1, .25)), -.4 - 4.0 * t, .75 * (1 - t) - .1), (.85, .8, 1.35 - .75 * t), 20 + i + 9 * s, sub=4, flat=.05)
        for i in range(4): k.rock((s * (4.6 + R.uniform(-.2, .3)), -.2 - 1.1 * i, .1), (.75, .75, 1.0 - .18 * i), 50 + i + 7 * s, sub=3)
        for i in range(9): k.rock((s * R.uniform(2.6, 3.2), -R.uniform(1, 5.2), .06), (.16, .16, .13), 80 + i + 11 * s, sub=2, b=.2)

@piece
def broken_arches(k):
    """three piers and what is left of the bridge over them"""
    R = k.r; S = 6.4; r = 2.15; sp = 5.2; top = lambda x: 9.4 + .8 * noise.noise(V((x * .8, 0, 5))) - max(0, x - 6.2) * 1.9 - max(0, -7.6 - x) * 2
    def hole(z):
        o = []
        for c in (-S / 2, S / 2, S * 1.5):
            d = r if z < sp else math.sqrt(max(0, r * r - (z - sp) ** 2))
            if d > .05: o.append((c - d, c + d))
        return o + ([(7.7, 20)] if z < 20 else [])
    k.wall(-S - 1.05, S * 1.5, 0, 10.4, -.62, 1.15, hole=hole, top=top, course=.62, rough=.06, b=.12); k.wall(-S - 1.05, S * 1.5, 0, 10.4, .62, 1.15, hole=hole, top=top, course=.62, rough=.06, b=.12)
    for c in (-S / 2, S / 2):
        for i in range(15): a = pi * (i + .5) / 15; q = Euler((0, -a + pi / 2, 0)).to_matrix(); k.block((c + cos(a) * (r + .3), 0, sp + sin(a) * (r + .3)), (.5, 2.75, .74), 'Trim', turn=q, bev=.05)
    for x in (-S, 0, S): k.wall(x - 1.35, x + 1.35, 0, .8, 0, 3.1, course=.4, b=.5); k.wall(x - 1.25, x + 1.25, sp - .35, sp, 0, 2.95, 'Trim', .35)
    for i in range(16): k.block((S + R.uniform(1, 5), R.uniform(-2, 2), R.uniform(.12, .3)), [R.uniform(.4, .95) for _ in range(3)], rot=[R.uniform(0, 40) for _ in range(3)], b=.4)
    for i in range(7): k.rock((R.uniform(-8, 9), R.choice((-1, 1)) * R.uniform(1.7, 2.4), .1), (R.uniform(.5, 1), R.uniform(.5, .9), R.uniform(.5, 1.1)), 120 + i, sub=3)

@piece
def wall_low(k): k.wall(-2, 2, 0, 1.0, 0, .62, course=.34, b=.25); k.wall(-2.05, 2.05, 1.0, 1.2, 0, .84, 'Trim', .2, b=.2)
@piece
def wall_broken(k):
    t = lambda x: 1.75 - .45 * (x + 2) + .3 * noise.noise(V((x * 2, 1, 1))); k.wall(-2, 2, 0, 1.9, 0, .7, course=.38, top=t, rough=.06, b=.3); R = k.r
    for i in range(10): k.block((R.uniform(.6, 2.6), R.uniform(-1, 1), .12), [R.uniform(.22, .55) for _ in range(3)], rot=[R.uniform(0, 50) for _ in range(3)], b=.3)
@piece
def post_round(k): k.wall(-.5, .5, 0, .95, 0, 1.0, course=.33, b=.2); k.block((0, 0, 1.06), (1.24, 1.24, .22), 'Trim'); k.lathe([(.5, 1.17), (.56, 1.25), (.46, 1.4), (.22, 1.5), (0, 1.52)], (0, 0, 0), 'Trim', 20); k.torus((0, 0, 1.25), .54, .045, 'Trim', 22, 6, .5, 'Z')
@piece
def pillar_tall(k): k.wall(-.65, .65, 0, .5, 0, 1.3, 'Trim', .25, b=.3); k.wall(-.5, .5, .5, 3.1, 0, 1.0, course=.46); k.wall(-.62, .62, 3.1, 3.35, 0, 1.24, 'Trim', .25); k.wall(-.55, .55, 3.35, 3.95, 0, 1.1, course=.6); k.wall(-.72, .72, 3.95, 4.2, 0, 1.44, 'Trim', .25); k.lathe([(.66, 4.2), (.02, 4.75)], (0, 0, 0), 'Trim', 4, .5, smooth=False, a0=pi / 4, a1=pi / 4 + T)
@piece
def column_broken(k):
    R = k.r; k.wall(-.75, .75, 0, .5, 0, 1.5, course=.25, b=.4); k.lathe([(.66, .5), (.68, .6), (.55, .7), (.58, .78), (.48, .86)], (0, 0, 0), 'Trim', 24, .5); fl = lambda a, z: 1 - .06 * abs(sin(a * 8)); z = .86
    for i in range(3): h = .52; k.lathe([(.44, z), (.465, z + .03), (.465, z + h - .03), (.44, z + h - .01)], (R.uniform(-.02, .02), R.uniform(-.02, .02), 0), 'Trim', 48, wob=fl); z += h
    k.rock((0, 0, z), (.42, .42, .24), 5, 'Trim', 3, b=.2); [k.block((R.uniform(-1.6, 1.6), R.choice((-1, 1)) * R.uniform(.9, 1.4), .1), [R.uniform(.18, .4) for _ in range(3)], 'Trim', rot=[R.uniform(0, 60) for _ in range(3)], b=.3) for _ in range(8)]
@piece
def fire_stand(k):
    k.wall(-.42, .42, 0, .3, 0, .84, 'Trim', .3, b=.3); k.lathe([(.34, .3), (.36, .4), (.2, .55), (.17, 1.0), (.3, 1.14), (.32, 1.2)], (0, 0, 0), 'Trim', 16, .5); k.lathe([(.12, 1.18), (.42, 1.24), (.56, 1.42), (.5, 1.44), (.2, 1.32)], (0, 0, 0), 'Iron', 20, .5); k.lathe([(0, 1.4), (.44, 1.4)], (0, 0, 0), 'Fire', 12, .3)
    for i in range(7): a = i * T / 7; k.tube([(cos(a) * .5, sin(a) * .5, 1.42), (cos(a) * .52, sin(a) * .52, 1.9), (cos(a) * .12, sin(a) * .12, 2.3)], .025, 'Iron', 5, .5)
    for i in range(6): a = i * 2.4; r = .2 * (i % 3) / 2; k.tube([(cos(a) * r, sin(a) * r, 1.38), (cos(a) * r * 1.4, sin(a) * r * 1.4, 1.68), (cos(a) * r * .4, sin(a) * r * .4 + .04, 2.1 - r)], [.13, .11, .01], 'Fire', 7, .15 + .12 * (i % 5))
@piece
def plaza(k):
    """rings of worn slabs round the great candle and its new foot"""
    R = k.r
    for ra, rb, h in ((3.75, 4.6, .05), (4.62, 5.3, .04), (5.32, 6.3, .05), (6.32, 7.2, .035), (7.22, 8.3, .05), (8.32, 8.8, .09)):
        r = (ra + rb) / 2; m = int(T * r / R.uniform(.85, 1.2)); trim = rb - ra < .75
        for i in range(m):
            a = T * (i + .5) / m
            if R.random() < .035: continue
            k.block((cos(a) * r, sin(a) * r, h - .1 + R.uniform(-.012, .012)), (T * r / m - .03, rb - ra - .02, .2), 'Trim' if trim else 'Floor', turn=Euler((0, 0, a + pi / 2)).to_matrix(), rot=(R.uniform(-.5, .5), R.uniform(-.5, .5), R.uniform(-.8, .8)), b=.12)
    for r, z in ((3.45, 0), (2.7, .26), (1.95, .52)):
        m = int(T * r / .85); [k.block((cos(T * (i + .5) / m) * (r - .42), sin(T * (i + .5) / m) * (r - .42), z + .13), (T * (r - .2) / m - .02, .95, .28), 'Stone', turn=Euler((0, 0, T * (i + .5) / m + pi / 2)).to_matrix(), b=.35) for i in range(m)]
    k.lathe([(1.55, .7), (1.5, .85), (1.2, .95), (1.1, 1.1), (1.1, 1.35), (1.25, 1.45), (1.4, 1.5), (1.42, 1.62), (0, 1.62)], (0, 0, 0), 'Trim', 32, .5); [k.torus((cos(a) * 1.1, sin(a) * 1.1, 1.22), .1, .03, 'Trim', 10, 5, .7, 'Z') for a in [T * i / 16 for i in range(16)]]
for i, (size, fl, sub) in enumerate((((1.5, 1.25, 1.1), 0, 5), ((1.1, 1.0, 1.25), .1, 4), ((.8, .7, .6), 0, 4), ((1.5, 1.3, 2.9), .5, 5), ((1.25, 1.2, 2.1), .5, 5))):
    def f(k, i=i, size=size, fl=fl, sub=sub):
        k.rock((0, 0, size[2] * .35), size, 200 + i * 5, sub=sub, flute=fl)
        if i in (0, 3, 4): k.rock((size[0] * .85, -size[1] * .5, size[2] * .1), [s * .55 for s in size], 230 + i, sub=4, flute=fl); k.rock((-size[0] * .8, -size[1] * .4, size[2] * .05), [s * .45 for s in size], 240 + i, sub=4, flute=fl)
    MAKE[f'moss_rock_{i + 1}'] = f
@piece
def pebbles(k): R = k.r; [k.rock((R.gauss(0, .45), R.gauss(0, .45), .03), [R.uniform(.07, .24) * q for q in (1, .9, .75)], 300 + i, sub=2, b=.1) for i in range(20)]
def palm(k, h, lean, seed):
    R = k.r; pts = [V((lean * (t / 13) ** 1.6 * h, .05 * h * sin(t * .3), h * t / 13)) for t in range(14)]; n = 12; m = 60; P = lambda t: pts[min(12, int(t * 13))].lerp(pts[min(12, int(t * 13)) + 1], t * 13 - min(12, int(t * 13)))
    k.tube([P(i / m) for i in range(m + 1)], [(.2 + .12 * (1 - i / m) ** 3) * (1 + .13 * (1 - (i % 3) / 2)) * h / 8 for i in range(m + 1)], 'Bark', n, .5); [k.tube([P(0) + V((cos(a) * .2, sin(a) * .2, .25)), P(0) + V((cos(a) * .55, sin(a) * .55, -.05))], [.1, .03], 'Bark', 6) for a in [T * i / 9 for i in range(9)]]; top = P(1)
    for i in range(17): t = i / 17; k.frond(top + V((0, 0, .05)), i * 2.4 + R.uniform(-.2, .2), h * R.uniform(.36, .43), R.uniform(.75, .95) - t * .95, .75 - .15 * t, .3, 26, w=.05)
    [k.ball(top + V((cos(a) * .24, sin(a) * .24, -.22)), .13, 'Wood', 10, .4) for a in (0, 1.5, 2.9, 4.4)]
def pine(k, h, seed, rows=21):
    """a fir: a trunk with bark, rings of boughs that hang lower and longer the nearer they are to the ground, needles on both sides, and cones in the top"""
    R = k.r; lean = R.uniform(-.02, .02); top = lambda t: V((lean * h * t * t, .5 * lean * h * t, h * t)); k.tube([top(i / 24) for i in range(25)], [h * (.030 * (1 - i / 24) ** .85 + .003) * (1 + .5 * (i == 0)) for i in range(25)], 'Bark', 11, .5)
    [k.tube([V((0, 0, .3)), V((cos(a) * h * .045, sin(a) * h * .045, .1)), V((cos(a) * h * .085, sin(a) * h * .085, -.08))], [h * .017, h * .012, h * .004], 'Bark', 7, .4) for a in (.4, 1.7, 2.9, 4.1, 5.3)]
    for i in range(rows):
        t = .13 + .84 * (i / (rows - 1)) ** .92; L = h * (.30 * (1 - t) ** .82 + .028) * R.uniform(.88, 1.1); n = 8 if t < .5 else 6 if t < .85 else 5
        for j in range(n):
            if t < .3 and R.random() < .16: continue
            a = j * 2 * pi / n + i * 2.4 + R.uniform(-.16, .16); l = L * R.uniform(.78, 1.12); k.frond(top(t) + V((0, 0, R.uniform(-.02, .02) * h)), a, l, .30 * t + .02, .46 - .3 * t, .17, 17 if t < .7 else 11, 'Hedge', .055)
            if t < .62: k.frond(top(t) + V((cos(a) * l * .3, sin(a) * l * .3, l * .02)), a + R.choice((-.55, .55)), l * .55, .1, .4, .2, 9, 'Hedge', .075)
    k.frond(top(.97), 0, h * .06, 1.2, .1, .3, 6, 'Hedge', .12)
@piece
def pine_1(k): pine(k, 8, 1)
@piece
def pine_2(k): pine(k, 8, 2, 18)
@piece
def pine_3(k): pine(k, 8, 3, 23)
@piece
def palm_1(k): palm(k, 8.5, .3, 1)
@piece
def palm_2(k): palm(k, 6.8, -.2, 2)
@piece
def palm_3(k): palm(k, 4.6, .12, 3)
@piece
def fern(k): [k.frond((0, 0, .03), i * 2.4, k.r.uniform(.75, 1.1), k.r.uniform(.6, 1.1), .95, .2, 16, w=.09) for i in range(13)]
@piece
def broadleaf(k):
    R = k.r
    for i in range(15):
        a = i * 2.4; L = R.uniform(.55, .95); up = R.uniform(.5, 1.1); d = V((cos(a), sin(a), 0)); sd = V((-sin(a), cos(a), 0)); P = lambda t: d * L * t + V((0, 0, up * L * t - .75 * L * t * t + .02)); g = R.random(); vs = []; b = []
        for j in range(7): t = j / 6; w = .19 * L * sin(pi * (t * .85 + .08)) ** .8 * 2 if 0 < j < 6 else .012; vs += [P(t) - sd * w + V((0, 0, w * .35)), P(t), P(t) + sd * w + V((0, 0, w * .35))]; b += [t] * 3
        k.add(vs, [f for j in range(6) for f in ((j * 3, j * 3 + 1, j * 3 + 4, j * 3 + 3), (j * 3 + 1, j * 3 + 2, j * 3 + 5, j * 3 + 4))], 'Leaf', g, b, True)
@piece
def vines(k):
    """hangs down a wall from y = 0; 3 m wide, 3.4 high"""
    R = k.r
    for i in range(16):
        x = R.uniform(-1.4, 1.4); L = R.uniform(1.0, 3.3); pts = [V((x + .16 * sin(j * .9 + i), -.05 - .03 * sin(j * 1.7), 3.4 - L * j / 9)) for j in range(10)]; k.tube(pts, .014, 'Bark', 4, .4)
        for j in range(int(L * 15)):
            t = R.random() * 8.99; p = pts[int(t)].lerp(pts[int(t) + 1], t % 1); a = R.uniform(-1.2, 1.2); l = R.uniform(.09, .17); d = V((sin(a) * .8, -.45, -.75)).normalized() * l; sd = V((cos(a), .1, -.2)) * l * .42; k.add([p, p + d * .45 - sd, p + d, p + d * .45 + sd], [(0, 1, 2, 3)], 'Leaf', None, .25)
@piece
def stall(k):
    R = k.r; [k.tube([(x, y, 0), (x + R.uniform(-.03, .03), y, z)], [.075, .06], 'Wood', 8) for x in (-1.75, 1.75) for y, z in ((-1.35, 2.15), (1.2, 2.95))]; [k.tube([(-1.95, y, z), (1.95, y, z)], .05, 'Wood', 7) for y, z in ((-1.35, 2.13), (1.2, 2.93))]; [k.tube([(x, -1.35, 2.13), (x, 1.2, 2.93)], .045, 'Wood', 7) for x in (-1.75, 0, 1.75)]
    N = 28; M = 14; P = lambda i, j: V((-2.15 + 4.3 * i / N, -1.75 + 3.35 * j / M, 2.13 + 1.02 * j / M - .16 * sin(pi * ((i / N * 2) % 1)) * sin(pi * j / M) + .02 * sin(i * 2.1 + j)))
    for i in range(N): vs = [P(i + a, j) for j in range(M + 1) for a in (0, 1)]; k.add(vs, [(j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2) for j in range(M)], 'ClothA' if i // 2 % 2 else 'ClothB', .5, 0, True); e = P(i, 0); f = P(i + 1, 0); d = .3 + .06 * sin(i * 1.3); k.add([e, f, f + V((0, -.03, -d)), e + V((0, -.03, -d + .03))], [(0, 1, 2, 3)], 'ClothA' if i // 2 % 2 else 'ClothB', .4)
    k.wall(-1.7, 1.7, .82, .9, -.55, 1.1, 'Wood', .1); [k.block((x, y, .42), (.1, .1, .84), 'Wood') for x in (-1.6, 1.6) for y in (-1.0, -.1)]; k.wall(-1.7, 1.7, .3, .36, -.55, 1.0, 'Wood', .08)
    pot = lambda c, s, m='Clay': k.lathe([(0, 0), (.1 * s, 0), (.2 * s, .16 * s), (.19 * s, .3 * s), (.09 * s, .42 * s), (.13 * s, .48 * s), (.1 * s, .47 * s), (.06 * s, .4 * s)], c, m, 14)
    for i in range(13): x = -1.5 + 3 * R.random(); y = R.uniform(-1.0, -.12); pot((x, y, .9), R.uniform(.35, .85), R.choice(('Clay', 'Clay', 'Trim', 'ClothB')))
    for i in range(6): pot((R.uniform(-1.4, 1.4), R.uniform(-.9, -.2), .36), R.uniform(.5, .9))
    for i in range(5): c = V((-1.2 + .55 * i, -.75, .92)); k.lathe([(.12, 0), (.2, .12), (.18, .12)], c, 'Wood', 12); [k.ball(c + V((R.uniform(-.09, .09), R.uniform(-.09, .09), .12)), .055, R.choice(('ClothA', 'Leaf', 'Clay')), 7) for _ in range(6)]
    [k.tube([(x, 1.1, 2.7), (x + .04, 1.1, 1.9 - R.random() * .3)], [.05, .12], R.choice(('ClothA', 'ClothB', 'Clay')), 7) for x in (-1.4, -1.0, -.55, .1, .6, 1.2)]
@piece
def slabs(k):
    """a loose patch of old paving, 5 m, thin"""
    R = k.r; y = -2.6
    while y < 2.6:
        d = R.uniform(.5, .95); x = -2.6 + R.uniform(-.3, .3)
        while x < 2.6:
            w = R.uniform(.55, 1.35)
            if math.hypot(x + w / 2, y + d / 2) < 2.7 * (.75 + .5 * noise.noise(V((x, y, 4))) + .15) and R.random() > .1: k.block((x + w / 2, y + d / 2, -.055 + R.uniform(-.015, .015)), (w - .05, d - .05, .2), 'Floor', rot=(R.uniform(-1.2, 1.2), R.uniform(-1.2, 1.2), R.uniform(-3, 3)), b=.25)
            x += w
        y += d

names = [a for a in ARGS if not a.startswith('--')] or list(MAKE)
for n in names:
    try: bpy.ops.wm.read_factory_settings(use_empty=True); k = Pile(sum(map(ord, n))); MAKE[n](k); bake_out(n, k)
    except Exception: import traceback; print('RUINS FAILED', n); traceback.print_exc(limit=-3)
