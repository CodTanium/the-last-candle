// LAB 4. The save is a text with a checksum at the end. Change one sign and the server refuses it.   node 4-save.mjs
import { BadSave, checksum, readSave } from '../../../../homepage/server/src/lib/save.js';
const body = ['version=2', 'level=7', 'xp=183.5', 'health=0.92', 'map=Village', 'quest=way_down|3:1', 'pack=m|3954|10|0|0', 'pack=w|weapon|falchion:1::0:12,1.2,0'].join('\n') + '\n';
const save = `${body}checksum=${checksum(body)}\n`;
const s = readSave(save);
console.log(save); console.log('server reads:', { level: s.level, ashes: s.ashes, map: s.map, items: s.items.map((i) => `${i.slot}: ${i.itemId}`), quests: s.quests });
const cheat = save.replace('pack=m|3954', 'pack=m|999999');
try { readSave(cheat); } catch (err) { console.log('\n999999 ashes, old checksum ->', err instanceof BadSave && `BadSave: ${err.message}`); }
const clever = cheat.replace(/checksum=.*/, `checksum=${checksum(cheat.slice(0, cheat.lastIndexOf('checksum=')))}`);
console.log('999999 ashes, new checksum ->', readSave(clever).ashes, 'is read! So a checksum finds BROKEN files, it does not stop cheaters. strange() does that part.');
