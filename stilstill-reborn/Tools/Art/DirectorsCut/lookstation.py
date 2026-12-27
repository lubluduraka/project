# Просмотр: цвета-заглушки по слотам, лампы в пустышках
import sys, os, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))+"/People")
import bpy, view
from mathutils import Vector
BASE = dict(Veil_Wood=(.40, .27, .16), Veil_WoodDark=(.20, .14, .09), Veil_Boards=(.34, .32, .28), Veil_Bark=(.24, .19, .14), Veil_Metal=(.42, .43, .43), Veil_Oxide=(.34, .17, .10), Veil_Enamel=(.62, .66, .60),
  Veil_Crow=(.06, .06, .06), Veil_Glass=(.2, .25, .26), Veil_Paper=(.72, .66, .52), Veil_Linen=(.60, .54, .42), Veil_Concrete=(.44, .46, .45), Veil_Plaster=(.60, .58, .50), Veil_Tile=(.5, .5, .46), Veil_Rust=(.46, .50, .47),
  Veil_Battery=(.55, .42, .2), Veil_Coat=(.4, .4, .3), Veil_Stone=(.42, .42, .40), Veil_Ground=(.3, .3, .22), Veil_Straw=(.4, .36, .2), Veil_Cord=(.5, .42, .3), Veil_Burlap=(.45, .38, .27), Veil_Brick=(.38, .22, .17), Veil_Roof=(.2, .2, .2), Veil_Cobbles=(.35, .35, .34))
def paint():
    for m in bpy.data.materials:
        m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new("ShaderNodeOutputMaterial")
        if m.name.split(".")[0] in ("Veil_LampGlow", "Veil_Tube", "Veil_Lamplight"):
            e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (1, .75, .45, 1) if "Tube" not in m.name else (.75, 1, .9, 1); e.inputs[1].default_value = 5; nt.links.new(e.outputs[0], o.inputs[0]); continue
        b = nt.nodes.new("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = .75; a = nt.nodes.new("ShaderNodeVertexColor"); a.layer_name = "Col"
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1
        c = BASE.get(m.name.split(".")[0], (.75, .7, .55)); mx.inputs[6].default_value = (*c, 1)
        nt.links.new(a.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs["Base Color"]); nt.links.new(b.outputs[0], o.inputs[0])
        if m.name.startswith("Veil_Glass"): b.inputs["Alpha"].default_value = .18; m.surface_render_method = "BLENDED"
def lights(rules):
    for o in list(bpy.data.objects):
        for k, (col, e) in rules.items():
            if o.type == "EMPTY" and o.name.startswith(k):
                l = bpy.data.lights.new("p", "POINT"); l.energy = e; l.color = col; l.shadow_soft_size = .15; q = bpy.data.objects.new("p", l); q.location = o.matrix_world.translation; bpy.context.scene.collection.objects.link(q)
def world(c, s=1):
    sc = bpy.context.scene; ids = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in ids else ids[0]
    sc.view_settings.view_transform = "Standard"; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; n = w.node_tree.nodes["Background"]; n.inputs[0].default_value = (*c, 1); n.inputs[1].default_value = s
if __name__ == "__main__":
    bpy.ops.wm.open_mainfile(filepath=os.path.dirname(os.path.abspath(__file__))+"/station.blend")
    paint(); world((.16, .20, .24), .55)
    lights({"P_Tube": ((.80, 1, .93), 60), "P_Desk": ((1, .7, .4), 10), "P_Door": ((1, .75, .45), 60), "P_Gate": ((1, .75, .45), 40), "P_Pumps": ((1, .7, .4), 60)})
    sec = [o for o in bpy.data.objects if o.name.startswith("I_Section")]
    R = os.path.dirname(os.path.abspath(__file__))+"/Review"
    V = [((-6, -9.5, 2.6), (7, 4, 2.6), 24), ((2.2, 1.7, 1.75), (8, 6, 1.1), 20), ((2.3, 9.6, 1.75), (6.5, 13.5, 1.0), 20), ((10.7, 13.4, 1.75), (17, 12.6, 1.2), 20),
         ((13.4, 9.0, 1.75), (15.0, 15.5, 1.3), 18), ((21.9, 14.8, 1.7), (22.0, 1, 1.3), 20), ((31, -9, 3.5), (18, 6, 2), 26), ((21.9, 3.6, 1.6), (20.3, 1.9, 1.2), 22)]
    for i, (e, a, f) in enumerate(V):
        for o in sec: o.hide_render = i != 4
        view.shot(f"{R}/t{i+1}.png", e, a, f, (960, 540))
