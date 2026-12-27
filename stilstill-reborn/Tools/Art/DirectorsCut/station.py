# Водная станция. Локальный ноль = Unity (256, 1.72, 187). X восток, Y север.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
import time
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.Random(15); T0 = time.time()
H = 3.4
GEO = []
def geo(name, origin=(0, 0, 0), sharp=48):
    g = Geo(name, origin, sharp); GEO.append(g); return g

# ---- краска и бетон ----------------------------------------------------------
def stain(x, y, z): return .5+.5*nz(x*.9, y*.9, z*.16, 1.6)
def conc(x, y, z, ref=0):
    k = .86+.10*nz(x, y, z, .7)-.20*ss(.55, .95, stain(x, y, z))*ss(-.4, 2.6, z)-.22*(1-ss(0, .9, z))
    form = .94 if abs((z % .85)) < .06 else 1
    return mul((.90, .92, .90), k*form)
LINE = 1.42
def paint(x, y, z, ref=0):
    n = nz(x, y, z, 1.1); wet = ss(.62, .95, stain(x, y, z))
    if z < LINE:
        k = .86+.08*n-.28*(1-ss(0, .5, z)); c = (.60, .72, .67)
        if nz(x*2.3, y*2.3, z*2.3, 1.3) > .43: c = (.80, .78, .72)            # облупилось
        return mul(c, k)
    return mul((.95, .93, .86), .88+.07*n-.26*wet*ss(1.4, 3.3, z)-.10*ss(3.0, 3.4, z))
def edge_paint(x, y, z, ref=0): return paint(x, y, z) if z != LINE else (.42, .50, .47)
IN, OUT = ("Veil_Plaster", paint), ("Veil_Concrete", conc)

sh = geo("Station_Shell")
DOOR_A = (4.2, 5.6, 0, 2.25); WIN_S = (6.7, 9.2, 1.0, 2.45)
kw = dict(z0=0, z1=H, lines=[LINE-.006, LINE+.006])
wall(sh, "x", -.1, 24.3, .5, .9, holes=[DOOR_A, WIN_S, (11.6, 14.1, 1.1, 2.5), (15.7, 18.2, 1.1, 2.5), (20.9, 23.1, 0, 2.55)], sides=(OUT, IN), **kw)
wall(sh, "x", -.1, 24.3, 15.7, 16.1, holes=[(2.0, 4.0, 1.2, 2.4), (5.8, 7.8, 1.2, 2.4), (13.0, 13.8, 2.45, 3.0), (16.0, 16.8, 2.45, 3.0)], sides=(IN, OUT), **kw)
wall(sh, "y", .9, 15.7, -.1, .3, holes=[(3.4, 5.6, 1.0, 2.4), (10.8, 13.2, 1.0, 2.4)], sides=(OUT, IN), **kw)
wall(sh, "y", .9, 15.7, 23.9, 24.3, holes=[(3.1, 4.7, 1.25, 2.6), (8.2, 9.8, 1.25, 2.6), (12.9, 14.5, 1.25, 2.6)], sides=(IN, OUT), **kw)
wall(sh, "x", .3, 9.7, 8.7, 9.1, holes=[(1.6, 2.9, 0, 2.15)], sides=(IN, IN), ends=(False, False), **kw)
wall(sh, "y", .9, 15.7, 9.7, 10.1, holes=[(2.4, 6.6, 1.02, 2.35), (13.2, 14.5, 0, 2.15)], sides=(IN, IN), ends=(False, False), **kw)
wall(sh, "x", 10.1, 19.7, 7.3, 7.7, sides=(OUT, IN), ends=(False, False), **kw)
wall(sh, "y", .9, 15.7, 19.7, 20.1, holes=[(8.6, 9.9, 0, 2.15)], sides=(IN, IN), ends=(False, False), **kw)

# полы: линолеум, плитка, бетон
def lino(x, y, z):
    c = (.60, .58, .51)
    return mul(c, .95+.13*nz(x, y, 0, .9)-.10*ss(.3, .8, nz(x, y, 3, .4)))
def bare(x, y, z): return mul((.62, .63, .61), .92+.16*nz(x, y, 0, .8)-.25*ss(.15, .6, nz(x, y, 9, .35)))
floor(sh, .3, 9.7, .9, 8.7, .0, "Veil_Tile", lino, .4); floor(sh, .3, 9.7, 9.1, 15.7, .0, "Veil_Tile", lino, .4)
floor(sh, 10.1, 19.7, 7.7, 15.7, .0, "Veil_Concrete", bare); floor(sh, 10.1, 19.7, .9, 7.3, -.02, "Veil_Concrete", bare)
floor(sh, 20.1, 23.9, .9, 15.7, .0, "Veil_Concrete", bare)
for a, b, c, d in ((1.6, 2.9, 8.7, 9.1), (4.2, 5.6, .5, .9), (20.9, 23.1, .5, .9)): floor(sh, a, b, c, d, .0, "Veil_Concrete", bare)
for a, b, c, d in ((9.7, 10.1, 13.2, 14.5), (19.7, 20.1, 8.6, 9.9)): floor(sh, a, b, c, d, .0, "Veil_Concrete", bare)
# потолок и балки
def ceil(x, y, z): return mul((.80, .79, .74), .86+.12*nz(x, y, 0, .6)-.34*ss(.2, .75, nz(x, y, 5, .33)))
floor(sh, .3, 23.9, .9, 15.7, H, "Veil_Plaster", ceil, .55, up=False)
for y in (3.3, 5.9, 11.2, 13.6): box(sh, .3, 9.7, y-.13, y+.13, H-.24, H+.01, "Veil_Plaster", (.80, .78, .72), R, step=.6, faces="bnsew")
for x in (12.5, 15.0, 17.4): box(sh, x-.13, x+.13, 7.7, 15.7, H-.24, H+.01, "Veil_Plaster", (.76, .75, .70), R, step=.6, faces="bnsew")
for y in (4.0, 7.8, 11.6): box(sh, 20.1, 23.9, y-.12, y+.12, H-.24, H+.01, "Veil_Concrete", (.76, .77, .75), R, step=.6, faces="bnsew")
solid(-.1, 24.3, .5, 16.1, -.4, 0, "floor"); solid(-.1, 24.3, .5, 16.1, H, H+.4, "roof")
# плинтусы
sk = geo("Station_Trim")
def frame_hole(axis, h, v0, v1, w=.09, t=.05, mat="Veil_Rust", tint=(.52, .60, .56), sill=False):
    a, b, c, d = h
    for v, s in ((v0, -1), (v1, 1)):
        lo, hi = (v-t, v+.012) if s < 0 else (v-.012, v+t)
        def B(u0, u1, z0, z1):
            box(sk, *((u0, u1, lo, hi) if axis == "x" else (lo, hi, u0, u1)), z0, z1, mat, tint, R, bev=.008, step=.6)
        B(a-w, a, max(0, c-(w if c > 0 else 0)), d+w); B(b, b+w, max(0, c-(w if c > 0 else 0)), d+w); B(a, b, d, d+w)
        if c > 0: B(a, b, c-w, c)
