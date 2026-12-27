# -*- coding: utf-8 -*-
"""Ядро генератора фигур: SDF-примитивы, разреженная полигонизация, decimate, AO, цвет, экспорт."""
import bpy, math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

F = np.float64


def V(*a):
    return np.array(a, dtype=F)


def norm(v):
    v = np.asarray(v, F)
    return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)


def lerp(a, b, t):
    return a + (b - a) * t


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gauss(x, s):
    return np.exp(-0.5 * (x / s) ** 2)


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def curve(x, pts):
    """монотонная кубическая интерполяция (pchip) по точкам [(x,v),...]"""
    P = np.array(sorted(pts), F)
    X, Y = P[:, 0], P[:, 1]
    h = np.diff(X)
    d = np.diff(Y) / h
    m = np.zeros_like(Y)
    m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(Y) - 1):
        if d[i - 1] * d[i] > 0:
            w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    x = np.clip(np.asarray(x, F), X[0], X[-1])
    i = np.clip(np.searchsorted(X, x) - 1, 0, len(h) - 1)
    t = (x - X[i]) / h[i]
    t2, t3 = t * t, t * t * t
    return ((2 * t3 - 3 * t2 + 1) * Y[i] + (t3 - 2 * t2 + t) * h[i] * m[i]
            + (-2 * t3 + 3 * t2) * Y[i + 1] + (t3 - t2) * h[i] * m[i + 1])


def catmull(pts, n):
    """гладкая кривая через точки, n выборок; pts (k,d)"""
    P = np.asarray(pts, F)
    if len(P) == 2:
        t = np.linspace(0, 1, n)[:, None]
        return P[0] * (1 - t) + P[1] * t
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P[:, :3], axis=0), axis=1) ** 0.5 + 1e-9)]
    L /= L[-1]
    T = np.linspace(0, 1, n)
    m = np.zeros_like(P)
    m[1:-1] = ((P[2:] - P[1:-1]) / (L[2:] - L[1:-1])[:, None] * (L[1:-1] - L[:-2])[:, None]
               + (P[1:-1] - P[:-2]) / (L[1:-1] - L[:-2])[:, None] * (L[2:] - L[1:-1])[:, None]) / (L[2:] - L[:-2])[:, None]
    m[0] = 2 * (P[1] - P[0]) / (L[1] - L[0]) - m[1]
    m[-1] = 2 * (P[-1] - P[-2]) / (L[-1] - L[-2]) - m[-2]
    i = np.clip(np.searchsorted(L, T) - 1, 0, len(L) - 2)
    h = (L[i + 1] - L[i])
    t = ((T - L[i]) / h)[:, None]
    h = h[:, None]
    t2, t3 = t * t, t * t * t
    return ((2 * t3 - 3 * t2 + 1) * P[i] + (t3 - 2 * t2 + t) * h * m[i]
            + (-2 * t3 + 3 * t2) * P[i + 1] + (t3 - t2) * h * m[i + 1])


# ---------------------------------------------------------------- шум
_rng = np.random.RandomState(7)
_NG = _rng.rand(32, 32, 32) * 2 - 1


def noise(p, scale):
    q = np.asarray(p, F) / scale + 100.0
    i = np.floor(q).astype(int)
    f = q - i
    f = f * f * (3 - 2 * f)
    r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                r = r + w * _NG[(i[:, 0] + dx) & 31, (i[:, 1] + dy) & 31, (i[:, 2] + dz) & 31]
    return r


# ---------------------------------------------------------------- SDF
def sphere(p, c, r):
    return np.linalg.norm(p - np.asarray(c, F), axis=1) - r


def ellipsoid(p, c, r, R=None):
    q = p - np.asarray(c, F)
    if R is not None:
        q = q @ R            # столбцы R — локальные оси
    r = np.asarray(r, F)
    k0 = np.linalg.norm(q / r, axis=1)
    k1 = np.linalg.norm(q / (r * r), axis=1)
    return k0 * (k0 - 1) / (k1 + 1e-9)


