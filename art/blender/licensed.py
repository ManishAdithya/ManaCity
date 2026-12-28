"""Turns CC-BY models (art/licensed.json) into game vehicles with the same part names as the ones modelled here.
blender -b --factory-startup -P art/blender/licensed.py -- <id,...|all> [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np; from lib import *
ROOT = os.path.abspath(os.path.join(HERE, '../..')); SRC = os.path.join(ROOT, 'art/source/licensed'); RES = os.path.join(ROOT, 'Game/Assets/Resources')
for n, c in {'tint': ((.012, .013, .015), 0, .06, {}), 'bike_paint': ((.015, .07, .33), .4, .3, {'coat': 1}), 'gauge_speed': ((.05, .05, .05), 0, .4, {}), 'gauge_rpm': ((.05, .05, .05), 0, .4, {}), 'headlining': ((.3, .29, .27), 0, .9, {})}.items(): MATS.setdefault(n, c)

# glb: file; long: real length in metres; flip: turn round after lining up; m: source material -> ours ('' = leave out, '=x' = keep its textures as material x); tris: budget
def red_tail(y):
    def f(ob):
        i, r = ob.data.materials.find('lamp'), slot(ob, 'lamp_red')
        for p in ob.data.polygons:
            if p.material_index == i and p.center.y < y: p.material_index = r
    return f
def bed():
    p = [box('paint', (1.56, 2.02, .05), (0, -.87, .74), .008), box('paint', (1.56, .04, .62), (0, .13, 1.03), .008), box('paint', (1.56, .035, .36), (0, -1.88, .93), .008)] + both(box('paint', (.035, 2.02, .36), (.775, -.87, .93), .008))
    p += [both(box('paint', (.03, .05, .38), (.80, y, .92), .006)) for y in (-1.8, -1.2, -.6, 0)] + [box('black', (1.5, .05, .1), (0, -1.86, .5), .01), both(box('lamp_red', (.16, .03, .1), (.66, -1.895, .52), .01)), both(box('lamp_amber', (.07, .03, .1), (.53, -1.895, .52), .01)), box('steel', (1.5, .05, .05), (0, .14, 1.5), .01), both(box('steel', (.05, .05, .5), (.74, .14, 1.27), .01))]
    p += [box('cargo', (.55, .5, .42), (-.38, -.35, .98), .01), box('cargo', (.5, .6, .36), (.3, -.5, .95), .01), box('canvas', (.7, .7, .5), (.1, -1.25, 1.0), .12)]
    return list(flat(p))
def clear_lamps(ob):
    """Drops the dark cover glass over the lamps so that the lamps themselves show."""
    i = ob.data.materials.find('tint'); c = centres(ob); L = np.abs(c[:, 1]).max(); z0 = c[:, 2].min(); kill = (mats_of(ob) == i) & (c[:, 2] < z0 + 1.02) & (np.abs(c[:, 1]) > L * .68)
    if kill.any(): bpy.data.objects.remove(split(ob, kill, 'junk'))
def rims(share):
    """The model has tyre and rim in one material: what lies well inside the tyre becomes the rim."""
    def f(ob):
        clear_lamps(ob); w = wheels_of(ob); r = slot(ob, 'alloy'); i = {ob.data.materials.find(x) for x in ('rubber', 'black')}
        for p in ob.data.polygons:
            if p.material_index in i and any(math.hypot(p.center.y - c.y, p.center.z - c.z) < R * share and abs(p.center.x) > abs(c.x) - .03 for _, c, R, _ in w): p.material_index = r
    return f
def roundels(ob):
    """The model has one material for everything: the four round pieces near the ground are its wheels."""
    clear_lamps(ob); _, k = np.unique(loose(ob), return_inverse=True); k = k.ravel(); c = centres(ob); n = k.max() + 1; lo = np.full((n, 3), 9e9); hi = -lo; np.minimum.at(lo, k, c); np.maximum.at(hi, k, c); d = hi - lo; z0 = c[:, 2].min()
    good = (np.abs(d[:, 1] - d[:, 2]) < .06) & (d[:, 1] > .2) & (d[:, 1] < .75) & (d[:, 0] < .35) & (hi[:, 2] < z0 + .8) & (np.abs(lo[:, 0] + hi[:, 0]) > .8); r = slot(ob, 'rubber'); print('NOTE wheel pieces', int(good.sum()), np.round(d[good], 2).tolist())
    for i in np.nonzero(good[k])[0]: ob.data.polygons[int(i)].material_index = r

V = {
 'suv_c': dict(prep=rims(.66), glb='2866efdf', long=4.32, flip=1, pf=.62, pr=.92, tris=20000, m={'dust_body': 'paint', 'dust_bottom': 'black', 'dust_glass': 'tint', 'dust_glass_rim': 'black', 'dust_headlights': '=suvc_lights', 'dust_void': 'gap', 'WX220_tier_1t': 'rubber'}),
 'sedan_b': dict(prep=rims(.68), glb='7fd6e157', long=4.42, flip=1, pf=.42, pr=.68, tris=20000, m={'07_-_Default': 'black', 'solar_body': 'paint', 'solar_bottom': 'black', 'solar_glass': 'tint', 'solar_glass_rim': 'black', 'solar_headlights': '=sedanb_lights', 'solar_tier': 'rubber', 'solar_void': 'gap'}),
 'hatchback_c': dict(prep=roundels, skin='hatch', whole=1, glb='055ff8a2', long=3.95, flip=1, pf=.42, pr=.76, tris=20000, m={'MODERNHATCH_body': '=hatch', 'MODERNHATCH_INTERIOR': '', 'GLASS': 'tint'}),
 'hatchback': dict(glb='e6a63979', long=3.6, flip=1, tris=30000, m={'Material.001': 'paint', 'Material.002': 'black', 'Material.003': 'black', 'Material.004': 'steel', 'Material.005': '', 'Material.006': 'paint', 'Material.007': '', 'Material.008': '', 'Material.009': '', 'Material.010': 'lamp', 'Material.011': 'lamp_red', 'Material.012': 'steel', 'Material.013': 'rubber', 'Material.014': 'tint', 'Material.015': 'paint', 'Material.016': 'paint', 'Material.017': 'paint', 'Material': '', 'material_0': 'paint'}),
 'hatchback_b': dict(glb='5c0007c0', long=3.37, flip=1, tris=36000, m={'08_-_Default': '', '10_-_Default': 'lamp_amber', '13_-_Default': 'black', 'Black': 'black', 'Chrome': 'chrome', 'Gray': 'interior', 'Lights': 'lamp', 'material': 'lamp_red', 'Material_326': 'tint', 'mirror': 'chrome', 'Rims': 'steel', 'Rims_Gray': 'steel', 'S_Boya': 'paint', 'Signal': 'lamp_amber', 'Stop': 'lamp_red', 'Tires': 'rubber', 'Zemin': ''}),
 'sedan': dict(glb='d0ef6528', long=4.2, flip=1, tris=42000, m={'bottom': 'gap', 'brake_disk': 'steel', 'disc': 'alloy', 'glass_low': 'glass', 'glass_trim_low': 'black', 'interior_low': 'interior', 'metal_low': 'steel', 'mirror_low': 'chrome', 'number_plate_low': '', 'paint_low': 'paint', 'plastic_lights_low': 'black', 'plastic_low': 'black', 'plastic_trans_low': '=sedan_lights', 'plastic_trans_refl_low': 'lamp', 'rubber_low': 'black', 'tyre': 'rubber'}),
 'suv': dict(turn=1, glb='4905188a', fix=red_tail(-1.2), ang=70, pr=.95, long=4.45, flip=0, tris=34000, m={'aluminum': 'alloy', 'backlight': 'lamp_red', 'black': 'black', 'body_mat': 'paint', 'dark': 'gap', 'glass_mat': 'tint', 'Material.001': 'lamp', **{f'Material.00{i}': 'rubber' for i in range(2, 6)}, **{f'Material.00{i}': 'alloy' for i in range(6, 10)}, 'Material.010': 'plate_white', 'rough_plasitc_mat': 'black'}),
 'suv_b': dict(glb='7674a3bd', long=4.48, flip=1, tris=32000, m={'back_blinkers': 'lamp_amber', 'black_plastic': 'black', 'blinker_lamps': 'lamp_amber', 'brakelights_red': 'lamp_red', 'brakes': 'steel', 'chrome': 'chrome', 'front_lamps': 'lamp', 'glass': 'glass', 'interior': 'interior', 'metal': 'alloy', 'metal_dark': 'steel', 'mirror_left': 'chrome', 'mirror_right': 'chrome', 'panel': 'interior', 'rearlights_white': 'lamp', 'sits_leather': 'seat', 'varnish': 'paint', 'wheel_rubber': 'rubber'}),
 'truck_b': dict(whole=1, extra=bed, pr=.62, pf=.5, glb='b0b19560', tyres=('Object_38', 'Object_39', 'Object_40', 'Object_41'), long=3.8, flip=0, tris=30000, m={**{f'mat{i}': 'steel' for i in range(0, 80)}, 'mat10': '', **{f'mat{i}': 'black' for i in (1, 12, 13, 2, 34, 35, 70)}, 'Custom': '', 'Glass': 'glass', 'Paint': 'paint', 'Paint_1': 'black', 'Paint_2': 'gap'}),
 'bus_b': dict(glb='e36f7c64', pr=.9, pf=.75, tyres=('Object_8', 'Object_9'), long=7.6, flip=0, tris=34000, m={'Black': 'black', 'Black.001': 'black', 'Grey': 'school_yellow', 'Grey.001': 'interior', 'Grey.002': 'school_yellow', 'M_Glass': 'glass', 'Material': 'steel', 'material': 'lamp_red', 'Metall': 'steel', 'None': 'lamp', 'red.001': 'black', 'red.002': 'lamp_amber', 'wight': 'lamp'}),
}
MATS['school_yellow'] = ((.80, .40, .02), 0, .4, {'coat': .5})

def load(glb, keep=lambda o: True, tyres=()):
    """One welded mesh in source units with source material slots."""
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{SRC}/{glb}.glb'); bpy.context.view_layer.update(); bm = bmesh.new(); names = []
    out = bpy.data.objects.new('src', bpy.data.meshes.new('src')); bpy.context.scene.collection.objects.link(out)
    for o in [o for o in bpy.data.objects if o not in old and o.type == 'MESH' and o is not out and o.name != 'Icosphere' and keep(o)]:
        me = o.data.copy(); me.transform(o.matrix_world); remap = []
        for m in o.data.materials:
            n = 'TYRE' if o.name in tyres else m.name if m else 'none'
            if n not in names: names.append(n); out.data.materials.append(m)
            remap.append(names.index(n))
        idx = np.empty(len(me.polygons), 'i'); me.polygons.foreach_get('material_index', idx); me.polygons.foreach_set('material_index', np.array(remap or [0], 'i')[np.minimum(idx, max(len(remap) - 1, 0))]); bm.from_mesh(me); bpy.data.meshes.remove(me)
    bm.to_mesh(out.data); bm.free()
    for o in [o for o in bpy.data.objects if o is not out and o not in old]: bpy.data.objects.remove(o)
    return out, names

def verts(ob): a = np.empty(len(ob.data.vertices) * 3, 'f'); ob.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)

def upright(ob, long, flip, body):
    """Lines the longest side up with Y, scales to the real length, stands it on z = 0."""
    v = verts(ob); use = np.zeros(len(v), bool)
    for p in ob.data.polygons:
        if p.material_index in body: use[list(p.vertices)] = True
    q = v[use][:, :2]; q = q[::max(1, len(q) // 20000)]; best = min(np.arange(0, 180, .5), key=lambda a: (lambda r: np.ptp(r[:, 0]))(q @ np.array([[math.cos(math.radians(a)), math.sin(math.radians(a))], [-math.sin(math.radians(a)), math.cos(math.radians(a))]])))
    R = Matrix.Rotation(math.radians(best) + (math.pi if flip else 0), 4, 'Z'); ob.data.transform(R); w = verts(ob)[use]; lo, hi = w.min(0), w.max(0); k = long / (hi[1] - lo[1]); ob.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, 0)))

def split(ob, faces, name):
    """Moves the given face mask into a new object."""
    new = ob.copy(); new.data = ob.data.copy(); new.name = name; bpy.context.scene.collection.objects.link(new)
    for o, m in ((ob, faces), (new, ~faces)):
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.nonzero(m)[0]], context='FACES'); bm.to_mesh(o.data); bm.free()
    return new

def weld(ob, d=3e-4):
    """Joins vertices split at seams (fast, whole mesh at once) and drops imported normals."""
    me = ob.data; v = verts(ob); u, inv = np.unique(np.round(v / d).astype('i8'), axis=0, return_inverse=True); inv = inv.ravel(); first = np.zeros(len(u), 'i'); first[inv] = np.arange(len(v)); n = len(me.loops); np_ = len(me.polygons)
    lv = np.empty(n, 'i'); me.loops.foreach_get('vertex_index', lv); ls = np.empty(np_, 'i'); me.polygons.foreach_get('loop_start', ls); mi = mats_of(ob); uv = None
    if me.uv_layers: uv = np.empty(n * 2, 'f'); me.uv_layers[0].data.foreach_get('uv', uv)
    new = bpy.data.meshes.new(me.name); new.vertices.add(len(u)); new.vertices.foreach_set('co', v[first].ravel()); new.loops.add(n); new.loops.foreach_set('vertex_index', inv[lv].astype('i')); new.polygons.add(np_); new.polygons.foreach_set('loop_start', ls)
    for m in me.materials: new.materials.append(m)
    new.polygons.foreach_set('material_index', mi)
    if uv is not None: new.uv_layers.new(name='UVMap').data.foreach_set('uv', uv)
    new.update(calc_edges=True); new.validate(); ob.data = new; bpy.data.meshes.remove(me)

def thin(ob, tris):
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if n > tris: m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = tris / n; apply(ob)

SHARE = {'paint': 3, 'school_yellow': 3, 'bike_paint': 3, 'glass': 1.5, 'tint': 1.5, 'lamp': 1.2, 'lamp_red': 1.2, 'rubber': .5, 'interior': .5, 'gap': .4}
def thin_each(ob, tris):
    """Thins every material separately so that heavy tyres cannot eat the body's share."""
    idx = mats_of(ob); names = [m.name for m in ob.data.materials]; lt = np.empty(len(idx), 'i'); ob.data.polygons.foreach_get('loop_total', lt); have = np.array([(lt[idx == i] - 2).sum() for i in range(len(names))], 'f'); w = np.array([SHARE.get(n, 1) for n in names]) * np.sqrt(have)
    want = np.zeros(len(have)); free = np.ones(len(have), bool)
    for _ in range(6): # whoever needs less than the share gives the rest back
        share = np.where(free, w / max(w[free].sum(), 1e-6) * (tris - want[~free].sum()), 0); done = free & (have <= share); want[free] = share[free]; want[done] = have[done]; free &= ~done
        if not done.any() or not free.any(): break
    if have.sum() <= tris: return ob
    parts = []
    for i in range(len(names)):
        idx = mats_of(ob); m = idx == i
        if not m.any(): continue
        if m.all(): parts.append(ob); break
        p = split(ob, m, 'm%d' % i); parts.append(p)
    for p in parts: i = mats_of(p)[0]; thin(p, max(12, int(want[i])))
    name = ob.name
    if ob not in parts: bpy.data.objects.remove(ob)
    return node(name, parts)

