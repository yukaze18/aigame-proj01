# -*- coding: utf-8 -*-
"""把 09 篇（锻造）的内容样例落到 xlsx 表。

改 forge 结构并补 15 道样例配方；补 32 件锻造物品、3 条配方书 read 效果，
并把 craft 110003 接到魔导锻造机与初始配方书。

可重复运行：forge 表头只在需要时重建，已有同 id 的行覆盖，不会重复追加。
改完表后必须再跑 `python Tools/export-tables.py` 重新生成 JSON 与 C# 类。
"""
import json
import os
import sys

from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


FORGE_COLS = [
    ("*id", "编号（号段 14）", "int", "c"),
    ("name", "装备名", "string", "c"),
    ("craft_id", "属于哪个玩法", "int", "c"),
    ("main_item_id", "必需胚子", "int", "c"),
    ("addon_items", "附加材 {item_id,count} 数组（1–3 种，每种 1–3 件）", "json", "c"),
    ("output_item_id", "成功产出物", "int", "c"),
    ("output_count", "产出件数", "int", "c"),
    ("strike_times", "锻打阶段数（≥1）", "int", "c"),
    ("work_need", "累计工作量（≥12）", "int", "c"),
    ("heat_level", "最低成功火候档 1–4", "int", "c"),
    ("fail_item_id", "失败产物（固定 1 件、品质 1 档）", "int", "c"),
    ("quality_rules", "品质规则 {cond_key,quality_id} 数组（四键）", "json", "c"),
    ("unlock_item_id", "解锁配方书 item.id（0＝初始可用）", "int", "c"),
    ("visible_from_day", "第几天可见（0＝第 1 天）", "int", "c"),
    ("desc", "说明", "string", "c"),
]


def open_sheet(name):
    path = os.path.join(TABLE_DIR, name + ".xlsx")
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    return wb, ws


def headers(ws):
    if ws.max_row < 2:
        return []
    return [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]


def normalize_forge_schema(ws):
    """把旧骨架表头（含 tool_item_id）修成 09 的 15 列；已有数据按字段名保留。"""
    target = [c[0] for c in FORGE_COLS]
    if headers(ws) == target:
        return False
    old_headers = headers(ws)
    old_rows = []
    for r in range(6, ws.max_row + 1):
        vals = [ws.cell(r, c).value for c in range(1, ws.max_column + 1)]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        old_rows.append(dict(zip(old_headers, vals)))
    old_max_row, old_max_col = ws.max_row, ws.max_column
    for r in range(2, old_max_row + 1):
        for c in range(1, old_max_col + 1):
            ws.cell(r, c).value = None
    for c, (field, cn, typ, mark) in enumerate(FORGE_COLS, 1):
        ws.cell(2, c).value = field
        ws.cell(3, c).value = cn
        ws.cell(4, c).value = typ
        ws.cell(5, c).value = mark
    for i, old_row in enumerate(old_rows):
        for c, (field, _, _, _) in enumerate(FORGE_COLS, 1):
            ws.cell(6 + i, c).value = old_row.get(field)
    return True


def set_row(ws, row_dict, key_col=1):
    """按第 2 行字段名写一行；已有同主键就覆盖，否则追加。"""
    hdr = headers(ws)
    idx = {name: i + 1 for i, name in enumerate(hdr) if name}
    target = None
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, key_col).value) == str(row_dict.get(hdr[key_col - 1])):
            target = r
            break
    if target is None:
        target = ws.max_row + 1
    for name, col in idx.items():
        if name == "kind_cn" and name not in row_dict:
            ws.cell(target, col).value = '=IFERROR(VLOOKUP($D%d,item_kind!$B:$C,2,FALSE),"")' % target
            continue
        if name in row_dict:
            ws.cell(target, col).value = row_dict[name]


