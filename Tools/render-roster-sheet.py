# -*- coding: utf-8 -*-
"""全员立绘对照大图：同一人物高度归一化后排成网格，便于看比例与配色是否统一。
用法: python Tools/render-roster-sheet.py [--out 路径] [--cols 10] [--fig-h 520]
"""
import argparse
import os

from openpyxl import load_workbook
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")
ART = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Npc_Draw")

ap = argparse.ArgumentParser()
ap.add_argument("--out", default=os.path.join(ROOT, "_linkcheck", "roster-all.png"))
ap.add_argument("--cols", type=int, default=10)
ap.add_argument("--fig-h", type=int, default=520)
a = ap.parse_args()

items = []
wb = load_workbook(os.path.join(DT, "npc.xlsx"), data_only=True)
ws = wb[wb.sheetnames[0]]
for r in ws.iter_rows(min_row=6, values_only=True):
    if r[0] is None:
        continue
    items.append((str(r[0]), str(r[1]), str(r[3])))
wb = load_workbook(os.path.join(DT, "explorer.xlsx"), data_only=True)
ws = wb[wb.sheetnames[0]]
for r in ws.iter_rows(min_row=6, values_only=True):
    if r[0] is None or int(r[0]) < 70010 or not r[12]:
        continue
    items.append((str(r[0]), str(r[1]), str(r[12])))
items.append(("变体", "伊莎贝拉·猎装", "isabella_hunt"))
items.append(("变体", "露恩·深色包", "lune_bag_dark"))

cols = a.cols
cw = max(a.fig_h // 2 + 10, 250)
ch = a.fig_h + 78
margin = 30
title_h = 76
rows = (len(items) + cols - 1) // cols
W = margin * 2 + cols * cw
H = title_h + rows * ch + margin

BG = (240, 239, 234)
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 19)
    title_font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 34)
except Exception:
    font = ImageFont.load_default()
    title_font = font

canvas = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(canvas)
d.text((margin, 18), "全员立绘对照（人物高度统一 · 2026-12-27）", fill=(40, 40, 40), font=title_font)

skipped = []
for i, (cid, name, art) in enumerate(items):
    r, c = divmod(i, cols)
    x0 = margin + c * cw
    y0 = title_h + r * ch
    path = os.path.join(ART, art + ".png")
    if not os.path.exists(path):
        skipped.append(art)
        continue
    im = Image.open(path).convert("RGBA")
    bbox = im.getchannel("A").point(lambda v: 255 if v >= 16 else 0).getbbox()
    if bbox:
        im = im.crop(bbox)
    scale = a.fig_h / im.height
    if im.width * scale > cw - 16:
        scale = (cw - 16) / im.width
    im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
    px = x0 + (cw - im.width) // 2
    py = y0 + (a.fig_h - im.height)
    canvas.paste(im, (px, py), im)
    label = ("%s %s" % (cid, name)) if cid != "变体" else name
    tw = d.textlength(label, font=font)
    d.text((x0 + (cw - tw) / 2, y0 + a.fig_h + 12), label, fill=(55, 55, 55), font=font)

os.makedirs(os.path.dirname(a.out), exist_ok=True)
canvas.save(a.out)
print("items", len(items), "skipped", skipped, "->", a.out, canvas.size)
