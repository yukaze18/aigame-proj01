# -*- coding: utf-8 -*-
"""生成 v6 通用 UI 框架（木框纸板）与功能图标底板。

输出到 _linkcheck/comfy-out/ui-kit/，确认后再由 install_assets 拷入工程与备份。
所有资源按 2x 像素绘制，运行时由 ui_theme 的 *_border 走 9 宫格。
"""
import os
import random
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROPS = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Props")
OUT = os.path.join(ROOT, "_linkcheck", "comfy-out", "ui-kit")
os.makedirs(OUT, exist_ok=True)

INK = "#2A1B10"
WOOD_DARK = "#4A2E1A"
WOOD = "#744623"
WOOD_MID = "#936035"
WOOD_LIGHT = "#BC8350"
WOOD_HI = "#E0B27C"
PAPER = "#E8D7B2"
PAPER_HI = "#F4E6C6"
PAPER_LO = "#C9B184"
GOLD = "#D8A33E"


def rgb(hex_color):
    hex_color = hex_color.lstrip("#")
    return tuple(int(hex_color[i:i + 2], 16) for i in (0, 2, 4))


def shift(color, amount):
    return tuple(max(0, min(255, c + amount)) for c in color)


def grain(img, box, amount=10, seed=1, horizontal=True):
    """在 box 里画很淡的横向木纹/纸纹。"""
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = box
    if horizontal:
        for y in range(y0, y1, 5):
            start = x0 + rnd.randint(0, max(1, (x1 - x0) // 6))
            end = x1 - rnd.randint(0, max(1, (x1 - x0) // 6))
            if end <= start:
                continue
            c = rnd.randint(-amount, amount)
            d.line([(start, y), (end, y)], fill=shift(rgb(WOOD), c) + (110,), width=1)
    else:
        for y in range(y0, y1, 7):
            for _ in range(2):
                x = rnd.randint(x0, x1 - 2)
                ln = rnd.randint(4, max(5, (x1 - x0) // 5))
                c = rnd.randint(-8, 8)
                d.line([(x, y), (min(x1, x + ln), y)], fill=shift(rgb(PAPER), c) + (95,), width=1)


def rounded_mask(size, radius):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], radius=radius, fill=255)
    return m


def panel_asset(name, size, border, inner, dark=False, seed=5):
    w, h = size
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle([4, 6, w - 5, h - 4], radius=18, fill=(10, 6, 3, 150))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(3)))

    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 5, h - 6], radius=16, fill=rgb(INK) + (255,))
    d.rounded_rectangle([3, 3, w - 8, h - 9], radius=14, fill=rgb(WOOD) + (255,))

    # 木框：上亮下暗，再压几道木纹
    frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    fd = ImageDraw.Draw(frame)
    fd.rounded_rectangle([3, 3, w - 8, h - 9], radius=14, outline=rgb(WOOD_LIGHT) + (255,), width=2)
    fd.arc([5, 5, w - 12, h - 13], 180, 320, fill=rgb(WOOD_HI) + (200,), width=2)
    fd.arc([7, 9, w - 14, h - 15], 15, 165, fill=rgb(WOOD_DARK) + (170,), width=2)
    grain_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    grain(grain_layer, (8, 8, w - 14, h - 14), seed=seed)
    frame.alpha_composite(grain_layer)
    frame_mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(frame_mask).rounded_rectangle([3, 3, w - 8, h - 9], radius=14, fill=255)
    frame.putalpha(Image.composite(frame.getchannel("A"), Image.new("L", (w, h), 0), frame_mask))
    img.alpha_composite(frame)

    # 内板
    pad = max(18, border - 12)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([pad, pad, w - 5 - pad, h - 6 - pad], radius=8, fill=rgb(INK) + (255,))
    px0, py0, px1, py1 = pad + 3, pad + 3, w - 8 - pad, h - 9 - pad
    if dark:
        d.rounded_rectangle([px0, py0, px1, py1], radius=6, fill=rgb("#342518") + (255,))
        tex = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        td = ImageDraw.Draw(tex)
        rnd = random.Random(seed + 11)
        for y in range(py0 + 8, py1 - 2, 14):
            td.line([(px0 + 6, y), (px1 - 6, y)], fill=(20, 13, 8, 90), width=1)
            if rnd.random() < 0.7:
                td.line([(px0 + 30, y + 4), (px1 - 40, y + 4)], fill=shift(rgb("#4A3623"), 12) + (60,), width=1)
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).rounded_rectangle([px0, py0, px1, py1], radius=6, fill=255)
        tex.putalpha(Image.composite(tex.getchannel("A"), Image.new("L", (w, h), 0), mask))
        img.alpha_composite(tex)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([px0 + 1, py0 + 1, px1 - 1, py1 - 1], radius=6,
                            outline=shift(rgb("#6B4D31"), 10) + (160,), width=2)
        d.line([(px0 + 10, py1 - 5), (px1 - 10, py1 - 5)], fill=(14, 9, 5, 150), width=3)
    else:
        d.rounded_rectangle([px0, py0, px1, py1], radius=6, fill=rgb(PAPER) + (255,))
        tex = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        grain(tex, (px0 + 6, py0 + 6, px1 - 6, py1 - 6), amount=8, seed=seed + 23, horizontal=False)
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).rounded_rectangle([px0, py0, px1, py1], radius=6, fill=255)
        tex.putalpha(Image.composite(tex.getchannel("A"), Image.new("L", (w, h), 0), mask))
        img.alpha_composite(tex)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([px0 + 1, py0 + 1, px1 - 1, py1 - 1], radius=6,
                            outline=rgb(PAPER_LO) + (255,), width=2)
        d.arc([px0 + 4, py0 + 4, px1 - 4, py1 - 4], 190, 300, fill=rgb(PAPER_HI) + (230,), width=2)

    # 四角黄铜钉
    d = ImageDraw.Draw(img)
    if border >= 30:
        for cx, cy in ((14, 14), (w - 20, 14), (14, h - 20), (w - 20, h - 20)):
            d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=rgb(WOOD_DARK) + (255,))
            d.ellipse([cx - 2, cy - 2, cx + 2, cy + 2], fill=rgb(GOLD) + (255,))
            d.point((cx - 2, cy - 2), fill=rgb("#FFF0B8"))
    img.save(os.path.join(OUT, name + ".png"))
    return img


