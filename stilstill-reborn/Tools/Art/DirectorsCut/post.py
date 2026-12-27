# Интерьер старой почты. Ноль — центр дома Mail (Unity 18,0,35, yaw 76). X вдоль фасада, Y внутрь, фасад на Y=-3.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arch import *
import time
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.Random(8); T0 = time.time(); GEO = []; FL = .20; H = 2.66
def geo(name, origin=(0, 0, 0), sharp=48):
    g = Geo(name, origin, sharp); GEO.append(g); return g
X0, X1, Y0, Y1 = -3.28, 3.28, -2.96, 2.90
def paper(x, y, z, ref=0):          # крашеные стены: зелёный низ, тёплая побелка
    n = nz(x, y, z, 1.2); w = ss(.55, .95, .5+.5*nz(x*1.1, y*1.1, z*.2, 1.5))
    if z < 1.12: return mul((.56, .66, .58), .88+.10*n-.22*(1-ss(0, .4, z)))
    return mul((.92, .85, .72), .88+.08*n-.24*w*ss(1.2, 2.6, z))
IN = ("Veil_Plaster", paper); kw = dict(z0=0, z1=H, lines=[1.114, 1.126], step=.38)
sh = geo("Post_Shell"); T = .06
wall(sh, "x", X0, X1, Y0-.04, Y0, holes=[(-.90, .90, 0, 2.36), (-2.85, -1.25, .60, 2.36), (1.25, 2.85, .60, 2.36)], sides=(IN, IN), **kw)
wall(sh, "x", X0, X1, Y1, Y1+.04, sides=(IN, IN), **kw); wall(sh, "y", Y0, Y1, X0-.04, X0, sides=(IN, IN), **kw); wall(sh, "y", Y0, Y1, X1, X1+.04, sides=(IN, IN), **kw)
solid(X0-.3, X0, Y0, Y1, 0, H, "wall"); solid(X1, X1+.3, Y0, Y1, 0, H, "wall"); solid(X0, X1, Y1, Y1+.3, 0, H, "wall"); solid(X0, -.92, -3.9, Y0, 0, H, "wall"); solid(.92, X1, -3.9, Y0, 0, H, "wall"); solid(-.92, .92, -3.9, Y0, 2.4, H, "wall")
solid(X0, X1, Y0, Y1, -.3, 0, "floor"); solid(-.95, .95, -4.0, Y0, -.3, 0, "sill")
for i in range(27):                 # половицы от двери к стене
    x = X0+(i+.5)*(X1-X0)/27; k = R.uniform(.86, 1.06)*(1-.16*math.exp(-((x)/.7)**2)); y = Y0
    while y < Y1-.05:
        L = min(Y1-y, R.uniform(1.5, 2.9)); block(sh, ((X1-X0)/27-.006, L-.006, .03), "Veil_Boards", mul((.74, .60, .46), k*R.uniform(.92, 1.06)), R, M=Matrix.Translation((x, y+L/2, -.03+R.uniform(-.0015, .0015))), bev=.005, amp=.001, step=.35, faces="tnsew"); y += L
