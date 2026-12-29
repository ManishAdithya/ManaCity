"""Leaf-card trees and low-poly street props. blender -b --factory-startup -P art/blender/nature.py -- leaves|trees|props|hedge|herb|ball [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import random, glob, shutil, subprocess; from lib import *
ROOT = os.path.abspath(os.path.join(HERE, '../..')); MOD = os.path.join(ROOT, 'art/source/models'); OUT = os.path.join(ROOT, 'Game/Assets/Resources/Props'); args = sys.argv[sys.argv.index('--') + 1:]
PREV = args[args.index('--preview') + 1] if '--preview' in args else None; HD = os.path.join(ROOT, 'art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr'); os.makedirs(OUT + '/Textures', exist_ok=True)

def leaves():
    """2x2 atlas of twigs: neem-like, rain-tree-like, flowering gulmohar, palm frond. Rendered top-down with alpha."""
    rnd = random.Random(4); sc = bpy.context.scene; kinds = [((.055, .13, .022), .010, .055, 2), ((.075, .15, .03), .016, .036, 2), ((.62, .06, .02), .016, .03, 2), ((.07, .15, .035), .012, .34, 1)]
    for i, (rgb, lw, ll, comp) in enumerate(kinds):
        cx, cy = (i % 2) * 1.0 + .5, (1 - i // 2) * 1.0 + .5; ms = []
        for v in range(4):
            m = bpy.data.materials.new(f'leaf{i}{v}'); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); k = rnd.uniform(.7, 1.35); c = rgb if i != 2 or v else (.06, .13, .03); b.inputs['Base Color'].default_value = (c[0] * k * rnd.uniform(.85, 1.25), c[1] * k, c[2] * k, 1); b.inputs['Roughness'].default_value = .55; ms.append(m)
        def leaf(p, a, L, W, z):
            bm = bmesh.new(); d = Vector((math.cos(a), math.sin(a), 0)); n = Vector((-d.y, d.x, 0)); prof = [(0, .02), (.25, .8), (.5, 1), (.78, .62), (1, .0)]; mid = [bm.verts.new(p + d * L * t + Vector((0, 0, z + .004))) for t, _ in prof]; l = [bm.verts.new(p + d * L * t + n * W * w + Vector((0, 0, z))) for t, w in prof]; r = [bm.verts.new(p + d * L * t - n * W * w + Vector((0, 0, z))) for t, w in prof]
            for q in range(4): bm.faces.new((mid[q], mid[q + 1], l[q + 1], l[q])); bm.faces.new((r[q], r[q + 1], mid[q + 1], mid[q]))
            ob = from_bm(bm, 'l', 0); ob.data.materials.append(rnd.choice(ms))
        if i == 3:
            for k in range(46):
                t = k / 46; p = Vector((cx, cy - .47 + t * .93, 0))
                for s in (-1, 1): leaf(p, math.pi / 2 - s * (1.15 - .75 * t), ll * (math.sin(math.pi * (.12 + .83 * t))) ** .7, .013, rnd.uniform(0, .02))
            continue
        stem = Vector((cx, cy - .47, 0))
        for k in range(26):
            t = rnd.uniform(.08, 1); base = stem + Vector((0, .5 * t, 0)); a = math.pi / 2 + rnd.uniform(-1.5, 1.5); L = rnd.uniform(.16, .42) * (1.15 - .45 * t); z = rnd.uniform(0, .12); n = int(L / (lw * 1.9))
            ob = cyl('wood', base + Vector((0, 0, z)), base + Vector((math.cos(a) * L, math.sin(a) * L, z)), .003, .0015, seg=5)
            for q in range(n):
                p = base + Vector((math.cos(a), math.sin(a), 0)) * L * (q + 1) / n
                if abs(p.x - cx) > .43 or abs(p.y - cy) > .43: continue
                for s in (-1, 1): leaf(p, a + s * rnd.uniform(.7, 1.15), ll * rnd.uniform(.75, 1.2), lw * rnd.uniform(.8, 1.15), z)
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1.0
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2; cam.location = (1, 1, 3); sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
    pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); sc.cycles.device = 'GPU'; sc.render.resolution_x = sc.render.resolution_y = 2048; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = OUT + '/Textures/leaves.png'; bpy.ops.render.render(write_still=True); print('LEAVES')

def tree(name, seed, H, spread, trunk, cell, cards, size):
    rnd = random.Random(seed); wood = []; tips = []
    def grow(p, d, L, r, depth):
        pts = [p]; q = p.copy(); dd = d.copy()
        for k in range(3): dd = (dd + Vector((rnd.uniform(-.22, .22), rnd.uniform(-.22, .22), rnd.uniform(-.04, .16)))).normalized(); q = q + dd * L / 3; pts.append(q.copy())
        wood.append(tube('bark', pts, [r, r * .82, r * .62], seg=max(5, 11 - depth * 2), sub=2 if depth < 2 else 1, cap=False))
        if depth >= 2: tips.extend([(pts[1], dd), (pts[2], dd), (pts[3], dd)])
        if depth == 3: return
        n = 4 if depth == 0 else 3; off = rnd.uniform(0, 6.28)
        for k in range(n):
            a = off + 2 * math.pi * k / n + rnd.uniform(-.4, .4); o = Vector((math.cos(a), math.sin(a), 0)); nd = (dd * rnd.uniform(.45, .8) + o * spread * rnd.uniform(.7, 1.15) + Vector((0, 0, .12))).normalized(); grow(q if k else pts[2], nd, L * rnd.uniform(.62, .82), r * .56, depth + 1)
    MATS['bark'] = ((.16, .12, .09), 0, .9, {}); MATS['leaves'] = ((.07, .15, .03), 0, .6, {}); grow(Vector((0, 0, -.05)), Vector((0, 0, 1)), H * .36, trunk, 0)
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); c = sum((t[0] for t in tips), Vector()) / len(tips); R = max((t[0] - c).length for t in tips) + size * .5; u0, v0 = (cell % 2) * .5, (1 - cell // 2) * .5; nrm = []
    for k in range(cards):
        p, d = tips[k % len(tips)]; p = p + Vector([rnd.uniform(-.45, .45) for _ in range(3)]) * size * .6; ax = (d + Vector([rnd.uniform(-.8, .8) for _ in range(3)]) + Vector((0, 0, -.25))).normalized(); sd = ax.cross(Vector([rnd.uniform(-1, 1) for _ in range(3)])).normalized(); s = size * rnd.uniform(.75, 1.25); up = ax.cross(sd)
        grid = [[bm.verts.new(p + sd * (i - 1) * s * .5 + ax * j * s * .5 - up * (.1 * s * ((i - 1) ** 2 + (j - 1) ** 2 * .6))) for i in range(3)] for j in range(3)]; ao = min(1, .25 + .85 * ((p - c).length / R) ** 1.5 + max(0, p.z - c.z) / R * .3)
        for j in range(2):
            for i in range(2):
                f = bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
                for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uvl].uv = (u0 + .5 * (.01 + .98 * a / 2), v0 + .5 * (.01 + .98 * b / 2)); l[cl] = (ao, ao, ao, 1)
    crown = from_bm(bm, name + '_leaves', 0); slot(crown, 'leaves'); crown.data.normals_split_custom_set_from_vertices([((v.co - c).normalized() * .8 + Vector((0, 0, .35))).normalized() for v in crown.data.vertices])
    root = node(name, wood); me = root.data; uv = me.uv_layers.new(name='UVMap')  # cylindrical bark UVs in metres
    for l in me.loops: v = me.vertices[l.vertex_index].co; uv.data[l.index].uv = (math.atan2(v.y, v.x) / 6.283 * 2, v.z * .5)
    crown.parent = root; export(root, f'{OUT}/{name}.fbx'); return root

def hedge():
    """Two metres of clipped road divider planting: leaf sprays filling a rounded box."""
    rnd = random.Random(5); MATS['leaves'] = ((.07, .15, .03), 0, .6, {}); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); L, W, H = 1.0, .40, .62
    for k in range(300):
        a = rnd.uniform(0, math.pi); n = Vector((0, math.cos(a), math.sin(a) ** .6)); deep = rnd.uniform(.55, 1); lump = .82 + .18 * math.sin(k * 2.4)
        p = Vector((rnd.uniform(-L, L), n.y * W * deep, .05 + n.z * H * .72 * deep * lump)); out = (n + Vector([rnd.uniform(-.6, .6) for _ in range(3)])).normalized(); ax = (out * .8 + Vector((rnd.uniform(-.7, .7), 0, .5))).normalized(); sd = ax.cross(out + Vector((.3, .1, 0))).normalized(); s = rnd.uniform(.36, .56); up = ax.cross(sd); c = 0 if k % 3 else 1; u0, v0 = (c * .5, .5) if k % 37 else (0, 0); ao = .30 + .70 * deep * (.45 + .55 * n.z)
        v = [[bm.verts.new(p + sd * (i - .5) * s + ax * (j - .35) * s - up * (.12 * s if j == 2 else 0)) for i in range(2)] for j in (0, 1)]; f = bm.faces.new((v[0][0], v[0][1], v[1][1], v[1][0]))
        for l, (x, y) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uvl].uv = (u0 + .5 * (.01 + .98 * x), v0 + .5 * (.01 + .98 * y)); l[cl] = (ao, ao, ao, 1)
    ob = from_bm(bm, 'hedge_leaves', 0); slot(ob, 'leaves'); ob.data.normals_split_custom_set_from_vertices([(Vector((0, v.co.y * 1.4, v.co.z - .1)).normalized() * .7 + Vector((0, 0, .5))).normalized() for v in ob.data.vertices])
    root = node('hedge', []) if False else ob; root.name = 'hedge'; export(root, f'{OUT}/hedge.fbx')
    if PREV:
        m = bpy.data.materials.get('leaves'); nt = m.node_tree; b = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(OUT + '/Textures/leaves.png'); nt.links.new(t.outputs[0], b.inputs['Base Color']); nt.links.new(t.outputs[1], b.inputs['Alpha'])
        render(f'{PREV}/hedge.jpg', (-1.4, 2.6, .9), (0, 0, .3), res=(640, 400), lens=42, hdri=HD, samples=24)

def herb():
    """Wild green growth at the foot of a wall: low sprays leaning outwards from a few roots, uneven in height."""
    rnd = random.Random(9); MATS['leaves'] = ((.07, .15, .03), 0, .6, {}); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); roots = [(Vector((rnd.uniform(-.38, .38), rnd.uniform(-.24, .24), 0)), rnd.uniform(.5, 1)) for _ in range(7)]
    for k in range(46):
        r, tall = roots[k % 7]; a = rnd.uniform(0, 6.283); lean = rnd.uniform(.25, 1.25); ax = Vector((math.cos(a) * lean, math.sin(a) * lean, 1)).normalized(); sd = ax.cross(Vector((math.cos(a + 1.2), math.sin(a + 1.2), .2))).normalized(); s = rnd.uniform(.24, .46) * tall; p = r + Vector((math.cos(a), math.sin(a), 0)) * rnd.uniform(0, .1); up = ax.cross(sd); c = 1 if k % 3 else 0; u0, v0 = c * .5, .5
        v = [[bm.verts.new(p + sd * (i - .5) * s + ax * (j * .5 - .03) * s + Vector((math.cos(a), math.sin(a), -.5)) * (.16 * s if j == 2 else 0)) for i in range(2)] for j in range(3)]
        for j in range(2):
            f = bm.faces.new((v[j][0], v[j][1], v[j + 1][1], v[j + 1][0]))
            for l, (x, y) in zip(f.loops, ((0, j), (1, j), (1, j + 1), (0, j + 1))): ao = .55 + .3 * y; l[uvl].uv = (u0 + .5 * (.06 + .88 * x), v0 + .5 * (.05 + .85 * y / 2)); l[cl] = (ao, ao, ao, 1)
    ob = from_bm(bm, 'herb_leaves', 0); slot(ob, 'leaves'); ob.data.normals_split_custom_set_from_vertices([(Vector((v.co.x * .8, v.co.y * .8, .75))).normalized() for v in ob.data.vertices]); ob.name = 'herb'; export(ob, f'{OUT}/herb.fbx')
    if PREV:
        m = bpy.data.materials.get('leaves'); nt = m.node_tree; b = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(OUT + '/Textures/leaves.png'); nt.links.new(t.outputs[0], b.inputs['Base Color']); nt.links.new(t.outputs[1], b.inputs['Alpha'])
        render(f'{PREV}/herb.jpg', (-1.2, 1.8, .8), (0, 0, .15), res=(640, 400), lens=42, hdri=HD, samples=24)

def ball():
    """Small divider tree clipped to a ball: a bare stem under a dense round crown."""
    rnd = random.Random(8); MATS['bark'] = ((.16, .12, .09), 0, .9, {}); MATS['leaves'] = ((.07, .15, .03), 0, .6, {}); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); C0 = Vector((0, 0, 1.62)); R = .74
    for k in range(340):
        z = 1 - 2 * (k + .5) / 340; a = k * 2.39996; q = math.sqrt(1 - z * z); n = Vector((q * math.cos(a), q * math.sin(a), z * .82)); deep = rnd.uniform(.62, 1); p = C0 + n * (R * deep * (.93 + .07 * math.sin(k * 1.7))); out = (n + Vector([rnd.uniform(-.7, .7) for _ in range(3)])).normalized(); ax = (out * .7 + Vector((rnd.uniform(-.7, .7), rnd.uniform(-.7, .7), .35))).normalized(); sd = ax.cross(out + Vector((.3, .1, 0))).normalized(); s = rnd.uniform(.30, .46); up = ax.cross(sd); c = 0 if k % 3 else 1; u0, v0 = c * .5, .5; ao = .22 + .78 * deep ** 2 * (.62 + .38 * z)
        v = [[bm.verts.new(p + sd * (i - .5) * s + ax * (j - .5) * s) for i in range(2)] for j in (0, 1)]; f = bm.faces.new((v[0][0], v[0][1], v[1][1], v[1][0]))
        for l, (x, y) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uvl].uv = (u0 + .5 * (.01 + .98 * x), v0 + .5 * (.01 + .98 * y)); l[cl] = (ao, ao, ao, 1)
    crown = from_bm(bm, 'balltree_leaves', 0); slot(crown, 'leaves'); crown.data.normals_split_custom_set_from_vertices([((v.co - C0).normalized() * .85 + Vector((0, 0, .3))).normalized() for v in crown.data.vertices])
    root = node('balltree', [tube('bark', [Vector((0, 0, -.05)), Vector((.03, .01, .55)), Vector((-.02, .02, 1.1)), Vector((0, 0, 1.6))], [.055, .045, .04, .03], seg=7, sub=1, cap=False)]); me = root.data; uv = me.uv_layers.new(name='UVMap')
    for l in me.loops: v = me.vertices[l.vertex_index].co; uv.data[l.index].uv = (math.atan2(v.y, v.x) / 6.283 * 2, v.z * .5)
    crown.parent = root; export(root, f'{OUT}/balltree.fbx')

def palm():
    MATS['bark'] = ((.2, .17, .13), 0, .9, {}); MATS['leaves'] = ((.07, .15, .03), 0, .6, {}); H = 8.5; pts = [Vector((.5 * (t / 6) ** 2, 0, H * t / 6)) for t in range(7)]; tr = tube('bark', pts, [.2, .15, .14, .13], seg=10); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); top = pts[-1]
    for k in range(20):
        a = k * 2.399; e = .95 - k * .075; d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0)); prev = None
        for j in range(7):
            t = j / 6; p = top + d * 3.1 * t * math.cos(e * .6) + Vector((0, 0, 3.1 * (t * math.sin(e) - .95 * t * t))); w = .62; row = [bm.verts.new(p + s * w * x + Vector((0, 0, -.22 * abs(x)))) for x in (-1, 0, 1)]
            if prev:
                for i in range(2):
                    f = bm.faces.new((prev[i], prev[i + 1], row[i + 1], row[i]))
                    for l, (u, v) in zip(f.loops, ((i / 2, (j - 1) / 6), ((i + 1) / 2, (j - 1) / 6), ((i + 1) / 2, j / 6), (i / 2, j / 6))): l[uvl].uv = (.5 + .5 * u, .5 * v); l[cl] = (.9, .9, .9, 1)
            prev = row
    cr = from_bm(bm, 'palm_leaves', 0); slot(cr, 'leaves'); root = node('palm', [tr]); uv = root.data.uv_layers.new(name='UVMap')
    for l in root.data.loops: v = root.data.vertices[l.vertex_index].co; uv.data[l.index].uv = (math.atan2(v.y, v.x) / 6.283, v.z * .5)
    cr.parent = root; export(root, f'{OUT}/palm.fbx'); return root

def trees():
    for i, a in enumerate([('tree0', 11, 7.2, .95, .20, 0, 330, 1.45), ('tree1', 23, 8.6, 1.35, .27, 1, 380, 1.7), ('tree2', 37, 6.4, 1.2, .18, 2, 300, 1.4), None]):
        reset(); r = tree(*a) if a else palm()
        if PREV:
            for n, f in (('leaves', OUT + '/Textures/leaves.png'), ('bark', ROOT + '/art/source/textures/bark_brown_02_diff.jpg')):
                m = bpy.data.materials.get(n); nt = m.node_tree; b = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f); nt.links.new(t.outputs[0], b.inputs['Base Color']); n == 'leaves' and nt.links.new(t.outputs[1], b.inputs['Alpha'])
            render(f'{PREV}/t{i}.jpg', (-7, 12, 2.2), (0, 0, 4.4), res=(480, 480), lens=32, hdri=HD, samples=24)

# source id -> (output, triangle budget, objects to keep, yaw)
PROPS = {'shrub_02': ('shrub', 2200, 'shrub_02_a'), 'weed_plant_02': ('weed', 500, 'weed_plant_02_a'), 'street_lamp_01': None, 'covered_car': ('coveredcar', 3000, ''), 'CoffeeCart_01': ('cart', 3500, '_cart'), 'plastic_crate_01': ('crate', 1200, ''), 'plastic_crate_02': ('crateb', 900, ''), 'trashbag': ('trash', 700, ''), 'cement_bag': ('cement', 844, ''), 'cardboard_box_01': ('box', 500, ''), 'painted_wooden_bench': ('bench', 630, ''), 'old_tyre': ('tyre', 700, ''), 'small_lpg_tank': ('lpg', 1200, ''), 'plastic_bottle_gallon': ('bottle', 900, ''), 'utility_box_01': ('utilitybox', 900, ''), 'power_box_01': ('powerbox', 1500, ''), 'metal_trash_can': ('bin', 1500, '')}
def props():
    for src, cfg in PROPS.items():
        if not cfg: continue
        name, tris, keep = cfg; reset(); bpy.ops.import_scene.fbx(filepath=f'{MOD}/{src}/{src}.fbx'); obs = [o for o in bpy.data.objects if o.type == 'MESH' and keep in o.name] or [o for o in bpy.data.objects if o.type == 'MESH'][:1]; dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new(); mats = []
        for o in obs:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); bm.from_mesh(me); mats.append(me.materials[0].name)
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        xs = [v.co for v in bm.verts]; c = Vector(((min(v.x for v in xs) + max(v.x for v in xs)) / 2, (min(v.y for v in xs) + max(v.y for v in xs)) / 2, min(v.z for v in xs))); bmesh.ops.translate(bm, verts=bm.verts, vec=-c); ob = from_bm(bm, name, 60); m = bpy.data.materials.new('prop_' + name); ob.data.materials.append(m)
        n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
        if n > tris: md = ob.modifiers.new('d', 'DECIMATE'); md.ratio = tris / n; apply(ob); shade(ob, 60)
        export(ob, f'{OUT}/{name}.fbx'); d = f'{MOD}/{src}'; pick = lambda *k: next((f for f in sorted(glob.glob(d + '/**/*.*', recursive=True)) if all(x in os.path.basename(f) for x in k) and 'props' not in os.path.basename(f) and 'mugs' not in os.path.basename(f) and 'rust' not in os.path.basename(f)), None); dif, alp, nor = pick('_diff_'), pick('_alpha_') or pick('_opacity_'), pick('_nor_gl_')
        if alp: subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', dif, '-i', alp, '-filter_complex', '[1]format=gray[a];[0][a]alphamerge', f'{OUT}/Textures/{name}_diff.png'], check=True)
        else: subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', dif, '-q:v', '3', f'{OUT}/Textures/{name}_diff.jpg'], check=True)
        if nor: subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', nor, '-pix_fmt', 'yuvj444p', '-q:v', '3', f'{OUT}/Textures/{name}_nor.jpg'], check=True)
    # Indian concrete utility pole and a twin-arm median lamp
    reset(); p = [cyl('concrete', (0, 0, -.1), (0, 0, 8.3), .15, .095, seg=10)] + [box('steel', (1.5, .07, .09), (0, 0, z), .01) for z in (7.45, 6.55)] + [cyl('insulator', (x, 0, 7.5), (x, 0, 7.66), .035, .03, seg=8, bevel=.006) for x in (-.45, -.15, .15, .45)] + [cyl('insulator', (x, 0, 6.6), (x, 0, 6.74), .03, seg=8) for x in (-.5, .5)] + [both(cyl('steel', (.55, 0, 7.42), (.08, 0, 6.95), .014, seg=6)), box('paint_yellow', (.31, .31, .45), (0, 0, 1.6), .02), tube('steel', [(.1, 0, 6.2), (.7, 0, 6.55), (1.5, 0, 6.62)], .025, seg=8), box('lampcase', (.5, .16, .07), (1.7, 0, 6.6), .02)]
    MATS.update(concrete=((.42, .4, .37), 0, .9, {}), insulator=((.3, .13, .07), 0, .3, {}), paint_yellow=((.7, .5, .05), 0, .6, {}), lampcase=((.6, .6, .6), .2, .4, {})); export(node('pole', p), f'{OUT}/pole.fbx')
    reset(); export(node('lamp', [cyl('steel', (0, 0, 0), (0, 0, 8.6), .1, .055, seg=12), cyl('steel', (0, 0, 0), (0, 0, .5), .15, seg=12), both(tube('steel', [(0, 0, 8.3), (.9, 0, 8.95), (2.0, 0, 9.1)], .035, seg=8)), both(box('lampcase', (.7, .24, .08), (2.25, 0, 9.08), .025))]), f'{OUT}/lamp.fbx')
MATS.update(concrete=((.42, .4, .37), 0, .9, {}), insulator=((.3, .13, .07), 0, .3, {}), paint_yellow=((.7, .5, .05), 0, .6, {}), lampcase=((.6, .6, .6), .2, .4, {}))
reset(); globals()[args[0]]()
