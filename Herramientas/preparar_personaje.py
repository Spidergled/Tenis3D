"""
Prepara un personaje de Mixamo para el juego y exporta su FBX con las 9 animaciones.

    python preparar_personaje.py -- <mixamo.fbx> <salida.fbx> <altura_cabeza_m> <textura_px> [raqueta.fbx] [renders]

 1. Importa el FBX de Mixamo (descargado en "FBX Binary" y "T-pose", sin animación).
 2. Deja el esqueleto en metros y sin rotaciones, y lo escala para que la base de la cabeza
    quede a <altura_cabeza_m> (los tenistas a 1,65 m, como el modelo de Hugo).
 3. Deja solo la textura de color de cada material (reducida a <textura_px>). Si el material
    tenía transparencia (pelo, pestañas) la guarda en el canal alfa y añade "_Alpha" al nombre
    del material; el juego la convierte en recorte (alpha clip) al cargarlo.
 4. Pone en la mano derecha la raqueta del modelo de Hugo (si se le pasa su FBX).
 5. Crea las animaciones (animar_en_blender.py) y exporta.

Sirve para cualquier personaje con el esqueleto de Mixamo (huesos "mixamorig...:Nombre").
"""
import os
import sys
import tempfile

import bpy
import numpy as np
from mathutils import Matrix, Vector
from PIL import Image

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
ENTRADA, SALIDA, ALTURA, TEX = args[0], args[1], float(args[2]), int(args[3])
RAQUETA = args[4] if len(args) > 4 and args[4] != "-" else None
RENDERS = args[5] if len(args) > 5 else None
TMP = tempfile.mkdtemp()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=ENTRADA)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
arm.name = "Armature"
mallas = [o for o in bpy.data.objects if o.type == "MESH"]
for o in list(bpy.data.objects):
    if o.type not in ("ARMATURE", "MESH"):
        bpy.data.objects.remove(o)
for a in list(bpy.data.actions):                 # la pose de Mixamo no hace falta
    bpy.data.actions.remove(a)
if arm.animation_data:
    arm.animation_data.action = None
PREFIJO = next(b.name for b in arm.data.bones if b.name.endswith("Hips")).split("Hips")[0]


def aplicar_transformacion():
    bpy.ops.object.select_all(action="DESELECT")
    for o in [arm] + mallas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


# --- 2. metros, sin rotación, altura deseada --------------------------------------------
aplicar_transformacion()
cabeza = arm.data.bones[PREFIJO + "Head"].head_local.z
f = ALTURA / cabeza
arm.scale = (f, f, f)
aplicar_transformacion()
print(f"[personaje] prefijo={PREFIJO} cabeza {cabeza:.2f} -> {ALTURA:.2f} m (x{f:.3f})")


# --- 3. texturas: solo el color (y el alfa si lo hay) ------------------------------------
def pixeles(im):
    a = np.empty(im.size[0] * im.size[1] * 4, dtype=np.float32)
    im.pixels.foreach_get(a)
    a = (a.reshape(im.size[1], im.size[0], 4)[::-1] * 255 + 0.5).clip(0, 255).astype(np.uint8)
    return Image.fromarray(a, "RGBA")


