# Набережная, мыс, укрытие. Тот же ноль, что у станции: Unity (256, 1.72, 187).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
import time
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.Random(31); T0 = time.time(); GEO = []; T = -.75          # отметка каменной дорожки
def geo(name, origin=(0, 0, 0), sharp=50):
    g = Geo(name, origin, sharp); GEO.append(g); return g
W = lambda x, z, y=0: Vector((x-256, z-187, y-1.72))
A, B = W(281.5, 178.2), W(299, 118); D = (B-A); LEN = D.length; D.normalize(); S = Vector((D.y, -D.x, 0))    # S — вправо по ходу
at = lambda t, s=0, z=0: Vector((A.x, A.y, 0))+D*t+S*s+Vector((0, 0, z))
YAW = math.atan2(D.y, D.x)
SP = [(0, 14.0), (23.0, 14.5), (46.5, LEN-46.5)]; PL = [(14.0, 23.0), (37.5, 46.5)]
INFO = dict(yaw=YAW, spans=[], plats=[], fence=[], length=LEN)
def rockc(p):
    wet = 1-ss(-1.5, -.9, p.z); return mul((.86, .87, .84), (.80+.2*nz(p.x, p.y, p.z, .9))*(1-.42*wet))
def moss(p, N): 
    m = ss(.15, .6, nz(p.x, p.y, p.z, 1.7))*ss(.3, .9, N.z)*.6; w = 1-.38*(1-ss(-1.5, -.95, p.z))
    return tuple(a*w for a in mix((1, 1, 1), (.62, .74, .48), m))

# ---- причал у решётки ---------------------------------------------------------------
q = geo("Quay"); X0, X1 = 19.4, 27.6
floor(q, X0, X1, -4.0, .5, 0, "Veil_Concrete", lambda x, y, z: mul((.80, .82, .80), .84+.2*nz(x, y, 0, .7)), .45)
wall(q, "y", -4.0, .5, X0-.02, X0+.0, z0=-3.0, z1=0, sides=(("Veil_Concrete", lambda x, y, z, r: (.55, .58, .54)),)*2, step=.6, collide=False)
wall(q, "y", -9.3, .5, X1, X1+.02, z0=-3.0, z1=0, sides=(("Veil_Concrete", lambda x, y, z, r: (.55, .58, .54)),)*2, step=.6, collide=False, holes=[(-9.3, -4.0, T, 0)])
solid(X0, X1, -4.0, .5, -.5, 0, "quay")
for i in range(5):
    z1 = -.15*(i); y1 = -4.0-.42*i; box(q, X0+1.2, X1, y1-.42, y1, z1-.75, z1-.15, "Veil_Stone", mul((.88, .88, .84), R.uniform(.92, 1.06)), R, bev=.025, amp=.006, step=.35); solid(X0+1.2, X1, y1-.42, y1, z1-.75, z1-.15, "stair")
box(q, X0, X0+1.2, -9.3, -4.0, -3.0, .55, "Veil_Stone", (.80, .80, .77), R, bev=.05, amp=.02, step=.4); solid(X0-.4, X0+1.2, -9.3, -4.0, -3, 2.4, "wall")
for j in range(3):          # нижняя площадка из плит
    for i in range(4):
        x = X0+1.2+(X1-X0-1.2)*i/4; y = -6.1-1.07*j; w = (X1-X0-1.2)/4
        block(q, (w-.02, 1.05, .5), "Veil_Stone", (.86, .86, .82), R, M=Matrix.Translation((x+w/2, y-.53, T-.5+R.uniform(-.012, .012))), bev=.035, amp=.010, step=.3, chips=2, chipr=(.04, .10))
solid(X0+1.2, X1, -9.3, -6.1, T-.6, T, "landing")
box(q, X0+1.2, X1, -9.35, -9.2, -3.2, T-.45, "Veil_Stone", (.6, .62, .58), R, bev=.03, step=.5)
def rail(G, pts, h=1.0, wood=False):
    P = [Vector(p) for p in pts]; n = 0
    for a, b in zip(P, P[1:]):
        L = (b-a).length; k = max(1, round(L/1.5))
        for i in range(k+1): p = a+(b-a)*i/k; tube(G, [p-Vector((0, 0, .1)), p+Vector((0, 0, h))], .022, 8, "Veil_Rust", (.50, .54, .52))
        for z in (h, h*.52): tube(G, [a+Vector((0, 0, z)), b+Vector((0, 0, z))], .020, 8, "Veil_Rust", (.52, .55, .53))
        INFO["fence"].append([list(a), list(b), h+.4])