floor(sh, X0, X1, Y0, Y1, H, "Veil_Plaster", lambda x, y, z: mul((.82, .78, .70), .86+.12*nz(x, y, 0, .7)-.25*ss(.3, .8, nz(x, y, 3, .5))), .4, up=False)
for y in (-1.75, .2, 1.9): box(sh, X0, X1, y-.08, y+.08, H-.15, H+.01, "Veil_WoodDark", (.72, .62, .52), R, step=.4, faces="bnsew", bev=.012)
# проём двери сквозь стену
for s in (-1, 1): box(sh, min(s*.90, s*.98), max(s*.90, s*.98), -3.62, -2.93, 0, 2.40, "Veil_WoodDark", (.70, .60, .50), R, bev=.01, step=.35)
box(sh, -.98, .98, -3.62, -2.93, 2.36, 2.46, "Veil_WoodDark", (.70, .60, .50), R, bev=.01, step=.35); box(sh, -.96, .96, -3.75, -2.9, -.05, .012, "Veil_WoodDark", (.62, .54, .46), R, bev=.01, step=.3)
tr = geo("Post_Trim")
def lining(a, b):               # окно изнутри: наличник, подоконник, матовое стекло, занавеска
    for u0, u1, z0, z1 in ((a-.09, a, .50, 2.45), (b, b+.09, .50, 2.45), (a, b, 2.36, 2.45)): box(tr, u0, u1, Y0-.02, Y0+.035, z0, z1, "Veil_WoodDark", (.78, .66, .54), R, bev=.008, step=.5)
    box(tr, a-.13, b+.13, Y0-.05, Y0+.16, .545, .60, "Veil_WoodDark", (.80, .68, .56), R, bev=.012, step=.4)
    for i in range(3): u = a+(b-a)*i/2; box(tr, max(a, u-.02), min(b, u+.02), Y0-.16, Y0-.12, .6, 2.36, "Veil_WoodDark", (.7, .6, .5), R, bev=.004)
    for i in range(1, 4): z = .6+1.76*i/4; box(tr, a, b, Y0-.155, Y0-.125, z-.014, z+.014, "Veil_WoodDark", (.7, .6, .5), R, bev=.003)
    tr.add([(a, Y0-.17, .6), (b, Y0-.17, .6), (b, Y0-.17, 2.36), (a, Y0-.17, 2.36)], [(3, 2, 1, 0)], "Veil_Enamel", tint=(.60, .66, .70), smooth=False)
    tube(tr, [(a-.12, Y0+.07, 2.40), (b+.12, Y0+.07, 2.40)], .011, 7, "Veil_Battery", (.7, .6, .42))
    for s, c0 in ((1, a-.08), (-1, b+.08)):
        n = 15; V = [(c0+s*.40*i/n*(1+.05*math.sin(z*2)), Y0+.07+.022*math.sin(i*1.9+z*.6), z) for z in (2.40, 1.9, 1.3, .78) for i in range(n+1)]
        F = [(k*(n+1)+i, k*(n+1)+i+1, (k+1)*(n+1)+i+1, (k+1)*(n+1)+i) for k in range(3) for i in range(n)]; tr.add(V, F+[f[::-1] for f in F], "Veil_Linen", tint=(.72, .66, .54))
lining(-2.85, -1.25); lining(1.25, 2.85)
for s, (a, b) in (("x", (X0, -.98)), ("x", (.98, X1))): box(tr, a, b, Y0, Y0+.025, 0, .12, "Veil_WoodDark", (.66, .56, .46), R, bev=.007, step=.5)
for x, d in ((X0, 1), (X1, -1)): box(tr, min(x, x+d*.025), max(x, x+d*.025), Y0, Y1, 0, .12, "Veil_WoodDark", (.66, .56, .46), R, bev=.007, step=.5); box(tr, min(x, x+d*.02), max(x, x+d*.02), Y0, Y1, 1.10, 1.14, "Veil_WoodDark", (.7, .6, .5), R, bev=.005, step=.5)

# ---- прилавок ----------------------------------------------------------------------
ct = geo("Post_Counter"); cx1 = 1.95
box(ct, X0, cx1, -.62, .02, .98, 1.03, "Veil_Wood", (.74, .56, .40), R, bev=.014, step=.25); box(ct, X0, cx1-.05, -.50, -.46, 0, .98, "Veil_WoodDark", (.80, .66, .52), R, bev=.006, step=.3); box(ct, cx1-.09, cx1-.05, -.50, -.04, 0, .98, "Veil_WoodDark", (.80, .66, .52), R, bev=.006, step=.3)
for i in range(6): x = X0+.10+i*.86; box(ct, x, x+.74, -.525, -.498, .14, .88, "Veil_WoodDark", mul((.86, .70, .55), R.uniform(.94, 1.05)), R, bev=.012, step=.25)
box(ct, X0, cx1-.03, -.54, -.48, 0, .10, "Veil_WoodDark", (.56, .48, .40), R, bev=.008, step=.4); box(ct, X0, cx1-.1, -.44, -.06, .48, .505, "Veil_Wood", (.64, .52, .40), R, bev=.005, step=.4)
solid(X0, cx1, -.62, .02, 0, 1.03, "counter")
# стойки с перегородкой: латунные прутья и окошко
for x in (-3.22, -1.62, .02, 1.88): tube(ct, [(x, -.30, 1.03), (x, -.30, 1.98)], .017, 9, "Veil_Battery", (.70, .60, .42)); lathe(ct, [(0, 0), (.035, 0), (.035, .012), (.018, .03), (0, .03)], 12, (x, -.30, 1.03), "Veil_Battery", (.7, .6, .42))
for z in (1.98, 1.36): tube(ct, [(-3.22, -.30, z), (-1.62, -.30, z)], .013, 8, "Veil_Battery", (.7, .6, .42)); tube(ct, [(.02, -.30, z), (1.88, -.30, z)], .013, 8, "Veil_Battery", (.7, .6, .42))
tube(ct, [(-1.62, -.30, 1.98), (.02, -.30, 1.98)], .013, 8, "Veil_Battery", (.7, .6, .42))
for a, b in ((-3.22, -1.62), (.02, 1.88)):
    n = round((b-a)/.11)
    for i in range(1, n): x = a+(b-a)*i/n; tube(ct, [(x, -.30, 1.36), (x, -.30, 1.98)], .006, 6, "Veil_Battery", (.66, .58, .42), cap=False)