def capsule(p, a, b, ra, rb=None):
    a, b = np.asarray(a, F), np.asarray(b, F)
    rb = ra if rb is None else rb
    ab = b - a
    t = np.clip((p - a) @ ab / (ab @ ab + 1e-12), 0, 1)
    return np.linalg.norm(p - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t)


def rbox(p, c, half, r, R=None):
    q = p - np.asarray(c, F)
    if R is not None:
        q = q @ R
    q = np.abs(q) - (np.asarray(half, F) - r)
    return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - r


def frame(z, x=None):
    """матрица 3x3 (столбцы x,y,z): z вдоль, x близко к подсказке"""
    z = norm(z)
    if x is None:
        x = V(1, 0, 0) if abs(z[0]) < 0.8 else V(0, 1, 0)
    x = np.asarray(x, F)
    x = norm(x - z * (x @ z))
    y = np.cross(z, x)
    return np.stack([x, y, z], 1)


def rot(axis, deg):
    a = math.radians(deg)
    x, y, z = norm(np.asarray(axis, F))
    c, s = math.cos(a), math.sin(a)
    C = 1 - c
    return np.array([[c + x * x * C, x * y * C - z * s, x * z * C + y * s],
                     [y * x * C + z * s, c + y * y * C, y * z * C - x * s],
                     [z * x * C - y * s, z * y * C + x * s, c + z * z * C]], F)


class Loft:
    """Обобщённый цилиндр вдоль ломаной с эллиптическим сечением.
    pts (n,3), side (n,3) — локальная ось u, ru(n), rvp/rvn(n) — радиусы по +v / -v, e — показатель суперэллипса."""

    def __init__(self, pts, side, ru, rvp, rvn=None, e=2.0, cap=(1, 1), disp=None):
        P = np.asarray(pts, F)
        n = len(P)
        T = np.zeros_like(P)
        T[1:-1] = P[2:] - P[:-2]
        T[0] = P[1] - P[0]
        T[-1] = P[-1] - P[-2]
        T = norm(T)
        S = np.asarray(side, F)
        if S.ndim == 1:
            S = np.tile(S, (n, 1))
        S = norm(S - T * (S * T).sum(1)[:, None])
        self.P, self.T, self.S, self.B = P, T, S, np.cross(T, S)
        f = lambda r: np.broadcast_to(np.asarray(r, F), (n,)).copy()
        self.ru, self.rvp = f(ru), f(rvp)
        self.rvn = f(rvn) if rvn is not None else self.rvp
        self.e = f(e)
        self.cap = cap
        self.disp = disp
        self.L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        R = max(self.ru.max(), self.rvp.max(), self.rvn.max())
        self.lo, self.hi = P.min(0) - R, P.max(0) + R

    def local(self, p):
        """возвращает i, t, u, v, s(длина), осевой выход за край"""
        P = self.P
        N = len(p)
        best = np.full(N, 1e9)
        bi = np.zeros(N, int)
        bt = np.zeros(N)
        for i in range(len(P) - 1):
            ab = P[i + 1] - P[i]
            t = (p - P[i]) @ ab / (ab @ ab + 1e-15)
            tc = np.clip(t, 0, 1)
            d = ((p - P[i] - tc[:, None] * ab) ** 2).sum(1)
            m = d < best
            best[m], bi[m], bt[m] = d[m], i, tc[m]
        i, t = bi, bt[:, None]
        c = P[i] * (1 - t) + P[i + 1] * t
        S = self.S[i] * (1 - t) + self.S[i + 1] * t
        B = self.B[i] * (1 - t) + self.B[i + 1] * t
        T = self.T[i] * (1 - t) + self.T[i + 1] * t
        q = p - c
        t = t[:, 0]
        return i, t, (q * S).sum(1), (q * B).sum(1), self.L[i] * (1 - t) + self.L[i + 1] * t, (q * T).sum(1)

    def __call__(self, p, full=False):
        i, t, u, v, s, ax = self.local(p)
        L = lambda a: a[i] * (1 - t) + a[i + 1] * t
        ru, rp, rn, e = L(self.ru), L(self.rvp), L(self.rvn), L(self.e)
        rv = np.where(v > 0, rp, rn)
        if self.disp is not None:
            th = np.arctan2(v / rv, u / ru)
            g = self.disp(s, s / self.L[-1], th, u, v)
            ru, rv = ru + g, rv + g
        au, av = np.abs(u) / ru, np.abs(v) / rv
        rho = (au ** e + av ** e + 1e-9) ** (1 / e)
        r = np.sqrt(u * u + v * v) + 1e-9
        d = r * (1 - 1 / rho)
        d = np.where(rho < 0.35, np.maximum(d, -np.minimum(ru, rv)), d)
        # торцы
        end = np.abs(ax)
        out = np.where(((i == 0) & (t <= 0) & (ax < 0)) | ((i == len(self.P) - 2) & (t >= 1) & (ax > 0)), end, 0)
        rr = np.where(i == 0, self.cap[0], self.cap[1])
        # скруглённый торец: эллипсоидальная шапка (cap=1), плоский (cap=0)
        rmin = np.minimum(ru, rv)
        dc_round = np.sqrt((rho * rmin) ** 2 + out ** 2) - rmin
        dc_flat = np.sqrt(np.maximum(d, 0) ** 2 + out ** 2)
        dc = np.where(rr > 0, dc_round, np.maximum(dc_flat, out))
        d = np.where(out > 0, dc, d)
        if full:
            return d, s, u, v, ru, rv
        return d


