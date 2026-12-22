# -*- coding: utf-8 -*-
"""把 08 第三版（炼金术）落到 xlsx 表：改 alchemy 结构、补样例配方与炼金药材/物品/工具效果/全局配置。

可重复运行：表里已有同 id 的行会更新，不会重复追加。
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


def open_sheet(name):
    path = os.path.join(TABLE_DIR, name + ".xlsx")
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    return wb, ws


def headers(ws):
    return [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]


def set_row(ws, header_row, key_col, row_dict):
    """按第 2 行字段名写一行；已有同主键就覆盖，否则追加。"""
    hdr = [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]
    idx = {name: i + 1 for i, name in enumerate(hdr) if name}
    key = ws.cell(2, key_col).value
    target = None
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, key_col).value) == str(row_dict.get(key)):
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


def update_alchemy():
    wb, ws = open_sheet("alchemy")
    # 旧 14 列 → 新 15 列（base_item_id 退役为 base_items，新增 liquid_items）
    cols = [
        ("*id", "编号（号段 13）", "int", "c"),
        ("name", "药水名", "string", "c"),
        ("craft_id", "属于哪个玩法", "int", "c"),
        ("base_items", "主药 {item_id,count} 数组（至少 1 条）", "json", "c"),
        ("aux_items", "辅料 {item_id,count} 数组（至少 1 条）", "json", "c"),
        ("liquid_items", "锅底液体 {item_id,count} 数组（恰含一种基底）", "json", "c"),
        ("output_item_id", "成功产出物", "int", "c"),
        ("output_count", "产出件数", "int", "c"),
        ("work_need", "累计工作量（≥12，不设立即完成）", "int", "c"),
        ("heat_level", "最低成功火候档 1–4", "int", "c"),
        ("fail_item_id", "失败产物（固定 1 件、品质 1 档）", "int", "c"),
        ("quality_rules", "品质规则 {cond_key,quality_id} 数组（四键）", "json", "c"),
        ("unlock_item_id", "解锁配方书 item.id（0＝初始可用）", "int", "c"),
        ("visible_from_day", "第几天可见（0＝第 1 天）", "int", "c"),
        ("desc", "说明", "string", "c"),
    ]
    # 清掉旧列内容，重写表头与样例行
    for r in range(2, ws.max_row + 1):
        for c in range(1, ws.max_column + 1):
            ws.cell(r, c).value = None
    for c, (field, cn, typ, mark) in enumerate(cols, 1):
        ws.cell(2, c).value = field
        ws.cell(3, c).value = cn
        ws.cell(4, c).value = typ
        ws.cell(5, c).value = mark

    def q(high):
        rules = [
            {"cond_key": "magic=1&heat=4&input_quality>=3&portion>=2", "quality_id": 33004},
            {"cond_key": "magic=1&heat>=3", "quality_id": 33003},
            {"cond_key": "input_quality>=2", "quality_id": 33002},
        ]
        return json.dumps(rules, ensure_ascii=False)

    rows = [
        dict(id=130001, name="清创药水", craft_id=110002,
             base_items=json.dumps([{"item_id": 30307, "count": 1}, {"item_id": 30340, "count": 2}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30033, "count": 1}, {"item_id": 30036, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30027, "count": 2}], ensure_ascii=False),
             output_item_id=30320, output_count=1, work_need=12, heat_level=2, fail_item_id=30311,
             quality_rules=q(4), unlock_item_id=30390, visible_from_day=1,
             desc="炼金药水：主药月见花粉与银叶木，辅料霜晶与净化盐，净水为基底；过夜熬制。失败产物清创药渣。"),
        dict(id=130002, name="暖身药水", craft_id=110002,
             base_items=json.dumps([{"item_id": 30308, "count": 1}, {"item_id": 30340, "count": 1}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30034, "count": 1}, {"item_id": 30342, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30303, "count": 2}], ensure_ascii=False),
             output_item_id=30321, output_count=1, work_need=12, heat_level=1, fail_item_id=30312,
             quality_rules=q(4), unlock_item_id=30390, visible_from_day=1,
             desc="炼金药水：主药焰铃花粉与银叶木，辅料焰髓与槲寄生，清油为基底；过夜熬制。失败产物暖身药渣。"),
        dict(id=130003, name="醒神药水", craft_id=110002,
             base_items=json.dumps([{"item_id": 30307, "count": 2}, {"item_id": 30340, "count": 1}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30033, "count": 1}, {"item_id": 30342, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30027, "count": 2}, {"item_id": 30305, "count": 1}], ensure_ascii=False),
             output_item_id=30001, output_count=1, work_need=24, heat_level=3, fail_item_id=30313,
             quality_rules=q(4), unlock_item_id=30390, visible_from_day=1,
             desc="炼金药水：月见花粉与银叶木为主药，霜晶与槲寄生为辅料，净水＋苦艾草萃取液为锅底液体。"),
        dict(id=130004, name="抗蚀药水", craft_id=110002,
             base_items=json.dumps([{"item_id": 30340, "count": 2}, {"item_id": 30307, "count": 1}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30036, "count": 2}, {"item_id": 30343, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30304, "count": 2}, {"item_id": 30305, "count": 1}], ensure_ascii=False),
             output_item_id=30322, output_count=1, work_need=24, heat_level=2, fail_item_id=30314,
             quality_rules=q(4), unlock_item_id=30391, visible_from_day=1,
             desc="炼金药水：主药银叶木与月见花粉，辅料净化盐与龙血树脂，酒精为基底＋苦艾草萃取液；过夜熬制。"),
        dict(id=130005, name="熔火药水", craft_id=110002,
             base_items=json.dumps([{"item_id": 30308, "count": 2}, {"item_id": 30340, "count": 1}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30034, "count": 2}, {"item_id": 30343, "count": 1}, {"item_id": 30009, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30304, "count": 3}, {"item_id": 30306, "count": 2}, {"item_id": 30345, "count": 1}], ensure_ascii=False),
             output_item_id=30323, output_count=1, work_need=48, heat_level=4, fail_item_id=30315,
             quality_rules=q(4), unlock_item_id=30391, visible_from_day=1,
             desc="炼金药水：主药焰铃花粉与银叶木，辅料焰髓、龙血树脂与附魔石，酒精为基底＋焰铃花萃取液与龙息草萃取液；火候 4 需魔火。"),
        dict(id=130006, name="龙晶药剂", craft_id=110002,
             base_items=json.dumps([{"item_id": 30341, "count": 1}, {"item_id": 30307, "count": 1}], ensure_ascii=False),
             aux_items=json.dumps([{"item_id": 30308, "count": 2}, {"item_id": 30033, "count": 2}, {"item_id": 30343, "count": 1}], ensure_ascii=False),
             liquid_items=json.dumps([{"item_id": 30304, "count": 4}, {"item_id": 30306, "count": 2}], ensure_ascii=False),
             output_item_id=30324, output_count=1, work_need=84, heat_level=4, fail_item_id=30316,
             quality_rules=q(4), unlock_item_id=30392, visible_from_day=1,
             desc="炼金药水：主药龙血木与月见花粉，辅料焰铃花粉、霜晶与龙血树脂，酒精为基底＋焰铃花萃取液；火候 4 需魔火。"),
    ]
    for i, row in enumerate(rows):
        r = 6 + i
        for c, (field, _, _, _) in enumerate(cols, 1):
            ws.cell(r, c).value = row.get(field.lstrip("*"))
    wb.save(os.path.join(TABLE_DIR, "alchemy.xlsx"))
    print("alchemy.xlsx 已更新：%d 条样例配方" % len(rows))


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
        item_row(30300, "炼金釜", "cauldron", "machine", "", 110002, 1, "3x2", 150, 120,
                 "炼金机械：输入区/输出区/符文区 8×6，锅底容量 600 ml，每晚 12 点；双击打开机械窗",
                 slot="floor,display", quality=33002, input_area="8x6", output_area="8x6",
                 rune_area="8x6", energy_kinds="fire", work_per_night=12, liquid_capacity=600),
        item_row(30301, "研磨器", "grinder", "tool", "", 110002, 1, "1x1", 150, 120,
                 "研磨工具：月见花→月见花粉、焰铃花→焰铃花粉；可重复使用，不消耗"),
        item_row(30302, "萃取器", "extractor", "tool", "", 110002, 1, "1x1", 240, 200,
                 "萃取工具：苦艾草→苦艾草萃取液、焰铃花→焰铃花萃取液、龙息草→龙息草萃取液；可重复使用，不消耗"),
        item_row(30303, "清油", "clear_oil", "material", "liquid", 110002, 1, "2x2", 5, 5,
                 "炼金与烹饪共用的油基底；1 件＝1 份＝10 ml", liquid_ml=10),
        item_row(30304, "酒精", "alcohol", "material", "liquid", 110002, 1, "2x2", 15, 15,
                 "炼金基底液体（酒精）；1 件＝1 份＝10 ml", liquid_ml=10),
        item_row(30305, "苦艾草萃取液", "wormwood_extract", "material", "liquid", 110002, 1, "2x2", 35, 30,
                 "萃取液：由苦艾草萃取；1 件＝1 份＝10 ml", liquid_ml=10),
        item_row(30306, "焰铃花萃取液", "bellflower_extract", "material", "liquid", 110002, 2, "2x2", 45, 40,
                 "萃取液：由焰铃花萃取；1 件＝1 份＝10 ml", liquid_ml=10),
        item_row(30307, "月见花粉", "moonblossom_powder", "material", "", 110002, 1, "1x1", 25, 20,
                 "研磨产物：月见花研磨而成；炼金配方直接引用"),
        item_row(30308, "焰铃花粉", "bellflower_powder", "material", "", 110002, 1, "1x1", 35, 30,
                 "研磨产物：焰铃花研磨而成；炼金配方直接引用"),
        item_row(30309, "月见花", "moonblossom", "material", "", 110002, 1, "2x2", 12, 10,
                 "可用研磨器研成月见花粉"),
        item_row(30310, "焰铃花", "bellflower", "material", "", 110002, 2, "2x2", 20, 16,
                 "可用研磨器研成焰铃花粉，或用萃取器萃成焰铃花萃取液"),
        item_row(30311, "清创药渣", "cleansing_dregs", "material", "", 110002, 1, "1x1", 10, 5,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30312, "暖身药渣", "warming_dregs", "material", "", 110002, 1, "1x1", 10, 5,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30313, "醒神药渣", "refreshing_dregs", "material", "", 110002, 1, "1x1", 12, 6,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30314, "抗蚀药渣", "resist_dregs", "material", "", 110002, 1, "1x1", 12, 6,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30315, "熔火药渣", "firepowder_dregs", "material", "", 110002, 1, "1x1", 15, 8,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30316, "龙晶药渣", "dragon_crystal_dregs", "material", "", 110002, 1, "1x1", 20, 10,
                 "失败产物：不进入任何配方，可低价出售"),
        item_row(30320, "清创药水", "cleansing_potion", "medicine", "", 110002, 1, "1x1", 80, 70,
                 "炼金药水：清创；可直接摆柜台出售", quality=33002, stack=5),
        item_row(30321, "暖身药水", "warming_potion", "medicine", "", 110002, 1, "1x1", 100, 85,
                 "炼金药水：暖身；可直接摆柜台出售", quality=33002, stack=5),
        item_row(30322, "抗蚀药水", "resist_potion", "medicine", "", 110002, 2, "1x1", 220, 190,
                 "炼金药水：抗蚀；可直接摆柜台出售", quality=33002, stack=5),
        item_row(30323, "熔火药水", "firepowder_potion", "medicine", "", 110002, 3, "1x1", 520, 450,
                 "炼金药水：熔火；可直接摆柜台出售", quality=33002, stack=5),
        item_row(30324, "龙晶药剂", "dragon_crystal_elixir", "medicine", "", 110002, 4, "1x1", 1000, 850,
                 "炼金药水：龙晶；可直接摆柜台出售", quality=33002, stack=5),
        item_row(30390, "基础炼金术", "basic_alchemy", "recipe_book", "", 110002, 1, "1x1", 0, 0,
                 "炼金配方书：含清创药水、暖身药水与醒神药水配方", slot="floor,display", quality=33002),
        item_row(30391, "进阶配方书", "advanced_alchemy", "recipe_book", "", 110002, 3, "1x1", 400, 350,
                 "炼金配方书：含抗蚀药水与熔火药水配方", slot="floor,display", quality=33002),
        item_row(30392, "高阶配方书", "master_alchemy", "recipe_book", "", 110002, 4, "1x1", 900, 800,
                 "炼金配方书：含龙晶药剂配方", slot="floor,display", quality=33002),
        item_row(30393, "炼金工具", "alchemy_toolkit", "tool", "", 110002, 1, "1x1", 400, 350,
                 "炼金术开线工具：买齐它和炼金釜并摆出炼金釜后开线"),
        item_row(30340, "银叶木", "silverleaf_wood", "material", "", 110002, 1, "2x2", 12, 10,
                 "魔法木材：银白色叶脉；可作炼金主药或辅料"),
        item_row(30341, "龙血木", "dragonblood_wood", "material", "", 110002, 4, "2x2", 120, 100,
                 "沁有龙血树脂的深红木材；4 级炼金主药"),
        item_row(30342, "槲寄生", "mistletoe", "material", "", 110002, 1, "2x2", 16, 14,
                 "寄生类魔法草药；直接作炼金辅料"),
        item_row(30343, "龙血树脂", "dragonblood_resin", "material", "", 110002, 2, "2x2", 40, 35,
                 "龙血木凝出的深红树脂；直接作炼金辅料"),
        item_row(30344, "龙息草", "dragonbreath_herb", "material", "", 110002, 2, "2x2", 25, 20,
                 "可用萃取器萃成龙息草萃取液"),
        item_row(30345, "龙息草萃取液", "dragonbreath_extract", "material", "liquid", 110002, 3, "2x2", 60, 50,
                 "萃取液：由龙息草萃取；1 件＝1 份＝10 ml", liquid_ml=10),
    ]
    for row in rows:
        set_row(ws, 2, 1, row)
    wb.save(os.path.join(TABLE_DIR, "item.xlsx"))
    print("item.xlsx 已更新：%d 条炼金物品" % len(rows))


def update_effects():
    wb, ws = open_sheet("item_effect")
    rows = [
        dict(**{"*id": 31017, "item_id": 30301, "use_kind": "process", "target_kind": "material",
                "effect_type": "grind", "effect_params": "from=30309;to=30307;count=1;keep_quality=1",
                "cond_kind": "", "cond_subject": "", "cond_value": 0, "desc": "研磨：月见花→月见花粉"}),
        dict(**{"*id": 31018, "item_id": 30301, "use_kind": "process", "target_kind": "material",
                "effect_type": "grind", "effect_params": "from=30310;to=30308;count=1;keep_quality=1",
                "cond_kind": "", "cond_subject": "", "cond_value": 0, "desc": "研磨：焰铃花→焰铃花粉"}),
        dict(**{"*id": 31019, "item_id": 30302, "use_kind": "process", "target_kind": "material",
                "effect_type": "extract", "effect_params": "from=30035;to=30305;count=1;keep_quality=1",
                "cond_kind": "", "cond_subject": "", "cond_value": 0, "desc": "萃取：苦艾草→苦艾草萃取液"}),
        dict(**{"*id": 31020, "item_id": 30302, "use_kind": "process", "target_kind": "material",
                "effect_type": "extract", "effect_params": "from=30310;to=30306;count=1;keep_quality=1",
                "cond_kind": "", "cond_subject": "", "cond_value": 0, "desc": "萃取：焰铃花→焰铃花萃取液"}),
        dict(**{"*id": 31022, "item_id": 30302, "use_kind": "process", "target_kind": "material",
                "effect_type": "extract", "effect_params": "from=30344;to=30345;count=1;keep_quality=1",
                "cond_kind": "", "cond_subject": "", "cond_value": 0, "desc": "萃取：龙息草→龙息草萃取液"}),
    ]
    for row in rows:
        set_row(ws, 2, 1, row)
    wb.save(os.path.join(TABLE_DIR, "item_effect.xlsx"))
    print("item_effect.xlsx 已更新：%d 条研磨/萃取转换" % len(rows))


def update_craft():
    wb, ws = open_sheet("craft")
    hdr = headers(ws)
    for r in range(6, ws.max_row + 1):
        if str(ws.cell(r, 1).value) == "110002":
            ws.cell(r, hdr.index("machine_item_id") + 1).value = 30300
            ws.cell(r, hdr.index("unlock_item_id") + 1).value = 30393
            ws.cell(r, hdr.index("desc") + 1).value = "炼金术：炼金釜（30300）、炼金工具（30393）"
            break
    wb.save(os.path.join(TABLE_DIR, "craft.xlsx"))
    print("craft.xlsx 已更新：炼金术 machine_item_id=30300 / unlock_item_id=30393")


def update_global():
    wb, ws = open_sheet("global")
    base = "30027,30303,30304"
    kit = ";".join([
        "30300:1", "30393:1", "30301:1", "30302:1", "30390:1", "30391:1", "30392:1",
        "30303:4", "30304:4", "30305:2", "30306:2", "30307:2", "30308:2", "30309:2", "30310:2",
        "30340:4", "30341:2", "30342:2", "30343:2", "30344:2", "30345:2",
        "30033:2", "30034:2", "30035:2", "30036:2", "30009:2", "30001:1",
        "30027:4", "30038:2", "30039:2",
        "30311:1", "30312:1", "30313:1", "30314:1", "30315:1", "30316:1",
        "30320:1", "30321:1", "30322:1", "30323:1", "30324:1",
    ])
    set_row(ws, 2, 1, {"*id": "alchemy_base_liquid_ids", "value": base, "type": "string",
                        "desc": "炼金术三种基底液体 item.id（净水／清油／酒精），逗号分隔；导出校验与运行共用"})
    set_row(ws, 2, 1, {"*id": "gm_alchemy_items", "value": kit, "type": "string",
                        "desc": "GM「添加全部炼金测试物品」清单（格式 item_id:数量;…）"})
    wb.save(os.path.join(TABLE_DIR, "global.xlsx"))
    print("global.xlsx 已更新：alchemy_base_liquid_ids / gm_alchemy_items")


if __name__ == "__main__":
    update_alchemy()
    update_items()
    update_effects()
    update_craft()
    update_global()