# весы, штемпели, звонок, стопки, верёвка
sc = geo("Post_Small")
def scales(c):
    c = Vector(c); block(sc, (.34, .20, .06), "Veil_Rust", (.34, .44, .40), R, M=Matrix.Translation(c), bev=.014, step=.1, amp=0); tube(sc, [c+Vector((0, 0, .05)), c+Vector((0, 0, .27))], [.035, .02], 10, "Veil_Rust", (.34, .44, .40))
    tube(sc, [c+Vector((-.22, 0, .235)), c+Vector((0, 0, .27)), c+Vector((.22, 0, .305))], .010, 7, "Veil_Battery", (.72, .62, .44))
    for s, z in ((-1, .235), (1, .305)): p = c+Vector((s*.22, 0, z)); lathe(sc, [(0, .035), (.03, .034), (.085, .048), (.095, .056), (.088, .054), (0, .040)], 16, p, "Veil_Battery", (.76, .66, .46)); tube(sc, [p, p+Vector((0, 0, .036))], .008, 6, "Veil_Battery", (.7, .6, .4))
    gauge(sc, c+Vector((0, -.045, .17)), (0, -1, 0), (0, 0, 1), .055, "Veil_Rust")
    for i, r in enumerate((.022, .018, .014, .011)): lathe(sc, [(0, 0), (r, 0), (r, r*1.6), (r*.4, r*1.8), (r*.4, r*2.2), (r*.62, r*2.5), (0, r*2.7)], 10, c+Vector((.24+i*.05, -.07, 0)), "Veil_Battery", (.7, .6, .42))
scales((-2.5, -.28, 1.03))
for i, x in enumerate((-.95, -.86, -.78)): p = (x, -.16+.03*(i % 2), 1.03); lathe(sc, [(0, 0), (.026, 0), (.026, .022), (.012, .035), (.013, .06), (.021, .085), (.015, .105), (0, .110)], 10, p, "Veil_WoodDark", (.8, .5, .36))
box(sc, -.72, -.54, -.24, -.12, 1.03, 1.052, "Veil_Crow", (.7, .7, .9), R, bev=.005); lathe(sc, [(0, 0), (.05, 0), (.05, .008), (.045, .022), (.03, .036), (.008, .042), (.008, .052), (0, .054)], 16, (-1.25, -.44, 1.03), "Veil_Battery", (.8, .7, .5))
def letters(G, x, y, z, n, yaw=0, w=.17, d=.115):
    for i in range(n):
        t = R.choice([(.92, .86, .70), (.86, .78, .60), (.80, .74, .62), (.95, .92, .82)]); block(G, (w*R.uniform(.88, 1.08), d*R.uniform(.9, 1.05), .0035), "Veil_Paper", t, R, M=Matrix.Translation((x+R.uniform(-.012, .012), y+R.uniform(-.01, .01), z+i*.0037)) @ Matrix.Rotation(yaw+R.uniform(-.14, .14), 4, "Z"), bev=.001, amp=0, step=.3)
