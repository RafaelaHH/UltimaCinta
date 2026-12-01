"""Genera copias ligeras de los cinco modelos históricos conservando las UV originales."""
import sys
from pathlib import Path
import bpy
project=Path(sys.argv[-2])
destination=Path(sys.argv[-1])
destination.mkdir(parents=True,exist_ok=True)
for name in ("sal","crusifijo","campana","espejo roto","vela negra"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(project/"Assets/Generated/Ritual"/(name+".fbx")))
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    count=0
    for o in meshes:
        o.data.calc_loop_triangles()
        count+=len(o.data.loop_triangles)
    assert count>0
    for o in meshes:
        bpy.context.view_layer.objects.active=o
        if count>7500:
            m=o.modifiers.new("Detalle de ofrenda","DECIMATE")
            m.ratio=min(1,7500/count)
            bpy.ops.object.modifier_apply(modifier=m.name)
        assert o.data.uv_layers
    bpy.ops.export_scene.fbx(filepath=str(destination/(name+".fbx")),object_types={'MESH','EMPTY'},
        bake_anim=False,embed_textures=False,path_mode='STRIP',add_leaf_bones=False)
    for o in meshes:o.data.calc_loop_triangles()
    print("OFRENDA",name,count,"->",sum(len(o.data.loop_triangles) for o in meshes),flush=True)
