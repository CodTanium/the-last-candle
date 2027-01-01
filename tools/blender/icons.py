"""Pictures for the inventory, rendered from 3D: every weapon, shield, armour piece, ring and amulet gets its own.
What you see is what it is: a helmet looks like a helmet, gloves like gloves, and the weapon is the very model the hero holds.
Run (from the repo): bash tools/blender/icons.sh            all        bash tools/blender/icons.sh iron_helm spear    only these
Out: src/game/Assets/Game/Resources/UI/Items/it_<id>.png, 128 x 128, clear background, dark rim (so the outline is easy to see in a small cell).
Order in this file: materials, shapes, recipes per kind, which item gets which recipe, camera and light."""
import bpy, sys, os, json, math, random
from mathutils import Vector as V, Euler
HERE = os.path.dirname(os.path.abspath(__file__)); G = os.path.normpath(HERE + '/../../src/game/Assets/Game'); RAW = os.path.normpath(HERE + '/../../src/game/Temp/icons'); os.makedirs(RAW, exist_ok=True)
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; lane, lanes = int(args[0]), int(args[1]); only = args[2:]
pi = math.pi; S = bpy.context.scene

# ------------------------------------------------------------------ materials: name -> (colour, metal, rough, bump kind, glow)
PAL = {'cloth': ((.33, .27, .19), 0, .95, 'weave', 0), 'green': ((.10, .20, .08), 0, .95, 'weave', 0), 'ash': ((.17, .16, .17), 0, .95, 'weave', 0), 'night': ((.035, .045, .11), 0, .8, 'weave', 0), 'red': ((.33, .025, .02), 0, .85, 'weave', 0), 'white': ((.62, .57, .47), 0, .9, 'weave', 0),
 'leather': ((.17, .075, .03), 0, .55, 'grain', 0), 'dark': ((.075, .05, .04), 0, .6, 'grain', 0), 'fur': ((.42, .31, .19), 0, 1, 'grain', 0), 'wood': ((.22, .11, .045), 0, .7, 'wood', 0), 'bone': ((.66, .57, .40), 0, .5, 'grain', 0),
 'iron': ((.32, .33, .35), 1, .42, 'worn', 0), 'steel': ((.60, .62, .66), 1, .28, 'worn', 0), 'mail': ((.42, .43, .46), 1, .38, 'mail', 0), 'bronze': ((.55, .27, .09), 1, .35, 'worn', 0), 'brass': ((.75, .50, .16), 1, .30, 'worn', 0), 'gold': ((.95, .62, .18), 1, .24, 'worn', 0), 'silver': ((.82, .84, .88), 1, .2, 'worn', 0), 'tide': ((.10, .40, .42), 1, .33, 'worn', 0), 'hell': ((.20, .06, .045), 1, .35, 'worn', 0), 'black': ((.13, .13, .17), 1, .30, 'worn', 0), 'scale': ((.14, .30, .10), .6, .35, 'mail', 0), 'star': ((.13, .06, .30), 0, .6, 'weave', 0), 'void': ((.05, .02, .09), .2, .5, 'weave', 0),
 'hole': ((.004, .004, .005), 0, 1, '', 0), 'gem_red': ((.75, .02, .03), 0, .08, '', .7), 'gem_blue': ((.03, .16, .85), 0, .08, '', .7), 'gem_green': ((.03, .55, .10), 0, .08, '', .7), 'gem_violet': ((.33, .05, .75), 0, .08, '', .8), 'gem_white': ((.65, .80, .95), 0, .08, '', .6), 'gem_amber': ((.95, .35, .03), 0, .08, '', .9), 'gem_black': ((.03, .01, .06), 0, .06, '', .1), 'fire': ((1, .28, .03), 0, .4, '', 5), 'ice': ((.25, .7, 1), 0, .4, '', 4), 'neon': ((.05, .95, 1), 0, .4, '', 5), 'dusk': ((.45, .12, 1), 0, .4, '', 5), 'sun': ((1, .75, .25), 0, .4, '', 4)}
_m = {}
def mat(n):
    if n in _m: return _m[n]
    c, me, ro, kind, glow = PAL[n]; m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Metallic'].default_value = me; b.inputs['Roughness'].default_value = ro; N = nt.nodes.new; L = nt.links.new
    co = N('ShaderNodeTexCoord'); no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 3.5; no.inputs['Detail'].default_value = 8; L(co.outputs['Object'], no.inputs['Vector']); r = N('ShaderNodeValToRGB'); k = .55 if kind else 1; r.color_ramp.elements[0].position = .32; r.color_ramp.elements[1].position = .68; r.color_ramp.elements[0].color = (*[x * k for x in c], 1); r.color_ramp.elements[1].color = (*[min(1, x * (1.35 if kind else 1)) for x in c], 1); L(no.outputs['Fac'], r.inputs['Fac']); L(r.outputs['Color'], b.inputs['Base Color'])
    t = None
    if kind == 'weave': t = N('ShaderNodeTexWave'); t.inputs['Scale'].default_value = 7; t.inputs['Distortion'].default_value = 5; st = .35
    elif kind == 'mail': t = N('ShaderNodeTexVoronoi'); t.inputs['Scale'].default_value = 13; st = .9
    elif kind == 'wood': t = N('ShaderNodeTexWave'); t.inputs['Scale'].default_value = 2.2; t.inputs['Distortion'].default_value = 3; st = .5
    elif kind: t = N('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = 16 if kind == 'grain' else 7; t.inputs['Detail'].default_value = 6; st = .5 if kind == 'grain' else .22
    if t: L(co.outputs['Object'], t.inputs['Vector']); u = N('ShaderNodeBump'); u.inputs['Strength'].default_value = st; u.inputs['Distance'].default_value = .06; L(t.outputs[0], u.inputs['Height']); L(u.outputs[0], b.inputs['Normal'])
    if glow: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = glow
    _m[n] = m; return m

# ------------------------------------------------------------------ shapes (front = -Y)
def add(name, vs, fs, m, smooth=True, bev=0, sub=0, solid=0):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in vs], [], fs); me.update(); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); me.materials.append(mat(m))
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(False)
    if solid: q = o.modifiers.new('t', 'SOLIDIFY'); q.thickness = solid; q.offset = -1
    if bev: q = o.modifiers.new('b', 'BEVEL'); q.width = bev; q.segments = 3; q.limit_method = 'ANGLE'; q.angle_limit = .6
    if sub: q = o.modifiers.new('s', 'SUBSURF'); q.levels = q.render_levels = sub
    for p in me.polygons: p.use_smooth = smooth
    return o
