"""Blender 5.3, background factory-startup. Run from repository root.
All geometry in millimetres, Unity coordinates (+Y height, -Z front).
"""
import bpy, math, bmesh
from mathutils import Vector, Matrix
from pathlib import Path
from math import sin,cos,pi,exp
if not bpy.app.background: raise RuntimeError("Run in background only")
bpy.ops.wm.read_factory_settings(use_empty=True)
base=Path('unity-project/stilstill/Assets/_Game/Art/Prologue')
parts={}
def finish(obj,key,r=0):
 if r:
  b=obj.modifiers.new('Rolled edges','BEVEL');b.width=r;b.segments=4;b.limit_method='ANGLE';b.angle_limit=.55;b.harden_normals=True
  for f in obj.data.polygons:f.use_smooth=True
  w=obj.modifiers.new('Face normals','WEIGHTED_NORMAL');w.keep_sharp=True
 bpy.context.view_layer.update();ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();m.calc_loop_triangles();mat=obj.matrix_world
 v,fs=parts.setdefault(key,({},[]))
 for tri in m.loop_triangles:
  ids=[]
  for l in tri.loops:
   x,y,z=mat@m.vertices[m.loops[l].vertex_index].co;a,b,c=mat.to_3x3()@m.corner_normals[l].vector
   k=tuple(round(f,7) for f in (-x*.001,y*.001,z*.001,-a,b,c));ids.append(v.setdefault(k,len(v)))
  fs.append(ids[::-1])
 ev.to_mesh_clear()
 bpy.data.objects.remove(obj,do_unlink=True)
def box(p,d,angle=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=d;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.z=angle;return o
def cyl(p,r,h,axis='z',count=32):
 bpy.ops.mesh.primitive_cylinder_add(vertices=count,radius=r,depth=h,location=p,rotation={'z':(0,0,0),'y':(pi/2,0,0),'x':(0,pi/2,0)}[axis]);return bpy.context.object

def export(asset):
 with (base/('Props/'+asset+'.obj')).open('w',newline='\n') as f:
  offset=1
  for name,(v,fs) in parts.items():
   print(name,len(v),len(fs));f.write('g '+name+'\n')
   for x,y,z,*_ in v:f.write('v %.7f %.7f %.7f\n'%(x,y,z))
   for *_,x,y,z in v:f.write('vn %.5f %.5f %.5f\n'%(x,y,z))
   # Project knit stitches around the cap/scarf, not through the front and back.
   wrap=name in ('WatchCap','Ribbing','Scarf','ScarfFold','Welt')
   uv=[]
   for x,y,z,*_ in v:
    if wrap:
     u=math.atan2(-x-.026,-z-.08)/(2*pi)+.5
     h=(y-.025*sin(u*6.28))*1.22 if name.startswith('Scarf') else y
     uv.append((u*6,h*7.7))
    elif name=='Chimney':uv.append((x*6,y*6))
    elif name in ('Drape','Hem','Teak','Bark','Edge'):
     uv.append(((-x+z*.37)*2.5,y*2.5))
    else:uv.append(((-x+z*.42)*6,(y+z*.23)*6))
   for u,h in uv:f.write('vt %.5f %.5f\n'%(u,h))
   for face in fs:f.write('f '+' '.join(f'{i+offset}/{i+offset}/{i+offset}' for i in face)+'\n')
   offset+=len(v)
 parts.clear()

def loft(key, rings):
 n=len(rings[0]); end=(len(rings)-1)*n
 faces=[(i+j,i+(j+1)%n,i+(j+1)%n+n,i+j+n) for i in range(0,end,n) for j in range(n)]
 faces.extend([tuple(range(n)),tuple(range(end,end+n))])
 m=bpy.data.meshes.new(key);m.from_pydata([p for ring in rings for p in ring],[],faces)
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
 for f in m.polygons:f.use_smooth=len(f.vertices)==4
 o=bpy.data.objects.new(key,m);bpy.context.collection.objects.link(o);finish(o,key)

def angles(n):return [2*pi*k/n for k in range(n)]
def cord(key,path,r,n=8,depth=1):
 pts=list(map(Vector,path));rings=[];axis=Vector((0,0,1))
 for i,p in enumerate(pts):
  tangent=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  if abs(tangent.dot(axis))>.99:axis=Vector((1,0,0))
  u=tangent.cross(axis).normalized();axis=u.cross(tangent).normalized()
  radius=r[i] if isinstance(r,list) else r
  rings.append([p+radius*(u*cos(a)+axis*depth*sin(a)) for a in angles(n)])
 loft(key,rings)

def ball(key,x,y,z,w,h,d,n=16):
 loft(key,[[(x+cos(t)*w*sin(a),y+h*sin(t),z+cos(t)*d*cos(a)) for a in angles(n)] for t in [-1.565,-1.31,-.92,-.53,0,.53,.92,1.31,1.565]])
def torus(key,x,y,z,r,w):
 bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,major_segments=64,minor_segments=8,location=(x,y,z));o=bpy.context.object
 for f in o.data.polygons:f.use_smooth=True
 finish(o,key)