def update_forge():
    wb, ws = open_sheet("forge")
    repaired = normalize_forge_schema(ws)

    def q():
        rules = [
            {"cond_key": "magic=1&heat=4&input_quality>=3&portion>=2", "quality_id": 33004},
            {"cond_key": "magic=1&heat>=3", "quality_id": 33003},
            {"cond_key": "input_quality>=2", "quality_id": 33002},
        ]
        return json.dumps(rules, ensure_ascii=False)

    rows = [
        {"*id": 140001, "name": "长剑", "craft_id": 110003, "main_item_id": 30400,
         "addon_items": json.dumps([{"item_id": 30405, "count": 2}, {"item_id": 30004, "count": 1}], ensure_ascii=False),
         "output_item_id": 30008, "output_count": 1, "strike_times": 2, "work_need": 24,
         "heat_level": 2, "fail_item_id": 30413, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "长剑：剑胚×1；附加材铁锭×2、兽皮×1；最低火候 2；失败产物长剑残坯。"},
        {"*id": 140002, "name": "皮甲", "craft_id": 110003, "main_item_id": 30404,
         "addon_items": json.dumps([{"item_id": 30004, "count": 2}, {"item_id": 30405, "count": 1}], ensure_ascii=False),
         "output_item_id": 30015, "output_count": 1, "strike_times": 1, "work_need": 12,
         "heat_level": 1, "fail_item_id": 30414, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "皮甲：护甲胚×1；附加材兽皮×2、铁锭×1；最低火候 1；失败产物皮甲残片。"},
        {"*id": 140003, "name": "银纹战斧", "craft_id": 110003, "main_item_id": 30402,
         "addon_items": json.dumps([{"item_id": 30005, "count": 2}, {"item_id": 30034, "count": 1}], ensure_ascii=False),
         "output_item_id": 30409, "output_count": 1, "strike_times": 2, "work_need": 36,
         "heat_level": 3, "fail_item_id": 30415, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "银纹战斧：斧胚×1；附加材银锭×2、焰髓×1；最低火候 3；失败产物战斧残刃。"},
        {"*id": 140004, "name": "银纹战锤", "craft_id": 110003, "main_item_id": 30401,
         "addon_items": json.dumps([{"item_id": 30005, "count": 2}, {"item_id": 30033, "count": 1}], ensure_ascii=False),
         "output_item_id": 30410, "output_count": 1, "strike_times": 2, "work_need": 36,
         "heat_level": 3, "fail_item_id": 30416, "quality_rules": q(),
         "unlock_item_id": 30421, "visible_from_day": 1,
         "desc": "银纹战锤：锤胚×1；附加材银锭×2、霜晶×1；最低火候 3；失败产物战锤残坯。"},
        {"*id": 140005, "name": "炎晶魔杖", "craft_id": 110003, "main_item_id": 30403,
         "addon_items": json.dumps([{"item_id": 30034, "count": 2}, {"item_id": 30009, "count": 1}, {"item_id": 30013, "count": 1}], ensure_ascii=False),
         "output_item_id": 30411, "output_count": 1, "strike_times": 3, "work_need": 60,
         "heat_level": 4, "fail_item_id": 30417, "quality_rules": q(),
         "unlock_item_id": 30421, "visible_from_day": 1,
         "desc": "炎晶魔杖：魔杖胚×1；附加材焰髓×2、附魔石×1、魔法水晶×1；最低火候 4（需魔火）；失败产物魔杖残坯。"},
        {"*id": 140006, "name": "龙鳞铠甲", "craft_id": 110003, "main_item_id": 30404,
         "addon_items": json.dumps([{"item_id": 30407, "count": 2}, {"item_id": 30408, "count": 2}, {"item_id": 30006, "count": 1}], ensure_ascii=False),
         "output_item_id": 30412, "output_count": 1, "strike_times": 5, "work_need": 96,
         "heat_level": 4, "fail_item_id": 30418, "quality_rules": q(),
         "unlock_item_id": 30422, "visible_from_day": 1,
         "desc": "龙鳞铠甲：护甲胚×1；附加材星银锭×2、龙鳞×2、宝石×1；最低火候 4（需魔火）；失败产物龙铠残片。"},
        {"*id": 140007, "name": "精钢长剑", "craft_id": 110003, "main_item_id": 30400,
         "addon_items": json.dumps([{"item_id": 30406, "count": 2}, {"item_id": 30004, "count": 1}], ensure_ascii=False),
         "output_item_id": 30426, "output_count": 1, "strike_times": 3, "work_need": 36,
         "heat_level": 3, "fail_item_id": 30413, "quality_rules": q(),
         "unlock_item_id": 30421, "visible_from_day": 1,
         "desc": "精钢长剑：剑胚×1；附加材精钢锭×2、兽皮×1；最低火候 3；失败产物长剑残坯。"},
        {"*id": 140008, "name": "星陨巨剑", "craft_id": 110003, "main_item_id": 30400,
         "addon_items": json.dumps([{"item_id": 30407, "count": 2}, {"item_id": 30408, "count": 2}, {"item_id": 30006, "count": 1}], ensure_ascii=False),
         "output_item_id": 30428, "output_count": 1, "strike_times": 5, "work_need": 96,
         "heat_level": 4, "fail_item_id": 30413, "quality_rules": q(),
         "unlock_item_id": 30422, "visible_from_day": 1,
         "desc": "星陨巨剑：剑胚×1；附加材星银锭×2、龙鳞×2、宝石×1；最低火候 4（需魔火）；失败产物长剑残坯。"},
        {"*id": 140009, "name": "铁锤", "craft_id": 110003, "main_item_id": 30401,
         "addon_items": json.dumps([{"item_id": 30405, "count": 2}, {"item_id": 30004, "count": 1}], ensure_ascii=False),
         "output_item_id": 30423, "output_count": 1, "strike_times": 1, "work_need": 12,
         "heat_level": 1, "fail_item_id": 30416, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "铁锤：锤胚×1；附加材铁锭×2、兽皮×1；最低火候 1；失败产物战锤残坯。"},
        {"*id": 140010, "name": "龙鳞战锤", "craft_id": 110003, "main_item_id": 30401,
         "addon_items": json.dumps([{"item_id": 30407, "count": 2}, {"item_id": 30408, "count": 2}, {"item_id": 30006, "count": 1}], ensure_ascii=False),
         "output_item_id": 30429, "output_count": 1, "strike_times": 5, "work_need": 96,
         "heat_level": 4, "fail_item_id": 30416, "quality_rules": q(),
         "unlock_item_id": 30422, "visible_from_day": 1,
         "desc": "龙鳞战锤：锤胚×1；附加材星银锭×2、龙鳞×2、宝石×1；最低火候 4（需魔火）；失败产物战锤残坯。"},
        {"*id": 140011, "name": "铁斧", "craft_id": 110003, "main_item_id": 30402,
         "addon_items": json.dumps([{"item_id": 30405, "count": 2}, {"item_id": 30004, "count": 1}], ensure_ascii=False),
         "output_item_id": 30424, "output_count": 1, "strike_times": 1, "work_need": 12,
         "heat_level": 1, "fail_item_id": 30415, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "铁斧：斧胚×1；附加材铁锭×2、兽皮×1；最低火候 1；失败产物战斧残刃。"},
        {"*id": 140012, "name": "星银战斧", "craft_id": 110003, "main_item_id": 30402,
         "addon_items": json.dumps([{"item_id": 30407, "count": 2}, {"item_id": 30408, "count": 2}, {"item_id": 30006, "count": 1}], ensure_ascii=False),
         "output_item_id": 30430, "output_count": 1, "strike_times": 5, "work_need": 96,
         "heat_level": 4, "fail_item_id": 30415, "quality_rules": q(),
         "unlock_item_id": 30422, "visible_from_day": 1,
         "desc": "星银战斧：斧胚×1；附加材星银锭×2、龙鳞×2、宝石×1；最低火候 4（需魔火）；失败产物战斧残刃。"},
        {"*id": 140013, "name": "学徒魔杖", "craft_id": 110003, "main_item_id": 30403,
         "addon_items": json.dumps([{"item_id": 30405, "count": 2}, {"item_id": 30033, "count": 1}], ensure_ascii=False),
         "output_item_id": 30425, "output_count": 1, "strike_times": 1, "work_need": 12,
         "heat_level": 1, "fail_item_id": 30417, "quality_rules": q(),
         "unlock_item_id": 30420, "visible_from_day": 1,
         "desc": "学徒魔杖：魔杖胚×1；附加材铁锭×2、霜晶×1；最低火候 1；失败产物魔杖残坯。"},
        {"*id": 140014, "name": "龙晶魔杖", "craft_id": 110003, "main_item_id": 30403,
         "addon_items": json.dumps([{"item_id": 30407, "count": 2}, {"item_id": 30408, "count": 2}, {"item_id": 30013, "count": 1}], ensure_ascii=False),
         "output_item_id": 30431, "output_count": 1, "strike_times": 5, "work_need": 96,
         "heat_level": 4, "fail_item_id": 30417, "quality_rules": q(),
         "unlock_item_id": 30422, "visible_from_day": 1,
         "desc": "龙晶魔杖：魔杖胚×1；附加材星银锭×2、龙鳞×2、魔法水晶×1；最低火候 4（需魔火）；失败产物魔杖残坯。"},
        {"*id": 140015, "name": "精钢胸甲", "craft_id": 110003, "main_item_id": 30404,
         "addon_items": json.dumps([{"item_id": 30406, "count": 2}, {"item_id": 30004, "count": 1}], ensure_ascii=False),
         "output_item_id": 30427, "output_count": 1, "strike_times": 2, "work_need": 36,
         "heat_level": 3, "fail_item_id": 30414, "quality_rules": q(),
         "unlock_item_id": 30421, "visible_from_day": 1,
         "desc": "精钢胸甲：护甲胚×1；附加材精钢锭×2、兽皮×1；最低火候 3；失败产物皮甲残片。"},
    ]
    for row in rows:
        set_row(ws, row)
    wb.save(os.path.join(TABLE_DIR, "forge.xlsx"))
    print("forge.xlsx 已更新：%s，%d 道锻造配方" % ("表头已修复" if repaired else "表头已是新结构", len(rows)))


