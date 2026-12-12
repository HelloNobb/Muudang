# Gemini 장면 그림(2304x1728, 9px 격자 = 원래 256x192 픽셀아트)을 격자대로 1배 복원한 뒤
# 장면 카드 크기 160x120으로 잘라낸다. 비정수 축소는 하지 않는다 (예전 1.6배 축소는 픽셀이 깨졌다).
# 공용 48색으로 강제 변환하면 흰 셔츠가 분홍·청록으로 변해, 그림마다 자기 색에서 뽑은 48색으로 줄여 칸 노이즈만 없앤다 (공용 팔레트는 TODO(기획)).
# 사용: python3 -I scenes.py <출력폴더> <원본.png>=<카드id>[@가로시작,세로시작] ...
# 현재 카드 5장: S=ArtSource/Scenes; scenes.py Assets/A_Explore/Art/Explore/Scenes $S/husband_drawer_src.png=husband_drawer@48,32
#   $S/laundry_basket_src.png=laundry_basket@48,44 $S/navigation_src.png=navigation@54,36 $S/shopping_bag_src.png=shopping_bag@48,40 $S/shirt_src.png=shirt@40,34
import sys
import numpy as np
from PIL import Image

W, H = 160, 120
CELL = 9
COLORS = 48


def native(path):
    """격자 칸마다 가운데 5x5의 중앙값을 그 칸의 색으로 쓴다 (칸 경계의 번진 색을 피한다)."""
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.int32)
    h, w = rgb.shape[0] // CELL, rgb.shape[1] // CELL
    cells = rgb[:h * CELL, :w * CELL].reshape(h, CELL, w, CELL, 3)[:, 2:7, :, 2:7]
    return np.median(cells.transpose(0, 2, 1, 3, 4).reshape(h, w, 25, 3), axis=2).astype(np.int32)


if __name__ == "__main__":
    out_dir = sys.argv[1]
    for arg in sys.argv[2:]:
        src, rest = arg.split("=")
        card_id, _, offset = rest.partition("@")
        img = native(src)
        # 기본은 가운데. 원본 오른쪽 아래 워터마크는 잘라내는 범위 밖에 있다.
        x0, y0 = map(int, offset.split(",")) if offset else ((img.shape[1] - W) // 2, (img.shape[0] - H) // 2)
        card = Image.fromarray(img[y0:y0 + H, x0:x0 + W].astype(np.uint8))
        card.quantize(COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB").save(f"{out_dir}/{card_id}.png")
        print("wrote", card_id, "crop", x0, y0, "of", img.shape[1], "x", img.shape[0])
