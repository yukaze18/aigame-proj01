# -*- coding: utf-8 -*-
"""2026-12-23 落地 13 篇第三版《熟练度与升级》表侧：
  · 新建 skill_line.xlsx（号段 23，三条生产线）
  · proficiency.xlsx 改为通用列（line_id/level/effect_kind/effect_value/exp_to_next/unlock_item_id）
    并补炼金／锻造行（160001–160012）
  · craft.skill_ids 改指向 skill_line.id（230001–230003）
  · ui_text / ui_layout 补日程弹窗状态页与成长线列表键
  · item 30500 + item_effect 31026：item_effect.proficiency 的最小可测配置
  · 解锁物先用现有物品／配方书（price_buy > 0）落最小可测配置，内容 id 定稿后替换（TODO）
幂等：重复运行结果一致。运行后必须再跑 python Tools/export-tables.py。
"""
import os
import sys

from openpyxl import Workbook, load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def headers(ws):
    return [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]


def open_sheet(name):
    path = os.path.join(DT, name + ".xlsx")
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    return wb, ws


def set_rows(ws, rows, key_field):
    hdr = headers(ws)
    idx = {name: i + 1 for i, name in enumerate(hdr) if name}
    key_col = idx[key_field]
    existing = {}
    for r in range(6, ws.max_row + 1):
        v = ws.cell(r, key_col).value
        if v is not None and str(v).strip() != "":
            existing[str(v)] = r
    for row in rows:
        k = str(row[key_field])
        target = existing.get(k)
        if target is None:
            target = ws.max_row + 1
            existing[k] = target
        for name, col in idx.items():
            if name in row:
                ws.cell(target, col).value = row[name]
            elif name == "kind_cn" and ws.title == "item":
                ws.cell(target, col).value = '=IFERROR(VLOOKUP($D%d,item_kind!$B:$C,2,FALSE),"")' % target


def write_sheet(name, fname_line, cols, rows):
    """cols: [(field, cn, type, mark), ...]"""
    wb = Workbook()
    ws = wb.active
    ws.title = name
    ws.cell(1, 1).value = fname_line
    for c, (field, cn, typ, mark) in enumerate(cols, 1):
        ws.cell(2, c).value = field
        ws.cell(3, c).value = cn
        ws.cell(4, c).value = typ
        ws.cell(5, c).value = mark
    for i, row in enumerate(rows):
        for c, val in enumerate(row, 1):
            ws.cell(6 + i, c).value = val
    wb.save(os.path.join(DT, name + ".xlsx"))


def build_skill_line():
    cols = [
        ("*id", "成长线 id（号段 23）", "int", "c"),
        ("name", "显示名（状态页列表与飘字用）", "string", "c"),
        ("max_level", "等级上限（≥1）", "int", "c"),
        ("source_kind", "成长来源标识（生产写 output；本系统只登记）", "string", "c"),
        ("value_per_exp", "每 1 点经验折算的物品价值 μ（采用价值折算的线必填 >0）", "int", "c"),
        ("desc", "说明：谁在什么时点加经验、等级效果写在哪篇", "string", "c"),
    ]
    lines = [
        (230001, "魔法烹饪", 4, "output", 10, "成功出品按本次产出物品价值折算经验（06／07 篇、13 篇《物品价值折算规则》）；等级效果见 07 篇"),
        (230002, "炼金术", 4, "output", 10, "成功出品按本次产出物品价值折算经验（06／08 篇、13 篇《物品价值折算规则》）；等级效果见 08 篇"),
        (230003, "锻造", 4, "output", 10, "成功出品按本次产出物品价值折算经验（06／09 篇、13 篇《物品价值折算规则》）；等级效果见 09 篇"),
    ]
    write_sheet("skill_line", "FileName: skill_line ｜ 成长线（13 篇）", cols, lines)


def build_proficiency():
    cols = [
        ("*id", "档位 id（号段 16）", "int", "c"),
        ("line_id", "成长线 id（skill_line.id）", "int", "c"),
        ("level", "等级 1–max_level（连续）", "int", "c"),
        ("effect_kind", "等级效果类别（生产写 unlock；由接入方解释）", "string", "c"),
        ("effect_value", "等级效果参数（生产写当前等级数）", "string", "c"),
        ("exp_to_next", "涨到下一档需要的经验点数；最高级＝0", "int", "c"),
    ]
    rows = []
    pid = 160001
    for line_id in (230001, 230002, 230003):
        for lv in range(1, 5):
            rows.append((
                pid, line_id, lv, "unlock", str(lv),
                0 if lv == 4 else [60, 150, 300][lv - 1],
            ))
            pid += 1
    write_sheet("proficiency", "FileName: proficiency ｜ 熟练度档位（13 篇）", cols, rows)


