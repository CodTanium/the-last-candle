"""The monsters: what each one is made of. k = the kit from forge.py (parts, skeleton). Front is -Y, height about 1.8 m, arms straight out."""
import math, random, sys
from mathutils import Vector as V, noise
F = sys.modules['__main__']; mat = F.mat
MAKE = {}; BODY = {}
def maker(f): MAKE[f.__name__] = f; return f

def bone(): return mat('bone', (0.62, 0.54, 0.4), (0.3, 0.23, 0.15), 14, 0.6, bump=0.3)
def horn(): return mat('horn', (0.2, 0.16, 0.12), (0.06, 0.045, 0.035), 16, 0.4, edge=(0.5, 0.42, 0.3), stretch=(1, 1, 3))
def steel(c=(0.2, 0.21, 0.24)): return mat('steel', c, tuple(x * 0.4 for x in c), 11, 0.36, 0.9, edge=tuple(min(1, x * 2.6) for x in c), spots=((0.16, 0.07, 0.03), 0.7, 0.3))
def gold(): return mat('gold', (0.6, 0.36, 0.1), (0.22, 0.11, 0.03), 12, 0.32, 0.95, edge=(0.95, 0.72, 0.3))
def leather(c=(0.17, 0.09, 0.045)): return mat('leather', c, tuple(x * 0.4 for x in c), 14, 0.65)
def cloth(c, n='cloth'): return mat(n, c, tuple(x * 0.35 for x in c), 8, 0.92, bump=0.35, stretch=(1, 1, 0.4))
def glow(c, p=6.0, n='Glow'): return mat(n, c, c, glow=p)
def teeth(): return mat('teeth', (0.7, 0.62, 0.42), (0.4, 0.3, 0.16), 20, 0.4)
def mouth(): return mat('mouth', (0.09, 0.012, 0.012), (0.03, 0.004, 0.004), 20, 0.3)

def belt(k, m, metal, z, r, sq=(1, 0.8), y=0.0):
    k.ring((0, y, z), r, 0.022, m, 'Hips', sq=sq); k.ring((0, y, z - 0.016), r, 0.02, m, 'Hips', sq=sq); k.box((0, y - r * sq[1] - 0.018, z - 0.006), (0.075, 0.022, 0.07), metal, 'Hips'); k.box((0, y - r * sq[1] - 0.03, z - 0.006), (0.04, 0.014, 0.036), m, 'Hips')
def wraps(k, m, b, a, c, r0, r1, n=5):
    a = V(a); c = V(c)
    for i in range(n):
        t = i / (n - 1); p = a.lerp(c, t); d = (c - a).normalized(); q = p + d * 0.02; u = V((0, 0, 1)) if abs(d.z) < 0.7 else V((1, 0, 0)); s = d.cross(u).normalized(); w = s.cross(d); r = r0 + (r1 - r0) * t; pts = [p + (s * math.cos(x) + w * math.sin(x)) * r + d * 0.02 * math.sin(x + i) for x in [j * math.tau / 20 for j in range(21)]]; k.tube(pts, 0.012, m, b, 6, 1.6, close=False)
def pauldron(k, m, rim, d, x, r=0.12, spikes=None, layers=2, up=0.03):
    U = k.J['UpperArm.' + d]
    for i in range(layers):
        c = U + V((0.02 * x + i * 0.05 * x, 0, up - i * 0.035)); rr = r * (1 - i * 0.12); k.ball(c, (rr, rr * 1.08, rr * 0.85), m, 'UpperArm.' + d, rot=(0, 24 * x, 0), seg=26, cut=lambda p: p.z > -0.02); k.ring(c + V((0.0, 0, -0.012)), rr * 1.02, 0.009, rim, 'UpperArm.' + d, sq=(1, 1.08))
    if spikes:
        for a, L in ((0, 0.12), (35, 0.09), (-35, 0.09)): q = math.radians(a); o = U + V((0.03 * x, math.sin(q) * r * 0.9, up + math.cos(q) * r * 0.8)); k.spike(o, o + V((0.03 * x, math.sin(q) * L, math.cos(q) * L)), 0.022, spikes, 'UpperArm.' + d)
