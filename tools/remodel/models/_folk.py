"""Villagers, man and woman: the same body, skeleton and dyeable cloth, in real linen, wool and leather, with better skin.
Meshes: 'Dye ...' takes the cloth colour of the person, 'Wool ...' a quiet second colour, 'Folk ...' keeps its own colours, 'Folk Extra ...' is worn by some (Runtime/Folk.cs picks)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from remodel import *
from bpy_extras.mesh_utils import mesh_linked_uv_islands
import warden as W
OUT = 'quaternius-outfits-fantasy/'; BODY = 'quaternius-universal-base-characters/'
SHOTS = [('front', 18, .95, 5.6, .25), ('side', -62, .95, 5.6, .25), ('back', 200, .95, 5.6, .25), ('close', 16, 1.42, 2.5, .10)]
HAND = ('hand_', 'thumb', 'index', 'middle', 'ring', 'pinky')
ring = lambda a: V((sin(rad(a)), cos(rad(a)), 0))

def kinds(img):
    """0 pale cloth (dyed), 1 dark cloth (trousers), 2 leather"""
    hi, lo = img.max(2), img.min(2); sat = (hi - lo) / np.maximum(hi, 1e-4); pale = (hi > .45) & (sat < .45); dark = (img[..., 1] > img[..., 0] * .80) | (img[..., 2] > img[..., 1]); return np.where(pale, 0, np.where(dark, 1, 2))
def materials(woman):
    old = os.path.join(PACK, OUT); img = pixels(old + 'T_Peasant_BaseColor.png')[..., :3]; k = kinds(img); lum = picture('lum', np.repeat((linear(img) @ np.array([.2126, .7152, .0722], np.float32))[..., None], 3, 2))
    def paint(a, b, lo, hi, n=1.0):
        def f(s): t = s.map(s.image(lum), lo, hi); s.color = s.mix(s.mix(b, a, t), s.color, .35); s.tangent(old + 'T_Peasant_Normal.png', n)
        return f
    M = dict(Dye=Mat('Dye', (.62, .59, .53), (.38, .35, .30), rough=.88, worn=(.80, .77, .70), wear=.35, edge=(.54, .70), grain='cloth', threads=520, bump=.9, mud=.45, setup=paint((.72, .69, .62), (.34, .31, .26), .10, .55)),
        Wool=Mat('Wool', (.50, .47, .42), (.27, .25, .22), rough=.93, worn=(.66, .62, .55), wear=.35, edge=(.54, .70), grain='cloth', threads=400, bump=1.0, mud=.9, setup=paint((.58, .55, .49), (.24, .22, .19), .004, .05)),
        Leather=Mat('Leather', (.130, .070, .036), (.052, .028, .016), rough=.60, worn=(.24, .145, .085), wear=.7, edge=(.54, .70), grain='leather', bump=.8, mud=.7, setup=paint((.215, .118, .060), (.056, .030, .017), .01, .14)),
        Hide=Mat('Hide', (.160, .084, .043), (.066, .035, .020), 0, .58, (.24, .145, .08), wear=.7, edge=(.53, .66), grain='leather', bump=.7, mud=.5), DarkHide=Mat('DarkHide', (.062, .036, .024), (.025, .015, .011), 0, .58, (.15, .095, .06), wear=.7, edge=(.53, .66), grain='leather', bump=.7, mud=.4),
        Linen=Mat('Linen', (.66, .60, .49), (.42, .37, .28), 0, .90, (.80, .75, .64), wear=.3, edge=(.55, .72), grain='cloth', threads=300, bump=.9, scale=8, mud=.7), Red=Mat('Red', (.30, .050, .036), (.13, .020, .016), 0, .92, (.42, .12, .08), wear=.3, edge=(.55, .72), grain='cloth', threads=260, bump=.9, scale=8), Blue=Mat('Blue', (.075, .125, .20), (.030, .052, .09), 0, .92, (.16, .22, .30), wear=.3, edge=(.55, .72), grain='cloth', threads=260, bump=.9, scale=8),
        Felt=Mat('Felt', (.66, .64, .60), (.40, .38, .34), 0, .95, (.82, .80, .74), wear=.4, edge=(.54, .72), grain='cloth', threads=240, bump=1.0, scale=9, mud=.8), Fur=Mat('Fur', (.34, .24, .16), (.12, .08, .05), 0, .97, (.62, .50, .36), wear=.6, edge=(.52, .66), grain='cloth', threads=70, bump=1.2, scale=26), Knit=Mat('Knit', (.17, .17, .20), (.07, .07, .085), 0, .95, (.34, .33, .36), wear=.3, edge=(.55, .72), grain='cloth', threads=150, bump=1.2, scale=9), Straw=Mat('Straw', (.58, .42, .17), (.30, .19, .07), 0, .8, (.75, .60, .30), wear=.5, grain='cloth', threads=90, bump=1.0, scale=20), Brass=Mat('Brass', (.50, .33, .13), (.25, .155, .055), 1.0, .42, (.82, .62, .31), grain='metal', scratch=(.8, .62, .34), bump=.35, scale=22), Thread=Mat('Thread', (.30, .22, .13), (.16, .11, .06), 0, .8, bump=.3, scale=60), Rope=Mat('Rope', (.26, .19, .11), (.13, .09, .05), 0, .85, (.42, .33, .20), bump=.6, scale=50), Horn=Mat('Horn', (.42, .33, .22), (.20, .14, .08), 0, .4, (.62, .52, .38), bump=.3, scale=40))
    sup = os.path.join(PACK, BODY); g = 'Female' if woman else 'Male'; light = linear(pixels(sup + ('T_Superhero_Female_Light_BaseColor.png' if woman else 'T_Superhero_Male_Ligh.png'))[..., :3]); dark = linear(pixels(old + f'T_Regular_{g}_Dark_BaseColor.png')[..., :3]); ims = dict(light=picture('light', light), dark=picture('dark', dark))
    def skin(im, normal):
        def f(s):
            s.color = s.image(im); s.h = s.math('ADD', s.math('MULTIPLY', s.map(s.cells(760, 'F1'), .0, .55), .5), s.math('MULTIPLY', s.map(s.cells(210), 0, .12), .35)); s.color = s.mix(s.color, (.62, .32, .25), s.math('MULTIPLY', s.map(s.noise(26, 4), .45, .7), .20), 'MULTIPLY'); s.color = s.mix(s.color, (.55, .36, .27), s.math('MULTIPLY', s.map(s.noise(260, 2), .60, .70), .16), 'MULTIPLY'); s.tangent(normal, 1.0)      # warm and cool places, freckles, pores
        return f
    M['Face'] = Mat('Face', rough=.50, bump=.35, dirt=(.10, .05, .035), setup=skin(ims['light'], sup + f'T_Superhero_{g}_Normal.png')); M['Hands'] = Mat('Hands', rough=.52, bump=.4, dirt=(.08, .042, .028), setup=skin(ims['dark'], old + f'T_Regular_{g}_Normal.png')); return M, k, (ims['dark'], light, dark)

def sort_faces(o, k, mats):
    n = k.shape[0]; uv = o.data.uv_layers['UVMap'].data; hands = {i for i, m in enumerate(o.data.materials) if 'Regular' in m.name}; pick = {}
    for isl in mesh_linked_uv_islands(o.data):
        c = np.zeros(3)
        for f in isl: p = o.data.polygons[f]; q = np.mean([uv[i].uv[:] for i in p.loop_indices], 0) % 1; c[k[int(q[1] * (n - 1)), int(q[0] * (n - 1))]] += p.area
        for f in isl: pick[f] = 3 if o.data.polygons[f].material_index in hands else int(c.argmax())
    if 'Feet' in o.name: pick = {f: 2 if x == 0 or x == 1 else x for f, x in pick.items()}
    if 'Legs' in o.name: pick = {f: 1 for f, x in pick.items()}
    o.data.materials.clear(); [o.data.materials.append(mats[x]) for x in ('Dye', 'Wool', 'Leather', 'Hands')]
    for f, x in pick.items(): o.data.polygons[f].material_index = x
def take(objs, i, name):
    """the faces of one stuff as their own mesh"""
    out = []
    for o in objs:
        if not any(p.material_index == i for p in o.data.polygons): continue
        q = o.copy(); q.data = o.data.copy(); C.collection.objects.link(q); cut(q, lambda f, d: f.material_index == i); out.append(q)
    if not out: return None
    r = join(out, name); only(r); bpy.ops.object.material_slot_remove_unused(); return r

# ------------------------------------------------------------------ things to wear
def skirt_w(z0, z1, k=.8):
    def w(p): t = sm(z0, z1, p.z) * k; s = sm(-.07, .07, p.x); return {'pelvis': 1 - t + 1e-4, 'thigh_r': t * s, 'thigh_l': t * (1 - s)}
    return w
def cord(K, S, z, m, lift=.004, r=.008, w='pelvis', y=-.03, flat=.5):
    pts = []
    for i in range(48): d = ring(i * 7.5); c = V((0, y, z)); x = S.reach(c, d, .5) or .15; pts.append(c + d * (x + lift + r * .4))
    for _ in range(3): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % 48]) / 4 for i in range(48)]
    K.tube(pts, r, m, w, 8, flat, close=True, up=lambda p: V((p.x, p.y - y, 0)))
def apron(K, S, m, trim, z0, z1, wide, bib):
    fold = lambda u, v: (.010 * sin(u * 31 + 1.3 * sin(v * 3)) + .006 * sin(u * 53)) * sm(.06, .7, v) * (.35 if bib else 1); f = S.wrap(lambda u, v: (V((0, -.035, lerp(z0, z1, v))), ring(lerp(-wide, wide, u))), lambda u, v: .012 + .034 * v, 44, 28, 9, .5); w = skirt_w(z0, z1 + .12)
    p = Plate(K, f, 54, 30, w, m, 'uUV', trim, .0030, fold, .004); [p.stitches([(.03 if s else .97, .04 + .92 * t / 26) for t in range(27)], 'Thread', .0010, .010) for s in (0, 1)]; p.stitches([(.04 + .92 * t / 40, .955) for t in range(41)], 'Thread', .0010, .010)
    for s in ((.26, .74) if bib else (.70,)):      # pockets
        q = Plate(K, lambda u, v, s=s: (lambda a, b: (p.at(a, b, .006 + .006 * sin(pi * u) * (1 - v)), f(a, b)[1]))(s + (u - .5) * .24, .24 + .26 * v), 14, 10, w, m, 'uUvV', trim, .0022, lip=.003); q.stitches([(.08 + .84 * t / 10, .10) for t in range(11)], 'Thread', .0010, .009)
    cord(K, S, z0 + .004, trim, .010, .010)
    if bib:
        b = S.wrap(lambda u, v: (V((0, -.035, lerp(z0 + .01, 1.375, v))), ring(lerp(-1, 1, u) * lerp(48, 27, v))), .012, 26, 20, 6, .5); q = Plate(K, b, 28, 18, lambda c: S.weights(c), m, 'uUV', trim, .0030, lip=.004); [q.stitches([(e, .05 + .9 * t / 16) for t in range(17)], 'Thread', .0010, .010) for e in (.05, .95)]
        for s in (-1, 1): a = q.at(.5 + s * .42, .96); K.ball(a, (.008, .008, .006), 'Brass', lambda c: S.weights(c), 10, 6); pts = [a] + [V((s * lerp(abs(a.x), .070, t), 0, 0)) + V((0, 0, 0)) for t in ()]; way = [(a.x, 1.375), (s * .085, 1.43), (s * .080, 1.475)]; pts = [a] + [(lambda x, z: V((x, -.035 + (S.reach(V((x, -.035, z)), V((0, 1, 0)), .4) or .08) + .008, z)))(x, z) for x, z in way[1:]]; K.tube(pts, .011, trim, lambda c: S.weights(c), 6, .25, up=V((0, 1, 0)))
def scarf(K, S, m, zn):
    w = {'neck_01': .55, 'spine_03': .45}
    for z, r, l in ((zn, .021, .010), (zn + .024, .018, .004), (zn - .016, .016, .018)):
        pts = []
        for i in range(40): d = ring(i * 9); c = V((0, -.03, z + .012 * cos(rad(i * 9 + 180)))); x = min(S.reach(c, d, .3) or .07, .105); pts.append(c + d * (x + l) + V((0, 0, .004 * sin(i * 1.9))))
        for _ in range(3): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % 40]) / 4 for i in range(40)]
        K.tube(pts, [r * (1 + .10 * sin(i * 2.3)) for i in range(40)], m, w, 10, .72, close=True, up=lambda p: V((p.x, p.y + .03, 0)))
    for s, L in ((.022, .19), (-.012, .13)):
        f = lambda u, v, s=s, L=L: (lambda x, z: (V((x, -.03 + (S.reach(V((clamp(x, -.1, .1), -.03, z)), V((0, 1, 0)), .4) or .1) + .012 + .004 * sin(u * 9 + v * 4), z)), V((x, -.1, z))))(s + (u - .5) * .062 * (1 + .25 * v) + .02 * v, zn - .012 - L * v); p = Plate(K, f, 10, 16, {'spine_03': 1.0}, m, 'uU', m, .0022, lip=.003)
        for i in range(7): a = p.at((i + .5) / 7, 1); K.tube([a, a + V((.001, .001, -.018))], [.0028, .0012], m, {'spine_03': 1.0}, 5)
def shawl(K, S, m, zn):
    ends = lambda a: .16 + .11 * abs(cos(rad(a))) ** 2; ray = lambda u, v: (V((0, -.035, zn + .012 - ends(360 * u) * v)), ring(360 * u)); f0 = S.wrap(ray, lambda u, v: .010 + .012 * v, 64, 14, 6, .26); f = lambda u, v: f0(u % 1 if u < 1 else .99999, v); w = lambda p: S.weights(p)
    p = Plate(K, f, 72, 16, w, m, 'vV', m, .0045, lambda u, v: .005 * sin(u * 60 + 2 * v) * v, .003); p.line([(i / 150, .84) for i in range(151)], .0024, 'Linen', .001, False); p.line([(i / 150, .74) for i in range(151)], .0016, 'Linen', .001, False)
    for i in range(72): a = p.at((i + .5) / 72, 1); K.tube([a, a + V((a.x * .02, .002, -.024))], [.0030, .0011], m, w, 5)
    a = p.at(0, .30); K.ball(a + V((0, .010, 0)), (.017, .017, .008), 'Brass', w, 16, 7, Matrix.Rotation(rad(-90), 3, 'X'))
def head_of(face): P = [v.co for v in face.data.vertices]; top = max(p.z for p in P); Q = [p for p in P if p.z > top - .09]; return V((0, (max(p.y for p in Q) + min(p.y for p in Q)) / 2, top))
def hat(K, face):
    c = head_of(face) + V((0, -.004, -.064)); n = 40; prof = [(.050, .085), (.012, .108), (-.002, .125), (-.004, .175), (.004, .218), (.012, .222), (.010, .176), (.012, .128), (.030, .112), (.070, .104), (.094, .090), (.104, .052), (.100, .0)]; G = [[c + V((sin(j * T / n) * r * .93, cos(j * T / n) * r * 1.08, h + (.014 * cos(2 * j * T / n) + .006 * sin(3 * j * T / n)) * sm(.12, .22, r))) for j in range(n)] for h, r in prof]
    K.grid(G, 'Straw', 'Head', .15, False, True, c + V((0, 0, .02))); K.tube([c + V((sin(j * T / 40) * .1135 * .93, cos(j * T / 40) * .1135 * 1.08, .030)) for j in range(40)], .013, 'Red', 'Head', 8, .3, close=True, up=lambda p: p - c)
def headscarf(K, face, m):
    top = head_of(face); c = top + V((0, 0, -.105)); S = Skin([face]); low = lambda a: lerp(118, 58, sm(105, 40, abs(a))); ray = lambda u, v: (lambda a, t: (c, V((sin(rad(a)) * sin(t), cos(rad(a)) * sin(t), cos(t)))))(360 * u - 180, rad(low(360 * u - 180)) * max(v, .001)); f0 = S.wrap(ray, lambda u, v: .016 + .004 * sin(u * 70) * v, 60, 26, 8, .3); f = lambda u, v: f0(min(u, .99999), v)
    p = Plate(K, f, 66, 26, 'Head', m, 'V', m, .0045, lambda u, v: .0018 * sin(v * 40 + 3 * cos(u * T)), .004); a = p.at(0, .97) + V((0, -.010, 0)); K.ball(a, (.020, .014, .016), m, 'Head', 12, 8)
    for s in (-1, 1): Plate(K, lambda u, v, s=s: (a + V((s * (.010 + .034 * v) + (u - .5) * .040 * (1 + .4 * v), -.012 - .010 * sin(v * 3), -.085 * v)), a + V((0, .05, -.04))), 8, 10, 'Head', m, 'uUV', m, .0020, lip=.003)
def satchel(K, S):
    A = V((-.30, 0, .40)).normalized(); U = A.cross(V((0, 1, 0))).normalized(); c0 = V((.030, -.035, 1.290)); f = S.wrap(lambda u, v: (c0 + U * (v - .5) * .034, A * cos(u * T) + V((0, 1, 0)) * sin(u * T)), .010, 90, 4, 8, .5); w = lambda p: S.weights(p); p = Plate(K, lambda u, v: f(u * .9999, v), 90, 3, w, 'DarkHide', 'vV', 'Hide', .0020, lip=0); [p.stitches([(t / 60, e) for t in range(3, 58)]) for e in (.16, .84)]; W.pouch(K, S, 98, 1.01, .072, .030, .064, 'Hide')
# ------------------------------------------------------------------ for the cold and the rain (Runtime/Folk.cs: which period of the year wears what)
def shell(objs, i, lift, mat, name, arms=False):
    """a second, thicker layer over the faces of one stuff: coat sleeves, mittens"""
    if i is None:      # by bone: every face that hangs on the hand
        out = []
        for x in objs:
            g = {v.index for v in x.vertex_groups if any(k in v.name for k in HAND)}; q = x.copy(); q.data = x.data.copy(); C.collection.objects.link(q); cut(q, lambda f, d: all(sum(w for k, w in v[d].items() if k in g) > .45 for v in f.verts)); out.append(q) if len(q.data.polygons) else bpy.data.objects.remove(q)
        o = join(out, name)
    else: o = take(objs, i, name)
    if arms: g = {v.index for v in o.vertex_groups if any(k in v.name for k in HAND)}; cut(o, lambda f, d: all(sum(w for k, w in v[d].items() if k in g) < .5 for v in f.verts))
    for v, n in [(v, v.normal.copy()) for v in o.data.vertices]: v.co += n * lift
    o.data.materials.clear(); o.data.materials.append(mat); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); return o
def coat_skirt(K, S, z0, z1):
    fold = lambda u, v: (.012 * sin(u * 41 + 1.1 * sin(v * 3)) + .005 * sin(u * 83)) * sm(.05, .8, v); f = S.wrap(lambda u, v: (V((0, -.035, lerp(z0, z1, v))), ring(lerp(9, 351, u))), lambda u, v: .020 + .040 * v, 72, 20, 9, .5); w = skirt_w(z0, z1 + .10); p = Plate(K, f, 96, 22, w, 'Felt', 'uUV', 'Fur', .0050, fold, .006)
    for e in (.02, .98): p.stitches([(e, .05 + .9 * t / 20) for t in range(21)], 'Thread', .0011, .010)
    cord(K, S, z0 + .004, 'DarkHide', .022, .013); d = ring(0); c = V((0, -.03, z0 + .004)); K.box(c + d * ((S.reach(c, d, .5) or .15) + .034), (.040, .010, .034), 'Brass', 'pelvis')
def skirt(K, S, z0, z1):
    fold = lambda u, v: (.013 * sin(u * T * 13 + sin(v * 3)) + .005 * sin(u * T * 23)) * sm(.05, .8, v); f0 = S.wrap(lambda u, v: (V((0, -.035, lerp(z0, z1, v))), ring(180 + 360 * u)), lambda u, v: .012 + .050 * v, 72, 24, 9, .5); f = lambda u, v: f0(min(u, .99999), v); p = Plate(K, f, 100, 26, skirt_w(z0, z1 + .12), 'Felt', 'uV', 'Felt', .0040, fold, .004)
    for e in (.93, .90): p.line([(i / 140, e) for i in range(141)], .0020, 'Linen', .001, False)
def cloak(K, S, zn):
    fold = lambda u, v: (.016 * sin(u * 27) + .007 * sin(u * 51 + 2 * v)) * sm(.10, .9, v); f = S.wrap(lambda u, v: (V((0, -.035, lerp(zn - .030, .47, v))), ring(180 + (u - .5) * lerp(96, 152, sm(0, .22, v)))), lambda u, v: .018 + .014 * sm(0, .2, v) + .058 * v, 40, 34, 12, .5); g = skirt_w(.90, .45, .55)
    def w(p):
        t = sm(1.18, .98, p.z); a = {'spine_03': 1 - t}; b = g(p)
        for k in b: a[k] = a.get(k, 0) + b[k] * t
        return a
    p = Plate(K, f, 60, 40, w, 'Felt', 'uUvV', 'Felt', .0050, fold, .005); p.line([(i / 80, .955) for i in range(81)], .0024, 'Linen', .001, False)
    for s in (0, 1): a = p.at(.03 + .94 * s, .02); K.ball(a, (.016, .016, .010), 'Brass', 'spine_03', 14, 7); q = V((0, -.035 + (S.reach(V((0, -.035, zn - .055)), V((0, 1, 0)), .4) or .1) + .030, zn - .055)); m = V((a.x * .95, (a.y + q.y) / 2 + .035, zn - .030)); K.tube([a, m, q], .0065, 'DarkHide', 'spine_03', 6, .5)
def hood(K, face, S, zn):
    top = head_of(face); c = top + V((0, -.006, -.105)); H = Skin([face]); low = lambda a: lerp(140, 44, sm(112, 26, abs(a))); ray = lambda u, v: (lambda a, t: (c, V((sin(rad(a)) * sin(t), cos(rad(a)) * sin(t), cos(t)))))(360 * u - 180, rad(low(360 * u - 180)) * max(v, .001))
    f0 = H.wrap(ray, lambda u, v: .024 + .006 * sin(u * 40) * v + .020 * sm(.25, 0, abs(u - .5) * 0 + min(u, 1 - u)) * sm(.15, .6, v), 60, 26, 10, .3); f = lambda u, v: f0(min(u, .99999), v)
    p = Plate(K, f, 66, 26, 'Head', 'Felt', 'V', 'Felt', .0070, lambda u, v: .0022 * sin(v * 30 + 3 * cos(u * T)), .006); w = {'neck_01': .4, 'spine_03': .6}
    for z, r, l in ((zn + .006, .030, .012), (zn - .024, .034, .020)):
        pts = []
        for i in range(48): d = ring(i * 7.5); k = V((0, -.03, z + .014 * cos(rad(i * 7.5 + 180)))); x = min(S.reach(k, d, .3) or .07, .115); pts.append(k + d * (x + l) + V((0, 0, .005 * sin(i * 1.7))))
        for _ in range(3): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % 48]) / 4 for i in range(48)]
        K.tube(pts, [r * (1 + .08 * sin(i * 2.1)) for i in range(48)], 'Felt', w, 10, .75, close=True, up=lambda p: V((p.x, p.y + .03, 0)))
def fur_collar(K, S, zn):
    pts = []
    for i in range(48): d = ring(i * 7.5); k = V((0, -.03, zn - .030 + .016 * cos(rad(i * 7.5 + 180)))); x = min(S.reach(k, d, .3) or .08, .135); pts.append(k + d * (x + .020))
    for _ in range(4): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % 48]) / 4 for i in range(48)]
    w = {'spine_03': .85, 'neck_01': .15}; K.tube(pts, [.036 * (1 + .10 * sin(i * 2.7)) for i in range(48)], 'Fur', w, 10, .8, close=True, up=lambda p: V((p.x, p.y + .03, 0)))
    for i in range(150):
        a = pts[i % 48].lerp(pts[(i + 1) % 48], (i * .37) % 1); o = V((a.x, a.y + .03, 0)).normalized(); e = rad(-60 + (i * 47) % 150); n = o * cos(e) + V((0, 0, 1)) * sin(e); s = a + n * .028; K.tube([s, s + n * .014 + V((0, 0, -.006)), s + n * .022 + V((0, 0, -.018))], [.0075, .0050, .0010], 'Fur', w, 5)
def patch(K, S, c, d, s, m, turn_=0.2):
    d = V(d).normalized(); x = d.orthogonal().normalized() if abs(d.z) > .9 else d.cross(V((0, 0, 1))).normalized(); y = x.cross(d); x, y = x * cos(turn_) + y * sin(turn_), y * cos(turn_) - x * sin(turn_); f = S.wrap(lambda u, v: (V(c) + x * (u - .5) * s + y * (v - .5) * s, d), .0025, 10, 10, 3, .2); p = Plate(K, f, 10, 10, lambda q: S.weights(q), m, 'uUvV', m, .0016, lip=.002); L = [i / 9 for i in range(10)]
    [p.stitches([(t, e) if h else (e, t) for t in L], 'Thread', .0012, .011) for h in (0, 1) for e in (.08, .92)]

# ------------------------------------------------------------------ put it together
def build_folk(draft, woman):
    g = 'Female' if woman else 'Male'; name = 'villager_f' if woman else 'villager_m'; M, k, tones = materials(woman); mats = {n: m.m for n, m in M.items()}; got = bring(OUT + f'{g}_Peasant.fbx'); rig = next(o for o in got if o.type == 'ARMATURE'); P = [o for o in got if o.type == 'MESH']; names = [o.name for o in P]
    for o in P: free(o); sort_faces(o, k, mats); finer(o, 1 if len(o.data.polygons) < 900 else 0)
    face = None; extra = []
    for o in [x for x in bring(BODY + f'Superhero_{g}_FullBody.fbx') if x.type == 'MESH']:
        free(o); low = o.name.lower()
        if 'brow' in low or 'eye' in low: extra.append(o); continue
        q = {v.name: v.index for v in o.vertex_groups}; keep = [q['Head'], q['neck_01']]; cut(o, lambda f, d: all(sum(v[d].get(i, 0) for i in keep) > .45 for v in f.verts)); o.data.materials.clear(); o.data.materials.append(mats['Face']); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); finer(o, 0); face = o
    S = Skin(P, lambda p: abs(p.x) < .235, lambda o, q: q.material_index != 3); full = Skin(P, None, lambda o, q: q.material_index != 3); neck = Skin([*P, face], lambda p: abs(p.x) < .2); used = sorted(face.data.vertices[i].co.z for q in face.data.polygons for i in q.vertices); zn = 1.500 if used[len(used) // 50] < 1.3 else max(1.47, used[len(used) // 50]) + (.020 if woman else .030); zw = 1.035
    kit = Kit(); W.pouch(kit, S, 62, zw + .02, .030, .019, .036); W.pouch(kit, S, -50, zw + .02, .025, .017, .032, 'DarkHide'); patch(kit, full, (.10, -.04, .56), (.1, 1, 0), .085, 'Hide'); patch(kit, full, (-.10, -.04, .74), (-.2, 1, 0), .070, 'Blue', -.3); patch(kit, full, (-.43, -.07, 1.455), (0, -1, .2), .075, 'Hide', .1)
    if not woman: W.rope(kit, S)
    light_ = lambda o, k_: (o.modifiers.new('d', 'DECIMATE').__setattr__('ratio', k_), only(o), bpy.ops.object.modifier_apply(modifier='d'), o)[-1]; base = light_(kit.build('Folk Kit', mats), .5); X = []
    def wear(n, f): q = Kit(); f(q); X.append(light_(q.build('Folk Extra ' + n, mats), 1 if n in ('Hat', 'Scarf') else .5))
    if woman: wear('Apron', lambda q: apron(q, S, 'Linen', 'Linen', 1.045, .50, 58, False)); wear('Shawl', lambda q: shawl(q, S, 'Red', zn)); wear('Headscarf', lambda q: headscarf(q, face, 'Blue'))
    else: wear('Apron', lambda q: apron(q, S, 'Hide', 'DarkHide', 1.045, .56, 56, True)); wear('Scarf', lambda q: scarf(q, neck, 'Red', zn)); wear('Hat', lambda q: hat(q, face))
    if woman: wear2 = [('Hat', lambda q: hat(q, face))]
    else: wear2 = []
    cold = []
    def warm(n, f, more=None, k_=.6):
        q = Kit(); f(q) if f else None; o = q.build('Folk Extra ' + n, mats) if f else None; o = join([x for x in (o, more) if x], 'Folk Extra ' + n); cold.append(light_(o, k_))
    if woman: warm('Skirt', lambda q: skirt(q, S, zw + .012, .40), None, .6)
    for n, f in wear2: warm(n, f, None, .8)
    warm('Coat', lambda q: coat_skirt(q, S, zw + .010, .60), join([x for x in (shell(P, 0, .0105, mats['Felt'], 'Coat body'), None if woman else shell(P, 3, .0070, mats['Felt'], 'Coat sleeves', True)) if x], 'Coat body'), .7); warm('Cloak', lambda q: cloak(q, S, zn), None, .6); warm('Hood', lambda q: hood(q, face, neck, zn), None, .6); warm('Fur', lambda q: fur_collar(q, neck, zn), None, .8); warm('Mittens', None, shell(P, None, .0050, mats['Knit'], 'Mittens body'), .5)
    wear('Satchel', lambda q: satchel(q, S)); im, light, dark = tones; hands = take(P, 3, 'Hands'); repaint(im, np.clip(dark / median_at(dark, hands) * median_at(light, face), 0, 1)) if hands else None; skin = join([face] + ([hands] if hands else []), 'Folk Skin'); dye = take(P, 0, 'Dye Cloth'); wool = take(P, 1, 'Wool Cloth'); lea = take(P, 2, 'Folk Leather'); [bpy.data.objects.remove(o) for o in P]
    for o in [q for q in (skin, dye, wool, lea) if q]: l = o.data.uv_layers.new(name='Bake'); o.data.uv_layers.active = l; pack_uv(o, .003, o is skin)
    allw = [q for q in (lea, base, *X) if q]
    for o in (base, *X): o.data.uv_layers.new(name='Bake')      # one picture for everything that keeps its own colour
    for o in allw: o.data.uv_layers.active = o.data.uv_layers['Bake']
    pack_uv(allw, .0010)
    if woman: e = V((-.43, -.07, 1.455)); cut(base, lambda f, d: (f.calc_center_median() - e).length > .085)      # the elbow patch missed their thinner sleeve: only its thread hung in the air. Cut after packing, so the stored pictures still fit
    for o in cold: l = o.data.uv_layers.new(name='Bake'); o.data.uv_layers.active = l
    pack_uv(cold, .0014)
    for o in extra: 
        for i, m in enumerate(o.data.materials): n = bpy.data.materials.new('x'); n.use_nodes = True; b = next(x for x in n.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.10, .06, .035, 1); o.data.materials[i] = n
        if 'eye' in o.name.lower() and 'brow' not in o.name.lower(): t = o.data.materials[0].node_tree; x = t.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.load(os.path.join(PACK, BODY, 'T_Eye_Brown.png')); t.links.new(x.outputs[0], next(q for q in t.nodes if q.type == 'BSDF_PRINCIPLED').inputs['Base Color'])
    return rig, [(skin, 'skin', 1024, ['Folk Head'], False), (dye, 'dye', 2048, names, False), (wool, 'wool', 1024, [], False)][:3 if wool else 2] + [(o, 'gear', 2048, [], False) for o in allw] + [(o, 'winter', 1024, [], True) for o in cold], extra
def pose(rig): W.pose(rig)
