"""
Crea las animaciones del tenista en Blender y exporta Tenista_Animado.fbx.

Las poses se definen con rotaciones sobre los ejes del mundo EN LA POSE DE REPOSO
(el personaje mira hacia -Y, su izquierda es +X y arriba es +Z). Cada rotación se
aplica en la articulación del hueso y se hereda en la cadena (hombro -> codo -> mano).

Uso: python animar.py <Tenista.blend> <salida.fbx> [carpeta_renders]
"""
import math
import sys

import bpy
from mathutils import Quaternion, Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
BLEND, SALIDA = args[0], args[1]
RENDERS = args[2] if len(args) > 2 else None
FPS = 30

bpy.ops.wm.open_mainfile(filepath=BLEND)
esc = bpy.context.scene
esc.render.fps = FPS
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
# Prefijo de los huesos: "mixamorig:", "mixamorig5:"... según el personaje de Mixamo
P = next(b.name for b in arm.data.bones if b.name.endswith("Hips")).split("Hips")[0]


def R(eje, grados):
    ejes = {"X": Vector((1, 0, 0)), "Y": Vector((0, 1, 0)), "Z": Vector((0, 0, 1))}
    return Quaternion(ejes[eje], math.radians(grados))


def comp(*rots):
    """comp(A, B, C) = A @ B @ C: se aplica primero C, luego B, luego A."""
    q = Quaternion()
    for r in rots:
        q = q @ r
    return q


# ----------------------------------------------------------------------------
# Construcción de una pose (diccionario hueso -> rotación en ejes de reposo)
# ----------------------------------------------------------------------------
def pierna(lado, muslo, rodilla, abrir=0.0):
    """muslo > 0: hacia delante; rodilla > 0: flexión. El pie queda plano."""
    s = 1 if lado == "Left" else -1
    return {
        f"{lado}UpLeg": comp(R("Y", -s * abrir), R("X", -muslo)),
        f"{lado}Leg": R("X", rodilla),
        f"{lado}Foot": R("X", muslo - rodilla),
    }


def brazo(lado, bajar, adelante, codo, giro=0.0, mano=0.0):
    """
    bajar: grados desde la horizontal (90 = pegado al cuerpo).
    adelante: grados hacia delante en el plano horizontal (negativo = hacia atrás).
    codo: flexión del codo (el antebrazo se dobla hacia delante).
    giro: rotación del brazo sobre su propio eje.
    """
    s = 1 if lado == "Left" else -1          # el brazo izquierdo apunta a +X, el derecho a -X
    return {
        f"{lado}Arm": comp(R("Z", -s * adelante), R("Y", s * bajar), R("X", giro)),
        f"{lado}ForeArm": R("Z", -s * codo),
        f"{lado}Hand": R("Y", s * mano),
    }


def dedos(lado, cierre):
    s = 1 if lado == "Left" else -1
    d = {}
    for dedo in ("Index", "Middle", "Ring", "Pinky"):
        for k in (1, 2, 3):
            d[f"{lado}Hand{dedo}{k}"] = R("Y", s * cierre)
    d[f"{lado}HandThumb1"] = R("Z", -s * 20)
    return d


def tronco(inclinar=0.0, girar=0.0, ladear=0.0):
    """inclinar > 0: hacia delante; girar > 0: hombros hacia la izquierda del jugador."""
    r = comp(R("Z", girar / 3), R("X", inclinar / 3), R("Y", ladear / 3))
    return {"Spine": r, "Spine1": r, "Spine2": r,
            "Neck": comp(R("Z", -girar * 0.35), R("X", -inclinar * 0.5)),
            "Head": R("Z", -girar * 0.25)}


def pose(*partes, bajar_cadera=0.0, cadera_lado=0.0, girar_cadera=0.0):
    p = {"Hips": R("Z", girar_cadera)}
    for parte in partes:
        p.update(parte)
    p["_loc"] = Vector((cadera_lado, 0, -bajar_cadera))
    return p


def flexion(bajar):
    """Ángulo de muslo/rodilla para bajar la cadera 'bajar' metros con el pie debajo."""
    a = math.degrees(math.acos(max(-1, 1 - bajar / 0.91)))
    return a, 2 * a


