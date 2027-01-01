# The painted world for the map window (M): a small relief of the five places, built and rendered in Blender. Own work, no pictures from outside.
# blender -b -P tools/world-map.py -- <out.png>      then tools/world-map-paint.py makes it look painted
import bpy, sys, math, numpy as np
out = sys.argv[sys.argv.index('--') + 1]; rng = np.random.default_rng(9)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
W, H, N, M = 3.3, 2.9, 760, 660   # size and grid of the land
def noise(f, s):
    r = np.random.default_rng(s); g = r.random((int(H * f) + 3, int(W * f) + 3)); y = np.linspace(0, H * f, M); x = np.linspace(0, W * f, N); yi, xi = y.astype(int), x.astype(int); fy = (y - yi)[:, None]; fx = (x - xi)[None]; fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    return (g[yi][:, xi] * (1 - fx) + g[yi][:, xi + 1] * fx) * (1 - fy) + (g[yi + 1][:, xi] * (1 - fx) + g[yi + 1][:, xi + 1] * fx) * fy
def ridge(f, s, o=5): return sum((1 - abs(noise(f * 2 ** i, s + i) * 2 - 1)) ** 2 / 2 ** i for i in range(o)) / 2
X, Y = np.meshgrid(np.linspace(-W / 2, W / 2, N), np.linspace(-H / 2, H / 2, M)); R = ridge(2.2, 1); F = ridge(6, 40, 4)
bump = lambda x, y, r, p=2.0: np.exp(-(((X - x) ** 2 + (Y - y) ** 2) / r ** 2) ** (p / 2)); smooth = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
peak = bump(0, -.05, .36, 1.5); fire = smooth(.62, .3, np.hypot(X + 1.05, (Y - .16) * 1.1)); green = smooth(.72, .4, np.hypot(X - 1.0, (Y + .18) * .8)); back = smooth(.45, 1.1, Y)
Z = .05 + .07 * R + peak * (.56 + .22 * R) + back * .5 * R ** 1.3 + bump(-1.05, .16, .34) * .2 * (.4 + R) - green * .05 * R - smooth(-.55, -1.2, Y) * .16
top = np.hypot(X, Y + .05); Z = np.where(top < .125, Z * smooth(.1, .14, top) + (.655) * (1 - smooth(.1, .14, top)), Z)   # the flat top for the village
river = np.abs(X - (1.05 + .13 * np.sin(Y * 5.2) + .05 * np.sin(Y * 13))); bed = smooth(.085, .03, river) * smooth(.75, .5, Y); Z -= bed * .09; lava = (smooth(.09, .02, np.abs(noise(5, 71) - .5) + .02 * noise(30, 3)) * fire); Z -= lava * .02
cave = bump(0, -.5, .1); Z -= cave * .1; coast = smooth(-.72, -.95, Y + .12 * noise(3, 5)); Z -= coast * .1
c = np.zeros((M, N, 3)); rock = np.array([.17, .155, .15]); c[:] = rock; mix = lambda c, k, col: c * (1 - k[..., None]) + np.array(col) * k[..., None]
c = mix(c, .75 * smooth(.35, .75, noise(7, 8)) * (1 - fire) * smooth(.3, .1, Z), [.12, .13, .07]); c = mix(c, smooth(.5, .64, Z + .07 * F) * .85, [.62, .66, .74]); c = mix(c, fire * .85, [.06, .035, .03]); c = mix(c, green * .95, [.025, .085, .03]); c *= (.55 + .75 * F)[..., None]
v = np.stack([X, Y, Z], -1).reshape(-1, 3); i = np.arange(M * N).reshape(M, N); f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
def mesh(name, v, f, mat, col=None, glow=None, smoothed=True):
    me = bpy.data.meshes.new(name); n = f.shape[1]; me.vertices.add(len(v)); me.vertices.foreach_set('co', v.astype('f').ravel()); me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.astype('i').ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, f.size, n, dtype='i')); me.update(calc_edges=True)
    if col is not None: a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate([col, (glow if glow is not None else np.zeros(len(col)))[:, None]], 1).astype('f').ravel())
    if smoothed: me.polygons.foreach_set('use_smooth', np.ones(len(f), dtype=bool))
    me.materials.append(mat); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