def lathe(prof, m, at=(0, 0, 0), sx=1, sy=1, n=56, open_=0, solid=0, rot=(0, 0, 0), wob=None, sub=0):
    """a turned shape; open_ = degrees left open at the front"""
    a = V(at); R = Euler(rot).to_matrix(); full = open_ <= 0; k = n if full else n + 1; o = math.radians(open_) / 2; vs = []; fs = []
    for i in range(k):
        t = -pi / 2 + (2 * pi * i / n if full else o + (2 * pi - 2 * o) * i / n)
        for r, z in prof: w = wob(t, r, z) if wob else 1; vs.append(R @ V((math.cos(t) * r * sx * w, math.sin(t) * r * sy * w, z)) + a)
    p = len(prof)
    for i in range(n if not full else k):
        j = (i + 1) % k
        for q in range(p - 1): fs.append((i * p + q, j * p + q, j * p + q + 1, i * p + q + 1))
    return add('lathe', vs, fs, m, True, 0, sub, solid)
def tube(pts, r, m, end=None, n=12):
    """a bent pipe; end = its thickness at the far end"""
    c = bpy.data.curves.new('tube', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 4; c.use_fill_caps = True; s = c.splines.new('NURBS'); s.points.add(len(pts) - 1); s.use_endpoint_u = True; s.order_u = min(4, len(pts)); s.resolution_u = n
    for i, p in enumerate(pts): s.points[i].co = (*p, 1); s.points[i].radius = 1 if end is None else 1 + (end / r - 1) * i / max(1, len(pts) - 1)
    o = bpy.data.objects.new('tube', c); S.collection.objects.link(o); c.materials.append(mat(m)); return o
def _op(o, m, smooth=True, bev=0):
    o.data.materials.clear(); o.data.materials.append(mat(m))
    if bev: q = o.modifiers.new('b', 'BEVEL'); q.width = bev; q.segments = 3
    for p in o.data.polygons: p.use_smooth = smooth
    return o
def ball(at, r, m, rot=(0, 0, 0)): bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=24, location=at, rotation=rot); o = bpy.context.object; o.scale = r if hasattr(r, '__len__') else (r, r, r); return _op(o, m)
def box(at, size, m, rot=(0, 0, 0), bev=.03): bpy.ops.mesh.primitive_cube_add(size=1, location=at, rotation=rot); o = bpy.context.object; o.scale = size; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return _op(o, m, True, bev)
def torus(at, R, r, m, rot=(0, 0, 0), sc=(1, 1, 1)): bpy.ops.mesh.primitive_torus_add(location=at, rotation=rot, major_radius=R, minor_radius=r, major_segments=64, minor_segments=16); o = bpy.context.object; o.scale = sc; return _op(o, m)
def cone(at, r, h, m, rot=(0, 0, 0), top=0, n=24, smooth=True): bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=top, depth=h, location=at, rotation=rot); return _op(bpy.context.object, m, smooth)
def gem(at, r, m, flat=.6, n=8, rot=(pi / 2, 0, 0)):
    """a cut stone that looks to the front"""
    a = V(at); R = Euler(rot).to_matrix(); vs = [R @ V((0, 0, -r * .5)) + a]; fs = []
    for k, (q, z) in enumerate(((1, 0), (.62, flat * r))): vs += [R @ V((math.cos((i + .5 * k) * 2 * pi / n) * q * r, math.sin((i + .5 * k) * 2 * pi / n) * q * r, z)) + a for i in range(n)]
    for i in range(n): j = (i + 1) % n; fs += [(0, 1 + j, 1 + i), (1 + i, 1 + j, 1 + n + i), (1 + j, 1 + n + j, 1 + n + i)]
    fs.append(tuple(1 + n + i for i in range(n))); return add('gem', vs, fs, m, False)
def plate(pts, t, m, at=(0, 0, 0), rot=(0, 0, 0), bev=.03, bow=0):
    """a flat outline (x, z) with a thickness; bow = how far the middle comes to the front"""
    R = Euler(rot).to_matrix(); a = V(at); n = len(pts); cx = sum(p[0] for p in pts) / n; cz = sum(p[1] for p in pts) / n; rings = [1, .72, .4]; vs = []; fs = []
    for side in (-1, 1):
        for q in rings: vs += [R @ V((cx + (x - cx) * q, side * t / 2 - bow * (1 - q * q), cz + (z - cz) * q)) + a for x, z in pts]
        vs.append(R @ V((cx, side * t / 2 - bow, cz)) + a)
    W = len(rings) * n + 1
    for s in (0, 1):
        for q in range(len(rings) - 1): fs += [(s * W + q * n + i, s * W + q * n + (i + 1) % n, s * W + (q + 1) * n + (i + 1) % n, s * W + (q + 1) * n + i) for i in range(n)]
        q = len(rings) - 1; fs += [(s * W + q * n + i, s * W + q * n + (i + 1) % n, s * W + W - 1) for i in range(n)]
    fs += [(i, (i + 1) % n, W + (i + 1) % n, W + i) for i in range(n)]; return add('plate', vs, fs, m, True, bev)
def mirror(f):
    for s in (-1, 1): f(s)
def rim(pts, r, m, y=0, closed=True): p = [(x, y, z) for x, z in pts]; return tube(p + (p[:1] if closed else []), r, m)

# ------------------------------------------------------------------ helmets
DOME = [(1.0, -.25), (1.02, .1), (.96, .42), (.78, .72), (.45, .94), (0, 1.02)]
def hood(m, trim='dark', fur=False):
    lathe([(1.25, -1.0), (1.05, -.62), (1.03, -.2), (1.05, .2), (.94, .62), (.62, .98), (.22, 1.2), (0, 1.24)], m, open_=78, solid=.10, sy=1.1, sub=1, wob=lambda t, r, z: 1 + .03 * math.sin(t * 7 + z * 3)); ball((0, .15, .02), (.86, .8, .95), 'hole'); tube([(-.66, -.86, -1.0), (-.70, -.9, -.4), (-.68, -.88, .2), (-.45, -.72, .72), (0, -.42, 1.08), (.45, -.72, .72), (.68, -.88, .2), (.70, -.9, -.4), (.66, -.86, -1.0)], .085, trim)
    if fur:
        random.seed(3)
        for i in range(90): t = i / 89; a = (t - .5) * 2; x = .74 * math.sin(a * 1.9); z = 1.02 * math.cos(a * 1.9) + .02; ball((x + random.uniform(-.07, .07), -.80 + .30 * max(0, z) + random.uniform(-.08, .08), z * .95 - .12), (.15, .13, .15), 'fur')
