# Общие помощники для cape_build.py: сборка сеток, фаски, AO лучами, экспорт.
import bpy, math, random, json, os
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

HERE = "D:/verit/stilstill-reborn/Tools/Art/DirectorsCut/"
EXPORT = HERE + "Export/"
REVIEW = HERE + "Review/"

# Повторов на метр в материалах Unity (0 -> шейдер берёт UV модели).
TILES = dict(Veil_Wood=.64, Veil_WoodDark=.55, Veil_Boards=.53, Veil_Bark=0, Veil_Metal=.9, Veil_Oxide=1.0,
             Veil_Enamel=.92, Veil_Crow=0, Veil_Glass=.55, Veil_Lamplight=.54, Veil_LampGlow=0, Veil_Paper=0,
             Veil_Linen=.82, Veil_Burlap=0, Veil_Cord=2.0, Veil_Stone=.46, Veil_Concrete=.48, Veil_Ground=0,
             Veil_Straw=0, Veil_Battery=1.0)
ABSOLUTE = ("Veil_Ground", "Veil_Straw")      # цвет задаётся вершиной целиком, не множителем
BOARD = 1/.53/8                               # ряд доски в фактуре Veil_Boards, м


def ss(a, b, x):
    if a == b: return float(x >= a)
    t = min(1, max(0, (x-a)/(b-a)))
    return t*t*(3-2*t)


def lerp(a, b, t): return a+(b-a)*t
def mix(a, b, t): return tuple(lerp(p, q, t) for p, q in zip(a, b))
def hexc(s): s = s.lstrip('#'); return tuple(int(s[i:i+2], 16)/255 for i in (0, 2, 4))
def mul(c, k): return tuple(p*k for p in c)
def nz(x, y, z=0, f=1.0): return noise.noise(Vector((x*f+11.3, y*f-7.1, z*f+3.7)))


def spline(pts, sub=8, closed=False):
    """Catmull-Rom по точкам любой размерности."""
    P = [np.array(p, float) for p in pts]; n = len(P); out = []
    rng = range(n if closed else n-1)
    for i in rng:
        if closed: a, b, c, d = P[i-1], P[i], P[(i+1) % n], P[(i+2) % n]
        else: a, b, c, d = P[max(0, i-1)], P[i], P[i+1], P[min(n-1, i+2)]
        for s in range(sub):
            t = s/sub
            out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    if not closed: out.append(P[-1])
    return out


class Geo:
    """Накопитель сетки. Координаты мировые, пивот вычитается при сборке."""
    def __init__(s, name, origin=(0, 0, 0), sharp=48):
        s.name, s.origin, s.sharp = name, Vector(origin), sharp
        s.v, s.f, s.m, s.c, s.uv, s.sm, s.mats = [], [], [], [], [], [], []
        s.dirt = None; s.ao = 1.0; s.decal = False

    def mat(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)

    def add(s, verts, faces, mat, tint=(.85, .85, .85), cols=None, uvs=None, smooth=True):
        """cols: на каждую грань список rgba по углам; uvs: так же."""
        k = len(s.v); mi = s.mat(mat)
        s.v.extend((float(p[0]), float(p[1]), float(p[2])) for p in verts)
        for i, f in enumerate(faces):
            s.f.append(tuple(k+j for j in f)); s.m.append(mi); s.sm.append(smooth)
            s.c.append(cols[i] if cols else [(*tint, 1.0)]*len(f))
            s.uv.append(uvs[i] if uvs else None)

    def tris(s): return sum(len(f)-2 for f in s.f)


def axis_pts(L, b, step, lo=True, hi=True):
    b = min(b, L*.3); a0 = b if lo else 0; a1 = L-b if hi else L
    n = max(1, round((a1-a0)/step)); core = [a0+(a1-a0)*i/n for i in range(n+1)]
    return ([0] if lo else [])+core+([L] if hi else [])


