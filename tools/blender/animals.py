"""The animals of the village. Front = -Y, standing on z = 0, metres. The body is one skin (melted together from balls and limbs);
horns, hooves, eyes, feathers are parts on top. In Unity Assets/Game/Editor/AnimalBuilder.cs gives them legs that walk (JOINTS here = the same numbers there)."""
import math, random
from mathutils import Vector as V
from objects import *
from objects import OBJ, B, T, cos, sin, obj, mat, horn, dim, lift, F


def hide(c, spots=None, rough=.86, name='hide'): return mat(name, c, dim(c, .45), 15, rough, edge=lift(c, 1.35), spots=spots, bump=.45, stretch=(1, 1, .45))
def nose(c=(.08, .05, .05)): return mat('nose', c, dim(c, .5), 18, .28)
def eye(): return mat('eye', (.02, .014, .01), (.01, .008, .006), 5, .06)
def hoof(c=(.07, .055, .045)): return mat('hoof', c, dim(c, .5), 14, .4, edge=lift(c, 1.6))


def leg(k, x, y, hip, r, front, foot=None, hoofy=True, knee=.5):
    """a leg of a four footed animal: thigh, knee or hock, shin, foot"""
    s = 1 if front else -1; a = V((x, y, hip)); b = V((x * 1.02, y + (.02 if front else -.05) * hip, hip * knee)); c = V((x * 1.02, y + (.0 if front else .10) * hip, hip * (knee - .12 if front else knee - .14))); d = V((x * 1.02, y + (.0 if front else .04) * hip, hip * .13)); e = V((x * 1.02, y - .05 * hip, .045))
    k.limb(a, b, r * (1.0 if front else 1.3), r * .62, bulge=r * .18, at=.25); k.limb(b, c, r * .62, r * .52); k.limb(c, d, r * .52, r * .40); k.limb(d, e, r * .43, r * .5)
    if hoofy: [k.lathe([(0, .07 * hip + .02), (r * .46, .07 * hip + .015), (r * .62, 0), (0, 0)], (e.x + t * r * .24, e.y - r * .1, 0), foot, B, 16, sq=(.62, 1.1)) for t in (-1, 1)]
    else: k.ball((e.x, e.y - r * .25, r * .42), (r * .62, r * .95, r * .44)); [k.ball((e.x + t * r * .36, e.y - r * .95, r * .33), (r * .2, r * .34, r * .27), seg=10) for t in (-1, 0, 1)]; [k.spike((e.x + t * r * .36, e.y - r * 1.2, r * .3), (e.x + t * r * .36, e.y - r * 1.5, r * .12), r * .08, foot, B, n=6) for t in (-1, 0, 1)]


def head(k, at, tip, r0, r1, n, wide=1.0):
    """skull, muzzle, eyes and nose holes; at = middle of the skull, tip = end of the muzzle"""
    a, b = V(at), V(tip); d = (b - a).normalized(); up = V((1, 0, 0)).cross(d); up = -up if up.z < 0 else up; k.ball(a, (r0 * wide, r0 * 1.08, r0)); k.limb(a + d * r0 * .3, b - d * r1 * .6, r0 * .84, r1); k.ball(b - d * r1 * .5, (r1 * 1.04, r1 * .95, r1 * .92)); e = eye(); w = mat('shine', (.9, .9, .9), (.8, .8, .8), 5, .1)
    for x in (-1, 1):
        p = a + d * r0 * .55 + up * r0 * .42 + V((x * r0 * .70 * wide, 0, 0)); k.ball(p + up * r0 * .05, (r0 * .22, r0 * .3, r0 * .2)); k.ball(p + V((x * r0 * .09, 0, 0)), r0 * .155, e, B, seg=14); k.ball(p + V((x * r0 * .22, 0, 0)) + up * r0 * .07 + d * r0 * .05, r0 * .035, w, B, seg=8)
        k.ball(b + V((x * r1 * .42, 0, 0)) + up * r1 * .25 + d * r1 * .28, (r1 * .14, r1 * .12, r1 * .2), nose((.02, .01, .01)), B, seg=10)
    return a, b, d, up


