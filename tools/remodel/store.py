"""raw bake (Temp/rich/<name>/*.png) -> the pictures the game keeps: colour and relief as fine JPG, metal/shadow/shine as PNG at half size.
  python store.py <Temp/rich> <Models/Remodel> <name> ...
  python store.py --sets <folder with raw sets> <folder of the model>          (people: every <set>_Color.png in the folder)"""
import sys, os, glob
from PIL import Image
sets = sys.argv[1] == '--sets'; raw, out = sys.argv[2:4] if sets else sys.argv[1:3]
for n in ([os.path.basename(f)[:-10] for f in glob.glob(os.path.join(raw, '*_Color.png'))] if sets else sys.argv[3:]):
    d = out if sets else os.path.join(out, n); os.makedirs(d, exist_ok=True); p = lambda t: os.path.join(raw, *([] if sets else [n]), f'{n}_{t}.png'); tot = 0
    for t, q in (('Color', 88), ('Normal', 84)): f = os.path.join(d, f'{n}_{t}.jpg'); Image.open(p(t)).convert('RGB').save(f, quality=q, subsampling=0, optimize=True); tot += os.path.getsize(f)
    m = Image.open(p('Mask')); f = os.path.join(d, f'{n}_Mask.png'); m = Image.merge('RGBA', [c.resize((m.width // 2, m.height // 2), Image.BOX).point(lambda v: min(255, (v + 4) // 8 * 8)) for c in m.split()])   # one channel at a time: a joined resize wipes everything where A (shine) is 0
    m.save(f, optimize=True); tot += os.path.getsize(f)
    print(f'STORED {n} {tot / 1e6:.1f} MB')