# ----------------------------------------------------------------------------
# Poses clave
# ----------------------------------------------------------------------------
GRIP = {**dedos("Right", 55), **dedos("Left", 25)}


def espera(bob=0.0):
    a, k = flexion(0.09 + bob)
    return pose(tronco(inclinar=14), pierna("Left", a, k, 9), pierna("Right", a, k, 9),
                brazo("Right", 70, 32, 48, giro=-20, mano=-15),
                brazo("Left", 68, 40, 70),
                GRIP, bajar_cadera=0.09 + bob)


def correr(fase):
    """fase 0..1 de un ciclo de dos pasos."""
    w = 2 * math.pi * fase
    sl, sr = math.sin(w), math.sin(w + math.pi)
    def p(s):   # muslo y rodilla según la fase de cada pierna
        muslo = 32 * s
        rodilla = 25 + 50 * max(0.0, math.sin(w if s is sl else w + math.pi + 0.0) if False else 0.0)
        return muslo
    ml, mr = 34 * sl, 34 * sr
    # la rodilla se dobla mucho cuando la pierna pasa por detrás (recogida)
    kl = 20 + 70 * max(0.0, -math.sin(w - 0.6))
    kr = 20 + 70 * max(0.0, -math.sin(w + math.pi - 0.6))
    bob = 0.03 * abs(math.cos(w))
    return pose(tronco(inclinar=16, girar=6 * sl),
                {"LeftUpLeg": R("X", -ml), "LeftLeg": R("X", kl), "LeftFoot": R("X", ml - kl + 10),
                 "RightUpLeg": R("X", -mr), "RightLeg": R("X", kr), "RightFoot": R("X", mr - kr + 10)},
                brazo("Right", 68, 30 + 25 * sl, 75, giro=-20, mano=-10),
                brazo("Left", 72, 10 - 35 * sl, 90),
                GRIP, bajar_cadera=0.06 + bob)


def derecha(t):
    """Golpe de derecha: t 0..1 (0.45 = impacto)."""
    a, k = flexion(0.10)
    claves = [  # (t, giro tronco, brazo: bajar, adelante, codo, giro_brazo, mano)
        (0.00, 0, 70, 32, 48, -20, -15),
        (0.30, -55, 40, -60, 40, -40, -30),     # preparación: hombros girados, raqueta atrás
        (0.45, -5, 55, 20, 25, -30, -5),        # impacto delante del cuerpo
        (0.65, 45, 5, 110, 70, 10, 10),         # terminación por encima del hombro izquierdo
        (1.00, 0, 70, 32, 48, -20, -15),
    ]
    return _interp_golpe(claves, t, a, k, brazo_izq=lambda g: brazo("Left", 40 + 0.3 * abs(g), 70 - 0.5 * g, 30))


def reves(t):
    """Revés a una mano: t 0..1 (0.45 = impacto)."""
    a, k = flexion(0.10)
    claves = [
        (0.00, 0, 70, 32, 48, -20, -15),
        (0.30, 60, 55, 150, 80, 30, 20),        # raqueta atrás por el lado izquierdo
        (0.45, 15, 65, 95, 20, 10, 5),          # impacto
        (0.65, -40, 20, -10, 20, -20, 0),       # terminación alta hacia la derecha
        (1.00, 0, 70, 32, 48, -20, -15),
    ]
    return _interp_golpe(claves, t, a, k, brazo_izq=lambda g: brazo("Left", 70, 20 - 0.6 * g, 40))


