from lib import *

def _arc(hw, y, bulge, z, n=9):
    return [(hw * math.sin(t), y + bulge * (math.cos(t) - 1), z) for t in [(-1 + 2 * k / (n - 1)) * 1.45 for k in range(n)]]

def _hoop(hw, z0, z1, y, n=13, p=.42):
    """Canopy cross-section from the left rail over the roof to the right rail."""
    out = []
    for k in range(n):
        t = math.pi * (1 - k / (n - 1)); c, s = math.cos(t), math.sin(t)
        out.append((hw * math.copysign(abs(c) ** p, c), y, z0 + (z1 - z0) * abs(s) ** .62))
    return out

def _auto(name, player=False, low='auto_yellow', top='auto_yellow'):
    p = []
    # nose, apron and windscreen
    p.append(solid(loft(low, [_arc(.30, 1.20, .16, .30), _arc(.38, 1.27, .2, .42), _arc(.50, 1.27, .24, .62), _arc(.585, 1.20, .24, .82), _arc(.60, 1.16, .22, .90)], closed=False, sub=2), .012))
    p.append(tube('black', _arc(.605, 1.165, .22, .905), .014, sub=1))
    ws0, ws1 = _arc(.565, 1.13, .15, .93, 7), _arc(.55, .86, .1, 1.50, 7)
    if not player: p.append(loft('glass', [ws0, ws1], closed=False, sub=0))
    p += [tube(top, ws1, .022, sub=1), both(tube(top, [ws0[-1], (.572, .93, 1.2), ws1[-1]], .024, sub=4))]
    p += [both(box('black', (.3, .008, .012), (.2, 1.09, 1.0), .002, rot=(28, 0, 12)))]
    # headlamp, indicators, mudguard
    p += [cyl('chrome', (0, 1.24, .66), (0, 1.30, .66), .1, .092, seg=28, bevel=.008), ball('lamp', (0, 1.295, .66), (.084, .03, .084)), both(ball('lamp_amber', (.33, 1.19, .70), (.05, .035, .035)))]
    mg = ball(low, (0, 1.0, .3), (.13, .34, .24), seg=28); paint_region(mg, 'gap', (None, None, None), (None, None, .24)); p.append(mg)
    p += [cyl('steel', (.09, 1.0, .2), (.05, 1.0, .5), .022), cyl('steel', (-.09, 1.0, .2), (-.05, 1.0, .5), .022)]
    # floor, sills, rear tub
    p += [box('black', (1.12, 2.0, .05), (0, .02, .33), .01), both(box(low, (.05, 1.15, .12), (.6, .42, .34), .02))]
    for s in (1, -1):
        side = [[(s * .60, y, .30), (s * .655, y, .45), (s * .655, y, z), (s * .625, y, z + .025)] for y, z in ((-.18, .56), (-.26, .74), (-.42, .86), (-.8, .9), (-1.08, .9), (-1.18, .9))]
        sh = solid(loft(low, side, closed=False, sub=2), .02); cut(sh, cyl('gap', (s * .4, -.80, .2), (s * .9, -.80, .2), .285, seg=36)); p.append(sh)
        p.append(tube('black', [(s * .66, y, z + .02) for y, z in ((-.18, .57), (-.26, .75), (-.42, .87), (-.8, .91), (-1.16, .91))], .012, sub=3))
        p.append(box(low, (.03, .34, .02), (s * .67, -.80, .505), .008))
    back = box(low, (1.27, .06, .62), (0, -1.2, .6), .025); paint_region(back, 'gap', (-.36, None, .44), (.36, -1.21, .72)); p.append(back)
    p += [box(low, (.66, .02, .018), (0, -1.236, z), .004) for z in (.47, .515, .56, .605, .65, .69)]
    p += [both(box('lamp_red', (.10, .035, .13), (.54, -1.235, .72), .015)), both(box('lamp_amber', (.10, .035, .06), (.54, -1.235, .615), .012)), box('plate_yellow', (.34, .01, .17), (0, -1.245, .82), .003)]
    p += [tube('black', [(-.6, -1.22, .37), (-.58, -1.31, .37), (.58, -1.31, .37), (.6, -1.22, .37)], .02, sub=4), both(cyl('black', (.4, -1.2, .37), (.4, -1.31, .37), .014))]
    # canopy
    roof = solid(loft('canvas', [_hoop(hw, z0, z1, y) for y, hw, z0, z1 in ((.90, .585, 1.44, 1.60), (.80, .60, 1.40, 1.67), (.35, .625, 1.36, 1.70), (-.25, .64, 1.34, 1.71), (-.8, .64, 1.32, 1.69), (-1.12, .62, 1.30, 1.64), (-1.21, .58, 1.28, 1.56))], closed=False, sub=2), .014)
    if top != 'canvas': paint_region(roof, top, (None, .1, None), (None, None, None))
    p.append(roof)
    for y in (.32, -.25, -.78): p.append(tube('black', [(a, b, c + .004) for a, b, c in _hoop(.638 if y < .1 else .628, 1.36, 1.712 if y < .1 else 1.705, y)], .011, sub=1))
    for s in (1, -1): p.append(solid(loft('canvas', [[(s * .645, y, .9), (s * .652, y, 1.12), (s * .64, y, 1.36)] for y in (-.70, -.8, -1.1, -1.2)], closed=False, sub=1), .01))
    rear = box('canvas', (1.25, .02, .66), (0, -1.205, 1.21), .008); paint_region(rear, 'glass', (-.33, None, 1.08), (.33, None, 1.36)); p.append(rear); p.append(tube('black', [(-.34, -1.22, 1.07), (.34, -1.22, 1.07), (.34, -1.22, 1.37), (-.34, -1.22, 1.37), (-.34, -1.22, 1.07)], .009, sub=1))
    # frame posts, partition, seats
    p += [both(tube('black', [(.61, -.2, .56), (.63, -.22, 1.0), (.615, -.24, 1.42)], .016)), tube('black', [(-.6, -.14, .85), (.6, -.14, .85)], .014, sub=1), tube('black', [(-.6, -.14, 1.15), (.6, -.14, 1.15)], .012, sub=1)]
    p += [box('seat', (.5, .36, .12), (0, .12, .70), .04), box('black', (.42, .3, .34), (0, .12, .5), .02), box('seat', (.44, .07, .3), (0, -.08, .95), .03), box('seat', (1.12, .46, .14), (0, -.72, .66), .045), box('seat', (1.12, .1, .5), (0, -1.02, .95), .04, rot=(8, 0, 0)), box('black', (1.12, .5, .3), (0, -.74, .47), .01)]
    # dashboard
    p += [box('black', (.92, .16, .1), (0, 1.0, .89), .03), box('black', (.3, .14, .16), (0, .93, .95), .04, rot=(-24, 0, 0)), box('black', (.78, .2, .03), (0, .92, .78), .01)]
    if player:
        p += [torus('chrome', (0, .872, 1.0), .062, .006, 'Y'), box('steel', (.17, .1, .2), (.42, .9, 1.02), .012), box('gap', (.14, .01, .07), (.42, .846, 1.05), .003), box('red', (.1, .012, .11), (-.3, .9, 1.02), .004), box('auto_yellow', (.115, .008, .125), (-.3, .907, 1.02), .003)]
        p.append(tube('red', [(-.52, .84, 1.5), (-.3, .84, 1.455), (0, .85, 1.475), (.3, .84, 1.455), (.52, .84, 1.5)], .013, sub=5))
        p += [ball('auto_yellow', (x, .835, 1.45 + .035 * abs(math.sin(x * 5))), (.016, .016, .022), seg=8) for x in [-.5 + .05 * k for k in range(21)]]
        p += [ball('plate_white', (0, .93, 1.05), (.02, .02, .03), seg=10)]
    for s in both(node('mm', [tube('black', [(.60, .98, 1.05), (.69, 1.02, 1.08), (.71, 1.02, 1.16)], .008), ball('black', (.715, 1.02, 1.24), (.055, .025, .085), sq=.75)])): p.append(s)
    root = node(name, p)
    for s, t in ((-1, 'L'), (1, 'R')): node('Mirror_' + t, [dial_uv(box('mirror', (.096, .003, .155), (s * .715, .994, 1.24), .02, rot=(4, 0, -s * 8)), .08, 2, (s * .715, .994, 1.24))], (s * .715, .994, 1.24), root)
    st = [tube('steel', [(-.40, .60, .99), (-.32, .66, 1.0), (-.08, .72, .99), (.08, .72, .99), (.32, .66, 1.0), (.40, .60, .99)], .013), both(tube('grip', [(.33, .652, 1.0), (.44, .565, .985)], .021, sub=1)), both(box('black', (.07, .06, .055), (.305, .672, 1.0), .015)), box('black', (.17, .09, .09), (0, .72, .98), .03), cyl('black', (0, .72, .98), (0, .98, .45), .03), both(tube('steel', [(.31, .70, .995), (.45, .63, .975)], .006, sub=1))]
    node('Steer', st, (0, .72, .98), root)
    if player:
        node('Gauge', [move(dial_uv(cyl('gauge', (0, .874, 0), (0, .879, 0), .06, seg=32), .06, 2), (0, 0, 1.0))], (0, .876, 1.0), root)
        node('Needle_Speed', [box('needle', (.004, .003, .046), (0, .868, 1.018), .001)], (0, .868, 1.0), root)
    put_wheel('Wheel_F', (0, 1.0, .2), root, r=.2, w=.1, style='steel')
    for s, t in ((-1, 'L'), (1, 'R')): put_wheel('Wheel_R' + t, (s * .52, -.80, .2), root, r=.2, w=.1, style='steel', side=s)
    empty('Eye', (0, .22, 1.30), root); empty('Seat_Driver', (0, .1, .76), root); empty('Seat_Rear1', (-.28, -.72, .73), root); empty('Seat_Rear2', (.28, -.72, .73), root); empty('Light_Head', (0, 1.3, .66), root); empty('Light_Brake', (0, -1.25, .72), root)
    return root

def auto(): return _auto('auto')
def auto_cng(): return _auto('auto_cng', low='auto_green', top='auto_yellow')
def player_auto(): return _auto('player_auto', True)
