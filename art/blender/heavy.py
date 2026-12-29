from lib import *

def _shell(m, L, W, z0, z1, rv=.16, rf=.32, front=0):
    """Rounded coach body. rv: roof corner radius, rf: plan radius at the ends."""
    def ring(y, w, top): return [(w, y, z0), (w, y, top - rv), (w - rv * .3, y, top - rv * .3), (w - rv, y, top), (-w + rv, y, top), (-w + rv * .3, y, top - rv * .3), (-w, y, top - rv), (-w, y, z0)]
    w = W / 2; ys = [(L / 2, w - rf * .75, z1 - .12), (L / 2 - rf * .3, w - rf * .25, z1 - .04), (L / 2 - rf, w, z1), (-L / 2 + rf, w, z1), (-L / 2 + rf * .3, w - rf * .25, z1 - .03), (-L / 2, w - rf * .75, z1 - .08)]
    return loft(m, [ring(*a) for a in ys], sub=0, smooth=50)

MATS.update(bus_blue=((.03, .16, .42), .1, .35, {}), bus_white=((.78, .79, .78), .05, .38, {}), bus_orange=((.80, .20, .02), .05, .38, {}), tank_blue=((.03, .22, .45), .1, .4, {}), bus_red=((.42, .025, .02), .1, .35, {}), bus_cream=((.74, .66, .47), .05, .38, {}), bus_board=((.1, .1, .1), 0, .4, {}), truck_board=((.7, .5, .1), 0, .4, {}), tint=((.012, .013, .015), 0, .06, {}), plate=((.8, .6, .1), 0, .4, {}), seat_blue=((.03, .07, .2), 0, .7, {}))
def _card(m, c, w, h, uv, back=False):
    """Printed panel facing the front of the bus, or its back. uv: x0, y0, x1, y1."""
    bm = bmesh.new(); l = bm.loops.layers.uv.new('UVMap'); s = 1 if back else -1; q = [bm.verts.new((c[0] + s * x * w / 2, c[1], c[2] + z * h / 2)) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f = bm.faces.new(q)
    for lo, t in zip(f.loops, ((uv[0], uv[1]), (uv[2], uv[1]), (uv[2], uv[3]), (uv[0], uv[3]))): lo[l].uv = t
    ob = from_bm(bm, 'card', 0); slot(ob, m); return ob

def _side(m, pts):
    """Flat painted panel on both sides of the body. pts: (y, z)."""
    out = []
    for s in (1, -1):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((s * 1.2545, y, z)) for y, z in pts]); bm.normal_update()
        if f.normal.x * s < 0: f.normal_flip()
        ob = from_bm(bm, 'panel', 0); slot(ob, m); out.append(ob)
    return out

