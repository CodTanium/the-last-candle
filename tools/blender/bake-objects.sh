cd "$(dirname "$0")"; for i in 1 2 3; do "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P forge.py -- --objects --missing 2>&1 | grep -E "FORGE|Error|line "; done
