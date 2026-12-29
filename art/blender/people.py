"""Poses the MIT-licensed Rocketbox people as riders, drivers, first-person arms and pedestrians.
blender -b --factory-startup -P art/blender/people.py -- riders [vehicle]|peds|textures [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import subprocess, zlib, glob, numpy as np; import json; from lib import *
from mathutils import Quaternion; from mathutils.bvhtree import BVHTree; from mathutils.interpolate import poly_3d_calc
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
    def variants(s, poses):
        """Other poses of the same body, for shape keys: {name: function that changes the pose}. Remembers where every vertex goes and how the head moves."""
        W0 = s.arm.matrix_world.copy(); rest = {b.name: b.matrix_basis.copy() for b in s.arm.pose.bones}; hands = {k: (W0 @ s.b(f'{k} Hand').matrix).copy() for k in 'LR'}; h0 = (W0 @ s.b('Head').matrix).copy()
        def verts(): me = bpy.data.meshes.new_from_object(s.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(s.mesh.matrix_world); a = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', a); return a.reshape(-1, 3), me
        s.base, s.base_mesh = verts(); s.keys = {}; s.heads = {}
        for name, fn in poses.items():
            fn(); s.keys[name] = verts()[0]; s.heads[name] = (s.arm.matrix_world @ s.b('Head').matrix) @ h0.inverted()
            for b in s.arm.pose.bones: b.matrix_basis = rest[b.name]
            s.arm.matrix_world = W0; upd()
        s.hands = hands
    def hold(s):
        """Hands back where they were on the bar, whatever the body has done."""
        for k in 'LR':
            m = s.held[k]; s.ik(f'{k} UpperArm', f'{k} Forearm', f'{k} Hand', m.translation, ((-1 if k == 'L' else 1) * .55, -.35, -1)); s.b(f'{k} Hand').matrix = s.arm.matrix_world.inverted() @ m; upd()
    def moved(s, out):
        """Shape-key coordinates for the thinned-out copy of the body: every vertex rides on the nearest triangle of the full one."""
        me = s.base_mesh; tree = BVHTree.FromPolygons([tuple(v) for v in s.base], [tuple(p.vertices) for p in me.polygons]); co = [v.co.copy() for v in out.data.vertices]; r = {n: [] for n in s.keys}
        for v in co:
            q, _, i, _ = tree.find_nearest(v); f = me.polygons[i].vertices; w = poly_3d_calc([Vector(s.base[k]) for k in f], q)
            for n, a in s.keys.items(): d = sum((Vector(a[k] - s.base[k]) * u for k, u in zip(f, w)), Vector()); r[n].append(v + d)
        return r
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

HELMETS = {'black': 0, 'white': 1, 'red': 2, 'blue': 3, 'grey': 4}
MATS.update({**{f'helmet_{k}': ((.3, .3, .3), 0, .16 if k != 'grey' else .42, {'coat': 1 if k != 'grey' else 0}) for k in HELMETS}, 'visor': ((.10, .115, .125), 0, .03, {'alpha': .72}), 'visor_clear': ((.5, .55, .58), 0, .03, {'alpha': .20})})

def helmet_paint():
    """The painted shells: u runs round the head with the face in the middle, v from the lower rim to the crown. Invented graphics, no brand."""
    W, H = 1024, 512; x, y = np.meshgrid((np.arange(W) + .5) / W, (np.arange(H) + .5) / H); a = np.abs(x - .5) * 360; v = 1 - y
    def ramp(q, w=.004): return np.clip(q / w + .5, 0, 1)
    def sweep(a0, a1, v0, v1, bow, w, sharp=1.3):  # a brush stroke that swells and runs out again
        t = np.clip((a - a0) / (a1 - a0), 0, 1); mid = v0 + (v1 - v0) * t + bow * np.sin(np.pi * t); half = w * np.sin(np.pi * np.clip(t, .001, .999) ** .7) ** sharp; return ramp(half - np.abs(v - mid)) * ((a > a0) & (a < a1))
    c = lambda *k: np.array(k, 'f'); white, black, red = c(236, 236, 232), c(16, 16, 18), c(190, 24, 26)
    plans = {
     'black': (black, [(sweep(84, 176, .30, .62, .05, .050), c(150, 152, 156)), (sweep(90, 170, .24, .50, .05, .022), red), (sweep(24, 120, .78, .84, .06, .020), c(150, 152, 156))]),
     'white': (white, [(sweep(80, 178, .24, .56, .07, .075), c(28, 52, 96)), (sweep(92, 172, .40, .70, .06, .026), red), (sweep(20, 130, .80, .80, .08, .030), c(28, 52, 96))]),
     'red': (c(172, 18, 20), [(sweep(78, 180, .26, .58, .08, .085), black), (sweep(88, 172, .43, .72, .06, .024), white), (sweep(18, 128, .80, .82, .07, .034), black)]),
     'blue': (c(18, 44, 112), [(sweep(82, 176, .22, .52, .07, .060), white), (sweep(88, 170, .17, .42, .07, .026), red), (sweep(26, 122, .74, .84, .08, .036), white), (sweep(34, 112, .75, .84, .08, .014), red)]),
     'grey': (c(66, 68, 72), [(sweep(80, 178, .26, .60, .06, .070), c(28, 29, 31)), (sweep(90, 170, .42, .70, .05, .018), c(214, 190, 20)), (sweep(20, 126, .80, .82, .07, .028), c(28, 29, 31))])}
    for k, (base, marks) in plans.items():
        im = np.broadcast_to(base, (H, W, 3)).copy()
        for m, col in marks: im = im * (1 - m[..., None]) + col * m[..., None]
        band = ramp(v - .045) * ramp(.062 - v); im = im * (1 - band[..., None] * .8) + c(150, 150, 150) * band[..., None] * .8  # the thin line above the rubber edge
        tag = ramp(22 - (180 - a), 1) * ramp(v - .15) * ramp(.21 - v); im = im * (1 - tag[..., None]) + c(206, 206, 200) * tag[..., None]  # reflector at the back
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-i', '-', '-q:v', '2', f'{RES}/World/helmet_{k}.jpg'], input=np.clip(im, 0, 255).astype('u1').tobytes(), check=True)

def helmet(p, kind):
    """Full-face or open-face helmet after photographs of real ones: an egg about 33 x 25 x 28 cm with nearly straight cheeks and a chin bar well ahead of the face, a tear-shaped visor on round side plates,
    brow and chin vents, rubber edges, padding and a strap. kind is '<colour>' or 'open <colour>'."""
    opened = kind.startswith('open '); colour = 'helmet_' + kind.split()[-1]; c = p.head('Head') + Vector((0, .020, .108)); layer = p.mesh.data.uv_layers.active.name; N = 36
    # side view below the widest height, from the lower rim up: height, front, back, half width
    P = np.array([(-.142, .148, -.100, .100), (-.130, .163, -.113, .108), (-.108, .173, -.128, .1145), (-.078, .1755, -.141, .1190), (-.048, .172, -.150, .1225), (-.015, .165, -.157, .1250), (.02, .157, -.160, .1260)])
    TOP, WIDE, MID = .140, .02, -.012; end = 80
    def at(az, z, k=0):
        """The surface at az degrees from straight ahead and height z above the middle of the head, k metres outside it."""
        z = min(max(z, P[0, 0]), TOP - 1e-5); f, b, w = [float(np.interp(min(z, WIDE), P[:, 0], P[:, i])) for i in (1, 2, 3)]
        if z > WIDE: s = (1 - ((z - WIDE) / (TOP - WIDE)) ** 2.15) ** (1 / 2.05); f, b, w = MID + (f - MID) * s, MID + (b - MID) * s, w * s
        a = math.radians(az); sn, cs = math.sin(a), math.cos(a); n = 2.35 if z < -.03 and cs > 0 and not opened else 2.12; q = lambda t: math.copysign(abs(t) ** (2 / n), t)
        o = Vector((w * q(sn), MID + ((f - MID) if cs > 0 else (MID - b)) * q(cs), z))
        if k: up = max(0, (z - WIDE) / (TOP - WIDE)); d = Vector((o.x / max(w, .02) ** 2, (o.y - MID) / .16 ** 2, up * 2.2 / TOP)); o += d.normalized() * k if d.length else Vector((0, 0, k))
        return c + o
    def lower(az): t = min(abs(az) / end, 1); return -.142 if opened else -.050 + .046 * t ** 1.8
    def upper(az): t = min(abs(az) / end, 1); return .062 - (.020 if opened else .034) * t ** 2.2
    below, port, above = (1, 9, 8) if opened else (7, 4, 8); rows = below + port + above
    def level(j, az):
        lo, up = lower(az), upper(az)
        if j <= below: return P[0, 0] + (lo - P[0, 0]) * (j / below)
        if j <= below + port: return lo + (up - lo) * ((j - below) / port)
        return up + (TOP - up) * math.sin(math.radians(90 * (j - below - port) / above))
    step = 360 / N; side = lambda j: 62 + 16 * ((j + .5 - below) / port) ** 1.5 if opened else end  # the cheek of the open one comes further forward towards the jaw
    def cut(i, j): az = abs((i + .5) * step - 180); return (0 if opened else below) <= j < below + port and az < side(max(j, below))
    def tex(ob):
        l = ob.data.uv_layers.new(name=layer).data
        for f in ob.data.polygons:
            us = [math.degrees(math.atan2(ob.data.vertices[v].co.x - c.x, ob.data.vertices[v].co.y - c.y - MID)) / 360 + .5 for v in f.vertices]; back = max(us) - min(us) > .5
            for k, u in zip(f.loop_indices, us): l[k].uv = (u + 1 if back and u < .5 else u, (ob.data.vertices[ob.data.loops[k].vertex_index].co.z - c.z + .142) / .282)
        return ob
    def sheet(m, k, keep, flip=False, n=N):
        bm = bmesh.new(); s = 360 / n; vs = [[bm.verts.new(at(i * s - 180, level(j, i * s - 180), k)) for i in range(n)] for j in range(rows)]; tip = bm.verts.new(at(0, TOP, k) if k <= 0 else c + Vector((0, MID, TOP + k)))
        for j in range(rows - 1):
            for i in range(n):
                if keep(i, j): bm.faces.new((vs[j][i], vs[j][(i + 1) % n], vs[j + 1][(i + 1) % n], vs[j + 1][i]))
        [bm.faces.new((vs[-1][i], vs[-1][(i + 1) % n], tip)) for i in range(n)]
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.normal_update()
        if (sum((f.calc_center_median() - c).dot(f.normal) for f in bm.faces) > 0) == flip: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        ob = from_bm(bm, 'helmet', 0); slot(ob, m); return ob
    shell = tex(sheet(colour, 0, lambda i, j: not cut(i, j))); parts = [shell, sheet('gap', -.014, lambda i, j: not cut(i, j), True)]
    def edge(pts, m, r, turns=2, seg=5):
        for _ in range(turns): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % len(pts)]) / 4 for i in range(len(pts))]
        parts.append(tube(m, pts + pts[:2], r, seg=seg, sub=1, cap=False))
    bm = bmesh.new(); bm.from_mesh(shell.data); nxt = {}
    for e in bm.edges:
        if len(e.link_faces) == 1: a, b = e.verts; nxt.setdefault(a, []).append(b); nxt.setdefault(b, []).append(a)
    while nxt:
        start = next(iter(nxt)); loop = [start]; cur, prev = nxt[start][0], start
        while cur != start: loop.append(cur); n = [q for q in nxt[cur] if q != prev]; prev, cur = cur, n[0]
        for v in loop: nxt.pop(v)
        edge([v.co.copy() for v in loop], 'rubber', .0065)
    bm.free()
    # neck roll: soft padding that closes the gap to the neck
    parts.append(torus('canvas', (0, 0, 0), .078, .020, 'Z', seg=20, rseg=6)); parts[-1].data.transform(Matrix.Translation(c + Vector((0, .012 if not opened else -.030, -.128))) @ Matrix.Diagonal((1, 1.28 if not opened else 1, .8, 1)))
    # visor: follows the shell, narrows to a rounded tip behind the side plate
    PZ = .014; reach = 84 if opened else 101; n = 24; m = 4; bm = bmesh.new(); grid = []
    for j in range(m + 1):
        row = []
        for i in range(n + 1):
            az = -reach + 2 * reach * i / n; t = abs(az) / reach; fade = math.sqrt(max(0, 1 - max(0, (t - .55) / .45) ** 2.2))
            lo, hi = (-.112, .070) if opened else (lower(az) - .012, upper(az) + .014); lo, hi = PZ + (lo - PZ) * fade, PZ + (hi - PZ) * fade; z = lo + (hi - lo) * j / m
            out = .0065 if not opened else .010 + .022 * (1 - t ** 2) * max(0, min(1, (.07 - z) / .10)); row.append(bm.verts.new(at(az, z, out)))
        grid.append(row)
    for q, r in zip(grid, grid[1:]): [bm.faces.new((q[i], r[i], r[i + 1], q[i + 1])) for i in range(n)]
    border = [v.co.copy() for v in grid[0]] + [v.co.copy() for v in reversed(grid[-1])]; bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.0004); bm.normal_update()
    if sum((f.calc_center_median() - c).dot(f.normal) for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    v = from_bm(bm, 'visor', 0); slot(v, 'visor_clear' if opened else 'visor'); parts.append(v); edge(border, 'black', .0017 if not opened else .0022, 0, 4)
    for s in (-1, 1):
        q = at(s * 91, PZ, .004); r = .034 if opened else .027; parts += [cyl('black', q, q + Vector((s * .009, 0, 0)), r, r * .86, seg=18), cyl('steel', q + Vector((s * .009, 0, 0)), q + Vector((s * .0105, 0, 0)), .0065, seg=8), cyl('gap', q + Vector((s * .0088, 0, 0)), q + Vector((s * .0096, 0, 0)), r * .62, seg=14)]
    def pad(m, az, z, w, h, t=.006, k=.001, bev=.003):
        q = at(az, z, k); d = (at(az, z, .02) - at(az, z)).normalized(); o = box(m, (w, t, h), (0, 0, 0), bev, seg=1); o.data.transform(Matrix.Translation(q) @ d.to_track_quat('Y', 'Z').to_matrix().to_4x4()); return o
    if opened:
        for s in (-1, 1): j = at(s * 78, -.120, -.004); parts.append(tube('black', [j, c + Vector((s * .070, .060, -.150)), c + Vector((s * .030, .082, -.172)), c + Vector((0, .086, -.176))], .0065, seg=5, sub=3, flat=.4))
        parts.append(pad('black', 0, .076, .120, .009, .008))
    else:
        parts += [pad('black', 0, -.096, .080, .024, .007, 0), pad('gap', 0, -.0915, .064, .0045, .007, .0009, .001), pad('gap', 0, -.1005, .064, .0045, .007, .0009, .001), pad('black', -40, -.092, .030, .012, .006, -.001), pad('black', 40, -.092, .030, .012, .006, -.001), pad('black', -26, lower(26) - .010, .022, .009, .008, .007)]
    parts += [pad('black', 0, .090, .070, .018, .006, -.0005), pad('gap', 0, .089, .054, .005, .006, .0006, .001), pad('black', 180, .076, .086, .016, .009, .001)]
    return parts

# vehicle: (driver, helmet, pillion passenger, load) per version
RIDERS = {
    'motorcycle': [('Male_Adult_11', 'white', None, None), ('Male_Adult_07', 'black', 'Male_Adult_15', None), ('Male_Adult_14', None, None, None), ('Male_Adult_20', 'red', None, 'box')],
    'motorcycle_b': [('Male_Adult_20', 'black', None, None), ('Male_Adult_07', None, 'saree_b', None), ('Male_Adult_08', 'blue', None, 'box')],
    'motorcycle_c': [('Business_Male_06', 'black', None, None), ('Male_Adult_14', 'grey', 'saree_d', None)],
    'scooter': [('Male_Adult_08', 'open black', None, None), ('Business_Male_06', None, 'saree_c', None), ('Female_Adult_10', 'open red', 'Female_Adult_06', None), ('Male_Adult_15', None, None, 'can')],
    'scooter_b': [('Female_Adult_10', 'open white', None, None), ('Male_Adult_07', None, None, None)],
    'auto': [('Male_Adult_14', None, 'saree_a', None), ('Male_Adult_20', None, 'Business_Male_06', None), ('Male_Adult_08', None, None, None)]}
def pos(n): return Vector(ANCHOR[n])

def seated_saree(q, at, name, side, shoulder):
    """A woman in a saree behind the driver: sideways on a two-wheeler with one hand on the driver's shoulder, or on the back seat of an auto. The skirt is made in the pose."""
    mat = bpy.data.materials.new(name); texture(mat, name); saree(q, mat, True, False); face = math.pi / 2 if side else 0; q.arm.matrix_world = Matrix.Rotation(face, 4, 'Z') @ q.arm.matrix_world; upd()
    F = Vector((-math.sin(face), math.cos(face), 0)); R = Vector((F.y, -F.x, 0)); up = Vector((0, 0, 1)); hip = at + up * (.095 if side else .06); d = hip - q.head('Pelvis'); q.arm.matrix_world = Matrix.Translation(d) @ q.arm.matrix_world; upd()
    def T(n, axis, deg): q.turn(n, Quaternion(axis, math.radians(deg)))
    knee = hip + F * .43 + up * .03; foot = Vector((*(hip + F * .40).xy, .40 if side else .33))
    for s, k in (('L', -1), ('R', 1)): q.ik(f'{s} Thigh', f'{s} Calf', f'{s} Foot', foot + R * k * .062 + F * (.03 if k > 0 else -.01), F + up * 1.4 + R * k * .05); q.aim(f'{s} Foot', f'{s} Toe0', q.head(f'{s} Foot') + F * .13 - up * (.045 if side else .07))
    T('Spine', R, 3)
    if side:
        for n, a in (('Spine', -9), ('Spine1', -10), ('Neck', -18), ('Head', -22)): T(n, up, a)
        q.ik('R UpperArm', 'R Forearm', 'R Hand', shoulder + Vector((.0, -.085, .060)), Vector((-.5, -.3, -1))); q.aim('R Hand', 'R Finger2', q.head('R Hand') + Vector((.02, .10, -.040)))
    else: q.ik('R UpperArm', 'R Forearm', 'R Hand', knee + R * .10 - F * .10 + up * .085, R * .6 - F * .5 - up * .6)
    q.ik('L UpperArm', 'L Forearm', 'L Hand', knee - R * .07 - F * .13 + up * .085, -R * .6 - F * .5 - up * .6)
    foot = (q.head('L Foot') + q.head('R Foot')) / 2; knee = (q.head('L Calf') + q.head('R Calf')) / 2
    line = smooth_path([hip - F * .012 + up * .175, hip - F * .015 + up * .07, hip + F * .06 + up * .012, hip.lerp(knee, .55), knee + F * .015 + up * .012, knee.lerp(foot, .30) + F * .035, knee.lerp(foot, .7) + F * .012, foot + F * .015 - up * .035], 6); L = [0]
    for a, b in zip(line, line[1:]): L.append(L[-1] + (b - a).length)
    co = []; uv = []; fs = []; N = 48; keys = [0, .13, .28, .5, .66, .78, 1]; wid = [.150, .188, .190, .172, .156, .150, .168]; thick = [.118, .138, .118, .098, .090, .092, .118]
    for j, c in enumerate(line):
        t = (line[min(j + 1, len(line) - 1)] - line[max(j - 1, 0)]).normalized(); n = R.cross(t).normalized(); k = L[j] / L[-1]; w = np.interp(k, keys, wid); h = np.interp(k, keys, thick); 
        for i in range(N): a = 2 * math.pi * i / N; f = 1 + (.012 + .05 * smooth01((k - .6) / .4)) * math.sin(a * 7 + 1 + k * 2.5) + .014 * math.sin(a * 3 + k * 9); co.append(c + R * (w * f * math.sin(a)) + n * (h * f * math.cos(a))); uv.append((i / N * 3, .002 + .9 * (1 - k)))
    fs = [(j * N + i, j * N + (i + 1) % N, (j + 1) * N + (i + 1) % N, (j + 1) * N + i) for j in range(len(line) - 1) for i in range(N)]; me = bpy.data.meshes.new('skirt'); me.from_pydata([tuple(c) for c in co], [], fs + [f[::-1] for f in fs[-N * 3:]]); ul = me.uv_layers.new(name=q.mesh.data.uv_layers[0].name)
    for f in me.polygons:
        us = [uv[me.loops[l].vertex_index] for l in f.loop_indices]; far = max(u[0] for u in us) - min(u[0] for u in us) > 1.5
        for l, u in zip(f.loop_indices, us): ul.data[l].uv = (u[0] + (3 if far and u[0] < 1 else 0), u[1])
    ob = bpy.data.objects.new('skirt', me); bpy.context.scene.collection.objects.link(ob); me.materials.append(mat); bm = bmesh.new(); bm.from_mesh(me); v = bm.calc_volume(signed=True); [bmesh.ops.reverse_faces(bm, faces=bm.faces[:]) if v < 0 else None]; bm.to_mesh(me); bm.free(); me.shade_smooth(); return ob