def ear(k, at, to, w, m, inner=None):
    a, b = V(at), V(to); k.tube([a, a.lerp(b, .35), a.lerp(b, .75), b], [w * .45, w, w * .62, w * .06], m, B, 14, flat=.28)
    if inner: o = V((0, -w * .24, 0)); k.tube([a.lerp(b, .15) + o, a.lerp(b, .45) + o, a.lerp(b, .85) + o], [w * .3, w * .62, w * .1], inner, B, 10, flat=.2)


def curls(k, c, r, n, s, seed=1, keep=None, m=None):
    """wool: many small balls on an egg"""
    q = random.Random(seed); c = V(c)
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; a = i * 2.39996; w = math.sqrt(1 - z * z); p = V((cos(a) * w * r[0], sin(a) * w * r[1], z * r[2]))
        if keep and not keep(c + p): continue
        f = s * q.uniform(.75, 1.25); k.ball(c + p * .97, (f, f, f * .9), m, None if m is None else B, seg=8)


@obj
def village_sheep(k):
    w = mat('wool', (.72, .67, .56), (.42, .36, .27), 26, .95, edge=(.86, .82, .73), bump=.8); d = hide((.075, .06, .052), name='face'); h = hoof(); c = (0, .02, .56); r = (.235, .40, .235); k.ball(c, r, seg=30); curls(k, c, r, 330, .043, 3, lambda p: p.z > .33); curls(k, (0, -.36, .70), (.145, .13, .15), 90, .036, 5); k.ball((0, -.36, .70), (.14, .12, .14)); curls(k, (0, -.50, .905), (.07, .07, .045), 34, .026, 8); curls(k, (0, .44, .55), (.045, .05, .11), 30, .028, 9)
    main = k.body; k.body = []
    for x in (-.125, .125): leg(k, x, -.24, .40, .058, True, h); leg(k, x, .27, .40, .058, False, h)
    head(k, (0, -.50, .83), (0, -.70, .73), .092, .055, None, .92)
    for o in k.body: o.data.materials.clear(); o.data.materials.append(d); o['bone'] = B
    k.parts += k.body; k.body = main; [ear(k, (x * .075, -.47, .86), (x * .21, -.47, .82), .036, d) for x in (-1, 1)]
    return dict(skin=w, voxel=.0125, smooth=1, amp=.002, scale=20, tris=9000)


@obj
def village_goat(k):
    s = hide((.40, .30, .20), spots=((.80, .76, .66), .9, .5)); h = hoof(); n = horn(); f = hide((.70, .65, .55), name='beard'); k.tube([(0, .40, .60), (0, .30, .60), (0, .05, .57), (0, -.18, .58), (0, -.33, .62)], [.10, .15, .175, .16, .10], n=26); k.ball((0, .28, .60), (.135, .15, .15)); k.ball((0, -.22, .59), (.135, .15, .17)); k.limb((0, -.27, .65), (0, -.46, .86), .105, .068, n=18)
    for x in (-.10, .10): leg(k, x, -.23, .46, .055, True, h); leg(k, x, .29, .46, .058, False, h)
    a, b, d, u = head(k, (0, -.50, .91), (0, -.69, .82), .075, .046, None, .9)
    for x in (-1, 1): k.tube([(x * .034, -.465, .96), (x * .05, -.42, 1.06), (x * .075, -.33, 1.12), (x * .10, -.24, 1.10), (x * .115, -.19, 1.04)], [.024, .021, .016, .010, .002], n, B, 12); [k.ring((x * q, y, z), t, .0035, n, B, axis='Y', n=14) for q, y, z, t in ((.043, -.443, 1.01, .0225), (.058, -.39, 1.09, .0195), (.078, -.325, 1.12, .0165))]; ear(k, (x * .06, -.47, .925), (x * .19, -.46, .89), .03, s, nose((.45, .25, .22)))
    F.fur(k, f, [((q * .012, -.63 + abs(q) * .008, .79), (q * .06, -.12, -1), B, 1) for q in range(-3, 4)], .13, .008); F.fur(k, f, [((0, .42, .68), (q * .3, .6, .8), B, 1) for q in (-1, 0, 1)], .10, .012); F.fur(k, s, [((q * .02, .3 - j * .1, .755), (q * .2, .7, .3), B, 1) for j in range(6) for q in (-1, 0, 1)], .045, .006); k.ball((0, .20, .43), (.06, .075, .06), nose((.55, .32, .28)), B)
    return dict(skin=s, voxel=.0085, smooth=4, amp=.0025, scale=14, tris=9000)