def skirtplates(k, m, z, r, n, w, h, sq=(1, 0.8)):
    for i in range(n): a = math.tau * i / n; k.box((math.cos(a) * r * sq[0], math.sin(a) * r * sq[1], z - h / 2), (0.014, w, h), m, 'Hips', rot=(0, -10, math.degrees(a)))

def skull(k, H, s, m, eye, jaw=0.0, b='Head', dark=None):
    """H = where the head bone starts"""
    q0 = k.q; k.q = 0.6; _skull(k, H, s, m, eye, jaw, b, dark); k.q = q0
def _skull(k, H, s, m, eye, jaw, b, dark):
    c = H + V((0, -0.01, 0.12 * s)); dark = dark or mouth(); k.ball(c + V((0, 0.018 * s, 0.02 * s)), (0.083 * s, 0.1 * s, 0.09 * s), m, b); k.ball(c + V((0, -0.05 * s, -0.03 * s)), (0.056 * s, 0.05 * s, 0.05 * s), m, b); k.ball(c + V((0, -0.06 * s, 0.032 * s)), (0.072 * s, 0.032 * s, 0.02 * s), m, b)
    for x in (1, -1):
        k.ball(c + V((0.033 * x * s, -0.082 * s, 0.003 * s)), (0.021 * s, 0.018 * s, 0.022 * s), dark, b, seg=14); k.ball(c + V((0.033 * x * s, -0.093 * s, 0.003 * s)), 0.0085 * s, eye, b, seg=10); k.ball(c + V((0.056 * x * s, -0.055 * s, -0.026 * s)), (0.018 * s, 0.032 * s, 0.013 * s), m, b); k.limb(c + V((0.056 * x * s, -0.005, -0.03 * s)), c + V((0.043 * x * s, -0.06 * s, (-0.088 - jaw) * s)), 0.013 * s, 0.013 * s, m, b, n=8)
    k.spike(c + V((0, -0.092 * s, -0.036 * s)), c + V((0, -0.1 * s, -0.008 * s)), 0.013 * s, dark, b, n=6); k.tube([c + V((x * 0.043 * s, -0.06 * s - (1 - x * x) * 0.036 * s, (-0.092 - jaw) * s)) for x in (-1, -0.5, 0, 0.5, 1)], 0.014 * s, m, b, 8); t = teeth()
    for i in range(7): x = (i - 3) / 3.4; y = -0.06 * s - (1 - x * x) * 0.038 * s; k.box(c + V((x * 0.037 * s, y, -0.066 * s)), (0.009 * s, 0.008 * s, 0.018 * s), t, b, bevel=0.002); k.box(c + V((x * 0.036 * s, y, (-0.078 - jaw) * s)), (0.0085 * s, 0.008 * s, 0.015 * s), t, b, bevel=0.002)