letters(sc, .55, -.14, 1.03, 14, .2); letters(sc, .85, -.18, 1.03, 6, -.4); letters(sc, 1.35, -.42, 1.03, 3, .9)
def parcel(G, x, y, z, s, yaw, t=(.72, .60, .44)):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, "Z"); block(G, s, "Veil_Paper", mul(t, R.uniform(.88, 1.06)), R, M=M, bev=.012, amp=.004, step=.12)
    for a in (0, 1):
        q = [(s[0]/2+.002, 0, 0), (s[0]/2+.002, 0, s[2]+.002), (-s[0]/2-.002, 0, s[2]+.002), (-s[0]/2-.002, 0, 0)] if a else [(0, s[1]/2+.002, 0), (0, s[1]/2+.002, s[2]+.002), (0, -s[1]/2-.002, s[2]+.002), (0, -s[1]/2-.002, 0)]
        tube(G, [M @ Vector(p) for p in q], .0035, 5, "Veil_Cord", (.8, .7, .5), cap=False)
    block(G, (s[0]*.42, .001+s[1]*.4, .001), "Veil_Paper", (.95, .92, .82), R, M=M @ Matrix.Translation((s[0]*.2, -s[1]*.18, s[2]+.001)), bev=.0004, amp=0)
# посылки у правой стены на стеллаже
rk = geo("Post_Rack"); k0 = len(rk.v)
rack(rk, 0, 1.9, -.25, .25, 2.05, [.22, .78, 1.34, 1.90], R, "Veil_Wood", (.62, .50, .38))
for z in (.22, .78, 1.34, 1.90):
    x = .16
    while x < 1.7:
        s = (R.uniform(.20, .40), R.uniform(.20, .34), R.uniform(.12, .34)); 
        if R.random() < .84: parcel(rk, x+s[0]/2, R.uniform(-.03, .03), z, s, R.uniform(-.16, .16)); 
        x += s[0]+R.uniform(.04, .12)
M = Matrix.Translation((X1-.27, .75, 0)) @ Matrix.Rotation(math.pi/2, 4, "Z")
for i in range(k0, len(rk.v)): rk.v[i] = tuple(M @ Vector(rk.v[i]))
solid(X1-.53, X1, .75, 2.65, 0, 2.05, "rack")
# мешки
def sack(G, x, y, s, yaw=0):
    pr = [(0, 0), (.24, .0), (.30, .06), (.31, .22), (.27, .42), (.18, .56), (.075, .64), (.06, .67), (.10, .74), (.05, .76), (0, .74)]; V = []; n = 18
    for r, z in pr:
        for i in range(n): a = 2*math.pi*i/n+yaw; q = r*(1+.09*math.sin(a*3+z*7)+.05*math.sin(a*7+z*13)); V.append((x+math.cos(a)*q*s*1.1, y+math.sin(a)*q*s*.85, z*s+.012*math.sin(a*4)*(z > .1)))
    G.add(V, [(k*n+i, k*n+(i+1) % n, (k+1)*n+(i+1) % n, (k+1)*n+i) for k in range(len(pr)-1) for i in range(n)], "Veil_Burlap", tint=(.80, .72, .58)); tube(G, [(x+math.cos(a)*.07*s*1.1, y+math.sin(a)*.07*s, .655*s) for a in np.linspace(0, 6.28, 14)], .010, 6, "Veil_Cord", (.7, .6, .42), closed=True)
sack(sc, 2.75, -1.35, .95); sack(sc, 2.45, -1.95, .80, 1); solid(2.2, 3.2, -2.3, -1.0, 0, .7, "sacks")
# абонентские ящики слева
bx = geo("Post_Boxes"); box(bx, X0, X0+.24, -2.35, -.75, .72, 1.98, "Veil_WoodDark", (.76, .62, .48), R, bev=.012, step=.3)
for i in range(4):
    for k in range(5):
        y, z = -2.31+i*.39, .76+k*.24; box(bx, X0+.235, X0+.252, y, y+.37, z, z+.22, "Veil_Rust", mul((.44, .52, .46), R.uniform(.9, 1.08)), R, bev=.007, step=.3); box(bx, X0+.25, X0+.255, y+.09, y+.28, z+.12, z+.165, "Veil_Battery", (.72, .62, .42), R, bev=.002); tube(bx, [(X0+.25, y+.185, z+.06), (X0+.262, y+.185, z+.06)], .012, 8, "Veil_Battery", (.7, .6, .4))
