"""V1.2 landmarks: roof towers and shrines for mapped places of worship, petrol pumps, railway masts.
blender -b --factory-startup -P art/blender/landmarks.py -- all|name[,name] [--preview dir]
Generic regional forms, not copies of any particular building."""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import math, random; import lib; from lib import *
ROOT = os.path.abspath(os.path.join(HERE, '../..')); OUT = ROOT + '/Game/Assets/Resources/Props'; args = sys.argv[sys.argv.index('--') + 1:]; PREV = args[args.index('--preview') + 1] if '--preview' in args else None
MATS.update(lm_cream=((.70, .58, .40), 0, .8, {}), lm_red=((.42, .07, .04), 0, .75, {}), lm_blue=((.06, .22, .42), 0, .7, {}), lm_green=((.05, .28, .13), 0, .7, {}), lm_pink=((.62, .26, .26), 0, .75, {}), lm_yellow=((.75, .46, .06), 0, .7, {}), lm_white=((.74, .73, .68), 0, .7, {}), lm_dark=((.03, .028, .026), 0, .9, {}), lm_gold=((.80, .52, .14), 1, .3, {}), galv=((.45, .46, .47), .8, .45, {}), concrete=((.42, .4, .37), 0, .9, {}), insulator=((.3, .13, .07), 0, .3, {}), pump_white=((.72, .73, .72), .1, .35, {}), lamp_green=((.02, .45, .1), 0, .3, {}))

def turned(o, a): o.data.transform(Matrix.Rotation(a, 4, 'Z')); return o
def four(f): return [turned(o, k * math.pi / 2) for k in range(4) for o in flat(f(k))]
def lathe(m, prof, c=(0, 0, 0), seg=16): return loft(m, [[(c[0] + r * math.cos(a), c[1] + r * math.sin(a), c[2] + z) for a in [2 * math.pi * i / seg for i in range(seg)]] for r, z in prof], sub=0, smooth=50)
def kalash(c, s): return lathe('lm_gold', [(.02, 0), (.10 * s, .02 * s), (.05 * s, .08 * s), (.13 * s, .18 * s), (.14 * s, .26 * s), (.05 * s, .36 * s), (.07 * s, .40 * s), (.03 * s, .47 * s), (.004, .66 * s)], c, 10)

def figure(x, y, z, h, rnd):
    """A small painted statue in a niche: seated or standing, crowned."""
    sk = rnd.choice(['lm_blue', 'lm_pink', 'lm_yellow', 'lm_cream']); cl = rnd.choice(['lm_red', 'lm_green', 'lm_yellow', 'lm_blue']); o = [cyl(cl, (x, y, z), (x, y, z + h * .45), h * .15, h * .10, seg=7), ball(sk, (x, y, z + h * .58), (h * .13, h * .09, h * .17), seg=8), ball(sk, (x, y - .01, z + h * .80), (h * .075,) * 3, seg=8), cyl('lm_gold', (x, y, z + h * .84), (x, y, z + h * 1.04), h * .075, h * .02, seg=6)]
    for s in (-1, 1): o.append(tube(sk, [(x + s * h * .11, y, z + h * .66), (x + s * h * .22, y - h * .06, z + h * .54), (x + s * h * .16, y - h * .13, z + h * .66)], h * .032, seg=5, sub=1))
    return o

