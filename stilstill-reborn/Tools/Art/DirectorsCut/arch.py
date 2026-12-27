# Архитектурные помощники поверх cape_lib: стены с проёмами, трубы, вентили, шкафы.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cape_lib import *
TILES.update(Veil_Plaster=.36, Veil_Brick=.5, Veil_Tile=.8, Veil_Rust=.7, Veil_Coat=1, Veil_Roof=.5, Veil_Cobbles=.4)
SOLID = []          # коллайдеры: центр и размер


def solid(x0, x1, y0, y1, z0, z1, tag=""):
    SOLID.append(dict(tag=tag, c=[(x0+x1)/2, (y0+y1)/2, (z0+z1)/2], s=[abs(x1-x0), abs(y1-y0), abs(z1-z0)]))


def cuts(a, b, step, must):
    pts = sorted({round(v, 4) for v in [a, b, *must] if a-1e-6 <= v <= b+1e-6})
    out = [pts[0]]
    for p, q in zip(pts, pts[1:]):
        n = max(1, math.ceil((q-p)/step-1e-6))
        out += [p+(q-p)*i/n for i in range(1, n+1)]
    return out


def wall(G, axis, u0, u1, v0, v1, z0, z1, holes=(), sides=(None, None), step=.42, collide=True, lines=(), top=True, ends=(True, True)):
    """Стена вдоль axis ('x'|'y'); толщина v0..v1. holes: (u0,u1,z0,z1). sides: (материал, функция_цвета) для грани v0 и v1."""
    U = cuts(u0, u1, step, [h for o in holes for h in o[:2]]); Zc = cuts(z0, z1, step, [h for o in holes for h in o[2:]]+list(lines))
    def full(i, k):
        if not (0 <= i < len(U)-1 and 0 <= k < len(Zc)-1): return False
        u, z = (U[i]+U[i+1])/2, (Zc[k]+Zc[k+1])/2
        return not any(a < u < b and c < z < d for a, b, c, d in holes)
    P = (lambda u, v, z: (u, v, z)) if axis == "x" else (lambda u, v, z: (v, u, z))
    flip = axis == "y"
    def quad(p, mat, fn, ref):
        q = [P(*a) for a in p]
        if flip: q = q[::-1]
        G.add(q, [(0, 1, 2, 3)], mat, cols=[[(*fn(*c, ref), 1.0) for c in q]], smooth=False)
    for i in range(len(U)-1):
        for k in range(len(Zc)-1):
            if not full(i, k): continue
            a, b, c, d = U[i], U[i+1], Zc[k], Zc[k+1]
            m, f = sides[0]; quad([(a, v0, c), (b, v0, c), (b, v0, d), (a, v0, d)], m, f, 0)
            m, f = sides[1]; quad([(b, v1, c), (a, v1, c), (a, v1, d), (b, v1, d)], m, f, 1)
            m, f = sides[0]
            if not full(i-1, k) and (i > 0 or ends[0]): quad([(a, v1, c), (a, v0, c), (a, v0, d), (a, v1, d)], m, f, 2)
            if not full(i+1, k) and (i < len(U)-2 or ends[1]): quad([(b, v0, c), (b, v1, c), (b, v1, d), (b, v0, d)], m, f, 2)
            if not full(i, k-1) and k > 0: quad([(a, v1, c), (b, v1, c), (b, v0, c), (a, v0, c)], m, f, 2)
            if not full(i, k+1) and (k < len(Zc)-2 or top): quad([(a, v0, d), (b, v0, d), (b, v1, d), (a, v1, d)], m, f, 2)
    if collide:
        hs = sorted(holes, key=lambda h: h[0]); at = u0
        def s(a, b, c, d):
            if b-a > .01 and d-c > .01:
                solid(*( (a, b, v0, v1) if axis == "x" else (v0, v1, a, b)), c, d, "wall")
        for a, b, c, d in hs:
            s(at, a, z0, z1); s(a, b, z0, c); s(a, b, d, z1); at = b
        s(at, u1, z0, z1)


