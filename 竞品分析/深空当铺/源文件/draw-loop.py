# -*- coding: utf-8 -*-
"""绘制《深空当铺》核心循环结构图（Pillow 手工绘制）v2
修正：左栏卡片溢出、时钟卡副标题被切、时间轴标签重叠
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont

W, H = 2200, 1520
OUT = os.path.join("竞品分析", "深空当铺", "图", "核心循环结构图.png")

FONT_CANDIDATES = [
    "C:/Windows/Fonts/msyh.ttc",
    "C:/Windows/Fonts/msyhbd.ttc",
    "C:/Windows/Fonts/simhei.ttf",
    "C:/Windows/Fonts/simsun.ttc",
]

def load_font(size, bold=False):
    order = FONT_CANDIDATES[1:2] + FONT_CANDIDATES[:1] + FONT_CANDIDATES[2:] if bold else FONT_CANDIDATES
    for p in order:
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                continue
    return ImageFont.load_default()

F_TITLE = load_font(52, True)
F_SUB = load_font(26)
F_PANEL = load_font(32, True)
F_CARD = load_font(27, True)
F_BODY = load_font(22)
F_SMALL = load_font(19)
F_TINY = load_font(17)
F_NODE = load_font(29, True)

INK = "#1F2A37"
MUTED = "#5A6B7B"
LINE = "#C3D0DD"
PANEL_BG = "#F8FAFC"
ACCENT = "#2F6FA8"

img = Image.new("RGB", (W, H), "#FFFFFF")
d = ImageDraw.Draw(img)


def txt(xy, s, font, fill=INK, anchor="la"):
    d.text(xy, s, font=font, fill=fill, anchor=anchor)


def panel(box, title):
    x0, y0, x1, y1 = box
    d.rounded_rectangle(box, radius=18, fill=PANEL_BG, outline=LINE, width=2)
    txt((x0 + 24, y0 + 18), title, F_PANEL, ACCENT)
    return y0 + 74


def card(box, title, lines, fill, border):
    d.rounded_rectangle(box, radius=14, fill=fill, outline=border, width=2)
    x0, y0 = box[0], box[1]
    txt((x0 + 18, y0 + 14), title, F_CARD, INK)
    y = y0 + 50
    for ln in lines:
        txt((x0 + 18, y), ln, F_BODY, MUTED)
        y += 28
    return y


def arrow(x1, y1, x2, y2, color=ACCENT, w=4, head=15):
    d.line([x1, y1, x2, y2], fill=color, width=w)
    ang = math.atan2(y2 - y1, x2 - x1)
    for s in (-1, 1):
        a = ang + s * 2.5
        d.line([x2, y2, x2 + head * math.cos(a), y2 + head * math.sin(a)], fill=color, width=w)


# ── 标题 ──────────────────────────────────────────────────────
txt((50, 34), "《深空当铺：可能是偷的》核心循环结构图", F_TITLE, INK)
txt((52, 104), "核心循环 × 四个关键机制 × 固定日程线　｜　数据版本 v1.0.0.12（2026-11-08）",
    F_SUB, MUTED)

# ── 左：四个不确定源 ──────────────────────────────────────────
L_BOX = (50, 160, 600, 930)
y = panel(L_BOX, "四个关键机制")
uncertain = [
    ("鉴定：靠对比判真假", ["只有顾客卖货给你时才用", "判假靠可当场核对的硬规则", "熟练后退化成查表"], "#EAF3FB", "#7FB3D5"),
    ("客源分三类", ["剧情固定客：按天数来", "功能激活客：要先解锁", "每日随机客：纯概率"], "#EAF3FB", "#7FB3D5"),
    ("延迟结算的风险", ["赃物热度 / 犯罪档案", "把「今晚赚快钱」与", "「六晚后的后果」切开"], "#FDF2E9", "#E0A96D"),
    ("固定日程", ["事件按天数硬插入", "第 4 / 10 / 13 / 24 / 38 天", "不看玩家脸色"], "#FDF2E9", "#E0A96D"),
]
for t, ls, f, b in uncertain:
    h = 64 + 28 * len(ls)
    card((L_BOX[0] + 22, y, L_BOX[2] - 22, y + h), t, ls, f, b)
    y += h + 16

# ── 中：核心循环 ──────────────────────────────────────────────
C_BOX = (630, 160, 1530, 930)
panel(C_BOX, "核心循环：1 天 = 1 圈")

nodes = [
    ("布展", (920, 224, 1230, 356), "#FFF2CC", "#D6A200",
     ["开门前必须完成", "开门后放入无效", "决定当日客群档次"]),
    ("营业", (1195, 444, 1505, 576), "#E2EFDA", "#70AD47",
     ["顾客分收购 / 出售 / 兼有", "也有先卖给你再买的", "时间静止、无 QTE"]),
    ("打烊", (920, 660, 1230, 792), "#E2EFDA", "#70AD47",
     ["决定哪些东西要藏起来", "违禁品裸放＝当天被查"]),
    ("夜", (655, 444, 965, 576), "#FFF2CC", "#C0553B",
     ["处理生产（过夜结算）", "可出门：采购（扩张期刚需）", "拾荒只是添头"]),
]
for name, box, f, b, ls in nodes:
    d.rounded_rectangle(box, radius=14, fill=f, outline=b, width=3)
    cx = (box[0] + box[2]) / 2
    txt((cx, box[1] + 16), name, F_NODE, INK, anchor="ma")
    yy = box[1] + 54
    for ln in ls:
        txt((cx, yy), ln, F_SMALL, MUTED, anchor="ma")
        yy += 26

arrow(1175, 356, 1252, 440)
txt((1245, 386), "开门", F_SMALL, ACCENT, anchor="mm")
arrow(1252, 580, 1175, 658)
txt((1245, 606), "逐笔", F_SMALL, ACCENT, anchor="mm")
arrow(975, 656, 898, 582)
txt((880, 612), "入夜", F_SMALL, ACCENT, anchor="mm")
arrow(898, 440, 975, 360)
txt((880, 384), "次日", F_SMALL, ACCENT, anchor="mm")

d.ellipse((975, 468, 1185, 572), fill="#FFFFFF", outline=LINE, width=2)
txt((1080, 486), "1 圈 = 1 个游戏日", F_SMALL, INK, anchor="ma")
txt((1080, 512), "每 7 圈交租（只涨不跌）", F_TINY, MUTED, anchor="ma")
txt((1080, 538), "买断也要等房东", F_TINY, "#C0553B", anchor="ma")

# ── 右：四种时钟 + 关键约束 ───────────────────────────────────
R_BOX = (1560, 160, 2150, 930)
y = panel(R_BOX, "四个时间尺度")
clocks = [
    ("一单生意", "10–60 秒　｜　即时反馈"),
    ("一天", "数分钟　｜　当夜结算"),
    ("一周房租", "约半小时　｜　周日结算"),
    ("最后买断", "数十小时　｜　结局"),
]
for t, s in clocks:
    d.rounded_rectangle((R_BOX[0] + 22, y, R_BOX[2] - 22, y + 66), radius=10,
                        fill="#EEF4FA", outline="#C3D0DD", width=2)
    txt((R_BOX[0] + 40, y + 10), t, F_CARD, INK)
    txt((R_BOX[0] + 40, y + 40), s, F_SMALL, MUTED)
    y += 76

y += 14
txt((R_BOX[0] + 22, y), "关键约束数字", F_CARD, ACCENT)
y += 42
facts = [
    "房租：200 → 835（第 217 天）",
    "房契：12,000（第 50 天前固定）",
    "许可证：1,500 / 周（第 38 天起）",
    "自动售货机：413 / 晚",
    "赃物热度：每晚 −18",
    "加价成功率：100 − 2 × 加价%",
    "声望上限：200",
]
for f in facts:
    d.ellipse((R_BOX[0] + 28, y + 8, R_BOX[0] + 38, y + 18), fill=ACCENT)
    txt((R_BOX[0] + 48, y), f, F_BODY, MUTED)
    y += 33

# ── 下：硬日程时间轴 ─────────────────────────────────────────
T_BOX = (50, 960, 2150, 1420)
panel(T_BOX, "固定日程线：事件和顾客都有固定日期（不看玩家脸色）")

AX_Y = 1230
AX_X0, AX_X1 = 150, 2080
BREAK = 1250
d.line([AX_X0, AX_Y, AX_X1, AX_Y], fill="#8FA6BC", width=4)
for x in (AX_X0, AX_X1):
    d.line([x, AX_Y - 9, x, AX_Y + 9], fill="#8FA6BC", width=4)


def day_to_x(day):
    if day <= 60:
        return AX_X0 + (day / 60.0) * (BREAK - AX_X0)
    return BREAK + ((day - 60) / 170.0) * (AX_X1 - BREAK)


d.line([BREAK - 14, AX_Y - 16, BREAK + 14, AX_Y + 16], fill="#C0553B", width=4)
d.line([BREAK + 14, AX_Y - 16, BREAK - 14, AX_Y + 16], fill="#C0553B", width=4)
txt((BREAK, AX_Y + 28), "比例已压缩（左段第 0–60 天 / 右段第 60–230 天）", F_TINY, MUTED, anchor="ma")
txt((1640, AX_Y + 28), "房东每 7 天来一次：房契只能向他买", F_TINY, "#C0553B", anchor="ma")

# (day, head, body, sub, side, row)   side 1=轴上方, -1=轴下方
events = [
    (4,     "第 4 天",      "保险出现",              "不买：首夜遭窃 38% 起",        1,  0),
    (13,    "第 13 天",     "第一个改造体",          "之后每 6–8 天来一个",          1,  1),
    (24,    "第 24 天",     "许可证提醒",            "导师预告",                     1,  0),
    (49.6,  "第 49 / 50 天", "房租 266 ｜ 房契开始涨价", "第 50 天后每日 +25 ~ +50",   1,  2),
    (96,    "第 96 天（一手实测）", "实际买断日", "房契 14,300；拖延增量约 4,188",   1,  2),
    (10,    "第 10 天",     "清洁服务解锁",          "连续两晚不买即掉吸引力",       -1, 0),
    (18,    "第 18 天",     "第二个改造体",          "误杀＝掉四个派系声望",         -1, 1),
    (38,    "第 38 天",     "许可证每周上门",        "500 / 1,500 / 2,000 / 3,000",  -1, 0),
    (217,   "第 217 天",    "房租 835",              "200 → 835 用掉 30 周",         -1, 0),
]

BOX_W = 280
for day, head, body, sub, side, r in events:
    x = day_to_x(day)
    d.ellipse((x - 7, AX_Y - 7, x + 7, AX_Y + 7), fill=ACCENT)
    if side == 1:
        ly = 1040 + r * 50
        d.line([x, AX_Y - 10, x, ly + 68], fill="#B9C9D8", width=2)
        col = ACCENT
    else:
        ly = 1285 + r * 50
        d.line([x, AX_Y + 10, x, ly], fill="#B9C9D8", width=2)
        col = "#C0553B"
    cx = min(max(x, 60 + BOX_W / 2), W - 60 - BOX_W / 2)
    txt((cx, ly), head, F_TINY, col, anchor="ma")
    txt((cx, ly + 22), body, F_SMALL, INK, anchor="ma")
    txt((cx, ly + 48), sub, F_TINY, MUTED, anchor="ma")

txt((50, 1450), "数据来源：公开攻略站 probablystolen.fit（玩家聚合，与开发商 / 发行商无隶属关系）＋ 玩家实测行为记录。"
                "详见《深空当铺-核心循环拆解.md》。",
    F_TINY, "#8394A4")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT, "PNG")
print("saved:", OUT, img.size)
