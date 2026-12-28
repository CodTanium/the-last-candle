"""The Warden: the hooded ranger in green, made richer. Same body, skeleton and colours; new steel, cloak and gear, and real cloth, leather and metal."""
from remodel import *
from bpy_extras.mesh_utils import mesh_linked_uv_islands
PREFAB = 'Warden'; OWN_ARMOUR = True
BAKE = ['outfit', 'gear', 'cloak,skin']      # groups that bake side by side
OUTFIT = 'quaternius-outfits-fantasy/'; BODY = 'quaternius-universal-base-characters/'
SHOTS = [('front', 18, .95, 5.6, .25), ('side', -62, .95, 5.6, .25), ('back', 200, .95, 5.6, .25), ('close', 16, 1.42, 2.5, .10), ('hips', -28, .98, 2.4, .15), ('legs', 26, .34, 2.6, .3), ('shoulder', -48, 1.42, 1.9, .25), ('bracer', 62, 1.10, 2.0, .15), ('nape', 215, 1.40, 2.6, .25)]
AZ = 1.455; ARM = [(.192, -.065), (.443, -.073), (.683, -.065), (.80, -.065)]; LEG = [(0, -.09), (.087, -.087), (.542, -.036), (.97, -.036)]
def row(t, x): return np.interp(x, [a for a, _ in t], [b for _, b in t])

# ------------------------------------------------------------------ materials
KINDS = ['Cloth', 'DarkCloth', 'Leather', 'Metal']
def kinds(img):
    """which stuff every pixel of the old picture shows: 0 green cloth, 1 dark cloth, 2 leather, 3 metal"""
    hi, lo = img.max(2), img.min(2); sat = (hi - lo) / np.maximum(hi, 1e-4); green = (img[..., 1] > img[..., 0] * 1.05) & (sat > .3); return np.where((sat < .30) & (hi > .35), 3, np.where(green, np.where(hi < .24, 1, 0), 2))
def materials():
    old = os.path.join(PACK, OUTFIT); img = pixels(old + 'T_Ranger_BaseColor.png')[..., :3]; k = kinds(img); lum = picture('lum', np.repeat((linear(img) @ np.array([.2126, .7152, .0722], np.float32))[..., None], 3, 2))
    def old_paint(a, b, lo, hi, n=1.0):
        def f(s): t = s.map(s.image(lum), lo, hi); s.color = s.mix(s.mix(b, a, t), s.color, .30); s.tangent(old + 'T_Ranger_Normal.png', n)
        return f
    M = dict(
        Cloth=Mat('Cloth', (.062, .092, .036), (.026, .044, .018), rough=.86, worn=(.12, .145, .075), wear=.4, edge=(.54, .70), grain='cloth', threads=560, bump=.8, mud=.5, setup=old_paint((.112, .172, .060), (.030, .055, .020), .02, .16)),
        DarkCloth=Mat('DarkCloth', (.030, .034, .031), (.014, .017, .016), rough=.90, worn=(.07, .075, .068), wear=.35, edge=(.54, .70), grain='cloth', threads=560, bump=.8, mud=.8, setup=old_paint((.078, .088, .078), (.024, .029, .027), .0, .02)),
        Leather=Mat('Leather', (.115, .060, .031), (.045, .024, .014), rough=.60, worn=(.21, .125, .072), wear=.6, edge=(.54, .70), grain='leather', bump=.7, mud=.6, setup=old_paint((.200, .105, .052), (.050, .027, .015), .012, .12)),
        Metal=Mat('Metal', (.36, .36, .37), (.17, .165, .16), 1.0, .42, (.58, .57, .54), (.055, .032, .018), .8, 'metal', bump=.5, edge=(.53, .66), setup=old_paint((.44, .44, .45), (.14, .135, .13), .15, .7)),
        Steel=Mat('Steel', (.37, .375, .39), (.19, .193, .205), 1.0, .46, (.56, .56, .55), (.050, .032, .020), .75, 'metal', bump=.45, edge=(.515, .60), scale=9, mud=.35),
        Brass=Mat('Brass', (.56, .36, .13), (.28, .165, .055), 1.0, .38, (.86, .64, .31), (.035, .026, .014), .8, 'metal', scratch=(.8, .62, .34), bump=.35, scale=22, mud=.5),
        Hide=Mat('Hide', (.150, .076, .038), (.062, .032, .018), 0, .56, (.21, .125, .07), wear=.7, edge=(.53, .66), grain='leather', bump=.7, mud=.7),
        DarkHide=Mat('DarkHide', (.045, .028, .020), (.018, .012, .010), 0, .58, (.13, .08, .05), wear=.7, edge=(.53, .66), grain='leather', bump=.7, mud=.6),
        Cloak=Mat('Cloak', (.066, .112, .042), (.034, .060, .024), 0, .92, (.15, .19, .09), wear=.35, edge=(.55, .72), grain='cloth', threads=230, bump=.8, scale=7, mud=1.0),
        Thread=Mat('Thread', (.44, .31, .12), (.24, .155, .06), .15, .55, (.70, .54, .26), bump=.3, scale=60),
        Rope=Mat('Rope', (.26, .19, .11), (.13, .09, .05), 0, .85, (.42, .33, .20), bump=.6, scale=50),
        Ember=Mat('Ember', (.62, .095, .010), (.26, .026, .004), 0, .16, bump=0, spec=.8), Red=Mat('Red', (.34, .010, .012), (.12, .004, .006), 0, .12, bump=0, spec=.8), Blue=Mat('Blue', (.020, .075, .30), (.008, .025, .12), 0, .12, bump=0, spec=.8), Cork=Mat('Cork', (.30, .19, .10), (.15, .09, .05), 0, .9, bump=.8, scale=70))
    # skin: the pack's own picture and relief, plus pores, warm and cool places and a short beard
    sup = os.path.join(PACK, BODY); reg = os.path.join(PACK, OUTFIT); light = linear(pixels(sup + 'T_Superhero_Male_Ligh.png')[..., :3]); dark = linear(pixels(reg + 'T_Regular_Male_Dark_BaseColor.png')[..., :3]); ims = {'light': picture('light', light), 'dark': picture('dark', dark)}
    def skin(im, normal, face):
        def f(s):
            s.color = s.image(im); pore = s.map(s.cells(760, 'F1'), .0, .55); s.h = s.math('ADD', s.math('MULTIPLY', pore, .5), s.math('MULTIPLY', s.map(s.cells(210), 0, .12), .35)); s.color = s.mix(s.color, (.60, .30, .24), s.math('MULTIPLY', s.map(s.noise(26, 4), .45, .7), .18), 'MULTIPLY'); s.color = s.mix(s.color, (.45, .32, .28), s.math('MULTIPLY', s.map(s.noise(170, 4), .62, .72), .4), 'MULTIPLY')
            if face:
                q = s.N('SeparateXYZ'); s.link(s.pos, q.inputs[0]); jaw = s.math('MULTIPLY', s.map(q.outputs[2], 1.676, 1.650), s.map(q.outputs[1], .005, .045)); beard = s.math('MULTIPLY', jaw, s.map(s.math('ADD', s.math('MULTIPLY', s.noise(900, 2, (1, 1, .25)), .7), s.math('MULTIPLY', s.noise(60, 3), .3)), .36, .58)); s.color = s.mix(s.color, (.050, .034, .026), s.math('MULTIPLY', beard, .78)); s.h = s.math('ADD', s.h, s.math('MULTIPLY', beard, .5))
            s.tangent(normal, 1.0)
        return f
    M['Face'] = Mat('Face', rough=.50, bump=.35, setup=skin(ims['light'], sup + 'T_Superhero_Male_Normal.png', True)); M['Hands'] = Mat('Hands', rough=.52, bump=.4, dirt=(.05, .028, .018), setup=skin(ims['dark'], reg + 'T_Regular_Male_Normal.png', False))
    M['Brow'] = Mat('Brow', (.050, .030, .020), (.022, .014, .010), rough=.7, bump=.5, scale=60)
    return M, k, (ims['dark'], light, dark)

