"""ChatGPT magenta-background portrait -> portrait 128x160 + face 80x96, both at 1x of the art's own pixel grid.
Usage: python3 -I pixelize3.py <out dir> <source image>=<name>[@grid px] ...   (writes portrait_<name>.png, face_<name>.png)"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelgrid import bbox, place, rebuild, save  # noqa: E402

if __name__ == "__main__":
    out = sys.argv[1]
    for arg in sys.argv[2:]:
        src, rest = arg.split("=")
        name, _, step = rest.partition("@")
        img, step_x, step_y = rebuild(src, float(step) if step else None)
        x0, y0, x1, y1 = bbox(img)
        print(name, "grid", round(step_x, 2), round(step_y, 2), "art", img.shape[1], "x", img.shape[0], "figure", x1 - x0, "x", y1 - y0)
        save(place(img, (x0, y0, x1, y1), 128, 160), f"{out}/portrait_{name}.png")  # bottom-aligned: the bottom hides behind the table
        # face: 80 px around the head center (the top 30% of the figure), from just above the hair
        head = img[y0:y0 + (y1 - y0) * 3 // 10, :, 3] > 0
        cx = int(head.any(axis=0).nonzero()[0].mean())
        save(place(img, (cx - 40, max(0, y0 - 3), cx + 40, y1), 80, 96, 0), f"{out}/face_{name}.png")
