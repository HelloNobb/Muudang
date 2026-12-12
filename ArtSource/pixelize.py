"""Turn Gemini magenta-background pixel art into game-size transparent PNGs."""
import sys
from collections import deque
import numpy as np
from PIL import Image

SRC, OUT = sys.argv[1], sys.argv[2]


def load(name):
    rgb = np.asarray(Image.open(f"{SRC}/{name}").convert("RGB")).astype(np.int16)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    bg = (r - g > 90) & (b - g > 90) & (r > 150) & (b > 150)
    return rgb, ~bg


def block_downscale(rgb, fg, x0, y0, scale, out_w, out_h):
    """Each output pixel = median color of the foreground pixels in its source block (majority alpha)."""
    out = np.zeros((out_h, out_w, 4), np.uint8)
    for oy in range(out_h):
        for ox in range(out_w):
            sx0, sy0 = int(x0 + ox * scale), int(y0 + oy * scale)
            sx1, sy1 = int(x0 + (ox + 1) * scale), int(y0 + (oy + 1) * scale)
            if sx0 < 0 or sy0 < 0 or sx1 > rgb.shape[1] or sy1 > rgb.shape[0]:
                continue
            m = fg[sy0:sy1, sx0:sx1]
            if m.mean() <= 0.5:
                continue
            px = rgb[sy0:sy1, sx0:sx1][m]
            out[oy, ox, :3] = np.median(px, axis=0)
            out[oy, ox, 3] = 255
    return out


def components(mask):
    h, w = mask.shape
    seen = np.zeros_like(mask, bool)
    comps = []
    for y in range(h):
        for x in range(w):
            if mask[y, x] and not seen[y, x]:
                q, pts = deque([(y, x)]), []
                seen[y, x] = True
                while q:
                    cy, cx = q.popleft()
                    pts.append((cy, cx))
                    for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True
                            q.append((ny, nx))
                comps.append(pts)
    return comps


def drop_specks(img, min_size):
    """Remove small islands (Gemini sparkle watermark, noise)."""
    for pts in components(img[..., 3] > 0):
        if len(pts) < min_size:
            for y, x in pts:
                img[y, x] = 0
    return img


def save(img, name):
    Image.fromarray(img, "RGBA").save(f"{OUT}/{name}")
    print("wrote", name, img.shape[1], "x", img.shape[0])


if __name__ == "__main__":
    # Portraits: whole image -> 128x160; faces: head crop at the same pixel scale -> 80x96.
    for who in ("client", "shaman", "ghost"):
        rgb, fg = load(f"portrait_{who}_src.png")
        scale = rgb.shape[1] / 128
        save(drop_specks(block_downscale(rgb, fg, 0, 0, scale, 128, 160), 40), f"portrait_{who}.png")
        rows = np.where(fg.any(axis=1))[0]
        top = rows[0]
        head = fg[top: top + int(rgb.shape[0] * 0.3)]
        cx = np.where(head.any(axis=0))[0].mean()
        fx0 = cx - 40 * scale
        fy0 = max(0, top - 3 * scale)
        save(drop_specks(block_downscale(rgb, fg, fx0, fy0, scale, 80, 96), 20), f"face_{who}.png")

    # Mini sheet: three sprites left to right, one shared scale so pixel size matches.
    rgb, fg = load("mini_sheet_src.png")
    step = 8
    small = fg[::step, ::step]
    comps = sorted(components(small), key=len, reverse=True)[:3]
    boxes = []
    for pts in comps:
        ys, xs = zip(*pts)
        boxes.append((min(xs) * step, min(ys) * step, (max(xs) + 1) * step, (max(ys) + 1) * step))
    boxes.sort()
    targets = [("customer_1.png", 32, 48), ("shaman.png", 48, 48), ("ghost.png", 40, 48)]
    scale = max(max((x1 - x0) / tw, (y1 - y0) / th) for (x0, y0, x1, y1), (_, tw, th) in zip(boxes, targets))
    for (x0, y0, x1, y1), (name, tw, th) in zip(boxes, targets):
        sw, sh = (x1 - x0) / scale, (y1 - y0) / scale
        ox = x0 - (tw - sw) / 2 * scale  # center horizontally
        oy = y1 - th * scale             # stand on the bottom edge
        save(drop_specks(block_downscale(rgb, fg, ox, oy, scale, tw, th), 4), name)
    print("mini scale", round(scale, 2), "boxes", boxes)
