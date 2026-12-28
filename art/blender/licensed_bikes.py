"""Two-wheelers from CC-BY models: the player's commuter bike in full detail and lighter traffic versions."""
from licensed import *
import licensed, lib; wheel_model = lib.wheel

def _group(root, name, faces, pivot, parent=None):
    o = split(root, faces, name); return node(name, [o], pivot, parent or root)

# ------------------------------------------------------------------ commuter motorcycle ("125cc Naked Motorcycle", drydoctoregg)
K = 1.283e-4 * 1.05
WHEEL_F = {12, 13, 14, 15, 16, 21, 95}; FORK = WHEEL_F | {17, 18, 19, 20, 66, 67, 68, 149, 38}; WHEEL_R = {7, 8, 9, 10, 11}
BARS = {102, 97, 96, 100, 99, 98, 86, 87, 69, 70, 71}; STEER = FORK | BARS | {150, 84, 146, 72, 73, 145, 148, 147, 144, 123, 1, 101, 64, 65, 104, 103, 40, 41, 89, 88}
WIDER = lambda x: x + math.copysign(max(abs(x) - .05, 0) * .24, x)
AXIS = Vector((0, -math.sin(math.radians(26)), math.cos(math.radians(26))))  # steering axis leans back

def _ybr():
    """Loads the bike level on its wheels, front towards +Y, one object per source part number."""
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{SRC}/c8c2a4c0.glb'); bpy.context.view_layer.update(); W = Matrix.Rotation(math.radians(-4.08), 4, 'X') @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Scale(K, 4); P = {}
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and o not in old]:
        M = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); o.data.transform(W @ M); weld(o, 2e-5); P[int(o.name.split('.')[1]) if '.' in o.name else 0] = o
    for o in list(bpy.data.objects):
        if o.type != 'MESH' and o not in old: bpy.data.objects.remove(o)
    bpy.data.objects.remove(P.pop(0)); f, r = verts(P[13]), verts(P[11]); z = min(f[:, 2].min(), r[:, 2].min()); y = (f[:, 1].min() + f[:, 1].max() + r[:, 1].min() + r[:, 1].max()) / 4; T = Matrix.Translation((-.004, -y, -z))
    for o in P.values(): o.data.transform(T)
    # a little more room between the grips, as on the real bike
    for i in BARS:
        l = loose(P[i]); lv = np.empty(len(P[i].data.loops), 'i'); P[i].data.loops.foreach_get('vertex_index', lv); v = verts(P[i])
        if i in (102, 97, 71): v[:, 0] = [WIDER(x) for x in v[:, 0]]
        else:
            ls = np.empty(len(l), 'i'); P[i].data.polygons.foreach_get('loop_start', ls); lab = np.zeros(len(v), 'i')
            for p, k in zip(P[i].data.polygons, l): lab[list(p.vertices)] = k
            for k in np.unique(l): m = lab == k; c = (v[m, 0].min() + v[m, 0].max()) / 2; c = math.copysign(.204, c) if i == 99 else c; v[m, 0] += WIDER(c) - c
        P[i].data.vertices.foreach_set('co', v.ravel()); P[i].data.update()
    return P

def _wheel_centre(o): v = verts(o); return Vector((0, (v[:, 1].min() + v[:, 1].max()) / 2, (v[:, 2].min() + v[:, 2].max()) / 2))

def _dials(P):
    """Centre, radius and facing of the two clocks, from the source needles."""
    out = []
    for i in (62, 63):
        o = P.pop(i); q = o.data.polygons[0]; n = q.normal.copy(); n = n if n.y < 0 else -n; v = [x.co.copy() for x in o.data.vertices]; inner = max(v, key=lambda c: c.x); out.append((Vector((inner.x - .0082, sum(((c.y, c.z)[0] for c in v)) / len(v), sum(c.z for c in v) / len(v))), n)); bpy.data.objects.remove(o)
    return sorted(out, key=lambda t: t[0].x)