def block(G, size, mat, tint, rng, M=None, fmap=None, step=.32, stepz=None, bev=.014, amp=.003, freq=2.6,
          chips=0, chipr=(.05, .14), faces="tbnsew", wear=.13, grain=None, jit=.05, warp=None, seed=None, uvk=1.15):
    """Скруглённый по рёбрам брусок/камень. size=(lx,ly,lz); локально x,y вокруг 0, z от 0 до lz.
    faces: t верх, b низ, n +y, s -y, e +x, w -x. M — матрица в мир. grain='x' -> UV вдоль волокна."""
    lx, ly, lz = size; low = "b" in faces
    X = axis_pts(lx, bev, step); Y = axis_pts(ly, bev, step); Z = axis_pts(lz, bev, stepz or step, low, True)
    nx, ny, nzz = len(X)-1, len(Y)-1, len(Z)-1
    idx = {}; verts = []; ext = []; loc = []
    sd = rng.random()*90 if seed is None else seed

    def V(i, j, k):
        key = (i, j, k)
        if key in idx: return idx[key]
        e = (i in (0, nx))+(j in (0, ny))+((k == nzz) or (low and k == 0))
        p = [X[i], Y[j], Z[k]]; loc.append(tuple(p))
        if e >= 2:
            pull = bev*(.293 if e == 2 else .423)
            if i == 0: p[0] += pull
            if i == nx: p[0] -= pull
            if j == 0: p[1] += pull
            if j == ny: p[1] -= pull
            if k == nzz: p[2] -= pull
            if low and k == 0: p[2] += pull
        idx[key] = len(verts); verts.append([p[0]-lx/2, p[1]-ly/2, p[2]]); ext.append(e)
        return idx[key]
    F = []; ax = []
    def grid(a, b, fn, flip, name):
        for i in range(a):
            for j in range(b):
                q = [fn(i, j), fn(i+1, j), fn(i+1, j+1), fn(i, j+1)]
                F.append(tuple(q[::-1] if flip else q)); ax.append(name)
    if "t" in faces: grid(nx, ny, lambda i, j: V(i, j, nzz), False, "z")
    if "b" in faces: grid(nx, ny, lambda i, j: V(i, j, 0), True, "z")
    if "s" in faces: grid(nx, nzz, lambda i, k: V(i, 0, k), False, "y")
    if "n" in faces: grid(nx, nzz, lambda i, k: V(i, ny, k), True, "y")
    if "e" in faces: grid(ny, nzz, lambda j, k: V(nx, j, k), False, "x")
    if "w" in faces: grid(ny, nzz, lambda j, k: V(0, j, k), True, "x")
    # сколы: плоскость срезает угол
    planes = []
    for _ in range(chips):
        cx, cy, cz = rng.choice((-1, 1)), rng.choice((-1, 1)), 1
        c = Vector((cx*lx/2, cy*ly/2, lz)); r = rng.uniform(*chipr)
        n = Vector((cx*rng.uniform(.25, 1), cy*rng.uniform(.25, 1), cz*rng.uniform(.35, 1))).normalized()
        planes.append((c-n*r*.62, n))
    M = M or Matrix()
    out = []
    for p in verts:
        q = Vector(p)
        for c, n in planes:
            h = (q-c).dot(n)
            if h > 0: q -= n*h
        if warp: q = Vector(warp(q))
        if amp:
            a = noise.noise_vector(Vector((q.x*freq+sd, q.y*freq-sd*.7, q.z*freq+sd*1.3)))
            q += Vector((a.x, a.y, a.z*.7))*amp
        if fmap:
            x, y = fmap(q.x/lx+.5, q.y/ly+.5); q.x, q.y = x, y
        out.append(M @ q)
    t = mul(tint, 1+rng.uniform(-jit, jit))
    cols = []; uvs = [] if grain else None
    ou, ov = rng.random(), rng.random()
    for f, a in zip(F, ax):
        cc = []
        for vi in f:
            w = 1.0 if ext[vi] >= 2 else (.25 if ext[vi] == 1 else 0)
            g = 1+wear*w*(.55+.45*math.sin(vi*2.39+sd))
            cc.append((t[0]*g, t[1]*g, t[2]*g, 1.0))
        cols.append(cc)
        if grain:
            uu = []
            for vi in f:
                x, y, z = loc[vi]
                L, s1, s2 = (x, y, z) if grain == "x" else (y, x, z) if grain == "y" else (z, x, y)
                u = {"x": (z if grain == "y" else y), "y": (z if grain == "x" else x), "z": (y if grain == "x" else x)}[a]
                uu.append((u*uvk+ou, L*uvk*.8+ov))
            uvs.append(uu)
    G.add(out, F, mat, cols=cols, uvs=uvs)


