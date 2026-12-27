from lib import *

def _mirror(s, base, head, glass, stem='chrome'):
    x, y, z = head
    return [tube(stem, [base, (base[0] + s * .05, base[1] - .02, base[2] + .10), (x - s * .02, y + .01, z - .07), (x, y + .012, z - .02)], .0065), ball(stem if stem == 'chrome' else 'black', (x, y + .016, z), (.072, .022, .05), sq=.72 if stem != 'chrome' else 1), (s, x, y, z)]

def _glass(root, parent, ms, round_=False):
    for s, x, y, z in ms:
        g = cyl('mirror', (0, .001, 0), (0, -.002, 0), .060, seg=32) if round_ else ball('mirror', (0, 0, 0), (.066, .003, .045), sq=.72)
        if round_: g.data.transform(Matrix.Scale(.74, 4, (0, 0, 1)))
        dial_uv(g, .068, 2); g.data.transform(Matrix.Translation((x, y - .013, z)) @ euler((4, 0, -s * 9))); node('Mirror_' + ('L' if s < 0 else 'R'), [g], (x, y - .013, z), parent)

def _motorcycle(name, classic=False):
    r, f, b = .305, .68, -.62; p = []
    # frame, engine
    p += [tube('black', [(0, .40, .86), (0, .30, .55), (0, .22, .30), (0, -.15, .28)], .02), tube('black', [(0, .38, .82), (0, .0, .74), (0, -.35, .70), (0, -.72, .74)], .02), both(tube('black', [(.07, -.15, .3), (.10, -.3, .5), (.10, -.62, .74)], .013))]
    p += [box('engine', (.24, .36, .2), (0, .0, .36), .05), cyl('engine', (-.15, -.06, .36), (.15, -.06, .36), .1, bevel=.015), cyl('alloy', (.12, .07, .35), (.165, .07, .35), .085, bevel=.015), cyl('engine', (0, .06, .45), (0, .10, .70), .07)]
    p += [box('engine', (.19, .19, .009), (0, .06 + k * .006, .47 + k * .024), .003, rot=(-9, 0, 0)) for k in range(9)]
    p += [tube('chrome', [(.03, .15, .62), (.07, .30, .55), (.10, .27, .32), (.13, .05, .25), (.15, -.3, .27), (.16, -.42, .29)], .02), tube('chrome', [(.16, -.36, .28), (.17, -.5, .3), (.18, -.95, .36)], [.022, .043, .046, .04]), box('black', (.012, .3, .035), (.215, -.6, .33), .01, rot=(-6, 0, 0))]
    p += [cyl('black', (-.18, -.02, .25), (.18, -.02, .25), .011), both(cyl('grip', (.17, -.02, .25), (.28, -.02, .25), .019)), both(cyl('grip', (.13, -.42, .36), (.24, -.42, .36), .016)), both(tube('steel', [(.09, -.15, .3), (.1, b, r)], .017, sub=1)), box('black', (.03, .5, .07), (-.1, -.35, .32), .02)]
    p += [both(cyl('black', (.12, -.47, .7), (.12, b + .02, .35), .016)), both(tube('chrome', [(.12 + .028 * math.cos(t), -.48 - .0028 * t, .68 - .0058 * t) for t in [k * .8 for k in range(48)]], .004, seg=5, sub=1))]
    # tank, side panels, seat, tail
    tank = loft('paint', [[(w * math.sin(a) * (1 if math.cos(a) > 0 else .8), y, z + h * math.cos(a) * (1 if math.cos(a) > 0 else .62)) for a in [2 * math.pi * k / 12 for k in range(12)]] for y, w, z, h in ((.40, .05, .87, .05), (.36, .12, .87, .10), (.22, .165, .87, .125), (.05, .155, .86, .115), (-.1, .105, .83, .08), (-.17, .07, .81, .05))], sub=2, smooth=0); p.append(tank)
    p += [cyl('chrome', (0, .17, .985), (0, .17, 1.005), .034, bevel=.006), both(ball('paint', (.115, -.24, .60), (.035, .14, .10), sq=.8)), both(ball('chrome' if classic else 'black', (.158, .14, .87), (.012, .10, .03)))]
    seat = loft('seat', [[(w * math.copysign(abs(math.sin(a)) ** .7, math.sin(a)), y, z + h * math.copysign(abs(math.cos(a)) ** .7, math.cos(a))) for a in [2 * math.pi * k / 12 for k in range(12)]] for y, w, z, h in ((-.12, .08, .80, .03), (-.17, .115, .80, .045), (-.36, .135, .80, .045), (-.46, .13, .825, .05), (-.72, .115, .84, .045), (-.80, .09, .845, .03))], sub=2, smooth=0); p.append(seat)
    fend = lambda c, y, R, a0, a1, w, m: solid(loft(m, [[(x * w, y + (R - .018 * abs(x) ** 2) * math.cos(t), c + (R - .03 * abs(x) ** 2) * math.sin(t)) for x in (-1, -.6, 0, .6, 1)] for t in [math.radians(a0 + (a1 - a0) * k / 9) for k in range(10)]], closed=False, sub=1), .004)
    p += [fend(r, b, r + .035, 30, 205, .07, 'paint' if classic else 'black'), box('black', (.1, .16, .05), (0, -.86, .74), .015, rot=(-14, 0, 0)), box('lamp_red', (.13, .04, .06), (0, -.94, .75), .015), both(tube('chrome', [(.12, -.5, .80), (.15, -.75, .86), (.10, -.92, .88), (0, -.94, .88)], .011)), both(ball('lamp_amber', (.17, -.90, .70), (.03, .035, .026))), box('black', (.2, .012, .16), (0, -.965, .62), .006, rot=(-12, 0, 0)), box('plate_white', (.2, .008, .1), (0, -.978, .60), .003, rot=(-12, 0, 0))]
    root = node(name, p)
    # steering head: forks, lamp, bars, clock
    M = 'chrome' if classic else 'black'; s = []
    s += [both(cyl('chrome', (.085, f, r), (.085, .455, .88), .017)), both(cyl('alloy' if classic else 'black', (.085, f, r), (.085, .60, .52), .025, bevel=.004)), box('black', (.22, .07, .03), (0, .47, .84), .01, rot=(20, 0, 0)), box('alloy', (.2, .06, .02), (0, .43, .945), .008, rot=(20, 0, 0))]
    s += [fend(r, f, r + .03, 10, 165, .06, 'paint' if classic else 'black')]
    s += [cyl(M, (0, .50, .86), (0, .60, .85), .06, .098, seg=32, bevel=.01), torus('chrome', (0, .605, .85), .093, .009, 'Y'), ball('lamp', (0, .60, .85), (.088, .03, .088)), both(cyl('chrome', (.09, .52, .82), (.17, .52, .82), .007)), both(ball('lamp_amber', (.19, .53, .82), (.032, .036, .028)))]
    s += [tube('chrome', [(-.40, .20, 1.03), (-.29, .27, 1.055), (-.17, .385, 1.045), (-.10, .42, .985), (.10, .42, .985), (.17, .385, 1.045), (.29, .27, 1.055), (.40, .20, 1.03)], .0115, sub=8, seg=14), both(tube('grip', [(.30, .262, 1.054), (.41, .193, 1.028)], .0175, sub=1, seg=14)), both(ball('grip', (.413, .191, 1.027), (.021, .021, .021), seg=12)), both(box('black', (.055, .045, .05), (.272, .285, 1.057), .012, rot=(0, 0, -32))), box('needle', (.018, .012, .012), (.262, .262, 1.075), .003), box('red', (.014, .012, .014), (-.262, .262, 1.07), .003)]
    s += [both(tube('alloy', [(.255, .305, 1.053), (.30, .315, 1.045), (.36, .275, 1.03), (.43, .235, 1.015)], [.007, .008, .007, .006], sub=5)), both(ball('alloy', (.43, .235, 1.015), (.009, .009, .009), seg=8)), box('chrome', (.07, .035, .04), (.215, .345, 1.07), .01, rot=(0, 0, -40)), cyl('black', (.225, .335, 1.085), (.225, .335, 1.10), .02)]
    s += [both(tube('black', [(.25, .30, 1.04), (.20, .43, 1.02), (.08, .50, .93), (.04, .46, .82)], .0045, seg=6)), tube('black', [(-.27, .29, 1.045), (-.17, .47, 1.03), (-.02, .52, .94)], .0045, seg=6)]
    gc = (0, .405, 1.055); T = Matrix.Translation(gc) @ euler((38, 0, 0))
    def tilt(o): o.data.transform(T); return o
    s += [tilt(cyl(M, (0, 0, -.055), (0, 0, .0), .05, .062, seg=36, bevel=.006)), tilt(torus('chrome', (0, 0, .002), .061, .006, 'Z', seg=48))]
    if not classic: s += [tilt(box('black', (.2, .1, .05), (0, 0, -.035), .02))]
    s += [tilt(cyl('black', (.0, .085, -.01), (.0, .085, .004), .0, .0)) if False else None]
    ms = []
    for sd in (-1, 1): a = _mirror(sd, (sd * .245, .31, 1.065), (sd * .40, .33, 1.235), None, 'chrome' if classic else 'black'); s += a[:2]; ms.append(a[2])
    st = node('Steer', s, (0, .44, .9), root)
    node('Gauge', [tilt(dial_uv(cyl('gauge', (0, 0, -.004), (0, 0, .001), .058, seg=40), .058))], gc, st)
    n = node('Needle_Speed', [box('needle', (.0035, .002, .046), (0, -.006, .018), .0008), cyl('black', (0, -.001, 0), (0, -.009, 0), .007, seg=12)], (0, 0, 0), st); n.location = Vector(gc) - world_pivot(st); n.rotation_euler = (math.radians(-52), 0, 0)
    _glass(root, st, ms, classic)
    put_wheel('Wheel_F', (0, f, r), st, r=r, w=.09, style='wire' if classic else 'alloy'); put_wheel('Wheel_R', (0, b, r), root, r=r, w=.105, style='wire' if classic else 'alloy')
    empty('Eye', (0, -.24, 1.40), root); empty('Seat_Driver', (0, -.24, .845), root); empty('Seat_Rear1', (0, -.60, .885), root); empty('Grip_L', (-.355, .228, 1.042), st); empty('Grip_R', (.355, .228, 1.042), st); empty('Peg_L', (-.22, -.02, .27), root); empty('Peg_R', (.22, -.02, .27), root); empty('Light_Head', (0, .62, .85), root); empty('Light_Brake', (0, -.96, .75), root)
    return root