def material(name, base=None, emit=None, power=0, rough=.9, metal=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if base: b.inputs['Base Color'].default_value = (*base, 1)
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = power
    return m
land = material('Land'); nt = land.node_tree; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; b = nt.nodes['Principled BSDF']; nt.links.new(a.outputs['Color'], b.inputs['Base Color']); b.inputs['Emission Color'].default_value = (1, .13, .012, 1); mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 1.7; nt.links.new(a.outputs['Alpha'], mul.inputs[0]); nt.links.new(mul.outputs[0], b.inputs['Emission Strength'])
mesh('Land', v, f, land, c.reshape(-1, 3), lava.reshape(-1))
h = lambda x, y: float(Z[min(M - 1, max(0, int((y + H / 2) / H * (M - 1)))), min(N - 1, max(0, int((x + W / 2) / W * (N - 1))))])
water = material('Water', (.02, .09, .11), rough=.12); s = 4; mesh('Sea', np.array([[-s, -s, -.045], [s, -s, -.045], [s, s, -.045], [-s, s, -.045]]), np.array([[0, 1, 2, 3]]), water)
# river surface
yy = np.linspace(.62, -1.05, 90); xx = 1.05 + .13 * np.sin(yy * 5.2) + .05 * np.sin(yy * 13); zz = np.array([h(x, y) for x, y in zip(xx, yy)]); zz = np.minimum.accumulate(zz) + .035; rv = np.stack([np.stack([xx - .075, yy, zz], 1), np.stack([xx + .075, yy, zz], 1)], 1).reshape(-1, 3); k = np.arange(89) * 2; mesh('River', rv, np.stack([k, k + 1, k + 3, k + 2], 1), water)
def box(x, y, z, a, b, t, mat, turn=0, roof=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z + t / 2), rotation=(0, 0, turn)); o = bpy.context.object; o.scale = (a, b, t); o.data.materials.append(mat)
    if roof: bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=max(a, b) * .82, depth=t * .8, location=(x, y, z + t * 1.4), rotation=(0, 0, turn + math.pi / 4)); bpy.context.object.data.materials.append(roof)
def tower(x, y, z, r, t, mat, roof): bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=r, depth=t, location=(x, y, z + t / 2)); bpy.context.object.data.materials.append(mat); bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=r * 1.3, depth=t * .45, location=(x, y, z + t * 1.22)); bpy.context.object.data.materials.append(roof)
stone, dark, roof, blue = material('Stone', (.42, .39, .36)), material('Dark', (.05, .035, .035)), material('Roof', (.3, .08, .05)), material('Blue', (.07, .11, .25)); warm = material('Warm', emit=(1, .5, .14), power=5); wax = material('Wax', (.9, .8, .62), (1, .7, .35), 1.2)
for j in range(17): t = j * 2.4; r = .05 + .058 * rng.random(); box(r * math.cos(t), -.05 + r * math.sin(t), .65, .021, .017, .02 + .008 * rng.random(), stone, t, roof)
for j in range(26): t = j * 1.7; r = .045 + .07 * rng.random(); bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=5, radius=.0034, location=(r * math.cos(t), -.05 + r * math.sin(t), .662)); bpy.context.object.data.materials.append(warm)
bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=.013, depth=.075, location=(0, -.05, .69)); bpy.context.object.data.materials.append(wax); bpy.ops.mesh.primitive_uv_sphere_add(radius=.012, location=(0, -.05, .742)); bpy.context.object.scale = (1, 1, 1.9); bpy.context.object.data.materials.append(material('Flame', emit=(1, .6, .2), power=60))
for dx, dy, t in ((-.05, -.15, .07), (.05, -.15, .07), (0, -.135, .1), (-.028, -.125, .085), (.028, -.125, .085)): tower(dx, dy, h(dx, dy) - .015, .012, t, stone, blue)
# the door of the drowned halls
g = -.50; bpy.ops.mesh.primitive_torus_add(major_radius=.062, minor_radius=.016, location=(0, g + .03, h(0, g) + .05), rotation=(math.pi / 2, 0, 0)); bpy.context.object.data.materials.append(stone); bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=.055, depth=.004, location=(0, g + .035, h(0, g) + .05), rotation=(math.pi / 2, 0, 0)); bpy.context.object.data.materials.append(material('Deep', (0, .02, .02), (.08, .7, .8), 3.2))
for q in (-1, 1): tower(q * .1, g + .02, h(q * .1, g) - .02, .016, .12, stone, dark)
# the fortress of the dragon
for dx, dy, t in ((0, .03, .24), (-.09, 0, .16), (.09, .01, .17), (-.05, -.07, .11), (.06, -.08, .12), (.15, -.04, .09), (-.15, -.03, .1)): tower(-1.05 + dx, .13 + dy, h(-1.05 + dx, .13 + dy) - .03, .024, t, dark, dark)
box(-1.05, .11, h(-1.05, .11) - .03, .24, .03, .09, dark); box(-1.05, .16, h(-1.05, .16) - .03, .12, .09, .13, dark)
for j in range(16): bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=5, radius=.006, location=(-1.05 + .3 * (rng.random() - .5), .09, h(-1.05, .09) + .02 + .09 * rng.random())); bpy.context.object.data.materials.append(warm)
# the jungle: thousands of crowns in one mesh, and a temple
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); o = bpy.context.object; bv = np.array([x.co for x in o.data.vertices]); bf = np.array([list(p.vertices) for p in o.data.polygons]); bpy.data.objects.remove(o); vs, fs, cs, nn = [], [], [], 0
while nn < 6500:
    x, y = 1.0 + 1.3 * (rng.random() - .5), -.18 + 1.6 * (rng.random() - .5); iy, ix = int((y + H / 2) / H * (M - 1)), int((x + W / 2) / W * (N - 1))
    if ix >= N or iy >= M or green[iy, ix] < rng.random() or bed[iy, ix] > .08 or coast[iy, ix] > .4 or math.hypot(x - .93, y - .12) < .075: nn += .2; continue
    r = .010 + .013 * rng.random() ** 2; vs.append(bv * [r, r, r * 1.15] * (1 + .25 * (rng.random((len(bv), 1)) - .5)) + [x, y, Z[iy, ix] + r * .9]); fs.append(bf + len(fs) * len(bv)); q = rng.random(); cs.append(np.tile(np.array([.012 + .035 * q, .05 + .055 * q, .018 + .02 * rng.random()]), (len(bv), 1)) * (.6 + .6 * (bv[:, 2:] * .5 + .5))); nn += 1
