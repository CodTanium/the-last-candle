"""Makes docs/library/README.md: every stage, room, boss, monster, weapon, house, person, quest, animal, portal, object and item gets a fixed number.

  1. pictures and data out of the game:  cd src/game;  bash AgentScripts/ng.sh wiki village | wiki halls (DEPTH=1..5) | wiki fortress | maps
  2. python tools/library/library.py          (needs Pillow; writes docs/images/library/*.jpg, docs/library/codes.json and docs/library/README.md)

A number never changes: codes.json remembers it. New things get the next free number.
"""
import json, math, os, re, sys
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); WEB = ROOT + '/website'; IMG = WEB + '/img'; OUT = ROOT + '/docs/images/library'; REL = 'docs/images/library'; MAPS = ROOT + '/src/game/Temp/maps'; CODES = ROOT + '/docs/library/codes.json'
os.makedirs(OUT, exist_ok=True); os.makedirs(os.path.dirname(CODES), exist_ok=True)
data = lambda f: json.load(open(f'{WEB}/data/{f}.json', encoding='utf-8-sig')); slug = lambda s: re.sub('-+', '-', re.sub('[^a-z0-9]', '-', s.lower().replace("'", ''))).strip('-')
FONT = ROOT + '/website/fonts/Cinzel.ttf'; font = lambda n: ImageFont.truetype(FONT, n); missing = []
GOLD, INK, BACK = (255, 196, 92), (240, 232, 215), (27, 20, 17)

# ------------------------------------------------------------ fixed numbers
codes = json.load(open(CODES, encoding='utf-8')) if os.path.exists(CODES) else {}
def number(kind, ids):
    book = codes.setdefault(kind, {}); n = max(book.values(), default=0)
    for i in ids:
        if i not in book: n += 1; book[i] = n
    return {i: book[i] for i in ids}

# ------------------------------------------------------------ pictures
def load(p):
    if os.path.exists(p): return Image.open(p).convert('RGBA')
    missing.append(os.path.relpath(p, ROOT)); return None
