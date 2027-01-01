"""Makes the sounds of the night line, the caravan and the bells from nothing but numbers (numpy): own work, free to share.
  python tools/make-sounds.py      -> src/game/Assets/Game/Resources/Audio/<event>/<event>_n.wav"""
import numpy as np, wave, os
S = 44100; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'game', 'Assets', 'Game', 'Resources', 'Audio'); R = np.random.RandomState(5)
t = lambda s: np.arange(int(S * s)) / S
def low(x, f, n=2):
    X = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / S); return np.fft.irfft(X / (1 + (q / f) ** (2 * n)), len(x))
def band(x, a, b): return low(x, b) - low(x, a)
def noise(s): return R.randn(int(S * s))
def env(x, a, d): n = len(x); k = np.arange(n) / S; return x * np.minimum(1, k / a) * np.exp(-k / d) * np.minimum(1, (n / S - k) / .03)
def room(x, s=1.6, wet=.25): h = noise(s) * np.exp(-t(s) / (s / 5)); h = low(h, 3500); n = len(x) + len(h); y = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(h / np.sqrt((h ** 2).sum()), n), n); z = np.zeros(n); z[:len(x)] = x; return z + wet * y
def save(name, i, x, gain=.85):
    x = x / np.abs(x).max() * gain; f = np.minimum(1, (len(x) - np.arange(len(x))) / (S * .05)); d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True); w = wave.open(os.path.join(d, f'{name}_{i}.wav'), 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(S); w.writeframes((x * f * 32767).astype('<i2').tobytes()); w.close()
def bell(f, s, parts=((.5, .5, 1.4), (1, 1, 1), (1.19, .55, .8), (1.5, .35, .7), (2, .7, .55), (2.52, .25, .4), (2.67, .22, .35), (3.01, .2, .28), (4.17, .13, .2), (5.4, .09, .14))): k = t(s); return sum(a * np.sin(2 * np.pi * f * r * k + r) * np.exp(-k / (s * .33 * d)) for r, a, d in parts) * np.minimum(1, k / .002)
# the whistle: three pipes of a chord, blown with breath, the pitch comes up at the start and sinks at the end
def whistle(s, chord):
    k = t(s); up = 1 - np.exp(-k / .07); dn = np.clip((s - k) / .3, 0, 1); y = 0
    for i, c in enumerate(chord): f = c * (.93 + .07 * up - .06 * (1 - dn) ** 2) * (1 + .004 * np.sin(2 * np.pi * (5 + i) * k)); p = 2 * np.pi * np.cumsum(f) / S; y = y + np.sin(p) + .35 * np.sin(2 * p) + .16 * np.sin(3 * p) + .07 * np.sin(4 * p)
    return (y * .8 + band(noise(s), 700, 5000) * 1.1) * up * dn ** .6
save('train_whistle', 1, room(np.concatenate([whistle(.55, (349, 440, 523)), np.zeros(int(S * .16)), whistle(1.9, (349, 440, 523))]), 2.6, .5))
save('train_whistle', 2, room(whistle(2.3, (349, 440, 523, 698)), 2.6, .5))
for i in range(4): x = env(band(noise(.42), 90, 1500 + 250 * i), .012, .085) + .9 * env(band(noise(.42), 40, 160), .01, .09); save('train_chuff', i + 1, room(x, .5, .15), .8)
for i in range(2): x = band(noise(2.4), 1800, 9000) * np.minimum(1, t(2.4) / .05) * np.exp(-t(2.4) / .7) + .3 * env(band(noise(2.4), 200, 900), .03, .4); save('train_steam', i + 1, x, .5)
k = t(2.6); f = 2300 - 500 * k / 2.6; sq = np.sin(2 * np.pi * np.cumsum(f) / S + 3 * np.sin(2 * np.pi * 31 * k)) * (.6 + .4 * band(noise(2.6), 5, 40) / 3); save('train_brake', 1, room(sq * np.minimum(1, k / .4) * np.clip((2.6 - k) / .8, 0, 1) * .25 + band(noise(2.6), 900, 3500) * .25 * np.clip((2.6 - k) / 1.2, 0, 1), 1.2, .3), .35)
for i in range(2): x = env(band(noise(.3), 60, 700), .002, .04) + .5 * bell(180 + 20 * i, .3); save('train_rail', i + 1, x, .5)
save('bell_big', 1, room(bell(196, 6), 2.5, .3)); save('bell_station', 1, room(np.concatenate([bell(880, .32) * np.exp(-t(.32) * 2), bell(880, .32), bell(880, 2.2)]), 1.2, .2), .6)
for i, f in enumerate((1250, 1480, 1700)): save('bell_camel', i + 1, sum(np.pad(bell(f * q, .5) * a, (int(S * d), int(S * .5) - int(S * d))) for q, a, d in ((1, 1, 0), (1.05, .6, .16), (.97, .4, .33))), .35)
for i in range(2):   # a camel says something
    k = t(1.3); f = 95 + 40 * np.sin(np.pi * k / 1.3) ** 2 + 12 * i; p = np.cumsum(f * (1 + .05 * low(noise(1.3), 12) * 60)) / S; saw = (p % 1) * 2 - 1; y = sum(g * band(saw, c * .8, c * 1.2) for c, g in ((420, 1.4), (900, .8), (2300, .3))) * (.65 + .35 * np.sin(2 * np.pi * 17 * k)); save('camel', i + 1, room(y * np.sin(np.pi * k / 1.3) ** .5, .8, .2), .5)
for i, c in enumerate(((293.7, 370, 440, 587.3), (261.6, 329.6, 392, 523.3), (246.9, 293.7, 370, 493.9))):   # a lute chord, plucked strings
    y = np.zeros(int(S * 2.6))
    for j, f in enumerate(c):
        n = int(S / f); b = low(noise(n / S + .001)[:n], 5000); o = np.zeros(int(S * 2.2)); b = b.copy(); o[:n] = b
        for q in range(n, len(o), n): e = min(n, len(o) - q); b = .996 * .5 * (b + np.roll(b, 1)); o[q:q + e] = b[:e]
        a = int(S * .09 * j); y[a:a + len(o)] += o[:len(y) - a]
    save('lute', i + 1, room(y, 1.0, .2), .6)
for i in range(3): save('coin_water', i + 1, room(np.pad(env(np.sin(2 * np.pi * (900 - 1500 * t(.25)) * t(.25)) + .6 * band(noise(.25), 800, 4000), .002, .05), (int(S * .25), 0)) + np.pad(bell(2900 + 300 * i, .3) * .3, (0, int(S * .2)))[:int(S * .5)], .8, .3), .5)
for i in range(2): save('wood_hit', i + 1, env(band(noise(.25), 120, 1300 + 300 * i), .001, .035) + .5 * env(np.sin(2 * np.pi * (170 + 30 * i) * t(.25)), .001, .05), .7)
print('made', sum(len(f) for _, _, f in os.walk(OUT)))
# ------------------------------------------------------------------ the jungle: birds, frogs, monkeys, insects and rain on leaves
def chirp(f0, f1, s, h=.2, vib=0): k = t(s); f = f0 + (f1 - f0) * k / s + vib * np.sin(2 * np.pi * 28 * k); p = 2 * np.pi * np.cumsum(f) / S; return (np.sin(p) + h * np.sin(2 * p)) * np.sin(np.pi * k / s) ** .6
def put(n, *bits):
    y = np.zeros(int(S * n))
    for at, x, g in bits: a = int(S * at); y[a:a + len(x)] += x[:max(0, len(y) - a)] * g
    return y
def rasp(f, s, forms, rough=.5): k = t(s); q = np.cumsum(f * (1 + .06 * low(noise(s), 25) * 40 / 40)) / S; saw = (q % 1) * 2 - 1; return sum(g * band(saw + .25 * rough * noise(s), c * .75, c * 1.3) for c, g in forms) * np.sin(np.pi * np.clip(k / s, 0, 1)) ** .5
save('jungle_bird', 1, room(put(1.6, (0, chirp(2100, 3000, .16), 1), (.22, chirp(3000, 2300, .2), .9), (.5, chirp(2500, 3400, .13), 1), (.68, chirp(3400, 2400, .3, vib=120), .8)), 1.5, .5), .6)
save('jungle_bird', 2, room(put(1.8, *[(i * .13, chirp(3600 - i * 130, 3300 - i * 130, .09), 1 - i * .06) for i in range(10)]), 1.5, .5), .55)
save('jungle_bird', 3, room(put(1.7, (0, chirp(1150, 1220, .5, .1), 1), (.62, chirp(1500, 1000, .7, .1, 30), .9)), 1.9, .7), .6)
for i in range(2): save('jungle_macaw', i + 1, room(put(1.3, *[(j * .3 + .02 * i, rasp(np.full(int(S * .24), 520. - 60 * j + 40 * i), .24, ((1500, 1.2), (2700, 1), (4200, .5)), 1.4), 1 - .15 * j) for j in range(3)]), 1.3, .4), .6)
for i in range(3): save('jungle_frog', i + 1, room(put(1.2, *[(j * .22, rasp(np.full(int(S * .12), 130. + 45 * i), .12, ((520 + 160 * i, 1.4), (1500 + 200 * i, .8)), .3), 1) for j in range(2 + i)]), .8, .25), .6)
save('jungle_howler', 1, room(sum(rasp(90 + 45 * np.sin(np.pi * t(3.4) / 3.4) + 14 * j, 3.4, ((380, 1.6), (760, .9), (1500, .25)), 1.6) for j in range(3)) * (.6 + .4 * np.sin(2 * np.pi * 1.7 * t(3.4)) ** 2), 2.6, .8), .7)
for i in range(2): save('jungle_roar', i + 1, room(rasp(62 + 34 * np.sin(np.pi * t(1.7) / 1.7) + 8 * i, 1.7, ((210, 1.8), (520, 1.1), (1300, .35)), 2.2) * (.7 + .3 * np.sin(2 * np.pi * 23 * t(1.7))), 2.6, .9), .8)
save('jungle_owl', 1, room(put(1.9, (0, chirp(410, 380, .3, .08), 1), (.45, chirp(420, 400, .16, .08), .8), (.7, chirp(415, 340, .7, .08), 1)), 2.2, .7), .6)
def loop(x, n): f = int(S * 1.0); y = x[:n].copy(); k = np.linspace(0, 1, f); y[:f] = y[:f] * np.sqrt(k) + x[n:n + f] * np.sqrt(1 - k); return y
def bugs(s, f, rate, duty, g): k = t(s); return g * band(noise(s), f * .96, f * 1.04) * np.clip(np.sin(2 * np.pi * rate * k + 3 * np.sin(.31 * k)) - duty, 0, 1) * (.6 + .4 * np.sin(2 * np.pi * k / 7.3 + f))
n = 24 * S; L = 25.2
wind = band(noise(L), 120, 900) * (.55 + .45 * low(noise(L), .25) * 150); water = band(noise(L), 350, 2600) * .35 * (1 + .3 * low(noise(L), 3) * 30)
save('amb_jungle_day', 1, loop(wind * .5 + water + bugs(L, 5200, 11, .1, 1.6) + bugs(L, 6900, 17, .3, 1.2) + sum(np.pad(chirp(1800 + 1700 * R.rand(), 1700 + 2000 * R.rand(), .1 + .25 * R.rand()) * (.12 + .25 * R.rand()), (int(S * a), 0))[:int(S * L)] if False else put(L, (a, chirp(1800 + 1700 * R.rand(), 1700 + 2000 * R.rand(), .1 + .25 * R.rand()), .1 + .22 * R.rand())) for a in R.rand(46) * 23.5), n), .5)
save('amb_jungle_night', 1, loop(wind * .35 + water * .8 + bugs(L, 4300, 6, -.1, 2.6) + bugs(L, 5400, 14, .2, 2.2) + bugs(L, 3100, 3.1, .3, 1.4) + sum(put(L, (a, rasp(np.full(int(S * .12), 120. + 90 * R.rand()), .12, ((600, 1), (1500, .5)), .3), .5 + .6 * R.rand())) for a in R.rand(40) * 23.5), n), .5)
k = t(L); save('amb_wreck', 1, loop(low(noise(L), 90) * 9 * (.6 + .4 * np.sin(2 * np.pi * k / 8)) + band(noise(L), 180, 420) * .35 + .08 * np.sin(2 * np.pi * 50 * k) + sum(put(L, (a, room(bell(700 + 1500 * R.rand(), .7), 1.2, .8)[:int(S * .7)], .10 + .16 * R.rand())) for a in R.rand(16) * 23) + sum(put(L, (a, room(rasp(70 + 60 * np.sin(np.pi * t(2.2) / 2.2 * R.rand()), 2.2, ((260, 1), (610, .8)), .2), 2, 1)[:int(S * 2.2)], .5)) for a in (4.0, 13.5, 19.5)), n), .55)