def _bus(name, low='bus_red', top='bus_cream', express=False):
    """City ordinary bus: red body, cream window band and roof, dark sliding windows, two kerbside doors."""
    L, W, H = 10.6, 2.5, 3.08; b = _shell(top, L, W, .36, H, .2, .34); p = [b]; side = lambda c, n: abs(n.x) > .6
    paint_region(b, low, (None, None, .5), (None, None, 1.30)); paint_region(b, low, (None, None, 2.50), (None, None, 2.66)); paint_region(b, 'steel', (None, None, 1.30), (None, None, 1.335)); paint_region(b, top, (None, None, .84), (None, None, .90)); paint_region(b, 'black', (None, None, None), (None, None, .5))
    paint_region(b, 'black', (None, -L / 2 + .42, 1.42), (None, 4.95, 2.42), side); ys = [3.55 - 1.18 * k for k in range(7)]
    for y in ys + [4.95]: w = 1.10 if y < 4 else .85; p += both(node('win', [box('tint', (.012, w * .52, .92), (W / 2 + .004, y - w * .26, 1.92), .004), box('tint', (.010, w * .50, .92), (W / 2 + .010, y - w * .74, 1.92), .004), box('alloy', (.02, .022, .95), (W / 2 + .012, y - w * .5, 1.92), .004), box('alloy', (.02, w, .022), (W / 2 + .010, y - w / 2, 2.385), .004), box('alloy', (.02, w, .022), (W / 2 + .010, y - w / 2, 1.455), .004)]))
    for z in (1.60, 1.76): p += both(tube('steel', [(W / 2 + .035, 3.5, z), (W / 2 + .035, -4.75, z)], .009, sub=1, seg=6))
    for y in (3.95, -3.6): # doors: folding leaves with glass, a step and grab rails
        paint_region(b, 'gap', (None, y - .02, .42), (-W / 2 + .3, y + .95, 2.40), side)
        for d in (.23, .70): p += [box(low, (.03, .44, 1.9), (-W / 2 - .002, y + d, 1.40), .012), box('tint', (.036, .34, .95), (-W / 2 - .003, y + d, 1.80), .02), box('tint', (.036, .34, .50), (-W / 2 - .003, y + d, .88), .02), box('rubber', (.035, .02, 1.88), (-W / 2 - .003, y + d + .225, 1.40), .004)]
        p.append(box('steel', (.18, .92, .03), (-W / 2 + .03, y + .46, .43), .006))
    for z in (.62, 1.12): p += both(box('alloy', (.012, L - 1.4, .018), (W / 2 + .004, 0, z), .004)) # rub rails and panel joints
    for y in [4.2 - 1.18 * k for k in range(8)]: p += both(box('gap', (.004, .008, .72), (W / 2 + .001, y, .90), 0))
    fr = lambda c, n: c.y > L / 2 - .32; bk = lambda c, n: c.y < -L / 2 + .32; F, R = L / 2, -L / 2
    paint_region(b, 'black', (-1.16, F - .4, 1.30), (1.16, None, 2.46), fr); paint_region(b, 'gap', (-1.0, F - .3, 2.50), (1.0, None, 2.90), fr); p += [box('tint', (1.08, .012, 1.04), (s * .555, F - .012, 1.88), .05, seg=3) for s in (-1, 1)]
    p += [_card('bus_board', (0, F + .012, 2.70), 1.86, .34, (0, .5, 1, 1)), box('black', (1.0, .03, .26), (0, F + .002, .98), .02)] + [box('alloy', (.94, .02, .018), (0, F + .02, .90 + k * .05), .005) for k in range(4)] + [_card('bus_board', (0, F + .02, 1.18), .62, .12, (0, 0, 1, .25))]
    p += both(node('head', [box('black', (.44, .05, .26), (.90, F + .0, .92), .05, seg=3), cyl('chrome', (.98, F + .02, .92), (.98, F + .035, .92), .095, seg=24), cyl('lamp', (.98, F + .03, .92), (.98, F + .045, .92), .085, seg=24, bevel=.01), cyl('chrome', (.79, F + .02, .92), (.79, F + .035, .92), .075, seg=20), cyl('lamp', (.79, F + .03, .92), (.79, F + .045, .92), .066, seg=20, bevel=.01), box('lamp_amber', (.10, .03, .10), (1.16, F - .03, .92), .02)]))
    p += [box('black', (2.42, .18, .26), (0, F + .03, .53), .06, seg=3), box('black', (2.42, .14, .26), (0, R - .02, .53), .05, seg=3), _card('plate', (0, F + .13, .56), .5, .125, (0, 0, 1, 1)), _card('plate', (0, R - .1, .56), .5, .125, (0, 0, 1, 1), True)]
    paint_region(b, 'black', (-1.0, None, 1.52), (1.0, R + .4, 2.42), bk); p += [box('tint', (.94, .012, .80), (s * .48, R + .006, 1.97), .05, seg=3) for s in (-1, 1)] + [_card('bus_board', (0, R - .012, 2.66), 1.3, .22, (0, .25, 1, .5), True)]
    p += [box('black', (1.3, .02, .34), (0, R - .004, .92), .015)] + [box(low, (1.24, .02, .022), (0, R - .016, .79 + k * .045), .006, rot=(25, 0, 0)) for k in range(7)] + both(node('tail', [box('black', (.17, .03, .52), (1.04, R - .004, 1.06), .02), cyl('lamp_red', (1.04, R - .012, 1.22), (1.04, R - .035, 1.22), .062, seg=18, bevel=.01), cyl('lamp_amber', (1.04, R - .012, 1.06), (1.04, R - .035, 1.06), .062, seg=18, bevel=.01), cyl('lamp', (1.04, R - .012, .90), (1.04, R - .035, .90), .055, seg=18, bevel=.01)]))
    p += [tube('steel', [(-.95, R - .05, .7), (-.95, R - .09, 1.6), (-.95, R - .06, 2.9), (-.95, R + .3, H + .03)], .016, seg=6), tube('steel', [(-.62, R - .05, .7), (-.62, R - .09, 1.6), (-.62, R - .06, 2.9), (-.62, R + .3, H + .03)], .016, seg=6)] + [cyl('steel', (-.95, R - .08, z), (-.62, R - .08, z), .011, seg=6) for z in (.95, 1.3, 1.65, 2.0, 2.35, 2.7)]
    p += both(node('mm', [tube('black', [(1.1, F - .05, 2.55), (1.34, F + .20, 2.5), (1.38, F + .24, 2.25)], .018), box('black', (.21, .08, .40), (1.38, F + .24, 2.03), .035, seg=3), box('mirror', (.18, .004, .35), (1.38, F + .198, 2.03), .01)])) + both(box('black', (.62, .012, .022), (.52, F + .012, 1.42), .003, rot=(0, -20, 0))) + [box(top, (1.3, 2.0, .14), (0, .8, H + .05), .05), box(top, (.6, .5, .08), (0, -2.6, H + .03), .03), box('interior', (2.2, 9.6, .06), (0, 0, .95), 0)]
    if express: # metro livery: white flanks with a slanting end, an orange line under the windows
        p += _side('bus_white', [(2.05, .60), (2.50, 1.28), (-2.12, 1.28), (-2.12, .60)]) + _side('bus_white', [(-3.42, .60), (-3.42, 1.28), (-4.55, 1.28), (-4.85, .60)]) + _side('bus_orange', [(4.9, 1.345), (4.9, 1.40), (-4.9, 1.40), (-4.9, 1.345)]) + _side('bus_blue', [(.30, .60), (.95, 1.28), (.45, 1.28), (-.20, .60)]) + _side('bus_orange', [(-.32, .60), (.33, 1.28), (.18, 1.28), (-.47, .60)])
    r = .48
    for wy in (3.15, -2.75): cut(b, cyl('gap', (-W, wy, r), (W, wy, r), r + .09, seg=40))
    root = node(name, p)
    for i, wy in enumerate((3.15, -2.75)):
        for s, t in ((-1, 'L'), (1, 'R')): put_wheel(f'Wheel_{"FR"[i]}{t}', (s * 1.07, wy, r), root, r=r, w=.27, style='steel', side=s)
    empty('Light_Head', (0, L / 2, .92), root); empty('Light_Brake', (0, -L / 2, 1.22), root); return root