def bones(k, m, ribs=True, thick=1.0): k.q = 0.42; _bones(k, m, ribs, thick); k.q = 1.0   # many small parts: fewer sides each
def _bones(k, m, ribs, thick):
    J = k.J; H, N, Ch = J['Hips'], J['Neck'], J['Chest']; line = [H + V((0, 0.035, 0)), J['Spine'] + V((0, 0.03, 0)), Ch + V((0, 0.045, 0)), N + V((0, 0.03, -0.05)), J['Head'] + V((0, 0.01, 0))]
    for i in range(15):
        t = i / 14 * (len(line) - 1.001); a = int(t); p = line[a].lerp(line[a + 1], t - a); b = ('Hips', 'Spine', 'Chest', 'Neck')[min(a, 3)]; k.ball(p, (0.027 * thick, 0.026 * thick, 0.015), m, b, seg=12); k.spike(p + V((0, 0.02, 0)), p + V((0, 0.058, -0.012)), 0.011, m, b, n=6, k=4)
    for x in (1, -1):
        k.ball(H + V((0.065 * x, 0.015, 0.0)), (0.07, 0.03, 0.075), m, 'Hips', rot=(20, 28 * x, 25 * x), cut=lambda p: p.z > -0.05); k.ball(H + V((0.04 * x, -0.035, -0.055)), (0.045, 0.018, 0.022), m, 'Hips'); d = 'L' if x > 0 else 'R'
        if ribs:
            for i in range(7):
                z = Ch.z + 0.17 - i * 0.043; w = 0.135 * (1 - abs(i - 3) * 0.055) * (abs(J['UpperArm.L'].x) / 0.2); k.tube([V((math.sin(a) * w * x, 0.045 + (-math.cos(a) * -1 - 1) * 0.0 - (1 - math.cos(a)) * 0.075, z - a * 0.018)) + V((0, Ch.y, 0)) for a in [q * math.pi * (0.93 if i < 5 else 0.62) / 9 for q in range(10)]], 0.0105 * thick, m, 'Chest', 7)
            k.limb(V((0.02 * x, Ch.y - 0.085, J['Shoulder.L'].z + 0.02)), J['UpperArm.' + d] + V((0, 0, 0.02)), 0.012, 0.014, m, 'Chest', n=8); k.ball(J['UpperArm.' + d] + V((-0.07 * x, 0.075, -0.05)), (0.05, 0.012, 0.075), m, 'Chest', rot=(0, 12 * x, 12 * x))
        for a, b, r0, r1 in (('UpperArm.', 'LowerArm.', 0.019, 0.017), ('UpperLeg.', 'LowerLeg.', 0.026, 0.024)): A, B = J[a + d], J[b + d]; k.limb(A.lerp(B, 0.03), A.lerp(B, 0.96), r0 * thick * 1.25, r1 * thick * 1.25, m, a + d, bulge=-0.009, at=0.5, n=10)
        for a, b, r in (('LowerArm.', 'Hand.', 0.012), ('LowerLeg.', 'Foot.', 0.019)):
            A, B = J[a + d], J[b + d]; o = V((0, 0.016, 0)) if a[5] == 'A' else V((0.02 * x, 0.004, 0)); k.limb(A - o, B - o * 0.8, r * 1.3 * thick, r * 1.2 * thick, m, a + d, bulge=-0.004, at=0.5, n=8); k.limb(A + o, B + o * 0.8, r * thick, r * thick, m, a + d, bulge=-0.003, at=0.5, n=8)
        W, Q = J['Hand.' + d], J['HandEnd.' + d]; k.ball(W.lerp(Q, 0.12), (0.03, 0.03, 0.017), m, 'Hand.' + d, seg=12)
        for i in range(4): p = W.lerp(Q, 0.2) + V((0, (i - 1.5) * 0.017, 0)); a = W.lerp(Q, 0.62) + V((0, (i - 1.5) * 0.024, -0.005)); b = a + V((0.03 * x, 0, -0.03)); k.limb(p, a, 0.008, 0.008, m, 'Hand.' + d, n=6); k.limb(a, b, 0.008, 0.006, m, 'Hand.' + d, n=6); k.spike(b, b + V((0.004 * x, 0, -0.04)), 0.007, m, 'Hand.' + d, n=5, k=4)
        F0, O, E = J['Foot.' + d], J['Toes.' + d], J['ToesEnd.' + d]; k.ball(F0 + V((0, 0.03, -0.045)), (0.024, 0.04, 0.026), m, 'Foot.' + d, seg=12)
        for i in range(4): k.limb(F0 + V((0, -0.02, -0.03)), O + V(((i - 1.5) * 0.02, 0, 0)), 0.011, 0.009, m, 'Foot.' + d, n=6); k.limb(O + V(((i - 1.5) * 0.02, 0, 0)), E + V(((i - 1.5) * 0.026, 0.01, -0.006)), 0.009, 0.007, m, 'Toes.' + d, n=6)

def pointed_ear(k, m, x, at, L, up, back, r=0.03): a = V((at[0] * x, at[1], at[2])); k.spike(a, a + V((L * x, back, up)), r, m, None, bend=(0, -0.01, 0.015), n=8); k.body[-1].scale = (1, 1, 1)

