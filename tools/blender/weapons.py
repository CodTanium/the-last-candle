"""The second set of weapons: 13 for the classes of the game (same file name, length, grip and axis as before) and 11 legendary ones (weapon_lg_*).
Runs inside tools/remodel/rich.py (it uses its kit, materials and bake).  Look: bash tools/remodel/rich.sh draft objects weapon_sword   Undo: OLDARMS=1 bash tools/remodel/rich.sh bake objects weapon_sword
Rules: silhouette first, blades and guards 1.5x thicker than real ones; common = worn steel, rare = second metal + engraving, legendary = own outline + one light.
Stand on the grip end, wide side along x. CharacterVisual.Holding wants the hand at a part of the whole length: do not move the grip without changing it."""
import re
CAPS = {}; X = 'x'
def A(name, base, dark, style='', metal=1.0, rough=.34, worn=(.72, .72, .74), wear=.9, scale=11, bump=.45, light=None):
    """metal (or stone) with a pattern: damascus, etched, rust, verdigris, enamel, obsidian, scales"""
    light = light or tuple(min(1, c * 2.2 + .03) for c in base)
    def setup(s):
        q = s.N('SeparateXYZ'); s.link(s.pos, q.inputs[0]); put = lambda c, f: setattr(s, 'color', s.mix(s.color, c, f)); up = lambda f, k_: setattr(s, 'h', s.math('ADD', s.h, s.math('MULTIPLY', f, k_)))
        if style in ('damascus', 'etched'):      # folded layers: bent bands, bright and dark
            w = s.raw('ADD', s.raw('MULTIPLY', s.noise(13, 4, (1, 1, .45)), 70.0), s.raw('MULTIPLY', q.outputs[2], 170.0)); w = s.raw('ADD', w, s.raw('MULTIPLY', q.outputs[0], 60.0)); b = s.map(s.raw('SINE', w), -.55, .55); k_ = .55 if style == 'damascus' else .40; put(light, s.math('MULTIPLY', b, k_)); up(b, .35); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', s.math('SUBTRACT', 1.0, b), .10))
        if style in ('rust', 'verdigris'):
            r = s.map(s.noise(7, 7), .44, .60); f = s.map(s.noise(34, 5), .35, .62); a, b2 = ((.095, .038, .017), (.19, .080, .032)) if style == 'rust' else ((.045, .22, .18), (.16, .42, .33)); put(a, s.math('MULTIPLY', r, .92)); put(b2, s.math('MULTIPLY', s.math('MULTIPLY', r, f), .75)); s.metal = s.math('SUBTRACT', 1.0, s.math('MULTIPLY', r, .85)); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', r, .42)); up(f, .9)
        if style == 'obsidian': c = s.map(s.cells(26), .0, .30); up(c, 2.2); put(light, s.math('MULTIPLY', s.math('SUBTRACT', 1.0, s.map(s.cells(26), .0, .05)), .6))
        if style == 'scales': d = s.map(s.cells(42, 'F1'), .62, .10); up(d, 2.0); put(light, s.math('MULTIPLY', d, .5))
        if style == 'enamel': c = s.map(s.noise(16, 6), .60, .66); put((.03, .025, .025), s.math('MULTIPLY', c, .9)); s.rough = s.math('ADD', s.rough, s.math('MULTIPLY', c, .35)); up(s.math('SUBTRACT', 1.0, c), 1.0)
    m = R.Mat(name, base, dark, metal=metal, rough=rough, worn=worn, wear=wear, grain='metal' if metal > .5 and style != 'enamel' else None, scratch=tuple(c * .7 for c in worn), bump=bump, scale=scale, setup=setup); m.m['kind'] = 'metal' if metal >= .5 else 'stone'; m.m.diffuse_color = (*base, 1); return m.m
iron = lambda: A('worn iron', (.20, .20, .215), (.075, .072, .075), rough=.42, worn=(.62, .62, .64))
bright = lambda: A('bright steel', (.46, .47, .50), (.22, .225, .24), rough=.26, worn=(.85, .86, .88), scale=8)
honed = lambda: A('honed edge', (.70, .71, .74), (.48, .49, .52), rough=.16, worn=(.95, .95, .97), wear=.4, bump=.25)
damask = lambda: A('damascus', (.105, .110, .125), (.060, .063, .073), 'damascus', rough=.30, light=(.30, .31, .345))
black = lambda: A('black steel', (.030, .031, .038), (.012, .012, .015), 'etched', rough=.34, worn=(.42, .43, .47), light=(.085, .088, .105))
bronze = lambda: A('old bronze', (.42, .22, .075), (.14, .065, .022), rough=.33, worn=(.95, .66, .30))
gilt = lambda: A('gilded', (.72, .43, .12), (.26, .13, .035), rough=.25, worn=(1.0, .80, .42))
rusty = lambda: A('rusted iron', (.17, .165, .165), (.07, .062, .058), 'rust', rough=.42, worn=(.55, .52, .50))
green = lambda: A('drowned bronze', (.34, .20, .08), (.12, .07, .03), 'verdigris', rough=.36, worn=(.90, .66, .34))
hide_ = lambda c=(.095, .042, .022): leather(c)
gem_ = lambda n, c: mat(n + ' glass', c, tuple(x * .35 for x in c), 6, .08)

# ------------------------------------------------------------------ shapes
def both_of(o):
    """the vertices of a part and of its light twin"""
    L = list(o.data.vertices); return L + (list(bpy.data.objects[o['lo']].data.vertices) if o.get('lo') else [])
def _grid(k, P, T, u0, u1, nu, nv, m, smooth):
    W = nv + 1; I = lambda s, i, j: s * (nu + 1) * W + i * W + j; vs = []
    for s in (-1, 1):
        for i in range(nu + 1):
            for j in range(W): u = u0 + (u1 - u0) * i / nu; v = j / nv; x, z = P(u, v); vs.append(V((x, s * max(.0005, T(u, v)), z)))
    fs = []
    for i in range(nu):
        for j in range(nv): fs += [(I(0, i, j), I(0, i + 1, j), I(0, i + 1, j + 1), I(0, i, j + 1)), (I(1, i, j + 1), I(1, i + 1, j + 1), I(1, i + 1, j), I(1, i, j))]
    rim = [(i, 0) for i in range(nu + 1)] + [(nu, j) for j in range(1, W)] + [(i, nv) for i in range(nu - 1, -1, -1)] + [(0, j) for j in range(nv - 1, 0, -1)]
    fs += [(I(0, *b), I(0, *a), I(1, *a), I(1, *b)) for a, b in zip(rim, rim[1:] + rim[:1])]; return k.mesh('blade', vs, fs, m, X, smooth)
def slab(k, P, T, cuts, nv=44, smooth=False):
    """a forged plate: P(u,v) -> (x, z), T(u,v) = half its thickness; cuts = [(u0, u1, steps, material)] so an edge can be brighter than the body.
    The game gets its own light twin of the same shape: the triangle saver tears thin blades apart."""
    out = []
    for u0, u1, nu, m in cuts:
        lo = _grid(k, P, T, u0, u1, max(1, round(nu * .55)), max(4, round(nv * .62)), m, True); k.parts.remove(lo); o = _grid(k, P, T, u0, u1, nu, nv, m, smooth); o['lo'] = lo.name; out.append(o)
    return out
def right_way(f):
    """after a recipe: all faces look outwards (a turned part that goes up is inside out)"""
    def g(k):
        x = f(k)
        for o in list(k.parts):
            for q in [o] + ([bpy.data.objects[o['lo']]] if o.get('lo') else []):
                me = q.data; c = sum((v.co for v in me.vertices), V()) / max(1, len(me.vertices))
                if sum((p.center - c).dot(p.normal) * p.area for p in me.polygons) < 0: me.flip_normals()
        return x
    g.__name__ = f.__name__; return g
def fine(k, pts, r, m, n=6): k.high = True; o = Plain.tube(k, [V(p) for p in pts], r, m, X, n); k.high = False; o['wear'] = .45; return o
def on(k, P, T, line, r, m, lift=.0006, sides=(-1, 1)):
    """a line drawn on both faces of a plate; line = [(u, v)]"""
    for s in sides: fine(k, [(P(u, v)[0], s * (T(u, v) + lift), P(u, v)[1]) for u, v in line], r, m)
RUNES = [[(0, 0), (0, 1)], [(0, .9), (.8, .5), (0, .3)], [(0, 1), (.7, .6)], [(.8, 0), (.8, 1)], [(0, .1), (.8, .9)], [(0, .5), (.8, .5)], [(.4, 0), (.4, 1), (.8, .7)], [(0, 0), (.4, .45), (.8, 0)]]
def runes(k, P, T, u, v0, v1, n, m, r=.0011, w=.11, gap=.55):
    g = random.Random(n * 7 + 3); h = (v1 - v0) / n
    for i in range(n):
        for st in g.sample(RUNES, 2 + g.randint(0, 1)): L = [(u - w / 2 + w * a, v0 + h * (i + .5 * (1 - gap) + b * gap)) for a, b in st]; on(k, P, T, [(L[j][0] + (L[j + 1][0] - L[j][0]) * t / 3, L[j][1] + (L[j + 1][1] - L[j][1]) * t / 3) for j in range(len(L) - 1) for t in range(4)], r, m)
