"""Export the four recoverable objects without touching any existing Blender file."""
import bpy
import math
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "Assets/Resources/Rebobinado"
root.mkdir(parents=True, exist_ok=True)

def material(name, color, metal):
    value = bpy.data.materials.new(name)
    value.diffuse_color = (*color, 1)
    value.use_nodes = True
    shader = value.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = .44
    return value

def block(pos, size, finish, bevel=.004):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    obj = bpy.context.object
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    rounded = obj.modifiers.new("Bordes gastados", "BEVEL")
    rounded.width = bevel
    rounded.segments = 2
    obj.modifiers.new("Normales", "WEIGHTED_NORMAL")
    obj.data.materials.append(finish)

def ring(pos, radius, width, finish):
    bpy.ops.mesh.primitive_torus_add(major_segments=20, minor_segments=7,
        location=pos, major_radius=radius, minor_radius=width, rotation=(math.pi/2,0,0))
    obj = bpy.context.object
    obj.data.materials.append(finish)
    for face in obj.data.polygons:
        face.use_smooth = True

for name in ("Placa", "Medallon", "LlaveJuego", "LlaveCuna"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    brass = material("Laton picado", (.36,.19,.062), .67)
    steel = material("Hierro ahumado", (.12,.085,.069), .53)
    red = material("Lacre envejecido", (.22,.04,.038), .08)
    if name == "Placa":
        block((0,0,0), (.135,.014,.081), steel, .007)
        for z in (-.028,.028):
            block((0,-.01,z), (.10,.005,.005), brass, .001)
        for i in range(3):
            block((i*.03-.03,-.011,0), (.007,.004,.025), brass, .001)
    elif name == "Medallon":
        ring((0,0,0), .045,.006, brass)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8)
        face = bpy.context.object
        face.scale = (.041,.007,.041)
        face.data.materials.append(red)
        ring((0,0,.061), .012,.003, steel)
    else:
        ring((0,0,.047), .029 if name == "LlaveCuna" else .021, .005, brass)
        block((0,0,-.006), (.014,.012,.07), steel)
        block((.016,0,-.043), (.041,.013,.018), brass)
        block((.032,0,-.032), (.009,.013,.026), brass, .002)
    bpy.ops.export_scene.fbx(filepath=str(root/(name+".fbx")), axis_forward="-Z", axis_up="Y",
        bake_anim=False, add_leaf_bones=False)
