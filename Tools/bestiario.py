"""Blender 5.3 -b -t 4 -P Tools/bestiario.py. Coordenadas en el plano de las referencias."""
from pathlib import Path
import sys, math, bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent))
from taller_blender import Sculpture, OUT, STATES

ART=OUT.parents[2]/"Arte/Bestiario"
# base, altura, hombro, codo, muñeca, ojos (x,z), mentón
DATA={"Ghoul":(1325,1.76,335,400,410,35,305,441),
      "Espectro":(1415,1.93,357,380,390,28,142,249),
      "Vampiro":(1395,2.04,333,377,385,23,154,235),
      "Poltergeist":(1384,2.02,465,500,506,25,307,370)}

def sculpt(kind,lod):
    g,e,v,p=[kind==k for k in DATA]
    base,height,sh,el,wr,ex,ez,chin=DATA[kind]
    unit=height/base
    def xyz(x,z,d): return (x*unit,-d*unit,(base-z)*unit)
    s=Sculpture(kind+"_LOD"+str(lod))
    head="Cabeza"; chest="Pecho"; root="Raiz"
    depth=154 if g else 65
    bones={root:(xyz(0,base*.56,0),None),chest:(xyz(0,base*.49,0),root),
           head:(xyz(0,chin,depth),chest)}
    # Negative codes identify atlas swatches. Positive values project the frontal painting.
    ink=-1; cloth=-2; bone=-3; gold=-4; red=-5; glow=-6
    def tube(points,radii,b,col,n=6):
        for a,t,r,q in zip(points,points[1:],radii,radii[1:]):
            s.rod(xyz(*a),xyz(*t),unit*r,unit*q,col,b,max(3,n-lod))
    def loft(rows,b,col=1,n=16):
        s.rings([(*xyz(x,z,d),w*unit,r*unit) for z,w,r,d,x in reversed(rows)],
                max(5,n//(lod+1)),col,b)
    def panel(rows,b,col=1):
        # Folded cloth with thickness, a central ridge and a pointed hem.
        start=len(s.vertices)
        for x,z,d,w in rows:
            for dx,dy in [(-w,0),(0,w*.38),(w,0),(0,-w*.23)]:
                s.vertices.append(xyz(x+dx,z,d+dy))
        for j in range(len(rows)-1):
            for i in range(4):
                a=start+j*4+i; c=start+j*4+(i+1)%4
                s.faces.append((a,a+4,c+4,c));s.colors.append(col)
        end=len(s.vertices)-4
        s.faces.extend([(start,start+1,start+2,start+3),(end+3,end+2,end+1,end)])
        s.colors.extend([col,col]);s.weights.setdefault(b,[]).extend(range(start,end+4))
    waist=[600,520,480,695][list(DATA).index(kind)]
    loft([(chin-55,47,53,depth,0),(sh-65,78,74,25,0),(sh,182,101,0,0),
          (sh+58,149,114,0,0),(waist,76,68,0,0),(waist+115,122,90,0,0)],chest,n=20)
    # Cranial planes, cheekbones and receding jaw
    w=73 if g or p else 52
    top=[200,56,69,237][list(DATA).index(kind)]
    loft([(top,14,24,depth,0),(top+26,w*.78,66,depth,0),(ez-24,w,79,depth,0),
          (ez,w*.95,72,depth,0),(ez+22,w,76,depth,0),(ez+39,w*.73,64,depth,0),
          (chin-14,w*.46,47,depth+15,0),(chin,w*.26,29,depth+16,0)],head,n=24)
    if not p:
        panel([(0,ez-12,depth+70,5),(0,ez+25,depth+94,11),(0,ez+33,depth+75,3)],head)
        mouth=ez+(83 if g else 61 if e else 55)
        mw,mh=(28,41) if g else (12,24) if e else (15,12)
        s.oval(xyz(0,mouth,depth+69),(mw*unit,17*unit,mh*unit),ink,head,10-lod*2)
    if e or v:
        loft([(waist,75,65,0,0),(waist+145,115,103,0,0),(980,169,138,-8,0),
              (1220,203,167,-12,0),(base-(62 if e else 105),247 if e else 195,184,-14,0)],root,n=32)
    for side,key in [(-1,"I"),(1,"D")]:
        a,f,l,k=[name+key for name in ("Brazo","Codo","Muslo","Pierna")]
        def line(points,r,b,c=1,n=6):
            tube([(x*side,z,d) for x,z,d in points],r,b,c,n)
        def fold(rows,b=chest,c=1):
            panel([(x*side,z,d,r) for x,z,d,r in rows],b,c)
        sx=155 if not p else 131
        elbow=287 if not p else 270
        wrist=410 if g else 394
        hip=103 if g else 57
        knee=base-365
        bones.update({a:(xyz(side*sx,sh,0),chest),f:(xyz(side*elbow,el,5),a),
                      l:(xyz(side*hip,waist+85,0),root),k:(xyz(side*hip,knee,0),l)})
        line([(sx-20,sh,0),(sx+35,sh+14,0),(elbow,el,5)],[61,45,28],a,1,10)
        line([(elbow-9,el,5),(elbow+18,el,8),(wrist,wr,24)],[30,26,14],f,1,9)
        line([(wrist-6,wr,24),(wrist+35,wr+26,30)],[18,26],f,bone,8)
        for j in range(5):
            x=wrist+12+j*10
            z=wr+35-j*5
            reach=[-13,13,32,48,61][j]
            length=[92,133,151,131,92][j]*(1.19 if g or p else .78)
            line([(x,z,32),(x+reach*.8,z+length*.34,34+j*3),
                  (x+reach,z+length*.62,43),(x+reach-12,z+length,62)],
                 [10,8,6,.45],f,bone,5)
        if g or p:
            line([(hip,waist+48,0),(hip,knee,12)],[56 if g else 40,34],l,cloth,10)
            line([(hip,knee,12),(hip,base-90,0)],[49 if g else 36,24],k,1,9)
        s.oval(xyz(side*hip,base-44,35),tuple(unit*i for i in (45,79,41)),ink,k,7-lod)
        if g:
            for j in range(3):
                line([(hip+j*26-26,base-46,92),(hip+j*29-29,base-6,145)],[11,1],k,bone)
        eye=ez+(-side*7 if p else 0)
        for radius,d,c in [(21 if g else 16,68,ink),(10 if g else 6,83,glow)]:
            s.oval(xyz(side*ex,eye,depth+d),tuple(unit*i for i in (radius,radius*.56,radius)),c,head,8-lod*2)
        if not p:
            line([(6,ez-13,depth+74),(ex+13,ez-28,depth+65)],[6,11],head,1)
            line([(w-6,ez+20,depth+44),(mw+5,mouth,depth+61),(mw*.74,chin-10,depth+56)],[13,7,4],head,1)
        if g or v:
            for j in range(5 if g else 3):
                x=4+j*5
                for direction in ([1,-1] if g else [1]):
                    z=mouth-direction*(mh-3-j*2)
                    line([(x,z,depth+85),(x*.92,z+direction*(13+j%2*6),depth+88)],[3.5,.25],head,bone,5)
            if v: line([(18,188,145),(19,217,156),(18,255,162)],[6,4,.35],head,bone)

        # Cada prenda tiene perfil propio y pliegues con volumen en la espalda.
        if g or p or v:
            for j in range(4 if g else 3):
                z=sh+72+j*34
                line([(123-j*7,z-17,55),(113-j*7,z+1,92),(38,z+28,98)],
                     [7,11,3],chest,gold if p or v else bone)
        if v:
            for j in range(2):
                fold([(49,359,2,25),(86+j*12,253,-6,61-j*8),
                      (142+j*32,146+j*67,-28,27),(186+j*35,32+j*135,-50,1)],chest,red)
            for j in range(4):
                fold([(104+j*20,295,-48,28),(135+j*23,385,-91,54),
                      (165+j*44,750,-121,68),(193+j*76,1240-j*102,-138,1)],chest,red if j%2==0 else cloth)
            fold([(40,330,85,22),(127,277,49,38),(219,306,21,25),(275,340,8,1)],a,cloth)
            for j in range(3):
                line([(148+j*44,312+j*9,30),(188+j*45,241+j*28,34)],[13,1],a,red)
        if g:
            fold([(43,190,-13,11),(92,244,25,44),(117,320,75,42),(89,434,125,22),(44,487,106,1)],head,cloth)
            for j in range(4):
                line([(38+j*26,202+j*22,depth-75),(45+j*33,158+j*27,depth-82)],[10,1],head,bone)
            for j in range(3):
                fold([(42+j*32,622,82-j*8,42),(53+j*32,713,82-j*10,48),
                      (36+j*52,883-j%2*63,67-j*8,1)],root,cloth)
        if e or v:
            # Paños superpuestos sobre los costados y la espalda.
            for j in range(5):
                angle=(j+1)*math.pi/10
                xx=math.sin(angle)
                dd=math.cos(angle)
                fold([(xx*83,waist+12,-dd*70,18),(xx*138,850,-dd*128,35),
                      (xx*196,1145,-dd*169,46),(xx*(265 if e else 228),base-46-j*9,-dd*193,1)],root,cloth if e or j%2 else red)
        if g:
            for j in range(3):
                fold([(144+j*25,sh-28,12,23),(162+j*24,sh+30,24,32),
                      (166+j*31,sh+126-j*17,24,1)],a,cloth)
        if e:
            for j in range(5):
                fold([(6+j*5,31+j*4,-3-j*15,12),(47+j*10,62+j*6,23-j*17,29),
                      (58+j*15,167,20-j*22,36),(86+j*23,321,-j*25,45),
                      (87+j*35,435+j*95,-j*29,1)],head,1 if j<2 else cloth)
            for j in range(4):
                fold([(61+j*29,313,45-j*16,26),(75+j*23,368,84-j*19,33),
                      (67+j*30,448-j*19,82-j*16,1)],chest,1)
        if p:
            for j in range(3):
                xx=23+j*26
                line([(xx,252,depth-13),(xx+17,204,depth-10),
                      (xx+27+j*21,54+j*16,depth-24)],[18,12,.5],head,gold,6)
            for j in range(3):
                fold([(83+j%2*17,235+j*56,depth,2),(91+j%2*13,253+j*56,depth+5,10),
                      (86+j%2*17,274+j*56,depth,1)],head,cloth)
            for j in range(3):
                fold([(87+j*24,441,1,27),(103+j*24,574,-24,34),(102+j*59,848,-56,39),
                      (92+j*81,1189-j*146,-62,1)],chest,cloth)
    if p:
        tube([(0,242,depth),(0,191,depth),(0,19,depth-4)],[19,13,.5],head,gold)
        for j in range(32):
            ang=math.pi*2*j/32; end=ang+math.pi*2/32
            tube([(157*math.cos(ang),231+153*math.sin(ang),depth-94),
                  (157*math.cos(end),231+153*math.sin(end),depth-94)],[1.5,1.5],head,gold,4)
        panel([(0,424,81,10),(0,507,109,27),(0,733,99,38),(0,945,92,1)],chest)
    if g: tube([(0,206,depth-67),(0,105,depth-60)],[10,.4],head,bone)
    if v: panel([(0,310,100,2),(0,369,133,33),(0,419,115,2)],chest)
    return s,bones,base,unit

def human_stride(pb, state, phase):
    from mathutils import Euler
    from math import radians, sin, cos, pi
    name = pb.name
    side = -1 if name.endswith("I") else 1
    cycle = 2*pi*phase
    step = cos(cycle)*side
    amplitude = {"Walk":25,"Run":38,"Stalk":14}.get(state,0)
    sprint = state == "Run"
    lift = max(0, -sin(cycle)*side)
    x=y=z=0
    if name.startswith("Brazo"):
        y=side*(60 if sprint else 68)
        x=(9 if sprint else 2) + step*amplitude*.78
    elif name.startswith("Codo"):
        x=-(48 if sprint else 15) - lift*amplitude*.32
    elif name.startswith("Muslo"):
        x=-step*amplitude
    elif name.startswith("Pierna"):
        x=4+lift*amplitude*1.35
    elif name=="Pecho":
        x=(10 if sprint else 3)+sin(cycle)*1.2
        z=-cos(cycle)*amplitude*.17
    elif name=="Cabeza":
        x=-2+sin(cycle)*.9
        z=cos(cycle)*amplitude*.08
    elif name=="Raiz":
        y=sin(cycle)*amplitude*.07
        z=cos(cycle)*amplitude*.11
    # Apply rotations in the model axes. The generated bones point upwards
    # and their local Y axis is vertical, including the shoulder bones.
    basis=pb.bone.matrix_local.to_quaternion()
    model=Euler(tuple(map(radians,(x,y,z))),"XYZ").to_quaternion()
    return (basis.inverted() @ model @ basis).to_euler("XYZ")


def animate(rig,kind):
    ghoul=kind=='Ghoul'
    anim=rig.animation_data_create()
    for state,frames in STATES.items():
        action=bpy.data.actions.new(state);anim.action=action
        for i in range(17):
            t=i/16; wave=math.sin(2*math.pi*t); rise=math.sin(math.pi*t)
            snap=min(1,t*4); gait={"Walk":24,"Run":45,"Crawl":28,"Stalk":11}.get(state,0)
            for pb in rig.pose.bones:
                n=pb.name;side=-1 if n.endswith("I") else 1
                rx=ry=rz=0
                if n.startswith("Brazo"):
                    rx=gait*wave*side
                    if state in ("Cubrir","Sobresalto","Attack"):rx=-100*(snap if state=="Sobresalto" else rise);ry=-side*24*rise
                    if state=="Vigilar":rx=-38 if side>0 else 6;ry=side*(18+4*wave)
                elif n.startswith("Codo"):rx=-16-abs(gait*wave)*.4-(58*rise if state=="Cubrir" else 0)
                elif n.startswith("Muslo"):rx=-side*gait*wave
                elif n.startswith("Pierna"):rx=max(0,side*gait*wave)*.85
                elif n=="Cabeza":
                    rz=(22 if state in ("Vigilar","Search","Turn") else 3)*wave
                    ry=15+5*wave if state=="Vigilar" else (17*rise if state=="Sobresalto" else 2*wave)
                elif n=="Pecho":
                    rx=(18 if ghoul else 4)+2*wave
                    if state in ("Attack","Sobresalto","Appear"):rx+=33*(snap if state=="Sobresalto" else rise)
                    if state=="Recover":rx+=24*(1-t)
                    if state=="Crawl":rx+=29
                    if state=="Rise":rx+=29*(1-t)
                    if state=="Vigilar":ry=13+3*wave
                # Personalidad en la osamenta, sin desplazar la raíz ni la cápsula.
                if kind=="Espectro" and state in ("Cubrir","Idle","Recover"):
                    sob=rise*(1+.45*math.sin(6*math.pi*t))
                    if n=="Pecho":rx+=12*sob
                    if n=="Cabeza":rx+=18*rise;rz-=8*sob
                    if n.startswith("Brazo"):rz+=side*11*sob
                if kind=="Poltergeist" and state in ("Turn","Sobresalto","Vigilar","Stalk"):
                    flinch=(0,0,0,1,.3,.3,-.6,0,0)[i//2]
                    if n=="Cabeza":rz+=34*flinch
                    if n=="Pecho":ry-=22*flinch
                if kind=="Vampiro" and state in ("Vigilar","Turn","Stalk"):
                    if n=="Cabeza":rz+=24*math.sin(2*math.pi*t+math.pi/4)
                    if n.startswith("Brazo"):rx-=18*rise
                if ghoul and state in ("Crawl","Attack","Sobresalto"):
                    if n=="Pecho":ry+=11*wave
                    if n=="Cabeza":rx-=14*rise
                    if n.startswith("Codo"):rx+=side*18*wave
                if n.startswith('Brazo'): ry+=side*(42-22*rise if state in ('Attack','Sobresalto') else 48)
                pb.rotation_mode='XYZ';pb.rotation_euler=tuple(map(math.radians,(rx,ry,rz)))
                if state in ("Idle","Walk","Run","Stalk"):
                    pb.rotation_euler=human_stride(pb,state,t)
                    if n=="Raiz":
                        bob=(.012 if state=="Walk" else .025 if state=="Run" else .005)*(1-math.cos(4*math.pi*t))*.5
                        pb.location=pb.bone.matrix_local.to_quaternion().inverted() @ Vector((0,0,bob))
                        pb.keyframe_insert(data_path="location",frame=1+t*frames)
                pb.keyframe_insert(data_path="rotation_euler",frame=1+t*frames)
        track=anim.nla_tracks.new();track.name=state;track.strips.new(state,1,action);track.mute=True
        anim.action=None
    for track in anim.nla_tracks:track.mute=False


def make(kind):
    import numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True)
    dest=ART/kind;dest.mkdir(parents=True,exist_ok=True)
    source=bpy.data.images.load(str(Path.home()/"Downloads"/(kind.lower()+".png")))
    source.scale(1024,1024)
    pixels=np.empty(1024*1024*4,dtype=np.float32);source.pixels.foreach_get(pixels)
    pix=pixels.reshape(1024,1024,4)
    shades=[(.011,.008,.011),dict(Ghoul=(.047,.042,.053),Espectro=(.038,.123,.116),
            Poltergeist=(.032,.046,.054),Vampiro=(.038,.014,.029))[kind],
            (.53,.44,.34),(.55,.34,.12),(.27,.016,.031),(1,.49,.045)]
    for j,color in enumerate(shades):pix[:16,16*j:16*(j+1),:3]=color
    source.pixels.foreach_set(pixels);source.filepath_raw=str(dest/(kind+".png"))
    source.file_format="PNG";source.save();source.pack()
    mat=bpy.data.materials.new(kind+"_Piel");mat.use_nodes=True
    tex=mat.node_tree.nodes.new("ShaderNodeTexImage");tex.image=source
    mat.node_tree.links.new(tex.outputs["Color"],mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    eye=bpy.data.materials.new(kind+"_Iris");eye.use_nodes=True
    bs=eye.node_tree.nodes["Principled BSDF"];color=(1,.04 if kind=="Vampiro" else .44,.014,1)
    bs.inputs["Base Color"].default_value=color;bs.inputs["Emission Color"].default_value=color;bs.inputs["Emission Strength"].default_value=4
    s,bones,base,unit=sculpt(kind,0);mesh=bpy.data.meshes.new(kind);mesh.from_pydata(s.vertices,[],s.faces);mesh.update()
    obj=bpy.data.objects.new(kind+"_LOD0",mesh);bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat);mesh.materials.append(eye);uv=mesh.uv_layers.new()
    for face,code in zip(mesh.polygons,s.colors):
        if code==-6:face.material_index=1
        for i in face.loop_indices:
            vert=mesh.vertices[mesh.loops[i].vertex_index].co
            if code==1 and face.normal.y<.22:
                uv.data[i].uv=((543+vert.x/unit)/1086,1-(base-vert.z/unit)/1448)
            else:
                pigment=abs(code) if code<0 else 2
                uv.data[i].uv=((16*(pigment-1)+8)/1024,8/1024)
    for b,ids in s.weights.items():obj.vertex_groups.new(name=b).add(ids,1,"REPLACE")
    arm=bpy.data.armatures.new("Osamenta");rig=bpy.data.objects.new("Esqueleto",arm)
    bpy.context.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name,(point,parent) in bones.items():
        b=arm.edit_bones.new(name);b.head=point;b.tail=Vector(point)+Vector((0,0,.12))
        if parent:b.parent=arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    meshes=[];report=[]
    for level,ratio in enumerate((1,.54,.26)):
        o=obj if not level else obj.copy()
        if level:
            o.data=obj.data.copy();o.name=kind+"_LOD"+str(level);bpy.context.collection.objects.link(o)
            o.modifiers.clear()
        bpy.context.view_layer.objects.active=o
        o.data.calc_loop_triangles()
        factor=min(1,5480/len(o.data.loop_triangles))*ratio
        if factor<1:
            dec=o.modifiers.new("Detalle","DECIMATE");dec.ratio=factor;dec.use_collapse_triangulate=True
            bpy.ops.object.modifier_apply(modifier=dec.name)
        o.parent=rig;mod=o.modifiers.new("Piel","ARMATURE");mod.object=rig
        o.data.calc_loop_triangles()
        report.append((level,len(o.data.vertices),len(o.data.loop_triangles)));meshes.append(o)
    animate(rig,kind)
    scene=bpy.context.scene;scene.render.fps=24
    for track in rig.animation_data.nla_tracks:track.mute=False
    bpy.ops.export_scene.fbx(filepath=str(dest/(kind+".fbx")),object_types={"MESH","ARMATURE"},
        add_leaf_bones=False,axis_forward="-Z",axis_up="Y",bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=.5,path_mode="COPY",embed_textures=True)
    for track in rig.animation_data.nla_tracks:track.mute=True
    for b in rig.pose.bones:b.matrix_basis.identity();b.rotation_euler=(0,0,0)
    for o in meshes[1:]:o.hide_render=True;o.hide_set(True)
    bpy.context.view_layer.update()
    scene.render.engine="CYCLES";scene.cycles.samples=3
    scene.world=bpy.data.worlds.new("Estudio");scene.world.color=(.39,.40,.43)
    target=Vector((0,0,DATA[kind][1]*.5))
    bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam
    cam.data.type="ORTHO";cam.data.ortho_scale=DATA[kind][1]*1.10
    for pos,power,size in [((-2,-4,4),370,4),((2,2,3),150,3)]:
        bpy.ops.object.light_add(type="AREA",location=pos);l=bpy.context.object;l.data.energy=power;l.data.shape="DISK";l.data.size=size
        l.rotation_euler=(target-l.location).to_track_quat("-Z","Y").to_euler()
    scene.render.resolution_x=420;scene.render.resolution_y=500;scene.render.resolution_percentage=100
    for label,angle in [("frente",0),("perfil",90),("espalda",180),("perspectiva",28),("malla",0)]:
        theta=math.radians(angle);cam.location=target+Vector((3*math.sin(theta),-3*math.cos(theta),.04))
        cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
        if label=="malla":
            wire=obj.modifiers.new("Alambre","WIREFRAME");wire.thickness=.0015
        if label=="frente":
            bpy.ops.object.select_all(action="DESELECT");obj.select_set(True);bpy.context.view_layer.objects.active=obj
            for screen in bpy.data.screens:
                for area in screen.areas:
                    if area.type=="VIEW_3D":
                        region=area.spaces.active.region_3d;region.view_perspective="CAMERA"
                        area.spaces.active.shading.color_type="TEXTURE"
            bpy.context.preferences.filepaths.save_version=0
            bpy.ops.wm.save_as_mainfile(filepath=str(dest/(kind+".blend")),compress=True)
        scene.render.filepath=str(dest/(label+".png"));bpy.ops.render.render(write_still=True)
    (dest/"malla.csv").write_text("LOD,vertices,triangulos\n"+"".join(f"{a},{b},{c}\n" for a,b,c in report))
def export_motion(kind):
    # Use the authored mesh and packed textures from the Blender source.
    bpy.ops.wm.open_mainfile(filepath=str(ART/kind/(kind+".blend")))
    rig=next(o for o in bpy.context.scene.objects if o.type=="ARMATURE")
    rig.animation_data_clear()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    for pb in rig.pose.bones: pb.matrix_basis.identity()
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH" and o.find_armature()==rig]
    assert len(meshes)==3, (kind,len(meshes))
    for obj in meshes:
        obj.hide_render=False
        obj.hide_set(False)
        # Give the lower robe a little of each thigh's motion.
        if kind not in ("Espectro","Vampiro"): continue
        root=obj.vertex_groups.get("Raiz")
        if root is None: continue
        for name in ("MusloI","MusloD"):
            if not obj.vertex_groups.get(name): obj.vertex_groups.new(name=name)
        for vertex in obj.data.vertices:
            old=next((g.weight for g in vertex.groups if g.group==root.index),0)
            if old<.95: continue
            x,_,z=vertex.co
            blend=min(.36,max(0,(.79-z)*.52))
            if not blend: continue
            right=min(1,max(0,.5+x*4))
            for bone,weight in (("Raiz",1-blend),("MusloI",blend*(1-right)),("MusloD",blend*right)):
                obj.vertex_groups[bone].add([vertex.index],weight,"REPLACE")
    animate(rig,kind)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes+[rig]: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(kind+".fbx")),use_selection=True,
        object_types={"MESH","ARMATURE"},add_leaf_bones=False,axis_forward="-Z",axis_up="Y",
        bake_anim_use_all_actions=False,bake_anim_simplify_factor=.22,path_mode="COPY",embed_textures=True)
    print("MOVIMIENTO EXPORTADO",kind,len(rig.animation_data.nla_tracks),flush=True)

if __name__=="__main__":
    for kind in DATA:
        if "--motion" in sys.argv: export_motion(kind)
        else: make(kind)