def vimana():
    """Stepped roof tower of a neighbourhood temple: niches with figures, corner shrines, ribbed dome and a brass finial."""
    rnd = random.Random(4); o = [box('lm_cream', (3.3, 3.3, .22), (0, 0, .11), .03)]; z, w = .22, 3.0; body = ['lm_cream', 'lm_yellow', 'lm_cream']
    for t in range(3):
        h = [1.05, .88, .74][t]; o += [box(body[t], (w * .84, w * .84, h), (0, 0, z + h / 2), .02), box('lm_red', (w * .98, w * .98, .07), (0, 0, z + h * .80), .02), box('lm_cream', (w * 1.03, w * 1.03, .10), (0, 0, z + h * .90), .035), box('lm_green', (w * .96, w * .96, .05), (0, 0, z + .03), .01)]
        def side(k, w=w, h=h, z=z, t=t):
            y = -w * .42; r = []
            for i in range(5 - t):
                x = (i - (4 - t) / 2) * w * .84 / (5 - t); mid = abs(x) < .05 or (5 - t) % 2 == 0 and abs(x) < w * .15
                for s in (-1, 1): r.append(cyl(rnd.choice(['lm_blue', 'lm_red', 'lm_green']), (x + s * w * .068, y - .03, z + .08), (x + s * w * .068, y - .03, z + h * .72), .028, seg=6))
                r += [box('lm_dark', (w * .11, .02, h * .52), (x, y - .006, z + h * .38), 0), box('lm_yellow', (w * .17, .07, .05), (x, y - .035, z + h * .74), .01)] + figure(x, y - .05, z + .10, h * (.62 if mid else .54), rnd)
                r.append(lathe('lm_pink', [(w * .062, 0), (w * .058, .07), (w * .03, .14), (.004, .17)], (x, y - .02, z + h * .95), 8)) # little arches along the cornice
            return r
        o += four(side)
        for sx in (-1, 1):
            for sy in (-1, 1): c = (sx * w * .40, sy * w * .40, z + h * .95); o += [box('lm_blue', (w * .15, w * .15, .20), (c[0], c[1], c[2] + .10), .01), lathe('lm_yellow', [(w * .085, 0), (w * .10, .05), (w * .08, .16), (.01, .26)], (c[0], c[1], c[2] + .20), 8), kalash((c[0], c[1], c[2] + .44), .36)]
        z += h * .95; w *= .76
    n = 8; o += [lathe('lm_cream', [(w * .46, 0), (w * .46, .34)], (0, 0, z), 8), box('lm_red', (w * 1.02, w * 1.02, .06), (0, 0, z + .36), .02)]; z += .39
    ribs = 24; prof = [(.52, 0), (.60, .10), (.60, .28), (.50, .50), (.33, .66), (.12, .74)]; o.append(loft('lm_yellow', [[(w * r * (1 + .035 * (i % 2)) * math.cos(a), w * r * (1 + .035 * (i % 2)) * math.sin(a), z + q * w * 1.05) for i, a in enumerate([2 * math.pi * i / ribs for i in range(ribs)])] for r, q in prof], sub=0, smooth=30))
    o += four(lambda k: [lathe('lm_red', [(.02, 0), (.20, .02), (.20, .10), (.02, .13)], (0, 0, 0), 10)] and [cyl('lm_red', (0, -w * .56, z + .26), (0, -w * .64, z + .26), .20, seg=12), cyl('lm_gold', (0, -w * .64, z + .26), (0, -w * .66, z + .26), .13, seg=10)]); o += [lathe('lm_red', [(.24, 0), (.30, .05), (.16, .12), (.02, .14)], (0, 0, z + .76 * w), 14), kalash((0, 0, z + .76 * w + .10), 1.05)]; return o

def shrine():
    """Small roadside temple: striped plinth, open hall on four pillars, sanctum behind, tower above."""
    o = [move(x, (0, 1.0, 3.12)) for x in flat(vimana())]; o += [box('concrete', (4.6, 6.4, .5), (0, 0, .25), .03), box('lm_red', (4.64, 6.44, .10), (0, 0, .42), .01), box('concrete', (2.2, .5, .25), (0, -3.4, .125), .02), box('lm_cream', (3.6, 3.4, 2.5), (0, 1.1, 1.75), .02), box('lm_cream', (4.3, 6.0, .20), (0, 0, 3.04), .03), box('lm_red', (4.44, 6.14, .08), (0, 0, 2.92), .01), box('lm_dark', (1.15, .05, 1.95), (0, -.61, 1.48), 0)]
    o += [box('lm_gold', (.09, .09, 2.05), (s * .62, -.64, 1.52), .01) for s in (-1, 1)] + [box('lm_gold', (1.33, .09, .10), (0, -.64, 2.58), .01)] + [box('lm_red', (.16, .02, 2.4), (x, -.61, 1.7), 0) for x in (-1.6, -1.2, 1.2, 1.6)]
    for x in (-1.75, 1.75):
        o += [box('lm_yellow', (.34, .34, .3), (x, -2.6, .65), .02), cyl('lm_cream', (x, -2.6, .8), (x, -2.6, 2.6), .14, seg=12), box('lm_green', (.40, .40, .16), (x, -2.6, 2.70), .02), box('lm_yellow', (.5, .5, .1), (x, -2.6, 2.84), .02), cyl('lm_red', (x, -2.6, 1.2), (x, -2.6, 1.32), .15, seg=12), cyl('lm_red', (x, -2.6, 2.1), (x, -2.6, 2.22), .15, seg=12)]
    r = random.Random(2); o += figure(0, -.15, .5, 1.1, r) + [cyl('lm_gold', (0, -1.7, 2.94), (0, -1.7, 2.5), .012, seg=5), lathe('lm_gold', [(.13, 0), (.10, .06), (.07, .16), (.01, .20)], (0, -1.7, 2.32), 10), cyl('lm_gold', (1.9, -3.0, .5), (1.9, -3.0, 4.6), .035, .02, seg=8)]; o.append(box('lm_red', (.02, .55, .36), (1.9, -2.72, 4.30), 0)); return o

