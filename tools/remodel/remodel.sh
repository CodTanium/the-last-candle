#!/bin/bash
# Reworks one character, start to end.  bash tools/remodel/remodel.sh <id> [draft|blender|game|all] [set,set = bake only these again]
#   draft   = quick pictures only (Blender)          blender = bake the pictures and export the model
#   game    = put it into Unity and take pictures    all     = blender + game (default)
#   undo    = the old model comes back in the game
cd "$(dirname "$0")" || exit 1; ID=${1:?name of a recipe in models/}; WHAT=${2:-all}; SETS=$3; SHORT="$HOME/TheLastCandle"; PICS="$SHORT/Temp/remodel/$ID"; mkdir -p "$PICS"
BLENDER=${BLENDER:-"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"}
[ -f "models/$ID.py" ] || { echo "no recipe models/$ID.py. There are: $(ls models | grep '\.py$')"; exit 1; }
run(){ L="$PICS/log_$1.txt"; shift; "$BLENDER" -b --factory-startup -P "$(cygpath -m "$PWD")/remodel.py" -- "$ID" "$@" < /dev/null > "$L" 2>&1; grep -E 'REMODEL (baked|exported|pictures|Warden|.*triangles)|Error|error:|line [0-9]+' "$L" | tail -20; grep -qE 'REMODEL ((pictures|bake) done|exported)' "$L" || { echo "FAILED, see $L"; return 1; }; }
draft(){ run draft --draft && python sheet.py "$PICS"; }
# the bake runs side by side, in the groups the recipe gives (BAKE = [...]), then one run exports and takes the pictures
blend(){ P=(); for g in ${SETS:-$(grep -m1 '^BAKE' "models/$ID.py" | grep -oE "'[^']+'" | tr -d "'")}; do { run "bake_${g//,/_}" --bake "$g" || { echo "once more: $g"; sleep 5; run "bake_${g//,/_}" --bake "$g"; }; } & P+=($!); [ "$LANES" = 1 ] && wait $!; done; for p in "${P[@]}"; do wait "$p" || exit 1; done; run export --export && if grep -q "JPG = True" "models/$ID.py"; then python store.py --sets "$(cygpath -m "$PICS")" "$(cygpath -m "$SHORT")/Assets/Game/Models/Remodel/$ID"; fi; }
pictures(){ run pictures --pictures && python sheet.py "$PICS"; }
game(){ (cd "$SHORT" && bash AgentScripts/ng.sh remodel "$ID"); }
case $WHAT in draft) draft;; blender) blend && pictures;; game) game;; undo) cd "$SHORT" && bash AgentScripts/ng.sh remodel-undo "$ID";;
 all) blend || exit 1; pictures & P=$!; game; G=$?; wait $P && exit $G;; *) sed -n 2,6p "$0";; esac