@maker
def goblin(k):
    J = k.rig(leg=0.72, hipw=0.11, torso=0.5, shw=0.19, arm=0.62, neck=0.05, headr=0.17, hunch=0.14); s = mat('goblin skin', (0.2, 0.3, 0.09), (0.07, 0.12, 0.035), 11, 0.6, spots=((0.32, 0.3, 0.1), 1.2, 0.2)); cl = horn(); k.flesh(0.82, 0.07, 0.85, 0.82, 0.86, 0.9, cl, 1.35); H = J['Head']; c = H + V((0, -0.05, 0.11))
    k.ball(c, (0.125, 0.135, 0.12)); k.ball(c + V((0, -0.06, -0.07)), (0.095, 0.085, 0.055)); k.ball(c + V((0, -0.105, 0.03)), (0.11, 0.04, 0.028)); k.spike(c + V((0, -0.1, 0.0)), c + V((0, -0.27, -0.06)), 0.042, None, None, bend=(0, 0, 0.03)); k.ball(c + V((0, -0.215, -0.02)), (0.022, 0.03, 0.02))
    for x in (1, -1): k.ball(c + V((0.075 * x, -0.1, -0.03)), (0.04, 0.03, 0.03)); k.spike(c + V((0.1 * x, 0.0, 0.01)), c + V((0.36 * x, 0.06, 0.09)), 0.058, None, None, bend=(0, 0, 0.03), n=10); k.ball(c + V((0.17 * x, 0.015, 0.03)), (0.07, 0.016, 0.045), rot=(0, -18 * x, 0))
    e = glow((1.0, 0.62, 0.08), 5); k.eyes(c + V((0.047, -0.137, 0.004)), 0.02, e); k.ball(c + V((0, -0.128, -0.082)), (0.066, 0.02, 0.012), mouth(), 'Head'); t = teeth()
    for i, x in enumerate((-0.05, -0.032, -0.012, 0.012, 0.032, 0.05)): k.spike(c + V((x, -0.142 + abs(x) * 0.25, -0.09)), c + V((x * 1.05, -0.152 + abs(x) * 0.25, -0.058 if i % 2 else -0.064)), 0.008, t, 'Head', n=6, k=4)
    le = leather(); st = steel(); rag = cloth((0.24, 0.11, 0.06)); belt(k, le, st, J['Hips'].z + 0.03, 0.155, (1, 0.86), -0.01); k.tatters(J['Hips'].z + 0.02, 0.15, 0.25, rag, n=9, seed=4, sq=(1, 0.88)); wraps(k, rag, 'LowerArm.L', J['LowerArm.L'].lerp(J['Hand.L'], 0.35), J['LowerArm.L'].lerp(J['Hand.L'], 0.9), 0.048, 0.036); pauldron(k, le, st, 'R', -1, 0.105, layers=2); k.tube([V((-0.15, -0.09, J['Neck'].z - 0.08)), V((-0.02, -0.2, J['Chest'].z + 0.02)), V((0.11, -0.17, J['Hips'].z + 0.1)), V((0.15, -0.03, J['Hips'].z + 0.04))], 0.018, le, 'Chest', 6, 0.5)
    for i in range(3): k.spike(V((0.05 * (i - 1), -0.16, J['Neck'].z - 0.055)), V((0.055 * (i - 1), -0.185, J['Neck'].z - 0.11)), 0.012, t, 'Chest', n=6)
    k.blade('R', 0.42, 0.034, st, le, st, kind='dagger'); return dict(skin=s, amp=0.005, scale=11, fine=0.0018, voxel=0.0095)