def blade(k, z0, L, w, th, body, edge, mid=lambda t: 0.0, tip=.14, fuller=.45, ew=.17, nv=56, left=None, right=None, nick=0, sharp=.72):
    """w(t) half width; left/right(t) add to one side; returns P, T for lines on it"""
    g = random.Random(5); N = [(g.uniform(.12, .9), g.choice((0, 1)), g.uniform(.004, .009)) for _ in range(nick)]
    def P(u, v):
        c = u * 2 - 1; q = max(0.0, (1 - v) / tip) ** sharp if v > 1 - tip else 1.0; h = w(v); e = (left if c < 0 else right); h += e(v) if e else 0
        for at, sd, dp in N:
            if (c > 0) == (sd == 1): h -= dp * max(0, 1 - abs(v - at) / .014) * abs(c) ** 6
        return mid(v) + c * h * q, z0 + L * v
    def T(u, v):
        c = abs(u * 2 - 1); e = 1 - ew * 2; f = th * (1 - .45 * v) * (min(1, max(0.0, (1 - v) / tip) ** .5 + .12) if v > 1 - tip else 1)
        if c > e: return f * (.80 * (1 - (c - e) / (1 - e)) + .03)
        if fuller and v < .82: r = min(1, (.82 - v) / .08); return f * (.80 + .20 * (1 - c / e) - r * fuller * max(0, 1 - (c / (e * .55)) ** 4))
        return f * (.80 + .20 * (1 - c / e))
    slab(k, P, T, [(0, ew, 3, edge), (ew, 1 - ew, 12, body), (1 - ew, 1, 3, edge)], nv); return P, T
def grip(k, z0, z1, r, le, wire=None, waist=.10, turns=None, cross=False):
    """wrapped handle: a soft shape for the game, the windings in the pictures"""
    n = 11; k.lathe([(r * (1 + waist * sin(math.pi * i / (n - 1)) * (1 if i % 2 else .85)), z0 + (z1 - z0) * i / (n - 1)) for i in range(n)], (0, 0, 0), le, X, 16); L = z1 - z0; t = turns or L / .0125; R_ = lambda f: r * (1.02 + waist * sin(math.pi * f)); N = int(t * 14)
    for d in ((1, -1) if cross else (1,)): fine(k, [(cos(d * tau * t * i / N) * R_(i / N), sin(d * tau * t * i / N) * R_(i / N), z0 + L * i / N) for i in range(N + 1)], .0040 if not cross else .0032, le)
    if wire: fine(k, [(cos(tau * t * i / N + 3.1) * R_(i / N) * 1.05, sin(tau * t * i / N + 3.1) * R_(i / N) * 1.05, z0 + L * i / N) for i in range(N + 1)], .0013, wire, 5)
def ferrule(k, z, r, m, h=.014): k.lathe([(r * .9, z - h / 2), (r * 1.22, z - h * .42), (r * 1.30, z - h * .15), (r * 1.14, z), (r * 1.30, z + h * .15), (r * 1.22, z + h * .42), (r * .9, z + h / 2)], (0, 0, 0), m, X, 18)
def stick(k, L, r, m, z0=0.0, sq=(1, 1)): k.tube([(0, 0, z0 + (L - z0) * i / 11) for i in range(12)], [r * (1 + .05 * sin(i * 2.3)) for i in range(12)], m, X, 14)
def gem(k, c, r, h, m, n=6, sq=.7): c = V(c); vs = [c + V((cos(tau * i / n) * r * a, sin(tau * i / n) * r * a * sq, z * h)) for z, a in ((-.45, .72), (.0, 1), (.45, .72)) for i in range(n)] + [c - V((0, 0, h)), c + V((0, 0, h))]; q = 3 * n; return k.mesh('gem', vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(2) for i in range(n)] + [(q, (i + 1) % n, i) for i in range(n)] + [(q + 1, 2 * n + i, 2 * n + (i + 1) % n) for i in range(n)], m, X, False)
def bar(k, pts, rad, m, flat=.7, n=7, up=(0, 1, 0)): return k.tube([V(p) for p in pts], rad, m, X, n, flat=flat, up=V(up), smooth=False)
def rivet(k, c, m, r=.0065): k.high = True; o = Plain.ball(k, V(c), (r, r * .7, r), m, X, seg=12); k.high = False; o['wear'] = .7
def pommel(k, z, r, m, core=None):
    k.lathe([(.004, z - r * .75), (r * .62, z - r * .70), (r * .92, z - r * .35), (r, z), (r * .90, z + r * .38), (r * .55, z + r * .75), (r * .45, z + r)], (0, 0, 0), m, X, 22, sq=(1, .72))
    if core: [k.ball((0, s * r * .66, z), (r * .45, r * .22, r * .45), core, X, seg=14) for s in (1, -1)]; [k.ring((0, s * r * .70, z), r * .50, .0025, m, X, 'Y', 20) for s in (1, -1)]
def wider(k, n0, f, z=-9, fy=None):
    """the head of a long weapon must be read from far away: everything made since n0 gets wider"""
    for o in k.parts[n0:]:
        for v in both_of(o):
            if v.co.z > z: v.co.x *= f; v.co.y *= fy or f
S_ = lambda a, b, x: (lambda q: q * q * (3 - 2 * q))(max(0, min(1, (x - a) / (b - a))))
bump_ = lambda x, c, w: math.exp(-((x - c) / w) ** 2)

# ------------------------------------------------------------------ the 13 of the classes
def weapon_sword(k):      # common: a broad soldier's blade, nicked and scratched
    st, ed, ir, le = bright(), honed(), iron(), hide_(); P, T = blade(k, .200, .862, lambda t: .043 - .013 * t + .010 * bump_(t, 0, .06), .0098, st, ed, nick=6, tip=.17); pommel(k, .000, .029, ir); grip(k, .030, .168, .0150, le); ferrule(k, .030, .0150, ir); ferrule(k, .170, .0150, ir)
    bar(k, [(x * .135, 0, .186 + .030 * abs(x) ** 2.2) for x in [i / 8 - 1 for i in range(17)]], [.0115 + .0075 * abs(i / 8 - 1) ** 3 for i in range(17)], ir, .8); k.box((0, 0, .190), (.062, .038, .040), ir, X, bevel=.008); [k.box((s * .136, 0, .216), (.024, .026, .030), ir, X, (0, s * 20, 0), .006) for s in (1, -1)]
    slab(k, lambda u, v: ((u * 2 - 1) * .030 * (1 - v ** 2 * .75), .205 + .085 * v), lambda u, v: .0125, [(0, 1, 4, ir)], 8); on(k, P, T, [(.5, .12 + .60 * i / 20) for i in range(21)], .0010, ir)
def weapon_greatsword(k):      # rare: folded steel, two lugs, gold and writing
    st, ed, g, le, ru = damask(), honed(), gilt(), hide_((.035, .030, .042)), gem_('ruby', (.42, .012, .02)); z0 = .312
    lug = lambda t: .052 * max(0, 1 - abs(t - .115) / .035) ** .8; P, T = blade(k, z0, 1.120, lambda t: .052 + .022 * S_(.10, .22, t) - .020 * t - .012 * bump_(t, .055, .04), .0118, st, ed, left=lug, right=lug, nv=80, tip=.13, ew=.15); runes(k, P, T, .5, .20, .72, 11, g, .0013, .15)
    [on(k, P, T, [(u, .17 + .60 * i / 24) for i in range(25)], .0012, g) for u in (.33, .67)]; pommel(k, .002, .034, g, ru); grip(k, .034, .268, .0150, le, g); [ferrule(k, z, .0152, g) for z in (.034, .150, .270)]
    for s in (1, -1): bar(k, [(s * .010, 0, .292), (s * .075, 0, .286), (s * .140, 0, .300), (s * .190, 0, .335), (s * .200, 0, .385)], [.019, .016, .0135, .011, .002], st, .8); k.spike((s * .150, 0, .300), (s * .215, 0, .270), .0095, st, X, n=8); k.ring((s * .045, 0, .315), .020, .0045, g, X, 'Y', 20); [rivet(k, (s * x, y * .014, .290 + .10 * max(0, x - .08)), g, .006) for x in (.06, .10, .14) for y in (1, -1)]
    k.box((0, 0, .298), (.078, .048, .060), g, X, bevel=.012); [k.ball((0, s * .023, .298), (.018, .010, .022), ru, X, seg=16) for s in (1, -1)]
