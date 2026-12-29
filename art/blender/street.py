"""V1.1 trees and street furniture. blender -b --factory-startup -P art/blender/street.py -- twigs|trees|props|atlas [args]
Twigs are real leaf clusters cut out of the scanned Poly Haven trees (CC0) and photographed flat; trees are grown here and dressed with them."""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import random, glob, subprocess, math; import numpy as np; from lib import *
ROOT = os.path.abspath(os.path.join(HERE, '../..')); MOD = ROOT + '/art/source/models'; LIC = ROOT + '/art/source/licensed'; OUT = ROOT + '/Game/Assets/Resources/Props'; TW = ROOT + '/art/source/twigs'; args = sys.argv[sys.argv.index('--') + 1:]
PREV = args[args.index('--preview') + 1] if '--preview' in args else None; HD = ROOT + '/art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr'; os.makedirs(OUT + '/Textures', exist_ok=True); os.makedirs(TW, exist_ok=True)
FF = ['ffmpeg', '-nostdin', '-v', 'error', '-y']

# ------------------------------------------------------------------ twig photographs
SRC = {'jacaranda_tree': .95, 'island_tree_01': .62, 'tree_small_02': .55}
def twigs():
    """Three clusters per tree: colour with alpha, and a camera-space normal map."""
    t = args[1]; R = SRC[t]; bpy.ops.import_scene.fbx(filepath=f'{MOD}/{t}/{t}.fbx'); ob = next(o for o in bpy.data.objects if o.type == 'MESH'); me = ob.data; n = len(me.polygons)
    M = np.array(ob.matrix_world); co = np.empty(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; mi = np.empty(n, 'i'); me.polygons.foreach_get('material_index', mi); ls = np.empty(n, 'i'); me.polygons.foreach_get('loop_start', ls); lt = np.empty(n, 'i'); me.polygons.foreach_get('loop_total', lt); vi = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', vi); uv = np.empty(len(me.loops) * 2, 'f'); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); names = [m.name for m in me.materials]
    leaf = [i for i, x in enumerate(names) if 'leaves' in x][0]; trunk = [i for i, x in enumerate(names) if 'leaves' not in x and 'branch' not in x][0]; fc = co[vi[ls]]; rnd = np.random.RandomState(5); lf = np.where(mi == leaf)[0]; z0 = np.percentile(fc[lf, 2], 25)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2 * R; sc.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); sc.cycles.device = 'GPU'; sc.cycles.samples = 48; sc.cycles.use_denoising = False; sc.cycles.transparent_max_bounces = 64; sc.cycles.max_bounces = 0; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 1024; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    d = f'{MOD}/{t}/textures'; best = []
    for k in range(60): # the fullest clusters near the outside of the crown
        p = fc[rnd.choice(lf)]; 
        if p[2] < z0: continue
        q = np.linalg.norm(fc[lf] - p, axis=1); best.append((int((q < R * .7).sum()), tuple(p)))
    best.sort(reverse=True); picks = []
    for c, p in best[4:]:
        if all(np.linalg.norm(np.array(p) - x) > R * 1.5 for x in picks): picks.append(np.array(p))
        if len(picks) == 3: break
    for k, p in enumerate(picks):
        rel = fc - p; ang = np.arctan2(rel[:, 2], rel[:, 0]); rad = np.hypot(rel[:, 0], rel[:, 2]); edge = R * (.78 + .12 * np.sin(ang * 5 + k) + .07 * np.sin(ang * 11 + 2 * k)); keep = np.where((rad < edge) & (np.abs(rel[:, 1]) < R * .38 * np.sqrt(np.clip(1 - (rad / R) ** 2, 0, 1)) + .02) & (mi != trunk))[0]
        idx = [np.arange(ls[f], ls[f] + lt[f]) for f in keep]; loops = np.concatenate(idx); vs, inv = np.unique(vi[loops], return_inverse=True); m2 = bpy.data.meshes.new('tw'); m2.vertices.add(len(vs)); m2.vertices.foreach_set('co', (co[vs] - p).astype('f').ravel()); m2.loops.add(len(loops)); m2.loops.foreach_set('vertex_index', inv.astype('i')); m2.polygons.add(len(keep)); m2.polygons.foreach_set('loop_start', (np.cumsum(lt[keep]) - lt[keep]).astype('i')); u = m2.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', uv[loops].ravel())
        m2.polygons.foreach_set('material_index', (mi[keep] != leaf).astype('i')); m2.update(calc_edges=True); o = bpy.data.objects.new('tw', m2); sc.collection.objects.link(o); cam.location = (0, -5, 0); cam.rotation_euler = (math.pi / 2, 0, 0)
        for mode in ('color', 'normal'):
            m2.materials.clear()
            for part in ('leaves', 'branch'):
                m = bpy.data.materials.new(part + mode); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); out = nt.nodes.new('ShaderNodeOutputMaterial'); em = nt.nodes.new('ShaderNodeEmission'); f = next(x for x in glob.glob(d + '/*') if part in x and '_diff' in x); tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(f)
                if mode == 'color': # deeper leaves are darker, so a flat card keeps its depth
                    g = nt.nodes.new('ShaderNodeNewGeometry'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = R * .4; mr.inputs[2].default_value = -R * .15; mr.inputs[3].default_value = .38; mr.inputs[4].default_value = 1; nt.links.new(g.outputs['Position'], s.inputs[0]); nt.links.new(s.outputs[1], mr.inputs[0]); mx = nt.nodes.new('ShaderNodeVectorMath'); mx.operation = 'SCALE'; nt.links.new(tx.outputs[0], mx.inputs[0]); nt.links.new(mr.outputs[0], mx.inputs[3]); nt.links.new(mx.outputs[0], em.inputs[0])
                else:
                    g = nt.nodes.new('ShaderNodeNewGeometry'); vt = nt.nodes.new('ShaderNodeVectorTransform'); vt.vector_type = 'NORMAL'; vt.convert_from = 'WORLD'; vt.convert_to = 'CAMERA'; a = nt.nodes.new('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = (.5, .5, -.5); a.inputs[2].default_value = (.5, .5, .5); nt.links.new(g.outputs['Normal'], vt.inputs[0]); nt.links.new(vt.outputs[0], a.inputs[0]); nt.links.new(a.outputs[0], em.inputs[0])
                last = em
                if part == 'leaves':
                    al = nt.nodes.new('ShaderNodeTexImage'); al.image = bpy.data.images.load(glob.glob(d + '/*leaves_alpha*')[0]); al.image.colorspace_settings.name = 'Non-Color'; tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mix = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(al.outputs[0], mix.inputs[0]); nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); last = mix
                nt.links.new(last.outputs[0], out.inputs[0]); m2.materials.append(m)
            sc.view_settings.view_transform = 'Standard' if mode == 'color' else 'Raw'; sc.render.filepath = f'{TW}/{t}_{k}_{mode}.png'; bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(o)
    print('TWIGS', t, len(picks))

# atlas cells, 4 x 2 of 1024: jacaranda ×2, gulmohar (jacaranda leaf recoloured in flower), palm frond / island ×2, small tree ×2
def atlas():
    P = lambda n, k, m: f'{TW}/{n}_{k}_{m}.png'; cells = [('jacaranda_tree', 0), ('jacaranda_tree', 1), ('jacaranda_tree', 2), None, ('island_tree_01', 0), ('island_tree_01', 2), ('tree_small_02', 0), ('tree_small_02', 1)]; old = ROOT + '/art/source/twigs/frond.png'
    for mode in ('color', 'normal'):
        inp = []; flt = ''
        for i, c in enumerate(cells):
            f = P(*c, mode) if c else old; inp += ['-i', f]; extra = ''
            if mode == 'color':
                if i == 2: extra = ',colorchannelmixer=rr=.25:rg=1.55:rb=0:gr=.02:gg=.24:gb=0:br=0:bg=.05:bb=.12'
            elif not c: extra = ',lutrgb=r=128:g=128:b=255'
            flt += f'[{i}]scale=1024:1024,format=rgba{extra}[c{i}];'
        flt += ''.join(f'[c{i}]' for i in range(8)) + 'xstack=inputs=8:layout=0_0|1024_0|2048_0|3072_0|0_1024|1024_1024|2048_1024|3072_1024[x]'
        if mode == 'normal': flt += ';color=0x8080FF:s=4096x2048,format=rgba[b];[b][x]overlay=shortest=1,format=rgb24[o]'
        subprocess.run(FF + inp + ['-filter_complex', flt, '-map', '[x]' if mode == 'color' else '[o]', '-frames:v', '1'] + ([f'{OUT}/Textures/foliage.png'] if mode == 'color' else ['-q:v', '2', '-pix_fmt', 'yuvj444p', f'{OUT}/Textures/foliage_nor.jpg']), check=True)
    print('ATLAS')

# ------------------------------------------------------------------ trees
def grow(rnd, H, spread, trunk, lift, levels, fork, lean, reach=1):
    wood, tips = [], []
    def g(p, d, L, r, depth, up=None, thick=0, top=False):
        pts, q, dd = [p], p.copy(), d.copy(); m = 5 if depth == 0 else 4
        for k in range(m): w = .10 if depth == 0 else .26; dd = (dd + Vector((rnd.uniform(-w, w), rnd.uniform(-w, w), rnd.uniform(-.05, .05) + lift * depth * .05))).normalized(); q = q + dd * L / m; pts.append(q.copy())
        # a branch leaves its parent along the parent's own direction and turns out of it, thick at the armpit; the one at the tip carries the parent on
        path, rad = list(pts), [r * (1.3, 1.02, .93, .84, .77, .7)[i] for i in range(6)] if depth == 0 else [r * x for x in (1, .88, .77, .66, .55)]
        if depth == 0: path[0] = p - Vector((0, 0, .3))
        if up is not None: path = [p - up * min(thick * 1.6, L * .3)] + path; rad = [thick * (.95 if top else .62)] + [max(rad[0], thick * .9) if top else r * 1.18] + rad[1:]
        wood.append((depth, path, rad))
        if depth >= levels - 1: tips.extend((x, dd, depth) for x in pts[1:])
        if depth == levels: return
        n = fork[depth]; off = rnd.uniform(0, 6.28)
        for k in range(n):
            a = off + 2 * math.pi * k / n + rnd.uniform(-.45, .45); o = Vector((math.cos(a), math.sin(a), 0)); nd = (dd * rnd.uniform(.35, .75) + o * spread * rnd.uniform(.65, 1.2) + Vector((0, 0, lift * rnd.uniform(.3, 1)))).normalized(); at = pts[-1] if k == 0 else pts[-1 - rnd.randint(0, 2 if depth else 1)]; i = pts.index(at); g(at, nd, L * rnd.uniform(.58, .84) * (reach if depth == 0 else 1), r * rnd.uniform(.5, .62), depth + 1, (at - pts[i - 1]).normalized(), rad[i + (up is not None)], k == 0)
    g(Vector((0, 0, -.1)), Vector((lean, 0, 1)).normalized(), H, trunk, 0); return wood, tips

def spline(path, rad, sub):
    """The path of a limb as (points, radii, length so far)."""
    P = smooth_path(path, sub); n = len(path) - 1; R = []; S = [0]
    for i in range(len(P)): t = i / (len(P) - 1) * n; k = min(int(t), n - 1); R.append(rad[k] + (rad[k + 1] - rad[k]) * (t - k))
    for a, b in zip(P, P[1:]): S.append(S[-1] + (b - a).length)
    return P, R, S

def bark_uv(ob, limbs):
    """Bark runs along each limb and closes round it, about .9 m a tile, whichever limb a face belongs to."""
    me = ob.data; uv = me.uv_layers.get('UVMap') or me.uv_layers.new(name='UVMap'); seg = []
    for q, (P, R, S) in enumerate(limbs):
        d0 = (P[-1] - P[0]).normalized(); x = d0.orthogonal().normalized(); y = d0.cross(x); tiles = max(1, round(6.283 * R[len(R) // 2] / .9)); per = 6.283 * R[len(R) // 2] / tiles
        for i in range(len(P) - 1): seg.append((P[i], P[i + 1] - P[i], R[i], R[i + 1], S[i], x, y, tiles, per, q))
    A = np.array([s[0] for s in seg]); D = np.array([s[1] for s in seg]); LL = (D * D).sum(1) + 1e-9; R0 = np.array([s[2] for s in seg]); R1 = np.array([s[3] for s in seg])
    for f in me.polygons:
        c = np.array(f.center); t = np.clip(((c - A) * D).sum(1) / LL, 0, 1); off = np.linalg.norm(A + D * t[:, None] - c, axis=1) / (R0 + (R1 - R0) * t); k = int(off.argmin()); a, d, _, _, s0, x, y, tiles, per, q = seg[k]
        def at(p):
            u = (p - a).dot(d) / LL[k]; w = p - (a + d * u); return math.atan2(w.dot(y), w.dot(x)) / 6.2832, s0 + u * d.length
        m = at(f.center)[0]
        for li in f.loop_indices: g, v = at(me.vertices[me.loops[li].vertex_index].co); g -= round(g - m); uv.data[li].uv = (g * tiles, v / per)

def timber(rnd, wood, deep, budget):
    """Trunk and main limbs as one piece of wood: grown together where they fork, roots spreading at the foot; the thin branches are plain tubes that start inside it."""
    thick = [(p, r) for d, p, r in wood if d < 2 and d <= deep]; thin = [(d, p, r) for d, p, r in wood if d >= 2 and d <= deep]; tr = wood[0][2][1]; obs = []; limbs = []
    for i, (p, r) in enumerate(thick): o = tube('bark', p, r, seg=20 if i == 0 else 14, sub=5, cap=True); obs.append(o); limbs.append(spline(p, r, 5))
    P, R, S = limbs[0]; phase = [rnd.uniform(0, 6.28) for _ in range(5)]
    for v in obs[0].data.vertices: # flutes that open into roots
        k = max(0, min(1, (v.co.z + .1) / (tr * 9))); a = math.atan2(v.co.y, v.co.x); lobe = .5 * math.sin(3 * a + phase[0]) + .35 * math.sin(5 * a + phase[1]) + .3 * math.sin(2 * a + phase[2]); foot = math.exp(-(v.co.z + .1) / (tr * 1.5)); c = min(P, key=lambda q: abs(q.z - v.co.z)); g = 1 + lobe * (.07 * (1 - k * .5) + .42 * foot) + .34 * foot; v.co.x = c.x + (v.co.x - c.x) * g; v.co.y = c.y + (v.co.y - c.y) * g
    one = node('timber', obs); md = one.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = tr / 9; md.use_smooth_shade = True; md = one.modifiers.new('s', 'SMOOTH'); md.factor = .5; md.iterations = 7; one = apply(one)
    for v in one.data.vertices: n = v.normal; q = v.co / tr; h = math.sin(q.x * 2.1 + phase[3]) * math.sin(q.y * 2.3 + phase[4]) * math.sin(q.z * .9); v.co = v.co + n * (tr * .05 * h)
    count = sum(len(f.vertices) - 2 for f in one.data.polygons); md = one.modifiers.new('d', 'DECIMATE'); md.ratio = min(1, budget / count); md.use_collapse_triangulate = True; one = apply(one); one.data.shade_smooth()
    if not one.data.materials: slot(one, 'bark')
    bark_uv(one, limbs); out = [one]
    for d, p, r in thin: o = tube('bark', p, r, seg=[0, 0, 7, 5, 3][d] if deep == 4 else [0, 0, 5, 3, 3][d], sub=2 if d == 2 and deep == 4 else 1, cap=False); o.data.shade_smooth(); bark_uv(o, [spline(p, r, 2 if d == 2 else 1)]); out.append(o)
    return out

def crown(rnd, name, tips, cells, cards, size, droop, flat, dry=0, frac=1):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color'); P = [t[0] for t in tips]; c = sum(P, Vector()) / len(P); ext = Vector([max(abs((p - c)[i]) for p in P) + size * .4 for i in range(3)]); order = list(range(len(tips))); rnd.shuffle(order)
    for k in range(int(cards * frac)): # a coarser level keeps the first leaf cards of the full tree, so all levels share their shape; the shader folds the others away with distance
        p, d, _ = tips[order[k % len(order)]]; p = p + Vector([rnd.uniform(-.5, .5) for _ in range(3)]) * size * .8; rel = Vector([(p - c)[i] / ext[i] for i in range(3)]); out = Vector((rel.x, rel.y, rel.z * .9 + .15)); out = out.normalized() if out.length > .05 else Vector((0, 0, 1))
        nrm = (out * rnd.uniform(-.2, .8) + Vector([rnd.uniform(-.8, .8) for _ in range(3)]) + Vector((0, 0, flat))).normalized(); up = Vector((0, 0, 1)) - nrm * nrm.z; up = up.normalized() if up.length > .1 else nrm.orthogonal().normalized(); a = rnd.uniform(-.9, .9) + (math.pi if rnd.random() < .5 else 0); rt = nrm.cross(up); u2 = up * math.cos(a) + rt * math.sin(a); r2 = u2.cross(nrm); s = size * rnd.uniform(.7, 1.3); cell = rnd.choice(cells); cu, cv = cell % 4 * .25, .5 if cell < 4 else 0
        ao = min(1, max(.12, .15 + .85 * min(1, rel.length) ** 1.6 + .25 * rel.z)); leafy = rnd.random(); vs = []
        for j in range(3): vs.append([bm.verts.new(p + r2 * (i - .5) * s + u2 * (j * .5 - .5) * s + nrm * (.16 * s * (1 - (j - 1) ** 2)) - Vector((0, 0, droop * s * abs(j - 1)))) for i in range(2)])
        for j in range(2):
            f = bm.faces.new((vs[j][0], vs[j][1], vs[j + 1][1], vs[j + 1][0]))
            for l, (x, y) in zip(f.loops, ((0, j / 2), (1, j / 2), (1, (j + 1) / 2), (0, (j + 1) / 2))): l[uvl].uv = (cu + .25 * (.004 + .992 * x), cv + .5 * (.004 + .992 * y)); l[cl] = (ao, leafy, dry, (k + .5) / cards)
    ob = from_bm(bm, name + '_leaves', 0); slot(ob, 'foliage'); N = []
    for v in ob.data.vertices: r = v.co - c; r = Vector([r[i] / ext[i] for i in range(3)]); N.append((r.normalized() * .85 + Vector((0, 0, .3))).normalized())
    ob.data.normals_split_custom_set_from_vertices(N); return ob

# name: seed, trunk length, spread, radius, lift, levels, forks, lean, cells, cards, card size, droop, flatness
TREES = {'tree_rain': (11, 3.0, 1.25, .30, .30, 4, (4, 3, 3, 2), .05, (6, 7, 6, 4), 3000, .92, .05, .25), 'tree_neem': (29, 2.7, .8, .22, .55, 4, (4, 3, 3, 2), .04, (6, 7), 2100, .85, .10, .05), 'tree_ficus': (41, 2.2, .95, .26, .5, 4, (5, 3, 3, 2), .0, (4, 5), 2200, .95, .02, .1), 'tree_gulmohar': (57, 2.6, 1.35, .20, .22, 4, (4, 3, 3, 2), .10, (6, 7, 2), 2100, .85, .06, .4), 'tree_young': (71, 1.7, .75, .07, .5, 3, (4, 3, 2), .08, (4, 6, 7), 520, .62, .06, .1),
    # the dry roadside: thorn trees with crooked stems, eucalyptus with pale trunks, old trees one can see through
    'tree_thorn': (83, 1.7, .8, .16, .5, 4, (4, 3, 3, 2), .22, (4, 5), 460, .66, .05, .35), 'tree_euca': (97, 6.4, .5, .24, .85, 4, (3, 3, 3, 2), .05, (4, 5), 760, .85, .30, 0), 'tree_open': (113, 2.3, .72, .26, .5, 4, (4, 3, 3, 2), .06, (4, 5, 5, 6), 820, .86, .06, .2)}
DRY = {'tree_thorn': .75, 'tree_euca': .35, 'tree_open': .3}; REACH = {'tree_thorn': 1.9, 'tree_open': 1.75}
def trees():
    for name in ([args[1]] if len(args) > 1 and args[1] in TREES else TREES):
        for lod, (frac, deep) in enumerate(((1, 4), (.36, 3), (.13, 2))):
            reset(); MATS['bark'] = ((.16, .12, .09), 0, .9, {}); MATS['foliage'] = ((.07, .15, .03), 0, .6, {}); seed, H, spread, tr, lift, lv, fork, lean, cells, cards, size, droop, flat = TREES[name]; wood, tips = grow(random.Random(seed), H, spread, tr, lift, lv, fork, lean, REACH.get(name, 1))
            keep = timber(random.Random(seed + 2), wood, deep, (700 if name == 'tree_young' else 3000, 900, 260)[lod]); cr = crown(random.Random(seed + 1), name, tips, cells, cards, size, droop, flat, DRY.get(name, 0), frac); out = name + ('_far%d' % lod if lod else ''); root = node(out, keep); me = root.data; me.shade_smooth()
            if name == 'tree_euca': me.materials.clear(); MATS['bark_pale'] = ((.55, .5, .42), 0, .8, {}); slot(root, 'bark_pale')
            cr.parent = root; tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons); print('TREE', out, tri(root), tri(cr), [round(x, 1) for x in cr.dimensions])
            if PREV and lod != 1:
                for n, f in (('foliage', OUT + '/Textures/foliage.png'), ('bark', ROOT + '/art/source/textures/bark_brown_02_diff.jpg')):
                    m = bpy.data.materials.get(n); nt = m.node_tree; b = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f); nt.links.new(t.outputs[0], b.inputs['Base Color']); n == 'foliage' and nt.links.new(t.outputs[1], b.inputs['Alpha'])
                if lod == 0: render(f'{PREV}/{out}_near.jpg', (-1.6, 3.2, 1.7), (0, 0, 2.2), res=(700, 900), lens=24, hdri=HD, samples=32)
                render(f'{PREV}/{out}.jpg', (-9, 14, 1.8), (0, 0, 4), res=(560, 560), lens=30, hdri=HD, samples=32)
            export(root, f'{OUT}/{out}.fbx')

def palm():
    """Coconut palm: ringed leaning trunk, arching fronds with drooping halves, a few nuts."""
    rnd = random.Random(6); MATS['bark'] = ((.2, .17, .13), 0, .9, {}); MATS['foliage'] = ((.07, .15, .03), 0, .6, {}); H = 8.6; pts = [Vector((.7 * (t / 6) ** 2, .1 * math.sin(t), H * t / 6 - .05)) for t in range(7)]; tr = tube('bark', pts, [.25, .17, .15, .14, .13], seg=12); top = pts[-1]; bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); cl = bm.loops.layers.color.new('Color')
    for k in range(26):
        a = k * 2.399 + rnd.uniform(-.2, .2); e = 1.25 - k * .078; L = 3.7 * rnd.uniform(.85, 1.1); d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0)); prev = None; shade_ = rnd.random(); droop = rnd.uniform(.8, 1.15)
        for j in range(9):
            t = j / 8; p = top + d * L * t * max(.35, math.cos(e * .75)) + Vector((0, 0, L * (t * math.sin(e) * .85 - droop * .85 * t * t))); w = .95; row = [bm.verts.new(p + s * w * x * (1 - .25 * abs(x) * t) + Vector((0, 0, -.42 * abs(x) * (.4 + t)))) for x in (-1, -.5, 0, .5, 1)]
            if prev:
                for i in range(4):
                    f = bm.faces.new((prev[i], prev[i + 1], row[i + 1], row[i])); f.smooth = True
                    for l, (u, v) in zip(f.loops, ((i / 4, (j - 1) / 8), ((i + 1) / 4, (j - 1) / 8), ((i + 1) / 4, j / 8), (i / 4, j / 8))): l[uvl].uv = (.75 + .25 * (.004 + .992 * u), .5 + .5 * (.004 + .992 * v)); l[cl] = (min(1, .35 + .8 * t), shade_, 0, 1)
            prev = row
    cr = from_bm(bm, 'palm_leaves', 0); slot(cr, 'foliage'); nuts = [ball('bark', top + Vector((.24 * math.cos(q), .24 * math.sin(q), -.28 - .1 * (q % 2))), (.13, .13, .16), seg=10) for q in range(7)]; root = node('palm', [tr] + nuts); me = root.data; uv = me.uv_layers.get('UVMap') or me.uv_layers.new(name='UVMap')
    for l in me.loops: v = me.vertices[l.vertex_index]; uv.data[l.index].uv = (math.atan2(v.normal.y, v.normal.x) / 6.283, v.co.z * .9)
    cr.parent = root; export(root, f'{OUT}/palm.fbx')