def portrait():
 # Slouched knitted crown. The turned brim is a continuous corrugated surface.
 crown=[]
 for h,w,d,lean in [(1635,115,124,0),(1660,122,128,0),(1680,117,127,0),(1690,118,129,1),(1714,115,125,6),(1733,113,119,12),(1752,106,108,20),(1769,92,93,26),(1780,67,70,30),(1785,39,42,33),(1783,7,9,33)]:
  row=[]
  for a in angles(128):
   fold=(2.7*sin(a*7+h*.014)+1.4*cos(11*a)+1.1*sin(6*a+h*.087))*min(1,w/67)
   row.append((25+lean+(w+fold)*sin(a),h+sin(a)*w*.052, -79+lean*.7-(d+fold)*cos(a)))
  crown.append(row)
 loft('WatchCap',crown)
 for idx,(key,rows) in enumerate([('Ribbing',[(1621,112),(1619,121),(1623,126),(1632,128),(1662,128),(1673,127),(1677,123),(1677,114)]),('Welt',[(1624,126),(1627,128),(1630,126)]),('Welt',[(1665,127),(1668,129),(1671,127)])]):
  loft(key,[[(26+(w+1.5*cos(64*a))*sin(a),h+4*sin(a)-3*cos(a),-80-(w+4+1.5*cos(64*a))*cos(a)) for a in angles(256)] for h,w in rows])
 def patch(x,y,z):
  a=-.54;return (26+131*sin(a)+x*cos(a)+z*sin(a),1643+y,-80-135*cos(a)+x*sin(a)-z*cos(a))
 tag=box(patch(0,0,1),(36,37,5));tag.rotation_euler.y=.54;finish(tag,'Hide',2.2)
 for s in [-1,1]:
  for t in [-1,1]:ball('Badge',*patch(14*s,14*t,4),1.32,1.32,1.32,8)
  cord('Badge',[patch(0,-11,4),patch(6*s,-9,4),patch(10*s,-4,4),patch(10*s,-1,4)],[1.5,1.5,1.6,.24])
 cord('Badge',[patch(0,-11,4),patch(0,7,4)],1.35);cord('Badge',[patch(-6,4,4),patch(6,4,4)],1.2)
 cord('Badge',[patch(3*sin(a),9+3*cos(a),4) for a in angles(16)+[0]],1.15)
 # Undercoat, then overlapping S-curved tufts with staggered ends.
 ball('SeaBeard',22,1442,-150,94,79,63,40)
 for side in (-1,1):
  ball('SeaBeard',22+side*69,1464,-130,41,57,48,24)
  for i in range(14):
   u=(i+.35)/14;phase=i*2.39+side; path=[];r=[]
   for j in range(15):
    t=j/14;theta=u*1.35;start=1497+50*u**2;end=1359+61*u+10*sin(phase)
    x=22+side*((99+16*sin(t*pi)-39*t**2)*sin(theta)+9*sin(phase+6*t)*t+6*sin(5*t)*t)-7*t
    y=start+(end-start)*t
    z=-100-(93+35*sin(t*pi*.82)+5*sin(phase))*cos(theta)+17*t**3+6*cos(t*5+phase)-4*side
    path.append((x,y,z));r.append((9.7+3.5*u)*(.29+.92*sin(pi*t**.78)**.65) if j<14 else .55)
   cord(['SeaBeard','Salt','SeaBeard','Ash'][i%4],path,r,10,1.17)
  for i in range(12):
   u=(i+.48)/12;phase=3.1*i+side;path=[];r=[]
   for j in range(14):
    t=j/13;theta=u*1.37
    path.append((22+side*((98+17*sin(t*pi)-23*t)*sin(theta)+8*t*sin(phase+5*t)),1498+46*u*u-(98-20*u+13*sin(i*7+side))*t,-111-(86+36*sin(t*pi*.68))*cos(theta)-7*sin(t*4+phase)-4*side))
    r.append((.35+sin(t*pi)*7.5)*(1-.24*t))
   cord('Salt' if i%3==0 else 'SeaBeard',path,r,9,1.25)
  # Moustache sweeps out from below the nose and curls down over the cheek.
  for k in range(3):
   path=[];r=[]
   for j in range(18):
    t=j/17
    path.append((22+side*(1+75*t-7*k*t),1500+(k-1)*6+8*sin(t*5)-29*t*t+side*1.4,-211-17*sin(t*pi)+24*t*t-4*side-k*2))
    r.append((8+6*sin(pi*t))*(1-t**3)+.45)
   cord(['Ash','Whiskers','Salt'][k],path,r,12,.84)
 # The eyes look towards the lantern. Keep both highlights on the pupil surface.
 for x,y,z in [(-19,1574,-173),(65,1579,-177)]:
  ball('Glint',x-1.6,y+1.6,z-.25,1.22,1.22,.84,10)
 # Raised rivets and rims follow the two existing button rows.
 for x,y,z in [(-56,1092,-180),(-47,1194,-200),(-38,1298,-212),(72,1086,-176),(76,1188,-195),(78,1292,-208)]:
  torus('Buttons',x,y,z,10.8,1.7);ball('Buttons',x,y,z,8.4,8.4,2.4)
 # Sloping collar folds. Keep them attached to the torso, not the chin.
 for j in range(3):
  path=[]
  for a in [a+pi for a in angles(72)+[0]]:
   path.append((16+(171-5*j)*sin(a),1391+j*23-47*cos(a)+14*sin(2*a+.5*j),-66-(152-5*j)*cos(a)))
  cord('Scarf' if j!=1 else 'ScarfFold',path,22,12)
 # Boot straps are exported separately for the removable left boot.
 for side,key,z in [(-1,'Right',-45),(1,'Left',-8)]:
  x=side*144
  loft(key+'Strap',[[(x+w*sin(a),h,z-(w+9)*cos(a)) for a in angles(48)] for h,w in [(355,75),(357,81),(361,82),(382,83),(385,82),(387,76)]])
  a=side*.45
  def belt(t,h,d):return (x+(82+d)*sin(a)+t*cos(a),h,z-(91+d)*cos(a)+t*sin(a))
  for sign in (-1,1):
   for t,y,b,h in [(sign*20,371,5,32),(0,371+sign*14,42,5)]:
    obj=box(belt(t,y,3),(b,h,6));obj.rotation_euler.y=-a;finish(obj,key+'Buckle',2)
  obj=box(belt(9,371,6),(26,4,4));obj.rotation_euler.y=-a;finish(obj,key+'Buckle',1.8)
  ball(key+'Buckle',*belt(-37,371,-3),4,4,4,10)
 # Swept side locks soften the transition from the brim to the beard.
 for side in (-1,1):
  for k in range(8):
   ps=[];rs=[]
   for j in range(13):
    t=j/12;a=1.26+.235*k+.19*t+.04*sin(t*7+k)
    ps.append((26+side*(104+10*sin(t*pi))*sin(a),1640-(122+29*cos(k*2))*t,-80-118*cos(a)))
    rs.append(.7+(15+3*sin(k))*sin(pi*(.17+.83*t))**.61)
   cord('Ash' if k%3 else 'SeaBeard',ps,rs,10)
 # Rolled edge and contrasting thread along the scarf, hidden join at the back.
 for j in (0,2):
  path=[]
  for a in [a+pi for a in angles(96)+[0]]:
   path.append((16+(190-5*j)*sin(a),1383+j*31-47*cos(a)+14*sin(2*a+.5*j),-66-(171-5*j)*cos(a)))
  cord('ScarfEdge',path,2.1,6)
 # Wind-swept strands catch key light without a second solid beard shell.
 for side in (-1,1):
  for k in range(13):
   theta=(k+.5)*.094;path=[];rs=[]
   for j in range(13):
    t=j/12;f=theta+.055*sin(k+5*t)
    path.append((22+side*((98+17*sin(t*pi)-29*t)*sin(f)+5*t*sin(6*t+k)),1495+40*theta**2-(114-26*theta+11*cos(k))*t,-111-(100+32*sin(t*pi*.73))*cos(theta)-6*cos(5*t+k)-4*side))
    rs.append(.1+1.6*sin(pi*t)**.64)
   cord('Frost',path,rs,6)
 # Each loose end of the moustache turns slightly upwards.
  for k in range(3):
   cord('Salt',[(22+side*(4+t*71),1498+4*k+6*sin(6*t)-17*t,-217-23*sin(t*pi)+20*t*t-4*side) for t in (j/14 for j in range(15))],[.2+2.3*sin(j*pi/14) for j in range(15)],6)
 export('SM_Seafarer')
