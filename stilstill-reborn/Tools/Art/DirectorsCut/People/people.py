# -*- coding: utf-8 -*-
"""Все люди отголоска. blender -b --python people.py -- [имена]"""
import sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figures import *
import view

METAL, DARK, GLOW = srgb('#6C6A62'), srgb('#2E2B28'), srgb('#FFE2A6')


def lathe(c, prof, n=14, axis=(0, 0, 1), x=None):
    R = frame(axis, x)
    v, f = [], []
    for r, h in prof:
        for i in range(n):
            a = 2 * math.pi * i / n
            v.append(np.asarray(c, F) + R @ V(r * math.cos(a), r * math.sin(a), h))
    m = len(prof)
    for k in range(m - 1):
        for i in range(n):
            j = (i + 1) % n
            a, b, d, e = k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i
            f += [(a, b, d), (a, d, e)]
    for i in range(1, n - 1):
        f += [(0, i + 1, i), ((m - 1) * n, (m - 1) * n + i, (m - 1) * n + i + 1)]
    return np.array(v), np.array(f)


def lantern(hand, sc=1.0):
    """фонарь висит под кистью"""
    def g(s):
        c = s.grip[hand][0] + V(0, 0, -.30) * sc
        q = lambda pr: [(a * sc, b * sc) for a, b in pr]
        s.add(*lathe(c, q([(.055, 0), (.066, .006), (.066, .040), (.050, .050)])), METAL)
        s.add(*lathe(c, q([(.043, .050), (.056, .085), (.056, .120), (.040, .165)])), GLOW, ao=0)
        s.add(*lathe(c, q([(.046, .163), (.052, .170), (.034, .200), (.020, .222), (.020, .232)])), METAL)
        a = np.linspace(-1.35, 1.35, 13)
        s.add(*tube([c + V(math.sin(t) * .062, 0, .175 + math.cos(t) * .125) * sc for t in a], .0035 * sc, 5), DARK)
        for t in (0, math.pi / 2, math.pi, 3 * math.pi / 2):
            o = V(math.cos(t), math.sin(t), 0) * .062 * sc
            s.add(*tube([c + o + V(0, 0, .04) * sc, c + o + V(0, 0, .175) * sc], .0028 * sc, 4), DARK)
    return g


def bag(s):
    """почтовая сумка на ремне"""
    c = s.P - s.right * .17 * s.H * .62 + s.front * .02 - V(0, 0, .03)
    R = np.stack([s.front, s.right, V(0, 0, 1)], 1)
    s.add(*box(c, (.15, .045, .115), R, .018), FAB['brown'])
    s.add(*box(c - s.right * .036 + V(0, 0, .035), (.155, .018, .085), R, .012), FAB['brown'] * .82)
    pts = [c + V(0, 0, .10) + s.front * .12, s.C - s.tr * .02 * s.H + s.tf * .078 * s.H - s.tu * .10 * s.H, s.C + s.tr * .072 * s.H + s.tf * .03 * s.H + s.tu * .014 * s.H,
           s.C + s.tr * .055 * s.H - s.tf * .072 * s.H - s.tu * .02 * s.H, c + V(0, 0, .10) - s.front * .10]
    s.add(*tube(catmull(pts, 22), .013, 5, side=s.tr, flat=.45), FAB['brown'] * .7)


def suitcase(hand):
    def g(s):
        h = s.grip[hand][0]
        R = np.stack([s.front, s.right, V(0, 0, 1)], 1)
        c = h - V(0, 0, .205)
        s.add(*box(c, (.235, .075, .155), R, .02), FAB['brown'] * 1.1)
        for o in (-.13, .13):
            s.add(*box(c + s.front * o, (.016, .079, .159), R, .006), FAB['brown'] * .65)
        s.add(*tube([h + s.front * x - V(0, 0, .012 + 3.2 * x * x) for x in np.linspace(-.075, .075, 9)], .009, 6), DARK)
    return g


def rod(hand, lo, hi, r, c, tilt=(0, 0, 1)):
    def g(s):
        p = s.grip[hand][0]
        s.add(*tube([p + norm(V(*tilt)) * lo, p + norm(V(*tilt)) * hi], r, 8), c)
    return g