def button_asset(name, palette, seed=7):
    w, h = 192, 96
    body, hi, lo, edge = palette
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle([5, 8, w - 6, h - 4], radius=14, fill=(10, 6, 3, 150))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(2)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([1, 1, w - 5, h - 6], radius=13, fill=rgb(INK) + (255,))
    d.rounded_rectangle([4, 4, w - 8, h - 9], radius=11, fill=rgb(body) + (255,))
    # 上沿高光、下沿厚影
    d.rounded_rectangle([7, 7, w - 11, h - 12], radius=9, outline=rgb(hi) + (255,), width=3)
    d.line([(16, 12), (w - 23, 12)], fill=rgb(hi) + (235,), width=3)
    d.line([(15, h - 15), (w - 22, h - 15)], fill=rgb(edge) + (255,), width=5)
    d.line([(18, h - 22), (w - 25, h - 22)], fill=rgb(lo) + (190,), width=2)
    tex = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rnd = random.Random(seed)
    td = ImageDraw.Draw(tex)
    for y in range(24, h - 28, 11):
        x0 = 18 + rnd.randint(0, 10)
        x1 = w - 26 - rnd.randint(0, 20)
        td.line([(x0, y), (x1, y)], fill=shift(rgb(body), rnd.randint(-14, 14)) + (75,), width=2)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([4, 4, w - 8, h - 9], radius=11, fill=255)
    tex.putalpha(Image.composite(tex.getchannel("A"), Image.new("L", (w, h), 0), mask))
    img.alpha_composite(tex)
    d = ImageDraw.Draw(img)
    for cx in (16, w - 24):
        d.rectangle([cx - 3, 21, cx + 3, 27], fill=rgb(edge) + (255,))
        d.rectangle([cx - 2, 22, cx + 1, 24], fill=rgb(GOLD) + (255,))
    img.save(os.path.join(OUT, name + ".png"))
    return img


def small_card_asset(name, seed=7):
    """小号木框纸牌：运行时 1:1 显示，木框 9px，9 宫格边距 12。"""
    w = h = 96
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([2, 3, w - 2, h - 1], radius=10, fill=(10, 6, 3, 140))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(2)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 3, h - 4], radius=9, fill=rgb(INK) + (255,))
    d.rounded_rectangle([2, 2, w - 5, h - 6], radius=7, fill=rgb(WOOD) + (255,))
    d.line([(8, 4), (w - 12, 4)], fill=rgb(WOOD_HI) + (255,), width=2)
    d.line([(7, h - 8), (w - 11, h - 8)], fill=rgb(WOOD_DARK) + (255,), width=2)
    d.rounded_rectangle([9, 9, w - 12, h - 13], radius=5, fill=rgb(INK) + (255,))
    d.rounded_rectangle([11, 11, w - 14, h - 15], radius=4, fill=rgb(PAPER) + (255,))
    d.line([(16, 14), (w - 18, 14)], fill=rgb(PAPER_HI) + (255,), width=1)
    d.line([(16, h - 19), (w - 18, h - 19)], fill=rgb(PAPER_LO) + (255,), width=1)
    grain_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    grain(grain_layer, (13, 13, w - 16, h - 18), amount=5, seed=seed, horizontal=False)
    img.alpha_composite(grain_layer)
    img.save(os.path.join(OUT, name + ".png"))
    return img