def _face(o, rear=Vector((0, -1, .1))):
    """Faces of the mirror glass: the largest flat area looking back at the rider, one per side."""
    c = centres(o); n = np.empty(len(o.data.polygons) * 3, 'f'); o.data.polygons.foreach_get('normal', n); n = n.reshape(-1, 3); a = np.empty(len(c), 'f'); o.data.polygons.foreach_get('area', a); out = []
    for s in (-1, 1):
        side = c[:, 0] * s > 0; back = side & (n[:, 1] < -.5); d = (n[back] * a[back, None]).sum(0); d /= np.linalg.norm(d); m = side & ((n @ d) > .985); h = c @ d; m &= np.abs(h - np.average(h[m], weights=a[m])) < .004; out.append((s, m, Vector(d)))
    return out

def lever_line(obs):
    v = np.concatenate([verts(o) for o in obs]); s = np.sign(v[:, 0].mean()); x = np.abs(v[:, 0]); a, b = v[x < np.quantile(x, .15)], v[x > np.quantile(x, .8)]; return a.mean(0), b.mean(0)
def save_grips(name, g):
    import json
    p = os.path.join(HERE, 'grips.json'); d = json.load(open(p)) if os.path.exists(p) else {}; d[name] = g; json.dump(d, open(p, 'w'), indent=1)