def slab(pts, half, c, axes=None):
    def g(s):
        p = pts(s)
        R = axes(s) if axes else np.eye(3)
        s.add(*box(p, half, R, .002), c)
    return g


def ball(s):
    c = (s.grip[0][0] + s.grip[1][0]) / 2 + s.front * .025
    v, t = part_sdf(lambda p: sphere(p, c, .108), c - .14, c + .14, .014, 420)
    q = norm(v - c)
    s.add(v, t, np.where((np.abs(q[:, 2]) < .28)[:, None], srgb('#8C4A3C'), srgb('#B9AE94')))


FIG = {}


def fig(f):
    FIG[f.__name__] = f
    return f


AL = dict(topc='raincoat', hair='alice', style='long', hood=True, bootc='rubber', headsplit=True, face=1.5, iris=srgb('#7D8C92'))
MK = dict(topc='red', hair='fair', style='crop', cap='knit', capc='cream', bottomc='wool', bootc='rubber', hem=.24, face=1.2)
MR = dict(adult=True, topc='post', hair='mara', style='bun', bottomc='dark', bootc='dark', hem=.66, belt=True, boot=.13, face=1.2)


@fig
def AliceStand():
    s = Fig('AliceStand', 1.38, **AL)
    return s.pose(head=(0, 3, 0), hands=((.150, .05, .47), (-.150, .03, .47)), feet=((.055, .01, .042), (-.055, -.015, .042)))


@fig
def AliceSit():
    s = Fig('AliceSit', 1.38, **AL)
    s.k['fists'] = (.95, .25)
    s.pose(pelvis=(0, 0, .345), lean=9, feet=((.075, .275, .042), (-.065, .235, .042)), hands=((.095, .285, .545), (-.105, .262, .538)),
           elbows=(V(.9, -.5, -.5), V(-.9, -.5, -.5)), head=(-4, 12, 4), palms=(V(-.5, 0, -1), V(0, 0, -1)))
    s.k['handdir'] = (V(-.35, 1, -.10), V(.55, .9, -.05))
    s.props = [lambda s: s.add(*tube([s.grip[0][0] + V(-.02, .045, -.050), s.grip[0][0] + V(.03, -.045, .085)], .0045, 6), srgb('#B98A3E'))]
    return s


@fig
def AliceLead():
    s = Fig('AliceLead', 1.38, **AL)
    s.k['fists'] = (.35, .55)
    return s.pose(lean=6, twist=14, feet=((.045, .165, .055), (-.045, -.19, .085)), footpitch=(-14, 34), pelvis=(0, 0, .505),
                  hands=((.17, .16, .60), (-.12, -.235, .55)), elbows=(V(.6, -1, -.3), V(-.6, -.6, -.3)), head=(-22, 0, 0))


@fig
def AliceSwing():
    s = Fig('AliceSwing', 1.38, **AL)
    s.k['fists'] = (.95, .95)
    s.pose(pelvis=(0, 0, .36), lean=-14, feet=((.05, .40, .20), (-.05, .37, .175)), footpitch=(-20, -14),
           hands=((.165, .06, .70), (-.165, .06, .70)), elbows=(V(.8, -.8, -.7), V(-.8, -.8, -.7)), head=(0, -10, 0))
    s.k['handdir'] = (V(-.1, .25, 1), V(.1, .25, 1))
    return s


@fig
def MikkelWalk():
    s = Fig('MikkelWalk', 1.24, **MK)
    s.k['fists'] = (.5, .3)
    return s.pose(lean=10, feet=((.05, -.14, .075), (-.05, .15, .048)), footpitch=(26, -8), pelvis=(0, 0, .50),
                  hands=((.12, .235, .63), (-.165, -.05, .48)), elbows=(V(.7, -.8, -.5), V(-.7, -.9, 0)), head=(10, 16, 6))


@fig
def MikkelSit():
    s = Fig('MikkelSit', 1.24, **MK)
    s.k['eyes'] = .012
    s.k['fists'] = (.4, .4)
    return s.pose(pelvis=(0, 0, .365), lean=4, side=9, feet=((.075, .25, .045), (-.07, .29, .042)), hands=((.055, .20, .47), (-.045, .215, .455)),
                  elbows=(V(1, -.4, -.4), V(-1, -.4, -.4)), head=(14, 24, 16), palms=(V(-.4, -.2, 1), V(0, 0, -1)))