def motorcycle(): return _motorcycle('motorcycle')
def player_bike(): return _motorcycle('player_bike', True)

def scooter():
    r, f, b = .225, .60, -.58; p = []
    sec = lambda y, w, z0, z1, k=.6: [(w * math.copysign(abs(math.sin(a)) ** k, math.sin(a)), y, (z0 + z1) / 2 + (z1 - z0) / 2 * math.copysign(abs(math.cos(a)) ** k, math.cos(a))) for a in [2 * math.pi * i / 14 for i in range(14)]]
    p.append(loft('paint', [sec(-.05, .10, .30, .66), sec(-.10, .15, .28, .72), sec(-.3, .185, .30, .74), sec(-.6, .175, .42, .77), sec(-.85, .12, .56, .77), sec(-.93, .06, .62, .74)], sub=2, smooth=0))
    p.append(loft('seat', [sec(-.06, .08, .72, .77), sec(-.12, .13, .72, .80), sec(-.4, .15, .73, .80), sec(-.7, .135, .75, .83), sec(-.84, .08, .76, .81)], sub=2, smooth=0))
    p += [box('black', (.32, .42, .05), (0, .14, .30), .02), both(box('paint', (.03, .5, .07), (.165, .12, .29), .015)), both(box('paint2', (.012, .3, .02), (.19, -.45, .55), .005, rot=(-6, 0, 0)))]
    ap = lambda z, w, y, d: [(w * math.sin(t), y + d * (math.cos(t) - 1), z) for t in [(-1 + k / 4) * 1.3 for k in range(9)]]
    p.append(solid(loft('paint', [ap(.27, .15, .40, .06), ap(.45, .19, .46, .10), ap(.68, .205, .43, .11), ap(.86, .15, .37, .09), ap(.93, .08, .34, .05)], closed=False, sub=2), .018))
    p += [box('black', (.26, .05, .5), (0, .33, .6), .03, rot=(-8, 0, 0)), both(ball('lamp_amber', (.145, .40, .70), (.035, .03, .045))), both(tube('chrome', [(.10, -.62, .80), (.13, -.85, .85), (0, -.98, .86)], .012)), box('lamp_red', (.17, .05, .08), (0, -.915, .67), .02), both(ball('lamp_amber', (.115, -.89, .66), (.03, .03, .035)))]
    p += [box('plate_white', (.2, .008, .1), (0, -.968, .48), .003, rot=(-14, 0, 0)), box('black', (.12, .2, .22), (0, -.86, .5), .03, rot=(-10, 0, 0)), box('engine', (.16, .42, .16), (-.08, -.42, .27), .04), tube('black', [(.13, -.3, .24), (.15, -.5, .25), (.155, -.85, .30)], [.03, .052, .05]), box('steel', (.01, .28, .05), (.212, -.62, .28), .01), cyl('black', (-.13, -.1, .24), (-.2, .0, .03), .009)]
    root = node('scooter', p); s = [ball('paint', (0, .56, .33), (.085, .25, .17)), both(cyl('steel', (.075, f, r), (.05, .47, .52), .016)), cyl('black', (0, .47, .5), (0, .33, .95), .028)]
    paint_region(s[0], 'gap', (None, None, None), (None, None, .27))
    head = ball('paint', (0, .31, .98), (.14, .10, .075), sq=.85); s += [head, ball('lamp', (0, .385, .975), (.085, .04, .05), sq=.85), ball('black', (0, .25, 1.02), (.10, .06, .035), sq=.8)]
    s += [tube('black', [(-.34, .15, .98), (-.2, .24, 1.0), (0, .29, 1.0), (.2, .24, 1.0), (.34, .15, .98)], .015), both(tube('grip', [(.24, .215, .995), (.36, .137, .975)], .02, sub=1)), both(tube('alloy', [(.2, .27, .99), (.28, .25, .985), (.37, .19, .965)], .006)), both(tube('paint', [(.05, .3, .99), (.21, .235, .995)], [.05, .028], sub=1))]
    ms = []
    for sd in (-1, 1): a = _mirror(sd, (sd * .19, .26, 1.01), (sd * .33, .27, 1.19), None, 'black'); s += a[:2]; ms.append(a[2])
    st = node('Steer', s, (0, .4, .8), root); _glass(root, st, ms)
    gc = (0, .235, 1.056); node('Gauge', [box('gauge', (.12, .055, .004), gc, .002, rot=(30, 0, 0))], gc, st)
    put_wheel('Wheel_F', (0, f, r), st, r=r, w=.09, style='steel'); put_wheel('Wheel_R', (0, b, r), root, r=r, w=.09, style='steel')
    empty('Eye', (0, -.26, 1.36), root); empty('Seat_Driver', (0, -.22, .80), root); empty('Seat_Rear1', (0, -.56, .83), root); empty('Grip_L', (-.30, .176, .985), st); empty('Grip_R', (.30, .176, .985), st); empty('Peg_L', (-.1, .2, .34), root); empty('Peg_R', (.1, .2, .34), root); empty('Light_Head', (0, .42, .97), root); empty('Light_Brake', (0, -.94, .67), root)
    return root