def weapon_flame(k):      # rare: a black wave blade with a hot seam
    st, ed, g, le, hot = black(), honed(), bronze(), hide_((.13, .022, .018)), glow((1, .30, .03), 7, 'Glow ember'); z0 = .222; wv = lambda t: .0115 * sin(t * 25) * (1 - .5 * t); P, T = blade(k, z0, .950, lambda t: .047 - .012 * t + .016 * bump_(t, .05, .05), .0105, st, ed, left=lambda t: -wv(t), right=wv, mid=lambda t: .006 * sin(t * 12.5), tip=.20, fuller=.62, nv=54)
    crack = lambda t: .5 + .055 * sin(t * 41) * (1 - t) + .035 * sin(t * 97); slab(k, lambda u, v: (P(crack(v * .72 + .06) + (u - .5) * (.10 * (1 - v) + .012), v * .72 + .06)), lambda u, v: T(.5, v * .72 + .06) + .0022, [(0, 1, 2, hot)], 60)
    pommel(k, .002, .027, g, gem_('coal', (.05, .02, .02))); grip(k, .030, .186, .0148, le, g); [ferrule(k, z, .0150, g) for z in (.030, .188)]
    for s in (1, -1): [k.spike((s * .018, 0, .205), (s * x, 0, z), r, m_, X, bend=(0, 0, b), n=9) for x, z, r, b, m_ in ((.150, .275, .0155, -.030, st), (.095, .165, .0120, .014, st), (.075, .290, .0090, -.012, g))]
    k.box((0, 0, .208), (.062, .042, .046), g, X, bevel=.010); [k.spike((s * .022, y * .012, .215), (s * .012, y * .012, .300), .009, g, X, n=7) for s in (1, -1) for y in (1, -1)]
def weapon_curved(k):      # uncommon: a heavy sabre that widens to a clipped tip
    st, ed, g, le = damask(), honed(), bronze(), hide_((.022, .070, .070)); z0 = .192; mid = lambda t: .125 * t * t - .020 * sin(t * math.pi); P, T = blade(k, z0, .800, lambda t: .034 + .022 * S_(.45, .80, t), .0100, st, ed, mid=mid, left=lambda t: .012 * bump_(t, .74, .03) - .014 * S_(.78, 1, t), tip=.20, fuller=.5, nv=64, ew=.16)
    [on(k, P, T, [(.30 + .13 * sin(tau * i / 12 + j) + .20 * 0 + .10, .08 + .055 * j + .030 * i / 12) for i in range(13)], .0011, g) for j in range(9)]; pommel(k, .000, .026, g); k.spike((0, 0, .004), (-.040, 0, -.018), .015, g, X, n=9); grip(k, .028, .160, .0148, le, g, cross=True); [ferrule(k, z, .0150, g) for z in (.028, .162)]
    bar(k, [(-.085, 0, .160), (-.050, 0, .182), (0, 0, .180), (.055, 0, .180), (.092, 0, .150), (.088, 0, .085), (.055, 0, .025), (.012, 0, .002)], [.004, .011, .015, .013, .011, .009, .0085, .007], g, .75); k.ball((-.090, 0, .154), .013, g, X, seg=14); k.box((0, 0, .184), (.054, .036, .034), g, X, bevel=.009)
def weapon_katana(k):      # rare: a slim blade, dark back and a wave line at the edge
    st, ed, ir, g = black(), honed(), iron(), gilt(); le, ray = hide_((.012, .012, .020)), mat('ray skin', (.55, .52, .45), (.30, .27, .22), 30, .6); z0 = .272; mid = lambda t: -.075 * t * t; hw = lambda t: .0275 - .005 * t
    P = lambda u, v: (mid(v) + (u * 2 - 1) * hw(v) * (1 if v < .93 else 1) - (0 if v < .93 else (v - .93) / .07 * hw(v) * (1 - u) * -2), z0 + .92 * v); T = lambda u, v: .0088 * (1 - .35 * v) * (max(.03, min(1, (1 - u) / .62)) if u > .38 else .80 + .2 * u / .38) * (1 if v < .95 else max(.1, (1 - v) / .05) ** .5)
    ham = lambda v: .66 + .035 * sin(v * 60) + .02 * sin(v * 143); P2 = lambda u, v: P(u * ham(v) if u <= 1 else ham(v) + (u - 1) * (1 - ham(v)), v); T2 = lambda u, v: T(u * ham(v) if u <= 1 else ham(v) + (u - 1) * (1 - ham(v)), v); slab(k, P2, T2, [(0, 1, 6, st), (1, 2, 4, ed)], 90)
    on(k, P, T, [(.22, .03 + .62 * i / 20) for i in range(21)], .0016, ir); grip(k, .022, .238, .0142, ray, waist=.04, turns=1); k.high = True
    for d in (1, -1):
        for ph in (0, math.pi): fine(k, [(cos(d * i * .28 + ph) * .0172, sin(d * i * .28 + ph) * .0172, .030 + .200 * i / 150) for i in range(151)], .0042, le)
    k.lathe([(.010, -.010), (.0175, -.006), (.0195, .012), (.0180, .026)], (0, 0, 0), ir, X, 20); ferrule(k, .240, .0150, g); k.lathe([(.012, .249), (.050, .250), (.054, .254), (.054, .259), (.050, .263), (.012, .264)], (0, 0, 0), ir, X, 40, sq=(1, .82)); k.ring((0, 0, .2565), .0535, .0042, g, X, 'Z', 40, sq=(1, .82)); [k.spike((s * .040, 0, .258), (s * .085, 0, .285), .0085, ir, X, bend=(0, 0, -.008), n=7) for s in (1, -1)]; k.lathe([(.024, .263), (.026, .270), (.023, .292)], (0, 0, 0), g, X, 16, sq=(1, .45))
def moon(k, side, z, x0, reach, root, horn, th, body, edge, up_=1.0, down=1.0, hook=.0, nv=40, pierce=None):
    """an axe blade: root = half height at the socket, horn = half height at the edge; up_/down stretch one horn"""
    def P(u, v):
        c = v * 2 - 1; h = root + (horn - root) * u ** 1.55; h *= up_ if c > 0 else down; return side * (x0 + (reach - x0) * (u - .34 * u * abs(c) ** 2.2) - hook * u * max(0, -c) ** 2), z + c * h
    def T(u, v): return th * (.95 - .35 * S_(.12, .45, u) if u < .78 else .60 * (1 - (u - .78) / .22) + .02) * (1 - .25 * abs(v * 2 - 1) ** 3)
    slab(k, P, T, [(0, .78, 12, body), (.78, 1, 3, edge)], nv); return P, T
def weapon_axe(k):
    w, le, st, ed, ir, g = objects.wood((.15, .085, .045)), hide_(), damask(), honed(), iron(), bronze(); stick(k, .95, .0165, w); grip(k, .045, .345, .0168, le, g); [ferrule(k, z, .0170, ir) for z in (.045, .347, .56)]; k.lathe([(.004, -.006), (.024, -.004), (.028, .012), (.022, .030), (.015, .034)], (0, 0, 0), ir, X, 18)
    P, T = moon(k, 1, .770, .016, .330, .060, .215, .0235, st, ed, .95, 1.15, .02); [on(k, P, T, [(u, .16 + .68 * i / 24) for i in range(25)], r, g) for u, r in ((.70, .0022), (.655, .0012))]; runes(k, lambda u, v: P(v, u), lambda u, v: T(v, u), .5, .22, .60, 4, g, .0016, .30)
    Q, T3 = moon(k, -1, .775, .016, .205, .050, .115, .0220, st, ed, 1.0, 1.35, .03, 28); on(k, Q, T3, [(.70, .16 + .68 * i / 18) for i in range(19)], .0018, g); k.lathe([(.022, .650), (.034, .668), (.030, .690), (.038, .720), (.038, .826), (.030, .850), (.034, .872), (.022, .888)], (0, 0, 0), ir, X, 20); [k.ring((0, 0, z), .037, .0060, g, X) for z in (.700, .846)]
    k.spike((0, 0, .885), (0, 0, 1.030), .023, ir, X, n=6); [k.box((0, y * .0175, .600), (.018, .007, .130), ir, X, bevel=.003) for y in (1, -1)]; [rivet(k, (0, y * .023, z), g, .006) for y in (1, -1) for z in (.555, .60, .645)]; [rivet(k, (x, y * .024, .770 + z), g, .008) for y in (1, -1) for x in (.062, -.056) for z in (.03, -.03)]
def weapon_club(k):      # an iron mace with eight cruel flanges
    w, le, st, ed, ir, g = objects.wood((.16, .09, .045)), hide_(), rusty(), honed(), iron(), bronze(); stick(k, .62, .0185, w); grip(k, .040, .365, .0190, le); [ferrule(k, z, .0190, ir) for z in (.040, .200, .367, .46)]; k.lathe([(.004, -.022), (.024, -.018), (.031, .0), (.024, .020), (.018, .026)], (0, 0, 0), ir, X, 18)
    k.lathe([(.022, .50), (.040, .515), (.030, .545), (.034, .575), (.040, .66), (.040, .74), (.034, .82), (.030, .855), (.036, .870), (.020, .888)], (0, 0, 0), ir, X, 24); k.spike((0, 0, .880), (0, 0, .940), .021, ir, X, n=6)
    for i in range(6):
        a = tau * i / 6; n0 = len(k.parts); r1 = .158; P = lambda u, v: (.030 + (r1 - .030) * u * (.30 + .70 * max(0, 1 - abs(v - .62) / .40) ** .75 + .16 * bump_(v, .05, .10)), .560 + .275 * v + .030 * u); T = lambda u, v: .0150 * (1 - .80 * u); slab(k, P, T, [(0, .74, 4, st), (.74, 1, 2, ed)], 24)
        for o in k.parts[n0:]:
            for vv in both_of(o): x, y = vv.co.x, vv.co.y; vv.co.x, vv.co.y = x * cos(a) - y * sin(a), x * sin(a) + y * cos(a)
    [k.ring((0, 0, z), r, .0065, g, X) for z, r in ((.548, .040), (.842, .040))]