@fig
def MaraWalk():
    s = Fig('MaraWalk', 1.68, cap='peak', capc='post', **MR)
    s.k['fists'] = (.95, .4)
    s.props = [bag, lantern(0)]
    return s.pose(lean=5, feet=((.05, .15, .050), (-.05, -.17, .075)), footpitch=(-10, 30), pelvis=(0, 0, .508),
                  hands=((.175, .22, .715), (-.13, -.12, .47)), elbows=(V(1, -.7, -.6), V(-.5, -1, 0)), head=(18, 4, 0))


@fig
def MaraSit():
    s = Fig('MaraSit', 1.68, cap='peak', capc='post', **MR)
    s.k['fists'] = (.5, .3)
    s.k['eyes'] = .018
    return s.pose(pelvis=(0, 0, .285), lean=3, feet=((.055, .285, .042), (-.055, .27, .042)), hands=((.055, .225, .375), (-.05, .245, .37)),
                  elbows=(V(1, -.5, -.3), V(-1, -.5, -.3)), head=(-22, 16, -5), palms=(V(-.3, 0, -1), V(.2, 0, -1)))


@fig
def MaraLetter():
    s = Fig('MaraLetter', 1.68, cap='peak', capc='post', **MR)
    s.k['fists'] = (.42, .35)
    s.pose(lean=3, twist=-10, feet=((.05, .04, .042), (-.07, -.05, .042)), hands=((.045, .285, .80), (-.10, .20, .60)),
           elbows=(V(1, -.3, -1), V(-1, -.5, -.6)), head=(-2, -2, 0), palms=(V(-1, 0, -.1), V(.6, 0, .8)))
    s.props = [bag, slab(lambda s: s.grip[0][0] + V(-.012, .075, .012), (.0025, .075, .052), srgb('#D8CDB0'), lambda s: rot((1, 0, 0), 6))]
    return s


@fig
def DutyValve():
    s = Fig('DutyValve', 1.78, adult=True, topc='dark', hair='dark', style='crop', cap='flat', capc='wool', bottomc='jeans', bootc='rubber', hem=.22, boot=.20)
    s.k['fists'] = (1, 1)
    return s.pose(lean=16, feet=((.09, -.13, .042), (-.085, .075, .042)), pelvis=(0, -.04, .485), hands=((.115, .285, .655), (-.115, .275, .575)),
                  elbows=(V(1, -.4, -.6), V(-1, -.4, -.8)), head=(0, 12, 0), palms=(V(-.2, .5, -1), V(.2, .5, 1)), footyaw=(24, -4))


@fig
def DutyClerk():
    """У сходней: читает список"""
    s = Fig('DutyClerk', 1.78, adult=True, topc='green', hair='dark', style='crop', cap='peak', capc='green', bottomc='dark', bootc='dark', hem=.62, belt=True)
    s.k['fists'] = (.8, .45)
    s.pose(feet=((.07, .03, .042), (-.07, -.03, .042)), hands=((.055, .175, .665), (-.075, .185, .625)), elbows=(V(1, -.4, -.8), V(-1, -.3, -.8)),
           head=(-4, 26, 0), palms=(V(-.4, .2, -1), V(.4, -.1, 1)))
    s.k['handdir'] = (V(-.6, .9, -.2), V(.5, .9, .1))
    s.props = [slab(lambda s: (s.grip[0][0] + s.grip[1][0]) / 2 + V(0, .055, .006), (.115, .155, .004), FAB['brown'], lambda s: rot((1, 0, 0), 24)),
               slab(lambda s: (s.grip[0][0] + s.grip[1][0]) / 2 + V(0, .053, .013), (.10, .138, .0025), srgb('#D8CDB0'), lambda s: rot((1, 0, 0), 24))]
    return s


