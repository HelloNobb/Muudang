"""Cut an evenly spaced magenta-background animation sheet into same-size game sprites.
Each cell -> <prefix><row>_<col>.png (or <prefix><col>.png for one row), bottom-aligned, one shared scale.
Usage: python3 -I pixelize_anim.py <sheet> <out dir> <prefix> <rows> <cols> <canvas w> <canvas h> <figure height px> [column order e.g. 1,2,3,0]"""
import os
import sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelize import block_downscale, components, drop_specks  # noqa: E402
from pixelize3 import load_any  # noqa: E402
from PIL import Image

sheet, out, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
rows, cols, cw, ch, figure_h = map(int, sys.argv[4:9])
order = list(map(int, sys.argv[9].split(","))) if len(sys.argv) > 9 else list(range(cols))

rgb, fg = load_any(sheet)
cell_h, cell_w = rgb.shape[0] / rows, rgb.shape[1] / cols
boxes = {}
for r in range(rows):
    for c in range(cols):
        sub = np.zeros_like(fg)
        y0, y1, x0, x1 = int(r * cell_h), int((r + 1) * cell_h), int(c * cell_w), int((c + 1) * cell_w)
        sub[y0:y1, x0:x1] = fg[y0:y1, x0:x1]
        # drop pieces of the neighbor rows' tails that bleed into this cell: keep only big islands (checked at 1/4 size)
        step = 4
        islands = components(sub[::step, ::step])
        biggest = max(len(pts) for pts in islands)
        keep = np.zeros_like(sub)
        for pts in islands:
            if len(pts) >= biggest * 0.1:
                for y, x in pts:
                    keep[y * step:(y + 1) * step, x * step:(x + 1) * step] = True
        sub &= keep
        ys, xs = np.nonzero(sub)
        boxes[r, c] = (sub, xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
# one scale for the whole sheet: the tallest figure becomes figure_h pixels, unless a wide one would not fit the canvas
scale = max(max(b[4] - b[2] for b in boxes.values()) / figure_h, max(b[3] - b[1] for b in boxes.values()) / cw)
for r in range(rows):
    for i, c in enumerate(order):
        sub, x0, y0, x1, y1 = boxes[r, c]
        img = drop_specks(block_downscale(rgb, sub, (x0 + x1) / 2 - cw / 2 * scale, y1 - (ch - 1) * scale, scale, cw, ch), 3)
        name = f"{prefix}{i}.png" if rows == 1 else f"{prefix}{r}_{i}.png"
        Image.fromarray(img, "RGBA").save(f"{out}/{name}")
        print("wrote", name)
print("scale", round(scale, 2))