@maker
def hobgoblin(k):
    J = k.rig(leg=0.88, hipw=0.115, torso=0.56, shw=0.26, arm=0.6, neck=0.07, headr=0.13, hunch=0.09); s = mat('hob skin', (0.38, 0.17, 0.07), (0.15, 0.055, 0.025), 10, 0.55, spots=((0.2, 0.07, 0.03), 1.0, 0.22)); k.flesh(1.12, 0.0, 1.25, 1.05, 1.18, 1.05, horn(), 1.1); c = J['Head'] + V((0, -0.035, 0.1))
    k.ball(c, (0.095, 0.11, 0.115)); k.ball(c + V((0, -0.045, -0.065)), (0.085, 0.075, 0.055)); k.ball(c + V((0, -0.092, 0.03)), (0.085, 0.03, 0.022)); k.ball(c + V((0, -0.11, -0.015)), (0.03, 0.03, 0.028)); k.limb(J['Neck'], J['Head'], 0.1, 0.085)
    for x in (1, -1): k.spike(c + V((0.08 * x, 0.01, 0.01)), c + V((0.21 * x, 0.06, 0.075)), 0.036, None, None, n=8); k.spike(c + V((0.045 * x, -0.105, -0.078)), c + V((0.062 * x, -0.13, 0.0)), 0.015, teeth(), 'Head', bend=(0.008 * x, -0.01, 0))
    k.eyes(c + V((0.036, -0.108, 0.006)), 0.0135, glow((1, 0.25, 0.05), 6)); k.ball(c + V((0, -0.107, -0.076)), (0.058, 0.018, 0.009), mouth(), 'Head'); hair = mat('hair', (0.05, 0.035, 0.03), (0.015, 0.01, 0.01), 20, 0.6); st = steel(); go = gold(); le = leather((0.14, 0.05, 0.03))
    F.fur(k, hair, [(c + V((0, 0.02 + math.cos(a) * 0.05, 0.11)) + V((math.sin(b) * 0.02, 0, 0)), (0, 0.5, 1), 'Head', 1.0) for a in [i * 0.5 for i in range(7)] for b in (0, 2, 4)], 0.15, 0.016); k.tube([c + V((0, 0.07, 0.1)), c + V((0, 0.17, 0.08)), c + V((0, 0.2, -0.05)), c + V((0, 0.17, -0.22))], [0.02, 0.032, 0.028, 0.006], hair, 'Head', 8)
    k.ball(J['Chest'] + V((0, -0.004, 0.045)), (0.255, 0.168, 0.2), st, 'Chest', seg=36, cut=lambda p: p.z < 0.14 and p.z > -0.17); k.ring(J['Chest'] + V((0, -0.004, -0.125)), 0.2, 0.014, go, 'Chest', sq=(1, 0.66)); k.ball(J['Chest'] + V((0, -0.17, 0.07)), (0.045, 0.02, 0.055), go, 'Chest'); k.both(lambda d, x: pauldron(k, st, go, d, x, 0.15, horn(), 3))
    k.both(lambda d, x: (k.limb(J['LowerArm.' + d].lerp(J['Hand.' + d], 0.3), J['LowerArm.' + d].lerp(J['Hand.' + d], 0.88), 0.069, 0.05, st, 'LowerArm.' + d), k.limb(J['LowerLeg.' + d].lerp(J['Foot.' + d], 0.12), J['LowerLeg.' + d].lerp(J['Foot.' + d], 0.85), 0.078, 0.058, st, 'LowerLeg.' + d), k.ball(J['LowerLeg.' + d] + V((0, -0.045, 0)), (0.05, 0.04, 0.06), go, 'LowerLeg.' + d))); z = J['Hips'].z + 0.05; belt(k, le, go, z, 0.185, (1, 0.78)); k.tatters(z - 0.01, 0.185, 0.36, cloth((0.3, 0.03, 0.02)), n=8, seed=2, sq=(1, 0.8)); skirtplates(k, st, z - 0.01, 0.2, 9, 0.085, 0.13, (1, 0.82)); k.blade('R', 0.78, 0.055, st, le, go, kind='cleaver'); return dict(skin=s, amp=0.005, scale=9)

