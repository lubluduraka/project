# Детский велосипед, начало восьмидесятых: рама, звёздочка, крылья, багажник, звонок. Ноль — между колёсами на земле, вперёд +Y.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(9); GEO = []; V = Vector
def geo(name): g = Geo(name, (0, 0, 0), 44); GEO.append(g); return g
RW, B = .305, .50; BL, CH, OX, RB = "Veil_BlueBike", "Veil_Metal", "Veil_Oxide", "Veil_Crow"
blue, chrome, black = (.95, .97, 1), (.80, .80, .78), (.62, .60, .58)
g = geo("Bike")
def T(p, r, mat=BL, tint=blue, n=9, **k): tube(g, [V(x) for x in p], r, n, mat, tint, **k)
def ring(c, r, th, mat, tint, n=48, m=8, flat=1): T([(c[0], c[1]+r*math.cos(a), c[2]+r*math.sin(a)) for a in [2*math.pi*i/n for i in range(n)]], th, mat, tint, m, closed=True)
rear, front, bb, seat, head0, head1 = (0, -B, RW), (0, B, RW), (0, -.06, .275), (0, -.235, .70), (0, .335, .62), (0, .300, .76)
for c in (rear, front):
    ring(c, RW-.018, .0185, RB, black); ring(c, RW-.040, .0095, CH, chrome)
    T([(-.045, c[1], c[2]), (.045, c[1], c[2])], .0055, CH, chrome, 7); T([(-.026, c[1], c[2]), (-.022, c[1], c[2]), (.022, c[1], c[2]), (.026, c[1], c[2])], [.022, .013, .013, .022], CH, chrome, 10)
    for i in range(28):
        a = 2*math.pi*i/28; s = 1 if i % 2 else -1; b = a+s*.42*(1 if i % 4 < 2 else -1)
        T([(s*.021, c[1]+.019*math.cos(b), c[2]+.019*math.sin(b)), (0, c[1]+(RW-.044)*math.cos(a), c[2]+(RW-.044)*math.sin(a))], .0011, CH, (.72, .72, .70), 4)
# рама
T([bb, seat], .0145); T([seat, head1], .0145) if False else T([(0, -.215, .655), (0, .02, .635), (0, .305, .735)], .0135)
T([bb, (0, .12, .42), head0], .0165); T([(0, .345, .585), (0, .293, .785)], .0195)
for s in (-1, 1):
    T([(s*.012, -.075, .275), (s*.045, -.20, .285), (s*.048, -B, RW)], .0085); T([(s*.012, -.222, .668), (s*.042, -.34, .53), (s*.048, -B, RW)], .0075)
    T([(s*.030, .352, .575), (s*.043, .372, .50), (s*.044, .432, .38), (s*.044, B, RW)], [.0125, .0115, .0095, .008])
T([(-.032, .352, .577), (.032, .352, .577)], .012)
# руль, седло, педали
T([(0, .293, .785), (0, .272, .885)], .011, CH, chrome); T([(0, .272, .882), (0, .325, .895)], .012, CH, chrome)
T(spline([V(p) for p in ((-.268, .325, .965), (-.238, .410, .968), (-.13, .385, .925), (0, .325, .896), (.13, .385, .925), (.238, .410, .968), (.268, .325, .965))], 5), .0095, CH, chrome)
for s in (-1, 1): T([(s*.2665, .345, .965), (s*.274, .245, .962)], .0145, RB, black, 9)
T([(0, -.232, .69), (0, -.262, .785)], .0115, CH, chrome)
sd = [(-.40, .060), (-.37, .082), (-.32, .086), (-.27, .062), (-.21, .032), (-.15, .020), (-.125, .012)]; n = 10; vs = []
for y, w in sd:
    for i in range(n): a = 2*math.pi*i/n; vs.append((w*math.cos(a), y, .800+(.026 if math.sin(a) > 0 else .030)*math.sin(a)-(.012 if -.33 < y < -.2 else 0)))
