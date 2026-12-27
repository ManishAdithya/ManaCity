"""Shared modelling helpers. Author in metres: X right, Y forward, Z up, origin on the ground."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

# name: (rgb, metallic, roughness, extra). Unity maps materials by these names (Editor/ArtImport.cs).
MATS = {
 'paint': ((.55, .03, .03), .25, .28, {'coat': 1}), 'paint2': ((.8, .8, .78), .1, .3, {'coat': 1}),
 'auto_yellow': ((.80, .42, .02), 0, .38, {'coat': .5}), 'auto_green': ((.02, .22, .08), 0, .4, {'coat': .5}), 'canvas': ((.018, .018, .02), 0, .82, {}),
 'black': ((.012, .012, .013), 0, .5, {}), 'gap': ((.002, .002, .002), 0, .9, {}), 'rubber': ((.014, .014, .014), 0, .88, {}), 'grip': ((.02, .02, .02), 0, .75, {}),
 'chrome': ((.86, .86, .87), 1, .08, {}), 'steel': ((.42, .42, .43), 1, .36, {}), 'alloy': ((.5, .5, .52), 1, .3, {}), 'engine': ((.2, .2, .205), .9, .48, {}),
 'glass': ((.015, .02, .022), 0, .04, {'alpha': .72}), 'mirror': ((.95, .95, .95), 1, .02, {}), 'seat': ((.022, .02, .02), 0, .58, {}),
 'interior': ((.035, .033, .032), 0, .8, {}), 'lamp': ((.92, .93, .95), .1, .08, {}), 'lamp_red': ((.45, .01, .01), 0, .15, {}), 'lamp_amber': ((.85, .26, .02), 0, .18, {}),
 'water_can': ((.12, .38, .62), 0, .2, {}), 'paint_yellow': ((.7, .4, .02), 0, .5, {}), 'plate_white': ((.8, .8, .78), 0, .5, {}), 'plate_yellow': ((.82, .58, .03), 0, .5, {}), 'wood': ((.23, .11, .05), 0, .7, {}), 'cargo': ((.35, .1, .03), 0, .6, {}),
 'gauge': ((.9, .9, .86), 0, .4, {}), 'needle': ((.8, .03, .01), 0, .4, {}), 'skin': ((.24, .115, .062), 0, .55, {}), 'sleeve': ((.62, .68, .76), 0, .85, {}), 'red': ((.5, .015, .015), 0, .4, {}),
}

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name):
    m = bpy.data.materials.get(name)
    if m: return m
    rgb, metal, rough, ex = MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*rgb, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    if ex.get('coat'): b.inputs['Coat Weight'].default_value = ex['coat']; b.inputs['Coat Roughness'].default_value = .05
    if 'alpha' in ex: b.inputs['Alpha'].default_value = ex['alpha']
    m.diffuse_color = (*rgb, 1)
    return m

def slot(ob, name):
    m = mat(name); i = ob.data.materials.find(name)
    if i < 0: ob.data.materials.append(m); i = len(ob.data.materials) - 1
    return i

def from_bm(bm, name, smooth=35):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    shade(ob, smooth); return ob

def shade(ob, angle=35):
    ob.data.shade_smooth()
    if angle: ob.data.set_sharp_from_angle(angle=math.radians(angle))

def apply(ob):
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); ob.modifiers.clear(); ob.data = me; return ob

def box(m, size, loc, bevel=.01, rot=(0, 0, 0), seg=2, taper=None):
    """taper=(tx,ty): scale of the top face."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        if taper and v.co.z > 0: v.co.x *= taper[0]; v.co.y *= taper[1]
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * .49), segments=seg, affect='EDGES', profile=.5)
    ob = from_bm(bm, 'box', 40); slot(ob, m); ob.data.transform(Matrix.Translation(loc) @ euler(rot)); return ob

def euler(r):
    from mathutils import Euler
    return Euler([math.radians(a) for a in r]).to_matrix().to_4x4()

def cyl(m, a, b, r, r2=None, seg=20, bevel=0, cap=True):
    a, b = Vector(a), Vector(b); d = b - a; bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=d.length)
    if bevel: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6 and len(e.link_faces) == 2], offset=bevel, segments=2, affect='EDGES')
    ob = from_bm(bm, 'cyl', 40); slot(ob, m)
    ob.data.transform(Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); return ob