def fit(im, w, h, cover=True):
    k = (max if cover else min)(w / im.width, h / im.height); im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS); o = Image.new('RGBA', (w, h), BACK + (255,)); o.alpha_composite(im, (max(0, (w - im.width) // 2), max(0, (h - im.height) // 2)) if im.width <= w and im.height <= h else (0, 0), ((im.width - w) // 2 if im.width > w else 0, (im.height - h) // 2 if im.height > h else 0)) if im.width >= w and im.height >= h else o.alpha_composite(im, ((w - im.width) // 2, (h - im.height) // 2)); return o
def trim(im):
    """cuts the empty studio away round a model"""
    from PIL import ImageChops
    rgb = im.convert('RGB'); box = ImageChops.difference(rgb, Image.new('RGB', im.size, rgb.getpixel((2, 2)))).convert('L').point(lambda v: 255 if v > 14 else 0).getbbox()
    if not box: return im
    m = max(im.size) // 45; return im.crop((max(0, box[0] - m), max(0, box[1] - m), min(im.width, box[2] + m), min(im.height, box[3] + m)))
STUDIO = ('/monsters/', '/weapons/', '/hero/', '/animals/', '/assets/')
def words(d, text, w, f):
    lines, cur = [], ''
    for t in text.split():
        n = (cur + ' ' + t).strip()
        if d.textlength(n, font=f) > w and cur: lines.append(cur); cur = t
        else: cur = n
    return lines + [cur]
def badge(d, x, y, text, f, fill=(150, 34, 20)):
    w = d.textlength(text, font=f); h = f.size; d.rounded_rectangle((x, y, x + w + h * .9, y + h * 1.5), h * .4, fill=fill, outline=GOLD, width=max(1, h // 14)); d.text((x + h * .45, y + h * .12), text, font=f, fill=(255, 245, 225)); return w + h * .9
def sheet(name, cells, cols, w, h, cover=True, size=17):
    """cells: (code, title, picture file). One picture with numbers and names."""
    f, fb = font(size), font(size + 5); rows = (len(cells) + cols - 1) // cols; cap = round(size * 2.9); s = Image.new('RGB', (cols * (w + 8) + 8, rows * (h + cap + 8) + 8), (12, 9, 8)); d = ImageDraw.Draw(s)
    for i, (code, title, file) in enumerate(cells):
        x, y = 8 + i % cols * (w + 8), 8 + i // cols * (h + cap + 8); im = load(file); lone = any(k in file for k in STUDIO); im = trim(im) if im and lone else im; s.paste((fit(im, w, h, cover and not lone) if im else Image.new('RGB', (w, h), BACK)).convert('RGB'), (x, y)); badge(d, x + 5, y + 5, str(code), fb)
        for j, line in enumerate(words(d, title, w - 6, f)[:2]): d.text((x + w / 2, y + h + 4 + j * size * 1.25), line, font=f, fill=INK, anchor='ma')
    s.save(f'{OUT}/{name}.jpg', quality=84); return f'{REL}/{name}.jpg'
def shot(name, file, w, h, code=None):
    im = load(file)
    if im is None: return None
    s = fit(im, w, h).convert('RGB'); badge(ImageDraw.Draw(s), 8, 8, code, font(max(18, w // 20))) if code else None; s.save(f'{OUT}/{name}.jpg', quality=83); return f'{REL}/{name}.jpg'
def draw_map(key, out, label):
    """the map from above with a code on every place"""
    p = f'{MAPS}/map-{key}.jpg'
    if os.path.exists(p): im = Image.open(p).convert('RGB'); spots = json.load(open(p[:-3] + 'json', encoding='utf-8-sig'))
    else: missing.append(f'map-{key}'); return []
    W = 1700; H = round(W * im.height / im.width); im = im.resize((W, H), Image.LANCZOS); d = ImageDraw.Draw(im, 'RGBA')
    for s in spots:
        t = label(s)
        if not t: continue
        x, y = s['x'] * W, s['y'] * H; code, title, small = t
        if not small and s['w'] * W > 60 and key in 'abfjs': d.rectangle((x - s['w'] * W / 2, y - s['h'] * H / 2, x + s['w'] * W / 2, y + s['h'] * H / 2), outline=GOLD + (150,), width=3)
        f = font(17 if small else 34); w = d.textlength(code, font=f) + f.size * .9; badge(d, x - w / 2, y - f.size * (.75 if small else 1.1), code, f, (38, 74, 120) if small == 1 else (52, 96, 40) if small == 2 else (150, 34, 20))
        if title: g = font(21); [d.text((x, y + 24 + 24 * j), l, font=g, fill=(255, 250, 235), anchor='ma', stroke_width=3, stroke_fill=(0, 0, 0)) for j, l in enumerate(words(d, title, max(150, s['w'] * W), g))]
    im.save(f'{OUT}/{out}.jpg', quality=85); return spots

img = lambda p, w=None, alt='': f'<img src="{p}"' + (f' width="{w}"' if w else '') + f' alt="{alt}">' if p else '-'
def table(head, rows): return '\n'.join(['| ' + ' | '.join(head) + ' |', '|' + '---|' * len(head)] + ['| ' + ' | '.join(str(c).replace('|', '/').replace('\n', ' ') for c in r) + ' |' for r in rows])
def fold(title, body, open_=False): return f'<details{" open" if open_ else ""}>\n<summary><b>{title}</b></summary>\n\n{body}\n\n</details>\n'

# ------------------------------------------------------------ what the game says
game, beasts, itemf = data('game'), data('bestiary'), data('items'); items = itemf['items']; realms = game['realms']; foes = [e for e in beasts['foes'] if e['Role'] != 4]; people = {p['id']: p for p in data('people-village') + data('people-halls')}; quests = [q for q in game['quests']]; stages = game['stages']; forge = [p for p in data('props-forge') if p['file'].replace('forge-village-', '') not in ('sheep', 'goat', 'cow', 'pig', 'dog', 'cat', 'hen', 'rooster')]; foe_name = {e['Id']: e['Name'] for e in foes}
WORLDS = {r['key']: i + 1 for i, r in enumerate(realms)}; FORMS = dict(shell='a shield while its kin live', swarm='calls its kin and eats them', giant='grows', wraith='blinks around', mirror='three stand where one stood', burn='the ground burns', storm='the sky falls', beast='turns into a beast'); minds = {}
for m in re.finditer(r'\["(\w+)"\] = new Kit\("([^"]*)", "([^"]*)", "([^"]*)", "([^"]*)"(?:, "([^"]*)")?\)', open(ROOT + '/src/game/Assets/Game/Runtime/BossMind.cs', encoding='utf-8-sig').read()): minds[m[1]] = m.groups()[1:]
rooms = {k: [z for z in data(f) if z['title']] for k, f in (('A', 'rooms1'), ('B', 'rooms2'), ('F', 'rooms-fort'), ('J', 'rooms-jungle'), ('S', 'rooms-wreck'))}; md = []; add = md.append

# ---- stages, maps, rooms
room = {}   # from the start outwards, the boss last
for k in 'ABFJS':
    if k in 'JS': walk = ['The River Gate', 'The Fern Road', 'The Hall of the Great Fig', 'The Drowned Idol', 'The Rotten Camp', 'The Long Water', "The Regent's Bank", "The Porters' Way", "The Priests' Way", 'The River Road', 'The Drowned Road', 'The Royal Landing', 'The Road of Crates'] if k == 'J' else ['The Torn Bunks', 'The Forward Tubes', 'The Dead Batteries', 'The Control Room', 'The Cold Galley', 'The Engine That Waits', 'The Silent Motors', 'The Way Down', 'The Thinking Room', 'The Egg Hold', 'The Flooded Bilge', 'The Broken Keel', 'The Captain Below']; rooms[k].sort(key=lambda z: walk.index(z['title']))
    elif k != 'F': s0 = next(z for z in rooms[k] if z['title'] == 'The Last Candle'); rooms[k].sort(key=lambda z: (z['title'] == 'The Drowned Crypt', math.hypot(z['x'] - s0['x'], z['z'] - s0['z'])))
    else: rooms[k].sort(key=lambda z: ['The Ember Bridge', 'The Outer Ward', 'The Beast Pens', 'The Hall of Scales', 'The Court of Vharoth'].index(z['title']))
    ids = [z['title'] for z in rooms[k]]; room[k] = {t: f'{k}{n}' for t, n in number('room ' + k, ids).items()}
for k, f in (('a', 'map-a'), ('b', 'map-b'), ('f', 'map-fortress'), ('j', 'map-jungle'), ('s', 'map-wreck')): draw_map(k, f, lambda s, k=k: (room[k.upper()][s['name']], s['name'], 0) if s['name'] in room[k.upper()] else None)
house = number('house', game['houses']); person = number('person', sorted(people)); portal_names = ['The Gate of Embers', 'The Gate of Noon', 'The Gate of Tides', 'The Gate of the Moon']; portal = number('portal', portal_names); beast_names = ['sheep', 'goat', 'cow', 'pig', 'dog', 'cat', 'hen', 'rooster', 'rat', 'dragon', 'camel', 'tapir', 'capybara']; place_names = ['The station', 'The caravan court', 'The castle', 'The farmland', 'The Sky Bridge']; place = number('place', place_names); animal = number('animal', beast_names)
draw_map('v', 'map-village', lambda s: (f'House {house[s["name"]]}', '', 0) if s['name'] in house else (f'Portal {portal[s["name"]]}', '', 0) if s['name'] in portal else (f'Place {place[s["name"][1:]]}', s['name'][1:], 0) if s['name'][0] == '#' else (f'{person[s["name"][1:]]}', '', 1) if s['name'][0] == '@' and s['name'][1:] in person else (f'{animal[s["name"][1:]]}', '', 2) if s['name'][0] == '*' and s['name'][1:] in animal else None)

boss_no = {s['model']: s['stage'] for s in stages}; el = {b['model']: b['element'] for b in beasts['bosses']}
add('''## Library
Everything in the game has a **number**. Say the number and we both know what you mean: "make **House 1** bigger", "**Stage 2** is too dark", "**Boss 7** needs more life".

| Say | What it is | How many |
|---|---|---|
''' + '\n'.join(f'| [**{a}**](#{l}) | {w} | {n} |' for a, l, w, n in (
    ('World 1, Stage 1', 'worlds-and-stages', 'a world, and one floor of the halls', f'5 worlds, {len(stages)} stages'), ('Map A, Room A1', 'dungeon-maps', 'a floor plan and a room on it', f'2 plans + fortress, jungle, wreck + village, {sum(len(r) for r in room.values())} rooms'), ('Boss 1', 'bosses', 'the boss at the end of the stage with the same number', len(boss_no)), ('Monster 1', 'monsters', '', len(foes)), ('Weapon 1, Shape 1, Shield 1', 'weapons-and-shields', 'a weapon you can find, and its 3D shape', f'{sum(i["type"] == "weapon" for i in items)} weapons, 21 shapes, {sum(i["type"] == "shield" for i in items)} shields'),
    ('House 1, floor 0', 'houses', 'a house you can walk into; floor -1 is the cellar', len(house)), ('Place 1', 'places', 'the station, the bazaar, the castle, the farmland and the Sky Bridge', len(place)), ('Portal 1', 'portals', '', len(portal)), ('Person 1', 'people', '', len(people)), ('Quest 1', 'quests', '', len(quests)), ('Animal 1', 'animals', '', len(animal)), ('Object 1', 'objects', 'our own 3D things', len(forge)), ('Item 1', 'items', 'armour, rings, potions, scrolls, materials', sum(i['type'] not in ('weapon', 'shield') for i in items)))) + '\n')
add('### Worlds and stages\nA stage is one floor of the halls. The five worlds come one after the other, then again, with other bosses. Odd stages use Map A, even stages Map B.\n')
world_pic = lambda i: shot(f'world-{i + 1}', f"{IMG}/places/{realms[i]['key']}-ossuary-hall.jpg", 640, 360, f'World {i + 1}')
wp = [world_pic(i) for i in range(5)]; add('| ' + ' | '.join(f"World {i + 1}<br>{r['name']}" for i, r in enumerate(realms)) + ' |\n|' + '---|' * 5 + '\n| ' + ' | '.join(img(p, None, f'World {i + 1}') for i, p in enumerate(wp)) + ' |\n')
add(table(['Stage', 'World', 'Map', 'Boss at the end'], [(f"**Stage {s['stage']}**", f"World {s['realm'] + 1}, {realms[s['realm']]['name']}", f"Map {s['map'].upper()}", f"Boss {s['stage']}, {s['boss']}") for s in stages]) + '\n')
add('### Dungeon maps\n')
for k, f, t in (('A', 'map-a', 'Map A: stages 1, 3, 5, 7 ...'), ('B', 'map-b', 'Map B: stages 2, 4, 6, 8 ...'), ('F', 'map-fortress', 'Map F: Cinderhold, the fortress behind Portal 1'), ('J', 'map-jungle', 'Map J: The Drowned Green, the jungle behind Portal 3'), ('S', 'map-wreck', 'Map S: The Iron Wreck, the submarine in the river of Map J')):
    rows = []
    for z in sorted(rooms[k], key=lambda z: int(room[k][z['title']][1:])): rows.append((f"**{room[k][z['title']]}**", z['title'], f"{z['w']:.0f} x {z['h']:.0f} m", sum(p['n'] for p in z['packs']) or ('the boss' if z['title'] == 'The Drowned Crypt' else 'Animal 10, the dragon' if 'Vharoth' in z['title'] else '-')))
    add(f'**{t}**\n\n{img(f"{REL}/{f}.jpg", "100%", t)}\n\n' + fold(f'Rooms of map {k}', table(['Room', 'Name in World 1' if k in 'AB' else 'Name', 'Size', 'Monsters'], rows)))
for i, r in enumerate(realms):
    k = 'B' if (i + 1) % 2 == 0 else 'A'; cells = [(room[k][z['title']], (r['rooms'][realms[0]['rooms'].index(z['title'])] if z['title'] in realms[0]['rooms'] else z['title']), f"{IMG}/places/{r['key']}-{slug(z['title'])}.jpg") for z in sorted(rooms[k], key=lambda z: int(room[k][z['title']][1:]))]; add(fold(f"Rooms in World {i + 1}, {r['name']} (Stage {i + 1})", img(sheet(f'rooms-world-{i + 1}', cells, 3, 520, 292, size=22), '100%', f'Rooms in world {i + 1}')))
add(fold('Rooms of the fortress', img(sheet('rooms-fortress', [(room['F'][z['title']], z['title'], f"{IMG}/places/fort-{slug(z['title'])}.jpg") for z in rooms['F']], 3, 520, 292, size=22), '100%', 'Rooms of the fortress')))
for k, f, t in (('J', 'jungle', 'Places in the jungle'), ('S', 'wreck', 'Rooms of the submarine')): add(fold(t, img(sheet(f'rooms-{f}', [(room[k][z['title']], z['title'], f"{IMG}/places/{f}-{slug(z['title'])}.jpg") for z in rooms[k]], 3, 520, 292, size=22), '100%', t), True))
add(f'**Candlepeak, the village.** Red: houses and portals. Blue: people (Person ...). Green: animals (Animal ...).\n\n{img(f"{REL}/map-village.jpg", "100%", "Map of the village")}\n')

# ---- bosses
add('### Bosses\nBoss 1 waits at the end of Stage 1, Boss 2 at the end of Stage 2, and so on. Every boss changes twice in the fight; some have a second life.\n'); models = sorted(boss_no, key=boss_no.get)
add(img(sheet('bosses', [(boss_no[m], next(s['boss'] for s in stages if s['model'] == m), f'{IMG}/monsters/boss-{m}.jpg') for m in models], 5, 330, 377, size=20), '100%', 'The 20 bosses with their numbers') + '\n'); rows = []
for m in models:
    kin, f1, f2, moves, second = minds.get(m, ('', '', '', '', None)); say = lambda f: FORMS.get(f.split(':')[0], f) + (f" ({foe_name.get(f.split(':')[1], f.split(':')[1])})" if ':' in f else ''); rows.append((f'**Boss {boss_no[m]}**', next(s['boss'] for s in stages if s['model'] == m), f"World {WORLDS[next(b['realm'] for b in beasts['bosses'] if b['model'] == m)]}", ', '.join(foe_name.get(x, x) for x in kin.split()), f'1: {say(f1)}<br>2: {say(f2)}', second or '-'))
wild = [e for e in beasts['foes'] if e['Id'] in ('rootking', 'iron_leviathan')]; add('Two more bosses do not belong to a stage: **Boss J** in the jungle and **Boss S** at the bottom of the submarine.\n\n' + img(sheet('bosses-wild', [('J' if e['Id'] == 'rootking' else 'S', e['Name'], f"{IMG}/monsters/{e['Id']}.jpg") for e in sorted(wild, key=lambda e: e['Id'] != 'rootking')], 2, 420, 480, size=22), None, 'Boss J and Boss S') + '\n')
add(fold('What every boss does', table(['Boss', 'Name', 'World', 'Calls', 'Changes', 'Second life'], rows)))

# ---- monsters
add('### Monsters\n'); role = ['fighter', 'shooter', 'brute', 'swarm', 'boss']; where = {}; [where.setdefault(x, []).append(WORLDS[k]) for k, v in beasts['homes'].items() for x in v]; order = [x for k in WORLDS for x in beasts['homes'].get(k, [])] + [e['Id'] for e in foes]; order = [x for x in dict.fromkeys(order) if x in foe_name]; mon = number('monster', order); byid = {e['Id']: e for e in foes}
for i, r in enumerate(realms): mine = sorted([x for x in order if where.get(x, [0])[0] == i + 1], key=mon.get); add(fold(f"World {i + 1}, {r['name']}: Monster {mon[mine[0]]} to {mon[mine[-1]]}", img(sheet(f'monsters-{i + 1}', [(mon[x], foe_name[x], f'{IMG}/monsters/{x}.jpg') for x in mine], 7, 220, 252, size=16), '100%', f'Monsters of world {i + 1}'), i == 0))
rest = sorted([x for x in order if x not in where], key=mon.get)
if rest: add(fold('Others (from the fortress, the jungle, the submarine and the old halls)', img(sheet('monsters-6', [(mon[x], foe_name[x], f'{IMG}/monsters/{x}.jpg') for x in rest], 7, 220, 252, size=16), '100%', 'Other monsters')))
add(fold('All monsters in a table', table(['Monster', 'Name', 'Kind', 'Life', 'Damage', 'Worlds'], [(f'**{mon[x]}**', foe_name[x], role[byid[x]['Role']], f"{byid[x]['Health']:.0f}", f"{byid[x]['Damage']:.0f}", ', '.join(map(str, where.get(x, ['-'])))) for x in sorted(order, key=mon.get)])))

# ---- weapons
add('### Weapons and shields\nA **shape** is the 3D model in the hand. A **weapon** is a thing you find or craft: it has a shape, a kind and its own numbers.\n'); shapes = [('sword', 'Straight sword'), ('greatsword', 'Greatsword'), ('flame', 'Flame blade'), ('curved', 'Curved blade'), ('katana', 'Slim blade'), ('axe', 'Axe'), ('club', 'Mace'), ('hammer', 'Hammer'), ('staff', 'Staff'), ('dagger', 'Dagger'), ('spear', 'Spear'), ('shield1', 'Round shield'), ('shield2', 'Knight shield')] + [(i['id'], i['name']) for i in items if i['id'].startswith('lg_') and i['type'] == 'weapon']; shape = number('shape', [s for s, _ in shapes])
add(img(sheet('shapes', [(f'Shape {shape[s]}', t, f'{IMG}/weapons/{s}.jpg') for s, t in shapes], 7, 230, 230, size=18), '100%', 'The 3D shapes of the weapons') + '\n\n' + img(sheet('hands', [(f'Shape {shape[s]}', t + ' in the hand', f'{IMG}/hero/w-{s}.jpg') for s, t in shapes], 7, 230, 306, size=16), '100%', 'The hero holds every shape') + '\n')
RAR = ['common', 'fine', 'rare', 'epic', 'legendary']; rar = lambda i: RAR[min(4, i.get('rarity', 0))]; icon = lambda i: f"{IMG}/items/{i['id']}.png"; ws = [i for i in items if i['type'] == 'weapon']; wn = number('weapon', [i['id'] for i in sorted(ws, key=lambda i: (i['class'], i.get('rarity', 0), i.get('dmg', 0)))]); ws.sort(key=lambda i: wn[i['id']]); sh = [i for i in items if i['type'] == 'shield']; sn = number('shield', [i['id'] for i in sh])
add(fold(f'All {len(ws)} weapons', img(sheet('weapons', [(wn[i['id']], i['name'], icon(i)) for i in ws], 10, 150, 130, False, 14), '100%', 'All weapons') + '\n\n' + table(['Weapon', 'Name', 'Kind', 'Grade', 'Damage', 'Speed', 'Element', 'From level'], [(f"**{wn[i['id']]}**", i['name'], i['class'], rar(i), i.get('dmg'), i.get('spd'), i.get('elem'), i.get('lvl', 1)) for i in ws])))
add(fold(f'All {len(sh)} shields', img(sheet('shields', [(sn[i['id']], i['name'], icon(i)) for i in sh], 6, 150, 130, False, 14), None, 'All shields')))

# ---- village
add('### Houses\nFloor -1 is the cellar, floor 0 the ground floor. Say "House 1, floor 2". House 4 and House 7 gave their place to the castle (Place 3).\n'); LV = [('outside', 'Outside'), ('floor-1', 'Floor -1'), ('floor0', 'Floor 0'), ('floor1', 'Floor 1'), ('floor2', 'Floor 2')]
for h, n in sorted(((h, n) for h, n in house.items() if h in game['houses']), key=lambda x: x[1]): live = [p['name'] for p in people.values() if p['house'] == h]; add(f"**House {n}: {h}**" + (f" (home of {', '.join(live)})" if live else '') + '\n\n' + img(sheet(f'house-{n}', [(t, h if t == 'Outside' else f'House {n}, {t.lower()}', f'{IMG}/places/{slug(h)}-{f}.jpg') for f, t in LV], 5, 380, 260, size=17), '100%', f'House {n}, {h}') + '\n')
add('### Places\nBig places of the village that are not one house. Say "Place 3, the garden".\n'); PL = {'The station': [('station', 'The night line')], 'The caravan court': [('bazaar', 'The bazaar')], 'The castle': [('castle-gate', 'The gate'), ('castle-ward', 'The ward'), ('castle-chapel', 'The chapel'), ('castle-court', 'The court'), ('castle-stair', 'The great stair'), ('castle-garden', 'The garden')], 'The farmland': [('farm-beds', 'The farmland'), ('farm-moon', 'The moon house')], 'The Sky Bridge': [('sky-bridge', 'The Sky Bridge')]}
add(img(sheet('places', [(f'Place {place[p]}', t if p != 'The castle' else 'The castle: ' + t.lower(), f'{IMG}/places/{f}.jpg') for p in place_names for f, t in PL[p]], 4, 420, 260, size=18), '100%', 'The station, the bazaar, the castle, the farmland and the Sky Bridge') + '\n')
add('### Portals\nAround the great candle. Portal 1 and Portal 3 are open from the start. The others open with two candle coins, one on each stone.\n'); to = {'The Gate of Embers': 'Cinderhold, the fortress (Map F)', 'The Gate of Noon': 'Stage 5', 'The Gate of Tides': 'The Drowned Green, the jungle (Map J)', 'The Gate of the Moon': 'Stage 4'}; pf = {'The Gate of Embers': 'forest', 'The Gate of Noon': 'sun', 'The Gate of Tides': 'tide', 'The Gate of the Moon': 'moon'}
add('| ' + ' | '.join(f'Portal {portal[p]}<br>{p}' for p in portal_names) + ' |\n|' + '---|' * 4 + '\n| ' + ' | '.join(img(shot(f'portal-{portal[p]}', f'{ROOT}/docs/images/portal-{pf[p]}.jpg', 640, 420, f'Portal {portal[p]}'), None, p) for p in portal_names) + ' |\n| ' + ' | '.join('to ' + to[p] for p in portal_names) + ' |\n')
pl = sorted(people, key=person.get); add('### People\n' + fold(f'All {len(pl)} people', img(sheet('people', [(person[p], people[p]['name'], f'{IMG}/people/{p}-face.jpg') for p in pl], 10, 150, 150, size=14), '100%', 'All people') + '\n\n' + table(['Person', 'Name', 'Where', 'Trade or service'], [(f'**{person[p]}**', people[p]['name'], (f"House {house[people[p]['house']]}, floor {people[p]['floor']}" if people[p]['house'] in house else 'in the halls' if p in {x['id'] for x in data('people-halls')} else 'in the streets'), ' '.join(x for x in (people[p]['merchant'] and 'trader', people[p]['service'], people[p]['role'] if people[p]['role'] != 'folk' else '') if x) or '-') for p in pl])))
qn = number('quest', [q['id'] for q in quests]); who = lambda i: f"{people[i]['name']} (Person {person[i]})" if i in people else i; add('### Quests\n' + img(sheet('quests', [(qn[q['id']], q['title'], f"{IMG}/people/{q['giver']}-face.jpg") for q in sorted(quests, key=lambda q: qn[q['id']])], 7, 220, 190, size=17), '100%', 'Who gives which quest') + '\n\n' + fold('All quests in a table', table(['Quest', 'Name', 'From', 'What to do', 'Reward'], [(f"**{qn[q['id']]}**", q['title'], who(q['giver']), '<br>'.join(o['text'] + (f" ({o['need']})" if o['need'] > 1 else '') for o in q['objectives']), f"{q['xp']} xp, {q['gold']} ashes") for q in sorted(quests, key=lambda q: qn[q['id']])])))
title = dict(sheep='Sheep', goat='Goat', cow='Cow', pig='Pig', dog='Village dog', cat='Cat', hen='Hen', rooster='Rooster', rat='Rat (in the halls)', dragon='Vharoth, the dragon (Cinderhold)', camel='Camel (the caravan)', tapir='Tapir (jungle)', capybara='Capybara (jungle)'); add('### Animals\nThese do not fight. Beasts that fight, like wolves and boars, are under [Monsters](#monsters). Birds and butterflies fly over the village.\n\n' + img(sheet('animals', [(animal[a], title[a], f'{IMG}/animals/{a}.jpg' if a != 'dragon' else f'{ROOT}/docs/images/dragon-awake.jpg') for a in beast_names], 5, 330, 283, size=20), '100%', 'The animals') + '\n')

# ---- objects and items
on = number('object', [p['file'] for p in forge]); realm_name = dict(crypt='World 1', frost='World 2', elder='World 3', rift='World 4', brass='World 5', hall='all halls (books, bones, cloth)', village='the village'); add('### Objects\nOur own 3D things.\n')
groups = [(k, [p for p in forge if p['realm'] == k]) for k in realm_name]; other = [p for p in forge if p['realm'] not in realm_name]
for k, g in groups + ([('other', other)] if other else []):
    if g: g.sort(key=lambda p: on[p['file']]); add(fold(f"Things of {realm_name.get(k, 'the fortress and other places')} ({len(g)})", img(sheet(f'objects-{k}', [(on[p['file']], p['name'].capitalize(), f"{IMG}/assets/{p['file']}.jpg") for p in g], 8, 190, 190, size=15), '100%', f'Objects: {k}')))
kinds = [('Armour', ('head', 'chest', 'hands', 'legs')), ('Rings and amulets', ('ring', 'amulet')), ('Potions, scrolls and skill books', ('potion', 'scroll', 'skill')), ('Materials and ore', ('material', 'ore')), ('Trophies and quest things', ('trophy', 'quest'))]; ordered = [i for _, t in kinds for k in t for i in items if i['type'] == k]; ordered += [i for i in items if i not in ordered and i['type'] not in ('weapon', 'shield')]; inn = number('item', [i['id'] for i in ordered]); add('### Items\n')
for t, k in kinds: g = sorted([i for i in ordered if i['type'] in k], key=lambda i: inn[i['id']]); add(fold(f'{t} ({len(g)})', img(sheet('items-' + slug(t), [(inn[i['id']], i['name'], icon(i)) for i in g], 10, 150, 120, False, 14), '100%', t)))
add('_The numbers live in [`docs/library/codes.json`](docs/library/codes.json) and never change. `python tools/library/library.py` makes this library again. Every thing with all its numbers: open `website/index.html`._')

# ------------------------------------------------------------ write
json.dump(codes, open(CODES, 'w', encoding='utf-8', newline='\n'), indent=1, ensure_ascii=False); R = ROOT + '/docs/library/README.md'; s = open(R, encoding='utf-8').read(); a, b = '<!-- library: made by tools/library/library.py, do not edit by hand -->', '<!-- /library -->'; body = f'{a}\n' + '\n'.join(md) + f'\n{b}'
body = body.replace('docs/images/', '../images/').replace('](docs/library/codes.json)', '](codes.json)') # links start in docs/library
s = s[:s.index(a)] + body + s[s.index(b) + len(b):]; open(R, 'w', encoding='utf-8', newline='\n').write(s)
size = sum(os.path.getsize(f'{OUT}/{f}') for f in os.listdir(OUT)) / 1e6; print(f'library {len(s.encode()) / 1e3:.0f} KB, {len(os.listdir(OUT))} pictures, {size:.1f} MB; missing {len(missing)}: {missing[:12]}')
