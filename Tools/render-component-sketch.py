#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
主界面组件草图生成器 v2（A 案改版，2026-12-27）

本版改动：
  · 柜台 CounterView：单一透视桌面（前宽后窄）+ 厚前沿 + 两条桌腿；
    NPC 物品柜台 18×4 与交易柜台 18×4 变成台面上的远 / 近两条透视格带。
  · 物品栏 InventoryCabinetView：从柜台/桌面里移出，独立矮柜（浅透视顶板 +
    竖直正面的 24×10 格区），与柜台之间留地面缝。
  · 主界面 01 不展开交易面板，只保留账本入口 tp_open。
  · 新增 05 对比页：深空当铺（结构重绘）vs 我们 v1 vs v2。
  · 04 交互窗口特写仍由 v1 的绘制函数生成（窗口内部细节，不属于主界面）。

只读 ui_layout.json / ui_theme.json，不改游戏工程。
绘图辅助函数复用 _render_component_sketch_v1.py（v1 脚本，作为绘图工具库保留）。

用法：
  python Tools/render-component-sketch.py
输出：
  策划/主界面组件草图/01..05 五张 PNG + README.md
"""
from pathlib import Path
import importlib.util
import sys

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
BASE_PATH = ROOT / "Tools" / "_render_component_sketch_v1.py"

_spec = importlib.util.spec_from_file_location("component_sketch_v1", BASE_PATH)
B = importlib.util.module_from_spec(_spec)
sys.modules["component_sketch_v1"] = B
_spec.loader.exec_module(B)

OUT_DIR = B.OUT_DIR
W, SH, CH = B.STAGE_W, B.STAGE_H, B.CANVAS_H
TEXT, MUTED, DIM, GOLD, INK = B.TEXT, B.MUTED, B.DIM, B.GOLD, B.INK
CYAN, PAGE_BG, LINE, TAG_BG = B.CYAN, B.PAGE_BG, B.LINE, B.TAG_BG
P, PROP = B.P, B.PROP
box, text, pill, grid, card = B.box, B.text, B.pill, B.grid, B.card
mix, R, prop_block = B.mix, B.R, B.prop_block
new_canvas, footer, detail_header = B.new_canvas, B.footer, B.detail_header
draw_container_window = B.draw_container_window
theme_value = B.theme_value
COMPONENTS = B.COMPONENTS

# ---------------------------------------------------------------- 提案几何
# 这些是草图阶段的新坐标，落地时再写进 ui_layout（现在还没改表）。
COUNTER_BACK_Y, COUNTER_FRONT_Y = 540, 680
COUNTER_BACK_L, COUNTER_BACK_R = 580, 1480
COUNTER_FRONT_L, COUNTER_FRONT_R = 480, 1640
COUNTER_APRON = 24
COUNTER_LEGS = [(500, 704, 30, 130), (1590, 704, 30, 130)]
OUTER_GRID = (709, 552, 18, 4)       # 窗口内侧（玩家侧）·交易柜台 18×4 规则 2D 格带（502×110）
NPC_TABLE = (640, 392, 640, 137)    # 窗口外侧（玻璃后）·NPC 物品桌的包围盒（实际为透视四边形）
NPC_GRID = (709, 398, 18, 4)        # 窗口外侧·NPC 物品柜台 18×4 规则 2D 格带（502×110）
BUBBLE = (760, 276, 540, 110)
SIGNBOARD = (636, 24, 110, 54)       # 招牌位：窗口内左上，悬挂在窗框上
LEDGER = (1344, 574, 166, 96)        # 账本：右延台面上（主界面收起状态）
DOOR = (0, 0, 300, 1080)             # 整屏左边都是门（透视，内壁参考红框）
CABINET_X, CABINET_Y, CABINET_W, CABINET_H = 561, 724, 802, 356
CABINET_GRID = (578, 744, 24, 10, 30, 2)   # 参考数格：24 列×10 行=240 格；格距 32（30+2）
BELL = (1228, 552, 92, 92)
STAT_CARD = (310, 24, 240, 190)
DISPLAY = (320, 238, 278, 166)
REPUTE = (310, 432, 96, 150)
TRASH_BTN = (310, 900, 160, 140)

SUBKEYS = [
    ("counter_edge_bg", "CounterView 前沿", "#4B4237"),
    ("counter_leg_bg", "CounterView 桌腿", "#3A332B"),
    ("inventory_cabinet_top_bg", "矮柜顶板", "#6B5D4A"),
    ("inventory_panel_bg", "矮柜正面面板", "#2F342E"),
    ("door_frame_bg", "DoorView 门框", "#6A5844"),
    ("door_inner_bg", "DoorView 门内壁（红框参考）", "#28251F"),
]


# ---------------------------------------------------------------- 新组件绘制
def draw_counter(d, ox=0.0, oy=0.0, s=1.0):
    """窗口外的透视桌面（向右延伸）+ 前沿 + 桌腿 + 一条规则 2D 的 18×4 交易格带。
    以 (COUNTER_FRONT_L, COUNTER_BACK_Y) = (380,534) 为参照。"""

    def TX(x):
        return ox + (x - COUNTER_FRONT_L) * s

    def TY(y):
        return oy + (y - COUNTER_BACK_Y) * s

    # 桌腿（先画，在台面/前沿后面）
    for lx, ly, lw, lh in COUNTER_LEGS:
        box(d, TX(lx), TY(ly), lw * s, lh * s, P["counter_leg"],
            border=mix(P["counter_leg"], TEXT, 0.25), radius=max(2, 5 * s))

    # 前沿（有厚度）
    apron = [
        (TX(COUNTER_FRONT_L), TY(COUNTER_FRONT_Y)),
        (TX(COUNTER_FRONT_R), TY(COUNTER_FRONT_Y)),
        (TX(COUNTER_FRONT_R - 12), TY(COUNTER_FRONT_Y + COUNTER_APRON)),
        (TX(COUNTER_FRONT_L + 12), TY(COUNTER_FRONT_Y + COUNTER_APRON)),
    ]
    d.polygon(apron, fill=P["counter_edge"])
    d.line([apron[2], apron[3]], fill=mix(P["counter_edge"], (0, 0, 0), 0.30),
           width=max(1, int(round(2 * s))))

    # 透视台面：后窄前宽
    top = [
        (TX(COUNTER_BACK_L), TY(COUNTER_BACK_Y)),
        (TX(COUNTER_BACK_R), TY(COUNTER_BACK_Y)),
        (TX(COUNTER_FRONT_R), TY(COUNTER_FRONT_Y)),
        (TX(COUNTER_FRONT_L), TY(COUNTER_FRONT_Y)),
    ]
    d.polygon(top, fill=P["counter"])
    d.line([top[0], top[1]], fill=mix(P["counter"], (0, 0, 0), 0.30),
           width=max(1, int(round(1.5 * s))))
    d.line([top[3], top[2]], fill=mix(P["counter"], TEXT, 0.35),
           width=max(1, int(round(2 * s))))

    # 窗口外交易格带：规则 2D、18 列×4 行、502×110（26+2），只是叠在透视桌面上的 overlay。
    gx, gy, gc, gr = OUTER_GRID
    grid(d, TX(gx), TY(gy), gc, gr, P["counter"], scale=s)


def draw_cabinet(d, ox=0.0, oy=0.0, s=1.0):
    """独立矮柜：浅透视顶板 + 正面柜体 + 深色面板 + 24×10 规则格区。以 (561,714) 为参照。"""

    def TX(x):
        return ox + (x - CABINET_X) * s

    def TY(y):
        return oy + (y - CABINET_Y) * s

    # 顶板（浅透视：后窄前宽 18px 深）
    top = [
        (TX(CABINET_X + 20), TY(CABINET_Y)),
        (TX(CABINET_X + 780), TY(CABINET_Y)),
        (TX(CABINET_X + 802), TY(CABINET_Y + 18)),
        (TX(CABINET_X), TY(CABINET_Y + 18)),
    ]
    d.polygon(top, fill=P["inventory_cabinet_top"])
    d.line([top[3], top[2]], fill=mix(P["inventory_cabinet_top"], TEXT, 0.32),
           width=max(1, int(round(2 * s))))

    # 正面柜体
    box(d, TX(CABINET_X), TY(CABINET_Y + 18), CABINET_W * s, (CABINET_H - 18) * s,
        P["inventory_cabinet"], border=mix(P["inventory_cabinet"], TEXT, 0.30),
        radius=max(2, int(round(4 * s))), width=2)

    # 面板 + 24×10 格区（规则 2D、竖直面向玩家；参考格距 32px = cell 30 + gap 2）
    box(d, TX(CABINET_X + 9), TY(CABINET_Y + 18), 782 * s, 328 * s,
        P["inventory_panel"], border=mix(P["inventory_panel"], TEXT, 0.24),
        radius=max(2, int(round(4 * s))), width=1)
    gx, gy, cols, rows, cell, gap = CABINET_GRID
    cf = mix(P["inventory_panel"], (18, 20, 17), 0.50)
    cl = mix(P["inventory_panel"], TEXT, 0.30)
    rad = max(1, int(round(3 * s)))
    for rr in range(rows):
        for cc in range(cols):
            x0 = TX(gx + cc * (cell + gap))
            y0 = TY(gy + rr * (cell + gap))
            d.rounded_rectangle(R(x0, y0, cell * s - 1, cell * s - 1),
                                radius=rad, fill=cf, outline=cl, width=1)


# ---------------------------------------------------------------- 01 主界面总图 v2
def sheet_overview_v2():
    im = new_canvas()
    d = ImageDraw.Draw(im)

    # L0 场景底板 + 地面（比墙略暖，托住桌腿和矮柜）
    d.rectangle(R(0, 0, W, SH), fill=P["backdrop"])
    floor_top = 704
    d.rectangle(R(0, floor_top, W, SH - floor_top), fill=mix(P["backdrop"], (100, 88, 70), 0.18))
    d.line([(0, floor_top), (W, floor_top)], fill=mix(P["backdrop"], TEXT, 0.10), width=2)

    # 展示柜（自带底板格区，保持 10×6）
    x, y, w, h = DISPLAY
    bg = P["zone_display"]
    box(d, x, y, w, h, bg, border=mix(bg, TEXT, 0.32), radius=8)
    grid(d, x, y, 10, 6, bg)

    # 服务窗（window_bg）＋立绘＋气泡
    wx, wy, ww, wh = B.lrect("window")
    box(d, wx, wy, ww, wh, P["window"], border=mix(P["window"], TEXT, 0.30), radius=10)
    px, py, pw, ph = B.lrect("portrait")
    box(d, px, py, pw, ph, P["portrait"], border=mix(P["portrait"], TEXT, 0.28), radius=6)
    cx = px + pw / 2
    d.ellipse(R(cx - 70, py + 40, 140, 140), fill=mix(P["portrait"], INK, 0.45))
    d.rounded_rectangle(R(cx - 190, py + 170, 380, 300), radius=100, fill=mix(P["portrait"], INK, 0.45))
    text(d, px + pw - 14, py + 12, "立绘位 640×470（portrait_bg）", 13, P["btn_fg"], bold=True, anchor="ra")
    text(d, cx, py + 400, "placeholder silhouette", 11, mix(TEXT, P["portrait"], 0.35), anchor="mm")

    # 窗口外侧（玻璃后）· NpcTableView：透视桌面（角度小）＋规则 2D 的 NPC 18×4 格带
    d.polygon([(700, 392), (1220, 392), (1280, 517), (640, 517)], fill=P["npc_table"])
    d.polygon([(640, 517), (1280, 517), (1274, 527), (646, 527)],
              fill=mix(P["npc_table"], INK, 0.30))
    d.line([(700, 392), (1220, 392)], fill=mix(P["npc_table"], TEXT, 0.24), width=2)
    ngx, ngy, ngc, ngr = NPC_GRID
    grid(d, ngx, ngy, ngc, ngr, P["npc_table"], scale=1.0)

    # 玻璃画在 NPC 桌/格之前：反光斜线 + 窗底压条（表现“外桌被玻璃挡住”）
    d.line([(wx + 14, wy + 58), (wx + 106, wy + 148)], fill=mix(P["window"], TEXT, 0.30), width=3)
    d.line([(wx + 70, wy + 20), (wx + 184, wy + 134)], fill=mix(P["window"], TEXT, 0.22), width=2)
    d.line([(wx + 560, wy + 70), (wx + 656, wy + 166)], fill=mix(P["window"], TEXT, 0.24), width=2)
    box(d, wx + 6, 517, ww - 12, 12, mix(P["window"], TEXT, 0.28),
        border=mix(P["window"], TEXT, 0.40), radius=3)

    bx, by, bw, bh = BUBBLE
    box(d, bx, by, bw, bh, P["bubble"], border=mix(P["bubble"], TEXT, 0.30), radius=8)
    text(d, bx + bw / 2, by + 38, "「对话气泡 540×110」", 15, TEXT, bold=True, anchor="mm")
    text(d, bx + bw / 2, by + 72, "点窗口 / 立绘推进对话 · 文字全部 overlay", 11, MUTED, anchor="mm")
    pill(d, wx + 132, wy + 6, [("ServiceWindowView · window_bg #2E3B36", 11.5, True, TEXT)])

    # 招牌位：已移入交易窗口内左上，悬挂在窗框上（4×2，自带底板）
    sbx, sby, sbw, sbh = SIGNBOARD
    d.line([(sbx + 12, 8), (sbx + 12, sby)], fill=mix(TEXT, PAGE_BG, 0.35), width=2)
    d.line([(sbx + sbw - 12, 8), (sbx + sbw - 12, sby)], fill=mix(TEXT, PAGE_BG, 0.35), width=2)
    box(d, sbx, sby, sbw, sbh, P["zone_signboard"], border=mix(P["zone_signboard"], TEXT, 0.32), radius=5)
    grid(d, sbx, sby, 4, 2, P["zone_signboard"], scale=1.0)
    pill(d, sbx + sbw / 2, sby + sbh / 2, [("招牌位 4×2", 10, True, TEXT)], align="center", pad_x=6, pad_y=4)

    # 窗口内 NPC 桌注释（贴在窗内桌左上，避免占用左侧门/外桌标签的位置）
    pill(d, 660, 404, [("NpcTableView · 窗口外侧（玻璃后）· NPC 18×4 · npc_table_bg", 9.5, False, TEXT)])

    # CounterView：透视桌面（helper 以自身左上参照点为原点传入）
    draw_counter(d, COUNTER_FRONT_L, COUNTER_BACK_Y, 1.0)
    p = pill(d, 1516, 512, [
        ("CounterView · 窗口内侧交易桌（向右延伸）", 13, True, TEXT),
        ("透视桌面（角度放缓）· 交易 18×4（规则 2D）", 10.5, False, MUTED),
        ("counter_bg #6F6655 ｜ 右台面账本 ｜ 铃铛", 10.5, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[0] - 4, (p[1] + p[3]) // 2), (1548, 624)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)

    # InventoryCabinetView：独立矮柜（与柜台分开，中间留地面缝）
    draw_cabinet(d, CABINET_X, CABINET_Y, 1.0)
    text(d, 962, 723, "物品栏 24×10 = 240 格（独立矮柜）", 10, INK, bold=True, anchor="mm")
    p = pill(d, 1372, 772, [
        ("InventoryCabinetView · 独立矮柜", 12.5, True, TEXT),
        ("inventory_cabinet_bg #5A4E3E（新增）", 10, False, MUTED),
        ("24×10 = 240 格 · 格距 32（30+2）· 与参考对齐", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[0] - 4, (p[1] + p[3]) // 2), (1366, 818)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)

    # DoorView：整屏左边都是门（透视）；门内壁参考深空当铺截图红框
    d.polygon([(0, 0), (300, 36), (300, 1044), (0, 1080)], fill=P["door_frame"])
    # 门内壁/门洞纵深（最左暗部条带 + 面板模块；参考红框只学结构）
    d.polygon([(16, 26), (128, 48), (128, 1032), (16, 1054)], fill=P["door_inner"])
    for i, y0 in enumerate((124, 364, 604, 844)):
        box(d, 34, y0, 56, 78, mix(P["door_inner"], TEXT, 0.10),
            border=mix(P["door_inner"], TEXT, 0.24), radius=5)
        d.rectangle(R(44, y0 + 14, 36, 6), fill=mix(P["door_inner"], TEXT, 0.30))
        d.rectangle(R(44, y0 + 30, 36, 4), fill=mix(P["door_inner"], TEXT, 0.20))
        d.rectangle(R(44, y0 + 52, 22, 10), fill=mix(P["door_inner"], P["door_frame"], 0.45))
    # 门扇（透视梯形：左侧近观者/大，右侧远/收）
    d.polygon([(112, 54), (270, 78), (270, 1012), (112, 1036)], fill=P["door"])
    d.line([(112, 54), (112, 1036)], fill=mix(P["door"], TEXT, 0.22), width=2)
    d.line([(270, 78), (270, 1012)], fill=mix(P["door"], TEXT, 0.22), width=2)
    d.line([(112, 560), (270, 585)], fill=mix(P["door"], INK, 0.35), width=2)
    d.ellipse(R(236, 630, 14, 14), fill=mix(TEXT, P["door"], 0.35))
    # 门上挂提灯（夜晚行动入口）
    lx, ly = 154, 402
    d.line([(lx + 39, 330), (lx + 39, ly)], fill=mix(TEXT, P["door"], 0.40), width=3)
    prop_block(d, lx, ly, 78, 96, PROP["lantern"], [
        ("提灯", 12, True, INK),
        ("夜晚行动", 8, False, mix(INK, PROP["lantern"], 0.30)),
    ], border=mix(PROP["lantern"], TEXT, 0.40))
    d.line([(0, 0), (300, 36)], fill=mix(P["door_frame"], TEXT, 0.28), width=3)
    d.line([(300, 36), (300, 1044)], fill=mix(P["door_frame"], TEXT, 0.28), width=3)
    p = pill(d, 310, 846, [
        ("DoorView · 左屏整扇门（透视）", 11.5, True, TEXT),
        ("门内壁参考红框 · 挂提灯 = 夜晚行动入口", 10, False, MUTED),
    ], border=mix(TAG_BG, GOLD, 0.25))
    d.line([(p[0] - 4, (p[1] + p[3]) // 2), (294, 872)], fill=mix(TEXT, PAGE_BG, 0.45), width=2)

    # 铃铛：放在台面前沿（下一位 / 送客）
    sx, sy, sw, sh = BELL
    prop_block(d, sx, sy, sw, sh, PROP["bell"], [
        ("铃铛", 13, True, INK),
        ("下一位 / 送客", 8, False, mix(INK, PROP["bell"], 0.30)),
    ], border=mix(PROP["bell"], TEXT, 0.40))

    # 状态卡（挂历）
    cx0, cy0, cw, ch = STAT_CARD
    box(d, cx0, cy0, cw, ch, P["card"], border=mix(P["card"], INK, 0.35), radius=8)
    text(d, cx0 + 34, cy0 + 40, "当前金额", 11, mix(INK, P["card"], 0.25))
    text(d, cx0 + 34, cy0 + 62, "1,000 μ", 17, P["card_fg"], bold=True)
    text(d, cx0 + 34, cy0 + 100, "第 1 天 · 周一", 11, mix(INK, P["card"], 0.25))
    text(d, cx0 + 34, cy0 + 124, "距缴费还有 6 天", 11, mix(INK, P["card"], 0.25))
    pill(d, cx0 + 30, cy0 + 154, [("StatCardView · card_bg", 10, False, MUTED)])

    # 声望牌
    rx, ry, rw, rh = REPUTE
    box(d, rx, ry, rw, rh, P["repute"], border=mix(P["repute"], TEXT, 0.30), radius=6)
    text(d, rx + rw / 2, ry + 53, "声望", 16, TEXT, bold=True, anchor="mm")
    text(d, rx + rw / 2, ry + 82, "ReputeView", 10, MUTED, anchor="mm")
    text(d, rx + rw / 2, ry + 102, "96×150", 10, MUTED, anchor="mm")

    # 场景道具（各自独立 PNG，保留）
    x, y, w, h = B.lrect("shop_btn")
    prop_block(d, x, y, w, h, PROP["sign"], [
        ("营业木牌", 14, True, TEXT),
        ("prop_sign · 150×78", 8.5, False, MUTED),
    ])
    x, y, w, h = B.lrect("left_count")
    prop_block(d, x, y, w, h, PROP["plaque"], [
        ("候客 6", 14, True, TEXT),
        ("prop_plaque", 8, False, MUTED),
    ])
    x, y, w, h = B.lrect("hud_menu_btn")
    prop_block(d, x, y, w, h, P["menu"], [
        ("菜单", 13, True, TEXT),
        ("L5 按钮", 8, False, MUTED),
    ], border=mix(P["menu"], CYAN, 0.35))

    # 交易账本：主界面关闭时放在右延台面上（不再是底部按钮）
    x, y, w, h = LEDGER
    prop_block(d, x, y, w, h, PROP["ledger"], [
        ("交易账本", 13, True, TEXT),
        ("点开 → 摊开纸面板", 9, False, MUTED),
        ("右延台面 · 166×96", 8, False, MUTED),
    ])

    x, y, w, h = B.lrect("sleep")
    prop_block(d, x, y, w, h, PROP["bedroll"], [
        ("铺盖 · 结束一天", 12, True, TEXT),
        ("prop_bedroll · 176×92", 8, False, MUTED),
    ])
    x, y, w, h = TRASH_BTN
    prop_block(d, x, y, w, h, PROP["trash"], [
        ("废纸篓（按钮）", 13, True, TEXT),
        ("prop_trash · 160×140", 8.5, False, MUTED),
    ])

    # 注释：交易面板关闭（右侧露出场景底板）
    card(d, 1340, 150, 510, 196, "主界面：交易面板不展开", [
        "TradePanelView 隐藏（L3）→ 露出场景底板",
        "账本放在右延台面上（关闭态 · 166×96）",
        "点账本才翻开 600×764 纸面板；关闭后回本图",
        "面板内部块见 04 页；柜台/矮柜对比见 05 页",
    ], size=13, lh=25, pad=15, title_size=16)

    pill(d, 320, 211, [("ZoneView.display · 10×6 · zone_display_bg（新增）", 10.5, False, TEXT)])
    pill(d, 14, 1038, [("BackdropView · stage_bg", 10.5, True, TEXT)])

    footer(
        im,
        "01 · 主界面组件总图 v5 — 外侧玻璃后 NPC 桌 + 内侧透视交易桌（右延账本）+ 左屏整扇门提灯 · 交易面板关闭",
        "外侧 NpcTableView（玻璃后，NPC 18×4）｜内侧 CounterView（透视桌面放缓，交易 18×4、向右延伸、右台面账本）｜24×10=240 格矮柜｜整屏左侧 DoorView 挂提灯｜招牌位悬挂窗内左上。",
        "所有格子均为规则 2D · 道具 PNG 暂留 · 参考对比见 05 页 · 换图只填 <bgKey>_sprite",
    )
    out = OUT_DIR / "01-主界面组件总图.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 02 柜台特写 v2
def sheet_counter_v2():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "02 · 柜台与矮柜特写 — 窗口外侧（玻璃后）NPC 桌 / 窗口内侧（玩家侧）交易桌 / 独立矮柜",
        "外侧 NpcTableView（玻璃后、透视桌面，NPC 18×4）｜内侧 CounterView（透视放缓、向右延伸：交易 18×4 + 右延台面账本）；格子全部规则 2D",
    )

    text(d, 60, 96, "① 主界面提案局部（同一比例 0.66×）", 20, TEXT, bold=True)
    text(d, 60, 126, "外侧 NPC 桌（玻璃后）/ 内侧交易桌（透视放缓、向右延伸、右台面放账本）/ 矮柜 / 铃铛；柜与台留约 20px 地面缝", 12.5, MUTED)
    ox, oy, s = 70.0, 150.0, 0.66
    draw_counter(d, ox, oy, s)
    draw_cabinet(d,
                 ox + (CABINET_X - COUNTER_FRONT_L) * s,
                 oy + (CABINET_Y - COUNTER_BACK_Y) * s,
                 s)

    # 铃铛（台面前沿）
    bx = ox + (BELL[0] - COUNTER_FRONT_L) * s
    by = oy + (BELL[1] - COUNTER_BACK_Y) * s
    bw = BELL[2] * s
    prop_block(d, bx, by, bw, bw, PROP["bell"], [
        ("铃铛", 11, True, INK),
        ("下一位 / 送客", 7.5, False, mix(INK, PROP["bell"], 0.30)),
    ], border=mix(PROP["bell"], TEXT, 0.40))

    # 在图上直接标出远带 / 近带 / 矮柜
    pill(d, 70, 520, [
        ("外侧 NpcTableView（玻璃后 · NPC 18×4）｜内侧 CounterView（交易 18×4 + 右延账本）｜铃铛在台面右侧", 11.5, False, TEXT),
    ])
    pill(d, 70, 548, [
        ("矮柜：正面 24×10 = 240 格（30+2，格距 32）｜ 独立根，与 CounterView 不共用底板", 11.5, False, MUTED),
    ])

    # 左下：剖面示意
    card(d, 60, 590, 920, 450, "剖面示意：外侧桌 / 内侧桌 / 矮柜是三个独立组件", None)
    floor_y = 1016
    d.line([(86, floor_y), (952, floor_y)], fill=mix(TEXT, PAGE_BG, 0.55), width=2)
    d.text((88, floor_y + 10), "地面", font=B._font(11), fill=DIM)
    # 柜台侧样：顶面透视 + 前沿 + 桌腿
    d.polygon([(120, 840), (370, 840), (430, 892), (64, 892)], fill=P["counter"])
    d.line([(120, 840), (370, 840)], fill=mix(P["counter"], (0, 0, 0), 0.30), width=2)
    d.polygon([(64, 892), (430, 892), (418, 916), (76, 916)], fill=P["counter_edge"])
    box(d, 88, 916, 26, floor_y - 916, P["counter_leg"], radius=3)
    box(d, 386, 916, 26, floor_y - 916, P["counter_leg"], radius=3)
    text(d, 246, 812, "CounterView", 12, TEXT, bold=True, anchor="mm")
    text(d, 246, 866, "台面：前宽后窄 + 厚前沿 + 桌腿", 11, mix(TEXT, PAGE_BG, 0.2), anchor="mm")
    # 矮柜：独立正面
    d.polygon([(566, 866), (840, 866), (860, 884), (546, 884)], fill=P["inventory_cabinet_top"])
    box(d, 546, 884, 314, floor_y - 884, P["inventory_cabinet"], border=mix(P["inventory_cabinet"], TEXT, 0.30), radius=5)
    box(d, 556, 892, 294, floor_y - 892, P["inventory_panel"], border=mix(P["inventory_panel"], TEXT, 0.22), radius=4)
    for i in range(1, 8):
        xx = 556 + i * 294 // 8
        d.line([(xx, 894), (xx, floor_y - 6)], fill=mix(P["inventory_panel"], TEXT, 0.22), width=1)
    for j in range(1, 4):
        yy = 892 + j * (floor_y - 892) // 4
        d.line([(558, yy), (848, yy)], fill=mix(P["inventory_panel"], TEXT, 0.18), width=1)
    text(d, 703, 840, "InventoryCabinetView", 12, TEXT, bold=True, anchor="mm")
    text(d, 703, 916, "独立立地 · 正面 24×10（240 格）", 11, TEXT, anchor="mm")
    # 地面缝标注（柜与台之间）
    d.line([(452, 950), (532, 950)], fill=CYAN, width=2)
    text(d, 492, 938, "地面缝", 11, CYAN, anchor="mm")

    # 右栏
    card(d, 1000, 150, 860, 290, "改了什么（对照深空当铺结构）", [
        "· 外侧桌 NpcTableView：在玻璃后（被玻璃反光/窗底压条挡住），透视桌面，NPC 18×4",
        "· 内侧桌 CounterView：透视角度放缓（参考深空当铺），向右延伸、右延台面放账本",
        "· 格子全部规则 2D：两桌各一条 18×4 格带（各 502×110，26+2），不透视",
        "· 物品栏：独立矮柜；正面 24×10 = 240 格（30+2，格距 32），与参考对齐；柜台间距约 20px",
        "· 左屏整扇门（透视、内壁参考红框）挂提灯；招牌位悬挂交易窗口内左上（4×2）",
        "· 参考：深空当铺 90/t0545s_5s__营业中.jpg（只看结构；格子已数清）",
    ], size=13.5, lh=30)

    card(d, 1000, 450, 860, 258, "组件 / 背景键（新增项）", [
        "CounterView（内侧交易桌 + 右延台面）→ counter_bg #6F6655",
        "  前沿 counter_edge_bg #4B4237 ｜ 桌腿 counter_leg_bg #3A332B",
        "InventoryCabinetView → inventory_cabinet_bg #5A4E3E",
        "  顶板 inventory_cabinet_top_bg #6B5D4A ｜ 面板 inventory_panel_bg #2F342E",
        "NpcTableView（外侧/玻璃后）→ npc_table_bg #5C4F3F ｜ DoorView → door_bg #483D33",
        "  door_frame_bg #6A5844 / door_inner_bg #28251F ｜ 招牌位 zone_signboard_bg",
        "文字 / 格子线 / 物品 / 选中框 = overlay",
    ], size=13.5, lh=30)

    card(d, 1000, 718, 860, 322, "实现注意（不改规则）", [
        "· 外侧桌 NpcTableView 在玻璃后（玻璃反光/窗底压条后），透视桌面；NPC 18×4 规则 2D。",
        "· 内侧桌 CounterView：透视放缓（参考深空当铺），向右延伸；交易 18×4 规则 2D；右台面账本。",
        "· 格子命中沿用 ZoneMap / 26+2，桌面透视只在背景美术层，不需要反算。",
        "· 账本关闭态在右延台面，点开才展开 600×764 交易面板；打开/收起逻辑不变。",
        "· 左屏整扇门（DoorView 透视，door_frame/inner）+ 挂提灯；招牌位悬挂窗内左上。",
        "· 物品栏 30+2 vs 现行统一 26+2、门/桌新坐标均待落地时写进 ui_layout；规则不改。",
    ], size=13.5, lh=30)

    footer(
        im,
        "02 · 柜台与矮柜特写 v5 — 外侧玻璃后 NPC 桌 + 内侧透视交易桌（右延）+ 独立矮柜",
        "左下为剖面示意（非游戏坐标）；外侧桌在玻璃后，内侧桌向右延伸放账本；物品栏 24×10=240 格（30+2）；只学结构，不搬美术。",
        "参考结构对比见 05 页 · 本页交易面板不展开",
    )
    out = OUT_DIR / "02-柜台与矮柜特写.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 03 物品栏特写 v2
def sheet_inventory_v2():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "03 · 物品栏特写 — 独立矮柜（24×10=240 格）＋ 容器窗",
        "InventoryCabinetView：浅透视顶板 + 竖直正面 24×10；参考格子数 24 列×10 行，按参考格距 32（30+2）对齐；与 CounterView 分离",
    )

    # ① 矮柜大图
    text(d, 60, 96, "① InventoryCabinetView：独立矮柜（竖立地面）", 20, TEXT, bold=True)
    pill(d, 60, 126, [("inventory_cabinet_bg #5A4E3E（新增）→ 换图键 inventory_cabinet_bg_sprite", 11.5, False, TEXT)])
    ox, oy, s = 60.0, 164.0, 1.1
    draw_cabinet(d, ox, oy, s)
    text(d, ox + 401 * s, oy + 9 * s, "矮柜顶板（浅透视）", 11, INK, bold=True, anchor="mm")
    text(d, 60, 578, "正面 24×10 = 240 格（参考同为 24×10）· cell 30 / gap 2 = 格距 32 → 766×318", 12, MUTED)
    text(d, 60, 598, "柜体 802×366 @ 561,714 · 顶板 18px 浅透视 · 与 CounterView 留约 24px 地面缝", 12, MUTED)
    text(d, 60, 618, "注意：现行全游戏格径 26+2（670×278）；本页按参考对齐格距，落地前需拍板是否全游戏改 30+2", 12, DIM)

    # ② 展示柜不变；招牌位移到窗口内左上（挂窗框）
    text(d, 60, 636, "② 展示柜不变；招牌位移到窗口左上（挂窗框）", 17, TEXT, bold=True)
    text(d, 60, 670, "ZoneView.display · 10×6", 12, TEXT, bold=True)
    dx, dy = 60, 694
    box(d, dx, dy, 278, 166, P["zone_display"], border=mix(P["zone_display"], TEXT, 0.32), radius=8)
    grid(d, dx, dy, 10, 6, P["zone_display"], scale=1.0)
    text(d, 360, 670, "ZoneView.signboard · 4×2", 12, TEXT, bold=True)
    text(d, 360, 694, "位置：交易窗口内左上（636,24,110×54）", 11.5, MUTED)
    text(d, 360, 714, "悬挂在窗框上，4×2；仍自带底板", 11.5, MUTED)
    text(d, 360, 734, "zone_signboard_bg #5A4C3C（新增）", 11, DIM)
    text(d, 60, 874, "展示柜 zone_display_bg 保持；招牌位 zone_signboard_bg 移到窗口左上；外侧（玻璃后）NPC 桌与内侧交易桌各一条 18×4 规则 2D 格带（见 01/02 页）。", 12, DIM)

    # ③ 容器窗
    text(d, 1020, 96, "③ 容器窗（8×8；背景/标题栏/网格，不变）", 20, TEXT, bold=True)
    text(d, 1020, 126, "窗口仍是 246×276：自己的背景（框）＋标题栏＋8×8 子网格；可多开/拖动/位置记忆", 12.5, MUTED)
    pill(d, 1020, 152, [("BagWindowView（8×8 容器，1.1×）", 11.5, True, TEXT)])
    draw_container_window(d, 1020, 178, 1.1, "旅行背包 8×8")
    pill(d, 1300, 152, [("TrashWindowView（8×8 垃圾桶，1.1×）", 11.5, True, TEXT)])
    draw_container_window(d, 1300, 178, 1.1, "垃圾桶 8×8")
    card(d, 1590, 178, 270, 304, "窗口尺寸（与代码一致）", [
        "窗宽 = cols×26",
        "       + (cols−1)×2 + 24",
        "窗高 = 42 + rows×26",
        "       + (rows−1)×2 + 12",
        "8×8 → 246×276",
        "标题栏 42px · 两侧 12px",
        "格子区 222×222",
        "",
        "窗口可多开、可拖动、",
        "位置记忆；规则状态仍",
        "留在 CounterScreen。",
    ], size=12, lh=23, pad=14, title_size=14)

    card(d, 1020, 505, 840, 252, "拖动与命中（本轮不改）", [
        "· 拖拽鬼影：L5 独立 Canvas（sortingOrder=500），挂根上，不属于任何组件。",
        "· 命中链：屏幕点 → 画布左上坐标 → ZoneMap / BagWin；拆组件后保持原样。",
        "· 容器窗：自己的背景（框）＋标题栏＋8×8 格子树；可多开、拖动、位置记忆。",
        "· 全游戏格径唯一 26px / gap 2；8×8 窗 = 246×276；矮柜正面同为 26/2。",
        "· Ctrl 快捷移动的最近窗口栈、窗口位置记忆，仍留在 CounterScreen 规则层。",
    ], size=13, lh=29)

    card(d, 1020, 776, 840, 280, "为什么把物品栏分出来（对照 05 页）", [
        "· 深空当铺结构：台面是一块透视桌面；物品格区是规则 2D 的 24×10（不是透视格）。",
        "· 改前：ZoneView.floor 24×10 像一块铺在地面的格区，和柜台共用 Desk/Backdrop。",
        "· 改后：InventoryCabinetView 独立根 + 独立背景；顶板浅透视 + 正面 24×10 = 240 格。",
        "· 柜台 CounterView 与矮柜之间留地面缝，拖放 / 命中 / 规则都不动。",
        "· 换图：inventory_cabinet_bg_sprite 换整张柜体；子色键只在纯色阶段使用。",
        "· 参考格距 32（30+2）与现行 26+2 的取舍见 02 页“实现注意”。",
    ], size=13, lh=29)

    footer(
        im,
        "03 · 物品栏特写 v4 — 独立矮柜 24×10=240 格 + 容器窗",
        "矮柜 1.1×；展示柜 1:1；招牌位已移入交易窗口左上（见 01 页）；容器窗 1.1×；24×10 来自参考数格，格距 32（30+2）。",
        "现行游戏格径 26+2 与参考 32 的取舍待拍板 · 数据源 ui_layout.json / ui_theme.json",
    )
    out = OUT_DIR / "03-物品栏特写.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- 05 对比页
def _marker(d, cx, cy, label):
    r = 11
    d.ellipse(R(cx - r, cy - r, 2 * r, 2 * r), fill=TAG_BG, outline=GOLD, width=1)
    text(d, cx, cy, label, 11, GOLD, bold=True, anchor="mm")


def _draw_ref_panel(d, x, y):
    """深空当铺结构重绘（只画结构：透视台面、前沿、竖直格区、服务窗）。"""
    box(d, x, y, 600, 337, (38, 42, 44), border=LINE, radius=8)
    # 墙面两侧的简单结构提示
    box(d, x + 16, y + 22, 58, 42, (55, 59, 61), radius=4)
    box(d, x + 16, y + 78, 58, 52, (55, 59, 61), radius=4)
    box(d, x + 524, y + 30, 60, 44, (55, 59, 61), radius=4)
    box(d, x + 524, y + 88, 60, 52, (55, 59, 61), radius=4)
    # 服务窗 + 立绘剪影
    box(d, x + 180, y + 20, 240, 140, (49, 55, 58), border=(96, 102, 104), radius=4, width=2)
    d.ellipse(R(x + 286, y + 44, 28, 28), fill=(38, 42, 44))
    d.rounded_rectangle(R(x + 258, y + 78, 84, 70), radius=22, fill=(38, 42, 44))
    # 窗口内台面（NPC 侧）：参考里服务窗底部的一截台面
    box(d, x + 190, y + 132, 220, 18, (150, 156, 145), radius=7)
    # 透视台面（后窄前宽）+ 厚前沿
    d.polygon([(x + 185, y + 150), (x + 425, y + 150), (x + 525, y + 225), (x + 90, y + 225)],
              fill=(110, 116, 106))
    d.line([(x + 185, y + 150), (x + 425, y + 150)], fill=(155, 160, 148), width=2)
    d.polygon([(x + 90, y + 225), (x + 525, y + 225), (x + 525, y + 235), (x + 90, y + 235)],
              fill=(82, 88, 81))
    # 台面前沿上的小设备带（结构点）
    box(d, x + 272, y + 222, 100, 14, (58, 62, 58), radius=2)
    for i in range(3):
        d.rectangle(R(x + 280 + i * 16, y + 226, 8, 6), fill=(120, 140, 120))
    # 台面下方的竖直格区：参考图实测 24 列 × 10 行 = 240 格，规则 2D
    box(d, x + 180, y + 241, 240, 94, (28, 34, 30), border=(122, 96, 74), radius=2)
    for c in range(24):
        for r in range(10):
            cx0 = x + 181 + c * 10
            cy0 = y + 242 + r * 9.4
            d.rectangle([cx0, cy0, cx0 + 8, cy0 + 7.4], outline=(52, 60, 54))
    # 序号
    _marker(d, x + 300, y + 34, "4")
    _marker(d, x + 420, y + 141, "5")
    _marker(d, x + 330, y + 172, "1")
    _marker(d, x + 300, y + 228, "2")
    _marker(d, x + 300, y + 288, "3")


def _draw_old_panel(d, x, y):
    """我们 v1 的简化结构：两个平面托盘 + 平铺物品栏 + 展开的交易面板。"""
    s = 600.0 / 1920.0

    def tx(v):
        return x + v * s

    def ty(v):
        return y + v * s

    d.rectangle(R(x, y, 600, 337), fill=P["backdrop"])
    # 状态卡 / 展示柜
    box(d, tx(250), ty(24), 240 * s, 190 * s, P["card"], radius=2)
    box(d, tx(200), ty(238), 278 * s, 166 * s, P["zone_display"], radius=2)
    # 服务窗 / 立绘 / 气泡
    box(d, tx(620), ty(4), 680 * s, 525 * s, P["window"], radius=3)
    box(d, tx(640), ty(24), 640 * s, 470 * s, P["portrait"], radius=2)
    box(d, tx(760), ty(300), 540 * s, 110 * s, P["bubble"], radius=2)
    # 台面 + 两块平面托盘
    box(d, tx(430), ty(470), 1130 * s, 610 * s, P["desk"], radius=3)
    box(d, tx(709), ty(418), 502 * s, 110 * s, P["zone_npc"], radius=2)
    box(d, tx(709), ty(550), 502 * s, 110 * s, P["zone_counter"], radius=2)
    # 平铺在下的物品栏 + 铃铛 / 道具
    box(d, tx(637), ty(790), 670 * s, 278 * s, P["zone_floor"], radius=2)
    box(d, tx(940), ty(656), 100 * s, 100 * s, PROP["bell"], radius=2)
    box(d, tx(1549), ty(16), 150 * s, 78 * s, PROP["sign"], radius=2)
    box(d, tx(1632), ty(852), 166 * s, 96 * s, PROP["ledger"], radius=2)
    box(d, tx(1612), ty(956), 176 * s, 92 * s, PROP["bedroll"], radius=2)
    box(d, tx(200), ty(900), 160 * s, 140 * s, PROP["trash"], radius=2)
    # 展开的交易面板（压在右侧）
    box(d, tx(1248), ty(96), 600 * s, 764 * s, P["panel"], border=mix(P["panel"], INK, 0.38), radius=3)
    box(d, tx(1270), ty(144), 556 * s, 34 * s, P["mode_bar"], radius=1)
    for i in range(4):
        d.rectangle(R(tx(1270), ty(236) + i * 22, 170, 7), fill=mix(P["panel"], INK, 0.30))
    box(d, tx(1270), ty(796), 556 * s, 40 * s, P["btn"], radius=1)
    d.rounded_rectangle(R(x, y, 600, 337), radius=8, outline=LINE, width=2)


def _draw_compare_table(d, x, y, widths, header, rows):
    total_w = sum(widths)
    hh = 30
    rh = 54
    d.rectangle(R(x, y, total_w, hh), fill=(43, 41, 35))
    cx = x
    for w, label in zip(widths, header):
        text(d, cx + 10, y + 15, label, 13, GOLD, bold=True, anchor="lm")
        cx += w
    yy = y + hh
    for idx, row in enumerate(rows):
        d.rectangle(R(x, yy, total_w, rh), fill=(32, 31, 27) if idx % 2 == 0 else (28, 27, 23))
        cx = x
        for w, cell in zip(widths, row):
            for li, line in enumerate(cell):
                text(d, cx + 10, yy + 13 + li * 22, line, 12, TEXT if (cx == x) else (MUTED if line == "—" else TEXT))
            cx += w
        d.line([(x, yy + rh), (x + total_w, yy + rh)], fill=LINE, width=1)
        yy += rh
    # 竖向分隔线
    cx = x
    for w in widths[:-1]:
        cx += w
        d.line([(cx, y), (cx, yy)], fill=LINE, width=1)
    d.rectangle(R(x, y, total_w, yy - y), outline=LINE, width=2)
    return yy


def sheet_compare_v2():
    im = new_canvas()
    d = ImageDraw.Draw(im)
    detail_header(
        d,
        "05 · 对比 — 深空当铺结构 vs 我们 v1 → v5",
        "外侧桌被玻璃遮挡 / 内侧桌透视放缓并右延放账本 / 整屏左门挂提灯 / 规则 2D 格子；参考格区 24 列×10 行=240 格、格距 32px",
    )

    panels = [(40, "深空当铺（结构重绘）"), (660, "我们 · 改前（v1 草图）"), (1280, "我们 · 改后（v5 主界面）")]
    for px, title in panels:
        text(d, px, 94, title, 18, TEXT, bold=True)

    _draw_ref_panel(d, 40, 124)
    _draw_old_panel(d, 660, 124)

    # 右图：直接用刚生成的 v2 主界面总图缩放
    src = Image.open(OUT_DIR / "01-主界面组件总图.png").convert("RGB")
    src = src.crop((0, 0, W, SH)).resize((600, 337), Image.LANCZOS)
    im.paste(src, (1280, 124))
    d.rounded_rectangle(R(1280, 124, 600, 337), radius=8, outline=LINE, width=2)

    text(d, 40, 472, "①透视外台面 ②前沿/机身 ③正面竖立 2D 格区 24×10 ④服务窗 ⑤窗口内台面", 11.5, MUTED)
    text(d, 660, 472, "柜台=两块平面托盘；物品栏=平铺 24×10；交易面板=常驻展开", 11.5, MUTED)
    text(d, 1280, 472, "外侧 NPC 桌(玻璃后) + 内侧交易桌(向右延伸入账本)；24×10 矮柜；整屏左门提灯；窗内招牌", 11.5, MUTED)

    text(d, 40, 516, "结构对比（只比布局与形态；美术 / 文案 / 数值一律不取）", 18, TEXT, bold=True)

    rows = [
        (["柜台形态"], ["外侧台面在玻璃后（透视）", "内侧透视台面角度较缓、厚前沿"], ["两块平面木托格区", "都在窗口外侧、同一平面"], ["外侧 NpcTableView（玻璃后）", "内侧 CounterView（透视放缓、向右延伸）"]),
        (["格数"], ["物品格区 24 列×10 行 = 240 格", "格距 32px（cell 30 + gap 2）"], ["柜台两区 18×4 ×2；物品栏 24×10", "现行统一 26px + gap 2"], ["物品栏 24×10 = 240 格（30+2，对齐参考）", "两桌各 18×4 = 72 格（26+2、规则 2D）"]),
        (["物品栏"], ["台面下方一块竖直格区", "像矮柜正面、面向玩家"], ["平铺在地面", "与柜台共用场景底色"], ["独立矮柜（顶板浅透视 + 正面 24×10）", "与内侧交易桌留地面缝"]),
        (["交易面板"], ["场景常驻", "从入口打开纸面面板"], ["主界面常驻展开", "600×764 压住右侧"], ["关闭不展开", "账本在内侧右延台面，点开才展开"]),
        (["要学的"], ["外侧桌被玻璃遮挡 / 内侧桌透视缓", "规则 2D 格区、格数先数清 24×10"], ["—"], ["CounterView 管内侧交易桌（右延）/ NpcTableView 管外侧 NPC 桌", "DoorView 整屏左门+提灯；招牌位悬挂窗内左上"]),
        (["不照搬"], ["美术 / 配色 / 文案 / 数值 / 装饰"], ["—"], ["只取结构，颜色仍走 ui_theme"]),
    ]
    _draw_compare_table(d, 40, 546, [170, 560, 560, 550],
                        ["维度", "深空当铺（结构）", "我们 · 改前（v1）", "我们 · 改后（v5）"], rows)

    text(d, 40, 908, "实现提示：格子全部按规则 2D 处理——柜台 18×4×2 与物品栏 24×10 都走现有屏幕点→格坐标的矩形命中，不需要透视反算。", 12.5, MUTED)
    text(d, 40, 930, "规格待定：参考物品栏格距 32px（30+2）；现行游戏统一格径 26+2（670×278）。落地前需拍板：全游戏统一改 30+2", 12.5, MUTED)
    text(d, 40, 952, "（牵动所有格区 / 容器窗 / 命中），或仅矮柜按参考、其余保持 26+2。", 12.5, MUTED)
    text(d, 40, 978, "拆分顺序不变：CounterView 管透视桌面，InventoryCabinetView 管独立矮柜；格子 / 物品 / 选中框继续 overlay；规则与 -selftest 不动。", 12.5, MUTED)
    text(d, 40, 1000, "主界面不展开交易面板（04 页才是窗口内部特写）；外侧桌在玻璃后、内侧桌右延放账本、整屏左门挂提灯、招牌位挂窗内左上。", 12.5, MUTED)

    footer(
        im,
        "05 · 对比 — 深空当铺结构 vs 我们 v1 → v5（外侧桌玻璃后 / 内侧桌放缓右延 / 整屏左门）",
        "左：只按参考截图重绘结构，不含其美术/文案/数值。来源：竞品分析/深空当铺/参考素材/90-界面与操作流/t0545s_5s__营业中.jpg（本机录屏抽帧）。",
        "2026-12-27 · 仅设计对齐，不进游戏资源与提交包",
    )
    out = OUT_DIR / "05-对比-深空当铺结构.png"
    im.save(out)
    return out


# ---------------------------------------------------------------- README v2
def write_readme_v2():
    L = []
    L.append("# 主界面组件草图 v5（A 案 · 每组件自带纯色背景）")
    L.append("")
    L.append("> 生成：`python Tools/render-component-sketch.py`（v5 生成器，复用 `Tools/_render_component_sketch_v1.py` 的绘图工具库）。")
    L.append("> 只读 `ui_layout.json` / `ui_theme.json`；不改游戏工程、不改配置表。")
    L.append("> **最新进度 / 换对话交接：看同目录 [`进度.md`](进度.md)。**")
    L.append("")
    L.append("## 五张图")
    L.append("")
    L.append("| 图 | 用途 |")
    L.append("|---|---|")
    L.append("| `01-主界面组件总图.png` | 主界面 v5：玻璃后的外侧 NPC 桌 + 透视放缓的内侧交易桌（向右延伸、右台面账本）+ **整屏左侧门**/提灯 + 窗内左上招牌 + 独立矮柜；**交易面板关闭** |")
    L.append("| `02-柜台与矮柜特写.png` | 外侧 NpcTableView（玻璃后）/ 内侧 CounterView / 独立矮柜 / 铃铛；剖面示意 + 实现注意 |")
    L.append("| `03-物品栏特写.png` | 独立矮柜 24×10=240 格（30+2，对齐参考格距）；展示柜/招牌位不变；容器窗 |")
    L.append("| `04-交互窗口特写.png` | 窗口内部特写（交易账本内部块 / 容器窗 / 机械窗 / 模态）；**不是主界面** |")
    L.append("| `05-对比-深空当铺结构.png` | 深空当铺（结构重绘）vs 我们 v1 vs v5；含格数核对表与实现提示 |")
    L.append("")
    L.append("## v5 改了什么（2026-12-27 四次修订）")
    L.append("")
    L.append("- **外侧桌（玻璃后）**：`NpcTableView`（`npc_table_bg`）放在服务窗玻璃后面（玻璃反光斜线 + 窗底压条 517..529 画在它前面）；透视桌面本身角度小；NPC 18×4 = 72 格，规则 2D @ (709,398)，502×110（26+2）；气泡上移到 (760,276,540×110)。")
    L.append("- **内侧桌（玩家侧）**：`CounterView` 透视角度放缓（参考深空当铺）：后缘 580..1480 @ y540 → 前沿 480..1640 @ y680；前沿厚 24、桌腿 (500,704) / (1590,704)；交易 18×4 = 72 格 @ (709,552) 规则 2D；**右延台面放账本** `LEDGER` (1344,574,166×96；关闭态) + 铃铛 (1228,552,92×92)。")
    L.append("- **左屏整扇门**：`DoorView` 占满屏幕左侧 (0..300 × 0..1080)，透视门框/门扇 + 门内壁暗条带（`door_inner_bg`，面板模块参考红框、只学结构）；提灯挂门板 (154,402,78×96) = 夜晚入口；左侧原有组件右移：StatCard (310,24)、Display (320,238)、Repute (310,432)、Trash (310,900)。")
    L.append("- **招牌位**：`ZoneView.signboard` 4×2 @ (636,24,110×54)，窗口内左上、悬挂窗框；旧左侧 (100,154) 作废。")
    L.append("- **格子决定沿用**：全部规则 2D，不透视；物品栏参考实测 24 列×10 行=240 格、格距 32px（30+2）；矮柜下移 10px → 外框 (561,724,802×356)，格区 766×318 @ (578,744)，与内侧桌留约 20px 地面缝。")
    L.append("- **主界面**：01 页**不展开交易面板**；面板内部块只在 04 页出现。")
    L.append("")
    L.append("> ⚠ **待拍板**：参考物品栏格距 32px（30+2）；现行游戏统一格径是 26+2（670×278，见 02 篇）。落地前需决定：全游戏统一改 30+2（会牵动所有格区、容器窗、命中与 selftest 数值），还是只把矮柜按参考对齐、其余保持 26+2。")
    L.append("")
    L.append("## 色键对照（纯色占位 → 以后换图）")
    L.append("")
    L.append("| 组件 | 层 | 用途 | 当前色键 | 纯色值 | 换图键 |")
    L.append("|---|---|---|---|---|---|")
    for name, layer, purpose, key, default, is_new, sprite in COMPONENTS:
        v = theme_value(key, default)
        mark = "（新增）" if is_new else ""
        L.append(f"| `{name}` | {layer} | {purpose} | `{key}` | `{v}`{mark} | `{sprite}` |")
    L.append("")
    L.append("子色键（只用于纯色阶段拼出组件形态，换成整图后可废弃）：")
    L.append("")
    L.append("| 色键 | 用途 | 纯色值 |")
    L.append("|---|---|---|")
    for key, purpose, default in SUBKEYS:
        L.append(f"| `{key}` | {purpose} | `{theme_value(key, default)}`（新增） |")
    L.append("")
    L.append("## 提案坐标（草图阶段；落地时写进 `ui_layout`）")
    L.append("")
    L.append("| 组件 | 坐标 / 几何 |")
    L.append("|---|---|")
    L.append("| `NpcTableView`（外侧/玻璃后） | 透视桌面四边形 (700,392)-(1220,392)-(1280,517)-(640,517)，前沿唇 517..527，窗底压条/玻璃覆盖其后；NPC 18×4 规则 2D (709,398)，502×110；背景 `npc_table_bg` |")
    L.append("| `CounterView`（内侧/玩家侧） | 桌面后缘 580..1480 @ y540；前沿 480..1640 @ y680（向右延伸、角度缓）；前沿厚 24；桌腿 (500,704,30×130) / (1590,704,30×130) |")
    L.append("| 交易柜台格带（规则 2D） | 18×4 @ (709,552)，502×110（26+2），72 格；叠在 `CounterView` 台面 |")
    L.append("| 账本 LEDGER | (1344,574,166×96)，放内侧右延台面（关闭态）；点开才摊开 600×764 交易面板 |")
    L.append("| `InventoryCabinetView` | 外框 (561,724,802×356)；顶板 18px（724..742）；面板 570..1352 @ y742..1070；格区 24×10 @ (578,744)，30+2 → 766×318；与内侧桌留约 20px 地面缝 |")
    L.append("| `DoorView` + 提灯 | 占满屏幕左侧 (0..300 × 0..1080) 的透视门框/门扇；门内壁暗带 + 4 个面板模块；提灯挂门板 (154,402,78×96)；`night_entry_btn` 入口 |")
    L.append("| `ZoneView.signboard` | 4×2 = (636,24,110×54)，窗口内左上、悬挂窗框；旧 (100,154) 作废 |")
    L.append("| 铃铛 | (1228, 552, 92×92)，内侧台面右侧；原 `btn_leave` 合并逻辑不变 |")
    L.append("| 左列组件（右移让位给门） | StatCard (310,24,240×190)；Display (320,238,278×166)；Repute (310,432,96×150)；Trash (310,900,160×140) |")
    L.append("")
    L.append("## 参考与边界")
    L.append("")
    L.append("- 参考帧：`竞品分析/深空当铺/参考素材/90-界面与操作流/t0545s_5s__营业中.jpg`（本机录屏抽帧；素材库不进 git）。")
    L.append("- 05 页只是**结构重绘**，没有嵌入参考图原图；美术、配色、文案、数值、装饰细节一律未取。")
    L.append("- 不把参考素材放进游戏资源或比赛提交包。")
    L.append("")
    L.append("## 实现提示")
    L.append("")
    L.append("- **格子命中**：所有格区都是规则 2D 矩形，沿用“屏幕点 → 格坐标”的现有 ZoneMap / BagWin 方式，**不需要透视反算**。桌面背景的透视只属于美术层。")
    L.append("- **两桌归属**：`NpcTableView` 管窗口外侧（玻璃后）NPC 18×4；`CounterView` 管窗口内侧交易 18×4 + 右延台面 + 账本落点；`InventoryCabinetView` 管矮柜；`DoorView` 管整屏左门与提灯入口；`ZoneView.signboard` 移入窗口。")
    L.append("- **账本/面板**：账本从底部按钮改到右延台面；点开/收起逻辑不变；主界面保持关闭态（04 页是窗口内部特写）。")
    L.append("- **格距规格**：参考 32（30+2） vs 现行 26+2 的取舍见上面的待拍板项；草图里物品栏按 32 画，柜台格带仍按 26 画。")
    L.append("- **组件归属原则**：各组件拥有自己的背景；格子/物品/选中框/文字继续挂 overlay；`ZoneMap` 与 selftest 行为不动。")
    L.append("- **换图**：只改 `ui_theme.xlsx` 的 `<bgKey>_sprite`，不改布局代码；`panel_bg_sprite` 仍是已有空键。")
    L.append("- **9-slice**：面板/纸面换图前先给 `PixelArtImporter` 补 sprite border；桌面/柜体一般整图 Simple。")
    L.append("")
    (OUT_DIR / "README.md").write_text("\n".join(L) + "\n", encoding="utf-8")


# ---------------------------------------------------------------- 入口
def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    outs = [
        sheet_overview_v2(),
        sheet_counter_v2(),
        sheet_inventory_v2(),
        B.sheet_windows(),          # 04：窗口内部特写（v1 绘制函数仍有效）
        sheet_compare_v2(),
    ]
    write_readme_v2()
    for o in outs:
        print(f"wrote {o.relative_to(ROOT)} ({o.stat().st_size} bytes)")
    print("wrote", (OUT_DIR / "README.md").relative_to(ROOT))


if __name__ == "__main__":
    main()