def coif(m='mail'): lathe([(1.32, -1.05), (1.08, -.62), (.98, -.1)] + DOME[1:], m, open_=62, solid=.07, sy=1.08); ball((0, .12, 0), (.88, .82, .92), 'hole'); torus((0, .02, .42), .93, .07, 'leather', (.12, 0, 0), (1, 1.06, 1))
def sallet(m, trim, slit='hole'): lathe([(1.18, -.62), (1.04, -.42)] + DOME, m, sy=1.12); torus((0, 0, -.18), 1.03, .065, trim, sc=(1, 1.12, 1)); box((0, -1.08, .12), (1.15, .30, .13), slit, bev=.03); tube([(0, -1.17, -.12), (0, -1.10, .45), (0, -.62, .92), (0, 0, 1.08), (0, .7, .85)], .07, trim); mirror(lambda s: ball((s * 1.03, -.1, -.18), .11, trim))
def great(m, trim, slit='hole'): lathe([(.93, -1.1), (1.0, -.95), (1.02, -.1), (.98, .5), (.86, .78), (.5, .95), (0, .99)], m, sy=1.1); torus((0, 0, -.98), .97, .07, trim, sc=(1, 1.1, 1)); torus((0, 0, .52), .97, .05, trim, sc=(1, 1.1, 1)); box((0, -1.12, -.28), (.17, .12, 1.42), trim); box((0, -1.10, .14), (1.35, .12, .26), trim); mirror(lambda s: box((s * .34, -1.15, .14), (.44, .1, .11), slit, bev=.02)); [ball((s * (.28 + .15 * (i % 2)), -1.06, -.42 - .16 * i), .045, 'hole') for s in (-1, 1) for i in range(4)]
def horns(m='bone', up=1.0, r=.23): mirror(lambda s: tube([(s * .82, -.05, .45), (s * 1.35, -.1, .55), (s * 1.62, -.15, .95 * up), (s * 1.42, -.25, 1.55 * up)], r, m, .02))
def crown(m, stone, spikes=8, h=.75):
    lathe([(1.0, -.45), (1.04, -.40), (1.04, .10), (1.0, .14)], m, solid=.09); torus((0, 0, -.42), 1.03, .07, m); torus((0, 0, .1), 1.03, .055, m)
    for i in range(spikes): a = -pi / 2 + i * 2 * pi / spikes; c, s = math.cos(a), math.sin(a); q = h * (1.25 if i % 2 == 0 else .8); cone((c * 1.02, s * 1.02, .1 + q / 2), .24, q, m, n=4, rot=(0, 0, a)); ball((c * 1.03, s * 1.03, .1 + q), .09, m); gem((c * 1.12, s * 1.12, -.15), .15, stone, rot=(pi / 2, 0, a + pi / 2))
def circlet(m, stone): torus((0, 0, 0), 1.05, .07, m, (.12, 0, 0)); torus((0, 0, .16), 1.02, .035, m, (.12, 0, 0)); mirror(lambda s: tube([(0, -1.05, -.05), (s * .3, -1.06, .35), (s * .55, -.95, .12)], .05, m)); mirror(lambda s: tube([(s * .12, -1.08, .1), (s * .22, -1.05, .6), (s * .02, -1.02, .95)], .05, m, .015)); gem((0, -1.12, .12), .27, stone, n=6); mirror(lambda s: gem((s * .62, -.92, -.05), .13, stone, rot=(pi / 2, 0, s * .6)))
def tricorn(m, trim):
    vs = []; fs = []; n = 72; rs = [0, .35, .62, .66, .95, 1.3, 1.55]; hs = [.98, .95, .74, 0, .0, .04, .08]
    for r, h in zip(rs, hs):
        for i in range(n): a = 2 * pi * i / n; f = max(0, math.cos(1.5 * (a + pi / 2)) ** 2); k = max(0, r - .66) / .89; up = (1 - f ** .7) * k; vs.append((math.cos(a) * r * (1 - .36 * up), math.sin(a) * r * (1 - .36 * up), h + .72 * up))
    for j in range(len(rs) - 1): fs += [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for i in range(n)]
    add('hat', vs, fs, m, True, solid=.07, sub=1); k = (len(rs) - 1) * n; tube([vs[k + i] for i in range(0, n, 2)] + [vs[k]], .055, trim); torus((0, 0, .1), .66, .05, trim); tube([(.7, -.6, .5), (1.2, -.4, 1.1), (1.5, .3, 1.6), (1.3, .9, 1.5)], .15, 'red', .03)
def mask(m, trim): lathe([(.25, -1.15), (.6, -.95), (.86, -.45), (.95, .1), (.88, .6), (.6, .95), (.2, 1.08)], m, sy=.62, open_=0); mirror(lambda s: ball((s * .36, -.55, .22), (.22, .12, .13), 'hole', (0, s * .2, 0))); box((0, -.64, -.08), (.12, .16, .46), trim); box((0, -.55, -.6), (.42, .12, .06), 'hole'); [box((x, -.56, -.6), (.035, .16, .24), trim, bev=.01) for x in (-.15, 0, .15)]; torus((0, .1, .4), .93, .06, 'leather', (.1, 0, 0), (1, .66, 1))
def goggles(m, glass): mirror(lambda s: (torus((s * .42, -1.08, .15), .29, .09, m, (pi / 2 - .1, 0, s * .22)), ball((s * .42, -1.06, .15), (.27, .1, .27), glass, (0, 0, s * .22)))); box((0, -1.15, .18), (.2, .1, .1), m)