rail(q, [(X1-.08, .4, 0), (X1-.08, -4.0, 0)]); rail(q, [(X1-.08, -6.2, T), (X1-.08, -9.25, T)]); rail(q, [(X0+.08, .4, 0), (X0+.08, -4.0, 0)], 1.5)
S0 = at(0); INFO["quay_edge"] = list(S0)

# ---- уцелевшие площадки ---------------------------------------------------------------
ROTM = Matrix.Rotation(YAW, 4, "Z")
def masonry(G, t0, t1, w, z, rows=5):
    n = round((t1-t0)/1.25)
    for i in range(n):
        for j in range(rows):
            if (j in (0, rows-1)) and R.random() < .16: continue
            u = t0+(i+.5)*(t1-t0)/n; v = -w/2+(j+.5)*w/rows; k = R.uniform(-.02, .02) if 0 < j < rows-1 else R.uniform(-.09, .0)
            M = Matrix.Translation(at(u, v, z-.55+k)) @ ROTM @ Matrix.Rotation(R.uniform(-.02, .02), 4, "Z")
            block(G, ((t1-t0)/n-.025, w/rows-.025, .55), "Veil_Stone", mul((.86, .86, .82), R.uniform(.88, 1.06)), R, M=M, bev=.04, amp=.014, step=.32, chips=R.randint(0, 3), chipr=(.04, .14))
for i, (a, b) in enumerate(PL):
    g = geo(f"Platform{i+1}"); masonry(g, a, b, 5.0, T); INFO["plats"].append([a, b])
    for k in range(26):         # каменная наброска у воды
        t = R.uniform(a-.4, b+.4); s = R.choice((-1, 1))*R.uniform(2.5, 3.9); r = R.uniform(.35, .85)
        M = Matrix.Translation(at(t, s, -1.95-R.uniform(0, .25))) @ Matrix.Rotation(R.uniform(0, 6), 4, "Z") @ Matrix.Rotation(R.uniform(-.3, .3), 4, "X")
        block(g, (r*1.4, r, r*R.uniform(.8, 1.35)), "Veil_Stone", mul((.74, .76, .72), R.uniform(.85, 1.1)), R, M=M, bev=.10*r, amp=.05*r, step=.3, chips=3, chipr=(.1, .35))
    g.dirt = moss
q.dirt = moss
# блоки пролётов: каждый со своим характером, пивот — середина верха
for s, (a, L) in enumerate(SP):
    n = 12; INFO["spans"].append([a, L, n])
    for i in range(n):
        u = a+(i+.5)*L/n; o = at(u, 0, T); g = geo(f"Blk_{s}_{i:02d}", o)
        w = R.uniform(2.0, 2.35); M = Matrix.Translation(at(u, R.uniform(-.07, .07), T-.46)) @ ROTM @ Matrix.Rotation(R.uniform(-.035, .035), 4, "Z")
        block(g, (L/n-.035, w, .46), "Veil_Stone", mul((.90, .89, .84), R.uniform(.9, 1.06)), R, M=M, bev=.045, amp=.014, step=.27, chips=R.randint(1, 4), chipr=(.05, .16)); g.dirt = moss
# что осталось без отголоска: сваи и утонувшие плиты
p = geo("Ruins")
for a, L in SP:
    for i in range(1, int(L/2.3)):
        t = a+i*2.3
        for s in (-1.25, 1.25):
            if R.random() < .32: continue
            o = at(t+R.uniform(-.2, .2), s+R.uniform(-.1, .1)); h = R.uniform(-1.62, -.98); lean = Vector((R.uniform(-.12, .12), R.uniform(-.12, .12), 0))
            tube(p, [o+Vector((0, 0, -3)), o+lean*.5+Vector((0, 0, -1.6)), o+lean+Vector((0, 0, h))], [.13, .125, .11], 9, "Veil_Bark", (.52, .50, .46))
        if R.random() < .5: block(p, (R.uniform(.8, 1.2), R.uniform(1.1, 1.9), .35), "Veil_Stone", (.5, .54, .48), R, M=Matrix.Translation(at(t, R.uniform(-.5, .5), -1.98)) @ ROTM @ Matrix.Rotation(R.uniform(-.4, .4), 4, "Z") @ Matrix.Rotation(R.uniform(-.14, .14), 4, "X"), bev=.05, amp=.02, step=.35, chips=3)
