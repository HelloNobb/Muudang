"""Second batch: client expression portraits, customer back views, object sheet.
Usage: python3 -I pixelize2.py <source dir> <out dir>"""
import os
import sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelize import load, block_downscale, components, drop_specks, save  # noqa: E402

SRC, OUT = sys.argv[1], sys.argv[2]
EXPRESSIONS = ["neutral", "surprised", "happy", "angry", "sad"]


def grid_size(rgb, fg):
    """Estimate the art-pixel size in source pixels from where colors change along rows."""
    diff = np.abs(np.diff(rgb, axis=1)).sum(axis=2) > 60
    diff &= fg[:, 1:] & fg[:, :-1]
    xs = np.nonzero(diff)[1].astype(float)
    best, best_score = 1.0, 0.0
    scores = {}
    for p in np.arange(6, 40, 0.1):
        scores[p] = abs(np.exp(2j * np.pi * xs / p).mean())
    top = max(scores.values())
    # largest period that still scores near the top (smaller divisors also score high)
    return max(p for p, s in scores.items() if s > 0.85 * top)


def bbox(mask):
    ys, xs = np.nonzero(mask)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


# 1) Client expressions: five busts side by side -> portrait 128x160 + face 80x96 each.
rgb, fg = load("client_expressions_src.png")
col_w = rgb.shape[1] / 5
subs, boxes = [], []
for i in range(5):
    sub = np.zeros_like(fg)  # only this column, so the touching neighbor bust is not picked up
    sub[:, int(i * col_w):int((i + 1) * col_w)] = fg[:, int(i * col_w):int((i + 1) * col_w)]
    subs.append(sub)
    boxes.append(bbox(sub))
scale = max(max((x1 - x0) / 128, (y1 - y0) / 160) for x0, y0, x1, y1 in boxes)
for name, sub, (x0, y0, x1, y1) in zip(EXPRESSIONS, subs, boxes):
    cx = (x0 + x1) / 2
    save(drop_specks(block_downscale(rgb, sub, cx - 64 * scale, y1 - 160 * scale, scale, 128, 160), 200),
         f"portrait_client_{name}.png")
    head = sub[y0:y0 + int((y1 - y0) * 0.4), x0:x1]
    hx = x0 + np.nonzero(head.any(axis=0))[0].mean()
    save(drop_specks(block_downscale(rgb, sub, hx - 40 * scale, y0 - 3 * scale, scale, 80, 96), 20),
         f"face_client_{name}.png")

# 2) Customer back views: two sprites -> 32x48, shared scale, standing on the bottom edge.
rgb, fg = load("customer_backs_src.png")
half = rgb.shape[1] // 2
boxes = []
for x_from, x_to in ((0, half), (half, rgb.shape[1])):
    sub = np.zeros_like(fg)
    sub[:, x_from:x_to] = fg[:, x_from:x_to]
    boxes.append(bbox(sub))
scale = max(max((x1 - x0) / 32, (y1 - y0) / 48) for x0, y0, x1, y1 in boxes)
for name, (x0, y0, x1, y1) in zip(("customer_2.png", "customer_3.png"), boxes):
    save(drop_specks(block_downscale(rgb, fg, (x0 + x1) / 2 - 16 * scale, y1 - 48 * scale, scale, 32, 48), 4), name)

# 3) Objects: each separate island is one object, cut at the sheet's own art-pixel size.
rgb, fg = load("objects_src.png")
names = sys.argv[3].split(",")
scale = grid_size(rgb, fg)
step = 8
small = fg[::step, ::step]
# grow the mask a little so small detached parts (handles, lids) join their object
grown = small.copy()
for dy in (-2, -1, 0, 1, 2):
    for dx in (-2, -1, 0, 1, 2):
        grown |= np.roll(np.roll(small, dy, 0), dx, 1)
comps = [c for c in components(grown) if len(c) > 40]
objs = []
for pts in comps:
    ys, xs = zip(*pts)
    objs.append((min(ys) * step, min(xs) * step, (max(ys) + 1) * step, (max(xs) + 1) * step))
# reading order: rows (by center y bucket), then left to right
row_h = rgb.shape[0] / 3
objs.sort(key=lambda b: (int(((b[0] + b[2]) / 2) // row_h), b[1]))
print("object grid", round(scale, 2), "count", len(objs))
for name, (y0, x0, y1, x1) in zip(names, objs):
    w, h = int(np.ceil((x1 - x0) / scale)) + 2, int(np.ceil((y1 - y0) / scale)) + 2
    img = drop_specks(block_downscale(rgb, fg, x0 - scale, y0 - scale, scale, w, h), 3)
    a = img[..., 3] > 0
    bx0, by0, bx1, by1 = bbox(a)
    save(img[by0:by1, bx0:bx1].copy(), f"{name}.png")
