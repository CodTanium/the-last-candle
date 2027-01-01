"""Sorts the files that the finished game does not use. Reads only, deletes nothing.   ng.sh run Unused Unused.Go, then: python tools/unused.py
Out: src/game/Temp/unused-files.tsv (group, MB, in git?, path) and a short table. Groups:
  build  = a builder script, a Blender script or a prefab still asks for it: needed to make the world again. Keep.
  source = the other half of a thing that is in the game (same folder and name family). Keep, or ask.
  loose  = nothing in the project names it."""
import os, re, subprocess, collections
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '..')).replace('\\', '/'); G = R + '/src/game'
rows = [l.rstrip('\n').split('\t') for l in open(G + '/Temp/unreached.tsv', encoding='utf-8-sig')]; reached = {l.strip() for l in open(G + '/Temp/reached.txt', encoding='utf-8-sig')}
code = ''
for base in (G + '/Assets/Game/Editor', G + '/Assets/Game/Runtime', G + '/Assets/Game/Core', G + '/AgentScripts', R + '/tools'):
    for d, _, fs in os.walk(base):
        for f in fs:
            if f.endswith(('.cs', '.py', '.sh', '.json')): code += open(os.path.join(d, f), encoding='utf-8', errors='ignore').read() + '\n'
words = set(re.findall(r'[A-Za-z0-9_\-]+', code)); paths = set(re.findall(r'[A-Za-z0-9_\-./ ()+]*/[A-Za-z0-9_\-./ ()+]*', code))
tracked = set(subprocess.run(['git', 'ls-files', '-z', 'src/game/Assets'], cwd=R, capture_output=True).stdout.decode('utf-8').split('\0'))
guid = re.compile(rb'guid: ?([0-9a-f]{32})'); gid = {}
from concurrent.futures import ThreadPoolExecutor
def meta(p):
    with open(p, 'rb') as f: m = guid.search(f.read(300))
    return (m[1], p[len(G) + 1:-5]) if m else None
metas = [os.path.join(d, f).replace('\\', '/') for d, _, fs in os.walk(G + '/Assets') for f in fs if f.endswith('.meta')]
with ThreadPoolExecutor(16) as ex: gid = dict(x for x in ex.map(meta, metas) if x)
un = {p: int(b) for b, p in rows}; named = lambda p: os.path.splitext(os.path.basename(p))[0] in words or any(len(q) > 14 and '/' in q.strip('/') and p.startswith('Assets/' + q.split('Assets/')[-1].strip('/') + '/') for q in folders)
folders = [q for q in paths if 'Assets/' in q and not re.search(r'\.\w{2,5}$', q) and q.count('/') >= 4]
keep = {p for p in un if named(p)}; todo = list(keep)   # what a named file itself needs is needed too
TXT = ('.prefab', '.mat', '.controller', '.asset', '.anim', '.overrideController', '.fbx', '.playable')
while todo:
    p = todo.pop()
    for q in ([G + '/' + p] if p.endswith(TXT) and not p.endswith('.fbx') and un[p] < 5e7 else []) + [G + '/' + p + '.meta']:
        if os.path.exists(q):
            for g in guid.findall(open(q, 'rb').read()):
                t = gid.get(g)
                if t in un and t not in keep: keep.add(t); todo.append(t)
live = collections.Counter(os.path.dirname(p) for p in reached); out = []
for p, b in un.items(): out.append(('build' if p in keep else 'source' if live[os.path.dirname(p)] and 'Generated' not in p else 'loose', b, 'git' if 'src/game/' + p in tracked else 'only here', p))
out.sort(key=lambda r: (r[0], -r[1]))
with open(G + '/Temp/unused-files.tsv', 'w', encoding='utf-8') as f: f.write('group\tMB\twhere\tpath\n' + '\n'.join(f'{g}\t{b / 1e6:.2f}\t{w}\t{p}' for g, b, w, p in out))
for g in ('build', 'source', 'loose'):
    r = [x for x in out if x[0] == g]; print(f'== {g}: {len(r)} files, {sum(x[1] for x in r) / 1e6:.0f} MB, only on this PC: {sum(1 for x in r if x[2] != "git")} files {sum(x[1] for x in r if x[2] != "git") / 1e6:.0f} MB'); c = collections.Counter()
    for x in r: c['/'.join(x[3].split('/')[1:4])] += x[1]
    for k, v in c.most_common(9): print(f'   {v / 1e6:7.0f} MB  {k}  e.g. {next(x[3].split("/")[-1] for x in r if "/".join(x[3].split("/")[1:4]) == k)}')