def make_player_bike():
    P = _ybr(); d = _dials(P); body = next(iter(P[151].data.materials)); atlas = keep_textures(body, 'ybr', 1024)
    for i, o in P.items(): o.data.materials.clear(); o.data.materials.append(atlas); shade(o, 38)
    def use(i, name, test=None):
        o = P[i]; k = slot(o, name)
        for p in o.data.polygons:
            if not test or test(p.center): p.material_index = k
    use(151, 'bike_paint', lambda c: c.z > .5); use(102, 'chrome'); use(102, 'black', lambda c: abs(c.x) > WIDER(.158)); use(102, 'grip', lambda c: abs(c.x) > WIDER(.206) * 1.02); use(100, 'alloy'); use(99, 'alloy'); use(97, 'black'); use(96, 'black'); use(98, 'black'); use(40, 'black'); use(41, 'black'); use(124, 'chrome')
    v = verts(P[85]); bpy.data.objects.remove(P.pop(85)); c = (v.min(0) + v.max(0)) / 2; pl = box('plate', (.2, .006, .1), (0, c[1] - .012, c[2]), .002, ); P[85] = plate_uv(pl, (0, c[1], c[2]))
    front = _wheel_centre(P[13]); rear = _wheel_centre(P[11]); mirrors = []
    for s, m, n in _face(P[96]):
        g = P[96].copy(); g.data = P[96].data.copy(); bpy.context.scene.collection.objects.link(g); keepf = split(g, m, 'glass'); bpy.data.objects.remove(g); v = verts(keepf); c = Vector((v.min(0) + v.max(0)) / 2); keepf.data.transform(Matrix.Translation(-n * -.0012)); keepf.data.materials.clear(); keepf.data.materials.append(mat('mirror')); uv = keepf.data.uv_layers.new(name='M').data; lo, hi = v.min(0), v.max(0)
        for l in list(keepf.data.uv_layers):
            if l.name != 'M': keepf.data.uv_layers.remove(l)
        uv = keepf.data.uv_layers[0].data
        for l in keepf.data.loops: p = keepf.data.vertices[l.vertex_index].co; uv[l.index].uv = ((p.x - lo[0]) / (hi[0] - lo[0]), (p.z - lo[2]) / (hi[2] - lo[2]))
        mirrors.append((s, keepf, c))
    root = node('player_bike', [P[i] for i in P if i not in STEER | WHEEL_R]); stem = Vector((0, .36 * 1.05, 1.0))
    # levers turn about their clamps, the right grip turns with the throttle
    lev = {}
    for s, name in ((1, 'Lever_F'), (-1, 'Lever_C')):
        got = []
        for i in (100, 99): o = P[i]; c = centres(o); m = c[:, 0] * s > 0; got.append(split(o, m, name) if not m.all() else o)
        lev[name] = (got, Vector((s * WIDER(.142), verts(got[0])[:, 1].max() - .006, 1.09 * 1.05)))
    c = centres(P[102]); thr = split(P[102], (c[:, 0] > WIDER(.206) * 1.02), 'Throttle'); tv = verts(thr); grips = {}
    for s, v in ((1, tv), (-1, verts(P[102])[verts(P[102])[:, 0] < -WIDER(.206) * 1.02])): # axis through the middles of the two ends
        u = np.array([s * .95, -.3, 0]); u /= np.linalg.norm(u)
        for _ in range(4): t = v @ u; ends = [v[t < np.quantile(t, .12)], v[t > np.quantile(t, .88)]]; e = [(q.min(0) + q.max(0)) / 2 for q in ends]; u = e[1] - e[0]; u /= np.linalg.norm(u)
        mid = (e[0] + e[1]) / 2; grips[s] = (Vector(mid), Vector(u * np.sign(u[0])), float(np.median(np.linalg.norm(np.cross(v - mid, u), axis=1))))
    save_grips('player_bike', {n: dict(at=list(grips[k][0]), axis=list(grips[k][1]), r=grips[k][2], lever=[float(x) for q in lever_line(lev[l][0]) for x in q], pivot=list(lev[l][1])) for n, k, l in (('R', 1, 'Lever_F'), ('L', -1, 'Lever_C'))})
    ribs = lambda s: [move(torus('grip', (0, 0, 0), grips[s][2] * .985, .0011, 'X', seg=24, rseg=5), (0, 0, 0)) for _ in range(1)]
    def ribbed(s):
        g, u, r = grips[s]; out = []; q = Vector((1, 0, 0)).rotation_difference(u).to_matrix().to_4x4()
        for k in range(19): t = torus('grip', (0, 0, 0), r * 1.0, .0011, 'X', seg=26, rseg=5); t.data.transform(Matrix.Translation(g + u * (k - 9) * .0052) @ q); out.append(t)
        return out
    def switches():
        o = []; rx = WIDER(.187); z = grips[1][0].z + .012; y = grips[1][0].y + .012
        for s in (1, -1): o += [box('gap', (.030, .004, .024), (s * rx, y - .031, z + .004), .002, rot=(20, 0, s * -14))]
        o += [box('red', (.013, .010, .010), (rx, y - .034, z + .012), .003, rot=(20, 0, -14)), box('lamp_amber', (.010, .008, .007), (rx, y - .033, z - .004), .002, rot=(20, 0, -14)), box('plate_white', (.011, .010, .007), (-rx, y - .034, z + .012), .002, rot=(20, 0, 14)), box('lamp_amber', (.014, .010, .006), (-rx, y - .034, z + .001), .002, rot=(20, 0, 14)), box('red', (.010, .008, .008), (-rx, y - .033, z - .010), .003, rot=(20, 0, 14))]; return o
    st = node('Steer', [P[i] for i in STEER - FORK - {96, 99, 100}] + [P[96]] + ribbed(-1) + switches(), stem, root)
    node('Throttle', [thr] + ribbed(1), tuple(grips[1][0]), st)
    for n, (g, p) in lev.items(): node(n, g, tuple(p), st)
    fk = node('Fork', [P[i] for i in FORK - WHEEL_F], tuple(front), st); node('Wheel_F', [P[i] for i in WHEEL_F], tuple(front), fk); node('Wheel_R', [P[i] for i in WHEEL_R], tuple(rear), root)
    for s, g, c in mirrors: node('Mirror_' + ('L' if s < 0 else 'R'), [g], tuple(c), st)
    for (c, n), gn, nn, mt in ((d[0], 'Gauge', 'Needle_Speed', 'gauge_speed'), (d[1], 'Gauge_R', 'Needle_Rpm', 'gauge_rpm')):
        tilt = math.atan2(-n.z, -n.y) * -1; tilt = -math.acos(max(-1, min(1, -n.y))); r = .053; T = Matrix.Translation(c) @ Matrix.Rotation(tilt, 4, 'X')
        face = dial_uv(cyl(mt, (0, .0006, 0), (0, .0001, 0), r, seg=48), r, 2); face.data.transform(T); node(gn, [face], tuple(c), st)
        nd = node(nn, [box('needle', (.0024, .0012, .046), (0, -.0045, .016), .0004), cyl('black', (0, -.001, 0), (0, -.007, 0), .0058, seg=16)], (0, 0, 0), st); nd.location = c - world_pivot(st); nd.rotation_euler = (tilt, 0, 0)
    e = lambda n, p, par=root: empty(n, p, par)
    e('Eye', (0, -.29, 1.47)); e('Seat_Driver', (0, -.27, .80)); e('Seat_Rear1', (0, -.58, .82)); e('Grip_L', tuple(grips[-1][0]), st); e('Grip_R', tuple(grips[1][0]), st); e('Peg_L', (-.2, -.0, .30)); e('Peg_R', (.2, -.0, .30)); e('Light_Head', (0, .60, .97)); e('Light_Brake', (0, -.98, .78)); return root