def item_row(id, name, en, kind, tags, craft, level, size, price_sell, price_buy, desc,
             slot="floor,counter,display", quality=33001, stack=1, liquid_ml=0,
             input_area="", output_area="", rune_area="", energy_kinds="", work_per_night=0,
             liquid_capacity=0):
    return dict({
        "*id": id, "name": name, "en_name": en, "kind": kind, "tags": tags, "craft_id": craft,
        "level": level, "size": size, "inner_grid": "", "slot_kinds": slot,
        "price_sell": price_sell, "price_buy": price_buy, "price_fake": 0,
        "quality_id": quality, "tell_ids": "", "unlock_proficiency_id": 0, "stack": stack,
        "art": "", "desc": desc, "price_base": price_sell, "shape_holes": "",
        "container_kind": "", "accept_kind": "", "charge_max": 0, "is_container": 0,
        "reject_kind": "", "liquid_ml": liquid_ml, "input_area": input_area,
        "output_area": output_area, "rune_area": rune_area, "energy_kinds": energy_kinds,
        "work_per_night": work_per_night, "liquid_capacity": liquid_capacity,
    })


def update_items():
    wb, ws = open_sheet("item")
    rows = [
        # 5 种必需胚子
        item_row(30400, "剑胚", "sword_blank", "material", "", 110003, 1, "1x3", 60, 50,
                 "锻造胚子：剑类必需胚子，每道配方固定 1 件、不可加量", quality=33001),
        item_row(30401, "锤胚", "hammer_blank", "material", "", 110003, 1, "2x2", 60, 50,
                 "锻造胚子：锤类必需胚子，每道配方固定 1 件、不可加量", quality=33001),
        item_row(30402, "斧胚", "axe_blank", "material", "", 110003, 1, "2x2", 60, 50,
                 "锻造胚子：斧类必需胚子，每道配方固定 1 件、不可加量", quality=33001),
        item_row(30403, "魔杖胚", "wand_blank", "material", "", 110003, 1, "1x2", 90, 75,
                 "锻造胚子：魔杖类必需胚子，每道配方固定 1 件、不可加量", quality=33001),
        item_row(30404, "护甲胚", "armor_blank", "material", "", 110003, 1, "2x3", 70, 60,
                 "锻造胚子：护甲类必需胚子，每道配方固定 1 件、不可加量", quality=33001),
        # 4 种新增附加材
        item_row(30405, "铁锭", "iron_ingot", "material", "", 110003, 1, "2x1", 20, 16,
                 "锻造附加材：1 级基础金属；可作任意锻造配方的附加材", quality=33001, stack=3),
        item_row(30406, "精钢锭", "steel_ingot", "material", "", 110003, 3, "2x1", 90, 75,
                 "锻造附加材：3 级金属；可作锻造配方的附加材", quality=33003, stack=3),
        item_row(30407, "星银锭", "star_silver_ingot", "material", "magic", 110003, 4, "2x1", 250, 210,
                 "锻造附加材：4 级魔金属；可作锻造配方的附加材", quality=33004, stack=3),
        item_row(30408, "龙鳞", "dragon_scale", "material", "", 110003, 4, "2x2", 200, 170,
                 "锻造附加材：4 级鳞片；可作锻造配方的附加材", quality=33004, stack=3),
        # 首版 4 件新增装备
        item_row(30409, "银纹战斧", "silver_axe", "equip", "weapon", 110003, 2, "2x3", 1200, 1000,
                 "锻造装备：斧类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30410, "银纹战锤", "silver_hammer", "equip", "weapon", 110003, 2, "2x3", 1200, 1000,
                 "锻造装备：锤类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30411, "炎晶魔杖", "flame_crystal_wand", "equip", "weapon", 110003, 3, "1x4", 2600, 2200,
                 "锻造装备：魔杖类武器；可摆柜台出售与附魔", quality=33003),
        item_row(30412, "龙鳞铠甲", "dragon_scale_armor", "equip", "armor", 110003, 4, "2x3", 5000, 4200,
                 "锻造装备：护甲；可摆柜台出售与附魔", quality=33004),
        # 6 件失败产物（基础价 5–20 μ，品质固定 1 档）
        item_row(30413, "长剑残坯", "sword_dregs", "material", "", 110003, 1, "1x1", 10, 5,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        item_row(30414, "皮甲残片", "armor_dregs", "material", "", 110003, 1, "1x1", 8, 4,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        item_row(30415, "战斧残刃", "axe_dregs", "material", "", 110003, 1, "1x1", 12, 6,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        item_row(30416, "战锤残坯", "hammer_dregs", "material", "", 110003, 1, "1x1", 12, 6,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        item_row(30417, "魔杖残坯", "wand_dregs", "material", "", 110003, 1, "1x1", 15, 8,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        item_row(30418, "龙铠残片", "dragon_armor_dregs", "material", "", 110003, 1, "1x1", 20, 10,
                 "锻造失败产物：不进入任何配方，可低价出售", quality=33001),
        # 机械与 3 本配方书
        item_row(30419, "魔导锻造机", "magic_forge", "machine", "", 110003, 1, "3x2", 150, 120,
                 "锻造机械：输入区/输出区/符文区 8×6，无液体容量，每晚 12 点；双击打开机械窗",
                 slot="floor,display", quality=33002, input_area="8x6", output_area="8x6",
                 rune_area="8x6", energy_kinds="fire", work_per_night=12, liquid_capacity=0),
        item_row(30420, "基础锻造术", "basic_forging", "recipe_book", "", 110003, 1, "1x1", 0, 0,
                 "锻造配方书：含长剑、皮甲、铁锤、铁斧、学徒魔杖与银纹战斧（2 级入门）配方", slot="floor,display", quality=33002),
        item_row(30421, "进阶锻造术", "advanced_forging", "recipe_book", "", 110003, 3, "1x1", 150, 130,
                 "锻造配方书：含银纹战锤、精钢长剑、精钢胸甲与炎晶魔杖配方", slot="floor,display", quality=33002),
        item_row(30422, "高阶锻造术", "master_forging", "recipe_book", "", 110003, 4, "1x1", 900, 800,
                 "锻造配方书：含龙鳞铠甲、星陨巨剑、龙鳞战锤、星银战斧与龙晶魔杖配方", slot="floor,display", quality=33002),
        # 第二版新增 9 件装备：每胚子低／中／高 3 档
        item_row(30423, "铁锤", "iron_hammer", "equip", "weapon", 110003, 1, "2x2", 380, 320,
                 "锻造装备：低阶锤类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30424, "铁斧", "iron_axe", "equip", "weapon", 110003, 1, "2x2", 400, 340,
                 "锻造装备：低阶斧类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30425, "学徒魔杖", "apprentice_wand", "equip", "weapon", 110003, 1, "1x2", 450, 380,
                 "锻造装备：低阶魔杖类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30426, "精钢长剑", "steel_longsword", "equip", "weapon", 110003, 2, "1x4", 1000, 850,
                 "锻造装备：中阶剑类武器；可摆柜台出售与附魔", quality=33002),
        item_row(30427, "精钢胸甲", "steel_breastplate", "equip", "armor", 110003, 2, "2x2", 900, 760,
                 "锻造装备：中阶护甲；可摆柜台出售与附魔", quality=33002),
        item_row(30428, "星陨巨剑", "meteor_greatsword", "equip", "weapon", 110003, 4, "1x4", 5000, 4200,
                 "锻造装备：高阶剑类武器；可摆柜台出售与附魔", quality=33004),
        item_row(30429, "龙鳞战锤", "dragon_scale_hammer", "equip", "weapon", 110003, 4, "2x3", 4800, 4000,
                 "锻造装备：高阶锤类武器；可摆柜台出售与附魔", quality=33004),
        item_row(30430, "星银战斧", "star_silver_axe", "equip", "weapon", 110003, 4, "2x3", 4800, 4000,
                 "锻造装备：高阶斧类武器；可摆柜台出售与附魔", quality=33004),
        item_row(30431, "龙晶魔杖", "dragon_crystal_wand", "equip", "weapon", 110003, 4, "1x4", 5500, 4600,
                 "锻造装备：高阶魔杖类武器；可摆柜台出售与附魔", quality=33004),
    ]
    for row in rows:
        set_row(ws, row)
    wb.save(os.path.join(TABLE_DIR, "item.xlsx"))
    print("item.xlsx 已更新：%d 条锻造物品（30400–30431）" % len(rows))


def update_effects():
    wb, ws = open_sheet("item_effect")
    rows = [
        {"*id": 31023, "item_id": 30420, "use_kind": "read", "target_kind": "",
         "effect_type": "unlock_entries", "effect_params": "craft_id=110003",
         "cond_kind": "", "cond_subject": "", "cond_value": 0,
         "desc": "配方书《基础锻造术》：按 forge.unlock_item_id 倒查它包含的配方"},
        {"*id": 31024, "item_id": 30421, "use_kind": "read", "target_kind": "",
         "effect_type": "unlock_entries", "effect_params": "craft_id=110003",
         "cond_kind": "", "cond_subject": "", "cond_value": 0,
         "desc": "配方书《进阶锻造术》：按 forge.unlock_item_id 倒查它包含的配方"},
        {"*id": 31025, "item_id": 30422, "use_kind": "read", "target_kind": "",
         "effect_type": "unlock_entries", "effect_params": "craft_id=110003",
         "cond_kind": "", "cond_subject": "", "cond_value": 0,
         "desc": "配方书《高阶锻造术》：按 forge.unlock_item_id 倒查它包含的配方"},
    ]
    for row in rows:
        set_row(ws, row)
    wb.save(os.path.join(TABLE_DIR, "item_effect.xlsx"))
    print("item_effect.xlsx 已更新：%d 条锻造配方书 read 效果" % len(rows))


def update_craft():
    wb, ws = open_sheet("craft")
    hdr = headers(ws)
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, 1).value) == "110003":
            ws.cell(r, hdr.index("machine_item_id") + 1).value = 30419
            ws.cell(r, hdr.index("unlock_item_id") + 1).value = 30420
            ws.cell(r, hdr.index("desc") + 1).value = "锻造：魔导锻造机（30419）、基础锻造术（30420）"
            break
    wb.save(os.path.join(TABLE_DIR, "craft.xlsx"))
    print("craft.xlsx 已更新：110003 machine_item_id=30419 / unlock_item_id=30420")


if __name__ == "__main__":
    update_forge()
    update_items()
    update_effects()
    update_craft()
