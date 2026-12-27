# -*- coding: utf-8 -*-
"""按游戏现行立绘规则（ui_layout.portrait + ui_theme.portrait_* + npc_art_layout）合成多 NPC 效果预览。
只读配置与资源，输出到本目录。"""
import json
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(r"G:/AIGame_Proj01")
OUT = ROOT / "策划/主界面组件草图/立绘合成预览/当前版式-多NPC效果.png"
BG = ROOT / "GameProj/Assets/Resources/Art/BG/shop_interior.png"
ART_DIR = ROOT / "GameProj/Assets/Resources/Art/Npc_Draw"
DATA = ROOT / "GameProj/Assets/Resources/Data"

layout = {r["key"]: r for r in json.load(open(DATA / "ui_layout.json", encoding="utf-8"))["rows"]}
theme = {r["key"]: r["value"] for r in json.load(open(DATA / "ui_theme.json", encoding="utf-8"))["rows"]}
ovs = {r["art"]: r for r in json.load(open(DATA / "npc_art_layout.json", encoding="utf-8"))["rows"]}

po = layout["portrait"]
PX, PY, PW, PH = po["x"], po["y"], po["w"], po["h"]
GZ = float(theme.get("portrait_zoom", "1"))
GOX = float(theme.get("portrait_offset_x", "0"))
GOY = float(theme.get("portrait_offset_y", "0"))
CLIP = int(float(theme.get("portrait_clip_y", "0")))
visible_bottom = min(PY + PH, CLIP) if CLIP > 0 else PY + PH
print("portrait", PX, PY, PW, PH, "zoom", GZ, "clip", visible_bottom)

NAMES = ["mira", "heber", "merc_ron", "lune", "durin", "rudy", "ruga", "isabella_hunt"]
CROP = (640, 0, 1280, 540)   # 服务窗附近
CW, CH = CROP[2] - CROP[0], CROP[3] - CROP[1]
COLS = 4
sheet = Image.new("RGB", (CW * COLS, CH * ((len(NAMES) + COLS - 1) // COLS)), (25, 25, 25))
for i, name in enumerate(NAMES):
    bg = Image.open(BG).convert("RGB")
    im = Image.open(ART_DIR / f"{name}.png").convert("RGBA")
    zoom, dx, dy = GZ, GOX, GOY
    ov = ovs.get(name)
    if ov:
        if ov["zoom"] > 0:
            zoom *= ov["zoom"]
        dx += ov["offset_x"]
        dy += ov["offset_y"]
    h = PH * zoom
    w = h * im.width / im.height
    im2 = im.resize((int(round(w)), int(round(h))), Image.LANCZOS)
    x = int(round(PX + (PW - w) / 2 + dx))
    y = int(round(PY + dy))
    bg.paste(im2, (x, y), im2)
    # 下缘裁切：恢复裁切线以下的背景（游戏里由 RectMask2D 裁掉）
    if visible_bottom < 1080:
        bg.paste(Image.open(BG).convert("RGB").crop((0, visible_bottom, 1920, 1080)), (0, visible_bottom))
    cell = bg.crop(CROP)
    d = ImageDraw.Draw(cell)
    tag = f"{name}  zoom={zoom:.2f}" + (f"  dy={dy:+.0f}" if ov else "")
    d.rectangle((0, 0, 8 * len(tag) + 12, 24), fill=(0, 0, 0))
    d.text((6, 5), tag, fill=(255, 255, 0))
    sheet.paste(cell, ((i % COLS) * CW, (i // COLS) * CH))
sheet.save(OUT)
print("saved", OUT, sheet.size)
