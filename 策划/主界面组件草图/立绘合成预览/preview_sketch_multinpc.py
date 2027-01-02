# -*- coding: utf-8 -*-
"""多 NPC 服务窗立绘预览（P 图做法，与 paste_portrait_into_08.py 一致）。
底图 = 08-功能按钮与物品方案.png 原图（只读，不覆盖）；输出到本目录。
规则：立绘高度 = 1536 × 0.55 × 覆盖 zoom；头顶 y=95、水平居中 x=956；
      npc_art_layout 的 offset_x/offset_y 叠加；玻璃 18% 染色、斜反光线压回、桌沿 y=392 裁切。"""
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(r"G:/AIGame_Proj01")
SKETCH = ROOT / "策划/主界面组件草图/08-功能按钮与物品方案.png"
ART_DIR = ROOT / "GameProj/Assets/Resources/Art/Npc_Draw"
DATA = ROOT / "GameProj/Assets/Resources/Data"
OUT = ROOT / "策划/主界面组件草图/立绘合成预览/08-服务窗-多NPC效果.png"

GLASS = (665, 51, 1247, 510)
TABLE_Y = 392
SCALE = 0.55
HEAD_TOP_Y = 95
CENTER_X = 956
GLASS_RGB = np.array([43, 56, 60], dtype=np.float32)   # 兜底；实际从底图玻璃区主色动态取
TINT = 0.18
NAMES = ["mira", "heber", "merc_ron", "lune", "durin", "rudy", "ruga", "isabella_hunt"]
CROP = (630, 0, 1300, 560)
COLS = 4

ovs = {r["art"]: r for r in json.load(open(DATA / "npc_art_layout.json", encoding="utf-8"))["rows"]}
base = np.array(Image.open(SKETCH).convert("RGB")).astype(np.float32)
orig = base.copy()
# 玻璃底色（主色，草图改色不用改脚本）＋ 与底色不同的像素＝反光线/标注
gx0, gy0, gx1, gy1 = GLASS[0] + 1, GLASS[1] + 1, GLASS[2] - 1, TABLE_Y - 1
reg0 = orig[gy0:gy1, gx0:gx1]
_flat = reg0.reshape(-1, 3).astype(np.int32)
_vals, _counts = np.unique(_flat, axis=0, return_counts=True)
GLASS_RGB = _vals[_counts.argmax()].astype(np.float32)
line_mask = np.abs(reg0 - GLASS_RGB).sum(2) > 12

cells = []
for name in NAMES:
    arr = base.copy()
    im = Image.open(ART_DIR / f"{name}.png").convert("RGBA")
    ov = ovs.get(name)
    zoom = ov["zoom"] if ov and ov["zoom"] > 0 else 1.0
    dx = ov["offset_x"] if ov else 0
    dy = ov["offset_y"] if ov else 0
    h = 1536 * SCALE * zoom
    s = h / im.height
    w = im.width * s
    im2 = im.resize((int(round(w)), int(round(h))), Image.LANCZOS)
    px = int(round(CENTER_X - w / 2 + dx))
    py = int(round(HEAD_TOP_Y - 20 * SCALE + dy))
    p = np.array(im2).astype(np.float32)
    x0, y0 = max(px, GLASS[0] + 1), max(py, GLASS[1] + 1)
    x1, y1 = min(px + im2.width, GLASS[2] - 1), min(py + im2.height, TABLE_Y - 1)
    if x1 > x0 and y1 > y0:
        crop = p[y0 - py:y1 - py, x0 - px:x1 - px]
        alpha = crop[:, :, 3:4] / 255.0
        rgb = crop[:, :, :3] * (1 - TINT) + GLASS_RGB * TINT
        region = arr[y0:y1, x0:x1]
        arr[y0:y1, x0:x1] = region * (1 - alpha) + rgb * alpha
    # 玻璃反光线压回人物上方
    arr[gy0:gy1, gx0:gx1][line_mask] = orig[gy0:gy1, gx0:gx1][line_mask]
    cell = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).crop(CROP)
    tag = f"{name}  zoom={zoom:.2f}" + (f"  dy={dy:+d}" if ov else "")
    d2 = ImageDraw.Draw(cell)
    d2.rectangle((0, 0, 8 * len(tag) + 12, 24), fill=(0, 0, 0))
    d2.text((6, 5), tag, fill=(255, 255, 0))
    cells.append(cell)

cw, ch = CROP[2] - CROP[0], CROP[3] - CROP[1]
sheet = Image.new("RGB", (cw * COLS, ch * ((len(cells) + COLS - 1) // COLS)), (25, 25, 25))
for i, c in enumerate(cells):
    sheet.paste(c, ((i % COLS) * cw, (i // COLS) * ch))
sheet.save(OUT)
print("saved", OUT, sheet.size)