mesh('Crowns', np.concatenate(vs), np.concatenate(fs), land, np.concatenate(cs))
for q in range(4): box(.93, .12, h(.93, .12) + q * .022, .13 - q * .03, .13 - q * .03, .024, stone)
# the wreck in the river mouth
rust = material('Rust', (.2, .07, .03), rough=.7, metal=.3); bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(1.1, -.66, .015), rotation=(0, .1, .5)); bpy.context.object.scale = (.17, .034, .034); bpy.context.object.data.materials.append(rust); box(1.1, -.66, .03, .045, .02, .045, rust, .5); box(1.1, -.66, .07, .005, .005, .05, rust)
for ob in bpy.data.objects:
    if ob.type == 'MESH' and ob.name.startswith(('Sphere', 'Torus')): ob.data.polygons.foreach_set('use_smooth', np.ones(len(ob.data.polygons), dtype=bool))
# light: a cold evening from the left, and the glow of each place
def lamp(kind, loc, col, power, size=.1, rot=None): d = bpy.data.lights.new('L', kind); d.color = col; d.energy = power; o = bpy.data.objects.new('L', d); o.location = loc; sc.collection.objects.link(o); (setattr(d, 'angle', size) if kind == 'SUN' else setattr(d, 'shadow_soft_size', size)); o.rotation_euler = rot or (0, 0, 0)
lamp('SUN', (0, 0, 3), (1, .82, .62), 1.9, .06, (math.radians(52), math.radians(-28), math.radians(-30))); lamp('POINT', (0, -.05, .82), (1, .6, .25), 1.6); lamp('POINT', (-1.05, -.02, .3), (1, .25, .05), 1.3)
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.12, .17, .3, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
cam = bpy.data.cameras.new('C'); co = bpy.data.objects.new('C', cam); sc.collection.objects.link(co); sc.camera = co; cam.type = 'ORTHO'; cam.ortho_scale = 2.9; e = math.radians(50); co.location = (0, -4 * math.cos(e), 4 * math.sin(e)); co.rotation_euler = (math.pi / 2 - e, 0, 0)
sc.render.engine = 'CYCLES'; sc.cycles.samples = 72; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1696, 1168; sc.view_settings.view_transform = 'AgX'; sc.render.filepath = out
try:
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; sc.cycles.device = 'GPU'
except Exception as x: print('cpu', x)
bpy.ops.render.render(write_still=True); print('WORLD OK')
