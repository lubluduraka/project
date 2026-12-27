# Доска объявлений для площади. Ноль — середина между столбами, лицо на -Y.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(5); GEO = []
def geo(name, origin=(0, 0, 0)): g = Geo(name, origin, 48); GEO.append(g); return g
b = geo("SquareBoard")
for s in (-1, 1):
    beam(b, (s*.92, 0, -.3), (s*.92, 0, 2.28), .11, .11, "Veil_Bark", (.70, .62, .54), R); block(b, (.19, .19, .16), "Veil_Stone", (.8, .8, .78), R, M=Matrix.Translation((s*.92, 0, -.03)), bev=.02, amp=.005)
    beam(b, (s*.92, -.02, 1.90), (s*.62, -.02, 2.20), .06, .06, "Veil_Bark", (.66, .58, .5), R)
for i in range(6): block(b, (1.74, .032, .182), "Veil_Boards", mul((.80, .70, .58), R.uniform(.9, 1.07)), R, M=Matrix.Translation((0, .0, .86+i*.186)), bev=.007, amp=.002, step=.2)
for z in (.80, 1.98): block(b, (1.80, .06, .07), "Veil_WoodDark", (.86, .74, .6), R, M=Matrix.Translation((0, -.01, z)), bev=.010, step=.25)
for s in (-1, 1):
    M = Matrix.Translation((0, s*.17, 2.33)) @ Matrix.Rotation(-s*.50, 4, "X")
    for i in range(3): block(b, (2.24, .135, .024), "Veil_Boards", mul((.52, .50, .46), R.uniform(.86, 1.1)), R, M=M @ Matrix.Translation((0, (i-1)*.128, i*.0)), bev=.005, amp=.002, step=.3)
beam(b, (-1.1, 0, 2.27), (1.1, 0, 2.27), .07, .09, "Veil_Bark", (.66, .58, .5), R)
for x, z, w, h, a in ((-.62, 1.62, .22, .16, .06), (-.60, 1.22, .20, .28, -.05), (.64, 1.66, .24, .14, -.03)):       # старые выцветшие листки
    block(b, (w, .002, h), "Veil_Paper", (.70, .64, .52), R, M=Matrix.Translation((x, -.019, z-h/2)) @ Matrix.Rotation(a, 4, "Y"), bev=.0005, amp=0, step=.08); tube(b, [(x, -.018, z+h/2-.02), (x, -.028, z+h/2-.02)], .006, 6, "Veil_Oxide", (.7, .5, .4))
g = geo("D_SquareList"); g.decal = True; plane(g, (.02, -.0205, 1.42), (1, 0, 0), (0, 0, 1), .62, .82, "Decal_SquareList")
g = geo("I_FourthStrip"); g.decal = True; plane(g, (.02, -.0225, 1.235), (1, .0, 0), (0, 0, 1), .56, .085, "Decal_NameEmpty")
coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]; bake(pairs[:1], rays=20, dist=.6); export(EXPORT+"SquareBoard.fbx", [o for _, o in pairs]); print("done")