def unbadge(ob):
    """Removes maker's emblems: small raised pieces on the centre line at either end."""
    _, l = np.unique(loose(ob), return_inverse=True); l = l.ravel(); c = centres(ob); n = l.max() + 1; lo = np.full((n, 3), 9e9); hi = -lo; np.minimum.at(lo, l, c); np.maximum.at(hi, l, c); cnt = np.bincount(l); s = hi - lo; m = (lo + hi) / 2; y0, y1 = c[:, 1].min(), c[:, 1].max()
    bad = (cnt > 12) & (np.abs(m[:, 0]) < .32) & ((m[:, 1] > y1 - .5) | (m[:, 1] < y0 + .5)) & (lo[:, 2] > .45) & (s[:, 0] < .2) & (s[:, 2] > .02) & (s[:, 2] < .16) & (s[:, 1] < .09); kill = bad[l]
    if kill.any(): j = split(ob, kill, 'junk'); bpy.data.objects.remove(j)

def plates(root, rows):
    """Number plates laid on the body: (y direction, height)."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(root.data); t = BVHTree.FromBMesh(bm); out = []
    for d, z in rows:
        ys = [h[0].y for x in (-.2, 0, .2) for zz in (z - .04, z + .04) for h in [t.ray_cast((x, d * 6, zz), (0, -d, 0))] if h[0]]
        if not ys: continue
        y = (max(ys) if d > 0 else min(ys)) + d * .012; p = box('plate', (.42 if len(rows) < 3 else .3, .008, .11), (0, y, z), .002); l = p.data.uv_layers.new(name='UVMap').data
        for q in p.data.loops: v = p.data.vertices[q.vertex_index].co; l[q.index].uv = (.5 - d * v.x / .42, .5 + (v.z - z) / .11)
        out.append(p)
    bm.free(); return out
MATS['plate'] = ((.8, .8, .78), 0, .5, {})

def centres(ob): c = np.empty(len(ob.data.polygons) * 3, 'f'); ob.data.polygons.foreach_get('center', c); return c.reshape(-1, 3)
def mats_of(ob): i = np.empty(len(ob.data.polygons), 'i'); ob.data.polygons.foreach_get('material_index', i); return i

def rename(ob, names, m):
    """Swaps source materials for ours and deletes the ones left out."""
    drop = {i for i, n in enumerate(names) if m.get(n, 'black') == ''}; idx = mats_of(ob)
    if drop: split(ob, np.isin(idx, list(drop)), 'junk').select_set(True); bpy.data.objects.remove(bpy.data.objects['junk']); idx = mats_of(ob)
    want = [m.get(n, 'black') or 'black' for n in names]; uniq = sorted(set(want)); src = {w: ob.data.materials[i] for i, w in enumerate(want) if w.startswith('=')}; table = np.array([uniq.index(w) for w in want], 'i'); ob.data.materials.clear()
    for w in uniq: ob.data.materials.append(keep_textures(src[w], w[1:]) if w.startswith('=') else mat(w))
    ob.data.polygons.foreach_set('material_index', table[idx]); ob.data.update()
    for n in names:
        if n not in m: print('UNMAPPED', n)

def pixels(img, size):
    c = img.copy(); c.scale(size, size) if c.size[0] > size else None; a = np.empty(c.size[0] * c.size[1] * 4, 'f'); c.pixels.foreach_get(a); r = a.reshape(c.size[1], c.size[0], 4).copy(); bpy.data.images.remove(c); return r
def save(a, path, alpha=False):
    h, w = a.shape[:2]; i = bpy.data.images.new('t', w, h, alpha=alpha); i.pixels.foreach_set(np.clip(a, 0, 1).astype('f').ravel()); i.filepath_raw = path; i.file_format = 'PNG' if path.endswith('png') else 'JPEG'; i.save(quality=93) if not path.endswith('png') else i.save(); bpy.data.images.remove(i)

def keep_textures(m, name, size=1024):
    """Writes <name>_diff.jpg, _nor.jpg and _ms.png (R metal, A smoothness) for Unity and returns a material called name."""
    d = f'{RES}/Vehicles/Textures'; os.makedirs(d, exist_ok=True); nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    def image(sock):
        st = [l.from_node for l in b.inputs[sock].links]
        while st:
            n = st.pop()
            if n.type == 'TEX_IMAGE': return n.image
            st += [l.from_node for i in n.inputs for l in i.links]
    c, r, n = image('Base Color'), image('Roughness'), image('Normal')
    if c: save(pixels(c, size), f'{d}/{name}_diff.jpg')
    if r: a = pixels(r, size); o = np.zeros_like(a); o[..., 0] = o[..., 1] = o[..., 2] = a[..., 2]; o[..., 3] = 1 - a[..., 1]; save(o, f'{d}/{name}_ms.png', True)
    if n: save(pixels(n, size), f'{d}/{name}_nor.jpg')
    MATS[name] = ((.4, .4, .4), 0, .5, {}); out = mat(name); p = next(x for x in out.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    if c: t = out.node_tree.nodes.new('ShaderNodeTexImage'); t.image = c; out.node_tree.links.new(t.outputs[0], p.inputs['Base Color'])
    return out

def loose(ob):
    """Label of the connected piece for every face."""
    n = len(ob.data.vertices); e = np.empty(len(ob.data.edges) * 2, 'i'); ob.data.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); l = np.arange(n)
    while True:
        m = np.minimum(l[e[:, 0]], l[e[:, 1]]); new = l.copy(); np.minimum.at(new, e[:, 0], m); np.minimum.at(new, e[:, 1], m); new = new[new]
        if (new == l).all(): break
        l = new
    f = np.empty(len(ob.data.polygons), 'i'); ob.data.polygons.foreach_get('loop_start', f); lv = np.empty(len(ob.data.loops), 'i'); ob.data.loops.foreach_get('vertex_index', lv); return l[lv[f]]

def wheels_of(ob, r_hint=None):
    """Finds the four tyres by material and takes every face inside their cylinders."""
    i = ob.data.materials.find('rubber'); c = centres(ob); t = c[mats_of(ob) == i]; t = t[t[:, 2] < np.median(t[:, 2]) + .5]; out = []
    for fy in (1, -1):
        half = t[t[:, 1] * fy > 0]; cy = (half[:, 1].min() + half[:, 1].max()) / 2; cz = (half[:, 2].min() + half[:, 2].max()) / 2; r = np.ptp(half[:, 2]) / 2
        for s in (-1, 1): side = half[half[:, 0] * s > 0]; out.append((('F' if fy > 0 else 'R') + ('L' if s < 0 else 'R'), Vector(((side[:, 0].min() + side[:, 0].max()) / 2, cy, cz)), r, np.ptp(side[:, 0]) / 2))
    return out

def true_wheel(o, at, straight=True):
    """Makes a wheel spin true: finds the tyre, returns its real centre, squares the axle up with X and hands back whatever is not part of the wheel (brakes, mudflaps, chain)."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(o.data); bm.free(); l = loose(o); _, k = np.unique(l, return_inverse=True); k = k.ravel(); c = centres(o).astype('d')
    ar = np.empty(len(c), 'f'); o.data.polygons.foreach_get('area', ar); big = [np.ptp(c[k == i][:, 1:], 0).min() for i in range(k.max() + 1)]; tyre = k == int(np.argmax(big)); q, w = c[tyre], ar[tyre] / ar[tyre].sum() # a tyre is a body of revolution: its middle is its centre and its odd axis out is the axle
    at = (q * w[:, None]).sum(0); C = ((q - at) * w[:, None]).T @ (q - at); e, V_ = np.linalg.eigh(C); j = int(np.argmax(np.abs(V_[0]))); axle = V_[:, j] * np.sign(V_[0, j]); lean = math.degrees(math.acos(min(1, axle[0]))); R = float(np.quantile(np.linalg.norm((q - at) - np.outer((q - at) @ axle, axle), axis=1), .99)); others = np.delete(e, j); full = round(100 * others.min() / others.max())
    if full < 97: lean = 0; axle = np.array((1., 0, 0)); used = np.unique([v for i in np.nonzero(tyre)[0] for v in o.data.polygons[int(i)].vertices]); p = verts(o)[used]; at = (p.min(0) + p.max(0)) / 2.; R = float(np.ptp(p[:, 2]) / 2) # patchy tyre: go by its outline
    if straight and lean > .3: M = Matrix.Translation(Vector(at)) @ Vector(axle).rotation_difference(Vector((1, 0, 0))).to_matrix().to_4x4() @ Matrix.Translation(-Vector(at)); o.data.transform(M)
    l = loose(o); c = centres(o); u, k = np.unique(l, return_inverse=True); k = k.ravel(); lo, hi = np.full((len(u), 3), 9e9), np.full((len(u), 3), -9e9); np.minimum.at(lo, k, c); np.maximum.at(hi, k, c); n = np.bincount(k); m = (lo + hi) / 2 - at; d = np.hypot(m[:, 1], m[:, 2]); keep = d < R * .1
    for i in np.nonzero(~keep)[0]: # bolts and spokes come in rings
        g = (np.abs(n - n[i]) <= max(2, n[i] * .12)) & (np.abs(d - d[i]) < R * .06) & (np.abs(m[:, 0] - m[i, 0]) < .03); keep[i] = g.sum() > 2 and np.hypot(*(m[g][:, 1:] / d[g][:, None]).mean(0)) < .3
    off = split(o, ~keep[k], 'fixed') if not keep.all() else None; print(f'WHEEL {o.name} r {R:.3f} centre', np.round(at, 3), f'lean {lean:.1f} round {full}% fixed parts {int((~keep).sum())}'); return Vector(at), off, axle