@obj
def village_cow(k):
    s = hide((.78, .73, .65), spots=((.05, .03, .022), .10, .52)); h = hoof(); n = mat('horn', (.55, .48, .36), (.2, .16, .11), 14, .4, stretch=(1, 1, 3)); p = nose((.42, .24, .22)); k.tube([(0, .84, 1.12), (0, .62, 1.12), (0, .2, 1.03), (0, -.25, 1.04), (0, -.55, 1.12)], [.21, .31, .37, .34, .22], n=32); k.ball((0, .58, 1.15), (.30, .28, .27)); k.ball((0, -.40, 1.05), (.29, .28, .34)); [k.ball((x * .17, .66, 1.32), (.09, .12, .07)) for x in (-1, 1)]; k.tube([(0, .7, 1.40), (0, 0, 1.36), (0, -.5, 1.36)], [.05, .05, .06], n=12)
    k.limb((0, -.50, 1.18), (0, -.86, 1.34), .22, .155, n=22); k.tube([(0, -.45, .82), (0, -.68, .96), (0, -.86, 1.14)], [.07, .065, .05], n=12, flat=.4)
    for x in (-.20, .20): leg(k, x, -.42, .80, .115, True, h, knee=.52); leg(k, x, .58, .84, .125, False, h, knee=.56)
    head(k, (0, -.98, 1.40), (0, -1.33, 1.17), .15, .10, None, .95); k.ball((0, -1.31, 1.175), (.108, .062, .092), p, B, seg=20)
    for x in (-1, 1): k.tube([(x * .09, -.93, 1.52), (x * .19, -.93, 1.56), (x * .265, -.96, 1.64), (x * .275, -.98, 1.73)], [.034, .029, .018, .003], n, B, 14); ear(k, (x * .13, -.92, 1.45), (x * .37, -.90, 1.41), .062, s, p)
    k.ball((0, .40, .68), (.15, .18, .12), p, B, seg=24); [k.limb((x * .07, y, .60), (x * .075, y, .52), .021, .015, p, B, n=8) for x in (-1, 1) for y in (.33, .47)]
    k.tube([(0, .90, 1.32), (0, .99, 1.22), (0, 1.0, .95), (0, .98, .72)], [.045, .033, .022, .018], s, B, 10); F.fur(k, hide((.10, .055, .035), name='tuft'), [((0, .98, .70 - j * .025), (cos(a) * .22, sin(a) * .22, -1), B, 1) for j in range(4) for a in (0, 1.5, 3, 4.5)], .16, .013); F.fur(k, s, [((x * .025, -.95, 1.545), (x * .3, -.8, .25), B, 1) for x in range(-3, 4)], .09, .012)
    m = metal('brass'); k.ring((0, -.66, 1.235), .235, .017, leather((.22, .07, .04)), B, axis='Y', sq=(.86, 1.12)); k.lathe([(.0, .0), (.022, 0), (.03, -.03), (.05, -.10), (.055, -.115), (0, -.105)], (0, -.70, .97), m, B, 20)
    return dict(skin=s, voxel=.015, smooth=5, amp=.005, scale=7, tris=9500)