def make_motorcycle_b():
    """The same bike for traffic."""
    P = _ybr(); [bpy.data.objects.remove(P.pop(i)) for i in (62, 63)]; body = next(iter(P[151].data.materials)); atlas = keep_textures(body, 'ybr', 1024); v = verts(P[85]); bpy.data.objects.remove(P.pop(85)); c = (v.min(0) + v.max(0)) / 2
    for o in P.values(): o.data.materials.clear(); o.data.materials.append(atlas)
    front, rear = _wheel_centre(P[13]), _wheel_centre(P[11]); light = lambda ids, t: [thin_to([P[i] for i in ids if i in P], t)]
    root = node('motorcycle_b', light([i for i in P if i not in STEER | WHEEL_R], 17000) + [plate_uv(box('plate', (.2, .006, .1), (0, c[1] - .012, c[2]), .002), (0, c[1], c[2]))]); st = node('Steer', light(STEER - WHEEL_F, 9000), (0, .36, 1.0), root); node('Wheel_F', light(WHEEL_F, 3200), tuple(front), st); node('Wheel_R', light(WHEEL_R, 3200), tuple(rear), root)
    for o in bpy.data.objects:
        if o.type == 'MESH': shade(o, 40)
    _anchors(root, st, eye=(0, -.27, 1.46), seat=(0, -.27, .80), rear=(0, -.60, .83), grip=(.27, .245, 1.135), peg=(.2, 0, .30), head=(0, .60, .97), tail=(0, -.98, .78)); return root

def plate_uv(p, c):
    l = p.data.uv_layers.new(name='UVMap').data
    for q in p.data.loops: v = p.data.vertices[q.vertex_index].co; l[q.index].uv = (.5 + (v.x - c[0]) / .2, .5 + (v.z - c[2]) / .1)
    return p
def thin_to(obs, tris): o = node('part', obs); thin(o, tris); return o
def _anchors(root, st, eye, seat, rear, grip, peg, head, tail):
    empty('Eye', eye, root); empty('Seat_Driver', seat, root); empty('Seat_Rear1', rear, root); empty('Light_Head', head, root); empty('Light_Brake', tail, root)
    for n, s in (('L', -1), ('R', 1)): empty('Grip_' + n, (s * grip[0], grip[1], grip[2]), st); empty('Peg_' + n, (s * peg[0], peg[1], peg[2]), root)

# ------------------------------------------------------------------ other two-wheelers for traffic
def comps(ob):
    """Bounding box of every connected piece, per face."""
    l = loose(ob); u, k = np.unique(l, return_inverse=True); v = verts(ob); lv = np.empty(len(ob.data.loops), 'i'); ob.data.loops.foreach_get('vertex_index', lv); n = np.empty(len(ob.data.polygons), 'i'); ob.data.polygons.foreach_get('loop_total', n); fk = np.repeat(k, n); lo, hi = np.full((len(u), 3), 9e9), np.full((len(u), 3), -9e9)
    np.minimum.at(lo, fk, v[lv]); np.maximum.at(hi, fk, v[lv]); return lo[k], hi[k]
def in_wheel(ob, c, r, w=.13):
    lo, hi = comps(ob); far = np.maximum(np.abs(lo[:, 1:] - np.array(c)[1:]), np.abs(hi[:, 1:] - np.array(c)[1:])).max(1); return (far < r * 1.03) & (np.maximum(np.abs(lo[:, 0]), np.abs(hi[:, 0])) < w)
