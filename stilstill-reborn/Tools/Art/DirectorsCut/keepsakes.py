# Вещи, которые остались: ключ, жетон, свистулька, почтовый журнал, фонарь-отметки. Каждая вокруг своего нуля.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(11); GEO = []; OX = {}
def geo(name, x): g = Geo(name, (x, 0, 0), 40); GEO.append(g); return g
BR = "Veil_Battery"
# ключ на гвозде: ноль — шляпка гвоздя, стена позади (+Y), висит вниз
g = geo("K_Key", 0); T = lambda x, z, y=-.012: (x, y, z)
tube(g, [(0, .01, 0), (0, -.022, .004)], .0035, 7, "Veil_Oxide", (.6, .45, .36)); tube(g, [(0, -.022, .004), (0, -.025, .004)], .007, 9, "Veil_Oxide", (.6, .45, .36))
tube(g, [T(.018*math.sin(a), -.020-.018*math.cos(a+math.pi)*-1) for a in [2*math.pi*i/22 for i in range(22)]], .0042, 7, "Veil_Metal", (.72, .66, .56), closed=True)
tube(g, [T(0, -.036), T(0, -.118)], .0048, 9, "Veil_Metal", (.72, .66, .56)); tube(g, [T(0, -.040), T(0, -.046)], .0078, 10, "Veil_Metal", (.72, .66, .56))
for z, w in ((-.100, .020), (-.112, .026)): block(g, (w, .0045, .0075), "Veil_Metal", (.70, .64, .54), R, M=Matrix.Translation((w/2, -.012, z)), bev=.0008, amp=0, step=.05)
tube(g, [T(-.008, -.030, -.017), T(-.030, -.050, -.018), T(-.034, -.066, -.016)], .0013, 5, "Veil_Cord", (.8, .7, .5)); block(g, (.034, .0025, .052), "Veil_Wood", (.86, .70, .50), R, M=Matrix.Translation((-.036, -.015, -.092)) @ Matrix.Rotation(.12, 4, "Y"), bev=.004, amp=.0004, step=.05)
# жетон: лежит на полке, латунный овал с ласточкой и бечёвкой
g = geo("K_Token", 1)
n = 30; oval = lambda k, z: [(1+math.cos(2*math.pi*i/n)*.030*k, math.sin(2*math.pi*i/n)*.021*k, z) for i in range(n)]
rings = [oval(1, 0), oval(1.02, .0012), oval(1.0, .0034), oval(.90, .0034), oval(.87, .0026), oval(.001, .0027)]; vs = [v for r in rings for v in r]
g.add(vs, [(k*n+i, k*n+(i+1) % n, (k+1)*n+(i+1) % n, (k+1)*n+i) for k in range(5) for i in range(n)], BR, (.92, .80, .56))
sw = [[(-.016, .006), (-.008, .0032), (0, .0006), (.006, .0014), (.011, 0)], [(-.016, .009), (.008*-1, .0052), (.004*-1, .0014)], [(0, .0006), (-.004, -.0038), (-.011, -.009)], [(.001, 0), (-.001, -.005), (-.005, -.012)]]
for p in sw: tube(g, [(1+x, y, .0031) for x, y in p], .0008, 5, BR, (.50, .40, .26))
tube(g, spline([(1+.026, .0, .005), (1.042, .012, .002), (1.062, .004, .0016), (1.070, -.022, .0016), (1.048, -.036, .0016), (1.020, -.032, .0018), (.996, -.040, .0016)], 6), .0014, 5, "Veil_Cord", (.86, .74, .56))
# свистулька: жестяная, с шариком, на шнурке
g = geo("K_Whistle", 2); cx = 2
def drum(y0, y1, r): tube(g, [(cx, y0, .0165), (cx, y0+.001, .0165), (cx, y1-.001, .0165), (cx, y1, .0165)], [r*.93, r, r, r*.93], 26, "Veil_Metal", (.84, .80, .72))
drum(-.0095, .0095, .0160); block(g, (.040, .0165, .0115), "Veil_Metal", (.84, .80, .72), R, M=Matrix.Translation((cx+.026, 0, .0262)), bev=.0022, amp=.0002, step=.03)
block(g, (.0075, .0125, .003), "Veil_Crow", (.4, .4, .4), R, M=Matrix.Translation((cx+.010, 0, .0352)), bev=.0008, amp=0, step=.03); block(g, (.0014, .0125, .0055), "Veil_Crow", (.4, .4, .4), R, M=Matrix.Translation((cx+.0463, 0, .0292)), bev=.0004, amp=0, step=.03)
tube(g, [(cx-.0165+.005*math.cos(a), 0, .020+.005*math.sin(a)) for a in [2*math.pi*i/12 for i in range(12)]], .0010, 5, "Veil_Metal", (.7, .66, .6), closed=True)
for (a, b), c in (((-.0105, 0), (.5, .3, .26)),):      # буква M на боку
    tube(g, [(cx-.006, a, .010), (cx-.006, a, .022), (cx, a, .015), (cx+.006, a, .022), (cx+.006, a, .010)], .0008, 5, "Veil_Oxide", c)