def bounded(fn, lo, hi, pad):
    """обрезка вычисления по bbox: вне — расстояние до bbox + pad"""
    lo, hi = np.asarray(lo, F), np.asarray(hi, F)

    def g(p):
        q = np.maximum(np.maximum(lo - p, p - hi), 0)
        o = np.linalg.norm(q, axis=1)
        m = o < pad
        r = o + pad * 0.5
        if m.any():
            r[m] = fn(p[m])
        return r
    return g


def lbound(l, pad=0.04):
    return bounded(l, l.lo, l.hi, pad)


# ---------------------------------------------------------------- полигонизация (surface nets)
def mesh_sdf(fn, lo, hi, h, m=4, slack=1.35, chunk=400000):
    lo, hi = np.asarray(lo, F), np.asarray(hi, F)
    nc = np.maximum(2, np.ceil((hi - lo) / (h * m)).astype(int) + 1)
    n = nc * m

    def ev(P):
        return np.concatenate([fn(P[k:k + chunk]) for k in range(0, len(P), chunk)]) if len(P) else np.zeros(0)
    ci = np.stack(np.meshgrid(*[np.arange(k) for k in nc], indexing='ij'), -1).reshape(-1, 3)
    cen = lo + (ci * m + (m - 1) / 2) * h
    dc = ev(cen)
    act = np.abs(dc) < slack * h * m * 0.5 * math.sqrt(3) + h * 1.5
    G = np.repeat(np.repeat(np.repeat(dc.reshape(nc), m, 0), m, 1), m, 2).astype(np.float32)
    off = np.stack(np.meshgrid(*[np.arange(m)] * 3, indexing='ij'), -1).reshape(-1, 3)
    A = ci[act] * m
    idx = (A[:, None, :] + off[None]).reshape(-1, 3)
    G[idx[:, 0], idx[:, 1], idx[:, 2]] = ev(lo + idx * h)
    neg = G < 0
    # активные ячейки
    c = np.zeros(tuple(n - 1), np.uint8)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                c += neg[dx:n[0] - 1 + dx, dy:n[1] - 1 + dy, dz:n[2] - 1 + dz]
    cells = np.argwhere((c > 0) & (c < 8))
    vid = np.full(tuple(n - 1), -1, np.int64)
    vid[cells[:, 0], cells[:, 1], cells[:, 2]] = np.arange(len(cells))
    corners = np.array([[a, b, d] for a in (0, 1) for b in (0, 1) for d in (0, 1)])
    val = np.stack([G[cells[:, 0] + q[0], cells[:, 1] + q[1], cells[:, 2] + q[2]] for q in corners], 1).astype(F)
    acc = np.zeros((len(cells), 3))
    cnt = np.zeros(len(cells))
    for a in range(8):
        for b in range(a + 1, 8):
            if np.abs(corners[a] - corners[b]).sum() == 1:
                va, vb = val[:, a], val[:, b]
                x = (va < 0) != (vb < 0)
                t = va[x] / (va[x] - vb[x])
                acc[x] += corners[a] + t[:, None] * (corners[b] - corners[a])
                cnt[x] += 1
    verts = lo + (cells + acc / cnt[:, None]) * h
    quads = []
    for ax in range(3):
        o = [slice(None)] * 3
        o2 = [slice(None)] * 3
        o[ax], o2[ax] = slice(0, -1), slice(1, None)
        s0, s1 = neg[tuple(o)], neg[tuple(o2)]
        E = np.argwhere(s0 != s1)
        b, d = (ax + 1) % 3, (ax + 2) % 3
        E = E[(E[:, b] > 0) & (E[:, d] > 0) & (E[:, b] < n[b] - 1) & (E[:, d] < n[d] - 1)]
        inside_first = neg[E[:, 0], E[:, 1], E[:, 2]]
        q = []
        for (i, j) in ((-1, -1), (0, -1), (0, 0), (-1, 0)):
            C = E.copy()
            C[:, b] += i
            C[:, d] += j
            q.append(vid[C[:, 0], C[:, 1], C[:, 2]])
        q = np.stack(q, 1)
        q[~inside_first] = q[~inside_first][:, ::-1]
        quads.append(q)
    quads = np.concatenate(quads)
    quads = quads[(quads >= 0).all(1)]
    return verts, quads


