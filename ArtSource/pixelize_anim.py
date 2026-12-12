"""Cut an evenly spaced magenta-background animation sheet into same-size sprites at 1x of the art's own pixel grid.
Each cell -> <prefix><row>_<col>.png (or <prefix><col>.png for one row), centered, feet on the bottom edge.
Usage: python3 -I pixelize_anim.py <sheet> <out dir> <prefix> <rows> <cols> <canvas w> <canvas h> [column order e.g. 1,2,3,0 or -] [grid px]"""
import os
import sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelgrid import place, rebuild, save  # noqa: E402
from pixelize import components  # noqa: E402

sheet, out, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
rows, cols, cw, ch = map(int, sys.argv[4:8])
order = list(map(int, sys.argv[8].split(","))) if len(sys.argv) > 8 and sys.argv[8] != "-" else list(range(cols))
step = float(sys.argv[9]) if len(sys.argv) > 9 else None  # for sheets whose grid is too uneven to detect

img, step_x, step_y = rebuild(sheet, step)
print("grid", round(step_x, 2), round(step_y, 2), "art", img.shape[1], "x", img.shape[0])
# sprites are found as islands (grown by 1 px so loose wisps and hair tips join their body), not by even cells:
# AI sheets are not evenly spaced. Biggest rows*cols islands, read in rows top to bottom, each row left to right.
alpha = img[..., 3] > 0
grown = alpha.copy()
for dy in range(-1, 2):
    for dx in range(-1, 2):
        grown |= np.roll(np.roll(alpha, dy, 0), dx, 1)
islands = sorted(components(grown), key=len, reverse=True)[:rows * cols]
islands.sort(key=lambda pts: np.mean([y for y, _ in pts]))
for r in range(rows):
    row = sorted(islands[r * cols:(r + 1) * cols], key=lambda pts: np.mean([x for _, x in pts]))
    for i, c in enumerate(order):
        region = np.zeros_like(alpha)
        for y, x in row[c]:
            region[y, x] = True
        cell = np.where((region & alpha)[..., None], img, 0).astype(np.uint8)
        ys, xs = np.nonzero(cell[..., 3])
        bx0, by0, bx1, by1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        if bx1 - bx0 > cw or by1 - by0 > ch:
            print("  warning: sprite", r, c, "is", bx1 - bx0, "x", by1 - by0, "bigger than the canvas, edges cut")
        name = f"{prefix}{i}.png" if rows == 1 else f"{prefix}{r}_{i}.png"
        save(place(cell, (bx0, by0, bx1, by1), cw, ch), f"{out}/{name}")
print("wrote", rows * cols, "sprites")