def riders():
    """Each rider is posed on the anchors that licensed.py saved for the vehicle."""
    global ANCHOR; only = args[1].split(',') if len(args) > 1 and not args[1].startswith('-') else list(RIDERS)
    for vid in only:
        ANCHOR = json.load(open(f'{HERE}/anchors/{vid}.json')); is_auto = vid == 'auto'
        for i, (pid, hel, pal, load) in enumerate(RIDERS[vid]):
            reset(); p = Person(pid); p.sit(pos('Seat_Driver') + Vector((0, .02, -.02 if is_auto else 0)), 12 if is_auto else 15, .05 if is_auto else .085); extra = helmet(p, hel) if hel else []
            for s in 'LR': p.foot(s, pos('Peg_' + s)); p.grip(s, pos('Grip_' + s))
            # other poses of the driver: left foot down, right foot down, lying into a left bend, looking left, braced for the brake
            p.held = {k: (p.arm.matrix_world @ p.b(f'{k} Hand').matrix).copy() for k in 'LR'}; seat = pos('Seat_Driver')
            def down(k):
                def f(): p.rx('Spine', 5); p.foot(k, ((-.37 if k == 'L' else .37), seat.y + .20, .012), (.5, 1, .15)); p.hold()
                return f
            def lean(): p.turn('Spine', Quaternion((0, 1, 0), math.radians(-7))); p.turn('Spine1', Quaternion((0, 1, 0), math.radians(-5))); p.turn('Neck', Quaternion((0, 1, 0), math.radians(7))); p.hold()
            def look(): p.turn('Neck', Quaternion((0, 0, 1), math.radians(16))); p.turn('Head', Quaternion((0, 0, 1), math.radians(26)))
            def brace(): p.rx('Spine', -5); p.rx('Spine1', -4); p.rx('Neck', 7); p.hold()
            p.variants({'Lean': lean, 'Look': look, 'Brace': brace} if is_auto else {'FootL': down('L'), 'FootR': down('R'), 'Lean': lean, 'Look': look, 'Brace': brace}); KEYS = {n: [] for n in p.keys}
            shoulder = p.head('L UpperArm').copy(); bodies = [p.bake('body', 4200)]; mv = p.moved(bodies[0]); [KEYS[n].extend(mv[n]) for n in KEYS]
            if pal:
                dressed = pal in CLOTHES; q = Person(CLOTHES[pal][0] if dressed else pal); at = pos('Seat_Rear1') + (Vector((0, .02, -.02)) if is_auto else Vector((0, -.05, .02)))
                if dressed: load = seated_saree(q, at, pal, not is_auto, shoulder)
                else: q.sit(at, 2 if is_auto else 10, .05 if is_auto else .085)
                for s, k in (('L', -1), ('R', 1)) if not dressed else ():
                    q.foot(s, (at.x + k * .10, at.y + .62, .36) if is_auto else (k * .19, at.y + .24, .36)); knee = q.head(f'{s} Calf'); q.ik(f'{s} UpperArm', f'{s} Forearm', f'{s} Hand', knee + Vector((0, -.10, .09)), (k * .6, -.5, -.6))
                q.held = {k: (q.arm.matrix_world @ q.b(f'{k} Hand').matrix).copy() for k in 'LR'}
                if dressed: q.hold = lambda: None
                def qlean(): q.turn('Spine1' if dressed else 'Spine', Quaternion((0, 1, 0), math.radians(-6))); q.turn('Neck', Quaternion((0, 1, 0), math.radians(5))); q.hold()
                def qlook(): q.turn('Head', Quaternion((0, 0, 1), math.radians(-18)))
                def qbrace(): q.rx('Spine', -6); q.rx('Neck', 5); q.hold()
                q.variants({'Lean': qlean, 'Look': qlook, 'Brace': qbrace}); bodies.append(q.bake('pal', 4200 if dressed else 3600)); mv = q.moved(bodies[1]); [KEYS[n].extend(mv.get(n) or [v.co.copy() for v in bodies[1].data.vertices]) for n in KEYS]
            for o in flat(extra):  # the helmet goes with the head
                for n in KEYS: KEYS[n].extend(p.heads[n] @ v.co for v in o.data.vertices)
            worn = len(extra)
            if load is not None and not isinstance(load, str): extra.append(load)
            if load == 'box': b = pos('Seat_Rear1') + Vector((0, -.12, .235)); extra += [box('paint_yellow', (.42, .40, .42), b, .02), box('black', (.424, .404, .03), b + Vector((0, 0, .10)), .006), box('plate_white', (.26, .008, .16), b + Vector((0, -.202, -.03)), .004), both(box('lamp', (.012, .41, .012), b + Vector((.212, 0, -.12)), .002))]
            if load == 'can': b = pos('Seat_Rear1') + Vector((0, -.08, .04)); extra += [cyl('water_can', b, b + Vector((0, 0, .30)), .135, seg=28, bevel=.02), cyl('water_can', b + Vector((0, 0, .30)), b + Vector((0, 0, .37)), .12, .045, seg=28), cyl('plate_white', b + Vector((0, 0, .37)), b + Vector((0, 0, .41)), .032, seg=20), [torus('water_can', b + Vector((0, 0, z)), .134, .007, 'Z', seg=28, rseg=6) for z in (.08, .15, .22)]]
            for o in flat(extra[worn:]):
                for n in KEYS: KEYS[n].extend(v.co.copy() for v in o.data.vertices)
            root = node(f'{vid}_{i}', bodies + extra); assert all(len(k) == len(root.data.vertices) for k in KEYS.values()), (vid, i, len(root.data.vertices), {n: len(k) for n, k in KEYS.items()}); root.shape_key_add(name='Basis', from_mix=False)
            for n, k in KEYS.items(): sk = root.shape_key_add(name=n, from_mix=False); sk.data.foreach_set('co', np.array([tuple(c) for c in k]).ravel())
            export(root, f'{RES}/Riders/{vid}_{i}.fbx')
            if PREV and KEYS and i < 2:
                for n in KEYS:
                    for kb in root.data.shape_keys.key_blocks: kb.value = 1 if kb.name == n else 0
                    render(f'{PREV}/k_{vid}_{i}_{n}.jpg', (-1.9, 2.6, 1.6), (0, 0, .85), res=(420, 420), lens=46, hdri=HD, samples=10)
                for kb in root.data.shape_keys.key_blocks: kb.value = 0
            if PREV and pal in CLOTHES:
                c = pos('Seat_Rear1') + Vector((-.1, 0, .2)); [render(f'{PREV}/s_{vid}_{i}_{k}.jpg', c + Vector(v), c, res=(640, 640), lens=46, hdri=HD, samples=16) for k, v in (('a', (-1.9, .5, .4)), ('b', (-1.2, -1.6, .5)), ('c', (1.6, -1.0, .6)))]
            if PREV:
                for o in list(bpy.data.objects): o.name = 'rider_' + o.name
                if os.path.exists(f'{PREV}/{vid}.blend'):
                    with bpy.data.libraries.load(f'{PREV}/{vid}.blend') as (x, y): y.objects = x.objects
                    for o in y.objects: bpy.context.scene.collection.objects.link(o)
                render(f'{PREV}/r_{vid}_{i}.jpg', (-1.9, 2.6, 1.6) if i % 2 else (2.3, -2.2, 1.5), (0, 0, .85), res=(420, 420), lens=38 if is_auto else 46, hdri=HD, samples=10)

