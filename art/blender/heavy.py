from lib import *

def _shell(m, L, W, z0, z1, rv=.16, rf=.32, front=0):
    """Rounded coach body. rv: roof corner radius, rf: plan radius at the ends."""
    def ring(y, w, top): return [(w, y, z0), (w, y, top - rv), (w - rv * .3, y, top - rv * .3), (w - rv, y, top), (-w + rv, y, top), (-w + rv * .3, y, top - rv * .3), (-w, y, top - rv), (-w, y, z0)]
    w = W / 2; ys = [(L / 2, w - rf * .75, z1 - .12), (L / 2 - rf * .3, w - rf * .25, z1 - .04), (L / 2 - rf, w, z1), (-L / 2 + rf, w, z1), (-L / 2 + rf * .3, w - rf * .25, z1 - .03), (-L / 2, w - rf * .75, z1 - .08)]
    return loft(m, [ring(*a) for a in ys], sub=0, smooth=50)

def bus():
    L, W, H = 10.6, 2.5, 3.05; b = _shell('paint2', L, W, .38, H); p = [b]; side = lambda c, n: abs(n.x) > .6
    paint_region(b, 'paint', (None, -L / 2 + .02, .5), (None, L / 2 - .02, 1.05)); paint_region(b, 'paint', (None, -L / 2 + .02, 1.14), (None, L / 2 - .02, 1.22)); paint_region(b, 'paint', (None, None, 2.48), (None, None, 2.62)); paint_region(b, 'black', (None, None, None), (None, None, .5))
    ys = [3.55 - 1.18 * k for k in range(8)]
    for y in ys: paint_region(b, 'glass', (None, y - 1.10, 1.42), (None, y, 2.36), side)
    paint_region(b, 'glass', (None, 4.1, 1.42), (None, 4.95, 2.36), side)
    for s in (-1,):  # doors are on the left (kerb) side in India
        for y in (3.95, -3.6): paint_region(b, 'gap', (None, y - .02, .5), (-W / 2 + .3, y + .95, 2.36), side); p.append(box('glass', (.02, .4, 1.6), (-W / 2 - .002, y + .23, 1.45), .01)); p.append(box('glass', (.02, .4, 1.6), (-W / 2 - .002, y + .70, 1.45), .01)); p.append(both(tube('auto_yellow', [(0, y + .47, .6), (0, y + .47, 2.3)], .014, sub=1))[0])
    fr = lambda c, n: c.y > L / 2 - .32
    paint_region(b, 'glass', (-1.12, L / 2 - .4, 1.32), (1.12, None, 2.42), fr); paint_region(b, 'gap', (-.95, L / 2 - .3, 2.52), (.95, None, 2.86), fr); paint_region(b, 'black', (-.6, L / 2 - .3, .72), (.6, None, 1.0), fr); paint_region(b, 'glass', (-.95, None, 1.55), (.95, -L / 2 + .3, 2.4), lambda c, n: c.y < -L / 2 + .3)
    p.append(box('lamp_amber', (1.7, .02, .2), (0, L / 2 - .02, 2.7), .004))
    for z in (1.62, 1.80): p += both(tube('steel', [(W / 2 + .012, 3.5, z), (W / 2 + .012, -4.75, z)], .009, sub=1, seg=6))
    for y in ys: p += both(box('black', (.02, .07, .98), (W / 2 + .001, y + .04, 1.89), .004))
    for y in ys: p += both(box('steel', (.022, 1.1, .02), (W / 2 + .002, y - .55, 1.92), .003))
    p += both(ball('lamp', (.88, L / 2 - .03, .86), (.15, .06, .09), sq=.8)) + both(ball('lamp_amber', (1.05, L / 2 - .1, .86), (.05, .05, .06))) + both(box('lamp_red', (.13, .04, .32), (1.0, -L / 2 + .02, 1.05), .02)) + both(box('lamp_amber', (.13, .04, .12), (1.0, -L / 2 + .02, .80), .02))
    p += [box('black', (2.36, .16, .24), (0, L / 2 + .02, .56), .05), box('black', (2.36, .12, .22), (0, -L / 2 - .01, .56), .04), box('plate_yellow', (.5, .012, .12), (0, L / 2 + .105, .56), .003), box('plate_yellow', (.4, .012, .2), (0, -L / 2 - .075, .60), .003)]
    p += both(node('mm', [tube('black', [(1.1, L / 2 - .05, 2.5), (1.32, L / 2 + .22, 2.45), (1.36, L / 2 + .25, 2.2)], .018), box('black', (.2, .07, .36), (1.36, L / 2 + .25, 2.0), .03), box('mirror', (.17, .004, .32), (1.36, L / 2 + .213, 2.0), .01)]))
    p += both(box('black', (.6, .01, .02), (.55, L / 2 + .012, 1.42), .003, rot=(0, -22, 0))) + [box('paint2', (1.3, 2.0, .16), (0, .8, H + .05), .05), box('interior', (2.2, 9.6, .06), (0, 0, .95), 0)]
    for y in ys[:-1]: p += [box('auto_green', (.86, .1, .62), (x, y - .7, 1.42), .04) for x in (-.68, .68)]
    p += [tube('auto_yellow', [(x, 3.8, 2.65), (x, -4.8, 2.65)], .014, sub=1, seg=6) for x in (-.3, .3)]
    r = .48
    for wy in (3.15, -2.75): cut(b, cyl('gap', (-W, wy, r), (W, wy, r), r + .09, seg=40))
    root = node('bus', p)
    for i, wy in enumerate((3.15, -2.75)):
        for s, t in ((-1, 'L'), (1, 'R')): put_wheel(f'Wheel_{"FR"[i]}{t}', (s * 1.07, wy, r), root, r=r, w=.27, style='steel', side=s)
    empty('Light_Head', (0, L / 2, .86), root); empty('Light_Brake', (0, -L / 2, 1.05), root); return root