# ------------------------------------------------------------------ props
def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)
def tidy(obs, name, budget, height=None, turn=0, width=None):
    dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new(); ms = []
    for o in obs:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); off = len(ms); ms += [m for m in me.materials]
        for p in me.polygons: p.material_index += off
        bm.from_mesh(me)
    keep = [m for m in ms]
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    ob = from_bm(bm, name, 0); [ob.data.materials.append(m) for m in keep]; ob.data.transform(Matrix.Rotation(math.radians(turn), 4, 'Z')); xs = np.array([v.co for v in ob.data.vertices]); lo, hi = xs.min(0), xs.max(0); s = height / (hi[2] - lo[2]) if height else width / (hi[0] - lo[0]) if width else 1; ob.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])))
    n = tris(ob)
    if n > budget: md = ob.modifiers.new('d', 'DECIMATE'); md.ratio = budget / n; apply(ob)
    shade(ob, 45); return ob
def one_mat(ob, name): ob.data.materials.clear(); ob.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name)); [setattr(p, 'material_index', 0) for p in ob.data.polygons]
def tex(src, dst, vf=None): subprocess.run(FF + ['-i', src] + (['-vf', vf] if vf else []) + (['-pix_fmt', 'yuvj444p'] if '_nor' in dst else []) + ['-q:v', '3', f'{OUT}/Textures/{dst}'], check=True)
def show(ob, name, dist=2.4, z=.6):
    if PREV: h = max(ob.dimensions); render(f'{PREV}/{name}.jpg', (-h * dist * .7, -h * dist * .7, h * .9), (0, 0, ob.dimensions.z * .5), res=(480, 400), lens=45, hdri=HD, samples=16)
