from lib import *

def car(name, L, W, H, st, wheels, r, belt_tail, lights, style='steel', roof_rails=False, plate='plate_white'):
    """st rows: (y, z_low, z_belt, half_width, z_top, half_top, tag). Tags describe the span to the next row:
    b body, w windscreen, g side glass, p pillar, r rear screen."""
    secs = []
    for y, zl, zb, hw, zt, ht, tag in st:
        hood = zt - zb < .06
        half = [(hw * .86, zl), (hw * .975, zl + .05), (hw, zl + (zb - zl) * .42), (hw * .992, zl + (zb - zl) * .8), (hw * .955, zb)]
        half += [(ht, zt - (.012 if hood else .055)), (ht * .86, zt), (ht * .45, zt + .018)]
        secs.append([(x, y, z) for x, z in half] + [(0, y, half[-1][1] + .006)] + [(-x, y, z) for x, z in half[::-1]] + [(0, y, zl)])
    bm = bmesh.new(); rings = [[bm.verts.new(p) for p in s] for s in secs]; n = len(rings[0]); names = ['paint', 'glass', 'gap']
    crease = bm.edges.layers.float.new('crease_edge')
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        tag = st[i][6]
        for k in range(n):
            f = bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])); side = k in (4, 11); top = 5 <= k <= 10
            f.material_index = 1 if (side and tag in 'g') or (top and tag in 'wr') else 2 if (side and tag == 'p') or k in (16, 17) else 0
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for e in bm.edges:
        ms = {f.material_index for f in e.link_faces}
        if len(ms) > 1: e[crease] = .75
        elif {v.co.z for v in e.verts} and all(any(abs(v.co.x) == abs(s[4][0]) and v.co.y == s[4][1] for s in secs) for v in e.verts): e[crease] = .45
    ob = from_bm(bm, name, 0); [slot(ob, m) for m in names]
    md = ob.modifiers.new('s', 'SUBSURF'); md.levels = 2; apply(ob)
    y0, y1 = st[0][0], st[-1][0]  # front, rear
    fz, rz, hw = lights
    # lamps, grille, bumpers and shut lines follow the curved skin
    for s in (1, -1):
        X = lambda a, b: ((a, b) if s > 0 else (-b, -a))
        a, b = X(hw * .56, hw * 1.1); paint_region(ob, 'lamp', (a, y0 - .42, fz), (b, None, fz + .15))
        a, b = X(hw * .74, hw * 1.1); paint_region(ob, 'lamp_red', (a, None, rz), (b, y1 + .2, rz + belt_tail))
        a, b = X(hw * .62, hw * .8); paint_region(ob, 'lamp', (a, y0 - .25, .36), (b, None, .44))
    paint_region(ob, 'gap', (-hw * .5, y0 - .3, fz + .01), (hw * .5, None, fz + .11)); paint_region(ob, 'gap', (-hw * .55, y0 - .3, .3), (hw * .55, None, .46))
    paint_region(ob, 'black', (None, None, None), (None, None, .27)); paint_region(ob, 'black', (None, None, None), (None, y1 + .25, .36))
    doors = [s[0] for s in st if s[6] == 'p']
    fd = st[[s[6] for s in st].index('w')][0] - .22
    for y in [fd] + doors: paint_region(ob, 'gap', (None, y - .004, .3), (None, y + .004, H * .62), lambda c, n: abs(c.x) > hw * .8)
    paint_region(ob, 'gap', (None, st[2][0] - .008, .5), (None, st[2][0] - .001, H), lambda c, n: False)
    for wy in wheels: cut(ob, cyl('gap', (-W, wy, r + .005), (W, wy, r + .005), r + .055, seg=40))
    parts = [ob]
    for d, nx in zip([fd] + doors, doors + [0]):
        if nx: parts += both(box('black' if style == 'steel' else 'paint', (.03, .15, .024), (hw * 1.0, nx + .16, H * .56), .008))
    parts += both(node('m', [ball('paint', (hw + .1, fd + .06, H * .64), (.1, .05, .065), sq=.8), box('black', (.1, .04, .03), (hw + .01, fd + .07, H * .62))]))
    for s in both(box('mirror', (.15, .004, .095), (hw + .1, fd + .018, H * .64), .004)): parts.append(s)
    parts += [box(plate, (.5, .012, .11), (0, y0 + .012, .5), .003), box(plate, (.5, .012, .11), (0, y1 - .012, .62 if H > 1.4 else .72), .003)]
    parts += both(box('black', (.02, .5, .012), (.36, st[0][0] - 1.02, st[4][2] + .06), .003, rot=(0, 0, 78)))
    # simple cabin so the glass is not empty
    cab = [s for s in st if s[6] in 'gp']; ya, yb = cab[0][0], cab[-1][0]
    parts += [box('interior', (hw * 1.7, ya - yb + .3, .3), (0, (ya + yb) / 2, .5), .04), box('interior', (hw * 1.7, .3, .2), (0, ya + .12, st[4][2] - .04), .06)]
    for x in (-.36, .36):
        for y in (ya - .72, ya - 1.6)[:2 if H > 1.5 else 1]: parts += [box('seat', (.46, .14, .62), (x, y, .92), .06, rot=(-12, 0, 0)), box('seat', (.26, .09, .16), (x, y - .1, 1.28 if H > 1.4 else 1.22), .04)]
    if roof_rails: parts += both(tube('black', [(st[5][5] * .86, ya - .25, H - .06), (st[5][5] * .88, ya - .35, H + .005), (st[5][5] * .88, yb + .2, H + .005), (st[5][5] * .86, yb + .08, H - .07)], .014, sub=3))
    root = node(name, parts)
    for i, wy in enumerate(wheels):
        for s, t in ((-1, 'L'), (1, 'R')): put_wheel(f'Wheel_{"FR"[i]}{t}', (s * (hw - .1), wy, r), root, r=r, w=.185, style=style, side=s)
    empty('Light_Head', (0, y0, fz + .07), root); empty('Light_Brake', (0, y1, rz + .06), root); return root

