# -*- coding: utf-8 -*-
"""2026-12-27：加立绘显示配置（一次性）。
1) 新建 npc_art_layout.xlsx（按立绘资源名的缩放/偏移覆盖）
2) ui_theme.xlsx 追加 4 个全局键：portrait_zoom / portrait_offset_x / portrait_offset_y / portrait_clip_y
3) 目录.xlsx 追加一行
幂等：已存在的键/行/文件不重复加。
"""
import os
from openpyxl import Workbook, load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TD = os.path.join(ROOT, "GameProj", "DataTables")

# ---------- 1) npc_art_layout.xlsx ----------
FIELDS = [
    ("*art", "立绘资源名", "string"),
    ("zoom", "在全局 portrait_zoom 上的倍率", "float"),
    ("offset_x", "水平偏移（px，正=右）", "int"),
    ("offset_y", "垂直偏移（px，正=下）", "int"),
    ("desc", "说明", "string"),
]
ROWS = [
    ("durin", 1, 0, -75, "1024×1150 画布（矮人半身）；头顶对齐标准位"),
    ("rudy", 1, 0, -4, "1024×1150 画布"),
    ("ruga", 1, 0, -10, "1024×1150 画布"),
    ("isabella_hunt", 1.12, 0, 2, "1024×1060 画布；略放大"),
]
path = os.path.join(TD, "npc_art_layout.xlsx")
if not os.path.exists(path):
    wb = Workbook(); ws = wb.active; ws.title = "npc_art_layout"
    ws.append(["FileName: npc_art_layout ｜ 立绘显示覆盖表"])
    ws.append([f for f, _c, _t in FIELDS])
    ws.append([c for _f, c, _t in FIELDS])
    ws.append([t for _f, _c, t in FIELDS])
    ws.append(["c"] * len(FIELDS))
    for r in ROWS: ws.append(list(r))
    wb.save(path); print("+ 新建 npc_art_layout.xlsx")
else:
    print("· npc_art_layout.xlsx 已存在，跳过")

# ---------- 2) ui_theme.xlsx ----------
THEME = [
    ("portrait_zoom", "立绘全局放大", "ratio", "1.8",
     "立绘高度 = portrait 框高 × 该值；1 = 完整立绘装进框，1.8 = 头到胸口的大半身（2026-12-27）"),
    ("portrait_offset_x", "立绘水平偏移", "px", "0", "在水平居中基础上平移（正=右）；个别立绘用 npc_art_layout 覆盖"),
    ("portrait_offset_y", "立绘垂直偏移", "px", "0", "在顶端对齐基础上平移（正=下）；个别立绘用 npc_art_layout 覆盖"),
    ("portrait_clip_y", "立绘下缘裁切线", "px", "418",
     "立绘只显示到这条线（一般=外侧 NPC 桌顶）；0 = 不额外裁，按 portrait 框底；个别立绘用 npc_art_layout 覆盖"),
]
tp = os.path.join(TD, "ui_theme.xlsx")
wb = load_workbook(tp); ws = wb[wb.sheetnames[0]]
have = {ws.cell(r, 1).value for r in range(6, ws.max_row + 1)}
for row in THEME:
    if row[0] in have:
        print("· ui_theme 已有", row[0]); continue
    ws.append(list(row)); print("+ ui_theme", row[0])
wb.save(tp)

# ---------- 3) 目录.xlsx ----------
cp = os.path.join(TD, "目录.xlsx")
wb = load_workbook(cp); ws = wb[wb.sheetnames[0]]
have = {ws.cell(r, 1).value for r in range(2, ws.max_row + 1)}
if "npc_art_layout" not in have:
    ws.append(["npc_art_layout", "立绘显示覆盖表",
               "个别立绘的缩放/偏移覆盖（按立绘资源名；缺行＝跟全局 ui_theme.portrait_*）",
               "npc_art_layout.xlsx", "Assets/Resources/Data/npc_art_layout.json"])
    print("+ 目录 npc_art_layout")
else:
    print("· 目录已有 npc_art_layout")
wb.save(cp)
print("done")
