"""Build the editable cast lineup and its preview from the four exported FBXs."""
from pathlib import Path
import bpy
import runpy
import sys
from mathutils import Vector

project=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
palette=runpy.run_path(str(project/"Tools/taller_blender.py"))["COLORS"]
for name,x in zip(("Ghoul","Espectro","Vampiro","Poltergeist"),(-2.25,-.75,.75,2.25)):
    bpy.ops.import_scene.fbx(filepath=str(project/"Assets/Resources/Taller"/(name+".fbx")))
    group=bpy.context.selected_objects[:]
    pivot=bpy.data.objects.new(name+" · soporte",None)
    scene.collection.objects.link(pivot)
    for obj in group:
        if not obj.parent: obj.parent=pivot
        if obj.type=="ARMATURE":
            if obj.animation_data: obj.animation_data.action=None
            for bone in obj.pose.bones: bone.matrix_basis.identity()
    pivot.location.x=x
    pivot.rotation_euler.z=.14
for mat in bpy.data.materials:
    key=mat.name.split(".")[0]
    if key in palette: mat.diffuse_color=(*palette[key],1)
bpy.ops.object.camera_add(location=(1,-10,2.7))
cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=6.4;scene.camera=cam
scene.render.engine='BLENDER_WORKBENCH'
sh=scene.display.shading
sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_shadows=True;sh.show_cavity=True
sh.background_type='WORLD';scene.world=bpy.data.worlds.new("Estudio");scene.world.color=(.15,.16,.17)
scene.render.resolution_x=1280;scene.render.resolution_y=550;scene.render.resolution_percentage=100
(project/"ArtSource").mkdir(exist_ok=True)
name = sys.argv[sys.argv.index("--")+1] if "--" in sys.argv else "Bestiario"
scene.render.filepath=str(project/"Docs"/(name+".png"))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(project/"ArtSource"/(name+".blend")))
bpy.ops.render.render(write_still=True)