hechas = {}
for mat in {m for o in mallas for m in o.data.materials if m}:
    nt = mat.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf is None:
        continue
    def imagen_de(socket):
        for l in bsdf.inputs[socket].links:
            if l.from_node.type == "TEX_IMAGE" and l.from_node.image:
                return l.from_node
        return None
    color, alfa = imagen_de("Base Color"), imagen_de("Alpha")
    img_color = color.image if color else None
    img_alfa = alfa.image if alfa else None
    nombre_color = color.name if color else None
    for nombre in ("Normal", "Specular IOR Level", "Roughness", "Metallic", "Alpha"):
        for l in list(bsdf.inputs[nombre].links):
            nt.links.remove(l)
    bsdf.inputs["Roughness"].default_value = 0.75
    bsdf.inputs["Specular IOR Level"].default_value = 0.3
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Alpha"].default_value = 1.0
    for n in list(nt.nodes):
        if n.type in ("TEX_IMAGE", "NORMAL_MAP", "SEPARATE_COLOR", "SEPARATE_RGB", "INVERT") and n.name != nombre_color:
            nt.nodes.remove(n)
    if color is None:
        continue
    clave = (img_color.name, img_alfa.name if img_alfa else None)
    if clave not in hechas:
        im = pixeles(img_color).resize((TEX, TEX), Image.LANCZOS)
        if img_alfa is not None:
            a = pixeles(img_alfa).convert("L").resize((TEX, TEX), Image.LANCZOS)
            im.putalpha(a)
            ruta = os.path.join(TMP, f"{mat.name}_color.png")
            im.save(ruta, optimize=True)
        else:
            ruta = os.path.join(TMP, f"{mat.name}_color.jpg")
            im.convert("RGB").save(ruta, quality=88)
        nueva = bpy.data.images.load(ruta)
        nueva.pack()
        hechas[clave] = nueva
    color = nt.nodes[nombre_color]
    color.image = hechas[clave]
    if img_alfa is not None:
        nt.links.new(color.outputs["Alpha"], bsdf.inputs["Alpha"])
        if not mat.name.endswith("_Alpha"):
            mat.name += "_Alpha"
for im in list(bpy.data.images):
    if im.users == 0:
        bpy.data.images.remove(im)


# --- 4. raqueta en la mano derecha ---------------------------------------------------------
def mano_derecha(armadura, prefijo):
    return armadura.matrix_world @ armadura.data.bones[prefijo + "RightHand"].head_local


if RAQUETA:
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=RAQUETA)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    arm_h = next(o for o in nuevos if o.type == "ARMATURE")
    arm_h.data.pose_position = "REST"
    if arm_h.animation_data:
        arm_h.animation_data.action = None
    bpy.context.view_layer.update()
    raq = next(o for o in nuevos if o.name.startswith("Raqueta"))
    pref_h = next(b.name for b in arm_h.data.bones if b.name.endswith("Hips")).split("Hips")[0]
    mundo = raq.matrix_world.copy()
    desplaza = mano_derecha(arm, PREFIJO) - mano_derecha(arm_h, pref_h)
    raq.parent = None
    for o in nuevos:
        if o is not raq:
            bpy.data.objects.remove(o)
    raq.name = "Raqueta"
    raq.parent = arm
    raq.parent_type = "BONE"
    raq.parent_bone = PREFIJO + "RightHand"
    # Un objeto hijo de un hueso cuelga de la PUNTA del hueso (en la pose de reposo):
    hueso = arm.data.bones[PREFIJO + "RightHand"]
    punta = arm.matrix_world @ hueso.matrix_local @ Matrix.Translation((0, hueso.length, 0))
    raq.matrix_parent_inverse = Matrix.Identity(4)
    raq.matrix_basis = punta.inverted() @ Matrix.Translation(desplaza) @ mundo
    bpy.context.view_layer.update()
    print("[personaje] raqueta en", tuple(round(c, 3) for c in raq.matrix_world.translation),
          "mano en", tuple(round(c, 3) for c in mano_derecha(arm, PREFIJO)))
    mallas.append(raq)
    print("[personaje] raqueta colocada, desplazamiento", tuple(round(c, 3) for c in desplaza))

# --- 5. animaciones (mismo código que animar_en_blender.py) ---------------------------------
ruta_blend = os.path.join(TMP, "personaje.blend")
bpy.ops.wm.save_as_mainfile(filepath=ruta_blend)
sys.argv = ["animar", "--", ruta_blend, SALIDA] + ([RENDERS] if RENDERS else [])
codigo = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "animar_en_blender.py"), encoding="utf-8").read()
exec(compile(codigo, "animar_en_blender.py", "exec"), {"__name__": "__main__", "PREFIJO_FORZADO": PREFIJO})
