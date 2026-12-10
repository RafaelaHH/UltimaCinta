"""Genera las tres piezas de jugabilidad. Blender -b -P Tools/trampas_espectrales.py"""
import math
from pathlib import Path
import bpy
from mathutils import Vector
out=Path(__file__).resolve().parents[1]/"Assets/Resources/Trampas"
out.mkdir(parents=True,exist_ok=True)

def material(name,col):
    m=bpy.data.materials.new(name);m.diffuse_color=(*col,1)
    m.use_nodes=True
    surface=m.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value=(*col,1)
    surface.inputs["Metallic"].default_value=.5 if name in ("Hierro","Laton") else .08
    surface.inputs["Roughness"].default_value=.24 if name in ("Hielo","Agua") else .40
    return m
def put(o,m):
    o.data.materials.append(m);return o
def ring(r,minor,z,m):
    bpy.ops.mesh.primitive_torus_add(location=(0,0,z),major_segments=32,minor_segments=6,major_radius=r,minor_radius=minor)
    return put(bpy.context.object,m)
def rod(a,b,r1,r2,m):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=8,radius1=r1,radius2=r2,depth=d.length,location=(a+b)*.5)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return put(o,m)
def ell(pos,scale,m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,location=pos)
    o=bpy.context.object;o.scale=scale;return put(o,m)
def build(kind):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    iron=material("Hierro",(.15,.09,.17)); ember=material("Ascua",(.71,.23,.53))
    ice=material("Hielo",(.33,.77,.90)); water=material("Agua",(.10,.39,.55))
    brass=material("Laton",(.81,.55,.22))
    if kind=="Jaula":
        for z in (.04,.84,1.81):ring(.79,.026,z,iron)
        for i in range(12):
            a=math.tau*i/12;x,y=.79*math.cos(a),.79*math.sin(a)
            rod((x,y,.03),(x,y,1.82),.024,.019,iron)
            rod((x,y,1.80),(x*.84,y*.84,2.09),.034,.005,ember)
    elif kind=="Nudo":
        ring(.60,.028,.045,iron);ring(.47,.022,.055,ember)
        for i in range(9):
            a=math.tau*i/9;x,y=math.cos(a),math.sin(a)
            rod((.29*x,.29*y,.04),(.54*x,.54*y,.15),.045,.036,iron)
            rod((.54*x,.54*y,.15),(.43*x,.43*y,.27),.036,.003,ember)
        ell((0,0,.085),(.13,.13,.085),ember)
    else:
        ell((0,0,.026),(.69,.57,.025),water)
        for i in range(7):
            a=i*math.tau/7;x,y=math.cos(a),math.sin(a)
            ell((.48*x,.43*y,.025),(.25,.20,.019),water)
            rod((.47*x,.41*y,.03),(.56*x,.51*y,.17),.046,.002,ice)
        rod((-.29,.02,.105),(-.10,.02,.105),.096,.092,ice)
        rod((-.10,.02,.105),(-.06,.02,.105),.092,.038,ice)
        rod((-.06,.02,.105),(.04,.02,.105),.037,.037,brass)
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=kind
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=str(out/(kind+".fbx")),use_selection=True,add_leaf_bones=False,bake_anim=False,axis_forward="-Z",axis_up="Y")
    print("MODELO",kind,len(o.data.vertices))
for k in ("Jaula","Nudo","AguaHelada"):build(k)