def update_craft():
    wb, ws = open_sheet("craft")
    set_rows(ws, [
        {"*id": 110001, "growth_source": "", "skill_ids": "230001"},
        {"*id": 110002, "growth_source": "", "skill_ids": "230002"},
        {"*id": 110003, "growth_source": "", "skill_ids": "230003"},
        {"*id": 110004, "growth_source": "", "skill_ids": ""},
    ], "*id")
    wb.save(os.path.join(DT, "craft.xlsx"))


UI_TEXT = [
    ("day_entry", "日程", "日程", "左上状态卡日期行入口"),
    ("day_tab_calendar", "日历", "日历", "日程弹窗页签"),
    ("day_tab_night", "夜间报告", "夜间报告", "日程弹窗页签"),
    ("day_tab_status", "状态", "状态", "日程弹窗页签"),
    ("day_fee_tag", "缴费", "缴费", "日历缴费日红标签"),
    ("day_hint", "缴费日别忘了留出现金", "缴费日别忘了留出现金", "日历底部提示条"),
    ("day_night_yesterday", "昨天", "昨天", "夜间报告页"),
    ("day_night_today", "今天", "今天", "夜间报告页"),
    ("day_night_deals", "夜间报告·昨天成交行", "成交 {0} 笔 · 进账 {1} μ · 花出 {2} μ", "04 篇《界面 - 夜间报告页》"),
    ("day_night_guests", "夜间报告·昨天接待行", "接待 {0} 位客人", "04 篇《界面 - 夜间报告页》"),
    ("day_night_expected", "夜间报告·今天预计来客", "预计来客 {0} 位（店铺等级 {1}）", "04 篇《界面 - 夜间报告页》"),
    ("day_night_fee_far", "夜间报告·距缴费", "距缴费还有 {0} 天", "04 篇《界面 - 夜间报告页》"),
    ("day_night_fee_today", "夜间报告·今天缴费", "今天缴费 · {0} μ", "04 篇《界面 - 夜间报告页》"),
    ("day_night_owed", "夜间报告·欠费行", "欠 {0} μ 未清", "04 篇《界面 - 夜间报告页》"),
    ("day_hint_far", "日历底部提示·距缴费", "距缴费还有 {0} 天", "04 篇《界面 - 日历页》"),
    ("day_hint_today", "日历底部提示·今天缴费", "今天缴费 · {0} μ", "04 篇《界面 - 日历页》"),
    ("day_hint_owed", "日历底部提示·欠费", "欠 {0} μ，下一期必须付清", "04 篇《界面 - 日历页》"),
    ("day_status_cash", "你当前的现金", "你当前的现金", "状态页左列标题"),
    ("day_status_assets", "预估总资产", "预估总资产", "状态页右列标题"),
    ("day_status_assets_note", "现金 ＋ 全部物品的卖出价", "现金 ＋ 全部物品的卖出价", "状态页右列说明"),
    ("growth_title", "成长线", "成长线", "状态页成长线列表标题"),
    ("growth_line_xy", "成长线行（未满）", "{0} · 第 {1} 级 · 经验 {2}／{3}", "13 篇《界面 - 成长线列表》"),
    ("growth_line_full", "成长线行（经验已满）", "{0} · 第 {1} 级 · 经验已满", "13 篇《界面状态规则》"),
    ("growth_line_max", "成长线行（已满级）", "{0} · 第 {1} 级 · 已满级", "13 篇《界面状态规则》"),
    ("growth_upgrade", "升级", "升级", "成长线行尾按钮"),
    ("growth_toast_exp", "成长飘字", "{0}熟练度 +{1}", "13 篇《成长反馈》"),
    ("growth_toast_up", "升级飘字", "{0}升到第 {1} 级", "13 篇《界面状态规则》"),
    ("growth_toast_no_money", "升级失败·现金不足", "钱不够，买不下这一档", "13 篇《界面状态规则》"),
    ("growth_toast_bag_full", "升级失败·物品栏放不下", "物品栏放不下", "13 篇《界面状态规则》"),
    ("growth_level_locked", "配方等级不足提示", "等级还不够，做不了这件", "06／07 篇"),
]