tube(g, spline([(cx-.021, 0, .020), (cx-.040, .010, .006), (cx-.058, .030, .0016), (cx-.030, .046, .0016), (cx+.012, .034, .0016), (cx+.034, .046, .0016)], 6), .0016, 5, "Veil_Cord", (.62, .30, .24))
# почтовый журнал: обложка, блок, корешок, закладка
g = geo("K_Register", 3)
def B(sz, p, m, t, bev=.002, amp=.0006, rz=0): block(g, sz, m, t, R, M=Matrix.Translation(p) @ Matrix.Rotation(rz, 4, "Z"), bev=bev, amp=amp, step=.06)
B((.236, .306, .004), (3, 0, 0), "Veil_Linen", (.30, .37, .48)); B((.222, .292, .024), (3.003, 0, .004), "Veil_Paper", (.90, .84, .70), .001, .0012); B((.236, .306, .004), (3.001, .001, .028), "Veil_Linen", (.32, .39, .50), rz=.006)
tube(g, [(2.883, -.150, .016), (2.883, .150, .016)], .0155, 10, "Veil_Linen", (.24, .28, .36), squash=None)
for s in (-1, 1): B((.045, .045, .0018), (3.098, s*.131, .0312), "Veil_Oxide", (.62, .50, .42), .001, 0, .006)
B((.014, .36, .001), (3.03, -.035, .020), "Veil_Oxide", (.72, .30, .26), .0002, .0004)
g = geo("K_RegisterLabel", 3); g.decal = True; plane(g, (3.004, .040, .0327), (1, 0, 0), (0, 1, 0), .135, .085, "Decal_Register")
for i, k in enumerate((17, 9, 14)):                    # латунные таблички архива
    x = 4+i; g = geo(f"K_Plate{k}", x); block(g, (.155, .004, .088), BR, (.80, .72, .54), R, M=Matrix.Translation((x, 0, -.044)), bev=.004, amp=.0003, step=.05)
    for sx in (-1, 1): tube(g, [(x+sx*.066, -.001, 0), (x+sx*.066, -.004, 0)], .0036, 8, "Veil_Metal", (.7, .66, .6))
    g = geo(f"K_PlateNo{k}", x); g.decal = True; plane(g, (x, -.0032, 0), (1, 0, 0), (0, 0, 1), .112, .074, f"Decal_Plate{k}")
coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]; bake([p for p in pairs if not p[0].name.startswith(("K_PlateNo", "K_RegisterL"))], rays=16, dist=.05)
bpy.ops.wm.save_as_mainfile(filepath=HERE+"keepsakes.blend", compress=True)
for g, o in pairs: o.location.x = 0
export(EXPORT+"Keepsakes.fbx", [o for _, o in pairs]); print("done")
import lookstation as L, view
bpy.ops.wm.open_mainfile(filepath=HERE+"keepsakes.blend"); L.paint(); L.world((.5, .52, .56), .8)
l = bpy.data.lights.new("k", "SUN"); l.energy = 3; q = bpy.data.objects.new("k", l); q.rotation_euler = (.7, .3, .2); bpy.context.scene.collection.objects.link(q)
for i, (e, a) in enumerate((((.06, -.30, .03), (0, 0, -.05)), ((1.03, -.11, .12), (1.015, -.005, 0)), ((2.04, -.13, .11), (2, 0, .014)), ((3.1, -.42, .36), (3, 0, 0)), ((4.1, -.5, .1), (5, 0, 0)))): view.shot(f"{HERE}Review/t{i+1}.png", e, a, 40, (640, 420))
