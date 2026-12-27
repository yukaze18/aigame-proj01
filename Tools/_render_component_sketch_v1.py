#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
主界面组件化草图生成器（A 案：每个组件自带一块纯色背景，后续按 ui_theme 的
<bgKey>_sprite 换图）。

只读：
  GameProj/Assets/Resources/Data/ui_layout.json   （矩形 / 格数 / 中文名）
  GameProj/Assets/Resources/Data/ui_theme.json    （现有色键）
输出到：
  策划/主界面组件草图/
      01-主界面组件总图.png
      02-柜台特写.png
      03-物品栏特写.png
      04-交互窗口特写.png
      README.md
不修改游戏工程、不读写 xlsx、不调用 Unity。

用法：
  python Tools/render-component-sketch.py
"""
from pathlib import Path
import json
import math

from PIL import Image, ImageDraw, ImageFont, ImageColor

ROOT = Path(__file__).resolve().parent.parent
DATA_DIR = ROOT / "GameProj" / "Assets" / "Resources" / "Data"
OUT_DIR = ROOT / "策划" / "主界面组件草图"

STAGE_W, STAGE_H = 1920, 1080
FOOTER_H = 72
CANVAS_H = STAGE_H + FOOTER_H

# ---------------------------------------------------------------- 基础样式
PAGE_BG = (25, 24, 20)
TEXT = (242, 234, 214)
MUTED = (176, 166, 150)
DIM = (124, 116, 104)
GOLD = (211, 174, 101)
INK = (46, 42, 36)
TAG_BG = (20, 19, 16)
CYAN = (118, 196, 188)
LINE = (64, 60, 51)
CARD_BG = (33, 32, 28)
CARD_LINE = (61, 57, 48)

FONT_REGULAR = [
    r"C:\Windows\Fonts\msyh.ttc",
    r"C:\Windows\Fonts\simhei.ttf",
    r"C:\Windows\Fonts\simsun.ttc",
]
FONT_BOLD = [
    r"C:\Windows\Fonts\msyhbd.ttc",
    r"C:\Windows\Fonts\simhei.ttf",
    r"C:\Windows\Fonts\msyh.ttc",
]
FONT_MONO = [
    r"C:\Windows\Fonts\consola.ttf",
    r"C:\Windows\Fonts\msyh.ttc",
]
_FONTS = {}


def _font(size, bold=False, mono=False):
    key = (size, bold, mono)
    if key in _FONTS:
        return _FONTS[key]
    paths = FONT_MONO if mono else (FONT_BOLD if bold else FONT_REGULAR)
    path = next((p for p in paths if Path(p).exists()), None)
    if path is None:
        raise RuntimeError("找不到可用的中文/西文字体文件")
    try:
        f = ImageFont.truetype(path, size, index=0)
    except OSError:
        f = ImageFont.load_default()
    _FONTS[key] = f
    return f


def rgb(value, fallback=(128, 128, 128)):
    if not value:
        return fallback
    try:
        return ImageColor.getrgb(value.strip())
    except ValueError:
        return fallback


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


# ---------------------------------------------------------------- 读表
def _load(name):
    return json.loads((DATA_DIR / name).read_text(encoding="utf-8"))


THEME_ROWS = _load("ui_theme.json")["rows"]
THEME = {r["key"]: (r.get("value") or "").strip() for r in THEME_ROWS}
LAYOUT_ROWS = _load("ui_layout.json")["rows"]
LAYOUT = {r["key"]: r for r in LAYOUT_ROWS}


def theme_value(key, default_hex):
    v = THEME.get(key) or ""
    if v.startswith("#"):
        return v
    return default_hex


# 新增的色键（本轮草图先给建议值；真正进游戏时再写进 ui_theme.xlsx）
NEW_COLORS = {
    "zone_display_bg": "#4F6358",
    "zone_signboard_bg": "#5A4C3C",
    "zone_npc_bg": "#6E5C44",
    "zone_counter_bg": "#806951",
    "zone_floor_bg": "#465649",
    "counter_bg": "#6F6655",
    "counter_edge_bg": "#4B4237",
    "counter_leg_bg": "#3A332B",
    "inventory_cabinet_bg": "#5A4E3E",
    "inventory_cabinet_top_bg": "#6B5D4A",
    "inventory_panel_bg": "#2F342E",
    "npc_table_bg": "#5C4F3F",
    "door_bg": "#483D33",
    "door_frame_bg": "#6A5844",
    "door_inner_bg": "#28251F",
}

# 组件清单：(组件, 层, 用途, 色键, 缺省色, 是否新键, 换图键说明)
COMPONENTS = [
    ("BackdropView", "L0", "整屏场景底板＋地面", "stage_bg", "#2A3129", False, "stage_bg_sprite（已有）"),
    ("ServiceWindowView", "L1", "服务窗背景", "window_bg", "#2E3B36", False, "window_bg_sprite（新）"),
    ("NpcTableView", "L1", "窗口内侧 NPC 物品桌（18×4）", "npc_table_bg", "#5C4F3F", True, "npc_table_bg_sprite（新）"),
    ("DoorView", "L1", "左墙门内景（挂提灯=夜晚入口）", "door_bg", "#483D33", True, "door_bg_sprite（新）"),
    ("StatCardView", "L1", "状态卡＝挂历", "card_bg", "#E6DCC3", False, "card_bg_sprite（新）"),
    ("ReputeView", "L1", "左缘声望牌", "repute_bg", "#3C342D", False, "repute_bg_sprite（新）"),
    ("ZoneView.display", "L2", "展示柜格区", "zone_display_bg", "#4F6358", True, "zone_display_bg_sprite（新）"),
    ("ZoneView.signboard", "L2", "窗口内左上悬挂招牌位", "zone_signboard_bg", "#5A4C3C", True, "zone_signboard_bg_sprite（新）"),
    ("CounterView", "L2", "透视桌面（含前沿与桌腿）", "counter_bg", "#6F6655", True, "counter_bg_sprite（新）"),
    ("InventoryCabinetView", "L2", "独立矮柜（竖立地面）", "inventory_cabinet_bg", "#5A4E3E", True, "inventory_cabinet_bg_sprite（新）"),
    ("TradePanelView", "L3", "交易账本（主界面默认关闭）", "panel_bg", "#E9DCC2", False, "panel_bg_sprite（已有空键）"),
]

P = {
    "backdrop": rgb(theme_value("stage_bg", "#2A3129")),
    "desk": rgb(theme_value("desk_bg", "#3B4A44")),
    "window": rgb(theme_value("window_bg", "#2E3B36")),
    "portrait": rgb(theme_value("portrait_bg", "#6E7A66")),
    "bubble": rgb(theme_value("bubble_bg", "#2A2A24")),
    "panel": rgb(theme_value("panel_bg", "#E9DCC2")),
    "panel_fg": rgb(theme_value("panel_fg", "#2E2A24")),
    "list": rgb(theme_value("list_bg", "#DED1B4")),
    "card": rgb(theme_value("card_bg", "#E6DCC3")),
    "card_fg": rgb(theme_value("card_fg", "#2E2A24")),
    "repute": rgb(theme_value("repute_bg", "#3C342D")),
    "mode_bar": rgb(theme_value("mode_bar_bg", "#3F3B33")),
    "mode_bar_fg": rgb(theme_value("mode_bar_fg", "#F2EAD6")),
    "btn": rgb(theme_value("btn_bg", "#3F3B33")),
    "btn_fg": rgb(theme_value("btn_fg", "#F2EAD6")),
    "slot": rgb(theme_value("slot_bg", "#2B322C")),
    "slot_line": rgb(theme_value("slot_line", "#3E4740")),
    "menu": rgb(theme_value("menu_bg", "#26241F")),
    "btn_open": rgb(theme_value("btn_open_bg", "#6F9A5E")),
    "btn_close": rgb(theme_value("btn_close_bg", "#9C4A42")),
    "item_material": rgb(theme_value("item_bg_material", "#8C7A4B")),
    "item_product": rgb(theme_value("item_bg_product", "#5F8F72")),
    "item_treasure": rgb(theme_value("item_bg_treasure", "#B08A3E")),
    "item_tool": rgb(theme_value("item_bg_tool", "#7A8AA0")),
    "item_bag": rgb(theme_value("item_bg_bag", "#8A6E8F")),
    "item_storage": rgb(theme_value("item_bg_storage", "#6E7F8F")),
    "item_bg": rgb(theme_value("item_bg", "#7C8C6A")),
}
for k, v in NEW_COLORS.items():
    P[k] = rgb(theme_value(k, v))
    if k.endswith("_bg"):
        P[k[:-3]] = P[k]
# 道具暂留 PNG，这里只用代表色画占位块
PROP = {
    "sign": (138, 117, 84),
    "plaque": (106, 91, 71),
    "bell": (201, 165, 78),
    "ledger": (90, 65, 48),
    "bedroll": (111, 122, 134),
    "lantern": (181, 140, 58),
    "trash": (124, 102, 80),
}


# ---------------------------------------------------------------- 坐标辅助
def lrect(key):
    r = LAYOUT[key]
    return int(r["x"]), int(r["y"]), int(r["w"]), int(r["h"])


def R(x, y, w, h):
    return [x, y, x + w, y + h]


# ---------------------------------------------------------------- 绘制辅助
def box(d, x, y, w, h, fill, outline=None, radius=8, width=1, border=None):
    if w <= 0 or h <= 0:
        return
    if outline is None:
        outline = border
    if outline:
        d.rounded_rectangle(R(x, y, w, h), radius=radius, fill=fill, outline=outline, width=width)
    else:
        d.rounded_rectangle(R(x, y, w, h), radius=radius, fill=fill)


def text(d, x, y, s, size=16, color=TEXT, bold=False, anchor="la", mono=False):
    d.text((x, y), s, font=_font(int(round(size)), bold, mono), fill=color, anchor=anchor)


def text_width(d, s, size, bold=False, mono=False):
    return d.textlength(s, font=_font(int(round(size)), bold, mono))


def pill(d, x, y, lines, bg=TAG_BG, border=None, pad_x=9, pad_y=6, gap=3, align="left", mono=False):
    """黑底小标签。lines: [(文字, 字号, 是否粗体, 颜色)] 或 [(文字, 字号)] 或 [str]。返回 (x0,y0,x1,y1)。"""
    norm = []
    for ln in lines:
        if isinstance(ln, str):
            norm.append((ln, 14, False, TEXT))
        elif len(ln) == 2:
            norm.append((ln[0], ln[1], False, TEXT))
        elif len(ln) == 3:
            norm.append((ln[0], ln[1], ln[2], TEXT))
        else:
            norm.append(tuple(ln))
    widths = [text_width(d, s, sz, b, mono) for s, sz, b, _ in norm]
    w = max(widths) + pad_x * 2
    heights = [int(round(sz * 1.35)) for _, sz, _, _ in norm]
    h = sum(heights) + gap * (len(norm) - 1) + pad_y * 2
    x0 = round(x - w / 2) if align == "center" else (round(x - w) if align == "right" else int(x))
    y0 = int(y)
    if border:
        d.rounded_rectangle(R(x0, y0, w, h), radius=6, fill=bg, outline=border, width=1)
    else:
        d.rounded_rectangle(R(x0, y0, w, h), radius=6, fill=bg)
    yy = y0 + pad_y
    for (s, sz, b, col), lh in zip(norm, heights):
        text(d, x0 + pad_x, yy, s, sz, col, b, anchor="la", mono=mono)
        yy += lh + gap
    return x0, y0, x0 + int(round(w)), y0 + int(round(h))


def grid(d, x, y, cols, rows, bg, scale=1.0, cell_fill=None, cell_line=None):
    """按全游戏统一的 26px / gap 2 画格子（随 scale 缩放），坐标左上角。"""
    cell = 26.0 * scale
    gap = 2.0 * scale
    fill = cell_fill or mix(bg, (21, 23, 20), 0.52)
    line = cell_line or mix(bg, (232, 222, 202), 0.28)
    rad = max(1, int(round(3 * scale)))
    for rr in range(rows):
        for cc in range(cols):
            x0 = x + cc * (cell + gap)
            y0 = y + rr * (cell + gap)
            d.rounded_rectangle(R(x0, y0, cell - 1, cell - 1), radius=rad, fill=fill, outline=line, width=1)
    return cols * cell + (cols - 1) * gap, rows * cell + (rows - 1) * gap


def dashed_line(d, x0, y0, x1, y1, color, width=2, dash=9, gap=6):
    dx, dy = x1 - x0, y1 - y0
    length = max(1.0, math.hypot(dx, dy))
    ux, uy = dx / length, dy / length
    pos = 0.0
    while pos < length:
        end = min(pos + dash, length)
        d.line(
            [(x0 + ux * pos, y0 + uy * pos), (x0 + ux * end, y0 + uy * end)],
            fill=color,
            width=width,
        )
        pos += dash + gap


def dashed_rect(d, x0, y0, x1, y1, color, width=2):
    dashed_line(d, x0, y0, x1, y0, color, width)
    dashed_line(d, x1, y0, x1, y1, color, width)
    dashed_line(d, x1, y1, x0, y1, color, width)
    dashed_line(d, x0, y1, x0, y0, color, width)


def new_canvas():
    return Image.new("RGB", (STAGE_W, CANVAS_H), PAGE_BG)


def footer(im, title, legend, right=""):
    d = ImageDraw.Draw(im)
    y = STAGE_H
    d.rectangle(R(0, y, STAGE_W, FOOTER_H), fill=(15, 14, 12))
    d.line([(0, y), (STAGE_W, y)], fill=LINE, width=2)
    text(d, 28, y + 9, title, 20, TEXT, bold=True)
    text(d, 28, y + 40, legend, 13, MUTED)
    if right:
        text(d, STAGE_W - 28, y + 42, right, 12, DIM, anchor="ra")


def detail_header(d, title, sub):
    text(d, 40, 14, title, 27, TEXT, bold=True)
    text(d, 40, 56, sub, 14, MUTED)
    text(d, STAGE_W - 40, 24, "A 案 · 组件自带纯色背景占位", 15, GOLD, anchor="ra")
    d.line([(40, 86), (STAGE_W - 40, 86)], fill=LINE, width=2)


def card(d, x, y, w, h, title=None, lines=None, size=14, lh=26, pad=16,
         title_size=16, bg=CARD_BG, border=CARD_LINE, body=TEXT, title_color=GOLD, radius=8):
    box(d, x, y, w, h, bg, border, radius, 1)
    yy = y + pad
    if title:
        text(d, x + pad, yy, title, title_size, title_color, bold=True)
        yy += int(round(title_size * 1.5)) + 6
    for ln in (lines or []):
        text(d, x + pad, yy, ln, size, body)
        yy += lh
    return yy


def prop_block(d, x, y, w, h, fill, lines, dashed=False, radius=8, border=None):
    box(d, x, y, w, h, fill, border or mix(fill, TEXT, 0.28), radius, 1)
    if dashed:
        dashed_rect(d, x, y, x + w, y + h, CYAN, 2)
    norm = []
    for ln in lines:
        if isinstance(ln, str):
            norm.append((ln, 13, True, TEXT))
        else:
            norm.append(tuple(ln))
    heights = [int(round(sz * 1.35)) for _, sz, _, _ in norm]
    total = sum(heights) + 2 * (len(norm) - 1)
    yy = y + (h - total) / 2
    for (s, sz, b, col), hh in zip(norm, heights):
        text(d, x + w / 2, yy + hh / 2, s, sz, col, b, anchor="mm")
        yy += hh + 2


# ---------------------------------------------------------------- 大组件绘制函数
def draw_trade_panel(d, x, y, s=1.0):
    w, h = 600 * s, 764 * s

    def fs(v):
        return max(9, int(round(v * s)))

    def tn(v):
        return v * s

    box(d, x, y, w, h, P["panel"], border=mix(P["panel"], INK, 0.38), radius=10, width=2)

    # 右上 ✕
    box(d, x + tn(554), y + tn(8), tn(34), tn(34), P["mode_bar"], radius=5)
    text(d, x + tn(571), y + tn(25), "×", fs(18), P["mode_bar_fg"], bold=True, anchor="mm")

    # 名称
    text(d, x + tn(300), y + tn(29), "客人名 / 柜台空闲", fs(16), P["panel_fg"], bold=True, anchor="mm")

    # 模式条
    box(d, x + tn(22), y + tn(48), tn(556), tn(34), P["mode_bar"], radius=4)
    text(d, x + tn(300), y + tn(65), "模式条：你买 / 顾客买 / 不卖", fs(13), P["mode_bar_fg"], anchor="mm")

    # 想要 / 不要 两行
    box(d, x + tn(22), y + tn(84), tn(556), tn(24), mix(P["panel"], INK, 0.10), radius=3)
    text(d, x + tn(30), y + tn(96), "想要：醒神药水 · 长靴", fs(12), P["panel_fg"], anchor="lm")
    box(d, x + tn(22), y + tn(110), tn(556), tn(24), mix(P["panel"], INK, 0.16), radius=3)
    text(d, x + tn(30), y + tn(122), "不要：……（客人不收，标灰）", fs(12), mix(INK, P["panel"], 0.40), anchor="lm")

    # 清单区
    lx, ly, lw, lh = x + tn(22), y + tn(140), tn(556), tn(328)
    box(d, lx, ly, lw, lh, P["list"], border=mix(P["list"], INK, 0.34), radius=5)
    text(d, lx + tn(10), ly + tn(8), "清单区 556×328（超过就裁剪 / 可滚动）", fs(11), mix(INK, P["list"], 0.28))
    rows = ["醒神药水        120 μ", "长靴             80 μ", "银锭             90 μ", "药草             30 μ"]
    for i, srow in enumerate(rows):
        ry = ly + tn(46 + i * 58)
        box(d, lx + tn(10), ry, lw - tn(20), tn(42), mix(P["list"], (255, 255, 255), 0.26),
            border=mix(P["list"], INK, 0.18), radius=4)
        text(d, lx + tn(20), ry + tn(21), srow, fs(12), P["panel_fg"], anchor="lm")

    # 合计区
    text(d, x + tn(22), y + tn(495), "你的资金", fs(13), P["panel_fg"], anchor="lm")
    text(d, x + tn(578), y + tn(495), "1,000 μ", fs(13), P["panel_fg"], anchor="rm")
    text(d, x + tn(22), y + tn(529), "总计", fs(13), P["panel_fg"], anchor="lm")
    text(d, x + tn(578), y + tn(529), "1,000 μ", fs(13), P["panel_fg"], anchor="rm")
    text(d, x + tn(22), y + tn(564), "折算提示：未超出预算", fs(12), mix(INK, P["panel"], 0.35), anchor="lm")

    # 主按钮
    box(d, x + tn(22), y + tn(700), tn(556), tn(48), P["btn"], radius=6)
    text(d, x + tn(300), y + tn(724), "主按钮：购买 N 物品 / 出售 N 物品", fs(14), P["btn_fg"], bold=True, anchor="mm")


def draw_container_window(d, x, y, s, title):
    w, h = 246 * s, 276 * s
    frame = (58, 50, 40)
    box(d, x, y, w, h, frame, border=mix(frame, TEXT, 0.32), radius=max(4, int(9 * s)), width=2)
    box(d, x + 1, y + 1, w - 2, 41 * s, mix(frame, INK, 0.35), radius=max(3, int(7 * s)))
    text(d, x + w / 2, y + 21 * s, title, max(7, int(12 * s)), P["btn_fg"], bold=True, anchor="mm")
    grid(d, x + 12 * s, y + 42 * s, 8, 8, frame, scale=s)
    # 一个小红点/标题装饰，说明标题栏是独立内容
    d.ellipse(R(x + w - 18 * s, y + 18 * s, 5 * s, 5 * s), fill=mix(frame, (200, 80, 70), 0.7))


def draw_day_dialog(d, x, y, s=0.46):
    # 源矩形 day_dialog 250,44 1420×966；内部用其局部坐标 × s
    w, h = 1420 * s, 966 * s
    box(d, x, y, w, h, P["panel"], border=mix(P["panel"], INK, 0.38), radius=10, width=2)
    text(d, x + 28 * s, y + 26 * s, "日程 / 状态", max(9, int(18 * s)), P["panel_fg"], bold=True)
    box(d, x + 1360 * s, y + 20 * s, 34 * s, 34 * s, P["mode_bar"], radius=4)
    text(d, x + 1377 * s, y + 37 * s, "×", max(8, int(15 * s)), P["mode_bar_fg"], anchor="mm")
    tabs = [("日历", 386), ("夜间", 610), ("状态", 834)]
    for i, (name, tx) in enumerate(tabs):
        fill = mix(P["panel"], INK, 0.68 if i == 0 else 0.30)
        col = P["mode_bar_fg"] if i == 0 else P["panel_fg"]
        box(d, x + tx * s, y + 106 * s, 200 * s, 44 * s, fill, radius=5)
        text(d, x + (tx + 100) * s, y + 128 * s, name, max(7, int(12 * s)), col, anchor="mm")
    # 14 个日期格：7×2
    gx, gy, gw, gh = x + 166 * s, y + 192 * s, 1088 * s, 480 * s
    cw = (gw - 6 * 14 * s) / 7
    ch = (gh - 1 * 14 * s) / 2
    for r in range(2):
        for c in range(7):
            cx = gx + c * (cw + 14 * s)
            cy = gy + r * (ch + 14 * s)
            box(d, cx, cy, cw, ch, mix(P["panel"], (255, 255, 255), 0.35), border=mix(P["panel"], INK, 0.25), radius=4)
            text(d, cx + 8 * s, cy + 10 * s, f"D{c + r * 7 + 1}", max(6, int(10 * s)), mix(INK, P["panel"], 0.35))
    box(d, x + 166 * s, y + 700 * s, 1088 * s, 66 * s, mix(P["panel"], INK, 0.12), radius=5)
    text(d, x + 432 * s, y + 733 * s, "底部提示 / 页签内容区（文字 overlay）", max(7, int(11 * s)), P["panel_fg"], anchor="mm")


def draw_title_mini(d, x, y, s):
    w, h = 680 * s, 800 * s
    box(d, x, y, w, h, P["mode_bar"], border=mix(P["mode_bar"], TEXT, 0.35), radius=max(4, int(10 * s)), width=2)
    box(d, x + 40 * s, y + 72 * s, w - 80 * s, 72 * s, mix(P["mode_bar"], INK, 0.35), radius=4)
    text(d, x + w / 2, y + 108 * s, "店名", max(8, int(16 * s)), TEXT, bold=True, anchor="mm")
    for i, lab in enumerate(["继续", "新游戏", "读取", "退出"]):
        by = y + (250 + i * 85) * s
        box(d, x + 130 * s, by, 420 * s, 64 * s, mix(P["mode_bar"], TEXT, 0.14 if i else 0.25),
            border=mix(P["mode_bar"], TEXT, 0.25), radius=4)
        text(d, x + 340 * s, by + 32 * s, lab, max(7, int(12 * s)), TEXT, anchor="mm")


def draw_confirm_mini(d, x, y, s):
    w, h = 600 * s, 260 * s
    box(d, x, y, w, h, P["panel"], border=mix(P["panel"], INK, 0.38), radius=max(3, int(8 * s)), width=2)
    text(d, x + w / 2, y + 55 * s, "确认 / 提示", max(7, int(13 * s)), P["panel_fg"], bold=True, anchor="mm")
    text(d, x + w / 2, y + 105 * s, "正文文字", max(6, int(10 * s)), mix(INK, P["panel"], 0.25), anchor="mm")
    for i, (lab, bx) in enumerate([("确认", 100), ("取消", 320)]):
        box(d, x + bx * s, y + 170 * s, 180 * s, 54 * s, P["mode_bar"] if i == 0 else mix(P["panel"], INK, 0.25), radius=4)
        text(d, x + (bx + 90) * s, y + 197 * s, lab, max(6, int(11 * s)),
             P["mode_bar_fg"] if i == 0 else P["panel_fg"], anchor="mm")


def draw_machine_mini(d, x, y, s):
    # 机械窗在 ui_layout 没有独立行（代码摆位），这里是示意结构，不是坐标源
    w, h = 276 * s, 276 * s
    box(d, x, y, w, h, P["panel"], border=mix(P["panel"], INK, 0.38), radius=max(4, int(9 * s)), width=2)
    box(d, x + 12 * s, y + 8 * s, w - 24 * s, 30 * s, P["mode_bar"], radius=4)
    text(d, x + w / 2, y + 23 * s, "机械窗（示意）", max(7, int(12 * s)), P["mode_bar_fg"], bold=True, anchor="mm")
    labels = ["原料 / 液体", "容器区", "产出区", "制作按钮"]
    for i, lab in enumerate(labels):
        by = y + (48 + i * 52) * s
        box(d, x + 16 * s, by, w - 32 * s, 42 * s, mix(P["panel"], INK, 0.16 if i < 3 else 0.62), radius=4)
        text(d, x + w / 2, by + 21 * s, lab, max(6, int(10 * s)),
             P["panel_fg"] if i < 3 else P["mode_bar_fg"], anchor="mm")


# ---------------------------------------------------------------- 01 主界面总图
def sheet_overview():
    im = new_canvas()
    d = ImageDraw.Draw(im)

    # L0 场景底板（整屏）
    d.rounded_rectangle(R(0, 0, STAGE_W, STAGE_H), radius=0, fill=P["backdrop"])

    # L1 台面布景（在底板之上、格区之下）
    desk = lrect("desk")
    box(d, desk[0], desk[1], desk[2], desk[3], P["desk"],
        border=mix(P["desk"], TEXT, 0.24), radius=12)

    # 展示柜 / 招牌位（自带底板的格区）
    for key, cols, rows in [("signboard", 4, 2), ("display", 10, 6)]:
        x, y, w, h = lrect(key)
        bg = P["zone_" + ("signboard" if key == "signboard" else "display")]
        box(d, x, y, w, h, bg, border=mix(bg, TEXT, 0.32), radius=8)
        grid(d, x, y, cols, rows, bg)

    # NPC / 交易柜台（自带木托盘底板的格区）
    for key in ("npc", "counter"):
        x, y, w, h = lrect(key)
        bg = P["zone_" + key]
        box(d, x, y, w, h, bg, border=mix(bg, TEXT, 0.32), radius=8)
        grid(d, x, y, 18, 4, bg)

    # L1 服务窗（window_bg），内嵌立绘位与小气泡
    wx, wy, ww, wh = lrect("window")
    box(d, wx, wy, ww, wh, P["window"], border=mix(P["window"], TEXT, 0.30), radius=10)
    px, py, pw, ph = lrect("portrait")
    box(d, px, py, pw, ph, P["portrait"], border=mix(P["portrait"], TEXT, 0.28), radius=6)
    # 立绘占位剪影
    cx = px + pw / 2
    head_r = 70
    d.ellipse(R(cx - head_r, py + 40, head_r * 2, head_r * 2), fill=mix(P["portrait"], INK, 0.45))
    d.rounded_rectangle(R(cx - 190, py + 170, 380, 300), radius=100, fill=mix(P["portrait"], INK, 0.45))
    text(d, px + pw - 14, py + 12, "立绘位 640×470（portrait_bg）", 13, P["btn_fg"], bold=True, anchor="ra")
    text(d, cx, py + 400, "placeholder silhouette", 11, mix(TEXT, P["portrait"], 0.35), anchor="mm")
    bx, by, bw, bh = lrect("bubble")
    box(d, bx, by, bw, bh, P["bubble"], border=mix(P["bubble"], TEXT, 0.30), radius=8)
    text(d, bx + bw / 2, by + 38, "「对话气泡 540×110」", 15, TEXT, bold=True, anchor="mm")
    text(d, bx + bw / 2, by + 72, "点窗口 / 立绘推进对话 · 文字全部 overlay", 11, MUTED, anchor="mm")
    pill(d, wx + 8, wy + 6, [("ServiceWindowView · window_bg #2E3B36", 11.5, True, TEXT)])

    # 状态卡（挂历：纸面纯色 + 三行文本 + 日期热区）
    sx, sy, sw, sh = lrect("stat_card")
    box(d, sx, sy, sw, sh, P["card"], border=mix(P["card"], INK, 0.35), radius=8)
    text(d, sx + 34, sy + 40, "当前金额", 11, mix(INK, P["card"], 0.25))
    text(d, sx + 34, sy + 62, "1,000 μ", 17, P["card_fg"], bold=True)
    text(d, sx + 34, sy + 100, "第 1 天 · 周一", 11, mix(INK, P["card"], 0.25))
    text(d, sx + 34, sy + 124, "距缴费还有 6 天", 11, mix(INK, P["card"], 0.25))
    pill(d, sx + 30, sy + 154, [("StatCardView · card_bg", 10, False, MUTED)])

    # 声望牌
    rx, ry, rw, rh = lrect("repute")
    box(d, rx, ry, rw, rh, P["repute"], border=mix(P["repute"], TEXT, 0.30), radius=6)
    text(d, rx + rw / 2, ry + 53, "声望", 16, TEXT, bold=True, anchor="mm")
    text(d, rx + rw / 2, ry + 82, "ReputeView", 10, MUTED, anchor="mm")
    text(d, rx + rw / 2, ry + 102, "96×150", 10, MUTED, anchor="mm")

    # 店铺主物品栏（24×10，自带货架/地板底色）——画在柜台/交易面板之下
    fx, fy, fw, fh = lrect("floor")
    box(d, fx, fy, fw, fh, P["zone_floor"], border=mix(P["zone_floor"], TEXT, 0.32), radius=8)
    grid(d, fx, fy, 24, 10, P["zone_floor"])

    # 交易账本（纸面）——叠在场景之上
    draw_trade_panel(d, 1248, 96, 1.0)

    # 营业木牌 / 候客牌 / 菜单 / 铃铛 / 账本入口 / 铺盖 / 提灯 / 废纸篓
    x, y, w, h = lrect("shop_btn")
    prop_block(d, x, y, w, h, PROP["sign"], [
        ("营业木牌", 14, True, TEXT),
        ("prop_sign · 150×78", 8.5, False, MUTED),
    ])
    x, y, w, h = lrect("left_count")
    prop_block(d, x, y, w, h, PROP["plaque"], [
        ("候客 6", 14, True, TEXT),
        ("prop_plaque", 8, False, MUTED),
    ])
    x, y, w, h = lrect("hud_menu_btn")
    prop_block(d, x, y, w, h, P["menu"], [
        ("菜单", 13, True, TEXT),
        ("L5 按钮", 8, False, MUTED),
    ], border=mix(P["menu"], CYAN, 0.35))
    x, y, w, h = lrect("btn_leave")
    prop_block(d, x, y, w, h, PROP["bell"], [
        ("铃铛", 14, True, INK),
        ("prop_bell", 8.5, False, mix(INK, PROP["bell"], 0.25)),
    ], border=mix(PROP["bell"], TEXT, 0.4))
    x, y, w, h = lrect("tp_open")
    prop_block(d, x, y, w, h, PROP["ledger"], [
        ("交易账本", 13, True, TEXT),
        ("panel 收起时显示", 9, False, MUTED),
        ("prop_ledger · 166×96", 8, False, MUTED),
    ], dashed=True, border=mix(PROP["ledger"], CYAN, 0.35))
    x, y, w, h = lrect("sleep")
    prop_block(d, x, y, w, h, PROP["bedroll"], [
        ("铺盖 · 结束一天", 12, True, TEXT),
        ("prop_bedroll · 176×92", 8, False, MUTED),
    ])
    # 提灯（打烊后出现；位置取自 night_entry_btn，见 ui_layout）
    prop_block(d, 1470, 930, 100, 120, PROP["lantern"], [
        ("提灯", 13, True, INK),
        ("打烊后", 9, False, mix(INK, PROP["lantern"], 0.25)),
        ("night_entry_btn", 7.5, False, mix(INK, PROP["lantern"], 0.30)),
    ], dashed=True, border=mix(PROP["lantern"], CYAN, 0.35))
    x, y, w, h = lrect("trash_btn")
    prop_block(d, x, y, w, h, PROP["trash"], [
        ("废纸篓（按钮）", 13, True, TEXT),
        ("prop_trash · 160×140", 8.5, False, MUTED),
    ])

    # 注释标签（用引线指到组件；不覆盖实际格子）
    p = pill(d, 466, 404, [
        ("ZoneView.npc · 18×4", 13, True, TEXT),
        ("底色 zone_npc_bg #6E5C44（新增）", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[2] + 4, (p[1] + p[3]) // 2), (707, 446)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)
    p = pill(d, 466, 536, [
        ("ZoneView.counter · 18×4", 13, True, TEXT),
        ("底色 zone_counter_bg #806951（新增）", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[2] + 4, (p[1] + p[3]) // 2), (707, 584)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)
    p = pill(d, 640, 736, [
        ("ZoneView.floor · 24×10", 13, True, TEXT),
        ("底色 zone_floor_bg #465649（新增）", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[0] + 60, p[3] + 2), (680, 788)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)
    pill(d, 200, 211, [("ZoneView.display · 10×6 · zone_display_bg（新增）", 10.5, False, TEXT)])
    # 招牌位很小：只在块内写名字
    pill(d, 100 + 55, 154 + 27, [("招牌位 4×2", 10, True, TEXT)], align="center", pad_x=6, pad_y=4)
    pill(d, 444, 1032, [("DeskView · desk_bg", 10.5, True, TEXT)])
    pill(d, 14, 1038, [("BackdropView · stage_bg", 10.5, True, TEXT)])
    pill(d, 1310, 864, [
        ("TradePanelView · panel_bg", 12, True, TEXT),
        ("换图键 panel_bg_sprite（已有）", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))

    # L5 系统浮层示例：Toast（虚线；动态位置）
    tx, ty, tw, th = lrect("toast")
    dashed_rect(d, tx, ty, tx + tw, ty + th, CYAN, 2)
    text(d, tx + tw / 2, ty + th / 2, "Toast 浮层 600×36（L5 · 动态）", 11, CYAN, anchor="mm")

    footer(
        im,
        "01 · 主界面组件总图（L0–L5）— A 案 · 每组件自带纯色背景占位",
        "实心色块＝组件自己的背景（色键来自 ui_theme）；青虚线＝条件显隐 / L5 系统浮层；道具 PNG 暂留；旧 shop_next（下一位按钮）已废弃不画。",
        "以后在 ui_theme 填 <bgKey>_sprite 换图，组件布局不动 · 动态窗口见 03/04 页",
    )
    out = OUT_DIR / "01-主界面组件总图.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 02 柜台特写
def sheet_counter():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "02 · 柜台特写 — 服务窗 / 柜台托盘 / 铃铛",
        "ServiceWindowView · ZoneView.npc · ZoneView.counter · Bell（根矩形取自 ui_layout：window 620,4 · npc 709,418 · counter 709,550）",
    )

    # ① 服务窗（1:1，直接把 window 的局部坐标画出来）
    text(d, 60, 96, "① ServiceWindowView（服务窗 + 立绘 + 气泡）", 20, TEXT, bold=True)
    text(d, 60, 126, "根矩形 window：680×525 · 背景 window_bg #2E3B36 · 内部保持原局部坐标", 13.5, MUTED)
    wx, wy, ww, wh = 60, 154, 680, 525
    box(d, wx, wy, ww, wh, P["window"], border=mix(P["window"], TEXT, 0.30), radius=10)
    # 立绘位（window 局部 20,20 → 绝对 640,24）
    px, py, pw, ph = wx + 20, wy + 20, 640, 470
    box(d, px, py, pw, ph, P["portrait"], border=mix(P["portrait"], TEXT, 0.28), radius=6)
    cx = px + pw / 2
    d.ellipse(R(cx - 70, py + 40, 140, 140), fill=mix(P["portrait"], INK, 0.45))
    d.rounded_rectangle(R(cx - 190, py + 170, 380, 300), radius=100, fill=mix(P["portrait"], INK, 0.45))
    text(d, px + pw - 14, py + 12, "立绘位 640×470 · portrait_bg（现有占位）", 14, P["btn_fg"], bold=True, anchor="ra")
    text(d, cx, py + 400, "placeholder silhouette", 11, mix(TEXT, P["portrait"], 0.35), anchor="mm")
    # 气泡（原布局气泡 760,300 → 420,300 相对屏幕；在 window 根内 = 140,146? 注意：window 根 y=4，bubble y=300 → 局部 y=296）
    bx, by, bw, bh = wx + 140, wy + 296, 540, 110
    box(d, bx, by, bw, bh, P["bubble"], border=mix(P["bubble"], TEXT, 0.30), radius=8)
    text(d, bx + bw / 2, by + 36, "「我看到了橱窗里的三瓶醒神药水。」", 15, TEXT, bold=True, anchor="mm")
    text(d, bx + bw / 2, by + 72, "对话气泡 540×110 · 文字/选项仍是 overlay", 11.5, MUTED, anchor="mm")
    pill(d, wx + 8, wy + 6, [("window_bg #2E3B36 · 换图键 window_bg_sprite（新）", 11, False, TEXT)])
    # 说明小字
    text(d, 60, 686, "对话框选项按钮（btn_dialog 110×40）仍是独立热区，不属于背景图；点窗口/立绘推进对话。", 12.5, DIM)

    # ② 两个托盘格区（放大 1.15× 便于看格线）
    text(d, 60, 714, "② ZoneView 托盘（自带底色 + 18×4 格子）", 20, TEXT, bold=True)
    text(d, 60, 742, "纯色阶段先给 zone_npc_bg / zone_counter_bg；以后各自填 *_sprite；格子线、物品、选中框全部 overlay", 12.5, MUTED)
    scale = 1.12

    for i, (key, tagline, bgkey, colhex) in enumerate([
        ("npc", "ZoneView.npc · 18×4 · zone_npc_bg #6E5C44（新增）", "zone_npc_bg", "#6E5C44"),
        ("counter", "ZoneView.counter · 18×4 · zone_counter_bg #806951（新增）", "zone_counter_bg", "#806951"),
    ]):
        ty = 772 + i * 153
        text(d, 60, ty, tagline, 13, TEXT, bold=True)
        x, y = 60, ty + 22
        w, h = 502 * scale, 110 * scale
        bg = P[bgkey]
        box(d, x, y, w, h, bg, border=mix(bg, TEXT, 0.32), radius=8)
        grid(d, x, y, 18, 4, bg, scale=scale)
        rect = lrect(key)
        text(d, x + w + 10, y + 10, f"原尺寸 {rect[2]}×{rect[3]} @ {rect[0]},{rect[1]}", 11, DIM)

    # 铃铛（100×100，放在柜台下方；位置原 layout btn_leave 940,656）
    text(d, 830, 910, "③ Bell（铃铛）· prop_bell（保留 PNG）", 13, TEXT, bold=True)
    prop_block(d, 830, 934, 100, 100, PROP["bell"], [
        ("铃铛", 14, True, INK),
        ("下一位 / 走", 9, False, mix(INK, PROP["bell"], 0.3)),
    ], border=mix(PROP["bell"], TEXT, 0.4))

    # 右栏：组件 / 色键对照与约束
    card(d, 1220, 154, 650, 262, "组件 / 背景键对照", [
        "ServiceWindowView  window_bg（现有） → window_bg_sprite（新）",
        "ZoneView.npc       zone_npc_bg（新增）→ zone_npc_bg_sprite",
        "ZoneView.counter   zone_counter_bg（新增）→ zone_counter_bg_sprite",
        "Bell（道具按钮）   prop_bell（PNG，暂不换纯色）",
        "文字 / 名字 / 气泡文案 = overlay，绝不烘焙进背景",
        "根矩形直接取 ui_layout 的 x/y/w/h；组件内改用",
        "局部坐标（绝对坐标一次性减原点），命中仍按画布坐标。",
    ], size=14, lh=29)

    card(d, 1220, 436, 650, 228, "交互与反馈（本轮不改规则）", [
        "点窗口 / 立绘：推进对话；选项按钮仍是独立热区",
        "铃铛：台前无人＝下一位，台上有人＝送客（保留合并）",
        "hover 1.03 + 暖光；按下 0.95；规则拒绝走现有 toast",
        "文字全部保持动态文本；以后只换背景图，不改玩法",
        "纯色阶段把 stage_bg_sprite / 道具 sprite 清空即可对照",
    ], size=14, lh=29)

    card(d, 1220, 684, 650, 330, "在 A 案里属于哪一层", [
        "L0 BackdropView（整屏底色；可关掉大图验证组件骨架）",
        "L1 DeskView + 场景道具（木牌 / 铃铛 / 账本 / 铺盖…）",
        "L2 ZoneView（各自底板 + 格子；npc、counter 是两个实例）",
        "L3 TradePanelView（纸面 600×764；见 04 页）",
        "L5 系统浮层：tooltip / toast / 拖拽层，不占场景背景",
        "",
        "约定：组件 = 根 RectTransform + 自己的背景 + 内容子树；",
        "父级只负责排层和装配，不替组件画背景。",
    ], size=14, lh=30)

    footer(
        im,
        "02 · 柜台特写 — 组件边界与纯色背景",
        "托盘放大 1.12× 仅用于看 18×4 格子；原尺寸与坐标见标注。色块为纯色占位，不是最终美术。",
        "草图工具：Tools/render-component-sketch.py · 数据源 ui_layout.json / ui_theme.json",
    )
    out = OUT_DIR / "02-柜台特写.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 03 物品栏特写
def sheet_inventory():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "03 · 物品栏特写 — 展示柜 / 招牌位 / 主物品栏 / 容器窗",
        "格径仍为全游戏唯一的 26px / gap 2；每个格区组件自带一块底色，格子、物品、选中框叠在上面",
    )

    # 左侧：展示柜 + 招牌位
    text(d, 60, 96, "① 场景格区组件（自带底色 + 统一格子）", 20, TEXT, bold=True)
    text(d, 60, 124, "颜色进 ui_theme：zone_display_bg / zone_signboard_bg（新增）→ 以后 *_sprite 换图", 13, MUTED)
    text(d, 60, 158, "ZoneView.display · 10×6 · zone_display_bg #4F6358（新增）", 13, TEXT, bold=True)
    dx, dy, sc = 60, 182, 1.5
    box(d, dx, dy, 278 * sc, 166 * sc, P["zone_display"], border=mix(P["zone_display"], TEXT, 0.32), radius=10)
    grid(d, dx, dy, 10, 6, P["zone_display"], scale=sc)
    text(d, dx + 278 * sc + 10, dy + 8, "原尺寸 278×166 @ 200,238", 11, DIM)
    text(d, dx + 278 * sc + 10, dy + 28, "格子：26 / gap 2 @ 1.5×", 11, DIM)

    text(d, 660, 158, "ZoneView.signboard（2.0×）", 13, TEXT, bold=True)
    sx, sy, ssc = 660, 182, 2.0
    box(d, sx, sy, 110 * ssc, 54 * ssc, P["zone_signboard"], border=mix(P["zone_signboard"], TEXT, 0.32), radius=8)
    grid(d, sx, sy, 4, 2, P["zone_signboard"], scale=ssc)
    text(d, sx, sy + 54 * ssc + 10, "4×2 = 110×54（原尺寸）", 11, DIM)
    text(d, sx, sy + 54 * ssc + 28, "zone_signboard_bg #5A4C3C（新增）", 11, DIM)

    # 主物品栏 24×10
    text(d, 60, 452, "② ZoneView.floor（店铺主物品栏）", 20, TEXT, bold=True)
    text(d, 60, 482, "ZoneView.floor · 24×10 · zone_floor_bg #465649（新增）", 13, TEXT, bold=True)
    fx, fy, fsc = 60, 508, 1.1
    fw, fh = 670 * fsc, 278 * fsc
    box(d, fx, fy, fw, fh, P["zone_floor"], border=mix(P["zone_floor"], TEXT, 0.32), radius=10)
    grid(d, fx, fy, 24, 10, P["zone_floor"], scale=fsc)
    # 示例物品块（只示意占格；实际由 item 绘制）
    def item_cell(col, row, w, h):
        cell, gap = 26 * fsc, 2 * fsc
        return fx + col * (cell + gap), fy + row * (cell + gap), w * cell + (w - 1) * gap, h * cell + (h - 1) * gap
    for args, col in [
        ((0, 0, 1, 2), P["item_material"]),
        ((2, 0, 2, 1), P["item_product"]),
        ((5, 2, 2, 2), P["item_bag"]),
        ((9, 0, 1, 1), P["item_tool"]),
        ((12, 3, 2, 1), P["item_treasure"]),
        ((8, 7, 1, 1), P["item_storage"]),
    ]:
        ix, iy, iw, ih = item_cell(*args)
        box(d, ix, iy, iw, ih, col, border=mix(col, TEXT, 0.4), radius=4)
    pill(d, fx + 8, fy + 8, [("示例物品（占格仅示意，实际由 item 图标/形状绘制）", 10.5, False, TEXT)])
    text(d, 60, 824, "底色只负责“货架 / 地板”的观感；格子线、选中框、物品图标、数量、红点、格线高亮仍是 overlay。", 12.5, DIM)

    # 右侧：动态容器窗结构
    text(d, 900, 96, "③ 动态容器窗（BagWindowView / TrashWindowView）", 20, TEXT, bold=True)
    text(d, 900, 126, "窗口根自带背景（框）＋标题栏＋8×8 子网格；尺寸公式与代码一致，不是新数字", 13, MUTED)
    pill(d, 900, 150, [("BagWindowView · 8×8 容器 → 246×276（1.2×）", 11.5, True, TEXT)])
    draw_container_window(d, 900, 176, 1.2, "旅行背包（8×8）")
    pill(d, 1260, 150, [("TrashWindowView · 8×8 垃圾桶（1.2×）", 11.5, True, TEXT)])
    draw_container_window(d, 1260, 176, 1.2, "垃圾桶（8×8）")

    card(d, 1610, 176, 260, 331, "窗口尺寸（与代码一致）", [
        "窗宽 = cols×26 + (cols−1)×2 + 24",
        "窗高 = 42 + rows×26",
        "       + (rows−1)×2 + 12",
        "8×8 → 246×276",
        "标题栏 42px · 两侧 12px",
        "格子区 222×222",
        "",
        "窗口可多开、可拖动、",
        "位置记忆；规则状态仍",
        "留在 CounterScreen。",
    ], size=12.5, lh=24, pad=14, title_size=15)

    card(d, 900, 530, 950, 320, "拖动与命中（本轮不改）", [
        "拖拽鬼影：独立 Canvas（L5，sortingOrder=500），挂在根上，不属于任何格区组件。",
        "命中链：屏幕点 → 画布左上坐标 → ZoneMap / BagWin；拆组件后这条链保持原样。",
        "容器窗口：根 RectTransform + 自己的背景 + 标题栏 + 8×8 格子树；关闭/重开不重建规则状态。",
        "Ctrl 快捷移动的「最近窗口栈」是 CounterScreen 的私有规则状态，不进视图组件。",
        "窗口位置（_winPos / 机械窗位置）属于会话内记忆，拆组件时原样搬成窗口实例字段。",
        "组件拆分顺序：先只让 ZoneView 拥有底色和格子，再迁物品/拖放视图；每步都过 -selftest。",
    ], size=13.5, lh=31)

    # 物品颜色示意
    card(d, 900, 870, 950, 180, "物品色块样例（来自 ui_theme 的 item_bg_*，仅用于说明占格）", None)
    swatches = [
        ("材料", "item_bg_material", P["item_material"]),
        ("产品", "item_bg_product", P["item_product"]),
        ("宝物", "item_bg_treasure", P["item_treasure"]),
        ("工具", "item_bg_tool", P["item_tool"]),
        ("背包", "item_bg_bag", P["item_bag"]),
        ("储存", "item_bg_storage", P["item_storage"]),
    ]
    for i, (name, key, col) in enumerate(swatches):
        sx0 = 916 + i * 150
        box(d, sx0, 914, 40, 40, col, border=mix(col, TEXT, 0.4), radius=5)
        text(d, sx0 + 48, 914, name, 13, TEXT, bold=True)
        text(d, sx0 + 48, 934, key, 9, DIM)

    footer(
        im,
        "03 · 物品栏特写 — 格区组件自带底色",
        "展示柜 1.5× / 招牌位 2.0× / 主物品栏 1.1× / 容器窗 1.2×，放大仅为看清格线；原尺寸与坐标见标注。",
        "全游戏格径唯一：26px / gap 2 · 数据源 ui_layout.json / ui_theme.json",
    )
    out = OUT_DIR / "03-物品栏特写.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 04 交互窗口特写
def sheet_windows():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "04 · 交互窗口特写 — 交易账本 / 容器窗 / 机械窗 / 模态",
        "每个窗口根自带一块背景（纯色占位）＋自己的内容子树；纸面/框以后走 *_sprite，内容全部是 overlay",
    )

    # 左：交易面板 1:1
    pill(d, 60, 100, [("TradePanelView · panel_bg #E9DCC2 → panel_bg_sprite（已有 9-slice 键）", 12, True, TEXT)])
    draw_trade_panel(d, 60, 136, 1.0)
    card(d, 60, 916, 600, 130, "纸面只是背景", [
        "标题 / 模式条 / 清单 / 合计 / 按钮 / 收起全部是 overlay；",
        "换图时只改 panel_bg_sprite，不改任何局部坐标和点击逻辑；",
        "9-slice 边界由 PixelArtImporter 补规则后再启用（见设计文档 §六）。",
    ], size=12.5, lh=26, pad=14, title_size=15)

    # 中：内部块清单
    card(d, 690, 136, 330, 764, "TradePanel 内部块（自上而下）", [
        "① 名称：npc 名 / 柜台空闲",
        "② 模式条：你买 / 顾客买 / 不卖",
        "③ 想要 / 不要 两行",
        "④ 清单区 556×328（滚动裁剪）",
        "⑤ 总计 / 合计：资金 / 预算",
        "⑥ 折算提示 / 不可交易提示",
        "⑦ 主按钮：购买/出售 + 件数",
        "⑧ 右上 ✕：收起面板",
        "",
        "全部坐标来自 CounterScreen.",
        "BuildStatic 的局部坐标；",
        "拆组件时原样搬，不改值。",
        "面板根 = ui_layout.panel",
        "（1248,96 · 600×764）。",
    ], size=13.5, lh=31, pad=16, title_size=16)

    # 右上：容器窗 & 机械窗（示意）
    pill(d, 1040, 114, [("BagWindowView（8×8 容器，1:1）", 11.5, True, TEXT)])
    draw_container_window(d, 1040, 148, 1.0, "旅行背包 8×8")
    pill(d, 1318, 114, [("TrashWindowView（8×8 垃圾桶，1:1）", 11.5, True, TEXT)])
    draw_container_window(d, 1318, 148, 1.0, "垃圾桶 8×8")
    pill(d, 1596, 114, [("MachineWindowView · 示意（无 layout 行）", 11.5, True, TEXT)])
    draw_machine_mini(d, 1596, 148, 1.0)

    # 右下：模态缩略图
    pill(d, 1040, 442, [("DayDialogView · day_dialog 1420×966（缩放 0.46）", 11.5, True, TEXT)])
    draw_day_dialog(d, 1040, 468, 0.46)

    pill(d, 1716, 442, [("TitleView（0.24×）", 11, True, TEXT)])
    draw_title_mini(d, 1716, 468, 0.24)

    pill(d, 1716, 676, [("ConfirmView（0.30×）", 11, True, TEXT)])
    draw_confirm_mini(d, 1716, 700, 0.30)

    # NightView 说明卡（压小，避免误读为真实布局）
    card(d, 1716, 808, 156, 140, "NightView", [
        "夜间全屏",
        "独立底色",
        "第三批才拆",
        "内核先不动",
    ], size=11, lh=22, pad=10, title_size=13, title_color=GOLD)

    card(d, 1040, 940, 655, 106, "模态窗口共同点", [
        "独立根 + 自己的背景（纯色阶段一窗一色键）",
        "打开时盖住主场景；关闭只是隐藏根；不参与格区命中",
        "Day 纸面 / Night 深色 / Title 纸面 / Confirm 纸面：先不动逻辑",
    ], size=12.5, lh=25, pad=12, title_size=14)

    footer(
        im,
        "04 · 交互窗口特写 — 每个窗口自带背景",
        "交易面板 1:1；Bag / Trash 1:1；Day 0.46×；Title 0.24×；Confirm 0.30×；Machine 为示意结构，不是坐标源。",
        "色块为纯色占位；换图只填 ui_theme 的 <bgKey>_sprite",
    )
    out = OUT_DIR / "04-交互窗口特写.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- README
def write_readme():
    lines = []
    lines.append("# 主界面组件草图（A 案 · 每组件自带纯色背景）")
    lines.append("")
    lines.append("> 由 `python Tools/render-component-sketch.py` 生成；只读取 `ui_layout.json` / `ui_theme.json`，不改游戏工程。")
    lines.append("")
    lines.append("## 四张图")
    lines.append("")
    lines.append("| 图 | 用途 |")
    lines.append("|---|---|")
    lines.append("| `01-主界面组件总图.png` | L0–L5 分层、各组件矩形、纯色占位、条件显隐/系统浮层 |")
    lines.append("| `02-柜台特写.png` | ServiceWindowView、ZoneView.npc / counter、铃铛；交互与层级说明 |")
    lines.append("| `03-物品栏特写.png` | 展示柜/招牌位/主物品栏的格子底板；Bag / Trash 容器窗；拖动与命中约束 |")
    lines.append("| `04-交互窗口特写.png` | 交易账本内部块；容器窗/机械窗/日程/标题/确认等模态窗口 |")
    lines.append("")
    lines.append("## 色键对照（纯色占位 → 以后换图）")
    lines.append("")
    lines.append("| 组件 | 层 | 用途 | 当前色键 | 纯色值 | 换图键 |")
    lines.append("|---|---|---|---|---|---|")
    for name, layer, purpose, key, default, is_new, sprite in COMPONENTS:
        value = theme_value(key, default)
        mark = "（新增）" if is_new else ""
        lines.append(f"| `{name}` | {layer} | {purpose} | `{key}` | `{value}`{mark} | `{sprite}` |")
    lines.append("")
    lines.append("## 约定")
    lines.append("")
    lines.append("- 组件 = 根 RectTransform + 自己的背景 + 内容子树；根矩形取 `ui_layout` 的 x/y/w/h，内部用局部坐标。")
    lines.append("- 背景优先级：显式 sprite 参数 → `<bgKey>_sprite` → 色键纯色；换图只改 `ui_theme.xlsx`，不改布局代码。")
    lines.append("- 纯色阶段可把 `stage_bg_sprite` 与道具 sprite 置空，只看组件骨架；房间大图仍可保留作对照。")
    lines.append("- 铃铛/木牌/账本/铺盖/提灯/废纸篓等道具目前保留独立 PNG（`prop_*`），不在此表强行换纯色。")
    lines.append("- 本目录只做组件方案的可视化，不是游戏运行时资源；图中颜色/坐标为方案示意，最终以 ui_theme / ui_layout 为准。")
    lines.append("")
    (OUT_DIR / "README.md").write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    outs = [
        sheet_overview(),
        sheet_counter(),
        sheet_inventory(),
        sheet_windows(),
    ]
    write_readme()
    for o in outs:
        print(f"wrote {o.relative_to(ROOT)} ({o.stat().st_size} bytes)")
    print("wrote", (OUT_DIR / "README.md").relative_to(ROOT))


if __name__ == "__main__":
    main()
