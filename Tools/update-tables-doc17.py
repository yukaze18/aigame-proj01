# -*- coding: utf-8 -*-
"""2026-12-25 落地 17 篇《环境状态》表侧（第五版）。

- 新建 `env_state`（号段 64，18 条：7 固定 ＋ 11 随机）
- 新建 `env_effect`（号段 65，18 条：每个状态一条 price，±10%/±25%/±50%）
- `global` 补 env_active_max / env_random_per_day
- `item` 补 8 本 document 类书籍（30051–30058），并给 30044、8 本配方书与新书加 book 标签
- 同步 `目录.xlsx` 与 `Tools/table-templates/` 快照

幂等：重复运行结果一致。运行后必须再跑 python Tools/export-tables.py。
"""
import os
import shutil
import sys

from openpyxl import Workbook, load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")
TEMPLATES = os.path.join(ROOT, "Tools", "table-templates")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def open_sheet(name):
    path = os.path.join(DT, name + ".xlsx")
    wb = load_workbook(path)
    return wb, wb[wb.sheetnames[0]]


def headers(ws):
    return [ws.cell(2, c).value for c in range(1, ws.max_column + 1)]


def write_sheet(name, fname_line, cols, rows):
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


# id, 名称, 触发, 起始日, 持续, weight, 冷却, 互斥组, priority, 价格效果 value
ENV_ROWS = [
    (64001, "丰饶季", "random", 3, 2, 10, 6, "food", 0, -0.10),
    (64002, "教皇出巡", "fixed", 10, 3, 0, 0, "food", 10, 0.50),
    (64003, "贵族施舍", "fixed", 11, 3, 0, 0, "food", 5, -0.25),
    (64004, "商会药品特卖", "random", 5, 2, 10, 6, "medicine", 5, -0.25),
    (64005, "瘟疫蔓延", "fixed", 16, 4, 0, 0, "medicine", 10, 0.50),
    (64006, "药材短缺", "random", 24, 2, 8, 8, "medicine", 0, 0.10),
    (64007, "矿山复工", "random", 7, 2, 10, 6, "material", 0, -0.10),
    (64008, "魔物潮", "random", 12, 3, 15, 10, "material", 10, 0.25),
    (64009, "城门修缮", "random", 22, 2, 8, 8, "material", 5, 0.10),
    (64010, "典当行抛售", "random", 8, 2, 10, 6, "treasure", 0, -0.10),
    (64011, "商路中断", "fixed", 13, 3, 0, 0, "treasure", 10, 0.25),
    (64012, "旧货大拍卖", "random", 19, 2, 8, 8, "treasure", 5, -0.50),
    (64013, "贵族拍卖会", "fixed", 26, 2, 0, 0, "treasure", 10, 0.50),
    (64014, "学院开放", "random", 9, 2, 10, 6, "document", 0, -0.10),
    (64015, "文书管制", "fixed", 17, 3, 0, 0, "document", 10, 0.25),
    (64016, "教廷布道", "random", 25, 2, 8, 8, "document", 5, 0.10),
    (64017, "锻造工坊清仓", "random", 20, 2, 10, 6, "equip", 5, -0.25),
    (64018, "比武大会", "fixed", 15, 3, 0, 0, "equip", 10, 0.50),
]

# item.kind → (中文名, 价格效果方向说明)
KIND_TARGETS = {
    "food": "食物", "medicine": "药品", "material": "材料",
    "treasure": "宝物", "document": "文档", "equip": "装备",
}

BOOKS = [
    (30051, "街市见闻录", "street_chronicle", 80, "街市见闻录：市井传闻与行情旧事。"),
    (30052, "商路契约范本", "trade_contract", 120, "商路契约范本：商会常用契约格式。"),
    (30053, "贵族礼仪指南", "noble_etiquette", 150, "贵族礼仪指南：上流交际的规矩。"),
    (30054, "教会布告抄本", "church_notice", 60, "教会布告抄本：教廷告示的抄件。"),
    (30055, "旧王国法令", "old_kingdom_law", 200, "旧王国法令：旧王国的成文法汇编。"),
    (30056, "魔导理论入门", "arcane_theory", 250, "魔导理论入门：魔导术基础读本。"),
    (30057, "占星年鉴", "astrology_almanac", 100, "占星年鉴：逐年星象记事。"),
    (30058, "禁书残页", "forbidden_page", 300, "禁书残页：来历不明的残卷。"),
]


