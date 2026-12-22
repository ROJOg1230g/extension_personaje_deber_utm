# Limpieza de Teto para Unity (deber UTM)
# - Importa teto_.fbx (rig de Mixamo) en una escena nueva (no toca tus otras escenas)
# - Asigna las texturas correctas a cada parte
# - Une las 42 mallas en una sola ("Teto_Body") y junta materiales repetidos
# - Quita la cámara y la luz del FBX
# - Exporta Teto_Clean.fbx con texturas incluidas
import bpy, os, re

REPO = r"D:\github\extension_personaje_deber_utm"
SRC = os.path.join(REPO, r"Assets\Character\Teto\Teto.fbx")
TEX = os.path.join(REPO, r"Assets\Character\Teto\Textures")
OUT = os.path.join(REPO, r"Assets\Character\Teto\Teto_Clean.fbx")
LOG = os.path.join(REPO, r"Capturas\blender_log.txt")
log = []
def L(m):
    print(m); log.append(str(m))
    with open(LOG, "w", encoding="utf-8") as f: f.write("\n".join(log))

# glTF original: textura y color base (lineal) de cada material
MATS = [
 (None,(0.00972,0.00972,0.01444)),(None,(0.05127,0.05448,0.07227)),(None,(0.03434,0.03071,0.04374)),
 (None,(0.90466,0.12744,0.2705)),(None,(0.7454,0.10224,0.22323)),(None,(0.42869,0.03689,0.09084)),
 ("TwinDrill_0",None),(None,(0.45641,0.04092,0.11954)),(None,(0.03955,0.04374,0.05781)),
 (None,(0.01681,0.0185,0.02624)),("Skirt_Rose_1",None),("Skirt_Rose_1",None),("Skirt_Rose_1",None),
 ("Skirt_Rose_1",None),(None,(0.02217,0.02416,0.0356)),("Coat_Color_2",None),("Coat_Color_2",None),
 (None,(0.97345,0.7913,0.73791)),("Coat_Color_2",None),("Coat_Color_2",None),("Coat_Color_2",None),
 ("Coat_Color_2",None),("Coat_Color_2",None),("Arm_0401_3",None),(None,(0.97345,0.7913,0.73791)),
 (None,(0.02217,0.02122,0.0319)),(None,(0.7454,0.10224,0.22323)),(None,(0.00857,0.00857,0.0137)),
 (None,(0.7454,0.10224,0.22323)),(None,(0.52712,0.05951,0.13843)),("SafetyShorts_4",None),
 ("Face_5",None),("Iris_6",None),(None,(0.997,0.951,0.914)),(None,(0.91,0.851,0.836)),
 ("Jaw_7",None),("Face_5",None),("Hair_Color_8",None),("Hair_Color_8",None),("Hair_Color_8",None),
 ("Hands_Rose_9",None),("Headphones_10",None),
]
ORDER = list(range(0,31)) + [37,38,39,40,41] + [31,32,33,34,35,36]

# 1. Escena nueva
scn = bpy.data.scenes.new("TetoClean")
bpy.context.window.scene = scn
bpy.ops.import_scene.fbx(filepath=SRC)
objs = list(scn.objects)
L(f"Importados: {len(objs)} objetos")

# 2. Quitar cámara y luz
for o in objs:
    if o.type in {"CAMERA", "LIGHT"} or (o.type == "EMPTY" and o.name.split(".")[0] in ("Camera", "Light")):
        L(f"Borrado: {o.name} ({o.type})")
        bpy.data.objects.remove(o, do_unlink=True)

arm = next(o for o in scn.objects if o.type == "ARMATURE")
def num(o):
    m = re.findall(r"\d+", o.name); return int(m[-1]) if m else 0
meshes = sorted([o for o in scn.objects if o.type == "MESH"], key=num)
L(f"Armature: {arm.name}  mallas: {len(meshes)}")

# 3. Materiales por textura/color
cache = {}
def get_mat(idx):
    tex, col = MATS[idx]
    if tex:
        key = "Tex_" + tex.rsplit("_", 1)[0]
    else:
        srgb = [ (c*12.92 if c <= 0.0031308 else 1.055*(c**(1/2.4))-0.055) for c in col ]
        key = "Col_" + "".join(f"{round(v*255):02X}" for v in srgb)
    if key in cache: return cache[key]
    m = bpy.data.materials.new(key); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if tex:
        img = bpy.data.images.load(os.path.join(TEX, tex + ".png"), check_existing=True)
        n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img
        m.node_tree.links.new(n.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = (col[0], col[1], col[2], 1)
    bsdf.inputs["Roughness"].default_value = 1.0
    m.use_backface_culling = False
    cache[key] = m
    return m

if len(meshes) == len(ORDER):
    for i, o in enumerate(meshes):
        mat = get_mat(ORDER[i])
        o.data.materials.clear(); o.data.materials.append(mat)
else:
    L("AVISO: número de mallas inesperado, no se reasignan materiales")

# 4. Unir mallas
bpy.ops.object.select_all(action="DESELECT")
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name = "Teto_Body"; body.data.name = "Teto_Body"

# 5. Juntar ranuras de material repetidas
me = body.data
old = [s.material for s in body.material_slots]
uniq = []
for m in old:
    if m not in uniq: uniq.append(m)
remap = [uniq.index(m) for m in old]
idx = [0]*len(me.polygons); me.polygons.foreach_get("material_index", idx)
idx = [remap[i] for i in idx]
me.materials.clear()
for m in uniq: me.materials.append(m)
me.polygons.foreach_set("material_index", idx); me.update()
L(f"Teto_Body: {len(me.vertices)} vértices, {len(uniq)} materiales: {[m.name for m in uniq]}")
L(f"Modificadores: {[ (md.type, getattr(md,'object',None) and md.object.name) for md in body.modifiers]}")
L(f"Grupos de vértices: {len(body.vertex_groups)}")

# 6. Exportar
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True); body.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False, bake_anim=False, path_mode="COPY", embed_textures=True,
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE", axis_forward="-Z", axis_up="Y")
L(f"Exportado: {OUT} ({os.path.getsize(OUT)//1024} KB)")
L("LISTO")
