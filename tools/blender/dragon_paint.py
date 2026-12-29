"""Paints the finished dragon in many colours without making him again: reads where every pixel of his skin lies on the body, and gives each zone its own hue.
The light and dark of the old picture stays (scales, cracks, dust), teeth, wax, tongue and gold stay as they were. The old picture is read from git, so it can run again and again.
  blender -b -P tools/blender/dragon_paint.py -- [head] [body]
Out: dragon_<part>_Color.png and dragon_<part>_Glow.png (light in the seams between the scales) in src/game/Assets/Game/Models/Dragon
Zones: back = night blue to teal with violet sheen | sides = emerald | belly and throat = crimson to gold | round the eyes = turquoise | wing skin = magenta to orange with a cyan edge | horns = bone to violet
"""
import bpy, sys, os, subprocess, tempfile, time
import numpy as np
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); REL = 'src/game/Assets/Game/Models/Dragon/'; DIR = os.path.join(ROOT, REL); OLD = '80b21bdc'; SIZE = 4096
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; T0 = time.time(); F = np.float32
def say(*a): print(f'PAINT {time.time() - T0:4.0f}s', *a, flush=True)
def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def bake(kind):
    m = bpy.data.materials.new(kind); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); g = n.nodes.new('ShaderNodeNewGeometry'); e = n.nodes.new('ShaderNodeEmission'); o = n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(g.outputs[kind], e.inputs[0]); n.links.new(e.outputs[0], o.inputs[0])
    im = bpy.data.images.new(kind, SIZE, SIZE, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; t = n.nodes.new('ShaderNodeTexImage'); t.image = im; n.nodes.active = t
    bpy.ops.object.select_all(action='DESELECT')
    for ob in bpy.data.objects:
        if ob.type == 'MESH': ob.select_set(True); bpy.context.view_layer.objects.active = ob; [s.__setattr__('material', m) for s in ob.material_slots]
    bpy.ops.object.bake(type='EMIT', margin=6); a = np.empty(SIZE * SIZE * 4, F); im.pixels.foreach_get(a); return a.reshape(-1, 4)[:, :3].copy()
_tab = np.random.default_rng(3).random(4096).astype(F) * 2 - 1
def noise(p, s, seed=0):
    p = p * s + 100 + seed * 7.3; i = np.floor(p).astype(np.int32); f = (p - i).astype(F); f = f * f * (3 - 2 * f); o = 0
    for k in range(8): b = [(k >> j) & 1 for j in range(3)]; h = _tab[((i[:, 0] + b[0]) * 1619 + (i[:, 1] + b[1]) * 31337 + (i[:, 2] + b[2]) * 6971) & 4095]; o = o + h * np.prod([f[:, j] if b[j] else 1 - f[:, j] for j in range(3)], axis=0)
    return o
def paint(part):
    for d in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.images): [d.remove(x) for x in list(d)]
    bpy.ops.import_scene.fbx(filepath=DIR + f'dragon_{part}.fbx', use_anim=False); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.device = 'CPU'
    for ob in list(bpy.data.objects):                     # eyes have their own picture
        if ob.type == 'MESH' and all('eye' in (s.material.name.lower() if s.material else '') or 'glow' in (s.material.name.lower() if s.material else '') for s in ob.material_slots): bpy.data.objects.remove(ob)
    P = bake('Position'); N = bake('Normal'); say(part, 'where', P.min(0).round(1), P.max(0).round(1))
    f = os.path.join(tempfile.mkdtemp(), 'old.png'); open(f, 'wb').write(subprocess.run(['git', '-C', ROOT, 'show', f'{OLD}:{REL}dragon_{part}_Color.png'], capture_output=True, check=True).stdout)
    im = bpy.data.images.load(f); c = np.empty(SIZE * SIZE * 4, F); im.pixels.foreach_get(c); c = c.reshape(-1, 4)[:, :3]           # sRGB 0..1
    hit = np.abs(P).sum(1) > 1e-6
    # the big shape under the scales: mean normal of every half metre
    q = np.floor(P / .55).astype(np.int64) + 512; key = q[:, 0] << 20 | q[:, 1] << 10 | q[:, 2]; u, inv = np.unique(key, return_inverse=True); w = hit.astype(F); up = np.bincount(inv, N[:, 2] * w) / np.maximum(1, np.bincount(inv, w)); up = np.clip(up[inv].astype(F) * 1.5, -1, 1); del q, key, inv
    v = c.max(1); lo = c.min(1); s = (v - lo) / np.maximum(v, 1e-4); lum = c @ np.array([.3, .55, .15], F); r, g, b = c.T
    hue = np.where(v == r, ((g - b) / np.maximum(v - lo, 1e-4)) % 6, np.where(v == g, (b - r) / np.maximum(v - lo, 1e-4) + 2, (r - g) / np.maximum(v - lo, 1e-4) + 4)) * 60
    gold = sm(34, 40, hue) * sm(66, 58, hue) * sm(.42, .55, s) * sm(.42, .55, v); flesh = np.maximum(sm(334, 340, hue), sm(7, 4, hue)) * sm(.24, .34, s) * (part == 'head'); bone = sm(.36, .22, s) * sm(.30, .42, v)
    wing = sm(22, 14, hue) * sm(.45, .6, s) * sm(.12, .2, v) * (part == 'body')
    n1, n2, n3 = noise(P, .38, 1), noise(P, .9, 2), noise(P, 4.5, 3)
    C = lambda *a: np.array(a, F)
    def mix(a, b, t): return a + (b - a) * np.clip(t, 0, 1)[:, None]
    back = mix(np.broadcast_to(C(.10, .17, .34), c.shape), C(.04, .55, .62), .5 + .9 * n1 + .2 * n3); back = mix(back, C(.36, .14, .46), sm(.12, .5, n2 + .25 * n3))           # night blue, teal, violet
    side = mix(np.broadcast_to(C(.10, .42, .34), c.shape), C(.02, .52, .66), .5 + n2); belly = mix(np.broadcast_to(C(.86, .16, .16), c.shape), C(1., .62, .16), .45 + .9 * n2 + .3 * n3)
    t = up + .28 * n1 + .12 * n3; col = mix(belly, side, sm(-.35, .05, t)); col = mix(col, back, sm(.1, .55, t))
    if part == 'head':
        y, z, x = P[:, 1], P[:, 2], np.abs(P[:, 0]); # the snout glows red into the teal, the brows and eye rings are turquoise, the jaw is gold
        snout = sm(3.4, .4, y + 1.1 * n1); col = mix(col, mix(np.broadcast_to(C(.80, .10, .30), c.shape), C(.95, .38, .16), .5 + n2), .85 * snout); eye = np.exp(-(((y - 6.6) / 1.5) ** 2 + ((z - 4.3) / 1.0) ** 2)) * sm(1.0, 1.9, x); col = mix(col, C(.06, .85, .86), 1.1 * eye); jaw = sm(2.3, 1.1, z + .5 * n1); col = mix(col, mix(np.broadcast_to(C(.92, .42, .12), c.shape), C(.80, .12, .28), .5 + n1), .85 * jaw)
    # skin of the wings: from magenta at the bones to orange, cyan in the thin places
    ws = mix(np.broadcast_to(C(.80, .10, .46), c.shape), C(1., .42, .12), .5 + 1.1 * n1); ws = mix(ws, C(.10, .62, .86), sm(.2, .55, n2)); col = mix(col, ws, wing)
    col = mix(col, np.broadcast_to((col @ C(.3, .55, .15))[:, None], col.shape), np.full(len(col), .34, F))   # a little softer for the eye
    # new colour with the old light: same lum, lifted a little, washed-out rims keep their dust
    L = col @ C(.3, .55, .15); nl = np.clip(lum * .95 + .008, 0, 1); new = col * (nl / np.maximum(L, .05))[:, None]; new = np.where(new > 1, 1, new); dust = sm(.42, .75, v) * .45; new = mix(new, c, dust)
    hb = mix(c, c * C(.86, .78, 1.12), sm(.1, .6, n1 + .4)); new = mix(new, np.clip(hb, 0, 1), bone); new = mix(new, c, np.maximum(gold, flesh)); new = np.clip(new, 0, 1)
    def save(name, a):
        o = bpy.data.images.new(name, SIZE, SIZE, alpha=False); o.pixels.foreach_set(np.concatenate([a, np.ones((len(a), 1), F)], 1).ravel().astype(F)); o.filepath_raw = DIR + f'dragon_{part}_{name}.png'; o.file_format = 'PNG'; o.save()
    save('Color', new)
    # light in the seams: only the dark cracks between scales, in drifting veins; fire in the throat and belly, cyan and violet on the back
    seam = sm(.17, .06, v) * hit * (1 - bone) * (1 - gold) * (1 - flesh) * (1 - wing); vein = sm(.16, .5, 1 - 2.6 * np.abs(noise(P, .55, 7)) - .35 + .3 * n3); gl = mix(np.broadcast_to(C(1., .22, .05), c.shape), C(.04, .75, 1.), sm(-.2, .25, t)); gl = mix(gl, C(.75, .12, 1.), sm(.1, .4, n1) * sm(.0, .4, t)); save('Glow', gl * (seam * vein)[:, None])
    say(part, 'saved; glow covers', round(float((seam * vein).mean()) * 100, 1), '%')
for p in [a for a in ARGS if a in ('head', 'body')] or ['head', 'body']: paint(p)