# кнехты с кольцами — якоря
def bollard(name, t, s):
    o = at(t, s, T); g = geo("Bollard_"+name, o)
    lathe(g, [(0, -.05), (.20, -.05), (.20, .02), (.15, .05), (.125, .10), (.12, .42), (.15, .48), (.20, .52), (.20, .58), (.14, .63), (0, .65)], 16, o, "Veil_Rust", (.40, .38, .36))
    r = geo("N_Ring_"+name, o+Vector((0, 0, .40))-S*(.135 if s > 0 else -.135)); c = r.origin+Vector((0, 0, -.115)); n = D
    tube(r, [c+(Vector((0, 0, 1))*math.cos(2*math.pi*i/22)+S*math.sin(2*math.pi*i/22))*.115 for i in range(22)], .017, 8, "Veil_Oxide", (.80, .52, .40), closed=True)
    tube(g, [r.origin-D*.04, r.origin+D*.04], .022, 8, "Veil_Metal", (.55, .55, .55)); solid_at(o, .22, .65, "bollard")
def solid_at(o, r, h, tag): solid(o.x-r, o.x+r, o.y-r, o.y+r, o.z, o.z+h, tag)
bollard("0", -.75, 1.75); bollard("1", 22.2, 1.7); bollard("2", 45.7, -1.7)
# L31 камень с ласточкой, L32 верёвка с тремя узлами
def swallow(G, c, ux, uy, sc, dark, lip):
    ux, uy = Vector(ux).normalized(), Vector(uy).normalized(); N = ux.cross(uy); c = Vector(c)
    for pts in ([(-1, .55), (-.45, .28), (0, .05), (.40, .12), (.62, .02)], [(1.0, .72), (.55, .42), (.25, .10)], [(0, .05), (-.25, -.22), (-.62, -.55)], [(.05, .02), (-.05, -.28), (-.32, -.72)], [(.62, .02), (.74, -.05)]):
        ribbon(G, [c+ux*a*sc+uy*b*sc for a, b in spline(pts, 5)], .018, N, "Veil_Stone", dark, lip, h=.004)
st = geo("L31_Stone"); o = at(17.6, -1.95, T-.10); up = (Vector((0, 0, 1))-D*.35).normalized(); face = (-D-Vector((0, 0, .35))*-1).normalized()
M = Matrix.Translation(o) @ ROTM @ Matrix.Rotation(.20, 4, "Y"); block(st, (.24, .78, .82), "Veil_Stone", (.88, .88, .84), R, M=M, bev=.05, amp=.018, step=.16, chips=3, chipr=(.06, .16))
fx = M.to_3x3(); swallow(st, M @ Vector((-.146, 0, .50)), fx @ Vector((0, -1, 0)), fx @ Vector((0, 0, 1)), .24, (.34, .34, .33), (1, 1, .97)); solid_at(o, .3, .8, "stone")
rp = geo("L32_Rope"); o = at(40.0, 1.95, T); tube(rp, [o+Vector((0, 0, -.2)), o+Vector((.02, 0, .95))], [.075, .065], 9, "Veil_Bark", (.66, .60, .52))
rr = spline([o+Vector((.075*math.cos(a), .075*math.sin(a), .62+.02*a)) for a in np.linspace(0, 9, 14)]+[o+Vector((.12, -.05, .70)), o-D*.35+S*-.10+Vector((0, 0, .30)), o-D*.62-S*.22+Vector((0, 0, .03)), o-D*1.05-S*.20+Vector((0, 0, .02)), o-D*1.38-S*.42+Vector((0, 0, .02))], 5)
tube(rp, rr, .015, 7, "Veil_Cord", (.80, .72, .58), vscale=6)
for k in (.76, .86, .95): c = Vector(rr[int(len(rr)*k)]); tube(rp, [c+Vector((.030*math.cos(a*2), .030*math.sin(a*2), .018+.022*math.sin(a*3))) for a in np.linspace(0, 6.28, 14)], .014, 6, "Veil_Cord", (.86, .78, .62), closed=True)

