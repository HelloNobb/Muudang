"""Rebuild AI 'pixel art' at 1x: find its own (possibly uneven) pixel grid and take one color per cell.
Never resizes by a non-integer ratio. Magenta (#FF00FF) background becomes transparent."""
import numpy as np
from PIL import Image


def load(path):
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.int32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    background = (r - g > 50) & (b - g > 50)
    return rgb, ~background


def period(profile):
    """Strongest repeat distance (source px per art pixel) of the edge profile along one axis."""
    positions = np.repeat(np.arange(len(profile)), profile.astype(int))
    best, best_score = 8.0, 0.0
    scores = {p: abs(np.exp(2j * np.pi * positions / p).mean()) for p in np.arange(4, 40, 0.05)}
    top = max(scores.values())
    return max(p for p, s in scores.items() if s > 0.85 * top)  # largest period near the top (divisors also score high)


def grid_lines(profile, step):
    """Cell borders: from each border, look for the strongest edge near border + step."""
    lines = [int(np.argmax(profile[:int(step) + 1]))]
    while lines[-1] + step * 1.35 < len(profile):
        lo, hi = int(lines[-1] + step * 0.65), int(lines[-1] + step * 1.35)
        window = profile[lo:hi + 1]
        lines.append(lo + int(np.argmax(window)) if window.max() > 0 else int(round(lines[-1] + step)))
    return lines


def rebuild(path, step=None):
    """Returns (RGBA uint8 image at 1x, step x, step y). Pass step when the art's grid is too uneven to detect."""
    rgb, fg = load(path)
    edges_x = (np.abs(np.diff(rgb, axis=1)).sum(axis=2) > 60) & fg[:, 1:] & fg[:, :-1]
    edges_y = (np.abs(np.diff(rgb, axis=0)).sum(axis=2) > 60) & fg[1:] & fg[:-1]
    profile_x, profile_y = edges_x.sum(axis=0).astype(float), edges_y.sum(axis=1).astype(float)
    step_x, step_y = (step, step) if step else (period(profile_x), period(profile_y))
    xs, ys = grid_lines(profile_x, step_x), grid_lines(profile_y, step_y)
    out = np.zeros((len(ys) - 1, len(xs) - 1, 4), np.uint8)
    for j in range(len(ys) - 1):
        for i in range(len(xs) - 1):
            # inner part of the cell only, so blended border colors do not leak in
            y0, y1, x0, x1 = ys[j] + 1, ys[j + 1] + 1, xs[i] + 1, xs[i + 1] + 1
            my, mx = max(1, (y1 - y0) // 4), max(1, (x1 - x0) // 4)
            cell, mask = rgb[y0 + my:y1 - my, x0 + mx:x1 - mx], fg[y0 + my:y1 - my, x0 + mx:x1 - mx]
            if mask.size == 0 or mask.mean() <= 0.5:
                continue
            out[j, i, :3] = np.median(cell[mask], axis=0)
            out[j, i, 3] = 255
    return out, step_x, step_y


def bbox(img):
    ys, xs = np.nonzero(img[..., 3])
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def place(img, box, width, height, top=None):
    """Copy box of img into a width x height canvas, centered horizontally; bottom-aligned unless top is given."""
    x0, y0, x1, y1 = box
    canvas = np.zeros((height, width, 4), np.uint8)
    dx = (width - (x1 - x0)) // 2
    dy = top if top is not None else height - (y1 - y0)
    for y in range(y0, y1):
        ty = y - y0 + dy
        if not (0 <= ty < height and 0 <= y < img.shape[0]):
            continue
        for x in range(x0, x1):
            tx = x - x0 + dx
            if 0 <= tx < width and 0 <= x < img.shape[1]:
                canvas[ty, tx] = img[y, x]
    return canvas


def save(img, path):
    Image.fromarray(img, "RGBA").save(path)
