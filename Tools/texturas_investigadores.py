"""Extrae el vestuario pintado en los cuatro FBX originales y conserva sus coordenadas UV."""
import bpy,sys
from pathlib import Path
root,out=map(Path,sys.argv[-2:])
out.mkdir(parents=True,exist_ok=True)
for f in (root/"Assets/Generated/Jugadores").glob("*.fbx"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f),use_image_search=False)
    for image in bpy.data.images:
        if not image.packed_file: continue
        for suffix, channel in (("_normal.png","Normal"),("_roughness.png","Rugosidad"),("_metallic.png","Metal"),("20250901.png","Color")):
            if not image.name.endswith(suffix): continue
            image.scale(1024,1024)
            image.filepath_raw=str(out/(f.stem+"-"+channel+".png"))
            image.file_format='PNG';image.save()
            print("MAPA",f.stem,channel,flush=True)