@maker
def puglin(k):
    J = k.rig(leg=0.6, hipw=0.14, torso=0.55, shw=0.23, arm=0.52, neck=0.03, headr=0.17, hunch=0.12); s = mat('pig skin', (0.56, 0.27, 0.2), (0.27, 0.11, 0.08), 8, 0.5, spots=((0.2, 0.09, 0.06), 0.8, 0.22)); k.flesh(1.12, 0.17, 0.9, 0.98, 1.0, 1.05, horn(), 1.2); c = J['Head'] + V((0, -0.07, 0.1)); k.ball(c, (0.14, 0.14, 0.13)); k.ball(c + V((0, -0.07, -0.06)), (0.12, 0.09, 0.065)); k.limb(c + V((0, -0.09, -0.015)), c + V((0, -0.19, -0.03)), 0.062, 0.05); k.ball(c + V((0, -0.2, -0.03)), (0.062, 0.02, 0.052)); k.ball(c + V((0, 0.0, -0.11)), (0.15, 0.13, 0.06)); m = mouth(); t = teeth()
    for x in (1, -1): k.ball(c + V((0.023 * x, -0.219, -0.028)), (0.012, 0.007, 0.017), m, 'Head', seg=10); k.ball(c + V((0.07 * x, -0.11, 0.045)), (0.05, 0.035, 0.026)); k.ball(c + V((0.12 * x, -0.03, 0.12)), (0.055, 0.02, 0.075), rot=(35, 30 * x, 0)); k.spike(c + V((0.07 * x, -0.125, -0.075)), c + V((0.098 * x, -0.165, 0.02)), 0.02, t, 'Head', bend=(0.018 * x, -0.015, 0))
    k.eyes(c + V((0.062, -0.128, 0.022)), 0.0145, glow((1, 0.8, 0.2), 4)); le = leather((0.2, 0.11, 0.05)); st = steel((0.24, 0.17, 0.1)); z = J['Hips'].z + 0.02; belt(k, le, st, z, 0.25, (1, 0.95), -0.035); k.tatters(z - 0.01, 0.24, 0.26, cloth((0.2, 0.17, 0.08)), n=11, seed=8, sq=(1, 0.95), c=(0, -0.03)); pauldron(k, st, le, 'L', 1, 0.14, horn(), 2); k.ball(c + V((0, 0.012, 0.03)), (0.15, 0.152, 0.13), st, 'Head', seg=28, cut=lambda p: p.z > 0.035); k.ring(c + V((0, 0.012, 0.065)), 0.147, 0.013, le, 'Head'); k.spike(c + V((0, 0.012, 0.15)), c + V((0, 0.012, 0.25)), 0.026, st, 'Head'); wraps(k, le, 'LowerArm.R', J['LowerArm.R'].lerp(J['Hand.R'], 0.4), J['LowerArm.R'].lerp(J['Hand.R'], 0.95), 0.058, 0.044)
    p, f, b = k.blade('R', 0, 0, st, le, None, kind='club'); w = mat('wood', (0.22, 0.12, 0.055), (0.08, 0.04, 0.018), 9, 0.8, stretch=(6, 1, 6)); k.tube([p, p + f * 0.2, p + f * 0.45, p + f * 0.6], [0.018, 0.028, 0.06, 0.05], w, b, 10); [k.spike(p + f * (0.36 + 0.07 * (i % 3)) + V((math.cos(i * 1.3), 0, math.sin(i * 1.3))) * 0.045, p + f * (0.36 + 0.07 * (i % 3)) + V((math.cos(i * 1.3), 0, math.sin(i * 1.3))) * 0.115, 0.013, st, b, n=6, k=4) for i in range(10)]; return dict(skin=s, amp=0.006, scale=7)

