"""Run with Blender --background --factory-startup --python Tools/taller_blender.py."""
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Taller"
OUT.mkdir(parents=True, exist_ok=True)
COLORS = {"Hueso": (.71,.57,.37), "Luto": (.038,.032,.055),
          "Lacre": (.38,.047,.058), "Cardenillo": (.09,.32,.30),
          "Oro": (.65,.34,.09), "Nacar": (.77,.84,.73), "Nogal": (.20,.082,.042),
          "Pizarra": (.095,.13,.16), "Ascua": (1,.36,.06)}
STATES = {"Idle":48,"Stalk":35,"Walk":24,"Run":16,"Turn":20,"Search":40,
          "Attack":16,"Recover":20,"Appear":18,"Crawl":34,"Rise":20,
          "Vigilar":64,"Cubrir":30,"Sobresalto":12}


class Sculpture:
    def __init__(self,name):
        self.name=name
        self.vertices=[]; self.faces=[]; self.colors=[]; self.weights={}

    def rings(self, rows, n, color, bone=None, phase=0):
        start=len(self.vertices)
        for x,y,z,rx,ry in rows:
            for i in range(n):
                a=phase+2*math.pi*i/n
                self.vertices.append((x+rx*math.cos(a),y+ry*math.sin(a),z))
        faces=[tuple(start+i for i in reversed(range(n)))]
        for j in range(len(rows)-1):
            for i in range(n):
                a=start+j*n+i; b=start+j*n+(i+1)%n
                faces.append((a,b,b+n,a+n))
        faces.append(tuple(start+(len(rows)-1)*n+i for i in range(n)))
        self.faces.extend(faces); self.colors.extend([color]*len(faces))
        if bone: self.weights.setdefault(bone,[]).extend(range(start,len(self.vertices)))

    def oval(self,p,r,color,bone=None,n=8):
        x,y,z=p; a,b,c=r
        self.rings([(x,y,z+h*c,a*w,b*w) for h,w in
                    [(-1,.24),(-.55,.84),(.12,1),(.68,.78),(1,.22)]],n,color,bone)

    def box(self,p,size,color,bone=None):
        x,y,z=p; a,b,c=size
        self.rings([(x,y,z+s*c/2,a/math.sqrt(2),b/math.sqrt(2)) for s in [-1,1]],
                   4,color,bone,math.pi/4)

    def rod(self,a,b,r,t,color,bone=None,n=7):
        a,b=Vector(a),Vector(b)
        axis=(b-a).normalized()
        ref=Vector((0,0,1)) if abs(axis.z)<.85 else Vector((0,1,0))
        u=axis.cross(ref).normalized(); v=axis.cross(u)
        start=len(self.vertices)
        for point,width in [(a,r),(b,t)]:
            for i in range(n):
                angle=2*math.pi*i/n
                self.vertices.append(tuple(point+width*(u*math.cos(angle)+v*math.sin(angle))))
        faces=[tuple(start+i for i in reversed(range(n))),tuple(start+n+i for i in range(n))]
        faces += [(start+i,start+(i+1)%n,start+n+(i+1)%n,start+n+i) for i in range(n)]
        self.faces.extend(faces);self.colors.extend([color]*len(faces))
        if bone:self.weights.setdefault(bone,[]).extend(range(start,len(self.vertices)))

    def finish(self, smooth=False):
        mesh=bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.vertices,[],self.faces); mesh.update()
        obj=bpy.data.objects.new(self.name,mesh);bpy.context.collection.objects.link(obj)
        palette=list(dict.fromkeys(self.colors))
        for key in palette:
            mat=bpy.data.materials.get(key) or bpy.data.materials.new(key)
            mat.diffuse_color=(*COLORS[key],1)
            mat.use_nodes=True
            mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*COLORS[key],1)
            mesh.materials.append(mat)
        for face,color in zip(mesh.polygons,self.colors):
            face.material_index=palette.index(color)
            face.use_smooth = smooth
        for bone,indices in self.weights.items(): obj.vertex_groups.new(name=bone).add(indices,1,'REPLACE')
        mesh.calc_loop_triangles()
        print(f"TALLER {self.name}: {len(mesh.loop_triangles)} triángulos")
        assert len(mesh.loop_triangles)<4000
        return obj