# ------------------------------------------------------------------ chest
TORSO = [(.62, -1.15), (.70, -1.0), (.66, -.55), (.80, .05), (.92, .45), (.82, .78), (.46, .98), (.34, 1.02)]
def torso(m, k=1.0, neck='hole', open_=0): lathe([(r * k, z) for r, z in TORSO], m, sx=1.05, sy=.66, open_=open_, solid=.05 if open_ else 0); ball((0, 0, .98), (.33, .24, .08), neck)
def sleeves(m, n=1.0, cuff=None): mirror(lambda s: (tube([(s * .72, 0, .70), (s * 1.02, -.02, .42), (s * 1.18, -.08, -.02), (s * 1.24, -.16, -.42 * n)], .27, m, .20), torus((s * 1.24, -.16, -.40 * n), .20, .05, cuff, (.3, s * .15, 0)) if cuff else None))
def pads(m, trim, big=1.0, spike=None): mirror(lambda s: [lathe([(.52 * big, 0), (.50 * big, .16), (.36 * big, .34), (0, .42)], m, (s * (.92 + .06 * i), -.02, .52 - .20 * i), sy=.95, rot=(0, s * (.55 + .16 * i), 0)) for i in range(3)] + [torus((s * .93, -.02, .54), .51 * big, .04, trim, (0, s * .55, 0), (1, .95, 1))] + ([cone((s * (1.05 + .1 * i), 0, .98 - .14 * i), .1, .5, spike, (0, s * (.5 + .25 * i), 0)) for i in range(3)] if spike else []))
def breast(m, trim, stone=None): torso(m); tube([(0, -.60, .85), (0, -.66, .4), (0, -.58, -.1), (0, -.50, -.6)], .045, trim); mirror(lambda s: tube([(0, -.55, -.1), (s * .4, -.52, .0), (s * .78, -.25, .18)], .035, trim)); torus((0, 0, -.60), .67, .06, trim, sc=(1.05, .68, 1)); torus((0, 0, .95), .40, .06, trim, sc=(1.05, .72, 1)); [lathe([(.72 + .05 * i, 0), (.68 + .05 * i, .2)], m, (0, 0, -.82 - .17 * i), sx=1.05, sy=.70, solid=.04) for i in range(3)]; stone and gem((0, -.68, .42), .19, stone)
def belt(m, buckle): torus((0, 0, -.58), .67, .075, m, sc=(1.05, .69, 1)); box((0, -.52, -.58), (.26, .1, .22), buckle)
def robe(m, trim, stone=None): lathe([(1.02, -1.5), (.92, -1.0), (.68, -.5), (.80, .05), (.90, .45), (.80, .78), (.46, .98), (.36, 1.02)], m, sx=1.05, sy=.70, wob=lambda t, r, z: 1 + (.05 * math.sin(t * 9) if z < -.4 else 0)); ball((0, 0, .98), (.34, .26, .08), 'hole'); sleeves(m, 1.35, trim); belt(trim, trim); mirror(lambda s: tube([(s * .30, -.32, 1.0), (s * .12, -.60, .5), (s * .05, -.56, -.4), (s * .10, -.70, -1.45)], .05, trim)); stone and gem((0, -.64, .45), .16, stone)
def cloak(m, trim, fur=False, clasp='gold'):
    lathe([(1.35, -1.5), (1.22, -.8), (1.10, -.1), (1.02, .45), (.72, .82), (.44, 1.0)], m, open_=52, solid=.07, sy=.72, wob=lambda t, r, z: 1 + .06 * math.sin(t * 11) * max(0, (.8 - z) / 2)); lathe([(.9, -1.4), (.6, -.5), (.7, .4), (.4, .9)], 'dark', sy=.55, sx=.95)
    if fur:
        random.seed(5)
        for i in range(120): a = 2 * pi * i / 120; ball((math.cos(a) * (.80 + random.uniform(-.1, .12)), math.sin(a) * (.56 + random.uniform(-.08, .1)), .78 + random.uniform(-.14, .12)), (.17, .17, .15), 'fur')
    else: torus((0, 0, .92), .54, .1, trim, sc=(1.05, .75, 1))
    ball((0, -.62, .62), .15, clasp); mirror(lambda s: tube([(s * .52, -.60, .3), (s * .62, -.72, -.5), (s * .68, -.88, -1.45)], .045, trim))

# ------------------------------------------------------------------ gloves and boots: always a pair
def glove(m, trim, kind, at, s, turn):
    base = V(at); R = Euler((.12, 0, turn)).to_matrix(); P = lambda x, y, z: tuple(R @ V((x * s, y, z)) + base); plated = kind == 'plate'
    ball(P(0, 0, .12), (.40, .24, .44), m); [tube([P(x, 0, .34), P(x * 1.12, -.04, .66), P(x * 1.15, -.12, .86 + h)], .105, m, .085) for x, h in ((-.28, .02), (-.09, .13), (.10, .10), (.28, -.02))]; tube([P(-.30, -.03, -.02), P(-.56, -.10, .20), P(-.60, -.16, .48)], .115, m, .09)
    o = lathe([(.27, 0), (.33, -.25), (.46, -.72)], m, P(0, 0, -.14), sy=.8, solid=.05, rot=(.12, 0, turn)); torus(P(0, .01, -.86), .46, .05, trim, (.12, 0, turn), (1, .8, 1))
    if plated: [lathe([(.40 - .02 * i, 0), (.33, .12)], m, P(0, 0, -.62 + i * .2), sy=.85, solid=.04, rot=(.12, 0, turn)) for i in range(3)]; [ball(P(x, -.13, .42), (.10, .09, .09), trim) for x in (-.28, -.09, .10, .28)]; box(P(0, -.20, .16), (.46, .1, .30), trim, (.12, 0, turn), .04)
    if kind == 'wrap': [torus(P(0, 0, z), .345 + (.10 if z < -.3 else 0), .05, trim, (.12 + .22 * (-1) ** i, 0, turn), (1, .72, 1)) for i, z in enumerate((.12, -.06, -.24, -.42, -.6))]
    if kind == 'leather': tube([P(-.2, -.24, .3), P(0, -.27, .0), P(.05, -.3, -.4)], .025, trim); [box(P(0, -.32, z), (.5, .05, .06), trim, (.12, 0, turn), .01) for z in (-.35, -.55)]
def gloves(m, trim, kind, stone=None):
    glove(m, trim, kind, (-.52, .10, 0), 1, .28); glove(m, trim, kind, (.52, -.22, -.12), -1, -.20)
    if stone: gem((-.48, -.24, .10), .13, stone); gem((.50, -.56, -.02), .13, stone)
def boot(m, trim, kind, at, turn):
    b = V(at); R = Euler((0, 0, turn)).to_matrix(); P = lambda x, y, z: tuple(R @ V((x, y, z)) + b); top = {'sandal': -.35, 'slipper': -.45, 'low': .25, 'plate': .75, 'high': .75}[kind]
    ball(P(0, -.32, -.86), (.30, .62, .24), m, (0, 0, turn)); ball(P(0, .12, -.72), (.30, .34, .36), m, (0, 0, turn)); box(P(0, -.18, -1.04), (.56, 1.12, .10), 'dark', (0, 0, turn), .05)
    if kind == 'slipper': tube([P(0, -.80, -.80), P(0, -1.12, -.74), P(0, -1.18, -.45), P(0, -.98, -.38)], .16, m, .03); torus(P(0, .10, -.52), .29, .06, trim, (.1, 0, turn), (1, 1.1, 1)); return
    if kind == 'sandal': [torus(P(0, -.62 + .26 * i, -.80 + .07 * i), .27, .045, trim, (pi / 2 - .3, 0, turn), (1.05, .9, 1)) for i in range(3)]; [torus(P(0, .08, -.42 + .2 * i), .27, .04, trim, (.1 * (-1) ** i, 0, turn), (1, 1.05, 1)) for i in range(3)]; lathe([(.26, -.6), (.24, .1)], 'cloth', P(0, .08, 0), rot=(0, 0, turn)); return
    lathe([(.30, -.75), (.27, -.35), (.33, top - .25), (.37, top)], m, P(0, .08, 0), sy=1.08, solid=.05, rot=(0, 0, turn)); torus(P(0, .08, top), .37, .055, trim, (0, 0, turn), (1, 1.08, 1))
    if kind == 'plate': [lathe([(.33, 0), (.26, .16)], m, P(0, -.52 + .22 * i, -.80 + .06 * i), sy=.9, solid=.04, rot=(pi / 2 - .35, 0, turn)) for i in range(3)]; ball(P(0, -.26, top + .02), (.27, .16, .25), trim); tube([P(0, -.32, top - .2), P(0, -.27, -.1), P(0, -.27, -.5)], .05, trim)
    else: [box(P(0, -.27, z), (.62, .12, .09), trim, (0, 0, turn), .02) for z in ((-.4, -.05) if kind == 'low' else (-.4, .0, .4))]; [ball(P(.0, -.35, z), .06, 'brass') for z in ((-.4, -.05) if kind == 'low' else (-.4, .0, .4))]