def fit_icon(src, box_w, box_h):
    im = Image.open(src).convert("RGBA")
    bbox = im.getchannel("A").getbbox()
    if bbox:
        im = im.crop(bbox)
    scale = min(box_w / im.width, box_h / im.height)
    return im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)


def icon_card(name, size, src, strip=44, seed=3):
    w, h = size
    img = panel_asset("__tmp_" + name, (w, h), max(20, min(40, min(w, h) // 6)), PAPER, dark=False, seed=seed)
    # 底部深色名牌条（caption 的底）
    d = ImageDraw.Draw(img)
    pad = max(20, min(40, min(w, h) // 6)) + 3
    x0, x1 = pad + 4, w - 8 - pad - 8
    y0, y1 = h - 9 - pad - strip, h - 9 - pad - 4
    d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=rgb("#3A291B") + (255,))
    d.line([(x0 + 12, y0 + 4), (x1 - 12, y0 + 4)], fill=rgb(GOLD) + (200,), width=2)
    d.line([(x0 + 12, y1 - 4), (x1 - 12, y1 - 4)], fill=rgb("#1E130B") + (230,), width=2)
    # 中间放图标（留一点呼吸）
    top_h = y0 - (pad + 8)
    pad_icon = 16
    icon = fit_icon(src, w - 2 * (pad + pad_icon), max(24, top_h - pad_icon * 2))
    ix = (w - icon.width) // 2
    iy = pad + 8 + (top_h - icon.height) // 2
    # 淡淡投影
    sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sh.paste((0, 0, 0, 70), (ix + 3, iy + 5), icon.getchannel("A"))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(2)))
    img.alpha_composite(icon, (ix, iy))
    img.save(os.path.join(OUT, name + ".png"))
    os.remove(os.path.join(OUT, "__tmp_" + name + ".png"))
    return img


def contact_sheet(images, name):
    cols = 4
    gap = 18
    cw, ch = 360, 380
    rows = (len(images) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cw + gap, rows * ch + gap), rgb("#241A12") + (255,))
    for i, (label, im) in enumerate(images):
        x = gap + (i % cols) * cw
        y = gap + (i // cols) * ch
        scale = min(320 / im.width, 320 / im.height, 2.0)
        thumb = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
        sheet.alpha_composite(thumb, (x + (320 - thumb.width) // 2, y))
        ImageDraw.Draw(sheet).text((x, y + 330), label, fill=(240, 230, 205, 255))
    sheet.save(os.path.join(OUT, name + ".png"))


if __name__ == "__main__":
    made = []
    made.append(("面板·木框纸板", panel_asset("ui_panel_light", (192, 192), 40, PAPER, dark=False, seed=5)))
    made.append(("面板·深木框", panel_asset("ui_panel_dark", (192, 192), 40, "#342518", dark=True, seed=6)))
    made.append(("卡片·木框纸板", small_card_asset("ui_card_wood", seed=7)))
    made.append(("按钮·主", button_asset("ui_button_wood", (WOOD, WOOD_LIGHT, WOOD_MID, WOOD_DARK), seed=8)))
    made.append(("按钮·次", button_asset("ui_button_secondary", ("#5D4A36", "#94795B", "#705B43", "#35271B"), seed=9)))
    made.append(("按钮·危险", button_asset("ui_button_danger", ("#7A2F25", "#B15748", "#8D3B2D", "#3E1813"), seed=10)))
    made.append(("按钮·营业", button_asset("ui_button_green", ("#4E6F39", "#8DB06B", "#648C4C", "#293F20"), seed=12)))
    specs = [
        ("ui_icon_trash", (280, 340), "v6_trash.png", 44),
        ("ui_icon_sleep", (600, 400), "v6_bedroll.png", 44),
        ("ui_icon_bell", (192, 160), "bell.png", 40),
        ("ui_icon_lantern", (168, 300), "v6_lantern.png", 40),
        ("ui_icon_repute", (144, 144), "v6_repute.png", 34),
    ]
    for nm, sz, src, strip in specs:
        made.append((nm, icon_card(nm, sz, os.path.join(PROPS, src), strip=strip)))
    contact_sheet(made, "_preview")
    print("OK", len(made), "assets ->", OUT)
