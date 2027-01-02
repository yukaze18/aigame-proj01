# -*- coding: utf-8 -*-
"""物品形状方案：生成形状遮罩（mask）与 26px/格 图标样张。

输出（默认 策划/物品形状方案/样张/）：
  masks/<shape_code>.png          形状遮罩：实心格不透明、挖空格透明（26px/格）
  masks_sheet.png                 全部形状遮罩总览（2 倍放大，带代号/名称）
  icons/<id>_<name>_rot4.png      样张图标 4 个旋转朝向（2 倍放大）
  icons_sheet.png                 样张总览（1 倍实际尺寸 + 2 倍放大，浅/深底）
用法：python Tools/make_item_shape_samples.py
"""
import csv
import os
from collections import OrderedDict

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CSV = os.path.join(ROOT, "策划", "物品形状方案-映射.csv")
OUT = os.path.join(ROOT, "策划", "物品形状方案", "样张")
CELL = 26
OUTLINE = (36, 27, 22, 255)
FONT_PATH = "C:/Windows/Fonts/msyh.ttc"


def font(size):
    try:
        return ImageFont.truetype(FONT_PATH, size)
    except Exception:
        return ImageFont.load_default()


def load_shapes():
    shapes = OrderedDict()
    with open(CSV, encoding="utf-8-sig", newline="") as f:
        for rec in csv.DictReader(f):
            code = rec["shape_code"].strip()
            if code in shapes:
                continue
            w, h = (int(x) for x in rec["size"].split("x"))
            holes = set()
            for tok in (rec["shape_holes"] or "").replace("；", ";").split(";"):
                tok = tok.strip()
                if tok:
                    c, r = (int(x) for x in tok.split(","))
                    holes.add((c - 1, r - 1))
            solid = [[(c, r) not in holes for c in range(w)] for r in range(h)]
            shapes[code] = {"w": w, "h": h, "solid": solid, "name": rec["shape_name"]}
    return shapes


def mask_image(w, h, solid, scale=1):
    img = Image.new("RGBA", (w * CELL * scale, h * CELL * scale), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    s = CELL * scale
    for r in range(h):
        for c in range(w):
            if solid[r][c]:
                d.rectangle([c * s, r * s, (c + 1) * s - 1, (r + 1) * s - 1], fill=(255, 255, 255, 255))
    return img


def make_masks(shapes):
    mdir = os.path.join(OUT, "masks")
    os.makedirs(mdir, exist_ok=True)
    for code, sh in shapes.items():
        img = mask_image(sh["w"], sh["h"], sh["solid"])
        # 有洞的存纯遮罩；实心的也存（方便统一按 code 取）
        img.save(os.path.join(mdir, code + ".png"))
    # 总览：2 倍放大 + 标签
    S = 2
    cell = CELL * S
    fnt = font(14)
    pad = 12
    cols = 6
    items = list(shapes.items())
    row_h = 4 * cell + 40
    W = cols * (4 * cell + pad) + pad
    H = ((len(items) + cols - 1) // cols) * row_h + pad
    sheet = Image.new("RGBA", (W, H), (235, 229, 214, 255))
    d = ImageDraw.Draw(sheet)
    for i, (code, sh) in enumerate(items):
        x0 = pad + (i % cols) * (4 * cell + pad)
        y0 = pad + (i // cols) * row_h
        m = mask_image(sh["w"], sh["h"], sh["solid"], S)
        # 深色轮廓 + 浅色填充的预览
        box = Image.new("RGBA", m.size, (0, 0, 0, 0))
        bd = ImageDraw.Draw(box)
        bd.rectangle([0, 0, m.size[0] - 1, m.size[1] - 1], fill=OUTLINE)
        inner = (236, 214, 160, 255) if any(not cell_ for row in sh["solid"] for cell_ in row) else (196, 214, 196, 255)
        bd.rectangle([2, 2, m.size[0] - 3, m.size[1] - 3], fill=inner)
        box.putalpha(m.getchannel("A"))
        sheet.alpha_composite(box, (x0, y0))
        d.text((x0, y0 + m.size[1] + 4), code, fill=(40, 30, 20, 255), font=fnt)
        d.text((x0, y0 + m.size[1] + 20), "%dx%d" % (sh["w"], sh["h"]), fill=(90, 80, 70, 255), font=font(12))
    sheet.save(os.path.join(OUT, "masks_sheet.png"))


# ---------------- 样张图标绘制（全部在遮罩内、距边 ≥2px 留深色外轮廓） ----------------

def inset_box(w, h, m=3):
    return (m, m, w * CELL - m - 1, h * CELL - m - 1)


def draw_crystal(img, w, h, col=(150, 118, 210), hi=(228, 212, 255)):
    d = ImageDraw.Draw(img)
    cx = w * CELL // 2
    d.polygon([(cx, 3), (w * CELL - 4, h * CELL - 12), (cx, h * CELL - 3), (4, h * CELL - 12)], fill=col)
    d.line([(cx, 5), (cx - 4, h * CELL - 8)], fill=hi, width=2)
    d.line([(cx, 5), (cx + 5, h * CELL - 8)], fill=(80, 50, 130), width=2)
    d.point((cx, 8), fill=hi)


def draw_pollen(img, w, h):
    d = ImageDraw.Draw(img)
    cx, cy = w * CELL // 2, h * CELL // 2
    d.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], fill=(224, 168, 48))
    d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(255, 226, 120))
    for dx, dy in ((-12, -6), (11, -8), (-11, 8), (12, 7)):
        d.rectangle([cx + dx, cy + dy, cx + dx + 2, cy + dy + 2], fill=(255, 240, 180))
    d.rectangle([cx - 2, cy - 12, cx + 1, cy - 10], fill=(255, 240, 180))