portrait()

def cabin():
 # A ship's bulkhead clock between the lantern and the coiled lines.
 x,y=-449,1590
 for z,r,h,key in [(2880,182,85,'Teak'),(2830,168,28,'Hardware'),(2810,158,24,'Iron'),(2795,145,12,'ClockFace')]:
  finish(cyl((x,y,z),r,h,'z',72),key,min(5,h*.4))
 torus('Hardware',x,y,2788,149,8);torus('Hardware',x,y,2785,130,2)
 for i in range(60):
  a=pi*i/30;r=113 if i%5==0 else 120
  finish(box((x+r*sin(a),y+r*cos(a),2786),(8 if i%5==0 else 3,26 if i%5==0 else 10,3),-a),'Iron')
 for a,l,w in [(-1.28,78,10),(1.04,103,7)]:
  finish(box((x+.41*l*sin(a),y+.41*l*cos(a),2779),(w,l*1.17,6),-a),'Iron',2)
 ball('Hardware',x,y,2774,13,13,7)
 # Laid line, a knotted lashing and three painted cork floats.
 for k in range(5):
  cord('Tackle',[(-910+(105+7*k)*sin(a)+k*10,1758+(208+7*k)*cos(a),2774-16*k+sin(2*a+k)*13) for a in angles(60)+[0]],9.4,8)
 for j in range(5):
  cord('Lashing',[(-903+56*sin(a),1893+10*j,2728+70*cos(a)) for a in angles(32)+[0]],5)
 for i in range(3):
  x=-103+57*i;h=1665+i*79;z=2749-29*sin(2*i)
  cord('Tackle',[(-150,2010,2777),(-145,1972,2718),(x-25,1937,z),(x,h+42,z)],4)
  ball('Cork',x,h,z,30,58,30);finish(cyl((x,h+6,z),31,23,'y',24),'Paint',2)
  finish(cyl((x,h+58,z),7,27,'y',12),'Teak',1)
 # Deep stepped casing, metal stays, handles and a soft folded valance.
 for i in (-1,1):
  x=1950+750*i
  finish(box((x,1850,2773),(102,1400,61)),'Teak',9)
  finish(box((x-40*i,1850,2743),(22,1320,21)),'Edge',7)
  for y in (1350,2330):
   finish(box((x,y,2731),(78,98,15)),'Iron',7)
   finish(cyl((x-i*29,y,2717),14,111,'y'),'Hardware',4)
   for s in (-1,1):ball('Hardware',x+i*16,y+29*s,2722,6,6,4)
 for j in range(3):finish(box((1950,2500+34*j,2768-15*j),(1660+42*j,39,100+21*j)),'Teak',9)
 finish(box((1950,1153,2586),(1760,61,24)),'Teak',10)
 finish(box((1950,1186,2576),(1750,14,16)),'Edge',5)
 finish(box((1950,1850,2785),(41,1290,29)),'Teak',7)
 finish(box((1950,1850,2764),(1510,32,28)),'Teak',6)
 finish(box((1950,1848,2740),(64,78,19)),'Hardware',7)
 finish(box((1950,1848,2720),(13,107,21),-.98),'Iron',6)
 finish(cyl((1950,2480,2668),14,1800,'x'),'Hardware',4)
 for s in (-1,1):
  ball('Hardware',1950+s*910,2480,2668,32,25,25)
  # Pleats are modelled on both sides; keep the lamp's path and the lighthouse clear.
  for key,lo,hi in [('Drape',0,1),('Hem',.952,.97),('Hem',.917,.925)]:
   rows=[]
   steps=28 if key=='Drape' else 2
   for j in range(steps+1):
    t=lo+(hi-lo)*j/steps;w=320-210*sin(t*2.35)**2
    def fold(u):return 25*cos(u*24+1.6*t)+8*sin(u*13+t)
    rows.append([(1950+s*(867-u*w),2460-1130*t+18*sin(12*u)*t,2654+fold(u)+( -6 if key=='Hem' else 0)+side) for side in (-2,2) for u in ([k/48 for k in range(49)] if side<0 else [1-k/48 for k in range(49)])])
   loft(key,rows)
  for y in (1690,1707):cord('Tackle',[(1950+s*(808+89*cos(a)),y+14*cos(a),2650+57*sin(a)) for a in angles(40)+[0]],8)
 # Cast door with round inspection glass, fluted corner posts and a vent.
 x,y=2570,470
 finish(box((x,y,961),(596,507,55)),'StoveDoor',27)
 for i in (-1,1):
  finish(cyl((x+323*i,438,981),31,625,'y'),'Iron',7)
  for h in (156,709):finish(cyl((x+323*i,h,981),34,24,'y'),'Hardware',4)
  for j in (-1,1):ball('Hardware',x+i*250,y+j*201,928,13,13,9)
 for h in (101,775,875):
  finish(box((x,h,1360),(793,54,834)),'Iron',15)
  finish(box((x,h-12,1360),(796,8,837)),'Hardware',3)
 for h in (951,1130,2100,2850):finish(cyl((2590,h,1500),119,14,'y',48),'Hardware',4)
 torus('Hardware',x,y,925,201,13);torus('Iron',x,y,910,180,17)
 finish(cyl((x,y,927),184,10,'z',64),'Glass',3)
 for i in range(-2,3):
  h=(180**2-(i*62)**2)**.5
  finish(box((x+i*62,y,898),(14,h*2,16)),'Iron',6)
 for j in (-1,1):finish(box((x,y+j*78,891),(332,11,15)),'Iron',4)
 for j in range(9):
  a=j*7.7;h=54+78*(1+sin(a));xx=x+(j-4)*32;yy=y-116+abs(j-4)*12
  loft('Embers', [[(xx+23*sin(5*t+j)*t+36*(1-t)*cos(a),yy+t*h,918+5*sin(a)) for a in angles(10)] for t in (0,.23,.47,.74,.98)])
 for h in (352,586):finish(cyl((2821,h,920),25,95,'y'),'Hardware',5)
 finish(cyl((2325,480,903),30,62),'Hardware',5);finish(box((2275,480,867),(140,22,22),.15),'Iron',7)
 finish(cyl((2215,467,867),19,85,'y'),'Teak',6)
 finish(box((2570,175,958),(495,83,60)),'Iron',15)
 cord('Hardware',[(2470,176,930),(2480,168,886),(2500,163,878),(2640,163,878),(2660,168,886),(2670,176,930)],9)
 # Crown rings are flush with the hob; the cooking pot can still be lifted.
 for r in (113,156,179):
  cord('StoveDoor',[(2492+r*sin(a),902,1173+r*cos(a)) for a in angles(72)+[0]],2.2)
 # Low wrought-iron log cradle. Keep the round grate visible above it.
 for z in (370,750):
  cord('Iron',[(2350,261,z),(2370,62,z),(2390,29,z),(2860,29,z),(2880,62,z),(2900,261,z)],12)
  for x in (2350,2900):ball('Hardware',x,261,z,18,18,18)
 for i in range(7):
  x=2430+i%4*127+i//4*62;y=95+i//4*102;z=311+17*cos(i*7)
  profile=[(cos(a)*(.94+.05*sin(3*a+i)),sin(a)*(.94+.06*cos(5*a-i))) for a in angles(12)]
  loft('Bark',[[(x+dx*r,y+dy*r,at) for dx,dy in profile] for at,r in [(z,54),(z+6,64),(z+408,63),(z+441,57)]])
  finish(cyl((x,y,z),51,5,'z',12),'CutEnd',1)
  for r in (16,30,43):cord('Growth',[(x+dx*r,y+dy*r,z-2.6) for dx,dy in profile+[profile[0]]],1.3,5)
 export('SM_CabinJoinery')