@maker
def treant(k):
    J = k.rig(leg=0.72, hipw=0.15, torso=0.66, shw=0.27, arm=0.7, neck=0.05, headr=0.15, hunch=0.1, hand=0.22); s = mat('bark', (0.2, 0.125, 0.07), (0.05, 0.03, 0.018), 7, 0.92, edge=(0.42, 0.31, 0.2), spots=((0.13, 0.2, 0.05), 0.5, 0.35), bump=0.7, stretch=(3, 3, 0.8)); w = mat('branch', (0.2, 0.125, 0.07), (0.06, 0.035, 0.02), 9, 0.92, stretch=(3, 3, 1)); H = J['Hips']; Ch = J['Chest']; k.flesh(1.12, 0.0, 0.8, 1.15, 1.05, 1.1, None, 1.3, fingers=0); c = J['Head'] + V((0, -0.06, 0.09)); k.ball(c, (0.13, 0.13, 0.17)); k.limb(Ch, c, 0.17, 0.12); k.ball(c + V((0, -0.1, 0.06)), (0.11, 0.045, 0.03)); k.spike(c + V((0, -0.1, 0.03)), c + V((0, -0.24, -0.03)), 0.03, None, None); g = glow((0.75, 1.0, 0.15), 6); k.eyes(c + V((0.052, -0.137, 0.022)), 0.02, g); k.ball(c + V((0, -0.128, -0.07)), (0.055, 0.02, 0.025), mouth(), 'Head'); r = random.Random(5); lm = mat('leaf', (0.2, 0.3, 0.045), (0.05, 0.1, 0.015), 12, 0.8, edge=(0.45, 0.55, 0.12), spots=((0.4, 0.2, 0.03), 0.9, 0.25))
    def tree(a, d, L, rad, b, deep):
        a = V(a); d = V(d).normalized(); e = a + d * L; k.tube([a - d * 0.03, a.lerp(e, 0.4) + V((r.uniform(-1, 1), r.uniform(-1, 1), 0.3)) * L * 0.09, e], [rad, rad * 0.75, rad * 0.45], w, b, 8)
        if deep == 0:
            for _ in range(9): p = e + V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-0.6, 1))) * 0.075; leaf(p, V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-0.3, 1))).normalized(), 0.075, b)
        else:
            for _ in range(3): tree(a.lerp(e, r.uniform(0.6, 1.0)), d + V((r.uniform(-0.9, 0.9), r.uniform(-0.9, 0.9), r.uniform(-0.1, 0.7))), L * 0.68, rad * 0.55, b, deep - 1)
    def leaf(p, d, L, b): s2 = d.cross(V((0.3, 0.2, 1))).normalized() * L * 0.36; n = d.cross(s2).normalized() * L * 0.1; o = k.mesh('leaf', [p, p + d * L * 0.5 + s2 + n, p + d * L, p + d * L * 0.5 - s2 + n, p + d * L * 0.5], [(0, 1, 4), (0, 4, 3), (1, 2, 4), (4, 2, 3)], lm, b, False); md = o.modifiers.new('t', 'SOLIDIFY'); md.thickness = 0.004
    tree(c + V((0.05, 0.02, 0.12)), (0.5, 0.15, 1), 0.23, 0.04, 'Head', 2); tree(c + V((-0.05, 0.02, 0.12)), (-0.55, 0.1, 1), 0.23, 0.04, 'Head', 2); tree(c + V((0, 0.05, 0.13)), (0, 0.6, 1), 0.18, 0.034, 'Head', 1); k.both(lambda d, x: (tree(J['UpperArm.' + d] + V((0, 0.02, 0.05)), (0.5 * x, 0.3, 1), 0.2, 0.034, 'UpperArm.' + d, 1), [k.tube([J['Hand.' + d], J['HandEnd.' + d] + V((-0.04 * x, y, 0.0)), J['HandEnd.' + d] + V((0.04 * x, y * 1.7, -0.06)), J['HandEnd.' + d] + V((0.08 * x, y * 1.9, -0.17))], [0.042, 0.03, 0.02, 0.004], w, 'Hand.' + d, 8) for y in (-0.07, -0.022, 0.03, 0.075)]))
    for i in range(16): a = i * math.tau / 16; b = 'L' if math.cos(a) > 0 else 'R'; f = J['Foot.' + b]; k.tube([f + V((math.cos(a) * 0.03, math.sin(a) * 0.03, 0.02)), f + V((math.cos(a) * 0.12, math.sin(a) * 0.13, -0.055)), f + V((math.cos(a) * 0.2, math.sin(a) * 0.22, -0.08))], [0.035, 0.022, 0.004], w, 'Foot.' + b, 7)
    moss = mat('moss', (0.13, 0.2, 0.04), (0.04, 0.07, 0.015), 20, 0.95); k.both(lambda d, x: [k.ball(J['UpperArm.' + d] + V((r.uniform(-0.1, 0.12) * x, r.uniform(-0.06, 0.08), 0.075)), (0.05, 0.05, 0.02), moss, 'UpperArm.' + d, seg=12) for _ in range(5)]); k.ball(Ch + V((0, -0.165, 0.02)), (0.05, 0.02, 0.075), g, 'Chest', seg=14); return dict(skin=s, amp=0.012, scale=8, ridge=0.02, squash=(2.4, 2.4, 0.5), voxel=0.0115, smooth=2, fine=0.003, tris=9000)