PEDS = ['Business_Male_06', 'Male_Adult_08', 'Male_Adult_11', 'Male_Adult_14', 'Male_Adult_15', 'Male_Adult_20', 'Female_Adult_03', 'Female_Adult_06', 'Female_Adult_10']
# ------------------------------------------------------------------ clothes people wear here: saree, salwar kameez, lungi
def cloth_texture(name, base, border, zari, blouse, motif='butta', checks=None):
    """1024 px of cloth. From below: border with zari lines, then the field with its motif; the top strip is the plain colour of blouse or trousers."""
    n = 1024; y, x = np.mgrid[0:n, 0:n].astype('f') / n; rnd = np.random.default_rng(zlib.crc32(name.encode())); a = np.empty((n, n, 3), 'f'); a[:] = base
    if checks is not None:
        for k, w in ((8, .16), (8, .05)): s = (np.minimum(np.abs((x * k) % 1 - .5), 1) < w) | (np.abs((y * k) % 1 - .5) < w); a[s] = a[s] * .45 + np.array(checks) * .55
    if motif == 'butta':
        k = 11; row = np.floor(y * k); u = (x * k + (row % 2) * .5) % 1 - .5; v = (y * k) % 1 - .5; r = np.hypot(u, v * .8); t = np.arctan2(v, u); a[r < .10 + .045 * np.cos(5 * t)] = zari
    elif motif == 'stripe': a[((x * 26) % 1) < .10] *= .72
    elif motif == 'flower':
        for cx, cy, s, h in zip(rnd.random(90), rnd.random(90), rnd.uniform(.018, .034, 90), rnd.random(90)): u = (x - cx + .5) % 1 - .5; v = (y - cy + .5) % 1 - .5; r = np.hypot(u, v); t = np.arctan2(v, u) + h * 6; m = r < s * (.62 + .38 * np.cos(5 * t)); a[m] = np.array(zari) if h < .5 else np.array(border); a[r < s * .25] = np.array(border) * .6
    b = y < .085; a[b] = border
    for lo, hi in ((.004, .012), (.018, .022), (.074, .084)): a[(y > lo) & (y < hi)] = zari
    z = (y > .028) & (y < .066); w = np.abs(((x * 30) % 1) - .5) * 2; m = z & (np.abs((y - .047) / .019) < w); a[m] = zari
    a[y > .955] = blouse; weave = 1 + .05 * np.sin(x * n * 1.57) * np.sin(y * n * 1.57) + rnd.normal(0, .018, (n, n)); a *= weave[..., None]
    out = f'{RES}/People/Textures/{name}_color.jpg'; subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{n}x{n}', '-i', '-', '-q:v', '2', out], input=(np.clip(a[::-1], 0, 1) * 255).astype('u1').tobytes(), check=True)
    h = .5 + .5 * np.sin(x * 6.283 * 9 + np.sin(y * 9) * .8) * .6 + .2 * np.sin(x * 6.283 * 23 + y * 7); gx = np.gradient(h, axis=1) * 26; nm = np.dstack([-gx, np.zeros_like(gx), np.ones_like(gx)]); nm /= np.linalg.norm(nm, axis=2, keepdims=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{n}x{n}', '-i', '-', '-vf', 'scale=512:512', '-q:v', '2', f'{RES}/People/Textures/{name}_normal.jpg'], input=((nm[::-1] * .5 + .5) * 255).astype('u1').tobytes(), check=True)

class Wardrobe:
    """Sews clothes onto a person in the pose they are delivered in. Everything is skinned to the same bones."""
    def __init__(s, p, mat):
        s.p = p; s.ob = p.mesh; W = s.ob.matrix_world; s.inv = W.inverted(); me = s.ob.data; s.gi = {g.index: g.name[6:] if g.name.startswith('Bip01 ') else g.name for g in s.ob.vertex_groups}; s.co = [W @ v.co for v in me.vertices]; s.w = [{s.gi[g.group]: g.weight for g in v.groups if g.weight > .01} for v in me.vertices]; s.top = [max(w, key=w.get) if w else '' for w in s.w]
        nm = (W.to_3x3()); s.no = [(nm @ v.normal).normalized() for v in me.vertices]; s.faces = [tuple(f.vertices) for f in me.polygons]; s.tree = BVHTree.FromPolygons([tuple(c) for c in s.co], s.faces); s.mat = mat; s.parts = []; s.skin = s.tree
    def near(s, q): loc, n, i, d = s.tree.find_nearest(q); f = s.faces[i]; k = min(f, key=lambda j: (s.co[j] - q).length); return loc, n, k
    def make(s, co, faces, uv, w):
        me = bpy.data.meshes.new('cloth'); me.from_pydata([tuple(c) for c in co], [], faces); ul = me.uv_layers.new(name=s.ob.data.uv_layers[0].name)
        for f in me.polygons:
            us = [uv[me.loops[l].vertex_index] for l in f.loop_indices]; far = max(u[0] for u in us) - min(u[0] for u in us) > 1.5
            for l, u in zip(f.loop_indices, us): ul.data[l].uv = (u[0] + (3 if far and u[0] < 1 else 0), u[1])
        ob = bpy.data.objects.new('cloth', me); bpy.context.scene.collection.objects.link(ob); me.materials.append(s.mat)
        for i, ww in enumerate(w):
            t = sum(ww.values()) or 1
            for k, v in ww.items():
                g = ob.vertex_groups.get('Bip01 ' + k) or ob.vertex_groups.new(name='Bip01 ' + k); g.add([i], v / t, 'REPLACE')
        me.shade_smooth(); s.parts.append(ob); return ob
    def shell(s, use, off, v=.98):
        """A second skin over the faces whose corners all pass the test."""
        keep = [f for f in s.faces if all(use(i) for i in f)]; ids = sorted({i for f in keep for i in f}); at = {i: k for k, i in enumerate(ids)}
        first = {}; same = {i: first.setdefault(tuple(round(x, 4) for x in s.co[i]), i) for i in ids}; nn = {}
        for i in ids: nn[same[i]] = nn.get(same[i], Vector()) + s.no[i]
        co = [s.co[i] + nn[same[i]].normalized() * (off(s.co[i]) if callable(off) else off) for i in ids]; s.make(co, [tuple(at[i] for i in f) for f in keep], [((c.x + c.y) * 2, v if v is not None else .14 + (c.z - .9) * 1.2) for c in co], [s.w[i] for i in ids])
    def drape(s, rows, seg, shape, weights, uv, gap=None):
        """Cloth hanging round the body: shape(angle, k) gives a point for each row, weights(point, k) the bones it follows."""
        co = []; ws = []; uvs = []
        for j in range(rows):
            k = j / (rows - 1)
            for i in range(seg): a = 2 * math.pi * i / seg; c = shape(a, k); co.append(c); ws.append(weights(c, k)); uvs.append(uv(a, k, c))
        faces = [(j * seg + i, j * seg + (i + 1) % seg, (j + 1) * seg + (i + 1) % seg, (j + 1) * seg + i) for j in range(rows - 1) for i in range(seg) if not (gap and gap(2 * math.pi * (i + .5) / seg, (j + .5) / (rows - 1)))]
        s.make(co, [f[::-1] for f in faces], uvs, ws)
    def sash(s, pts, widths, wrap, hang, uvk=2.2, rows=34, cols=9, fold=.007, lift=.014):
        """A long scarf over the shoulder. wrap(k) is 1 where it lies on the body, 0 where it hangs; hang gives the bones of the hanging part."""
        allv = list(s.co); fc = list(s.faces); 
        for ob in s.parts: b0 = len(allv); allv += [v.co.copy() for v in ob.data.vertices]; fc += [tuple(b0 + i for i in f.vertices) for f in ob.data.polygons]
        tree = BVHTree.FromPolygons([tuple(c) for c in allv], fc); path = smooth_path([Vector(p) for p in pts], 8); n = len(path); L = [0]
        for a, b in zip(path, path[1:]): L.append(L[-1] + (b - a).length)
        def at(k): d = k * L[-1]; i = next((q for q in range(1, n) if L[q] >= d - 1e-6), n - 1); t = (d - L[i - 1]) / max(1e-6, L[i] - L[i - 1]); return path[i - 1].lerp(path[i], t), (path[min(i + 1, n - 1)] - path[max(i - 2, 0)]).normalized()
        def wide(k): q = k * (len(widths) - 1); i = min(int(q), len(widths) - 2); return widths[i] + (widths[i + 1] - widths[i]) * (q - i)
        grid = []
        for j in range(rows):
            k = j / (rows - 1); c, d = at(k); axis = Vector((0, -.03, c.z)); out = c - axis; out.z = 0; loc, nn, _, _ = tree.find_nearest(c); out = (out.normalized() * .6 + nn * .4) if c.z < 1.4 else Vector((0, 0, 1)); side = d.cross(out).normalized(); row = []
            for i in range(cols): v = i / (cols - 1) - .5; row.append(c + side * v * wide(k))
            grid.append(row)
        for it in range(5):
            for j in range(rows):
                k = j / (rows - 1)
                for i in range(cols):
                    q = grid[j][i]; loc, nn, _, dd = tree.find_nearest(q); inside = (q - loc).dot(nn) < 0; want = lift + fold * math.sin(i * 2.1 + j * .12) * (.4 + .6 * abs(i / (cols - 1) - .5) * 2)
                    if inside or dd < want: grid[j][i] = loc + nn * want
                    elif wrap(k) > .5: grid[j][i] = q.lerp(loc + nn * want, .75)
            if it < 4: old = [[c.copy() for c in r] for r in grid]; [grid[j].__setitem__(i, old[j][i] * .5 + (old[j - 1][i] + old[j + 1][i]) * .25) for j in range(1, rows - 1) for i in range(cols)]
        co = [c for r in grid for c in r]; ws = []; uvs = []
        for j in range(rows):
            k = j / (rows - 1); x = min(k, 1 - k) * L[-1]
            for i in range(cols):
                e = min(i, cols - 1 - i) / (cols - 1) * wide(k); uvs.append((k * L[-1] * 1.1, min(e * uvk + .001, .9) if L[-1] * (1 - k) > .10 else L[-1] * (1 - k) * .85)); w = wrap(k); m = {}
                for b, v in s.w[s.near(co[j * cols + i])[2]].items(): b = b if 'Arm' not in b.replace('UpperArm', 'Arm') and 'Finger' not in b and 'Hand' not in b else 'Spine2'; m[b] = m.get(b, 0) + v * w
                for b, v in hang(co[j * cols + i]).items(): m[b] = m.get(b, 0) + v * (1 - w)
                ws.append(m)
        quads = [(j * cols + i, j * cols + i + 1, (j + 1) * cols + i + 1, (j + 1) * cols + i) for j in range(rows - 1) for i in range(cols - 1)]; b = len(co); s.make(co + [c.copy() for c in co], quads + [tuple(b + i for i in q[::-1]) for q in quads], uvs * 2, ws * 2)
    def done(s, hide):
        """Takes away the body under the clothes and joins everything into one skinned mesh."""
        bm = bmesh.new(); bm.from_mesh(s.ob.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(hide(v.index) for v in f.verts)], context='FACES'); bm.to_mesh(s.ob.data); bm.free()
        for o in s.parts: o.data.transform(s.inv); o.matrix_world = s.ob.matrix_world.copy()
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in s.parts]; s.ob.select_set(True); bpy.context.view_layer.objects.active = s.ob; bpy.ops.object.join(); print('DRESSED', len(s.ob.data.polygons))