cabin()

def turned(key,profile,n=48):
 loft(key,[[(r*cos(a),h,r*sin(a)) for a in angles(n)] for h,r in profile])

def craft():
 # Hurricane lamp. One pivot at the foot; the wire arch passes through the hand.
 turned('Reservoir',[(0,61),(3,72),(8,76),(15,76),(23,70),(33,68),(45,69),(56,63),(68,47),(71,43)])
 turned('Burner',[(67,44),(72,49),(78,45),(83,27),(90,26),(94,38),(98,37),(100,15)])
 turned('Chimney',[(94,31),(99,41),(107,48),(125,55),(143,58),(160,57),(190,51),(219,43),(229,43)])
 turned('Hood',[(226,43),(230,68),(235,71),(241,62),(247,51),(253,49),(257,43),(273,43),(277,53),(280,54),(286,44),(290,31),(292,12)])
 for y,r in [(12,76),(52,65),(89,27),(232,70),(277,53)]:
  cord('Gilt',[(r*sin(a),y,r*cos(a)) for a in angles(48)+[0]],2.6)
 for i in range(14):
  a=2*pi*i/14;ball('Vent',43*sin(a),265,43*cos(a),3,5,3,8)
 for side in (-1,1):
  cord('LampCage',[(side*x,y,0) for x,y in [(51,41),(72,56),(81,77),(84,102),(84,207),(78,231),(63,250),(42,259)]],9,12)
  for z in (-1,1):
   cord('LampCage',[(side*56*cos(t*pi),92+142*t,z*60*sin(pi*t)) for t in (i/20 for i in range(21))],2.1,7)
  finish(cyl((side*84,203,0),12,25),'Gilt',2)
  finish(cyl((side*83,204,-14),6,4),'Vent',.8)
 cord('LampCage',[(86*cos(a),204+133*sin(a),-14-26*sin(a)) for a in (pi*j/34 for j in range(35))],4,10)
 for z in (-1,1):
  finish(cyl((0,35,69*z),18,6),'Gilt',1.8);finish(cyl((0,35,73*z),14,4),'Reservoir',1.4)
  for s in (-1,1):finish(box((0,35,75*z),(18,2,2),s*pi/4),'Gilt')
 # Faceplate of the shortwave set, in room coordinates. Front faces positive X.
 for z in (-266,-170):
  for x,r,d,key in [(-2384,40,9,'DialTrim'),(-2366,34,36,'DialKnobs'),(-2347,31,5,'DialTrim'),(-2342,26,6,'DialKnobs')]:
   finish(cyl((x,951,z),r,d,'x',48),key,2.4)
  for a in angles(28):
   finish(cyl((-2367,951+34*sin(a),z+34*cos(a)),1.9,27,'x',6),'DialKnobs')
  for i in range(13):
   a=(i-6)*.32;mark=box((-2387,951+46*cos(a),z+46*sin(a)),(3,9 if i%3==0 else 5,2));mark.rotation_euler.x=a;finish(mark,'DialTrim')
  finish(box((-2338,969,z),(3,14,3)),'Ivory',1)
 for i in range(9):
  z=-608+i*32
  finish(box((-2390,1000,z),(20,216,13)),'Grille',6)
  finish(box((-2379,1000,z),(3,196,2.5)),'DialTrim',1)
 for y in (890,1110):finish(box((-2386,y,-480),(13,14,294)),'DialTrim',4)
 for y in (888,1112):
  for z in (-618,-342,-295,-141):
   finish(cyl((-2385,y,z),5.5,13,'x',16),'DialTrim',2)
   finish(box((-2378,y,z),(1,8,1.3)),'DialKnobs')
 # Turned horn button with countersunk bores and a short torn thread.
 button=cyl((0,0,0),35.5,11,'y',72)
 for x in (-8.5,8.5):
  for z in (-8.5,8.5):
   bore=cyl((x,0,z),4.6,20,'y',18);op=button.modifiers.new('Bore','BOOLEAN');op.operation='DIFFERENCE';op.object=bore
   bpy.context.view_layer.objects.active=button;bpy.ops.object.modifier_apply(modifier=op.name);bpy.data.objects.remove(bore,do_unlink=True)
 finish(button,'Horn',1.4)
 for r,w in [(32,2.7),(27,.78),(19,.44)]:cord('HornTrim',[(r*sin(a),5.8,r*cos(a)) for a in angles(64)+[0]],w)
 for i in range(28):
  a=pi*i/14;ball('HornTrim',23*sin(a),5.55,23*cos(a),.8,.56,.8,6)
 cord('Thread',[(-8,-2,8),(-9,6,9),(-10,10,7),(-8,11,1),(-9,9,-7),(-9,4,-8)],1.2)
 cord('Thread',[(-8,6,-8),(-13,10,-16),(-20,10,-21),(-29,13,-23),(-38,9,-21),(-44,7,-24)],1)
 # Copper tray and loop for the table taper.
 for y,r,w in [(15,72,2.4),(27,34,3),(10,46,1.4)]:cord('DripPan',[(r*sin(a),y,r*cos(a)) for a in angles(56)+[0]],w)
 cord('DripPan',[(-73+23*cos(a),33+24*sin(a),0) for a in angles(32)+[0]],4,10)
 # Hand-bound register: straps across the spine, five signatures and metal shoes.
 finish(box((-111,0,0),(18,37,301)),'Binding',6)
 for z in (-125,-102,102,125):finish(box((-111,0,z),(20,39,7)),'Ribs',2.4)
 for j in range(6):finish(box((2,-10.9+j*4.32,0),(224+.7*sin(j),4.25,294+.8*cos(j))),'Leaves',1.4)
 for s in (-1,1):
  for z in (-1,1):
   finish(box((s*108,17.4,z*145),(19,2,10)),'Corners',.85)
   finish(box((s*113,17.5,z*137),(9,2,17)),'Corners',.9)
   ball('Pins',s*111,18.3,z*144,2,1.3,2,8)
 # Boat: corner plates, a catch and cord tied round the spare panes.
 for side in (-1,1):
  x=-250+side*264
  for z in (-544,-164):
   finish(box((x,232,z),(46,12,43)),'ChestBrass',3)
   for s in (-1,1):ball('ChestPins',x+s*12,238,z,4,2,4,8)
 for i in range(2):
  cord('Twine',[(-75+20*sin(a),275+2*cos(a),-330+(-1 if i else 1)*(15-15*cos(a))) for a in angles(20)+[0]],1.35,6)
 cord('Twine',[(-75,275,-330),(-92,276,-345),(-94,274,-357),(-107,274,-363)],1.3)
 # Water beading on the hinged enamel lid.
 for x,y,r in [(6,48,.67),(11,51,.9),(14,56,.56),(20,64,1.3),(25,65,.58),(23,61,.38)]:
  ball('Drops',x,y,-7.65,r,1.25*r,r*.75,8)
 export('SM_EveningCraft')
craft()
