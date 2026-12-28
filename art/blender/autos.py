"""Hyderabad auto-rickshaw built from the public dimensions of a compact three-wheeler: 2635 long, 1300 wide, 1700 high, wheelbase 2000 mm.
Front +Y, ground z = 0. The player's version adds the full cockpit."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import numpy as np
for n, c in {'auto_deco': ((.8, .6, .2), 0, .45, {}), 'auto_canvas': ((.74, .36, .018), 0, .55, {}), 'auto_quilt': ((.10, .012, .015), 0, .5, {}), 'plate': ((.8, .8, .78), 0, .4, {}), 'gauge_auto': ((.8, .8, .75), 0, .4, {}), 'dash': ((.022, .022, .024), 0, .62, {}), 'flower': ((.85, .25, .015), 0, .8, {}), 'leaf': ((.05, .16, .02), 0, .7, {}), 'brass': ((.72, .46, .13), 1, .3, {}), 'dash_grey': ((.10, .10, .11), 0, .7, {})}.items(): MATS.setdefault(n, c)
CELL = {'meter': (0, 0, 512, 256), 'lamp': (512, 0, 256, 256), 'permit': (768, 0, 256, 256), 'slogan': (0, 256, 1024, 160), 'banner': (0, 416, 1024, 96), 'icons': (0, 512, 512, 128), 'seats': (512, 512, 512, 128), 'towel': (0, 640, 384, 384), 'quilt': (384, 640, 384, 384), 'petals': (768, 640, 256, 384)}
FW, RW = (0, 1.09, .2), (.52, -.91, .2)

def deco(cell, w, h, loc, rot=(0, 0, 0), bow=0, n=1):
    """A printed panel facing -Y, w wide and h high, optionally bowed round a windscreen."""
    x0, y0, cw, ch = CELL[cell]; bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); row = [[bm.verts.new((w * (i / n - .5), bow * (2 * i / n - 1) ** 2, h * (j - .5))) for i in range(n + 1)] for j in (0, 1)]
    for i in range(n):
        f = bm.faces.new((row[0][i], row[0][i + 1], row[1][i + 1], row[1][i]))
        for l, (a, b) in zip(f.loops, ((i / n, 0), ((i + 1) / n, 0), ((i + 1) / n, 1), (i / n, 1))): l[uv].uv = ((x0 + 3 + a * (cw - 6)) / 1024, 1 - (y0 + ch - 3 - b * (ch - 6)) / 1024)
    ob = from_bm(bm, 'deco', 0); slot(ob, 'auto_deco'); ob.data.transform(Matrix.Translation(loc) @ euler(rot)); return ob

def boxuv(items, k=1.0):
    """Metre-scaled UVs for parts that have none."""
    for ob in flat(items):
        if ob is None or ob.data.uv_layers: continue
        l = ob.data.uv_layers.new(name='UVMap').data
        for p in ob.data.polygons:
            n = p.normal; ax = max(range(3), key=lambda i: abs(n[i])); a, b = ((1, 2), (0, 2), (0, 1))[ax]
            for i in p.loop_indices: v = ob.data.vertices[ob.data.loops[i].vertex_index].co; l[i].uv = (v[a] * k, v[b] * k)
    return items

def smoothstep(a, b, x): t = min(max((x - a) / (b - a), 0), 1); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def table(rows, z):
    """Linear lookup in rows of (z, values...)."""
    for a, b in zip(rows, rows[1:]):
        if z <= b[0]: t = max(0, (z - a[0]) / (b[0] - a[0])); return [lerp(p, q, t) for p, q in zip(a[1:], b[1:])]
    return rows[-1][1:]

def shield(z, n=17):
    """Plan curve of the front panel at height z, left to right, bulging round the headlamp."""
    hw, y, side = table([(.34, .34, 1.10, .82), (.45, .43, 1.20, .86), (.60, .53, 1.235, .92), (.75, .59, 1.225, .955), (.88, .61, 1.195, .965), (.95, .615, 1.165, .965)], z); out = []
    for k in range(n):
        u = 2 * k / (n - 1) - 1; nose = .055 * math.exp(-(u / .33) ** 2) * math.exp(-((z - .68) / .17) ** 2); out.append((hw * math.copysign(1 - (1 - abs(u)) ** 1.35, u), side + (y - side) * (1 - abs(u) ** 2.6) + nose, z))
    return out

def screen(u, v, off=0):
    """Point on the windscreen surface, u across (-1..1), v up (0..1)."""
    return Vector((u * lerp(.590, .575, v), lerp(1.150, .930, v) - lerp(.175, .13, v) * abs(u) ** 2.3 + off, lerp(.945, 1.515, v)))
def rounded(u0, v0, u1, v1, r=.12, n=6):
    out = []
    for cu, cv, a in ((u1 - r, v1 - r * 1.05, 0), (u0 + r, v1 - r * 1.05, 90), (u0 + r, v0 + r * 1.05, 180), (u1 - r, v0 + r * 1.05, 270)):
        arc = [(cu + r * math.cos(math.radians(a + 90 * k / n)), cv + r * 1.05 * math.sin(math.radians(a + 90 * k / n))) for k in range(n + 1)]
        if out: p, q = out[-1], arc[0]; out += [(lerp(p[0], q[0], t / 6), lerp(p[1], q[1], t / 6)) for t in range(1, 6)]
        out += arc
    p, q = out[-1], out[0]; return out + [(lerp(p[0], q[0], t / 6), lerp(p[1], q[1], t / 6)) for t in range(1, 6)]

def hoop(y, hw, zc, top, n=15):
    out = []
    for k in range(n): t = math.pi * (1 - k / (n - 1)); c, s = math.cos(t), math.sin(t); out.append((hw * math.copysign(abs(c) ** .40, c), y, zc + (top - zc) * abs(s) ** .62))
    return out
def tub(z, hw, front, back, r=.13, n=6):
    """U-shaped plan curve of the rear body, left front edge round the back to the right front edge."""
    left = [(-hw, lerp(front, back + r, k / 5), z) for k in range(6)] + [(-hw + r * (1 - math.cos(a)), back + r * (1 - math.sin(a)), z) for a in [math.pi / 2 * k / n for k in range(1, n + 1)]]
    mid = [(lerp(-hw + r, hw - r, k / 8), back, z) for k in range(1, 8)]; return left + mid + [(-x, y, q) for x, y, q in left[::-1]]

def body(low, top, canvas, player):
    p = []
    # front panel with a pressed edge, windscreen frame, glass and seal
    sh = solid(loft(low, [shield(z) for z in (.34, .40, .50, .60, .68, .76, .85, .92, .95)], closed=False, sub=2), .010); p.append(sh); p += [tube('black', [Vector(q) + Vector((0, .003, 0)) for q in shield(.40)], .009, sub=2, seg=8)]
    p += [box('gap', (.20, .012, .012), (0, 1.262 - .01 * k, .835 - k * .022), .003) for k in range(3)] # vents under the screen
    ro, ri = rounded(-1.03, -.03, 1.03, 1.02, .16), rounded(-.915, .085, .915, .90, .17); ring = [[screen(u, v, o) for u, v in s] for s, o in ((ro, -.022), (ro, .018), (ri, .012), (ri, -.024), (ro, -.022))]; p.append(loft(top, ring, sub=2, cap=False, smooth=60)); seal = [screen(u, v, -.006) for u, v in ri]; p.append(tube('black', seal + [seal[0], seal[1]], .010, sub=1, seg=8, cap=False))
    if not player: p.append(loft('glass', [[screen(u, lerp(.07, .92, v / 6)) for u in [-.93 + 1.86 * k / 12 for k in range(13)]] for v in range(7)], closed=False, sub=0))
    p += [tube('black', [screen(.0, .10, .03), screen(-.12, .28, .032), screen(-.30, .52, .03)], .005, sub=3), tube('rubber', [screen(-.10, .14, .028), screen(-.50, .74, .022)], .006, sub=2)]  # wiper
    # headlamp, indicators, wheel cover
    p += [torus('chrome', (0, 1.300, .68), .083, .010, 'Y', seg=40), ball('lamp', (0, 1.288, .68), (.080, .034, .080), seg=32), cyl('black', (0, 1.22, .68), (0, 1.285, .68), .086, .088, seg=32), both(cyl('black', (.36, 1.14, .74), (.365, 1.205, .74), .030, .034, seg=20)), both(ball('lamp_amber', (.366, 1.207, .74), (.031, .018, .031)))]
    mg = [[(math.sin(a) * w, FW[1] + math.sin(b) * R, FW[2] + math.cos(b) * R - abs(math.sin(a)) ** 3 * .07) for a in [-1.45 + 2.9 * k / 8 for k in range(9)]] for b, R, w in [(math.radians(d), .245, .085) for d in (-62, -40, -15, 10, 35, 58, 74)]]; p.append(solid(loft(low, mg, closed=False, sub=2), .006))
    p += [both(tube('steel', [(.075, FW[1], .2), (.078, FW[1] - .05, .34), (.03, FW[1] - .06, .48)], .017)), cyl('black', (0, FW[1] - .06, .40), (0, .97, .66), .030), both([torus('steel', (.078, FW[1] - .028 - .002 * k, .25 + .013 * k), .019, .0035, 'Z', seg=16, rseg=5) for k in range(8)])]
    # floor, sills, door posts
    p += [box('black', (1.10, 1.62, .035), (0, .16, .33), .006), both(box(low, (.05, 1.30, .075), (.585, .26, .335), .018)), both(tube(low, [(.600, .955, .93), (.592, .90, .70), (.575, .84, .45), (.57, .82, .35)], .022, sub=4)), [box('rubber', (.98, .012, .006), (0, -.05 + .045 * k, .351), 0) for k in range(17)]]
    # rear body with wheel arches, waist bead and louvres
    ls = [(.30, .600, -.30, -1.205), (.36, .628, -.31, -1.225), (.50, .645, -.36, -1.238), (.68, .648, -.45, -1.245), (.82, .642, -.53, -1.240), (.90, .634, -.56, -1.232)]; rb = solid(loft(low, [tub(*l) for l in ls], closed=False, sub=2), .014)
    for s in (1, -1): cut(rb, cyl('gap', (s * .50, RW[1], .2), (s * .80, RW[1], .2), .262, seg=48))
    p.append(rb); p += [both(tube(low, [(.640 - .02 * max(0, math.cos(math.radians(a))) ** 4 * 0, RW[1] + .262 * math.cos(math.radians(a)), .2 + .262 * math.sin(math.radians(a))) for a in range(24, 157, 11)], .010, sub=2, seg=8)), tube('black', [Vector(q) + Vector((math.copysign(.004, q[0]), -.002, 0)) for q in tub(.90, .636, -.56, -1.234)], .013, sub=2, seg=8), tube(low, tub(.70, .652, -.46, -1.249), .007, sub=2, seg=6)]
    for z in [.44 + .034 * k for k in range(7)]: p += [box('gap', (.52, .016, .014), (0, -1.250, z), .003), box(low, (.54, .018, .010), (0, -1.257, z + .013), .004)]
    p += [box('black', (1.05, .05, .24), (0, -1.16, .28), .01), both(box('rubber', (.17, .008, .20), (.52, -1.20, .20), .003)), deco('slogan', .86, .134, (0, -1.2525, .795))]
    # lamps, plate, bumper
    p += [both([box('black', (.125, .035, .215), (.545, -1.226, .60), .012, rot=(0, 0, 10)), box('lamp_red', (.105, .03, .085), (.546, -1.243, .652), .010, rot=(0, 0, 10)), box('lamp_amber', (.105, .03, .050), (.546, -1.243, .577), .008, rot=(0, 0, 10)), box('lamp', (.105, .03, .036), (.546, -1.243, .528), .008, rot=(0, 0, 10))])]
    pl = box('plate', (.34, .008, .085 * 2), (0, -1.262, .575), .003); l = pl.data.uv_layers.new(name='UVMap').data
    for q in pl.data.loops: v = pl.data.vertices[q.vertex_index].co; l[q.index].uv = (.5 + v.x / .34, .5 + (v.z - .575) / .17)
    p += [pl, tube('steel', [(-.60, -1.18, .33), (-.60, -1.29, .33), (-.40, -1.315, .33), (.40, -1.315, .33), (.60, -1.29, .33), (.60, -1.18, .33)], .019, sub=5), both(tube('steel', [(.33, -1.315, .33), (.33, -1.315, .40), (.33, -1.24, .42)], .012, sub=4)), box('lamp_red', (.05, .012, .03), (-.28, -1.258, .70), .004)]
    # canvas hood: roof, rear quarters, back wall with a clear window, piping over the hoops
    hw = lambda y: .612 + .030 * smoothstep(.95, .3, y) - .10 * smoothstep(-1.10, -1.27, y); tp = lambda y: 1.615 + .085 * smoothstep(1.0, .30, y) - .035 * smoothstep(-.7, -1.1, y) - .16 * smoothstep(-1.10, -1.30, y)
    ys = (.965, .93, .82, .62, .34, .10, -.20, -.50, -.80, -1.02, -1.13, -1.19, -1.225, -1.243); sag = lambda y: .010 * abs(math.sin((y - .34) / .47 * math.pi)) if y < .7 else 0
    roof = solid(loft(canvas, [hoop(y, hw(y), 1.425 - .02 * smoothstep(.9, .2, y), tp(y) - sag(y)) for y in ys], closed=False, sub=2), .010); p.append(roof)
    p.append(solid(loft(canvas, [tub(z, w, f, b) for z, w, f, b in ((.89, .640, -.555, -1.238), (1.05, .652, -.60, -1.250), (1.22, .650, -.62, -1.252), (1.38, .642, -.62, -1.246), (1.47, .625, -.62, -1.232))], closed=False, sub=2), .008)); paint_region(p[-1], 'glass', (-.30, None, 1.085), (.30, -1.2, 1.325))
    p.append(tube('black', [(x, -1.258, z) for x, z in ((-.30, 1.085), (.30, 1.085), (.315, 1.10), (.315, 1.31), (.30, 1.325), (-.30, 1.325), (-.315, 1.31), (-.315, 1.10), (-.30, 1.085))], .010, sub=1, seg=8))
    for y in (.34, -.13, -.62, -1.10): p.append(tube(canvas if y != .34 else 'black', [(a * 1.006, b, c + .003) for a, b, c in hoop(y, hw(y), 1.41, tp(y))], .008, sub=2, seg=8))
    p += [both(tube('black', [(hw(y) + .004, y, 1.425 - .02 * smoothstep(.9, .2, y)) for y in (.95, .7, .4, 0, -.3, -.62)], .010, sub=2, seg=8)), both(tube('black', [(.650, -.562, .90), (.660, -.605, 1.05), (.660, -.625, 1.22), (.650, -.625, 1.40)], .009, sub=3, seg=8)), tube('black', [(a, b + .012, c - .004) for a, b, c in hoop(.965, hw(.965), 1.43, tp(.965))], .012, sub=2, seg=8)]
    # header between the screen and the hood
    top_ = hoop(.955, hw(.965) - .006, 1.425, tp(.965) - .008, 25); p.append(solid(loft(top, [[(max(-.585, min(.585, x)) * lerp(1, .985, v), lerp(screen(max(-1, min(1, x / .575)), 1.0).y, .955, v), lerp(min(1.505, z - .004), z, v)) for x, _, z in top_] for v in (0, .5, 1)], closed=False, sub=1), .006))
    # frame inside, partition, seats
    p += [both(tube('black', [(.585, -.16, .35), (.600, -.17, .85), (.600, -.19, 1.42)], .014)), [tube('black', [(-.6, -.17, z), (.6, -.17, z)], .012, sub=1) for z in (.80, 1.06)], [tube('steel', [(x, -.17, .80), (x, -.17, 1.06)], .006, sub=1, seg=8) for x in [-.5 + .125 * k for k in range(9)]], [tube('black', [(a * .975, b, c - .03) for a, b, c in hoop(y, hw(y), 1.40, tp(y))], .010, sub=1, seg=8) for y in (.34, -.17, -.62, -1.05)]]
    def cushion(w, d, h, loc, rot=(0, 0, 0), m='auto_quilt'): return loft(m, [[Vector((sx * w / 2 * k, sy * d / 2 * k, z)) @ euler(rot).to_3x3().transposed() + Vector(loc) for sx, sy in ((-1, -1), (-.33, -1.03), (.33, -1.03), (1, -1), (1.02, 0), (1, 1), (.33, 1.03), (-.33, 1.03), (-1, 1), (-1.02, 0))] for z, k in ((-h / 2, .96), (-h / 2, .97), (h * .2, 1), (h * .42, .97), (h / 2, .80), (h * .52, .4))], sub=2)
    p += [cushion(.56, .36, .13, (0, .10, .655)), box('black', (.46, .30, .26), (0, .10, .47), .02), cushion(.48, .30, .07, (0, -.125, .90), (82, 0, 0)), cushion(1.14, .48, .16, (0, -.80, .675)), cushion(1.14, .46, .10, (0, -1.07, .97), (78, 0, 0)), box('black', (1.14, .52, .28), (0, -.80, .47), .01), tube('chrome', [(-.24, -.10, .78), (-.24, -.13, 1.06), (.24, -.13, 1.06), (.24, -.10, .78)], .010, sub=4)]
    return p

def dash(player):
    p = []; prof = ((1.10, .950), (1.02, .945), (.90, .928), (.862, .930), (.846, .918), (.846, .892), (.860, .872), (.872, .80), (.90, .765), (1.06, .74)); xs = [-.565 + 1.13 * k / 12 for k in range(13)]
    p.append(loft('dash', [[(x, y - .115 * abs(x / .56) ** 2.2 + .012 * math.exp(-(x / .2) ** 2) * (y < .95), z + .012 * math.exp(-(x / .2) ** 2) * (z > .9)) for y, z in prof] for x in xs], closed=False, sub=2 if player else 1))
    if not player: return p + [box('dash', (.26, .10, .12), (0, .87, .965), .03)]
    # open shelves with a lip, instrument hood
    p += [both([box('gap', (.21, .03, .062), (.36, .826, .833), .012, rot=(0, 0, -14)), tube('dash_grey', [(.25, .826, .868), (.47, .775, .868)], .006, sub=1), tube('dash_grey', [(.25, .826, .80), (.47, .775, .80)], .009, sub=1)])]
    hood = [[(math.cos(a) * w * (1 - .15 * max(0, -math.sin(a))), y, z0 + math.sin(a) * h) for a in [2 * math.pi * k / 20 for k in range(20)]] for y, w, h, z0 in ((.96, .095, .045, .975), (.90, .115, .063, .985), (.835, .122, .071, .990), (.818, .120, .069, .990), (.822, .110, .060, .990), (.850, .106, .056, .990))]
    p += [loft('dash', hood, sub=1), torus('chrome', (-.042, .838, .992), .049, .0045, 'Y', seg=40, rseg=8), deco('icons', .092, .023, (.062, .8450, .975)), box('dash_grey', (.092, .004, .030), (.062, .8485, .975), .001), cyl('lamp_red', (.040, .851, 1.012), (.040, .842, 1.012), .0065, seg=14), cyl('lamp_amber', (.062, .851, 1.012), (.062, .842, 1.012), .0065, seg=14), cyl('leaf', (.084, .851, 1.012), (.084, .842, 1.012), .0065, seg=14)]
    # fare meter on its bracket
    p += [box('steel', (.215, .105, .125), (-.375, .815, 1.012), .010, rot=(0, 0, 14)), move(deco('meter', .200, .102, (0, 0, 0), (0, 0, 14)), (-.375 + .0133, .815 - .0535, 1.013)), box('auto_yellow', (.228, .115, .018), (-.375, .815, 1.078), .006, rot=(0, 0, 14)), box('black', (.05, .06, .05), (-.375, .84, .945), .01), tube('red', [(-.268, .81, 1.02), (-.250, .80, 1.05), (-.250, .80, 1.10)], .006), box('red', (.07, .006, .045), (-.250, .80, 1.12), .003)]
    # framed lamp picture with a small garland, permit sticker, folded cloth, coins, key
    p += [box('brass', (.092, .010, .092), (-.170, .905, 1.000), .003, rot=(-16, 0, 4)), move(deco('lamp', .080, .080, (0, 0, 0), (-16, 0, 4)), (-.1695, .898, 1.000)), deco('permit', .115, .115, tuple(screen(-.66, .72, -.030)), (-21, 0, 26)), deco('seats', .24, .060, tuple(screen(.52, .80, -.026)), (-21, 0, -20))]
    p += [ball('flower', (-.170 + .056 * math.sin(a), .890 - .006 * math.cos(a), 1.004 - .060 * math.cos(a)), (.0085, .0085, .0085), seg=8) for a in [-2.3 + 4.6 * k / 19 for k in range(20)]]
    import random; rnd = random.Random(3); cl = []
    for i in range(10): u = i / 9; cl.append([(.245 + .20 * k / 16 + .010 * math.sin(u * 5), lerp(.985, .800, u) - .055 * ((.245 + .2 * k / 16) / .4) ** 2, .951 - .010 * smoothstep(.0, .75, u) + .006 * math.sin(k * 1.35 + u * 2.4) + .004 * math.sin(k * .6 + 1) - (.090 * (u - .8) / .2 if u > .8 else 0)) for k in range(17)])
    cloth = solid(loft('auto_deco', cl, closed=False, sub=1, smooth=0), .004); l = cloth.data.uv_layers.new(name='UVMap').data; x0, y0, cw, ch = CELL['towel']
    for q in cloth.data.loops: v = cloth.data.vertices[q.vertex_index].co; l[q.index].uv = ((x0 + 8 + min(max((v.x - .23) / .24, 0), 1) * (cw - 16)) / 1024, 1 - (y0 + 8 + min(max((v.y - .72) / .3 + max(0, .93 - v.z) * 2, 0), 1) * (ch - 16)) / 1024)
    p += [cloth, [cyl('brass', (x, y, .944), (x, y, .947), .012, seg=18) for x, y in ((.135, .885), (.158, .90), (.147, .872))], cyl('steel', (.185, .872, .945), (.185, .872, 1.02), .026, .029, seg=24), cyl('gap', (.185, .872, 1.019), (.185, .872, 1.0205), .026, seg=24)]
    # garland and tassels along the top of the screen, rear view mirror
    def swag(x): return .030 * abs(math.sin((x + .5) / .25 * math.pi))
    for k in range(76): x = -.5 + k / 75; v = screen(x / .56, .965, -.040); p.append(ball('flower' if k % 9 else 'leaf', (x, v.y, v.z - .018 - swag(x) + rnd.uniform(-.003, .003)), (.0125, .0125, .0115), seg=8))
    for x in (-.5, -.25, 0, .25, .5):
        v = screen(x / .56, .965, -.045)
        for j in range(5): p.append(ball(('red', 'flower', 'red', 'plate_white', 'red')[j], (x, v.y, v.z - .035 - .017 * j), (.0085, .0085, .0095), seg=8))
        p.append(cyl('red', (x, v.y, v.z - .118), (x, v.y, v.z - .150), .004, .010, seg=10))
    b = deco('banner', .96, .062, (0, 0, 0), (22, 0, 0), bow=.10, n=16); b.data.transform(Matrix.Translation((0, .985, 1.500)) @ Matrix.Rotation(math.pi, 4, 'Z')); p.append(b)
    return p

def steer(root, player):
    """Scooter-style bars in a cowl. Grip centres are at x = +-.355."""
    cowl = [[(x, .665 + math.cos(a) * d - .035 * abs(x / .28) ** 2, z + math.sin(a) * h) for a in [2 * math.pi * k / 16 for k in range(16)]] for x, d, h, z in ((-.285, .028, .030, .985), (-.24, .042, .040, .985), (-.12, .058, .046, .985), (0, .064, .050, .985), (.12, .058, .046, .985), (.24, .042, .040, .985), (.285, .028, .030, .985))]
    a, b = (.280, .628, .985), (.440, .575, .972); g = lambda t: tuple(lerp(p, q, t) for p, q in zip(a, b)); st = [loft('dash', cowl, sub=1), cyl('black', (0, .668, .96), (0, .95, .50), .034, seg=20)]
    st += [both([cyl('steel', a, b, .012), cyl('grip', g(.10), g(.96), .0165, seg=28, bevel=.003), torus('grip', (0, 0, 0), .0165, .004, 'X', seg=24, rseg=8)][:2]), both([cyl('grip', g(t), g(t + .022), .0178, seg=28) for t in [.16 + .055 * k for k in range(14)]] if player else []), both(cyl('grip', g(.03), g(.10), .024, seg=28, bevel=.004)), both(cyl('grip', g(.955), g(1.0), .021, seg=28, bevel=.004))]
    st += [both(tube('alloy', [(.255, .700, .992), (.30, .712, .990), (.36, .692, .984), (.43, .664, .975)], [.007, .0062, .0055, .0065], sub=5, flat=.7)), both(ball('alloy', (.433, .663, .975), (.009, .009, .008), seg=12)), box('lamp_amber', (.016, .010, .012), (-.225, .610, 1.002), .003), box('red', (.014, .010, .012), (.225, .610, 1.002), .003), box('black', (.055, .02, .034), (-.235, .620, .990), .006), box('black', (.055, .02, .034), (.235, .620, .990), .006)]
    return node('Steer', st, (0, .665, .985), root)

def tray(p, low):
    """Goods version: the passenger half is cut away behind the driver and a caged tray with a load takes its place."""
    CUT = -.24; keep = []
    for ob in flat(p):
        ys = [v.co.y for v in ob.data.vertices]
        if max(ys) < CUT + .02:
            bpy.data.objects.remove(ob, do_unlink=True); continue
        if min(ys) < CUT:
            bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, CUT, 0), plane_no=(0, 1, 0), clear_inner=True); bm.to_mesh(ob.data); bm.free()
        keep.append(ob)
    p = keep; B = -1.62
    p += [box(low, (1.20, .03, 1.14), (0, CUT, .90), .012), box('glass', (.62, .012, .26), (0, CUT - .018, 1.22), .02), box(low, (1.0, .03, .16), (0, CUT, 1.53), .03), tube('black', [(a * 1.004, CUT, c) for a, b, c in hoop(0, .640, 1.41, 1.685)], .012, sub=2, seg=8)]
    p += [both(box('black', (.07, 1.40, .10), (.33, -.90, .42), .01)), box('black', (1.0, .08, .08), (0, RW[1], .30), .01), box('steel', (1.36, B * -1 - .27, .03), (0, (B - .27) / 2, .565), .004)]
    # pressed steel sides with ribs, tailboard with its chains
    for s in (1, -1): p += [box(low, (.03, 1.35, .33), (s * .675, (B - .27) / 2, .74), .006)] + [box(low, (.05, .04, .33), (s * .682, -.32 - .215 * k, .74), .006) for k in range(7)] + [tube('steel', [(s * .67, -.29, .92), (s * .67, B, .92)], .016, sub=1)]
    p += [box(low, (1.36, .03, .33), (0, B, .74), .006), box(low, (1.36, .03, .33), (0, -.29, .74), .006)] + [box(low, (.04, .045, .33), (x, B - .006, .74), .006) for x in (-.6, -.3, 0, .3, .6)]
    # cage of rods
    for z in (1.12, 1.34, 1.56): p.append(tube('steel', [(-.665, -.30, z), (-.665, B + .02, z), (.665, B + .02, z), (.665, -.30, z), (-.665, -.30, z)], .011, sub=1, seg=8))
    p += [both(tube('steel', [(.665, y, .90), (.665, y, 1.56)], .011, sub=1, seg=8)) for y in (-.31, -.64, -.97, -1.30, B + .02)] + [tube('steel', [(x, B + .02, .90), (x, B + .02, 1.56)], .009, sub=1, seg=8) for x in (-.33, 0, .33)]
    # sacks and crates
    rn = np.random.RandomState(8)
    for j in range(2):
        for k in range(3):
            for i in range(2 if j else 3):
                q = ball('canvas' if (i + j + k) % 4 == 3 else 'paint2', (-.42 + .42 * i + (.2 if j else 0) + rn.uniform(-.02, .02), -.52 - .40 * k, .70 + .20 * j), (.215, .215, .125), rot=(0, rn.uniform(-6, 6), rn.uniform(-12, 12)), seg=16, sq=.62); p.append(q)
    p += [box('dash', (.44, .32, .26), (.36, -1.38, 1.03), .01), box('auto_green', (.40, .30, .24), (-.34, -1.36, 1.02), .01)]
    # lamps, plate and bumper under the tray, mud flaps
    p += [both([box('black', (.13, .03, .09), (.52, B - .01, .50), .008), box('lamp_red', (.055, .02, .06), (.55, B - .024, .50), .004), box('lamp_amber', (.05, .02, .06), (.49, B - .024, .50), .004)]), both(box('rubber', (.17, .008, .24), (.52, -1.20, .30), .003)), tube('steel', [(-.62, B + .04, .50), (-.62, B - .02, .37), (.62, B - .02, .37), (.62, B + .04, .50)], .018, sub=3)]
    pl = box('plate', (.34, .008, .17), (0, B - .02, .47), .003); l = pl.data.uv_layers.new(name='UVMap').data
    for q in pl.data.loops: v = pl.data.vertices[q.vertex_index].co; l[q.index].uv = (.5 + v.x / .34, .5 + (v.z - .47) / .17)
    for s in (1, -1): p.append(solid(loft('black', [[(s * x, RW[1] + .255 * math.cos(math.radians(a)), .2 + .255 * math.sin(math.radians(a))) for a in range(12, 169, 13)] for x in (.42, .62)], closed=False, sub=0), .008))
    return p + [pl]

def _auto(name, player=False, low='auto_yellow', top='auto_yellow', canvas='auto_canvas', goods=False):
    p = body(low, top, canvas, player) + dash(player); s_ = []
    if goods: p = tray(p, low)
    for s in (1, -1): s_ += [tube('black', [(s * .600, .985, 1.00), (s * .665, 1.02, 1.02), (s * .705, 1.03, 1.08), (s * .712, 1.022, 1.15)], .0075, sub=4), loft('black', [[(s * .712 + math.copysign(abs(math.cos(a)) ** .8, math.cos(a)) * w, y, 1.200 + math.copysign(abs(math.sin(a)) ** .8, math.sin(a)) * h) for a in [2 * math.pi * k / 20 for k in range(20)]] for y, w, h in ((1.046, .02, .03), (1.040, .045, .066), (1.022, .060, .088), (1.006, .061, .089), (1.006, .055, .083), (1.012, .054, .082))], sub=1)]
    parts = boxuv(p + s_)
    if not player: import licensed; parts = [licensed.thin_each(node('body', parts), 46000)]
    root = node(name, parts)
    for s, t in ((-1, 'L'), (1, 'R')):
        bm = bmesh.new(); c = [bm.verts.new((math.copysign(abs(math.cos(a)) ** .8, math.cos(a)) * .0555, 0, math.copysign(abs(math.sin(a)) ** .8, math.sin(a)) * .0835)) for a in [2 * math.pi * k / 32 for k in range(32)]]; f = bm.faces.new(c); bm.normal_update()
        if f.normal.y > 0: f.normal_flip()
        m = from_bm(bm, 'm', 0); slot(m, 'mirror'); l = m.data.uv_layers.new(name='UVMap').data
        for q in m.data.loops: v = m.data.vertices[q.vertex_index].co; l[q.index].uv = (.5 + v.x / .111, .5 + v.z / .167)
        node('Mirror_' + t, [move(m, (s * .712, 1.0045, 1.200))], (s * .712, 1.0045, 1.200), root)
    if player: # centre mirror inside
        root.data.transform(Matrix())
    steer(root, player)
    if player:
        node('Gauge', [move(dial_uv(cyl('gauge_auto', (0, 0, 0), (0, .002, 0), .0455, seg=40), .0455, 2), (-.042, .8385, .992))], (-.042, .8385, .992), root)
        node('Needle_Speed', [box('needle', (.0022, .0014, .036), (-.042, .8365, .992 + .014), .0006), cyl('black', (-.042, .8385, .992), (-.042, .8345, .992), .005, seg=16)], (-.042, .8365, .992), root)
        import json; pth = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'grips.json'); d = json.load(open(pth)) if os.path.exists(pth) else {}; ax = Vector((.160, -.053, -.013)).normalized()
        d['player_auto'] = {'elbow': [.36, .22, 1.02], 'pitch': 22, 'squeeze': .14, **{n: dict(at=[s * .362, .6009, .9783], axis=[ax.x, s * ax.y, s * ax.z], r=.0178, lever=[s * .30, .712, .990, s * .425, .666, .976], pivot=[s * .245, .690, .992]) for n, s in (('R', 1), ('L', -1))}}; json.dump(d, open(pth, 'w'), indent=1)
    put_wheel('Wheel_F', FW, root, r=.2, w=.10, style='steel')
    for s, t in ((-1, 'L'), (1, 'R')): put_wheel('Wheel_R' + t, (s * RW[0], RW[1], RW[2]), root, r=.2, w=.10, style='steel', side=s)
    empty('Eye', (0, .17, 1.285), root); empty('Seat_Driver', (0, .08, .735), root); goods or [empty('Seat_Rear1', (-.30, -.78, .765), root), empty('Seat_Rear2', (.30, -.78, .765), root)]; empty('Light_Head', (0, 1.33, .68), root); empty('Light_Brake', (0, -1.64 if goods else -1.27, .5 if goods else .65), root)
    for n, s in (('L', -1), ('R', 1)): empty('Grip_' + n, (s * .362, .601, .978), root); empty('Peg_' + n, (s * .17, .60, .365), root)
    return root

def make_auto(): return _auto('auto')
def make_auto_cng(): return _auto('auto_cng', low='auto_green', top='auto_yellow')
def make_auto_black(): return _auto('auto_black', canvas='canvas')
def make_auto_goods(): return _auto('auto_goods', low='auto_green', top='auto_green', canvas='canvas', goods=True)
def make_player_auto(): return _auto('player_auto', True)
player_auto = make_player_auto