# ---- мыс ---------------------------------------------------------------------------------
PATH = [W(297.6, 119.2, .97), W(299.2, 113.5, 1.18), W(299.8, 107.5, 1.50), W(297.6, 101.0, 1.95), W(294.2, 95.2, 2.95), W(289.6, 89.2, 4.35), W(284.2, 83.2, 6.35), W(279, 77.5, 7.6)]
WID = [2.6, 3.8, 5.4, 4.2, 2.5, 2.3, 2.6, 3.0]
fine = spline([(*a, b) for a, b in zip(PATH, WID)], 10)
P2 = np.array(fine)
def ground(x, y):
    d = np.hypot(P2[:, 0]-x, P2[:, 1]-y)-P2[:, 3]; i = int(d.argmin()); wt = np.exp(-np.maximum(d-d[i], 0)*1.6); z = float((P2[:, 2]*wt).sum()/wt.sum()); e = d[i]
    n = nz(x, y, 0, .45)*.16+nz(x, y, 4, 1.5)*.05
    return z+n*ss(-1.5, 1, e)+n*.35-(max(0, e)**1.5)*.34, e, i
tr = geo("CapeGround", sharp=80); st_ = .62; xs = np.arange(12, 66, st_); ys = np.arange(-120, -54, st_); idx = {}; V = []; C = []
for j, y in enumerate(ys):
    for i, x in enumerate(xs):
        x2, y2 = x+nz(x, y, 1, 1.9)*.18, y+nz(x, y, 2, 1.9)*.18; z, e, k = ground(x2, y2)
        if e > 10.5: continue
        idx[i, j] = len(V); V.append((x2, y2, z)); y0 = z+1.72
        sand = mix((.34, .31, .25), (.27, .25, .21), ss(-.3, .5, nz(x, y, 0, .8))); grass = mix((.23, .24, .15), (.32, .30, .18), ss(-.4, .5, nz(x, y, 7, .7)))
        c = mix(sand, grass, ss(.62, 1.3, y0+.3*nz(x, y, 3, 1))*ss(-2.3, -.2, e+.8*nz(x, y, 5, .8))); c = mix(c, (.36, .33, .27), (1-ss(-3.0, -1.1, e))*.75)
        c = mul(c, 1-.35*(1-ss(.28, .62, y0))); C.append((*c, ss(.9, .3, y0) if False else (1-ss(.35, .85, y0))*.7))
F = [(idx[i, j], idx[i+1, j], idx[i+1, j+1], idx[i, j+1]) for i, j in idx if (i+1, j) in idx and (i+1, j+1) in idx and (i, j+1) in idx]
tr.add(V, F, "Veil_Ground", cols=[[C[k] for k in f] for f in F], uvs=[[(V[k][0]*.42, V[k][1]*.42) for k in f] for f in F])
INFO["path"] = [[float(a) for a in p] for p in fine]
rk = geo("CapeRocks"); rk.dirt = moss
for k in range(74):
    p = fine[R.randint(0, len(fine)-14)]; a = R.uniform(0, 6.28); r0 = p[3]+R.uniform(.5, 2.6); x, y = p[0]+math.cos(a)*r0, p[1]+math.sin(a)*r0; z, e, _ = ground(x, y)
    if e < .35: continue
    s = R.uniform(.35, 1.25)*(1.0 if z < .4 else .8)
    M = Matrix.Translation((x, y, z-s*.35)) @ Matrix.Rotation(R.uniform(0, 6), 4, "Z") @ Matrix.Rotation(R.uniform(-.35, .35), 4, "Y")
    block(rk, (s*1.5, s, s*R.uniform(.7, 1.25)), "Veil_Stone", mul((.80, .81, .77), R.uniform(.82, 1.1)), R, M=M, bev=.12*s, amp=.07*s, step=.3, chips=4, chipr=(.12*s, .4*s), wear=.08)
