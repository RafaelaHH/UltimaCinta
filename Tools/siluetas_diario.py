"""Generate black journal cutouts from the original four rigs in Bestiario-Rebobinado.blend."""
from pathlib import Path
import bpy
from mathutils import Vector
out = Path(__file__).resolve().parents[1] / "Assets/Resources/Retratos"
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "FLAT"
scene.display.shading.color_type = "SINGLE"
scene.display.shading.single_color = (0.003,0.003,0.003)
scene.display.shading.show_shadows = False
scene.display.shading.show_specular_highlight = False
scene.render.film_transparent = True
scene.render.image_settings.color_mode = "RGBA"
scene.render.resolution_x = scene.render.resolution_y = 384
scene.render.resolution_percentage = 100
rigs = sorted((o for o in scene.objects if o.type == "ARMATURE"), key=lambda o:o.matrix_world.translation.x)
assert len(rigs)==4
for name,rig in zip(("Ghoul","Wraith","Vampire","Poltergeist"),rigs):
    meshes=[o for o in rig.children_recursive if o.type=="MESH" and not o.hide_render]
    assert meshes
    for o in scene.objects:
        if o.type=="MESH": o.hide_render = o not in meshes
    corners=[o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    lo=Vector([min(v[i] for v in corners) for i in range(3)])
    hi=Vector([max(v[i] for v in corners) for i in range(3)])
    target=(lo+hi)*.5
    cam=scene.camera
    cam.location=target+Vector((.4,-5,.1))
    cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.type="ORTHO"
    cam.data.ortho_scale=max(hi.x-lo.x,hi.z-lo.z)*1.12
    scene.render.filepath=str(out/(name+"-silueta.png"))
    bpy.ops.render.render(write_still=True)
    for o in scene.objects:
        if o.type=="MESH": o.hide_render=False