def bus(): return _bus('bus')
def bus_blue(): return _bus('bus_blue', 'bus_blue', 'bus_blue', True)
def bus_white(): return _bus('bus_white', 'bus_red', 'bus_white')

def _truck(name, load='open'):
    """Medium lorry. load: open (sides and tarpaulin), box (closed van body) or tank (water)."""
    p = []; W = 2.35; cab = _shell('paint', 1.95, W, .62, 2.75, .12, .18); move(cab, (0, 2.7, 0)); y1 = 2.7 + .975
    F = y1; fr = lambda c, n: c.y > y1 - .22; side = lambda c, n: abs(n.x) > .6; p.append(cab)
    # after lorries seen on Indian roads: two panes with a pillar, a full-width grille, square lamps, a painted bumper and a crown board
    paint_region(cab, 'black', (-1.03, F - .3, 1.52), (1.03, None, 2.40), fr); p += [box('tint', (.93, .014, .78), (s * .50, F + .004, 1.96), .05, seg=3) for s in (-1, 1)] + [box('paint', (.07, .03, .90), (0, F + .008, 1.96), .01)]
    p += [tube('black', [(s * .50 + .10, F + .015, 1.55), (s * .50 - .05, F + .03, 1.78), (s * .50 - .22, F + .022, 2.06)], .009, seg=6) for s in (-1, 1)] + [_card('truck_board', (0, F + .012, 2.50), 2.02, .13, (0, 0, 1, .125))]
    p += [box('black', (1.98, .03, .34), (0, F + .002, 1.24), .02)] + [box('alloy', (1.90, .022, .022), (0, F + .022, 1.11 + k * .052), .006) for k in range(6)] + [box('alloy', (.022, .024, .30), (x, F + .02, 1.24), .005) for x in (-.62, -.21, .21, .62)]
    p += [box(m, (2.02, .012, .022), (0, F + .004, z), .003) for m, z in (('bus_red', 1.475), ('auto_yellow', 1.445))] + [box('gap', (.86, .012, .15), (0, F + .003, .94), .01)] + [box('alloy', (.84, .016, .016), (0, F + .012, .90 + k * .04), .004) for k in range(3)]
    p += both(node('head', [box('black', (.40, .05, .25), (.76, F + .0, .94), .03, seg=3), box('chrome', (.35, .05, .20), (.76, F + .012, .94), .03, seg=3), box('lamp', (.31, .05, .16), (.76, F + .022, .94), .03, seg=3), box('lamp_amber', (.09, .04, .16), (1.02, F - .012, .94), .015)]))
    p += [box('bus_white', (W + .04, .17, .27), (0, F + .05, .64), .03, seg=2), _card('truck_board', (0, F + .138, .64), 2.2, .235, (0, .25, 1, .5)), box('steel', (W - .2, .10, .07), (0, F + .03, .47), .01), box('plate_yellow', (.5, .012, .13), (0, F + .09, .47), .003)] + both(cyl('steel', (.55, F + .1, .47), (.55, F + .17, .47), .03, seg=12))
    p += [box('black', (2.08, .05, .40), (0, F - .16, 2.97), .01), _card('truck_board', (0, F - .13, 2.97), 2.08, .40, (0, .5625, 1, 1)), box('paint', (2.0, .5, .05), (0, F - .40, 2.79), .02)] + both(tube('steel', [(.85, F - .18, 3.1), (.85, F - .75, 2.74)], .014, seg=6)) + [ball('lamp_amber', (x, F - .14, 3.19), (.045, .03, .03)) for x in (-.8, 0, .8)]
    paint_region(cab, 'black', (None, 2.66, 1.52), (None, 3.46, 2.36), side); paint_region(cab, 'black', (None, 2.0, 1.62), (None, 2.44, 2.30), side)
    p += both(node('dr', [box('tint', (.012, .72, .76), (W / 2 + .002, 3.06, 1.94), .03, seg=3), box('tint', (.012, .36, .60), (W / 2 + .002, 2.22, 1.96), .03, seg=3), box('gap', (.004, .012, 1.72), (W / 2 + .001, 2.58, 1.56), 0), box('gap', (.004, .012, .5), (W / 2 + .001, 3.50, 1.72), 0), box('chrome', (.03, .13, .025), (W / 2 + .012, 2.70, 1.36), .008), tube('steel', [(W / 2 + .01, 2.50, 1.15), (W / 2 + .05, 2.50, 1.2), (W / 2 + .05, 2.50, 2.1), (W / 2 + .01, 2.50, 2.15)], .012, seg=6), box('bus_red', (.008, 1.72, .022), (W / 2 + .002, 2.62, 1.475), 0), box('auto_yellow', (.008, 1.72, .022), (W / 2 + .002, 2.62, 1.445), 0), box('bus_red', (.008, 1.72, .05), (W / 2 + .002, 2.62, 1.20), 0), box('black', (.12, .46, .03), (W / 2 - .02, 2.02, .60), .006)]))
    p += both(node('mm', [tube('black', [(1.1, F - .1, 2.36), (1.40, F + .10, 2.34), (1.40, F + .10, 1.62), (1.14, F - .08, 1.56)], .015), box('black', (.20, .07, .40), (1.40, F + .10, 1.98), .03, seg=3), box('mirror', (.17, .004, .35), (1.40, F + .063, 1.98), .01)]))
    y0, L = 1.62, 5.3; c = y0 - L / 2; p += [box('steel', (.8, 6.6, .22), (0, .1, .78), .02), box('wood', (W, L, .12), (0, c, 1.06), .01)]
    if load == 'open':
        p += [box('cargo', (W, .07, 1.7), (0, y0 - .03, 1.95), .01), box('cargo', (W, .07, 1.35), (0, y0 - L, 1.78), .01)] + both(box('cargo', (.07, L, 1.35), (W / 2 - .03, c, 1.78), .01))
        for k in range(9): p += both(box('paint', (.06, .07, 1.42), (W / 2 + .02, y0 - .2 - k * .61, 1.78), .008))
        for z in (1.25, 1.7, 2.15, 2.45): p += both(box('auto_yellow', (.03, L, .06), (W / 2 + .025, c, z), .006)); p.append(box('auto_yellow', (W, .03, .06), (0, y0 - L - .045, z), .006))
        tarp = loft('canvas', [[(x * W * .5, y, 2.40 + .42 * (1 - abs(x) ** 2.2) + .05 * math.sin(y * 3.1 + x * 2)) for x in (-1.02, -.8, -.4, 0, .4, .8, 1.02)] for y in [y0 - k * L / 9 for k in range(10)]], closed=False, sub=2, smooth=0); p.append(solid(tarp, .02))
    elif load == 'box':
        z0, z1 = 1.12, 3.12; zc = (z0 + z1) / 2; h = z1 - z0; e = y0 - L
        p += [box('bus_white', (W, L, h), (0, c, zc), .02)] + [both(box('bus_red', (.05, L + .02, .09), (W / 2 - .005, c, z), .008)) for z in (z0 + .03, z1 - .03)] + [both(box('bus_red', (.06, .07, h), (W / 2 - .01, y, zc), .008)) for y in (y0 - .02, e + .02)]
        p += [both(box('bus_white', (.03, .05, h - .16), (W / 2 + .004, y0 - .55 * k, zc), .006)) for k in range(1, 9)] + [box('bus_red', (W, .06, .09), (0, y, z), .008) for y in (y0, e) for z in (z0 + .03, z1 - .03)]
        p += both(box('auto_yellow', (1.05, .04, h - .2), (.545, e - .018, zc), .01)) + both(box('steel', (.03, .03, h - .24), (.10, e - .05, zc), .006)) + both(node('hg', [box('steel', (.16, .02, .05), (1.02, e - .045, z), .004) for z in (1.45, 2.1, 2.8)])) + both(box('steel', (.14, .05, .03), (.17, e - .06, 1.95), .004))
    else:
        n = 28; rx, rz, zc = 1.08, .80, 1.98; e = y0 - L
        p += [loft('tank_blue', [[(rx * k * math.cos(2 * math.pi * i / n), y, zc + rz * k * math.sin(2 * math.pi * i / n)) for i in range(n)] for y, k in ((y0 - .12, .55), (y0 - .16, .88), (y0 - .26, 1), (c, 1), (e + .26, 1), (e + .16, .88), (e + .12, .55))], sub=1, smooth=45)]
        for y in (y0 - .5, y0 - 1.9, y0 - 3.3, e + .5): p.append(torus('bus_white', (0, y, zc), 1, .02, 'Y', seg=40)); p[-1].data.transform(Matrix.Translation((0, 0, zc)) @ Matrix.Diagonal((rx * 1.005, 1, rz * 1.005, 1)) @ Matrix.Translation((0, 0, -zc))); p.append(box('steel', (1.7, .16, .22), (0, y, 1.19), .01))
        p += [cyl('steel', (0, c, 2.74), (0, c, 2.90), .30, seg=24, bevel=.02), box('steel', (.5, 3.6, .03), (.0, c, 2.80), .004), cyl('steel', (0, e + .1, 1.35), (0, e - .12, 1.35), .07, seg=16), tube('black', [(0, e - .10, 1.35), (.1, e - .2, 1.2), (.5, e - .16, 1.25), (.8, e - .1, 1.6)], .05, seg=10)] + [tube('steel', [(-.75, e - .02, 1.1), (-.75, e - .04, 2.2), (-.6, e + .1, 2.75)], .015, seg=6), tube('steel', [(-.42, e - .02, 1.1), (-.42, e - .04, 2.2), (-.3, e + .1, 2.8)], .015, seg=6)] + [cyl('steel', (-.75, e - .03, z), (-.42, e - .03, z), .011, seg=6) for z in (1.3, 1.6, 1.9, 2.2)]
    p += both(box('lamp_red', (.2, .04, .1), (.9, y0 - L - .04, .86), .015)) + [box('auto_yellow', (W, .1, .14), (0, y0 - L - .05, .62), .02), box('plate_yellow', (.4, .012, .2), (0, y0 - L - .06, .9), .003)] + both(box('black', (.5, .02, .4), (.85, -2.95, .45), .005)) + [cyl('steel', (.75, .9, .65), (.75, .1, .65), .24, bevel=.03), both(box('black', (.05, 1.7, .3), (1.05, .25, .6), .01))]
    r = .48; cut(cab, cyl('gap', (-W, 2.75, r), (W, 2.75, r), r + .1, seg=36)); root = node(name, p)
    for s, t in ((-1, 'L'), (1, 'R')): put_wheel('Wheel_F' + t, (s * 1.0, 2.75, r), root, r=r, w=.25, style='steel', side=s); put_wheel('Wheel_R' + t, (s * .98, -1.75, r), root, r=r, w=.36, style='steel', side=s)
    empty('Light_Head', (0, y1 + .08, .94), root); empty('Light_Brake', (0, y0 - L - .06, .86), root); return root

def truck(): return _truck('truck')
def truck_box(): return _truck('truck_box', 'box')
def truck_tank(): return _truck('truck_tank', 'tank')