def dome():
    """Whitewashed onion dome on a drum with a green band and a crescent finial."""
    o = [cyl('lm_white', (0, 0, 0), (0, 0, .9), 1.75, seg=28), cyl('lm_green', (0, 0, .72), (0, 0, .84), 1.80, seg=28), lathe('lm_white', [(1.75, .9), (1.86, 1.02), (1.70, 1.08), (1.98, 1.6), (2.02, 2.05), (1.82, 2.6), (1.36, 3.15), (.78, 3.6), (.30, 3.98), (.08, 4.3)], seg=32), lathe('lm_green', [(.10, 4.2), (.24, 4.28), (.06, 4.4)], seg=12), kalash((0, 0, 4.36), .9)]
    for k in range(10): a = 2 * math.pi * k / 10; b = box('lm_dark', (.36, .06, .44), (0, -1.74, .40), 0); c = cyl('lm_dark', (0, -1.71, .62), (0, -1.77, .62), .18, seg=12); o += [turned(b, a), turned(c, a)]
    o.append(torus('lm_gold', (0, 0, 5.08), .15, .022, axis='X', seg=18, rseg=6)); return o

def minaret():
    """Slim minaret with two balconies, for the corners of a mosque's roof."""
    o = [box('lm_white', (1.1, 1.1, .8), (0, 0, .4), .03), lathe('lm_white', [(.46, .8), (.42, 3.2)], seg=8), lathe('lm_white', [(.42, 3.2), (.66, 3.42), (.70, 3.5), (.70, 3.6), (.36, 3.62)], seg=16), lathe('lm_white', [(.35, 3.6), (.31, 5.6)], seg=8), lathe('lm_white', [(.31, 5.6), (.52, 5.78), (.54, 5.88), (.28, 5.9)], seg=16), lathe('lm_green', [(.43, 1.9), (.47, 1.94), (.47, 2.06), (.43, 2.1)], seg=8), lathe('lm_green', [(.34, 4.5), (.37, 4.53), (.37, 4.63), (.33, 4.66)], seg=8), lathe('lm_white', [(.27, 5.9), (.27, 6.5)], seg=8), lathe('lm_green', [(.30, 6.5), (.36, 6.58), (.38, 6.8), (.28, 7.1), (.10, 7.4), (.02, 7.6)], seg=16), kalash((0, 0, 7.5), .7)]
    for z, r, n in ((3.6, .66, 14), (5.88, .50, 10)): o += [torus('lm_white', (0, 0, z + .42), r, .03, axis='Z', seg=20, rseg=6)] + [cyl('lm_white', (r * math.cos(a), r * math.sin(a), z), (r * math.cos(a), r * math.sin(a), z + .42), .022, seg=5) for a in [2 * math.pi * k / n for k in range(n)]]
    o += four(lambda k: [box('lm_dark', (.20, .04, .5), (0, -.385, z), 0) for z in (2.6, 4.1)]); return o