UI_LAYOUT = [
    ("day_dialog", "日程弹窗", 250, 44, 1420, 966, None, None, None, None, "04 篇《界面 - 日程弹窗》", "day"),
    ("day_tab_calendar", "页签·日历", 636, 150, 200, 44, None, None, None, None, "04 篇", "day"),
    ("day_tab_night", "页签·夜间报告", 860, 150, 200, 44, None, None, None, None, "04 篇", "day"),
    ("day_tab_status", "页签·状态", 1084, 150, 200, 44, None, None, None, None, "04 篇", "day"),
    ("day_grid", "日历格区", 416, 236, 1088, 480, 7, 2, 26, 2, "7 列 × 2 行 = 14 天", "day"),
    ("day_hint", "日历底部提示条", 416, 744, 1088, 66, None, None, None, None, "04 篇", "day"),
    ("day_night", "夜间报告正文区", 416, 236, 1088, 500, None, None, None, None, "04 篇", "day"),
    ("day_status_cash", "状态·当前现金", 480, 520, 420, 120, None, None, None, None, "04 篇", "day"),
    ("day_status_assets", "状态·预估总资产", 1020, 520, 420, 120, None, None, None, None, "04 篇", "day"),
    ("day_growth", "状态·成长线列表区块", 416, 664, 1088, 200, None, None, None, None, "13 篇《界面 - 成长线列表》；两列数字下方", "day"),
]


def update_ui_text():
    wb, ws = open_sheet("ui_text")
    rows = [{"*key": k, "cn": cn, "text": text, "desc": desc} for k, cn, text, desc in UI_TEXT]
    set_rows(ws, rows, "*key")
    wb.save(os.path.join(DT, "ui_text.xlsx"))


def update_ui_layout():
    wb, ws = open_sheet("ui_layout")
    rows = []
    for k, cn, x, y, w, h, cols, rws, cell, gap, desc, scene in UI_LAYOUT:
        rows.append({"*key": k, "cn": cn, "x": x, "y": y, "w": w, "h": h,
                     "cols": cols, "rows": rws, "cell": cell, "gap": gap, "desc": desc, "scene": scene})
    set_rows(ws, rows, "*key")
    wb.save(os.path.join(DT, "ui_layout.xlsx"))


def update_item_and_effect():
    wb, ws = open_sheet("item")
    set_rows(ws, [{
        "*id": 30500, "name": "熟练度试作卷", "en_name": "prof_scroll", "kind": "material",
        "tags": None, "craft_id": 0, "level": 1, "size": "1x1", "inner_grid": None,
        "slot_kinds": "floor,counter,display", "price_sell": 0, "price_buy": 0, "price_fake": 0,
        "quality_id": 33001, "tell_ids": None, "unlock_proficiency_id": 0, "stack": 0,
        "art": None, "desc": "TODO 最小可测物品：使用后给魔法烹饪成长线 +10 经验（13 篇 item_effect.proficiency / 02 篇效果字典）",
        "price_base": 0, "shape_holes": None, "container_kind": None, "accept_kind": None,
        "charge_max": 0, "is_container": 0, "reject_kind": None, "liquid_ml": 0,
        "input_area": None, "output_area": None, "rune_area": None, "energy_kinds": None,
        "work_per_night": 0, "liquid_capacity": 0,
    }], "*id")
    wb.save(os.path.join(DT, "item.xlsx"))

    wb2, ws2 = open_sheet("item_effect")
    set_rows(ws2, [{
        "*id": 31026, "item_id": 30500, "use_kind": "use", "target_kind": None,
        "effect_type": "proficiency", "effect_params": "line_id=230001;exp=10",
        "cond_kind": None, "cond_subject": None, "cond_value": 0,
        "desc": "熟练度试作卷：使用后给魔法烹饪成长线 +10 经验（13 篇《通用成长效果规则》）",
    }], "*id")
    wb2.save(os.path.join(DT, "item_effect.xlsx"))


if __name__ == "__main__":
    build_skill_line()
    build_proficiency()
    update_craft()
    update_ui_text()
    update_ui_layout()
    update_item_and_effect()
    print("13 篇表侧已写入：skill_line / proficiency / craft / ui_text / ui_layout / item 30500 / item_effect 31026")
    print("下一步：python Tools/export-tables.py")