def boots(m, trim, kind, stone=None): boot(m, trim, kind, (-.46, .25, .10), .30); boot(m, trim, kind, (.44, -.15, -.05), .12); stone and [gem(p, .13, stone) for p in ((-.42, -.08, .75), (.44, -.50, .60))]

# ------------------------------------------------------------------ shields, rings, amulets
ROUND = [(math.cos(i * 2 * pi / 40), math.sin(i * 2 * pi / 40)) for i in range(40)]; KITE = [(0, 1.15), (.45, 1.08), (.78, .88), (.86, .5), (.74, 0), (.48, -.6), (.2, -1.1), (0, -1.35)]; HEATER = [(0, .98), (.5, 1.02), (.92, .98), (.94, .4), (.82, -.2), (.5, -.75), (0, -1.15)]; TOWER = [(0, 1.35), (.5, 1.28), (.82, 1.12), (.84, .3), (.84, -.8), (.78, -1.1), (.4, -1.28), (0, -1.34)]
full = lambda h: h + [(-x, z) for x, z in reversed(h) if x > 0]
def shield(shape, m, trim, face=None, stone=None, boss=True):
    p = shape if len(shape) > 30 else full(shape); plate(p, .14, m, bow=.24); rim([(x * 1.0, z) for x, z in p], .075, trim)
    if face == 'cross': box((0, -.30, -.02), (.17, .1, 1.7), trim); box((0, -.30, .32), (1.25, .1, .17), trim)
    if face == 'half': plate([(max(0, x) * .9, z * .9) for x, z in p if x >= -.001] + [(0, min(z for _, z in p) * .9)], .1, 'red', at=(0, -.13, 0), bow=.16)
    if face == 'skull': ball((0, -.30, .28), (.42, .22, .42), 'bone'); box((0, -.36, -.16), (.40, .2, .30), 'bone', bev=.06); mirror(lambda s: ball((s * .17, -.49, .27), (.12, .08, .13), 'fire')); [box((x, -.48, -.20), (.03, .06, .2), 'hole', bev=.005) for x in (-.12, -.04, .04, .12)]
    if face == 'planks': [box((x, -.16, 0), (.03, .10, 1.75), 'dark', bev=.005) for x in (-.5, -.17, .17, .5)]
    if boss and face not in ('skull',): ball((0, -.30, .10 if face != 'cross' else .32), (.22, .16, .22), trim)
    if stone: gem((0, -.46, .10 if face != 'cross' else .32), .15, stone)
def ring(m, stone, kind='gem'):
    torus((0, 0, -.1), .80, .13, m, (pi / 2, 0, 0), (1, 1, 1.35))
    if kind == 'band': [box((math.cos(a) * .8, 0, math.sin(a) * .8 - .1), (.10, .42, .06), 'dark', (0, -a + pi / 2, 0), .01) for a in [i * pi / 5 for i in range(10)]]; return
    if kind == 'signet': cone((0, -.02, .86), .46, .24, m, top=.40, n=8, smooth=False); lathe([(.36, 0), (0, .02)], stone, (0, -.02, .98)); [box((0, -.02, 1.0), s, m, bev=.01) for s in ((.09, .42, .06), (.36, .09, .06))]; return
    if kind == 'seed': [tube([(0, 0, .75), (s * .35, -.05, .95), (s * .55, -.05, 1.35)], .08, 'gem_green', .02) for s in (-1, 1)]; ball((0, 0, 1.0), (.24, .22, .32), stone); return
    cone((0, 0, .82), .30, .22, m, top=.42, n=12); gem((0, 0, .98), .42, stone, .75, 8 if kind == 'gem' else 4, (0, 0, .2)); [tube([(math.cos(a) * .40, math.sin(a) * .40, .80), (math.cos(a) * .44, math.sin(a) * .44, 1.05), (math.cos(a) * .33, math.sin(a) * .33, 1.22)], .05, m, .03) for a in [pi / 4 + i * pi / 2 for i in range(4)]]
    if kind == 'fury': mirror(lambda s: cone((s * .62, 0, .72), .13, .5, m, (0, s * .8, 0)))
def chain(m='silver'):
    n = 30
    for i in range(n): t = i / (n - 1); a = pi * (1.32 - 1.64 * t); x = .62 * math.cos(a); z = .52 + .58 * math.sin(a); torus((x, .05, z), .075, .028, m, (pi / 2 if i % 2 else .4, -a, 0), (1.35, 1, 1))