def steeple():
    """Church tower front: louvred belfry, pointed roof and a plain cross."""
    o = [box('lm_white', (2.6, 2.6, 2.9), (0, 0, 1.45), .03), box('lm_blue', (2.8, 2.8, .16), (0, 0, 2.98), .03), box('lm_white', (2.2, 2.2, 1.9), (0, 0, 4.0), .03), box('lm_blue', (2.44, 2.44, .14), (0, 0, 5.02), .03)]
    o += four(lambda k: [box('lm_dark', (.95, .03, 1.15), (0, -1.105, 3.85), 0), cyl('lm_dark', (0, -1.09, 4.42), (0, -1.12, 4.42), .475, seg=20)] + [box('lm_white', (.9, .07, .05), (0, -1.12, 3.35 + i * .17), .005, rot=(35, 0, 0)) for i in range(8)] + [box('lm_dark', (.7, .03, 1.2), (0, -1.305, 1.5), 0), cyl('lm_dark', (0, -1.29, 2.1), (0, -1.32, 2.1), .35, seg=18), box('lm_blue', (.95, .10, .09), (0, -1.33, .86), .01)] + [box('lm_white', (.24, .24, .7), (1.05, -1.05, 5.4), .03, taper=(.3, .3))])
    o += [loft('lm_red', [[(1.12 * q * x, 1.12 * q * y, z) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for q, z in ((1, 5.08), (.55, 6.4), (.02, 8.2))], sub=0, smooth=20), box('lm_white', (.13, .10, 1.4), (0, 0, 8.75), .01), box('lm_white', (.75, .10, .13), (0, 0, 9.0), .01)]; return o

def pump():
    """Fuel dispenser on its island: two hoses a side, lit figures, guard hoops."""
    o = [box('concrete', (1.3, 3.4, .18), (0, 0, .09), .05), box('lm_yellow', (1.32, .16, .185), (0, -1.6, .095), .05), box('lm_yellow', (1.32, .16, .185), (0, 1.6, .095), .05), box('pump_white', (.55, 1.10, 1.30), (0, 0, .83), .04), box('lm_dark', (.50, 1.02, .10), (0, 0, 1.53), .01), box('pump_white', (.58, 1.14, .42), (0, 0, 1.80), .05), box('lm_dark', (.60, .80, .26), (0, 0, 1.82), .01)]
    for s in (-1, 1):
        o += [box('lamp_green', (.606, .20, .05), (0, y, 1.87), 0) for y in (-.22, .22)] + [box('lm_red', (.56, .30, .22), (0, 0, 1.18), .01)]
        for y in (-.40, .40): o += [box('lm_dark', (.12, .10, .22), (s * .32, y, 1.12), .02), tube('rubber', [(s * .30, y, 1.45), (s * .50, y * 1.25, 1.10), (s * .46, y * 1.3, .55), (s * .36, y * 1.05, .62), (s * .36, y, 1.02)], .018, seg=6, sub=4)]
    for y in (-1.35, 1.35): o.append(tube('galv', [(-.45, y, .15), (-.45, y, .85), (-.35, y, .95), (.35, y, .95), (.45, y, .85), (.45, y, .15)], .035, seg=8, sub=2))
    return o

def mast():
    """Railway electrification mast: lattice post, bracket arm over the track (towards +Y) and insulators."""
    o = [box('concrete', (.7, .7, .5), (0, 0, .15), .03)] + [box('galv', (.02, .12, 8.0), (s * .13, 0, 4.2), 0) for s in (-1, 1)]
    for k in range(20): z = .5 + k * .38; o.append(cyl('galv', (-.12, 0, z), (.12, 0, z + .38) if k % 2 else (.12, 0, z + .36), .012, seg=4, cap=False)); o.append(cyl('galv', (.12, 0, z), (-.12, 0, z + .36), .012, seg=4, cap=False))
    o += [tube('galv', [(0, .1, 5.2), (0, 2.9, 6.75)], .028, seg=6, sub=1), tube('galv', [(0, .1, 6.95), (0, 2.9, 6.80)], .022, seg=6, sub=1), tube('galv', [(0, 1.2, 5.75), (0, 3.0, 5.60)], .018, seg=6, sub=1), tube('galv', [(0, 2.95, 5.62), (0, 2.2, 5.50)], .014, seg=5, sub=1)]
    for a, b in (((0, .12, 5.21), (0, .62, 5.49)), ((0, .12, 6.95), (0, .62, 6.92))):
        A, B = Vector(a), Vector(b); o += [cyl('insulator', A.lerp(B, t), A.lerp(B, t + .09), .075, .05, seg=10) for t in (.15, .32, .49, .66, .83)] + [cyl('insulator', A, B, .03, seg=6)]
    return o

ALL = {k: globals()[k] for k in ('vimana', 'shrine', 'dome', 'minaret', 'steeple', 'pump', 'mast')}
for k in (ALL if args[0] == 'all' else args[0].split(',')):
    reset(); r = node(k, ALL[k]()); d = r.dimensions; print('LANDMARK', k, sum(len(p.vertices) - 2 for p in r.data.polygons), [round(x, 2) for x in d])
    if PREV: s = max(d) * 1.35; render(f'{PREV}/{k}.jpg', (-s * .75, -s, s * .55), (0, 0, d.z * .48), res=(720, 720), lens=42, hdri=ROOT + '/art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr', samples=32)
    if '--draft' not in args: export(r, f'{OUT}/{k}.fbx')