def glaze(axis, h, v, nx, nz_, glass="Veil_Glass", tint=(.40, .47, .45), bar=.022):
    """переплёт и стекло"""
    a, b, c, d = h
    P = lambda u0, u1, w, z0, z1: (*((u0, u1, v-w, v+w) if axis == "x" else (v-w, v+w, u0, u1)), z0, z1)
    for i in range(nx+1):
        u = a+(b-a)*i/nx; e = bar*(1.6 if i in (0, nx) else 1)
        box(sk, *P(max(a, u-e), min(b, u+e), .028, c, d), "Veil_Rust", (.42, .47, .45), R, bev=.005, step=.8)
    for k in range(nz_+1):
        z = c+(d-c)*k/nz_; e = bar*(1.6 if k in (0, nz_) else 1)
        box(sk, *P(a, b, .024, max(c, z-e), min(d, z+e)), "Veil_Rust", (.42, .47, .45), R, bev=.005, step=.8)
gl = geo("Station_Glass")
def pane(axis, h, v):
    a, b, c, d = h
    q = [(a, v, c), (b, v, c), (b, v, d), (a, v, d)] if axis == "x" else [(v, a, c), (v, b, c), (v, b, d), (v, a, d)]
    gl.add(q, [(0, 1, 2, 3)], "Veil_Glass", tint=(.55, .60, .58), smooth=False)
for ax, h, v0, v1, n in (("x", WIN_S, .5, .9, 3), ("x", (11.6, 14.1, 1.1, 2.5), .5, .9, 3), ("x", (15.7, 18.2, 1.1, 2.5), .5, .9, 3), ("x", (2.0, 4.0, 1.2, 2.4), 15.7, 16.1, 2),
        ("x", (5.8, 7.8, 1.2, 2.4), 15.7, 16.1, 2), ("x", (13.0, 13.8, 2.45, 3.0), 15.7, 16.1, 1), ("x", (16.0, 16.8, 2.45, 3.0), 15.7, 16.1, 1), ("y", (3.4, 5.6, 1.0, 2.4), -.1, .3, 2), ("y", (10.8, 13.2, 1.0, 2.4), -.1, .3, 3),
        ("y", (3.1, 4.7, 1.25, 2.6), 23.9, 24.3, 2), ("y", (8.2, 9.8, 1.25, 2.6), 23.9, 24.3, 2), ("y", (12.9, 14.5, 1.25, 2.6), 23.9, 24.3, 2), ("y", (2.4, 6.6, 1.02, 2.35), 9.7, 10.1, 4)):
    frame_hole(ax, h, v0, v1); m = (v0+v1)/2; glaze(ax, h, m, n, 2); pane(ax, h, m)
for ax, h, v0, v1 in (("x", (1.6, 2.9, 0, 2.15), 8.7, 9.1), ("y", (13.2, 14.5, 0, 2.15), 9.7, 10.1), ("y", (8.6, 9.9, 0, 2.15), 19.7, 20.1), ("x", DOOR_A, .5, .9)): frame_hole(ax, h, v0, v1, .10, .045)
def skirting(x0, x1, y0, y1, gaps):
    for ax, a, b, v, s in (("x", x0, x1, y0, 1), ("x", x0, x1, y1, -1), ("y", y0, y1, x0, 1), ("y", y0, y1, x1, -1)):
        at = a; gs = sorted(g for A, V, *g in gaps if A == ax and abs(V-v) < .01)
        for g0, g1 in gs+[(b, b)]:
            if g0-.1-at > .1:
                u0, u1 = at, g0-(.1 if g0 < b else 0); l = sorted((v, v+s*.03))
                box(sk, *((u0, u1, *l) if ax == "x" else (*l, u0, u1)), 0, .13, "Veil_WoodDark", (.66, .62, .56), R, bev=.008, step=.8, faces="tnsew")
            at = g1+.1
skirting(.3, 9.7, .9, 8.7, [("x", .9, 4.2, 5.6), ("x", 8.7, 1.6, 2.9)]); skirting(.3, 9.7, 9.1, 15.7, [("x", 9.1, 1.6, 2.9), ("y", 9.7, 13.2, 14.5)])

# ---- снаружи -----------------------------------------------------------------
ex = geo("Station_Outside")
def slab_c(x, y, z, ref=0): return mul((.80, .82, .80), .80+.14*nz(x, y, z, .7)-.30*(1-ss(-2.2, -.3, z)))
wall(ex, "x", -.35, 24.55, .25, .5, z0=-.42, z1=.0, sides=(("Veil_Concrete", slab_c),)*2, step=.5, collide=False)
wall(ex, "x", -.35, 24.55, 16.1, 16.35, z0=-.42, z1=.0, sides=(("Veil_Concrete", slab_c),)*2, step=.5, collide=False)
wall(ex, "y", .5, 16.1, -.35, -.1, z0=-.42, z1=.0, sides=(("Veil_Concrete", slab_c),)*2, step=.5, collide=False)
wall(ex, "y", .5, 16.1, 24.3, 24.55, z0=-.42, z1=.0, sides=(("Veil_Concrete", slab_c),)*2, step=.5, collide=False)
floor(ex, -.35, 24.55, .25, 16.35, -.42, "Veil_Concrete", slab_c, 1.2, up=False)
for x in (20.4, 24.2):
    for y in (.8, 4.6, 8.4, 12.2, 15.9): box(ex, x-.24, x+.24, y-.24, y+.24, -3.2, -.42, "Veil_Concrete", (.62, .66, .62), R, bev=.02, step=.4, faces="nsew")
for x in (4, 8.5, 13, 17): box(ex, x-.24, x+.24, 15.66, 16.14, -3.2, -.42, "Veil_Concrete", (.62, .66, .62), R, bev=.02, step=.4, faces="nsew")
# кровля и парапет
def tar(x, y, z): return mul((.42, .43, .43), .9+.25*nz(x, y, 0, .5))
floor(ex, -.1, 24.3, .5, 16.1, H+.34, "Veil_Concrete", tar, 1.0)
for a in (("x", -.3, 24.5, .3, .62), ("x", -.3, 24.5, 15.98, 16.3), ("y", .62, 15.98, -.3, .02), ("y", .62, 15.98, 24.18, 24.5)):
    wall(ex, a[0], a[1], a[2], a[3], a[4], z0=H-.06, z1=H+.62, sides=(("Veil_Concrete", conc),)*2, step=.6, collide=False)
