cd "$(dirname "$0")"
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P forge.py -- crypt_monk bone_thrall grave_knight bone_hexer werewolf minotaur ashen_abbot rime_abbess antlered_elder hollow_signal furnace_saint 2>&1 | grep -E 'FORGE|Error'
for i in 1 2 3 4; do "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P forge.py -- --table --missing 2>&1 | grep -E 'FORGE|Error'; done