def amulet(kind, m, stone):
    chain(m if m not in ('wood',) else 'leather')
    z = -.55
    if kind == 'heart': p = [(.62 * math.sin(t) ** 3 * 1.05, .055 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * .85) for t in [i * 2 * pi / 48 for i in range(48)]]; plate(p, .30, stone, (0, 0, z), bow=.18, bev=.06); rim([(x * 1.08, q * 1.08 + z) for x, q in p], .065, m)
    elif kind == 'ankh': torus((0, 0, z + .32), .27, .10, m, (pi / 2, 0, 0), (1, 1.25, 1)); box((0, 0, z - .38), (.20, .17, .80), m, bev=.05); box((0, 0, z - .05), (.88, .17, .20), m, bev=.05); gem((0, -.12, z - .05), .17, stone)
    elif kind == 'disc': cone((0, 0, z), .62, .16, m, (pi / 2, 0, 0), .58, 48); torus((0, -.08, z), .56, .06, m, (pi / 2, 0, 0)); [cone((.36 * math.sin(a), -.10, z + .36 * math.cos(a)), .07, .22, stone, (0, a, 0), n=4) for a in [i * pi / 4 for i in range(8)]]; gem((0, -.10, z), .22, stone)
    elif kind == 'moon': p = [(.62 * math.cos(a), .62 * math.sin(a)) for a in [math.radians(40 + 280 * i / 30) for i in range(31)]] + [(.20 + .46 * math.cos(a), .46 * math.sin(a)) for a in [math.radians(310 - 260 * i / 24) for i in range(25)]]; plate(p, .20, m, (0, 0, z), bev=.05); gem((.22, -.10, z), .24, stone)
    elif kind == 'star': [cone((.42 * math.sin(a), 0, z + .42 * math.cos(a)), .20, .62, m, (0, a, 0), n=4) for a in [i * 2 * pi / 5 for i in range(5)]]; ball((0, 0, z), (.26, .2, .26), m); gem((0, -.17, z), .22, stone)
    elif kind == 'lion':
        [cone((.50 * math.cos(a), .06, z + .50 * math.sin(a)), .16, .40, m, (0, pi / 2 - a, 0)) for a in [i * 2 * pi / 14 for i in range(14)]]; ball((0, -.05, z), (.42, .26, .44), m); ball((0, -.28, z - .13), (.20, .16, .16), m); mirror(lambda s: (gem((s * .16, -.28, z + .10), .07, stone), ball((s * .30, -.02, z + .40), .12, m)))
    elif kind == 'coil': [torus((0, 0, z + .32 - .16 * i), .34 - .02 * abs(i - 2), .06, m, (.12, 0, 0)) for i in range(5)]; ball((0, 0, z), (.17, .17, .48), stone)
    elif kind == 'rosary': [ball((.52 * math.sin(a), -.02, .02 + z * .3 + .3 * math.cos(a)), .12, stone) for a in [math.radians(110 + 140 * i / 6) for i in range(7)]]; box((0, 0, z - .22), (.16, .14, .72), m, bev=.03); box((0, 0, z - .10), (.48, .14, .16), m, bev=.03)
    else: plate(full([(0, .55), (.3, .42), (.42, 0), (.3, -.42), (0, -.62)]), .2, m, (0, 0, z), bev=.05); [tube([(-.2, -.14, z + q), (0, -.16, z + q + .12), (.2, -.14, z + q)], .03, 'dark') for q in (-.2, 0, .2)]

# ------------------------------------------------------------------ which item gets which recipe
R = {
 'pilgrim_hood': lambda: hood('cloth'), 'penitent_mask': lambda: mask('iron', 'bronze'), 'templar_helm': lambda: great('iron', 'silver', 'ice'), 'night_circlet': lambda: circlet('silver', 'gem_blue'), 'hunter_head': lambda: (sallet('leather', 'dark'), tube([(.75, -.5, .5), (1.0, -.1, 1.1), (.8, .5, 1.7)], .12, 'green', .02)), 'ringmail_head': lambda: coif(), 'bronze_head': lambda: sallet('bronze', 'brass'), 'steel_head': lambda: great('steel', 'iron'), 'lantern_head': lambda: great('steel', 'gold', 'sun'), 'crown_head': lambda: (sallet('steel', 'gold'), crown('gold', 'gem_red', 8, .55)), 'tidesteel_head': lambda: tricorn('dark', 'tide'), 'hellforged_head': lambda: (great('hell', 'bronze', 'fire'), horns('hell', 1.2)), 'starwoven_head': lambda: circlet('gold', 'gem_violet'), 'iron_helm': lambda: sallet('iron', 'steel'), 'hunter_cowl': lambda: hood('green', 'leather'), 'knight_greathelm': lambda: great('steel', 'brass'), 'horned_helm': lambda: (sallet('black', 'bronze', 'fire'), horns()), 'crown_of_ash': lambda: crown('black', 'fire', 10, .95), 'visor_helm': lambda: sallet('silver', 'black', 'neon'), 'furclad_hood': lambda: hood('leather', 'dark', True), 'brass_helm': lambda: (sallet('brass', 'bronze'), goggles('bronze', 'gem_green')),
 'pilgrim_robe': lambda: robe('cloth', 'leather'), 'penitent_cloak': lambda: cloak('red', 'dark', clasp='iron'), 'templar_plate': lambda: (sleeves('mail'), breast('iron', 'silver', 'ice'), pads('iron', 'silver')), 'night_coat': lambda: cloak('night', 'silver', clasp='gem_blue'), 'wyrm_plate': lambda: (sleeves('scale'), breast('scale', 'gold', 'gem_green'), pads('scale', 'gold', 1.1, 'bone')), 'guardian_armor': lambda: (sleeves('bronze'), breast('brass', 'gold', 'gem_blue'), pads('brass', 'gold', 1.25)), 'hunter_chest': lambda: (torso('leather'), belt('dark', 'brass'), sleeves('green', 1, 'leather')), 'ringmail_chest': lambda: (torso('mail'), sleeves('mail', .6), belt('leather', 'iron')), 'bronze_chest': lambda: (sleeves('leather', .5), breast('bronze', 'brass'), pads('bronze', 'brass', .85)), 'steel_chest': lambda: (sleeves('mail'), breast('steel', 'iron'), pads('steel', 'iron')), 'lantern_chest': lambda: (sleeves('mail'), breast('steel', 'gold', 'sun'), pads('steel', 'gold')), 'crown_chest': lambda: (sleeves('red', 1, 'gold'), breast('steel', 'gold', 'gem_red'), pads('gold', 'gold', 1.1)), 'tidesteel_chest': lambda: (sleeves('dark', 1, 'tide'), breast('tide', 'brass'), pads('tide', 'brass', .9)), 'hellforged_chest': lambda: (sleeves('hell'), breast('hell', 'bronze', 'fire'), pads('hell', 'bronze', 1.2, 'black')), 'starwoven_chest': lambda: robe('star', 'gold', 'gem_violet'), 'chainmail': lambda: (torso('mail'), sleeves('mail', 1.1), torus((0, 0, .95), .42, .07, 'leather', sc=(1.05, .72, 1))), 'knight_plate': lambda: (sleeves('mail'), breast('silver', 'brass', 'gem_red'), pads('silver', 'brass')), 'hunter_cloak': lambda: cloak('green', 'leather', clasp='bronze'), 'ashen_robe': lambda: robe('ash', 'dark'), 'royal_mantle': lambda: cloak('red', 'gold', True, 'gem_red'), 'nanoweave_chest': lambda: (sleeves('black', 1, 'neon'), breast('black', 'neon', 'neon')), 'mammoth_cloak': lambda: cloak('leather', 'bone', True, 'bone'),
 'pilgrim_wraps': lambda: gloves('white', 'cloth', 'wrap'), 'penitent_gloves': lambda: gloves('dark', 'red', 'leather'), 'templar_gauntlets': lambda: gloves('iron', 'silver', 'plate', 'ice'), 'hunter_hands': lambda: gloves('leather', 'dark', 'leather'), 'ringmail_hands': lambda: gloves('mail', 'leather', 'mail'), 'bronze_hands': lambda: gloves('bronze', 'brass', 'plate'), 'steel_hands': lambda: gloves('steel', 'iron', 'plate'), 'lantern_hands': lambda: shield(KITE, 'steel', 'gold', 'cross', 'sun'), 'crown_hands': lambda: shield(HEATER, 'silver', 'gold', 'half', 'gem_red'), 'tidesteel_hands': lambda: shield(ROUND, 'tide', 'brass'), 'hellforged_hands': lambda: shield(TOWER, 'hell', 'bronze', 'skull'), 'starwoven_hands': lambda: gloves('star', 'gold', 'wrap', 'gem_violet'), 'vigil_gauntlets': lambda: gloves('silver', 'gold', 'plate', 'gem_white'), 'abyssal_gauntlets': lambda: gloves('black', 'black', 'plate', 'dusk'), 'iron_gauntlets': lambda: gloves('iron', 'steel', 'plate'), 'hunter_gloves': lambda: gloves('green', 'leather', 'leather'),
 'pilgrim_sandals': lambda: boots('leather', 'leather', 'sandal'), 'penitent_boots': lambda: boots('dark', 'red', 'low'), 'templar_greaves': lambda: boots('iron', 'silver', 'plate', 'ice'), 'hunter_legs': lambda: boots('leather', 'dark', 'low'), 'ringmail_legs': lambda: boots('mail', 'leather', 'high'), 'bronze_legs': lambda: boots('bronze', 'brass', 'plate'), 'steel_legs': lambda: boots('steel', 'iron', 'plate'), 'lantern_legs': lambda: boots('steel', 'gold', 'plate', 'sun'), 'crown_legs': lambda: boots('silver', 'gold', 'plate', 'gem_red'), 'tidesteel_legs': lambda: boots('dark', 'tide', 'high'), 'hellforged_legs': lambda: boots('hell', 'bronze', 'plate', 'fire'), 'starwoven_legs': lambda: boots('star', 'gold', 'slipper'), 'vigil_greaves': lambda: boots('silver', 'gold', 'plate', 'gem_white'), 'abyssal_greaves': lambda: boots('black', 'black', 'plate', 'dusk'), 'chain_leggings': lambda: boots('mail', 'iron', 'high'), 'knight_greaves': lambda: boots('silver', 'brass', 'plate'), 'hunter_boots': lambda: boots('green', 'leather', 'high'),
 'wooden_buckler': lambda: shield(ROUND, 'wood', 'iron', 'planks'), 'pilgrim_kite': lambda: shield(KITE, 'white', 'leather', 'cross'), 'guard_roundshield': lambda: shield(ROUND, 'steel', 'brass'), 'templar_tower': lambda: shield(TOWER, 'iron', 'silver', 'cross', 'ice'), 'vigil_aegis': lambda: shield(HEATER, 'silver', 'gold', 'cross', 'sun'), 'abyssal_bulwark': lambda: shield(TOWER, 'black', 'hell', 'skull'),
 'ring_vigor': lambda: ring('iron', 'gem_red'), 'ring_endurance': lambda: ring('bronze', 'gem_green'), 'ring_sorcery': lambda: ring('silver', 'gem_blue', 'cut'), 'ring_fury': lambda: ring('gold', 'gem_red', 'fury'), 'veil_ring': lambda: ring('black', 'gem_violet', 'cut'), 'forest_ring': lambda: ring('wood', 'gem_amber', 'seed'), 'might_ring': lambda: ring('iron', 'red', 'signet'), 'garnet_band': lambda: ring('gold', 'gem_red'), 'sapphire_loop': lambda: ring('silver', 'gem_blue'), 'amethyst_seal': lambda: ring('gold', 'gem_violet', 'signet'), 'corsair_signet': lambda: ring('tide', 'gem_black', 'signet'), 'ring_iron': lambda: ring('iron', 'iron', 'band'), 'ring_hunter': lambda: ring('leather', 'gem_green', 'fury'), 'ring_guard': lambda: ring('brass', 'gem_blue', 'signet'), 'ring_ember': lambda: ring('hell', 'fire'), 'ring_void': lambda: ring('black', 'dusk', 'fury'),
 'amulet_heart': lambda: amulet('heart', 'silver', 'gem_red'), 'amulet_ember': lambda: amulet('rosary', 'gold', 'gem_amber'), 'ankh_return': lambda: amulet('ankh', 'bronze', 'gem_green'), 'blood_ankh': lambda: amulet('ankh', 'black', 'gem_red'), 'azure_ankh': lambda: amulet('ankh', 'silver', 'gem_blue'), 'sun_ankh': lambda: amulet('ankh', 'gold', 'sun'), 'starheart_charm': lambda: amulet('star', 'gold', 'gem_violet'), 'wooden_charm': lambda: amulet('charm', 'wood', 'wood'), 'amulet_guard': lambda: amulet('disc', 'brass', 'gem_blue'), 'amulet_moon': lambda: amulet('moon', 'silver', 'gem_white'), 'amulet_lion': lambda: amulet('lion', 'gold', 'gem_red'), 'aegis_coil': lambda: amulet('coil', 'brass', 'neon')}