@obj
def village_pig(k):
    s = hide((.70, .40, .35), spots=((.17, .11, .10), 1.3, .30), rough=.7); h = hoof((.16, .10, .09)); p = nose((.62, .29, .27)); k.tube([(0, .46, .46), (0, .34, .47), (0, .05, .43), (0, -.25, .45), (0, -.42, .50)], [.11, .20, .235, .205, .14], n=30); k.ball((0, .30, .48), (.19, .19, .19)); k.ball((0, -.24, .46), (.185, .18, .20))
    for x in (-.115, .115): leg(k, x, -.24, .33, .066, True, h); leg(k, x, .29, .34, .072, False, h)
    head(k, (0, -.50, .53), (0, -.72, .43), .125, .066, None, 1.0); [k.ball((x * .085, -.56, .45), (.06, .08, .07)) for x in (-1, 1)]; k.tube([(0, -.715, .435), (0, -.755, .42)], [.062, .066], p, B, 22, flat=.85); [k.ball((x * .024, -.757, .425), (.0115, .009, .017), nose((.05, .015, .015)), B, seg=10) for x in (-1, 1)]
    for x in (-1, 1): k.tube([(x * .075, -.45, .62), (x * .12, -.50, .70), (x * .14, -.58, .69), (x * .135, -.64, .63)], [.045, .07, .05, .006], s, B, 16, flat=.18)
    k.tube([V((cos(t) * .032, .52 + t * .011, .53 + sin(t) * .032)) for t in [j * .5 for j in range(19)]], [.015 - .0006 * j for j in range(19)], s, B, 8); F.fur(k, hide((.42, .22, .18), name='bristle'), [((q * .015, .3 - j * .055, .665 + .01 * sin(j)), (q * .2, .8, .55), B, 1) for j in range(14) for q in (-1, 0, 1)], .038, .0035)
    return dict(skin=s, voxel=.0085, smooth=5, amp=.0025, scale=12, tris=9000)


@obj
def village_dog(k):
    s = hide((.34, .20, .095), spots=((.055, .04, .035), .7, .5)); c = hide((.70, .60, .45), name='chest fur'); e = nose((.03, .025, .025)); k.tube([(0, .33, .50), (0, .22, .51), (0, .0, .49), (0, -.18, .49), (0, -.28, .54)], [.075, .105, .108, .135, .095], n=24); k.ball((0, -.17, .47), (.115, .13, .15)); k.ball((0, .24, .49), (.10, .11, .11)); k.limb((0, -.24, .56), (0, -.36, .70), .09, .068, n=18)
    for x in (-.075, .075): leg(k, x, -.19, .42, .046, True, e, False); leg(k, x, .24, .43, .054, False, e, False)
    head(k, (0, -.40, .745), (0, -.60, .685), .080, .039, None, .95); k.ball((0, -.606, .705), (.021, .018, .016), e, B, seg=14); k.tube([(0, -.42, .69), (0, -.56, .655)], [.042, .026], n=12, flat=.6); k.tube([(0, -.55, .652), (0, -.60, .642), (0, -.615, .615)], [.017, .018, .006], nose((.6, .18, .17)), B, 10, flat=.3)
    for x in (-1, 1): ear(k, (x * .052, -.365, .79), (x * .085, -.355, .925), .036, s, nose((.35, .18, .15)))
    k.tube([(0, .33, .54), (0, .46, .60), (0, .53, .73), (0, .49, .85), (0, .40, .88)], [.034, .042, .046, .038, .01], s, B, 14); q = random.Random(4); F.fur(k, c, [((q.uniform(-.07, .07), -.27 - q.uniform(0, .02), .60 - .012 * j), (q.uniform(-.4, .4), -.5, -1), B, 1) for j in range(16) for _ in 'ab'], .06, .007); F.fur(k, s, [((x * .085, -.30 + .012 * j, .66 - .012 * j), (x * .8, .5, -.6), B, 1) for x in (-1, 1) for j in range(10)], .05, .006)
    k.ring((0, -.295, .625), .098, .011, leather((.35, .05, .04)), B, axis='Y', sq=(.9, 1.0)); k.ball((0, -.385, .555), (.016, .007, .018), gold(), B, seg=14)
    return dict(skin=s, voxel=.0068, smooth=4, amp=.0018, scale=20, tris=9000)