def main():
    # ---------- env_state ----------
    state_cols = [
        ("*id", "环境状态编号（号段 64）", "int", "c"),
        ("name", "中文名（日历格显示，不超过 6 个全角字符）", "string", "c"),
        ("desc", "说明（给人看，不参与判定）", "string", "c"),
        ("trigger_kind", "触发：fixed（固定日期段）／random（随机抽取）", "string", "c"),
        ("start_day", "fixed：生效首日（含当天）；random：最早可被抽中的日期；≥1", "int", "c"),
        ("duration_days", "一次生效持续天数，≥1", "int", "c"),
        ("weight", "random 的抽取权重，≥1；fixed 填 0", "int", "c"),
        ("cooldown_days", "random 结束后的冷却天数，≥0；fixed 填 0", "int", "c"),
        ("exclusive_group", "互斥组；同组的状态不能同一天生效；留空＝不互斥", "string", "c"),
        ("priority", "同组冲突与同日截断的先后：数字越大越靠前；默认 0，可为负", "int", "c"),
    ]
    state_rows = []
    for eid, name, trig, start, dur, weight, cd, group, pri, _val in ENV_ROWS:
        kind = "固定日期段" if trig == "fixed" else "随机抽取"
        state_rows.append([
            eid, name,
            f"{name}（{kind}）：对{KIND_TARGETS[group]}类物品调整价格。",
            trig, start, dur, weight, cd, group, pri,
        ])
    write_sheet("env_state", "FileName: env_state ｜ 环境状态", state_cols, state_rows)

    # ---------- env_effect ----------
    effect_cols = [
        ("*id", "效果编号（号段 65）", "int", "c"),
        ("env_id", "属于哪个环境状态（env_state.id）", "int", "c"),
        ("effect_kind", "price（价格层 ④ 增减率，每个状态至少一条）／weight（来客权重乘数，可选）", "string", "c"),
        ("target", "字段=值：价格用 item.kind=／item.tags=／item.id=；权重用 trade_kind=／want_kind=", "string", "c"),
        ("direction", "价格用 sell／buy／both；权重留空", "string", "c"),
        ("value", "价格：±10%／±25%／±50%（如 +0.50）；权重：乘数（1.5＝×1.5，0＝当天不进池）", "float", "c"),
        ("desc", "说明（给人看）", "string", "c"),
    ]
    effect_rows = []
    for eid, name, _trig, _start, _dur, _weight, _cd, group, _pri, val in ENV_ROWS:
        pct = int(round(abs(val) * 100))
        sign = "+" if val > 0 else "−"
        effect_rows.append([
            65000 + (eid - 64000), eid, "price", f"item.kind={group}", "both", val,
            f"{name}：{KIND_TARGETS[group]}类物品，买卖两个方向 {sign}{pct}%。",
        ])
    write_sheet("env_effect", "FileName: env_effect ｜ 环境效果", effect_cols, effect_rows)

    # ---------- global ----------
    wb, ws = open_sheet("global")
    set_rows(ws, [
        {"*id": "env_active_max", "value": "3", "type": "int",
         "desc": "同一天最多生效几个环境状态（初值 3，允许 1–4；17 篇）"},
        {"*id": "env_random_per_day", "value": "1", "type": "int",
         "desc": "每天最多抽几个随机环境状态（初值 1，0＝关闭随机触发；17 篇）"},
    ], "*id")
    wb.save(os.path.join(DT, "global.xlsx"))

    # ---------- item：8 本 document + book 标签 ----------
    wb, ws = open_sheet("item")
    hdr = headers(ws)
    col = {name: i + 1 for i, name in enumerate(hdr) if name}
    # 先给已有的 30044 与 8 本配方书补 book 标签
    for r in range(6, ws.max_row + 1):
        iid = ws.cell(r, col["*id"]).value
        if iid in (30044, 30019, 30020, 30390, 30391, 30392, 30420, 30421, 30422):
            cur = ws.cell(r, col["tags"]).value
            parts = [p.strip() for p in str(cur or "").replace("，", ",").split(",") if p.strip()]
            if "book" not in parts:
                parts.append("book")
            ws.cell(r, col["tags"]).value = ",".join(parts)
    for iid, name, en, price, desc in BOOKS:
        row = {
            "*id": iid, "name": name, "en_name": en, "kind": "document", "tags": "book",
            "craft_id": 0, "level": 1, "size": "1x1", "inner_grid": "",
            "slot_kinds": "floor,counter,display", "price_sell": price,
            "price_buy": int(round(price * 0.85)), "price_fake": 0, "quality_id": 33002,
            "tell_ids": "", "unlock_proficiency_id": 0, "stack": 1, "art": "",
            "desc": desc, "price_base": price, "shape_holes": "", "container_kind": "",
            "accept_kind": "", "charge_max": 0, "*is_container": 0, "*reject_kind": "",
            "liquid_ml": 0, "input_area": "", "output_area": "", "rune_area": "",
            "energy_kinds": "", "work_per_night": 0, "liquid_capacity": 0,
        }
        set_rows(ws, [row], "*id")
    # 新行的 kind_cn 公式（与已有行一致）
    for r in range(6, ws.max_row + 1):
        iid = ws.cell(r, col["*id"]).value
        if any(iid == b[0] for b in BOOKS):
            ws.cell(r, col["kind_cn"]).value = f'=IFERROR(VLOOKUP($D{r},item_kind!$B:$C,2,FALSE),"")'
    wb.save(os.path.join(DT, "item.xlsx"))

    # ---------- 目录 ----------
    cat_path = os.path.join(DT, "目录.xlsx")
    if os.path.exists(cat_path):
        wb = load_workbook(cat_path)
        ws = wb.active
        existing = {str(ws.cell(r, 1).value) for r in range(1, ws.max_row + 1)}
        for name, cn, note in [
            ("env_state", "环境状态", "环境状态（一行一个状态）：固定日期段／随机抽取、互斥组、优先级（17 篇）"),
            ("env_effect", "环境效果", "环境效果（一行一个效果）：价格层 ④ 增减率与可选的来客权重乘数（17 篇）"),
        ]:
            if name not in existing:
                ws.append([name, cn, note, name + ".xlsx", "Assets/Resources/Data/%s.json" % name])
        wb.save(cat_path)

    # ---------- 模板快照（init-tables-xlsx.py 缺文件时从这里恢复） ----------
    if os.path.isdir(TEMPLATES):
        for fn in ("env_state.xlsx", "env_effect.xlsx", "global.xlsx", "item.xlsx", "目录.xlsx"):
            src = os.path.join(DT, fn)
            if os.path.exists(src):
                shutil.copy2(src, os.path.join(TEMPLATES, fn))

    print("17 篇表侧完成：env_state %d 行、env_effect %d 行、global 2 键、item 8 本 + book 标签"
          % (len(state_rows), len(effect_rows)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
