#!/bin/bash
# Improves monsters or objects, start to end.  rich.sh monsters|objects <name ...|all|missing> ; one step only: draft|bake|game ; rich.sh undo monsters|objects <name ...> ; rich.sh redo ...
#   draft monsters goblin = quick pictures only     bake = Blender only     game = Unity only
#   LANES=3 how many run side by side (default 3)
cd "$(dirname "$0")" || exit 1; HERE="$(cygpath -m "$PWD")"; SHORT="$HOME/TheLastCandle"; RAW="$SHORT/Temp/rich"; OUT="$SHORT/Assets/Game/Models/Remodel"; mkdir -p "$RAW"
BLENDER=${BLENDER:-"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"}; STEP=all; case $1 in draft|bake|game|undo|redo) STEP=$1; shift;; esac
KIND=$1; shift; [ "$KIND" = monsters ] && { F=""; TODO=monsters; } ; [ "$KIND" = objects ] && { F="--objects"; TODO=things; }; [ -z "$TODO" ] && { sed -n 2,4p "$0"; exit 1; }
unity(){ (cd "$SHORT" && bash AgentScripts/forge-import.sh $TODO); }
case $STEP in undo) for n in "$@"; do echo "the first version is used" > "$OUT/$n/OFF.txt"; touch "$SHORT/Assets/Game/Models/$([ $KIND = monsters ] && echo Forge || echo Objects)/$n/$n.fbx"; done; unity; exit;; redo) for n in "$@"; do mv "$OUT/$n/OFF.txt" "$RAW/"; touch "$OUT/$n/$n.fbx"; done; unity; exit;; esac
[ $STEP = game ] && { unity; exit; }
N=("$@"); if [ "$1" = all ] || [ "$1" = missing ]; then N=($("$BLENDER" -b --factory-startup -P "$HERE/rich.py" -- $F --list 2>/dev/null | tr -d '\r' | sed -n 's/^RICH LIST //p')); fi
if [ "$1" = missing ]; then M=(); for n in "${N[@]}"; do [ -f "$OUT/$n/${n}_Mask.png" ] || M+=($n); done; N=("${M[@]}"); fi
L=${LANES:-3}; echo "${#N[@]} models, $L side by side"; for i in $(seq 0 $((L-1))); do ( P=(); for j in "${!N[@]}"; do [ $((j % L)) = $i ] && P+=(${N[$j]}); done
  while [ ${#P[@]} -gt 0 ]; do G=("${P[@]:0:6}"); P=("${P[@]:6}"); "$BLENDER" -b --factory-startup -P "$HERE/rich.py" -- $F "${G[@]}" $([ $STEP = draft ] && echo --draft) > "$RAW/lane_${KIND}_$$_$i.log" 2>&1 < /dev/null; grep -aE "RICH (OK|FAILED)" "$RAW/lane_${KIND}_$$_$i.log"
    cat "$RAW/lane_${KIND}_$$_$i.log" >> "$RAW/all.log"; [ $STEP = draft ] || python store.py "$(cygpath -m "$RAW")" "$(cygpath -m "$OUT")" $(grep -aoE "RICH OK [a-z0-9_]+" "$RAW/lane_${KIND}_$$_$i.log" | cut -d' ' -f3); done ) & done; wait
[ $STEP = all ] && unity
