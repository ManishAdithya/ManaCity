"""First-person arms. A scanned hand (CC-BY "Male Hand", see art/licensed.json) is rigged here and closed on the real grip until every finger touches.
blender -b --factory-startup -P art/blender/hands.py -- <player_bike|player_auto> [--preview dir]
Shapes: base = fist round the grip, Reach = two fingers on the lever, Pull = lever squeezed. Bones: Hand_x (follows the bars), Fore_x (points at the elbow)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from licensed import *
import json
CM = .01 * 1.06
# joints in the scan's frame, centimetres: x thumb side, y back of the hand, z towards the fingertips
J = {'index': [(1.05, 1.5, 2.7), (2.2, 1.05, 6.8), (2.7, .35, 9.05), (2.95, -.25, 11.5)], 'middle': [(-1.55, 1.5, 2.5), (-1.3, 1.3, 7.0), (-1.2, .6, 9.6), (-1.15, -.1, 12.2)],
     'ring': [(-3.8, 1.1, 2.3), (-4.3, .45, 6.0), (-4.7, -.4, 8.3), (-4.8, -.9, 10.8)], 'pinky': [(-5.6, .4, 1.8), (-6.6, -.8, 3.9), (-7.5, -1.4, 5.3), (-8.0, -2.1, 7.2)], 'thumb': [(1.6, -.9, -3.9), (4.3, -1.5, -1.0), (5.6, -2.2, 1.4), (7.9, -2.3, 3.5)]}
WRIST, ELBOW = (-1.4, .1, -5.6), (-1.5, .4, -12.2); THICK = {'index': (1.0, .86, .74), 'middle': (1.05, .9, .78), 'ring': (.98, .84, .72), 'pinky': (.85, .72, .62)}
A = lambda t: np.array(t, 'd')
def rot(axis, a): x, y, z = A(axis) / np.linalg.norm(axis); c, s = math.cos(a), math.sin(a); K = A([[0, -z, y], [z, 0, -x], [-y, x, 0]]); return np.eye(3) + s * K + (1 - c) * K @ K
def about(R, p): M = np.eye(4); M[:3, :3] = R; M[:3, 3] = p - R @ p; return M
def tf(M, p): return M[:3, :3] @ p + M[:3, 3]
def segdist(p, q, a, b, n=9):
    """Smallest distance between segment pq and segment ab."""
    P = p + (q - p) * np.linspace(0, 1, n)[:, None]; d = b - a; t = np.clip((P - a) @ d / (d @ d), 0, 1); return np.linalg.norm(P - a - t[:, None] * d, axis=1).min()

def scan():
    ob, _ = load('26b30d91'); v = verts(ob); lo, hi = v.min(0), v.max(0); ob.data.transform(Matrix.Scale(.25 / max(hi - lo) * 1.06, 4) @ Matrix.Translation(-Vector((lo + hi) / 2))); weld(ob, 5e-5); shade(ob, 0); src = ob.data.materials[0]
    sm = ob.modifiers.new('s', 'SUBSURF'); sm.levels = sm.render_levels = 1; apply(ob); shade(ob, 0)
    ar = bpy.data.objects.new('rig', bpy.data.armatures.new('rig')); bpy.context.scene.collection.objects.link(ar); bpy.context.view_layer.objects.active = ar; bpy.ops.object.mode_set(mode='EDIT')
    def bone(n, a, b, parent=None): e = ar.data.edit_bones.new(n); e.head, e.tail = Vector(a) * CM, Vector(b) * CM; e.parent = ar.data.edit_bones.get(parent) if parent else None
    bone('fore', ELBOW, WRIST); bone('hand', WRIST, (-1.6, .9, 1.6), 'fore')
    for f, j in J.items():
        for i in range(3): bone(f'{f}{i}', j[i], j[i + 1], 'hand' if i == 0 else f'{f}{i - 1}')
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); ar.select_set(True); bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    names = [b.name for b in ar.data.bones]; gi = {g.index: names.index(g.name) for g in ob.vertex_groups if g.name in names}; W = np.zeros((len(ob.data.vertices), len(names)))
    for i, x in enumerate(ob.data.vertices):
        for g in x.groups:
            if g.group in gi: W[i, gi[g.group]] = g.weight
    s = W.sum(1); print('WEIGHTS unassigned', int((s < 1e-4).sum()), 'of', len(s)); W[s < 1e-4, names.index('hand')] = 1; W /= W.sum(1, keepdims=True); bpy.data.objects.remove(ar); ob.parent = None; ob.modifiers.clear(); ob.vertex_groups.clear(); return ob, W, names, src

def solve(bar, lever=None, who=('index', 'middle', 'ring', 'pinky'), thumb=None):
    """Closes the fingers in the hand's frame. bar/lever: (a, b, radius). Returns {bone: 4x4}."""
    ax = bar[1] - bar[0]; ax /= np.linalg.norm(ax); ax = ax * np.sign(ax[0]); Y = A((0, 1, 0)); fwd = np.cross(ax, Y); fwd *= np.sign(fwd[2]); out = {}
    for n, (f, fan) in enumerate((('index', .05), ('middle', .0), ('ring', -.05), ('pinky', -.10))):
        p = [A(q) * CM for q in J[f]]; t = [x * CM for x in THICK[f]]; d = p[3] - p[0]; flat = d - Y * (d @ Y); ang = math.atan2(np.cross(flat, fwd) @ Y, flat @ fwd) + fan; M = about(rot(Y, ang), p[0]); q = [tf(M, x) for x in p]
        # straighten towards the plane of the palm first, then curl joint by joint
        obs = [bar] + ([lever] if lever is not None and f in who else [])
        def touch(a, b, t, extra=0): return any(segdist(a, b, o[0], o[1]) < o[2] + t + extra for o in obs)
        for i in range(3):
            lim = (95, 108, 72)[i]; th = -.35 if i == 0 else 0
            while th < math.radians(lim) and not touch(tf(about(rot(ax, th), q[i]), q[i + 1]) * .82 + q[i] * .18, tf(about(rot(ax, th), q[i]), q[i + 1]), t[i]): th += .012
            R = about(rot(ax, th), q[i]); M = R @ M; q = q[:i + 1] + [tf(R, x) for x in q[i + 1:]]; out[f'{f}{i}'] = M
        out[f] = q
    if thumb: out.update({k: v for k, v in thumb.items() if k.startswith('thumb')}); return out
    # thumb: search for a pose that lies round the bar under the index finger
    p = [A(q) * CM for q in J['thumb']]; rng = np.random.default_rng(4); best = (9e9,); T = 1.02 * CM; ix = out['index']; down = -Y; goal = (bar[0] + bar[1]) / 2; goal = goal + ax * ((ix[1] - goal) @ ax + .012) + down * (bar[2] + T) + fwd * .012; ob = np.zeros(4)
    def pose(o):
        a, b, c, e = o; R0 = about(rot(fwd, a) @ rot(Y, b), p[0]); q = [tf(R0, x) for x in p]; pd = q[1] - q[0]; fl = np.cross(q[2] - q[1], (goal - q[2])); fl = fl / (np.linalg.norm(fl) + 1e-9); R1 = about(rot(fl, c), q[1]); q = [q[0], q[1], tf(R1, q[2]), tf(R1, q[3])]; R2 = about(rot(fl, e), q[2]); q[3] = tf(R2, q[3]); return (R0, R1 @ R0, R2 @ R1 @ R0), q
    for k in range(3600):
        o = np.array([rng.uniform(-1.5, 1.5), rng.uniform(-1.1, 1.1), rng.uniform(-.1, .8), rng.uniform(-.1, 1.0)]) if k < 1800 else ob + rng.normal(0, .16 * (1 - (k - 1800) / 1900), 4)
        o[2:] = np.clip(o[2:], -.15, 1.15); Ms, q = pose(o); d1 = segdist(q[1], q[2], bar[0], bar[1]) - bar[2] - T; d2 = segdist(q[2], q[3], bar[0], bar[1]) - bar[2] - T * .9; hit = max(0, 1.75 * CM - min(segdist(q[2], q[3], ix[i], ix[i + 1]) for i in (0, 1, 2)))
        c = 60 * abs(d1) + 90 * abs(d2) + (300 * -min(d1, 0)) + (300 * -min(d2, 0)) + 22 * np.linalg.norm(q[3] - goal) + 120 * hit + .05 * (o[0] ** 2 + o[1] ** 2) + .02 * (o[2] ** 2 + o[3] ** 2)
        if c < best[0]: best = (c, Ms); ob = o
    for i in range(3): out[f'thumb{i}'] = best[1][i]
    return out

