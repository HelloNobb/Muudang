# ChatGPT 인트로 칸 원본 12장(격자 픽셀아트)을 칸 크기 그대로(1px = 캔버스 1px), 12칸 공용 48색 스프라이트로 바꾼다.
# 원본 블록 격자를 찾고 블록 하나를 2x2로 나눠 각 칸 가운데 색을 읽는다. 블록은 2x2px, 반 블록 외곽선은 1px로 원본 그대로 남는다.
# 사용: python3 -I intro.py <원본 폴더(intro_R_C_src.png)> <출력 폴더>
import sys
import numpy as np
from PIL import Image

COLORS = 48
PANEL_H = 166
WIDE, NARROW = 360, 252


def panel_size(col):
    return (WIDE if col in (1, 4) else NARROW), PANEL_H


def period(edges, expected):
    # 색이 바뀌는 위치들에 가장 잘 맞는 격자 주기를 expected 주변 ±25%에서 찾는다.
    pos = np.arange(len(edges))
    ps = np.arange(expected * 0.75, expected * 1.25, 0.01)
    return ps[np.argmax([abs((edges * np.exp(2j * np.pi * pos / p)).sum()) for p in ps])]


def boundaries(edges, p):
    # ChatGPT 격자는 조금씩 밀리므로, 간격을 주기의 0.7~1.3배로 제한한 채 경계 강도 합이 최대인 경계열을 DP로 고른다.
    n = len(edges)
    lo, hi = max(1, int(p * 0.7)), int(np.ceil(p * 1.3))
    score = np.full(n + 1, -np.inf)
    prev = np.full(n + 1, -1)
    score[:hi] = 0.0  # 첫 경계는 이미지 시작 근처 어디든
    cost = np.percentile(edges, 75)  # 경계마다 비용을 빼서 약한 경계로 칸을 쪼개지 않게 한다
    for x in range(1, n + 1):
        gain = (edges[x - 1] if x - 1 < len(edges) else 0.0) - cost
        for d in range(lo, hi + 1):
            if x - d >= 0 and score[x - d] + gain > score[x]:
                score[x], prev[x] = score[x - d] + gain, x - d
    x = n - hi + int(np.argmax(score[n - hi:])) + 1  # 마지막 경계도 끝 근처 어디든
    cuts = []
    while x > 0 and prev[x] >= 0:
        cuts.append(x)
        x = prev[x]
    return sorted(cuts)


def halves(cuts):
    # 블록 경계 사이에 가운데 경계를 하나씩 넣어 블록을 반으로 나눈다.
    out = []
    for a, b in zip(cuts, cuts[1:]):
        out += [a, (a + b) // 2]
    return out + [cuts[-1]]


def native(src, nw, nh):
    # 원본 격자 경계를 찾아 격자 칸 중앙부의 중앙값 색으로 원래 해상도 이미지를 만든다.
    rgb = np.asarray(src).astype(int)
    diff_x = (np.abs(np.diff(rgb, axis=1)).sum(axis=2) > 40).sum(axis=0).astype(float)
    diff_y = (np.abs(np.diff(rgb, axis=0)).sum(axis=2) > 40).sum(axis=1).astype(float)
    px, py = period(diff_x, rgb.shape[1] / nw * 2), period(diff_y, rgb.shape[0] / nh * 2)
    xs, ys = halves(boundaries(diff_x, px)), halves(boundaries(diff_y, py))
    out = np.zeros((len(ys) - 1, len(xs) - 1, 3), np.uint8)
    for j in range(len(ys) - 1):
        y0, y1 = ys[j], ys[j + 1]
        for i in range(len(xs) - 1):
            x0, x1 = xs[i], xs[i + 1]
            cell = rgb[y0 + (y1 - y0) // 4:y1 - (y1 - y0) // 4, x0 + (x1 - x0) // 4:x1 - (x1 - x0) // 4]
            out[j, i] = np.median(cell.reshape(-1, 3), axis=0)
    return out, px, py


def fit(img, nw, nh):
    # 원래 해상도가 목표와 다르면 가운데를 자르고, 모자라면 가장자리 줄을 복제해 채운다.
    h, w = img.shape[:2]
    if w >= nw:
        x0 = (w - nw) // 2
        img = img[:, x0:x0 + nw]
    else:
        img = np.pad(img, ((0, 0), ((nw - w) // 2, nw - w - (nw - w) // 2), (0, 0)), mode="edge")
    if h >= nh:
        y0 = (h - nh) // 2
        img = img[y0:y0 + nh]
    else:
        img = np.pad(img, (((nh - h) // 2, nh - h - (nh - h) // 2), (0, 0), (0, 0)), mode="edge")
    return img


def shared_palette(images):
    # 12장의 픽셀을 모아 k-means로 48색을 고른다. 시작점을 서로 가장 먼 색으로 잡아 작은 포인트색도 남긴다.
    pixels = np.concatenate([im.reshape(-1, 3) for im in images]).astype(float)
    centers = [pixels.mean(axis=0)]
    dist = ((pixels - centers[0]) ** 2).sum(axis=1)
    for _ in range(COLORS - 1):
        centers.append(pixels[dist.argmax()])
        dist = np.minimum(dist, ((pixels - centers[-1]) ** 2).sum(axis=1))
    centers = np.array(centers)
    for _ in range(15):
        label = ((pixels[:, None, :] - centers[None]) ** 2).sum(axis=2).argmin(axis=1)
        for k in range(COLORS):
            if (label == k).any():
                centers[k] = pixels[label == k].mean(axis=0)
    return np.round(centers).astype(np.uint8)


if __name__ == "__main__":
    src_dir, out_dir = sys.argv[1], sys.argv[2]
    keys = [(r, c) for r in (1, 2, 3) for c in (1, 2, 3, 4)]
    natives = {}
    for r, c in keys:
        w, h = panel_size(c)
        src = Image.open(f"{src_dir}/intro_{r}_{c}_src.png").convert("RGB")
        img, px, py = native(src, w, h)
        print(f"intro_{r}_{c}: block {px:.2f}x{py:.2f} -> {img.shape[1]}x{img.shape[0]}, target {w}x{h}")
        natives[(r, c)] = fit(img, w, h)
    palette = shared_palette(list(natives.values()))
    for (r, c), img in natives.items():
        idx = ((img.reshape(-1, 3)[:, None, :].astype(int) - palette[None].astype(int)) ** 2).sum(axis=2).argmin(axis=1)
        out = palette[idx].reshape(img.shape)
        Image.fromarray(out).save(f"{out_dir}/intro_{r}_{c}.png")