def ball(m, loc, size, rot=(0, 0, 0), seg=24, sq=1.0):
    """Ellipsoid; sq<1 makes it boxier."""
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1)
    for v in bm.verts: v.co = Vector([math.copysign(abs(c) ** sq, c) * s for c, s in zip(v.co, size)])
    ob = from_bm(bm, 'ball', 0); slot(ob, m); ob.data.transform(Matrix.Translation(loc) @ euler(rot)); return ob

def smooth_path(pts, sub=6):
    pts = [Vector(p) for p in pts]
    if len(pts) < 3 or sub < 2: return pts
    out = []
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for k in range(sub):
            t = k / sub
            out.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    return out + [pts[-1]]

def tube(m, pts, r, seg=10, sub=6, flat=1.0, cap=True):
    """Round tube through points. r is a number or one radius per point. flat squashes the section's second axis."""
    path = smooth_path(pts, sub); n = len(path)
    rs = [r] * n if not hasattr(r, '__len__') else [r[min(int(i / (n - 1) * (len(r) - 1)), len(r) - 2)] * (1 - (i / (n - 1) * (len(r) - 1)) % 1 if i < n - 1 else 0) + r[min(int(i / (n - 1) * (len(r) - 1)) + 1, len(r) - 1)] * ((i / (n - 1) * (len(r) - 1)) % 1 if i < n - 1 else 1) for i in range(n)]
    bm = bmesh.new(); rings = []; up = None
    for i, p in enumerate(path):
        d = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        if up is None: up = d.orthogonal().normalized() if abs(d.z) > .95 else (Vector((0, 0, 1)) - d * d.z).normalized()
        up = (up - d * up.dot(d)).normalized(); side = d.cross(up)
        rings.append([bm.verts.new(p + (side * math.cos(a) + up * math.sin(a) * flat) * rs[i]) for a in [2 * math.pi * k / seg for k in range(seg)]])
    for a, b in zip(rings, rings[1:]):
        for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if cap: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = from_bm(bm, 'tube', 50); slot(ob, m); return ob

def loft(m, sections, closed=True, sub=2, cap=True, smooth=40, sharp=None):
    """sections: equal-length lists of points. closed joins the last point to the first."""
    bm = bmesh.new(); rings = [[bm.verts.new(p) for p in s] for s in sections]; n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for k in range(n if closed else n - 1): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    if cap and closed: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = from_bm(bm, 'loft', smooth); slot(ob, m)
    if sub: md = ob.modifiers.new('s', 'SUBSURF'); md.levels = md.render_levels = sub; apply(ob); shade(ob, smooth)
    return ob

def solid(ob, t):
    md = ob.modifiers.new('t', 'SOLIDIFY'); md.thickness = t; md.offset = 0; apply(ob); shade(ob); return ob

