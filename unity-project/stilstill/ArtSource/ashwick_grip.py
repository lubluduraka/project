"""Rebuild Rye's lighter grip with Blender in background mode. Units: mm, in the lighter frame.
The posed thumb touches the wheel. Unity lifts it away from this pose at rest.
"""
from pathlib import Path
from math import sin, cos, radians, pi, exp
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

if not bpy.app.background:
    raise RuntimeError('Run in background only')

out = Path(__file__).resolve().parents[1] / 'Assets/_Game/Art/Prologue/Characters/SM_Rye_Striker.obj'
verts, faces, tones = [], [], []
N = 48


def bell(x, width):
    return exp(-(x / width)**2)


def ramp(x):
    t = min(1., max(0., x))
    return t*t*(3-2*t)


def curve(rows, t):
    i = min(int(t), len(rows)-2)
    u = t-i
    a, b, c, d = (rows[max(0, min(len(rows)-1, j))] for j in range(i-1, i+3))
    return [q + .5*u*(r-p + u*(2*p-5*q+4*r-s + u*(3*(q-r)+s-p))) for p,q,r,s in zip(a,b,c,d)]


def loft(rows, section, steps):
    start = len(verts)
    for i in range(steps*(len(rows)-1)+1):
        t = i/steps
        row = curve(rows, t)
        for j in range(N):
            v, light, tint = section(row, 2*pi*j/N, t)
            verts.append(v)
            tones.append((min(1,max(.04,light)), tint))
            if i:
                k = start + i*N + j
                n = start + i*N + (j+1)%N
                faces.append((k-N, n-N, n, k))
    faces.append(tuple(reversed(range(start, start+N))))
    faces.append(tuple(range(len(verts)-N, len(verts))))


def skin(center, side, back, w, h, angle, distal, joint, half_nail, length, roll):
    # Flatter nail side, fuller pulp, shallow compression wrinkles on either side of the joint.
    a = sin(angle)
    b = cos(angle)
    lateral = w*a*(1+.085*b*b)
    height = h*b*(1+(.27 if b>0 else .13)*a*a)
    face = ramp((b-.04)/.65)
    fold = joint + .042*lateral*lateral + .25*sin(lateral*.85)
    creases = (bell(fold,.5) + .58*bell(fold-1.6,.38) + .46*bell(fold+1.5,.4))*face
    creases += ramp(-b)*bell(joint+.5,.8)
    height -= .22*creases*b
    tone = .092 + .158*bell(joint,4.6) + .127*bell(distal-4,6.9) + .021*sin(.59*lateral+distal*.25)
    light = .978 - .062*a*a - .255*creases - .084*bell(joint-3,1.9)
    # Gently convex nail bed, slightly narrower at the lunula. Offset the cuticle from
    # the tip in arc length, not in projected screen space. The nail rolls with the finger.
    x = (distal-length*.5-1.55)/(length*.5)
    y = (lateral-roll) / (half_nail*(1-.07*max(-1,min(1,x))))
    if b>.28 and abs(x)<1.55 and abs(y)<1.55:
        d = (abs(x)**3.4+abs(y)**3.4)**(1/3.4)
        bed = ramp((1.04-d)/.125)
        seam = bell(d-1.025,.071)
        height += (.21+.2*(1-y*y))*bed - .105*seam + .085*bell(d-1.145,.09)
        light -= .185*seam
        tone = tone*(1-bed) + bed*(.71+.20*ramp((-x-.55)/.27)+.072*bell(x-.7,.22))
    p = center + side*lateral + back*height
    return p, light, tone