def hatchback():
    return car('hatchback', 3.65, 1.62, 1.52, [
        (1.80, .30, .62, .62, .64, .50, 'b'), (1.72, .22, .74, .74, .76, .62, 'b'), (1.35, .19, .87, .80, .90, .68, 'b'), (.95, .18, .95, .81, .99, .69, 'w'),
        (.22, .18, .97, .82, 1.45, .60, 'g'), (-.22, .18, .98, .82, 1.51, .62, 'p'), (-.30, .18, .98, .82, 1.515, .62, 'g'), (-1.05, .18, 1.0, .82, 1.50, .61, 'b'), (-1.38, .19, 1.02, .81, 1.46, .59, 'r'),
        (-1.72, .24, 1.0, .76, 1.06, .62, 'b'), (-1.82, .32, .82, .70, .86, .56, 'b')], (1.18, -1.2), .285, .2, (.66, .78, .78))

def sedan():
    return car('sedan', 4.3, 1.7, 1.47, [
        (2.12, .30, .60, .66, .62, .52, 'b'), (2.03, .21, .72, .78, .74, .64, 'b'), (1.55, .18, .84, .83, .87, .70, 'b'), (1.02, .17, .92, .845, .96, .71, 'w'),
        (.22, .17, .95, .85, 1.40, .60, 'g'), (-.28, .17, .96, .85, 1.46, .61, 'p'), (-.36, .17, .96, .85, 1.46, .61, 'g'), (-1.02, .17, .97, .85, 1.42, .59, 'r'),
        (-1.55, .18, 1.0, .84, 1.04, .66, 'b'), (-2.02, .22, .97, .80, 1.0, .64, 'b'), (-2.14, .32, .80, .74, .84, .58, 'b')], (1.32, -1.3), .3, .15, (.62, .78, .82), 'alloy')

def suv():
    return car('suv', 4.55, 1.82, 1.8, [
        (2.24, .36, .78, .74, .80, .60, 'b'), (2.16, .28, .94, .86, .97, .74, 'b'), (1.72, .25, 1.06, .90, 1.10, .78, 'b'), (1.12, .24, 1.10, .91, 1.15, .79, 'w'),
        (.52, .24, 1.12, .91, 1.70, .68, 'g'), (-.02, .24, 1.12, .91, 1.78, .70, 'p'), (-.11, .24, 1.12, .91, 1.785, .70, 'g'), (-.92, .24, 1.13, .91, 1.79, .70, 'p'), (-1.02, .24, 1.13, .91, 1.785, .70, 'g'), (-1.75, .24, 1.13, .90, 1.75, .68, 'b'),
        (-1.98, .25, 1.13, .89, 1.70, .66, 'r'), (-2.2, .30, 1.10, .85, 1.16, .70, 'b'), (-2.27, .40, .90, .80, .94, .64, 'b')], (1.4, -1.38), .345, .26, (.82, .86, .88), 'alloy', True)
