"""Poses the MIT-licensed Rocketbox people as riders, drivers, first-person arms and pedestrians.
blender -b --factory-startup -P art/blender/people.py -- riders [vehicle]|peds|textures [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import subprocess, zlib, glob, numpy as np; import json; from lib import *
from mathutils import Quaternion
ROOT = os.path.abspath(os.path.join(HERE, '../..')); SRC = os.path.join(ROOT, 'art/source/people'); RES = os.path.join(ROOT, 'Game/Assets/Resources')
args = sys.argv[sys.argv.index('--') + 1:]; PREV = args[args.index('--preview') + 1] if '--preview' in args else None
HD = os.path.join(ROOT, 'art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr')
upd = lambda: bpy.context.view_layer.update()

class Person:
    def __init__(s, pid):
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{SRC}/{pid}/{pid}.fbx'); new = [o for o in bpy.data.objects if o not in before]
        s.arm = next(o for o in new if o.type == 'ARMATURE'); s.mesh = next(o for o in new if o.type == 'MESH'); s.pid = pid
        for o in new:
            if o.type == 'EMPTY': bpy.data.objects.remove(o)
        if s.arm.animation_data: s.arm.animation_data_clear()
        s.arm.matrix_world = Matrix.Rotation(math.pi, 4, 'Z') @ s.arm.matrix_world; upd()  # face +Y
        for m in s.mesh.data.materials: texture(m, pid)
    def b(s, n): return s.arm.pose.bones['Bip01 ' + n]
    def head(s, n): return s.arm.matrix_world @ s.b(n).head
    def turn(s, n, q):
        pb = s.b(n); W = s.arm.matrix_world; h = W @ pb.head; pb.matrix = W.inverted() @ (Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h)) @ W @ pb.matrix; upd()
    def aim(s, n, child, to): s.turn(n, (s.head(child) - s.head(n)).rotation_difference(Vector(to) - s.head(n)))
    def ik(s, up, lo, end, to, pole):
        S, to = s.head(up), Vector(to); a, c = (s.head(lo) - S).length, (s.head(end) - s.head(lo)).length; d = to - S; L = min(d.length, (a + c) * .995); d.normalize()
        pole = Vector(pole); pole = (pole - d * pole.dot(d)).normalized(); x = (a * a - c * c + L * L) / (2 * L); s.aim(up, lo, S + d * x + pole * math.sqrt(max(a * a - x * x, 0))); s.aim(lo, end, S + d * L)
    def rx(s, n, deg): s.turn(n, Quaternion((1, 0, 0), math.radians(deg)))
    def grip(s, side, at, curl=(46, 74, 56), back=(0, -.072, .004)):
        """Hand on a bar running along X at point `at`."""
        k = -1 if side == 'L' else 1; at = Vector(at); s.ik(f'{side} UpperArm', f'{side} Forearm', f'{side} Hand', at + Vector(back), (k * .55, -.35, -1))
        s.aim(f'{side} Hand', f'{side} Finger2', s.head(f'{side} Hand') + Vector((-k * .05, .1, .022)))
        f, t = s.head(f'{side} Finger1'), s.head(f'{side} Finger4'); fwd = (s.head(f'{side} Finger2') - s.head(f'{side} Hand')).normalized(); a = f - t; a -= fwd * a.dot(fwd); w = Vector((-k, 0, .05)); w -= fwd * w.dot(fwd); s.turn(f'{side} Hand', a.rotation_difference(w))
        for i in (1, 2, 3, 4):
            for j, c in enumerate(curl): s.rx(f'{side} Finger{i}{j or ""}', -c)
        s.turn(f'{side} Finger0', Quaternion((0, 0, 1), k * .25)); s.rx(f'{side} Finger0', -28); s.rx(f'{side} Finger01', -22)
    def sit(s, seat, lean=8, up=.085):
        d = Vector(seat) + Vector((0, 0, up)) - s.head('Pelvis'); s.arm.matrix_world = Matrix.Translation(d) @ s.arm.matrix_world; upd()
        s.rx('Spine', -lean * .5); s.rx('Spine1', -lean * .5); s.rx('Neck', lean * .6)
    def foot(s, side, at, pole=(.35, 1, .5)):
        k = -1 if side == 'L' else 1; at = Vector(at); s.ik(f'{side} Thigh', f'{side} Calf', f'{side} Foot', at + Vector((0, -.05, .10)), (k * pole[0], pole[1], pole[2])); s.aim(f'{side} Foot', f'{side} Toe0', s.head(f'{side} Foot') + Vector((k * .03, .13, -.075)))
    def bake(s, name, tris=None, keep=None):
        ob = s.mesh
        if keep:
            gi = {g.index: g.name for g in ob.vertex_groups}; bm = bmesh.new(); bm.from_mesh(ob.data); dl = bm.verts.layers.deform.active
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v[dl] or not any(k in gi[max(v[dl].items(), key=lambda t: t[1])[0]] for k in keep)], context='VERTS'); bm.to_mesh(ob.data); bm.free()
        W = ob.matrix_world.copy(); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); me.transform(W)
        out = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(out); bpy.data.objects.remove(ob); bpy.data.objects.remove(s.arm)
        if tris and len(me.polygons) > tris: m = out.modifiers.new('d', 'DECIMATE'); m.ratio = tris / len(me.polygons); apply(out)
        shade(out, 0); return out

def texture(m, pid):
    if not PREV: return
    f = f'{RES}/People/Textures/{m.name}_color.' + ('png' if 'opacity' in m.name else 'jpg')
    if not os.path.exists(f): return
    m.use_nodes = True; nt = m.node_tree; b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f, check_existing=True); nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .75; b.inputs['Metallic'].default_value = 0
    if 'opacity' in m.name: nt.links.new(t.outputs[1], b.inputs['Alpha'])

def textures():
    """Copies people textures, shifting light skin towards South Indian tones."""
    os.makedirs(f'{RES}/People/Textures', exist_ok=True)
    for i, f in enumerate(sorted(glob.glob(f'{SRC}/*/*_color.*'))):
        size = 1024; raw = subprocess.run(["ffmpeg", "-v", "error", "-i", f, "-vf", f"scale={size}:{size}", "-f", "rawvideo", "-pix_fmt", "rgba", "-"], capture_output=True, check=True).stdout
        a = np.frombuffer(raw, "u1").reshape(-1, 4).astype("f") / 255
        r, g, b = a[:, 0], a[:, 1], a[:, 2]; mx = np.maximum(r, 1e-3)
        sat = (mx - np.minimum(g, b)) / mx; mask = np.clip((r - g - .035) / .05, 0, 1) * np.clip((g - b + .02) / .04, 0, 1) * np.clip((sat - .16) / .08, 0, 1) * np.clip((.72 - sat) / .1, 0, 1) * np.clip((r - .42) / .12, 0, 1)
        if '_head_' in f: mask = np.maximum(mask, np.clip((r - .35) / .2, 0, 1) * np.clip((r - b - .06) / .05, 0, 1))
        k = .74 + .12 * ((zlib.crc32(os.path.basename(os.path.dirname(f)).encode()) % 100) / 100); tone = np.array([k, k * .88, k * .79], 'f'); a[:, :3] *= 1 - mask[:, None] * (1 - tone); 
        out = f'{RES}/People/Textures/{os.path.basename(f)}'; subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', f'{size}x{size}', '-i', '-', '-q:v', '2', out], input=(np.clip(a, 0, 1) * 255).astype('u1').tobytes(), check=True)
    import shutil
    for f in glob.glob(f'{SRC}/*/*_normal.jpg'): shutil.copy(f, f'{RES}/People/Textures/')
    print('TEXTURES', len(os.listdir(f'{RES}/People/Textures')))

def helmet(p, colour, visor=True):
    c = (p.head('Head') + Vector((0, .025, .115))); h = ball(colour, c, (.135, .16, .15), seg=28); paint_region(h, 'gap', (-.105, c.y + .05, c.z - .085), (.105, None, c.z + .045)); paint_region(h, 'black', (None, None, None), (None, None, c.z - .115))
    return [h, ball('glass', c + Vector((0, .012, -.018)), (.128, .158, .085), seg=24)] if visor else [h]

# vehicle: (driver, helmet, pillion passenger, load) per version
RIDERS = {
    'motorcycle': [('Male_Adult_11', 'paint2', None, None), ('Male_Adult_07', 'black', 'Male_Adult_15', None), ('Male_Adult_14', None, None, None), ('Male_Adult_20', 'red', None, 'box')],
    'motorcycle_b': [('Male_Adult_20', 'black', None, None), ('Male_Adult_15', None, 'Female_Adult_06', None), ('Male_Adult_08', 'paint2', None, 'box')],
    'motorcycle_c': [('Business_Male_06', 'black', None, None), ('Male_Adult_14', 'red', None, None)],
    'scooter': [('Male_Adult_08', 'black', None, None), ('Business_Male_06', None, None, None), ('Female_Adult_03', 'red', 'Female_Adult_10', None), ('Male_Adult_15', None, None, 'can')],
    'scooter_b': [('Female_Adult_10', 'paint2', None, None), ('Male_Adult_07', None, None, None)],
    'auto': [('Male_Adult_14', None, 'Female_Adult_06', None), ('Male_Adult_20', None, 'Business_Male_06', None), ('Male_Adult_08', None, None, None)]}
def pos(n): return Vector(ANCHOR[n])

def riders():
    """Each rider is posed on the anchors that licensed.py saved for the vehicle."""
    global ANCHOR; only = args[1].split(',') if len(args) > 1 and not args[1].startswith('-') else list(RIDERS)
    for vid in only:
        ANCHOR = json.load(open(f'{HERE}/anchors/{vid}.json')); is_auto = vid == 'auto'
        for i, (pid, hel, pal, load) in enumerate(RIDERS[vid]):
            reset(); p = Person(pid); p.sit(pos('Seat_Driver') + Vector((0, .02, -.02 if is_auto else 0)), 12 if is_auto else 15, .05 if is_auto else .085); extra = helmet(p, hel) if hel else []
            for s in 'LR': p.foot(s, pos('Peg_' + s)); p.grip(s, pos('Grip_' + s))
            bodies = [p.bake('body', 4200)]
            if pal:
                q = Person(pal); at = pos('Seat_Rear1') + (Vector((0, .02, -.02)) if is_auto else Vector((0, -.05, .02))); q.sit(at, 2 if is_auto else 10, .05 if is_auto else .085)
                if is_auto: q.arm.matrix_world = Matrix.Translation((0, 0, 0)) @ q.arm.matrix_world
                for s, k in (('L', -1), ('R', 1)):
                    q.foot(s, (at.x + k * .10, at.y + .62, .36) if is_auto else (k * .19, at.y + .24, .36)); knee = q.head(f'{s} Calf'); q.ik(f'{s} UpperArm', f'{s} Forearm', f'{s} Hand', knee + Vector((0, -.10, .09)), (k * .6, -.5, -.6))
                bodies.append(q.bake('pal', 3600))
            if load == 'box': b = pos('Seat_Rear1') + Vector((0, -.12, .235)); extra += [box('paint_yellow', (.42, .40, .42), b, .02), box('black', (.424, .404, .03), b + Vector((0, 0, .10)), .006), box('plate_white', (.26, .008, .16), b + Vector((0, -.202, -.03)), .004), both(box('lamp', (.012, .41, .012), b + Vector((.212, 0, -.12)), .002))]
            if load == 'can': b = pos('Seat_Rear1') + Vector((0, -.08, .04)); extra += [cyl('water_can', b, b + Vector((0, 0, .30)), .135, seg=28, bevel=.02), cyl('water_can', b + Vector((0, 0, .30)), b + Vector((0, 0, .37)), .12, .045, seg=28), cyl('plate_white', b + Vector((0, 0, .37)), b + Vector((0, 0, .41)), .032, seg=20), [torus('water_can', b + Vector((0, 0, z)), .134, .007, 'Z', seg=28, rseg=6) for z in (.08, .15, .22)]]
            root = node(f'{vid}_{i}', bodies + extra); export(root, f'{RES}/Riders/{vid}_{i}.fbx')
            if PREV:
                for o in list(bpy.data.objects): o.name = 'rider_' + o.name
                with bpy.data.libraries.load(f'{PREV}/{vid}.blend') as (x, y): y.objects = x.objects
                for o in y.objects: bpy.context.scene.collection.objects.link(o)
                render(f'{PREV}/r_{vid}_{i}.jpg', (-1.9, 2.6, 1.6) if i % 2 else (2.3, -2.2, 1.5), (0, 0, .85), res=(420, 420), lens=38 if is_auto else 46, hdri=HD, samples=10)

PEDS = ['Business_Male_06', 'Male_Adult_08', 'Male_Adult_11', 'Male_Adult_14', 'Male_Adult_15', 'Male_Adult_20', 'Female_Adult_03', 'Female_Adult_06', 'Female_Adult_10']
def peds():
    """Skinned pedestrians with a 1.0 s looping walk (1.25 m/s) on frames 0-30 and an idle on frames 40-100."""
    os.makedirs(f'{RES}/People', exist_ok=True)
    for i, pid in enumerate(PEDS):
        reset(); p = Person(pid); sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start, sc.frame_end = 0, 100; fem = pid.startswith('Female'); base = {b.name: b.matrix_basis.copy() for b in p.arm.pose.bones}; W0 = p.arm.matrix_world.copy(); bones = ['Pelvis', 'Spine', 'Spine1', 'Head'] + [f'{s} {n}' for s in 'LR' for n in ('Thigh', 'Calf', 'Foot', 'UpperArm', 'Forearm')]
        def pose(ph, walk):
            for b in p.arm.pose.bones: b.matrix_basis = base[b.name]
            upd(); sway = math.sin(ph)
            for s, k in (('L', -1), ('R', 1)):
                t = ph + (0 if k < 0 else math.pi); p.aim(f'{s} UpperArm', f'{s} Forearm', p.head(f'{s} UpperArm') + Vector((k * .16, -.22 * math.sin(t) * walk, -1))); p.aim(f'{s} Forearm', f'{s} Hand', p.head(f'{s} Forearm') + Vector((k * .04, (.22 - .18 * math.sin(t)) * (walk * .8 + .2), -1)))
                if walk: th = (17 if fem else 24) * math.sin(t); kn = 4 + 46 * max(0, math.cos(t)) ** 1.6 * (.75 if fem else 1); p.rx(f'{s} Thigh', th + 4 + kn * .28); p.rx(f'{s} Calf', -kn); p.rx(f'{s} Foot', kn * .55 - th * .55)
            p.turn('Spine1', Quaternion((0, 0, 1), .07 * sway * walk + .02 * sway * (1 - walk))); p.rx('Spine', -2)
        for f in range(0, 31, 3):
            pose(2 * math.pi * f / 30, 1); [p.b(b).keyframe_insert('rotation_quaternion', frame=f) for b in bones]
        for f in range(40, 101, 15):
            pose(2 * math.pi * (f - 40) / 60, 0); [p.b(b).keyframe_insert('rotation_quaternion', frame=f) for b in bones]
        bpy.ops.object.select_all(action='DESELECT'); p.arm.select_set(True); p.mesh.select_set(True)
        bpy.ops.export_scene.fbx(filepath=f'{RES}/People/ped_{i}.fbx', use_selection=True, axis_forward='Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_step=1); print('PED', pid)
        if PREV: sc.frame_set(3); upd(); render(f'{PREV}/p_{i}.jpg', (-1.8, 2.8, 1.5), (0, 0, .92), res=(360, 480), lens=45, hdri=HD, samples=16)

reset(); globals()[args[0]]()