@fig
def WaitWoman():
    s = Fig('WaitWoman', 1.62, adult=True, topc='brown', hair='grey', style='crop', cap='scarf', capc='cream', bottomc='dark', bootc='dark', hem=.72, flare=.03, boot=.12, fat=1.1)
    s.k['fists'] = (.7, .6)
    return s.pose(lean=3, hands=((.030, .118, .515), (-.028, .125, .525)), elbows=(V(1, -.3, -.3), V(-1, -.3, -.3)), head=(-12, 14, 3),
                  palms=(V(-.3, -1, 0), V(.3, -1, 0)))


@fig
def WaitMan():
    s = Fig('WaitMan', 1.76, adult=True, topc='grey', hair='grey', style='crop', cap='flat', capc='dark', bottomc='dark', bootc='dark', hem=.55, boot=.08)
    s.k['fists'] = (.95, .5)
    s.props = [suitcase(0)]
    return s.pose(side=-2, feet=((.065, .02, .042), (-.065, -.05, .042)), hands=((.165, .015, .440), (-.155, .04, .47)), head=(16, 4, 0))


@fig
def WaitGirl():
    s = Fig('WaitGirl', 1.52, topc='navy', hair='dark', style='bob', bottomc='dark', bootc='dark', hem=.45, boot=.10, face=1.2)
    s.k['fists'] = (.6, .35)
    return s.pose(feet=((.05, .02, .042), (-.05, -.02, .042)), hands=((.06, .13, .60), (-.155, .03, .47)), elbows=(V(1, -.4, -.6), None or V(-.35, -1, 0)),
                  head=(6, 8, -4), palms=(V(-.3, -1, .1), V(1, 0, 0)))


@fig
def DanRun():
    s = Fig('DanRun', 1.52, topc='green', hair='dan', style='short', bottomc='jeans', bootc='brown', hem=.16, boot=.07, face=1.2)
    s.k['fists'] = (.8, .8)
    return s.pose(lean=17, twist=-16, pelvis=(0, 0, .52), feet=((.045, .235, .115), (-.045, -.285, .235)), footpitch=(-18, 72),
                  hands=((.15, -.13, .60), (-.12, .19, .69)), elbows=(V(.5, -1, .1), V(-.6, -.7, -1)), head=(22, 2, -4))


@fig
def NoraRun():
    s = Fig('NoraRun', 1.48, topc='blue', hair='nora', style='short', bottomc='wool', bootc='dark', hem=.14, boot=.07, face=1.2)
    s.k['fists'] = (.8, .4)
    return s.pose(lean=14, twist=18, pelvis=(0, 0, .53), feet=((.045, -.27, .215), (-.045, .225, .085)), footpitch=(66, -16),
                  hands=((.125, .205, .70), (-.16, -.13, .62)), elbows=(V(.6, -.7, -1), V(-.5, -1, .1)), head=(-10, -4, 5))


def rider(name, **k):
    s = Fig(name, 1.52, hem=.12, boot=.07, face=1.2, **k)
    s.k['fists'] = (.95, .95)
    q = 1 / 1.52
    s.pose(pelvis=(0, -.21 * q, .90 * q), lean=24, feet=((.105 * q, .06 * q, .19 * q), (-.105 * q, .03 * q, .50 * q)), footpitch=(6, 8),
           hands=((.25 * q, .375 * q, .985 * q), (-.25 * q, .375 * q, .985 * q)), elbows=(V(.8, -.3, -.9), V(-.8, -.3, -.9)),
           knees=(V(.15, 1, .2), V(-.15, 1, .2)), head=(0, -12, 0), palms=(V(0, 0, -1), V(0, 0, -1)))
    return s


@fig
def DanBike():
    return rider('DanBike', topc='green', hair='dan', style='short', bottomc='jeans', bootc='brown')


@fig
def NoraBike():
    return rider('NoraBike', topc='blue', hair='nora', style='short', bottomc='wool', bootc='dark')


@fig
def DanStand():
    """Дан, тринадцать лет, у сходней: оборачивается"""
    s = Fig('DanStand', 1.52, topc='green', hair='dan', style='short', bottomc='jeans', bootc='brown', hem=.16, boot=.07, face=1.3)
    return s.pose(twist=-14, feet=((.055, .07, .042), (-.055, -.06, .042)), hands=((.15, .06, .52), (-.14, -.03, .50)), head=(-48, 2, 0))