solid(X0, X0+.26, -2.35, -.75, .6, 2, "boxes")
# скамья для ожидания, доска
bn = geo("Post_Bench"); box(bn, 1.25, 2.1, -2.80, -2.42, .42, .46, "Veil_Wood", (.66, .52, .38), R, bev=.012, step=.25)
for x in (1.36, 1.99): box(bn, x-.025, x+.025, -2.77, -2.45, 0, .42, "Veil_Wood", (.58, .46, .34), R, bev=.008)
solid(1.25, 2.1, -2.8, -2.42, 0, .46, "bench")
nb = geo("Post_Notice"); box(nb, X1-.035, X1-.005, -2.7, -1.2, 1.25, 2.15, "Veil_WoodDark", (.76, .62, .48), R, bev=.01, step=.3)

# ---- сортировочная стена -----------------------------------------------------------
def pigeon(G, x0, x1, cols, z0, z1, rows, tint, letters_=True, back=True):
    y0, y1 = 2.50, 2.88
    if back: box(G, x0, x1, y1-.012, y1, z0, z1, "Veil_WoodDark", mul(tint, .62), R, bev=.002, step=.4)
    for i in range(cols+1): x = x0+(x1-x0)*i/cols; box(G, max(x0, x-.010), min(x1, x+.010), y0, y1, z0, z1, "Veil_Wood", mul(tint, R.uniform(.92, 1.05)), R, bev=.004, step=.3)
    for k in range(rows+1): z = z0+(z1-z0)*k/rows; box(G, x0, x1, y0, y1, max(z0, z-.009), min(z1, z+.009), "Veil_Wood", mul(tint, R.uniform(.92, 1.05)), R, bev=.004, step=.3)
    if letters_:
        for i in range(cols):
            for k in range(rows):
                if R.random() < .42: continue
                x = x0+(x1-x0)*(i+.5)/cols; z = z0+(z1-z0)*k/rows+.012; w = (x1-x0)/cols
                if R.random() < .5: letters(G, x, 2.63, z, R.randint(2, 11), 0, w*.72, .18)
                else:
                    for j in range(R.randint(2, 6)): block(G, (.0035, .19, .115), "Veil_Paper", R.choice([(.92, .86, .70), (.84, .76, .6), (.94, .9, .8)]), R, M=Matrix.Translation((x-w*.36+j*.011, 2.64, z)) @ Matrix.Rotation(.18+R.uniform(-.05, .05), 4, "Y"), bev=.001, amp=0)
TW = (.72, .56, .40)
sw = geo("Post_Sorting")
for a, b, n in ((-3.24, -1.14, 5), (1.04, 2.66, 4)):
    box(sw, a, b, 2.44, 2.88, 0, .88, "Veil_Wood", mul(TW, .86), R, bev=.012, step=.3); box(sw, a-.01, b+.01, 2.36, 2.88, .88, .92, "Veil_Wood", TW, R, bev=.010, step=.3); pigeon(sw, a, b, n, 1.06, 2.36, 6, TW)
    for i in range(n): x = a+(b-a)*i/n; box(sw, x+.02, x+(b-a)/n-.02, 2.425, 2.442, .08, .82, "Veil_Wood", mul(TW, R.uniform(.9, 1.04)), R, bev=.012, step=.25)
    box(sw, a-.03, b+.03, 2.42, 2.88, 2.36, 2.42, "Veil_WoodDark", (.74, .60, .46), R, bev=.014, step=.4); solid(a, b, 2.38, 2.9, 0, 2.4, "sorting")
