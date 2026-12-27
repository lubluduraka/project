# Верёвка поперёк тропы: два кола и провисший трос с лоскутом. Ноль — середина тропы на земле.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(5); GEO = []
g = Geo("RopeGate", (0, 0, 0), 44); GEO.append(g)
for x, l in ((-2.7, -.05), (2.7, .07)):
    tube(g, [Vector((x, 0, -.5)), Vector((x+l*.4, .01, .4)), Vector((x+l, 0, 1.08))], [.075, .070, .062], 9, "Veil_Bark", (.66, .60, .52))
    tube(g, [Vector((x+l*.8+.074*math.cos(a), .074*math.sin(a), .80+.0045*a)) for a in np.linspace(0, 19, 60)], .012, 6, "Veil_Cord", (.82, .74, .60), vscale=6)
rope = [Vector((-2.68+5.38*t, .075-.02*math.sin(t*9), .86-.34*math.sin(math.pi*t)+.05*t)) for t in np.linspace(0, 1, 26)]
tube(g, rope, .014, 7, "Veil_Cord", (.82, .74, .60), vscale=6)
for t in (.30, .52, .71):   # три узла, как на пирсе
    c = rope[int(t*25)]; tube(g, [c+Vector((.02*math.cos(a*2), .026*math.sin(a*2), .02*math.sin(a*3))) for a in np.linspace(0, 6.28, 14)], .013, 6, "Veil_Cord", (.88, .80, .64), closed=True)
coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]
bake(pairs, rays=18, dist=.6); export(EXPORT+"RopeGate.fbx", [o for _, o in pairs]); print("done")
