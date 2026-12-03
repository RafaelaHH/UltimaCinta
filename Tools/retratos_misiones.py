"""Render original case-file stills from the four rigs in Bestiario-Rebobinado.blend."""
from pathlib import Path
import bpy
from mathutils import Vector

project = Path(__file__).resolve().parents[1]
out = project / "Assets/Resources/Retratos"
out.mkdir(exist_ok=True)
scene = bpy.context.scene
cam = scene.camera
scene.render.resolution_x = scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.world.color = (.026, .034, .029)
rigs = sorted((o for o in scene.objects if o.type == "ARMATURE"), key=lambda o: o.matrix_world.translation.x)
for name, rig in zip(("Ghoul", "Wraith", "Vampire", "Poltergeist"), rigs):
    bone = rig.data.bones["Cabeza"]
    head = rig.matrix_world @ bone.head_local
    tail = rig.matrix_world @ bone.tail_local
    target = head.lerp(tail, .58) - Vector((0, 0, .10))
    cam.location = target + Vector((.10, -2.5, -.025))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = .54
    scene.render.filepath = str(out / (name + ".png"))
    bpy.ops.render.render(write_still=True)
