"""The paint pass: gives finished models depth that is seen from the game camera. Shape, skeleton and size stay as they are; only the colour and shine pictures change.
  blender -b -P paint.py -- dump <Models/Remodel> <work folder> <name> ...     where every point of the picture lies on the body
  python paint.py <Models/Remodel> <work folder> [--out folder] <name> ...     paints (first pictures are kept in <work folder>/before, so it can run again and again)
What it does: folds and seams darker, worn edges lighter, head and chest lighter than legs (the eye goes to the face), dust on the feet, belly paler than the back, patches of slightly other colour, cool shadows and warm light."""
import sys, os
import numpy as np

def dump(root, work, names):
    import bpy
    for n in names:
        f = os.path.join(root, n, n + '.fbx'); bpy.ops.wm.read_factory_settings(use_empty=True)
        try: bpy.ops.import_scene.fbx(filepath=f)
        except Exception as e: print('NO', n, e); continue
        bpy.context.view_layer.update(); U, P, N = [], [], []; body = any(o.type == 'ARMATURE' for o in bpy.data.objects)
        for o in bpy.data.objects:
            if o.type != 'MESH' or not o.data.uv_layers: continue
            m = o.data; m.calc_loop_triangles(); t = np.zeros(len(m.loop_triangles) * 3, np.int32); m.loop_triangles.foreach_get('loops', t); mi = np.zeros(len(m.loop_triangles), np.int32); m.loop_triangles.foreach_get('material_index', mi); skin = np.array([not (x and x.name.startswith('Glow')) for x in m.materials] or [True])[mi]; t = t.reshape(-1, 3)[skin].ravel();   # eyes and lamps have no place on the picture
            uv = np.zeros(len(m.loops) * 2, np.float32); m.uv_layers[0].data.foreach_get('uv', uv); vi = np.zeros(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', vi)
            co = np.zeros(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', co); W = np.array(o.matrix_world); co = co.reshape(-1, 3) @ W[:3, :3].T + W[:3, 3]; T = co[vi[t]].reshape(-1, 3, 3); q = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); q /= np.linalg.norm(q, axis=1, keepdims=True) + 1e-9; U.append(uv.reshape(-1, 2)[t].reshape(-1, 3, 2)); P.append(T); N.append(q)
        if U: np.savez_compressed(os.path.join(work, n + '.npz'), uv=np.concatenate(U), p=np.concatenate(P).astype(np.float32), n=np.concatenate(N).astype(np.float32), body=body); print('DUMP', n, len(np.concatenate(U)), body)

def blur(a, r):
    """three box blurs are as good as a gauss (no scipy on this computer)"""
    k = max(1, int(round(r * .95))); a = a.astype(np.float32)
    for ax in (0, 1):
        for _ in range(3): c = np.cumsum(np.concatenate([np.repeat(a.take([0], ax), k + 1, ax), a, np.repeat(a.take([-1], ax), k, ax)], ax), ax, dtype=np.float64); n = c.shape[ax]; a = ((c.take(range(2 * k + 1, n), ax) - c.take(range(0, n - 2 * k - 1), ax)) / (2 * k + 1)).astype(np.float32)
    return a

def fill(a, w):
    """holes take the mean of what lies around them"""
    lev = [(a * w[..., None], w)]
    while lev[-1][1].shape[0] > 2: x, y = lev[-1]; s = x.shape[0] // 2; lev.append((x.reshape(s, 2, s, 2, -1).sum((1, 3)), y.reshape(s, 2, s, 2).sum((1, 3))))
    o = lev[-1][0] / np.maximum(lev[-1][1], 1e-6)[..., None]
    for x, y in lev[-2::-1]: o = o.repeat(2, 0).repeat(2, 1); g = y > 0; o[g] = x[g] / y[g][..., None]
    return o

def noise(p, seed):
    """smooth noise in space, 0..1"""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); o = 0
    for c in range(8): d = np.array([c & 1, c >> 1 & 1, c >> 2]); j = i + d; h = (j[..., 0] * 73856093 ^ j[..., 1] * 19349663 ^ j[..., 2] * 83492791 ^ seed * 2654435) & 0xffffff; h = ((h * 1103515245 + 12345) >> 7 & 0xffff) / 65535; k = np.where(d > 0, f, 1 - f).prod(-1); o = o + h * k
    return o

def paint(root, work, out, n):
    from PIL import Image
    d = os.path.join(root, n); keep = os.path.join(work, 'before'); os.makedirs(keep, exist_ok=True); import shutil
    for k in ('Color.jpg', 'Mask.png'):
        b = os.path.join(keep, f'{n}_{k}')
        if not os.path.exists(b): shutil.copy2(os.path.join(d, f'{n}_{k}'), b)
    C = np.asarray(Image.open(os.path.join(keep, n + '_Color.jpg')).convert('RGB'), np.float32) / 255; S = C.shape[0]; Q = Image.open(os.path.join(d, n + '_Normal.jpg')).convert('RGB'); Q = Q.resize((S, S)) if Q.size[0] != S else Q; X = np.asarray(Q, np.float32) / 127.5 - 1; mi = Image.open(os.path.join(keep, n + '_Mask.png')); M = np.asarray(mi, np.float32) / 255
    z = np.load(os.path.join(work, n + '.npz')); uv, P, N = z['uv'], z['p'], z['n']; body = bool(z['body']); R = 512; rng = np.random.default_rng(1)
    e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; a = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]) + 1e-9; k = rng.choice(len(a), 900000, p=a / a.sum()); r = rng.random((900000, 2), np.float32); r = np.where(r.sum(1, keepdims=True) > 1, 1 - r, r); b = np.stack([1 - r.sum(1), r[:, 0], r[:, 1]], 1)[..., None]; q = (uv[k] * b).sum(1); pt = (P[k] * b).sum(1); x = np.clip((q[:, 0] * R).astype(int), 0, R - 1); y = np.clip(((1 - q[:, 1]) * R).astype(int), 0, R - 1)
    A = np.zeros((R, R, 6), np.float32); w = np.zeros((R, R), np.float32); np.add.at(A, (y, x), np.concatenate([pt, N[k]], 1)); np.add.at(w, (y, x), 1); A = fill(np.where(w[..., None] > 0, A / np.maximum(w, 1)[..., None], 0), (w > 0).astype(np.float32)); up = lambda t: np.stack([np.asarray(Image.fromarray(t[..., i].astype(np.float32)).resize((S, S), Image.BILINEAR)) for i in range(t.shape[-1])], -1) if t.ndim == 3 else np.asarray(Image.fromarray(t.astype(np.float32)).resize((S, S), Image.BILINEAR))
    lo, hi = np.percentile(pt, 1, 0), np.percentile(pt, 99, 0); H = np.clip((A[..., 2] - lo[2]) / max(1e-3, hi[2] - lo[2]), 0, 1); size = max(1e-3, (hi - lo).max()); sp = A[..., :3] / size * (7 if body else 5)
    big = up(noise(sp, 1) * .65 + noise(sp * 2.3 + 9, 2) * .35); fine = up(noise(sp * 7 + 4, 3)); hue = up(noise(sp * 1.4 + 20, 4)); Hs = up(H); nz = up(A[..., 5])
    # folds and edges, read from the relief at three sizes
    dv = np.gradient(X[..., 0], axis=1) - np.gradient(X[..., 1], axis=0); cur = 0
    for rad, g in ((1.2 * S / 2048, 1.0), (4 * S / 2048, 2.2), (13 * S / 2048, 5.0)): t = blur(dv, rad); cur = cur + t * g / (np.percentile(np.abs(t), 96) + .02 * g) * .4
    cav, edge = np.clip(-cur, 0, 1), np.clip(cur, 0, 1); metal = np.asarray(Image.fromarray(M[..., 0]).resize((S, S), Image.BILINEAR)); ao = np.asarray(Image.fromarray(M[..., 1]).resize((S, S), Image.BILINEAR))
    lum = (C * (.3, .55, .15)).sum(-1, keepdims=True); glow = (C.max(-1) > .8) & (C.max(-1) - C.min(-1) > .55)   # eyes, runes and gems stay
    D = lum + (C - lum) * 1.32; tint = (hue - .5)[..., None] * np.array([.42, -.05, -.36], np.float32); D = D * (1 + tint) * (.62 + .80 * big)[..., None]
    if body: g = np.interp(Hs, [0, .12, .35, .62, .8, 1], [.48, .58, .80, 1.14, 1.38, 1.44]); g = g * (1 - .22 * np.clip(nz, 0, 1)); mark = np.clip((up(noise(sp * (2.2, 2.2, 5.5) + 40, 5)) - .56) * 9, 0, 1) * np.clip(1 - metal * 2, 0, 1); g = g * (1 - .38 * mark); D *= g[..., None]; dust = np.clip((.20 - Hs) * 6 + (fine - .5) * 1.1, 0, 1)[..., None] * .55; D = D * (1 - dust) + np.array([.17, .135, .095], np.float32) * (.6 + .8 * fine[..., None]) * dust
    else: D *= np.interp(Hs, [0, .15, 1], [.72, .92, 1.08])[..., None]
    D *= 1 - .80 * cav[..., None] * np.array([.92, 1, 1.02], np.float32); D *= (.55 + .45 * np.clip(ao * 1.25, 0, 1))[..., None]; e = (edge * (.35 + .65 * fine) * (.42 + .35 * metal))[..., None]; D = D * (1 + 1.7 * e) + .09 * e * np.array([1.05, 1, .9], np.float32); D = np.where(glow[..., None], C, D); D = D / np.maximum(1, D.max(-1, keepdims=True))
    m = M.copy(); small = lambda t: np.asarray(Image.fromarray(t.astype(np.float32)).resize((m.shape[1], m.shape[0]), Image.BOX)); m[..., 3] = np.clip(m[..., 3] * (1 - .45 * small(cav)) * (1 + .25 * small(edge)) * (.88 + .24 * small(fine)), 0, 1)
    o = os.path.join(out, n) if out else d; os.makedirs(o, exist_ok=True); Image.fromarray((np.clip(D, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(o, n + '_Color.jpg'), quality=88, subsampling=0, optimize=True); mm = np.minimum(255, (m * 255 + 4) // 8 * 8).astype(np.uint8); Image.merge(mi.mode, [Image.fromarray(mm[..., i]) for i in range(mm.shape[2])]).save(os.path.join(o, n + '_Mask.png'), optimize=True); print('PAINTED', n, flush=True)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    if a[0] == 'dump': os.makedirs(a[2], exist_ok=True); dump(a[1], a[2], a[3:])
    else:
        out = None
        if '--out' in a: i = a.index('--out'); out = a[i + 1]; del a[i:i + 2]
        for n in a[2:]:
            try: paint(a[0], a[1], out, n)
            except Exception as e: print('FAULT', n, repr(e), flush=True)