exec(open(HERE + '/icons_sets.py', encoding='utf-8').read()) if os.path.exists(HERE + '/icons_sets.py') else None   # the legendary sets have their own file

GLOW = {'fire': (1, .30, .05), 'holy': (1, .80, .35), 'dark': (.5, .12, 1), 'shadow': (.5, .12, 1), 'bleed': (1, .05, .05), 'ice': (.3, .75, 1), 'frost': (.3, .75, 1), 'energy': (.1, 1, 1), 'earth': (.6, .8, .2)}
def model_of(d):
    """the same choice as CharacterVisual.ModelOf"""
    i, c = d['id'], d.get('class', ''); has = lambda *w: any(x in i for x in w)
    if i.startswith('lg_'): return i
    if c == 'sword': return 'greatsword' if has('greatsword', 'giants', 'kingsblade', 'longblade', 'holy_blade') else 'flame' if has('ember', 'sunfire', 'abyssal', 'nightfall') else 'curved' if has('sabre', 'serpent', 'falchion') else 'katana' if has('rapier', 'plasma', 'storm') else 'sword'
    if c == 'club': return 'hammer' if has('hammer', 'maul', 'crusher', 'stonefist') else 'staff' if has('scepter') else 'club'
    return c
def weapon(d):
    n = 'weapon_' + model_of(d); f = f'{G}/Models/Remodel/{n}'; bpy.ops.import_scene.fbx(filepath=f'{f}/{n}.fbx'); obs = [o for o in bpy.context.selected_objects if o.type == 'MESH']; low = [o for o in obs if o.name.upper().endswith(('LOD1', 'LOD2'))]
    for o in low: bpy.data.objects.remove(o)
    obs = [o for o in obs if o not in low]; tone = {0: (.75, .72, .68), 1: (.95, .95, .95), 2: (1.0, 1.02, 1.08), 3: (1.05, 1.0, .92), 4: (1.1, 1.02, .88), 5: (1.14, 1.06, .8)}[d['rarity']]; glow = GLOW.get(d.get('elem', ''))
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; img = lambda s: next((bpy.data.images.load(f'{f}/{n}_{s}{e}') for e in ('.jpg', '.png') if os.path.exists(f'{f}/{n}_{s}{e}')), None)
    c = nt.nodes.new('ShaderNodeTexImage'); c.image = img('Color'); g = nt.nodes.new('ShaderNodeMix'); g.data_type = 'RGBA'; g.blend_type = 'MULTIPLY'; g.inputs['Factor'].default_value = 1; nt.links.new(c.outputs[0], g.inputs['A']); g.inputs['B'].default_value = (*[x * 1.5 for x in tone], 1); nt.links.new(g.outputs['Result'], b.inputs['Base Color']); b.inputs['Metallic'].default_value = .65; b.inputs['Roughness'].default_value = .33
    q = img('Normal')
    if q: q.colorspace_settings.name = 'Non-Color'; t = nt.nodes.new('ShaderNodeTexImage'); t.image = q; w = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t.outputs[0], w.inputs['Color']); nt.links.new(w.outputs[0], b.inputs['Normal'])
    if glow:   # the element shows on the thin rim of the steel
        l = nt.nodes.new('ShaderNodeLayerWeight'); l.inputs[0].default_value = .45; p = nt.nodes.new('ShaderNodeMath'); p.operation = 'MULTIPLY'; p.inputs[1].default_value = 1.4 + .5 * d['rarity']; nt.links.new(l.outputs['Facing'], p.inputs[0]); b.inputs['Emission Color'].default_value = (*glow, 1); nt.links.new(p.outputs[0], b.inputs['Emission Strength'])
    for o in obs: [setattr(o.material_slots[i], 'material', m) if not (o.material_slots[i].material and o.material_slots[i].material.name.startswith('Glow')) else None for i in range(len(o.material_slots))]
    fat = {'spear': 2.1, 'staff': 1.6, 'dagger': 1.25}.get(model_of(d), 1.45 if d.get('class') == 'sword' else 1.15)   # a thin thing disappears in a small cell
    for o in obs: o.matrix_world = __import__('mathutils').Matrix.Diagonal((fat, fat, 1, 1)) @ o.matrix_world
    bpy.context.view_layer.update(); return obs