def saque(t):
    """Saque: t 0..1 (0.55 = impacto arriba)."""
    claves = [  # (t, giro, inclinar, brazoD: bajar, adelante, codo, giro, mano, brazoI: bajar, adelante, bajar_cadera)
        (0.00, -30, 5, 62, 40, 60, -20, -10, 60, 50, 0.04),
        (0.30, -50, -10, -40, -30, 120, -60, 0, -70, 60, 0.14),   # trofeo: brazo izq. arriba, raqueta detrás
        (0.55, -10, 5, -80, 20, 5, -20, 10, 20, 70, 0.0),         # impacto: brazo estirado arriba
        (0.80, 35, 30, 40, 120, 40, 10, 10, 75, 30, 0.08),        # terminación cruzando el cuerpo
        (1.00, 0, 14, 70, 32, 48, -20, -15, 68, 40, 0.09),
    ]
    v = _interp(claves, t)
    g, inc, bd, ad, cd, gd, md, bi, ai, h = v
    a, k = flexion(h)
    return pose(tronco(inclinar=inc, girar=g), pierna("Left", a, k, 12), pierna("Right", a, k, 12),
                brazo("Right", bd, ad, cd, giro=gd, mano=md), brazo("Left", bi, ai, 10),
                GRIP, bajar_cadera=h, girar_cadera=g * 0.4)


def caminar(fase):
    w = 2 * math.pi * fase
    sl, sr = math.sin(w), math.sin(w + math.pi)
    ml, mr = 22 * sl, 22 * sr
    kl = 8 + 40 * max(0.0, -math.sin(w - 0.9))
    kr = 8 + 40 * max(0.0, -math.sin(w + math.pi - 0.9))
    bob = 0.012 * abs(math.cos(w))
    return pose(tronco(inclinar=3, girar=4 * sl),
                {"LeftUpLeg": R("X", -ml), "LeftLeg": R("X", kl), "LeftFoot": R("X", ml - kl + 5),
                 "RightUpLeg": R("X", -mr), "RightLeg": R("X", kr), "RightFoot": R("X", mr - kr + 5)},
                brazo("Right", 80, 8 + 18 * sl, 25, giro=-10),
                brazo("Left", 80, -8 - 18 * sl, 15),
                GRIP, bajar_cadera=0.015 + bob)


def sentado(t, aplaudir=False):
    """Sentado en la grada (la cadera baja hasta la altura de un asiento de ~0,5 m)."""
    piernas = {**pierna("Left", 88, 92, 10), **pierna("Right", 88, 92, 10)}
    if aplaudir:
        golpe = math.sin(2 * math.pi * 3 * t)          # 3 palmadas por ciclo
        brazos = {**brazo("Right", 40, 72 + 10 * golpe, 105), **brazo("Left", 40, 72 + 10 * golpe, 105)}
        inc = 4
    else:
        res = 0.5 * math.sin(2 * math.pi * t)
        brazos = {**brazo("Right", 78, 62, 45 + 3 * res), **brazo("Left", 78, 62, 45 + 3 * res)}
        inc = 6 + res
    return pose(tronco(inclinar=inc), piernas, brazos, dedos("Right", 20), dedos("Left", 20), bajar_cadera=0.47)


def trofeo(t):
    """Levanta el trofeo por encima de la cabeza con las dos manos, dando saltitos."""
    w = 2 * math.pi * t
    sube = 0.5 + 0.5 * math.sin(w)
    a, k = flexion(0.06 + 0.06 * (1 - sube))
    return pose(tronco(inclinar=-6),
                pierna("Left", a, k, 8), pierna("Right", a, k, 8),
                brazo("Right", -62 - 10 * sube, 30, 55 - 15 * sube, giro=-30),
                brazo("Left", -62 - 10 * sube, 30, 55 - 15 * sube, giro=30),
                dedos("Right", 50), dedos("Left", 50), bajar_cadera=0.06 + 0.06 * (1 - sube))


def _interp(claves, t):
    for (t0, *v0), (t1, *v1) in zip(claves[:-1], claves[1:]):
        if t0 <= t <= t1:
            f = (t - t0) / (t1 - t0)
            f = f * f * (3 - 2 * f)            # suavizado
            return [x0 + (x1 - x0) * f for x0, x1 in zip(v0, v1)]
    return claves[-1][1:]


def _interp_golpe(claves, t, a, k, brazo_izq):
    g, bd, ad, cd, gd, md = _interp(claves, t)
    return pose(tronco(inclinar=14, girar=g),
                pierna("Left", a, k, 12), pierna("Right", a, k, 12),
                brazo("Right", bd, ad, cd, giro=gd, mano=md), brazo_izq(g),
                GRIP, bajar_cadera=0.10, girar_cadera=g * 0.45)