em = geo("Post_Empty"); box(em, -1.10, 1.0, 2.888, 2.905, 0, 2.38, "Veil_Plaster", (1.0, .95, .84), R, bev=.002, step=.3)
for x in (-.95, .85): tube(em, [(x, 2.89, 2.2), (x, 2.85, 2.2)], .008, 6, "Veil_Oxide", (.7, .5, .4))
solid(-1.14, 1.04, 2.42, 2.95, 0, 2.4, "bay")
se = geo("I_SortSection", (-.05, 2.44, 0)); SX0, SX1 = -1.09, .99; cw = (SX1-SX0)/4
box(se, SX0, SX1, 2.46, 2.88, 0, .90, "Veil_Wood", mul(TW, .9), R, bev=.012, step=.25); box(se, SX0-.01, SX1+.01, 2.30, 2.88, .90, .94, "Veil_Wood", mul(TW, 1.1), R, bev=.010, step=.25)
for i in range(4): x = SX0+i*cw; box(se, x+.02, x+cw-.02, 2.44, 2.462, .08, .84, "Veil_Wood", mul(TW, R.uniform(.96, 1.08)), R, bev=.012, step=.2)
for x in (SX0, SX1-.03): box(se, x, x+.03, 2.42, 2.88, .94, 2.36, "Veil_Wood", TW, R, bev=.006, step=.3)
for z in (.94, 1.215, 1.49): box(se, SX0, SX1, 2.42, 2.88, z-.008, z+.012, "Veil_Wood", TW, R, bev=.004, step=.3)
for i in range(1, 4): x = SX0+i*cw; box(se, x-.012, x+.012, 2.42, 2.88, .94, 1.49, "Veil_Wood", TW, R, bev=.004, step=.3)
box(se, SX0, SX1, 2.87, 2.885, .9, 2.36, "Veil_WoodDark", mul(TW, .6), R, bev=.002, step=.4); pigeon(se, SX0+.03, SX1-.03, 6, 1.50, 2.36, 4, TW, back=False); box(se, SX0-.03, SX1+.03, 2.40, 2.88, 2.36, 2.42, "Veil_WoodDark", (.80, .64, .48), R, bev=.014, step=.4)
lb = geo("D_PostLabels", (-.05, 2.44, 0)); lb.decal = True
for n in range(8):              # лотки: 0–3 нижний ряд, 4–7 верхний
    i, k = n % 4, n//4; a, z = SX0+i*cw+.016, .955+k*.275; g = geo(f"N_Tray{n}", (a+cw/2-.016, 2.43, z)); w = cw-.032; h = .235; t = mul(TW, R.uniform(.98, 1.14))
    box(g, a, a+w, 2.415, 2.437, z, z+h, "Veil_Wood", t, R, bev=.008, step=.15)
    for u0, u1, v0, v1 in ((a+.006, a+.018, 2.437, 2.82), (a+w-.018, a+w-.006, 2.437, 2.82), (a+.006, a+w-.006, 2.808, 2.82)): box(g, u0, u1, v0, v1, z+.012, z+h*.62, "Veil_Wood", mul(t, .84), R, bev=.002, step=.2)
    box(g, a+.006, a+w-.006, 2.437, 2.82, z+.004, z+.014, "Veil_Wood", mul(t, .74), R, bev=.002, step=.2)
    c = a+w/2; tube(g, [(c-.05, 2.416, z+.065), (c-.045, 2.385, z+.055), (c+.045, 2.385, z+.055), (c+.05, 2.416, z+.065)], .0075, 7, "Veil_Battery", (.78, .68, .46), cap=False)
    g2 = geo(f"D_PostLabel{n}", g.origin); g2.decal = True; plane(g2, (c, 2.4125, z+.150), (1, 0, 0), (0, 0, 1), .27, .082, "Decal_PostLabels"); r, q = n//2, n % 2; g2.uv = [[(q*.5+u*.5, 1-(r+1)*.25+v*.25) for u, v in f] for f in g2.uv]
GEO.remove(lb)
# письмо «Доставить при возвращении» и журнал — в нужном лотке (7)
g = geo("I_PostLetter", (.72, 2.62, 1.25)); block(g, (.20, .135, .004), "Veil_Paper", (.94, .87, .70), R, M=Matrix.Translation((.72, 2.62, 1.262)) @ Matrix.Rotation(.12, 4, "Z"), bev=.001, amp=0)
g = geo("I_Register", (.72, 2.60, 1.24)); block(g, (.30, .235, .026), "Veil_Linen", (.36, .42, .50), R, M=Matrix.Translation((.735, 2.62, 1.246)), bev=.004, amp=.001, step=.1); block(g, (.292, .226, .018), "Veil_Paper", (.9, .85, .72), R, M=Matrix.Translation((.739, 2.62, 1.250)), bev=.001, amp=0)