def skin(v, W, names, M):
    o = np.zeros_like(v, 'd')
    for i, n in enumerate(names): m = M.get(n, np.eye(4)); o += W[:, i:i + 1] * (v @ m[:3, :3].T + m[:3, 3])
    return o

def sleeve(colour, w, d, up, r0=.0335, length=.36):
    """Shirt sleeve from the cuff to past the elbow, with folds that bunch near the cuff."""
    side = np.cross(d, up); side /= np.linalg.norm(side); up = np.cross(side, d); n, seg, rows = 40, 48, []; rng = np.random.default_rng(len(colour) + int(w[0] > 0)); ph = rng.uniform(0, 6.28, 8)
    S = [(.044, 1.0, 0), (.0425, 1.07, 0), (.043, 1.12, 0), (.050, 1.13, 0), (.092, 1.15, 0), (.0935, 1.10, 0), (.098, 1.19, .3)] + [(.105 + i * (length - .105) / n, 1.24 + .62 * (i / n) ** .8, 1) for i in range(n + 1)]
    for s, k, f in S:
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg; fold = f * (.0030 * math.sin(s * 210 + 1.7 * math.sin(a + ph[0]) + ph[1]) * (.55 + .45 * math.sin(2 * a + ph[2])) + .0022 * math.sin(s * 118 + 2.3 * math.sin(a * 2 + ph[3]) + ph[4]) + .0016 * math.sin(s * 390 + 3 * a + ph[5])) * (1.15 - .5 * (s / length)); r = r0 * k + fold; ring.append(Vector(w + d * s + side * math.cos(a) * r * 1.06 + up * math.sin(a) * (r * .86) - A((0, 0, 1)) * f * .05 * s * (s > .1) * .4))
        rows.append(ring)
    o = loft(colour, rows, sub=0, cap=False, smooth=0); l = o.data.uv_layers.new(name='UVMap').data
    for p in o.data.polygons:
        js = [o.data.loops[k].vertex_index for k in p.loop_indices]; cols = [j % seg for j in js]; wrap = max(cols) - min(cols) > 2
        for k, j in zip(p.loop_indices, js): c = j % seg; c = seg if wrap and c == 0 else c; l[k].uv = (c / seg * .28, S[j // seg][0])
    return o

def wrist_watch(w, d, up):
    side = np.cross(d, up); side /= np.linalg.norm(side); up = np.cross(side, d); c = w + d * .024; T = Matrix([[*map(float, r), 0] for r in np.stack([side, up, d], 1)] + [[0, 0, 0, 1]]); T.translation = Vector(c); out = []
    strap = loft('strap', [[(math.cos(a) * rx, math.sin(a) * ry, z) for a in [2 * math.pi * k / 40 for k in range(40)]] for rx, ry, z in ((.0300, .0232, -.0095), (.0316, .0248, -.0095), (.0316, .0248, .0095), (.0300, .0232, .0095), (.0300, .0232, -.0095))], sub=0, cap=False); out.append(strap)
    top = .0235; out += [cyl('chrome', (0, top, 0), (0, top + .0085, 0), .0195, .0188, seg=40, bevel=.0012), torus('steel', (0, top + .0085, 0), .0178, .0014, 'Y', seg=40, rseg=8), cyl('chrome', (.0190, top + .005, 0), (.0225, top + .005, 0), .0026, seg=12)]
    out += [box('chrome', (.018, .004, .005), (0, top + .003, s * .0205), .0012) for s in (-1, 1)] + [dial_uv(cyl('watch', (0, top + .0084, 0), (0, top + .0089, 0), .0170, seg=40), .0170, 2)]
    for o in out: o.data.transform(T)
    return out

def build(vid):
    g = json.load(open(os.path.join(HERE, 'grips.json')))[vid]; khaki = vid == 'player_auto'; cloth = 'sleeve_khaki' if khaki else 'sleeve_check'
    for n, c in {'sleeve_check': ((.32, .42, .55), 0, .85, {}), 'sleeve_khaki': ((.36, .27, .15), 0, .85, {}), 'strap': ((.07, .035, .018), 0, .5, {}), 'watch': ((.9, .9, .86), 0, .3, {}), 'thread': ((.5, .02, .02), 0, .8, {})}.items(): MATS[n] = c
    hand, W, names, src = scan(); v0 = verts(hand).astype('d'); m = skin_material(src); hand.data.materials.clear(); hand.data.materials.append(m); base = hand; result = []
    for S, k in (('R', 1), ('L', -1)):
        flip = A((k, 1, 1)); q = g[S]; at = A(q['at']) * flip; u = A(q['axis']) * flip; u = u * np.sign(u[0]); r = q['r'] + .0008
        # hand frame: thumb side towards the middle of the bike, back of the hand up and a little forward
        beta, pitch = math.radians(9), math.radians(g.get('pitch', 14)); up = A((0, 0, 1)); up = up - u * (up @ u); up /= np.linalg.norm(up); X = -u; up = rot(u, -pitch) @ up; Z = np.cross(X, up); H = np.stack([X, up, Z], 1) @ rot((0, 1, 0), beta)
        zb = 3.3 * CM; near = np.abs(v0[:, 2] - zb) < .006; near &= (v0[:, 0] > -4 * CM) & (v0[:, 0] < 1.5 * CM); palm = np.quantile(v0[near, 1], .06); c = A((-1.6 * CM, palm - r + .0022, zb)); inv = lambda p: H.T @ (p - at) + c
        bar = (inv(at - u * .075), inv(at + u * .075), r); L0, L1, pv = [A(x) * flip for x in (q['lever'][:3], q['lever'][3:], q['pivot'])] if 'lever' in q else (None,) * 3
        def lever(a):
            if L0 is None: return None
            R = rot((0, 0, 1), -a); return (inv(pv + R @ (L0 - pv)), inv(pv + R @ (L1 - pv)), .0055)
        wr = at + H @ (A(WRIST) * CM - c); el = A(g.get('elbow', (.37, -.10, 1.10))); d = el - wr; d /= np.linalg.norm(d)
        # forearm bone: turn the wrist stub to point at the elbow
        dh = H.T @ d; a0 = A(ELBOW) - A(WRIST); a0 /= np.linalg.norm(a0); ax = np.cross(a0, dh); fore = about(rot(ax, math.acos(np.clip(a0 @ dh, -1, 1))), A(WRIST) * CM); print('WRIST bend', S, round(math.degrees(math.acos(np.clip(a0 @ dh, -1, 1)))), 'at', np.round(wr * flip, 3))
        shapes, first = [], None
        for lv, who in ((None, ()), (lever(0), ('index', 'middle')), (lever(g.get('squeeze', .17)), ('index', 'middle'))):
            M = solve(bar, lv, who, first); first = first or dict(M); M['fore'] = fore; shapes.append((skin(v0, W, names, M) - c) @ H.T + at)
        ob = base.copy(); ob.data = base.data.copy(); ob.name = 'Hand_' + S; bpy.context.scene.collection.objects.link(ob); ob.data.vertices.foreach_set('co', (shapes[0] * flip).astype('f').ravel()); up2 = H @ A((0, 1, 0))
        fw = W[:, names.index('fore')]; n = len(v0); extra = [sleeve(cloth, wr, d, up2)]
        if S == 'L' and not khaki: extra += wrist_watch(wr, d, up2)
        if S == 'R': extra += [torus('thread', (0, 0, 0), .0262, .0011, 'Z', seg=30, rseg=6) for _ in range(3)]; T = lambda i: Matrix.Translation(Vector(wr + d * (.020 + i * .0024))) @ Vector((0, 0, 1)).rotation_difference(Vector(d)).to_matrix().to_4x4() @ Matrix.Diagonal((1.1, .9, 1, 1)); [o.data.transform(T(i)) for i, o in enumerate(extra[-3:])]
        for o in extra:
            if k < 0: o.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); o.data.flip_normals()
        if k < 0: ob.data.flip_normals()
        ex = node('ex', extra); ne = len(ex.data.vertices); exv = verts(ex); me = ob.data; arm = bpy.data.armatures.new('rig_' + S); ar = bpy.data.objects.new('Rig_' + S, arm); bpy.context.scene.collection.objects.link(ar); bpy.context.view_layer.objects.active = ar; bpy.ops.object.mode_set(mode='EDIT')
        for n_, to in (('Hand_', H @ A((0, 0, 1))), ('Fore_', d)): e = arm.edit_bones.new(n_ + S); e.head = Vector(wr * flip); e.tail = Vector((wr + to * .1) * flip)
        bpy.ops.object.mode_set(mode='OBJECT'); obs = [ob, ex]; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); ex.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); ob.name = 'Arm_' + S
        hg, fg = ob.vertex_groups.new(name='Hand_' + S), ob.vertex_groups.new(name='Fore_' + S)
        for i in range(n):
            if fw[i] < .999: hg.add([i], 1 - fw[i], 'REPLACE')
            if fw[i] > .001: fg.add([i], float(fw[i]), 'REPLACE')
        fg.add(list(range(n, n + ne)), 1, 'REPLACE'); ob.shape_key_add(name='Basis')
        for nm, sh in zip(('Reach', 'Pull'), shapes[1:]): kb = ob.shape_key_add(name=nm); co = np.concatenate([(sh * flip).astype('f'), exv]); kb.data.foreach_set('co', co.ravel())
        md = ob.modifiers.new('rig', 'ARMATURE'); md.object = ar; ob.parent = ar; result += [ob, ar]
    bpy.data.objects.remove(base); return result