# козырёк и ступень у двери
box(ex, 3.7, 6.1, -.75, .5, 2.62, 2.74, "Veil_Concrete", (.78, .80, .78), R, bev=.02)
box(ex, 3.85, 5.95, -.55, .5, -.24, -.03, "Veil_Concrete", (.80, .80, .76), R, bev=.03, amp=.006); solid(3.85, 5.95, -.55, .5, -.24, -.03, "step")
for x in (3.85, 5.95): beam(ex, (x, .5, 2.2), (x, -.6, 2.64), .05, .05, "Veil_Rust", (.5, .56, .54), R)
# вывеска
box(ex, 7.0, 11.6, .40, .47, 2.92, 3.42, "Veil_Rust", (.42, .52, .50), R, bev=.01)
# бак на крыше
tk = geo("Station_Tank"); tx, ty = 5.0, 12.2
for i in range(4):
    a = math.pi/4+i*math.pi/2; x, y = tx+1.75*math.cos(a), ty+1.75*math.sin(a)
    beam(tk, (x, y, H+.3), (x*.94+tx*.06, y*.94+ty*.06, 5.45), .15, .15, "Veil_Rust", (.50, .52, .50), R, bev=.01)
    b = a+math.pi/2; X, Y = tx+1.75*math.cos(b), ty+1.75*math.sin(b)
    beam(tk, (x, y, 3.95), (X, Y, 5.25), .05, .05, "Veil_Rust", (.45, .45, .43), R, bev=.005); beam(tk, (X, Y, 3.95), (x, y, 5.25), .05, .05, "Veil_Rust", (.45, .45, .43), R, bev=.005)
prof = [(0, 5.42), (1.98, 5.42), (2.02, 5.46), (2.02, 6.25), (2.055, 6.27), (2.055, 6.33), (2.02, 6.35), (2.02, 7.2), (2.055, 7.22), (2.055, 7.28), (2.02, 7.30), (2.02, 7.95), (2.10, 7.97), (2.10, 8.05), (1.2, 8.42), (.35, 8.60), (.35, 8.72), (0, 8.74)]
lathe(tk, prof, 28, (tx, ty, 0), "Veil_Rust", (.70, .76, .74), cols=[mul((.70, .76, .74) if i % 5 else (.62, .60, .55), .85+.15*R.random()) for i in range(len(prof))])
pipe(tk, [(tx, ty, 5.45), (tx, ty, 4.3), (tx, ty-3.0, 4.3), (tx, ty-3.0, 3.6)], .11, "Veil_Rust", (.55, .58, .56), R, flanges=1.4)
for s in (-.2, .2): beam(tk, (tx-2.10, ty+s, H+.3), (tx-2.10, ty+s, 8.1), .035, .035, "Veil_Oxide", (.6, .55, .5), R, bev=.004, step=1)
for i in range(14): tube(tk, [(tx-2.10, ty-.2, 4.0+i*.3), (tx-2.10, ty+.2, 4.0+i*.3)], .012, 6, "Veil_Oxide", (.6, .55, .5), cap=False)
# трубы вдоль южной стены, рейка уровня
pp = geo("Station_Pipes")
pipe(pp, [(10.4, .22, -2.5), (10.4, .22, .62), (14.9, .22, .62), (14.9, .5, .62)], .13, "Veil_Rust", (.56, .60, .57), R, flanges=1.3)
pipe(pp, [(19.2, .5, .75), (19.2, .20, .75), (19.2, .20, 3.0), (18.4, .20, 3.0), (18.4, .20, 3.9), (18.4, 1.6, 3.9), (18.4, 1.6, 3.7)], .085, "Veil_Rust", (.60, .50, .44), R, flanges=1.2)
pipe(pp, [(24.42, 6.4, -2.5), (24.42, 6.4, 2.2), (24.42, 11.2, 2.2), (24.42, 11.2, -2.5)], .11, "Veil_Rust", (.52, .56, .54), R, flanges=1.3)
wheel(pp, (12.6, -.06, .62), (0, -1, 0), .15, "Veil_Oxide", (.7, .45, .4)); tube(pp, [(12.6, .22, .62), (12.6, -.05, .62)], .03, 8, "Veil_Metal", (.7, .7, .7))
box(pp, -.17, -.12, 1.55, 1.95, .0, 3.1, "Veil_Enamel", (.92, .92, .88), R, bev=.006)

# ---- А. Диспетчерская ----------------------------------------------------------
A = geo("Room_Dispatch"); DK = (.50, .58, .55)
# пульт под окном в насосный зал
def console(G, y0, y1):
    x1 = 9.68; n = 12
    prof = [(x1, 0), (x1-.62, 0), (x1-.62, .10), (x1-.54, .12), (x1-.54, .70), (x1-.80, .74), (x1-.80, .78), (x1-.28, .98), (x1-.02, .98), (x1, .96)]
    Y = cuts(y0, y1, .3, []); V = [(a, y, z) for y in Y for a, z in prof]; m = len(prof); F = []
    for j in range(len(Y)-1):
        for i in range(m-1): F.append((j*m+i, (j+1)*m+i, (j+1)*m+i+1, j*m+i+1))
    F += [tuple(range(m)), tuple((len(Y)-1)*m+i for i in range(m))[::-1]]
    G.add(V, F, "Veil_Rust", tint=(.52, .62, .58), smooth=False); solid(x1-.80, x1, y0, y1, 0, .95, "console")
    sl = Vector((.52, 0, .20)).normalized(); N = Vector((-sl.z, 0, sl.x))
    at = lambda u, y: Vector((x1-.80, y, .78))+sl*u+N*.002
    for i in range(4): gauge(G, at(.36, y0+.5+i*.55)+N*.02, N, sl, .085, "Veil_Crow")
    for j in range(2):
        for i in range(9):
            p = at(.10+.085*j, y0+.35+i*.115); tube(G, [p, p+N*.02], .016, 8, "Veil_Crow", R.choice([(.9, .3, .25), (.8, .8, .7), (.75, .75, .7), (.4, .7, .5)]))
    for i in range(5):
        p = at(.22, y1-1.0+i*.16); box_at(G, p, N, sl, (.05, .09, .012), "Veil_Metal", (.6, .6, .58)); tube(G, [p, p+N*.05+sl*.02], .007, 6, "Veil_Metal", (.85, .85, .82)); 
    for i in range(6): p = at(.44, y1-1.05+i*.15); tube(G, [p, p+N*.012], .014, 8, "Veil_LampGlow" if i in (1, 4) else "Veil_Crow", (.95, .62, .32) if i in (1, 4) else (.5, .3, .25))
def box_at(G, p, n, up, s, mat, tint):
    n, up = Vector(n).normalized(), Vector(up).normalized(); r = up.cross(n)
    M = Matrix.Translation(Vector(p)-n*s[2]*.4) @ Matrix((r, up, n)).transposed().to_4x4()
    block(G, s, mat, tint, R, M=M, bev=.004, amp=0, step=.4)