def smooth01(x): x = max(0, min(1, x)); return x * x * (3 - 2 * x)
def leg_weights(c, loose=.8):
    """Cloth from the hips down: follows the leg on its side, softly over the middle."""
    r = smooth01(c.x / .24 + .5); down = smooth01((.98 - c.z) / .34) * loose; low = smooth01((.56 - c.z) / .22); m = {'Pelvis': 1 - down}
    for k, v in (('L', 1 - r), ('R', r)): m[f'{k} Thigh'] = down * v * (1 - .62 * low); m[f'{k} Calf'] = down * v * .62 * low
    return m
def arm_along(p, i, w):
    k = 'L' if w.co[i].x < 0 else 'R'; a, b = p.head(f'{k} UpperArm'), p.head(f'{k} Forearm'); return (w.co[i] - a).dot(b - a) / (b - a).length_squared
TORSO = {'Spine', 'Spine1', 'Spine2', 'L Clavicle', 'R Clavicle', 'Neck'}; ARM = {'L UpperArm', 'R UpperArm'}; LEGS = {'Pelvis', 'L Thigh', 'R Thigh', 'L Calf', 'R Calf'}
def blouse(p, w, low, sleeve, off=.006, neck=1.375, v=.98):
    def use(i):
        c = w.co[i]; t = w.top[i]
        if t in ARM: return arm_along(p, i, w) < sleeve
        return t in TORSO and c.z > low and not (c.z > neck and abs(c.x) < .085) and c.z < 1.435
    w.shell(use, off, v); return use

