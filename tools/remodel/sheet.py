"""puts all pictures of a folder on one sheet: python sheet.py <folder>"""
import sys, glob, os
from PIL import Image
d = sys.argv[1]; f = sorted(glob.glob(os.path.join(d, '*.png')), key=os.path.getmtime); a = [Image.open(x).convert('RGB') for x in f]; w, h = a[0].size; n = 3; s = Image.new('RGB', (w * n, h * ((len(a) + n - 1) // n)))
for i, x in enumerate(a): s.paste(x.resize((w, h)), (i % n * w, i // n * h))
s.save(os.path.join(d, 'sheet.jpg'), quality=92); print('sheet:', os.path.join(d, 'sheet.jpg'))
