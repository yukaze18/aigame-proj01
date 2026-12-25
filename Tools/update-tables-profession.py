# -*- coding: utf-8 -*-
"""把 19 篇职业选择落到 xlsx 表：新建 profession 表，补界面版式与文案。

可重复运行：已有同名工作表就覆盖其内容，不会重复追加。
改完表后必须再跑 `python Tools/export-tables.py`。
"""
import os
import sys

from openpyxl import Workbook, load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


PROFESSION_HEADERS = [
    ("*id", "编号（号段 10）", "int"),
    ("name", "职业名", "string"),
    ("craft_id", "对应生产线", "int"),
    ("start_machine_id", "开局机械 item.id", "int"),
    ("start_book_id", "开局配方书 item.id", "int"),
    ("start_tool_ids", "开局工具 item.id 数组", "array<int>"),
    ("start_items", "开局消耗材料（item_id:数量;…）", "string"),
    ("first_recipe_id", "起始包可完成的最低级配方 id", "int"),
    ("desc", "职业介绍", "string"),
]

PROFESSIONS = [
    {
        "id": 100001,
        "name": "料理师",
        "craft_id": 110001,
        "start_machine_id": 30018,
        "start_book_id": 30019,
        "start_tool_ids": "",
        "start_items": "30024:1;30025:1;30027:2;30029:1;30038:1",
        "first_recipe_id": 120006,
        "desc": "开局带魔锅、家常菜谱与一份红莓果煎饼的材料；可立即制作 1 份红莓果煎饼。",
    },
    {
        "id": 100002,
        "name": "炼金术士",
        "craft_id": 110002,
        "start_machine_id": 30300,
        "start_book_id": 30390,
        "start_tool_ids": "30393,30301,30302",
        "start_items": "30307:1;30340:2;30033:1;30036:1;30027:2;30038:1",
        "first_recipe_id": 130001,
        "desc": "开局带炼金釜、基础炼金术、炼金工具、研磨器、萃取器与一份清创药水的材料；可立即制作 1 份清创药水。",
    },
    {
        "id": 100003,
        "name": "铁匠",
        "craft_id": 110003,
        "start_machine_id": 30419,
        "start_book_id": 30420,
        "start_tool_ids": "",
        "start_items": "30404:1;30004:2;30405:1;30038:1",
        "first_recipe_id": 140002,
        "desc": "开局带魔导锻造机、基础锻造术与一件皮甲的材料；可立即制作 1 件皮甲。",
    },
]


def build_profession_sheet():
    wb = Workbook()
    ws = wb.active
    ws.title = "profession"
    ws.cell(1, 1).value = "FileName: profession ｜ 职业表（19 篇）"
    for c, (field, cn, typ) in enumerate(PROFESSION_HEADERS, 1):
        ws.cell(2, c).value = field
        ws.cell(3, c).value = cn
        ws.cell(4, c).value = typ
        ws.cell(5, c).value = "c"
    for r, row in enumerate(PROFESSIONS, 6):
        for c, (field, _, _) in enumerate(PROFESSION_HEADERS, 1):
            value = row[field.lstrip("*")] if field.lstrip("*") in row else row[field]
            ws.cell(r, c).value = value if value != "" else None
    ws.freeze_panes = "A6"
    path = os.path.join(TABLE_DIR, "profession.xlsx")
    wb.save(path)
    print("✓ profession.xlsx：%d 个职业" % len(PROFESSIONS))


def upsert_rows(sheet, key_col, rows):
    path = os.path.join(TABLE_DIR, sheet + ".xlsx")
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    headers = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
    idx = {name: i + 1 for i, name in enumerate(headers) if name}
    key_name = headers[key_col - 1]
    for row in rows:
        target = None
        for r in range(6, ws.max_row + 1):
            if str(ws.cell(r, key_col).value) == str(row.get(key_name)):
                target = r
                break
        if target is None:
            target = ws.max_row + 1
        for name, col in idx.items():
            if name in row:
                ws.cell(target, col).value = row[name]
    wb.save(path)
    print("✓ %s.xlsx：写入 %d 行" % (sheet, len(rows)))


def update_ui():
    upsert_rows("ui_text", 1, [
        {"key": "profession_title", "cn": "选择职业", "text": "选择职业", "desc": "19 篇：职业选择界面标题"},
        {"key": "profession_sub", "cn": "职业选择说明", "text": "职业只决定开局物品；选择后立即开始新游戏", "desc": "19 篇：职业选择界面副标题"},
        {"key": "profession_back", "cn": "返回", "text": "返回", "desc": "19 篇：职业选择界面返回按钮"},
    ])
    upsert_rows("ui_layout", 1, [
        {"key": "profession_panel", "cn": "职业选择面板", "x": 360, "y": 140, "w": 1200, "h": 800, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：职业选择面板", "scene": "shop"},
        {"key": "profession_title", "cn": "职业选择标题", "x": 360, "y": 172, "w": 1200, "h": 50, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：职业选择标题", "scene": "shop"},
        {"key": "profession_sub", "cn": "职业选择说明", "x": 360, "y": 224, "w": 1200, "h": 40, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：职业选择说明", "scene": "shop"},
        {"key": "profession_card_1", "cn": "职业卡片 1", "x": 420, "y": 300, "w": 340, "h": 420, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：第一张职业卡片", "scene": "shop"},
        {"key": "profession_card_2", "cn": "职业卡片 2", "x": 790, "y": 300, "w": 340, "h": 420, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：第二张职业卡片", "scene": "shop"},
        {"key": "profession_card_3", "cn": "职业卡片 3", "x": 1160, "y": 300, "w": 340, "h": 420, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：第三张职业卡片", "scene": "shop"},
        {"key": "profession_back", "cn": "职业选择返回按钮", "x": 420, "y": 790, "w": 200, "h": 54, "cols": 0, "rows": 0, "cell": 0, "gap": 0, "desc": "19 篇：返回槽位列表", "scene": "shop"},
    ])


if __name__ == "__main__":
    build_profession_sheet()
    update_ui()
    print("下一步：python Tools/export-tables.py")
