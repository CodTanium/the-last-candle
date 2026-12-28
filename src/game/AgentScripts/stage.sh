#!/bin/bash
# Stages everything for a commit, except new generated meshes that no scene or prefab uses (leftovers of ng.sh build). Nothing is deleted. Also warns for files over 50 MB and for things that look like secrets.
cd "$(dirname "$0")/.." && cd -P . && cd ../.. || exit 1; git add -A . 2>/dev/null
python - <<'P'
import os, re, subprocess
G = 'src/game/Assets'; used = set(); guid = re.compile(rb'guid: ([0-9a-f]{32})')
for r, _, fs in os.walk(G):
    for f in fs:
        if f.endswith(('.unity', '.prefab', '.mat', '.asset', '.controller', '.overrideController', '.playable')): used.update(guid.findall(open(os.path.join(r, f), 'rb').read()))
new = [p for p in subprocess.run(['git', 'diff', '--cached', '--name-only', '--diff-filter=A', '-z'], capture_output=True).stdout.decode('utf-8').split('\0') if p]; out = []
for p in new:
    if p.startswith(G + '/Game/Generated/') and p.endswith('.asset'):
        m = guid.search(open(p + '.meta', 'rb').read()) if os.path.exists(p + '.meta') else None
        if m and m.group(1) not in used: out += [p, p + '.meta']
if out: subprocess.run(['git', 'reset', '-q', '--pathspec-from-file=-', '--pathspec-file-nul'], input='\0'.join(out).encode())
all_ = [p for p in subprocess.run(['git', 'diff', '--cached', '--name-only', '--diff-filter=AM', '-z'], capture_output=True).stdout.decode('utf-8').split('\0') if p]; size = {p: os.path.getsize(p) for p in all_ if os.path.exists(p)}
print(f'staged {len(all_)} files, {sum(size.values()) / 1e6:.0f} MB; left out {len(out) // 2} unused meshes; over 50 MB: {[p for p, s in size.items() if s > 5e7]}')
bad = [p for p in all_ if re.search(r'(\.env$|\.pem$|\.key$|\.db$|secret|/private/|/Store/)', p, re.I)]; rx = re.compile(rb'(sk-ant-|ghp_[A-Za-z0-9]{20}|AKIA[0-9A-Z]{16}|BEGIN (RSA |OPENSSH )?PRIVATE KEY|[A-Za-z0-9._]+@gmail\.com)')
bad += [p for p in all_ if p.endswith(('.cs', '.py', '.sh', '.md', '.json', '.txt', '.html', '.js')) and size.get(p, 0) < 5e6 and p != 'src/game/AgentScripts/stage.sh' and rx.search(open(p, 'rb').read())]; print('look at these:', bad)
P
