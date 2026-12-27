import sys, os; H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); sys.path.insert(0, H+"/People")
import bpy, view, lookstation as L
bpy.ops.wm.open_mainfile(filepath=H+"/cape.blend"); L.BASE["Veil_Ground"] = (1, 1, 1); L.BASE["Veil_Straw"] = (1, 1, 1); L.paint(); L.world((.45, .48, .52), .8)
s = bpy.data.lights.new("s", "SUN"); s.energy = 2.2; s.color = (1, .82, .62); o = bpy.data.objects.new("s", s); o.rotation_euler = (1.15, 0, -1.9); bpy.context.scene.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=300, location=(35, -60, -1.44)); m = bpy.data.materials.new("water"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.05, .07, .08, 1); b.inputs["Roughness"].default_value = .12; bpy.context.object.data.materials.append(m)
V = [((23.4, 1.5, 1.7), (30, -30, -1), 22), ((24.5, -7.8, 1.0), (34, -40, -1), 24), ((37, -50.5, .9), (45, -80, .5), 26), ((41.6, -74, 1.5), (47, -82, .9), 22), ((43.0, -81.8, 1.35), (48.5, -81.0, .9), 20), ((30, -88, 9), (42, -75, 0), 24), ((29.2, -26.6, .8), (31.3, -26, -.4), 28), ((38.0, -92, 2.4), (45, -79, .6), 24)]
for i, (e, a, f) in enumerate(V): view.shot(f"{H}/Review/t{i+1}.png", e, a, f, (960, 540))