def saree(p, mat, flowers=True, skirt=True):
    w = Wardrobe(p, mat); on = blouse(p, w, 1.07, .62)
    def shape(a, k):
        z = 1.10 - k * 1.055; q = 1 - k; A = np.interp(z, [0, .3, .62, .84, .93, 1.02, 1.1], [.232, .222, .208, .200, .192, .172, .150]); B = np.interp(z, [0, .3, .62, .84, .93, 1.02, 1.1], [.196, .176, .158, .150, .142, .128, .120]); front = math.cos(a); fr = max(0, front) ** 6
        f = 1 + (.012 + .02 * k) * math.sin(a * 5 + 1.3 + k * .8) * smooth01(k * 1.6) + fr * (.10 * math.cos(a * 26) * (.25 + .75 * k) * .62 + .05 * k); s = math.sin(a); return Vector((A * f * s, -.012 + B * f * front, z + (.012 * math.sin(a * 3) if k > .98 else 0)))
    if skirt: w.drape(26, 76, shape, lambda c, k: leg_weights(c, .82), lambda a, k, c: (a / 6.2832 * 3, .9 * c.z / 1.1 + .002))
    w.sash([(.15, .03, 1.02), (.09, .11, 1.08), (.0, .125, 1.18), (-.07, .095, 1.31), (-.118, .0, 1.415), (-.122, -.075, 1.425), (-.115, -.165, 1.33), (-.105, -.20, 1.15), (-.10, -.225, .92), (-.105, -.235, .66)], [.16, .24, .27, .22, .13, .12, .17, .25, .30, .34], lambda k: 1 if k < .58 else max(0, 1 - (k - .58) / .10), lambda c: {'Spine1': smooth01((c.z - .8) / .4), 'Pelvis': 1 - smooth01((c.z - .8) / .4)})
    if flowers:
        co = []; fs = []; h = p.head('Head'); c0 = Vector((0, 0, 0)); back = max((c for c, t in zip(w.co, w.top) if t == 'Head' and abs(c.x) < .03 and c.z > h.z + .02 and c.z < h.z + .08), key=lambda c: -c.y)
        for q in range(15):
            t = (q / 14 - .5) * 2.4; m = Vector((.062 * math.sin(t), back.y - .004 + .035 * (1 - math.cos(t)), back.z - .05 * math.cos(t))); b = len(co); co += [m + Vector(d) * .011 for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]; fs += [tuple(b + i for i in f) for f in ((0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5))]
        me = w.make(co, fs, [(0, .5)] * len(co), [{'Head': 1}] * len(co)); m = bpy.data.materials.get('jasmine') or bpy.data.materials.new('jasmine'); m.diffuse_color = (.86, .85, .76, 1); me.data.materials[0] = m
    w.done(lambda i: w.top[i] in LEGS and w.co[i].z > .15 or w.top[i] in ('Spine', 'Spine1') or on(i) and w.top[i] not in ARM)