console(A, 2.5, 6.5)
def desk(G, x0, x1, y0, y1, h=.76, mat="Veil_Wood", tint=(.66, .56, .46), side=1, steel=False):
    box(G, x0, x1, y0, y1, h-.035, h, mat, tint, R, bev=.012, step=.3)
    for a in ((x0+.04, x0+.46), (x1-.10, x1-.05)):
        box(G, a[0], a[1], y0+.05, y1-.05, .05, h-.035, mat if not steel else "Veil_Rust", mul(tint, .86) if not steel else DK, R, bev=.008, step=.35)
    fy = y0+.05 if side < 0 else y1-.05
    for k in range(3):
        z = .09+k*.20; box(G, x0+.07, x0+.43, min(fy, fy+side*.02), max(fy, fy+side*.02), z, z+.18, mat, mul(tint, .97), R, bev=.007, step=.3)
        tube(G, [(x0+.19, fy+side*.02, z+.10), (x0+.20, fy+side*.045, z+.10), (x0+.30, fy+side*.045, z+.10), (x0+.31, fy+side*.02, z+.10)], .006, 6, "Veil_Battery", (.7, .65, .5), cap=False)
    box(G, x0+.46, x1-.10, (y0+y1)/2-side*.25-.01, (y0+y1)/2-side*.25+.01, .28, h-.035, mat, mul(tint, .8), R, bev=.004, step=.4)
    solid(x0, x1, y0, y1, 0, h, "desk")
def chair(G, x, y, yaw, tint=(.60, .52, .42)):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(yaw, 4, "Z")
    P = lambda a, b, c: tuple(M @ Vector((a, b, c)))
    for a in (-.18, .18):
        tube(G, [P(a, -.19, 0), P(a*.98, -.19, .44)], .014, 7, "Veil_Metal", (.55, .56, .55)); tube(G, [P(a, .21, 0), P(a, .19, .44), P(a, .20, .60), P(a, .26, .88)], .014, 7, "Veil_Metal", (.55, .56, .55))
    block(G, (.42, .41, .025), "Veil_Wood", tint, R, M=M @ Matrix.Translation((0, 0, .44)), bev=.01, warp=lambda q: Vector((q.x, q.y, q.z-.012*(1-(q.x/.21)**2)*(1-(q.y/.2)**2))), step=.09, amp=.001)
    block(G, (.40, .02, .20), "Veil_Wood", tint, R, M=M @ Matrix.Translation((0, .245, .66)) @ Matrix.Rotation(-.2, 4, "X"), bev=.008, warp=lambda q: Vector((q.x, q.y+.03*(1-(q.x/.2)**2), q.z)), step=.08, amp=.001)
    solid(x-.2, x+.2, y-.2, y+.2, 0, .46, "chair")
chair(A, 8.35, 4.2, -1.35)
desk(A, .95, 2.45, 1.05, 1.75, side=1)              # стол дежурного у западной стены
chair(A, 1.9, 2.25, math.pi+.5)
# рация и телефон — отдельным пропом; карта на стене — планшет
box(A, 5.95, 8.95, 8.60, 8.695, 1.08, 2.62, "Veil_WoodDark", (.72, .66, .58), R, bev=.012, step=.4)
# шкаф-локер и вешалка
def lockers(G, x0, y0, n, axis="x", face=1, h=1.86, tint=(.50, .60, .57)):
    for i in range(n):
        a = i*.42
        X = (x0+a, x0+a+.415, y0, y0+.46) if axis == "x" else (x0, x0+.46, y0+a, y0+a+.415)
        t = mul(tint, R.uniform(.92, 1.06)); box(G, *X, .08, h, "Veil_Rust", t, R, bev=.008, step=.3)
        for z in (.0,): box(G, X[0]+.03, X[1]-.03, X[2]+.03, X[3]-.03, 0, .09, "Veil_Crow", (.6, .6, .6), R, bev=.004)
        for k in range(4):
            z = h-.26-.035*k
            if axis == "x": yy = X[3] if face > 0 else X[2]; box(G, X[0]+.11, X[1]-.11, min(yy, yy+face*.004), max(yy, yy+face*.004), z, z+.012, "Veil_Crow", (.4, .4, .4), R, bev=.001)
            else: xx = X[1] if face > 0 else X[0]; box(G, min(xx, xx+face*.004), max(xx, xx+face*.004), X[2]+.11, X[3]-.11, z, z+.012, "Veil_Crow", (.4, .4, .4), R, bev=.001)
        c = ((X[1]-.07, (X[3] if face > 0 else X[2])+face*.015, h*.52) if axis == "x" else ((X[1] if face > 0 else X[0])+face*.015, X[3]-.07, h*.52))
        box(G, c[0]-.012, c[0]+.012, c[1]-.015, c[1]+.015, c[2]-.05, c[2]+.05, "Veil_Metal", (.7, .7, .68), R, bev=.004)
    solid(x0, x0+(n*.42 if axis == "x" else .46), y0, y0+(.46 if axis == "x" else n*.42), 0, h, "locker")
lockers(A, .32, 6.2, 3, "y", 1)
tube(A, [(3.55, .98, 0), (3.55, .98, 1.72)], .02, 8, "Veil_Metal", (.5, .5, .5)); lathe(A, [(0, 0), (.22, 0), (.20, .025), (.03, .05), (0, .05)], 14, (3.55, 1.05, 0), "Veil_Metal", (.5, .5, .5))
# плащ на вешалке
def cape(G, c, tint, w=.21, h=1.02):
    c = Vector(c); V = []; n, m = 14, 9
    for k in range(m):
        t = k/(m-1)
        for i in range(n):
            a = 2*math.pi*i/n; r = lerp(.07, w, ss(0, .35, t))*(1+.10*math.sin(a*5+t*2)*t)
            V.append(c+Vector((math.cos(a)*r, math.sin(a)*r*.62, -h*t)))
    F = [(k*n+(i+1) % n, k*n+i, (k+1)*n+i, (k+1)*n+(i+1) % n) for k in range(m-1) for i in range(n)]+[tuple(range(n))]
    G.add(V, F, "Veil_Coat", tint=tint)
    for s in (-1, 1): tube(G, [c+Vector((s*.10, 0, -.12)), c+Vector((s*.23, .02, -.30)), c+Vector((s*.235, .03, -.62))], [.06, .062, .052], 8, "Veil_Coat", mul(tint, .94))
cape(A, (3.55, 1.13, 1.62), (.62, .60, .40))
# радиаторы под окнами
def radiator(G, x0, x1, y, face, axis="x"):
    n = int((x1-x0)/.075)
    for i in range(n):
        u = x0+(i+.5)*(x1-x0)/n
        q = (u-.028, u+.028, y+(.03 if face > 0 else -.13), y+(.13 if face > 0 else -.03)) if axis == "x" else (y+(.03 if face > 0 else -.13), y+(.13 if face > 0 else -.03), u-.028, u+.028)
        box(G, *q, .14, .72, "Veil_Rust", (.80, .80, .74), R, bev=.018, step=.6)
