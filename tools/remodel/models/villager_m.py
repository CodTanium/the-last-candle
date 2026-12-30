"""A villager: linen, wool and leather, plus loose clothes that only some people wear. The work is in _folk.py."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _folk import *
PREFAB = 'villager_m'; OWN_ARMOUR = False; CLASSIC = False; JPG = True
BAKE = ['skin,wool', 'dye', 'gear', 'winter']
def build(draft): return build_folk(draft, False)
