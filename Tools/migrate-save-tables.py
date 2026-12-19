# -*- coding: utf-8 -*-
"""18 存档系统（第五版）的配置表迁移：向 ui_text / ui_layout 追加本篇用到的行。

规则源：策划/功能文档/18-存档系统.md《配置表定义》。
可重复运行：已存在的 key 跳过。
用法：python Tools/migrate-save-tables.py && python Tools/export-tables.py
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

TEXT_ROWS = [
    ("title_name", "作品名", "作品名（待定）", "18 篇：标题画面"),
    ("title_continue", "继续游戏", "继续游戏", "18 篇：标题画面"),
    ("title_new", "新游戏", "新游戏", "18 篇：标题画面"),
    ("title_load", "载入游戏", "载入游戏", "18 篇：标题画面"),
    ("title_quit", "退出游戏", "退出游戏", "18 篇：标题画面"),
    ("hud_menu", "菜单", "菜单", "18 篇：柜台右上角【菜单】按钮"),
    ("menu_title", "菜单标题", "菜单", "18 篇：系统菜单"),
    ("menu_current_slot", "当前槽位", "当前槽位：{0}", "18 篇：系统菜单"),
    ("menu_return", "返回游戏", "返回游戏", "18 篇：系统菜单"),
    ("menu_save", "保存游戏", "保存游戏", "18 篇：系统菜单"),
    ("menu_load", "载入游戏", "载入游戏", "18 篇：系统菜单"),
    ("menu_back_title", "返回标题", "返回标题", "18 篇：系统菜单"),
    ("menu_quit", "退出游戏", "退出游戏", "18 篇：系统菜单"),
    ("slots_title_new", "槽位列表·新游戏", "选择新游戏的存档槽", "18 篇：槽位列表"),
    ("slots_title_load", "槽位列表·载入", "选择要载入的存档", "18 篇：槽位列表"),
    ("slots_title_save", "槽位列表·保存", "选择要保存的槽位", "18 篇：槽位列表"),
    ("slot_label", "槽位号", "槽位 {0}", "18 篇：槽位列表每格第 1 行"),
    ("slot_empty", "空槽", "空", "18 篇：槽位列表"),
    ("slot_current", "当前标记", "当前", "18 篇：槽位列表"),
    ("slot_summary", "槽位摘要", "第 {0} 天 · 现金 {1} μ · 保存于 {2}", "18 篇：可读槽位摘要（{0} 天数 {1} 现金 {2} 保存时间）"),
    ("slot_corrupt", "存档损坏", "存档损坏", "18 篇：槽位列表"),
    ("slot_incompatible", "版本不兼容", "版本不兼容", "18 篇：槽位列表"),
    ("slot_no_shot", "无截图", "无截图", "18 篇：缩略图缺失占位"),
    ("confirm_new_overwrite", "新游戏覆盖正文", "槽位 {0} 已有存档文件。开始新游戏会覆盖它，且无法恢复。", "18 篇：确认弹窗"),
    ("confirm_new_yes", "新游戏覆盖确认", "开始新游戏", "18 篇：确认弹窗"),
    ("confirm_save_overwrite", "保存覆盖正文", "覆盖槽位 {0} 的存档？", "18 篇：确认弹窗"),
    ("confirm_save_yes", "保存覆盖确认", "覆盖", "18 篇：确认弹窗"),
    ("confirm_load", "载入确认正文", "载入槽位 {0}？当前未保存的进度会丢失。", "18 篇：确认弹窗"),
    ("confirm_load_yes", "载入确认", "载入", "18 篇：确认弹窗"),
    ("confirm_back_title", "返回标题正文", "返回标题？当前未保存的进度将丢失。", "18 篇：确认弹窗"),
    ("confirm_back_title_yes", "返回标题确认", "返回标题", "18 篇：确认弹窗"),
    ("confirm_quit", "退出确认正文", "退出游戏？当前未保存的进度将丢失。", "18 篇：确认弹窗"),
    ("confirm_quit_yes", "退出确认", "退出游戏", "18 篇：确认弹窗"),
    ("confirm_cancel", "取消", "取消", "18 篇：五种确认弹窗"),
    ("save_ok", "保存成功", "已保存到槽位 {0}", "18 篇：保存成功飘字"),
    ("save_fail", "保存失败", "保存失败", "18 篇：手动保存／新游戏初始写入失败"),
    ("autosave_fail", "自动保存失败", "自动保存失败", "18 篇：自动保存失败飘字"),
    ("load_corrupt", "载入失败·损坏", "存档损坏，无法载入", "18 篇：载入失败"),
    ("load_incompatible", "载入失败·版本", "存档版本不兼容，无法载入", "18 篇：载入失败"),
    ("settle_load", "本局结束·读档", "读档", "18 篇：本局结束画面"),
    ("settle_quit", "本局结束·退出", "退出", "18 篇：本局结束画面"),
]

# key, cn, x, y, w, h, cols, rows, cell, gap, desc, scene
LAYOUT_ROWS = [
    ("title_panel", "标题画面底板", 620, 140, 680, 800, 0, 0, 0, 0, "18 篇：标题画面整屏底板里的面板", "shop"),
    ("title_name", "作品名", 620, 212, 680, 72, 0, 0, 0, 0, "18 篇：标题画面作品名", "shop"),
    ("title_btn_continue", "继续游戏按钮", 750, 390, 420, 64, 0, 0, 0, 0, "18 篇：标题画面四个按钮之一", "shop"),
    ("title_btn_new", "新游戏按钮", 750, 475, 420, 64, 0, 0, 0, 0, "18 篇：标题画面四个按钮之一", "shop"),
    ("title_btn_load", "载入游戏按钮", 750, 560, 420, 64, 0, 0, 0, 0, "18 篇：标题画面四个按钮之一", "shop"),
    ("title_btn_quit", "退出游戏按钮", 750, 645, 420, 64, 0, 0, 0, 0, "18 篇：标题画面四个按钮之一", "shop"),
    ("title_toast", "标题提示条", 660, 1000, 600, 48, 0, 0, 0, 0, "18 篇：标题画面的提示条", "shop"),
    ("hud_menu_btn", "【菜单】按钮", 1798, 24, 100, 46, 0, 0, 0, 0, "18 篇：柜台右上角【菜单】", "shop"),
    ("sys_menu_panel", "系统菜单面板", 680, 200, 560, 660, 0, 0, 0, 0, "18 篇：系统菜单面板", "shop"),
    ("sys_menu_slot", "当前槽位行", 680, 278, 560, 32, 0, 0, 0, 0, "18 篇：系统菜单当前槽位行", "shop"),
    ("sys_menu_btn_return", "返回游戏按钮", 760, 332, 400, 56, 0, 0, 0, 0, "18 篇：系统菜单五个按钮", "shop"),
    ("sys_menu_btn_save", "保存游戏按钮", 760, 406, 400, 56, 0, 0, 0, 0, "18 篇：系统菜单五个按钮", "shop"),
    ("sys_menu_btn_load", "载入游戏按钮", 760, 480, 400, 56, 0, 0, 0, 0, "18 篇：系统菜单五个按钮", "shop"),
    ("sys_menu_btn_title", "返回标题按钮", 760, 554, 400, 56, 0, 0, 0, 0, "18 篇：系统菜单五个按钮", "shop"),
    ("sys_menu_btn_quit", "退出游戏按钮", 760, 628, 400, 56, 0, 0, 0, 0, "18 篇：系统菜单五个按钮", "shop"),
    ("slots_panel", "存档槽列表面板", 370, 58, 1180, 964, 0, 0, 0, 0, "18 篇：存档槽列表面板", "shop"),
    ("slots_title", "存档槽列表标题", 370, 82, 1180, 40, 0, 0, 0, 0, "18 篇：存档槽列表标题", "shop"),
    ("slots_row", "槽位格模板", 400, 146, 552, 152, 0, 0, 0, 0, "18 篇：两列 × 每列 5 个槽位格（模板：w/h）", "shop"),
    ("slots_shot", "槽位截图缩略图", 408, 150, 256, 144, 0, 0, 0, 0, "18 篇：每格左侧缩略图（显示 480×270 截图）", "shop"),
    ("confirm_panel", "确认弹窗面板", 660, 410, 600, 260, 0, 0, 0, 0, "18 篇：确认弹窗面板", "shop"),
    ("confirm_btn_ok", "确认按钮", 760, 580, 180, 54, 0, 0, 0, 0, "18 篇：确认弹窗确认按钮", "shop"),
    ("confirm_btn_cancel", "取消按钮", 980, 580, 180, 54, 0, 0, 0, 0, "18 篇：确认弹窗取消按钮", "shop"),
    ("settle_btn_load", "本局结束·读档", 1128, 670, 190, 52, 0, 0, 0, 0, "18 篇：本局结束画面【读档】", "shop"),
    ("settle_btn_quit", "本局结束·退出", 1338, 670, 190, 52, 0, 0, 0, 0, "18 篇：本局结束画面【退出】", "shop"),
]


def append_rows(filename, rows, header_keys):
    path = os.path.join(TABLE_DIR, filename)
    wb = load_workbook(path)
    ws = wb.active
    # 已存在的 key 从第 6 行起
    existing = set()
    for r in range(6, ws.max_row + 1):
        v = ws.cell(r, 1).value
        if v is not None:
            existing.add(str(v))
    # 表头列数
    cols = len(header_keys)
    added = 0
    for row in rows:
        key = row[0]
        if key in existing:
            continue
        ws.append([row[i] if i < len(row) else None for i in range(cols)])
        added += 1
    if added:
        wb.save(path)
    print("%s: 追加 %d 行（共 %d 列）" % (filename, added, cols))


def main():
    append_rows("ui_text.xlsx", TEXT_ROWS, ["key", "cn", "text", "desc"])
    append_rows("ui_layout.xlsx", LAYOUT_ROWS,
                ["key", "cn", "x", "y", "w", "h", "cols", "rows", "cell", "gap", "desc", "scene"])
    ensure_init_money()
    ensure_global_row("init_items",
                      "30001:2;30002:1;30004:1;30005:1;30007:1;30008:1;30009:1;30010:1;"
                      "30011:1;30012:1;30013:1;30014:1;30015:1;30016:1;30017:1",
                      "string", "18 篇／开局初始物品（只写非烹饪类；格式 item_id:数量;…，落主物品栏自动找空位）")
    ensure_global_row("gm_cook_items",
                      "30018:1;30019:1;30020:1;"
                      "30021:1;30022:1;30023:1;30024:1;30025:1;30026:1;"
                      "30027:6;30028:4;"
                      "30029:2;30030:2;30031:2;"
                      "30033:2;30034:2;30035:2;30036:2;30037:2;"
                      "30038:2;30039:2;"
                      "30040:1;30041:1;30042:1;30043:1;"
                      "30101:1;30103:1;30105:1;30107:1;30109:1;30111:1;30113:1;"
                      "30115:1;30117:1;30119:1;30121:1;30123:1;30125:1;"
                      "30102:2;30104:2;30106:2;30108:2;30110:2;30112:2;30114:2;"
                      "30116:2;30118:2;30120:2;30122:2;30124:4;30126:4",
                      "string", "GM「添加全部烹饪测试物品」清单（格式 item_id:数量;…）")
    ensure_gm_store_item()
    resize_cook_ingredients()


def ensure_init_money():
    """04 篇声明、18 篇新游戏读取的 global.init_money（原型与自测取 1000）。"""
    path = os.path.join(TABLE_DIR, "global.xlsx")
    wb = load_workbook(path)
    ws = wb.active
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, 1).value or "") == "init_money":
            print("global.xlsx: init_money 已存在")
            return
    ws.append(["init_money", "1000", "int", "18 篇《新游戏规则》／04 篇：开局现金"])
    wb.save(path)
    print("global.xlsx: 追加 init_money = 1000")


def ensure_global_row(key, value, typ, desc):
    path = os.path.join(TABLE_DIR, "global.xlsx")
    wb = load_workbook(path)
    ws = wb.active
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, 1).value or "") == key:
            print("global.xlsx: %s 已存在" % key)
            return
    ws.append([key, value, typ, desc])
    wb.save(path)
    print("global.xlsx: 追加 %s" % key)


def ensure_gm_store_item():
    """GM 储存区：烹饪／炼金两个不同的储藏区（占格 3×3、内部 40×20），只由 GM 工具放入主物品栏。"""
    path = os.path.join(TABLE_DIR, "item.xlsx")
    wb = load_workbook(path)
    ws = wb.active
    header = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
    col = {h: i + 1 for i, h in enumerate(header)}
    rows = {}
    tmpl_row = None
    for r in range(6, ws.max_row + 1):
        iid = str(ws.cell(r, 1).value or "")
        if iid in ("30199", "30198"):
            rows[iid] = r
        if iid == "30011":
            tmpl_row = r
    if tmpl_row is None:
        tmpl_row = rows.get("30199") or rows.get("30198")
    if tmpl_row is None:
        raise SystemExit("item.xlsx: 找不到模板行 30011／GM 储存区")
    specs = [
        (30199, "GM 烹饪储存区", "gm_store_cook",
         "GM 调试用：烹饪测试物品专用储藏区（占格 3×3、内部 40×20），只由 GM 工具添加"),
        (30198, "GM 炼金储存区", "gm_store_alchemy",
         "GM 调试用：炼金测试物品专用储藏区（占格 3×3、内部 40×20），只由 GM 工具添加"),
    ]
    base = {header[c - 1]: ws.cell(tmpl_row, c).value for c in range(1, ws.max_column + 1)}
    for iid, name, en, desc in specs:
        vals = dict(base)
        vals.update({
            "*id": iid,
            "name": name,
            "en_name": en,
            "kind": "storage",
            "tags": None,
            "craft_id": 0,
            "level": 1,
            "size": "3x3",
            "inner_grid": "40x20",
            "slot_kinds": "floor",
            "price_sell": 0,
            "price_buy": 0,
            "price_fake": 0,
            "quality_id": 33001,
            "tell_ids": None,
            "unlock_proficiency_id": 0,
            "stack": 1,
            "art": None,
            "desc": desc,
            "price_base": 0,
            "shape_holes": None,
            "container_kind": "storage",
            "accept_kind": "*",
            "charge_max": 0,
            "*is_container": 1,
            "*reject_kind": None,
            "liquid_ml": 0,
            "input_area": None,
            "output_area": None,
            "rune_area": None,
            "energy_kinds": None,
            "work_per_night": 0,
            "liquid_capacity": 0,
        })
        key = str(iid)
        if key in rows:
            r = rows[key]
            for k in ("name", "en_name", "kind", "size", "inner_grid", "desc",
                      "slot_kinds", "container_kind", "accept_kind", "*is_container"):
                if k in col:
                    ws.cell(r, col[k]).value = vals.get(k)
        else:
            new_row = ws.max_row + 1
            vals["kind_cn"] = '=IFERROR(VLOOKUP($D%d,item_kind!$B:$C,2,FALSE),"")' % new_row
            ws.append([vals.get(h) for h in header])
    wb.save(path)
    print("item.xlsx: GM 储存区 2 个（30199 烹饪／30198 炼金，占格 3×3、内部 40×20）已就绪")


def resize_cook_ingredients():
    """烹饪食材（craft_id=110001 的 material）1×1 改成普通 2×2（4 格）／高级 3×2（6 格）。"""
    path = os.path.join(TABLE_DIR, "item.xlsx")
    wb = load_workbook(path)
    ws = wb.active
    header = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
    col = {h: i + 1 for i, h in enumerate(header)}
    changed = []
    for r in range(6, ws.max_row + 1):
        iid = ws.cell(r, col["*id"]).value
        if iid is None:
            continue
        kind = str(ws.cell(r, col["kind"]).value or "")
        craft = ws.cell(r, col["craft_id"]).value
        size = str(ws.cell(r, col["size"]).value or "")
        if kind != "material" or str(craft) != "110001" or size != "1x1":
            continue
        level = int(ws.cell(r, col["level"]).value or 1)
        new_size = "2x2" if level <= 2 else "3x2"
        ws.cell(r, col["size"]).value = new_size
        changed.append((iid, level, new_size))
    if changed:
        wb.save(path)
    print("item.xlsx: 烹饪食材占格调整 %d 件：%s" % (
        len(changed), "、".join("%s(L%s→%s)" % x for x in changed)))


if __name__ == "__main__":
    main()
