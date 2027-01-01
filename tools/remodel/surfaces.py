"""Seamless close-up pictures for the surfaces of house, fortress and portal pieces: weave, hammered metal, leather, clay, bone ...  python surfaces.py [names]
Out: src/game/Assets/Game/Models/Remodel/Surfaces/<name>_Color.jpg (middle = grey, so the tint of the material stays the same) and <name>_Normal.jpg. PortalBuilder.cs says which material uses which picture.
Everything is made here from numbers: own work, free to share."""
import numpy as np, sys, os
from PIL import Image
N = 512; T = np.pi * 2; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src', 'game', 'Assets', 'Game', 'Models', 'Remodel', 'Surfaces')
y, x = np.meshgrid(np.arange(N) / N, np.arange(N) / N, indexing='ij'); fx = np.fft.fftfreq(N, 1 / N)[None]; fy = np.fft.fftfreq(N, 1 / N)[:, None]
def noise(f, seed, sx=1.0, sy=1.0, wide=.5):
    """soft seamless noise, about f lumps over the picture, -1..1 (sx, sy > 1 = finer that way)"""
    k = np.hypot(fx / sx, fy / sy); w = np.exp(-((np.log(np.maximum(k, .5)) - np.log(f)) / wide) ** 2); w[0, 0] = 0; n = np.fft.ifft2(np.fft.fft2(np.random.default_rng(seed).normal(size=(N, N))) * w).real; return np.clip(n / (n.std() * 2.5), -1, 1)
def cloud(f, seed, n=4, **k): return sum(noise(f * 2 ** i, seed + i, **k) * .55 ** i for i in range(n)) / sum(.55 ** i for i in range(n))
def cells(n, seed, jit=1.0):
    """distance to the nearest and second point of a seamless scatter, number of the cell"""
    r = np.random.default_rng(seed); px, py, h = r.random((n, n)) * jit + (1 - jit) / 2, r.random((n, n)) * jit + (1 - jit) / 2, r.random((n, n)); X, Y = x * n, y * n; i, j = np.floor(X).astype(int), np.floor(Y).astype(int); a = np.full((N, N), 9.); b = a.copy(); c = a * 0
    for u in (-1, 0, 1):
        for v in (-1, 0, 1): I, J = (i + u) % n, (j + v) % n; d = np.hypot(i + u + px[J, I] - X, j + v + py[J, I] - Y); near = d < a; b = np.where(near, a, np.minimum(b, d)); a = np.where(near, d, a); c = np.where(near, h[J, I], c)
    return a, b, c