def kameez(p, mat):
    w = Wardrobe(p, mat); on = blouse(p, w, 1.05, .95, .008, v=None)
    w.shell(lambda i: w.top[i] in LEGS and w.co[i].z > .085 or 'Foot' in w.top[i] and w.co[i].z > .085, lambda c: .010 + .022 * smooth01((.8 - c.z) / .3) * smooth01((c.z - .10) / .22))
    def shape(a, k):
        z = 1.09 - k * .60; A = np.interp(z, [.45, .7, .86, .93, 1.02, 1.1], [.235, .222, .205, .196, .176, .152]); B = np.interp(z, [.45, .7, .86, .93, 1.02, 1.1], [.186, .170, .156, .146, .132, .124]); f = 1 + .035 * k * math.sin(a * 7 + .7); return Vector((A * f * math.sin(a), -.012 + B * f * math.cos(a), z))
    w.drape(16, 48, shape, lambda c, k: leg_weights(c, .62), lambda a, k, c: (a / 6.2832 * 3, .002 + (1 - k) * .80), lambda a, k: k > .52 and abs(math.sin(a)) > .985)
    w.sash([(-.13, -.215, .74), (-.12, -.205, 1.05), (-.115, -.165, 1.33), (-.115, -.06, 1.43), (-.095, .06, 1.36), (0, .125, 1.265), (.095, .06, 1.36), (.115, -.06, 1.43), (.115, -.165, 1.33), (.12, -.205, 1.05), (.13, -.215, .74)], [.20, .18, .13, .11, .12, .14, .12, .11, .13, .18, .20], lambda k: 1 if .24 < k < .76 else max(0, 1 - (max(.24 - k, k - .76)) / .08), lambda c: {'Spine1': smooth01((c.z - .8) / .4), 'Pelvis': 1 - smooth01((c.z - .8) / .4)}, uvk=.9, rows=46, cols=7)
    w.done(lambda i: w.top[i] in LEGS and w.co[i].z > .11 or w.top[i] in ('Spine', 'Spine1') or on(i))

