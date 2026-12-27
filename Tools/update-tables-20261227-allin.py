# -*- coding: utf-8 -*-
"""2026-12-27 全员入表收尾（幂等）：
1) 删除已废弃的 21044 断腿的乞丐（npc 行；引用已改到 21045 醉丐）；
2) explorer.xlsx 的 art 列补 12 位佣兵立绘资源名（70001 玩家保持空）。
之后跑 python Tools/export-tables.py。
"""
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

# ---------- npc：删 21044 ----------
wb = load_workbook(os.path.join(DT, "npc.xlsx"))
ws = wb[wb.sheetnames[0]]
hdr = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
id_col = hdr.index("*id") + 1
to_del = [r for r in range(6, ws.max_row + 1) if str(ws.cell(r, id_col).value) == "21044"]
for r in reversed(to_del):
    ws.delete_rows(r, 1)
# 银环 / 赫伯 的 desc 里「没有立绘，用剪影占位」已过时（2026-12-27 立绘已在）
STALE = "；**没有立绘，用剪影占位**"
desc_col = hdr.index("desc") + 1
fixed = 0
for r in range(6, ws.max_row + 1):
    v = ws.cell(r, desc_col).value
    if isinstance(v, str) and STALE in v:
        ws.cell(r, desc_col).value = v.replace(STALE, "")
        fixed += 1
wb.save(os.path.join(DT, "npc.xlsx"))
print("npc：删除 21044 行数 =", len(to_del), "；清掉过时无立绘说明 =", fixed)

# ---------- explorer：12 位佣兵 art ----------
MERC_ARTS = {
    70011: "merc_garn",
    70012: "merc_ellie",
    70013: "merc_dom",
    70014: "merc_mia",
    70015: "merc_ron",
    70016: "merc_bal",
    70017: "merc_sheila",
    70018: "merc_noya",
    70019: "merc_guru",
    70020: "merc_serin",
    70021: "merc_tucker",
    70022: "merc_karn",
}
wb = load_workbook(os.path.join(DT, "explorer.xlsx"))
ws = wb[wb.sheetnames[0]]
hdr = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
id_col = hdr.index("*id") + 1
art_col = hdr.index("art") + 1
n = 0
for r in range(6, ws.max_row + 1):
    try:
        eid = int(ws.cell(r, id_col).value)
    except (TypeError, ValueError):
        continue
    if eid in MERC_ARTS:
        ws.cell(r, art_col).value = MERC_ARTS[eid]
        n += 1
wb.save(os.path.join(DT, "explorer.xlsx"))
print("explorer：写入 art 行数 =", n)