def weapon_dagger(k):
    st, ed, g, le, ru = damask(), honed(), gilt(), hide_((.075, .018, .016)), gem_('ruby', (.42, .012, .02)); z0 = .208; saw = lambda t: (.0075 * (1 - (t * 11) % 1) if .10 < t < .46 else 0); P, T = blade(k, z0, .517, lambda t: .035 + .010 * bump_(t, .55, .20) - .012 * t, .0098, st, ed, left=saw, mid=lambda t: .012 * sin(t * 4.2), tip=.30, fuller=.5, nv=64)
    [on(k, P, T, [(.5 + s * .13 * sin(i / 16 * math.pi), .08 + .42 * i / 16) for i in range(17)], .0011, g) for s in (1, -1)]; pommel(k, .000, .023, g, ru); grip(k, .026, .164, .0138, le, g); [ferrule(k, z, .0140, g) for z in (.026, .166)]
    for s in (1, -1): k.spike((s * .012, 0, .188), (s * .112, 0, .188 + s * .062), .0145, g, X, bend=(0, 0, -s * .018), n=9); k.spike((s * .030, 0, .190), (s * .062, 0, .150), .008, g, X, n=7)
    k.box((0, 0, .190), (.050, .036, .040), g, X, bevel=.010); [k.ball((0, y * .017, .190), (.013, .008, .016), ru, X, seg=14) for y in (1, -1)]
def weapon_spear(k):      # a winged war spear: long leaf blade, two hooks, red tassel
    w, le, st, ed, ir, g = objects.wood((.14, .08, .042)), hide_(), damask(), honed(), iron(), gilt(); stick(k, 1.56, .0158, w); grip(k, .46, 1.12, .0160, le, None, .04); [ferrule(k, z, .0162, g) for z in (.46, .79, 1.12, 1.30)]; k.spike((0, 0, .050), (0, 0, -.004), .018, ir, X, n=6); k.lathe([(.016, .045), (.025, .055), (.022, .10), (.016, .12)], (0, 0, 0), ir, X, 16)
    n0 = len(k.parts); P, T = blade(k, 1.620, .370, lambda t: .026 + .040 * sin(min(1, t * 1.5) * math.pi) ** .9 * (1 - t * .3) + .008 * (1 - t), .0135, st, ed, tip=.42, fuller=.0, nv=48, sharp=.9); on(k, P, T, [(.5, .02 + .85 * i / 20) for i in range(21)], .0042, st); [on(k, P, T, [(.5 + s * (.05 + .22 * sin(math.pi * i / 18)), .10 + .55 * i / 18) for i in range(19)], .0014, g) for s in (1, -1)]
    for s in (1, -1): slab(k, lambda u, v: (s * (.014 + .118 * v), 1.585 + .075 * v ** 1.7 + (u - .5) * (.050 * (1 - v) ** .8 + .002)), lambda u, v: .0105 * (1 - .6 * v) * (.35 + .65 * min(1, u * 3)), [(0, .30, 2, ed), (.30, 1, 4, st)], 18); k.spike((s * .055, 0, 1.590), (s * .080, 0, 1.520), .0095, st, X, bend=(s * .012, 0, 0), n=7)
    k.lathe([(.017, 1.44), (.027, 1.455), (.024, 1.48), (.027, 1.56), (.034, 1.585), (.030, 1.615), (.022, 1.645)], (0, 0, 0), g, X, 20); [rivet(k, (0, y * .027, z), ir, .006) for y in (1, -1) for z in (1.50, 1.54)]; red = cloth((.30, .018, .018)); [k.tube([V((cos(a) * .024, sin(a) * .024, 1.455)), V((cos(a) * .048, sin(a) * .048, 1.40)), V((cos(a) * .042, sin(a) * .042, 1.29 + .025 * (i % 3)))], [.006, .010, .003], red, X, 6) for i, a in enumerate([j * tau / 14 for j in range(14)])]; wider(k, n0, 1.35, 1.44, 1.2)
def weapon_hammer(k):      # a siege hammer: a block with stepped faces, a crown of studs, gold bands with writing
    w, le, st, ir, g = objects.wood((.13, .075, .04)), hide_(), black(), iron(), gilt(); stick(k, .74, .0175, w); grip(k, .045, .330, .0178, le, g); [ferrule(k, z, .0180, ir) for z in (.045, .332, .56)]; k.lathe([(.004, -.006), (.026, -.004), (.031, .014), (.024, .034), (.016, .038)], (0, 0, 0), ir, X, 18)
    k.box((0, 0, .800), (.250, .128, .140), st, X, bevel=.020)
    for s in (1, -1):
        k.box((s * .105, 0, .800), (.030, .146, .158), g, X, bevel=.006); k.box((s * .152, 0, .800), (.062, .160, .176), ir, X, bevel=.016); k.box((s * .188, 0, .800), (.018, .128, .144), ir, X, bevel=.006)
        for y in (-.036, .036):
            for z in (-.042, .0, .042): k.spike((s * .192, y, .800 + z), (s * .212, y, .800 + z), .0165, ir, X, n=4)
        for t in range(4): a = math.pi / 4 + t * math.pi / 2; rivet(k, (s * .105, cos(a) * .10, .8 + sin(a) * .105), ir, .009)
    F = lambda u, v: ((v - .5) * .18, .800 + (u - .5) * .13); runes(k, F, lambda u, v: .0643, .5, .04, .96, 4, g, .0022, .46); k.lathe([(.022, .640), (.036, .655), (.030, .680), (.038, .728)], (0, 0, 0), g, X, 20); k.lathe([(.040, .868), (.044, .880), (.030, .892), (.026, .900)], (0, 0, 0), g, X, 20); k.spike((0, 0, .890), (0, 0, .990), .026, ir, X, n=6); [k.box((0, y * .019, .600), (.020, .008, .120), ir, X, bevel=.003) for y in (1, -1)]
def weapon_staff(k):      # a grown staff: roots that hold a shard of light
    w, le, g, li = objects.wood((.12, .070, .045)), hide_((.060, .030, .085)), gilt(), glow((.52, .32, 1), 6, 'Glow shard'); k.tube([(0, 0, 0), (.010, 0, .25), (-.008, .004, .55), (.008, 0, .95), (-.004, .003, 1.22), (0, 0, 1.40)], [.017, .0175, .0175, .019, .022, .032], w, X, 14); grip(k, .44, .84, .0190, le, g, .04); [ferrule(k, z, .0195, g, .018) for z in (.44, .84, 1.06, 1.33)]; k.lathe([(.004, -.004), (.021, .0), (.026, .03), (.019, .07)], (0, 0, 0), g, X, 16)
    for j in range(3): fine(k, [(cos(i * .16 + j * 2.1) * .024, sin(i * .16 + j * 2.1) * .024, .86 + .46 * i / 60) for i in range(61)], .0060 - j * .001, w)
    n0 = len(k.parts)
    for i in range(5): a = i * tau / 5 + .3; q = 1 if i % 2 else .86; f = lambda r, z, da: V((cos(a + da) * r, sin(a + da) * r, 1.36 + (z - 1.36) * q)); k.tube([f(.018, 1.36, 0), f(.072, 1.43, .25), f(.105, 1.54, .45), f(.080, 1.65, .62), f(.034, 1.720, .70)], [.018, .0165, .0135, .0095, .003], w, X, 10); k.spike(f(.098, 1.50, .40), f(.150, 1.545, .42), .0095, w, X, n=6)
    gem(k, (0, 0, 1.555), .048, .112, li, 6, 1); [gem(k, (cos(a) * .046, sin(a) * .046, 1.465), .016, .046, li, 5, 1) for a in (.9, 3.0, 5.1)]; wider(k, n0, 1.4)
