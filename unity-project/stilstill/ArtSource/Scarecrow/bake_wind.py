"""Run on a disposable Blender 5.3 copy of the West Wind 06 source, with -- <output directory>.
Export one FBX with per-point wind ID and weight in UV2, plus a little-endian clip.
The static prop stays a MeshRenderer, not a hierarchy of hundreds of animators.
"""
import bpy, sys, struct
from pathlib import Path
from bpy_extras import anim_utils

if not bpy.app.background or '--' not in sys.argv or sys.argv.index('--') != len(sys.argv) - 2:
    raise RuntimeError('Use Blender in background mode with -- <output directory>')
out = Path(sys.argv[-1]).resolve()
out.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
assert scene.name == 'Ashwick | West Wind 06'
assert scene.frame_start == 1 and scene.frame_end == 144 and scene.render.fps == 24
scene.frame_set(1)
tracks = []
objects = sorted(scene.objects, key=lambda o: o.name)
for obj in objects:
    assert obj.type == 'MESH' and obj.matrix_world.is_identity
    mesh = obj.data
    assert len(mesh.uv_layers) == 1
    mesh.uv_layers[0].name = 'UVMap'
    wind = mesh.uv_layers.new(name='Wind', do_init=False)
    wind.active_render = False
    for loop in mesh.loops:
        wind.data[loop.index].uv = (0, 0)
    mesh.uv_layers.active_index = 0
    mesh.uv_layers[0].active_render = True
    if mesh.shape_keys:
        basis, bend = mesh.shape_keys.key_blocks
        anim = mesh.shape_keys.animation_data
        curve, = anim_utils.action_get_channelbag_for_slot(anim.action, anim.action_slot).fcurves
        delta = bend.data[-1].co - basis.data[-1].co
        values = [curve.evaluate(f) for f in range(1,145)]
        assert abs(values[0]-curve.evaluate(145)) < 1e-6
        # Convert Blender XYZ to Unity model-local XYZ with FBX -Z forward and Y up.
        tracks.append((-delta.x, delta.z, -delta.y, *values))
        for loop in mesh.loops:
            i = loop.vertex_index
            d = bend.data[i].co - basis.data[i].co
            weight = d.dot(delta) / delta.length_squared
            assert (d - weight*delta).length < .000001
            if weight > .0001:
                wind.data[loop.index].uv = (len(tracks),weight)
        obj.shape_key_clear()
    obj.select_set(True)
assert len(tracks) == 442
bpy.context.view_layer.objects.active = objects[0]
bpy.ops.object.join()
model = bpy.context.object
assert [layer.name for layer in model.data.uv_layers] == ['UVMap', 'Wind']
model.name = model.data.name = 'SM_Scarecrow'
with (out/'WestWind06.bytes').open('wb') as clip:
    clip.write(struct.pack('<4siii',b'WND1',len(tracks),144,24))
    for t in tracks:
        clip.write(struct.pack('<147f',*t))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'joined.blend'),compress=True)
bpy.ops.export_scene.fbx(filepath=str(out/'SM_Scarecrow.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,use_triangles=True)
print('EXPORT',model.dimensions[:],len(model.data.loop_triangles),len(model.material_slots),[layer.name for layer in model.data.uv_layers],len(tracks))