radiator(A, 7.1, 8.8, .9, 1); radiator(A, 3.7, 5.3, .3, 1, "y")

# ---- Б. Отчёты ------------------------------------------------------------------
B = geo("Room_Reports")
desk(B, 4.3, 6.1, 11.55, 12.35, side=1); desk(B, 6.35, 7.9, 14.85, 15.6, side=-1, tint=(.58, .50, .42)); chair(B, 5.35, 10.95, .12); chair(B, 7.0, 14.35, .5)
def filing(G, x0, y0, n, face, tint=(.56, .62, .58)):
    """картотечные шкафы у стены: face — куда ящики (+1 = +x)"""
    for i in range(n):
        y = y0+i*.47; box(G, x0, x0+.60, y, y+.46, 0, 1.36, "Veil_Rust", mul(tint, R.uniform(.92, 1.05)), R, bev=.008, step=.3)
        for k in range(4):
            z = .05+k*.325; o = .012 if R.random() < .85 else R.uniform(.05, .16); xx = x0+.60 if face > 0 else x0
            box(G, min(xx, xx+face*o), max(xx, xx+face*o), y+.02, y+.44, z, z+.31, "Veil_Rust", mul(tint, R.uniform(.98, 1.1)), R, bev=.007, step=.3)
            x = xx+face*o; box(G, min(x, x+face*.006), max(x, x+face*.006), y+.15, y+.31, z+.19, z+.25, "Veil_Paper", (.86, .82, .70), R, bev=.001)
            tube(G, [(x, y+.17, z+.11), (x+face*.03, y+.18, z+.11), (x+face*.03, y+.28, z+.11), (x, y+.29, z+.11)], .007, 6, "Veil_Metal", (.7, .7, .66), cap=False)
    solid(x0, x0+.6, y0, y0+n*.47, 0, 1.36, "filing")
filing(B, 9.08, 9.4, 5, -1)
rack(B, .34, 1.0, 13.4, 15.6, 2.15, [.35, .85, 1.35, 1.85, 2.13], R)
for z in (.35, .85, 1.35, 1.85): boxes_y = z
def turned(G, fn):          # выкладка вдоль Y: строим вдоль X и поворачиваем
    k = len(G.v); fn(G); return k
def rot_range(G, k, M):
    for i in range(k, len(G.v)): G.v[i] = tuple(M @ Vector(G.v[i]))
for z in (.35, .85, 1.35, 1.85):
    k = len(B.v); boxes(B, 0, 2.16, -.30, .30, z, R, .34, .8, front=-1); rot_range(B, k, Matrix.Translation((.67, 13.42, 0)) @ Matrix.Rotation(math.pi/2, 4, "Z"))
solid(.34, 1.0, 13.4, 15.6, 0, 2.15, "rack")
box(B, 3.4, 6.6, 9.10, 9.14, 1.15, 2.35, "Veil_WoodDark", (.78, .70, .60), R, bev=.01, step=.4)      # доска объявлений (лист кладёт Unity)
radiator(B, 11.1, 12.9, .3, 1, "y")

# ---- В. Архив --------------------------------------------------------------------
C = geo("Room_Archive")
BAY = (11.9, 14.9, 17.9)
seg = [(10.15, 10.98), (12.82, 13.98), (15.82, 16.98), (18.82, 19.66)]
SH = [.30, .82, 1.34, 1.86, 2.40]
for a, b in seg:
    rack(C, a, b, 15.02, 15.66, 2.42, SH, R); solid(a, b, 15.02, 15.66, 0, 2.42, "rack")
    for z in SH[:4]: boxes(C, a+.03, b-.03, 15.06, 15.62, z, R, .40, .9)
# южный ряд
for a, b in ((10.4, 12.3), (12.5, 14.4), (16.4, 18.3)):
    rack(C, a, b, 7.74, 8.36, 2.42, SH, R); solid(a, b, 7.74, 8.36, 0, 2.42, "rack")
    for z in SH[:4]:
        k = len(C.v); boxes(C, 0, b-a-.06, -.28, .28, z, R, .40, .84); rot_range(C, k, Matrix.Translation((b-.03, 8.05, 0)) @ Matrix.Rotation(math.pi, 4, "Z"))
# пустые пролёты: след на стене и выцветший пол
em = geo("Archive_EmptyBays")
for x in BAY:
    box(em, x-.86, x+.86, 15.655, 15.697, .05, 2.45, "Veil_Plaster", (1.0, .98, .90), R, bev=.002, step=.3)
    for s in (-1, 1): tube(em, [(x+s*.80, 15.35, .001), (x+s*.80, 15.35, .012)], .045, 10, "Veil_Oxide", (.55, .42, .34))
# стол с магнитофоном, лампа
desk(C, 13.9, 15.7, 11.2, 11.95, side=1, tint=(.56, .47, .38)); chair(C, 14.8, 10.7, -.2)
# лестница-стремянка к стеллажу
for s in (-.21, .21):
    beam(C, (16.5+s, 14.35, 0), (16.5+s*.82, 14.95, 2.3), .03, .06, "Veil_Wood", (.72, .62, .50), R)
for i in range(7): t = (i+.8)/7.6; beam(C, (16.5-.2+.03*t, 14.35+.6*t, 2.3*t), (16.5+.2-.03*t, 14.35+.6*t, 2.3*t), .07, .022, "Veil_Wood", (.72, .62, .50), R)
solid(16.25, 16.75, 14.3, 15.0, 0, 2.2, "ladder")
filing(C, 10.14, 9.2, 5, 1, (.50, .50, .44))

# секции отголоска: шкаф с картотечными ящиками, у каждой своя вещь-подсказка. Пивот — низ, центр фасада
def section(name, x, tint):
    G = geo(name, (x, 15.36, 0))
    box(G, x-.86, x+.86, 15.08, 15.64, 0, 2.42, "Veil_Wood", mul(tint, .80), R, bev=.014, step=.28)
    for i in range(4):
        for k in range(5):
            if (i, k) in ((1, 2), (2, 2)): continue
            a, z = x-.80+i*.402, .10+k*.455
            box(G, a, a+.39, 15.045, 15.09, z, z+.43, "Veil_Wood", mul(tint, R.uniform(.92, 1.08)), R, bev=.012, step=.2)
            box(G, a+.11, a+.28, 15.036, 15.046, z+.26, z+.33, "Veil_Paper", (.88, .83, .70), R, bev=.002)
            tube(G, [(a+.15, 15.045, z+.16), (a+.155, 15.012, z+.16), (a+.235, 15.012, z+.16), (a+.24, 15.045, z+.16)], .008, 6, "Veil_Battery", (.72, .66, .5), cap=False)
    # открытая ниша под вещь
    box(G, x-.40, x+.40, 15.044, 15.06, 1.005, 1.05, "Veil_WoodDark", mul(tint, .7), R, bev=.004)
    box(G, x-.40, x+.40, 14.92, 15.5, 1.02, 1.045, "Veil_Wood", tint, R, bev=.006, step=.2)
    return G
