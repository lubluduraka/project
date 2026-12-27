# Восстановленный снимок: Элис снова стоит рядом. Рендер модели, затем та же зернистость и размытие, что у отпечатка.
import sys, os; H = os.path.dirname(os.path.abspath(__file__))+"/"; sys.path[:0] = [H, H+"People"]
import bpy, view
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=H+"Export/AliceStand.fbx")
import lookstation as L; L.paint(); L.world((.62, .62, .62), 1.0)
l = bpy.data.lights.new("k", "SUN"); l.energy = 3.4; q = bpy.data.objects.new("k", l); q.rotation_euler = (-.95, .35, 0); bpy.context.scene.collection.objects.link(q)
bpy.context.scene.render.film_transparent = True; bpy.context.scene.render.image_settings.color_mode = "RGBA"
import mathutils
b = [o.matrix_world @ mathutils.Vector(c) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]; print("box", [round(f(v[i] for v in b), 2) for i in range(3) for f in (min, max)])
view.shot(H+"Review/alice_f.png", (.25, -3.2, 1.05), (0, 0, .86), 70, (500, 700)); view.shot(H+"Review/alice_b.png", (-.25, 3.2, 1.05), (0, 0, .86), 70, (500, 700))