def grad(fn, p, e=0.0006):
    g = np.zeros_like(p)
    for i in range(3):
        d = np.zeros(3)
        d[i] = e
        g[:, i] = fn(p + d) - fn(p - d)
    return g / (2 * e)


def project(fn, p, it=3, maxstep=0.004):
    for _ in range(it):
        d = fn(p)
        g = grad(fn, p)
        s = np.clip(d / np.maximum((g * g).sum(1), 0.15), -maxstep, maxstep)
        p = p - g * s[:, None]
    return p


# ---------------------------------------------------------------- blender mesh <-> numpy
def new_mesh(name, v, f):
    me = bpy.data.meshes.new(name)
    v = np.asarray(v, np.float32)
    if isinstance(f, np.ndarray):
        k = f.shape[1]
        me.vertices.add(len(v))
        me.vertices.foreach_set('co', v.ravel())
        me.loops.add(f.size)
        me.loops.foreach_set('vertex_index', f.astype(np.int32).ravel())
        me.polygons.add(len(f))
        me.polygons.foreach_set('loop_start', np.arange(0, f.size, k, dtype=np.int32))
        me.update(calc_edges=True)
    else:
        me.from_pydata(v.tolist(), [], f)
        me.update()
    return me


def tris_of(me):
    me.calc_loop_triangles()
    t = np.zeros(len(me.loop_triangles) * 3, np.int32)
    me.loop_triangles.foreach_get('vertices', t)
    v = np.zeros(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', v)
    return v.reshape(-1, 3).astype(F), t.reshape(-1, 3)


def vsmooth(v, quads, it=2, lam=0.5):
    k = quads.shape[1]
    e = np.concatenate([quads[:, [i, (i + 1) % k]] for i in range(k)])
    n = len(v)
    cnt = np.bincount(e[:, 0], minlength=n) + np.bincount(e[:, 1], minlength=n)
    for j in range(it * 2):
        l = lam if j % 2 == 0 else -lam * 1.04     # taubin
        s = np.zeros_like(v)
        for a in range(3):
            s[:, a] = np.bincount(e[:, 0], v[e[:, 1], a], n) + np.bincount(e[:, 1], v[e[:, 0], a], n)
        v = v + l * (s / np.maximum(cnt, 1)[:, None] - v)
    return v


def decimate(v, f, tris, weight=None):
    me = new_mesh('tmp', v, f)
    ob = bpy.data.objects.new('tmp', me)
    bpy.context.scene.collection.objects.link(ob)
    md = ob.modifiers.new('t', 'TRIANGULATE')
    nt = len(f) * (f.shape[1] - 2)
    d = ob.modifiers.new('d', 'DECIMATE')
    d.ratio = min(1.0, tris / nt)
    if weight is not None:
        g = ob.vertex_groups.new(name='w')
        w = np.clip(np.round(weight * 10) / 10, 0, 1)
        for lv in np.unique(w):
            g.add(np.nonzero(w == lv)[0].tolist(), float(lv), 'REPLACE')
        d.vertex_group = 'w'
        d.vertex_group_factor = 1.0
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    m2 = ev.to_mesh()
    r = tris_of(m2)
    ev.to_mesh_clear()
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    return r


def part_sdf(fn, lo, hi, h, tris, smooth=2, weight=None, keep_big=True):
    """SDF -> (v, t)"""
    v, q = mesh_sdf(fn, lo, hi, h)
    if keep_big:
        v, q = biggest(v, q)
    v = vsmooth(v, q, smooth)
    w = weight(v) if weight is not None else None
    return decimate(v, q, tris, w)


def biggest(v, f, frac=0.02):
    """убрать мелкий мусор-острова"""
    n = len(v)
    lab = np.arange(n)
    k = f.shape[1]
    e = np.concatenate([f[:, [i, (i + 1) % k]] for i in range(k)])
    while True:
        m = np.minimum(lab[e[:, 0]], lab[e[:, 1]])
        old = lab.copy()
        np.minimum.at(lab, e[:, 0], m)
        np.minimum.at(lab, e[:, 1], m)
        lab = lab[lab]
        if (lab == old).all():
            break
    fl = lab[f[:, 0]]
    u, c = np.unique(fl, return_counts=True)
    ok = u[c > frac * c.max()]
    f = f[np.isin(fl, ok)]
    used, inv = np.unique(f, return_inverse=True)
    return v[used], inv.reshape(f.shape)


def vnormals(v, t):
    a, b, c = v[t[:, 0]], v[t[:, 1]], v[t[:, 2]]
    fn = np.cross(b - a, c - a)
    n = np.zeros_like(v)
    for k in range(3):
        p0, p1, p2 = v[t[:, k]], v[t[:, (k + 1) % 3]], v[t[:, (k + 2) % 3]]
        e1, e2 = norm(p1 - p0), norm(p2 - p0)
        ang = np.arccos(np.clip((e1 * e2).sum(1), -1, 1))
        for i in range(3):
            n[:, i] += np.bincount(t[:, k], norm(fn)[:, i] * ang, len(v))
    return norm(n)


# ---------------------------------------------------------------- набор частей
class Part:
    """треугольная часть: v (n,3), t (m,3), c (m,3,3) — sRGB цвет на угол, n (n,3) или None, sdf — для скрытия"""

    def __init__(self, name, v, t, c, sdf=None, n=None, group='Body', ao=1.0, sharp=50):
        self.name, self.v, self.t = name, np.asarray(v, F), np.asarray(t, int)
        c = np.asarray(c, F)
        if c.ndim == 1:
            c = np.broadcast_to(c, (len(self.t), 3, 3))
        elif c.ndim == 2 and len(c) == len(self.v) and c.shape[1] == 3:
            c = c[self.t]
        elif c.ndim == 2:
            c = np.repeat(c[:, None], 3, 1)
        self.c = np.array(c, F)
        self.sdf, self.n, self.group, self.ao, self.sharp = sdf, n, group, ao, sharp
        self.keys = {}

    def drop(self, mask):
        self.t, self.c = self.t[~mask], self.c[~mask]

    def compact(self):
        used, inv = np.unique(self.t, return_inverse=True)
        self.t = inv.reshape(-1, 3)
        self.v = self.v[used]
        if self.n is not None:
            self.n = self.n[used]
        self.keys = {k: d[used] for k, d in self.keys.items()}


def cull_hidden(parts, margin=0.004):
    """удалить грани, целиком утопленные в другой части"""
    for p in parts:
        if not len(p.t):
            continue
        hid = np.zeros(len(p.t), bool)
        for o in parts:
            if o is p or o.sdf is None or not len(o.v):
                continue
            lo, hi = o.v.min(0), o.v.max(0)
            if (p.v.max(0) < lo).any() or (p.v.min(0) > hi).any():
                continue
            m = getattr(o, 'cull_margin', margin)
            ins = np.zeros(len(p.v), bool)
            bb = ((p.v > lo) & (p.v < hi)).all(1)
            if bb.any():
                ins[bb] = o.sdf(p.v[bb]) < -m
            hid |= ins[p.t].all(1)
        if hid.any():
            p.drop(hid)
            p.compact()


def bake_ao(parts, rays=48, dist=0.35, seed=1, extra=None, floor=True, power=1.0):
    """AO по вершинам каждой части (BVH по всем частям); возвращает list массивов ao[n]"""
    vs, ts, o = [], [], 0
    for p in parts:
        vs.append(p.v)
        ts.append(p.t + o)
        o += len(p.v)
    if floor:
        s = 3.0
        vs.append(np.array([[-s, -s, 0], [s, -s, 0], [s, s, 0], [-s, s, 0]], F))
        ts.append(np.array([[0, 1, 2], [0, 2, 3]]) + o)
        o += 4
    if extra is not None:
        vs.append(extra[0])
        ts.append(extra[1] + o)
    Vv, Tt = np.concatenate(vs), np.concatenate(ts)
    bvh = BVHTree.FromPolygons(Vv.tolist(), Tt.tolist(), all_triangles=True)
    k = np.arange(rays) + 0.5
    ph = k * 2.399963
    z = np.sqrt(1 - k / rays)            # косинусное распределение
    r = np.sqrt(1 - z * z)
    D = np.stack([r * np.cos(ph), r * np.sin(ph), z], 1)
    res = []
    for p in parts:
        n = p.n if p.n is not None else vnormals(p.v, p.t)
        ao = np.ones(len(p.v))
        for i in range(len(p.v)):
            N = n[i]
            t = np.cross(N, (0, 0, 1) if abs(N[2]) < 0.9 else (1, 0, 0))
            t /= np.linalg.norm(t) + 1e-12
            b = np.cross(N, t)
            W = D[:, :1] * t + D[:, 1:2] * b + D[:, 2:] * N
            org = Vector(p.v[i] + N * 0.0025)
            occ = 0.0
            for w in W:
                h = bvh.ray_cast(org, Vector(w), dist)[3]
                if h is not None:
                    occ += (1 - (h / dist)) ** 0.7
            ao[i] = 1 - occ / rays
        res.append(np.clip(ao, 0, 1) ** power)
    return res


def apply_ao(parts, aos, strength=0.62):
    for p, a in zip(parts, aos):
        k = 1 - strength * p.ao * (1 - a)
        p.c = p.c * k[p.t][:, :, None]


def srgb(*c):
    c = c[0] if len(c) == 1 else c
    if isinstance(c, str):
        c = c.lstrip('#')
        return np.array([int(c[i:i + 2], 16) for i in (0, 2, 4)], F) / 255
    c = np.array(c, F)
    return c / 255 if c.max() > 1.001 else c


def material():
    m = bpy.data.materials.get('Veil_Memory')
    if not m:
        m = bpy.data.materials.new('Veil_Memory')
        m.use_nodes = True
        nt = m.node_tree
        b = nt.nodes.get('Principled BSDF')
        a = nt.nodes.new('ShaderNodeVertexColor')
        a.layer_name = 'Col'
        nt.links.new(a.outputs[0], b.inputs['Base Color'])
        b.inputs['Roughness'].default_value = 0.8
        b.inputs['Specular IOR Level'].default_value = 0.15
        m.diffuse_color = (0.6, 0.45, 0.25, 1)
    return m


def build_object(name, parts, pivot=(0, 0, 0), parent_offset=(0, 0, 0)):
    """склеить части в один объект с пивотом; нормали и Col; shape keys из parts.keys"""
    piv = np.asarray(pivot, F)
    vs, ts, cs, ns, o = [], [], [], [], 0
    keys = sorted({k for p in parts for k in p.keys})
    kd = {k: [] for k in keys}
    for p in parts:
        p.compact()
        vs.append(p.v)
        ts.append(p.t + o)
        cs.append(p.c)
        ns.append(corner_normals(p))
        for k in keys:
            kd[k].append(p.keys.get(k, np.zeros_like(p.v)))
        o += len(p.v)
    v, t, c, n = map(np.concatenate, (vs, ts, cs, ns))
    # вырожденные
    ar = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1)
    ok = ar > 1e-10
    t, c, n = t[ok], c[ok], n[ok]
    me = new_mesh(name, v - piv, t)
    me.polygons.foreach_set('use_smooth', np.ones(len(t), bool))
    col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    rgba = np.ones((len(t) * 3, 4), np.float32)
    rgba[:, :3] = np.clip(c.reshape(-1, 3), 0.0, 1)
    col.data.foreach_set('color_srgb', rgba.ravel())
    me.color_attributes.active_color = col
    me.normals_split_custom_set(n.reshape(-1, 3).astype(np.float32).tolist())
    me.materials.append(material())
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = piv + np.asarray(parent_offset, F)
    if keys:
        ob.shape_key_add(name='Basis', from_mix=False)
        for k in keys:
            sk = ob.shape_key_add(name=k, from_mix=False)
            co = (v - piv + np.concatenate(kd[k])).astype(np.float32)
            sk.data.foreach_set('co', co.ravel())
            sk.value = 0
    return ob


