# -*- coding: utf-8 -*-
"""Люди отголоска: тело по суставам, одежда, лицо. Лицом к +Y, метры."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from core import *

Z = V(0, 0, 1)
EXPORT = os.path.join(HERE, '..', 'Export')


def ik(a, t, l1, l2, pole):
    a, t = np.asarray(a, F), np.asarray(t, F)
    d = t - a
    L = min(np.linalg.norm(d), (l1 + l2) * 0.998)
    d = norm(d)
    t = a + d * L
    x = (l1 * l1 - l2 * l2 + L * L) / (2 * L)
    h = math.sqrt(max(0, l1 * l1 - x * x))
    p = np.asarray(pole, F)
    p = norm(p - d * (p @ d))
    return a + d * x + p * h, t


SKIN = srgb('#C9A58C'); LIP = srgb('#9E6A5C')
FAB = dict(raincoat=srgb('#8E8668'), sweater=srgb('#3B4046'), jeans=srgb('#3D4654'), rubber=srgb('#4B4D45'),
           navy=srgb('#39435A'), wool=srgb('#6B5A4A'), brown=srgb('#54402F'), dark=srgb('#33322F'),
           red=srgb('#8C4A3C'), blue=srgb('#4C6B8C'), green=srgb('#4F5B45'), grey=srgb('#77756E'),
           cream=srgb('#B9AE94'), post=srgb('#40506A'))
HAIR = dict(alice=srgb('#5B4230'), dan=srgb('#3A2A20'), nora=srgb('#6E5236'), fair=srgb('#A98A5C'),
            mara=srgb('#4A3527'), grey=srgb('#8A8780'), dark=srgb('#2B2422'))


class Fig:
    def __init__(s, name, H, adult=False, **k):
        s.name, s.H, s.adult = name, H, adult
        s.k = dict(build=1.0, top='raincoat', topc='raincoat', hem=.62, bottomc='jeans', bootc='rubber', boot=.17,
                   hair='alice', style='long', cap=None, capc='grey', fists=(0.35, 0.35), hood=False, collar=True,
                   belt=False, skin=SKIN, face=1.0, fat=1.0)
        s.k.update(k)
        s.props = []
        s.parts = []

    def pose(s, pelvis=(0, 0, .515), lean=0, side=0, twist=0, hipyaw=0, feet=None, hands=None, elbows=None, knees=None,
             head=(0, 0, 0), footyaw=(6, -6), footpitch=(0, 0), palms=None):
        """голова (yaw вправо, pitch вниз, tilt); стопы/кисти: ((R),(L)) в долях роста"""
        H = s.H
        a = s.adult
        R = rot(Z, -hipyaw)
        s.right, s.front = R @ V(1, 0, 0), R @ V(0, 1, 0)
        P = V(*pelvis) * H
        T = rot(Z, -twist) @ R @ rot((1, 0, 0), -lean) @ rot((0, 1, 0), side)
        s.T = T
        s.tr, s.tf, s.tu = T[:, 0], T[:, 1], T[:, 2]
        LT = (.300 if a else .285) * H
        s.P, s.C = P, P + s.tu * LT
        hw = (.052 if a else .050) * H
        sw = (.106 if a else .096) * H * s.k['build']
        s.hip = [P + s.right * hw, P - s.right * hw]
        s.sho = [s.C + s.tr * sw - s.tu * .036 * H, s.C - s.tr * sw - s.tu * .036 * H]
        s.thigh, s.shin = .245 * H, .235 * H
        s.uarm, s.farm = (.172 if a else .165) * H, (.150 if a else .142) * H
        feet = feet or ((.06, 0, .042), (-.06, 0, .042))
        hands = hands or ((.155, .03, .47), (-.155, .03, .47))
        knees = knees or (s.front + s.right * .12, s.front - s.right * .12)
        elbows = elbows or (-s.tf + s.tr * .35, -s.tf - s.tr * .35)
        s.knee, s.ank, s.elb, s.wri = [], [], [], []
        for i in (0, 1):
            k, t = ik(s.hip[i], V(*feet[i]) * H, s.thigh, s.shin, knees[i]); s.knee.append(k); s.ank.append(t)
            e, w = ik(s.sho[i], V(*hands[i]) * H, s.uarm, s.farm, elbows[i]); s.elb.append(e); s.wri.append(w)
        s.footR = [rot(Z, -footyaw[i]) @ R @ rot((1, 0, 0), -footpitch[i]) for i in (0, 1)]
        s.palms = palms or (-s.tr, s.tr)
        hh = s.hh = H * (.134 if a else .154)
        s.neck = s.C + s.tu * .018 * H - s.tf * .012 * H
        Rh = rot(Z, -twist) @ R @ rot(Z, -head[0]) @ rot((1, 0, 0), -head[1]) @ rot((0, 1, 0), head[2])
        s.Rh = Rh
        s.hc = s.neck + (s.tu * .42 + Rh[:, 2] * .30) * hh * 1.05 + Rh[:, 1] * hh * .10 + s.tu * .012 * H
        return s

    # ------------------------------------------------------------ одежда
    def body(s):
        H, k = s.H, s.k
        fb = k['fat'] * (1.0 if s.adult else 1.04)
        tc = FAB[k['topc']]
        up, r, f = s.tu, s.tr, s.tf
        seed = (sum(map(ord, s.name)) % 97) * .37
        ch = [s.P - up * .01 * H, s.P + up * .09 * H, s.P + up * .17 * H, s.P + up * .245 * H, s.C - up * .005 * H, s.C + up * .022 * H]
        w = k['build'] * fb
        ru = np.array([.092, .084, .092, .098, .074, .044]) * H * w
        rf = np.array([.070, .064, .072, .076, .058, .042]) * H * fb
        rb = np.array([.074, .064, .070, .076, .062, .044]) * H * fb
        torso = Loft(catmull(ch, 13), r, curve(np.linspace(0, 5, 13), list(enumerate(ru))),
                     curve(np.linspace(0, 5, 13), list(enumerate(rf))), curve(np.linspace(0, 5, 13), list(enumerate(rb))), e=2.35)
        # перевёрнутая ось v: B = T x S; для вверх х вправо = вперёд
        fns = [lbound(torso, .05)]
        for i, sg in ((0, 1), (1, -1)):
            S, E, W = s.sho[i], s.elb[i], s.wri[i]
            d1, d2 = norm(E - S), norm(W - E)
            pts = catmull([S - d1 * .012 * H, S + (E - S) * .45, E, E + (W - E) * .5, W - d2 * .004 * H], 14)
            q = np.linspace(0, 1, 14)
            rr = curve(q, [(0, .033), (.2, .036), (.5, .034), (.75, .033), (1, .031)]) * H * fb
            bend = 1 - float(d1 @ d2)

            def folds(L, sn, th, u, v, b=bend, z=seed + i * 3.1):
                g = gauss(sn - .5, .10) * (.35 + b) + .35 * gauss(sn - .92, .06) + .25 * gauss(sn - .14, .08)
                return H * .0042 * g * np.sin(sn * 62 + 1.7 * np.sin(th + z) + z)
            fns.append(lbound(Loft(pts, r, rr, rr, e=2, cap=(1, 0), disp=folds), .05))
        for sg in (0, 1):
            fns.append(lambda p, a=s.C + up * .010 * H, b=s.sho[sg] + up * .004 * H: capsule(p, a, b, .038 * H * fb, .031 * H * fb))
        # пола: следует за бёдрами
        hem = k['hem']
        if hem > 0:
            n = 9
            C, RU, RV = [], [], []
            for j in range(n):
                t = j / (n - 1) * hem
                q = []
                for i in (0, 1):
                    a, b, c = s.hip[i], s.knee[i], s.ank[i]
                    q.append(a + (b - a) * min(1, t * 2) if t <= .5 else b + (c - b) * (t - .5) * 2)
                C.append((q[0] + q[1]) / 2)
                RU.append(q)
            C = np.array(C)
            tan = norm(C[-1] - C[0])
            B = norm(np.cross(tan, s.right))
            ru, rv = [], []
            for j, q in enumerate(RU):
                d = q[0] - q[1]
                t = j / (n - 1)
                flare = k.get('flare', .020) * t
                ru.append(abs(d @ s.right) / 2 + (.056 - .012 * t + flare) * H * fb)
                rv.append(abs(d @ B) / 2 + (.070 - .016 * t + flare) * H * fb)
            pts = np.vstack([[s.P + up * .06 * H], C]) if hem else C
            ru, rv = np.r_[ru[0] * .97, ru], np.r_[rv[0] * .95, rv]

            def drape(L, sn, th, u, v, z=seed):
                a = np.clip(sn - .18, 0, 1)
                return H * (.0085 * a * np.sin(th * 6 + z + 1.1 * np.sin(sn * 3 + z)) + .004 * a * np.sin(th * 11 - z * 2))
            sk = Loft(pts, s.right, ru, rv, e=2.15, cap=(1, 0), disp=drape)
            fns.append(lbound(sk, .05))
            s.skirt = sk
        extra = []
        if k['collar']:
            nk = s.neck + up * .012 * H
            th = np.linspace(-2.45, 2.45, 15)
            ring = [nk + r * math.sin(t) * .052 * H * fb + f * (math.cos(t + math.pi) * -.046 * H + .004 * H) * fb * 1.0 - up * (.018 * H if abs(t) < 2 else .030 * H) for t in th]
            ring = [nk + r * math.sin(t) * .055 * H * fb - f * math.cos(t) * .050 * H * fb + up * (.004 - .020 * (abs(t) / 2.45) ** 2) * H for t in th]
            P = np.array(ring)

            def collar(p):
                d = np.full(len(p), 1e9)
                for a, b in zip(P[:-1], P[1:]):
                    d = np.minimum(d, capsule(p, a, b, .0125 * H))
                return d
            extra.append((collar, .010 * H))
        if k['hood']:
            c = s.neck - f * .055 * H - up * .004 * H
            RR = np.stack([r, f, up], 1)
            extra.append((lambda p: smax(ellipsoid(p, c, V(.082, .052, .050) * H, RR), -ellipsoid(p, c + f * .03 * H + up * .028 * H, V(.060, .045, .034) * H, RR), .01 * H), .016 * H))
        wr = noise

        def sdf(p):
            d = fns[0](p)
            for g in fns[1:]:
                d = smin(d, g(p), .020 * H)
            for g, kk in extra:
                d = smin(d, g(p), kk)
            return d - .0016 * H * wr(p + seed, .055 * H) - .0008 * H * wr(p - seed, .02 * H)
        lo = np.min([torso.lo, *s.elb, *s.wri] + ([s.skirt.lo] if hem else []), 0) - .06 * H
        hi = np.max([torso.hi, *s.elb, *s.wri] + ([s.skirt.hi] if hem else []), 0) + .06 * H
        v, t = part_sdf(sdf, lo, hi, .0085 * H / 1.4, 2600 if s.adult else 2300, smooth=1)
        rel = v - s.C
        xs, fs, zs = rel @ r, rel @ f, rel @ up
        col = np.tile(tc, (len(v), 1)) * (1 + .07 * noise(v, .10 * H))[:, None]
        front = (fs > .02 * H) & (np.abs(xs) < .006 * H) & (zs < -.01 * H)
        # подол в грязи и влаге
        if hem:
            hz = s.skirt.L[-1]
            _, sl = None, None
        p = Part('coat', v, t, col, sdf=sdf)
        p.cull_margin = .004 * H
        s.parts.append(p)
        if k['belt']:
            c = s.P + up * .085 * H
            a = np.linspace(0, 2 * math.pi, 29)
            ring = np.array([c + r * math.cos(q) * .092 * H * w + f * math.sin(q) * .074 * H * fb for q in a])
            bv, bt = tube(ring, .010 * H, 5, caps=False, side=up)
            s.parts.append(Part('belt', bv, bt, tc * .62, sharp=60))
        # пуговицы
        for j in range(4 if hem else 3):
            c = s.C - up * (.035 + .055 * j) * H + r * .013 * H
            q = c[None] + f[None] * np.linspace(.03, .13, 60)[:, None] * H
            dd = sdf(q)
            y = np.nonzero(dd > 0)[0]
            if len(y):
                bv, bt = disc(q[y[0]] - f * .002 * H, f, .0062 * H, .0028 * H)
                s.parts.append(Part('btn', bv, bt, tc * .48))

    def legs(s):
        H, k = s.H, s.k
        bc = FAB[k['bottomc']]
        seed = 1.7
        L = []
        for i in (0, 1):
            a, b, c = s.hip[i], s.knee[i], s.ank[i]
            pts = catmull([a, a + (b - a) * .5, b, b + (c - b) * .5, c], 15)
            q = np.linspace(0, 1, 15)
            rr = curve(q, [(0, .058 if k['hem'] <= .12 else .044), (.25, .050 if k['hem'] <= .12 else .040), (.5, .039 if k['hem'] <= .12 else .036), (.7, .036), (1, .030)]) * H * k['fat']

            def folds(LL, sn, th, u, v, z=seed + i):
                g = .9 * gauss(sn - .52, .07) + .8 * gauss(sn - .93, .08) + .3
                return H * .0036 * g * np.sin(sn * 55 + 1.9 * np.sin(th + z) + z)
            L.append(lbound(Loft(pts, s.right, rr, rr, e=2, disp=folds), .04))
        sdf = lambda p: smin(L[0](p), L[1](p), .012 * H)
        A = np.array([*s.hip, *s.knee, *s.ank])
        v, t = part_sdf(sdf, A.min(0) - .08 * H, A.max(0) + .08 * H, .0085 * H / 1.4, 1000, smooth=1)
        s.parts.append(Part('legs', v, t, np.tile(bc, (len(v), 1)) * (1 + .08 * noise(v, .06 * H))[:, None], sdf=sdf))
        fc = FAB[k['bootc']]
        for i in (0, 1):
            R = s.footR[i]
            a = s.ank[i]
            up = norm(s.knee[i] - a)
            shaft = Loft([a - R[:, 2] * .012 * H, a + up * k['boot'] * .5 * H, a + up * k['boot'] * H], s.right,
                         [.031 * H, .036 * H, .041 * H], [.032 * H, .037 * H, .041 * H], cap=(1, 0))
            heel, toe = a - R[:, 1] * .018 * H - R[:, 2] * .022 * H, a + R[:, 1] * .088 * H - R[:, 2] * .024 * H
            sole = a - R[:, 2] * .040 * H

            def boot(p, shaft=shaft, heel=heel, toe=toe, sole=sole, R=R):
                d = smin(shaft(p), capsule(p, heel, toe, .030 * H, .029 * H), .022 * H)
                d = smin(d, sphere(p, toe + R[:, 0] * .002 * H, .030 * H), .01 * H)
                return smax(d, -((p - sole) @ R[:, 2]), .004 * H)
            A = np.array([a + up * k['boot'] * H, heel, toe, sole])
            v, t = part_sdf(boot, A.min(0) - .06 * H, A.max(0) + .06 * H, .0062 * H / 1.4, 420, smooth=1)
            h = (v - sole) @ R[:, 2]
            col = np.tile(fc, (len(v), 1)) * np.where(h < .010 * H, .62, 1.0)[:, None]
            s.parts.append(Part('boot', v, t, col, sdf=boot))

    def hands(s):
        H = s.H
        for i, sg in ((0, 1), (1, -1)):
            w = s.wri[i]
            d = norm(w - s.elb[i])
            if s.k.get('handdir') and s.k['handdir'][i] is not None:
                d = norm(V(*s.k['handdir'][i]))
            n = np.asarray(s.palms[i], F)            # куда смотрит ладонь
            n = norm(n - d * (n @ d))
            x = np.cross(d, n) * 1.0                 # к большому пальцу
            if (x @ (s.tf * .8 + s.tu * .6)) < 0:
                x = -x
            q = H * (.94 if s.adult else .98)
            cu = s.k['fists'][i]
            fs = []
            pc = w + d * .030 * q
            for j, (o, ln) in enumerate(((.0145, .040), (.005, .045), (-.0048, .042), (-.0140, .033))):
                b = w + d * .050 * q + x * o * q
                a1 = cu * 1.35
                m = b + (d * math.cos(a1) + n * math.sin(a1)) * ln * .55 * q
                a2 = cu * 2.7
                e = m + (d * math.cos(a2) + n * math.sin(a2)) * ln * .5 * q
                fs.append((b, m, e))
            tb = w + d * .014 * q + x * .016 * q
            tm = tb + norm(d * .7 + x * .6 + n * .35) * .026 * q
            te = tm + norm(d * .9 + x * (.25 - .5 * cu) + n * (.2 + cu)) * .020 * q
            RR = np.stack([x, d, n], 1)
            grip = (w + d * .055 * q + n * .016 * q, x)

            def sdf(p):
                g = rbox(p, pc, V(.0185, .028, .0095) * q, .009 * q, RR)
                g = smin(g, capsule(p, w - d * .02 * q, w + d * .01 * q, .0145 * q, .0135 * q), .010 * q)
                for (b, m, e) in fs:
                    g = smin(g, np.minimum(capsule(p, b, m, .0062 * q, .0056 * q), capsule(p, m, e, .0056 * q, .0046 * q)), .0032 * q)
                return smin(g, np.minimum(capsule(p, tb, tm, .0078 * q, .0065 * q), capsule(p, tm, te, .0063 * q, .0050 * q)), .005 * q)
            A = np.array([w - d * .02 * q, w + d * .11 * q, tb, te])
            v, t = part_sdf(sdf, A.min(0) - .05 * q, A.max(0) + .05 * q, .0034 * H / 1.4, 480, smooth=1)
            s.parts.append(Part('hand', v, t, np.tile(s.k['skin'], (len(v), 1)), sdf=sdf))
            s.grip = getattr(s, 'grip', []) + [grip]

    # ------------------------------------------------------------ голова
    def head(s):
        k, hh = s.k, s.hh
        a = s.adult
        group = 'Head' if k.get('headsplit') else 'Body'
        W = lambda p: ((p - s.hc) @ s.Rh) / hh                 # мир -> голова
        M = lambda q: s.hc + (np.asarray(q, F) * hh) @ s.Rh.T  # голова -> мир
        jw = .27 if a else .285
        nb = W(s.neck[None])[0]

        def skull(q):
            d = ellipsoid(q, (0, -.06, .12), (.355, .44, .38))
            d = smin(d, ellipsoid(q, (0, .09, -.14), (jw, .285, .355 if a else .33)), .10)
            d = smin(d, sphere(q, (0, .245 if a else .225, -.415 if a else -.385), .082 if a else .095), .10)
            if not a:
                for sg in (-1, 1):
                    d = smin(d, sphere(q, (sg * .150, .195, -.170), .115), .13)
            d = smin(d, capsule(q, (-.15, .325, .095), (.15, .325, .095), .038), .06)
            for sg in (-1, 1):
                d = smax(d, -ellipsoid(q, (sg * .142, .425, .012), (.088, .085, .056)), .045)
                d = smin(d, ellipsoid(q, (sg * .362, -.045, -.035), (.030, .075, .105)), .025)
            tip = (.445, -.135) if a else (.405, -.100)
            d = smin(d, capsule(q, (0, .345 if a else .325, .03), (0, tip[0] - .02, tip[1] + .01), .022, .034), .035)
            for sg in (-1, 1):
                d = smin(d, sphere(q, (sg * .035, .375, tip[1] - .012), .026), .02)
            d = smin(d, capsule(q, (-.055, .338, -.247), (.055, .338, -.247), .018), .03)
            d = smin(d, capsule(q, (-.042, .335, -.283), (.042, .335, -.283), .021), .028)
            # веки
            for sg in (-1, 1):
                e = ellipsoid(q, (sg * .140, .268, .010), (.086, .088, .080))
                op = np.abs(q[:, 2] - .004 - .10 * (q[:, 0] * sg - .14) * 0) - k.get('eyes', .026 if a else .034) * np.clip(1 - ((q[:, 0] * sg - .14) / .078) ** 2, 0, 1)
                d = smin(d, smax(e, -op, .006), .012)
            nr = .150 if a else .135
            return smin(d, capsule(q, (0, -.09, -.22), nb - V(0, .02, .05), nr, nr * 1.12), .08)

        sdf = lambda p: skull(W(p)) * hh
        lo, hi = s.hc - .78 * hh - V(0, 0, .25 * hh), s.hc + .74 * hh
        wt = lambda v: np.clip(1.15 - 2.2 * np.linalg.norm((W(v) - V(0, .36, -.06)) * V(1, .8, .8), axis=1), 0, 1) if 0 else None
        v, t = part_sdf(sdf, lo, hi, .0165 * hh, int(3000 * k['face']), smooth=1)
        q = W(v)
        skin = k['skin']
        col = np.tile(skin, (len(v), 1)) * (1 + .03 * noise(q, .12))[:, None]
        blush = gauss(np.linalg.norm((np.abs(q[:, 0])[:, None] * V(1, 0, 0) + q * V(0, 1, 1)) - V(.19, .30, -.13), axis=1), .09)
        col = col * (1 - blush[:, None] * V(.02, .13, .13))
        mouth = gauss(np.linalg.norm((q - V(0, .37, -.265)) * V(.40, .7, 1.35), axis=1), .024)
        col = lerp(col, LIP, (np.clip(mouth * 1.1, 0, .85))[:, None])
        crease = gauss(np.abs(q[:, 2] + .265), .007) * (np.abs(q[:, 0]) < .070) * (q[:, 1] > .3)
        col = col * (1 - .5 * crease[:, None])
        hc = HAIR[k['hair']]
        for sg in (-1, 1):
            b = np.linalg.norm((q - V(sg * .145, .36, .108 + 0)) * V(.36, .6, 1.9), axis=1)
            col = lerp(col, hc * .9, np.clip(gauss(b, .022) * 1.0, 0, .62)[:, None])
            ex = np.abs(q[:, 0] * sg - .14)
            rim = gauss(np.linalg.norm(np.stack([np.maximum(ex - .055, 0), np.zeros(len(q)), q[:, 2] - .036], 1), axis=1), .011) * (q[:, 1] > .2)
            col = col * (1 - .72 * np.clip(rim, 0, 1)[:, None])
        s.parts.append(Part('head', v, t, col, sdf=sdf, group=group))
        s.parts[-1].cull_margin = .06 * hh
        # глаза
        for sg in (-1, 1):
            c = V(sg * .140, .268, .010)
            n1, n2 = 14, 7
            vv, ff = [c + V(0, .080, 0)], []
            for j in range(1, n2 + 1):
                g = j / n2 * 1.35
                for i in range(n1):
                    an = 2 * math.pi * i / n1
                    vv.append(c + V(.078 * math.sin(g) * math.cos(an), .080 * math.cos(g), .074 * math.sin(g) * math.sin(an)))
            for i in range(n1):
                j = (i + 1) % n1
                ff.append((0, 1 + j, 1 + i))
                for r_ in range(n2 - 1):
                    a0, a1 = 1 + r_ * n1 + i, 1 + r_ * n1 + j
                    ff += [(a0, a1, a1 + n1), (a0, a1 + n1, a0 + n1)]
            vv = np.array(vv)
            rr = np.linalg.norm((vv - c - V(k.get('gaze', 0) * .02, 0, k.get('gazey', 0) * .02))[:, [0, 2]], axis=1)
            ec = np.tile(srgb('#C9C4B8'), (len(vv), 1))
            ec[rr < .044] = k.get('iris', srgb('#6E7F86'))
            ec[rr < .020] = srgb('#1B1A1A')
            ef = np.array(ff)
            n0 = np.cross(vv[ef[0, 1]] - vv[ef[0, 0]], vv[ef[0, 2]] - vv[ef[0, 0]])
            if n0[1] < 0:
                ef = ef[:, ::-1]
            s.parts.append(Part('eye', M(vv), ef, ec, group=group, ao=.4))
        s.hair(W, M, group)

    def hair(s, W, M, group):
        k, hh = s.k, s.hh
        st = k['style']
        hc = HAIR[k['hair']]
        rng = np.random.RandomState(sum(map(ord, s.name)))
        locks = []
        if st == 'long':          # ниже плеч, пробор слева
            for j in range(26):
                th = lerp(-2.30, 2.30, j / 25)       # 0 = затылок
                x, y = math.sin(th), -math.cos(th)
                fr = max(0, abs(th) - 1.5) / .8
                top = V(.05 + .05 * x, -.03 + .10 * y, .515)
                mid = V((.385 + .02 * fr) * np.sign(x) * abs(x) ** .8, -.06 + .45 * y, .16)
                low = V(.40 * np.sign(x) * abs(x) ** .6, -.07 + .40 * y - .02 * fr, -.30)
                ln = -.86 + .10 * abs(math.sin(th)) + rng.uniform(-.05, .04)
                if abs(th) > 2.25:
                    ln = -.70 + rng.uniform(-.05, .05)
                end = V(.37 * np.sign(x) * abs(x) ** .7 + rng.uniform(-.02, .02), -.10 + .36 * y + (.12 if abs(th) > 1.7 else 0), ln)
                locks.append(([top, V(.245 * x + .02, -.05 + .30 * y, .435), mid, low, end], (.045, .062, .066, .068, .018)))
        elif st == 'bob':
            for j in range(22):
                th = lerp(-2.4, 2.4, j / 21)
                x, y = math.sin(th), -math.cos(th)
                locks.append(([V(.03 * x, .05 * y, .50), V(.27 * x, -.05 + .30 * y, .38), V(.385 * x, -.06 + .46 * y, .10), V(.38 * x, -.07 + .42 * y, -.22), V(.31 * x, -.06 + .36 * y, -.36)], (.07, .085, .078, .072, .02)))
        elif st in ('short', 'crop'):
            m = .035 if st == 'crop' else .06
            for j in range(64 if st == 'short' else 0):
                u = rng.uniform(0, 1)
                th = rng.uniform(-math.pi, math.pi)
                g = math.acos(1 - u * 1.05)
                if abs(th) > 2.2 and g > 1.0:
                    continue
                d = V(math.sin(g) * math.sin(th), -math.sin(g) * math.cos(th), math.cos(g))
                p0 = V(0, -.06, .12) + d * V(.36, .44, .39)
                dr = norm(V(d[0] * .6 + rng.uniform(-.4, .4), .45 + rng.uniform(-.4, .4) if d[1] > -.2 else -.3, -.55 + rng.uniform(-.3, .5)))
                locks.append(([p0, p0 + (dr * .6 + d * .5) * .09, p0 + (dr * .95 + d * .25) * .17], (.055, .048, .012)))
        elif st == 'bun':
            for j in range(18):
                th = lerp(-2.5, 2.5, j / 17)
                x, y = math.sin(th), -math.cos(th)
                locks.append(([V(.06 * x, .34 * max(0, y) + .02, .44), V(.36 * x, -.06 + .42 * y, .22), V(.28 * x, -.30, -.02), V(0, -.50, -.04)], (.05, .055, .05, .04)))
            locks.append(([V(-.06, -.52, .0), V(.06, -.55, -.02)], (.13, .13)))
        curves = [(catmull(p, 9 if st != 'short' else 6), curve(np.linspace(0, len(r) - 1, 9 if st != 'short' else 6), list(enumerate(r)))) for p, r in locks]

        def sdf(p):
            q = W(p)
            line = np.where(np.abs(q[:, 0]) < .30, .285, .10) + .05 * np.abs(q[:, 0])     # линия роста
            sh = ellipsoid(q, (0, -.065, .125), V(.372, .455, .402) + (.02 if st in ('short', 'bun') else 0) - (.004 if st == 'crop' else 0))
            sh = smax(sh, -(q[:, 2] - np.where(q[:, 1] > .06, line, -.30 + .9 * np.maximum(q[:, 1] + .10, 0))), .03)
            sh = smax(sh, -(ellipsoid(q, (0, -.06, .10), (.30, .38, .33))), .02)
            if st == 'crop':
                sh = sh - .010 * noise(q, .035)
            d = sh
            for P, r in curves:
                lo, hi = P.min(0) - .16, P.max(0) + .16
                m = ((q > lo) & (q < hi)).all(1)
                if m.any():
                    qq = q[m]
                    g = np.full(len(qq), 1e9)
                    for a, b, ra, rb in zip(P[:-1], P[1:], r[:-1], r[1:]):
                        g = np.minimum(g, capsule(qq, a, b, ra, rb))
                    d[m] = smin(d[m], g, .022)
            return d * hh
        ext = -1.15 if st == 'long' else -.7
        lo, hi = corners(M, (-.75, -.85, ext), (.75, .7, .85))
        v, t = part_sdf(sdf, lo, hi, .026 * hh, {'long': 3000, 'bob': 2000, 'short': 1700, 'crop': 800, 'bun': 1400}[st], smooth=1)
        q = W(v)
        th = np.arctan2(q[:, 0], -q[:, 1])
        strand = .5 + .5 * np.sin(th * 34 + 3 * noise(q, .3) + q[:, 2] * 3)
        col = hc[None] * (.78 + .34 * strand + .12 * noise(q, .15))[:, None]
        s.parts.append(Part('hair', v, t, col, sdf=sdf, group=group, sharp=70))
        s.hat(W, M, group)

    def hat(s, W, M, group):
        k, hh = s.k, s.hh
        if not k['cap']:
            return
        c = FAB[k['capc']]
        kind = k['cap']

        def f(p):
            q = W(p)
            if kind == 'knit':
                d = ellipsoid(q, (0, -.07, .17), (.425, .505, .47))
                d = smax(d, -(q[:, 2] - .17 - .06 * q[:, 1]), .02)
                band = np.abs(q[:, 2] - .22 - .06 * q[:, 1]) - .055
                b = smax(ellipsoid(q, (0, -.07, .17), (.455, .535, .50)), band, .02)
                d = smin(d, b, .015) - .006 * np.sin(np.arctan2(q[:, 0], q[:, 1] + .07) * 30) * (q[:, 2] < .33)
                return smin(d, sphere(q, (0, -.10, .70), .105) - .02 * noise(q, .05), .02) * hh
            if kind == 'peak':        # форменная фуражка
                d = rcyl(q, V(0, -.06, .30), .425, .09, .03, (1, 1.16))
                d = smin(d, rcyl(q + V(0, 0, .12 * 0) , V(0, -.05, .47), .50, .065, .05, (1, 1.12)), .06)
                vis = smax(ellipsoid(q, (0, .33, .175), (.36, .27, .075)), -ellipsoid(q, (0, .30, .115), (.36, .27, .075)), .008)
                return np.minimum(d, smax(vis, -(q[:, 1] - .22), .01)) * hh
            if kind == 'scarf':       # платок
                d = ellipsoid(q, (0, -.08, .10), (.42, .50, .455))
                d = smin(d, ellipsoid(q, (0, -.16, -.24), (.33, .36, .34)), .12)
                d = smax(d, -ellipsoid(q, (0, .42, -.08), (.275, .40, .36)), .03)
                d = smin(d, capsule(q, (-.03, .29, -.50), (.05, .30, -.50), .055), .04)
                d = smin(d, capsule(q, (0, .28, -.52), (.09, .27, -.70), .04, .02), .02)
                d = smin(d, capsule(q, (0, .28, -.52), (-.08, .28, -.68), .04, .02), .02)
                return (d - .010 * noise(q, .12)) * hh
            if kind == 'flat':        # кепка
                d = ellipsoid(q, (0, -.04, .37), (.47, .56, .17))
                d = smin(d, ellipsoid(q, (0, -.06, .26), (.41, .49, .16)), .05)
                return smin(d, ellipsoid(q, (0, .42, .275), (.27, .19, .035)), .03) * hh
        lo, hi = corners(M, (-.75, -.8, -.9), (.75, .8, .95))
        v, t = part_sdf(f, lo, hi, .026 * hh, 1100, smooth=1)
        q = W(v)
        col = np.tile(c, (len(v), 1))
        if kind == 'peak':
            col[(q[:, 2] < .385) & (q[:, 1] < .43) & (q[:, 2] > .2)] *= .6
            col[(q[:, 1] > .24) & (q[:, 2] < .25)] = srgb('#24211F')
        if kind == 'knit':
            col[np.abs(q[:, 2] - .22 - .06 * q[:, 1]) < .065] *= 1.35
        s.parts.append(Part('hat', v, t, np.clip(col, 0, 1), sdf=f, group=group))

    def add(s, v, t, c, group='Body', **k):
        s.parts.append(Part('prop', v, t, np.asarray(c, F), group=group, **k))

    def build(s, pivots=None, ao=True, extra=None):
        s.body(); s.legs(); s.hands(); s.head()
        for p in s.props:
            p(s)
        cull_hidden(s.parts)
        s.parts = [p for p in s.parts if len(p.t)]
        if ao:
            apply_ao(s.parts, bake_ao(s.parts, rays=28, dist=.30, extra=extra), .75)
        groups = {}
        for p in s.parts:
            groups.setdefault(p.group, []).append(p)
        obs = []
        for g, ps in groups.items():
            piv = (0, 0, 0) if g == 'Body' else (pivots or {}).get(g, s.neck + s.tu * .02 * s.H if g == 'Head' else (0, 0, 0))
            obs.append(build_object(s.name if g == 'Body' else s.name + '_' + g, ps, piv))
        for o in obs[1:]:
            if o.name.startswith(s.name + '_'):
                pass
        return obs


def corners(M, a, b):
    q = M([[x, y, z] for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])])
    return q.min(0), q.max(0)


def rcyl(q, c, r, h, b, sc=(1, 1)):
    p = q - c
    d = np.sqrt((p[:, 0] / sc[0]) ** 2 + (p[:, 1] / sc[1]) ** 2)
    a, e = d - (r - b), np.abs(p[:, 2]) - (h - b)
    return np.minimum(np.maximum(a, e), 0) + np.hypot(np.maximum(a, 0), np.maximum(e, 0)) - b