section("I_SectionAlice", BAY[0], (.80, .66, .48)); section("I_SectionMikkel", BAY[1], (.78, .64, .48)); section("I_SectionMara", BAY[2], (.80, .67, .50))
for x in BAY: solid(x-.86, x+.86, 15.08, 15.7, 0, 2.42, "bay")

# ---- Г. Насосный зал (виден через окна) ---------------------------------------------
E = geo("Room_Pumps")
def pump(G, x, y):
    box(G, x-.55, x+.55, y-1.05, y+1.05, 0, .22, "Veil_Concrete", (.72, .73, .70), R, bev=.02)
    tube(G, [(x, y-.95, .72), (x, y-.88, .72), (x, y-.12, .72), (x, y-.02, .72)], [.26, .33, .33, .24], 18, "Veil_Rust", (.46, .60, .56))
    for i in range(12):
        a = 2*math.pi*i/12; beam(G, (x+.335*math.cos(a), y-.82, .72+.335*math.sin(a)), (x+.335*math.cos(a), y-.18, .72+.335*math.sin(a)), .02, .035, "Veil_Rust", (.42, .54, .50), R, bev=.003, step=1, up=(math.cos(a), 0, math.sin(a)))
    tube(G, [(x, y, .72), (x, y+.20, .72)], .07, 10, "Veil_Metal", (.7, .7, .7))
    tube(G, [(x, y+.18, .72), (x, y+.24, .72), (x, y+.52, .72), (x, y+.58, .72)], [.30, .40, .40, .30], 20, "Veil_Rust", (.52, .56, .54))
    box(G, x-.3, x+.3, y-.8, y+.5, .2, .42, "Veil_Rust", (.40, .46, .44), R, bev=.015)
    pipe(G, [(x+.22, y+.38, .95), (x+.22, y+.38, 2.4), (x+.22, y+2.2, 2.4), (x+.22, y+2.2, 3.4)], .11, "Veil_Rust", (.60, .56, .50), R, flanges=1.0)
    pipe(G, [(x, y+.55, .72), (x, y+1.4, .72), (x, y+1.4, -.05)], .13, "Veil_Rust", (.56, .60, .57), R, flanges=.8)
    gauge(G, (x+.22, y+.22, 1.55), (0, -1, 0), (0, 0, 1), .08)
for x in (12.2, 14.9, 17.6): pump(E, x, 3.1)
pipe(E, [(10.3, 6.6, 2.75), (19.5, 6.6, 2.75)], .13, "Veil_Rust", (.58, .60, .56), R, flanges=1.1)
for x in (10.6, 13.5, 16.3, 19.2): beam(E, (x, 1.35, 1.0), (x, 1.35, 0), .03, .03, "Veil_Metal", (.6, .6, .55), R)

# ---- Д. Коридор: трубы, вентили, решётка ------------------------------------------------
D = geo("Room_Corridor")
for z, r, t in ((2.86, .10, (.56, .60, .57)), (2.58, .07, (.60, .48, .42)), (.42, .13, (.50, .55, .52))):
    pipe(D, [(20.1+r+.06, .95, z), (20.1+r+.06, 8.35 if z < 1 else 15.6, z)], r, "Veil_Rust", t, R, flanges=1.5)
pipe(D, [(20.29, 10.15, .42), (20.29, 15.6, .42)], .13, "Veil_Rust", (.50, .55, .52), R, flanges=1.5)
VALVE = [(2.0, 2), (7.0, 1), (11.2, 3)]
for y, n in VALVE:
    pipe(D, [(20.29, y, .42), (20.29, y, 1.16), (20.29, y, 2.58)], .065, "Veil_Rust", (.62, .52, .44), R, flanges=0)
    tube(D, [(20.29, y, .98), (20.29, y, 1.03), (20.29, y, 1.27), (20.29, y, 1.32)], [.07, .115, .115, .07], 14, "Veil_Rust", (.46, .52, .50))
    tube(D, [(20.29, y, 1.15), (20.48, y, 1.15)], .032, 10, "Veil_Metal", (.75, .74, .7)); tube(D, [(20.38, y, 1.15), (20.42, y, 1.15)], .075, 8, "Veil_Rust", (.50, .56, .54))
    gauge(D, (20.34, y, 1.72), (1, 0, 0), (0, 0, 1), .095); tube(D, [(20.29, y, 1.72), (20.33, y, 1.72)], .03, 8, "Veil_Metal", (.6, .6, .6))
    box(D, 20.10, 20.125, y+.24, y+.62, 1.52, 1.72, "Veil_Enamel", (.86, .86, .80), R, bev=.004)
    for i in range(n):
        c = y+.43+(i-(n-1)/2)*.10; tube(D, [(20.12, c, 1.62), (20.134, c, 1.62)], .030, 12, "Veil_Crow", (.55, .22, .18))
    g = geo("N_Wheel%d" % n, (20.50, y, 1.15)); wheel(g, (20.50, y, 1.15), (1, 0, 0), .185, "Veil_Oxide", (.86, .50, .42), 5, .015)
    g = geo("N_Needle%d" % n, (20.352, y, 1.72)); beam(g, (20.352, y, 1.70), (20.352, y, 1.79), .008, .003, "Veil_Crow", (.9, .25, .2), R, up=(1, 0, 0), bev=.001, step=.2)
# решётка: рама, противовес, тросы
for x in (20.80, 23.20): box(D, x-.07, x+.07, .62, .82, 0, 3.38, "Veil_Rust", (.46, .50, .48), R, bev=.01)
box(D, 20.7, 23.3, .60, .84, 2.56, 2.72, "Veil_Rust", (.46, .50, .48), R, bev=.01)
g = geo("N_Grate", (22.0, .70, 0))
for i in range(15): box(g, 20.93+i*.151, 20.955+i*.151, .682, .718, .02, 2.5, "Veil_Rust", (.44, .42, .40), R, bev=.004, step=.4)
for z in (.02, .62, 1.24, 1.86, 2.44): box(g, 20.9, 23.1, .672, .728, z, z+.06, "Veil_Rust", (.48, .46, .43), R, bev=.006, step=.3)
for x in (21.4, 22.6):
    for s, zz in ((x, 0),): lathe(D, [(0, -.03), (.10, -.03), (.10, -.012), (.085, 0), (.10, .012), (.10, .03), (0, .03)], 14, (x, .95, 3.18), "Veil_Metal", (.6, .6, .58))