def lungi(p, mat):
    w = Wardrobe(p, mat); H = p.head('Pelvis').z; zs = [0, .3, .62, .84, .93, 1.02, 1.1]
    def shape(a, k): z = (H + .10) - k * (H + .03); q = max(0, math.sin(a + .5)) ** 8; f = 1 + .02 * k * math.sin(a * 6) + q * .07 * (.4 + k); return Vector((np.interp(k, [0, .12, .3, 1], [.182, .205, .215, .225]) * f * math.sin(a), -.01 + np.interp(k, [0, .12, .3, 1], [.150, .165, .172, .185]) * f * math.cos(a), z))
    w.drape(20, 56, shape, lambda c, k: leg_weights(c, .84), lambda a, k, c: (a / 6.2832 * 3, .002 + (1 - k) * .92)); w.done(lambda i: w.top[i] in LEGS and w.co[i].z > .13 and w.co[i].z < H + .02)

CLOTHES = { # base person, garment, field, border, zari, blouse or trousers, motif, checks
    'saree_a': ('Female_Adult_03', 'saree', (.05, .30, .17), (.45, .05, .10), (.80, .60, .22), (.42, .05, .10), 'butta', None), 'saree_b': ('Female_Adult_03', 'saree', (.55, .07, .12), (.10, .22, .12), (.82, .62, .22), (.09, .22, .13), 'butta', None), 'saree_c': ('Female_Adult_03', 'saree', (.16, .30, .55), (.78, .36, .10), (.85, .66, .30), (.78, .36, .10), 'stripe', None),
    'saree_d': ('Female_Adult_03', 'saree', (.80, .60, .16), (.42, .08, .32), (.86, .74, .42), (.40, .08, .30), 'flower', None), 'kameez_a': ('Female_Adult_03', 'kameez', (.76, .30, .42), (.95, .85, .80), (.92, .74, .40), (.93, .90, .84), 'flower', None), 'kameez_b': ('Female_Adult_03', 'kameez', (.10, .42, .46), (.08, .18, .30), (.86, .80, .62), (.09, .14, .26), 'butta', None),
    'lungi_a': ('Male_Adult_11', 'lungi', (.82, .81, .77), (.10, .28, .16), (.72, .58, .24), (.8, .8, .8), None, None), 'lungi_b': ('Male_Adult_14', 'lungi', (.18, .26, .46), (.12, .16, .32), (.70, .72, .76), (.8, .8, .8), None, (.62, .66, .74))}