def torus(m, loc, R, r, axis='X', seg=36, rseg=10, squash=1.0):
    bm = bmesh.new(); rings = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        rings.append([bm.verts.new((r * squash * math.sin(b), (R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a))) for b in [2 * math.pi * k / rseg for k in range(rseg)]])
    for i in range(seg):
        a, b = rings[i], rings[(i + 1) % seg]
        for k in range(rseg): bm.faces.new((a[k], a[(k + 1) % rseg], b[(k + 1) % rseg], b[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = from_bm(bm, 'torus', 0); slot(ob, m)
    M = {'X': Matrix(), 'Y': Matrix.Rotation(math.pi / 2, 4, 'Z'), 'Z': Matrix.Rotation(math.pi / 2, 4, 'Y')}[axis]
    ob.data.transform(Matrix.Translation(loc) @ M); return ob

def paint_region(ob, m, lo, hi, test=None):
    """Cuts the surface along an axis-aligned box and paints the faces inside it."""
    idx = slot(ob, m); bm = bmesh.new(); bm.from_mesh(ob.data)
    for ax in range(3):
        for lim, s in ((lo[ax], 1), (hi[ax], 1)):
            if lim is None: continue
            no = Vector((0, 0, 0)); no[ax] = 1; co = Vector((0, 0, 0)); co[ax] = lim
            near = [f for f in bm.faces if all((lo[k] is None or max(v.co[k] for v in f.verts) > lo[k] - .02) and (hi[k] is None or min(v.co[k] for v in f.verts) < hi[k] + .02) for k in range(3))]
            geom = set(near); [geom.update(f.edges) for f in near]; [geom.update(f.verts) for f in near]
            bmesh.ops.bisect_plane(bm, geom=list(geom), dist=1e-5, plane_co=co, plane_no=no)
    for f in bm.faces:
        c = f.calc_center_median()
        if all((lo[k] is None or c[k] > lo[k]) and (hi[k] is None or c[k] < hi[k]) for k in range(3)) and (not test or test(c, f.normal)): f.material_index = idx
    bm.to_mesh(ob.data); bm.free(); shade(ob)

def cut(ob, cutter, m='gap'):
    slot(ob, m); slot(cutter, m)
    md = ob.modifiers.new('b', 'BOOLEAN'); md.operation = 'DIFFERENCE'; md.solver = 'EXACT'; md.object = cutter; md.material_mode = 'TRANSFER'
    apply(ob); bpy.data.objects.remove(cutter); shade(ob); return ob

def move(ob, d): ob.data.transform(Matrix.Translation(d)); return ob
def mirror_x(ob):
    c = ob.copy(); c.data = ob.data.copy(); bpy.context.scene.collection.objects.link(c); c.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); c.data.flip_normals(); return c
def both(ob): return [both(o) for o in ob] if isinstance(ob, (list, tuple)) else [ob, mirror_x(ob)]

def flat(items):
    for i in items:
        if isinstance(i, (list, tuple)): yield from flat(i)
        elif i is not None: yield i

def node(name, items, pivot=(0, 0, 0), parent=None):
    """Joins meshes into one object called name whose origin is pivot."""
    obs = list(flat(items)); bm = bmesh.new(); names = []
    out = bpy.data.objects.new(name, bpy.data.meshes.new(name)); bpy.context.scene.collection.objects.link(out)
    for o in obs:
        remap = {i: slot(out, s.name) for i, s in enumerate(o.data.materials)}
        me = o.data.copy()
        for p in me.polygons: p.material_index = remap.get(p.material_index, 0)
        bm.from_mesh(me); bpy.data.meshes.remove(me); bpy.data.objects.remove(o)
    bm.to_mesh(out.data); bm.free(); out.data.transform(Matrix.Translation(-Vector(pivot))); out.location = pivot
    if parent: out.parent = parent; out.location = Vector(pivot) - world_pivot(parent)
    return out

def world_pivot(o):
    v = Vector(o.location)
    while o.parent: o = o.parent; v += o.location
    return v

def empty(name, loc, parent, rot=(0, 0, 0)):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e); e.parent = parent; e.location = Vector(loc) - world_pivot(parent)
    e.rotation_euler = [math.radians(a) for a in rot]; return e

def wheel(r, w, style='alloy', hub=.62, spokes=5, side=1):
    """Wheel at the origin, axle along X, outer face towards side."""
    parts = [torus('rubber', (0, 0, 0), r - w * (.42 if w < .14 else .3), w * (.42 if w < .14 else .3), squash=1.12 if w < .14 else 1.6, seg=40, rseg=12)]
    R = r - w * (.72 if w < .14 else .52)
    if style == 'wire':
        parts += [torus('chrome', (0, 0, 0), R, .012, squash=2.2, seg=40, rseg=8), cyl('steel', (-.06, 0, 0), (.06, 0, 0), .035, bevel=.006)]
        for k in range(28):
            a = 2 * math.pi * k / 28; b = a + (.35 if k % 2 else -.35); s = .035 if k % 4 < 2 else -.035
            parts.append(cyl('chrome', (s, .03 * math.cos(b), .03 * math.sin(b)), (0, R * math.cos(a), R * math.sin(a)), .0022, seg=5, cap=False))
    else:
        d = w * .32 * side
        parts += [cyl('alloy' if style == 'alloy' else 'steel', (-w * .42, 0, 0), (w * .42, 0, 0), R + .012, seg=36, cap=False), None if w < .14 else cyl('gap', (d - .06 * side, 0, 0), (d - .05 * side, 0, 0), R, seg=36), cyl('steel', (0, 0, 0), (d + .012 * side, 0, 0), .05 if r > .25 else .035, bevel=.006)]
        if style == 'alloy':
            for k in range(spokes):
                b = box('alloy', (.028, R * .3, R * .96), (0, 0, R * .5), .008, taper=(1, .62)); b.data.transform(Matrix.Translation((d - .012 * side, 0, 0)) @ Matrix.Rotation(2 * math.pi * k / spokes, 4, 'X')); parts.append(b)
        else:
            parts.append(cyl('steel', (d - .045 * side, 0, 0), (d, 0, 0), R, R * .5 if side > 0 else R * .5, seg=30))
            for k in range(8):
                a = 2 * math.pi * k / 8; parts.append(cyl('gap', (d - .02 * side, math.cos(a) * R * .7, math.sin(a) * R * .7), (d - .012 * side, math.cos(a) * R * .7, math.sin(a) * R * .7), R * .09, seg=10))
    return parts

def put_wheel(name, loc, root, **k):
    parts = [move(p, loc) for p in flat(wheel(**k))]; return node(name, parts, loc, root)

def dial_uv(o, r, up=1, c=(0, 0, 0)):
    """Flat texture projection for an instrument face of radius r; up is the local axis (1 = y, 2 = z) that points to 12 o'clock."""
    l = o.data.uv_layers.new(name='UVMap').data
    for k in o.data.loops: v = o.data.vertices[k.vertex_index].co; l[k.index].uv = (.5 + (v.x - c[0]) / (2 * r), .5 + (v[up] - c[up]) / (2 * r))
    return o

def parked(root, name, tris):
    """One light mesh for kerbside copies: a whole vehicle joined, thinned and limited to six materials."""
    same = {**dict.fromkeys(('engine', 'steel', 'alloy', 'needle'), 'steel'), **dict.fromkeys(('grip', 'gap', 'canvas', 'interior', 'seat', 'black', 'rubber'), 'black'), 'mirror': 'chrome', 'gauge': 'chrome', 'plate_white': 'lamp', 'paint2': 'paint', 'red': 'lamp_red', 'lamp_amber': 'lamp_red', 'glass': 'chrome'}
    obs = [o for o in bpy.data.objects if o.type == 'MESH']; bpy.context.view_layer.update()
    for o in obs: o.data.transform(o.matrix_world); [o.material_slots.__getitem__(i).__setattr__('material', mat(same.get(s.name, s.name))) for i, s in enumerate(o.material_slots)]
    for o in obs: o.parent = None; o.matrix_world = Matrix()
    out = node(name, obs); m = out.modifiers.new('d', 'DECIMATE'); m.ratio = tris / sum(len(p.vertices) - 2 for p in out.data.polygons); apply(out); return out

def export(root, path):
    """Nested models are turned to Unity's axes here, because the exporter's own baking misplaces grandchildren. Every part ends up with clean local axes."""
    nested = bool(root.children)
    os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.object.select_all(action='DESELECT')
    def sel(o): o.select_set(True); [sel(c) for c in o.children]
    sel(root)
    if nested:
        R = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))
        def turn(o):
            if o.type == 'MESH': o.data.transform(R.to_4x4())
            o.rotation_mode = 'QUATERNION'; q = (R @ o.rotation_euler.to_matrix() @ R.transposed()).to_quaternion(); o.location = R @ o.location; o.rotation_quaternion = q; [turn(c) for c in o.children]
        turn(root); bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='Z', axis_up='Y', use_space_transform=not nested, bake_space_transform=not nested, apply_scale_options='FBX_SCALE_ALL', object_types={'MESH', 'EMPTY'}, mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False, bake_anim=False)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH' and o.select_get())
    print(f'EXPORT {os.path.basename(path)} tris={tris} mats={len({s.name for o in bpy.data.objects if o.type == "MESH" and o.select_get() for s in o.data.materials})}')

def render(path, cam, target, res=(960, 540), lens=45, hdri=None, samples=24, hide=()):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'OPTIX'
    sc.cycles.device = 'GPU'; sc.render.resolution_x, sc.render.resolution_y = res; sc.view_settings.view_transform = 'AgX'
    if not sc.world:
        sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; nt = sc.world.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
        if hdri: t = nt.nodes.new('ShaderNodeTexEnvironment'); t.image = bpy.data.images.load(hdri); nt.links.new(t.outputs[0], bg.inputs[0])
        g = box('gap', (200, 200, .02), (0, 0, -.011), 0); g.name = 'ground'; gm = bpy.data.materials.new('g'); gm.use_nodes = True; b = next(n for n in gm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.09, .09, .09, 1); b.inputs['Roughness'].default_value = .5; g.data.materials[0] = gm
    c = bpy.data.objects.get('cam')
    if not c: c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c
    c.data.lens = lens; c.data.clip_start = .02; c.location = cam; c.rotation_euler = (Vector(target) - Vector(cam)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = path; sc.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