# X, Z, section yaw, width and depth at the base, PIP, DIP, pad, and free edge.
# The middle finger reaches furthest; the ring and little fingers curl under the case.
paths = [
    [(0,22,121,5,5),(9,17,111,8.6,9.4),(13,5,98,8.4,8.7),(14,-6,72,8.9,9.1),
     (10,-13,36,8.7,8.5),(2,-17,13,7.5,7.45),(-7,-17.8,-3,7.3,7.2),(-12,-17.2,-12,7.75,7.4),
     (-16,-16,-15,6.93,6.73),(-22,-14.9,-12,6.9,6.75),(-26,-14.45,-11,6.15,5.98),(-28.5,-14,-9,4.1,3.8),(-29.8,-13.7,-8,.5,.5)],
    [(0,23,126,5,5),(10,17,113,9.25,9.6),(14,5,101,8.65,8.74),(15,-6,74,9.16,9.25),
     (11,-14,36,9.05,9.14),(0,-18,9,7.96,7.9),(-10,-18.95,-1,7.71,7.7),(-16,-18.25,-13,8.05,7.7),
     (-21,-16.3,-20,7.24,7.1),(-28,-15.05,-13,7.1,7.05),(-32,-14.4,-12,6.45,6.22),(-35,-13.8,-9,4.08,4.2),(-36.3,-13.65,-9,.45,.5)],
    [(-2,24,125,5,5),(7,17,111,8.45,9.4),(10,4,100,8,8.6),(11,-6,71,8.6,8.9),
     (6,-14,35,8.48,8.54),(-3,-17,10,7.37,7.63),(-10,-17.55,-4,7.06,7.45),(-16,-16.5,-19,7.6,7.4),
     (-20,-14,-34,6.8,6.8),(-26,-9.6,-40,6.86,6.71),(-29.1,-6.8,-43,6.3,6.18),(-31,-4.5,-48,4.22,4),(-32,-3.3,-51,.45,.5)],
    [(-6,25,128,4,5),(1,17,113,7.2,8.1),(4,6,97,6.9,7.25),(4.5,-4,68,7.3,7.93),
     (0,-10.65,33,7.05,7.35),(-5.6,-13,8,6.35,6.3),(-10,-13.3,-8,6.1,6.2),(-14,-11.9,-31,6.65,6.32),
     (-17,-9,-50,5.9,5.86),(-19.8,-4.6,-60,5.8,5.8),(-21.3,-1.15,-67,5.2,5.17),(-22.15,1,-70,3.52,3.6),(-22.6,2.1,-70,.4,.4)]
]
levels = [
    [26,25,24,23,23.5,24.5,25.4,26.2,26.5,26.4,26,25.6,25.4],
    [7,6,5.5,5,5.2,6.3,7.1,8.2,9.1,10.6,11.3,11.7,11.8],
    [-10,-11,-11,-12.1,-12,-11.4,-10.85,-9.7,-8.5,-6.8,-6.1,-6,-6],
    [-24,-26,-27,-27.9,-27.6,-26.85,-26.1,-24.6,-22,-19.8,-18.3,-17.5,-17]
]


def digit(i):
    rows = []
    length = 0
    for (x,z,angle,w,h), y in zip(paths[i],levels[i]):
        if rows:
            length += (Vector((x,y,z))-Vector(rows[-1][:3])).length
        rows.append((x,y,z,angle,w,h,length))

    def cross(row, a, t):
        x,y,z,angle,w,h,s = row
        yaw = radians(angle)
        back = Vector((sin(yaw),0,-cos(yaw)))
        side = Vector((0,1,0))
        # Roll the individual beds toward the middle of the grasp.
        turn = radians((9,3,-7,-13)[i])*ramp((t-4)/4)
        side,back = side*cos(turn)-back*sin(turn), back*cos(turn)+side*sin(turn)
        joint = s - (rows[4][6] if t<5.4 else rows[7][6])
        v,light,tone = skin(Vector((x,y,z)),side,back,w,h,a,length-s,joint,
                             (4.8,5.05,4.72,3.84)[i],(10.9,11.55,10.75,8.75)[i],.17)
        # Pull the lateral ridges into the proximal joint, rather than a straight tube.
        v.y += sin(a)*(.65*bell(t-4.1,.85)-.32*bell(t-5.8,.85))
        v.z -= (1.45,1.9,2,1.4)[i]*bell(t-4.7,1.1)*ramp(cos(a))
        # Compress the pads against the enamel and the bottom edge.
        if -33<v.x<2.5 and v.z<0 and v.y>-7:
            v.z = min(v.z,-7.57*ramp((v.y+7)/7))
        return v, light-.105*ramp((v.z+13)/12)-.065*i/3, tone
    loft(rows, cross, 9)


