# -*- coding: utf-8 -*-
"""2026-12-22 本人拍板的设定/表口径修正（可重复运行，按 id 覆盖）。

1. npc：小刃 21003／露恩 21004／布兰特 21012／鲁迪 21015 的 is_regular 置 1（补成常客，进常客回访池）；
        赫伯 21009 的 desc 去掉已退休的 want_kind=product 说法。
2. event：61026「赫伯想买一件趁手武器」的 npc_id 21002 → 21009（赫伯）。
3. item：新增 30050「烈酒」（food，常备货；鸦「老样子」）。
4. global.init_items：开局 2 瓶 30001 醒神药水 → 2 瓶 30050 烈酒。
5. event 61051／dialogue 17012／dialogue_line 19013–19018：鸦「老样子」统一为烈酒。
6. dialogue_line：把「这药」改成「这酒」、「药瓶」改成「酒瓶」。

改完必须跑 python Tools/export-tables.py。
"""
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def load(name):
    wb = load_workbook(os.path.join(TABLE_DIR, name))
    ws = wb.active
    headers = [str(c.value) if c.value is not None else "" for c in ws[2]]
    return wb, ws, headers


def find_row(ws, id_value):
    for row in range(6, ws.max_row + 1):
        if str(ws.cell(row=row, column=1).value) == str(id_value):
            return row
    return None


def set_col(ws, headers, row, header, value):
    ws.cell(row=row, column=headers.index(header) + 1, value=value)


def upsert_by_id(path, rows):
    wb, ws, headers = load(path)
    changed = 0
    for id_value, values in rows:
        row = find_row(ws, id_value)
        if row is None:
            print(f"[跳过] {path}: 找不到 id={id_value}")
            continue
        for header, value in values.items():
            set_col(ws, headers, row, header, value)
        changed += 1
    wb.save(os.path.join(TABLE_DIR, path))
    print(f"[完成] {path}: {changed} 行")


# 1. npc --------------------------------------------------------------
npc_rows = [
    ("21003", {"is_regular": 1}),
    ("21004", {"is_regular": 1}),
    ("21012", {"is_regular": 1}),
    ("21015", {"is_regular": 1}),
]
helper_desc = "出手阔绰的富商：05 篇展示柜招来的买家客（专挑成品，按事件指定 want_kind／want_tags）；**没有立绘，用剪影占位**"
npc_rows.append(("21009", {"desc": helper_desc}))
upsert_by_id("npc.xlsx", npc_rows)

# 2. event 61026 -----------------------------------------------------
upsert_by_id("event.xlsx", [("61026", {"npc_id": 21009})])

# 3. item 30050 烈酒 --------------------------------------------------
wb, ws, headers = load("item.xlsx")
if find_row(ws, "30050") is None:
    src = find_row(ws, "30001")
    if src is None:
        raise SystemExit("找不到 30001 醒神药水，无法复制行")
    new_row = []
    for col in range(1, ws.max_column + 1):
        c = ws.cell(row=src, column=col)
        new_row.append(c.value)
    ws.append(new_row)
    row = ws.max_row
    values = {
        "*id": 30050,
        "name": "烈酒",
        "en_name": "liquor",
        "kind": "food",
        "craft_id": 0,
        "level": 1,
        "size": "1x1",
        "slot_kinds": "floor,counter,display",
        "price_sell": 20,
        "price_buy": 15,
        "price_fake": 0,
        "quality_id": 33002,
        "unlock_proficiency_id": 0,
        "stack": 5,
        "art": None,
        "desc": "最便宜的烈酒；瓶装常备货。",
        "price_base": 20,
    }
    for header, value in values.items():
        if header in headers:
            set_col(ws, headers, row, header, value)
    wb.save(os.path.join(TABLE_DIR, "item.xlsx"))
    print("[完成] item.xlsx: 新增 30050 烈酒")
else:
    print("[跳过] item.xlsx: 30050 已存在")

# 4. global.init_items ------------------------------------------------
wb, ws, headers = load("global.xlsx")
row = find_row(ws, "init_items")
if row is not None:
    raw = str(ws.cell(row=row, column=headers.index("value") + 1).value or "")
    parts = [p for p in raw.split(";") if p.strip()]
    parts = [p for p in parts if not p.startswith("30001:")]
    if not any(p.startswith("30050:") for p in parts):
        parts.insert(0, "30050:2")
    new_val = ";".join(parts)
    ws.cell(row=row, column=headers.index("value") + 1, value=new_val)
    wb.save(os.path.join(TABLE_DIR, "global.xlsx"))
    print("[完成] global.xlsx init_items:", new_val)

# 5. event 61051 + dialogue 17012 + dialogue_line ---------------------
upsert_by_id("event.xlsx", [("61051", {
    "name": "鸦·老样子（烈酒）",
    "want_item_ids": 30050,
    "desc": "鸦线第 2 回（回访池）：`cond_flag=next:21005:2`；只买「老样子」烈酒（30050，开局背包里有 2 瓶）。卖出后 17017 → 17014 问她那句「这酒，对旧伤有用吗」，并在 17014 说完时把本回旗换成 `next:21005:3`。",
})])
upsert_by_id("dialogue.xlsx", [("17012", {
    "desc": "鸦线第 2 回·到来（61051）：点明她要的就是 30050 烈酒（「老样子」）；台词 19012–19013",
})])
upsert_by_id("dialogue_line.xlsx", [
    ("19013", {"text": "「老样子。烈酒，一瓶。」"}),
    ("19014", {"text": "她数出钱，把酒瓶推近自己。"}),
    ("19015", {"text": "「这酒，对旧伤有用吗？」"}),
    ("19018", {"text": "她接过酒瓶，点了下头。"}),
])
print("完成。请运行 python Tools/export-tables.py")