def sort_faces(o, k, M):
    """every flat piece of the old layout gets the material it mostly shows"""
    n = k.shape[0]; uv = o.data.uv_layers['UVMap'].data; hands = {i for i, m in enumerate(o.data.materials) if 'Regular' in m.name}; pick = {}
    for isl in mesh_linked_uv_islands(o.data):
        c = np.zeros(4)
        for f in isl: p = o.data.polygons[f]; q = np.mean([uv[i].uv[:] for i in p.loop_indices], 0); c[k[int(clamp(q[1], 0, .9999) * n), int(clamp(q[0], 0, .9999) * n)]] += p.area
        for f in isl: pick[f] = 4 if o.data.polygons[f].material_index in hands else int(c.argmax())
    o.data.materials.clear(); [o.data.materials.append(M[x]) for x in KINDS + ['Hands']]
    for f, x in pick.items(): o.data.polygons[f].material_index = x

# ------------------------------------------------------------------ steel
def arm(x, a, r): y = row(ARM, x); return V((x, y + sin(a) * r, AZ + cos(a) * r)), V((x, y, AZ))
def shoulder(K, m, tm, lames, steel):
    """a dome over the shoulder, a second sheet above it, and rings down the arm"""
    c = V((.210, -.060, 1.446)); W = {'clavicle_r': .5, 'upperarm_r': .5}
    def shell(r, a0, b0, b1, tip):
        def f(u, v): a = rad(lerp(a0, -a0, u)); b = rad(lerp(b0, b1, v) + tip * (1 - abs(u * 2 - 1)) * v); d = V((sin(b), -cos(b) * sin(a), cos(b) * cos(a))); return c + V((d.x * r, d.y * r * 1.04, d.z * r)), c
        return f
    p = Plate(K, shell(.114, 108, -44, 58, 20), 34, 18, W, m, 'uUvV', tm, .0042, lambda u, v: .009 * gauss(u - .5, .05) * v + .004 * sin(v * pi))
    for s in (-1, 1):
        p.line([(.5 + s * (.07 + .34 * t), .84 - .1 * t - .1 * sin(t * pi)) for t in (i / 16 for i in range(17))]); p.studs([(.5 + s * .45, .14 + .14 * i) for i in range(6)])
        if steel: p.curl(.5 + s * .26, .58, s * .11, .17, 180, 1.5, .0030, 24); p.curl(.5 + s * .15, .36, s * .06, .13, 0, 1.3); p.curl(.5 + s * .36, .34, s * .05, .10, 90, 1.2)
        else: p.stitches([(.5 + s * .46 * (1 - t * .1), .06 + .84 * t) for t in (i / 12 for i in range(13))]); p.stitches([(.5 + s * (.03 + .42 * t), .92 - .02 * t) for t in (i / 12 for i in range(13))])
    if steel:
        q = Plate(K, shell(.123, 92, -52, 6, 12), 30, 9, W, m, 'uUvV', tm, .0040, lambda u, v: .007 * gauss(u - .5, .06)); [q.curl(.5 + s * .22, .5, s * .09, .28, 0, 1.3) for s in (-1, 1)]; q.studs([(.5 + s * .44, .5) for s in (-1, 1)], .005)
    for i in range(lames):
        x0 = .268 + .034 * i; r0 = .100 - .009 * i; l = Plate(K, lambda u, v, x0=x0, r0=r0: arm(x0 + .046 * v + .014 * (1 - abs(u * 2 - 1)) * v, rad((u * 2 - 1) * 112), r0 - .004 * v), 26, 4, 'upperarm_r', m, 'V', tm, .0030); l.studs([(.06, .5), (.94, .5)], .0045)
    for x0, r0, t in ((.236, .1035, .45), (.252, .1015, .75)):   # two hidden rings close the gap when the arm hangs
        Plate(K, lambda u, v: arm(x0 + .040 * v, rad((u * 2 - 1) * 116), r0 - .003 * v), 26, 3, {'clavicle_r': 1 - t, 'upperarm_r': t}, m, '', tm, .003)
    # strap under the arm that holds it
    K.tube([arm(.300, rad(a), .082)[0] for a in range(100, 262, 9)], .013, 'DarkHide', 'upperarm_r', 8, .22, up=lambda p: V((0, p.y + .067, p.z - AZ)))