# каменный спуск на мыс
ld = geo("CapeLanding"); ld.dirt = moss; masonry(ld, LEN-.05, LEN+2.4, 3.0, T, 3)
# трава
gr = geo("CapeGrass"); 
for k in range(520):
    p = fine[R.randint(0, len(fine)-8)]; a = R.uniform(0, 6.28); r0 = p[3]*R.uniform(.62, 1.35); x, y = p[0]+math.cos(a)*r0, p[1]+math.sin(a)*r0; z, e, _ = ground(x, y)
    if z < -1.05 or e < -1.4 or (Vector((x, y, 0))-Vector((46.3, -81.6, 0))).length < 3.4: continue
    s = R.uniform(.22, .52); t = mix((.46, .42, .25), (.33, .35, .20), R.random())
    for b in range(R.randint(5, 9)):
        q_ = R.uniform(0, 6.28); d = Vector((math.cos(q_), math.sin(q_), 0)); c = Vector((x, y, z-.03))+d*R.uniform(0, .09); n = Vector((-d.y, d.x, 0))*R.uniform(.007, .014); h = s*R.uniform(.7, 1.15); l = R.uniform(.12, .5)*h
        gr.add([c-n, c+n, c+n*.8+d*l*.35+Vector((0, 0, h*.6)), c-n*.8+d*l*.35+Vector((0, 0, h*.6)), c+d*l+Vector((0, 0, h))], [(0, 1, 2, 3), (3, 2, 4)], "Veil_Straw", cols=[[(*mul(t, .6), 1)]*2+[(*t, 1)]*2, [(*t, 1)]*2+[(*mul(t, 1.25), 1)]])

# ---- укрытие ------------------------------------------------------------------------------
SO = Vector((46.6, -81.4, ground(45.2, -81.4)[0]+.02)); SM = Matrix.Translation(SO) @ Matrix.Rotation(math.radians(-14), 4, "Z"); INFO["shelter"] = dict(o=list(SO), yaw=-14)
def local(name, fn, pivot=None):       # строим в осях укрытия: x — внутрь (восток), y — вдоль, z вверх
    g = geo(name); fn(g); g.v = [tuple(SM @ Vector(p)) for p in g.v]
    if pivot: g.origin = SM @ Vector(pivot)
    return g
def shelter(G):
    for i in range(11):                 # пол
        block(G, (3.3, .485, .05), "Veil_Boards", mul((.78, .74, .66), R.uniform(.85, 1.08)), R, M=Matrix.Translation((0, -2.45+i*.49, .10+R.uniform(-.004, .004))), bev=.008, amp=.003, step=.3)
    for y in (-2.2, 0, 2.2): beam(G, (-1.65, y, .04), (1.65, y, .04), .14, .16, "Veil_Bark", (.6, .56, .5), R)
    PO = [(-1.5, -2.55), (-1.5, 2.55), (1.55, -2.55), (1.55, -1.18), (1.55, 1.18), (1.55, 2.55)]
    for x, y in PO: beam(G, (x, y, -.3), (x, y, 2.55 if x < 0 else 2.15), .15, .15, "Veil_Bark", (.70, .64, .56), R, up=(1, 0, 0))
    beam(G, (-1.5, -2.95, 2.60), (-1.5, 2.95, 2.60), .15, .17, "Veil_Bark", (.70, .64, .56), R); beam(G, (1.55, -2.95, 2.2), (1.55, 2.95, 2.2), .15, .17, "Veil_Bark", (.70, .64, .56), R)
    for s in (-1, 1):
        beam(G, (-1.5, s*2.55, 1.95), (-1.5, s*1.95, 2.52), .09, .09, "Veil_Bark", (.66, .60, .52), R, up=(1, 0, 0))
        for k in range(9):              # боковые стены
            z = .22+k*.235; x1 = 1.5; x0 = -1.42 if k > 5 or True else -.4
            block(G, (x1-x0, .035, .225), "Veil_Boards", mul((.74, .70, .62), R.uniform(.82, 1.1)), R, M=Matrix.Translation(((x0+x1)/2, s*2.60, z)) @ Matrix.Rotation(R.uniform(-.004, .004), 4, "Y"), bev=.007, amp=.003, step=.35, warp=(lambda q, zz=z: Vector((q.x, q.y, min(q.z, 2.45-.13*(q.x+1.5)-zz)))))
    for k in range(9):                  # задняя
        block(G, (.035, 5.2, .225), "Veil_Boards", mul((.74, .70, .62), R.uniform(.82, 1.1)), R, M=Matrix.Translation((1.63, 0, .16+k*.232)), bev=.007, amp=.003, step=.35)
    for i in range(8): y = -2.8+i*.8; beam(G, (-2.15, y, 2.80), (2.05, y, 2.24), .08, .12, "Veil_Bark", (.62, .57, .5), R, up=(0, 0, 1))
    for i in range(12):                 # кровля
        t = (i+.5)/12; a = Vector((-2.3+t*4.5, 0, 2.90-.60*t))
        block(G, (.44, 6.1, .03), "Veil_Boards", mul((.52, .50, .46), R.uniform(.8, 1.1)), R, M=Matrix.Translation(a) @ Matrix.Rotation(.133-.05, 4, "Y"), bev=.006, amp=.004, step=.4)