# ----------------------------------------------------------------------------
# Escritura de las acciones
# ----------------------------------------------------------------------------
pbs = arm.pose.bones
for pb in pbs:
    pb.rotation_mode = "QUATERNION"
REPOSO = {pb.name: pb.bone.matrix_local.to_quaternion() for pb in pbs}


def aplicar(p):
    for pb in pbs:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    for nombre, q in p.items():
        if nombre == "_loc":
            continue
        pb = pbs[P + nombre]
        qr = REPOSO[pb.name]
        pb.rotation_quaternion = qr.inverted() @ q @ qr
    hips = pbs[P + "Hips"]
    hips.location = REPOSO[hips.name].inverted() @ p["_loc"]


def crear_accion(nombre, funcion, segundos, bucle):
    act = bpy.data.actions.new(nombre)
    act.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = act
    n = max(2, round(segundos * FPS))
    for i in range(n + 1):
        t = i / n
        aplicar(funcion(t))
        for pb in pbs:
            pb.keyframe_insert("rotation_quaternion", frame=i + 1)
        pbs[P + "Hips"].keyframe_insert("location", frame=i + 1)
    act.frame_range = (1, n + 1)
    return act


ACCIONES = [
    ("Espera", lambda t: espera(0.012 * math.sin(2 * math.pi * t)), 1.2, True),
    ("Correr", correr, 0.62, True),
    ("Derecha", derecha, 0.9, False),
    ("Reves", reves, 0.9, False),
    ("Saque", saque, 1.2, False),
    ("Caminar", caminar, 1.05, True),
    ("Sentado", lambda t: sentado(t, False), 3.0, True),
    ("Aplaudir", lambda t: sentado(t, True), 1.0, True),
    ("Trofeo", trofeo, 1.3, True),
]
acts = [crear_accion(*a) for a in ACCIONES]

# ----------------------------------------------------------------------------
# Renders de comprobación (opcional)
# ----------------------------------------------------------------------------
if RENDERS:
    import os
    os.makedirs(RENDERS, exist_ok=True)
    esc.render.engine = "CYCLES"
    esc.cycles.device = "CPU"
    esc.cycles.samples = 6
    esc.render.resolution_x, esc.render.resolution_y = 300, 360
    esc.render.film_transparent = False
    cam_data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_data)
    esc.collection.objects.link(cam)
    esc.camera = cam
    luz = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
    luz.data.energy = 4
    luz.rotation_euler = (math.radians(40), 0, math.radians(30))
    esc.collection.objects.link(luz)
    if esc.world is None:
        esc.world = bpy.data.worlds.new("W")
    esc.world.color = (0.6, 0.65, 0.7)
    vistas = {"frente": (Vector((1.6, -4.2, 1.3)),), "lado": (Vector((4.4, 0.4, 1.3)),)}
    for act, (nombre, _, seg, _) in zip(acts, ACCIONES):
        arm.animation_data.action = act
        n = int(act.frame_range[1])
        for vista, (pos,) in vistas.items():
            cam.location = pos
            d = Vector((0, 0, 1.0)) - pos
            cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
            for f in sorted({1, int(n * 0.3) + 1, int(n * 0.45) + 1, int(n * 0.65) + 1}):
                esc.frame_set(f)
                esc.render.filepath = f"{RENDERS}/{nombre}_{vista}_{f:02d}.png"
                bpy.ops.render.render(write_still=True)

# ----------------------------------------------------------------------------
# Exportación (mismas opciones que el FBX original + todas las acciones)
# ----------------------------------------------------------------------------
arm.animation_data.action = None
aplicar({"_loc": Vector()})
for o in bpy.data.objects:
    o.select_set(o is arm or o.parent is arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=SALIDA, use_selection=True, add_leaf_bones=False,
                         path_mode="COPY", embed_textures=True,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                         apply_scale_options="FBX_SCALE_UNITS")
print("EXPORTADO", SALIDA)
