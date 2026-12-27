# -*- coding: utf-8 -*-
"""生成 策划/角色与势力设定/NPC设定汇总表.md（从 npc.xlsx / explorer.xlsx 读，不手抄）。"""
import json
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")
ART_DIR = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Npc_Draw")
OUT = os.path.join(ROOT, "策划", "角色与势力设定", "NPC设定汇总表.md")

FAC = {20001: "教廷", 20002: "商会", 20003: "贵族／宫廷", 20004: "街头", 20005: "卫兵／市政"}
arts = {f[:-4] for f in os.listdir(ART_DIR) if f.endswith(".png")}


def find_col(hdr, *names):
    for n in names:
        if n in hdr:
            return hdr.index(n)
    return None


wb = load_workbook(os.path.join(DT, "npc.xlsx"), data_only=True)
ws = wb[wb.sheetnames[0]]
hdr = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
rows = []
for r in ws.iter_rows(min_row=6, values_only=True):
    if r[0] is None:
        continue
    d = dict(zip(hdr, r))
    fid = None
    fx = d.get("faction_effects") or ""
    try:
        arr = json.loads(fx) if isinstance(fx, str) else fx
        if isinstance(arr, list) and arr:
            fid = arr[0].get("faction_id")
    except Exception:
        pass
    art = str(d.get("art") or "")
    rows.append({
        "id": d.get("*id"), "name": d.get("name"), "en": d.get("en_name") or "",
        "art": art, "desc": (d.get("desc") or "").strip(), "story": (d.get("story") or "").strip(),
        "regular": d.get("is_regular"), "faction": FAC.get(fid, "—"),
    })

lines = []
lines.append("# NPC 设定汇总表（2026-12-27 全员入表版）")
lines.append("")
lines.append("> 依据 `npc.xlsx` 自动汇出（`Tools/gen-npc-summary.py`）；覆盖 **49 位 NPC**")
lines.append("> （原 50 人，21044 断腿的乞丐 2026-12-25 已删）。佣兵 12 人在 `explorer.xlsx`，见文末附录。")
lines.append("> 立绘全部已入库并配表（`npc.art` / `explorer.art`）；玩家 70001 不出立绘（本人 2026-12-27 定）。")
lines.append("")
lines.append("| npc_id | 称呼 | 势力 | 类别 | 常客 | 立绘（资源名） | 一句话设定 | 视觉／口吻关键词 | 状态 |")
lines.append("|---|---|---|---|---|---|---|---|---|")
for x in rows:
    kind = "现有" if int(x["id"]) <= 21017 else "新增"
    reg = "是" if x["regular"] == 1 else "否"
    has = "有（`%s`）" % x["art"] if x["art"] in arts else "无"
    one = x["story"] or x["desc"]
    status = "已入库・已配表" if x["art"] in arts else "缺立绘"
    cells = [str(x["id"]), x["name"], x["faction"], kind, reg, has,
             one.replace("|", "／"), x["desc"].replace("|", "／"), status]
    lines.append("| " + " | ".join(cells) + " |")

lines.append("")
lines.append("## 附录：佣兵 12 人（`explorer.xlsx`）")
lines.append("")
lines.append("| explorer_id | 称呼 | 立绘（资源名） | 状态 |")
lines.append("|---|---|---|---|")
wb = load_workbook(os.path.join(DT, "explorer.xlsx"), data_only=True)
ws = wb[wb.sheetnames[0]]
hdr = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
for r in ws.iter_rows(min_row=6, values_only=True):
    if r[0] is None:
        continue
    d = dict(zip(hdr, r))
    if int(d["*id"]) < 70010:
        continue
    art = str(d.get("art") or "")
    lines.append("| %s | %s | %s | %s |" % (
        d["*id"], d.get("name"), ("`%s`" % art) if art else "—",
        "已入库・已配表" if art in arts else "缺立绘"))
lines.append("")
open(OUT, "w", encoding="utf-8").write("\n".join(lines) + "\n")
print("wrote", OUT, "npc rows", len(rows))