def creature(kind):
    s=Sculpture(kind)
    ghoul=kind=="Ghoul"; vamp=kind=="Vampiro"; veil=kind=="Espectro"
    coat="Lacre" if vamp else "Cardenillo" if veil else "Pizarra"
    h=1.44 if ghoul else 1.86 if vamp else 1.73
    head_y=-.21 if ghoul else -.015
    bones={"Raiz":((0,0,.82),None),"Pecho":((0,0,1),"Raiz"),"Cabeza":((0,head_y,h-.20),"Pecho")}
    s.rings([(0,.02,.74,.17,.12),(0,.03,1.02,.13,.11),(0,.04,1.30,.28,.16),
             (0,head_y, h-.24,.10,.09)],9,coat,"Pecho")
    s.rings([(0,head_y+.01,h-.22,.084,.087),
             (0,head_y-.033,h-.17,.093,.105),
             (0,head_y-.014,h-.09,.116,.122),
             (0,head_y+.004,h-.004,.124,.119),
             (0,head_y+.018,h+.078,.091,.091),
             (0,head_y+.020,h+.108,.047,.057)],16,"Hueso","Cabeza")
    s.oval((0,head_y-.12,h-.112),(.023,.043,.053),"Hueso","Cabeza",9)
    s.rod((-.038,head_y-.121,h-.167),(.037,head_y-.121,h-.165),
          .006,.006,"Luto","Cabeza",7)
    for sign,side in [(-1,"I"),(1,"D")]:
        arm,fore,leg,shin="Brazo"+side,"Codo"+side,"Muslo"+side,"Pierna"+side
        shoulder=(sign*.25,0,1.30); elbow=(sign*(.43 if ghoul else .30),-.05,1.03)
        wrist=(sign*(.50 if ghoul else .32),-.17,.75)
        hip=(sign*.12,0,.80); knee=(sign*.15,-.09,.42); ankle=(sign*.18,.025,.09)
        bones.update({arm:(shoulder,"Pecho"),fore:(elbow,arm),leg:(hip,"Raiz"),shin:(knee,leg)})
        s.rod(shoulder,elbow,.09,.056,coat,arm);s.rod(elbow,wrist,.065,.038,"Hueso",fore)
        s.oval(wrist,(.053,.038,.073),"Hueso",fore)
        for f in range(4):
            dx=(f-1.5)*.021
            s.rod((wrist[0]+dx,wrist[1],.72),(wrist[0]+dx*1.55,wrist[1]-.048,.59+abs(dx)),
                  .013,.003,"Hueso",fore,5)
        s.rod(hip,knee,.105,.064,coat,leg);s.rod(knee,ankle,.075,.04,"Pizarra",shin)
        s.oval((ankle[0],-.055,.075),(.075,.15,.072),"Luto",shin)
        s.oval((sign*.054,head_y-.119,h-.070),(.036,.013,.015),"Luto","Cabeza",10)
        s.oval((sign*.053,head_y-.128,h-.071),(.011,.006,.009),"Nacar","Cabeza",8)
        if vamp:
            s.rod((sign*.085,0,1.48),(sign*.19,.075,1.64),.075,.013,"Lacre","Pecho",7)
            s.rod((sign*.034,head_y-.135,h-.155),(sign*.036,head_y-.14,h-.191),.009,.002,"Nacar","Cabeza",6)
        elif ghoul:
            s.rod((sign*.195,-.09,1.28),(sign*.151,-.116,.88),.026,.018,"Nogal","Pecho")
        elif veil:
            s.rod((sign*.12,.035,h+.035),(sign*.16,.045,1.13),.095,.025,"Cardenillo","Cabeza")
        else:
            for j in range(3):
                z=1.02+j*.12
                s.rod((sign*.07,-.145,z),(sign*.24,-.12,z+.065),.035,.022,"Oro","Pecho",5)
    if veil or vamp:
        s.rings([(0,.07,.16,.34,.21),(0,.07,.43,.27,.17),(0,.035,.86,.155,.13)],
                11,coat,"Raiz")
    if veil:
        s.rings([(0,.12,.32,.37,.13),(0,.14,.89,.29,.12),(0,.11,1.31,.27,.13),
                 (0,.09,h+.16,.16,.13)],11,"Cardenillo","Pecho")
        s.rings([(0,0,1.28,.31,.17),(0,0,1.45,.21,.15),(0,0,1.52,.11,.10)],10,"Nacar","Pecho")
        s.rings([(0,.024,h+.017,.139,.121),(0,.035,h+.111,.10,.10),(0,.041,h+.129,.043,.05)],13,"Luto","Cabeza")
        for j in range(3):s.oval((0,-.155,1.09+j*.09),(.024,.017,.027),"Oro","Pecho")
    elif vamp:
        s.rings([(0,.22,.12,.46,.14),(0,.20,.74,.35,.12),(0,.16,1.35,.36,.13),
                 (0,.10,1.58,.16,.08)],10,"Luto","Pecho")
        for side in (-1,1):
            s.rod((side*.22,-.08,1.36),(side*.035,-.16,1.01),.067,.016,"Lacre","Pecho",4)
            s.oval((side*.23,0,1.31),(.135,.115,.10),"Luto","Pecho")
        s.oval((0,-.165,1.32),(.065,.022,.088),"Oro","Pecho",6)
        s.oval((0,-.187,1.32),(.037,.014,.057),"Lacre","Pecho",6)
    elif ghoul:
        s.oval((0,.10,1.31),(.25,.19,.20),"Pizarra","Pecho")
        for side in (-1,1):
            s.rod((side*.11,head_y-.09,h-.14),(side*.09,head_y-.24,h-.19),.045,.021,"Hueso","Cabeza")
            for i in range(3):
                x=side*.18+(i-1)*.042
                s.rod((x,-.11,.08),(x,-.25,.035),.025,.003,"Hueso","Pierna"+("I" if side<0 else "D"))
        s.oval((0,head_y-.11,h-.166),(.095,.068,.064),"Luto","Cabeza")
    else:
        s.oval((.047,-.127,h-.127),(.072,.026,.082),"Nogal","Cabeza",12)
        s.rod((-.011,-.153,h-.151),(.087,-.15,h-.124),.007,.003,"Luto","Cabeza")
        s.rod((.053,-.139,h-.179),(.063,-.153,h-.107),.005,.003,"Luto","Cabeza")
        s.oval((0,.036,h+.032),(.13,.104,.081),"Luto","Cabeza",12)
    obj=s.finish(smooth=True)
    arm=bpy.data.armatures.new("Osamenta"); rig=bpy.data.objects.new("Esqueleto",arm)
    bpy.context.collection.objects.link(rig); bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(p,parent) in bones.items():
        bone=arm.edit_bones.new(name);bone.head=p;bone.tail=(p[0],p[1],p[2]+.12)
        if parent:bone.parent=arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.parent=rig; mod=obj.modifiers.new("Piel","ARMATURE");mod.object=rig
    anim=rig.animation_data_create()
    for state,frames in STATES.items():
        action=bpy.data.actions.new(state);anim.action=action
        for i in range(9):
            t=i/8; wave=math.sin(2*math.pi*t); rise=math.sin(math.pi*t)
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
                    flinch=(0,0,0,1,.3,.3,-.6,0,0)[i]
                    if n=="Cabeza":rz+=34*flinch
                    if n=="Pecho":ry-=22*flinch
                if kind=="Vampiro" and state in ("Vigilar","Turn","Stalk"):
                    if n=="Cabeza":rz+=24*math.sin(2*math.pi*t+math.pi/4)
                    if n.startswith("Brazo"):rx-=18*rise
                if ghoul and state in ("Crawl","Attack","Sobresalto"):
                    if n=="Pecho":ry+=11*wave
                    if n=="Cabeza":rx-=14*rise
                    if n.startswith("Codo"):rx+=side*18*wave
                pb.rotation_mode='XYZ';pb.rotation_euler=tuple(map(math.radians,(rx,ry,rz)))
                pb.keyframe_insert(data_path="rotation_euler",frame=1+t*frames)
        track=anim.nla_tracks.new();track.name=state;track.strips.new(state,1,action);track.mute=True
        anim.action=None
    for track in anim.nla_tracks:track.mute=False
    export(kind,True)