def corner_normals(p):
    """нормали на угол: сглаживание с порогом sharp; либо заданные p.n"""
    if p.n is not None:
        return p.n[p.t]
    v, t = p.v, p.t
    fn = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    area = np.linalg.norm(fn, axis=1)
    f = norm(fn)
    vn = np.zeros_like(v)
    # каждому углу: сумма нормалей соседних граней, отличающихся < sharp
    nb = [[] for _ in range(len(v))]
    for i, tri in enumerate(t):
        for a in tri:
            nb[a].append(i)
    cs = math.cos(math.radians(p.sharp))
    out = np.zeros((len(t), 3, 3))
    for i, tri in enumerate(t):
        for k in range(3):
            l = nb[tri[k]]
            fl = f[l]
            m = fl @ f[i] > cs
            w = area[l][m]
            s = (fl[m] * w[:, None]).sum(0)
            out[i, k] = s / (np.linalg.norm(s) + 1e-12)
    return out


def export_fbx(path, objs):
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects):
        o.select_set(o in objs)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='SRGB',
                             add_leaf_bones=False, bake_anim=False, use_custom_props=False)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# ---------------------------------------------------------------- явные мелочи
def disc(c, nrm, r, h, seg=8, up=(0, 0, 1)):
    """пуговица: диск с фаской"""
    R = frame(nrm, np.cross(up, nrm) if abs(np.dot(norm(up), norm(nrm))) < 0.95 else None)
    v, f = [], []
    for rr, z in ((1, -0.6), (1, 0.55), (0.72, 1.0)):
        for i in range(seg):
            a = 2 * math.pi * i / seg
            v.append(np.asarray(c) + R @ V(r * rr * math.cos(a), r * rr * math.sin(a), h * z))
    for k in range(2):
        for i in range(seg):
            j = (i + 1) % seg
            a, b, d, e = k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i
            f += [(a, b, d), (a, d, e)]
    for i in range(1, seg - 1):
        f.append((2 * seg, 2 * seg + i, 2 * seg + i + 1))
    return np.array(v), np.array(f)