def draw_dregs(img, w, h, col=(104, 122, 62)):
    d = ImageDraw.Draw(img)
    d.polygon([(6, 21), (20, 21), (17, 14), (9, 15)], fill=col)
    for x, y in ((10, 13), (14, 11), (17, 15), (12, 17), (15, 18)):
        d.rectangle([x, y, x + 2, y + 2], fill=(72, 86, 44))
    d.rectangle([11, 12, 13, 13], fill=(176, 196, 112))


RUNE_DARK = (14, 36, 44, 255)
RUNE_MID = (54, 158, 186, 255)
RUNE_CORE = (158, 238, 255, 255)
RUNE_HOT = (236, 252, 255, 255)


def _rune_line(d, pts, width=4):
    """符文笔画：深色外描边 + 中青 + 亮青芯，不铺底板。"""
    for col, wd in ((RUNE_DARK, width + 4), (RUNE_MID, width + 2), (RUNE_CORE, width)):
        for i in range(len(pts) - 1):
            d.line([pts[i], pts[i + 1]], fill=col, width=wd)
        for (x, y) in pts:
            r = wd // 2
            d.rectangle([x - r, y - r, x + r, y + r], fill=col)


def _rune_dot(d, x, y, r=3):
    for col, rr in ((RUNE_DARK, r + 2), (RUNE_MID, r + 1), (RUNE_HOT, r)):
        d.rectangle([x - rr, y - rr, x + rr, y + rr], fill=col)


def draw_rune_seal(img, w, h):
    """O4 2×2 实心：方形印框 + 中心菱形（符文本身就是图形，不靠裁剪）。"""
    d = ImageDraw.Draw(img)
    _rune_line(d, [(13, 10), (39, 10)], 4)
    _rune_line(d, [(42, 13), (42, 39)], 4)
    _rune_line(d, [(39, 42), (13, 42)], 4)
    _rune_line(d, [(10, 39), (10, 13)], 4)
    _rune_line(d, [(26, 17), (35, 26), (26, 35), (17, 26), (26, 17)], 4)
    _rune_dot(d, 26, 26, 3)


