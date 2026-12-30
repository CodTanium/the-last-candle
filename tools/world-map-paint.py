# Makes the render of world-map.py look painted: flat strokes, ink on the edges, warm paper in the light, a dark frame. python tools/world-map-paint.py in.png out.jpg
import sys, numpy as np
from PIL import Image, ImageFilter, ImageEnhance
im = Image.open(sys.argv[1]).convert('RGB'); flat = im.filter(ImageFilter.ModeFilter(5)).filter(ImageFilter.MedianFilter(5)); im = Image.blend(im, flat, .72); g = im.convert('L').filter(ImageFilter.GaussianBlur(1.2)); a = np.asarray(g, float); gy, gx = np.gradient(a); ink = np.clip((np.hypot(gx, gy) - 5) / 26, 0, 1)
p = np.asarray(im, float) / 255; h, w = a.shape; r = np.random.default_rng(3); n = np.asarray(Image.fromarray((r.random((h // 5, w // 5)) * 255).astype('uint8')).resize((w, h), 3), float) / 255 * .6 + r.random((h, w)) * .4
l = p.mean(2, keepdims=True); p = p * .86 + (l ** .9) * np.array([1, .87, .66]) * .2; p *= (1 - ink * .55)[..., None]; p *= (.93 + .14 * n)[..., None]; y, x = np.mgrid[-1:1:h * 1j, -1:1:w * 1j]; p *= np.clip(1.22 - .62 * (np.abs(x) ** 3.2 + np.abs(y) ** 3.2), .22, 1.05)[..., None]
Image.fromarray((np.clip(p, 0, 1) * 255).astype('uint8')).save(sys.argv[2], quality=93); print('painted', w, h)