def skin_material(src):
    """Warm brown skin tone and a fine normal map made from the scan's own creases."""
    d = f'{RES}/Vehicles/Textures'; os.makedirs(d, exist_ok=True); im = next(n.image for n in src.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image); a = pixels(im, 1024); g = a[..., :3].mean(-1); h, w = g.shape
    def blur(x, r):
        for ax in (0, 1): c = np.cumsum(np.concatenate([np.take(x, range(-r, 0), ax), x, np.take(x, range(0, r + 1), ax)], ax), ax); x = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1); x = np.resize(x, (h, w)) if x.shape != (h, w) else x
        return x
    low = blur(g, 24); detail = g - low; nx = -(np.roll(detail, -1, 1) - np.roll(detail, 1, 1)) * 5; ny = -(np.roll(detail, -1, 0) - np.roll(detail, 1, 0)) * 5; nz = np.ones_like(nx); l = np.sqrt(nx ** 2 + ny ** 2 + 1); nm = np.stack([nx / l * .5 + .5, ny / l * .5 + .5, nz / l * .5 + .5, np.ones_like(nx)], -1); save(nm, f'{d}/hand_nor.jpg')
    even = np.clip(g / np.maximum(low, .05), .6, 1.4)[..., None]; tone = a[..., :3] / np.maximum(g[..., None], .05); tone = tone * .45 + .55 * A((1.42, .92, .66)); base = np.clip(low, .35, .8)[..., None]; out = a.copy(); out[..., :3] = np.clip(tone * even * (base * .55 + .13), 0, 1) * A((.92, .82, .76)); save(out, f'{d}/hand_diff.jpg')
    MATS['hand'] = ((.3, .17, .1), 0, .55, {}); m = mat('hand'); p = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{d}/hand_diff.jpg'); m.node_tree.links.new(t.outputs[0], p.inputs['Base Color']); return m

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; vid = a[0]; prev = a[a.index('--preview') + 1] if '--preview' in a else None; reset()
    obs = build(vid); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; path = f'{RES}/Riders/{vid}_arms.fbx'
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF'); print('EXPORT', os.path.basename(path), sum(len(o.data.polygons) for o in obs if o.type == 'MESH'))
    print('KEYS', [(o.name, bool(o.data.shape_keys)) for o in obs if o.type == 'MESH'])
    if prev:
        cache = f'{prev}/{vid}.blend'
        if os.path.exists(cache):
            with bpy.data.libraries.load(cache) as (a_, b_): b_.objects = a_.objects
            for o in b_.objects: bpy.context.scene.collection.objects.link(o)
            bpy.context.view_layer.update()
        else:
            import licensed_bikes, autos; had = set(bpy.data.objects)
            (licensed_bikes.make_player_bike if vid == 'player_bike' else autos.player_auto)(); [setattr(x, 'name', x.name) for x in ()]; bpy.data.libraries.write(cache, set(bpy.data.objects) - had)
        hd = os.path.join(ROOT, 'art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr'); e = world_pivot(bpy.data.objects['Eye']); keys = [o.data.shape_keys.key_blocks for o in obs if o.type == 'MESH']
        render(f'{prev}/{vid}_hands.jpg', e, e + Vector((0, 1, -.33)), res=(1600, 900), lens=24, hdri=hd, samples=20); g = world_pivot(bpy.data.objects['Grip_R'])
        render(f'{prev}/{vid}_h1.jpg', g + Vector((.22, .24, .12)), g, res=(800, 500), lens=50, samples=14); render(f'{prev}/{vid}_h2.jpg', g + Vector((-.05, .30, -.06)), g, res=(800, 500), lens=50, samples=14)
        for k in keys: k['Reach'].value = 1
        render(f'{prev}/{vid}_h3.jpg', g + Vector((.10, .22, .22)), g, res=(800, 500), lens=50, samples=14)
