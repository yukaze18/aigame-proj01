# -*- coding: utf-8 -*-
"""v6 功能按钮与物品位置方案图（2560x1080：左 1920x1080 位置框，右 640 清单）。

只画结构/位置/编号，不读取、不嵌入参考图。
本脚本不改 Tools/render-component-sketch.py，也不改游戏工程。
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import measure_v6 as M  # noqa: E402

ROOT = HERE.parents[1]
OUT = ROOT / "策划" / "主界面组件草图" / "08-功能按钮与物品方案.png"
W, H = 1920, 1080
FW = 2560

FUNC = M.CYAN
CONTAINER = "#9AD67C"
PROP = M.PROP_COLOR
DECOR = M.DIM
STRUCT = M.ACCENT

# (编号, 放什么, x, y, w, h, 作用, 类别, 是否自留)
PLAN = [
    (1, "门扇", 8, 20, 102, 1054, "夜间出口（配提灯）", "structure", False),
    (2, "服务窗", 636, 8, 657, 530, "对话翻页热区", "structure", False),
    (3, "空窗/街景位", 665, 51, 582, 459, "无玻璃；街景后叠（单独出图）", "structure", False),
    (4, "外侧 NPC 桌（长方形）", 640, 392, 640, 128, "NPC 长方形桌面", "structure", False),
    (5, "外侧格区", 709, 398, 502, 110, "NPC 18×4=72 格", "structure", False),
    (6, "内侧交易桌", 400, 540, 1520, 132, "玩家台面", "structure", False),
    (7, "内侧格区", 709, 540, 502, 110, "交易 18×4=72 格", "structure", False),
    (8, "矮柜/物品栏柜体", 572, 730, 776, 328, "柜体上沿承托内桌；下半部为物品栏框", "structure", False),
    (9, "矮柜格区", 577, 735, 766, 318, "主物品栏 24×10=240", "structure", False),
    (10, "挂历（状态卡）", 365, 52, 220, 138, "日期/租金；点日期开日程", "function", False),
    (11, "钱箱/现金牌", 235, 135, 121, 56, "现金数显（被动）", "function", False),
    (12, "玻璃展示柜", 235, 235, 290, 218, "展示 10×6（290 宽）", "function", False),
    (13, "门边提灯", 32, 300, 70, 180, "夜间行动（打烊后可点）", "function", False),
    (14, "声望绿钮", 1322, 245, 65, 65, "打开声望/派系", "function", False),
    (15, "声望数显", 1395, 226, 88, 86, "声望等级/数值", "function", False),
    (16, "立式账本架", 1315, 362, 175, 215, "翻开交易面板", "function", False),
    (17, "旧地图挂布", 1640, 126, 174, 216, "装饰（不可点）", "decor", False),
    (19, "留声机/旧收音机", 1738, 495, 172, 115, "装饰（不可点）", "decor", False),
    (22, "大铺盖包（21+22合并）", 1393, 700, 522, 380, "结束今天", "function", False),
    (23, "垃圾桶", 386, 714, 144, 286, "垃圾桶 8×8 窗", "function", False),
    (24, "服务铃", 1263, 625, 63, 50, "下一位/送客；热区放大", "function", False),
    (25, "桌面文具杂物", 1338, 596, 95, 70, "装饰（不可点）", "decor", False),
    (26, "营业木牌", 1380, 95, 140, 80, "开业/打烊（自留位）", "function", True),
    (27, "悬挂木牌（4×2）", 660, 66, 110, 54, "4×2 招牌物品格（自留）", "function", True),
    (28, "候客牌", 1530, 108, 100, 40, "候客 N（26 旁，自留）", "function", True),
]

TAGS = {
    1: (20, 32), 2: (648, 20), 3: (700, 140), 4: (680, 404), 5: (721, 410),
    6: (412, 552), 7: (721, 552), 8: (552, 742), 9: (589, 747),
    10: (377, 64), 11: (247, 147), 12: (247, 247), 13: (44, 312),
    14: (1334, 257), 15: (1407, 238), 16: (1327, 374), 17: (1652, 138),
    19: (1750, 507), 22: (1405, 712), 23: (398, 726), 24: (1275, 637), 25: (1350, 608),
    26: (1392, 107), 27: (750, 80), 28: (1542, 120),
}

KIND_COLOR = {"structure": STRUCT, "function": FUNC, "container": CONTAINER, "prop": PROP, "decor": DECOR}
KIND_CN = {"structure": "结构", "function": "功能", "container": "容器", "prop": "场景道具", "decor": "装饰"}


def draw_hanging_sign(d):
    """Window top-left hanging wooden signboard, below the top frame (660,66 110x54)."""
    # nail on the frame + two ropes down to the plaque face
    d.line([(715, 44), (668, 66)], fill="#3E2C1F", width=2)
    d.line([(715, 44), (762, 66)], fill="#3E2C1F", width=2)
    d.ellipse([711, 38, 719, 46], fill="#3A2E25", outline=M.FRAME_LINE, width=1)
    # rough wooden plaque, hanging below the top frame band (frame band ends at y=51)
    d.polygon([(661, 68), (665, 66), (765, 66), (769, 68), (770, 73), (770, 116), (767, 120), (663, 120), (660, 116), (660, 73)],
              fill="#6E4E37", outline=M.FRAME_LINE, width=2)
    d.line([(665, 69), (765, 69)], fill="#A67A52", width=1)
    d.line([(672, 82), (758, 80)], fill="#4A3525", width=1)
    d.line([(668, 94), (764, 92)], fill="#4A3525", width=1)
    d.line([(676, 106), (756, 104)], fill="#4A3525", width=1)


def draw_base(d):
    # 门
    d.polygon(M.DOOR_POLY, fill=M.DOOR)
    d.line(M.DOOR_POLY + [M.DOOR_POLY[0]], fill=M.DOOR_LINE, width=3)
    for yy in range(120, 960, 64):
        d.line([(16, yy), (104, yy - 28)], fill="#5E4A3F", width=1)
    d.line([(M.DOOR_JAMB_RIGHT, 0), (M.DOOR_JAMB_RIGHT, 940)], fill=DECOR, width=2)
    # 窗框 + 空窗/街景位（无玻璃）
    fx, fy, fw, fh = M.WINDOW_FRAME
    d.rectangle([fx, fy, fx + fw - 1, fy + fh - 1], fill=M.FRAME, outline=M.FRAME_LINE, width=3)
    gx, gy, gw, gh = M.GLASS
    d.rectangle([gx, gy, gx + gw - 1, gy + gh - 1], fill="#34444C", outline=M.FRAME_LINE, width=2)
    draw_hanging_sign(d)
    # 外侧桌
    M.draw_outer_table(d)
    ogx, ogy, ogc, ogr, ocell, ogap = M.OUTER_GRID
    M.draw_grid(d, ogx, ogy, ogc, ogr, ocell, ogap, M.GRID_FILL, M.GRID_LINE)
    # 内侧桌 + 前沿 + 台下暗带
    d.polygon(M.INNER_TABLE_POLY, fill=M.TABLE_FILL)
    d.line(M.INNER_TABLE_POLY + [M.INNER_TABLE_POLY[0]], fill=M.TABLE_LINE, width=2)
    lx, ly, lw, lh = M.INNER_LIP
    d.rectangle([lx, ly, lx + lw - 1, ly + lh - 1], fill=M.TABLE_LIP, outline="#6E735F", width=1)
    d.line([(400, 673), (1920, 673)], fill="#2A2622", width=3)
    d.rectangle([400, 674, 1920, 724], fill="#1E1C1A")
    igx, igy, igc, igr, icell, igap = M.INNER_GRID
    M.draw_grid(d, igx, igy, igc, igr, icell, igap, M.GRID_FILL, M.GRID_LINE)
    # 矮柜柜体：上沿 y=672 接住内桌前沿，承托桌板
    d.rectangle([572, 672, 1348, 1057], fill=M.CAB_FILL, outline=M.CAB_BORDER, width=4)
    d.rectangle([572, 672, 1348, 730], fill="#3A3531", outline=M.CAB_BORDER, width=2)
    d.line([(572, 730), (1348, 730)], fill=M.CAB_BORDER, width=2)
    # 矮柜物品栏框 + 格区
    bx, by, bw, bh = M.CABINET_OUTER
    d.rectangle([bx, by, bx + bw - 1, by + bh - 1], fill=M.CAB_FILL, outline=M.CAB_BORDER, width=4)
    bgrx, bgry, bgc, bgr, bcell, bgap = M.CABINET_GRID
    M.draw_grid(d, bgrx, bgry, bgc, bgr, bcell, bgap, M.CAB_CELL, M.CAB_LINE)


def build():
    im = Image.new("RGB", (FW, H), M.BG)
    d = ImageDraw.Draw(im)
    for x in range(0, W + 1, 50):
        c = "#262421" if x % 100 else "#2D2A26"
        d.line([(x, 0), (x, H)], fill=c, width=1)
    for y in range(0, H + 1, 50):
        c = "#262421" if y % 100 else "#2D2A26"
        d.line([(0, y), (W, y)], fill=c, width=1)
    draw_base(d)

    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    for n, item, x, y, w, h, func, kind, self_kept in PLAN:
        if kind == "structure":
            continue
        if kind == "function":
            fill, line = (121, 196, 189, 32), FUNC
        elif kind == "container":
            fill, line = (154, 214, 124, 42), CONTAINER
        elif kind == "prop":
            fill, line = (229, 139, 90, 28), PROP
        else:
            fill, line = (142, 132, 114, 18), DECOR
        od.rectangle([x, y, x + w - 1, y + h - 1], fill=fill, outline=line, width=3 if kind in ("function", "container") else 2)
        if kind == "decor":
            M.dashed_rect(od, (x, y, w, h), line, width=2, dash=10, gap=7)
    left = Image.alpha_composite(im.crop((0, 0, W, H)).convert("RGBA"), ov).convert("RGB")
    im.paste(left, (0, 0))

    for n, item, x, y, w, h, func, kind, self_kept in PLAN:
        M.tag(d, n, TAGS[n], KIND_COLOR[kind])

    # 右侧清单
    d.rectangle([W, 0, FW, H], fill="#211E1C")
    d.line([(W, 0), (W, H)], fill="#4A4238", width=2)
    M.label(d, (W + 24, 18), ["功能按钮与物品位置方案 · 1920×1080"], size=24, bold=True)
    M.label(d, (W + 24, 54), ["左：位置编号 ｜ 右：放什么 / 做什么（总图 2560×1080）"], size=13, color=M.MUTED)
    # 色标
    ky = 86
    kx = W + 24
    for txt, col in [("结构", STRUCT), ("功能", FUNC), ("场景道具", PROP), ("装饰", DECOR)]:
        d.rectangle([kx, ky + 5, kx + 10, ky + 15], fill=col)
        d.text((kx + 16, ky), txt, font=M.f(13), fill=M.MUTED)
        kx += 16 + len(txt) * 14 + 14

    def rows(x0, y0, items):
        ry = y0
        for n, item, x, y, w, h, func, kind, self_kept in items:
            col = KIND_COLOR[kind]
            d.rectangle([W + 24, ry + 6, W + 31, ry + 13], fill=col)
            star = "*" if self_kept else ""
            d.text((W + 38, ry), f"{n:02d} {item}{star}", font=M.f(14), fill=M.TEXT)
            d.text((W + 230, ry), func, font=M.f(13), fill=M.MUTED)
            ry += 22
        return ry

    sy = 122
    M.label(d, (W + 24, sy), ["结构 01–09"], size=16, bold=True, color=STRUCT)
    ry = rows(W + 24, sy + 28, PLAN[:9])
    M.label(d, (W + 24, ry + 10), ["功能 / 装饰 10–28"], size=16, bold=True, color=FUNC)
    ry = rows(W + 24, ry + 38, PLAN[9:])

    ny = max(ry + 16, 878)
    M.label(d, (W + 24, ny), [
        "03 空窗/街景位：无玻璃；街景后续单独出图",
        "08 矮柜柜体上沿接内桌前沿，承托桌板；09 格区叠柜体下半部",
        "18 卷轴箱删除；20 算盘台删除；21 魔锅并入 22 大铺盖包",
        "22 大铺盖包 1393,700,522×380；桌面/地面可点件为前景，背景留空",
        "12 展示柜 290×218；10×6@26+2 居中；26–28 自留位；本图不嵌原图",
        "27 招牌位：牌面下移到窗框下 y=66，挂绳连到窗框 y=42；4×2 格叠牌面",
    ], size=12, color=M.MUTED, spacing=4)
    return im


if __name__ == "__main__":
    OUT.parent.mkdir(parents=True, exist_ok=True)
    build().save(OUT)
    print(OUT)
