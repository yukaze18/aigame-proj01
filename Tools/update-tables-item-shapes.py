# -*- coding: utf-8 -*-
"""按 策划/物品形状方案-映射.csv 写入 item.xlsx 的 size / shape_holes / inner_grid。

幂等：重复跑结果一致。跑完记得再执行 `python Tools/export-tables.py`。
用法：python Tools/update-tables-item-shapes.py
"""
import csv
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
XLSX = os.path.join(ROOT, "GameProj", "DataTables", "item.xlsx")
CSV = os.path.join(ROOT, "策划", "物品形状方案-映射.csv")
FIELD_COL = {"size": 8, "inner_grid": 9, "shape_holes": 21}   # item 表第 2 行字段名 → 列号（1 起）
FIRST_DATA_ROW = 6


def main():
    wb = load_workbook(XLSX)
    ws = wb["item"]
    # 校验列名，防止列序变化后静默写错列
    for field, col in FIELD_COL.items():
        actual = ws.cell(2, col).value
        if actual != field:
            raise SystemExit("✗ 第 2 行第 %d 列是 %r，不是 %r；列序变了，先对表" % (col, actual, field))
    id_col = 1
    if ws.cell(2, id_col).value != "*id":
        raise SystemExit("✗ 第 1 列不是 *id")

    rows_by_id = {}
    for r in range(FIRST_DATA_ROW, ws.max_row + 1):
        rid = ws.cell(r, id_col).value
        if rid is None:
            continue
        rows_by_id[int(rid)] = r

    changed = 0
    seen = set()
    with open(CSV, encoding="utf-8-sig", newline="") as f:
        for rec in csv.DictReader(f):
            rid = int(rec["id"])
            seen.add(rid)
            if rid not in rows_by_id:
                raise SystemExit("✗ CSV 的 %d 在 item.xlsx 里找不到" % rid)
            r = rows_by_id[rid]
            for field in ("size", "shape_holes", "inner_grid"):
                val = (rec.get(field) or "").strip()
                cell = ws.cell(r, FIELD_COL[field])
                new = val if val else None
                if cell.value != new:
                    cell.value = new
                    changed += 1
    missing = sorted(set(rows_by_id) - seen)
    if missing:
        raise SystemExit("✗ item.xlsx 有 %d 行不在 CSV：%s" % (len(missing), missing))
    wb.save(XLSX)
    print("OK：%d 条映射，改动 %d 个单元格 → %s" % (len(seen), changed, XLSX))


if __name__ == "__main__":
    sys.exit(main())