# ---- стол Мары: кружка, стул, шаль ------------------------------------------------------
dk = geo("Post_Desk"); box(dk, -3.22, -2.52, .55, 1.95, .72, .755, "Veil_Wood", (.70, .55, .40), R, bev=.012, step=.25)
for x in (-3.17, -2.57):
    for y in (.60, 1.90): box(dk, x-.028, x+.028, y-.028, y+.028, 0, .72, "Veil_Wood", (.62, .48, .35), R, bev=.008, step=.4)
box(dk, -3.18, -2.56, .59, 1.91, .62, .72, "Veil_Wood", (.64, .50, .36), R, bev=.006, step=.3); solid(-3.25, -2.5, .52, 1.98, 0, .76, "desk")
letters(dk, -2.78, .82, .755, 9, 1.4); box(dk, -3.05, -2.75, 1.35, 1.75, .755, .785, "Veil_Linen", (.40, .46, .42), R, bev=.004)
mg = geo("Post_Mug"); c = Vector((-2.68, 1.18, .755)); lathe(mg, [(0, 0), (.036, 0), (.040, .006), (.040, .088), (.043, .092), (.037, .092), (.035, .012), (0, .010)], 16, c, "Veil_Enamel", (.90, .90, .84)); tube(mg, spline([c+Vector((.038, 0, .074)), c+Vector((.066, 0, .070)), c+Vector((.068, 0, .036)), c+Vector((.038, 0, .024))], 4), .0055, 6, "Veil_Enamel", (.9, .9, .84), cap=False)
def chair2(G, x, y, yaw):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(yaw, 4, "Z"); P = lambda a, b, c: tuple(M @ Vector((a, b, c)))
    for a in (-.19, .19): beam(G, P(a, -.18, 0), P(a, -.18, .45), .035, .035, "Veil_Wood", (.62, .48, .34), R, up=(0, 1, 0)); beam(G, P(a, .19, 0), P(a*.96, .25, .92), .035, .035, "Veil_Wood", (.62, .48, .34), R, up=(0, 1, 0))
    block(G, (.44, .42, .028), "Veil_Wood", (.70, .55, .40), R, M=M @ Matrix.Translation((0, 0, .45)), bev=.012, step=.12, amp=.001)
    for z in (.62, .82): block(G, (.38, .018, .07), "Veil_Wood", (.68, .53, .38), R, M=M @ Matrix.Translation((0, .215+(z-.45)*.13, z)), bev=.007, step=.12, amp=.001)
    # шаль
    n = 12; V = [P(-.20+.40*i/n, .245+.03*math.sin(i*1.7)+s*(.035+.02*k), .93-k*.11) for s in (-1, 1) for k in range(5) for i in range(n+1)]
    F = [(q*(n+1)*5+k*(n+1)+i, q*(n+1)*5+k*(n+1)+i+1, q*(n+1)*5+(k+1)*(n+1)+i+1, q*(n+1)*5+(k+1)*(n+1)+i) for q in (0, 1) for k in range(4) for i in range(n)]+[(i, i+1, 5*(n+1)+i+1, 5*(n+1)+i) for i in range(n)]
    G.add(V, F+[f[::-1] for f in F], "Veil_Linen", tint=(.50, .42, .52)); solid(x-.2, x+.2, y-.2, y+.2, 0, .46, "chair")
chair2(dk, -2.12, 1.25, -1.45)
# лампы под потолком
L = geo("Post_Lamps"); PT = []
def pendant(x, y, on=True):
    tube(L, [(x, y, H), (x, y, 2.28)], .006, 5, "Veil_Crow", (.7, .7, .7), cap=False); tube(L, [(x, y, 2.30), (x, y, 2.24), (x, y, 2.16)], [.03, .05, .165], 18, "Veil_Rust", (.30, .46, .38), cap=False); tube(L, [(x, y, 2.162), (x, y, 2.232)], [.158, .045], 18, "Veil_Enamel", (1, .96, .84), cap=False)
    bulb(L, (x, y, 2.175), .034) if on else None
    if on: PT.append(("P_Post", (x, y, 2.08)))
