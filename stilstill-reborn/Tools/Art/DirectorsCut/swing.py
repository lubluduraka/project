"""The two seats of the orchard swing. Pivots on the overhead bar, units in metres."""
from pathlib import Path
import sys, random, math
import bpy
from mathutils import Matrix

here = Path(__file__).resolve().parent
sys.path.insert(0,str(here))
from cape_lib import Geo, finish, bake, export, block, tube

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
rng = random.Random(17)
parts=[]
for n in range(2):
    x = n*1.19
    g=Geo('OrchardSeat' if not n else 'LostSeat', (x,0,0))
    def plank(z, w, d, h, fore, colour):
        block(g,(w,d,h),'Veil_Wood',colour,rng,M=Matrix.Translation((x,fore,z)),
              step=.078,bev=.009,amp=.0018,grain='x',wear=.23)
    # Worn twin boards and transverse cleats, shallow polished hollow between knots.
    for side in (-1,1):
        plank(-1.925,.674,.132,.052,side*.069,(.76,.66,.54) if not n else (.94,.83,.68))
        cx=x+.26*side
        block(g,(.053,.272,.032),'Veil_WoodDark',(.74,.67,.59),rng,
              M=Matrix.Translation((cx,0,-1.957)),step=.08,bev=.006,amp=.001)
        colour=(.84,.77,.63)
        top = -.076 if not n else -.402
        # Rope splices and two strands diverging through the seat.
        pts=[(cx+.005*math.sin(i*1.2),.002*math.cos(i),top+(-1.61-top)*i/16) for i in range(17)]
        tube(g,pts,.014,9,'Veil_Cord',colour)
        for f in (-1,1):
            tube(g,[(cx,0,-1.6),(cx,.03*f,-1.666),(cx,.088*f,-1.866),(cx,.088*f,-1.96)],.010,8,'Veil_Cord',colour)
        tube(g,[(cx,-.087,-1.945),(cx,-.081,-1.97),(cx,.081,-1.97),(cx,.087,-1.945)],.012,8,'Veil_Cord',colour)
        for i in range(4):
            z=-1.582-i*.014
            tube(g,[(cx+.017*math.sin(j*math.pi/6),.017*math.cos(j*math.pi/6),z-j*.0011) for j in range(13)],.007,6,'Veil_Cord',(.53,.43,.38))
        for f in (-1,1):
            tube(g,[(cx,.088*f,-1.882),(cx,.088*f,-1.875),(cx,.088*f,-1.87)], [.023,.021,.017],12,'Veil_Metal',(.68,.65,.59))
    for i in range(7):
        px=x+rng.uniform(-.26,.12); y=rng.uniform(-.126,.12)
        tube(g,[(px,y,-1.872),(px+.071,y+.003,-1.871),(px+.12,y-.001,-1.873)], [.0003,.0013,.0002],4,'Veil_Wood',(.47,.39,.33))
    parts.append((g,finish(g,scene.collection)))
bake(parts,rays=36,dist=.135)
for g,obj in parts:
    assert not obj.data.validate(),g.name
    print(g.name,g.tris())
bpy.ops.wm.save_as_mainfile(filepath=str(here/'swing.blend'),compress=True)
export(str(here.parents[2]/'Assets/_Game/Resources/Props/OrchardSwing.fbx'),[o for _,o in parts])
if '--review' in sys.argv:
    from mathutils import Vector
    scene.world=bpy.data.worlds.new('Overcast');scene.world.color=(.28,.32,.4)
    scene.render.engine='CYCLES';scene.cycles.samples=6
    scene.render.resolution_x=820;scene.render.resolution_y=480;scene.render.resolution_percentage=100
    for mat in bpy.data.materials:
        mat.use_nodes=True
        ink=mat.node_tree.nodes.new('ShaderNodeVertexColor');ink.layer_name='Col'
        mat.node_tree.links.new(ink.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
    bpy.ops.object.light_add(type='AREA',location=(-1,-2,1));key=bpy.context.object
    key.data.energy=240;key.data.size=2;key.data.color=(1,.76,.53)
    bpy.ops.object.camera_add();scene.camera=bpy.context.object
    for i,(eye,at) in enumerate([((1.3,-5.7,-.05),(.58,0,-1.13)),((.61,-1.13,-1.46),(0,0,-1.78))]):
        scene.camera.location=eye;scene.camera.rotation_euler=(Vector(at)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(here.parents[2]/f'Library/MemoryAudit/seat{i}.png');bpy.ops.render.render(write_still=True)