@obj
def village_cat(k):
    s = hide((.50, .25, .09), spots=((.20, .085, .03), 2.2, .5)); w = hide((.80, .74, .64), name='white fur'); p = nose((.62, .28, .26)); k.tube([(0, .19, .245), (0, .11, .25), (0, -.02, .235), (0, -.12, .24), (0, -.18, .27)], [.045, .064, .068, .062, .045], n=22); k.limb((0, -.15, .275), (0, -.205, .325), .048, .04, n=14); n = nose((.03, .025, .025))
    for x in (-.038, .038): leg(k, x, -.11, .205, .024, True, n, False); leg(k, x, .145, .21, .029, False, n, False)
    k.ball((0, -.235, .355), (.060, .055, .053)); k.ball((0, -.280, .338), (.034, .026, .024)); e = mat('cat eye', (.45, .62, .10), (.2, .35, .05), 9, .08)
    for x in (-1, 1):
        k.ball((x * .027, -.281, .368), .0098, e, B, seg=14); k.ball((x * .0275, -.2890, .368), (.0026, .004, .0078), eye(), B, seg=8); k.spike((x * .036, -.225, .392), (x * .049, -.215, .452), .024, s, B, n=10); k.spike((x * .036, -.236, .395), (x * .047, -.226, .438), .015, p, B, n=8)
        [k.tube([(x * .018, -.300, .333), (x * .075, -.300, .338 + t), (x * .105, -.29, .328 + t * 2)], .0009, w, B, 6) for t in (-.008, 0, .008)]; k.ball((x * .012, -.300, .332), (.015, .010, .012), w, B, seg=12)
    k.ball((0, -.307, .3425), (.0065, .005, .005), p, B, seg=10); k.ball((0, -.17, .275), (.036, .030, .042), w, B, seg=16); k.tube([(0, .19, .265), (0, .27, .27), (0, .33, .33), (0, .34, .42), (0, .31, .48)], [.020, .019, .019, .018, .010], s, B, 12)
    return dict(skin=s, voxel=.0038, smooth=4, amp=.0008, scale=30, tris=8500)