def frame(o, x, z=(0, 0, 1)):
    """Матрица: локальная ось X вдоль x, Z ближе к z, начало в o."""
    x = Vector(x).normalized(); z = Vector(z); y = z.cross(x).normalized(); z = x.cross(y).normalized()
    return Matrix.Translation(Vector(o)) @ Matrix((x, y, z)).transposed().to_4x4()


def beam(G, a, b, w, h, mat, tint, rng, up=(0, 0, 1), over=0, **k):
    """Брус от a до b; ось проходит по центру сечения."""
    a, b = Vector(a), Vector(b); d = b-a; L = d.length+2*over
    M = frame((a+b)/2, d, up) @ Matrix.Translation((0, 0, -h/2))
    k.setdefault("grain", "x" if mat == "Veil_Bark" else None)
    k.setdefault("step", .4); k.setdefault("bev", .010); k.setdefault("amp", .003)
    block(G, (L, w, h), mat, tint, rng, M=M, **k)


def tube(G, pts, r, sides, mat, tint, cap=True, closed=False, vscale=1.0, cols=None, squash=None):
    """Труба по точкам с переносом рамки. r — число или список."""
    P = [Vector(p) for p in pts]; n = len(P); R = r if hasattr(r, "__len__") else [r]*n
    ref = None; V = []
    T = []
    for i in range(n):
        a = P[i-1] if (i or closed) else P[0]; b = P[(i+1) % n] if (i < n-1 or closed) else P[-1]
        T.append((b-a).normalized() if (b-a).length > 1e-9 else Vector((0, 0, 1)))
    for i in range(n):
        t = T[i]
        if ref is None: ref = t.orthogonal().normalized()
        ref = (ref-t*ref.dot(t))
        ref = ref.normalized() if ref.length > 1e-6 else t.orthogonal().normalized()
        bi = t.cross(ref)
        for s in range(sides):
            a = 2*math.pi*s/sides
            V.append(P[i]+(ref*math.cos(a)+bi*math.sin(a)*(squash or 1))*R[i])
    F, uv, cc = [], [], []; L = 0; acc = [0]
    for i in range(1, n+1): acc.append(acc[-1]+(P[i % n]-P[i-1]).length)
    m = n if closed else n-1
    for i in range(m):
        i2 = (i+1) % n
        for s in range(sides):
            s2 = (s+1) % sides
            F.append((i*sides+s, i*sides+s2, i2*sides+s2, i2*sides+s))
            uv.append([(s/sides, acc[i]*vscale), ((s+1)/sides, acc[i]*vscale), ((s+1)/sides, acc[i+1]*vscale), (s/sides, acc[i+1]*vscale)])
            if cols: cc.append([(*cols[i], 1), (*cols[i], 1), (*cols[i2], 1), (*cols[i2], 1)])
    if cap and not closed:
        F.append(tuple(range(sides))[::-1]); uv.append([(.5+.3*math.cos(s), .3*math.sin(s)) for s in range(sides)])
        F.append(tuple((n-1)*sides+s for s in range(sides))); uv.append([(.5+.3*math.cos(s), .3*math.sin(s)) for s in range(sides)])
        if cols: cc.append([(*cols[0], 1)]*sides); cc.append([(*cols[-1], 1)]*sides)
    G.add(V, F, mat, tint=tint, cols=cc if cols else None, uvs=uv)


def lathe(G, prof, sides, c, mat, tint, cols=None, close=False):
    """Тело вращения вокруг Z. prof: (r,z) снизу вверх; r=0 схлопывается в точку."""
    V, ring = [], []
    for r, z in prof:
        if r < 1e-6: ring.append([len(V)]*sides); V.append((c[0], c[1], c[2]+z))
        else:
            ring.append(list(range(len(V), len(V)+sides)))
            V += [(c[0]+r*math.cos(2*math.pi*s/sides), c[1]+r*math.sin(2*math.pi*s/sides), c[2]+z) for s in range(sides)]
    F, cc = [], []; L = len(prof)
    for i in range(L if close else L-1):
        i2 = (i+1) % L
        for s in range(sides):
            q = [ring[i][s], ring[i][(s+1) % sides], ring[i2][(s+1) % sides], ring[i2][s]]
            k = [i, i, i2, i2]; f, kk = [], []
            for a, b in zip(q, k):
                if a not in f: f.append(a); kk.append(b)
            if len(f) > 2:
                F.append(tuple(f))
                if cols: cc.append([(*cols[b], 1) for b in kk])
    G.add(V, F, mat, tint=tint, cols=cc if cols else None)


