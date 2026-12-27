# -*- coding: utf-8 -*-
"""v6 主界面结构：参考帧像素测量表 + 1920x1080 比例结构草图。

只输出结构几何，不读取、不嵌入参考图，不复制美术/文案/数值。
本脚本不改 Tools/render-component-sketch.py，也不改游戏工程。
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "策划" / "主界面组件草图"
W, H = 1920, 1080

# ---- 实测几何（左上原点，x→右，y→下；bbox 的 x/y/w/h）----------------------
# 门：按 _linkcheck/ref-door-redbox.png（1600x897）红框折算到 1920x1080。
# 红框门叶是透视四边形，bbox 为 (8,20,102,1054)；框内左下含一小块地面楔形。
DOOR_BBOX = (8, 20, 102, 1054)
DOOR_POLY = [(8, 20), (110, 26), (110, 978), (8, 1074)]
DOOR_JAMB_RIGHT = 168  # t0545 实测：门套竖框右沿约 x=168

WINDOW_FRAME = (636, 8, 657, 530)   # 服务窗含框
GLASS = (665, 51, 582, 459)         # 玻璃 = 窗洞净空

OUTER_TABLE = (640, 392, 640, 128)  # 外侧 NPC 桌（窗后，长方形）
OUTER_GRID = (709, 398, 18, 4, 26, 2)  # 18x4=72，格距 28（26+2）

INNER_TABLE = (400, 540, 1520, 132)  # 内侧交易桌（bbox，含前沿 650..672）
INNER_TABLE_POLY = [(590, 540), (1920, 540), (1920, 650), (400, 650)]
INNER_LIP = (400, 650, 1520, 23)     # 前沿厚 23（650..672）
INNER_GRID = (709, 540, 18, 4, 26, 2)  # 18x4=72，格距 28

CABINET_OUTER = (572, 730, 776, 328)
CABINET_GRID = (577, 735, 24, 10, 30, 2)  # 24x10=240，格距 32（30+2）

CONSOLE = (1600, 640, 320, 95)  # 右侧键盘台（压在桌面上，非本次测量项）

# 其他 UI / 场景件（基于同一帧 t0545s 量取；kind: ui=可映射UI, prop=桌面/设备道具, decor=场景装饰）
OTHER_UI = [
    {"id": 10, "name": "状态卡（日历/租金）", "box": (365, 52, 220, 138), "map": "StatCard", "kind": "ui",
     "note": "左上黄卡；日期/租金占位"},
    {"id": 11, "name": "金币显示", "box": (235, 135, 121, 56), "map": "StatCard / 货币", "kind": "ui",
     "note": "独立绿色数显，不是状态卡内部"},
    {"id": 12, "name": "展示柜", "box": (235, 235, 266, 218), "map": "Display", "kind": "ui",
     "note": "深色框，10×6 格位可落在框内"},
    {"id": 13, "name": "左侧电话/对讲机", "box": (32, 300, 70, 180), "map": "左侧设备（装饰）", "kind": "decor",
     "note": "墙面对讲机/键盘，可留作快捷入口"},
    {"id": 14, "name": "绿按钮（声望）", "box": (1322, 245, 65, 65), "map": "Repute（按钮）", "kind": "ui",
     "note": "窗右侧绿色圆钮"},
    {"id": 15, "name": "数显 3", "box": (1395, 226, 88, 86), "map": "Repute（数显）", "kind": "ui",
     "note": "与绿按钮成组"},
    {"id": 16, "name": "信息终端（Useful Info）", "box": (1315, 362, 175, 215), "map": "信息/公告入口（待定）", "kind": "ui",
     "note": "上屏幕 + 下底座；可承接公告/提示/账本入口"},
    {"id": 17, "name": "海报", "box": (1538, 126, 174, 216), "map": "海报位（装饰）", "kind": "decor",
     "note": "只留位置，不搬文案/美术"},
    {"id": 18, "name": "打字机/纸箱", "box": (1558, 447, 156, 143), "map": "打字机（装饰）", "kind": "decor",
     "note": "右墙下纸箱与打字机"},
    {"id": 19, "name": "收音机", "box": (1738, 495, 172, 115), "map": "收音机（装饰）", "kind": "decor",
     "note": "最右墙面"},
    {"id": 20, "name": "右侧键盘台", "box": (1600, 640, 320, 95), "map": "右延台面/键盘（场景）", "kind": "decor",
     "note": "压在内桌右端；不计入内桌"},
    {"id": 21, "name": "机器/炉子", "box": (1393, 700, 142, 290), "map": "Machine", "kind": "prop",
     "note": "台下方机器"},
    {"id": 22, "name": "睡袋", "box": (1595, 758, 320, 322), "map": "睡袋/夜晚入口", "kind": "prop",
     "note": "右下地面"},
    {"id": 23, "name": "垃圾桶", "box": (386, 714, 144, 286), "map": "Trash", "kind": "ui",
     "note": "左台下方绿色桶"},
    {"id": 24, "name": "桌面绿色小物", "box": (1263, 625, 63, 50), "map": "Bell（服务铃位）", "kind": "prop",
     "note": "参考帧是小物，不要求同形"},
    {"id": 25, "name": "磁带/账本位", "box": (1338, 596, 95, 70), "map": "Ledger（关闭态）", "kind": "prop",
     "note": "参考帧是录音机/磁带，只借位置"},
]

# ---- 颜色 -----------------------------------------------------------------
BG = "#1B1A19"
PANEL = "#252220"
DOOR = "#4B3B34"
DOOR_LINE = "#D9A05B"
FRAME = "#4C3D4D"
FRAME_LINE = "#C9A05E"
GLASS_FILL = "#2B383C"
GLASS_LINE = "#79C4BD"
TABLE_FILL = "#5E6657"
TABLE_LIP = "#858C76"
TABLE_LINE = "#C9B58A"
OUTER_FILL = "#5F574A"
GRID_FILL = "#6A5737"
GRID_LINE = "#D9B56B"
CAB_FILL = "#2C2A28"
CAB_CELL = "#3A3733"
CAB_LINE = "#6D6359"
CAB_BORDER = "#C25A4B"
TEXT = "#F2E8D5"
MUTED = "#B9AE99"
ACCENT = "#E0B36A"
CYAN = "#79C4BD"
PROP_COLOR = "#E58B5A"
DIM = "#8E8472"

FONT = "C:/Windows/Fonts/msyh.ttc"
FONT_B = "C:/Windows/Fonts/msyhbd.ttc"


def f(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, size)


def pct(v, total):
    return f"{v / total * 100:.1f}%"


def draw_grid(d, x, y, cols, rows, cell, gap, fill, line):
    for r in range(rows):
        for c in range(cols):
            x0 = x + c * (cell + gap)
            y0 = y + r * (cell + gap)
            d.rectangle([x0, y0, x0 + cell - 1, y0 + cell - 1], fill=fill, outline=line)


def label(d, xy, lines, size=18, color=TEXT, bold=False, spacing=6):
    x, y = xy
    font = f(size, bold)
    for i, s in enumerate(lines):
        d.text((x, y), s, font=font, fill=color)
        y += size + spacing
    return y


def callout(d, xy, lines, target, color=TEXT, line_color=ACCENT, size=18, bold=False):
    x, y = xy
    y_end = label(d, (x, y), lines, size=size, color=color, bold=bold)
    start = (x + 8, y_end - 4)
    d.line([start, target], fill=line_color, width=2)
    d.ellipse([target[0] - 4, target[1] - 4, target[0] + 4, target[1] + 4], fill=line_color)


def dashed_rect(d, box, color, width=2, dash=10, gap=7):
    x, y, w, h = box
    x1, y1 = x + w - 1, y + h - 1

    def seg(a, b, horizontal, fixed):
        p = a
        while p < b:
            q = min(p + dash, b)
            if horizontal:
                d.line([(p, fixed), (q, fixed)], fill=color, width=width)
            else:
                d.line([(fixed, p), (fixed, q)], fill=color, width=width)
            p += dash + gap

    seg(x, x1, True, y)
    seg(x, x1, True, y1)
    seg(y, y1, False, x)
    seg(y, y1, False, x1)


def tag(d, n, xy, color=ACCENT):
    x, y = xy
    r = 12
    d.ellipse([x - r, y - r, x + r, y + r], fill="#11100F", outline=color, width=2)
    s = str(n)
    font = f(13, True)
    bb = d.textbbox((0, 0), s, font=font)
    d.text((x - (bb[2] - bb[0]) / 2, y - (bb[3] - bb[1]) / 2 - 1), s, font=font, fill=TEXT)


BASE_LEGEND = [
    (1, "门扇（红框）", (8, 20, 102, 1054)),
    (2, "服务窗", (636, 8, 657, 530)),
    (3, "玻璃", (665, 51, 582, 459)),
    (4, "外侧 NPC 桌（长方形）", (640, 392, 640, 128)),
    (5, "外侧格区 18×4=72", (709, 398, 502, 110)),
    (6, "内侧交易桌", (400, 540, 1520, 132)),
    (7, "内侧格区 18×4=72", (709, 540, 502, 110)),
    (8, "矮柜外框", (572, 730, 776, 328)),
    (9, "矮柜格区 24×10=240", (577, 735, 766, 318)),
]


def draw_outer_table(d):
    """外侧 NPC 桌：长方形，从窗洞裁切显示。"""
    gx, gy, gw, gh = GLASS
    ox, oy, ow, oh = OUTER_TABLE
    d.rectangle([gx, oy, gx + gw - 1, min(oy + oh - 1, gy + gh - 1)],
                fill=OUTER_FILL, outline="#B7A57F", width=2)


def build_sketch():
    im = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(im)

    # 背景网格（50px 细线，100px 略亮），帮助直接读比例。
    for x in range(0, W + 1, 50):
        c = "#262421" if x % 100 else "#2D2A26"
        d.line([(x, 0), (x, H)], fill=c, width=1)
    for y in range(0, H + 1, 50):
        c = "#262421" if y % 100 else "#2D2A26"
        d.line([(0, y), (W, y)], fill=c, width=1)
    for x in range(0, W + 1, 100):
        d.text((x + 3, H - 18), str(x), font=f(12), fill=DIM)
    for y in range(0, H + 1, 100):
        d.text((2, y + 2), str(y), font=f(12), fill=DIM)

    # 门：红框门叶（透视四边形）+ 门套右沿参考线
    d.polygon(DOOR_POLY, fill=DOOR)
    d.line(DOOR_POLY + [DOOR_POLY[0]], fill=DOOR_LINE, width=3)
    for yy in range(120, 960, 64):
        d.line([(16, yy), (104, yy - 28)], fill="#5E4A3F", width=1)
    d.line([(DOOR_JAMB_RIGHT, 0), (DOOR_JAMB_RIGHT, 940)], fill=DIM, width=2)
    d.text((DOOR_JAMB_RIGHT + 6, 760), "门套右沿≈168", font=f(14), fill=DIM)
    # 门扇竖排标签
    t = Image.new("RGBA", (260, 40), (0, 0, 0, 0))
    td = ImageDraw.Draw(t)
    td.text((0, 4), "门扇（红框）", font=f(20, True), fill=TEXT)
    t = t.rotate(90, expand=True)
    im.paste(t, (30, 180), t)
    d.text((22, 470), "102×1054", font=f(14), fill=ACCENT)
    d.text((22, 494), "5.3%W", font=f(14), fill=ACCENT)

    # 服务窗外框
    fx, fy, fw, fh = WINDOW_FRAME
    d.rectangle([fx, fy, fx + fw - 1, fy + fh - 1], fill=FRAME, outline=FRAME_LINE, width=3)
    # 窗框铆钉/分段
    for xx in range(fx + 40, fx + fw, 80):
        d.line([(xx, fy + 2), (xx, fy + 12)], fill="#2D2430", width=2)
        d.line([(xx, fy + fh - 12), (xx, fy + fh - 2)], fill="#2D2430", width=2)

    # 玻璃净空
    gx, gy, gw, gh = GLASS
    d.rectangle([gx, gy, gx + gw - 1, gy + gh - 1], fill=GLASS_FILL, outline=GLASS_LINE, width=2)
    # 玻璃上的极简斜反光（结构示意，不描原画）
    for off in (0, 90, 180):
        d.line([(gx + 30 + off, gy + 150), (gx + 150 + off, gy + 40)], fill="#33474B", width=2)

    # 外侧 NPC 桌：后宽前窄的透视梯形（与内侧相反）
    draw_outer_table(d)
    # 外侧格区 18x4
    ogx, ogy, ogc, ogr, ocell, ogap = OUTER_GRID
    draw_grid(d, ogx, ogy, ogc, ogr, ocell, ogap, GRID_FILL, GRID_LINE)

    # 内侧交易桌：透视台面 + 前沿
    d.polygon(INNER_TABLE_POLY, fill=TABLE_FILL)
    d.line(INNER_TABLE_POLY + [INNER_TABLE_POLY[0]], fill=TABLE_LINE, width=2)
    lx, ly, lw, lh = INNER_LIP
    d.rectangle([lx, ly, lx + lw - 1, ly + lh - 1], fill=TABLE_LIP, outline="#6E735F", width=1)
    d.line([(400, 673), (1920, 673)], fill="#2A2622", width=3)
    # 台下暗带（不画成组件，只表达柜子与桌沿之间的地面缝）
    d.rectangle([400, 674, 1920, 724], fill="#1E1C1A")
    # 内侧格区 18x4
    igx, igy, igc, igr, icell, igap = INNER_GRID
    draw_grid(d, igx, igy, igc, igr, icell, igap, GRID_FILL, GRID_LINE)

    # 右侧键盘台：只画虚线轮廓，表示它压在内桌右端
    cx, cy, cw, ch = CONSOLE
    for i in range(cx, cx + cw, 18):
        d.line([(i, cy), (min(i + 9, cx + cw), cy)], fill=DIM, width=2)
        d.line([(i, cy + ch), (min(i + 9, cx + cw), cy + ch)], fill=DIM, width=2)
    for i in range(cy, cy + ch, 18):
        d.line([(cx + cw, i), (cx + cw, min(i + 9, cy + ch))], fill=DIM, width=2)

    # 矮柜外框 + 24x10 格区
    bx, by, bw, bh = CABINET_OUTER
    d.rectangle([bx, by, bx + bw - 1, by + bh - 1], fill=CAB_FILL, outline=CAB_BORDER, width=4)
    bgrx, bgry, bgc, bgr, bcell, bgap = CABINET_GRID
    draw_grid(d, bgrx, bgry, bgc, bgr, bcell, bgap, CAB_CELL, CAB_LINE)

    # 标题
    label(d, (180, 24), ["参考帧像素比例结构 · 1920×1080"], size=28, bold=True)
    label(d, (180, 64), ["结构重绘，不嵌原图；只量比例，不搬美术 / 文案 / 数值"], size=16, color=MUTED)
    d.line([(180, 92), (610, 92)], fill=ACCENT, width=2)

    # 服务窗/玻璃标签
    d.text((fx + 12, fy + 8), "服务窗（含框）636,8  657×530 · 34.2%W×49.1%H", font=f(17, True), fill=TEXT)
    d.text((gx + 12, gy + 8), "玻璃净空 665,51  582×459 · 30.3%W×42.5%H", font=f(16), fill="#D8F2EF")
    d.text((gx + 12, gy + 32), "外侧 NPC 桌（长方形）640,392  640×128", font=f(16), fill="#F1DFC2")
    d.text((gx + 12, gy + 54), "外侧格区 18×4=72 @709,398  502×110（26+2）", font=f(15), fill="#F1DFC2")

    # 门标签（引线到门）
    callout(d, (180, 150), ["门扇（红框门叶，透视）", "8,20  102×1054", "5.3%W × 97.6%H"], (100, 360), size=17, bold=True)
    callout(d, (180, 250), ["门套 / 竖框：右沿≈168", "做组件时门洞宽约 168（8.8%W）", "v5 的 300 宽不要再用"], (160, 540), size=16, color=MUTED, line_color=DIM)

    # 右侧引线：外侧桌/格区/内侧格区
    callout(d, (1320, 210), ["外侧 NPC 桌（长方形）", "640,392  640×128", "33.3%W × 11.9%H", "格区 18×4 叠在桌面"], (1238, 470), size=17, bold=True)
    callout(d, (1320, 330), ["外侧格区 18×4=72", "709,398  502×110", "格距 28（26+2）"], (1208, 452), size=16, color="#F1DFC2")
    callout(d, (1320, 445), ["内侧格区 18×4=72", "709,540  502×110", "格距 28（26+2）"], (1208, 590), size=16, color="#F1DFC2")

    # 内桌标签（放在台下暗带，避免压住格区）
    d.text((1000, 682), "内侧交易桌 400,540  1520×132", font=f(17, True), fill="#F4F0DF")
    d.text((1000, 705), "79.2%W×12.2%H；后左(590,540)→前左(400,650)", font=f(14), fill="#DCE0CE")

    # 矮柜标签（在台下暗带内）
    d.text((590, 688), "矮柜 572,730  776×328 · 40.4%W×30.4%H", font=f(18, True), fill="#F1DFC2")
    d.text((590, 712), "格区 24×10=240 @577,735  766×318（30+2）", font=f(15), fill="#E8D8BC")

    # 右下键盘台说明
    d.text((1600, 760), "右侧键盘台（遮挡）", font=f(17, True), fill="#CFC6B6")
    d.text((1600, 786), "≈1600,640  320×95", font=f(15), fill=MUTED)
    d.text((1600, 808), "不计入内桌测量", font=f(15), fill=MUTED)

    # 左下角说明框
    d.rectangle([190, 900, 555, 1070], fill=PANEL, outline="#4A4238", width=1)
    label(d, (204, 912), [
        "坐标：左上原点，x→右，y→下",
        "桌格距：26+2；矮柜格距：30+2",
        "参考帧：t0545s_5s__营业中.jpg",
        "红框：ref-door-redbox.png（1600×897 折算）",
        "格线参考帧未画，按既有格数反推定位",
    ], size=14, color=MUTED, spacing=4)

    return im


def build_full_sketch():
    """2560x1080：左 1920x1080 为原尺寸结构框，右 640 为编号清单。"""
    FW, LH = 2560, H
    im = Image.new("RGB", (FW, LH), BG)
    d = ImageDraw.Draw(im)

    # 左侧 1920x1080 背景网格
    for x in range(0, W + 1, 50):
        c = "#262421" if x % 100 else "#2D2A26"
        d.line([(x, 0), (x, H)], fill=c, width=1)
    for y in range(0, H + 1, 50):
        c = "#262421" if y % 100 else "#2D2A26"
        d.line([(0, y), (W, y)], fill=c, width=1)
    for x in range(0, W + 1, 100):
        d.text((x + 3, H - 18), str(x), font=f(12), fill=DIM)
    for y in range(0, H + 1, 100):
        d.text((2, y + 2), str(y), font=f(12), fill=DIM)

    # 基础结构
    d.polygon(DOOR_POLY, fill=DOOR)
    d.line(DOOR_POLY + [DOOR_POLY[0]], fill=DOOR_LINE, width=3)
    for yy in range(120, 960, 64):
        d.line([(16, yy), (104, yy - 28)], fill="#5E4A3F", width=1)
    d.line([(DOOR_JAMB_RIGHT, 0), (DOOR_JAMB_RIGHT, 940)], fill=DIM, width=2)

    fx, fy, fw, fh = WINDOW_FRAME
    d.rectangle([fx, fy, fx + fw - 1, fy + fh - 1], fill=FRAME, outline=FRAME_LINE, width=3)
    gx, gy, gw, gh = GLASS
    d.rectangle([gx, gy, gx + gw - 1, gy + gh - 1], fill=GLASS_FILL, outline=GLASS_LINE, width=2)
    for off in (0, 90, 180):
        d.line([(gx + 30 + off, gy + 150), (gx + 150 + off, gy + 40)], fill="#33474B", width=2)

    draw_outer_table(d)
    ogx, ogy, ogc, ogr, ocell, ogap = OUTER_GRID
    draw_grid(d, ogx, ogy, ogc, ogr, ocell, ogap, GRID_FILL, GRID_LINE)

    d.polygon(INNER_TABLE_POLY, fill=TABLE_FILL)
    d.line(INNER_TABLE_POLY + [INNER_TABLE_POLY[0]], fill=TABLE_LINE, width=2)
    lx, ly, lw, lh = INNER_LIP
    d.rectangle([lx, ly, lx + lw - 1, ly + lh - 1], fill=TABLE_LIP, outline="#6E735F", width=1)
    d.line([(400, 673), (1920, 673)], fill="#2A2622", width=3)
    d.rectangle([400, 674, 1920, 724], fill="#1E1C1A")
    igx, igy, igc, igr, icell, igap = INNER_GRID
    draw_grid(d, igx, igy, igc, igr, icell, igap, GRID_FILL, GRID_LINE)

    cx, cy, cw, ch = CONSOLE
    dashed_rect(d, CONSOLE, DIM, width=2, dash=14, gap=9)

    bx, by, bw, bh = CABINET_OUTER
    d.rectangle([bx, by, bx + bw - 1, by + bh - 1], fill=CAB_FILL, outline=CAB_BORDER, width=4)
    bgrx, bgry, bgc, bgr, bcell, bgap = CABINET_GRID
    draw_grid(d, bgrx, bgry, bgc, bgr, bcell, bgap, CAB_CELL, CAB_LINE)

    # 其他 UI / 场景件（半透明叠加，不遮住基础结构）
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    for item in OTHER_UI:
        x, y, w, h = item["box"]
        if item["kind"] == "ui":
            fill, line = (61, 212, 208, 34), CYAN
        elif item["kind"] == "prop":
            fill, line = (229, 139, 90, 30), PROP_COLOR
        else:
            fill, line = (160, 150, 135, 18), DIM
        od.rectangle([x, y, x + w - 1, y + h - 1], fill=fill, outline=line, width=3 if item["kind"] == "ui" else 2)
        if item["kind"] == "decor":
            dashed_rect(od, item["box"], line, width=2, dash=10, gap=7)
    left = Image.alpha_composite(im.crop((0, 0, W, H)).convert("RGBA"), ov).convert("RGB")
    im.paste(left, (0, 0))

    # 编号牌（基础结构）
    base_tags = {
        1: (20, 32), 2: (648, 20), 3: (677, 63), 4: (680, 404), 5: (721, 410),
        6: (412, 552), 7: (721, 552), 8: (552, 742), 9: (589, 747),
    }
    for n, (tx, ty) in base_tags.items():
        tag(d, n, (tx, ty), ACCENT)
    # 编号牌（其他元素）
    for item in OTHER_UI:
        x, y, w, h = item["box"]
        col = CYAN if item["kind"] == "ui" else (PROP_COLOR if item["kind"] == "prop" else "#CFC6B6")
        tag(d, item["id"], (x + 12, y + 12), col)

    # 右侧清单
    d.rectangle([W, 0, FW, H], fill="#211E1C")
    d.line([(W, 0), (W, H)], fill="#4A4238", width=2)
    label(d, (W + 24, 20), ["全界面 UI 元素位置 · 1920×1080"], size=24, bold=True)
    label(d, (W + 24, 56), ["左：原尺寸结构框 1920×1080 ｜ 右：编号清单（总图 2560×1080）"], size=13, color=MUTED)
    # 色标
    ky = 88
    swatches = [("结构", ACCENT), ("可映射 UI", CYAN), ("设备/道具", PROP_COLOR), ("场景装饰", DIM)]
    kx = W + 24
    for label_text, col in swatches:
        d.rectangle([kx, ky + 5, kx + 10, ky + 15], fill=col)
        d.text((kx + 16, ky), label_text, font=f(13), fill=MUTED)
        kx += 16 + len(label_text) * 14 + 22

    # 结构清单
    sy = 126
    label(d, (W + 24, sy), ["结构（实测 / 反推格区）"], size=16, bold=True, color=ACCENT)
    ry = sy + 30
    for n, name, (x, y, w, h) in BASE_LEGEND:
        d.rectangle([W + 24, ry + 6, W + 31, ry + 13], fill=ACCENT)
        d.text((W + 38, ry), f"{n:02d} {name}", font=f(14), fill=TEXT)
        d.text((W + 330, ry), f"{x},{y}  {w}×{h}", font=f(13), fill=MUTED)
        ry += 24

    # 其他 UI 清单
    sy2 = ry + 16
    label(d, (W + 24, sy2), ["其他 UI / 场景件（编号 10–25）"], size=16, bold=True, color=CYAN)
    ry = sy2 + 30
    for item in OTHER_UI:
        x, y, w, h = item["box"]
        col = CYAN if item["kind"] == "ui" else (PROP_COLOR if item["kind"] == "prop" else DIM)
        d.rectangle([W + 24, ry + 6, W + 31, ry + 13], fill=col)
        d.text((W + 38, ry), f"{item['id']:02d} {item['name']}", font=f(14), fill=TEXT)
        d.text((W + 330, ry), f"{x},{y}  {w}×{h}", font=f(13), fill=MUTED)
        ry += 24

    # 底部说明
    ny = max(ry + 18, 852)
    label(d, (W + 24, ny), [
        "格区参考帧未画线：按 18×4 / 24×10 与格距反推",
        "参考帧无：招牌位、对话气泡；保留游戏自留，不硬塞",
        "只学结构，不搬美术 / 文案 / 数值；原图不进包",
    ], size=13, color=MUTED, spacing=4)

    return im


def build_md():
    rows = [
        ("门扇（红框门叶，透视四边形）", DOOR_BBOX, "红框 bbox；顶点 (8,20)-(110,26)-(110,978)-(8,1074)；含左下地面楔形"),
        ("服务窗（含外框）", WINDOW_FRAME, "外框 x 636..1292 / y 8..537"),
        ("玻璃（窗洞净空）", GLASS, "内净空 x 665..1246 / y 51..509；底框/窗台 510..538"),
        ("外侧 NPC 桌（顾客侧，长方形，窗后）", OUTER_TABLE, "长方形 640×128 @ (640,392)；窗洞内可见 x 665..1247 / y 392..509"),
        ("外侧 NPC 格区", (709, 398, 502, 110), "18 列 × 4 行 = 72 格；格距 28（26+2）；参考帧未画格线"),
        ("内侧交易桌（bbox）", INNER_TABLE, "透视台面后左 (590,540)→前左 (400,650)；前沿 650..672；右端出画到 1920"),
        ("内侧交易格区", (709, 540, 502, 110), "18 列 × 4 行 = 72 格；格距 28（26+2）；参考帧未画格线"),
        ("矮柜外框", CABINET_OUTER, "外框 x 572..1347 / y 730..1057；边框约 4px"),
        ("矮柜格区", (577, 735, 766, 318), "24 列 × 10 行 = 240 格；格距 32（30+2）"),
    ]
    lines = []
    lines.append("# 主界面 v6 · 参考帧像素测量表（待确认）")
    lines.append("")
    lines.append("> 测量对象：`竞品分析/深空当铺/参考素材/90-界面与操作流/t0545s_5s__营业中.jpg`（1920×1080）。")
    lines.append("> 红框辅助：`_linkcheck/ref-door-redbox.png`（1600×897；x×1.2、y×1080/897 折算到 1920×1080）。")
    lines.append("> 坐标约定：左上角原点，x 向右、y 向下；`x/y` 为包围盒左上角，`w/h` 为像素尺寸。")
    lines.append("> 本表只记结构比例，不搬美术 / 文案 / 数值；参考图不进游戏、不进比赛提交包。")
    lines.append("")
    lines.append("| 元素 | x | y | w | h | x% | y% | w% | h% | 格数 / 说明 |")
    lines.append("|---|---:|---:|---:|---:|---:|---:|---:|---:|---|")
    for name, (x, y, w, h), note in rows:
        lines.append(
            f"| {name} | {x} | {y} | {w} | {h} | {pct(x, W)} | {pct(y, H)} | {pct(w, W)} | {pct(h, H)} | {note} |"
        )
    lines.append("")
    lines.append("## 其他 UI / 场景件位置（编号 10–25）")
    lines.append("")
    lines.append("> 与上表同一帧、同一坐标系量取；`可映射 UI` 是能对应到我们组件的，`设备/道具` 是桌面或地面物件，`场景装饰` 只留位置不搬内容。")
    lines.append("")
    lines.append("| # | 元素 | 对应我方组件 | 类别 | x | y | w | h | w%×h% | 备注 |")
    lines.append("|---:|---|---|---|---:|---:|---:|---:|---:|---|")
    kind_cn = {"ui": "可映射 UI", "prop": "设备/道具", "decor": "场景装饰"}
    for item in OTHER_UI:
        x, y, w, h = item["box"]
        lines.append(
            f"| {item['id']} | {item['name']} | {item['map']} | {kind_cn[item['kind']]} | "
            f"{x} | {y} | {w} | {h} | {pct(w, W)}×{pct(h, H)} | {item['note']} |"
        )
    lines.append("")
    lines.append("## 关键比例结论")
    lines.append("")
    lines.append("- **门**：红框门叶 bbox 只有 **102×1054（5.3%W×97.6%H）**；含门套竖框到 x≈168 也只有 **8.8%W**。v5 的 300 宽（15.6%W）明显过宽。")
    lines.append("- **服务窗**：含框 **657×530（34.2%W×49.1%H）**；玻璃净空 **582×459（30.3%W×42.5%H）**。")
    lines.append("- **外侧 NPC 桌**：**长方形**，**640×128**，x=640..1280（33.3%W），y=392..520；窗洞内可见 x 665..1247 / y 392..509。")
    lines.append("- **内侧交易桌**：bbox **1520×132（79.2%W×12.2%H）**，x=400..1920（右端出画）；台面后缘 y=540，前沿 y=650，前沿厚 23。")
    lines.append("- **两桌格区**：各 **18×4=72 格**，各 502×110，格距 28（26+2）；外侧 @ (709,398)，内侧 @ (709,540)。")
    lines.append("- **矮柜**：外框 **776×328（40.4%W×30.4%H）**；格区 **24×10=240 格**，766×318，格距 32（30+2），@ (577,735)。")
    lines.append("- **左上信息组**：状态卡 **220×138 @ (365,52)**；金币显示 **121×56 @ (235,135)**；展示柜 **266×218 @ (235,235)**。")
    lines.append("- **右侧信息组**：绿按钮 **65×65 @ (1322,245)**；数显 3 **88×86 @ (1395,226)**；信息终端 **175×215 @ (1315,362)**。")
    lines.append("- **下方**：垃圾桶 **144×286 @ (386,714)**；机器 **142×290 @ (1393,700)**；睡袋 **320×322 @ (1595,758)**。")
    lines.append("")
    lines.append("## 测量口径与注意")
    lines.append("")
    lines.append("1. **门是窄条，不是整块左屏**。红框在 1600×897 工作副本上量得 x 6..92、y 17..892，折算后 bbox 为 (8,20,102,1054)。红框是手绘标注，左下包含地面楔形，底边是斜的（左 y≈1074、右 y≈978）；门套竖框右沿实测约 x=168。")
    lines.append("2. **服务窗与玻璃分开量**：外框含木/金属框，玻璃按窗洞净空计。窗台/底框 510..538 不计入玻璃。")
    lines.append("3. **外侧桌与格区**：外侧桌在玻璃后，桌面按**长方形** 640×128 处理；18×4 格区是叠在桌面上的规则 2D 格带，参考帧本身不画格线，坐标按既有格数、格距 28 与窗洞中心反推。")
    lines.append("4. **内侧桌**：后窄前宽，后左 (590,540)、前左 (400,650)；右端延伸到屏幕外 1920。右侧键盘台 (≈1600,640,320×95) 是压在内桌右端的独立前景件，不计入内桌。")
    lines.append("5. **矮柜**：外框 572..1347 × 730..1057；格区 577..1342 × 735..1052，正好 24×32−2=766、10×32−2=318，四周留 5px。")
    lines.append("6. **其他元素**：状态卡/金币/展示柜在左上；绿按钮、数显、信息终端在窗右；垃圾桶在左台下方；机器、睡袋在右下。信息终端是参考帧的“Useful Info”屏，我方暂无完全对应组件，先标为待定。")
    lines.append("7. **游戏自留位**：招牌位、对话气泡在参考帧没有对应物，暂不硬塞进测量表；等确认全界面后单独定。")
    lines.append("8. **和 v5 的尺寸冲突**：展示柜参考 bbox 为 266×218（比 v5 更窄更高）；若保留 10×6、26+2，格区需 278×166，宽度放不进 266，需在“缩格 / 缩列 / 改框宽”里拍板。状态卡 220×138、金币 121×56、Repute 绿钮 65×65 + 数显 88×86、Trash 144×286 也都会牵动 v5 的组件固有尺寸。")
    lines.append("")
    lines.append("## 结构草图")
    lines.append("")
    lines.append("![主界面 v6 像素比例结构草图](06-像素比例结构草图.png)")
    lines.append("")
    lines.append("全界面总图（左 1920×1080 原尺寸结构框，右侧 640 为编号清单；总图 2560×1080）：")
    lines.append("")
    lines.append("![主界面 v6 全界面 UI 元素位置](07-全界面元素位置.png)")
    lines.append("")
    lines.append("> 生成脚本：`策划/主界面组件草图/measure_v6.py`（只画结构几何，不读取/嵌入参考图）。")
    lines.append("> 待确认后才修改 `Tools/render-component-sketch.py`；当前未改渲染脚本、未改游戏代码。")
    lines.append("")
    return "\n".join(lines)


if __name__ == "__main__":
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    png = OUT_DIR / "06-像素比例结构草图.png"
    full_png = OUT_DIR / "07-全界面元素位置.png"
    md = OUT_DIR / "06-像素测量表.md"
    build_sketch().save(png)
    build_full_sketch().save(full_png)
    md.write_text(build_md(), encoding="utf-8")
    print(png)
    print(full_png)
    print(md)