def weapon_shield1(k):      # planks under iron: round, hacked
    w, st, ir, le = objects.wood((.19, .105, .05)), rusty(), iron(), hide_(); _disc(k, .47, .085, .028, w); gap = mat('gap', (.03, .018, .012), (.012, .008, .005), 9); dome = lambda x, z: -.085 * (1 - min(1, (x * x + z * z) / .2209)); q = lambda x, z, l=.003: (x, dome(x, z) - l, .5 + z)
    for x in (-.33, -.22, -.11, 0, .11, .22, .33): h = (.45 ** 2 - x * x) ** .5; fine(k, [q(x, -h + 2 * h * i / 20, .0) for i in range(21)], .0035, gap)
    for a, b, c, d in ((-.30, .30, -.05, .14), (.08, -.16, .33, -.28), (.16, .36, .34, .16), (-.38, -.12, -.20, -.24)): fine(k, [q(a + (c - a) * i / 10, b + (d - b) * i / 10, -.001) for i in range(11)], [.0065 * sin(math.pi * (i + .5) / 11) + .0008 for i in range(11)], gap)
    k.ring((0, -.004, .5), .468, .024, ir, X, axis='Y', n=60); k.ball((0, -.082, .5), (.125, .082, .125), ir, X, seg=34); k.spike((0, -.150, .5), (0, -.215, .5), .030, ir, X, n=6); k.ring((0, -.078, .5), .134, .014, st, X, axis='Y', n=36); [rivet(k, (cos(a) * .468, -.026, .5 + sin(a) * .468), st, .013) for a in [tau * i / 20 for i in range(20)]]
    for i in range(6): a = tau * i / 6 + .52; bar(k, [q(cos(a) * r, sin(a) * r, .010) for r in (.14, .22, .30, .38, .455)], [.030, .021, .018, .020, .030], st, .38, 7); [rivet(k, q(cos(a) * r, sin(a) * r, .020), ir, .010) for r in (.17, .27, .37, .43)]
    k.tube([V((-.16, .02, .5)), V((0, .075, .5)), V((.16, .02, .5))], .016, le, X, 10)
def _kite(a): s, c = sin(a), cos(a); return (1.0 if s >= 0 else 1 + .42 * (-s) ** 3) * (.80 + .20 * abs(s) if s < .3 else min(1.05, .82 / max(.60, abs(c)) if abs(c) > .72 else .93 / max(.7, s))) * .92
def weapon_shield2(k):      # a tower of the vigil: steel, gold and the candle with its rays
    st, dk, g, ru, le, wx = damask(), black(), gilt(), gem_('ruby', (.42, .012, .02)), hide_(), mat('bone candle', (.62, .54, .40), (.35, .27, .18), 12, .5); out = lambda a: _kite(a) * (1 + .10 * bump_(abs(cos(a)), 1, .10) * (sin(a) > -.2)); cy = .56; _disc(k, .47, .100, .024, dk, 96, 12, out, cy); rad = lambda a: .47 * out(a)
    def q(x, z, l=.004): a = math.atan2(z, x); u = min(1, math.hypot(x, z) / max(.01, rad(a))); return (x, -.100 * (1 - u * u) - l, cy + z)
    edge_ = lambda f, l: [q(cos(a) * rad(a) * f, sin(a) * rad(a) * f, l) for a in [tau * i / 96 for i in range(97)]]; Plain.tube(k, [V(p) for p in edge_(.99, .002)], .0215, st, X, 10); Plain.tube(k, [V(p) for p in edge_(.93, .006)], .0060, g, X, 8); fine(k, edge_(.70, .002), .0040, g); fine(k, edge_(.66, .002), .0022, g)
    [rivet(k, q(cos(a) * rad(a) * .985, sin(a) * rad(a) * .985, .021), g, .011) for a in [tau * i / 28 for i in range(28)]]; k.tube([V(q(0, -.17 + .30 * i / 5, .012)) for i in range(6)], [.046, .040, .038, .038, .036, .030], wx, X, 14, flat=.6, up=V((1, 0, 0))); k.ball(q(0, .155, .022), (.024, .016, .046), g, X, seg=18); k.spike(q(0, .18, .022), q(.006, .245, .016), .015, g, X, n=9)
    for i in range(13): a = math.radians(-12 + 17 * i); r0, r1 = .19, (.36 if i % 2 == 0 else .29); k.spike(q(cos(a) * r0 * .8, .10 + sin(a) * r0, .004), q(cos(a) * r1 * .8, .10 + sin(a) * r1, .004), .0125, g, X, n=7)
    bar(k, [q(-.16 + .32 * i / 8, -.19 - .02 * sin(math.pi * i / 8), .012) for i in range(9)], [.010 + .012 * sin(math.pi * i / 8) for i in range(9)], g, .5, 7); k.ball(q(0, -.235, .012), (.030, .020, .038), ru, X, seg=18); k.ring(q(0, -.235, .012), .036, .0055, g, X, 'Y', 24); [k.ball(q(s * .25, .0, .008), (.016, .012, .016), ru, X, seg=14) for s in (1, -1)]
    [k.spike(q(s * .30, .355, 0), q(s * .375, .455, 0), .026, st, X, n=8) for s in (1, -1)]; k.tube([V((-.16, .02, .56)), V((0, .075, .56)), V((.16, .02, .56))], .016, le, X, 10)

# ------------------------------------------------------------------ the legendary ones: own outline, one light
def weapon_lg_wick(k):      # sword: a candle of steel; wax runs over the guard, the wick burns inside the blade
    st, ed, g, le, wx, hot = black(), honed(), gilt(), hide_((.055, .035, .022)), mat('candle wax', (.70, .60, .43), (.45, .33, .19), 10, .38), glow((1, .50, .10), 8, 'Glow wick'); z0 = .215
    P, T = blade(k, z0, .850, lambda t: .050 - .006 * t + .020 * bump_(t, .90, .10) + .008 * bump_(t, .03, .05), .0118, st, ed, tip=.21, fuller=.0, nv=84, left=lambda t: .020 * bump_(t, .70, .030), right=lambda t: .020 * bump_(t, .60, .030), mid=lambda t: .006 * sin(t * 7))
    slab(k, lambda u, v: P(.5 + (u - .5) * .20 * (1 - .75 * v), .02 + .74 * v), lambda u, v: T(.5, .02 + .74 * v) + .0016, [(0, 1, 2, hot)], 30); [on(k, P, T, [(.5 + s * (.145 - .07 * i / 30), .02 + .76 * i / 30) for i in range(31)], .0028, g) for s in (1, -1)]
    for j, v in enumerate((.12, .24, .36, .48, .60)): bar(k, [(P(.5 + s, v)[0], y * (T(.5, v) + .0025), P(.5, v)[1] + .010 * (1 - abs(s) / .13)) for y in (1,) for s in (-.13, -.05, .05, .13)], .0038, g, 1); bar(k, [(P(.5 + s, v)[0], -(T(.5, v) + .0025), P(.5, v)[1] + .010 * (1 - abs(s) / .13)) for s in (-.13, -.05, .05, .13)], .0038, g, 1)
    k.lathe([(.016, .172), (.040, .178), (.062, .192), (.070, .208), (.066, .216), (.050, .206), (.020, .198)], (0, 0, 0), g, X, 26, sq=(1, .62)); k.ball((0, 0, .214), (.058, .036, .018), wx, X, seg=26)
    for s in (1, -1): bar(k, [(s * .045, 0, .196), (s * .095, 0, .180), (s * .145, 0, .196), (s * .160, 0, .245), (s * .145, 0, .285)], [.014, .0125, .0115, .010, .012], g, .85); k.lathe([(.008, .0), (.018, .004), (.020, .012), (.015, .014)], (s * .145, 0, .280), g, X, 16); k.tube([V((s * .145, 0, .288)), V((s * .145, 0, .335 + .012 * s))], .0115, wx, X, 12); k.ball((s * .145, 0, .352 + .012 * s), (.0065, .0065, .015), hot, X, seg=10)
    for i in range(11): a = tau * i / 11 + .2; L = .02 + .035 * k.rnd.random(); p = V((cos(a) * .064, sin(a) * .040, .212)); k.tube([p, p - V((0, 0, L * .5)), p - V((0, 0, L))], [.0085, .0055, .0070], wx, X, 8)
    pommel(k, .000, .026, g, wx); grip(k, .028, .162, .0150, le, g); [ferrule(k, z, .0152, g) for z in (.028, .164)]
def weapon_lg_ninth(k):      # sword: the Ninth Messenger's sickle word, a scythe blade as a sword, one cold eye
    st, ed, sv, le, eye = black(), honed(), A('grave silver', (.46, .49, .56), (.16, .18, .22), rough=.28, worn=(.92, .95, 1)), hide_((.020, .022, .035)), glow((.30, .72, 1), 7, 'Glow eye'); z0 = .205; mid = lambda t: -.055 * sin(t * math.pi) + .265 * t ** 2.6
    def saw(t): return .011 * (1 - (t * 9) % 1) if .22 < t < .72 else 0
    P, T = blade(k, z0, .860, lambda t: .036 + .026 * bump_(t, .55, .28) - .010 * t, .0112, st, ed, mid=mid, left=saw, tip=.36, fuller=.35, nv=96, sharp=.85, ew=.18); runes(k, P, T, .46, .16, .62, 9, sv, .0013, .20); on(k, P, T, [(.80, .05 + .70 * i / 30) for i in range(31)], .0020, sv)
    for t, r in ((.02, .055), (.08, .040)): k.spike((P(.1, t)[0], 0, P(.1, t)[1]), (P(0, t)[0] - r, 0, P(0, t)[1] + .070), .0125, st, X, bend=(-.010, 0, 0), n=8)
    for s in (1, -1):      # folded wings as a guard
        for j in range(4): k.spike((s * .016, 0, .186 + j * .004), (s * (.165 - j * .030), 0, .150 + j * .044), .0135 - j * .0015, sv if j % 2 else st, X, bend=(0, 0, .022), n=8)
        [k.ball((0, s * .0175, .196), (.020, .008, .014), eye, X, seg=16) for _ in (0,)]; k.ring((0, s * .019, .196), .0215, .0042, sv, X, 'Y', 24, sq=(1.05, .75))
    k.box((0, 0, .194), (.058, .036, .050), st, X, bevel=.012); grip(k, .036, .160, .0148, le, sv, cross=True); [ferrule(k, z, .0150, sv) for z in (.036, .162)]; k.tube([V((0, 0, .034)), V((.004, 0, .012)), V((.024, 0, -.006)), V((.046, 0, .008))], [.014, .013, .009, .002], st, X, 9); k.ball((0, 0, .030), .018, sv, X, seg=16)