def bracer(K, S):
    ray = lambda u, v: (V((lerp(.472, .650, v), row(ARM, lerp(.472, .650, v)), AZ)), V((0, sin(rad((u * 2 - 1) * 78)), cos(rad((u * 2 - 1) * 78))))); f = S.wrap(ray, .0065, 30, 22, 5, .2); w = 'lowerarm_r'
    p = Plate(K, f, 28, 20, w, 'Steel', 'uUvV', 'Brass', .0032, lambda u, v: .006 * gauss(u - .5, .055) * sin(pi * (.12 + .8 * v)))
    for s in (-1, 1): p.curl(.5 + s * .24, .30, s * .13, .13, 180, 1.5); p.curl(.5 + s * .22, .62, s * .11, .11, 0, 1.4); p.line([(.5 + s * (.08 + .28 * sin(t * pi)), .10 + .8 * t) for t in (i / 20 for i in range(21))]); p.studs([(.5 + s * .44, .1 + .2 * i) for i in range(5)])
    # elbow cup, turned to the back and outside
    def cup(u, v): a = rad(lerp(-150, 60, u)); t = v * 2 - 1; r = .066 + .017 * cos(t * pi / 2) * (.6 + .4 * cos(a + rad(45))); return arm(.440 + t * .050, a, r)
    p = Plate(K, cup, 26, 10, w, 'Steel', 'uUvV', 'Brass', .0030, lambda u, v: .005 * gauss(v - .5, .09)); q = p.at(.5, .5); n = p.nor(.5, .5); K.ball(q + n * .002, (.012, .012, .007), 'Brass', w, 12, 6, n.to_track_quat('Z', 'Y').to_matrix())
    # back of the hand
    for i in range(3): Plate(K, lambda u, v, i=i: (V((.700 + .022 * i + .026 * v, -.066 + (u * 2 - 1) * (.040 - .002 * i), AZ + .026 - .013 * abs(u * 2 - 1) ** 2.2 + .003 * v)), V((.72, -.066, AZ - .05))), 12, 3, 'hand_r', 'Hide', 'V', 'Brass', .0018, lip=.003)

