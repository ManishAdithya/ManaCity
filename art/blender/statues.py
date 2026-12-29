"""Cast statues of the junctions, posed from the MIT-licensed Rocketbox people and turned into one sculpted surface.
blender -b --factory-startup -P art/blender/statues.py -- lady|leader|speaker|gandhi|thalli [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
exec(open(f'{HERE}/people.py').read().rsplit('reset(); globals()', 1)[0])
from mathutils import noise
MATS.update({'statue_gold': ((.62, .36, .07), .35, .5, {}), 'leaf': ((.05, .16, .02), 0, .7, {}), 'lm_red': ((.42, .07, .04), 0, .6, {}), 'lm_green': ((.05, .28, .13), 0, .6, {}), 'lm_white': ((.74, .73, .68), 0, .6, {}), 'lm_gold': ((.8, .52, .14), 1, .3, {}), 'statue_skin': ((.36, .19, .10), 0, .5, {}), 'flower': ((.75, .2, .03), 0, .8, {})})
OUT = f'{RES}/Props'

def cast(obs, name, voxel, tris, fold=None, height=None, paint='statue_gold'):
    """Joins the parts, closes them into one skin, carves the folds and reduces the triangles."""
    for o in obs: o.data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = obs[0]; ob.name = name; m = ob.modifiers.new('t', 'SOLIDIFY'); m.thickness = voxel * 1.6; m.offset = 0; apply(ob); m = ob.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; apply(ob)
    # only the outside: the inner skins of the thick cloth are never seen
    bm = bmesh.new(); bm.from_mesh(ob.data); left = set(bm.verts); best = []
    while left:
        st = [left.pop()]; isl = [st[0]]
        while st:
            for e in st.pop().link_edges:
                for v in e.verts:
                    if v in left: left.discard(v); st.append(v); isl.append(v)
        if len(isl) > len(best): best = isl
    keep = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in keep], context='VERTS')
    bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True); bm.normal_update()
    if fold:
        mv = [(v, v.normal * fold(v.co, v.normal)) for v in bm.verts]
        for v, d in mv: v.co += d
        bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=.4, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(ob.data); bm.free(); n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / n); apply(ob); shade(ob, 0); slot(ob, paint)
    lo = min(v.co.z for v in ob.data.vertices); hi = max(v.co.z for v in ob.data.vertices); k = height / (hi - lo); return ob, k, lo

def face(body, paint='statue_gold'):
    """Cuts the head off as its own part so the features stay sharp."""
    i = [k for k, m in enumerate(body.data.materials) if '_head' in m.name]; h = body.copy(); h.data = body.data.copy(); bpy.context.scene.collection.objects.link(h)
    for o, want in ((h, True), (body, False)):
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if (f.material_index in i) != want], context='FACES'); bm.to_mesh(o.data); bm.free()
    h.data.materials.clear(); slot(h, paint)
    for q in h.data.polygons: q.material_index = 0
    return h

def dark(body):
    """For every face of the head part: whether the photo texture shows hair there."""
    i = next(k for k, m in enumerate(body.data.materials) if '_head' in m.name); im = bpy.data.images.load(f'{RES}/People/Textures/{body.data.materials[i].name}_color.jpg'); w, h = im.size; px = np.array(im.pixels[:], 'f').reshape(h, w, 4)[:, :, :3].mean(2); uv = body.data.uv_layers.active.data; res = []
    for q in body.data.polygons:
        if q.material_index == i: u = [uv[l].uv for l in q.loop_indices]; x = sum(t.x for t in u) / len(u) % 1; y = sum(t.y for t in u) / len(u) % 1; res.append(px[int(y * (h - 1)), int(x * (w - 1))] < .2)
    return res

def out(root_name, obs, k, lo):
    for o in obs:
        for me in [o]: me.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation((0, 0, -lo)))
    root = node(root_name, obs); export(root, f'{OUT}/{root_name}.fbx')
    if PREV:
        for i, (cam, l) in enumerate([((-1.4, 6, 1.9), 60), ((3.4, 4.2, 1.6), 60), ((.5, 2.4, 2.3), 70)]): render(f'{PREV}/{root_name}_{i}.jpg', cam, (0, 0, 1.95 if i == 2 else 1.2), res=(560, 900), lens=l, hdri=HD, samples=24)

def lady():
    """Woman in a sari with its end over the head, right arm down with a garland, left forearm raised to the chest."""
    p = Person('Female_Adult_10')
    sh = p.head('R UpperArm'); p.ik('R UpperArm', 'R Forearm', 'R Hand', sh + Vector((.13, .06, -.52)), (.5, -1, 0))
    sl = p.head('L UpperArm'); p.ik('L UpperArm', 'L Forearm', 'L Hand', sl + Vector((.02, .30, -.13)), (-.45, -.4, -1))
    p.rx('Head', 3); hand = p.head('R Hand'); lh = p.head('L Finger1'); body = p.bake('body'); head = face(body)
    def fold(c, n):
        a = math.atan2(c.x, c.y); w = noise.noise(c * 3) * 1.2; low = max(0, min(1, (1.02 - c.z) / .15)) * max(0, min(1, (c.z - .06) / .05))
        skirt = .011 * math.sin(a * 17 + w * 2 + c.z * 1.5) * low * (1.25 if c.y > 0 else .8)
        up = max(0, min(1, (c.z - .95) / .1)) * max(0, min(1, (1.40 - c.z) / .06)); drape = .0085 * math.sin((c.z * 1.0 + c.x * .85 + w * .03) * 70) * up * (1 if abs(c.x) < .34 else .5)
        return (skirt + drape) * max(0, min(1, (min((c - lh).length, (c - hand).length) - .1) / .08))
    ob, k, lo = cast([body], 'lady', .007, 10000, fold, 2.45)
    top = Vector((hand.x + .02, hand.y + .05, hand.z + .1)); g = []
    for i in range(27):
        for s in (-1, 1):
            z = top.z - i * .029; x = top.x + s * (.022 + .004 * math.sin(i * .6)); g.append(ball('leaf', (x, top.y + .012 * (i % 2), z), (.019, .019, .019), seg=6))
    out('statue_lady', [ob, head, *g], k, lo)

def leader():
    """Stout man in an open double-breasted suit and round spectacles, right forefinger raised, left arm at his side, an orange garland round the neck."""
    p = Person('Business_Male_06')
    sh = p.head('R UpperArm'); p.ik('R UpperArm', 'R Forearm', 'R Hand', sh + Vector((.10, .20, -.02)), (.9, -.3, -1)); p.aim('R Hand', 'R Finger2', p.head('R Hand') + Vector((-.02, .05, 1)))
    for i in (2, 3, 4):
        for j, c in enumerate((62, 80, 50)): p.turn(f'R Finger{i}{j or ""}', Quaternion((p.head('R Finger1') - p.head('R Finger4')).normalized(), math.radians(c)))
    sl = p.head('L UpperArm'); p.ik('L UpperArm', 'L Forearm', 'L Hand', sl + Vector((-.10, -.02, -.52)), (-.3, -1, 0)); pel = p.head('Pelvis'); neck = p.head('Neck'); rh = p.head('R Finger1')
    body = p.bake('body'); hd = face(body); eye = max((v.co for v in hd.data.vertices), key=lambda c: c.y).copy()  # tip of the nose
    slot(hd, 'black')
    for q in hd.data.polygons:
        if q.center.z > eye.z + .098 or (q.center.y < eye.y - .125 and q.center.z > eye.z + .012): q.material_index = 1
    # the jacket: a sheet round the trunk that stays open in front
    def ring(z, rx, ry, y, gap): return [(rx * math.sin(a), y + ry * math.cos(a), z) for a in [gap + (2 * math.pi - 2 * gap) * k / 30 for k in range(31)]]
    j = loft('steel', [ring(pel.z + z, rx, ry, pel.y + y, g) for z, rx, ry, y, g in ((-.13, .212, .17, .012, .34), (-.03, .206, .168, .012, .27), (.07, .198, .163, .012, .22), (.17, .196, .162, .012, .2), (.27, .198, .162, .01, .26), (.36, .196, .15, .004, .42), (.43, .16, .12, -.01, .6))], closed=False, cap=False, sub=1)
    def fold(c, n):
        w = noise.noise(c * 5); leg = max(0, min(1, (pel.z - .16 - c.z) / .1)) * max(0, min(1, (c.z - .12) / .06)); r = .004 * math.sin(c.z * 30 + w * 6 + c.x * 9) * leg
        if abs(c.x) > .05 and n.y > .3 and pel.z + .16 < c.z < neck.z - .03:
            v = (c.z - pel.z - .16) / (neck.z - .03 - pel.z - .16); r += .009 if abs(c.x) < .06 + .085 * math.sin(math.pi * min(1, v * .75)) else 0
        return r
    ob, k, lo = cast([body, j], 'leader', .0065, 12000, fold, 1); parts = []
    for s in (-1, 1):
        for z in (.06, .15): x = s * .105; y = pel.y + .012 + .168 * math.sqrt(1 - (x / .2) ** 2); parts.append(ball('statue_gold', (x, y + .012, pel.z + z), (.011, .006, .011), seg=10))
    for s in (-1, 1): parts.append(torus('black', eye + Vector((s * .034, -.012, .034)), .024, .0035, 'Y', seg=18, rseg=6))
    parts.append(cyl('black', eye + Vector((-.011, -.006, .036)), eye + Vector((.011, -.006, .036)), .003, seg=6))
    for i in range(34):
        a = math.pi * (i / 33 * 1.7 - .35); x = .105 * math.cos(a); z = neck.z + .03 - .15 * max(0, math.sin(a)) - .02; hit, at, nr, _ = ob.ray_cast((x, 1, z), (0, -1, 0))
        if hit: parts.append(ball('flower', at + Vector((0, .014, 0)), (.018, .018, .018), seg=8))
    top = max(v.co.z for v in hd.data.vertices); k = 2.6 / (top - lo); out('statue_leader', [ob, hd, *parts], k, lo)

def spectacles(eye, m='black'): return [torus(m, eye + Vector((s * .034, -.012, .034)), .024, .0035, 'Y', seg=18, rseg=6) for s in (-1, 1)] + [cyl(m, eye + Vector((-.011, -.006, .036)), eye + Vector((.011, -.006, .036)), .003, seg=6)]
def oval(z, rx, ry, y=0, n=36): return [(rx * math.cos(a), y + ry * math.sin(a), z) for a in [2 * math.pi * k / n for k in range(n)]]

def speaker():
    """Man in a long shirt with one arm stretched out, for the statue at the market."""
    p = Person('Business_Male_06'); sh = p.head('R UpperArm'); p.ik('R UpperArm', 'R Forearm', 'R Hand', sh + Vector((.36, .36, .10)), (.4, -.3, -1)); p.aim('R Hand', 'R Finger2', p.head('R Hand') + Vector((.5, .6, .25)))
    sl = p.head('L UpperArm'); p.ik('L UpperArm', 'L Forearm', 'L Hand', sl + Vector((-.06, .20, -.42)), (-.7, -1, 0)); pel = p.head('Pelvis'); body = p.bake('body'); hd = face(body)
    j = loft('steel', [oval(pel.z + z, rx, ry, pel.y + y) for z, rx, ry, y in ((-.34, .235, .185, .012), (-.2, .222, .178, .012), (-.05, .206, .168, .012), (.08, .196, .16, .012), (.2, .194, .158, .01), (.3, .198, .155, .006), (.40, .19, .135, 0), (.46, .15, .11, -.01))], cap=False, sub=0)
    def fold(c, n):
        a = math.atan2(c.x, c.y); w = noise.noise(c * 4); low = max(0, min(1, (pel.z + .1 - c.z) / .2)) * max(0, min(1, (c.z - .12) / .06)); return .006 * math.sin(a * 9 + w * 5) * low + (.004 * math.sin((c.z + c.x * .5) * 40 + w * 6) if n.y > 0 and c.z > pel.z + .05 and abs(c.x) < .2 else 0)
    ob, k, lo = cast([body, j], 'speaker', .0065, 11000, fold, 1); top = max(v.co.z for v in hd.data.vertices); out('statue_speaker', [ob, hd], 2.7 / (top - lo), lo)

def gandhi():
    """Mahatma Gandhi seated cross-legged in a dhoti and a shawl, all white, with round spectacles."""
    p = Person('Male_Adult_11'); d = Vector((0, 0, .13)) - p.head('Pelvis'); p.arm.matrix_world = Matrix.Translation(d) @ p.arm.matrix_world; upd(); p.rx('Spine', -5); p.rx('Neck', -4)
    for s, k in (('L', -1), ('R', 1)):
        t = p.head(f'{s} Thigh'); f = Vector((-k * .16, .34 + (.09 if k > 0 else 0), .075)); p.ik(f'{s} Thigh', f'{s} Calf', f'{s} Foot', f, (k * 1.6, .5, .1)); p.aim(f'{s} Foot', f'{s} Toe0', p.head(f'{s} Foot') + Vector((-k * .12, .03, -.01)))
        p.ik(f'{s} UpperArm', f'{s} Forearm', f'{s} Hand', Vector((k * .10, .27, .24)), (k * .9, -.5, -.6)); p.aim(f'{s} Hand', f'{s} Finger2', p.head(f'{s} Hand') + Vector((-k * .10, .05, -.02)))
    neck = p.head('Neck'); body = p.bake('body'); hd = face(body, 'lm_white'); eye = max((v.co for v in hd.data.vertices), key=lambda c: c.y).copy()
    shawl = tube('steel', [(.20, .06, .10), (.17, .16, .26), (.05, .145, .42), (-.10, .09, .54), (-.15, -.02, neck.z - .02), (-.12, -.12, .50), (.02, -.15, .36), (.16, -.12, .18)], .085, seg=14, sub=8, flat=.32)
    lap = ball('steel', (0, .17, .04), (.35, .27, .08), seg=36)
    def fold(c, n):
        w = noise.noise(c * 4); low = max(0, min(1, (.2 - c.z) / .06)); up = max(0, min(1, (c.z - .22) / .06)) * (1 if c.z < neck.z else 0)
        return .0035 * math.sin((abs(c.x) * .9 + c.y) * 85 + w * 4) * low * max(0, n.z) + .0055 * math.sin((c.z * .8 + c.x * .7) * 75 + w * 5) * up * (1 if c.x < .16 - (neck.z - c.z) * .1 else .3)
    ob, k, lo = cast([body, shawl, lap], 'gandhi', .0065, 12000, fold, 1, 'lm_white'); top = max(v.co.z for v in hd.data.vertices); out('statue_gandhi', [ob, hd, *spectacles(eye)], 2.0 / (top - lo), lo)

def thalli():
    """Telangana Thalli: painted figure in a red sari and green blouse with a crown, corn in the right hand and a pot of flowers in the left."""
    p = Person('Female_Adult_03'); sh, sl = p.head('R UpperArm'), p.head('L UpperArm')
    p.ik('R UpperArm', 'R Forearm', 'R Hand', sh + Vector((.10, .20, -.10)), (.8, -.3, -1)); p.ik('L UpperArm', 'L Forearm', 'L Hand', sl + Vector((-.04, .24, -.10)), (-.8, -.3, -1)); p.aim('L Hand', 'L Finger2', p.head('L Hand') + Vector((.03, .1, .03))); p.aim('R Hand', 'R Finger2', p.head('R Hand') + Vector((-.03, .05, .1)))
    for i in (1, 2, 3, 4):
        for c in ('', '1', '2'): p.rx(f'R Finger{i}{c}', 40)
    joints = {n: p.head(n) for n in ('R Forearm', 'R Hand', 'L Forearm', 'L Hand', 'R UpperArm', 'L UpperArm', 'Pelvis', 'Neck', 'R Finger2', 'L Finger2')}; pel, neck = joints['Pelvis'], joints['Neck']; body = p.bake('body'); hair = dark(body); hd = face(body, 'statue_skin')
    i = [k for k, m in enumerate(body.data.materials)]; ob, k, lo = cast([body], 'thalli', .006, 7000, None, 1, 'statue_skin'); slot(ob, 'lm_green'); slot(ob, 'black'); front = max((v.co for v in hd.data.vertices), key=lambda c: c.y).y
    def seg(c, a, b): d = b - a; t = max(0, min(1, (c - a).dot(d) / d.length_squared)); return (c - a - d * t).length
    for q in ob.data.polygons:
        c = q.center; up = min(seg(c, joints[s + ' UpperArm'], joints[s + ' UpperArm'].lerp(joints[s + ' Forearm'], .72)) for s in 'LR'); lowr = min(seg(c, joints[s + ' UpperArm'].lerp(joints[s + ' Forearm'], .80), joints[s + ' Forearm']) for s in 'LR'); lowr = min(lowr, min(seg(c, joints[s + ' Forearm'], joints[s + ' Hand']) for s in 'LR'), min((c - joints[s + ' Finger2']).length for s in 'LR'))
        q.material_index = 1 if (pel.z + .22 < c.z < neck.z - .015 - .045 * (1 if c.y > 0 and abs(c.x) < .07 else 0) and up < lowr) or (abs(c.x) < .13 and pel.z + .22 < c.z < neck.z - .1) else 0
        if c.z > neck.z + .005 and (abs(c.x) > .056 or c.y < front - .15) and (abs(c.x) < .11): q.material_index = 2
    # the hair of the head part
    eye = max((v.co for v in hd.data.vertices), key=lambda c: c.y).copy(); slot(hd, 'black')
    for q in hd.data.polygons:
        if hair[q.index]: q.material_index = 1
    y = pel.y + .01; skirt = loft('lm_red', [oval(z, rx, ry, y + o) for z, rx, ry, o in ((lo + .012, .285, .262, .02), (lo + .02, .285, .262, .02), (lo + .035, .283, .26, .02), (lo + .25, .235, .215, .015), (lo + .55, .205, .185, .01), (pel.z - .06, .192, .165, 0), (pel.z + .08, .168, .138, 0), (pel.z + .16, .148, .118, 0))], cap=True, sub=2)
    sash = tube('lm_red', [(.15, y + .06, pel.z + .08), (.10, y + .13, pel.z + .2), (0, y + .165, pel.z + .33), (-.085, y + .115, neck.z - .08), (-.12, y + .02, neck.z - .005), (-.10, y - .11, neck.z - .10), (-.06, y - .15, pel.z + .2), (-.03, y - .17, pel.z - .1)], .105, seg=18, sub=8, flat=.13)
    def fold(c, n):
        a = math.atan2(c.x, c.y - y); w = noise.noise(c * 3); low = max(0, min(1, (pel.z + .1 - c.z) / .2)); return (.008 if c.y > y else .005) * math.sin(a * 24 + w * 2) * low + (.004 * math.sin((c.x * .8 - c.z * .55) * 110) if c.z > pel.z + .14 else 0)
    cloth, _, _ = cast([skirt, sash], 'sari', .0065, 9000, fold, 1, 'lm_red'); parts = [ob, hd, cloth]; top = max(v.co.z for v in hd.data.vertices)
    c = Vector((0, eye.y - .105, top)); parts += [cyl('lm_gold', c + Vector((0, 0, -.075)), c + Vector((0, 0, -.02)), .094, .105, seg=28), cyl('lm_gold', c + Vector((0, 0, -.02)), c + Vector((0, 0, .07)), .092, .062, seg=28), cyl('lm_gold', c + Vector((0, 0, .07)), c + Vector((0, 0, .15)), .066, .024, seg=24), ball('lm_gold', c + Vector((0, 0, .165)), (.022, .022, .026), seg=12)]
    for i in range(9): a = math.radians(-80 + i * 20); parts.append(ball('lm_red' if i % 2 else 'lm_gold', c + Vector((.103 * math.sin(a), .103 * math.cos(a), -.035)), (.012, .012, .02), seg=8))
    for rad, drop in ((.075, .06), (.10, .13)):
        for i in range(26):
            a = math.pi * i / 25; hit, at, nr, _ = ob.ray_cast((rad * math.cos(a), 1, neck.z + .005 - drop * math.sin(a)), (0, -1, 0))
            if hit: parts.append(ball('lm_gold', at + Vector((0, .006, 0)), (.009, .009, .009), seg=6))
    for s in 'LR':
        w = joints[s + ' Hand']; e = joints[s + ' Forearm']; d = (w - e).normalized()
        for t in (.03, .045, .06): o = torus('lm_gold', (0, 0, 0), .034, .005, 'X', seg=16, rseg=6); o.data.transform(Matrix.Translation(w - d * t) @ d.to_track_quat('X', 'Z').to_matrix().to_4x4()); parts.append(o)
    g = joints['R Finger2']; parts += [cyl('lm_green', g + Vector((0, .02, -.10)), g + Vector((0, .03, .10)), .012, seg=8), cyl('plate_yellow', g + Vector((0, .03, .10)), g + Vector((0, .045, .27)), .030, .014, seg=12), *[cyl('lm_green', g + Vector((s * .02, .03, .06)), g + Vector((s * .07, .04, .24)), .018, .002, seg=6) for s in (-1, 1)]]
    g = joints['L Finger2'] + Vector((0, .05, .02)); parts += [cyl('lm_gold', g, g + Vector((0, 0, .05)), .035, .085, seg=20), cyl('lm_gold', g + Vector((0, 0, .05)), g + Vector((0, 0, .11)), .085, .055, seg=20)] + [cyl(m, g + Vector((0, 0, .11 + i * .035)), g + Vector((0, 0, .145 + i * .035)), .088 - i * .019, .078 - i * .019, seg=16) for i, m in enumerate(('flower', 'lm_white', 'plate_yellow', 'flower'))]
    out('statue_thalli', parts, 2.75 / (top + .19 - lo), lo)

reset(); globals()[args[0]]()