local("Shelter", shelter)
def bench(G):
    for s in (-.10, .10): block(G, (.19, 4.6, .045), "Veil_Boards", mul((.80, .72, .60), R.uniform(.94, 1.05)), R, M=Matrix.Translation((1.33+s-.05, 0, .50)), bev=.012, amp=.003, step=.22)
    for y in (-2.0, -.65, .65, 2.0): block(G, (.36, .07, .38), "Veil_Boards", (.66, .60, .52), R, M=Matrix.Translation((1.30, y, .125)), bev=.01, amp=.002, step=.3)
    for y, r in ((-.62, .21), (.0, .17), (.75, .22)):      # три потёртости
        V = [(1.29+r*.72*math.cos(a)*k, y+r*math.sin(a)*k, .5462) for k in (.25, .7, 1) for a in np.linspace(0, 6.283, 16, endpoint=False)]
        F = [(m*16+i, m*16+(i+1) % 16, (m+1)*16+(i+1) % 16, (m+1)*16+i) for m in (0, 1) for i in range(16)]+[tuple(range(16))[::-1][::-1]]
        G.add(V, F, "Veil_Wood", tint=(.98, .90, .76))
b = local("L34_Bench", bench)
def table(G):
    for i in range(4): block(G, (.195, 1.62, .04), "Veil_Boards", mul((.82, .74, .62), R.uniform(.92, 1.06)), R, M=Matrix.Translation((.32+i*.20, .0, .76)), bev=.010, amp=.003, step=.2)
    for s in (-.62, .62):
        for x in (.36, .88): beam(G, (x+(.05 if x > .6 else -.05), s, .13), (x, s, .76), .07, .07, "Veil_Bark", (.68, .62, .54), R, up=(0, 1, 0))
        beam(G, (.30, s, .70), (.95, s, .70), .05, .10, "Veil_Bark", (.66, .60, .52), R)
    beam(G, (.62, -.62, .34), (.62, .62, .34), .05, .08, "Veil_Bark", (.64, .58, .5), R)
local("Table", table)
def board(G):
    for i in range(3): block(G, (.028, 1.9, .245), "Veil_Boards", mul((.88, .80, .66), R.uniform(.94, 1.05)), R, M=Matrix.Translation((1.595, 0, 1.10+i*.25)), bev=.008, amp=.002, step=.25)
    for y in (-.82, .82): block(G, (.03, .07, .80), "Veil_Bark", (.7, .62, .54), R, M=Matrix.Translation((1.57, y, 1.07)), bev=.008, amp=.001, step=.3)
    for i in range(3):
        for y in (-.62, .62): tube(G, [(1.60, y, 1.71-i*.25+.0), (1.572, y, 1.71-i*.25)], .012, 7, "Veil_Oxide", (.6, .45, .35))
