# -*- coding: utf-8 -*-
"""批量生成 143 件物品图标（程序化母版 + 类别配色 + 差异标记）。

输出：GameProj/Assets/Resources/Art/Items/<id>.png（26px/格，形状外透明）
同时输出总览：策划/物品形状方案/样张/all_icons_sheet.png
用法：python Tools/make_item_icons.py
"""
import csv
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw  # noqa: E402
import make_item_shape_samples as S  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CSV = os.path.join(ROOT, "策划", "物品形状方案-映射.csv")
ITEM_JSON = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Data", "item.json")
OUT_ICONS = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Items")
OUT_SHEET = os.path.join(ROOT, "策划", "物品形状方案", "样张", "all_icons_sheet.png")
CELL = S.CELL
OUTLINE = S.OUTLINE
FONT = S.font

KEY_COLORS = [
    ("月见", (232, 196, 72)), ("焰铃", (232, 128, 52)), ("龙血", (168, 52, 84)), ("龙晶", (150, 76, 170)),
    ("霜", (150, 206, 232)), ("暗沼", (118, 86, 150)), ("烈焰", (224, 96, 48)), ("眠鸣", (150, 170, 220)),
    ("星银", (200, 205, 215)), ("银", (200, 205, 215)), ("精钢", (164, 186, 206)), ("星陨", (96, 96, 150)),
    ("龙鳞", (72, 142, 128)), ("锈", (136, 104, 78)), ("铁", (130, 134, 144)), ("魔", (140, 110, 206)),
    ("清创", (96, 172, 104)), ("暖身", (224, 150, 70)), ("抗蚀", (86, 156, 160)), ("熔火", (220, 86, 60)),
    ("醒神", (230, 196, 80)), ("净化", (236, 226, 190)), ("月光", (190, 200, 230)), ("红莓", (196, 60, 72)),
    ("山雉", (196, 146, 96)), ("鹌鹑", (186, 166, 132)), ("鬣狗", (126, 106, 118)), ("蜥", (210, 110, 70)),
    ("蝠", (120, 90, 140)), ("舞菇", (222, 110, 70)), ("槲寄生", (96, 150, 86)), ("苦艾", (112, 150, 96)),
    ("银叶", (150, 180, 150)), ("龙息", (96, 160, 110)), ("龙血木", (150, 70, 60)), ("面粉", (230, 216, 180)),
    ("大米", (236, 232, 216)), ("盐", (228, 230, 236)), ("净水", (140, 196, 230)), ("清油", (214, 176, 84)),
    ("酒精", (196, 200, 220)), ("枯叶", (150, 112, 54)), ("碎石", (130, 130, 134)), ("泥", (120, 92, 60)),
    ("破布", (170, 148, 110)), ("兽皮", (150, 110, 70)),
]
FALLBACK = [(196, 74, 64), (214, 140, 60), (196, 170, 70), (92, 170, 110), (70, 150, 180),
            (120, 110, 190), (170, 90, 160), (120, 120, 130)]


def C(rgb, a=255):
    return (rgb[0], rgb[1], rgb[2], a)


def shade(rgb, k):
    return tuple(max(0, min(255, int(v * k))) for v in rgb[:3])


def accent(name, iid):
    for key, col in KEY_COLORS:
        if key in name:
            return col
    return FALLBACK[iid % len(FALLBACK)]


def mark(d, x, y, idx, col=(244, 238, 220)):
    """一个差异标记：点/双点/横杠/环，落在图标角落。"""
    idx %= 4
    if idx == 0:
        d.rectangle([x, y, x + 3, y + 3], fill=C(col))
    elif idx == 1:
        d.rectangle([x - 4, y, x - 1, y + 3], fill=C(col))
        d.rectangle([x + 2, y, x + 5, y + 3], fill=C(col))
    elif idx == 2:
        d.rectangle([x - 4, y, x + 5, y + 2], fill=C(col))
    else:
        d.rectangle([x - 3, y - 3, x + 4, y + 4], outline=C(col), width=2)


def box(d, x0, y0, x1, y1, fill, outline=OUTLINE, width=2):
    d.rectangle([x0, y0, x1, y1], fill=C(fill) if len(fill) == 3 else fill, outline=outline, width=width)


# ---------------- 母版：书 / 文档 / 卷轴 / 药水 / 瓶子 ----------------

