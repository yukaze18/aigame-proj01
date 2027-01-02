# -*- coding: utf-8 -*-
"""2026-12-27：按本人反馈（2/4 合适，其余偏大）把立绘缩到同一脸宽，并对齐头顶。
更新 npc_art_layout.xlsx 与 ui_theme.portrait_offset_y。"""
import os
from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TD = os.path.join(ROOT, "GameProj", "DataTables")

ROWS = [
    ("mira", 0.72, 0, 3, "标准画布；脸偏大，缩到与 heber/lune 同脸宽"),
    ("merc_ron", 0.95, 0, 1, "标准画布；略缩"),
    ("durin", 0.62, 0, -40, "1024×1150 画布；脸偏大，缩小"),
    ("rudy", 0.75, 0, -1, "1024×1150 画布；缩小"),
    ("ruga", 0.67, 0, -3, "1024×1150 画布；缩小"),
    ("isabella_hunt", 0.73, 0, 5, "1024×1060 画布；缩小（原 1.12 再乘 0.65）"),
]
p = os.path.join(TD, "npc_art_layout.xlsx")
wb = load_workbook(p); ws = wb[wb.sheetnames[0]]
ws.delete_rows(6, ws.max_row - 5)
for r in ROWS: ws.append(list(r))
wb.save(p); print("npc_art_layout rows ->", len(ROWS))

tp = os.path.join(TD, "ui_theme.xlsx")
wb = load_workbook(tp); ws = wb[wb.sheetnames[0]]
for r in range(6, ws.max_row + 1):
    if ws.cell(r, 1).value == "portrait_offset_y":
        ws.cell(r, 4).value = "32"
        ws.cell(r, 5).value = "在顶端对齐基础上平移（正=下）；32 = 头顶落到 y≈95（与 08 方案 P 图一致）"
        print("portrait_offset_y -> 32")
wb.save(tp)
