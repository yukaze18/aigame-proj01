# -*- coding: utf-8 -*-
"""把角色立绘合成到 08 方案图的服务窗里，模拟深空当铺参考帧的构图。

只读 08 原图，输出到本目录（立绘合成预览/），**不覆盖 08 原图**。
用法：python "策划/主界面组件草图/立绘合成预览/paste_portrait_into_08.py"
换角色：改 PORTRAIT / OUT_NAME；调大小与位置：改 SCALE / HEAD_TOP_Y / HEAD_CENTER_X。
"""
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(r"G:/AIGame_Proj01")
SKETCH = ROOT / "策划/主界面组件草图/08-功能按钮与物品方案.png"
OUT_DIR = ROOT / "策划/主界面组件草图/立绘合成预览"
PORTRAIT = ROOT / "GameProj/Assets/Resources/Art/Npc_Draw/merc_ron.png"
OUT_NAME = "08-服务窗立绘预览-罗恩.png"
OUT_CROP = "08-服务窗立绘预览-罗恩-局部.png"

# 服务窗 / 玻璃 / 外侧桌（1920x1080 坐标）
GLASS = (665, 51, 1247, 510)   # x0,y0,x1,y1 玻璃区
TABLE_Y = 392                  # 外侧桌顶边，人物在此被桌沿挡住

SCALE = 0.55
HEAD_TOP_Y = 95
HEAD_CENTER_X = 956
PORTRAIT_HEAD_CENTER = (526, 20)  # 原图头顶中心（实测）
GLASS_RGB = np.array([43, 56, 60], dtype=np.float32)
TINT = 0.18

OUT_DIR.mkdir(parents=True, exist_ok=True)

base = Image.open(SKETCH).convert("RGB")
arr = np.array(base).astype(np.float32)
orig = arr.copy()

por = Image.open(PORTRAIT).convert("RGBA")
pw, ph = int(round(por.width * SCALE)), int(round(por.height * SCALE))
por_s = por.resize((pw, ph), Image.LANCZOS)
px = int(round(HEAD_CENTER_X - PORTRAIT_HEAD_CENTER[0] * SCALE))
py = int(round(HEAD_TOP_Y - PORTRAIT_HEAD_CENTER[1] * SCALE))
print("portrait resized", por_s.size, "paste at", px, py)

# 人物只贴在玻璃内、桌沿以上；被玻璃染一层色（在玻璃后）
p = np.array(por_s).astype(np.float32)
x0, y0 = max(px, GLASS[0] + 1), max(py, GLASS[1] + 1)
x1, y1 = min(px + pw, GLASS[2] - 1), min(py + ph, TABLE_Y - 1)
sx0, sy0 = x0 - px, y0 - py
sx1, sy1 = x1 - px, y1 - py
crop = p[sy0:sy1, sx0:sx1]
alpha = crop[:, :, 3:4] / 255.0
rgb = crop[:, :, :3] * (1 - TINT) + GLASS_RGB * TINT
region = arr[y0:y1, x0:x1]
arr[y0:y1, x0:x1] = region * (1 - alpha) + rgb * alpha

# 把玻璃上的斜反光线重新盖回人物上面
gx0, gy0, gx1, gy1 = GLASS[0] + 1, GLASS[1] + 1, GLASS[2] - 1, TABLE_Y - 1
reg = orig[gy0:gy1, gx0:gx1]
line_colors = np.array([[53, 74, 76], [51, 71, 75]], dtype=np.float32)
d = np.min(np.abs(reg[:, :, None, :] - line_colors[None, None, :, :]).sum(3), axis=2)
mask = d < 6
arr[gy0:gy1, gx0:gx1][mask] = reg[mask]
print("reflection line pixels restored:", int(mask.sum()))

out = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
out.save(OUT_DIR / OUT_NAME, optimize=True)
out.crop((620, 0, 1310, 560)).save(OUT_DIR / OUT_CROP)
print("saved", OUT_DIR / OUT_NAME, out.size)