def greave(K, S, F):
    ray = lambda u, v: (V((.091, row(LEG, lerp(.125, .485, v)), lerp(.125, .485, v))), V((sin(rad((u * 2 - 1) * 72)), cos(rad((u * 2 - 1) * 72)), 0))); f = S.wrap(ray, .0075, 30, 34, 6, .3); w = 'calf_r'
    p = Plate(K, f, 28, 30, w, 'Steel', 'uUvV', 'Brass', .0034, lambda u, v: .009 * gauss(u - .5, .05) * sin(pi * (.08 + .84 * v)))
    for s in (-1, 1): p.line([(.5 + s * (.09 + .24 * sin(t * pi)), .06 + .88 * t) for t in (i / 24 for i in range(25))]); p.curl(.5 + s * .24, .74, s * .10, .07, 0, 1.5); p.curl(.5 + s * .24, .50, s * .10, .07, 180, 1.5); p.curl(.5 + s * .22, .27, s * .08, .06, 0, 1.4); p.studs([(.5 + s * .45, .06 + .11 * i) for i in range(9)], .0036)
    kr = lambda u, v: (V((.091, row(LEG, lerp(.470, .630, v)), lerp(.470, .630, v))), V((sin(rad((u * 2 - 1) * 82)), cos(rad((u * 2 - 1) * 82)), 0)))
    p = Plate(K, S.wrap(kr, lambda u, v: .012 + .016 * sin(pi * v) * cos((u - .5) * pi) ** .5, 26, 14, 6, .3), 26, 14, w, 'Steel', 'uUvV', 'Brass', .0036, lambda u, v: .006 * gauss(u - .5, .06)); q = p.at(.5, .5); n = p.nor(.5, .5); K.ball(q, (.017, .017, .009), 'Brass', w, 14, 7, n.to_track_quat('Z', 'Y').to_matrix()); K.ball(q + n * .006, (.009, .009, .007), 'Ember', w, 12, 6, n.to_track_quat('Z', 'Y').to_matrix()); [p.curl(.5 + s * .26, .5, s * .11, .24, 0, 1.4) for s in (-1, 1)]
    Plate(K, S.wrap(lambda u, v: (V((.091, -.036, lerp(.628, .672, v))), V((sin(rad((u * 2 - 1) * 70)), cos(rad((u * 2 - 1) * 70)), 0))), .014, 24, 5, 4, .3), 22, 4, 'thigh_r', 'Steel', 'uUV', 'Brass', .0028)
    # sheets over the foot
    for i in range(4):
        y0 = .012 + .034 * i; Plate(K, F.wrap(lambda u, v, y0=y0: (V((.098, y0 + .046 * v, .020)), V((sin(rad((u * 2 - 1) * 74)), 0, cos(rad((u * 2 - 1) * 74))))), .0050 + .0016 * (3 - i), 20, 5, 3, .25), 20, 4, lambda p: F.weights(p), 'Steel', 'V', 'Brass', .0022, lip=.004)

def scales(K, S):
    """hip armour: three rows of steel leaves on dark leather"""
    w = lambda p: (lambda t: {'pelvis': 1 - t, 'thigh_r': t})(.65 * sm(1.0, .84, p.z)); ray = lambda u, v: (V((.045, -.035, lerp(1.075, .800, v))), V((sin(rad(lerp(24, 150, u))), cos(rad(lerp(24, 150, u))), 0))); f = S.wrap(ray, lambda u, v: .010 + .012 * v, 36, 16, 6, .4)
    b = Plate(K, lambda u, v: f(u, v * (.93 + .05 * cos((u - .5) * 5))), 34, 12, w, 'DarkHide', 'uUV', 'Hide', .0034); [b.stitches([(.02 + .96 * t if k else e, .97 if k else .05 + .9 * t) for t in (i / 20 for i in range(21))]) for k, e in ((1, 0), (0, .03), (0, .97))]
    for r in range(4):
        n = 7 if r % 2 else 6
        for i in range(n):
            u0 = (i + .5) / n if n == 6 else i / 6; u0 = lerp(.085, .915, u0); v0 = .02 + .205 * r; hw = .078
            def leaf(u, v, u0=u0, v0=v0): s = u * 2 - 1; hv = hw * (1 - .92 * sm(.55, 1.0, v) ** 1.4); p, c = f(clamp(u0 + s * hv), clamp(v0 + .30 * v)); d = (p - c).normalized(); return p + d * (.004 + .009 * v + .004 * (1 - s * s)), c
            q = Plate(K, leaf, 6, 8, w, 'Steel', '', bump=lambda u, v: .0022 * gauss(u - .5, .12), lip=.003, wear=.2); q.studs([(.5, .16)], .0042, 'Brass')

# ------------------------------------------------------------------ gear
def baldric(K, S):
    """a strap from the right shoulder to the left hip, with four little bottles"""
    A = V((.30, 0, .40)).normalized(); W = A.cross(V((0, 1, 0))).normalized(); c0 = V((-.030, -.035, 1.300)); ray = lambda u, v: (c0 + W * (v - .5) * .046, A * cos(u * T) + V((0, 1, 0)) * sin(u * T)); f = S.wrap(ray, .006, 90, 4, 8, .5); w = lambda p: S.weights(p)
    p = Plate(K, lambda u, v: f(u * .9999, v), 90, 3, w, 'Hide', 'vV', 'DarkHide', .0024, lip=0)
    for e in (.14, .86): p.stitches([(t / 60, e) for t in range(5, 56)])
    for i, m in enumerate(('Red', 'Blue', 'Red', 'Ember')):
        u = .185 + .047 * i; at = p.at(u, .5); n = p.nor(u, .5); q = dict(S.weights(at)); up = (V((0, 0, 1)) - n * n.z).normalized(); b = at + n * .017 - up * .030
        K.lathe(b, up, [(0, .0), (.0005, .009), (.004, .0125), (.030, .0125), (.037, .010), (.042, .006), (.050, .006), (.052, .0078), (.055, .0078), (.056, .005)], m, q, 14); K.lathe(b + up * .052, up, [(0, .0052), (.011, .0060), (.013, .005), (.0135, 0)], 'Cork', q, 10); side = up.cross(n)
        for z in (.012, .029): K.tube([b + up * z + side * cos(a) * .0145 + n * sin(a) * .0145 for a in (rad(-35 + 250 * j / 14) for j in range(15))], .0042, 'DarkHide', q, 6, .35, up=lambda x, b=b, z=z, up=up: x - (b + up * z))
    # buckle in front, near the hip
    u = .405; at = p.at(u, .5); n = p.nor(u, .5); d = (p.at(u + .01, .5) - at).normalized(); s = n.cross(d); q = dict(S.weights(at)); K.tube([at + n * .004 + d * x * .020 + s * y * .030 for x, y in ((-1, -.8), (-.8, -1), (.8, -1), (1, -.8), (1, .8), (.8, 1), (-.8, 1), (-1, .8))], .0036, 'Brass', q, 8, close=True); K.tube([at + n * .005 - d * .020, at + n * .008, at + n * .006 + d * .021], .0024, 'Brass', q, 6)