g.add(vs, [(k*n+i, k*n+(i+1) % n, (k+1)*n+(i+1) % n, (k+1)*n+i) for k in range(len(sd)-1) for i in range(n)]+[tuple(range(n))[::-1], tuple((len(sd)-1)*n+i for i in range(n))], "Veil_Bark", (.62, .46, .36))
ring((.036, bb[1], bb[2]), .072, .0035, CH, chrome, 36, 6); ring((.036, bb[1], bb[2]), .022, .006, CH, chrome, 16, 6)
for i in range(5): a = 2*math.pi*i/5; T([(.036, bb[1]+.02*math.cos(a), bb[2]+.02*math.sin(a)), (.036, bb[1]+.07*math.cos(a), bb[2]+.07*math.sin(a))], .004, CH, chrome, 5)
T([(-.052, bb[1], bb[2]), (.052, bb[1], bb[2])], .011, CH, chrome)
for s, a in ((1, -.7), (-1, -.7+math.pi)):
    e = (s*.060, bb[1]+.145*math.cos(a), bb[2]+.145*math.sin(a)); T([(s*.050, bb[1], bb[2]), e], .0075, CH, chrome, 7)
    block(g, (.082, .070, .020), RB, black, R, M=Matrix.Translation((s*.108, e[1], e[2]-.010)), bev=.004, amp=.0004, step=.05)
for z, r in ((.0725, 1), (-.0725, 1)):    # цепь
    T([(.036, bb[1], bb[2]+z), (.036, -.30, .29+z*.62), (.036, rear[1], rear[2]+z*.30)], .0032, OX, (.55, .42, .36), 5)
for a in np.linspace(math.pi/2, 3*math.pi/2, 8)[:-1]: pass
# крылья, багажник, звонок, щиток с царапиной
def guard(c, a0, a1):
    k = 18; vs = []
    for i in range(k+1):
        a = a0+(a1-a0)*i/k
        for w, h in ((-.031, .012), (-.018, .021), (.018, .021), (.031, .012)): vs.append((w, c[1]+(RW+h)*math.cos(a), c[2]+(RW+h)*math.sin(a)))
    f = [(i*4+j, i*4+j+1, i*4+j+5, i*4+j+4) for i in range(k) for j in range(3)]; g.add(vs, f+[q[::-1] for q in f], BL, blue)
guard(rear, .35, math.pi+.15); guard(front, .30, math.pi-.05)
for s in (-1, 1):
    T([(s*.052, rear[1], RW), (s*.055, -.60, .625)], .0042, CH, chrome, 6); T([(s*.055, -.68, .632), (s*.055, -.26, .628)], .0052, CH, chrome, 6)
for y in (-.68, -.60, -.52, -.44): T([(-.055, y, .632), (.055, y, .632)], .0046, CH, chrome, 6)
T([(.105, .372, .935), (.105, .372, .942), (.105, .372, .960), (.105, .372, .968)], [.020, .024, .020, .004], CH, (.9, .9, .88), 14)
for p, q in (((.0, -.02, .652), (.0, .07, .663)), ((.0, .16, .463), (.0, .23, .523))): T([p, q], .0170, OX, (.70, .48, .38), 9)   # содранная краска
for t in (-1, 1): T([(t*.272, .248, .96), (t*.277, .22, .91), (t*.264, .215, .84)], [.004, .003, .001], "Veil_Paper", (.95, .92, .84), 5)
coll = bpy.context.scene.collection; pairs = [(q, finish(q, coll)) for q in GEO]; bake(pairs, rays=16, dist=.18)
bpy.ops.wm.save_as_mainfile(filepath=HERE+"bike.blend", compress=True); export(EXPORT+"Bike.fbx", [o for _, o in pairs]); print("done", sum(len(o.data.polygons) for _, o in pairs))
import lookstation as L, view
bpy.ops.wm.open_mainfile(filepath=HERE+"bike.blend"); L.BASE["Veil_BlueBike"] = (.20, .33, .46); L.paint(); L.world((.5, .52, .56), .8)
l = bpy.data.lights.new("k", "SUN"); l.energy = 3; q = bpy.data.objects.new("k", l); q.rotation_euler = (.7, .5, .2); bpy.context.scene.collection.objects.link(q)
view.shot(HERE+"Review/t1.png", (2.4, .35, 1.1), (0, 0, .45), 50, (760, 560)); view.shot(HERE+"Review/t2.png", (1.3, 1.5, 1.35), (0, 0, .5), 50, (760, 560))
