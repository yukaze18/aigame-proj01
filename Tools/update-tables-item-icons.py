# -*- coding: utf-8 -*-
"""把 143 件物品的图标名写入 item.art，并设置 ui_theme.item_icon_sprite_prefix。

图标文件由 Tools/make_item_icons.py 生成到 Resources/Art/Items/<id>.png。
跑完执行 python Tools/export-tables.py。
"""
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ITEM_XLSX = os.path.join(ROOT, "GameProj", "DataTables", "item.xlsx")
THEME_XLSX = os.path.join(ROOT, "GameProj", "DataTables", "ui_theme.xlsx")
ICON_DIR = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art", "Items")
PREFIX = "Art/Items"


def main():
    wb = load_workbook(ITEM_XLSX)
    ws = wb["item"]
    headers = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
    if headers[0] != "*id" or "art" not in headers:
        raise SystemExit("✗ item 表头变了（*id / art 列找不到）")
    art_col = headers.index("art") + 1
    changed = 0
    for r in range(6, ws.max_row + 1):
        iid = ws.cell(r, 1).value
        if iid is None:
            continue
        name = str(int(iid))
        if not os.path.exists(os.path.join(ICON_DIR, name + ".png")):
            raise SystemExit("✗ 缺图标文件：%s.png" % name)
        if ws.cell(r, art_col).value != name:
            ws.cell(r, art_col).value = name
            changed += 1
    wb.save(ITEM_XLSX)

    wb2 = load_workbook(THEME_XLSX)
    ws2 = wb2["ui_theme"]
    h2 = [ws2.cell(2, c).value for c in range(1, ws2.max_column + 1)]
    kcol = h2.index("*key") + 1 if "*key" in h2 else 1
    vcol = h2.index("value") + 1
    hit = False
    for r in range(6, ws2.max_row + 1):
        if ws2.cell(r, kcol).value == "item_icon_sprite_prefix":
            ws2.cell(r, vcol).value = PREFIX
            hit = True
    if not hit:
        raise SystemExit("✗ ui_theme 里没有 item_icon_sprite_prefix 行")
    wb2.save(THEME_XLSX)
    print("OK：item.art 写入 %d 行（共 143），prefix=%s" % (changed, PREFIX))


if __name__ == "__main__":
    sys.exit(main())
