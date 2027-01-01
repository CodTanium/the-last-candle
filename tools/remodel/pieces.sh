#!/bin/bash
# House, fortress, ruin and portal pieces in finer shapes with real surfaces.  pieces.sh [home|fortress|ruins|portals ... | names after one kind]   (nothing = all kinds; LANES=2 kinds side by side)
#   undo: pieces.sh undo <name ...>   the first version is used again (the file moves to Temp/pieces/off)       After it: rebuild the scenes with AgentScripts/ng.sh build
cd "$(dirname "$0")" || exit 1; HERE="$(cygpath -m "$PWD")"; SHORT="$HOME/TheLastCandle"; P="$SHORT/Assets/Game/Models/Remodel/Pieces"; LOG="$SHORT/Temp/pieces"; mkdir -p "$P" "$LOG/off"; BLENDER=${BLENDER:-"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"}
[ "$1" = undo ] && { shift; for n in "$@"; do mv "$P/$n.fbx" "$P/$n.fbx.meta" "$LOG/off/"; done; exit; }
one(){ "$BLENDER" -b --factory-startup -P "$HERE/rich_pieces.py" -- "$@" > "$LOG/$1.log" 2>&1 < /dev/null; grep -E "PIECE (OK|FAILED)" "$LOG/$1.log"; }
case $1 in home|fortress|ruins|portals) case $2 in ""|home|fortress|ruins|portals) K="$*";; *) one "$@"; exit;; esac;; *) K="home fortress ruins portals";; esac
[ -f "$SHORT/Assets/Game/Models/Remodel/Surfaces/cloth_Color.jpg" ] || python surfaces.py
export -f one; export BLENDER HERE LOG; echo $K | tr ' ' '\n' | xargs -P "${LANES:-2}" -I{} bash -c 'one {}'
