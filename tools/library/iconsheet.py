"""iconsheet.py [pattern]: all inventory pictures on one sheet at the real cell size x2 -> src/game/Temp/shots/icons_new.png"""
import glob, sys, os, math
from PIL import Image, ImageDraw
R = os.path.dirname(os.path.abspath(__file__)) + '/../../src/game/'; f = sorted(glob.glob(R + 'Assets/Game/Resources/UI/Items/' + (sys.argv[1] if len(sys.argv) > 1 else 'it_*.png'))); C = 14; W = 96; o = Image.new('RGB', (C * W, math.ceil(len(f) / C) * (W + 10)), (28, 23, 20)); d = ImageDraw.Draw(o)
for i, p in enumerate(f): im = Image.open(p).convert('RGBA').resize((90, 90)); o.paste(im, (i % C * W + 3, i // C * (W + 10)), im); d.text((i % C * W + 2, i // C * (W + 10) + 92), os.path.basename(p)[3:-4][:15], fill=(200, 190, 160))
o.save(R + 'Temp/shots/icons_new.png'); print(len(f), o.size)
