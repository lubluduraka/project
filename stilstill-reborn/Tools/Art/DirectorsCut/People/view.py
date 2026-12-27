# -*- coding: utf-8 -*-
import bpy, math
from mathutils import Vector


def stage(warm=True):
    sc = bpy.context.scene
    ids = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in ids else ids[0]
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.20, .23, .27, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = .8
    for loc, col, e, size in (((2.6, 3.4, 3.2), (1, .80, .58), 170, 1.2), ((-3.5, -1.5, 3), (.5, .65, .9), 90, 2)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.color = col; l.size = size
        o = bpy.data.objects.new('l', l); o.location = loc
        o.rotation_euler = (Vector((0, 0, .8)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(o)


def shot(path, eye, at, lens=50, res=(800, 800)):
    sc = bpy.context.scene
    cam = sc.camera
    if not cam:
        c = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', c); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = lens
    cam.location = eye
    cam.rotation_euler = (Vector(at) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