def draw_rune_broken(img, w, h):
    """L3 2×2 缺角：L 形符文笔画，缺角是留白而不是剪掉的方块。"""
    d = ImageDraw.Draw(img)
    _rune_line(d, [(14, 12), (40, 12)], 5)
    _rune_line(d, [(14, 12), (14, 42)], 5)
    _rune_line(d, [(14, 42), (22, 42)], 5)
    _rune_line(d, [(14, 26), (24, 26)], 4)
    _rune_dot(d, 36, 20, 3)


def draw_rune_notch(img, w, h):
    """P5 2×3 缺口：方形回纹，缺口一侧自然断开。"""
    d = ImageDraw.Draw(img)
    _rune_line(d, [(12, 12), (40, 12)], 4)
    _rune_line(d, [(40, 12), (40, 66)], 4)
    _rune_line(d, [(40, 66), (12, 66)], 4)
    _rune_line(d, [(12, 66), (12, 56)], 4)
    _rune_line(d, [(40, 30), (46, 39), (40, 48)], 3)
    _rune_dot(d, 40, 39, 2)


def draw_rune_cross(img, w, h):
    """D5 3×3 十字：十字臂 + 中央菱形。"""
    d = ImageDraw.Draw(img)
    _rune_line(d, [(39, 10), (39, 68)], 5)
    _rune_line(d, [(10, 39), (68, 39)], 5)
    _rune_line(d, [(39, 22), (56, 39), (39, 56), (22, 39), (39, 22)], 4)
    _rune_dot(d, 39, 39, 4)


def draw_book(img, w, h, cover, band, emblem):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    d.rectangle([5, 4, W - 5, H - 5], fill=cover, outline=(40, 28, 22), width=2)
    d.rectangle([5, 4, 11, H - 5], fill=band)
    d.rectangle([W - 8, 6, W - 5, H - 7], fill=(232, 220, 180))       # 书页
    d.rectangle([5, H - 9, W - 5, H - 5], fill=band)                   # 书脊下缘
    cx, cy = (W + 8) // 2, H // 2
    d.rectangle([cx - 7, cy - 7, cx + 7, cy + 7], fill=(230, 214, 170), outline=(40, 28, 22))
    d.rectangle([cx - 3, cy - 3, cx + 3, cy + 3], fill=emblem)
    d.rectangle([W - 8, 8, W - 6, 12], fill=(248, 238, 210))


def draw_document(img, w, h):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    d.rectangle([5, 4, W - 5, H - 5], fill=(232, 217, 168), outline=(70, 56, 40), width=2)
    d.polygon([(W - 14, 4), (W - 5, 4), (W - 5, 13)], fill=(200, 183, 136))
    for y in range(14, H - 10, 7):
        d.line([(10, y), (W - 12, y)], fill=(126, 104, 72), width=2)
    d.ellipse([W - 20, H - 20, W - 7, H - 7], fill=(166, 48, 40), outline=(90, 24, 20), width=2)
    d.rectangle([W - 15, H - 15, W - 12, H - 12], fill=(224, 120, 96))


def draw_wand(img, w, h):
    d = ImageDraw.Draw(img)
    cx = w * CELL // 2
    d.rectangle([cx - 3, 16, cx + 2, h * CELL - 4], fill=(122, 82, 46), outline=(48, 32, 20))
    d.rectangle([cx - 1, 18, cx, h * CELL - 6], fill=(170, 122, 72))
    d.polygon([(cx, 3), (cx + 7, 10), (cx, 19), (cx - 7, 10)], fill=(126, 210, 232), outline=(40, 80, 100))
    d.rectangle([cx - 1, 5, cx, 11], fill=(224, 250, 255))


def draw_fish(img, w, h):
    # F6 遮罩本身即鱼形：实心 (2,1)(3,1)/(1,2)(2,2)(3,2)/(2,3)
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    d.ellipse([16, 6, W - 6, H - 12], fill=(96, 156, 196))              # 身体
    d.polygon([(W - 16, 16), (W - 4, 8), (W - 7, 22)], fill=(64, 116, 156))  # 尾
    d.ellipse([22, 12, 30, 20], fill=(244, 246, 236))                    # 眼
    d.rectangle([25, 15, 27, 17], fill=(30, 40, 50))
    d.arc([26, 20, 44, 40], 20, 120, fill=(210, 236, 250), width=2)      # 鳞
    d.rectangle([12, 22, 18, 26], fill=(214, 180, 80))                   # 金环
    d.rectangle([36, 26, 40, 34], fill=(214, 180, 80))


