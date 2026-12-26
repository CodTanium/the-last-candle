#!/bin/bash
# Makes a new TheLastCandle.exe from what is saved now, starts it once for its self-test and says OK or FAILED.
#   bash tools/make-exe.sh            code and saved scenes, build, self-test
#   bash tools/make-exe.sh village    first builds the village again (fortress | all = village and fortress)
#   bash tools/make-exe.sh check      only checks that everything is ready, builds nothing
# Unity must be open on the project and not in Play; the game must be closed. Nothing goes online, nothing is deleted.
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; GAME="$HOME/TheLastCandle"; [ -d "$GAME" ] || GAME="$ROOT/src/game"; WHAT="${1:-code}"; EXE="$ROOT/dist/TheLastCandle/TheLastCandle.exe"
die() { echo "FAILED: $1"; exit 1; }
case "$WHAT" in code|village|fortress|all|check) ;; *) die "unknown word '$WHAT' (use nothing, village, fortress, all or check)";; esac
cd "$GAME" || die "no game folder"; N="bash AgentScripts/ng.sh"
s=$($N eval 'return "PLAY:"+UnityEditor.EditorApplication.isPlaying+" DIRTY:"+UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;' 2>&1)
echo "$s" | grep -q "PLAY:" || die "Unity does not answer. Open the project src/game in Unity and wait until it is loaded."
echo "$s" | grep -q "PLAY:True" && die "Unity is in Play. Press Stop and try again."
echo "$s" | grep -q "DIRTY:True" && die "the open scene has changes that are not saved. Press Ctrl+S in Unity and try again."
echo "1/4 compile"; c=$($N compile 2>&1); echo "$c" | grep -q "compile OK" || die "the code has errors:
$(echo "$c" | tail -8)"
for p in village:Village fortress:Fortress; do k=${p%%:*}; f="Assets/Game/Generated/${p##*:}.unity"; [ "$WHAT" = "$k" ] || [ "$WHAT" = all ] || { n=$(find Assets/Game/Editor Assets/Game/Models -newer "$f" \( -name "*.cs" -o -name "*.fbx" \) | wc -l); [ "$n" -gt 0 ] && echo "    note: $n builder or model files are newer than the $k. If they belong in it, use: make-exe.sh $k"; }; done
RUN=$(tasklist //FI "IMAGENAME eq TheLastCandle.exe" 2>/dev/null | grep -i "TheLastCandle.exe")
[ "$WHAT" = check ] && { [ -n "$RUN" ] && echo "    note: the game is running, close it before you build"; echo "OK: ready to build"; exit 0; }
[ -n "$RUN" ] && die "the game is running. Close it and try again."
echo "2/4 scenes: $WHAT"
for p in village:Village fortress:Fortress; do k=${p%%:*}; f="Assets/Game/Generated/${p##*:}.unity"; if [ "$WHAT" = "$k" ] || [ "$WHAT" = all ]; then a=$(stat -c %Y "$f"); $N $k 2>&1 | tail -c 300; echo; [ "$(stat -c %Y "$f")" -gt "$a" ] || die "the $k was not built"; fi; done
echo "3/4 build (a few minutes)"; t=$(date +%s); r=$($N dist 2>&1); echo "$r" | grep "R:" | tail -1; echo "$r" | grep -q "R:Succeeded" || die "Unity could not build:
$(echo "$r" | tail -8)"
[ -n "$(find "$ROOT/dist/TheLastCandle" -newermt "@$t" -type f | head -1)" ] || echo "    note: nothing was new, the .exe is the same as before"
echo "4/4 self-test (the game opens and closes by itself)"; $N exe >/dev/null 2>&1; l=$(cat Temp/shots/selftest.txt 2>/dev/null); echo "$l"; echo "$l" | grep -q "errors 0" || die "the self-test did not pass. Log: $GAME/Temp/player.log"
echo "OK in $((($(date +%s)-t)/60+1)) minutes: $(cygpath -w "$EXE")"