def floor(G, x0, x1, y0, y1, z, mat, fn, step=.5, up=True):
    X, Y = cuts(x0, x1, step, []), cuts(y0, y1, step, [])
    V, F, C = [], [], []
    for y in Y:
        for x in X: V.append((x, y, z))
    n = len(X)
    for j in range(len(Y)-1):
        for i in range(n-1):
            f = [j*n+i, j*n+i+1, (j+1)*n+i+1, (j+1)*n+i]
            F.append(tuple(f if up else f[::-1]))
    G.add(V, F, mat, cols=[[(*fn(*V[i]), 1.0) for i in f] for f in F], smooth=False)


def box(G, x0, x1, y0, y1, z0, z1, mat, tint, rng, **k):
    k.setdefault("bev", .010); k.setdefault("amp", 0); k.setdefault("step", .45); k.setdefault("wear", .16)
    block(G, (x1-x0, y1-y0, z1-z0), mat, tint, rng, M=Matrix.Translation(((x0+x1)/2, (y0+y1)/2, z0)), **k)


def pipe(G, pts, r, mat, tint, rng, sides=10, elbow=.14, flanges=0):
    """Труба с гнутыми углами и фланцами через flanges метров."""
    P = [Vector(p) for p in pts]; out = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]):
        e = min(elbow+r, (b-a).length*.45, (c-b).length*.45); u, v = (a-b).normalized(), (c-b).normalized()
        for t in (0, .25, .5, .75, 1):
            p = b+u*e; q = b+v*e; out.append((p*(1-t)**2)+(b*2*t*(1-t))+(q*t*t))
    out.append(P[-1])
    tube(G, out, r, sides, mat, tint, vscale=1)
    for a, b in zip(P, P[1:]):
        L = (b-a).length; d = (b-a).normalized()
        n = int(L//flanges) if flanges else 0
        for i in range(n):
            p = a+d*L*(i+.5)/n
            for s in (-.016, .016): tube(G, [p+d*(s-.011), p+d*(s+.011)], r*1.55, sides+2, mat, mul(tint, .82))
            q = d.orthogonal().normalized(); w = d.cross(q)
            for j in range(6):
                t = j*math.pi/3; o = (q*math.cos(t)+w*math.sin(t))*r*1.32
                tube(G, [p+o-d*.034, p+o+d*.034], r*.12, 5, "Veil_Oxide", (.6, .55, .5))


def wheel(G, c, n, R, mat, tint, spokes=5, t=.014):
    """Маховик: обод, спицы, ступица. n — ось."""
    c, n = Vector(c), Vector(n).normalized(); a = n.orthogonal().normalized(); b = n.cross(a)
    tube(G, [c+(a*math.cos(2*math.pi*i/28)+b*math.sin(2*math.pi*i/28))*R for i in range(28)], t, 7, mat, tint, closed=True)
    for i in range(spokes):
        d = a*math.cos(2*math.pi*i/spokes)+b*math.sin(2*math.pi*i/spokes)
        tube(G, [c+d*.02-n*.018, c+d*R*.5-n*.012, c+d*R], [t*.95, t*.72, t*.72], 6, mat, tint, cap=False)
    tube(G, [c-n*.045, c+n*.022], .034, 10, mat, mul(tint, .85)); tube(G, [c+n*.02, c+n*.036], .015, 6, "Veil_Metal", (.7, .7, .7))


def gauge(G, c, n, up, r, mat="Veil_Crow"):
    c, n, up = Vector(c), Vector(n).normalized(), Vector(up); s = up.cross(n).normalized()
    tube(G, [c-n*.05, c], r, 18, mat, (.8, .78, .74)); ring = [c+n*.004+(s*math.cos(a)+up*math.sin(a))*r*.94 for a in [2*math.pi*i/22 for i in range(22)]]
    tube(G, ring, r*.10, 6, "Veil_Battery", (.7, .66, .55), closed=True)


def bulb(G, c, r=.035):
    lathe(G, [(0, -r*1.25), (r*.72, -r*.9), (r, 0), (r*.8, r*.7), (r*.35, r*1.5)], 10, c, "Veil_LampGlow", (1, 1, 1))


def cage_lamp(G, c, down=(0, 0, -1)):
    """Плафон под решёткой, выдаёт точку света."""
    c, d = Vector(c), Vector(down).normalized(); a = d.orthogonal().normalized(); b = d.cross(a)
    tube(G, [c, c+d*.05], .075, 14, "Veil_Rust", (.55, .6, .58)); 
    tube(G, [c+d*.05, c+d*.09, c+d*.16, c+d*.185], [.055, .060, .048, .02], 12, "Veil_LampGlow", (1, 1, 1))
    for i in range(6):
        t = i*math.pi/3; o = a*math.cos(t)+b*math.sin(t)
        tube(G, [c+d*.045+o*.074, c+d*.13+o*.076, c+d*.19+o*.045, c+d*.205], .0045, 4, "Veil_Crow", (.8, .8, .8), cap=False)
    tube(G, [c+d*.115+(a*math.cos(i*math.pi/8)+b*math.sin(i*math.pi/8))*.077 for i in range(16)], .0045, 4, "Veil_Crow", (.8, .8, .8), closed=True)


def rack(G, x0, x1, y0, y1, h, shelves, rng, mat="Veil_Rust", tint=(.62, .68, .66)):
    for x in (x0+.02, x1-.02):
        for y in (y0+.02, y1-.02): box(G, x-.02, x+.02, y-.02, y+.02, 0, h, mat, tint, rng, bev=.004, step=.9)
    for z in shelves:
        box(G, x0, x1, y0, y1, z-.018, z, mat, tint, rng, bev=.005, step=.4)
        for y in (y0, y1-.014): box(G, x0, x1, y, y+.014, z-.045, z-.015, mat, mul(tint, .9), rng, bev=.003, step=.8)


def boxes(G, x0, x1, y0, y1, z, rng, hmax=.32, fill=.86, front=-1):
    """Архивные коробки и папки в ряд: каждая немного своя."""
    x = x0+rng.uniform(.02, .06)
    while x < x1-.1:
        if rng.random() > fill: x += rng.uniform(.12, .3); continue
        if rng.random() < .55:
            w = min(rng.uniform(.24, .36), x1-x-.02); h = rng.uniform(.62, .95)*hmax
            if w < .14: break
            t = rng.choice([(.78, .68, .52), (.70, .62, .50), (.62, .60, .54), (.84, .76, .62)])
            d = rng.uniform(.0, .05); M = Matrix.Translation((x+w/2, (y0+y1)/2+front*(-d), z)) @ Matrix.Rotation(rng.uniform(-.04, .04), 4, "Z")
            block(G, (w-.012, (y1-y0)*.86, h), "Veil_Linen", t, rng, M=M, bev=.006, amp=.002, step=.3)
            block(G, (w-.004, (y1-y0)*.87, .05), "Veil_Linen", mul(t, .9), rng, M=M @ Matrix.Translation((0, 0, h-.045)), bev=.005, amp=.001, step=.3)
            block(G, (.09, .004, .06), "Veil_Paper", (.9, .86, .76), rng, M=M @ Matrix.Translation((0, front*(y1-y0)*.435, h*.35)), bev=.001, amp=0, step=.2)
            x += w
        else:
            for _ in range(rng.randint(3, 7)):
                w = rng.uniform(.018, .045); h = rng.uniform(.68, .92)*hmax
                if x+w > x1-.02: break
                t = rng.choice([(.52, .36, .30), (.36, .42, .40), (.68, .60, .46), (.42, .38, .34), (.56, .52, .44)])
                block(G, (w-.002, (y1-y0)*.72, h), "Veil_Linen", t, rng, M=Matrix.Translation((x+w/2, (y0+y1)/2, z)) @ Matrix.Rotation(rng.uniform(-.05, .05), 4, "Y"), bev=.003, amp=.001, step=.3)
                x += w
        x += rng.uniform(.005, .03)