def glb_image(ob_mat, dst):
    """Saves the base colour picture of an imported glTF material."""
    b = next(n for n in ob_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); l = b.inputs['Base Color'].links
    if not l: return False
    n = l[0].from_node
    while n.type != 'TEX_IMAGE': n = next(i.links[0].from_node for i in n.inputs if i.links)
    im = n.image; tmp = f'{TW}/tmp_{os.path.basename(dst)}.png'; im.filepath_raw = tmp; im.file_format = 'PNG'; im.save(); tex(tmp, dst, "scale='min(2048,iw)':-2"); os.remove(tmp); return True
def ph(src, name, keep, budget, **k):
    reset(); bpy.ops.import_scene.fbx(filepath=f'{MOD}/{src}/{src}.fbx'); obs = [o for o in bpy.data.objects if o.type == 'MESH' and keep(o.name)]; ob = tidy(obs, name, budget, **k); one_mat(ob, 'prop_' + name); export(ob, f'{OUT}/{name}.fbx'); print('PROP', name, tris(ob), [round(x, 2) for x in ob.dimensions]); return ob
def props():
    w = args[1]
    if w == 'ac':
        ob = ph('exterior_aircon_unit', 'aircon', lambda n: n.endswith('rusted'), 1100, turn=float(args[2]) if len(args) > 2 and args[2][0] != '-' else 0); fs = glob.glob(f'{MOD}/exterior_aircon_unit/**/*rusted_01*', recursive=True); print(fs); tex(next(f for f in fs if '_diff' in f), 'aircon_diff.jpg'); tex(next(f for f in fs if '_nor' in f and 'exr' not in f), 'aircon_nor.jpg'); show(ob, 'aircon')
    if w == 'chair':
        ob = ph('plastic_monobloc_chair_01', 'chair', lambda n: True, 900); fs = glob.glob(f'{MOD}/plastic_monobloc_chair_01/**/*.*', recursive=True); tex(next(f for f in fs if '_diff' in f), 'chair_diff.jpg'); show(ob, 'chair')
    if w == 'tank':
        reset(); bpy.ops.import_scene.gltf(filepath=LIC + '/1745c92e.glb'); obs = [o for o in bpy.data.objects if o.type == 'MESH']; m = obs[0].data.materials[0]; glb_image(m, 'watertank_diff.jpg'); ob = tidy(obs, 'watertank', 900, height=1.35); 
        if PREV: show(ob, 'watertank')
        one_mat(ob, 'prop_watertank'); export(ob, f'{OUT}/watertank.fbx'); print('PROP tank', tris(ob), [round(x, 2) for x in ob.dimensions])
    if w == 'cow':
        reset(); bpy.ops.import_scene.gltf(filepath=LIC + '/c5782e43.glb'); obs = [o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.materials)]; print('MATS', [(o.name, o.data.materials[0].name, tris(o)) for o in obs]); glb_image(obs[0].data.materials[0], 'cow_diff.jpg'); ob = tidy(obs, 'cow', 7000, height=1.45); 
        if PREV: show(ob, 'cow')
        one_mat(ob, 'prop_cow'); export(ob, f'{OUT}/cow.fbx'); print('PROP cow', tris(ob), [round(x, 2) for x in ob.dimensions])
    if w == 'thela': thela()
    if w == 'pole': pole()
    if w == 'signal': signal()
    if w == 'shelter': shelter()

