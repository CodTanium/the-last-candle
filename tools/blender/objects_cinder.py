"""What the Ninth Lantern left behind in Cinderhold (name hall_...): the company that came for the dragon and never came home. Front = -Y, standing on z = 0, metres.
Placed by Editor/FortressStory.cs, scene by scene."""
import random
from mathutils import Vector as V
from objects import *
from objects import B, T, cos, sin, obj, ring, wood, mat, lift, dim, steel, gold, leather, cloth, glow, mouth, slab, bone, skull
from objects_small import rust
D = 3.14159 / 180
def burnt(): return mat('burnt wood', (.045, .034, .030), (.012, .010, .010), 12, .85, edge=(.20, .16, .14), stretch=(5, 5, .8), bump=1.0)
def ash(): return mat('ash', (.115, .108, .106), (.05, .046, .046), 6, .95, bump=.6)
def blue(): return cloth((.035, .13, .19), 'company cloth')
def slag(): return mat('slag', (.075, .070, .072), (.022, .020, .024), 5, .38, .75, edge=(.42, .36, .33), bump=1.2)

def flagc(k, m, org, right, down, w, h, seed, torn=.45, wave=.06, n=18, r=24):
    """a torn cloth: hangs from org along right (width) and down (length)"""
    q = random.Random(seed); org, right, down = V(org), V(right).normalized(), V(down).normalized(); out = right.cross(down).normalized(); cut = [1 - torn * abs(sin(j * .9 + seed) * q.uniform(.2, 1)) for j in range(n + 1)]; vs, fs = [], []; hole = [(q.uniform(.25, .8), q.uniform(.15, .85), q.uniform(.03, .09)) for _ in range(5)]
    for a in range(r + 1):
        for j in range(n + 1): u = j / n; f = a / r * cut[j]; vs.append(org + right * (u - .5) * w * (1 - .08 * f) + down * h * f + out * (wave * sin(u * 9 + f * 4 + seed) * (.25 + f) + .03 * sin(f * 11)))
    for a in range(r):
        for j in range(n):
            f, u = (a + .5) / r, (j + .5) / n
            if any((f - x) ** 2 + (u - y) ** 2 < z * z for x, y, z in hole): continue
            b = a * (n + 1) + j; fs.append((b, b + n + 1, b + n + 2, b + 1))
    o = k.mesh('flag', vs, fs, m, B); o.modifiers.new('t', 'SOLIDIFY').thickness = .009; return out

def lantern(k, c, s=1.0, lit=False, iron=None):
    i = iron or rust(); c = V(c); [k.lathe(p, c, i, B, 8) for p in ([(0, .02 * s), (.13 * s, .02 * s), (.13 * s, 0), (0, 0)], [(0, .42 * s), (.03 * s, .42 * s), (.14 * s, .32 * s), (.14 * s, .30 * s), (0, .30 * s)])]; [k.tube([c + p, c + p + V((0, 0, .30 * s))], .011 * s, i, B, 6) for p in ring(6, .115 * s)]; k.ring(c + V((0, 0, .47 * s)), .05 * s, .009 * s, i, B, axis='Y', n=16)
    g = glow((1, .5, .12), 7) if lit else mat('sooty glass', (.10, .10, .09), (.03, .03, .03), 4, .2, edge=(.4, .4, .38)); k.lathe([(0, .29 * s), (.085 * s, .27 * s), (.10 * s, .16 * s), (.085 * s, .04 * s), (0, .03 * s)], c, g, B, 14)