for finger in range(4):
    digit(finger)

base, first_face = len(verts), len(faces)

# Palm viewed from the radial side. Keep the web behind the case before fusing
# the thenar pad into the heel of the hand.
# Center, section direction in XY, width through Z, depth, thenar extension (-X).
hand = [
    (-25,-138,23,90,17,27,0),(-25,-85,21,90,17.4,28,0),(-26,-61,20,90,18,30,0),
    (-26,-43,19,90,19,35,2),(-24,-31,18,90,20,37,5),(-22,-18,17,90,20,38,7),
    (-21,-6,18,90,19,38,8),(-20,9,19,90,17,37,7),(-20,21,19,90,15,34,6),
    (-20,30,20,90,13,30,3),(-21,35,21,90,9,23,0),(-22,38,21,90,2,11,0)]


def palm(row, a, t):
    x,y,z,_,w,h,pad = row
    u,v = cos(a),sin(a)
    x += h*u*(1+.29*v*v)-pad*ramp(-u)
    z += w*v*(1+.35*u*u)
    thenar = ramp((-x-22)/23)*ramp((y+64)/44)
    z -= thenar*(8+3*bell(y,23))*(.5-.5*v)
    z += max(0,8.35-z)*ramp((x+44)/9)*ramp((y+13)/12)*ramp((11-x)/8)
    return Vector((x,y,z)),.87-.21*ramp((x+44)/20)*ramp(-v),.063+.09*thenar


loft(hand,palm,5)
# Dorsal direction turns from the side of the hand to the top of the flint.
thumb = [(-46,-33,6,90,5,6),(-48,-24,3,90,12,12),(-49,-9,2,90,14.4,15.8),
         (-49,5,0,89,14.3,15.3),(-48,16,-3,85,13.3,13.5),(-47,30,-7,77,11.9,11.9),
         (-44,39,-10.7,68,11.9,11.9),(-39,49,-13.8,58,10.6,10.3),(-33,58,-14,47,9.8,9.6),
         (-26,63.8,-12.7,28,10.7,10.1),(-21,65.6,-11.1,14,9.7,9.3),
         (-16,66.4,-8.8,9,9.57,9.19),(-10,66.8,-5.9,5,9.7,9.1),(-6,66.5,-4,2,9.1,8.9),
         (-2,66,-2.5,-4,7.2,7.1),(.1,65.55,-1.6,-7,4.6,4.8),(1.6,65.3,-1.1,-9,.5,.5)]


def thumb_section(row,a,t):
    x,y,z,ang,w,h = row
    back = Vector((-sin(radians(ang)),cos(radians(ang)),0))
    side = Vector((0,0,-1))
    # The plate is on top, not on the pad facing the camera.
    v,light,tone = skin(Vector((x,y,z)),side,back,w,h,a,-5.8-x,x+26,5.75,11,.4)
    v.y += ramp((v.y-66)/7)*ramp((x+20)/17)*3.5
    # The proximal phalanx clears the corner of the chimney on the near side.
    v.x -= 2.4*bell(y-36,14)
    v.z -= 2.9*bell(y-43,11)
    v.z -= max(0,v.z+7.7)*ramp((v.x+41)/6)*ramp((v.y-31)/10)*ramp((-v.x-9)/6)*ramp((63-v.y)/5)
    v.y += max(0,58.45-v.y)*ramp((v.x+21)/7)*ramp((v.z+9)/2)*ramp((-v.x-7)/6)
    return v, light-.03*ramp((v.z+6)/13),tone


loft(thumb,thumb_section,8)

