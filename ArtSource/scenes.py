# Gemini 장면 그림(2304x1728)을 장면 카드 크기 160x120으로 줄이고 우하단 워터마크를 지운다.
# 사용: python3 scenes.py <출력폴더> <원본.png>=<카드id> ...
import sys
import numpy as np
from PIL import Image

W, H = 160, 120


def downscale(path):
    rgb = np.asarray(Image.open(path).convert("RGB"))
    s = rgb.shape[1] / W
    out = np.zeros((H, W, 3), np.uint8)
    for y in range(H):
        for x in range(W):
            block = rgb[int(y * s):int((y + 1) * s), int(x * s):int((x + 1) * s)].reshape(-1, 3)
            out[y, x] = np.median(block, axis=0)
    return out


def remove_watermark(img):
    # 워터마크 반짝이는 원본 (2144~2239, 1568~1663), 즉 출력 (148~156, 108~116)에 있다. 바로 왼쪽 칸을 복사해 덮는다.
    img[108:117, 148:157] = img[108:117, 139:148]
    return img


if __name__ == "__main__":
    out_dir = sys.argv[1]
    for arg in sys.argv[2:]:
        src, card_id = arg.split("=")
        Image.fromarray(remove_watermark(downscale(src))).save(f"{out_dir}/{card_id}.png")