def export(name, animated=False):
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=False,
        object_types={'MESH','ARMATURE'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',
        bake_anim=animated,bake_anim_use_nla_strips=animated,bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=.35)


def prop(name):
    s=Sculpture(name)
    def vase(profile,color,n=12):
        s.rings([(0,0,z,r,r) for z,r in profile],n,color)
    if name.startswith("Vela"):
        vase([(0,.14),(.03,.15),(.06,.11)],"Oro")
        vase([(.04,.08),(.34,.075),(.36,.07)],"Nacar" if "blanca" in name else "Luto")
        s.rod((0,0,.35),(.008,0,.40),.009,.005,"Nogal")
    elif name=="Campana":
        vase([(0,.16),(.025,.17),(.065,.13),(.16,.093),(.19,.04)],"Oro")
        s.rod((0,0,.17),(0,0,.34),.027,.04,"Nogal")
    elif name=="Crucifijo":
        s.box((0,0,.20),(.065,.04,.4),"Nogal");s.box((0,0,.265),(.27,.04,.055),"Nogal")
        s.oval((0,-.024,.265),(.035,.014,.035),"Oro")
    elif name=="Espejo":
        s.oval((0,0,.24),(.15,.03,.18),"Oro",n=12);s.oval((0,-.028,.24),(.125,.015,.15),"Cardenillo",n=12)
        s.rod((0,0,0),(0,0,.16),.024,.034,"Nogal")
    elif name=="Estaca":
        vase([(0,.002),(.12,.046),(.43,.035)],"Nogal",7);vase([(.26,.042),(.31,.043)],"Oro",7)
    elif name=="Agua bendita":
        vase([(0,.07),(.03,.09),(.17,.085),(.21,.035),(.25,.031)],"Cardenillo")
        vase([(.24,.039),(.275,.04)],"Oro")
    elif name=="Sal":
        vase([(0,.07),(.09,.12),(.17,.079),(.185,.045)],"Nogal")
        vase([(.17,.05),(.20,.064),(.21,.02)],"Nacar")
    elif name=="Incienso":
        vase([(0,.06),(.03,.09),(.10,.14),(.115,.15)],"Oro")
        for x in (-.05,0,.05):s.rod((0,0,.08),(x,-.02,.38),.009,.007,"Nogal")
    elif name=="Ajo":
        for i in range(7):
            a=i*math.tau/7;s.oval((.05*math.cos(a),.05*math.sin(a),.08),(.053,.05,.078),"Nacar")
        s.rod((0,0,.10),(.012,0,.22),.027,.012,"Hueso")
    elif name=="Amuleto":
        s.oval((0,0,.12),(.12,.04,.12),"Oro",n=6);s.oval((0,-.032,.12),(.077,.028,.078),"Lacre",n=6)
    elif name=="Dial":
        vase([(0,.18),(.03,.18),(.065,.14)],"Oro")
        for i in range(4):
            a=i*math.tau/4;s.oval((.14*math.cos(a),.14*math.sin(a),.055),(.018,.018,.012),"Nacar")
        s.rod((0,0,.08),(.13,0,.08),.022,.006,"Lacre")
    elif name=="Mano":
        s.oval((0,0,0),(.048,.018,.068),"Pizarra")
        for i in range(5):
            x=(i-2)*.019; tip=.153-abs(i-2)*.014
            s.rod((x,0,.035),(x*1.3,-.009,tip*.8),.011,.009,"Hueso")
            s.rod((x*1.3,-.009,tip*.8),(x*1.38,-.031,tip),.009,.002,"Luto")
    elif name=="Telegrafo":
        s.box((0,0,.035),(.4,.28,.07),"Nogal")
        s.box((0,.015,.08),(.34,.21,.025),"Luto")
        for x in (-.105,.105):
            s.rod((x,.05,.08),(x,.05,.17),.034,.031,"Cardenillo")
            s.oval((x,.05,.175),(.037,.037,.014),"Oro")
        s.rod((0,.07,.11),(0,-.09,.145),.014,.012,"Oro")
        s.oval((0,-.095,.147),(.032,.032,.012),"Nacar")
    elif name=="Armonio":
        s.box((0,.04,.62),(1.4,.60,1.12),"Nogal");s.box((0,-.35,.79),(1.42,.22,.09),"Luto")
        for i in range(20):s.box((-.62+i*.065,-.38,.85),(.059,.15,.024),"Nacar")
        for i in range(13):
            h=.34+.46*(1-abs(i-6)/7);s.rod((-.56+i*.094,.07,1.12),(-.56+i*.094,.07,1.12+h),.038,.038,"Oro")
    s.finish();export(name)


if __name__=="__main__":
    names = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else (
        "Ghoul","Vampiro","Espectro","Poltergeist","Mano","Armonio","Dial","Telegrafo",
        "Vela blanca","Vela negra","Campana","Crucifijo","Espejo","Estaca","Agua bendita","Sal","Incienso","Ajo","Amuleto")
    for name in names:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        if name in ("Ghoul","Vampiro","Espectro","Poltergeist"):creature(name)
        else:prop(name)