def tube(pts, r, seg=5, caps=True, side=None, flat=1.0):
    P = np.asarray(pts, F)
    n = len(P)
    r = np.broadcast_to(np.asarray(r, F), (n,))
    T = np.zeros_like(P)
    T[1:-1] = P[2:] - P[:-2]
    T[0], T[-1] = P[1] - P[0], P[-1] - P[-2]
    T = norm(T)
    s = np.asarray(side, F) if side is not None else (V(1, 0, 0) if abs(T[0][0]) < 0.8 else V(0, 1, 0))
    v = []
    for i in range(n):
        si = s if s.ndim == 1 else s[i]
        si = norm(si - T[i] * (si @ T[i]))
        b = np.cross(T[i], si)
        if s.ndim == 1:
            s = si
        for k in range(seg):
            a = 2 * math.pi * k / seg
            v.append(P[i] + r[i] * (math.cos(a) * si + flat * math.sin(a) * b))
    f = []
    for i in range(n - 1):
        for k in range(seg):
            j = (k + 1) % seg
            a, b, c, d = i * seg + k, i * seg + j, (i + 1) * seg + j, (i + 1) * seg + k
            f += [(a, b, c), (a, c, d)]
    if caps:
        for k in range(1, seg - 1):
            f.append((0, k + 1, k))
            o = (n - 1) * seg
            f.append((o, o + k, o + k + 1))
    return np.array(v), np.array(f)