def on_belt(S, deg, z, out): a = rad(deg); c = V((0, -.030, z)); d = V((sin(a), cos(a), 0)); r = S.reach(c, d, .5) or .16; return c + d * (r + out), Matrix((d.cross(V((0, 0, 1))) * -1, d, V((0, 0, 1)))).transposed(), d
def pouch(K, S, deg, z, sx, sy, sz, m='Hide'):
    c, R, d = on_belt(S, deg, z, sy * .92); w = 'pelvis'; bag = lambda q: V((q.x * (1 + .10 * sm(.5, -1, q.z / sz)), q.y * (1 + .25 * sm(.6, -.8, q.z / sz)), q.z)); K.box(c, (sx, sy, sz), m, w, R, 5, 24, 14, puff=bag); L = lambda x, y, zz: c + R @ V((x, y, zz))
    # lid with a rounded lip, seam, strap and stud
    lid = Plate(K, lambda u, v: (lambda s, t: (L(s * sx * 1.07 * (1 - .35 * sm(.75, 1, v) * s * s), lerp(-sy, sy * 1.16, sm(0, .38, v)) + .003 * sin(v * pi), sz * 1.06 + .004 - 1.02 * sz * sm(.22, 1, v) * (1 - .18 * s * s * sm(.7, 1, v)) - .003 * s * s), c))(u * 2 - 1, v), 14, 16, w, m, 'uUV', 'DarkHide', .0020, lip=.003)
    lid.stitches([(.09, .35 + .5 * t / 8) for t in range(9)] ); lid.stitches([(.91, .35 + .5 * t / 8) for t in range(9)]); K.tube([L(0, sy * 1.0, sz * .98), L(0, sy * 1.27, sz * .75), L(0, sy * 1.32, sz * .1), L(0, sy * 1.42, -sz * .35)], sx * .20, 'DarkHide', w, 8, .16, up=d); K.ball(L(0, sy * 1.42, -sz * .12), (.006, .006, .004), 'Brass', w, 10, 5, R @ Matrix.Rotation(rad(-90), 3, 'X'))
    for s in (-1, 1): K.tube([L(s * sx * .55, -sy * .9, sz * .7), L(s * sx * .55, -sy * .75, sz * 1.5), L(s * sx * .55, -sy * 1.5, sz * 1.55)], .008, 'DarkHide', w, 6, .3, up=d)

def dagger(K, S):
    c, R, d = on_belt(S, -72, 1.105, .034); D = (V((-.10, -.34, -1))).normalized(); w = {'pelvis': .75, 'thigh_l': .25}; f = (d - D * d.dot(D)).normalized(); s = D.cross(f); flat = lambda way, prof, m, k=.45, n=14: K.grid([[c + way * a + (s * cos(j * T / n) + f * sin(j * T / n) * k) * r for j in range(n)] for a, r in prof], m, w, .3, False, True, lambda p: c + way * (p - c).dot(way))
    flat(D, [(.0, .0), (.0, .019), (.02, .021), (.13, .018), (.21, .012), (.235, .006), (.24, 0)], 'DarkHide'); flat(D, [(-.002, .0), (-.002, .0225), (.022, .0235), (.024, .0205)], 'Brass', .55); flat(D, [(.192, .0145), (.194, .0168), (.238, .0085), (.250, .003), (.252, 0)], 'Brass', .55)
    K.tube([c - D * .008 - s * .042, c - D * .012 - s * .022, c - D * .012, c - D * .012 + s * .022, c - D * .008 + s * .042], [.004, .0055, .008, .0055, .004], 'Brass', w, 10); K.lathe(c - D * .014, -D, [(0, .008), (.02, .0092), (.05, .0085), (.078, .0075)], 'Hide', w, 12); K.tube([c - D * (.016 + .076 * t) + (s * cos(t * 44) + f * sin(t * 44)) * .0094 for t in (i / 90 for i in range(91))], .0013, 'Thread', w, 5); K.ball(c - D * .098, (.013, .013, .013), 'Brass', w, 14, 9); K.ball(c - D * .109, (.007, .007, .006), 'Ember', w, 10, 6)
    for z in (.05, .11): K.tube([c + D * z + (s * cos(a) * .0225 + f * sin(a) * .0115) for a in (T * j / 18 for j in range(18))], .0050, 'Hide', w, 6, .3, close=True, up=lambda p, z=z: p - (c + D * z))
    K.tube([c + D * .05 - f * .008, c + D * .01 - f * .022, c - D * .03 - f * .026], .008, 'Hide', w, 6, .3, up=f)

