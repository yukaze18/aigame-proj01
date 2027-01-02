# -*- coding: utf-8 -*-
"""把 _linkcheck/portrait_batches/batch*_done.json 合并写进 npc_art_layout.xlsx（全部 63 张立绘）。
用法：python Tools/apply_portrait_layout.py [--check-only]
之后跑 python Tools/export-tables.py。
"""
import glob
import json
import os
import sys
from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TD = os.path.join(ROOT, "GameProj", "DataTables")
ART_DIR = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Npc_Draw")
BATCH_DIR = os.path.join(ROOT, "_linkcheck", "portrait_batches")


def main():
    files = sorted(glob.glob(os.path.join(BATCH_DIR, "batch*_done.json")))
    merged = {}
    for f in files:
        data = json.load(open(f, encoding="utf-8"))
        for art, v in data.items():
            if art in merged:
                print("!! 重复:", art, "在", os.path.basename(f))
            merged[art] = v
    arts_on_disk = sorted(os.path.basename(p)[:-4] for p in glob.glob(os.path.join(ART_DIR, "*.png")))
    missing = [a for a in arts_on_disk if a not in merged]
    extra = [a for a in merged if a not in arts_on_disk]
    print(f"批文件 {len(files)} 个；合并 {len(merged)} 张；磁盘 {len(arts_on_disk)} 张")
    if missing:
        print("!! 缺少:", missing)
    if extra:
        print("!! 多余:", extra)
    if missing or extra:
        sys.exit(1)
    rows = []
    for a in arts_on_disk:
        v = merged[a]
        rows.append((a, round(float(v["zoom"]), 3), int(v.get("dx", 0)), int(v["dy"]), str(v.get("note", ""))))
    if "--check-only" in sys.argv:
        for r in rows:
            print(r)
        return
    p = os.path.join(TD, "npc_art_layout.xlsx")
    wb = load_workbook(p); ws = wb[wb.sheetnames[0]]
    ws.delete_rows(6, ws.max_row - 5)
    for r in rows:
        ws.append(list(r))
    wb.save(p)
    print("写入", p, len(rows), "行")
    print("下一步：python Tools/export-tables.py")


if __name__ == "__main__":
    main()