def truck():
    p = []; W = 2.35; cab = _shell('paint', 1.95, W, .62, 2.75, .12, .18); move(cab, (0, 2.7, 0)); y1 = 2.7 + .975
    fr = lambda c, n: c.y > y1 - .22; paint_region(cab, 'glass', (-1.05, y1 - .3, 1.6), (1.05, None, 2.4), fr); paint_region(cab, 'glass', (None, 2.75, 1.6), (None, 3.42, 2.3), lambda c, n: abs(n.x) > .6); paint_region(cab, 'gap', (-.75, y1 - .3, .85), (.75, None, 1.35), fr); paint_region(cab, 'gap', (None, 2.70, .75), (None, 2.708, 2.4), lambda c, n: abs(n.x) > .6); p.append(cab)
    p += [box('chrome', (1.4, .03, .03), (0, y1 + .005, z), .008) for z in (.95, 1.08, 1.21)] + [box('auto_yellow', (W, .2, .34), (0, y1 + .04, .62), .04), box('gap', (1.9, .01, .05), (0, y1 + .145, .62), 0), box('plate_yellow', (.5, .012, .14), (0, y1 + .15, .66), .003), box('paint2', (2.0, .3, .3), (0, y1 - .35, 2.88), .06)]
    p += both(ball('lamp', (.86, y1 + .15, .66), (.11, .04, .09), sq=.8)) + both(node('mm', [tube('black', [(1.1, y1 - .1, 2.3), (1.36, y1 + .08, 2.25), (1.36, y1 + .08, 1.7)], .016), box('black', (.17, .06, .36), (1.36, y1 + .08, 1.95), .02), box('mirror', (.14, .004, .32), (1.36, y1 + .047, 1.95), .01)]))
    y0, L = 1.62, 5.3; c = y0 - L / 2; p += [box('steel', (.8, 7.0, .22), (0, .3, .78), .02), box('wood', (W, L, .12), (0, c, 1.06), .01), box('cargo', (W, .07, 1.7), (0, y0 - .03, 1.95), .01), box('cargo', (W, .07, 1.35), (0, y0 - L, 1.78), .01)] + both(box('cargo', (.07, L, 1.35), (W / 2 - .03, c, 1.78), .01))
    for k in range(9): p += both(box('paint', (.06, .07, 1.42), (W / 2 + .02, y0 - .2 - k * .61, 1.78), .008))
    for z in (1.25, 1.7, 2.15, 2.45): p += both(box('auto_yellow', (.03, L, .06), (W / 2 + .025, c, z), .006)); p.append(box('auto_yellow', (W, .03, .06), (0, y0 - L - .045, z), .006))
    tarp = loft('canvas', [[(x * W * .5, y, 2.40 + .42 * (1 - abs(x) ** 2.2) + .05 * math.sin(y * 3.1 + x * 2)) for x in (-1.02, -.8, -.4, 0, .4, .8, 1.02)] for y in [y0 - k * L / 9 for k in range(10)]], closed=False, sub=2, smooth=0); p.append(solid(tarp, .02))
    p += both(box('lamp_red', (.2, .04, .1), (.9, y0 - L - .04, .86), .015)) + [box('auto_yellow', (W, .1, .14), (0, y0 - L - .05, .62), .02), box('plate_yellow', (.4, .012, .2), (0, y0 - L - .06, .9), .003)] + both(box('black', (.5, .02, .4), (.85, -2.95, .45), .005)) + [cyl('steel', (.75, .9, .65), (.75, .1, .65), .24, bevel=.03), both(box('black', (.05, 1.7, .3), (1.05, .25, .6), .01))]
    r = .48; cut(cab, cyl('gap', (-W, 2.75, r), (W, 2.75, r), r + .1, seg=36)); root = node('truck', p)
    for s, t in ((-1, 'L'), (1, 'R')): put_wheel('Wheel_F' + t, (s * 1.0, 2.75, r), root, r=r, w=.25, style='steel', side=s); put_wheel('Wheel_R' + t, (s * .98, -1.75, r), root, r=r, w=.36, style='steel', side=s)
    empty('Light_Head', (0, y1 + .2, .66), root); empty('Light_Brake', (0, y0 - L - .06, .86), root); return root