def rope(K, S):
    c, R, d = on_belt(S, 112, 1.045, .022)
    for i in range(5):
        r = .046 + .004 * (i % 2); pts = [c + d * (.0075 * (i - 2) * .9) + R @ V((cos(a) * r * .86, 0, sin(a) * r * 1.12 - .02 + .003 * i)) for a in (T * j / 34 for j in range(34))]; K.tube([p + (d * sin(j * T * 6 / 34) + V((0, 0, cos(j * T * 6 / 34)))) * .0008 for j, p in enumerate(pts)], .0048, 'Rope', 'pelvis', 7, close=True)
    K.tube([c + d * .024 + V((0, 0, .044)), c + d * .027 + V((0, 0, .02)), c - d * .020 + V((0, 0, .015)), c - d * .024 + V((0, 0, .05)), c + d * .024 + V((0, 0, .044))], .0075, 'DarkHide', 'pelvis', 6, .35, up=lambda p: p - (c + V((0, 0, .032))))

def hood_and_brooch(K, hood, body):
    H = [hood.matrix_world @ v.co for v in hood.data.vertices]; S = Skin([hood]); mid = V((0, 0, 1.705)); best = {}; N = 72
    for p in H:
        a = math.atan2(p.x, p.z - mid.z) % T; i = int(a / T * N) % N
        if p.y > -.02 and (i not in best or p.y > best[i].y): best[i] = p
    P = [best[i] for i in sorted(best)]
    for _ in range(3): P = [(P[i - 1] + P[i] * 2 + P[(i + 1) % len(P)]) / 4 for i in range(len(P))]
    P = [p + V((0, .003, 0)) + (p - mid).normalized() * .001 for p in P]; w = lambda p: S.weights(p); L = [P[i].lerp(P[(i + 1) % len(P)], j / 5) for i in range(len(P)) for j in range(5)]; k = len(L)
    for q in (0, pi):   # a twisted cord along the opening
        out = []
        for i, p in enumerate(L): d = (L[(i + 1) % k] - L[i - 1]).normalized(); y = d.cross(V((0, 1, 0))).normalized(); a = i / k * T * 46 + q; out.append(p + (V((0, 1, 0)) * cos(a) + y * sin(a)) * .0022)
        K.tube(out, .0027, 'Thread' if q else 'Brass', w, 5, close=True)
    # stitched line and scrolls behind the cord
    both = Skin([hood, body]); c = V((0, .0, 1.505)); r = both.reach(c, V((0, 1, 0)), .4); b = c + V((0, r + .004, 0)); w1 = {'spine_03': 1.0}; X, Z = V((1, 0, 0)), V((0, 0, 1)); F = Matrix((X, -Z, V((0, 1, 0)))).transposed()
    K.ball(b, (.030, .030, .010), 'Steel', w1, 24, 8, F); K.tube([b + (X * cos(a) + Z * sin(a)) * .030 + V((0, .002, 0)) for a in (T * i / 32 for i in range(32))], .0036, 'Brass', w1, 8, close=True); K.tube([b + (X * cos(a) + Z * sin(a)) * .017 + V((0, .007, 0)) for a in (T * i / 24 for i in range(24))], .0020, 'Brass', w1, 6, close=True); K.ball(b + V((0, .007, 0)), (.0145, .0145, .009), 'Ember', w1, 16, 8, F)
    for i in range(8): a = T * i / 8 + T / 16; K.ball(b + (X * cos(a) + Z * sin(a)) * .0235 + V((0, .006, 0)), .0030, 'Brass', w1, 8, 5)
    # two chains to the cloak pins on the shoulders
    for s in (-1, 1):
        for drop in (.020, .046):
            A = b + V((s * .029, .002, -.004 if drop < .03 else -.014)); B = V((s * .128, 0, 1.512)); n = 22; line = []
            for i in range(n + 1): t = i / n; p = A.lerp(B, t); p.z -= drop * sin(pi * t); y = both.reach(V((p.x, -.05, p.z)), V((0, 1, 0)), .4); p.y = (-.05 + y + .005) if y else p.y; line.append(p)
            for i in range(n): p, q = line[i], line[i + 1]; d = (q - p).normalized(); x = d.cross(V((0, 1, 0))).normalized(); x = x if i % 2 else d.cross(x); m = (p + q) / 2; K.tube([m + d * cos(a) * (q - p).length * .74 + x * sin(a) * .0030 for a in (T * j / 8 for j in range(8))], .0011, 'Brass', w1, 4, close=True)
        y = both.reach(V((s * .128, -.05, 1.512)), V((0, 1, 0)), .4) or .1; q = V((s * .128, -.05 + y + .003, 1.512)); K.ball(q, (.013, .013, .007), 'Brass', w1, 14, 7, F); K.ball(q + V((0, .005, 0)), (.006, .006, .005), 'Steel', w1, 10, 6, F)

def embroidery(K, S):
    """gold thread on the vest"""
    for s in (-1, 1):
        f = S.wrap(lambda u, v: (V((0, -.035, lerp(1.32, 1.47, v))), V((sin(rad(s * lerp(14, 62, u))), cos(rad(s * lerp(14, 62, u))), 0))), .0006, 24, 20, 2, .35); p = Plate(K, f, 2, 2, lambda q: S.weights(q), None)
        p.curl(.52, .60, .26, .24, 200, 1.6, .0018, 30, 'Thread'); p.curl(.66, .22, .15, .13, 20, 1.5, .0016, 24, 'Thread'); p.curl(.34, .26, .11, .12, 160, 1.4, .0016, 22, 'Thread'); p.curl(.80, .78, .10, .12, 60, 1.3, .0015, 20, 'Thread')