pendant(-.1, -1.65); pendant(-.05, 1.25)
def sheet(name, c, ux, uy, w, h): g = geo("D_"+name); g.decal = True; plane(g, c, ux, uy, w, h, "Decal_"+name)
sheet("PostNotice", (X1-.037, -2.25, 1.72), (0, -1, 0), (0, 0, 1), .50, .70); sheet("PostRules", (X1-.037, -1.58, 1.74), (0, -1, 0), (0, 0, 1), .46, .62)
sheet("PostLind", (X0+.2565, -1.725, 1.383), (0, 1, 0), (0, 0, 1), .185, .042)

# ---- уличные створки: сосновая доска, стекло, латунь ------------------------------------------
for sg, nm in ((-1, "L"), (1, "R")):
    X, Y, w, h = sg*.895, -3.70, .885, 2.30; g = geo("N_PostDoor"+nm, (X, Y, .02))
    def B(u0, u1, z0, z1, t0, t1, m, c, bev=.007): a, b = sorted((X-sg*u0, X-sg*u1)); box(g, a, b, Y+t0, Y+t1, .02+z0, .02+z1, m, c, R, bev=bev, step=.3)
    for u0, u1, z0, z1 in ((0, .12, 0, h), (w-.12, w, 0, h), (.12, w-.12, h-.13, h), (.12, w-.12, 1.08, 1.18)): B(u0, u1, z0, z1, -.025, .025, "Veil_WoodDark", (.92, .78, .62))
    for i in range(5): t = (w-.24)/5; B(.12+i*t, .12+(i+1)*t-.004, .12, 1.08, -.014, .014, "Veil_Wood", mul((.62, .48, .36), R.uniform(.92, 1.07)), .005)
    B(.12, w-.12, 0, .12, -.025, .025, "Veil_WoodDark", (.8, .68, .54)); a, b = sorted((X-sg*.12, X-sg*(w-.12))); g.add([(a, Y, 1.2), (b, Y, 1.2), (b, Y, h-.11), (a, Y, h-.11)], [(0, 1, 2, 3)], "Veil_Glass", tint=(.62, .66, .64), smooth=False)
    for s in (-1, 1): c = Vector((X-sg*(w-.06), Y, 1.05)); tube(g, [c+Vector((0, s*.02, -.09)), c+Vector((0, s*.06, -.08)), c+Vector((0, s*.06, .08)), c+Vector((0, s*.02, .09))], .010, 8, "Veil_Battery", (.8, .7, .5), cap=False)
    if sg > 0: B(.36, .64, .84, .92, -.032, -.022, "Veil_Battery", (.78, .68, .46)); B(.39, .61, .865, .895, -.036, -.031, "Veil_Crow", (.5, .5, .5), .002)

for g in GEO:                   # пол дома на 20 см выше площади
    g.v = [(x, y, z+FL) for x, y, z in g.v]; g.origin = g.origin+Vector((0, 0, FL))
for s in SOLID: s["c"][2] += FL
coll = bpy.context.scene.collection; pairs = [(g, finish(g, coll)) for g in GEO]; print("geo", round(time.time()-T0, 1), sum(g.tris() for g in GEO))
gh = [p for p in pairs if p[0].name.startswith(("I_", "N_"))]; rest = [p for p in pairs if p not in gh]; bake(rest, rays=14, dist=1.0); bake(gh, occluders=gh, rays=14, dist=.5)
es = [empty(f"{n}_{i}", (p[0], p[1], p[2]+FL), coll) for i, (n, p) in enumerate(PT)]
export(EXPORT+"Post.fbx", [o for _, o in pairs]+es); json.dump(SOLID, open(EXPORT+"Post.json", "w")); bpy.ops.wm.save_as_mainfile(filepath=HERE+"post.blend", compress=True); print("done", round(time.time()-T0, 1))
