import sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figures import *
import view
reset()
t0 = time.time()
a = Fig('AliceStand', 1.38, hood=True, headsplit=True, topc='raincoat')
a.pose(head=(8, 4, 3), hands=((.150, .06, .47), (-.150, .04, .47)))
oa = a.build()
print('alice', time.time() - t0, sum(len(o.data.polygons) for o in oa))
b = Fig('Duty', 1.78, adult=True, topc='post', style='crop', hair='dark', cap='peak', capc='post', hem=.60, belt=True, bootc='dark')
b.pose(feet=((.06, .10, .042), (-.06, -.08, .042)), hands=((.16, .22, .60), (-.155, .02, .46)), head=(0, 10, 0))
ob = b.build()
for o in ob: o.location.x += 1.1
print('duty', time.time() - t0, sum(len(o.data.polygons) for o in ob))
view.stage()
R = os.path.join(HERE, '..', 'Review')
view.shot(R + '/t1.png', (1.7, 3.6, 1.35), (.5, 0, .85), 50, (900, 900))
view.shot(R + '/t2.png', (.32, 1.0, 1.28), (0, .0, 1.22), 62, (900, 900))
view.shot(R + '/t3.png', (-1.6, -3.4, 1.5), (.5, 0, .85), 50, (900, 900))
view.shot(R + '/t4.png', (1.35, 1.1, 1.62), (1.1, .0, 1.58), 62, (900, 900))