def pole():
    """Cast concrete electricity pole of the Hyderabad streets: tapering, square, with steel cross arms, porcelain, a street light, a grey fuse box, coils of cable and old bills tied round it."""
    MATS.update(oldconcrete=((.21, .195, .17), 0, .9, {}), galv=((.45, .46, .47), .8, .45, {}), insulator=((.3, .13, .07), 0, .3, {}), seat=((.02, .02, .02), 0, .6, {}), lampcase=((.6, .6, .6), .2, .4, {}), plate_white=((.8, .8, .78), 0, .5, {}), cloth_red=((.42, .05, .03), 0, .8, {}))
    reset(); shaft = cyl('oldconcrete', (0, 0, -.1), (0, 0, 8.3), .19, .115, seg=4); shaft.data.transform(Matrix.Rotation(math.pi / 4, 4, 'Z')); p = [shaft]
    p += [box('galv', (1.5, .07, .07), (0, .09, z), .008) for z in (7.45, 6.55)] + [cyl('insulator', (x, .09, 7.48), (x, .09, 7.66), .035, .028, seg=8, bevel=.006) for x in (-.45, -.15, .15, .45)] + [cyl('insulator', (x, .09, 6.58), (x, .09, 6.74), .03, seg=8) for x in (-.5, .5)] + [both(cyl('galv', (.6, .09, 7.42), (.08, .09, 6.95), .014, seg=6))]
    p += [box('galv', (.24, .15, .34), (.02, -.21, 1.75), .012), cyl('seat', (.02, -.19, 1.92), (.02, -.14, 5.4), .016, seg=6), tube('galv', [(.1, 0, 6.2), (.7, 0, 6.55), (1.5, 0, 6.62)], .025, seg=8), box('lampcase', (.5, .16, .07), (1.7, 0, 6.6), .02)]
    p += [torus('seat', (.05 + .03 * k, -.17 - .02 * k, 5.25 - .09 * k), .24 + .02 * k, .014, axis='Y', seg=16, rseg=5) for k in range(3)] + [torus('seat', (-.03, .19, 5.0), .2, .016, axis='Y', seg=16, rseg=5), box('galv', (.32, .05, .05), (0, -.12, 5.45), .005)]
    p += [box('plate_white', (.36, .012, .48), (.0, -.19, 2.62), .003), box('cloth_red', (.36, .013, .16), (.0, -.191, 2.80), .003), box('plate_white', (.012, .30, .40), (.18, 0, 2.2), .003)]
    r = node('pole', p); print('PROP pole', tris(r)); show(r, 'pole', 4); export(r, f'{OUT}/pole.fbx')

