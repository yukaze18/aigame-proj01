# -*- coding: utf-8 -*-
"""一次性迁移（2026-12-09，03 篇第三版）：把已存在的 xlsx 按新表结构调整。

init-tables-xlsx.py 是幂等的、**只补不删**（怕动到人手填的数据），
所以"退休字段"要在这里显式删：

  1. `npc.xlsx`：删掉 7 列 —— can_buy / can_sell / can_talk / item_id /
     deal_price_buy / deal_price_sell / budget（**"这次到访"的属性都搬到 event**）
  2. `ui_text.xlsx`：删掉 `still_customers` 行（结业改成"置灰不可点"，不再有这句飘字）

跑完接着跑 `python Tools/export-tables.py`。
用法：python Tools/migrate-031-tables.py
"""
import os
import sys
from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")

NPC_DROP = ["can_buy", "can_sell", "can_talk", "item_id",
            "deal_price_buy", "deal_price_sell", "budget"]
TEXT_DROP = ["still_customers"]


def field_of(raw):
    s = "" if raw is None else str(raw).strip()
    for mark in ("***", "**", "*"):
        if s.startswith(mark):
            return s[len(mark):].strip()
    return s


def drop_columns(path, drops):
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    idx = {}
    for col in range(1, ws.max_column + 1):
        idx[field_of(ws.cell(row=2, column=col).value)] = col
    victims = [(f, idx[f]) for f in drops if f in idx]
    for f, col in sorted(victims, key=lambda x: -x[1]):
        ws.delete_cols(col, 1)
        print("  - %s 删列 %s" % (os.path.basename(path), f))
    missing = [f for f in drops if f not in idx]
    if missing:
        print("  · %s 已经没有：%s" % (os.path.basename(path), "／".join(missing)))
    if victims:
        wb.save(path)
    return len(victims)


def drop_rows(path, pks, column=1):
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    victims = []
    for r in range(6, ws.max_row + 1):
        v = ws.cell(row=r, column=column).value
        if v is not None and str(v).strip() in pks:
            victims.append(r)
    for r in sorted(victims, reverse=True):
        print("  - %s 删行 %s" % (os.path.basename(path), ws.cell(row=r, column=column).value))
        ws.delete_rows(r, 1)
    if victims:
        wb.save(path)
    return len(victims)


def main():
    npc = os.path.join(TABLE_DIR, "npc.xlsx")
    text = os.path.join(TABLE_DIR, "ui_text.xlsx")
    if not os.path.exists(npc):
        sys.exit("✗ 找不到 %s（先跑 Tools/init-tables-xlsx.py）" % npc)
    n = drop_columns(npc, NPC_DROP)
    m = drop_rows(text, TEXT_DROP)
    print("✓ 迁移完成：npc 删 %d 列 · ui_text 删 %d 行" % (n, m))
    print("  接着跑：python Tools/export-tables.py")


if __name__ == "__main__":
    main()
