#!/bin/bash
# paint.sh [names]: the paint pass for all (or some) finished models. Folds, edges, light head, dusty feet. 3 lanes. Undo: paint.sh undo [names]
cd "$(dirname "$0")"; R=../../src/game/Assets/Game/Models/Remodel; W="${PAINT_WORK:-../../../the-last-candle-work/paint}"; mkdir -p "$W"; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
if [ "$1" = undo ]; then shift; for n in ${@:-$(ls "$W/before" | sed -n 's/_Color.jpg//p')}; do cp "$W/before/${n}_Color.jpg" "$W/before/${n}_Mask.png" "$R/$n/"; done; exit; fi
N=${@:-$(for f in $R/*/; do n=$(basename $f); [ -f $f/${n}_Color.jpg ] && [ -f $f/$n.fbx ] && echo $n; done)}; D=$(for n in $N; do [ -f "$W/$n.npz" ] || echo $n; done)
[ -n "$D" ] && "$B" -b -P paint.py -- dump $R "$(cygpath -m "$W")" $D 2>&1 | grep -c "^DUMP"
echo $N | tr ' ' '\n' | xargs -P ${LANES:-3} -n 12 python paint.py $R "$(cygpath -m "$W")" > "$W/log.txt" 2>&1; grep -c PAINTED "$W/log.txt"; grep -v PAINTED "$W/log.txt" | sort | uniq -c | head
