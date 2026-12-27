import sys, os; H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); sys.path.insert(0, H+"/People")
import bpy, view, lookstation as L
bpy.ops.wm.open_mainfile(filepath=H+"/post.blend"); L.paint(); L.world((.30, .32, .36), .45); L.lights({"P_Post": ((1, .72, .42), 55)})
for i in (7,):
    for n in ("N_Tray7", "D_PostLabel7"): bpy.data.objects[n].location.y -= .26
V = [((0, -3.3, 1.8), (0, 2, 1.2), 18, 1), ((2.6, .6, 1.85), (-1.5, 2.3, 1.2), 20, 0), ((2.4, .5, 1.75), (-.2, 2.4, 1.3), 24, 1), ((-.2, .9, 1.9), (.55, 2.5, 1.35), 34, 1), ((-2.0, 2.2, 1.9), (2.6, -2, 1.0), 20, 1), ((1.5, -2.6, 1.8), (-3.2, -.8, 1.1), 20, 1)]
for i, (e, a, f, g) in enumerate(V):
    for o in bpy.data.objects:
        if o.name.startswith(("I_", "N_", "D_PostLabel")): o.hide_render = not g
    view.shot(f"{H}/Review/t{i+1}.png", e, a, f, (960, 540))