def draw_machine(img, w, h):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    d.rectangle([4, 4, W - 5, H - 5], fill=(92, 98, 112), outline=(36, 38, 46), width=2)
    d.rectangle([7, 7, W - 8, 15], fill=(140, 148, 164))                 # 顶盖
    d.rectangle([9, 20, W - 10, 30], fill=(54, 58, 70))                  # 槽口（中间两格本身是洞）
    d.rectangle([9, H - 18, W - 10, H - 10], fill=(62, 66, 78))          # 底座
    for x in range(12, W - 12, 12):                                      # 铆钉
        d.rectangle([x, 10, x + 2, 12], fill=(224, 200, 120))
    d.rectangle([W // 2 - 5, H - 15, W // 2 + 5, H - 13], fill=(214, 116, 70))  # 炉火
    d.rectangle([W // 2 - 2, 24, W // 2 + 2, 26], fill=(120, 226, 255))


def draw_hammer(img, w, h):
    d = ImageDraw.Draw(img)
    W, H = w * CELL, h * CELL
    # T6 遮罩：第 1 行 3 格实心，下面只有中列实心
    d.rectangle([4, 4, W - 5, 20], fill=(128, 136, 150), outline=(40, 42, 50))     # 锤头
    d.rectangle([8, 8, W - 9, 12], fill=(176, 184, 196))
    d.rectangle([W // 2 - 5, 14, W // 2 + 5, 20], fill=(86, 92, 106))
    d.rectangle([W // 2 - 3, 18, W // 2 + 3, H - 5], fill=(118, 78, 44), outline=(44, 30, 18))  # 柄
    d.rectangle([W // 2 - 1, 22, W // 2, H - 8], fill=(166, 118, 70))
    d.rectangle([W // 2 - 4, H - 9, W // 2 + 4, H - 5], fill=(206, 164, 84))      # 柄尾箍
    d.rectangle([W // 2 - 5, 42, W // 2 + 5, 47], fill=(214, 180, 80))


SAMPLES = [
    (30009, "附魔石", draw_crystal),
    (30307, "月见花粉", draw_pollen),
    (30311, "清创药渣", draw_dregs),
    (30040, "符文·增幅·小", draw_rune_seal),
    (30041, "符文·效率·小", draw_rune_broken),
    (30042, "符文·升华·小", draw_rune_notch),
    (30043, "符文·增幅·大", draw_rune_cross),
    (30019, "家常菜谱", lambda i, w, h: draw_book(i, w, h, (164, 58, 50), (110, 36, 30), (236, 214, 140))),
    (30020, "魔物采食图鉴", lambda i, w, h: draw_book(i, w, h, (62, 108, 76), (34, 66, 46), (232, 210, 120))),
    (30054, "教会布告抄本", draw_document),
    (30403, "魔杖胚", draw_wand),
    (30012, "鱼形护符", draw_fish),
    (30419, "魔导锻造机", draw_machine),
    (30429, "龙鳞战锤", draw_hammer),
]


GLYPH_ONLY = {30040, 30041, 30042, 30043}   # 符文只用笔画 + 深色描边，不铺满底板


def build_icon(defn, shape, draw_fn, silhouette=True):
    w, h, solid = shape["w"], shape["h"], shape["solid"]
    base = Image.new("RGBA", (w * CELL, h * CELL), (0, 0, 0, 0))
    # 深色剪影铺满遮罩 → 外轮廓与空洞边自然留 2px 深色
    if silhouette:
        sil = Image.new("RGBA", base.size, OUTLINE)
        base.alpha_composite(sil)
    art = Image.new("RGBA", base.size, (0, 0, 0, 0))
    draw_fn(art, w, h)
    # 艺术品整体内缩 2px，保证边界是深色外轮廓
    inner = art.crop((2, 2, art.size[0] - 2, art.size[1] - 2))
    art2 = Image.new("RGBA", base.size, (0, 0, 0, 0))
    art2.paste(inner, (2, 2))
    base.alpha_composite(art2)
    m = mask_image(w, h, solid)
    base.putalpha(m.getchannel("A"))
    return base


def rot_icons(img):
    out = []
    cur = img
    for _ in range(4):
        out.append(cur)
        cur = cur.rotate(-90, expand=True)
    return out


def make_icons(shapes, csv_rows):
    idir = os.path.join(OUT, "icons")
    os.makedirs(idir, exist_ok=True)
    fnt = font(14)
    fnt12 = font(12)
    rendered = []
    for item_id, name, fn in SAMPLES:
        rec = csv_rows[item_id]
        code = rec["shape_code"]
        shape = shapes[code]
        icon = build_icon(rec, shape, fn, silhouette=item_id not in GLYPH_ONLY)
        rots = rot_icons(icon)
        # 每件保存 4 朝向（2 倍放大）
        scale = 2
        cellw = max(r.size[0] for r in rots) * scale
        cellh = max(r.size[1] for r in rots) * scale
        strip = Image.new("RGBA", (4 * cellw + 5 * 8, cellh + 16), (232, 226, 212, 255))
        for k, r in enumerate(rots):
            big = r.resize((r.size[0] * scale, r.size[1] * scale), Image.NEAREST)
            strip.alpha_composite(big, (8 + k * (cellw + 8), 8))
        strip.save(os.path.join(idir, "%d_%s_rot4.png" % (item_id, name)))
        rendered.append((item_id, name, code, shape, icon, rots))

    # 总览：左 1x 实际大小、右 2x 四朝向；行高按该行最高的 2x 图标动态算
    pad = 14
    W = 1500
    rows = []
    for item_id, name, code, shape, icon, rots in rendered:
        hmax = max(r.size[1] for r in rots) * 2 + 12
        rows.append((item_id, name, code, shape, icon, rots, hmax))
    H = pad * 2 + sum(r[6] for r in rows)
    sheet = Image.new("RGBA", (W, H), (236, 230, 216, 255))
    d = ImageDraw.Draw(sheet)
    y = pad
    for (item_id, name, code, shape, icon, rots, row_h) in rows:
        d.text((pad, y + 4), "%d %s" % (item_id, name), fill=(36, 28, 20, 255), font=fnt)
        d.text((pad, y + 24), "%s %dx%d 占%d格" % (code, shape["w"], shape["h"],
                                                    sum(sum(1 for c in row if c) for row in shape["solid"])),
               fill=(96, 84, 70, 255), font=fnt12)
        x = 200
        # 1x 实际尺寸（深/浅底）
        for bg in ((246, 242, 232, 255), (52, 48, 44, 255)):
            d.rectangle([x - 3, y + 4, x + icon.size[0] + 2, y + 4 + icon.size[1] + 2], fill=bg)
            sheet.alpha_composite(icon, (x, y + 6))
            x += icon.size[0] + 14
        # 2x 四朝向（浅底；深底另给一张十字形对照）
        for k, r in enumerate(rots):
            big = r.resize((r.size[0] * 2, r.size[1] * 2), Image.NEAREST)
            d.rectangle([x - 3, y + 4, x + big.size[0] + 2, y + 4 + big.size[1] + 2], fill=(246, 242, 232, 255))
            sheet.alpha_composite(big, (x, y + 6))
            # 深底小对照（1x）
            x += big.size[0] + 12
        y += row_h
    sheet.save(os.path.join(OUT, "icons_sheet.png"))


def main():
    shapes = load_shapes()
    rows = {}
    with open(CSV, encoding="utf-8-sig", newline="") as f:
        for rec in csv.DictReader(f):
            rows[int(rec["id"])] = rec
    os.makedirs(OUT, exist_ok=True)
    make_masks(shapes)
    make_icons(shapes, rows)
    print("OK：%d 种形状遮罩 + %d 张样张 → %s" % (len(shapes), len(SAMPLES), OUT))


if __name__ == "__main__":
    main()