def sword(k, a, b, m=None, w=.05):
    """blade from a (tip) to b (guard), then grip"""
    m = m or steel(); a, b = V(a), V(b); d = (b - a).normalized(); s = d.cross(V((0, .3, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized(); k.limb(a + (b - a) * .10, b, w * .42, w * .5, m, B, n=4); k.spike(a + (b - a) * .10, a, w * .42, m, B, n=4); r = rust(); k.tube([b - s * .13, b + d * .02, b + s * .13], .016, r, B, 8); k.tube([b, b + d * .17], .015, leather((.10, .05, .03)), B, 8); k.ball(b + d * .19, .026, r, B, seg=12)

def shield(k, c, lean, yaw, m, em, s=1.0, dent=0):
    """tall shield of the company: a curved plate with a rim and the lantern on it"""
    from mathutils import Euler
    R = Euler((lean * D, 0, yaw * D)).to_matrix(); c = V(c); n, r = 12, 16; vs, fs = [], []; W, H = .62 * s, 1.22 * s; q = random.Random(dent)
    for a in range(r + 1):
        f = a / r; wid = W * (1 if f > .34 else (.25 + .75 * (f / .34) ** .6))
        for j in range(n + 1): u = j / n * 2 - 1; bend = -.13 * s * (1 - u * u) + (.05 * q.uniform(-1, 1) if dent else 0); vs.append(c + R @ V((u * wid / 2, bend, f * H)))
    for a in range(r):
        for j in range(n): b = a * (n + 1) + j; fs.append((b, b + 1, b + n + 2, b + n + 1))
    o = k.mesh('shield', vs, fs, m, B); o.modifiers.new('t', 'SOLIDIFY').thickness = .028; P = lambda x, y, z: c + R @ V((x, y, z)); i = rust()
    k.tube([P(-W / 2, 0, H), P(-W / 4, -.10 * s, H + .02), P(0, -.135 * s, H + .03), P(W / 4, -.10 * s, H + .02), P(W / 2, 0, H)], .019, i, B, 8); [k.tube([P(x * W / 2, 0, H), P(x * W / 2, 0, H * .36), P(x * W * .3, -.07 * s, H * .12), P(0, -.12 * s, .0)], .018, i, B, 8) for x in (-1, 1)]
    k.ball(P(0, -.145 * s, H * .62), (.10 * s, .035, .13 * s), em, B, rot=(lean, 0, yaw), seg=18); k.spike(P(0, -.14 * s, H * .72), P(0, -.14 * s, H * .88), .045 * s, em, B, n=8); [k.box(P(0, -.15 * s, H * z), (.24 * s, .02, .022), em, B, rot=(lean, 0, yaw), bevel=.003) for z in (.47, .43)]

def spear(k, a, b, broken=False): a, b = V(a), V(b); d = (b - a).normalized(); k.tube([a, b], .019, wood((.13, .085, .05)), B, 8); (None if broken else (k.spike(b, b + d * .32, .042, steel(), B, n=4), k.ring(b, .026, .01, rust(), B, n=10)))
def arrow(k, at, d, L=.62): at, d = V(at), V(d).normalized(); k.tube([at, at + d * L], .008, wood((.16, .11, .07)), B, 5); s = d.cross(V((.3, .2, 1))).normalized(); [k.box(at + d * (L - .07) + t * .018, (.012, .012, .10), cloth((.30, .07, .05), 'feather'), B, rot=(20, 20, 0), bevel=0) for t in (s, -s, d.cross(s))]
def helmet(k, c, s=1.0, tilt=(0, 0, 0)): i = steel(); r = rust(); c = V(c); k.ball(c, (.135 * s, .155 * s, .15 * s), i, B, rot=tilt, seg=24, cut=lambda p: p.z > -.03 * s); k.ring(c + V((0, 0, -.02 * s)), .145 * s, .014 * s, r, B, sq=(1, 1.12), n=26); k.box(c + V((0, -.155 * s, -.05 * s)), (.03 * s, .018, .15 * s), r, B, rot=tilt, bevel=.004)

@obj
def hall_nine_standard(k):
    w = burnt(); r = rust(); k.tube([(0, 0, 0), (.02, .06, 1.6), (.05, .16, 3.3)], [.042, .038, .030], w, B, 12); k.spike((.05, .16, 3.3), (.06, .19, 3.66), .05, gold(), B, n=6); k.tube([(-.55, .12, 3.02), (.05, .14, 3.05), (.66, .13, 3.0)], .024, r, B, 10); [k.ball((x, .13, 3.01), .04, r, B, seg=12) for x in (-.55, .66)]
    n = flagc(k, blue(), (.05, .10, 3.0), (1, 0, 0), (.02, -.05, -1), 1.08, 1.75, 3, .5); k.ball((.05, .045, 2.45), (.13, .03, .18), gold(), B, seg=18); k.spike((.05, .045, 2.62), (.05, .045, 2.86), .06, gold(), B, n=8); lantern(k, (.62, .13, 2.50), .85); k.tube([(.62, .13, 2.90), (.64, .13, 3.0)], .008, r, B, 6)
    s = mat('stone', (.10, .10, .105), (.035, .035, .038), 5, .9, edge=(.3, .3, .3), bump=.8); q = random.Random(4); [k.ball((cos(a) * .26, sin(a) * .24, .07), (q.uniform(.12, .19), q.uniform(.11, .17), q.uniform(.08, .14)), s, B, rot=(q.uniform(0, 90), 0, a * 57), seg=9) for a in [j * T / 7 for j in range(7)]]

@obj
def hall_nine_shields(k):
    i = steel(); g = gold(); m = [mat('shield blue', (.045, .10, .15), (.02, .035, .05), 9, .5, .35, edge=(.42, .38, .33), spots=((.03, .025, .025), 1.0, .4)), slag()]
    for j, (x, y, lean, yaw, mm) in enumerate(((-1.55, .10, 14, 8, 0), (-.88, -.02, 10, 3, 0), (-.20, .0, 17, -3, 1), (.50, .05, 12, -2, 0))): shield(k, (x, y, 0), lean, yaw, m[mm], g, 1.0, j if mm else 0)
    shield(k, (1.15, -.75, .10), -84, 28, m[0], g, 1.0, 5); [spear(k, (x, .55, .02), (x + dx, -.55, 1.55)) for x, dx in ((-1.2, .05), (-.52, -.06), (.18, .08))]; spear(k, (.9, .3, .02), (1.9, .9, .04), True); q = random.Random(6)
    [arrow(k, (x, y, z), (q.uniform(-.2, .2), -1, .28)) for x, y, z in ((-1.45, -.10, .75), (-.95, -.16, .92), (-.75, -.16, .40), (.42, -.14, .62), (.60, -.12, .95), (-.25, -.20, .8))]; helmet(k, (.95, .15, .10), 1, (0, 60, 20))
    a = ash(); [k.lathe([(0, .035), (r * .6, .028), (r, 0), (0, -.01)], (x, y, 0), a, B, 16, fold=.12, folds=5) for x, y, r in ((-.9, -.5, .55), (.1, -.62, .7), (1.0, -.2, .45))]

@obj
def hall_nine_camp(k):
    c = blue(); w = wood((.12, .08, .05)); L = leather(); r = rust(); s = mat('stone', (.12, .12, .125), (.04, .04, .043), 5, .9, edge=(.33, .33, .33), bump=.8); q = random.Random(12)
    [k.tube([(x, 1.35, 0), (x * .06, 1.35, 1.75)], .03, w, B, 8) for x in (-1.15, 1.15)]; [k.tube([(x, -.15, 0), (x * .06, -.15, 1.60)], .03, w, B, 8) for x in (-1.15, 1.15)]; k.tube([(0, -.30, 1.60), (0, 1.5, 1.75)], .03, w, B, 8); [flagc(k, c, (x * .02, .6, 1.70), (0, 1, .07), (x * 1.13, 0, -1.70), 1.75, 2.05, 7 + x, .30, .05) for x in (-1, 1)]
    for x, y, a in ((-.35, .55, 4), (1.75, -.5, 62)): k.box((x, y, .06), (.62, 1.65, .10), L, B, rot=(0, 0, a), bevel=.045); k.box((x + sin(a * D) * -.68, y + cos(a * D) * .68, .13), (.5, .24, .13), c, B, rot=(0, 0, a), bevel=.05)
    [k.ball((-.1 + cos(j * T / 9) * .42, -1.35 + sin(j * T / 9) * .42, .06), (.12, .10, .09), s, B, rot=(0, 0, j * 40), seg=9) for j in range(9)]; b = burnt(); [k.limb((-.1 + cos(a) * .3, -1.35 + sin(a) * .3, .05), (-.1 - cos(a) * .22, -1.35 - sin(a) * .22, .12), .045, .035, b, B, n=8) for a in (.2, 1.3, 2.5, 3.9)]; k.lathe([(0, .05), (.3, .035), (.42, 0)], (-.1, -1.35, 0), ash(), B, 18, fold=.1, folds=5)
    [k.tube([V((-.1 + cos(a) * .55, -1.35 + sin(a) * .55, 0)), V((-.1, -1.35, 1.15))], .018, r, B, 7) for a in (.5, 2.6, 4.7)]; k.tube([(-.1, -1.35, 1.12), (-.1, -1.35, .75)], .007, r, B, 5); k.lathe([(0, .30), (.17, .32), (.22, .48), (.19, .62), (.21, .64), (.17, .62), (.19, .48), (.14, .35)], (-.1, -1.35, .10), r, B, 24)
    [k.lathe([(0, .0), (.05, 0), (.055, .11), (.045, .10), (0, .015)], (x, y, 0), r, B, 12) for x, y in ((.55, -1.15), (.62, -1.5), (-.8, -1.6), (-.72, -1.05))]; lantern(k, (1.05, -1.35, 0), .9); [k.box((-1.55, -.35, .20 + z * .4), (.62 - z * .1, .45, .38), w, B, rot=(0, 0, 14 + z * 21), bevel=.015) for z in (0, 1)]; sword(k, (.95, .0, .03), (1.12, -.75, .06)); helmet(k, (-1.5, -.35, .88))

@obj
def hall_nine_graves(k):
    e = ash(); q = random.Random(5); s = mat('stone', (.13, .13, .135), (.045, .045, .048), 5, .9, edge=(.35, .35, .35), bump=.8)
    for j, x in enumerate((-1.65, -.55, .55, 1.65)):
        k.ball((x, .1, -.02), (.42, .98, .26), e, B, seg=26); [k.ball((x + cos(a) * .44, .1 + sin(a) * 1.0, .04), (q.uniform(.07, .13), q.uniform(.07, .12), q.uniform(.05, .10)), s, B, rot=(0, 0, a * 57), seg=8) for a in [i * T / 13 for i in range(13)]]
        sword(k, (x + q.uniform(-.04, .04), .92, .02), (x + q.uniform(-.09, .09), .98 + q.uniform(-.05, .1), .95))
        if j != 2: helmet(k, (x + .02, .98, 1.17), .95, (q.uniform(-10, 10), q.uniform(-14, 14), q.uniform(-30, 30)))
        else: helmet(k, (x + .35, -.55, .16), .95, (20, 70, 10))
    lantern(k, (0, -.95, 0), .9); flagc(k, blue(), (1.65, .92, .86), (1, 0, .1), (0, -.2, -1), .34, .6, 9, .6, .03, 10, 12)

@obj
def hall_nine_ram(k):
    w = burnt(); r = rust(); i = steel(); L = 3.3; k.tube([(0, -L / 2, 1.0), (0, L / 2, 1.0)], [.27, .24], w, B, 20); k.lathe([(0, .55), (.12, .5), (.26, .30), (.33, .0), (.30, -.16), (0, -.16)], (0, 0, 0), i, B, 18) if False else None
    k.ball((0, -L / 2 - .06, 1.0), (.33, .34, .34), i, B, seg=26); [k.limb((x * .16, -L / 2 - .05, 1.24), (x * .46, -L / 2 - .36, 1.42), .085, .02, i, B, n=10) for x in (-1, 1)]; k.box((0, -L / 2 - .36, .90), (.30, .16, .16), i, B, bevel=.03); [k.ring((0, y, 1.0), .275, .028, r, B, axis='Y', n=28) for y in (-1.15, -.5, .2, .9, 1.4)]
    [k.box((x * .62, 0, .62), (.13, 2.7, .15), w, B, bevel=.02) for x in (-1, 1)]; [k.box((0, y, .62), (1.38, .14, .14), w, B, bevel=.02) for y in (-1.15, 0, 1.15)]
    for x, y in ((-1, -.9), (1, -.9), (-1, 1.0)): k.lathe([(0, .05), (.42, .05), (.45, .03), (.45, -.03), (.42, -.05), (0, -.05)], (0, 0, 0), w, B, 26) if False else k.tube([V((x * .72, y, .45)), V((x * .86, y, .45))], .44, w, B, 26); k.ring((x * .79, y, .45), .44, .035, r, B, axis='X', n=30); k.tube([V((x * .66, y, .45)), V((x * .94, y, .45))], .08, r, B, 12)
    k.tube([V((1.35, 1.35, .06)), V((1.42, 1.42, .18))], .44, w, B, 26); [k.tube([V((x * .62, y, .6)), V((x * .12, y, 2.0))], .05, w, B, 9) for x in (-1, 1) for y in (-1.1, 1.1)]; k.tube([(0, -1.25, 2.0), (0, 1.25, 2.0)], .055, w, B, 9); [k.tube([V((0, y, 1.98)), V((0, y, 1.2))], .012, r, B, 6) for y in (-.5, .9)]; flagc(k, leather((.09, .06, .045)), (0, .35, 2.03), (0, 1, 0), (.75, 0, -.8), 1.5, 1.2, 4, .75, .05); q = random.Random(2); [arrow(k, (q.uniform(-.1, .1), y, 1.26), (q.uniform(-.4, .4), -.5, 1)) for y in (-1.3, -.8, -.2, .4, 1.1)]

@obj
def hall_nine_melted(k):
    m = slag(); q = random.Random(21); k.lathe([(0, .10), (.35, .085), (.75, .045), (1.02, .012), (1.06, 0), (0, -.01)], (0, 0, 0), m, B, 44, fold=.16, folds=6); [k.lathe([(0, .05), (r * .7, .035), (r, 0), (0, -.01)], (x, y, 0), m, B, 22, fold=.14, folds=5) for x, y, r in ((.95, .5, .42), (-.85, -.6, .5), (-.35, .95, .3))]
    k.ball((-.12, .05, .10), (.36, .30, .30), m, B, seg=28, cut=lambda p: p.z > -.1); k.ring((-.12, .05, .32), .15, .03, m, B, sq=(1, .8), n=22); helmet(k, (.42, -.30, .13), 1.05, (30, 40, 0)); k.limb((.05, .35, .05), (.22, .55, .48), .075, .055, m, B, n=12); k.limb((.22, .55, .48), (.24, .60, .62), .055, .05, m, B, n=10); [k.limb(V((.24, .60, .62)) + V(((f - 1.5) * .032, 0, 0)), V((.25, .64, .78)) + V(((f - 1.5) * .06, .02 * f, -.02 * abs(f - 1.5))), .017, .010, m, B, n=7) for f in range(4)]
    sword(k, (-.55, -.25, .05), (-.80, -.42, .86), steel()); [k.ball((q.uniform(-.8, .8), q.uniform(-.7, .7), .05), q.uniform(.04, .09), m, B, seg=10) for _ in range(12)]; k.ring((-.55, .5, .10), .16, .022, gold(), B, n=24)

@obj
def hall_nine_barricade(k):
    w = burnt(); n = wood((.12, .08, .05)); r = rust(); q = random.Random(8); k.box((-.95, .05, .55), (1.5, .09, 1.05), n, B, rot=(74 - 90, 4, 6), bevel=.015); [k.box((x, .42, .55), (.09, .8, .09), n, B, rot=(-16, 0, 6), bevel=.01) for x in (-1.55, -.4)]; k.box((.55, .1, .36), (.8, .62, .70), w, B, rot=(0, 0, -11), bevel=.02); k.box((.62, .14, .98), (.62, .52, .50), n, B, rot=(0, 8, 24), bevel=.02); [k.box((.55, -.235 + .03, z), (.84, .03, .06), r, B, rot=(0, 0, -11), bevel=.004) for z in (.12, .60)]
    k.lathe([(0, 0), (.30, 0), (.36, .25), (.37, .45), (.36, .65), (.30, .90), (.27, .88), (0, .86)], (1.45, .18, 0), n, B, 26); [k.ring((1.45, .18, z), rr_, .016, r, B, n=30) for z, rr_ in ((.12, .335), (.45, .375), (.78, .335))]
    for j in range(8): x = -1.75 + j * .48; k.limb((x, .35, .02), (x + q.uniform(-.14, .14), -.72, q.uniform(.75, 1.0)), .048, .042, w, B, n=8); k.spike((x, -.70, .86), (x + q.uniform(-.1, .1), -1.0, 1.12), .042, w, B, n=8)
    [arrow(k, (x, y, z), (q.uniform(-.25, .25), -1, .35)) for x, y, z in ((-1.3, -.05, .7), (-.9, -.1, .45), (.4, -.25, .5), (.7, -.15, 1.05), (1.35, -.2, .6), (-.5, -.05, .85))]; spear(k, (-.2, .6, .0), (.05, -.6, 1.45)); helmet(k, (.62, .10, 1.36), 1, (0, 10, 30))

@obj
def hall_nine_offering(k):
    q = random.Random(31); g = gold(); i = steel()
    for j in range(9): a = -1.25 + j * .31; c = V((sin(a) * 1.15, .9 - cos(a) * 1.1, .02)); d = V((sin(a), -cos(a), 0)); sword(k, c + d * .05 + V((0, 0, .02)), c - d * .72 + V((0, 0, .035)), i if j != 4 else gold(), .052)
    lantern(k, (0, .95, 0), 1.15, True); [k.lathe([(0, .0), (.07, 0), (.075, .012), (0, .016)], (q.uniform(-.7, .7), q.uniform(.5, 1.25), .003 * j), g, B, 14) for j in range(16)]; k.ring((.35, .75, .05), .11, .016, g, B, n=26); [k.spike(V((.35, .75, .05)) + p, V((.35, .75, .14)) + p * 1.1, .02, g, B, n=6) for p in ring(7, .11)]; helmet(k, (-.45, .80, .12))

@obj
def hall_nine_lantern(k): lantern(k, (0, 0, .02), 1.5); [k.box((x, y, .012), (.12, .07, .008), mat('sooty glass', (.10, .10, .09), (.03, .03, .03), 4, .2, edge=(.4, .4, .38)), B, rot=(0, 0, a), bevel=0) for x, y, a in ((.3, -.2, 20), (.38, .08, 70), (-.28, -.25, 130))]; k.box((-.34, .14, .02), (.26, .34, .016), mat('page', (.62, .53, .36), (.38, .29, .17), 30, .9, stretch=(1, 8, 1)), B, rot=(0, 0, 25), bevel=.002)

@obj
def hall_nine_arrows(k): q = random.Random(17); [arrow(k, (q.gauss(0, .55), q.gauss(0, .5), -.05), (q.uniform(-.25, .25), q.uniform(-.75, -.35), 1), q.uniform(.6, .78)) for _ in range(15)]; [k.tube([V((x, y, .012)), V((x + cos(a) * .35, y + sin(a) * .35, .012))], .008, wood((.16, .11, .07)), B, 5) for x, y, a in ((-.6, .2, .4), (.4, -.5, 2.2), (.1, .6, 1.1))]