def unturn(axle, at):
    """The turn that puts a front wheel modelled mid-corner straight again, about its own steering axis."""
    a = axle * np.sign(axle[0]); turn = math.atan2(math.hypot(a[1], a[2]) * np.sign(a[1]), a[0]); rake = math.atan2(a[2] * np.sign(a[1]), abs(a[1])); u = Vector((0, -math.sin(rake), math.cos(rake)))
    def M(y): p = Vector((0, y, 0)); return Matrix.Translation(p) @ Matrix.Rotation(-turn, 4, u) @ Matrix.Translation(-p)
    lo, hi = -3., 3.
    for _ in range(50):
        y = (lo + hi) / 2
        if ((M(y) @ Vector(at)).x > 0) == ((M(hi) @ Vector(at)).x > 0): hi = y
        else: lo = y
    print('UNTURN', round(math.degrees(turn), 1), 'rake', round(math.degrees(rake), 1), 'at', round(y, 3), M(y) @ Vector(at)); return M(y)
def assemble(name, ob, front, back, r, budget, steer=None, wheel=in_wheel, plate=None, ang=40, turned=False, **anchors):
    """ob stands on z = 0 facing +Y. steer: mask function(centres, material names) for the parts that turn with the bars."""
    fw = split(ob, wheel(ob, front, r), 'fw'); rw = split(ob, wheel(ob, back, r * (1.1 if wheel is in_wheel else 1)), 'rw'); st = []; fixed = [None, None]; made = name == 'scooter'; square = None
    if made: # a scan has no separate wheels, so round ones go over it
        for o in (fw, rw): bpy.data.objects.remove(o)
        fw = node('fw', [move(q, front) for q in flat(wheel_model(.25, .095, 'alloy', spokes=5))]); rw = node('rw', [move(q, back) for q in flat(wheel_model(.253, .105, 'steel'))])
    else:
        front, fixed[0], axle = true_wheel(fw, front, not turned); back, fixed[1], _ = true_wheel(rw, back)
        if turned: square = unturn(axle, front)
    if steer: c = centres(ob); st = [thin_each(split(ob, steer(c, np.array([m.name for m in ob.data.materials])[mats_of(ob)], *comps(ob)), 'st'), budget[1])]
    if fixed[0]: (st if st else (extra := [])).append(fixed[0])
    if square is not None:
        for o in st + [fw]: o.data.transform(square)
        front = square @ front
    body = [thin_each(ob, budget[0])] + [o for o in (fixed[1], None if st else fixed[0]) if o]
    if plate: body.append(plate_uv(box('plate', (.2, .006, .1), plate, .002), plate))
    root = node(name, body); pv = (0, front[1] - .28, .95); s = node('Steer', st, pv, root) if st else empty('Steer', pv, root)
    for n, w, c, p in (('Wheel_F', fw, front, s or bpy.data.objects['Steer']), ("Wheel_R", rw, back, root)):
        if len(w.data.polygons): node(n, [thin_each(w, budget[2])], c, p)
        else: bpy.data.objects.remove(w)
    for o in [x for x in bpy.data.objects if x.type == 'MESH']: shade(o, ang)
    _anchors(root, bpy.data.objects['Steer'], **anchors); return root

