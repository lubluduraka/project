# Мелочи Г02: колокольчик на ленте и дворовый жетон с буквой Э.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(23); GEO = []
def geo(name, x): g = Geo(name, (x, 0, 0), 40); GEO.append(g); return g
BR = "Veil_Battery"
g = geo("K_Bell", 0)                                     # ноль — узел на перекладине
prof = [(.008, -.052), (.016, -.055), (.022, -.066), (.025, -.084), (.031, -.100), (.0365, -.108), (.0355, -.1095), (.030, -.102), (.022, -.084), (.018, -.068)]
n = 28; vs = [(math.cos(2*math.pi*i/n)*r, math.sin(2*math.pi*i/n)*r, z) for r, z in prof for i in range(n)]
g.add(vs, [(k*n+(i+1) % n, k*n+i, (k+1)*n+i, (k+1)*n+(i+1) % n) for k in range(len(prof)-1) for i in range(n)], BR, (.90, .76, .50))
tube(g, [(0, .008*math.cos(a), -.046+.010*math.sin(a)) for a in [2*math.pi*i/14 for i in range(14)]], .0022, 6, BR, (.8, .66, .42), closed=True)
tube(g, [(0, 0, -.066), (.002, 0, -.112)], .0016, 6, "Veil_Metal", (.5, .48, .44)); tube(g, [(.002, 0, -.108), (.002, 0, -.112), (.002, 0, -.119), (.002, 0, -.122)], [.003, .0062, .0062, .002], 10, "Veil_Metal", (.5, .48, .44))
def ribbon(pts, w, tint):
    a = [(x-w/2, y, z) for x, y, z in pts]; b = [(x+w/2, y+.001, z) for x, y, z in pts]; k = len(pts)
    g.add(a+b, [(i, i+1, k+i+1, k+i) for i in range(k-1)]+[(k+i, k+i+1, i+1, i) for i in range(k-1)], "Veil_Oxide", tint)
ribbon(spline([(0, -.004, .012), (0, -.007, -.010), (0, -.002, -.036)], 5), .011, (.84, .36, .30))
ribbon(spline([(.004, -.006, .006), (.020, -.012, -.030), (.016, -.004, -.080), (.034, -.010, -.140), (.026, -.002, -.176)], 6), .012, (.80, .34, .28))
ribbon(spline([(-.004, -.006, .006), (-.022, -.010, -.026), (-.030, -.002, -.070), (-.020, -.012, -.112)], 6), .012, (.86, .38, .32))
g = geo("K_YardToken", 1); n = 30; ring = lambda r, z: [(1+math.cos(2*math.pi*i/n)*r, math.sin(2*math.pi*i/n)*r, z) for i in range(n)]
rs = [ring(.022, 0), ring(.0232, .001), ring(.0225, .0032), ring(.0195, .0032), ring(.0188, .0024), ring(.00001, .0024)]
g.add([v for r in rs for v in r], [(k*n+i, k*n+(i+1) % n, (k+1)*n+(i+1) % n, (k+1)*n+i) for k in range(5) for i in range(n)], BR, (.86, .70, .42))
tube(g, [(1+.009*math.cos(a), .009*math.sin(a), .0030) for a in [-2.35+4.7*i/16 for i in range(17)]], .0012, 5, BR, (.42, .32, .2)); tube(g, [(1-.001, 0, .0030), (1+.009, 0, .0030)], .0012, 5, BR, (.42, .32, .2))
coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]; bake(pairs, rays=16, dist=.05)
bpy.ops.wm.save_as_mainfile(filepath=HERE+"postthings.blend", compress=True)
for g, o in pairs: o.location.x = 0
export(EXPORT+"PostThings.fbx", [o for _, o in pairs]); print("done")
import lookstation as L, view
bpy.ops.wm.open_mainfile(filepath=HERE+"postthings.blend"); L.paint(); L.world((.5, .52, .56), .8)
l = bpy.data.lights.new("k", "SUN"); l.energy = 3; q = bpy.data.objects.new("k", l); q.rotation_euler = (.7, .3, .2); bpy.context.scene.collection.objects.link(q)
view.shot(HERE+"Review/t1.png", (.12, -.36, -.02), (0, 0, -.08), 50, (520, 520)); view.shot(HERE+"Review/t2.png", (1.03, -.09, .11), (1, 0, 0), 50, (520, 520))
