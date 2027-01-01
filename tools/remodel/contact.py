"""many models on one sheet: python contact.py <out.jpg> <columns> <width of one picture> <picture> ..."""
import sys, os
from PIL import Image, ImageDraw
out, cols, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); P = [p for p in sys.argv[4:] if os.path.exists(p)]
I = [Image.open(p).convert('RGB') for p in P]; I = [i.resize((w, i.height * w // i.width), Image.LANCZOS) for i in I]; h = max(i.height for i in I); s = Image.new('RGB', (cols * w, -(-len(I) // cols) * h)); d = ImageDraw.Draw(s)
for n, (i, p) in enumerate(zip(I, P)): x, y = n % cols * w, n // cols * h; s.paste(i, (x, y)); d.text((x + 6, y + 4), os.path.basename(os.path.dirname(p)), fill=(255, 220, 120))
s.save(out, quality=90)