def box(c, half, R=None, bev=0.0):
    """коробка с фасками (24 вершины)"""
    R = np.eye(3) if R is None else R
    h = np.asarray(half, F)
    b = min(bev, h.min() * 0.6)
    v = []
    idx = {}
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                s = V(sx, sy, sz)
                for a in range(3):
                    q = s * (h - b)
                    q[a] = s[a] * h[a]
                    idx[(sx, sy, sz, a)] = len(v)
                    v.append(np.asarray(c, F) + R @ q)
    f = []

    def quad(ids):
        P = [v[i] for i in ids]
        nn = np.cross(P[1] - P[0], P[2] - P[0])
        if nn @ (sum(P) / 4 - np.asarray(c, F)) < 0:
            ids = ids[::-1]
        f.append((ids[0], ids[1], ids[2]))
        f.append((ids[0], ids[2], ids[3]))
    for a in range(3):
        u, w = (a + 1) % 3, (a + 2) % 3
        for s in (-1, 1):
            q = []
            for (i, j) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                k = [0, 0, 0]
                k[a], k[u], k[w] = s, i, j
                q.append(idx[(*k, a)])
            quad(q)
    if b > 0:
        for a in range(3):
            u, w = (a + 1) % 3, (a + 2) % 3
            for i in (-1, 1):
                for j in (-1, 1):
                    k0, k1 = [0] * 3, [0] * 3
                    k0[a], k0[u], k0[w] = -1, i, j
                    k1[a], k1[u], k1[w] = 1, i, j
                    quad([idx[(*k0, u)], idx[(*k1, u)], idx[(*k1, w)], idx[(*k0, w)]])
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    t = [idx[(sx, sy, sz, a)] for a in range(3)]
                    P = [v[i] for i in t]
                    if np.cross(P[1] - P[0], P[2] - P[0]) @ (sum(P) / 3 - np.asarray(c, F)) < 0:
                        t = t[::-1]
                    f.append(tuple(t))
    return np.array(v), np.array(f)


def merge(*vf):
    vs, fs, o = [], [], 0
    for v, f in vf:
        vs.append(v)
        fs.append(np.asarray(f) + o)
        o += len(v)
    return np.concatenate(vs), np.concatenate(fs)