def weapon_lg_wyrm(k):      # greatsword: the spine of a dragon with fire between the bones
    bo, ed, st, g, le, hot = mat('dragon bone', (.34, .26, .19), (.12, .075, .050), 14, .55), honed(), black(), bronze(), hide_((.085, .020, .016)), glow((1, .24, .02), 9, 'Glow ember'); z0 = .322
    def tooth(o): return lambda t: .026 * (((t * 8 + o) % 1)) ** 1.6 * (1 - .4 * t) if t < .86 else 0
    P, T = blade(k, z0, 1.110, lambda t: .062 - .010 * t, .0135, st, ed, left=tooth(0), right=tooth(.5), nv=104, tip=.15, fuller=.55, ew=.14); cr = lambda t: .5 + .05 * sin(t * 50) * (1 - t) + .03 * sin(t * 121); slab(k, lambda u, v: P(cr(.03 + .86 * v) + (u - .5) * (.16 * (1 - .8 * v)), .03 + .86 * v), lambda u, v: T(.5, .03 + .86 * v) + .0015, [(0, 1, 2, hot)], 70)
    for j in range(11):      # vertebrae over the glowing seam
        v = .045 + j * .076; c = P(.5, v); q = 1 - .45 * v; [k.ball((c[0], s * (T(.5, v) + .003), c[1]), (.024 * q, .012 * q, .021 * q), bo, X, seg=10) for s in (1, -1)]; [k.spike((c[0] + s * .012, y * (T(.5, v) + .004), c[1]), (c[0] + s * .052 * q, y * (T(.3, v) + .002), c[1] + .034), .0100 * q, bo, X, bend=(0, y * .004, -.004), n=7) for s in (1, -1) for y in (1, -1)]
    for s in (1, -1): [k.spike((s * .020, 0, z), (s * x, 0, z1), r, bo, X, bend=(0, 0, b), n=10) for z, x, z1, r, b in ((.300, .215, .410, .024, -.060), (.296, .150, .235, .017, .020), (.312, .110, .425, .014, -.020))]
    k.ball((0, 0, .300), (.050, .036, .040), bo, X, seg=24); [k.ball((s * .020, y * .031, .306), (.0095, .006, .0065), hot, X, seg=10) for s in (1, -1) for y in (1, -1)]; [k.spike((s * .011, y * .034, .282), (s * .013, y * .036, .252), .0065, ed, X, n=6) for s in (1, -1) for y in (1, -1)]
    grip(k, .040, .262, .0150, le, g); [ferrule(k, z, .0152, g) for z in (.040, .150, .264)]; [k.spike((0, 0, .030), (x, y, -.012), .012, bo, X, bend=(x * .5, y * .5, 0), n=8) for x, y in ((.034, 0), (-.034, 0), (0, .026), (0, -.026))]; k.ball((0, 0, .008), .016, hot, X, seg=14)
def wheel(k, c, r, m, rim, spokes=8, t=.012, hub=.024):
    c = V(c); k.ring(c, r, t, m, X, 'Y', 44); k.ring(c + V((0, -t * .8, 0)), r * .93, t * .35, rim, X, 'Y', 44); k.ring(c + V((0, t * .8, 0)), r * .93, t * .35, rim, X, 'Y', 44); [bar(k, [c + V((cos(a) * hub * .8, 0, sin(a) * hub * .8)), c + V((cos(a) * r * .5, 0, sin(a) * r * .5)), c + V((cos(a) * r, 0, sin(a) * r))], [.010, .0065, .009], m, .8, 6) for a in [tau * i / spokes + .2 for i in range(spokes)]]; [k.ball(c + V((0, s * t * .8, 0)), (hub, t * 1.2, hub), rim, X, seg=20) for s in (1, -1)]
def weapon_lg_eventide(k):      # axe: made of the night train: driving wheel, rod, red paint, firebox
    st, ed, red, br, ir, w, hot = black(), honed(), A('red enamel', (.32, .018, .014), (.13, .008, .008), 'enamel', .55, .30, (.70, .45, .30)), gilt(), iron(), objects.wood((.10, .055, .032)), glow((1, .38, .06), 8, 'Glow firebox'); le = hide_((.045, .028, .020)); stick(k, .66, .0170, ir); grip(k, .045, .345, .0170, le, br); [ferrule(k, z, .0172, br) for z in (.045, .347, .46, .60)]; k.lathe([(.004, -.006), (.022, -.004), (.030, .008), (.030, .022), (.020, .030)], (0, 0, 0), br, X, 6)
    P, T = moon(k, 1, .770, .085, .345, .105, .230, .0215, red, ed, 1.0, 1.10, .02, 48); [on(k, P, T, [(u, .06 + .88 * i / 30) for i in range(31)], r, br) for u, r in ((.74, .0030), (.66, .0013))]; [on(k, P, T, [(.10 + .56 * i / 8, v) for i in range(9)], .0022, br) for v in (.10, .90)]
    wheel(k, (0, 0, .770), .098, st, br, 10, .0165, .030); [k.ball((0, s * .016, .770), (.016, .010, .016), hot, X, seg=16) for s in (1, -1)]; bar(k, [(.062, -.022, .815), (.0, -.024, .640), (-.004, -.022, .520)], [.0125, .010, .0125], ir, .6); bar(k, [(-.062, .022, .725), (.0, .024, .600), (.004, .022, .520)], [.0125, .010, .0125], ir, .6)
    k.lathe([(.030, -.150), (.036, -.146), (.036, -.090), (.042, -.086), (.042, -.070)], (0, 0, 0), ir, X, 6)['turn'] = 1; o = k.parts[-1]
    for vv in o.data.vertices: x, y, z = vv.co; vv.co = (z, y, .770 + x)
    k.lathe([(.060, .0), (.064, .012), (.050, .020), (.048, .046), (.030, .050)], (0, 0, 0), br, X, 26); o = k.parts[-1]
    for vv in o.data.vertices: x, y, z = vv.co; vv.co = (-.145 - z, y, .770 + x)
    k.spike((-.190, 0, .770), (-.262, 0, .770), .026, ir, X, n=6); k.lathe([(.020, .860), (.030, .868), (.024, .888), (.022, .950), (.034, .985), (.036, 1.000), (.024, 1.002), (.022, .985)], (0, 0, 0), st, X, 22); k.ring((0, 0, .994), .035, .0045, br, X); [rivet(k, (P(.45, v)[0], s * (T(.45, v) + .002), P(.45, v)[1]), br, .008) for v in (.18, .34, .50, .66, .82) for s in (1, -1)]
def weapon_lg_anchor(k):      # axe: the iron leviathan's anchor, broken, sharpened, and still dripping
    ru, ed, br, le, lamp, sh = rusty(), honed(), green(), hide_((.050, .045, .035)), glow((.55, 1, .35), 7, 'Glow signal'), mat('barnacle shell', (.52, .50, .42), (.24, .22, .17), 16, .75); bar(k, [(0, 0, z) for z in (0, .2, .4, .6, .70)], [.0165, .0168, .0168, .021, .030], ru, 1, 7); grip(k, .045, .330, .0178, le, None, .04, cross=True); [ferrule(k, z, .0182, ru) for z in (.045, .332)]
    k.ring((0, 0, -.012), .026, .0085, ru, X, 'Y', 24); bar(k, [(0, 0, .55), (.0, 0, .68), (0, 0, .80), (0, 0, .93)], [.022, .034, .038, .030], ru, .75)
    for s in (1, -1):      # the arms curve down like an anchor turned over; the flukes are the blades
        def F(u, v, s=s): a = math.radians(84 - 122 * v); ro = .300 + .030 * bump_(v, .55, .25); ri = .188 - .035 * bump_(v, .45, .20) + .112 * v ** 2.4; q = ri + (ro - ri) * u; return s * q * cos(a) * 1.05, .665 + q * sin(a)
        T = lambda u, v: .0220 * (1 - .50 * u if u < .72 else .50 * (1 - (u - .72) / .28) + .02) * (1 - .35 * v); slab(k, F, T, [(0, .72, 8, ru), (.72, 1, 3, ed)], 44)
        bar(k, [(F(.18, v)[0], 0, F(.18, v)[1]) for v in (0, .15, .3, .45, .6, .75, .9)], [.036, .033, .031, .028, .024, .018, .008], ru, .85); [rivet(k, (F(.55, v)[0], y * .018, F(.55, v)[1]), br, .011) for v in (.16, .32, .48, .64) for y in (1, -1)]; k.spike((F(.15, .42)[0], 0, F(.15, .42)[1]), (F(-.75, .52)[0], 0, F(-.75, .52)[1]), .020, ru, X, n=7)
    k.lathe([(.030, .585), (.044, .600), (.044, .630), (.032, .645)], (0, 0, 0), br, X, 22); k.lathe([(.034, .845), (.050, .860), (.052, .950), (.040, .965)], (0, 0, 0), br, X, 22); k.ball((0, 0, .985), (.030, .030, .034), lamp, X, seg=18); [k.ring((0, 0, .985), .035, .0042, br, X, ax, 24) for ax in ('X', 'Y')]; k.ball((0, 0, 1.024), .010, br, X, seg=12)
    rp = mat('wet rope', (.24, .19, .12), (.09, .065, .04), 20, .8); [k.tube([V((cos(i * .55 + j) * .030, sin(i * .55 + j) * .027, .355 + .009 * j + .18 * i / 46)) for i in range(47)], .0072, rp, X, 7) for j in (0, 1)]; k.tube([V((.030, 0, .54)), V((.052, -.012, .50)), V((.050, -.010, .43)), V((.060, -.014, .37))], [.007, .007, .0068, .0095], rp, X, 7)
    for i in range(16): s = k.rnd.choice((1, -1)); t = k.rnd.random(); p = V((s * (.05 + .16 * t), k.rnd.choice((1, -1)) * .017, .905 - .10 * t * t - .02 * k.rnd.random())); r = .006 + .007 * k.rnd.random(); k.lathe([(r, 0), (r * .8, r * .9), (r * .45, r * 1.2), (r * .3, r * .7)], p, sh, X, 9)