def make_motorcycle():
    """150 cc class commuter ("Pulsar 135 LS", e-restrepo1114)."""
    ob, names = load('accbf204'); ob.data.transform(Matrix.Scale(2.0 / 9.49, 4)); z = verts(ob)[:, 2].min(); ob.data.transform(Matrix.Translation((0, 0, -z))); weld(ob, 1e-5); ob.data.transform(Matrix.Translation((0, .705, .304)) @ Matrix.Rotation(math.atan2(.0605, 1.333), 4, 'X') @ Matrix.Translation((0, -.705, -.304))) # the source stands nose down
    rename(ob, names, {'aluminio': 'alloy', 'aluminio_negro': 'black', 'caucho': 'rubber', 'glass': 'lamp', 'luces_rojas': 'lamp_red', 'plastico_mate_negro': 'interior', 'plastico_verde': 'paint'}); F, R = (0, .704, .304), (0, -.630, .304)
    c = centres(ob); i = mats_of(ob); amber = slot(ob, 'lamp_amber'); m = (i == ob.data.materials.find('lamp_red')) & (c[:, 1] > .3)
    for k in np.nonzero(m)[0]: ob.data.polygons[k].material_index = amber
    def steer(c, m, lo, hi): return ((c[:, 1] > .24 + (1.05 - c[:, 2]) * .42) & (c[:, 2] < 1.5) & ~((m == 'paint') & (c[:, 2] > .62) & (c[:, 2] < .95) & (c[:, 1] < .42))) | ((c[:, 2] > .99) & (c[:, 1] > .22))
    return assemble('motorcycle', ob, F, R, .305, (17000, 8000, 4000), steer, plate=(0, -.892, .575), eye=(0, -.25, 1.45), seat=(0, -.24, .80), rear=(0, -.60, .86), grip=(.35, .27, 1.03), peg=(.17, -.08, .30), head=(0, .62, .85), tail=(0, -.92, .80))

def make_motorcycle_c():
    """Classic roadster with its own textures ("Honda CB400F", james_phan)."""
    ob, names = load('9b7e13eb', keep=lambda o: not o.name.startswith('Plane')); ob.data.transform(Matrix.Scale(2.05 / 661.7, 4) @ Matrix.Translation((0, -9, 1.12))); weld(ob, 1e-5); src = {m.name: m for m in ob.data.materials}
    # the taped headlight becomes clear glass, the indicators amber
    im = next(n.image for n in src['Non_Metal'].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and n.image.colorspace_settings.name == 'sRGB'); px = pixels(im, 512); H, W = px.shape[:2]; c = centres(ob); i = mats_of(ob); uv = ob.data.uv_layers[0].data; lamp = []
    for k in np.nonzero((c[:, 1] > .45) & (c[:, 2] > .7))[0]:
        p = ob.data.polygons[k]; u = sum((uv[l].uv for l in p.loop_indices), Vector((0, 0))) / len(p.loop_indices)
        q = px[int(u.y % 1 * H) % H, int(u.x % 1 * W) % W]
        if c[k][1] > .47 and ((q[0] > .35 and q[2] < q[0] * .55) or abs(c[k][0]) < .10 and np.hypot(c[k][0], c[k][2] - .87) < .1): lamp.append(k)
    print('NOTE lamp faces', len(lamp))
    kept = {n: keep_textures(src[n], 'classic_' + n.lower(), 1024 if n != 'Tire' else 512) for n in src}
    for k, m in enumerate(list(ob.data.materials)): ob.data.materials[k] = kept[m.name]
    a, b = slot(ob, 'lamp'), slot(ob, 'lamp_amber')
    for k in lamp: ob.data.polygons[k].material_index = a if abs(c[k][0]) < .1 else b
    v = verts(ob); t = v[(v[:, 2] < .05)]; F, R = (0, float((lambda y: (y.min() + y.max()) / 2)(t[t[:, 1] > 0][:, 1])), .325), (0, float((lambda y: (y.min() + y.max()) / 2)(t[t[:, 1] < 0][:, 1])), .325); print('CB', F, R)
    return assemble('motorcycle_c', ob, F, R, .33, (32000, 10000, 9000), lambda c, m, lo, hi: (lo[:, 1] > .22) & (hi[:, 2] < 1.4) & (lo[:, 1] > .40 - (c[:, 2] - .5) * .42), plate=(0, -1.03, .752), eye=(0, -.25, 1.45), seat=(0, -.25, .82), rear=(0, -.60, .84), grip=(.33, .26, 1.03), peg=(.2, -.02, .34), head=(0, .60, .85), tail=(0, -.95, .75))