def signal():
    """Kerb pole with a primary head, and a cantilever arm over the lanes: galvanised steel, black hooded heads with backing boards."""
    MATS.update(galv=((.45, .46, .47), .8, .45, {}), signal_black=((.012, .012, .013), 0, .5, {}), paint_yellow=((.7, .5, .05), 0, .6, {}))
    def head(x, y, z):
        o = [box('signal_black', (.36, .20, 1.12), (x, y, z), .03), box('signal_black', (.62, .015, 1.40), (x, y + .09, z), .006), box('paint_yellow', (.66, .012, 1.44), (x, y + .10, z), .005)]
        for k in range(3):
            zz = z + .35 - k * .35; bm = bmesh.new(); n = 18
            for r0, r1 in ((.150, .150),): # hood: open below
                a0 = [bm.verts.new((x + r0 * math.sin(a), y - .10, zz + r0 * math.cos(a))) for a in [(-2.2 + 4.4 * i / n) for i in range(n + 1)]]; a1 = [bm.verts.new((x + r1 * math.sin(a), y - .10 - .24 * (1 if abs(a) < 1.2 else .55), zz + r1 * math.cos(a))) for a in [(-2.2 + 4.4 * i / n) for i in range(n + 1)]]
                for i in range(n): bm.faces.new((a0[i], a0[i + 1], a1[i + 1], a1[i]))
            h = from_bm(bm, 'hood', 40); slot(h, 'signal_black'); solid(h, .006); o.append(h); o.append(cyl('signal_black', (x, y - .10, zz), (x, y - .115, zz), .145, seg=24))
        return o
    for name, arm in (('signal', False), ('signal_arm', True)):
        reset(); o = [box('concrete', (.6, .6, .16), (0, 0, .05), .03), cyl('galv', (0, 0, 0), (0, 0, .03), .2, seg=12), cyl('galv', (0, 0, 0), (0, 0, 6.3 if arm else 3.7), .10 if arm else .06, .07 if arm else .055, seg=14), box('galv', (.42, .30, .95), (.02, .42, .72), .02)] + [cyl('galv', (sx * .13, sy * .13, .03), (sx * .13, sy * .13, .07), .02, seg=6) for sx in (-1, 1) for sy in (-1, 1)] + head(0, -.17, 3.0) + [cyl('paint_yellow', (0, 0, .5 + k * .5), (0, 0, .75 + k * .5), .105 if arm else .063, seg=14) for k in range(3)]
        if arm: o += [tube('galv', [(0, 0, 6.0), (1.2, 0, 6.35), (5.2, 0, 6.5)], [.06, .05, .04], seg=10)] + head(4.6, -.08, 5.9) + [cyl('galv', (4.6, 0, 5.9), (4.6, 0, 6.5), .025, seg=8)]
        r = node(name, o); print('PROP', name, tris(r)); show(r, name, 1.6); export(r, f'{OUT}/{name}.fbx')