def _bird(k, c, wing, tail, tall, cock):
    s = mat('feathers', c, dim(c, .4), 30, .8, edge=lift(c, 1.5), bump=.6, stretch=(1, 1, .5)); w = mat('wing', wing, dim(wing, .4), 24, .7, edge=lift(wing, 1.7), stretch=(1, 3, 1)); t = mat('tail', tail, dim(tail, .35), 20, .5, edge=lift(tail, 1.9), stretch=(1, 3, 1)); r = mat('comb', (.62, .045, .03), (.32, .015, .012), 24, .5); y = mat('beak', (.72, .42, .09), (.42, .2, .04), 20, .4); z = tall
    k.ball((0, .02, z), (.098, .145, .10), rot=(12, 0, 0), seg=26); k.ball((0, -.075, z + .015), (.078, .08, .085)); k.tube([(0, -.08, z + .03), (0, -.125, z + .11), (0, -.135, z + .17), (0, -.14, z + .21)], [.068, .040, .028, .030], n=20); k.ball((0, -.148, z + .218), (.032, .038, .034)); k.tube([(0, .1, z + .03), (0, .17, z + .08)], [.07, .03], n=16)
    q = random.Random(2)
    def quill(a, d, L, wd, m, up=V((0, 0, 1)), bend=.12):
        a = V(a); d = V(d).normalized(); x = d.cross(up).normalized(); u = x.cross(d); n = 7; vs = []; fs = []
        for i in range(n + 1): f = i / n; h = wd * math.sin(math.pi * min(1, .16 + f * .84)) ** .6 * (1 if i < n else .15); p = a + d * L * f - u * bend * L * f * f; vs += [p - x * h - u * h * .25, p + u * .0015, p + x * h - u * h * .25]
        for i in range(n): fs += [(i * 3, i * 3 + 1, i * 3 + 4, i * 3 + 3), (i * 3 + 1, i * 3 + 2, i * 3 + 5, i * 3 + 4)]
        o = k.mesh('quill', vs, fs, m, B); md = o.modifiers.new('t', 'SOLIDIFY'); md.thickness = .0022; o['raw'] = 1
    for x in (-1, 1):
        k.ball((x * .080, .01, z + .012), (.024, .105, .064), w, B, rot=(8, 0, 0), seg=20); [quill((x * (.099 + .002 * j), -.065 + .021 * i - j * .01, z + .045 - .030 * j), (x * -.10, 1, -.22 - .06 * j), .075 + .012 * i, .013, w, up=V((x, 0, .25)), bend=.05) for j in range(4) for i in range(5)]
        k.limb((x * .042, .015, z - .06), (x * .046, .0, z * .36), .034, .012); a = V((x * .046, .0, z * .38)); e = V((x * .048, -.008, .012)); k.tube([a, a.lerp(e, .5), e], [.0085, .0075, .009], y, B, 10); [k.tube([e, e + V((sin(g) * .035, -cos(g) * .035, .002)), e + V((sin(g) * .062, -cos(g) * .062, -.006))], [.0072, .0055, .0016], y, B, 8) for g in (-.5, 0, .5, 3.14)]
        k.ball((x * .029, -.158, z + .228), .0068, eye(), B, seg=12); k.ball((x * .025, -.156, z + .218), (.010, .016, .016), r, B, seg=12); k.ball((x * .010, -.175, z + (.165 if cock else .185)), (.008, .010, .024 if cock else .014), r, B, seg=12)
        if cock: k.spike(a.lerp(e, .55), a.lerp(e, .55) + V((0, .03, .006)), .005, y, B, n=6)
    k.spike((0, -.178, z + .217), (0, -.222, z + .206), .0135, y, B, n=10); h = .036 if cock else .018; [k.spike((0, -.170 + .016 * i, z + .240), (0, -.172 + .021 * i, z + .252 + h * (1 - abs(i - 2) * .22)), .0105, r, B, n=8) for i in range(5)]; k.tube([(0, -.176, z + .243), (0, -.105, z + .238)], .0075, r, B, 8)
    if cock:
        for i in range(13): a = (i - 6) / 6; quill((a * .022, .150, z + .075), (a * .22, .55, 1.0 - .55 * abs(a) - .1 * (i % 3)), .23 + .05 * q.random(), .016, t, up=V((0, -1, .3)), bend=.62)
        [quill((cos(a) * .040, -.122 + sin(a) * .040, z + .165), (cos(a) * .55, sin(a) * .55 + .1, -1), .095, .010, mat('neck', (.66, .33, .07), (.33, .12, .02), 20, .6), up=V((cos(a), sin(a), 0)), bend=-.1) for a in [j * T / 18 for j in range(18)]]
    else: [quill((((i % 5) - 2) * .012, .145, z + .07 + .008 * (i // 5)), (((i % 5) - 2) * .16, .75, .75 - .12 * (i // 5)), .10, .018, t, up=V((0, -1, .8)), bend=.1) for i in range(10)]
    F.fur(k, s, [((cos(a) * .088, .02 + sin(a) * .13, z - .055 - .02 * (j % 2)), (cos(a) * .3, .5, -.8), B, 1) for j, a in enumerate([j * T / 26 for j in range(26)])], .032, .008)
    return dict(skin=s, voxel=.0045, smooth=3, amp=.0014, scale=48, tris=7000)


@obj
def village_hen(k): return _bird(k, (.62, .42, .24), (.36, .17, .07), (.20, .10, .05), .235, False)
@obj
def village_rooster(k): return _bird(k, (.30, .07, .035), (.42, .16, .04), (.025, .085, .07), .285, True)
