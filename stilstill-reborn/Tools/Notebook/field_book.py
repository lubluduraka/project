"""Blender --background --factory-startup --python field_book.py -- <Unity Notebook resource dir>."""
import bpy, math, sys
from pathlib import Path
from math import sin, cos, pi, sqrt, exp
out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
src=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.frame_end=64
scene.render.fps=30
bpy.context.preferences.filepaths.save_version=0

def material(name,color,file=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1)
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.88
    if file:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.location=(-400,220)
        t.image=bpy.data.images.load(str(out/file),check_existing=True);t.image.pack()
        m.node_tree.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    return m
paper=material('Ivory · laid paper',(.82,.74,.58),'Ivory.jpg')
cloth=material('Linen · moss',(.095,.116,.067),'Linen.jpg')
edge=material('Deckle',(.58,.42,.25)); thread=material('Waxed thread',(.78,.61,.38)); ribbon=material('Bookmark',(.39,.052,.025))

def make(name,vs,faces,uv,mat):
    me=bpy.data.meshes.new(name);me.from_pydata([tuple(a/4000 for a in v) for v in vs],[],faces);me.update()
    assert not me.validate(),name
    layer=me.uv_layers.new()
    for i,loop in enumerate(me.loops):layer.data[i].uv=uv[loop.vertex_index]
    ob=bpy.data.objects.new(name,me);scene.collection.objects.link(ob);me.materials.append(mat)
    return ob

def panel(name,side,w,h,z,thick,r,mat):
    pts=[]
    for x,y,a in ((w-r,h-r,0),(r,h-r,90),(r,-h+r,180),(w-r,-h+r,270)):
        for k in range(10):
            v=math.radians(a+k*10);pts.append((side*(x+r*cos(v)),y+r*sin(v)))
    n=len(pts);vs=[(x,y,d) for d in (z-thick,z) for x,y in pts];uv=[(abs(x)/w,.5+y/(2*h)) for x,y in pts]*2
    fs=[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    if side<0:fs=[tuple(reversed(f)) for f in fs]
    o=make(name,vs,fs,uv,mat)
    if mat==cloth:
        mod=o.modifiers.new('Rolled cloth edge','BEVEL');mod.width=.001;mod.segments=3
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    return o

def page(name,side,turn=False):
    nx,ny=52,38
    uv=[(i/nx,j/ny) for j in range(ny+1) for i in range(nx+1)]
    fs=[]
    for j in range(ny):
        for i in range(nx):
            k=j*(nx+1)+i;face=(k,k+1,k+nx+2,k+nx+1);fs.append(face if side>0 else tuple(reversed(face)))
    def pose(u,v,t):
        y=(v-.5)*740
        trim=max(0,abs(y)-343);x=u*(571-27+sqrt(max(0,27**2-trim**2)))
        y+=u*(2*sin(u*6+v)+1.2*sin(13*u+v))
        h=4+12*(1-exp(-u*22))-10*u+sin(7*u+v)*2*u
        h+=max(0,(x-y-876)/65)**2*17
        if not turn:return (side*x,y,h)
        # The leading corner lifts earlier than the gutter; keep the radius of each strip.
        a=pi*t+sin(pi*t)*(.68*(1-u)+.23*(.5-v)-.27)
        return (x*cos(a),y+sin(pi*t)*u*(v*25-16),h+2+x*sin(a))
    ob=make(name,[pose(u,v,0) for u,v in uv],fs,uv,paper)
    for f in ob.data.polygons:f.use_smooth=True
    if turn:
        ob.shape_key_add(name='Basis')
        for i in range(1,13):
            key=ob.shape_key_add(name='Curl%02d'%i,from_mix=False)
            for k,(u,v) in enumerate(uv):key.data[k].co=tuple(a/4000 for a in pose(u,v,i/12))
            for f,value in [(30+(i-1)*2,0),(30+i*2,1)]+([(30+(i+1)*2,0)] if i<12 else []):
                key.value=value;key.keyframe_insert('value',frame=f)
    return ob

for side,tag in [(-1,'Left'),(1,'Right')]:
    board=panel(tag+'Cover',side,598,390,-22,13,38,cloth)
    blocks=[panel(tag+'Edge'+str(i),side,588-2*i,384-i*1.6,-19+3.1*i,3.2,32,edge) for i in range(8)]
    sheet=page(tag+'Page',side)
    if side<0:
        for ob in [*blocks,sheet]:ob.parent=board
        for f,a in [(1,pi),(22,0)]:board.rotation_euler.y=a;board.keyframe_insert('rotation_euler',frame=f)
page('Leaf',1,True)
# Thread through the spine, including raised loops.
verts=[];faces=[];uv=[]
for j in range(4):
    for i in range(17):
        v=i/16; y=-303+j*173+v*91; z=3+sin(pi*v)**.36*16
        for k in range(8):
            a=k*pi/4;idx=len(verts);verts.append((3.3*cos(a),y,z+3.3*sin(a)));uv.append((k/8,v))
            if i:faces.append((idx-8,idx,idx+1 if k<7 else idx-7,idx-7 if k<7 else idx-15))
make('Stitches',verts,faces,uv,thread)
make('Ribbon',[(-52,-336,-18),(-27,-336,-18),(-38,-421,-16),(-49,-413,-16),(-63,-419,-16)],[(4,3,2,1,0)],[(0,1),(1,1),(1,0),(.5,.12),(0,0)],ribbon)
scene.frame_set(26)
bpy.ops.object.select_all(action='SELECT')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.region_3d.view_distance=.43;a.spaces.active.region_3d.view_rotation=(1,0,0,0);a.spaces.active.region_3d.view_perspective='ORTHO';a.spaces.active.shading.color_type='TEXTURE';a.spaces.active.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(src/'FieldBook.blend'),compress=True)
# Export the opening group in bind pose; Unity drives the hinge and shape keys interactively.
for o in bpy.data.objects:
    if o.parent:o.parent=None
bpy.ops.export_scene.fbx(filepath=str(out/'FieldBook.fbx'),use_mesh_modifiers=False,bake_anim=False,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,path_mode='STRIP')
print('FIELD BOOK:',len(scene.objects),'meshes, 12 curl poses')