g = geo("N_Counter", (23.55, 1.25, 1.9)); box(g, 23.36, 23.74, 1.12, 1.38, 1.55, 2.25, "Veil_Rust", (.40, .38, .36), R, bev=.02); tube(g, [(23.55, 1.25, 2.25), (23.55, 1.25, 3.3)], .010, 5, "Veil_Metal", (.7, .7, .7))
for z in (.3, 3.3): box(D, 23.3, 23.8, 1.05, 1.10, z-.03, z+.03, "Veil_Rust", (.46, .50, .48), R, bev=.006)
for x in (23.30, 23.80): beam(D, (x, 1.25, .05), (x, 1.25, 3.35), .04, .05, "Veil_Rust", (.46, .50, .48), R)
# скамья ожидания у восточной стены
for x, in ((0,),):
    box(D, 23.42, 23.86, 5.4, 7.6, .42, .465, "Veil_Wood", (.58, .50, .42), R, bev=.01, step=.3)
    for y in (5.6, 7.4): box(D, 23.47, 23.82, y-.03, y+.03, 0, .42, "Veil_Rust", (.48, .54, .52), R, bev=.006)
    solid(23.42, 23.86, 5.4, 7.6, 0, .46, "bench")
# лужа и сток по середине — углубление лотка
box(D, 21.75, 22.05, 1.2, 15.4, -.001, .010, "Veil_Oxide", (.38, .36, .33), R, bev=.002, faces="t", step=.5)

# ---- лампы (точки света отдаются пустышками) ---------------------------------------------
L = geo("Station_Lamps"); PT = []
def tube_lamp(x, y, axis, on, z=H-.02):
    a = Vector((1, 0, 0)) if axis == "x" else Vector((0, 1, 0)); b = Vector((0, 1, 0)) if axis == "x" else Vector((1, 0, 0)); c = Vector((x, y, z))
    e = a*.63+b*.075
    box(L, x-e.x, x+e.x, y-e.y, y+e.y, z-.075, z, "Veil_Rust", (.78, .78, .72), R, bev=.012)
    tube(L, [c-a*.58-Vector((0, 0, .105)), c+a*.58-Vector((0, 0, .105))], .019, 8, "Veil_Tube" if on else "Veil_Enamel", (1, 1, 1) if on else (.8, .82, .8))
    for s in (-1, 1): p = c+a*s*.59; box(L, p.x-.018, p.x+.018, p.y-.018, p.y+.018, z-.125, z-.07, "Veil_Crow", (.8, .8, .8), R, bev=.004)
    if on: PT.append(("P_Tube", (x, y, z-.24)))
tube_lamp(5.2, 4.7, "x", True); tube_lamp(2.2, 7.2, "x", False); tube_lamp(5.2, 12.5, "x", True); tube_lamp(8.2, 10.1, "x", False)
tube_lamp(13.7, 10.0, "x", True); tube_lamp(13.7, 13.6, "x", True); tube_lamp(16.2, 11.8, "x", False)
tube_lamp(22.0, 2.7, "y", False); tube_lamp(22.0, 6.2, "y", True); tube_lamp(22.0, 9.6, "y", False); tube_lamp(22.0, 13.4, "y", True)
cage_lamp(L, (4.9, .15, 2.62)); PT.append(("P_Door", (4.9, -.02, 2.30))); cage_lamp(L, (22, .30, 2.95), (0, -1, 0)); PT.append(("P_Gate", (22, -.12, 2.86)))
cage_lamp(L, (14.9, 5.6, H-.02)); PT.append(("P_Pumps", (14.9, 4.8, 2.6)))
def desk_lamp(G, p, yaw, on=True):
    M = Matrix.Translation(p) @ Matrix.Rotation(yaw, 4, "Z"); q = lambda a, b, c: tuple(M @ Vector((a, b, c)))
    c = q(0, 0, 0); lathe(G, [(0, 0), (.085, 0), (.085, .012), (.02, .03), (0, .03)], 14, c, "Veil_Crow", (.8, .85, .8))
    tube(G, [q(0, 0, .02), q(-.03, 0, .22), q(.04, 0, .38), q(.12, 0, .40)], .009, 7, "Veil_Battery", (.72, .64, .46), cap=False)
    tube(G, [q(.115, 0, .43), q(.12, 0, .41), q(.155, 0, .335)], [.03, .045, .095], 14, "Veil_Rust", (.32, .52, .42), cap=False); tube(G, [q(.15, 0, .34), q(.118, 0, .405)], [.090, .040], 14, "Veil_Enamel", (1, .96, .86), cap=False)
    x, y, z = q(.14, 0, .365)
    if on: tube(G, [q(.125, 0, .395), q(.145, 0, .355)], .024, 8, "Veil_LampGlow", (1, 1, 1)); PT.append(("P_Desk", q(.16, 0, .31)))
desk_lamp(L, (1.15, 1.35, .76), .3); desk_lamp(L, (4.55, 12.05, .76), -.5); desk_lamp(L, (14.15, 11.7, .76), -.6)

# ---- листы и таблички -----------------------------------------------------------------------
dc = []
def sheet(name, c, ux, uy, w, h, **k):
    g = geo("D_"+name); g.decal = True; plane(g, c, ux, uy, w, h, "Decal_"+name, **k); return g
sheet("StationSign", (9.3, .395, 3.17), (1, 0, 0), (0, 0, 1), 4.4, .42)
sheet("StationMap", (7.45, 8.594, 1.85), (1, 0, 0), (0, 0, 1), 2.8, 1.36)
sheet("LevelPlate", (-.176, 1.75, 1.55), (0, -1, 0), (0, 0, 1), .36, 2.9)
sheet("ReportRough", (5.0, 11.92, .7635), (1, 0, .0), (0, 1, 0), .30, .42); sheet("ReportFinal", (5.38, 11.94, .7635), (.995, -.08, 0), (.08, .995, 0), .30, .42)
sheet("DutyBoard", (5.0, 9.146, 1.75), (-1, 0, 0), (0, 0, 1), 3.0, 1.06)
sheet("DoorReports", (2.25, 8.694, 2.34), (1, 0, 0), (0, 0, 1), .62, .15) ; sheet("DoorArchive", (9.694, 13.85, 2.34), (0, -1, 0), (0, 0, 1), .62, .15)
sheet("DoorCanal", (19.694, 9.25, 2.34), (0, -1, 0), (0, 0, 1), .9, .15); sheet("CanalPlan", (23.893, 6.5, 1.62), (0, -1, 0), (0, 0, 1), .92, .66)
sheet("LogBook", (1.75, 1.42, .775), (1, 0, 0), (0, 1, 0), .44, .30)
# журнал дежурного под листом
box(A, 1.52, 1.98, 1.26, 1.58, .76, .7745, "Veil_Linen", (.42, .34, .30), R, bev=.004)