def outward(ob):
    """Consistent winding, every shell facing away from the middle of the car."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free(); l = loose(ob); c = centres(ob); n = np.empty(len(c) * 3, 'f'); ob.data.polygons.foreach_get('normal', n); n = n.reshape(-1, 3); a = np.empty(len(c), 'f'); ob.data.polygons.foreach_get('area', a); L = max(abs(c[:, 1]))
    mid = np.stack([np.zeros(len(c)), np.clip(c[:, 1], -L * .72, L * .72), np.full(len(c), .72)], 1); u, k = np.unique(l, return_inverse=True); s = np.bincount(k, a * ((c - mid) * n).sum(1)); f = np.nonzero(s[k] < 0)[0]; bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table(); bmesh.ops.reverse_faces(bm, faces=[bm.faces[i] for i in f]); bm.to_mesh(ob.data); bm.free(); print('NOTE turned', len(f), 'of', len(c))

def car(k):
    g = V[k]; ob, names = load(g['glb'], tyres=g.get('tyres', ())); g['m']['TYRE'] = 'rubber'; body = set(range(len(names))) if g.get('whole') else {i for i, n in enumerate(names) if g['m'].get(n) in ('paint', 'school_yellow')}; upright(ob, g['long'], g['flip'], body); rename(ob, names, g['m']); weld(ob)
    if 'prep' in g: g['prep'](ob)
    if len(ob.data.polygons) > 400000: ob = thin_each(ob, 300000)
    if g.get('turn'): outward(ob)
    for _ in range(3): # square the body up with its own axles
        q = {n: p for n, p, _, _ in wheels_of(ob)}; yaw = math.atan2((q['FL'].x + q['FR'].x - q['RL'].x - q['RR'].x) / 2, q['FL'].y - q['RL'].y); print('NOTE yaw', round(math.degrees(yaw), 2)); ob.data.transform(Matrix.Rotation(yaw, 4, 'Z'))
    w = wheels_of(ob); z0 = min(c.z - r for _, c, r, _ in w); x0 = sum(c.x for _, c, _, _ in w) / 4; mid = Vector((x0, 0, z0)); print('NOTE off centre', round(x0, 3)); ob.data.transform(Matrix.Translation(-mid)); unbadge(ob); w = [(n, c - mid, r, h) for n, c, r, h in w]; c = centres(ob); idx = mats_of(ob); paint = [ob.data.materials.find(x) for x in ('paint', 'school_yellow', 'glass', 'tint', 'interior', 'gap', g.get('skin', 'paint'))]; masks = {}
    for n, p, r, h in w: masks[n] = (np.abs(c[:, 0] - p.x) < h + .03) & (np.hypot(c[:, 1] - p.y, c[:, 2] - p.z) < r * 1.03) & ~np.isin(idx, paint)
    allw = np.any(list(masks.values()), 0); parts = {}
    order = np.arange(len(c)); taken = np.zeros(len(c), bool)
    grp = np.full(len(c), -1); pending = []
    for i, n in enumerate(masks): grp[masks[n]] = i
    wh = split(ob, grp >= 0, 'wheels'); g2 = grp[grp >= 0]; pieces = []
    for i, n in enumerate(masks): m = g2 == i; pieces.append((n, split(wh, m, 'w' + n))); g2 = g2[~m]
    bpy.data.objects.remove(wh); fast = []
    for i, ((n, p, r, h), (_, o)) in enumerate(zip(w, pieces)):
        q, off, _ = true_wheel(o, p) if n[0] == 'R' else (p, None, 0); w[i] = (n, q, r, h)
        if off: fast.append(off)
    if 'skin' in g: # wheels go back to the shared texture
        for _, o in pieces:
            for i, m in enumerate(o.data.materials):
                if m.name == 'rubber': o.data.materials[i] = bpy.data.materials[g['skin']]
    ob = thin_each(ob, g['tris']); fix = g.get('fix')
    if fix: fix(ob)
    root = node(k, [ob] + fast + (g['extra']() if 'extra' in g else []) + plates(ob, ((1, g.get('pf', .45)), (-1, g.get('pr', .75))))); shade(root, g.get('ang', 32))
    side = {n[1]: (o, p) for (n, p, r, h), (_, o) in zip(w, pieces) if n[0] == 'R'} # straight rear wheels stand in for steered front ones
    side = {s_: (thin_each(o, 3200), p) for s_, (o, p) in side.items()}
    for (n, p, r, h), (_, o) in zip(w, pieces):
        if n[0] == 'R': o = side[n[1]][0]
        else: bpy.data.objects.remove(o); src, at = side[n[1]]; o = src.copy(); o.data = src.data.copy(); bpy.context.scene.collection.objects.link(o); o.data.transform(Matrix.Translation(p - at))
        q = o; w_ = (n, p, q); pending.append(w_)
    for n, p, o in pending: q = node('Wheel_' + n, [o], tuple(p), root); shade(q, 32)
    return root

def lights(root, k):
    """Brake and head light mounts from the lamp faces."""
    c = centres(root); idx = mats_of(root); L = max(c[:, 1])
    empty('Light_Head', (0, L - .1, .7), root); empty('Light_Brake', (0, c[:, 1].min(), .8), root)

EXTRA = {}
def build(k):
    root = car(k) if k in V else globals()['make_' + k]()
    if k in V: lights(root, k)
    if k in EXTRA: EXTRA[k](root)
    return root

if __name__ == '__main__':
    import time; a = sys.argv[sys.argv.index('--') + 1:]; prev = a[a.index('--preview') + 1] if '--preview' in a else None
    try: import licensed_bikes as lb; globals().update({k: v for k, v in vars(lb).items() if k.startswith('make_')})
    except ImportError: pass
    import autos as au; globals().update({k: v for k, v in vars(au).items() if k.startswith('make_')}); licensed_images = {'scooter': '../Vehicles/Textures/scooter_diff', 'auto_deco': 'auto', 'gauge_auto': 'gauge_auto', 'gauge_speed': 'gauge_speed', 'gauge_rpm': 'gauge_rpm'}
    for k in (list(V) + [n[5:] for n in globals() if n.startswith('make_')] if a[0] == 'all' else a[0].split(',')):
        t = time.time(); reset(); root = build(k); obs = [o for o in bpy.data.objects if o.type == 'MESH']; pts = np.concatenate([verts(o) + np.array(world_pivot(o)) for o in obs]); print(f'SIZE {k}', np.round(pts.min(0), 2), np.round(pts.max(0), 2))
        if prev:
            for m, i in licensed_images.items():
                m = bpy.data.materials.get(m)
                if m: b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); t_ = m.node_tree.nodes.new('ShaderNodeTexImage'); t_.image = bpy.data.images.load(f'{RES}/World/{i}.jpg'); m.node_tree.links.new(t_.outputs[0], b.inputs['Base Color'])
            os.makedirs(prev, exist_ok=True); hd = os.path.join(ROOT, 'art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr'); s = max(np.ptp(pts, 0)) / 4.3
            render(f'{prev}/{k}_f.jpg', (-3.4 * s, 4.6 * s, 1.7 * s), (0, 0, .56 * s), res=(720, 420), lens=33, hdri=hd, samples=12); render(f'{prev}/{k}_r.jpg', (3.6 * s, -4.4 * s, 1.5 * s), (0, 0, .56 * s), res=(720, 420), lens=33, samples=12)
        if prev and k.startswith('player'): e = world_pivot(bpy.data.objects['Eye']); render(f'{prev}/{k}_eye.jpg', e, e + Vector((0, 1, -.33)), res=(1600, 900), lens=24, samples=20)
        if prev: bpy.data.libraries.write(f'{prev}/{k}.blend', {o for o in bpy.data.objects if o == root or o in root.children_recursive})
        ap = os.path.join(HERE, 'anchors', k + '.json'); os.makedirs(os.path.dirname(ap), exist_ok=True); import json; json.dump({o.name: [round(x, 4) for x in world_pivot(o)] for o in bpy.data.objects if o.type == 'EMPTY'}, open(ap, 'w'), indent=1)
        if '--parked' in a: # one mesh for kerbside copies
            import bmesh as _b; bpy.context.view_layer.update(); obs = [o for o in bpy.data.objects if o.type == 'MESH' and (o == root or o in root.children_recursive)]
            for o in obs: M = o.matrix_world.copy(); o.data = o.data.copy(); o.data.transform(M); o.parent = None; o.matrix_world = Matrix()
            one = node('parked_' + k, obs); shade(one, 0 if k == 'scooter' else 38); export(one, f'{RES}/Props/parked_{k}.fbx'); continue
        export(root, f'{RES}/Vehicles/{k}.fbx'); print(f'TIME {k} {time.time() - t:.1f}s')