def clean_texture(ob, path, blank, colour):
    """Rubs out texels no face uses (the street round a scan) and paints the blank faces one colour (real number plates)."""
    im = bpy.data.images.load(path); a = pixels(im, 4096); H, W = a.shape[:2]; uv = np.empty(len(ob.data.loops) * 2, 'f'); ob.data.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) % 1.000001 * (W, H); used, plain = np.zeros((H, W), bool), np.zeros((H, W), bool)
    for k, p in enumerate(ob.data.polygons):
        q = uv[list(p.loop_indices)]; x0, y0 = np.floor(q.min(0)).astype(int) - 2; x1, y1 = np.ceil(q.max(0)).astype(int) + 3; x0, y0 = max(x0, 0), max(y0, 0)
        if (x1 - x0) * (y1 - y0) > 90000: continue
        X, Y = np.meshgrid(np.arange(x0, min(x1, W)) + .5, np.arange(y0, min(y1, H)) + .5); inside = np.ones(X.shape, bool); area = sum(q[i][0] * q[(i + 1) % len(q)][1] - q[(i + 1) % len(q)][0] * q[i][1] for i in range(len(q)))
        for i in range(len(q)): e = q[(i + 1) % len(q)] - q[i]; inside &= ((e[0] * (Y - q[i][1]) - e[1] * (X - q[i][0])) * np.sign(area)) / (np.hypot(*e) + 1e-6) > -2.0
        (plain if blank[k] else used)[y0:y0 + X.shape[0], x0:x0 + X.shape[1]] |= inside
    a[plain, :3] = colour; a[~(used | plain), :3] = a[used, :3].mean(0); save(a, path); print('NOTE kept', round(float(used.mean()), 3), 'painted', int(plain.sum()))

def make_scooter():
    """A real, used 110 cc scooter from a photo scan ("TVS Jupiter", Shyam Barange), cut from the pavement it stood on."""
    ob, names = load('ec06d069'); weld(ob, 1e-4); v = verts(ob).astype('d'); rng = np.random.default_rng(1); best = (0,)
    for _ in range(400): # the pavement is the plane that most points lie on
        a, b, c = v[rng.integers(0, len(v), 3)]; n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-6 or abs(n[2] / l) < .8: continue
        n = n / l * np.sign(n[2]); k = (np.abs((v[::7] - a) @ n) < .25).sum()
        if k > best[0]: best = (k, n, a)
    n, a = best[1:]; h = (v - a) @ n; near = np.abs(h) < .3; A = np.c_[v[near][:, :2], np.ones(near.sum())]; s = np.linalg.lstsq(A, v[near][:, 2], rcond=None)[0]; n = np.array((-s[0], -s[1], 1)); n /= np.linalg.norm(n); ob.data.transform(Vector(n).rotation_difference(Vector((0, 0, 1))).to_matrix().to_4x4() @ Matrix.Translation((0, 0, -s[2]))); v = verts(ob)
    up = v[v[:, 2] > 1.2]; q = up[:, :2]; ang = min(np.arange(0, 180, .5), key=lambda d: np.ptp(np.quantile(q @ np.array((math.cos(math.radians(d)), -math.sin(math.radians(d)))), (.03, .97)))); ob.data.transform(Matrix.Rotation(math.radians(ang), 4, 'Z')); v = verts(ob); up = v[v[:, 2] > 1.2]
    tall = up[up[:, 2] > up[:, 2].max() * .85]
    if tall[:, 1].mean() < (up[:, 1].min() + up[:, 1].max()) / 2: ob.data.transform(Matrix.Rotation(math.pi, 4, 'Z')); v = verts(ob); up = v[v[:, 2] > 1.2]
    k = 1.834 / np.ptp(np.quantile(up[:, 1], (.0005, .9995))); ob.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation((-np.median(up[:, 0]), -(up[:, 1].min() + up[:, 1].max()) / 2, 0)))
    c = centres(ob); wy = [(lambda q: (q.min() + q.max()) / 2)(c[(c[:, 2] > .05) & (c[:, 2] < .13) & (np.abs(c[:, 0]) < .06) & (c[:, 1] * s > .3)][:, 1]) for s in (1, -1)]; tyre = (np.abs(c[:, 0]) < .075) & (np.minimum(np.abs(c[:, 1] - wy[0]), np.abs(c[:, 1] - wy[1])) < .17); gone = (c[:, 2] < .014) | (c[:, 2] < .075) & ~tyre | (c[:, 1] < -.70) & (c[:, 2] > .44) & (c[:, 2] < .60) & (np.abs(c[:, 0]) < .12); bpy.data.objects.remove(split(ob, gone, 'road')); l = loose(ob); u, cnt = np.unique(l, return_counts=True); small = np.isin(l, u[cnt < 400]); bpy.data.objects.remove(split(ob, small, 'bits')); ob.data.transform(Matrix.Translation((0, 0, -.006))); v = verts(ob)
    low = v[v[:, 2] < .12]; f, r = low[low[:, 1] > .3], low[low[:, 1] < -.3]; F, R = [(float(np.median(q[:, 0])), float((q[:, 1].min() + q[:, 1].max()) / 2), .245) for q in (f, r)]; print('SCAN', np.round(v.min(0), 2), np.round(v.max(0), 2), F, R); m = keep_textures(ob.data.materials[0], 'scooter', 2048); ob.data.materials.clear(); ob.data.materials.append(m); c = centres(ob); clean_texture(ob, f'{RES}/Vehicles/Textures/scooter_diff.jpg', (np.abs(c[:, 0]) < .17) & (c[:, 1] > .3) & (c[:, 2] > .812) & (c[:, 2] < .872), (.70, .70, .68))
    def wheel(ob, c, r): q = centres(ob); return (np.abs(q[:, 0] - c[0]) < .055) & (np.hypot(q[:, 1] - c[1], q[:, 2] - c[2]) < .262) if c[1] > 0 else np.zeros(len(q), bool)
    return assemble('scooter', ob, F, R, .25, (26000, 0, 2600), None, wheel, ang=0, plate=(0, -.835, .535), eye=(0, -.25, 1.42), seat=(0, -.28, .765), rear=(0, -.58, .80), grip=(.30, .37, 1.02), peg=(.12, .16, .27), head=(0, .55, .85), tail=(0, -.85, .70))

