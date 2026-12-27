"""Paint variants of textured bikes: blender -b --factory-startup -P art/blender/recolour.py
Only the painted panels change; dirt, metal and shading stay. Output: Resources/Vehicles/Textures/<name>_v<k>_diff.jpg"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from licensed import *
D = f'{RES}/Vehicles/Textures'
def run(name, hue, width, colours, satmin=.25):
    im = bpy.data.images.load(f'{D}/{name}_diff.jpg'); a = pixels(im, 4096); rgb = a[..., :3]; mx, mn = rgb.max(-1), rgb.min(-1); d = np.maximum(mx - mn, 1e-4); r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60; sat = d / np.maximum(mx, 1e-3); off = np.abs((h - hue + 180) % 360 - 180); m = np.clip((width - off) / 12, 0, 1) * np.clip((sat - satmin) / .15, 0, 1); m = m[..., None]; ref = np.quantile(mx[m[..., 0] > .5], .6); shine = (mx / ref)[..., None]
    for k, c in enumerate(colours): out = a.copy(); out[..., :3] = rgb * (1 - m) + np.clip(np.array(c) * shine + np.clip(shine - 1.3, 0, 1) * .25, 0, 1) * m; save(out, f'{D}/{name}_v{k + 1}_diff.jpg')
    print('RECOLOUR', name, round(float((m > .5).mean()), 3))
run('scooter', 208, 38, [(.42, .05, .07), (.45, .46, .48), (.09, .09, .10), (.72, .72, .70)], .22)
run('ybr', 228, 40, [(.55, .04, .05), (.07, .07, .08), (.36, .38, .40)], .3)
run('classic_metal', 2, 22, [(.05, .05, .06), (.05, .14, .10)], .45)