def step(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def save(name, h, c, relief=1.0, hue=None):
    """h = height (about 0..1), c = lightness round 0, hue = a second colour field -1..1"""
    c = c - c.mean(); L = np.clip(.5 + c, .05, .95); rgb = np.stack([L] * 3, -1)
    if hue is not None: rgb = rgb + hue[..., None] * np.array([.032, 0, -.034])
    rgb -= rgb.mean((0, 1)) - .5; gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * relief * 24; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * relief * 24; n = np.stack([-gx, gy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    os.makedirs(OUT, exist_ok=True); Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}_Color.jpg', quality=88); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(f'{OUT}/{name}_Normal.jpg', quality=90, subsampling=0); print('SURFACE', name)

def weave(k, warp=.0, seed=1):
    """threads over and under"""
    u = (x + warp * noise(5, seed)) * k; v = (y + warp * noise(5, seed + 9)) * k; i, j = np.floor(u).astype(int), np.floor(v).astype(int); a = np.sin(np.pi * (u - i)); b = np.sin(np.pi * (v - j)); over = (i + j) % 2; r = np.random.default_rng(seed); ti, tj = r.normal(size=k + 2), r.normal(size=k + 2); fib = noise(90, seed + 3, 3, .5) * over + noise(90, seed + 4, .5, 3) * (1 - over)
    h = np.where(over, a * (.55 + .45 * b), b * (.55 + .45 * a)); return h, np.where(over, ti[i % k], tj[j % k]), fib
def cloth(): h, t, f = weave(44, .004); w = cloud(3, 5); save('cloth', h * .32 + f * .05 + w * .25, (h - .5) * .24 + t * .028 + f * .05 + w * .09, .8, t * .3)
def linen(): h, t, f = weave(64, .006, 7); slub = np.clip(noise(22, 3, .25, 3), .3, 1) - .3; save('linen', h * .3 + f * .06 + slub * .5, (h - .5) * .2 + t * .05 + slub * .12 + cloud(3, 6) * .08, .8, t * .5)
def velvet(): p = noise(120, 1); w = cloud(4, 8); u = (x * 9) % 1; st = np.exp(-((u - .5) / .03) ** 2) * (np.sin(y * T * 60) > -.2); save('velvet', p * .1 + w * .5 + st * .12, p * .06 + w * .2 + st * .05, .7)
def leather(): a, b, c = cells(46, 2); g = step(0, .28, b - a); w = cloud(4, 3); cr = 1 - step(.0, .06, np.abs(noise(6, 21))); save('leather', g * .3 + w * .4 - cr * .18, (g - .6) * .22 + w * .16 + (c - .5) * .05 - cr * .12 + np.clip(noise(5, 31), .4, 1) * .12, .8, w)
def hammered():
    a, b, c = cells(13, 4, .8); d = np.clip(a / .75, 0, 1) ** 2; s = noise(70, 7, 4, .3); p = np.clip(noise(26, 9), .55, 1) - .55; w = cloud(3, 12); save('hammered', d * .38 - p * .8 + s * .03, d * .1 + s * .05 - p * .5 + w * .14 + (c - .5) * .05, .8, w)
def iron():
    w = cloud(5, 2); rust = step(.1, .5, cloud(7, 14)); p = np.clip(noise(48, 5), .4, 1) - .4; s = noise(80, 8, .3, 4); a, b, c = cells(8, 6, .9); save('iron', w * .3 + rust * .1 + rust * noise(60, 3) * .1 - p * .4 + np.clip(a, 0, 1) ** 2 * .22, w * .13 + rust * .16 - p * .25 + s * .05, .9, rust * 2.2 - .3)
def polished(): s = noise(110, 3, .15, 5) * .6 + noise(110, 4, 5, .15) * .4; d = np.clip(noise(14, 5), .5, 1) - .5; w = cloud(3, 6); save('polished', s * .035 - d * .25 + w * .12, s * .06 - d * .2 + w * .1, .7, w)
def clay(): r = np.sin(y * T * 26 + cloud(3, 2) * 2.5) * .5 + noise(30, 5, .08, 3) * .5; g = noise(140, 6); p = np.clip(noise(40, 7), .5, 1) - .5; w = cloud(3, 9); c = 1 - step(0, .025, np.abs(noise(5, 41))); save('clay', r * .14 + g * .05 - p * .5 - c * .12, r * .05 + g * .06 - p * .4 + w * .16 - c * .14, .8, w)
def bone(): g = noise(34, 3, 2.6, .3); p = np.clip(noise(70, 5), .45, 1) - .45; c = 1 - step(0, .03, np.abs(noise(7, 12, 1.6, .5))); w = cloud(4, 8); save('bone', g * .16 - p * .5 - c * .3 + w * .2, g * .07 - p * .3 - c * .26 + w * .15, .8, w)
def wax(): r = noise(9, 4, 2.4, .35); w = cloud(4, 6); b = np.clip(noise(40, 3), .6, 1) - .6; save('wax', r * .5 + w * .25 + b * .3, r * .1 + w * .12 + b * .1, .7, w * .5)
def paper(): f = noise(100, 2, 4, .5) * .5 + noise(100, 3, .5, 4) * .5; w = cloud(3, 5); st = step(.35, .4, noise(4, 8)) * (1 - step(.4, .62, noise(4, 8))); u = np.abs((np.stack([x, y]) * 2) % 1 - .5) ; fold = np.exp(-(u.min(0) / .006) ** 2); save('paper', f * .08 + w * .3 - fold * .15, f * .05 + w * .12 - st * .1 - fold * .1, .7, w + st)
def crust(): a, b, c = cells(20, 5); g = noise(60, 4); cr = 1 - step(0, .09, b - a); w = cloud(5, 7); save('crust', w * .4 + g * .1 - cr * .2, w * .2 + g * .07 - cr * .12 + step(.2, .7, noise(9, 3)) * .1, .9, w)
def cheese(): a, b, c = cells(6, 8); ho = (1 - step(.12, .24, a / (.5 + c))) ; g = noise(50, 3); save('cheese', -ho * .7 + g * .05 + cloud(4, 3) * .15, -ho * .2 + g * .03 + cloud(4, 3) * .06, .7)
def straw(): f = noise(30, 3, 3.5, .12); g = noise(80, 5, 3.5, .2); w = cloud(4, 6); save('straw', f * .5 + g * .2, f * .16 + g * .08 + w * .08, .9, g)
def coral(): a, b, c = cells(24, 9); pit = 1 - step(.1, .34, a); w = cloud(5, 4); save('coral', -pit * .4 + w * .4 + noise(90, 2) * .06, -pit * .2 + w * .14, .9, w)
def shell(): r = np.sin(y * T * 20 + noise(4, 3) * 1.4); f = np.sin(y * T * 80 + noise(4, 3) * 5.6); w = cloud(3, 7); save('shell', r * .16 + f * .03, r * .08 + f * .03 + w * .14, .7, r * .6 + w)
def sand(): r = np.sin((y + .03 * noise(3, 2)) * T * 14 + noise(5, 6) * 1.5); g = noise(150, 4); save('sand', r * .3 + g * .1, r * .05 + g * .12 + cloud(3, 5) * .1, .8, g * .4)
def leaf():
    v = (x * 10 + np.abs(((y * 5) % 1) - .5) * 3.0) % 1; rib = np.exp(-((v - .5) / .06) ** 2); mid = np.exp(-((((y * 5) % 1) - .5) / .035) ** 2); a, b, c = cells(60, 4); g = 1 - step(0, .2, b - a); w = cloud(4, 5); save('leaf', rib * .2 + mid * .3 - g * .08, rib * .07 + mid * .1 - g * .04 + w * .17, .7, w)
def moss(): a, b, c = cells(40, 3); t = np.clip(1 - a, 0, 1); w = cloud(5, 6); save('moss', t * .7 + w * .3, (t - .5) * .4 + w * .14 + (c - .5) * .1, 1, c - .5)
def fruit(): d = np.clip(noise(46, 4), .5, 1) - .5; s = noise(16, 5, 3, .2); save('fruit', noise(80, 3) * .02 + s * .03, d * .5 + s * .1 + cloud(3, 7) * .12, .6, s * 1.5)
ALL = [cloth, linen, velvet, leather, hammered, iron, polished, clay, bone, wax, paper, crust, cheese, straw, coral, shell, sand, leaf, moss, fruit]
if __name__ == '__main__': [f() for f in ALL if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]]