local("NameBoard", board)
for i in range(3): local(f"N_Strip{i}", lambda G, i=i: block(G, (.012, 1.22, .165), "Veil_Paper", (.93, .88, .74), R, M=Matrix.Translation((1.572, 0, 1.63-i*.25-.0)) @ Matrix.Rotation((-.012, .009, -.006)[i], 4, "X"), bev=.002, amp=.002, step=.12), (1.572, 0, 1.71-i*.25))
def lantern(G, c=(.42, .60, .80)):
    lathe(G, [(0, 0), (.085, 0), (.100, .008), (.100, .055), (.075, .070), (0, .07)], 16, c, "Veil_Oxide", (.72, .56, .46)); lathe(G, [(.066, .072), (.088, .13), (.088, .18), (.062, .245)], 16, c, "Veil_Glass", (.85, .85, .8))
    lathe(G, [(.072, .243), (.082, .255), (.052, .305), (.03, .335), (.03, .35), (0, .352)], 16, c, "Veil_Oxide", (.72, .56, .46))
    for k in range(4): a = k*math.pi/2+.4; tube(G, [(c[0]+.095*math.cos(a), c[1]+.095*math.sin(a), c[2]+.05), (c[0]+.095*math.cos(a), c[1]+.095*math.sin(a), c[2]+.25)], .005, 5, "Veil_Oxide", (.6, .5, .42))
    tube(G, [(c[0], c[1]+.09*math.sin(t), c[2]+.27+.16*math.cos(t)) for t in np.linspace(-1.5, 1.5, 12)], .005, 5, "Veil_Metal", (.6, .6, .6))
local("Lantern", lantern); local("N_Flame", lambda G: lathe(G, [(0, .085), (.018, .10), (.022, .125), (.010, .165), (0, .19)], 9, (.42, .60, .80), "Veil_LampGlow", (1, .9, .7)))
# дерево: голое, наклонено ветром
def tree(G, o, h):
    def grow(p, d, L, r, k):
        pts, rs = [p], [r]; q = p.copy(); e = d.copy()
        for i in range(5): e = (e+Vector((R.uniform(-.16, .16), R.uniform(-.16, .16), R.uniform(-.02, .12)))+Vector((.045, -.02, 0))).normalized(); q = q+e*L/5; pts.append(q.copy()); rs.append(r*(1-.13*(i+1)))
        tube(G, pts, rs, max(4, 9-k*2), "Veil_Bark", mul((.62, .60, .56), .8+.05*k), vscale=.9)
        if k >= 4 or r < .008: return
        for i in range(3 if k < 3 else 2):
            j = R.randint(2, 5) if i else 5; a = R.uniform(0, 6.28); s = pts[j]-pts[j-1]; s.normalize(); o_ = s.orthogonal().normalized(); o2 = s.cross(o_)
            dd = (s*R.uniform(.7, 1.1)+(o_*math.cos(a)+o2*math.sin(a))*R.uniform(.45, .85)).normalized(); grow(pts[j], dd, L*R.uniform(.60, .80), rs[j]*R.uniform(.55, .75), k+1)
    grow(Vector(o), Vector((.10, .04, 1)).normalized(), h, .21, 0)
tr_ = geo("BareTree"); x, y = 44.4, -76.6; tree(tr_, (x, y, ground(x, y)[0]-.15), 3.1); solid_at(Vector((x, y, ground(x, y)[0])), .22, 2.2, "tree")
for c, s in (((1.63, 0), (.1, 5.2)), ((0, 2.6), (3.1, .1)), ((0, -2.6), (3.1, .1))): INFO.setdefault("shelter_walls", []).append([*c, *s])
INFO["shelter_floor"] = [0, 0, 3.3, 5.4, .15]; INFO["shelter_solid"] = [[.62, 0, .84, 1.66, .80], [1.28, 0, .42, 4.6, .55]]

coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]
print("geo", round(time.time()-T0, 1), sum(g.tris() for g in GEO))
blk = [p for p in pairs if p[0].name.startswith("Blk")]; rest = [p for p in pairs if p not in blk]
bake(rest, rays=14, dist=1.2); bake(blk, occluders=blk, rays=12, dist=.6); print("ao", round(time.time()-T0, 1))
export(EXPORT+"Cape.fbx", [o for _, o in pairs]); INFO["solid"] = SOLID; json.dump(INFO, open(EXPORT+"Cape.json", "w"))
bpy.ops.wm.save_as_mainfile(filepath=HERE+"cape.blend", compress=True); print("done", round(time.time()-T0, 1), LEN)
