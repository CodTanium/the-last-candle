"""The sound of the colosseum, made from numbers (numpy, no recordings): murmur, roar, ooh, clapping, the horns, the gong and the chain of the gates.
    python tools/make-crowd.py        ->  src/game/Assets/Game/Resources/Audio/{amb_crowd,crowd_roar,crowd_ooh,crowd_clap,horn,gong,chain}   Own work, free to share."""
import os, wave, numpy as np
R = 32000; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'game', 'Assets', 'Game', 'Resources', 'Audio'); rng = np.random.RandomState(80)
T = lambda s: np.arange(int(s * R)) / R
def band(x, peaks):
    """noise through soft formants: (Hz, width, loudness)"""
    f = np.fft.rfftfreq(len(x), 1 / R); g = sum(a * np.exp(-((f - c) / w) ** 2) for c, w, a in peaks); return np.fft.irfft(np.fft.rfft(x) * g, len(x))
def slow(n, rate): k = max(2, int(n / R * rate) + 2); return np.interp(np.linspace(0, k - 1, n), np.arange(k), rng.rand(k))
def voices(sec, n, lo, hi, bend, form):
    """n throats: each a buzzing tone with its own pitch, start, length and wobble, all through the shape of one vowel"""
    t = T(sec); o = np.zeros(len(t))
    for i in range(n):
        f = rng.uniform(lo, hi) * (1 + bend * (t / sec) + .02 * np.sin(2 * np.pi * rng.uniform(3, 7) * t + rng.rand() * 6)); ph = np.cumsum(f) / R + rng.rand(); a = rng.uniform(0, sec * .35); b = rng.uniform(sec * .55, sec); env = np.clip((t - a) / .12, 0, 1) * np.clip((b - t) / .3, 0, 1); o += (2 * (ph % 1) - 1) * env * rng.uniform(.4, 1)
    return band(o, form) / n ** .5
AH = [(720, 180, 1), (1150, 220, .7), (2500, 500, .35)]; OH = [(480, 130, 1), (850, 160, .6), (2400, 400, .12)]
def save(name, i, x, peak=.8):
    d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True); x = np.tanh(x / np.abs(x).max() * 1.25); x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(d, f'{name}_{i}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32000).astype('<i2').tobytes())
swell = lambda t, up, down: np.clip(t / up, 0, 1) ** 1.5 * np.exp(-np.clip(t - up, 0, None) / down)
hiss = lambda sec: band(rng.randn(int(sec * R)), [(900, 500, 1), (2200, 900, .5)])
if __name__ == '__main__':
    n = int(16 * R); m = voices(17.5, 150, 95, 260, 0, OH); m = m / m.std() * .5 + hiss(17.5) / hiss(1).std() * .45 * (.6 + .6 * slow(len(m), 1.2)); f = len(m) - n; k = np.linspace(0, 1, f); loop = m[:n].copy(); loop[:f] = m[:f] * k ** .5 + m[n:n + f] * (1 - k) ** .5; save('amb_crowd', 1, loop, .5)
    for i in range(3): t = T(4.2); v = voices(4.2, 170, 170, 430, .10, AH); h = hiss(4.2); save('crowd_roar', i + 1, (v / v.std() + h / h.std() * .8) * swell(t, .35 + .15 * i, 1.5))
    for i in range(2): t = T(2.4); v = voices(2.4, 120, 150, 330, -.35, OH); h = hiss(2.4); save('crowd_ooh', i + 1, (v / v.std() + h / h.std() * .25) * swell(t, .3, .8))
    for i in range(2):
        t = T(3.5); o = np.zeros(len(t))
        for q in range(900): a = int(rng.uniform(0, 3.3) * R); L = int(.02 * R); o[a:a + L] += (rng.randn(L) * np.exp(-np.arange(L) / (.004 * R)))[:len(o) - a] * rng.uniform(.2, 1)
        save('crowd_clap', i + 1, band(o, [(1300, 700, 1), (2600, 900, .5)]) * swell(t, .4, 1.3), .6)
    def tone(f, sec, bright=1.0):      # a bent bronze horn: bright when blown hard
        t = T(sec); e = np.clip(t / .06, 0, 1) * np.clip((sec - t) / .12, 0, 1); return sum(np.sin(2 * np.pi * f * h * t * (1 + .002 * np.sin(33 * t)) + h) * e ** (1 + h * .22) * h ** (-.75 / bright) for h in range(1, 13))
    for i, song in enumerate(([(196, .28), (196, .14), (294, .30), (392, .95)], [(196, .22), (247, .22), (294, .22), (392, .22), (294, .16), (392, 1.1)])):
        x = np.concatenate([sum(tone(f * d, s) for d in (1, 1.004, .5)) for f, s in song]); x = np.concatenate([x, np.zeros(R)]); 
        for d, g in ((.09, .35), (.19, .25), (.33, .16)): k = int(d * R); x[k:] += x[:-k] * g
        save('horn', i + 1, x, .7)
    t = T(6); save('gong', 1, sum(a * np.exp(-t / d) * np.sin(2 * np.pi * 74 * r * t * (1 + .004 * np.exp(-t * 3)) + r) for r, a, d in ((1, 1, 3), (1.52, .8, 2.6), (2.11, .7, 2.2), (2.74, .7, 1.7), (3.6, .5, 1.2), (4.7, .45, .9), (6.1, .35, .6), (7.9, .25, .4))) + band(rng.randn(len(t)), [(2400, 1500, 1)]) * np.exp(-t / .12) * .15 + sum(.10 * np.sin(2 * np.pi * f * t) * np.clip(t / .5, 0, 1) * np.exp(-t / 1.3) for f in (611, 823, 1010, 1343)), .85)
    for i in range(2):
        t = T(1.8); o = np.zeros(len(t))
        for q in np.arange(0, 1.6, .075): a = int((q + rng.uniform(0, .02)) * R); L = min(int(.12 * R), len(o) - a); s = np.arange(L) / R; o[a:a + L] += sum(np.sin(2 * np.pi * f * s) for f in rng.uniform(900, 3600, 5)) * np.exp(-s / .022) * rng.uniform(.5, 1) + np.sin(2 * np.pi * 130 * s) * np.exp(-s / .04)
        save('chain', i + 1, o, .55)
    print('sounds ok')
