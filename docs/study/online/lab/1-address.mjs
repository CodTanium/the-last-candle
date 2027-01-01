// LAB 1. How does the game know where the server is?   node 1-address.mjs [folder of the game]
// The same three steps as Online.Server and Online.Home in src/game/Assets/Game/Runtime/Online.cs
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';

const here = 'http://localhost:8090';                                   // step 3: this PC
const file = path.join(process.argv[2] ?? '../../../../dist/TheLastCandle', 'server.txt');
const fromFile = existsSync(file) ? readFileSync(file, 'utf8').trim() : '';  // step 2: server.txt
const saved = process.env.SAVED ?? '';                                  // step 1: the address the game used last time

const home = fromFile || here;
const server = saved && saved !== here ? saved : home;
console.log('server.txt says :', fromFile || '(no file)');
console.log('saved last time :', saved || '(nothing)');
console.log('the game asks   :', server);
console.log('game line       :', server.replace(/^http/, 'ws') + '/ws');