# ---- створки, часы, цепочка ------------------------------------------------------------------
def leaf(name, hinge, w, h, axis, sgn, mat, tint, glass=False, wheel_=False):
    """створка: пивот на петле, полотно тянется по axis в сторону sgn"""
    g = geo(name, hinge); X, Y, Z = hinge
    def B(u0, u1, z0, z1, t0, t1, m, c, bev=.008):
        a, b = sorted((u0*sgn, u1*sgn)); q = (X+a, X+b, Y+t0, Y+t1) if axis == "x" else (X+t0, X+t1, Y+a, Y+b); box(g, *q, Z+z0, Z+z1, m, c, R, bev=bev, step=.3)
    if glass:
        for u0, u1, z0, z1 in ((0, .12, 0, h), (w-.12, w, 0, h), (.12, w-.12, 0, .95), (.12, w-.12, h-.14, h), (.12, w-.12, 1.42, 1.47)): B(u0, u1, z0, z1, -.022, .022, mat, tint)
        for s in (-1, 1): B(.18, w-.18, .16, .84, .022*s-.006, .022*s+.006, mat, mul(tint, .9))
        a, b = sorted((.12*sgn, (w-.12)*sgn)); q = [(X+a, Y, Z+.95), (X+b, Y, Z+.95), (X+b, Y, Z+h-.14), (X+a, Y, Z+h-.14)] if axis == "x" else [(X, Y+a, Z+.95), (X, Y+b, Z+.95), (X, Y+b, Z+h-.14), (X, Y+a, Z+h-.14)]
        g.add(q, [(0, 1, 2, 3)], "Veil_Glass", tint=(.6, .64, .6), smooth=False)
    else:
        B(0, w, 0, h, -.025, .025, mat, tint, .012)
        for s in (-1, 1):
            for z0, z1 in ((.14, h*.46), (h*.52, h-.14)): B(.12, w-.12, z0, z1, .025*s-.007, .025*s+.007, mat, mul(tint, .92))
    n = Vector((0, 1, 0)) if axis == "x" else Vector((1, 0, 0)); along = Vector((sgn, 0, 0)) if axis == "x" else Vector((0, sgn, 0)); c = Vector(hinge)+along*(w-.10)+Vector((0, 0, 1.02))
    if wheel_:
        m = Vector(hinge)+along*w*.5+Vector((0, 0, 1.12))
        for s in (-1, 1): wheel(g, tuple(m+n*s*.09), tuple(n*s), .15, "Veil_Oxide", (.72, .50, .42)); tube(g, [m, m+n*s*.09], .02, 8, "Veil_Metal", (.7, .7, .7))
    else:
        for s in (-1, 1): tube(g, [c, c+n*s*.055, c+n*s*.06-along*.11], .010, 7, "Veil_Battery", (.72, .64, .46), cap=False)
    for z in (.25, h-.3): tube(g, [Vector(hinge)+n*.03+Vector((0, 0, z)), Vector(hinge)+n*.03+Vector((0, 0, z+.12))], .014, 7, "Veil_Metal", (.5, .5, .5))
leaf("N_DoorMain", (4.24, .88, .01), 1.32, 2.22, "x", 1, "Veil_Wood", (.52, .62, .56), glass=True)
leaf("N_DoorArchive", (9.90, 13.24, .01), 1.22, 2.12, "y", 1, "Veil_Wood", (.60, .60, .52))
leaf("N_DoorCanal", (19.90, 9.86, .01), 1.22, 2.12, "y", -1, "Veil_Rust", (.52, .60, .56), wheel_=True)
ck = geo("Clock_Body", (19.64, 9.25, 2.80)); c = Vector((19.66, 9.25, 2.80)); n = Vector((-1, 0, 0))
tube(ck, [c, c+n*.05, c+n*.075, c+n*.0756], [.205, .205, .195, .180], 28, "Veil_Crow", (.8, .8, .8), cap=False); tube(ck, [c+n*.055, c+n*.058], .182, 28, "Veil_Paper", (1, 1, .97))
for i in range(12):
    a = 2*math.pi*i/12; d = Vector((0, math.sin(a), math.cos(a))); p = c+n*.060+d*.155; beam(ck, tuple(p-d*(.020 if i % 3 else .032)), tuple(p+d*.010), .008 if i % 3 else .012, .003, "Veil_Crow", (.4, .4, .4), R, up=(1, 0, 0), bev=.001, step=.2)
for nm, L_, w_, o_, cc in (("Hour", .095, .013, .063, (.5, .5, .5)), ("Min", .145, .009, .067, (.5, .5, .5)), ("Sec", .155, .004, .071, (.95, .3, .24))):
    g = geo("N_Clock"+nm, tuple(c+n*o_)); beam(g, tuple(c+n*o_-Vector((0, 0, .025))), tuple(c+n*o_+Vector((0, 0, L_))), w_, .003, "Veil_Crow" if nm != "Sec" else "Veil_Oxide", cc, R, up=(1, 0, 0), bev=.001, step=.2)
ch = geo("L26_Chain", (23.86, 11.35, 1.62)); p0 = Vector((23.85, 11.35, 1.62)); tube(ch, [p0+Vector((.05, 0, 0)), p0+Vector((-.03, 0, 0)), p0+Vector((-.035, 0, .02))], .008, 6, "Veil_Metal", (.6, .6, .6))
for i in range(15):
    s = -1 if i < 8 else 1; k = i if i < 8 else 15-i; q = p0+Vector((-.03, s*(.006+.022*math.sin(k/8*math.pi*.5)), -.012-k*.026)); u = Vector((0, 0, 1)); v = Vector((1, 0, 0)) if i % 2 else Vector((0, 1, 0))
    tube(ch, [q+u*.017*math.cos(t)+v*.008*math.sin(t) for t in np.linspace(0, 6.283, 10, endpoint=False)], .0032, 5, "Veil_Oxide", (.85, .62, .5), closed=True)
block(ch, (.004, .040, .056), "Veil_Oxide", (.8, .6, .5), R, M=Matrix.Translation(p0+Vector((-.032, 0, -.262))), bev=.001, amp=.001, step=.05)
sheet("TornReport", (2.05, 1.20, .7625), (.96, .28, 0), (-.28, .96, 0), .20, .246)
sheet("Carbon", (5.72, 11.86, .7628), (.97, .22, 0), (-.22, .97, 0), .30, .213)

coll = bpy.context.scene.collection; pairs = []
for g in GEO: pairs.append((g, finish(g, coll)))
print("geo", round(time.time()-T0, 1), sum(g.tris() for g in GEO))
ghost = [p for p in pairs if p[0].name.startswith("I_Section")]; solidp = [p for p in pairs if p not in ghost]
bake(solidp, rays=14, dist=1.3); bake(ghost, occluders=ghost, rays=14, dist=.7)
print("ao", round(time.time()-T0, 1))
es = [empty(f"{n}_{i}", p, coll) for i, (n, p) in enumerate(PT)]
export(EXPORT+"Station.fbx", [o for _, o in pairs]+es)
json.dump(SOLID, open(EXPORT+"Station.json", "w"))
bpy.ops.wm.save_as_mainfile(filepath=HERE+"station.blend", compress=True)
print("done", round(time.time()-T0, 1), len(SOLID))
