"""Starter recipe. Copy it to models/<id>.py, change the lines marked CHANGE, then: bash tools/remodel/remodel.sh <id> draft
This alone already gives: a rounder body and new cloth/leather/metal surfaces made from the old picture. New parts (armour, cloak, bags) go into gear()."""
from remodel import *
PREFAB = 'archer'                                       # CHANGE: the prefab in Assets/Game/Resources/Characters
BAKE = ['body', 'gear']                                 # groups that bake side by side (names of the sets below)
OWN_ARMOUR = True                                       # True: the game does not hang its loose shoulder pieces on this model
SOURCE = 'quaternius-outfits-fantasy/Female_Ranger.fbx' # CHANGE: the model, inside Assets/ThirdParty
PAINT = 'quaternius-outfits-fantasy/T_Ranger_BaseColor.png'; RELIEF = 'quaternius-outfits-fantasy/T_Ranger_Normal.png'   # CHANGE: its pictures
SKIN = ('Regular',)                                     # materials with these words are bare skin: they stay as they are in the game
SHOTS = [('front', 18, .95, 5.6, .25), ('side', -62, .95, 5.6, .25), ('back', 200, .95, 5.6, .25), ('close', 16, 1.42, 2.5, .10)]     # name, way round, height, distance, camera above

def materials():
    old = lambda s: (setattr(s, 'color', s.mix(s.image(os.path.join(PACK, PAINT)), s.color, .25)), s.tangent(os.path.join(PACK, RELIEF)))
    return dict(Body=Mat('Body', (.12, .09, .06), rough=.7, worn=(.25, .2, .14), wear=.4, edge=(.54, .70), grain='leather', mud=.6, setup=old),
        Steel=Mat('Steel', (.235, .24, .255), (.105, .107, .115), 1.0, .44, (.43, .43, .42), wear=.75, grain='metal', edge=(.515, .60), scale=9), Brass=Mat('Brass', (.56, .36, .13), (.28, .165, .055), 1.0, .38, (.86, .64, .31), grain='metal', scale=22))

def gear(K, S):
    """new parts. Plate = a sheet on the body, K.tube = a line, K.ball, K.box, K.lathe = bottle or handle. See warden.py for many examples."""
    ray = lambda u, v: (V((0, -.03, lerp(1.25, 1.45, v))), V((sin(rad(lerp(-40, 40, u))), cos(rad(lerp(-40, 40, u))), 0)))      # a chest plate
    p = Plate(K, S.wrap(ray, .010, far=.4), 24, 16, lambda q: S.weights(q), 'Steel', 'uUvV', 'Brass'); [p.curl(.5 + s * .22, .5, s * .12, .2) for s in (-1, 1)]

def build(draft):
    M = materials(); mats = {n: m.m for n, m in M.items()}; got = bring(SOURCE); rig = next(o for o in got if o.type == 'ARMATURE'); parts = [o for o in got if o.type == 'MESH']; names = []
    for o in list(parts):
        free(o); skin = {i for i, m in enumerate(o.data.materials) if any(k in m.name for k in SKIN)}
        if skin: bpy.data.objects.remove(o); parts.remove(o); continue       # parts with bare skin stay as they are in the game
        names.append(o.name); o.data.materials.clear(); o.data.materials.append(mats['Body']); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); finer(o, 1 if len(o.data.polygons) < 3000 else 0); [o.data.uv_layers.remove(l) for l in [x for x in o.data.uv_layers if x.name != 'UVMap']]
    S = Skin(parts, lambda p: abs(p.x) < .235); K = Kit(); gear(K, S); g = K.build(PREFAB + '_Gear', mats); pack_uv(g, .002); body = join(parts, PREFAB + '_Body')
    return rig, [(body, 'body', 4096, names, False), (g, 'gear', 2048, [], False)], []

def pose(rig):
    for s, x in (('r', 1), ('l', -1)): turn(rig, 'upperarm_' + s, (0, 1, 0), 60 * x)