def ribbon(G, pts, w, N, mat, dark, lip, h=.0022, wrap=None):
    """Процарапанная линия: тёмное дно и поднятые светлые кромки. pts на поверхности, N — нормаль."""
    P = [Vector(p) for p in pts]; N = Vector(N).normalized(); V = []; prof = [(-1, .0002), (-.55, h), (0, .0009), (.55, h), (1, .0002)]
    for i, p in enumerate(P):
        t = (P[min(i+1, len(P)-1)]-P[max(i-1, 0)]).normalized(); s = N.cross(t).normalized()
        e = .45 if i in (0, len(P)-1) else 1
        for a, b in prof:
            q = p+s*a*w*.5*e
            if wrap: q = wrap(q)
            V.append(q+N*b)
    F, C = [], []; k = [lip, lip, dark, lip, lip]
    for i in range(len(P)-1):
        for j in range(4):
            F.append((i*5+j+1, i*5+j, i*5+5+j, i*5+6+j))
            C.append([(*k[j+1], 1), (*k[j], 1), (*k[j], 1), (*k[j+1], 1)])
    # ориентация граней — наружу по N
    a, b, c = (V[i] for i in F[0][:3])
    if (b-a).cross(c-a).dot(N) < 0: F = [f[::-1] for f in F]; C = [c[::-1] for c in C]
    G.add(V, F, mat, cols=C)


def plane(G, c, ux, uy, w, h, mat, nu=1, nv=1, bend=None, tint=(1, 1, 1), two=False, thick=0):
    """Лист: ux — вправо для зрителя, uy — вверх. UV 0..1. bend(u,v)->смещение по нормали."""
    c, ux, uy = Vector(c), Vector(ux).normalized(), Vector(uy).normalized(); N = ux.cross(uy)
    V = [c+ux*(i/nu-.5)*w+uy*(j/nv-.5)*h+N*(bend(i/nu, j/nv) if bend else 0) for j in range(nv+1) for i in range(nu+1)]
    F, U = [], []
    for j in range(nv):
        for i in range(nu):
            k = j*(nu+1)+i; F.append((k, k+1, k+nu+2, k+nu+1))
            U.append([(i/nu, j/nv), ((i+1)/nu, j/nv), ((i+1)/nu, (j+1)/nv), (i/nu, (j+1)/nv)])
    G.add(V, F, mat, tint=tint, uvs=U)
    return N


# ------------------------------------------------------------------ сборка объектов
def ensure_mat(n):
    return bpy.data.materials.get(n) or bpy.data.materials.new(n)


def finish(G, coll):
    """Geo -> объект Blender: UV, гладкость, взвешенные нормали. Цвет пишется позже в bake()."""
    o = G.origin; me = bpy.data.meshes.new(G.name)
    me.from_pydata([(p[0]-o.x, p[1]-o.y, p[2]-o.z) for p in G.v], [], G.f)
    for n in G.mats: me.materials.append(ensure_mat(n))
    me.polygons.foreach_set("material_index", G.m); me.polygons.foreach_set("use_smooth", G.sm)
    me.update()
    assert len(me.polygons) == len(G.f), G.name
    uv = me.uv_layers.new(name="UVMap"); data = np.zeros((len(me.loops), 2), np.float32)
    no = np.empty(len(me.polygons)*3, np.float32); me.polygons.foreach_get("normal", no); no = no.reshape(-1, 3)
    li = 0
    for fi, f in enumerate(G.f):
        if G.uv[fi]:
            for j, q in enumerate(G.uv[fi]): data[li+j] = q
        else:
            t = TILES.get(G.mats[G.m[fi]], 1) or 1.0; n = abs(no[fi])
            for j, vi in enumerate(f):
                p = me.vertices[vi].co
                a = (p.x, p.y) if n[2] > .7 else (p.y, p.z) if n[0] > .7 else (p.x, p.z)
                data[li+j] = (a[0]*t+.5, a[1]*t+.5)
        li += len(f)
    uv.data.foreach_set("uv", data.ravel())
    me.set_sharp_from_angle(angle=math.radians(G.sharp))
    ob = bpy.data.objects.new(G.name, me); ob.location = o; coll.objects.link(ob)
    if any(G.sm) and G.mats != ["Veil_Straw"]:
        m = ob.modifiers.new("wn", "WEIGHTED_NORMAL"); m.keep_sharp = True; m.weight = 60
        dg = bpy.context.evaluated_depsgraph_get(); new = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
        ob.modifiers.clear(); ob.data = new; new.name = G.name; bpy.data.meshes.remove(me)
    return ob