# Fuse the thenar pad and palm in a common volume. Transfer skin tones and project
# the distal surface back onto its original nail bed after voxel reconstruction.
source = bpy.data.meshes.new('Palm source')
source.from_pydata(verts[base:], [], [tuple(i-base for i in f) for f in faces[first_face:]])
bm = bmesh.new()
bm.from_mesh(source)
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
bm.to_mesh(source)
bm.free()
source.calc_loop_triangles()
triangles = [tuple(f.vertices) for f in source.loop_triangles]
bvh = BVHTree.FromPolygons(verts[base:],triangles,all_triangles=True)
obj = bpy.data.objects.new('Palm',source)
bpy.context.collection.objects.link(obj)
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
source.remesh_voxel_size = .94
bpy.ops.object.voxel_remesh()
bm = bmesh.new()
bm.from_mesh(obj.data)
for i in range(10):
    region = [v for v in bm.verts if i<2 or v.co.y<43]
    bmesh.ops.smooth_vert(bm,verts=region,factor=.62,use_axis_x=True,use_axis_y=True,use_axis_z=True)
bm.to_mesh(obj.data)
bm.free()
# Retain resolution for the nail and pad, not for the wrist below the frame.
wrist = obj.vertex_groups.new(name='Wrist')
wrist.add([p.index for p in obj.data.vertices if p.co.y<44],1.,'REPLACE')
reduce = obj.modifiers.new('Reduce wrist','DECIMATE')
reduce.vertex_group = wrist.name
reduce.vertex_group_factor = 25
reduce.ratio = .28
bpy.ops.object.modifier_apply(modifier=reduce.name)
swatch = [Vector((l,h,0)) for l,h in tones[base:]]
control = verts[base:]
del verts[base:], faces[first_face:], tones[base:]
for p in obj.data.vertices:
    q, normal, face, dist = bvh.find_nearest(p.co)
    a,b,c = triangles[face]
    uv = barycentric_transform(q,control[a],control[b],control[c],swatch[a],swatch[b],swatch[c])
    v = p.co.lerp(q,ramp((p.co.y-47)/10))
    # The web is supported on the rear wall while the thumb moves over the striker.
    v.z += max(0,7.84-v.z)*ramp((v.z+3)/6)*ramp((v.x+41)/7)*ramp((v.y+6)/6)*ramp((45-v.y)/6)
    v.x -= 2.4*bell(v.x+34,8)*bell(v.y-5,13)*bell(v.z,8)
    verts.append(v)
    valley = bell(v.x+33,10)*bell(v.y+13,23)*ramp((9-v.z)/8)
    tones.append((uv.x-.24*valley,uv.y+.04*valley))
faces.extend(tuple(i+base for i in f.vertices) for f in obj.data.polygons)
mesh = bpy.data.meshes.new('Rye | lighter grip')
mesh.from_pydata(verts, [], faces)
bm = bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
assert all(e.is_manifold for e in bm.edges)
bm.to_mesh(mesh)
bm.free()
mesh.update()
mesh.calc_loop_triangles()
assert len(mesh.vertices)==len(tones)
with out.open('w',newline='\n') as f:
    f.write('o SM_Rye_Striker\n')
    for p in mesh.vertices:
        x,y,z=p.co
        f.write('v %.7f %.7f %.7f\n'%(-x*.001,y*.001,z*.001))
    for v,(light,tone) in zip(mesh.vertices,tones):
        if v.co.y>45 and tone>.30:
            # Keep the pigment on the dorsal surface, fading into the lateral folds.
            dorsal = v.normal.dot(Vector((-.6,.8,0)))
            tone = .22+(tone-.22)*ramp((dorsal-.65)/.105)
        f.write('vt %.5f %.5f\n'%(light,tone))
    for p in mesh.vertices:
        x,y,z=p.normal
        f.write('vn %.6f %.6f %.6f\n'%(-x,y,z))
    for tri in mesh.loop_triangles:
        f.write('f '+' '.join(f'{i+1}/{i+1}/{i+1}' for i in reversed(tri.vertices))+'\n')
print(out.name, len(verts), 'vertices,', len(mesh.loop_triangles), 'triangles')