# ------------------------------------------------------------------ cloak: its own mesh
def cloak(K):
    WAY = [(0, .172, .128, 102, 1.522), (.06, .200, .158, 92, 1.488), (.16, .218, .186, 80, 1.405), (.45, .245, .222, 68, 1.10), (1, .335, .345, 62, .0)]; cy = -.035; rnd = random.Random(11); rag = [rnd.uniform(-1, 1) for _ in range(60)]
    def t_(v, k): return float(np.interp(v, [r[0] for r in WAY], [r[k] for r in WAY]))
    def soft(v, k): return (t_(max(0, v - .05), k) + 2 * t_(v, k) + t_(min(1, v + .05), k)) / 4
    def low(u): x = clamp(u) * 58; i = int(x); return .430 + .020 * lerp(rag[i], rag[i + 1], sm(0, 1, x - i)) - .035 * cos((u * 2 - 1) * pi / 2) + .012 * sin(u * 41)
    def f(u, v):
        s = u * 2 - 1; a = pi + rad(s * soft(v, 3)); z = soft(v, 4) if v < .16 else lerp(soft(.16, 4), low(u), (v - .16) / .84); g = sm(.03, .75, v); fold = (.62 * sin(s * 15 + .9 * v + .9 * sin(s * 4.1)) + .38 * sin(s * 27 + 1.7 + 1.5 * v)) * (.004 + .030 * g) + .006 * sin(z * 17 + s * 6) * g
        z += -.016 * abs(s) ** 3 * (1 - sm(0, .2, v)); d = V((sin(a) * (soft(v, 1) + fold), cos(a) * (soft(v, 2) + fold), 0)); return V((d.x, cy + d.y, z)), V((d.x * .3, cy + d.y * .3, z))
    def w(p):
        t = sm(1.42, .95, p.z); k = sm(.95, .45, p.z) * .55; h = sm(.72, .42, p.z) * .45; sd = sm(-.14, .14, p.x); c = clamp((abs(p.x) - .10) / .1) * sm(1.40, 1.50, p.z) * .35; r = {'spine_03': (1 - t) * (1 - c) + 1e-4, 'pelvis': t * (1 - k), 'thigh_r': t * k * sd * (1 - h), 'thigh_l': t * k * (1 - sd) * (1 - h), 'calf_r': t * k * sd * h, 'calf_l': t * k * (1 - sd) * h}; r['clavicle_r' if p.x > 0 else 'clavicle_l'] = (1 - t) * c; return r
    nu, nv = 92, 70; th = .0032; sheet = Plate(K, f, 2, 2, w, None); O = [[f(i / nu, j / nv)[0] for j in range(nv + 1)] for i in range(nu + 1)]; Nn = [[sheet.nor(i / nu, j / nv) for j in range(nv + 1)] for i in range(nu + 1)]
    edge = lambda i, j: .55 if j >= nv - 1 or i in (0, nu) else .06
    K.grid([[O[i][j] + Nn[i][j] * th / 2 for j in range(nv + 1)] for i in range(nu + 1)], 'Cloak', w, [[edge(i, j) for j in range(nv + 1)] for i in range(nu + 1)], out=lambda c: V((c.x * .3, cy + (c.y - cy) * .3, c.z)))
    K.grid([[O[i][j] - Nn[i][j] * th / 2 for j in range(nv + 1)] for i in range(nu, -1, -1)], 'Cloak', w, .05, out=lambda c: V((c.x * 3, cy + (c.y - cy) * 3, c.z)))
    rim = [(i / nu, 1) for i in range(nu + 1)]; side = [(0, j / nv) for j in range(nv + 1)]; [K.tube([sheet.at(*p) for p in q], .0026, 'Cloak', w, 5, wear=.6) for q in (rim, side, [(1, v) for _, v in side], [(u, 0) for u, _ in rim])]
    # hem: two gold lines with scrolls between them
    up = th / 2 + .0004
    for v in (.885, .955): sheet.line([(.015 + .97 * i / 160, v) for i in range(161)], .0022, 'Thread', up, False)
    for i in range(18): u = .035 + .93 * (i + .5) / 18; s = 1 if i % 2 else -1; sheet.line([(u + .021 * cos(t * 1.5 * T + (0 if s > 0 else pi)) * (1 - t) ** .75, .920 + s * .024 * sin(t * 1.5 * T) * (1 - t) ** .75) for t in (j / 20 for j in range(21))], .0020, 'Thread', up)
    for e in (.018, .982): sheet.stitches([(e, .10 + .78 * i / 40) for i in range(41)], 'Thread', .0010, .010, up)