def draw_book(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    cover = shade(col, 0.90)
    band = shade(col, 0.60)
    box(d, 5, 4, W - 5, H - 5, cover)
    d.rectangle([5, 4, 11, H - 5], fill=C(band))
    d.rectangle([W - 8, 6, W - 5, H - 7], fill=C((232, 220, 180)))
    d.rectangle([5, H - 10, W - 5, H - 5], fill=C(band))
    cx, cy = (W + 8) // 2, H // 2
    d.rectangle([cx - 8, cy - 8, cx + 8, cy + 8], fill=C((232, 216, 172)), outline=OUTLINE)
    d.rectangle([cx - 4, cy - 4, cx + 4, cy + 4], fill=C(accent(item["name"], item["id"] + 3)))
    mark(d, W - 14, 10, item["id"], (246, 240, 214))


def draw_document(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    paper = (232, 217, 168) if item["id"] % 2 == 0 else (238, 228, 194)
    box(d, 5, 4, W - 5, H - 5, paper, (70, 56, 40))
    d.polygon([(W - 14, 4), (W - 5, 4), (W - 5, 13)], fill=C((200, 183, 136)))
    for y in range(14, H - 8, 7):
        d.line([(10, y), (W - 12, y)], fill=(126, 104, 72), width=2)
    seal = accent(item["name"], item["id"])
    sy = item["id"] % 3
    if sy == 0:
        d.ellipse([W - 20, H - 20, W - 7, H - 7], fill=C(shade(seal, 0.8)), outline=OUTLINE, width=2)
    elif sy == 1:
        d.rectangle([W - 20, H - 20, W - 7, H - 7], fill=C(shade(seal, 0.8)), outline=OUTLINE, width=2)
    else:
        d.polygon([(W - 14, H - 21), (W - 6, H - 13), (W - 14, H - 6), (W - 22, H - 13)],
                  fill=C(shade(seal, 0.8)), outline=OUTLINE)
    mark(d, 14, 10, item["id"] + 1, (126, 104, 72))


def draw_scroll(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    d.rectangle([4, 8, W - 5, 13], fill=C((118, 78, 44)), outline=OUTLINE)
    d.rectangle([4, H - 13, W - 5, H - 8], fill=C((118, 78, 44)), outline=OUTLINE)
    box(d, 7, 13, W - 8, H - 13, (232, 217, 168), (70, 56, 40))
    for y in range(20, H - 16, 7):
        d.line([(11, y), (W - 12, y)], fill=(126, 104, 72), width=2)
    d.ellipse([W // 2 - 6, H // 2 - 6, W // 2 + 6, H // 2 + 6], fill=C(col), outline=OUTLINE, width=2)


def draw_paper_strip(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    box(d, 6, 4, W - 7, H - 5, (236, 224, 180), (70, 56, 40))
    for y in range(12, H - 10, 8):
        d.line([(10, y), (W - 11, y)], fill=(126, 104, 72), width=2)
    d.polygon([(W // 2, H // 2 - 8), (W // 2 + 8, H // 2), (W // 2, H // 2 + 8), (W // 2 - 8, H // 2)],
              fill=C(shade(col, 0.8)), outline=OUTLINE)
    d.rectangle([W // 2 - 2, H // 2 - 2, W // 2 + 2, H // 2 + 2], fill=C((240, 220, 150)))


def draw_bottle(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    col = accent(name, item["id"])
    empty = "空瓶" in name
    glass = (176, 210, 214)
    if w == 1:                                           # 1×2 细瓶
        d.rectangle([9, 11, W - 10, H - 5], fill=C((214, 226, 226)), outline=OUTLINE, width=2)
        d.ellipse([9, H - 22, W - 10, H - 4], fill=C((214, 226, 226)), outline=OUTLINE, width=2)
        d.rectangle([10, 4, W - 11, 11], fill=C(glass), outline=OUTLINE, width=2)
        if not empty:
            d.rectangle([11, H // 2 + 2, W - 12, H - 7], fill=C(col))
            d.rectangle([12, H // 2 + 3, W - 13, H // 2 + 5], fill=C(shade(col, 1.25)))
        d.rectangle([9, 9, W - 10, 11], fill=C((132, 88, 48)))
        mark(d, W - 12, H - 16, item["id"])
    elif h == 2 and w == 2:                              # 2×2 圆瓶
        d.rectangle([W // 2 - 5, 5, W // 2 + 4, 14], fill=C(glass), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 6, 3, W // 2 + 5, 6], fill=C((132, 88, 48)), outline=OUTLINE, width=2)
        d.ellipse([8, 12, W - 9, H - 5], fill=C((214, 226, 226)), outline=OUTLINE, width=3)
        d.ellipse([12, 18, W - 13, H - 9], fill=C(col))
        d.ellipse([15, 21, 23, 26], fill=C(shade(col, 1.3)))
        mark(d, W - 12, 16, item["id"])
    else:                                                # 2×3 大罐
        box(d, 8, 12, W - 9, H - 5, (214, 226, 226))
        d.rectangle([W // 2 - 8, 7, W // 2 + 7, 13], fill=C(glass), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 8, 4, W // 2 + 7, 8], fill=C((132, 88, 48)), outline=OUTLINE, width=2)
        d.rectangle([11, H // 2 - 2, W - 12, H - 8], fill=C(col))
        d.rectangle([13, H // 2, 20, H // 2 + 3], fill=C(shade(col, 1.3)))
        box(d, 16, 22, W - 17, 36, (238, 230, 206), OUTLINE)
        d.rectangle([20, 27, W - 21, 30], fill=C(shade(col, 0.7)))
        mark(d, W - 13, H - 16, item["id"])


def draw_fire(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    outer = (76, 104, 214) if "魔" in name else (226, 96, 44)
    core = (170, 210, 255) if "魔" in name else (255, 214, 110)
    d.polygon([(W // 2, 4), (W - 5, H - 12), (W // 2 + 6, H - 6), (W // 2 - 6, H - 6), (5, H - 12)],
              fill=C(outer), outline=OUTLINE)
    d.polygon([(W // 2, H // 2), (W // 2 + 6, H - 12), (W // 2, H - 8), (W // 2 - 6, H - 12)],
              fill=C(core))


# ---------------- 材料母版：锭 / 袋 / 肉 / 草药 / 晶石 / 垃圾 ----------------

def draw_ingot(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    metal = accent(item["name"], item["id"])
    d.polygon([(5, H - 6), (W - 6, H - 6), (W - 3, 7), (3, 7)], fill=C(metal), outline=OUTLINE)
    d.line([(6, 11), (W - 7, 11)], fill=C(shade(metal, 1.35)), width=2)
    d.line([(6, H - 9), (W - 7, H - 9)], fill=C(shade(metal, 0.7)), width=2)
    mark(d, W // 2, H // 2 - 4, item["id"], shade(metal, 0.55))


def draw_sack(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    body = (176, 144, 96)
    d.ellipse([6, 16, W - 7, H - 5], fill=C(body), outline=OUTLINE, width=2)
    d.rectangle([W // 2 - 8, 8, W // 2 + 7, 18], fill=C(body), outline=OUTLINE, width=2)
    d.rectangle([W // 2 - 9, 14, W // 2 + 8, 18], fill=C((96, 66, 38)), outline=OUTLINE, width=1)
    d.ellipse([W // 2 - 10, 20, W // 2 + 9, 34], fill=C(col), outline=OUTLINE, width=2)
    mark(d, W - 14, H - 16, item["id"], (250, 246, 232))


def draw_meat(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    name = item["name"]
    if "兽皮" in name:
        d.polygon([(6, 26), (10, 10), (22, 6), (W // 2, 12), (W - 22, 6), (W - 10, 10), (W - 6, 26),
                   (W - 10, H - 8), (W // 2, H - 12), (10, H - 8)], fill=C(col), outline=OUTLINE)
        for x, y in ((W // 2, H // 2), (W // 2 - 14, H // 2 + 4), (W // 2 + 14, H // 2 + 4)):
            d.rectangle([x - 2, y - 2, x + 2, y + 2], fill=C(shade(col, 0.65)))
    elif w == 1:
        d.rectangle([W // 2 - 7, 8, W // 2 + 6, 20], fill=C((222, 208, 186)), outline=OUTLINE, width=2)
        d.ellipse([5, 18, W - 6, H - 5], fill=C(shade(col, 0.95)), outline=OUTLINE, width=2)
        d.ellipse([10, 22, W - 11, H - 11], fill=C(shade(col, 1.15)))
        d.rectangle([W // 2 - 2, 6, W // 2 + 1, 9], fill=C((236, 228, 214)))
    else:
        d.ellipse([4, 8, W - 5, H - 5], fill=C(shade(col, 0.92)), outline=OUTLINE, width=3)
        d.ellipse([10, 14, W - 11, H - 11], fill=C(shade(col, 1.12)))
        d.polygon([(W // 2, H - 12), (W // 2 + 7, H - 8), (W // 2, H - 4), (W // 2 - 7, H - 8)],
                  fill=C((236, 228, 214)), outline=OUTLINE)
        for x in range(16, W - 14, 10):
            d.line([(x, H // 2), (x, H // 2 + 6)], fill=C(shade(col, 0.7)), width=2)
    mark(d, W - 12, 10, item["id"])


def draw_herb(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    name = item["name"]
    stem = (86, 116, 62)
    if item.get("_code") == "Z4":                        # 龙息草 3×2 Z 形：之字藤蔓
        pts = [(10, 10), (26, 14), (26, 26), (14, 30), (16, 42), (W - 8, 44)]
        d.line(pts, fill=C(stem), width=4)
        for i, (x, y) in enumerate([(12, 18), (30, 24), (18, 36), (36, 38), (W - 14, 36)]):
            d.ellipse([x - 6, y - 4, x + 6, y + 4], fill=C(shade(col, 1.0 if i % 2 else 0.9)), outline=OUTLINE)
    elif item.get("_code") == "H8":                      # 槲寄生 3×3 环：花环
        cx, cy = W // 2, H // 2
        for i in range(12):
            import math
            a = i * math.pi / 6
            x = cx + int(30 * math.cos(a)); y = cy + int(30 * math.sin(a))
            d.ellipse([x - 8, y - 6, x + 8, y + 6], fill=C(shade(col, 0.85 + 0.1 * (i % 3))), outline=OUTLINE)
        for i in range(4):
            x = cx + int(16 * [1, -1, 1, -1][i]); y = cy + int(16 * [1, 1, -1, -1][i])
            d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=C((220, 72, 64)), outline=OUTLINE)
    else:                                                # 1×3 草/花/木
        cx = W // 2
        d.line([(cx, 6), (cx, H - 6)], fill=C(stem), width=3)
        for i, y in enumerate((14, 28, 42, 56)):
            if y > H - 10:
                break
            side = -1 if i % 2 == 0 else 1
            d.ellipse([cx + side * 2 - 7, y - 5, cx + side * 2 + 7, y + 5], fill=C(shade(col, 0.95)), outline=OUTLINE)
        if "花" in name:
            d.ellipse([cx - 9, 4, cx + 9, 20], fill=C(shade(col, 1.2)), outline=OUTLINE)
            d.ellipse([cx - 3, 9, cx + 3, 15], fill=C((250, 232, 150)))
        elif "木" in name:
            d.rectangle([cx - 5, 4, cx + 4, 14], fill=C(shade(col, 0.7)), outline=OUTLINE)
    mark(d, W - 12, 10, item["id"])


def draw_mushroom(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    for cx, cy, sc in ((W // 2 - 8, H // 2 - 6, 1.0), (W // 2 + 10, H // 2 + 6, 0.75)):
        d.rectangle([cx - 4, cy + 4, cx + 4, cy + 16], fill=C((230, 216, 186)), outline=OUTLINE)
        d.ellipse([cx - int(15 * sc), cy - int(12 * sc), cx + int(15 * sc), cy + 8], fill=C(col), outline=OUTLINE, width=2)
        for dx, dy in ((-6, -4), (4, -6), (0, 0)):
            d.rectangle([cx + int(dx * sc) - 2, cy + int(dy * sc) - 2, cx + int(dx * sc) + 1, cy + int(dy * sc) + 1],
                        fill=C((250, 224, 150)))
    mark(d, W - 12, 10, item["id"])


def draw_gem(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    col = accent(name, item["id"])
    if w == 1:                                           # 1×1 附魔石 / 1×3 魔法水晶
        if h == 1:
            S.draw_crystal(img, 1, 1, col, shade(col, 1.5))
        else:
            d.polygon([(W // 2, 4), (W - 5, H - 14), (W // 2, H - 4), (5, H - 14)], fill=C(col), outline=OUTLINE, width=2)
            d.line([(W // 2, 6), (W // 2 - 3, H - 10)], fill=C(shade(col, 1.5)), width=2)
            d.line([(W // 2, 6), (W // 2 + 4, H - 10)], fill=C(shade(col, 0.6)), width=2)
        return
    if name == "龙鳞":
        for i in range(3):
            for j in range(3):
                if (i + j) % 2:
                    continue
                x = 10 + i * 22; y = 8 + j * 24
                d.ellipse([x, y, x + 22, y + 22], fill=C(shade(col, 0.9 + 0.12 * ((i + j) % 2))), outline=OUTLINE)
        d.ellipse([W // 2 - 10, H // 2 - 10, W // 2 + 10, H // 2 + 10], fill=C((226, 190, 96)), outline=OUTLINE)
        return
    # D5 3×3 宝石：中心大晶 + 四臂小晶
    if item.get("_code") == "D5":
        cx, cy = W // 2, H // 2
        d.polygon([(cx, 8), (cx + 14, H // 2), (cx, H - 9), (cx - 14, H // 2)], fill=C(col), outline=OUTLINE, width=2)
        d.line([(cx, 10), (cx - 6, H // 2)], fill=C(shade(col, 1.5)), width=2)
        d.polygon([(cx, 4), (cx + 7, 16), (cx - 7, 16)], fill=C(shade(col, 1.2)), outline=OUTLINE)
        d.polygon([(cx, H - 4), (cx + 7, H - 16), (cx - 7, H - 16)], fill=C(shade(col, 0.8)), outline=OUTLINE)
        d.polygon([(8, cy), (20, cy - 7), (20, cy + 7)], fill=C(shade(col, 1.1)), outline=OUTLINE)
        d.polygon([(W - 9, cy), (W - 21, cy - 7), (W - 21, cy + 7)], fill=C(shade(col, 0.9)), outline=OUTLINE)
        return
    d.polygon([(W // 2 - 4, 6), (W - 6, H // 2), (W // 2, H - 5), (6, H // 2)], fill=C(col), outline=OUTLINE, width=2)


def draw_scale(img, w, h, item):
    draw_gem(img, w, h, item)


def draw_trash(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    if "枯叶" in name:
        d.polygon([(W // 2, 4), (W - 6, H // 2), (W // 2, H - 5), (6, H // 2)], fill=C((150, 112, 54)), outline=OUTLINE, width=2)
        d.line([(W // 2, 8), (W // 2, H - 8)], fill=C((96, 70, 34)), width=2)
        for y in (18, 28):
            d.line([(W // 2, y), (W // 2 + 6, y - 4)], fill=C((112, 82, 40)), width=2)
    elif "碎石" in name:
        for i, (x, y, r) in enumerate(((8, 12, 9), (16, 34, 8), (7, 54, 7))):
            d.ellipse([x, y, x + r * 2, y + r * 2], fill=C(shade((130, 130, 134), 0.85 + 0.1 * i)), outline=OUTLINE, width=2)
    elif "破布" in name:
        d.polygon([(7, 4), (W - 7, 8), (W - 9, 22), (W - 6, 40), (W - 9, H - 6), (8, H - 10), (10, 34), (6, 20)],
                  fill=C((172, 150, 112)), outline=OUTLINE, width=2)
        for y in (16, 30, 46):
            d.line([(10, y), (W - 10, y + 3)], fill=C((122, 102, 74)), width=2)
    elif "泥" in name:
        d.ellipse([5, 14, W - 6, H - 6], fill=C((120, 92, 60)), outline=OUTLINE, width=2)
        d.ellipse([11, 20, W - 12, H - 14], fill=C((146, 114, 76)))
        for x, y in ((16, 26), (30, 34), (22, 42)):
            d.rectangle([x, y, x + 4, y + 4], fill=C((92, 68, 44)))
    elif "锈铁" in name:
        box(d, 5, 8, W - 6, H - 7, (136, 100, 70))
        d.polygon([(W - 18, 8), (W - 6, 8), (W - 6, 26)], fill=C((96, 70, 48)))
        for x, y in ((12, 16), (W - 18, H - 18), (14, H - 20)):
            d.rectangle([x, y, x + 4, y + 4], fill=C((186, 146, 100)))
        d.line([(16, 30), (28, 42), (24, 54)], fill=C((72, 48, 34)), width=2)
    else:
        d.ellipse([5, 6, W - 6, H - 6], fill=C(accent(name, item["id"])), outline=OUTLINE, width=2)


# ---------------- 武器 / 防具 / 工具 / 机械 ----------------

def metal_of(name):
    if "精钢" in name:
        return (164, 186, 206)
    if "银" in name:
        return (206, 210, 220)
    if "星陨" in name:
        return (98, 102, 156)
    if "龙鳞" in name:
        return (72, 146, 132)
    if "铁" in name or "锈" in name:
        return (138, 134, 138)
    if "胚" in name or "残" in name:
        return (130, 132, 140)
    return (162, 168, 178)


def draw_crack(d, W, H):
    d.line([(W // 2 - 6, H // 2 - 10), (W // 2, H // 2 - 2), (W // 2 - 4, H // 2 + 6), (W // 2 + 2, H // 2 + 12)],
           fill=C((44, 40, 44)), width=2)


def draw_sword(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    metal = metal_of(name)
    wood = (112, 76, 44)
    cx = W // 2
    dagger = "匕首" in name
    big = w >= 2
    broken = "残" in name or "胚" in name
    if big:
        tip = H - 14
        d.polygon([(cx, 4), (cx + 11, 18), (cx + 11, tip), (cx - 11, tip), (cx - 11, 18)], fill=C(metal), outline=OUTLINE, width=2)
        d.line([(cx - 5, 14), (cx - 5, tip - 6)], fill=C(shade(metal, 1.35)), width=2)
        d.rectangle([cx - 17, tip, cx + 16, tip + 8], fill=C(shade(metal, 0.75)), outline=OUTLINE)
        d.rectangle([cx - 4, tip + 8, cx + 3, H - 6], fill=C(wood), outline=OUTLINE)
        d.rectangle([cx - 7, H - 8, cx + 6, H - 3], fill=C(shade(metal, 0.8)), outline=OUTLINE)
        if "星陨" in name:
            d.rectangle([cx - 2, 30, cx + 1, tip - 12], fill=C((236, 208, 120)))
    elif dagger:
        d.polygon([(cx, H // 2 - 6), (cx + 6, H // 2 + 2), (cx + 6, H - 28), (cx - 6, H - 28), (cx - 6, H // 2 + 2)],
                  fill=C(metal), outline=OUTLINE, width=2)
        d.line([(cx - 2, H // 2 - 2), (cx - 2, H - 32)], fill=C(shade(metal, 1.3)), width=2)
        d.rectangle([cx - 9, H - 28, cx + 8, H - 23], fill=C(shade(metal, 0.75)), outline=OUTLINE)
        d.rectangle([cx - 3, H - 23, cx + 2, H - 6], fill=C(wood), outline=OUTLINE)
    else:
        tip = 4
        d.polygon([(cx, tip), (cx + 5, tip + 12), (cx + 5, H - 18), (cx - 5, H - 18), (cx - 5, tip + 12)],
                  fill=C(metal), outline=OUTLINE, width=2)
        d.line([(cx - 2, tip + 12), (cx - 2, H - 22)], fill=C(shade(metal, 1.35)), width=2)
        d.rectangle([cx - 10, H - 18, cx + 9, H - 13], fill=C(shade(metal, 0.75)), outline=OUTLINE)
        d.rectangle([cx - 3, H - 13, cx + 2, H - 4], fill=C(wood), outline=OUTLINE)
    if broken:
        draw_crack(d, W, H)
    mark(d, W - 12, 8, item["id"])


def draw_hammer(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    metal = metal_of(name)
    wood = (112, 76, 44)
    broken = "残" in name or "胚" in name
    d.rectangle([4, 4, W - 5, 21], fill=C(metal), outline=OUTLINE, width=2)
    d.rectangle([7, 8, W - 8, 12], fill=C(shade(metal, 1.35)))
    d.rectangle([W // 2 - 5, 15, W // 2 + 4, 21], fill=C(shade(metal, 0.7)), outline=OUTLINE)
    d.rectangle([W // 2 - 4, 20, W // 2 + 3, H - 5], fill=C(wood), outline=OUTLINE)
    d.rectangle([W // 2 - 2, 24, W // 2 - 1, H - 8], fill=C(shade(wood, 1.4)))
    d.rectangle([W // 2 - 5, H - 9, W // 2 + 4, H - 5], fill=C(shade(metal, 0.85)), outline=OUTLINE)
    d.rectangle([W // 2 - 6, H // 2, W // 2 + 5, H // 2 + 5], fill=C((214, 180, 80)), outline=OUTLINE)
    if "银纹" in name:
        d.line([(8, 16), (W - 9, 16)], fill=C((214, 220, 230)), width=2)
    if broken:
        draw_crack(d, W, H)
    mark(d, W - 12, 8, item["id"])


def draw_axe(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    metal = metal_of(name)
    wood = (112, 76, 44)
    broken = "残" in name or "胚" in name
    hx = 12
    d.rectangle([hx - 4, 4, hx + 3, H - 4], fill=C(wood), outline=OUTLINE)
    d.rectangle([hx - 2, 6, hx - 1, H - 8], fill=C(shade(wood, 1.4)))
    y0 = H - 26 + 3
    d.polygon([(hx + 4, y0 + 3), (W - 5, y0), (W - 7, H - 4), (hx + 4, y0 + 20)],
              fill=C(metal), outline=OUTLINE, width=2)
    d.line([(hx + 8, y0 + 8), (W - 10, y0 + 5)], fill=C(shade(metal, 1.35)), width=2)
    if broken:
        draw_crack(d, W, H)
    mark(d, W - 12, 8, item["id"])


def draw_wand(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    wood = (124, 82, 46)
    broken = "残" in name or "胚" in name
    cx = W // 2
    gem = accent(name, item["id"])
    d.rectangle([cx - 3, 16, cx + 2, H - 4], fill=C(wood), outline=OUTLINE)
    d.rectangle([cx - 1, 18, cx, H - 6], fill=C(shade(wood, 1.4)))
    if broken:
        d.polygon([(cx, 5), (cx + 5, 13), (cx, 20), (cx - 5, 13)], fill=C((120, 120, 128)), outline=OUTLINE)
    else:
        d.polygon([(cx, 4), (cx + 7, 12), (cx, 21), (cx - 7, 12)], fill=C(gem), outline=OUTLINE, width=2)
        d.rectangle([cx - 1, 7, cx, 14], fill=C(shade(gem, 1.45)))
    mark(d, W - 10, 6, item["id"])


def draw_armor(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    leather = "皮" in name
    metal = (150, 108, 68) if leather else metal_of(name)
    trim = (214, 180, 84) if "龙" in name else shade(metal, 0.7)
    broken = "残" in name or "胚" in name
    if item.get("_code") == "A7":                        # 顶角缺：领口/肩在顶中格
        d.rectangle([W // 2 - 12, 4, W // 2 + 11, 24], fill=C(metal), outline=OUTLINE, width=2)
        d.ellipse([W // 2 - 5, 8, W // 2 + 4, 18], fill=C(shade(metal, 0.55)), outline=OUTLINE)
        d.rounded_rectangle([5, 24, W - 6, H - 6], radius=5, fill=C(metal), outline=OUTLINE, width=2)
    else:
        d.rounded_rectangle([5, 6, W - 6, H - 6], radius=6, fill=C(metal), outline=OUTLINE, width=2)
        d.ellipse([W // 2 - 9, 2, W // 2 + 8, 18], fill=C(shade(metal, 0.55)), outline=OUTLINE)
    # 胸甲中线与腰带
    d.line([(W // 2, 26), (W // 2, H - 10)], fill=C(trim), width=2)
    d.rectangle([6, H - 18, W - 7, H - 12], fill=C(trim), outline=OUTLINE)
    d.rectangle([W // 2 - 5, H - 22, W // 2 + 4, H - 8], fill=C((226, 194, 96)), outline=OUTLINE)
    if leather:
        for y in (28, 40, 52):
            d.line([(10, y), (W - 11, y)], fill=C(shade(metal, 0.75)), width=2)
    if broken:
        draw_crack(d, W, H)
    mark(d, W - 12, 10, item["id"])


def draw_mortar(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    stone = (150, 142, 128)
    d.pieslice([5, 18, W - 6, H + 4], 0, 180, fill=C(stone), outline=OUTLINE, width=2)
    d.rectangle([5, 22, W - 6, 30], fill=C(shade(stone, 1.1)), outline=OUTLINE)
    d.line([(W - 16, 10), (W // 2 - 2, 34)], fill=C((126, 88, 52)), width=5)
    d.line([(W - 16, 10), (W // 2 - 2, 34)], fill=C((176, 130, 80)), width=2)
    mark(d, W - 12, 8, item["id"])


def draw_apparatus(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    glass = (198, 222, 228)
    if "萃取" in name:
        d.rectangle([6, H - 14, W - 7, H - 6], fill=C((104, 74, 44)), outline=OUTLINE)
        d.rectangle([W // 2 - 3, 14, W // 2 + 2, H - 14], fill=C(glass), outline=OUTLINE)
        d.ellipse([10, H - 52, W // 2 - 2, H - 12], fill=C(glass), outline=OUTLINE, width=2)
        d.ellipse([13, H - 40, W // 2 - 6, H - 16], fill=C((126, 190, 200)))
        d.rectangle([W // 2 - 4, 4, W // 2 + 3, 12], fill=C((112, 76, 44)), outline=OUTLINE)
        d.line([(W // 2, 22), (W - 10, 34), (W - 12, 48)], fill=C(glass), width=3)
    else:                                                # 炼金工具：箱 + 冒出的器具
        d.rectangle([W // 2 - 8, 6, W // 2 - 2, 30], fill=C(glass), outline=OUTLINE)
        d.rectangle([W // 2 + 2, 10, W // 2 + 7, 30], fill=C((132, 92, 54)), outline=OUTLINE)
        d.ellipse([W // 2 - 7, 4, W // 2 - 3, 10], fill=C((170, 210, 220)))
        box(d, 6, 28, W - 7, H - 6, (126, 88, 50))
        d.rectangle([6, 34, W - 7, 40], fill=C((170, 128, 76)), outline=OUTLINE)
        d.rectangle([W // 2 - 5, H - 32, W // 2 + 4, H - 24], fill=C((226, 194, 96)), outline=OUTLINE)
    mark(d, W - 12, 8, item["id"])


def draw_pot(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    iron = (72, 76, 86)
    if "魔锅" in name:
        d.rectangle([W // 2 - 12, 4, W // 2 + 11, 22], fill=C(iron), outline=OUTLINE, width=2)
        d.ellipse([W // 2 - 5, 7, W // 2 + 4, 15], fill=C((196, 160, 80)))
        d.polygon([(4, 26), (W - 5, 26), (W - 12, H - 12), (11, H - 12)], fill=C(iron), outline=OUTLINE, width=2)
        d.rectangle([4, 24, W - 5, 31], fill=C(shade(iron, 1.5)), outline=OUTLINE)
        d.rectangle([11, H - 12, 18, H - 4], fill=C(shade(iron, 0.7)), outline=OUTLINE)
        d.rectangle([W - 19, H - 12, W - 12, H - 4], fill=C(shade(iron, 0.7)), outline=OUTLINE)
        d.ellipse([W // 2 - 14, H - 30, W // 2 + 13, H - 12], fill=C((214, 120, 60)))
    else:                                                # 炼金釜 3×4 A10
        d.rectangle([W // 2 - 16, 6, W // 2 + 15, 24], fill=C(iron), outline=OUTLINE, width=2)
        d.ellipse([W // 2 - 8, 10, W // 2 + 7, 20], fill=C((120, 214, 140)))
        d.polygon([(3, 30), (W - 4, 30), (W - 12, H - 18), (11, H - 18)], fill=C(iron), outline=OUTLINE, width=2)
        d.rectangle([3, 28, W - 4, 36], fill=C(shade(iron, 1.5)), outline=OUTLINE)
        d.ellipse([12, H - 46, W - 13, H - 22], fill=C((120, 214, 140)), outline=OUTLINE)
        for x in (18, W // 2, W - 19):
            d.rectangle([x - 3, H - 18, x + 3, H - 5], fill=C(shade(iron, 0.7)), outline=OUTLINE)
        for x, y in ((22, 14), (W - 24, 14)):
            d.ellipse([x - 3, y, x + 3, y + 6], fill=C((156, 236, 170)))
    mark(d, W - 12, 8, item["id"])


# ---------------- 容器 / 招牌 / 食物 / 珍宝 / 杂项 ----------------

def draw_bag(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    if "魔法口袋" in name:
        body = (126, 92, 168)
        d.ellipse([6, 14, W - 7, H - 5], fill=C(body), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 10, 6, W // 2 + 9, 18], fill=C(body), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 11, 14, W // 2 + 10, 19], fill=C((214, 180, 84)), outline=OUTLINE)
        d.polygon([(W // 2, 26), (W // 2 + 7, 36), (W // 2, 46), (W // 2 - 7, 36)], fill=C((236, 214, 128)), outline=OUTLINE)
        mark(d, W - 12, 12, item["id"])
    else:                                                # 旅行背包 3×3
        leather = (140, 96, 56)
        d.rounded_rectangle([8, 12, W - 9, H - 5], radius=7, fill=C(leather), outline=OUTLINE, width=2)
        d.rounded_rectangle([8, 12, W - 9, 34], radius=6, fill=C(shade(leather, 1.2)), outline=OUTLINE)
        d.rectangle([8, 30, W - 9, 36], fill=C((92, 62, 34)), outline=OUTLINE)
        for x in (14, W - 23):
            d.rectangle([x, 34, x + 8, 48], fill=C((196, 158, 96)), outline=OUTLINE)
        d.rectangle([8, H - 26, W - 9, H - 16], fill=C(shade(leather, 0.85)), outline=OUTLINE)
        d.rectangle([W // 2 - 6, H - 25, W // 2 + 5, H - 17], fill=C((214, 180, 84)), outline=OUTLINE)
        mark(d, W - 14, 18, item["id"])
        d.rectangle([10, 40, 16, H - 8], fill=C(shade(leather, 0.8)))
        d.rectangle([W - 18, 40, W - 12, H - 8], fill=C(shade(leather, 0.8)))


def draw_box(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    if "卷轴" in name:                                    # 30499 1×2 卷轴收纳箱
        wood = (126, 88, 50)
        d.rectangle([5, 14, W - 6, H - 4], fill=C(wood), outline=OUTLINE, width=2)
        d.rectangle([5, 22, W - 6, 28], fill=C((96, 64, 36)), outline=OUTLINE)
        for i, x in enumerate((9, 17)):
            d.ellipse([x - 4, 3, x + 4, 13], fill=C((232, 217, 168)), outline=OUTLINE)
            d.rectangle([x - 1, 8, x + 1, 18], fill=C((150, 110, 70)))
        d.rectangle([W // 2 - 4, H - 18, W // 2 + 3, H - 10], fill=C((214, 180, 84)), outline=OUTLINE)
        return
    # 储存区木箱：30198/30199 GM 箱带金边与对应标记
    gm = name.startswith("GM")
    wood = (126, 88, 50) if not gm else (104, 78, 54)
    box(d, 6, 14, W - 7, H - 6, wood)
    d.rectangle([6, 14, W - 7, 24], fill=C(shade(wood, 1.25)), outline=OUTLINE)
    d.rectangle([6, 24, W - 7, 29], fill=C(shade(wood, 0.75)), outline=OUTLINE)
    d.rectangle([W // 2 - 8, 26, W // 2 + 7, 40], fill=C((214, 180, 84) if not gm else (236, 208, 110)), outline=OUTLINE)
    d.rectangle([W // 2 - 2, 32, W // 2 + 1, 38], fill=C((60, 48, 34)))
    for x in (10, W - 20):
        d.rectangle([x, 34, x + 9, H - 12], fill=C(shade(wood, 0.8)), outline=OUTLINE)
    if gm:
        col = (110, 190, 140) if "炼金" in name else (222, 150, 80)
        if "炼金" in name:
            d.ellipse([W // 2 - 8, 44, W // 2 + 7, 58], fill=C(col), outline=OUTLINE)
            d.rectangle([W // 2 - 3, 38, W // 2 + 2, 46], fill=C(col), outline=OUTLINE)
        else:
            d.rectangle([W // 2 - 10, 46, W // 2 + 9, 56], fill=C(col), outline=OUTLINE)
            d.ellipse([W // 2 - 4, 40, W // 2 + 3, 48], fill=C(col), outline=OUTLINE)
    else:
        d.rectangle([W // 2 - 10, H - 30, W // 2 + 9, H - 14], fill=C((96, 64, 36)), outline=OUTLINE)
        mark(d, W - 16, 32, item["id"])
        d.line([(12, 30), (12, H - 10)], fill=C(shade(wood, 1.2)), width=2)


def draw_signboard(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    magic = "魔法" in item["name"]
    wood = (176, 132, 78)
    d.rectangle([W // 2 - 12, 4, W // 2 - 9, 12], fill=C((110, 78, 44)))
    d.rectangle([W // 2 + 8, 4, W // 2 + 11, 12], fill=C((110, 78, 44)))
    box(d, 4, 10, W - 5, H - 6, wood)
    d.rectangle([7, 13, W - 8, H - 9], outline=C((126, 88, 50)), width=2)
    col = (160, 130, 220) if magic else (104, 152, 96)
    if magic:
        d.polygon([(W // 2, 16), (W // 2 + 11, 30), (W // 2, 44), (W // 2 - 11, 30)], fill=C(col), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 2, 24, W // 2 + 1, 36], fill=C((236, 220, 255)))
    else:
        d.ellipse([W // 2 - 11, 20, W // 2 + 11, 40], fill=C((150, 110, 66)), outline=OUTLINE)
        d.rectangle([W // 2 - 4, 26, W // 2 + 4, 34], fill=C(col), outline=OUTLINE)
        d.line([(W // 2, 20), (W // 2, 40)], fill=C((96, 64, 36)), width=2)


def draw_food(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    col = accent(name, item["id"])
    if name == "烈酒":
        d.rectangle([W // 2 - 5, 8, W // 2 + 4, 16], fill=C((204, 226, 226)), outline=OUTLINE)
        d.rectangle([5, 14, W - 6, H - 5], fill=C((156, 94, 54)), outline=OUTLINE, width=2)
        d.rectangle([8, 24, W - 9, H - 9], fill=C((196, 132, 70)))
        d.rectangle([W // 2 - 4, 30, W // 2 + 3, 42], fill=C((240, 226, 190)), outline=OUTLINE)
        d.rectangle([W // 2 - 2, 2, W // 2 + 1, 8], fill=C((120, 80, 44)))
        mark(d, W - 12, 18, item["id"])
    elif name == "魔物全席":                              # 3×4 大宴
        box(d, 4, H - 26, W - 5, H - 6, (126, 88, 50))
        for i, (cx, cy, r, c) in enumerate(((20, 26, 16, (214, 100, 60)), (W - 22, 24, 17, (196, 146, 96)),
                                             (W // 2, 46, 18, (120, 170, 110)), (22, 62, 14, (214, 180, 96)),
                                             (W - 24, 66, 14, (170, 108, 196)))):
            d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=C(c), outline=OUTLINE, width=2)
        d.ellipse([W // 2 - 12, 8, W // 2 + 11, 26], fill=C((236, 214, 140)), outline=OUTLINE)
    elif item.get("_code") == "U5":                      # 3×2 浓汤：碗口中间有缺口
        d.pieslice([4, 10, W - 5, H + 16], 0, 180, fill=C((150, 142, 128)), outline=OUTLINE, width=3)
        d.rectangle([4, 24, W - 5, 32], fill=C((176, 168, 150)), outline=OUTLINE)
        d.ellipse([W // 2 - 18, 12, W // 2 + 17, 34], fill=C(col), outline=OUTLINE)
        for x, y in ((W // 2 - 10, 18), (W // 2 + 2, 22), (W // 2 + 10, 16)):
            d.rectangle([x, y, x + 5, y + 4], fill=C((236, 220, 170)))
        d.rectangle([10, H - 8, W - 11, H - 4], fill=C((104, 74, 44)), outline=OUTLINE)
    elif "煎饼" in name:
        d.ellipse([4, H - 28, W - 5, H - 6], fill=C((198, 190, 176)), outline=OUTLINE)
        for i in range(3):
            y = H - 24 - i * 14
            d.ellipse([14, y, W - 15, y + 22], fill=C(shade(col, 0.9 + 0.12 * i)), outline=OUTLINE, width=2)
        d.ellipse([W - 30, 10, W - 12, 28], fill=C((196, 60, 72)), outline=OUTLINE)
        d.rectangle([W - 26, 17, W - 16, 22], fill=C((140, 190, 96)))
    elif "汤" in name or "面" in name:
        d.pieslice([4, H // 2 - 8, W - 5, H + 10], 0, 180, fill=C((150, 142, 128)), outline=OUTLINE, width=3)
        d.rectangle([4, H // 2 + 2, W - 5, H // 2 + 8], fill=C((176, 168, 150)), outline=OUTLINE)
        d.ellipse([W // 2 - 18, H // 2 - 12, W // 2 + 17, H // 2 + 8], fill=C(col), outline=OUTLINE)
        for x in range(W // 2 - 12, W // 2 + 12, 6):
            d.line([(x, H // 2 - 8), (x + 4, H // 2 + 2)], fill=C((244, 226, 168)), width=2)
        for i in range(4):
            d.ellipse([10 + i * 12, 12, 17 + i * 12, 19], fill=C((236, 232, 220)))
    else:                                                # 盖饭 / 腿肉等：盘 + 主菜
        d.ellipse([4, H - 34, W - 5, H - 5], fill=C((198, 190, 176)), outline=OUTLINE, width=2)
        d.ellipse([10, H - 46, W - 11, H - 10], fill=C(shade(col, 1.0)), outline=OUTLINE, width=2)
        d.ellipse([16, H - 40, W - 17, H - 18], fill=C(shade(col, 1.2)))
        for x, y in ((W // 2 - 12, H - 34), (W // 2 + 6, H - 32)):
            d.rectangle([x, y, x + 6, y + 6], fill=C((236, 232, 220)))
    mark(d, W - 12, 8, item["id"])


def draw_lamp(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    brass = (186, 142, 66)
    d.rectangle([W // 2 - 9, 8, W // 2 + 8, 16], fill=C(brass), outline=OUTLINE, width=2)
    d.rectangle([W // 2 - 12, 14, W // 2 + 11, 18], fill=C(shade(brass, 0.8)), outline=OUTLINE)
    box(d, 8, 18, W - 9, H - 20, (238, 214, 140))
    d.ellipse([W // 2 - 6, 28, W // 2 + 5, 44], fill=C((255, 230, 140)))
    d.rectangle([8, H - 20, W - 9, H - 12], fill=C(brass), outline=OUTLINE)
    d.rectangle([W // 2 - 5, H - 12, W // 2 + 4, H - 4], fill=C(shade(brass, 0.8)), outline=OUTLINE)
    for x in (W // 2 - 6, W // 2 + 5):
        d.rectangle([x, 18, x + 1, H - 20], fill=C(brass))
    mark(d, W - 12, 20, item["id"])


def draw_token(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    name = item["name"]
    col = accent(name, item["id"])
    if "招牌" in name:                                    # 会首的招牌
        draw_signboard(img, w, h, item)
        return
    if "巡街牌" in name:
        d.rectangle([W // 2 - 6, 3, W // 2 + 5, 9], fill=C((110, 78, 44)), outline=OUTLINE)
        d.ellipse([6, 8, W - 7, H - 7], fill=C((186, 146, 78)), outline=OUTLINE, width=3)
        d.ellipse([13, 15, W - 14, H - 14], fill=C(col), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 3, 22, W // 2 + 2, 38], fill=C((240, 226, 180)))
    elif "请柬" in name:
        d.rectangle([4, 6, W - 5, H - 6], fill=C((126, 60, 110)), outline=OUTLINE, width=2)
        d.polygon([(4, 8), (W // 2, 30), (W - 5, 8)], fill=C((214, 180, 96)), outline=OUTLINE)
        d.rectangle([W // 2 - 8, H - 26, W // 2 + 7, H - 11], fill=C((238, 226, 190)), outline=OUTLINE)
        d.ellipse([W // 2 - 4, H - 22, W // 2 + 3, H - 15], fill=C((196, 60, 72)))
    else:                                                # 赦令/文件
        box(d, 5, 5, W - 6, H - 6, (236, 224, 186), (70, 56, 40))
        for y in range(16, H - 14, 7):
            d.line([(10, y), (W - 12, y)], fill=(126, 104, 72), width=2)
        d.ellipse([W - 22, H - 24, W - 8, H - 10], fill=C((206, 168, 72)), outline=OUTLINE, width=2)
        d.rectangle([W // 2 - 4, 12, W // 2 + 3, 20], fill=C((196, 60, 72)), outline=OUTLINE)
    mark(d, 14, 12, item["id"], (126, 104, 72))


def draw_resin(img, w, h, item):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    col = accent(item["name"], item["id"])
    d.ellipse([6, 12, W - 7, H - 6], fill=C(shade(col, 0.9)), outline=OUTLINE, width=2)
    d.ellipse([12, 18, W - 14, H - 14], fill=C(shade(col, 1.15)))
    d.ellipse([16, 20, 24, 26], fill=C(shade(col, 1.5)))
    mark(d, W - 12, 12, item["id"])


# ---------------- 分派与合成 ----------------

def draw_for(item):
    iid = item["id"]
    name = item["name"]
    kind = item["kind"]
    tags = item.get("tags") or []
    code = item["_code"]
    if kind == "rune":
        return {"O4": lambda i, w, h, it: S.draw_rune_seal(i, w, h),
                "L3": lambda i, w, h, it: S.draw_rune_broken(i, w, h),
                "P5": lambda i, w, h, it: S.draw_rune_notch(i, w, h),
                "D5": lambda i, w, h, it: S.draw_rune_cross(i, w, h)}[code]
    if kind == "bag":
        return draw_bag
    if kind == "storage":
        return draw_box
    if kind == "signboard":
        return draw_signboard
    if kind == "recipe_book":
        return draw_book
    if kind == "document":
        return draw_document
    if kind == "medicine":
        return draw_bottle
    if kind == "food":
        return draw_food
    if kind == "machine":
        return draw_pot if iid in (30018, 30300) else (lambda i, w, h, it: S.draw_machine(i, w, h))
    if kind == "tool":
        if iid == 30002:
            return draw_sword
        if iid == 30301:
            return draw_mortar
        return draw_apparatus
    if kind == "equip":
        if "armor" in tags:
            return draw_armor
        if "斧" in name:
            return draw_axe
        if "锤" in name:
            return draw_hammer
        if "杖" in name:
            return draw_wand
        return draw_sword
    if kind == "treasure":
        if iid == 30012:
            return lambda i, w, h, it: S.draw_fish(i, w, h)
        if iid == 30003:
            return draw_lamp
        if iid == 30013:
            return draw_gem
        if iid in (30006, 30033, 30034, 30408):
            return draw_gem
        return draw_token
    # material
    if "锭" in name:
        return draw_ingot
    if "符文" in name:
        return draw_bottle
    if "药渣" in name:
        return lambda i, w, h, it: S.draw_dregs(i, w, h, accent(it["name"], it["id"]))
    if "花粉" in name:
        return lambda i, w, h, it: S.draw_pollen(i, w, h)
    if "附魔石" in name:
        return draw_gem
    if "火" in name and "fire" in tags:
        return draw_fire
    if any(k in name for k in ("盐", "面粉", "大米")):
        return draw_sack
    if "liquid" in tags or name in ("净水", "清油", "酒精") or "萃取液" in name:
        return draw_bottle
    if "空瓶" in name or "残坯" in name and "魔杖" in name:
        return draw_bottle
    if any(k in name for k in ("肉", "兽皮")):
        return draw_meat
    if "菇" in name:
        return draw_mushroom
    if any(k in name for k in ("草", "花", "木", "叶", "果", "槲寄生")) and "枯叶" not in name:
        return draw_herb
    if any(k in name for k in ("碎石", "破布", "锈铁", "泥块", "枯叶")):
        return draw_trash
    if "残" in name or "胚" in name:
        if "斧" in name:
            return draw_axe
        if "锤" in name:
            return draw_hammer
        if "杖" in name:
            return draw_wand
        if "甲" in name or "铠" in name:
            return draw_armor if "残片" not in name else draw_resin
        if "剑" in name:
            return draw_sword if "残片" not in name else draw_resin
    if "龙鳞" in name:
        return draw_gem
    if code == "D5" or "晶" in name or "髓" in name or "宝石" in name:
        return draw_gem
    if "树脂" in name:
        return draw_resin
    if "试作卷" in name:
        return draw_scroll
    if "试作符" in name:
        return draw_paper_strip
    if "水" in name:
        return draw_bottle
    return draw_sack


def build_icon(item, shape):
    w, h, solid = shape["w"], shape["h"], shape["solid"]
    fn = draw_for(item)
    base = Image.new("RGBA", (w * CELL, h * CELL), (0, 0, 0, 0))
    glyph = item["kind"] == "rune"
    if not glyph:
        base.alpha_composite(Image.new("RGBA", base.size, OUTLINE))
    art = Image.new("RGBA", base.size, (0, 0, 0, 0))
    fn(art, w, h, item)
    if not glyph:                                        # 非符文：整体内缩 2px，边界留深色轮廓
        inner = art.crop((2, 2, art.size[0] - 2, art.size[1] - 2))
        art = Image.new("RGBA", base.size, (0, 0, 0, 0))
        art.paste(inner, (2, 2))
    base.alpha_composite(art)
    m = S.mask_image(w, h, solid)
    base.putalpha(m.getchannel("A"))
    return base


def main():
    shapes = S.load_shapes()
    items = json.load(open(ITEM_JSON, encoding="utf-8"))["rows"]
    csvrows = {}
    with open(CSV, encoding="utf-8-sig", newline="") as f:
        for rec in csv.DictReader(f):
            csvrows[int(rec["id"])] = rec
    os.makedirs(OUT_ICONS, exist_ok=True)
    icons = []
    missing = []
    for it in items:
        rec = csvrows.get(it["id"])
        if rec is None:
            missing.append(it["id"]); continue
        it["_code"] = rec["shape_code"].strip()
        shape = shapes[it["_code"]]
        icon = build_icon(it, shape)
        icon.save(os.path.join(OUT_ICONS, "%d.png" % it["id"]))
        icons.append((it, icon))
    if missing:
        raise SystemExit("缺映射：%s" % missing)

    # 总览：按 id 排序成网格，1x 图标 + id/名称
    icons.sort(key=lambda t: t[0]["id"])
    cols = 6
    cw, ch = 210, 128
    rows = (len(icons) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cw + 16, rows * ch + 16), (236, 230, 216, 255))
    d = ImageDraw.Draw(sheet)
    f1, f2 = FONT(13), FONT(11)
    for i, (it, icon) in enumerate(icons):
        x = 8 + (i % cols) * cw
        y = 8 + (i // cols) * ch
        d.rectangle([x - 2, y - 2, x + icon.size[0] + 1, y + icon.size[1] + 1], fill=(52, 48, 44, 255))
        sheet.alpha_composite(icon, (x, y))
        d.text((x + icon.size[0] + 8, y), "%d" % it["id"], fill=(40, 30, 20, 255), font=f1)
        d.text((x + icon.size[0] + 8, y + 18), it["name"], fill=(70, 60, 50, 255), font=f2)
        d.text((x + icon.size[0] + 8, y + 36), "%s %s" % (it["_code"], it["size"]), fill=(110, 96, 80, 255), font=f2)
    sheet.save(OUT_SHEET)
    print("OK: %d icons -> %s" % (len(icons), OUT_ICONS))


if __name__ == "__main__":
    main()
