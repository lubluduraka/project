"""One square of exercise paper: tucked beak, double keel and two long tail folds.
Run in background with Blender --factory-startup --python folds.py. +Y is the nose.
"""
from pathlib import Path
import sys
import bpy

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
from cape_lib import Geo, finish, bake, export

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bird = Geo('FoldedSwallow')
cream, blue, shadow = (.99,.95,.83), (.37,.57,.79), (.74,.77,.78)

def fold(a, b, c, tint=cream):
    # The paper has a back, visible in the turn. Use flat face normals along creases.
    for face in ((a,b,c), (c,b,a)):
        bird.add([tuple(v*.001 for v in p) for p in face], [(0,1,2)],
                 'Veil_Paper', tint, smooth=False)

nose, crown, breast, hip, spine = (0,116,48), (0,89,61), (0,61,0), (0,-48,10), (0,4,50)
for side in [-1,1]:
    def p(x,y,z): return (x*side,y,z)
    bill, cheek, chin = p(9,94,46), p(18,73,44), p(0,78,27)
    shoulder, waist, seam = p(27,39,34), p(15,-31,30), p(8,3,9)
    fold(nose,crown,bill,blue); fold(nose,bill,chin,shadow)
    fold(bill,crown,cheek); fold(chin,bill,cheek,blue)
    fold(crown,spine,cheek); fold(cheek,spine,shoulder,shadow)
    fold(chin,cheek,breast); fold(breast,cheek,shoulder); fold(breast,seam,shoulder)
    fold(seam,waist,shoulder,shadow); fold(shoulder,waist,spine)
    fold(breast,seam,hip); fold(hip,seam,waist); fold(hip,waist,spine,shadow)
    # A bent leading edge and the cobalt reverse only at the fold and tail.
    joint, ridge, tip = p(91,44,74), p(83,27,64), p(186,-59,116)
    elbow, edge = p(100,-22,58), p(68,-19,42)
    fold(shoulder,joint,ridge,blue); fold(shoulder,ridge,waist)
    fold(waist,ridge,edge,shadow); fold(ridge,elbow,edge)
    fold(joint,tip,ridge); fold(ridge,tip,elbow,blue)
    root, tail, pleat = p(11,-67,22), p(66,-159,57), p(25,-72,32)
    fold(hip,root,waist,blue); fold(waist,root,pleat); fold(pleat,root,tail,blue)
    fold(hip,root,tail,shadow)

obj = finish(bird, scene.collection)
bake([(bird,obj)], rays=48, dist=.036, power=.76)
assert not obj.data.validate(), 'Invalid fold'
mat = obj.data.materials[0]
mat.use_nodes=True
nodes = mat.node_tree.nodes
ink = nodes.new('ShaderNodeVertexColor'); ink.layer_name = 'Col'
mat.node_tree.links.new(ink.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
mat.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.84
bpy.ops.wm.save_as_mainfile(filepath=str(here/'folds.blend'),compress=True)
export(str(here.parents[2]/'Assets/_Game/Resources/Props/FoldedSwallow.fbx'),[obj])
print('Swallow:',bird.tris(),'triangles')

if '--review' in sys.argv:
    from mathutils import Vector
    scene.world = bpy.data.worlds.new('Overcast')
    scene.world.color = (.22,.27,.34)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 8
    scene.render.resolution_x = 768; scene.render.resolution_y = 456
    scene.render.resolution_percentage = 100
    bpy.ops.object.light_add(type='AREA',location=(.15,.18,.6))
    key=bpy.context.object; key.data.energy=8; key.data.shape='DISK';key.data.size=.45
    key.data.color=(1,.81,.56)
    bpy.ops.object.camera_add(); scene.camera=bpy.context.object
    for i,eye in enumerate([(.39,.54,.32),(.03,-.28,.82)]):
        scene.camera.location=eye
        scene.camera.rotation_euler=(Vector((0,-.015,.042))-Vector(eye)).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(here.parents[2]/f'Library/MemoryAudit/bird{i}.png')
        bpy.ops.render.render(write_still=True)