def make_scooter_b():
    """Metal-bodied scooter ("Vespa", Stephane Agullo)."""
    ob, names = load('bf369977', keep=lambda o: o.name.split('_')[0] not in ('LANIERE', 'Rectangle001', 'Capsule001', 'Capsule002')); idx = {i for i, n in enumerate(names) if n == 'material'}; upright(ob, 1.72, False, idx); v = verts(ob); ob.data.transform(Matrix.Translation((0, 0, -v[:, 2].min())))
    c = centres(ob)
    rename(ob, names, {'chrome': 'chrome', 'GRIS_TEST': 'alloy', 'material': 'paint', 'material_5': 'steel', 'Material_57': 'black', 'Material_59': 'rubber', 'Material_71': 'rubber', 'Material_72': 'lamp', 'Material_84': 'plate', 'Material_85': 'lamp_red', 'Material_86': 'gauge'}); weld(ob, 2e-5); v = verts(ob); i = mats_of(ob); c = centres(ob); t = c[i == ob.data.materials.find('rubber')]
    F, R = [(float((q[:, 0].min() + q[:, 0].max()) / 2), float((q[:, 1].min() + q[:, 1].max()) / 2), float((q[:, 2].min() + q[:, 2].max()) / 2)) for q in (t[t[:, 1] > 0], t[t[:, 1] < 0])]; print('VESPA', np.round(v.min(0), 2), np.round(v.max(0), 2), F, R); y0 = float(c[i == ob.data.materials.find('lamp_red')][:, 1].min()); r = F[2] + .01
    def wheel(ob, c, r): return in_wheel(ob, c, r, .20)
    return assemble('scooter_b', ob, F, R, r, (24000, 9000, 6000), lambda c, m, lo, hi: (lo[:, 2] > .87) & (c[:, 1] > .1) | (lo[:, 1] > .42), wheel, turned=True, plate=(0, y0 + .012, .475), eye=(0, -.25, 1.42), seat=(0, -.26, .80), rear=(0, -.56, .81), grip=(.30, .33, 1.0), peg=(.13, .10, .30), head=(0, .45, .98), tail=(0, -.80, .55))
