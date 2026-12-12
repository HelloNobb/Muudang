"""ChatGPT 4:5 magenta-background portrait -> portrait 128x160 + face 80x96 at the same pixel scale.
Usage: python3 -I pixelize3.py <out dir> <source image>=<name> ...   (writes portrait_<name>.png, face_<name>.png)"""
import os
import sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelize import block_downscale, drop_specks, save  # noqa: E402
import pixelize  # noqa: E402


def load_any(path):
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.int16)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    bg = (r - g > 50) & (b - g > 50)  # also catches the purple-tinted edge pixels blended with magenta
    return rgb, ~bg


if __name__ == "__main__":
    pixelize.OUT = sys.argv[1]
    for arg in sys.argv[2:]:
        src, name = arg.split("=")
        rgb, fg = load_any(src)
        rows, cols = np.where(fg.any(axis=1))[0], np.where(fg.any(axis=0))[0]
        top = rows[0]
        scale = (cols[-1] - cols[0]) / 124  # fill the frame width like the older portraits; the bottom hides behind the table
        save(drop_specks(block_downscale(rgb, fg, (cols[0] + cols[-1]) / 2 - 64 * scale, top - 14 * scale, scale, 128, 160), 40),
             f"portrait_{name}.png")
        head = fg[top: top + int(rgb.shape[0] * 0.3)]
        cx = np.where(head.any(axis=0))[0].mean()
        save(drop_specks(block_downscale(rgb, fg, cx - 40 * scale, max(0, top - 3 * scale), scale, 80, 96), 20),
             f"face_{name}.png")