# ------------------------------------------------------------------ camera, light, picture
S.render.engine = 'CYCLES'; S.cycles.samples = 40; S.cycles.use_denoising = True; S.render.film_transparent = True; S.render.resolution_x = S.render.resolution_y = 224; S.render.image_settings.color_mode = 'RGBA'; S.view_settings.view_transform = 'Standard'
try:
    p = bpy.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA', 'HIP'):
        try: p.compute_device_type = kind; p.get_devices(); S.cycles.device = 'GPU'; [setattr(x, 'use', x.type != 'CPU') for x in p.devices]; break
        except Exception: pass
except Exception as e: print('no gpu', e)
def studio(glow):
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes['Background']; t = nt.nodes.new('ShaderNodeTexCoord'); q = nt.nodes.new('ShaderNodeSeparateXYZ'); r = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(t.outputs['Generated'], q.inputs[0]); nt.links.new(q.outputs[2], r.inputs[0]); e = r.color_ramp.elements; e[0].position = .0; e[0].color = (.05, .035, .03, 1); e[1].position = .75; e[1].color = (.95, .92, .85, 1); x = r.color_ramp.elements.new(.45); x.color = (.16, .13, .12, 1); nt.links.new(r.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .9
    def area(at, power, size, c): l = bpy.data.lights.new('l', 'AREA'); l.energy = power; l.size = size; l.color = c; o = bpy.data.objects.new('l', l); S.collection.objects.link(o); o.location = at; o.rotation_euler = (V((0, 0, 0)) - V(at)).to_track_quat('-Z', 'Y').to_euler()
    area((-3.5, -4, 5), 520, 2.5, (1, .95, .86)); area((4.5, 2.5, 2.5), 620, 1.5, glow or (.55, .70, 1)); area((-4, 3, -1), 240, 2, glow or (1, .6, .35))
def shoot(name, obs, view=(.45, -1, .38), roll=0):
    from mathutils import Matrix
    d = V(view).normalized(); rot = (-d).to_track_quat('-Z', 'Y'); rot = rot @ Euler((0, 0, roll)).to_quaternion(); dg = bpy.context.evaluated_depsgraph_get(); inv = rot.inverted(); lo, hi = V((1e9,) * 3), V((-1e9,) * 3)
    for o in obs:
        e = o.evaluated_get(dg); me = e.to_mesh()
        for v in me.vertices:
            p = inv @ (e.matrix_world @ v.co)
            for i in range(3): lo[i] = min(lo[i], p[i]); hi[i] = max(hi[i], p[i])
        e.to_mesh_clear()
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = max(hi.x - lo.x, hi.y - lo.y) * 1.10; c.clip_end = 500; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.rotation_euler = rot.to_euler(); mid = rot @ ((lo + hi) / 2); o.location = mid + d * 60; S.camera = o; S.render.filepath = f'{RAW}/{name}.png'; bpy.ops.render.render(write_still=True); print('ICON', name)
def clean():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)
    _m.clear(); bpy.ops.outliner.orphans_purge(do_recursive=True)
items = [d for d in json.load(open(G + '/Resources/Data/items.json', encoding='utf-8'))['items'] if d['type'] in ('weapon', 'shield', 'head', 'chest', 'hands', 'legs', 'ring', 'amulet')]
if only: items = [d for d in items if d['id'] in only]
for k, d in enumerate(items):
    if k % lanes != lane: continue
    try:
        clean(); glow = GLOW.get(d.get('elem', ''))
        if d['type'] == 'weapon' or d['id'] == 'lg_hatch' or d['type'] == 'shield' and d['id'].startswith('lg_') and d['id'] not in R:
            obs = weapon(d); L = max(max(o.dimensions) for o in obs); studio(glow)
            for o in S.collection.all_objects:
                if o.type == 'LIGHT': o.location *= max(.3, L / 2.6); o.data.size *= max(.3, L / 2.6); o.data.energy *= max(.3, L / 2.6) ** 2
            shoot('it_' + d['id'], obs, (.30, -1, .12), .72 if d['type'] == 'weapon' else 0)
        else:
            if d['id'] not in R: print('NO RECIPE', d['id']); continue
            R[d['id']](); obs = [o for o in S.collection.all_objects if o.type in ('MESH', 'CURVE')]; studio(glow); shoot('it_' + d['id'], obs, (.42, -1, .60) if d['type'] == 'ring' else (.42, -1, .30))
    except Exception as e: import traceback; print('FAILED', d['id'], e); traceback.print_exc()
