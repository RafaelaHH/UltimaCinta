"""Blender 5.3 -b -t 4 -P Tools/filmar_bestiario.py. Produces journal portraits and 4x2 animated face atlases."""
from pathlib import Path
from tempfile import TemporaryDirectory
import math
import bpy
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/Retratos"
# Close-up direction, framing and the gesture that breaks the stillness.
CAST = [
    ("Ghoul", "Ghoul", "Attack", .04, .115, -.25),
    ("Espectro", "Wraith", "Cubrir", .06, .116, .20),
    ("Vampiro", "Vampire", "Vigilar", .07, .110, -.32),
    ("Poltergeist", "Poltergeist", "Sobresalto", .04, .081, .24),
]


def film(name, profile, clip, forward, eye_height, drift):
    bpy.ops.wm.open_mainfile(filepath=str(ROOT / f"Arte/Bestiario/{name}/{name}.blend"))
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == "ARMATURE")
    bone = rig.pose.bones["Cabeza"]
    rest = bone.bone.matrix_local
    eye = bone.bone.head_local + Vector((0, -forward, eye_height))
    anim = rig.animation_data
    for strip_track in anim.nla_tracks:
        strip_track.mute = True
    cam = scene.camera
    cam.data.type = "PERSP"
    cam.data.lens = 45
    cam.data.clip_start = .025
    scene.cycles.samples = 4
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"

    def expose(path, x, distance, lift):
        bpy.context.view_layer.update()
        target = rig.matrix_world @ bone.matrix @ rest.inverted() @ eye
        cam.location = target + Vector((x, -distance, lift))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)

    scene.render.resolution_x = scene.render.resolution_y = 512
    expose(OUT / (profile + ".png"), drift * .27, .67, .025)
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    action = bpy.data.actions[clip]
    anim.action = action
    anim.action_slot = action.slots[0]
    start, end = action.frame_range
    w, h = 512, 288
    scene.render.resolution_x, scene.render.resolution_y = w, h
    sheet = np.empty((h*2, w*4, 4), np.float32)
    approach = [0, .10, .26, .74, 1, .89, .94, .78]
    with TemporaryDirectory() as temp:
        for index, rush in enumerate(approach):
            phase = index / 7
            scene.frame_set(round(start + (end-start)*phase))
            shot = Path(temp) / f"{index}.png"
            expose(shot, drift * (1-rush) + .025*math.sin(phase*math.tau), .97 - .57*rush, -.04 + .055*rush)
            frame = bpy.data.images.load(str(shot))
            pixels = np.empty(w*h*4, np.float32)
            frame.pixels.foreach_get(pixels)
            x, y = index % 4 * w, (1-index//4)*h
            sheet[y:y+h, x:x+w] = pixels.reshape(h, w, 4)
            bpy.data.images.remove(frame)
    image = bpy.data.images.new(profile+"-susto", width=w*4, height=h*2, alpha=True)
    image.pixels.foreach_set(sheet.ravel())
    image.filepath_raw = str(OUT / (profile+"-susto.png"))
    image.file_format = "PNG"
    image.save()


for actor in CAST:
    film(*actor)