def thela():
    """Four-wheeled push cart (thela): planked bed on bicycle wheels, bamboo posts and a cloth, sold from as a fruit stall and as a snack stall."""
    MATS.update(plank=((.20, .11, .06), 0, .8, {}), bamboo=((.45, .32, .15), 0, .6, {}), cloth_blue=((.03, .10, .30), 0, .8, {}), cloth_red=((.42, .05, .03), 0, .8, {}), mango=((.72, .30, .02), 0, .45, {}), apple=((.45, .03, .02), 0, .3, {}), guava=((.35, .45, .08), 0, .45, {}), banana=((.75, .50, .04), 0, .5, {}), sack=((.35, .26, .16), 0, .9, {}))
    for name, cloth in (('thela_fruit', 'cloth_blue'), ('thela_food', 'cloth_red')):
        reset(); rnd = random.Random(3 if 'fruit' in name else 9); o = [box('plank', (2.0, .118, .035), (0, -.5 + k * .125, .80 + rnd.uniform(-.004, .004)), .004) for k in range(9)] + [box('plank', (.07, 1.1, .08), (x, 0, .745), .006) for x in (-.8, 0, .8)] + [box('plank', (2.05, .06, .10), (0, y, .75), .006) for y in (-.46, .46)] + [box('plank', (2.04, .025, .07), (0, y, .85), .004) for y in (-.56, .56)]
        for x in (-.62, .62):
            o.append(cyl('steel', (x, -.56, .33), (x, .56, .33), .014, seg=8)); o += [tube('steel', [(x - .16, y, .74), (x, y, .36), (x + .16, y, .74)], .012, seg=6, sub=1) for y in (-.44, .44)]
            for y in (-.52, .52): o += [torus('rubber', (0, 0, 0), .315, .017, seg=28, rseg=6), torus('steel', (0, 0, 0), .295, .009, seg=28, rseg=5), cyl('steel', (-.03, 0, 0), (.03, 0, 0), .025, seg=10)] + [cyl('steel', (0, 0, 0), (0, .29 * math.cos(a), .29 * math.sin(a)), .0022, seg=3) for a in [k * math.pi / 9 for k in range(18)]]; [w.data.transform(Matrix.Translation((x, y, .33)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')) for w in o[-21:]]
        o += [cyl('bamboo', (x, y, .72), (x * 1.02, y, 2.12 if y < 0 else 2.36), .018, .015, seg=8) for x in (-.95, .95) for y in (-.52, .52)] + [cyl('bamboo', (-1.05, y, 2.1 if y < 0 else 2.34), (1.05, y, 2.1 if y < 0 else 2.34), .014, seg=6) for y in (-.52, .52)]
        rows = [[Vector((x, y, 2.12 + (y + .52) / 1.04 * .24 - .06 * math.sin(math.pi * (x + 1.2) / 1.2) ** 2 * math.sin(math.pi * (y + .85) / 1.7) + rnd.uniform(-.008, .008))) for x in np.linspace(-1.2, 1.2, 17)] for y in np.linspace(-.85, .85, 9)]; rows = [[p + Vector((0, -.02, -.17 - .03 * math.sin(i * 1.9))) for i, p in enumerate(rows[0])]] + rows; o.append(solid(loft(cloth, rows, closed=False, sub=1, cap=False), .004))
        def heap(m, cx, cy, rx, ry, r, n, tall, squash=1):
            for k in range(n):
                a, q = rnd.uniform(0, 6.28), math.sqrt(rnd.random()); z = .83 + r * .8 + tall * (1 - q ** 1.5) * rnd.uniform(.6, 1); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r * rnd.uniform(.9, 1.1)); b = from_bm(bm, 'f', 0); slot(b, m); b.data.transform(Matrix.Translation((cx + math.cos(a) * q * rx, cy + math.sin(a) * q * ry, z)) @ euler((rnd.uniform(0, 360), rnd.uniform(0, 360), 0)) @ Matrix.Diagonal((1, 1, squash, 1))); o.append(b)
        if 'fruit' in name:
            heap('mango', -.62, -.1, .30, .40, .042, 46, .16, 1.25); heap('apple', .02, -.1, .28, .40, .037, 46, .15); heap('guava', .64, -.18, .26, .30, .036, 34, .12)
            for h in range(7):
                hx = -.8 + h * .24
                for k in range(8): a = -1 + k * .28; o.append(tube('banana', [(hx + .02 * math.cos(a), .50, 2.02 - .02 * k), (hx + .07 * math.cos(a), .45 - .05 * math.sin(a + 1), 1.96 - .025 * k), (hx + .06 * math.cos(a), .42, 1.89 - .025 * k)], [.009, .016, .007], seg=6, sub=2))
            o += [cyl('steel', (.62, .32, .83), (.62, .32, .90), .10, seg=14), box('steel', (.26, .22, .02), (.62, .32, .92), .005), box('sack', (.4, .3, .24), (-.1, .30, .95), .08, seg=3)]
        else:
            o += [box('steel', (1.5, .025, .42), (-.1, -.53, 1.05), .004), cyl('steel', (-.45, 0, .84), (-.45, 0, .97), .05, seg=12), torus('steel', (-.45, 0, .97), .13, .012, axis='Z', seg=20, rseg=6), cyl('black', (-.45, 0, .98), (-.45, 0, 1.08), .14, .25, seg=24), cyl('mango', (-.45, 0, 1.055), (-.45, 0, 1.06), .22, seg=24), cyl('steel', (.18, .1, .84), (.18, .1, 1.12), .17, seg=22, bevel=.01), cyl('steel', (.18, .1, 1.12), (.18, .1, 1.15), .175, .03, seg=22), cyl('steel', (.62, .1, .84), (.62, .1, 1.05), .14, seg=20, bevel=.01), cyl('red', (-.62, 0, .02), (-.62, 0, .52), .155, seg=18, bevel=.04)]
            heap('banana', .75, -.25, .12, .12, .03, 22, .08, .7); o += [cyl('steel', (x, .38, .84 + k * .012), (x, .38, .85 + k * .012), .11, seg=16) for x in (-.05, .25) for k in range(7)] + [cyl('cloth_red', (x, -.38, .84), (x, -.38, 1.02), .035, .02, seg=10) for x in (.35, .45)]
        r = node(name, o); print('PROP', name, tris(r)); show(r, name, 2.0); export(r, f'{OUT}/{name}.fbx')

def shelter():
    """Municipal bus shelter: steel frame, curved sheet roof, perforated back, bench."""
    MATS.update(galv=((.45, .46, .47), .8, .45, {}), concrete=((.42, .4, .37), 0, .9, {}), shelter_blue=((.03, .12, .32), 0, .4, {}), shelter_glass=((.5, .55, .55), 0, .1, {'alpha': .35})); W, D = 6.4, 1.7; o = [box('concrete', (W + .4, D + .5, .16), (0, 0, .08), .02)]
    for x in (-W / 2 + .2, 0, W / 2 - .2): o += [tube('galv', [(x, .62, .1), (x, .62, 2.2), (x, .45, 2.62), (x, -.1, 2.78), (x, -.85, 2.70)], .045, seg=10), cyl('galv', (x, .62, 1.9), (x, -.3, 2.72), .02, seg=8), cyl('galv', (x, .62, .16), (x, .62, .2), .1, seg=10)]
    prof = [(.85, 2.50), (.5, 2.72), (0, 2.84), (-.5, 2.84), (-1.0, 2.74)]; roof = loft('shelter_blue', [[(x, y, z + .012 * (1 if int(k) % 2 else -1)) for y, z in prof] for k, x in enumerate(np.linspace(-W / 2 - .15, W / 2 + .15, 65))], closed=False, sub=0, cap=False); o.append(solid(roof, .008))
    o += [box('galv', (W, .03, .05), (0, .62, z), .005) for z in (.75, 1.45, 2.1)] + [box('shelter_glass', (W / 2 - .3, .008, 1.25), (s * W / 4, .62, 1.42), .002) for s in (-1, 1)] + [box('galv', (W * .8, .06, .03), (0, .18 + k * .085, .50), .008) for k in range(5)] + [cyl('galv', (x, .35, .16), (x, .35, .49), .03, seg=8) for x in (-2, 0, 2)] + [box('shelter_blue', (W + .2, .05, .42), (0, -1.02, 2.78), .01)]
    r = node('shelter', o); print('PROP shelter', tris(r)); show(r, 'shelter', 1.7); export(r, f'{OUT}/shelter.fbx')

def frond():
    """Coconut frond, seen flat: many narrow leaflets hanging from a midrib."""
    rnd = random.Random(8); sc = bpy.context.scene; ms = []
    for v in range(5): m = bpy.data.materials.new(f'f{v}'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); k = rnd.uniform(.6, 1.3); e.inputs[0].default_value = (.085 * k * rnd.uniform(.9, 1.4), .15 * k, .035 * k, 1); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0]); ms.append(m)
    def strip(a, b, w, z, mt):
        a, b = Vector(a), Vector(b); d = b - a; n = Vector((-d.y, d.x)).normalized() if False else Vector((-d.y, d.x, 0)).normalized(); bm = bmesh.new(); prev = None
        for i in range(7): t = i / 6; p = a + d * t + Vector((0, -.05 * d.length * t * t * 2, z)); q = w * (math.sin(math.pi * (.1 + .9 * t)) ** .6 if t < 1 else .02); r = (bm.verts.new(p + n * q), bm.verts.new(p - n * q)); prev and bm.faces.new((prev[0], prev[1], r[1], r[0])); prev = r
        ob = from_bm(bm, 's', 0); ob.data.materials.append(mt)
    for k in range(74):
        t = k / 74; y = -.49 + .96 * t; L = .47 * (math.sin(math.pi * (.10 + .86 * t))) ** .55
        for s in (-1, 1): a = 1.28 - .95 * t ** 2 + rnd.uniform(-.09, .09); strip((0, y, 0), (s * math.sin(a) * L, y + math.cos(a) * L * .9, 0), .0062 * rnd.uniform(.8, 1.3), rnd.uniform(.01, .05), rnd.choice(ms))
    strip((0, -.5, .06), (0, .5, .06), .008, .01, ms[0]); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.06; cam.location = (0, 0, 3); sc.render.engine = 'CYCLES'; sc.cycles.samples = 32; sc.cycles.use_denoising = False; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 1024; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = TW + '/frond.png'; bpy.ops.render.render(write_still=True); print('FROND')
MATS.update(concrete=((.42, .4, .37), 0, .9, {}))
reset(); globals()[args[0]]()
