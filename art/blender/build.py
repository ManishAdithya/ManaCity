"""blender -b --factory-startup -P art/blender/build.py -- <id,...|all> [--preview dir]"""
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import time, importlib, lib
a = sys.argv[sys.argv.index('--') + 1:]; ROOT = os.path.abspath(os.path.join(HERE, '../..')); OUT = os.path.join(ROOT, 'Game/Assets/Resources/Vehicles')
prev = a[a.index('--preview') + 1] if '--preview' in a else None
REG = {}
for mod in ('cars', 'autos', 'bikes', 'heavy'):
    if os.path.exists(os.path.join(HERE, mod + '.py')): m = importlib.import_module(mod); REG.update({k: v for k, v in vars(m).items() if callable(v) and getattr(v, '__module__', '') == mod and v.__code__.co_argcount == 0 and not k.startswith('_')})
for k in (list(REG) + ['parked_scooter', 'parked_motorcycle'] if a[0] == 'all' else a[0].split(',')):
    t = time.time(); lib.reset(); root = REG[k.replace('parked_', '')]()
    if k.startswith('parked_'): lib.export(lib.parked(root, k, 6500), os.path.join(OUT, '../Props', k + '.fbx')); continue
    if prev:
        import mathutils; hd = os.path.join(ROOT, 'art/source/hdris/kloofendal_48d_partly_cloudy_puresky.hdr'); os.makedirs(prev, exist_ok=True)
        big = {'bus': 2.4, 'truck': 1.9}.get(k.split('_')[0], .52 if k in ('scooter', 'motorcycle', 'player_bike') else .75 if 'auto' in k else 1)
        lib.render(f'{prev}/{k}_f.jpg', (-3.6 * big, 5.2 * big, 1.9 * big), (0, 0, .62 * big), hdri=hd); lib.render(f'{prev}/{k}_r.jpg', (3.9 * big, -5 * big, 1.6 * big), (0, 0, .62 * big))
        eye = lib.bpy.data.objects.get('Eye')
        if eye: e = lib.world_pivot(eye); lib.render(f'{prev}/{k}_eye.jpg', e, e + mathutils.Vector((0, 1, -.22)), lens=20)
    lib.export(root, os.path.join(OUT, k.replace('make_', '') + '.fbx'))
    print(f'TIME {k} {time.time() - t:.1f}s')