# ------------------------------------------------------------------ put it together
def build(draft):
    M, k, tones = materials(); mats = {n: m.m for n, m in M.items()}; got = bring(OUTFIT + 'Male_Ranger.fbx'); rig = next(o for o in got if o.type == 'ARMATURE'); P = {o.name.replace('Male_Ranger_', ''): o for o in got if o.type == 'MESH'}
    for n, o in P.items(): free(o); sort_faces(o, k, mats); finer(o, 0 if n in ('Feet_Boots', 'Arms_Bracer') else 1)
    for v in P['Body'].data.vertices:      # the vest's shoulder tips go under the new shoulders
        c = V((math.copysign(.210, v.co.x), -.060, 1.446)); d = v.co - c
        if abs(v.co.x) > .118 and v.co.z > 1.40 and d.length > .091: v.co = c + d.normalized() * .091
    head = bring(BODY + 'Superhero_Male_FullBody.fbx'); extra = []; face = None
    for o in [x for x in head if x.type == 'MESH']:
        free(o)
        if o.name.startswith('SuperHero'):
            g = {v.name: v.index for v in o.vertex_groups}; keep = [g['Head'], g['neck_01']]; cut(o, lambda f, d: all(sum(v[d].get(i, 0) for i in keep) > .45 for v in f.verts)); o.data.materials.clear(); o.data.materials.append(mats['Face']); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); finer(o, 0); face = o
        elif 'brow' in o.name.lower(): o.data.materials.clear(); o.data.materials.append(mats['Brow']); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); brow = o; no = [v.normal.copy() for v in o.data.vertices]; [setattr(v, 'co', v.co - n * .0011) for v, n in zip(o.data.vertices, no)]
        else: extra.append(o)
    cloth = lambda o, q: q.material_index != 3; right = lambda p: p.x > .01; torso = Skin([P['Body'], P['Body_Belt_1'], P['Body_Belt_2'], P['Legs']], lambda p: abs(p.x) < .235, cloth); vest = Skin([P['Body']]); leg = Skin([P['Feet_Boots'], P['Legs']], right, cloth); foot = Skin([P['Feet_Boots']], right, cloth); fore = Skin([P['Arms_Bracer'], P['Arms']], lambda p: p.x > .4, cloth); hips = Skin([P['Body'], P['Legs']], None, cloth)
    K = Kit(); a = K.mark(); shoulder(K, 'Steel', 'Brass', 3, True); K.flip(a); shoulder(K, 'Hide', 'DarkHide', 2, False); a = K.mark(); bracer(K, fore); greave(K, leg, foot); scales(K, hips); K.mirror(a)
    baldric(K, torso); pouch(K, torso, 46, 1.095, .034, .020, .040); pouch(K, torso, 74, 1.090, .028, .019, .046, 'DarkHide'); pouch(K, torso, -38, 1.100, .030, .019, .034); dagger(K, torso); rope(K, torso); hood_and_brooch(K, P['Head_Hood'], P['Body']); embroidery(K, vest); gear = K.build('Warden_Gear', mats)
    K2 = Kit(); cloak(K2); cape = K2.build('Warden_Cloak', mats)
    # hands leave the sleeves and join the face
    arms = P['Arms']; hands = arms.copy(); hands.data = arms.data.copy(); C.collection.objects.link(hands); cut(arms, lambda f, d: f.material_index != 4); cut(hands, lambda f, d: f.material_index == 4)
    im, light, dark = tones; repaint(im, np.clip(dark / median_at(dark, hands) * median_at(light, face), 0, 1))      # hands and face: one skin
    for o in (hands, face, brow): [o.data.uv_layers.remove(l) for l in [x for x in o.data.uv_layers if x.name != 'UVMap']]
    skin = join([face, hands, brow], 'Warden_Skin'); l = skin.data.uv_layers.new(name='Bake'); skin.data.uv_layers.active = l; pack_uv(skin, .004, True)
    for o in P.values(): [o.data.uv_layers.remove(l) for l in [x for x in o.data.uv_layers if x.name != 'UVMap']]
    names = ['Male_Ranger_' + n for n in P]; pad = P.pop('Acc_Pauldron'); bpy.data.objects.remove(pad); outfit = join(list(P.values()), 'Warden_Outfit'); [only(o) or bpy.ops.object.material_slot_remove_unused() for o in (outfit, skin)]; pack_uv(gear, .0012); pack_uv(cape, .003)
    for o in extra: 
        for i, m in enumerate(o.data.materials): n = bpy.data.materials.new('x'); n.use_nodes = True; b = next(x for x in n.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); t = n.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(PACK, BODY, 'T_Eye_Brown.png')); b.inputs['Roughness'].default_value = .2; n.node_tree.links.new(t.outputs[0], b.inputs['Base Color']) if 'Eyes' in m.name else setattr(b.inputs['Base Color'], 'default_value', (.05, .03, .02, 1)); o.data.materials[i] = n
    return rig, [(outfit, 'outfit', 4096, names, False), (gear, 'gear', 4096, [], False), (cape, 'cloak', 2048, [], False), (skin, 'skin', 2048, ['Folk Head', 'Folk Brows'], False)], extra

def pose(rig):
    for s, x in (('r', 1), ('l', -1)):
        turn(rig, 'upperarm_' + s, (0, 1, 0), 60 * x); turn(rig, 'lowerarm_' + s, (1, 0, 0), 18); turn(rig, 'thigh_' + s, (0, 1, 0), -6 * x); turn(rig, 'foot_' + s, (0, 1, 0), 6 * x)
        for b in rig.pose.bones:
            if b.name.endswith('_' + s) and any(k in b.name for k in ('index', 'middle', 'ring', 'pinky')) and 'leaf' not in b.name: turn(rig, b.name, (0, 1, 0), 22 * x)
    turn(rig, 'thigh_r', (1, 0, 0), 9); turn(rig, 'thigh_l', (1, 0, 0), -7); turn(rig, 'calf_l', (1, 0, 0), -8)
