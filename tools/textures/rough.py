"""Roughness maps for the stone, wood and earth photos, made on this PC from the colour and the normal picture.
   python rough.py list.txt out      list.txt: name|colour picture|normal picture  (AgentScripts: ng.sh run CraftRun CraftRun.List)
   R = roughness against the average (128 = average, bright = rougher), G = height against the surroundings (128 = flat, dark = crack), B = 0.
   How: the normals are slopes; Frankot and Chellappa (1988) turn slopes into heights with one Fourier transform, seamless because the photo repeats. Cracks hold dust (rough), worn tops are smooth, dark wet-looking stone is smoother than pale dusty stone."""
import sys, os, numpy as np
from PIL import Image
def blur(a, s):
    h, w = a.shape; y = np.fft.fftfreq(h)[:, None]; x = np.fft.rfftfreq(w)[None]; return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * s) ** 2 * (x * x + y * y)), s=a.shape)
def one(name, col, nrm, out, size=1024):
    c = np.asarray(Image.open(col).convert('RGB').resize((size, size), Image.LANCZOS), np.float32) / 255; n = np.asarray(Image.open(nrm).convert('RGB').resize((size, size), Image.LANCZOS), np.float32) / 127.5 - 1
    p, q = -n[..., 0] / np.maximum(n[..., 2], .2), n[..., 1] / np.maximum(n[..., 2], .2); u = np.fft.fftfreq(size)[None] * 2 * np.pi; v = np.fft.fftfreq(size)[:, None] * 2 * np.pi; k = u * u + v * v; k[0, 0] = 1
    z = np.real(np.fft.ifft2((-1j * u * np.fft.fft2(p) - 1j * v * np.fft.fft2(q)) / k)); norm = lambda a: (a - a.mean()) / (a.std() + 1e-6)
    hole = norm(z - blur(z, size / 28)); fine = norm(np.sqrt(np.maximum(blur((n[..., 0] ** 2 + n[..., 1] ** 2), 3), 0))); lum = c @ np.array([.3, .55, .15], np.float32); pale = norm(lum - blur(lum, size / 6))
    r = .5 + .085 * np.clip(-hole, -2.2, 2.2) + .07 * np.clip(fine, -2, 2) + .06 * np.clip(pale, -2, 2); g = .5 + .5 * np.tanh(hole * .55) * .8
    Image.fromarray((np.clip(np.stack([r, g, np.zeros_like(r)], -1), 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{name}_Rough.jpg', quality=88); return f'{name} rough {r.std():.3f} height {g.std():.3f}'
if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    L = [l.strip().split('|') for l in open(sys.argv[1], encoding='utf-8-sig') if l.strip()]; os.makedirs(sys.argv[2], exist_ok=True); L = [l for l in L if len(sys.argv) > 3 or not os.path.exists(f'{sys.argv[2]}/{l[0]}_Rough.jpg')]
    with ProcessPoolExecutor(3) as e: [print(r) for r in e.map(one, *zip(*[(*l, sys.argv[2]) for l in L]))] if L else print('all there')
