# -*- coding: utf-8 -*-
"""⚠️ 已退役（2026-12-03）：版面的唯一源改成 策划/功能文档/01-店铺-交互原型.html。

留着这份脚本只因为它的画法（格子/物品/标签）还能参考；**不要再拿它出图**——
它的坐标与原型已经不一致，两条渲染链必然漂移。需要静态图时用：
    node Tools/check-prototype.cjs --out 策划/功能文档/图/01-店铺-主界面.png

下面是它原来的说明（历史）：

柜台界面图生成器 v5（代码画图）—— 按本人参考截图的场景比例重排，格子数与形状占格照《深空当铺》：

    上 · NPC 物品柜台   18 × 4（NPC 想卖的货 + 他刚买走的货）
    中 · 交易柜台       18 × 4（卖出与买入的**待结算**货都摆这里）
    下 · 主物品栏       24 × 10（店铺初始物品区，一个大格子，无页签）

**核心玩法：物品有形状、占多个格子、可旋转（Q／E）。** 图里用不同尺寸的色块表示占格。
基准 1920x1080。改规格就改这个文件，图与文档（01-店铺与交易.md §界面规格）一起改。

输出：策划/功能文档/图/01-店铺-主界面.png · 01-店铺-待结算.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

W, H = 1920, 1080

SCENE   = (30, 26, 24)
WALL    = (46, 39, 35)
WALL2   = (40, 34, 31)
COUNTER = (62, 52, 44)
SLOT    = (30, 26, 24)
SLOTL   = (74, 63, 52)
GOLD    = (186, 146, 52)
TXT     = (235, 228, 214)
MUTED   = (150, 140, 126)
DIM     = (104, 96, 86)
RED     = (150, 78, 72)
RED_L   = (250, 240, 230)
GREEN   = (86, 132, 82)
GREEN_D = (18, 32, 18)
BLUE    = (108, 140, 184)
INK     = (46, 42, 36)

# 物品形状的颜色
C_POTION  = (100, 150, 100)
C_DAGGER  = (145, 135, 122)
C_LAMP    = (182, 152, 82)
C_INGOT   = (172, 178, 188)
C_HIDE    = (150, 110, 70)
C_GEM     = (172, 92, 92)
C_BACKPACK= (92, 112, 152)
C_ITEM    = (120, 116, 106)

FONTS = [r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\msyhbd.ttc",
         r"C:\Windows\Fonts\simhei.ttf", r"C:\Windows\Fonts\simsun.ttc"]
FP = next((p for p in FONTS if os.path.exists(p)), None)
_c = {}


def font(size, bold=False):
    k = (size, bold)
    if k not in _c:
        path = FP
        if bold:
            for c in (r"C:\Windows\Fonts\msyhbd.ttc", r"C:\Windows\Fonts\simhei.ttf", FP):
                if c and os.path.exists(c):
                    path = c
                    break
        _c[k] = ImageFont.truetype(path, size, index=0)
    return _c[k]


def t(d, xy, s, size=28, fill=TXT, bold=False, anchor="la"):
    d.text(xy, s, font=font(size, bold), fill=fill, anchor=anchor)


def box(d, b, fill, outline=None, r=8, wd=2):
    d.rounded_rectangle(b, radius=r, fill=fill, outline=outline, width=wd if outline else 0)


def zone_label(d, x, y, name, sub=None):
    t(d, (x, y), name, 26, GOLD, True, "rm")
    if sub:
        t(d, (x, y + 28), sub, 18, MUTED, False, "rm")


def draw_grid(d, x0, y0, cols, rows, cell, gap, items, tag_x=None, tag_y=None, tag=None):
    """画一个格子区域。items = [(c, r, w, h, name, color, tag, tagcolor), ...]。
    物品按形状占 w×h 格（可旋转的另一种方向靠 Q/E，图里不展开）。"""
    for r in range(rows):
        for c in range(cols):
            x = x0 + c * (cell + gap)
            y = y0 + r * (cell + gap)
            box(d, (x, y, x + cell, y + cell), SLOT, SLOTL, r=2, wd=1)
    if tag:
        t(d, (tag_x, tag_y), tag, 18, GOLD, True, "lm")
    for it in items:
        c, r, w, h, name, color = it[0], it[1], it[2], it[3], it[4], it[5]
        tg = it[6] if len(it) > 6 else None
        tgc = it[7] if len(it) > 7 else GREEN
        x = x0 + c * (cell + gap)
        y = y0 + r * (cell + gap)
        wpx = w * cell + (w - 1) * gap
        hpx = h * cell + (h - 1) * gap
        box(d, (x, y, x + wpx, y + hpx), color, (150, 128, 88), r=4, wd=2)
        if name:
            t(d, (x + wpx // 2, y + hpx // 2), name, 14, (24, 20, 16), True, "mm")
        if tg:
            tw = 16 * len(tg) + 8
            box(d, (x + 2, y + 2, x + 2 + tw, y + 22), tgc, None, r=3)
            t(d, (x + 2 + tw // 2, y + 12), tg, 13, (16, 14, 12), True, "mm")


def scene(d):
    """参考截图比例：墙面、中央窗口、贯穿宽台面、底部主物品区。"""
    d.rectangle((0, 0, W, 600), fill=WALL)
    d.rectangle((0, 600, W, 790), fill=COUNTER)
    d.rectangle((0, 790, W, H), fill=SCENE)
    for x in range(120, W, 200):
        d.line((x, 0, x, 600), fill=WALL2, width=2)
    d.rectangle((0, 592, W, 604), fill=(116, 104, 94))
    d.rectangle((0, 604, W, 790), fill=(63, 54, 47))
    # 中央服务窗口，NPC 物品柜台贴在窗口下沿
    box(d, (535, 34, 1390, 500), (30, 26, 23), (104, 88, 70), r=8, wd=7)
    box(d, (559, 58, 1366, 468), (58, 60, 68), (76, 68, 60), r=4, wd=3)
    t(d, (960, 208), u"NPC 立绘", 32, (126, 124, 122), False, "mm")
    t(d, (960, 250), u"（占位）", 22, (104, 102, 100), False, "mm")
    box(d, (1020, 246, 1320, 282), (26, 22, 20), (88, 76, 62), r=5, wd=2)
    t(d, (1170, 264), u"药剂商 · 米拉", 21, TXT, True, "mm")
    box(d, (930, 290, 1340, 338), (34, 28, 25), (124, 100, 74), r=7, wd=3)
    t(d, (948, 314), u"「我看到了橱窗里的药水。」", 18, TXT, False, "lm")
    box(d, (500, 470, 1420, 604), (69, 59, 51), (128, 108, 88), r=4, wd=3)
    # 左上状态卡
    box(d, (40, 40, 370, 192), (26, 22, 19), (120, 100, 78), r=8, wd=2)
    t(d, (64, 62), u"1,240 μ", 42, (176, 220, 146), True, "lm")
    t(d, (64, 122), u"星期三 · 12月3日", 22, TXT, False, "lm")
    t(d, (64, 154), u"距交租还有 4 天", 22, GOLD, True, "lm")
    box(d, (0, 428, 54, 558), (60, 52, 45), (100, 88, 72), r=0, wd=2)
    for i, ch in enumerate(u"声望"):
        t(d, (27, 450 + i * 40), ch, 28, TXT, True, "mm")
    d.line((0, 800, W, 800), fill=(92, 76, 64), width=5)
    box(d, (1700, 950, 1890, 1055), (86, 70, 56), (126, 104, 80), r=10, wd=3)
    t(d, (1795, 1002), u"睡袋 · 结束一天", 23, TXT, True, "mm")
    t(d, (40, 1060), u"柜台 · 布局参考图（代码生成 · 非最终美术）", 20, DIM)


def buttons(d, n, live):
    bx, y = 1260, 612
    box(d, (bx, y, bx + 190, y + 42), GREEN if live else (72, 68, 60), (30, 26, 20), r=6, wd=2)
    t(d, (bx + 95, y + 21), u"结算（%d 件）" % n, 18,
      GREEN_D if live else (132, 124, 112), True, "mm")
    box(d, (bx + 198, y, bx + 278, y + 42), (196, 182, 156), (30, 26, 20), r=6, wd=2)
    t(d, (bx + 238, y + 21), u"对话", 16, INK, True, "mm")
    box(d, (bx + 286, y, bx + 366, y + 42), RED, (30, 26, 20), r=6, wd=2)
    t(d, (bx + 326, y + 21), u"赶走", 16, RED_L, True, "mm")


def summary(d, budget, sell_total, excess, pay):
    x0, y0, x1, y1 = 1260, 486, 1590, 604
    box(d, (x0, y0, x1, y1), (36, 30, 26), (120, 104, 78), r=7, wd=2)
    rows = ((u"客人剩余预算", budget, TXT),
            (u"卖出合计", sell_total, RED if excess else TXT))
    y = y0 + 17
    for lab, val, col in rows:
        t(d, (x0 + 14, y), lab, 16, MUTED, False, "lm")
        t(d, (x1 - 14, y), val, 16, col, True, "rm")
        y += 22
    t(d, (x0 + 14, y), excess or u"未超出预算", 13, GOLD if excess else MUTED, True, "lm")
    y += 22
    t(d, (x0 + 14, y), u"买入应付", 16, MUTED, False, "lm")
    t(d, (x1 - 14, y), pay, 16, TXT, True, "rm")


def frame(staged, npc_items, floor_items, budget, sell_total, excess, pay, n, live):
    """三块物品网格按参考截图位置排布，格数和物品形状保留。"""
    img = Image.new("RGB", (W, H), SCENE)
    d = ImageDraw.Draw(img)
    scene(d)
    # 上：NPC物品柜台嵌在窗口内下沿，NPC立绘与货物区互不遮挡。
    zone_label(d, 1390, 286, u"NPC物品柜台", u"18 × 4")
    draw_grid(d, 690, 332, 18, 4, 25, 2, npc_items)
    # 中：交易柜台18×4居中，左右分别留标签与操作信息区。
    zone_label(d, 480, 485, u"交易柜台", u"18 × 4 · 待结算")
    draw_grid(d, 620, 516, 18, 4, 25, 2, staged)
    if not staged:
        t(d, (880, 650), u"长按拖动 / Alt+左键 / 框选 → 送到中间 → 结算", 17, DIM, False, "mm")
    summary(d, budget, sell_total, excess, pay)
    buttons(d, n, live)
    # 下：主物品栏面板内完整显示24×10网格，不裁边。
    zone_label(d, 1625, 714, u"主物品栏", u"24 × 10 · 店铺初始物品区")
    draw_grid(d, 315, 742, 24, 10, 31, 2, floor_items)
    return img


def main():
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..",
                       "策划", "功能文档", "图")
    os.makedirs(out, exist_ok=True)

    # ① 主界面：台面空
    frame(
        staged=[],
        npc_items=[
            (1, 0, 1, 2, u"匕首", C_DAGGER),
            (4, 0, 2, 2, u"长明灯", C_LAMP),
            (9, 1, 2, 1, u"兽皮", C_HIDE),
            (14, 0, 1, 1, u"药水", C_POTION),
        ],
        floor_items=[
            (1, 1, 1, 1, u"药水", C_POTION),
            (3, 1, 1, 1, u"灯", C_LAMP),
            (6, 0, 1, 2, u"匕首", C_DAGGER),
            (9, 2, 2, 1, u"银锭", C_INGOT),
            (13, 1, 2, 1, u"兽皮", C_HIDE),
            (17, 4, 3, 3, u"背包", C_BACKPACK),
        ],
        budget=u"400 μ", sell_total=u"0 μ", excess=None, pay=u"0 μ",
        n=0, live=False,
    ).save(os.path.join(out, "01-店铺-主界面.png"), "PNG")

    # ② 待结算态：卖出 3 件（超预算）+ 买入 1 件
    frame(
        staged=[
            (1, 1, 1, 1, u"药水", C_POTION, u"卖", GREEN),
            (3, 1, 1, 1, u"药水", C_POTION, u"卖", GREEN),
            (6, 0, 2, 2, u"宝石", C_GEM, u"卖", GREEN),
            (10, 1, 2, 1, u"兽皮", C_HIDE, u"买", BLUE),
        ],
        npc_items=[
            (1, 0, 1, 2, u"匕首", C_DAGGER),
            (5, 0, 2, 2, u"长明灯", C_LAMP, u"买走", GREEN),
        ],
        floor_items=[
            (1, 1, 1, 1, u"药水", C_POTION),
            (6, 0, 1, 2, u"匕首", C_DAGGER),
            (9, 2, 2, 1, u"银锭", C_INGOT),
            (13, 1, 2, 1, u"兽皮", C_HIDE),
            (17, 4, 3, 3, u"背包", C_BACKPACK),
        ],
        budget=u"400 μ", sell_total=u"540 μ",
        excess=u"超出 140 → 实力 +14 · 声望 +1", pay=u"60 μ",
        n=4, live=True,
    ).save(os.path.join(out, "01-店铺-待结算.png"), "PNG")
    print("OK 01-店铺-主界面.png / 01-店铺-待结算.png")


if __name__ == "__main__":
    main()