def locals_():
    """People in the clothes of the city, with the same walk as the others but shorter steps in a saree."""
    names = [args[1]] if len(args) > 1 and args[1] in CLOTHES else list(CLOTHES)
    for n in names:
        pid, kind, *look = CLOTHES[n]; cloth_texture(n, *look); reset(); p = Person(pid); m = bpy.data.materials.new(n); texture(m, n)
        {'saree': saree, 'kameez': kameez, 'lungi': lungi}[kind](p, m); gait(p, f'{RES}/People/ped_{n}.fbx', {'saree': 13, 'kameez': 17, 'lungi': 18}[kind], .7 if kind != 'lungi' else .8, n)

def peds():
    """Skinned pedestrians with a 1.0 s looping walk (1.25 m/s) on frames 0-30 and an idle on frames 40-100."""
    os.makedirs(f'{RES}/People', exist_ok=True)
    for i, pid in enumerate(PEDS):
        if pid == 'Female_Adult_03': continue  # she wears a saree or a kameez instead, see locals_
        reset(); fem = pid.startswith('Female'); gait(Person(pid), f'{RES}/People/ped_{i}.fbx', 17 if fem else 24, .75 if fem else 1, i)

def gait(p, path, stride, knee, tag):
    if True:
        sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start, sc.frame_end = 0, 100; base = {b.name: b.matrix_basis.copy() for b in p.arm.pose.bones}; W0 = p.arm.matrix_world.copy(); bones = ['Pelvis', 'Spine', 'Spine1', 'Head'] + [f'{s} {n}' for s in 'LR' for n in ('Thigh', 'Calf', 'Foot', 'UpperArm', 'Forearm')]
        def pose(ph, walk):
            for b in p.arm.pose.bones: b.matrix_basis = base[b.name]
            upd(); sway = math.sin(ph)
            for s, k in (('L', -1), ('R', 1)):
                t = ph + (0 if k < 0 else math.pi); p.aim(f'{s} UpperArm', f'{s} Forearm', p.head(f'{s} UpperArm') + Vector((k * .16, -.22 * math.sin(t) * walk, -1))); p.aim(f'{s} Forearm', f'{s} Hand', p.head(f'{s} Forearm') + Vector((k * .04, (.22 - .18 * math.sin(t)) * (walk * .8 + .2), -1)))
                if walk: th = stride * math.sin(t); kn = 4 + 46 * max(0, math.cos(t)) ** 1.6 * knee; p.rx(f'{s} Thigh', th + 4 + kn * .28); p.rx(f'{s} Calf', -kn); p.rx(f'{s} Foot', kn * .55 - th * .55)
            p.turn('Spine1', Quaternion((0, 0, 1), .07 * sway * walk + .02 * sway * (1 - walk))); p.rx('Spine', -2)
        for f in range(0, 31, 3):
            pose(2 * math.pi * f / 30, 1); [p.b(b).keyframe_insert('rotation_quaternion', frame=f) for b in bones]
        for f in range(40, 101, 15):
            pose(2 * math.pi * (f - 40) / 60, 0); [p.b(b).keyframe_insert('rotation_quaternion', frame=f) for b in bones]
        bpy.ops.object.select_all(action='DESELECT'); p.arm.select_set(True); p.mesh.select_set(True)
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_step=1); print('PED', tag)
        if PREV: sc.frame_set(3); upd(); render(f'{PREV}/p_{tag}.jpg', (-1.8, 2.8, 1.5), (0, 0, .92), res=(360, 480), lens=45, hdri=HD, samples=16); render(f'{PREV}/q_{tag}.jpg', (2.2, -2.5, 1.5), (0, 0, .92), res=(360, 480), lens=45, hdri=HD, samples=16)

reset(); globals()[args[0]]()