@fig
def KidCrouch():
    """Элис рисует мелом на доске/камне"""
    s = Fig('KidCrouch', 1.30, **{**AL, 'headsplit': False})
    s.k['fists'] = (.85, .3)
    s.k['hem'] = .24
    return s.pose(pelvis=(0, -.06, .155), lean=26, feet=((.075, .07, .042), (-.075, -.02, .058)), footpitch=(0, 20), knees=(V(.35, 1, .5), V(-.35, 1, .4)),
                  hands=((.075, .29, .10), (-.10, .20, .22)), elbows=(V(.8, -.6, .3), V(-1, 0, .2)), head=(0, 30, 6), palms=(V(-.3, 0, -1), V(0, 0, -1)))


@fig
def BoyBall():
    s = Fig('BoyBall', 1.34, topc='cream', hair='fair', style='short', bottomc='navy', bootc='brown', hem=.12, boot=.07, face=1.2)
    s.k['fists'] = (.3, .3)
    s.props = [ball]
    return s.pose(lean=-3, feet=((.06, .03, .042), (-.06, -.04, .042)), hands=((.092, .165, .565), (-.092, .165, .565)), elbows=(V(1, -.7, -.5), V(-1, -.7, -.5)),
                  head=(12, 6, 0), palms=(V(-1, .1, 0), V(1, .1, 0)))


@fig
def MotherCoat():
    """Мать застёгивает/держит куртку ребёнка"""
    s = Fig('MotherCoat', 1.67, adult=True, topc='wool', hair='mara', style='bob', bottomc='dark', bootc='dark', hem=.70, flare=.03, boot=.05, face=1.3)
    s.k['fists'] = (.8, .8)

    def jacket(s):
        a, b = s.grip[0][0], s.grip[1][0]
        c = (a + b) / 2 + V(0, .03, -.23)
        f = lambda p: smin(smin(rbox(p, c, (.145, .035, .24), .03) - .012 * np.sin(p[:, 0] * 46) * np.clip((c[2] + .2 - p[:, 2]) * 2.2, 0, 1),
                                capsule(p, a + V(.01, .03, -.02), a + V(.055, .03, -.36), .042, .036), .03),
                           capsule(p, b + V(-.01, .03, -.02), b + V(-.055, .03, -.36), .042, .036), .03)
        v, t = part_sdf(f, c - V(.32, .16, .36), c + V(.32, .16, .36), .012, 700)
        s.add(v, t, np.tile(FAB['green'], (len(v), 1)))
    s.props = [jacket]
    return s.pose(lean=4, feet=((.05, .03, .042), (-.05, -.03, .042)), hands=((.095, .215, .665), (-.095, .215, .665)), elbows=(V(1, -.5, -.6), V(-1, -.5, -.6)),
                  head=(0, 20, 0), palms=(V(-.4, .6, -.6), V(.4, .6, -.6)))


if __name__ == '__main__':
    want = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    want = want or list(FIG)
    reset()
    objs, total = [], 0
    t0 = time.time()
    for i, n in enumerate(want):
        s = FIG[n]()
        ob = s.build()
        export_fbx(os.path.join(EXPORT, n + '.fbx'), ob)
        total += sum(len(o.data.polygons) for o in ob)
        for o in ob:
            o.location.x += (i % 7) * 1.05
            o.location.y -= (i // 7) * 2.6
        objs += ob
    if os.environ.get('NOVIEW') == '1': print('ok', len(want)); sys.exit()
    if os.environ.get('NOVIEW'): ROW = os.environ['NOVIEW']
    print('people', len(want), total, round(time.time() - t0, 1))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'people.blend'), compress=True)
    view.stage()
    R = os.path.join(HERE, '..', 'Review')
    w = min(6, len(want) - 1) * 1.05 / 2
    n = 0
    for r in range((len(want) + 6) // 7):
        for a in (1, -1):
            n += 1
            for o in objs: o.hide_render = abs(o.location.y + r * 2.6) > 1.2
            view.shot(R + '/t%d.png' % n, (w + (1.5 if a > 0 else -1.5), -r * 2.6 + 5.2 * a, 1.5), (w, -r * 2.6, .82), 34, (1500, 620))
    print('shots', n)