def weapon_lg_bell(k):      # mace: a bell of the Drowned Halls in a cage; its tongue glows
    br, ir, le, w, tl, ed = green(), rusty(), hide_((.030, .050, .055)), objects.wood((.075, .060, .050)), glow((.10, .95, .80), 7, 'Glow tongue'), honed(); stick(k, .60, .0185, w); grip(k, .040, .365, .0190, le, br); [ferrule(k, z, .0192, br) for z in (.040, .200, .367, .46, .54)]; k.lathe([(.004, -.024), (.022, -.018), (.028, .0), (.022, .020), (.018, .026)], (0, 0, 0), br, X, 18)
    k.lathe([(.150, .610), (.158, .604), (.160, .618), (.140, .650), (.118, .690), (.104, .740), (.096, .790), (.078, .826), (.044, .846), (.020, .850)], (0, 0, 0), br, X, 40, thick=.013); [k.ring((0, 0, z), r, .0060, ir if i % 2 else br, X, 'Z', 44) for i, (z, r) in enumerate(((.640, .152), (.675, .132), (.765, .107), (.800, .101)))]
    Q = lambda u, v: (0, 0)
    for i in range(6):
        a = tau * i / 6; d = V((cos(a), sin(a), 0)); bar(k, [d * .034 + V((0, 0, .555)), d * .110 + V((0, 0, .575)), d * .186 + V((0, 0, .625)), d * .150 + V((0, 0, .715)), d * .122 + V((0, 0, .800)), d * .040 + V((0, 0, .880))], [.012, .012, .014, .0115, .010, .010], ir, .7, 6); k.spike(d * .184 + V((0, 0, .628)), d * .252 + V((0, 0, .640)), .021, ir, X, n=6); k.spike(d * .130 + V((0, 0, .775)), d * .180 + V((0, 0, .815)), .013, ir, X, n=6)
        [fine(k, [tuple(V((cos(a + .52 + dx) * r, sin(a + .52 + dx) * r, z))) for dx, r, z in ((-.10, .1145, .745), (0, .1235, .705), (.10, .1145, .745), (0, .1085, .775), (-.10, .1145, .745))], .0030, br)]
    k.tube([V((0, 0, .85)), V((.004, 0, .72)), V((.010, 0, .640))], .009, ir, X, 8); k.ball((.012, 0, .612), (.046, .046, .050), tl, X, seg=20); k.lathe([(.040, .868), (.030, .885), (.034, .900), (.018, .915)], (0, 0, 0), br, X, 20); k.spike((0, 0, .900), (0, 0, .960), .021, ir, X, n=6); k.lathe([(.022, .535), (.040, .548), (.036, .570), (.022, .585)], (0, 0, 0), br, X, 20)
def weapon_lg_reed(k):      # bow: horn, liana and jaguar teeth of the river people; held in the middle, string towards -x
    ho, wo, le, g, jade, bo, fe = horn(), objects.wood((.13, .065, .030)), hide_((.045, .075, .040)), gilt(), glow((.18, 1, .35), 6, 'Glow jade'), bone(), None; c = .80
    limb = lambda t: V((.075 * cos(t * 1.9) - .075 - .215 * t ** 2.2 + .115 * S_(.80, 1, t) * 1.0, 0, .775 * t))
    for s in (1, -1):
        pts = [V((p.x, 0, c + s * p.z)) for p in [limb(i / 16) for i in range(17)]]; k.tube(pts, [.0215 + .016 * bump_(i / 16, .30, .22) - .0095 * (i / 16) for i in range(17)], ho, X, 12, flat=.75, up=V((0, 1, 0))); k.tube([p + V((.0155 - .009 * i / 16, 0, 0)) for i, p in enumerate(pts[1:15])], [.0150 + .008 * bump_(i / 14, .3, .25) - .0065 * i / 14 for i in range(14)], wo, X, 9)
        for i in (3, 5, 8, 11, 14): d = (pts[i + 1] - pts[i - 1]).normalized(); q = pts[i]; r = .0265 + .018 * bump_(i / 16, .30, .22) - .0105 * i / 16; N = 40; Plain.tube(k, [q + d * (.030 * (j / N - .5)) + V((cos(j * .95) * r, sin(j * .95) * r * .8, 0)) for j in range(N + 1)], .0034, le, X, 5)
        for i in (4, 6, 7, 9, 10, 12): k.spike(pts[i] + V((.016, 0, 0)), pts[i] + V((.098 - .004 * i, 0, s * .036)), .0160 - .0004 * i, bo, X, bend=(0, 0, -s * .006), n=7)
        k.spike(pts[-1], pts[-1] + V((.050, 0, s * .012)), .0095, bo, X, n=7); gem(k, tuple(pts[3] + V((.020, 0, 0))), .030, .048, jade, 6, 1.35); gem(k, tuple(pts[13] + V((.004, 0, 0))), .009, .018, jade, 6, 1.35)
        for j in range(3):      # feathers
            col = ((.05, .30, .28), (.45, .06, .03), (.50, .33, .05))[j]; f = mat(f'feather {j}', col, tuple(x * .4 for x in col), 20, .7); y = (j - 1) * .010; b = pts[15 - j] + V((-.004, y, 0)); slab(k, lambda u, v: (b.x - .035 * v - .03 * v * v + (u - .5) * .030 * sin(math.pi * min(1, .12 + v * .88)) ** .7, b.z - .150 * v), lambda u, v: .0012, [(0, 1, 4, f)], 14); o = k.parts[-1]; [setattr(vv.co, 'y', vv.co.y + y * 1.6) for vv in both_of(o)]
    a, b = (V((limb(.97).x - .004, 0, c + s * limb(.97).z)) for s in (1, -1)); Plain.tube(k, [a, a.lerp(b, .5), b], .0024, bo, X, 6); grip(k, c - .075, c + .075, .0165, le, g); [ferrule(k, c + z, .0175, g) for z in (-.077, .077)]; [k.spike((.014, 0, c + z * .105), (.105, 0, c + z * .185), .019, g, X, bend=(.012, 0, 0), n=8) for z in (1, -1)]
