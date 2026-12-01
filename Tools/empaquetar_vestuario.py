import bpy,sys,numpy as np
from pathlib import Path
folder=Path(sys.argv[-1])
for f in folder.glob("*-Metal.png"):
    metal=bpy.data.images.load(str(f));metal.colorspace_settings.name="Non-Color"
    rough=bpy.data.images.load(str(f.with_name(f.name.replace("-Metal","-Rugosidad"))));rough.colorspace_settings.name="Non-Color"
    a=np.empty(len(metal.pixels),dtype=np.float32);b=np.empty_like(a)
    metal.pixels.foreach_get(a);rough.pixels.foreach_get(b)
    a[3::4]=1-b[::4]
    out=bpy.data.images.new(f.stem,width=metal.size[0],height=metal.size[1],alpha=True)
    out.colorspace_settings.name="Non-Color";out.alpha_mode="CHANNEL_PACKED";out.pixels.foreach_set(a)
    out.filepath_raw=str(f.with_name(f.name.replace("-Metal","-PBR")));out.file_format="PNG";out.save()
