#!/bin/bash
# icons.sh [item ids]: renders the inventory pictures (3 Blenders side by side), gives them a dark rim, writes them to Resources/UI/Items/it_<id>.png
cd "$(dirname "$0")" || exit 1; H="$(cygpath -m "$PWD")"; B=${BLENDER:-"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"}; L=3; T=../../src/game/Temp/icons; mkdir -p $T; rm -f $T/it_*.png
for i in 0 1 2; do "$B" -b --factory-startup -P "$H/icons.py" -- $i $L "$@" > $T/lane$i.log 2>&1 & done; wait; grep -ahE "^(NO RECIPE|FAILED)" $T/lane*.log; echo "pictures: $(grep -ahc '^ICON' $T/lane*.log | paste -sd+ | bc 2>/dev/null || ls $T/it_*.png | wc -l)"
python - "$T" ../../src/game/Assets/Game/Resources/UI/Items <<'P'
import sys, glob, os
from PIL import Image, ImageFilter, ImageEnhance
src, out = sys.argv[1:]
for f in glob.glob(src + '/it_*.png'):
    a = Image.open(f).convert('RGBA'); a = ImageEnhance.Brightness(ImageEnhance.Contrast(a).enhance(1.12)).enhance(1.12); o = Image.new('RGBA', (240, 240)); o.paste(a, (8, 8)); al = o.split()[3]; rim = al.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.2)); d = Image.new('RGBA', o.size, (12, 8, 7, 0)); d.putalpha(rim.point(lambda v: int(v * .92)))
    Image.alpha_composite(d, o).resize((128, 128), Image.LANCZOS).save(out + '/' + os.path.basename(f), optimize=True)
P