def weapon_lg_crown(k):      # staff: nine candles in a crown of thorns round one flame
    w, le, g, wx, hot, st = objects.wood((.085, .055, .040)), hide_((.085, .025, .020)), gilt(), mat('candle wax', (.70, .60, .43), (.45, .33, .19), 10, .38), glow((1, .52, .12), 8, 'Glow flame'), black(); k.tube([(0, 0, 0), (.005, 0, .3), (-.005, 0, .7), (.004, 0, 1.1), (0, 0, 1.34)], [.0175, .0172, .0178, .019, .024], w, X, 14); grip(k, .44, .84, .0190, le, g, .04, cross=True); [ferrule(k, z, .0196, g, .020) for z in (.18, .44, .84, 1.06, 1.24)]; k.spike((0, 0, .06), (0, 0, -.004), .021, g, X, n=6)
    [fine(k, [(cos(i * .13 * d) * .0215, sin(i * .13 * d) * .0215, .86 + .38 * i / 90) for i in range(91)], .0036, g) for d in (1, -1)]; k.lathe([(.022, 1.285), (.040, 1.300), (.034, 1.325), (.052, 1.355), (.060, 1.372), (.030, 1.380)], (0, 0, 0), g, X, 28)
    n0 = len(k.parts); k.ring((0, 0, 1.470), .150, .0105, g, X, 'Z', 54); k.ring((0, 0, 1.450), .144, .0060, st, X, 'Z', 54); k.ring((0, 0, 1.660), .085, .0060, g, X, 'Z', 40)
    for i in range(9):
        a = tau * i / 9; d = V((cos(a), sin(a), 0)); h = (.050, .085, .065)[i % 3]; bar(k, [d * .030 + V((0, 0, 1.360)), d * .085 + V((0, 0, 1.385)), d * .140 + V((0, 0, 1.430)), d * .150 + V((0, 0, 1.470))], [.0095, .0080, .0075, .0090], g if i % 3 else st, 1, 6); p = d * .150; k.lathe([(.006, 1.476), (.019, 1.482), (.021, 1.492), (.013, 1.494)], p, g, X, 14); k.tube([p + V((0, 0, 1.488)), p + V((0, 0, 1.488 + h))], [.0125, .0112], wx, X, 12); k.ball(p + V((0, 0, 1.505 + h)), (.0060, .0060, .0150), hot, X, seg=9); k.tube([p + d * .012 + V((0, 0, 1.485 + h)), p + d * .015 + V((0, 0, 1.468 + h * .5)), p + d * .016 + V((0, 0, 1.450))], [.004, .0036, .0052], wx, X, 6)
        q = V((cos(a + .35), sin(a + .35), 0)); k.spike(q * .150 + V((0, 0, 1.468)), q * .205 + V((0, 0, 1.440)), .0085, st, X, n=6)
    for i in range(3): a = tau * i / 3 + .3; f = lambda r, z, b: V((cos(a + b) * r, sin(a + b) * r, z)); k.tube([f(.030, 1.37, 0), f(.074, 1.46, .4), f(.088, 1.58, .8), f(.086, 1.66, 1.1), f(.030, 1.715, 1.4)], [.012, .010, .009, .008, .003], st, X, 9)
    k.tube([V((0, 0, 1.375)), V((0, 0, 1.470))], [.040, .034], wx, X, 18); k.lathe([(.004, 1.468), (.024, 1.478), (.036, 1.505), (.034, 1.535), (.022, 1.575), (.009, 1.620), (.002, 1.655)], (0, 0, 0), hot, X, 18); wider(k, n0, 1.4)
def _fang(k, flip):      # dagger pair: two teeth of the ember dragon, one bent left and one right
    bo, ed, st, g, le, hot = mat('dragon tooth', (.60, .50, .36), (.30, .19, .11), 12, .38), honed(), black(), bronze(), hide_((.090, .018, .014)), glow((1, .26, .02), 8, 'Glow ember'); z0 = .205; f = flip; mid = lambda t: f * (.115 * t ** 2.1 - .030 * sin(t * math.pi)); P, T = blade(k, z0, .520, lambda t: .040 - .008 * t, .0150, bo, ed if 0 else bo, mid=mid, tip=.62, fuller=0, nv=60, sharp=.80, ew=.12, left=(lambda t: .010 * ((t * 7) % 1) if t < .5 else 0) if f > 0 else None, right=(lambda t: .010 * ((t * 7) % 1) if t < .5 else 0) if f < 0 else None)
    cr = lambda t: .5 + .07 * sin(t * 33) + .04 * sin(t * 77); slab(k, lambda u, v: P(cr(v) + (u - .5) * .15 * (1 - v), .02 + .55 * v), lambda u, v: T(.5, .02 + .55 * v) + .0014, [(0, 1, 2, hot)], 40); [on(k, P, T, [(cr(t) + s * .10 * i / 6, .02 + .55 * t + .035 * i / 6) for i in range(7)], [.0022 - .0003 * i for i in range(7)], st) for t, s in ((.15, 1), (.3, -1), (.45, 1), (.6, -1), (.75, 1))]
    k.lathe([(.018, .165), (.034, .175), (.046, .200), (.048, .226), (.040, .240)], (0, 0, 0), A('dragon scale', (.10, .022, .016), (.030, .008, .008), 'scales', rough=.35, light=(.30, .075, .045)), X, 22, sq=(1, .55)); [k.ring((0, 0, z), r_, .0050, g, X, 'Z', 30, sq=(1, .56)) for z, r_ in ((.176, .035), (.236, .043))]; [k.spike((s * .030, 0, .196), (s * .102, 0, .196 + (.055 if s == f else -.045)), .0145, st, X, bend=(0, 0, -.010 * s * f), n=8) for s in (1, -1)]; [k.spike((s * .024, y * .018, .226), (s * .030, y * .017, .290), .0095, g, X, n=6) for s in (1, -1) for y in (1, -1)]; grip(k, .034, .160, .0138, le, g); [ferrule(k, z, .0140, g) for z in (.034, .162)]; k.spike((0, 0, .034), (-f * .044, 0, -.018), .017, bo, X, bend=(0, 0, -.012), n=9)
def weapon_lg_fang(k): _fang(k, 1)
def weapon_lg_fang_left(k): _fang(k, -1)
def weapon_lg_hatch(k):      # shield: a hatch of the iron leviathan, porthole and wheel
    ru, st, br, le, li = rusty(), iron(), green(), hide_(), glow((.35, 1, .55), 5, 'Glow porthole'); _disc(k, .455, .070, .034, ru, 72, 12, lambda a: 1 + .012 * cos(a * 12), .5); dome = lambda r: -.070 * (1 - min(1, r / .455) ** 2); q = lambda a, r, l=.004: V((cos(a) * r, dome(r) - l, .5 + sin(a) * r)); k.ring((0, -.006, .5), .452, .030, st, X, 'Y', 64); k.ring((0, dome(.33) - .004, .5), .330, .0100, br, X, 'Y', 56)
    for i in range(12): a = tau * i / 12; k.lathe([(.020, .0), (.020, .012), (.014, .016), (.004, .017)], (0, 0, 0), st, X, 6); o = k.parts[-1]; p = V((cos(a) * .452, -.030, .5 + sin(a) * .452)); [setattr(vv, 'co', p + V((vv.co.x, -vv.co.z, vv.co.y))) for vv in o.data.vertices]
    for i in range(4): a = tau * i / 4 + math.pi / 4; bar(k, [q(a, r, .014) for r in (.17, .25, .33, .41, .475)], [.026, .021, .022, .026, .034], st, .55, 7); [rivet(k, q(a, r, .028), br, .012) for r in (.21, .29, .38)]; k.box(q(a, .475, .012), (.080, .060, .064), st, X, (0, -math.degrees(a), 0), .012)
    for i in range(28): a = tau * i / 28; rivet(k, q(a, .385, .004), br, .009)
    k.ring((0, -.078, .5), .150, .0260, br, X, 'Y', 48); k.ball((0, -.066, .5), (.136, .034, .136), li, X, seg=30); [bar(k, [(-.14 if ax else 0, -.104, .5 if ax else .36), (0, -.112, .5), (.14 if ax else 0, -.104, .5 if ax else .64)], .0085, st, 1, 6) for ax in (0, 1)]; k.ring((0, -.112, .5), .072, .0085, br, X, 'Y', 32); k.ball((0, -.114, .5), (.020, .014, .020), br, X, seg=14); [rivet(k, (cos(a) * .150, -.105, .5 + sin(a) * .150), st, .0095) for a in [tau * i / 12 for i in range(12)]]
    for i in range(3): a = math.radians(200 + 26 * i); k.spike(q(a, .46, -.01), q(a, .56, -.02), .026, ru, X, n=6)
    for i in range(3): a = math.radians(-46 + 26 * i) + math.pi * 0; k.spike(q(a, .46, -.01), q(a, .56, -.02), .026, ru, X, n=6)
    k.tube([V((-.16, .02, .5)), V((0, .075, .5)), V((.16, .02, .5))], .016, le, X, 10)
def weapon_photos(name, tall, wide=0):
    """standing before a grey wall, front and a little from the side"""
    s = tall; flat = 'shield' in name or 'hatch' in name; R.shoot(os.path.join(RAW, name), [('front', 190, s * .5, s * 2.7, s * .12), ('back', 40, s * .5, s * 2.7, s * .35)], (620, 620) if flat else (430, 1000) if not re.search('axe|hammer|anchor|eventide|reed|crown|club|bell', name) else (620, 1000), 32)

ARMS = [weapon_axe, weapon_club, weapon_dagger, weapon_spear, weapon_shield1, weapon_shield2, weapon_sword, weapon_greatsword, weapon_flame, weapon_curved, weapon_katana, weapon_hammer, weapon_staff]
LEGENDS = [weapon_lg_wick, weapon_lg_ninth, weapon_lg_wyrm, weapon_lg_eventide, weapon_lg_anchor, weapon_lg_bell, weapon_lg_reed, weapon_lg_crown, weapon_lg_fang, weapon_lg_fang_left, weapon_lg_hatch]
if not os.environ.get('OLDARMS'): objects.OBJ.update({f.__name__: right_way(f) for f in ARMS})
objects.OBJ.update({f.__name__: right_way(f) for f in LEGENDS}); CAPS.update({f.__name__: 14000 for f in ARMS}); CAPS.update({f.__name__: 24000 for f in LEGENDS})