def bake(pairs, occluders=None, rays=26, dist=1.1, power=1.0):
    """AO по лучам BVH в атрибут Col (угол грани). pairs: [(Geo, Object)], луч видит всех из occluders."""
    occ = occluders or pairs; V, F = [], []
    for G, ob in occ:
        if G.mats == ["Veil_Straw"] or G.decal: continue
        k = len(V); V += [Vector(p) for p in G.v]; F += [tuple(k+i for i in f) for f in G.f]
    tree = BVHTree.FromPolygons(V, F, epsilon=0.0)
    rs = random.Random(5); dirs = []
    for i in range(rays):                                   # косинусная полусфера, расслоённая
        u = (i+.5)/rays; a = i*2.399963; r = math.sqrt(u); dirs.append((r*math.cos(a), r*math.sin(a), math.sqrt(1-u)))
    for G, ob in pairs:
        me = ob.data; n = len(me.loops); assert n == sum(len(f) for f in G.f), G.name
        nn = np.empty(n*3, np.float32); me.corner_normals.foreach_get("vector", nn); nn = nn.reshape(-1, 3)
        out = np.ones((n, 4), np.float32); cache = {}; li = 0; o = G.origin
        for fi, f in enumerate(G.f):
            mat = G.mats[G.m[fi]]; ab = mat in ABSOLUTE; straw = mat == "Veil_Straw"
            c = Vector((0, 0, 0))
            for vi in f: c += Vector(G.v[vi])
            c /= len(f)
            for j, vi in enumerate(f):
                p = Vector(G.v[vi]); N = Vector(nn[li]); base = G.c[fi][j]
                if straw or G.decal or mat == "Veil_LampGlow": out[li] = base; li += 1; continue
                key = (vi, round(N.x, 1), round(N.y, 1), round(N.z, 1)); ao = cache.get(key)
                if ao is None:
                    d = c-p; s = p+N*.004+d*min(.25, .03/max(d.length, 1e-6))
                    t = N.orthogonal().normalized(); b = N.cross(t); hit = 0
                    rot = rs.random()*6.283; cr, sr = math.cos(rot), math.sin(rot)
                    for dx, dy, dz in dirs:
                        r = tree.ray_cast(s, t*(dx*cr-dy*sr)+b*(dx*sr+dy*cr)+N*dz, dist)
                        if r[0] is not None: hit += (1-r[3]/dist)**.6
                    ao = 1-hit/rays; cache[key] = ao
                k = lerp(1, (.34+.66*ao)**power, G.ao)
                q = G.dirt(p, N) if G.dirt else (1, 1, 1)
                lo = .02 if ab else .35
                out[li] = (*[min(1, max(lo, base[z]*k*q[z])) for z in range(3)], base[3])
                li += 1
        if "Col" in me.color_attributes: me.color_attributes.remove(me.color_attributes["Col"])
        at = me.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
        at.data.foreach_set("color_srgb", out.ravel()); me.color_attributes.active_color = at
        me.color_attributes.render_color_index = 0


def empty(name, p, coll, size=.25):
    e = bpy.data.objects.new(name, None); e.empty_display_size = size; e.location = p; coll.objects.link(e); return e


def export(path, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True,
        mesh_smooth_type="FACE", colors_type="SRGB", add_leaf_bones=False, bake_anim=False, use_custom_props=False)
