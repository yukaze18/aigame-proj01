# -*- coding: utf-8 -*-
"""2026-12-15 本轮：落地 06 §3.25 + 07《配置表定义》生产/魔法烹饪配表（可重复运行，幂等）。
用法：python Tools/migrate-craft-tables.py
改的是 GameProj/DataTables/*.xlsx 源表；改完再跑 python Tools/export-tables.py。
"""
import json
import os
import sys
from openpyxl import load_workbook, Workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TD = os.path.join(ROOT, "GameProj", "DataTables")
try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def load(name):
    wb = load_workbook(os.path.join(TD, name + ".xlsx"))
    ws = wb[wb.sheetnames[0]]
    return wb, ws


def title_of(ws):
    return ws.cell(row=1, column=1).value


def old_header(ws):
    return [str(ws.cell(row=2, column=c).value or "").strip() for c in range(1, ws.max_column + 1)]


def old_rows(ws, header):
    rows = []
    for r in range(6, ws.max_row + 1):
        vals = [ws.cell(row=r, column=c).value for c in range(1, len(header) + 1)]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        rows.append({header[i].lstrip("*"): v for i, v in enumerate(vals)})
    return rows


def rewrite(name, fields, rows):
    """fields: list of (field, cn, type, key_mark). values in rows are dicts (already typed strings/numbers)."""
    path = os.path.join(TD, name + ".xlsx")
    if os.path.exists(path):
        wb, ws = load(name)
        title = title_of(ws)
        wb.remove(ws)
    else:
        wb = Workbook()
        ws = wb.active
        title = "FileName: %s ｜ %s" % (name, name)
        wb.remove(ws)
    ws = wb.create_sheet(title=name)
    ws.cell(row=1, column=1, value=title)
    for i, (f, cn, typ, mark) in enumerate(fields, start=1):
        ws.cell(row=2, column=i, value=mark + f)
        ws.cell(row=3, column=i, value=cn)
        ws.cell(row=4, column=i, value=typ)
        ws.cell(row=5, column=i, value="c")
    for r, row in enumerate(rows, start=6):
        for i, (f, cn, typ, mark) in enumerate(fields, start=1):
            v = row.get(f, "")
            if typ == "json":
                if isinstance(v, str):
                    v = v.strip()
                    if v:
                        json.loads(v)
                elif v is None:
                    v = ""
                elif not isinstance(v, str):
                    v = json.dumps(v, ensure_ascii=False, separators=(",", ":"))
            elif isinstance(v, (list, dict)):
                if typ.startswith("array") and isinstance(v, list):
                    v = ",".join(str(x) for x in v)
                else:
                    v = json.dumps(v, ensure_ascii=False, separators=(",", ":"))
            if v is None:
                v = ""
            ws.cell(row=r, column=i, value=v)
    out = os.path.join(TD, name + ".xlsx")
    wb.save(out)
    print("  ✓ %s.xlsx：%d 行 · %d 列" % (name, len(rows), len(fields)))


def table_header_from_workbook(name):
    _, ws = load(name)
    header = old_header(ws)
    fields = []
    for c in range(1, ws.max_column + 1):
        raw = str(ws.cell(row=2, column=c).value or "").strip()
        if not raw:
            continue
        mark = ""
        for m in ("***", "**", "*"):
            if raw.startswith(m):
                mark = m
                raw = raw[len(m):]
                break
        fields.append((raw, str(ws.cell(row=3, column=c).value or "").strip(),
                       str(ws.cell(row=4, column=c).value or "").strip(), mark))
    return fields, old_rows(ws, [f[0] if False else (m + f) for f, m in
                                 zip([f[0] for f in fields], [f[3] for f in fields])])


def read_by_field(name):
    wb, ws = load(name)
    hdr = []
    for c in range(1, ws.max_column + 1):
        raw = str(ws.cell(row=2, column=c).value or "").strip()
        if not raw:
            continue
        for m in ("***", "**", "*"):
            if raw.startswith(m):
                raw = raw[len(m):]
                break
        hdr.append(raw)
    rows = []
    for r in range(6, ws.max_row + 1):
        vals = [ws.cell(row=r, column=c).value for c in range(1, ws.max_column + 1)]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        d = {}
        for i, h in enumerate(hdr):
            v = vals[i] if i < len(vals) else None
            d[h] = "" if v is None else v
        rows.append(d)
    return hdr, rows


# ------------------------------------------------------------------ item_kind
def migrate_item_kind():
    wb, ws = load("item_kind")
    rows = []
    for r in range(6, ws.max_row + 1):
        d = {old_header(ws)[i].lstrip("*"): ws.cell(row=r, column=i + 1).value for i in range(len(old_header(ws)))}
        if not d.get("id"):
            continue
        if d["kind"] == "station":
            d["kind"], d["cn"], d["desc"] = "machine", "机械", "设施·冷色（原「功能台」，2026-12-15 改名）"
        rows.append(d)
    kinds = {str(r.get("kind")) for r in rows}
    if "food" not in kinds:
        rows.append({"id": 34013, "kind": "food", "cn": "食物", "color": "#D9A066", "desc": "第 13 类：菜品；可放展示柜、可作为食材、可出售（07 篇）"})
    if "rune" not in kinds:
        rows.append({"id": 34014, "kind": "rune", "cn": "符文", "color": "#8FA6D9", "desc": "设施·冷色：放进机械符文区生效（06 篇；id 顺延）"})
    fields = [("id", "编号（号段 34）", "int", "*"), ("kind", "类型英文名", "string", ""),
              ("cn", "中文名", "string", ""), ("color", "#RRGGBB", "string", ""), ("desc", "说明", "string", "")]
    rewrite("item_kind", fields, rows)


# ------------------------------------------------------------------ tag_color
def migrate_tag_color():
    hdr, rows = read_by_field("tag_color")
    have = {str(r.get("id")) for r in rows}
    for id_, cn, color, desc in [
        ("liquid", "液体", "#5BA3C7", "液体物品标签（06 篇新增）"),
        ("fire", "火源", "#D9773F", "火源能量（06 篇新增）"),
        ("nutrient", "营养料", "#86A85B", "营养料能量（06 篇新增）"),
    ]:
        if id_ not in have:
            rows.append({"id": id_, "cn": cn, "color": color, "desc": desc})
    fields = [("id", "标签名", "string", "*"), ("cn", "中文名", "string", ""),
              ("color", "#RRGGBB", "string", ""), ("desc", "说明", "string", "")]
    rewrite("tag_color", fields, rows)


# ------------------------------------------------------------------ quality
def migrate_quality():
    hdr, rows = read_by_field("quality")
    levels = {33001: 0.7, 33002: 1.0, 33003: 1.4, 33004: 1.9}
    out = []
    for r in rows:
        if not r.get("id"):
            continue
        i = int(r["id"])
        out.append({"id": i, "name": r.get("name", ""), "en_name": r.get("en_name", ""),
                    "level": int(r.get("level", 1)), "multiplier": levels.get(i, float(r.get("multiplier", 1.0)))})
    fields = [("id", "编号（号段 33）", "int", "*"), ("name", "名称", "string", ""),
              ("en_name", "英文名", "string", ""), ("level", "1–4", "int", ""),
              ("multiplier", "价值倍率", "float", "")]
    rewrite("quality", fields, out)


# ------------------------------------------------------------------ item
NEW_ITEM_FIELDS = [
    ("liquid_ml", "这件东西是多少 ml 的液体（0＝不是液体；1 份＝10 ml）", "int", ""),
    ("input_area", "输入区尺寸（默认 8x6；为空＝不是机械）", "string", ""),
    ("output_area", "输出区尺寸（默认 8x6）", "string", ""),
    ("rune_area", "符文区尺寸（默认 8x6）", "string", ""),
    ("energy_kinds", "能吃的能量类型：magic/fire/nutrient，逗号分隔；留空＝三类都收", "string", ""),
    ("work_per_night", "每晚产出的工作量（默认 12）", "int", ""),
    ("liquid_capacity", "液体容器容量 ml（0＝不是液体容器）", "int", ""),
]

_item_hdr, _item_rows = read_by_field("item")
_new_names = {f[0] for f in NEW_ITEM_FIELDS}
ITEM_FIELDS_OLD = [h for h in _item_hdr if h not in _new_names]
ITEM_ROWS = [{k: v for k, v in r.items() if k not in _new_names} for r in _item_rows]


def item_defaults():
    d = {k: "" for k in ITEM_FIELDS_OLD}
    d.update({"liquid_ml": 0, "input_area": "", "output_area": "", "rune_area": "",
              "energy_kinds": "", "work_per_night": 0, "liquid_capacity": 0})
    return d


def mk_item(id_, name, kind, level, size, price_sell, tags="", desc="", **kw):
    d = item_defaults()
    d.update({"id": id_, "name": name, "en_name": "cook_" + str(id_), "kind": kind, "tags": tags,
              "craft_id": 110001, "level": level, "size": size, "slot_kinds": "floor,counter,display",
              "price_sell": price_sell, "price_buy": int(round(price_sell * 0.8)), "price_fake": 0,
              "quality_id": 33002, "stack": 1, "desc": desc, "price_base": price_sell,
              "is_container": 0, "charge_max": 0})
    d.update(kw)
    return d


def migrate_item():
    rows = []
    for old in ITEM_ROWS:
        if not old.get("id"):
            continue
        d = item_defaults()
        for k, v in old.items():
            if k in d:
                d[k] = "" if v is None else v
        i = int(old["id"])
        if i > 30017:
            continue          # 新增的烹饪演示物品由本脚本统一重建，保证幂等
        # 空瓶可做液体产物容器（06《输出区规则》）
        if i == 30014:
            d["liquid_capacity"] = 100
        if old.get("kind") == "station":
            d["kind"] = "machine"
        rows.append(d)

    # 液体
    for id_, name, price in [(30027, "净水", 2), (30028, "魔酒", 10)]:
        rows.append(mk_item(id_, name, "material", 1, "1x1", price, tags="liquid",
                            desc="锅底液体：1 份＝10 ml", liquid_ml=10, quality_id=33001))
    # 机械 / 书
    rows.append(mk_item(30018, "魔锅", "machine", 1, "3x2", 150, desc="魔法烹饪机械：占 3×2；锅底容量 600 ml，每晚工作量 12 点；仅接受火源",
                        slot_kinds="floor,display", input_area="8x6", output_area="8x6", rune_area="7x5",
                        energy_kinds="fire", work_per_night=12, liquid_capacity=600))
    rows.append(mk_item(30019, "家常菜谱", "recipe_book", 1, "1x1", 0, desc="初始配方书：家常菜（山雉腿肉汤面、溪鱼柳蒸饭、月光菜心清汤面、红莓果煎饼）",
                        slot_kinds="floor,display", price_buy=0, price_base=0))
    rows.append(mk_item(30020, "魔物采食图鉴", "recipe_book", 3, "1x1", 400, desc="配方书：魔物料理与镇魔处理法（按 3 级书配置）",
                        slot_kinds="floor,display", price_buy=400, price_base=400))
    # 普通食材 / 谷物 / 调味 / 辅料 / 火源 / 符文
    for id_, name, kind_, level, price, tags, desc in [
        (30021, "山雉腿肉", "material", 1, 8, "", "普通食材·肉：山地雉鸡腿肉，常见食材"),
        (30022, "溪鱼柳", "material", 1, 8, "", "普通食材·肉：山溪鱼净肉，细嫩少刺"),
        (30023, "月光菜心", "material", 1, 5, "", "普通食材·植物：夜间采下的菜心，清甜"),
        (30024, "红莓果", "material", 1, 4, "", "普通食材·植物：山边灌木的红果，酸甜"),
        (30025, "面粉", "material", 1, 3, "", "谷物：用于面条、饼；无魔性版本"),
        (30026, "大米", "material", 1, 3, "", "谷物：用于蒸饭、煮粥；无魔性版本"),
        (30029, "盐", "material", 1, 5, "", "普通调味：每种 1 件"),
        (30030, "月光盐", "material", 1, 50, "magic", "净化调味：带 magic 标签；魔物料理必投"),
        (30031, "圣水", "material", 1, 60, "magic", "净化调味：带 magic 标签；魔物料理必投"),
        (30033, "霜晶", "material", 1, 6, "", "镇魔辅料：对应炽性（冷属性结晶）"),
        (30034, "焰髓", "material", 1, 8, "", "镇魔辅料：对应滞性（高热属性髓质）"),
        (30035, "苦艾草", "material", 1, 15, "", "镇魔辅料：对应眠性（苦味草药）"),
        (30036, "净化盐", "material", 1, 4, "", "镇魔辅料：对应蚀性（纯净盐晶）"),
        (30037, "万能精华药水", "material", 1, 90, "", "万能精华药水：任意魔性可用；处理产物品质上限 3 档"),
        (30038, "凡火", "material", 1, 15, "fire", "火源：凡火；1×2 火源；火候最高 3 档"),
        (30039, "魔火", "material", 1, 90, "fire,magic", "火源：魔火；1×2 火源；可调到 4 档魔焰"),
    ]:
        rows.append(mk_item(id_, name, kind_, level, "1x2" if id_ in (30038, 30039) else "1x1",
                            price, tags=tags, desc=desc, quality_id=33001))
    # 符文
    for id_, name, size, price, etype, value, desc in [
        (30040, "符文·增幅·小", "1x1", 80, "amplify", 50, "增幅符文：每晚工作量 +50%"),
        (30041, "符文·效率·小", "1x1", 70, "efficiency", 20, "效率符文：维护费 −20%，每满 100 少扣 1 件能量"),
        (30042, "符文·升华·小", "2x1", 120, "sublimation", 100, "升华符文：品质 +1 档"),
        (30043, "符文·增幅·大", "2x2", 200, "amplify", 100, "增幅符文：每晚工作量 +100%（2 晚处理缩为 1 晚）"),
    ]:
        rows.append(mk_item(id_, name, "rune", 1, size, price, tags="magic", desc=desc,
                            slot_kinds="floor,display", quality_id=33001))

    # 13 种魔性生料 + 对应镇魔后（同名、不同 id）
    raws = [
        (30101, "烈焰蜥尾肉", "肉", "炽性", "霜晶", 1, 1, 3),
        (30103, "霜血蝠翼肉", "肉", "滞性", "焰髓", 1, 1, 3),
        (30105, "眠鸣鹌鹑腿肉", "肉", "眠性", "苦艾草", 1, 1, 3),
        (30107, "暗沼鬣狗腿肉", "肉", "蚀性", "净化盐", 2, 1, 3),
        (30109, "冷沼鳄腹肉", "肉", "滞性", "焰髓", 3, 2, 3),
        (30111, "红龙脊肉", "肉", "炽性", "霜晶", 4, 2, 2),
        (30113, "焰纹舞菇", "植物", "炽性", "霜晶", 2, 1, 3),
        (30115, "凝露藤心", "植物", "滞性", "焰髓", 1, 1, 3),
        (30117, "迷梦花蜜", "植物", "眠性", "苦艾草", 2, 1, 3),
        (30119, "暗沼芜菁", "植物", "蚀性", "净化盐", 2, 1, 3),
        (30121, "龙息椒", "植物", "炽性", "霜晶", 3, 2, 3),
        (30123, "红龙涎", "液体", "炽性", "霜晶", 4, 2, 2),
        (30125, "兽骨高汤", "液体", "滞性", "焰髓", 3, 2, 2),
    ]
    for raw_id, name, cat, magic, aux, level, nights, outc in raws:
        liquid = cat == "液体"
        price = {1: 18, 2: 35, 3: 70, 4: 140}[level] * (2 if liquid else 1)
        kw = {"liquid_ml": 10} if liquid else {}
        tags = "magic,liquid" if liquid else "magic"
        rows.append(mk_item(raw_id, name, "material", level, "1x1", price, tags=tags,
                            desc="魔性：%s（配%s）。来源：%s 级魔物素材；须先按处理法镇魔，不可直接投入正式菜。" % (magic, aux, level),
                            quality_id={1: 33001, 2: 33001, 3: 33002, 4: 33002}[level], **kw))
        rows.append(mk_item(raw_id + 1, name, "material", level, "1x1", int(price * 1.25), tags=tags,
                            desc="镇魔后食材（%s·%s 处理产物）：可作为正式菜食材，也可直接出售。" % (cat, name),
                            quality_id=33001, **kw))

    # 18 道菜
    foods = [
        (30201, "山雉腿肉汤面", 1, 60, 0, "家常菜谱：山雉腿肉、面粉、净水、盐"),
        (30202, "溪鱼柳蒸饭", 1, 55, 0, "家常菜谱：溪鱼柳、大米、净水、盐"),
        (30203, "眠鸣鹌鹑腿肉盖饭", 1, 90, 1, "魔物料理：镇魔后的眠鸣鹌鹑腿肉、大米、净水、月光盐"),
        (30204, "凝露藤心拌饭", 1, 90, 1, "魔物料理：镇魔后的凝露藤心、大米、净水、月光盐"),
        (30205, "月光菜心清汤面", 1, 45, 0, "家常菜谱：月光菜心、面粉、净水、盐"),
        (30206, "红莓果煎饼", 1, 45, 0, "家常菜谱：红莓果、面粉、净水、盐"),
        (30207, "烈焰蜥尾肉炒面", 2, 180, 1, "魔物料理：镇魔后的烈焰蜥尾肉、面粉、净水、月光盐"),
        (30208, "霜血蝠翼肉蒸饭", 2, 170, 1, "魔物料理：镇魔后的霜血蝠翼肉、大米、净水、月光盐"),
        (30209, "暗沼鬣狗腿肉炖芜菁", 2, 190, 1, "魔物料理：镇魔后的暗沼鬣狗腿肉与暗沼芜菁、净水、月光盐"),
        (30210, "焰纹舞菇浓汤", 2, 170, 1, "魔物料理：镇魔后的焰纹舞菇、面粉、净水、月光盐"),
        (30211, "迷梦花蜜烤饼", 2, 160, 1, "魔物料理：镇魔后的迷梦花蜜、面粉、净水、月光盐"),
        (30212, "冷沼鳄腹肉炖菜", 3, 400, 1, "魔物料理：镇魔后的冷沼鳄腹肉与暗沼芜菁、兽骨高汤、月光盐"),
        (30213, "龙息椒烩面", 3, 380, 1, "魔物料理：镇魔后的龙息椒、面粉、净水、月光盐"),
        (30214, "龙息椒炒鳄肉", 3, 450, 1, "魔物料理：镇魔后的冷沼鳄腹肉与龙息椒、魔酒、净水、月光盐"),
        (30215, "骨汤双菇面", 3, 420, 1, "魔物料理：镇魔后的焰纹舞菇与暗沼芜菁、面粉、兽骨高汤、月光盐"),
        (30216, "红龙脊肉龙涎锅", 4, 800, 1, "魔物料理：镇魔后的红龙脊肉与龙息椒、红龙涎、魔酒、月光盐"),
        (30217, "红龙全席", 4, 1000, 1, "魔物料理·全席：镇魔后的红龙脊肉、龙息椒、焰纹舞菇、红龙涎、魔酒、月光盐"),
        (30218, "红龙涎花蜜甜汤", 4, 850, 1, "魔物料理：镇魔后的迷梦花蜜、红莓果、红龙涎、净水、圣水"),
    ]
    for fid, name, level, price, magic, desc in foods:
        rows.append(mk_item(fid, name, "food", level, "1x1", price, tags=("magic" if magic else ""), desc=desc,
                            slot_kinds="floor,counter,display", quality_id=33002))

    # reuse the canonical base header ordering (dedupe: old runs may have appended the new columns already)
    wb, ws = load("item")
    old = []
    seen = set()
    for c in range(1, ws.max_column + 1):
        raw = str(ws.cell(row=2, column=c).value or "").strip()
        if not raw:
            continue
        mark = ""
        for m in ("***", "**", "*"):
            if raw.startswith(m):
                mark = m
                raw = raw[len(m):]
                break
        if raw in seen or raw in _new_names:
            continue
        seen.add(raw)
        old.append((raw, str(ws.cell(row=3, column=c).value or "").strip(),
                    str(ws.cell(row=4, column=c).value or "").strip(), mark))
    fields = [f for f in old if f[0] != "kind_cn"] + NEW_ITEM_FIELDS + [f for f in old if f[0] == "kind_cn"]
    for r in rows:
        r["kind_cn"] = '=IFERROR(VLOOKUP($D%d,item_kind!$B:$C,2,FALSE),"")' % (6 + rows.index(r))
    # rewrite keeps kind_cn formula text: rewrite() would json-escape only non-str? formula is str -> stays
    rewrite("item", fields, rows)


# ------------------------------------------------------------------ item_effect
def migrate_item_effect():
    hdr, rows = read_by_field("item_effect")
    new_effects = [
        (31011, 30019, "read", "", "unlock_entries", "craft_id=110001", "配方书《家常菜谱》：按 cook.unlock_item_id 倒查它包含的配方"),
        (31012, 30020, "read", "", "unlock_entries", "craft_id=110001", "配方书《魔物采食图鉴》：按 cook.unlock_item_id 倒查它包含的配方"),
        (31013, 30040, "socket", "", "amplify", "value=50", "符文·增幅：每晚工作量 +50%"),
        (31014, 30041, "socket", "", "efficiency", "value=20", "符文·效率：维护费 −20%，每满 100 少扣 1 件能量"),
        (31015, 30042, "socket", "", "sublimation", "value=100", "符文·升华：品质 +1 档"),
        (31016, 30043, "socket", "", "amplify", "value=100", "符文·增幅：每晚工作量 +100%"),
    ]
    have = {int(r["id"]) for r in rows if str(r.get("id", "")).strip() != ""}
    for eid, item_id, use_kind, target, etype, params, desc in new_effects:
        if eid in have:
            continue
        d = {k: "" for k in hdr}
        d.update({"id": eid, "item_id": item_id, "use_kind": use_kind, "target_kind": target,
                  "effect_type": etype, "effect_params": params, "cond_kind": "", "cond_subject": "",
                  "cond_value": 0, "desc": desc})
        rows.append(d)
    fields = [("id", "效果编号（号段 31）", "int", "*"), ("item_id", "属于哪件物品", "int", ""),
              ("use_kind", "使用类型：open/use/equip/enchant/place/hold/settle/night/socket/read", "string", ""),
              ("target_kind", "对象物品类型", "string", ""), ("effect_type", "效果类型（含 efficiency/sublimation/amplify）", "string", ""),
              ("effect_params", "效果参数 k=v 分号分隔", "string", ""), ("cond_kind", "条件枚举", "string", ""),
              ("cond_subject", "条件对象", "string", ""), ("cond_value", "条件的值", "float", ""),
              ("desc", "说明", "string", "")]
    rewrite("item_effect", fields, rows)


# ------------------------------------------------------------------ craft / proficiency / cook / 其它三张
def migrate_craft_proficiency():
    craft_fields = [
        ("id", "玩法编号（号段 11）", "int", "*"), ("name", "玩法名", "string", ""),
        ("rule_table", "规则表 sheet", "string", ""), ("level_max", "最高等级", "int", ""),
        ("growth_source", "成长来源", "string", ""), ("skill_ids", "技能档位数组", "array<int>", ""),
        ("machine_item_id", "机械 item.id（原 station_item_id 改名）", "int", ""),
        ("unlock_item_id", "开线所需物品", "int", ""), ("maintenance_cost", "每夜维护费", "int", ""),
        ("desc", "说明", "string", ""),
    ]
    craft_rows = [
        {"id": 110001, "name": "魔法烹饪", "rule_table": "cook", "level_max": 4, "growth_source": "output",
         "skill_ids": [160001, 160002, 160003, 160004], "machine_item_id": 30018, "unlock_item_id": 30019,
         "maintenance_cost": 15, "desc": "魔锅 + 家常菜谱；共 4 级；正式菜当场出，镇魔处理过夜"},
        {"id": 110002, "name": "炼金术", "rule_table": "alchemy", "level_max": 4, "growth_source": "output",
         "skill_ids": [], "machine_item_id": 0, "unlock_item_id": 0, "maintenance_cost": 25, "desc": "骨架：08 篇不在本轮范围"},
        {"id": 110003, "name": "锻造", "rule_table": "forge", "level_max": 4, "growth_source": "output",
         "skill_ids": [], "machine_item_id": 0, "unlock_item_id": 0, "maintenance_cost": 40, "desc": "骨架：09 篇不在本轮范围"},
        {"id": 110004, "name": "魔法植物培育", "rule_table": "garden", "level_max": 4, "growth_source": "output",
         "skill_ids": [], "machine_item_id": 0, "unlock_item_id": 0, "maintenance_cost": 60, "desc": "骨架：10 篇不在本轮范围"},
    ]
    rewrite("craft", craft_fields, craft_rows)

    prof_fields = [
        ("id", "编号（号段 16）", "int", "*"), ("skill", "appraise/produce", "string", ""),
        ("craft_id", "玩法 craft.id", "int", ""), ("level", "1–4", "int", ""),
        ("effect_kind", "效果种类", "string", ""), ("effect_value", "效果参数", "string", ""),
        ("exp_to_next", "涨到下一档要几次", "int", ""), ("unlock_item_id", "涨满后要买的东西", "int", ""),
        ("source_kind", "来源", "string", ""),
    ]
    prof_rows = []
    for lv in range(1, 5):
        prof_rows.append({"id": 160000 + lv, "skill": "produce", "craft_id": 110001, "level": lv,
                          "effect_kind": "unlock", "effect_value": str(lv), "exp_to_next": [6, 10, 14, 0][lv - 1],
                          "unlock_item_id": 0, "source_kind": "night"})
    rewrite("proficiency", prof_fields, prof_rows)


def make_inputs(pairs):
    return json.dumps([{"item_id": int(i), "count": int(c)} for i, c in pairs], ensure_ascii=False, separators=(",", ":"))


def qrules(pairs):
    # 表结构里 quality_rules.quality_id 引用 quality.id（33001–33004）；07 样例的 1–4 是品质档位。
    return json.dumps([{"cond_key": k, "quality_id": 33000 + int(q)} for k, q in pairs], ensure_ascii=False, separators=(",", ":"))


def migrate_cook():
    rows = []
    dishes = [
        # id, name, lv, inputs, liquids, seasonings, heat, book, output, desc
        (120001, "山雉腿肉汤面", 1, [(30021, 1), (30025, 1)], [(30027, 4)], [30029], 2, 30019, 30201, "家常菜谱：山雉腿肉、面粉、净水、盐"),
        (120002, "溪鱼柳蒸饭", 1, [(30022, 1), (30026, 1)], [(30027, 3)], [30029], 2, 30019, 30202, "家常菜谱：溪鱼柳、大米、净水、盐"),
        (120003, "眠鸣鹌鹑腿肉盖饭", 1, [(30106, 1), (30026, 1)], [(30027, 3)], [30030], 2, 30020, 30203, "魔物料理：眠鸣鹌鹑腿肉（镇魔后）、大米、净水、月光盐"),
        (120004, "凝露藤心拌饭", 1, [(30116, 1), (30026, 1)], [(30027, 2)], [30030], 2, 30020, 30204, "魔物料理：凝露藤心（镇魔后）、大米、净水、月光盐"),
        (120005, "月光菜心清汤面", 1, [(30023, 1), (30025, 1)], [(30027, 4)], [30029], 2, 30019, 30205, "家常菜谱：月光菜心、面粉、净水、盐"),
        (120006, "红莓果煎饼", 1, [(30024, 1), (30025, 1)], [(30027, 2)], [30029], 3, 30019, 30206, "家常菜谱：红莓果、面粉、净水、盐"),
        (120007, "烈焰蜥尾肉炒面", 2, [(30102, 1), (30025, 1)], [(30027, 3)], [30030], 3, 30020, 30207, "魔物料理：烈焰蜥尾肉（镇魔后）、面粉、净水、月光盐"),
        (120008, "霜血蝠翼肉蒸饭", 2, [(30104, 1), (30026, 1)], [(30027, 3)], [30030], 2, 30020, 30208, "魔物料理：霜血蝠翼肉（镇魔后）、大米、净水、月光盐"),
        (120009, "暗沼鬣狗腿肉炖芜菁", 2, [(30108, 1), (30120, 1)], [(30027, 4)], [30030], 3, 30020, 30209, "魔物料理：暗沼鬣狗腿肉（镇魔后）、暗沼芜菁（镇魔后）、净水、月光盐"),
        (120010, "焰纹舞菇浓汤", 2, [(30114, 1), (30025, 1)], [(30027, 4)], [30030], 3, 30020, 30210, "魔物料理：焰纹舞菇（镇魔后）、面粉、净水、月光盐"),
        (120011, "迷梦花蜜烤饼", 2, [(30118, 1), (30025, 1)], [(30027, 2)], [30030], 2, 30020, 30211, "魔物料理：迷梦花蜜（镇魔后）、面粉、净水、月光盐"),
        (120012, "冷沼鳄腹肉炖菜", 3, [(30110, 1), (30120, 1)], [(30126, 3)], [30030], 3, 30020, 30212, "魔物料理：冷沼鳄腹肉（镇魔后）、暗沼芜菁（镇魔后）、兽骨高汤（镇魔后）、月光盐"),
        (120013, "龙息椒烩面", 3, [(30122, 1), (30025, 1)], [(30027, 3)], [30030], 3, 30020, 30213, "魔物料理：龙息椒（镇魔后）、面粉、净水、月光盐"),
        (120014, "龙息椒炒鳄肉", 3, [(30110, 1), (30122, 1)], [(30028, 2), (30027, 1)], [30030], 3, 30020, 30214, "魔物料理：冷沼鳄腹肉（镇魔后）、龙息椒（镇魔后）、魔酒、净水、月光盐"),
        (120015, "骨汤双菇面", 3, [(30114, 1), (30120, 1), (30025, 1)], [(30126, 4)], [30030], 3, 30020, 30215, "魔物料理：焰纹舞菇（镇魔后）、暗沼芜菁（镇魔后）、面粉、兽骨高汤（镇魔后）、月光盐"),
        (120016, "红龙脊肉龙涎锅", 4, [(30112, 1), (30122, 1)], [(30124, 3), (30028, 1)], [30030], 4, 30020, 30216, "魔物料理：红龙脊肉（镇魔后）、龙息椒（镇魔后）、红龙涎（镇魔后）、魔酒、月光盐"),
        (120017, "红龙全席", 4, [(30112, 1), (30122, 1), (30114, 1)], [(30124, 2), (30028, 1)], [30030], 4, 30020, 30217, "魔物料理·全席：红龙脊肉、龙息椒、焰纹舞菇（均镇魔后）、红龙涎、魔酒、月光盐"),
        (120018, "红龙涎花蜜甜汤", 4, [(30118, 1), (30024, 1)], [(30124, 2), (30027, 1)], [30031], 4, 30020, 30218, "魔物料理：迷梦花蜜（镇魔后）、红莓果、红龙涎（镇魔后）、净水、圣水"),
    ]
    for rid, name, lv, solids, liquids, seas, heat, book, out_id, desc in dishes:
        pairs = solids + liquids
        qr = []
        if lv >= 3:
            qr.append(("magic=1&heat>=%d&input_magic>=3" % heat, 4))
        qr += [("magic=1&heat>=%d&input_quality>=3" % heat, 4),
               ("heat>=%d&input_quality>=2" % heat, 3),
               ("input_quality>=2", 2),
               ("heat>=%d" % heat, 2)]
        rows.append({"id": rid, "name": name, "craft_id": 110001, "inputs": make_inputs(pairs),
                     "seasoning_ids": ",".join(str(x) for x in seas), "output_item_id": out_id, "output_count": 1,
                     "heat_level": heat, "work_need": 0, "quality_rules": qrules(qr),
                     "unlock_item_id": book, "visible_from_day": 1, "desc": desc})

    raws = [
        (30101, "烈焰蜥尾肉", "霜晶", 30033, 3, 1, 12, 3, False),
        (30103, "霜血蝠翼肉", "焰髓", 30034, 2, 1, 12, 3, False),
        (30105, "眠鸣鹌鹑腿肉", "苦艾草", 30035, 2, 1, 12, 3, False),
        (30107, "暗沼鬣狗腿肉", "净化盐", 30036, 3, 2, 12, 3, False),
        (30109, "冷沼鳄腹肉", "焰髓", 30034, 2, 3, 24, 3, False),
        (30111, "红龙脊肉", "霜晶", 30033, 3, 4, 24, 2, False),
        (30113, "焰纹舞菇", "霜晶", 30033, 3, 2, 12, 3, False),
        (30115, "凝露藤心", "焰髓", 30034, 2, 1, 12, 3, False),
        (30117, "迷梦花蜜", "苦艾草", 30035, 2, 2, 12, 3, False),
        (30119, "暗沼芜菁", "净化盐", 30036, 3, 2, 12, 3, False),
        (30121, "龙息椒", "霜晶", 30033, 3, 3, 24, 3, False),
        (30123, "红龙涎", "霜晶", 30033, 3, 4, 24, 2, True),
        (30125, "兽骨高汤", "焰髓", 30034, 2, 3, 24, 2, True),
    ]
    for k, (raw_id, name, aux_name, aux_id, std_heat, lv, work, outc, is_liq) in enumerate(raws):
        if is_liq:
            inputs = [(raw_id, 2), (aux_id, 1)]
        else:
            inputs = [(raw_id, 1), (aux_id, 1), (30027, 2)]
        qr = [("magic=1&heat>=%d" % std_heat, 4), ("heat>=%d" % std_heat, 3), ("input_quality>=2", 2)]
        rows.append({"id": 120101 + k, "name": "镇魔·%s·%s" % (aux_name, name), "craft_id": 110001,
                     "inputs": make_inputs(inputs), "seasoning_ids": "", "output_item_id": raw_id + 1,
                     "output_count": outc, "heat_level": std_heat, "work_need": work,
                     "quality_rules": qrules(qr), "unlock_item_id": 30020, "visible_from_day": 1,
                     "desc": "处理法（食材处理流程，11 步）：%s 生料→镇魔后食材；品质上限 4 档" % name})
        # 万能精华药水通用处理法：单独一行（加一种处理法＝cook 加一行）
        if is_liq:
            p_inputs = [(raw_id, 2), (30037, 1)]          # 液体生料：不另加水
        else:
            p_inputs = [(raw_id, 1), (30037, 1), (30027, 1)]
        pqr = [("magic=1&heat>=4", 3), ("heat>=3", 2), ("input_quality>=2", 2)]
        rows.append({"id": 120201 + k, "name": "镇魔·万能精华药水·%s" % name, "craft_id": 110001,
                     "inputs": make_inputs(p_inputs), "seasoning_ids": "", "output_item_id": raw_id + 1,
                     "output_count": outc, "heat_level": 4, "work_need": work,
                     "quality_rules": qrules(pqr), "unlock_item_id": 30020, "visible_from_day": 1,
                     "desc": ("通用处理法（食材处理流程）：万能精华药水 1 份；需魔火；品质上限 3 档" if is_liq
                              else "通用处理法（食材处理流程）：万能精华药水 1 份＋净水 1 份；需魔火；品质上限 3 档")})

    fields = [("id", "编号（号段 12）", "int", "*"), ("name", "菜名／处理名", "string", ""),
              ("craft_id", "属于哪个玩法", "int", ""), ("inputs", "输入：{item_id,count} 数组（液体 count＝份数，1 份 10 ml）", "json", ""),
              ("seasoning_ids", "调味 id 数组（每种 1 件）", "array<int>", ""),
              ("output_item_id", "产出物 item.id", "int", ""), ("output_count", "产出件数", "int", ""),
              ("heat_level", "标准火候档 1–4", "int", ""), ("work_need", "一次出产累计工作量（0＝立即）", "int", ""),
              ("quality_rules", "品质规则 {cond_key,quality_id} 数组", "json", ""),
              ("unlock_item_id", "解锁配方书 item.id（0＝初始可用）", "int", ""),
              ("visible_from_day", "第几天可见（0/空＝第 1 天）", "int", ""), ("desc", "说明", "string", "")]
    rewrite("cook", fields, rows)


def migrate_other_recipes():
    empty = []
    alchemy = [("id", "编号（号段 13）", "int", "*"), ("name", "药水名", "string", ""),
               ("craft_id", "属于哪个玩法", "int", ""), ("base_item_id", "主药 item.id", "int", ""),
               ("aux_items", "辅料 {item_id,count} 数组", "json", ""), ("output_item_id", "产出物", "int", ""),
               ("output_count", "产出件数", "int", ""), ("work_need", "累计工作量（0＝立即）", "int", ""),
               ("heat_level", "火候档", "int", ""), ("fail_item_id", "失败产物", "int", ""),
               ("quality_rules", "品质规则 {cond_key,quality_id} 数组", "json", ""),
               ("unlock_item_id", "解锁物", "int", ""), ("visible_from_day", "第几天可见", "int", ""),
               ("desc", "说明", "string", "")]
    forge = [("id", "编号（号段 14）", "int", "*"), ("name", "装备名", "string", ""),
             ("craft_id", "属于哪个玩法", "int", ""), ("main_item_id", "主材", "int", ""),
             ("addon_items", "附加材 {item_id,count} 数组", "json", ""), ("output_item_id", "产出物", "int", ""),
             ("output_count", "产出件数", "int", ""), ("strike_times", "锻打次数／阶段", "int", ""),
             ("work_need", "累计工作量（0＝立即）", "int", ""), ("tool_item_id", "依赖工具", "int", ""),
             ("quality_rules", "品质规则 {cond_key,quality_id} 数组", "json", ""),
             ("unlock_item_id", "解锁物", "int", ""), ("visible_from_day", "第几天可见", "int", ""),
             ("desc", "说明", "string", "")]
    garden = [("id", "编号（号段 15）", "int", "*"), ("name", "植物名", "string", ""),
              ("craft_id", "属于哪个玩法", "int", ""), ("seed_item_id", "种子", "int", ""),
              ("soil_item_id", "土／肥料", "int", ""), ("output_item_id", "收获物", "int", ""),
              ("output_count", "收获件数", "int", ""), ("work_need", "累计工作量（0＝立即）", "int", ""),
              ("harvest_times", "可收获几次", "int", ""), ("env_cond", "环境条件（文字）", "string", ""),
              ("quality_rules", "品质规则 {cond_key,quality_id} 数组", "json", ""),
              ("unlock_item_id", "解锁物", "int", ""), ("visible_from_day", "第几天可见", "int", ""),
              ("desc", "说明", "string", "")]
    for name, fields in [("alchemy", alchemy), ("forge", forge), ("garden", garden)]:
        rewrite(name, fields, empty)


def migrate_catalog():
    wb = load_workbook(os.path.join(TD, "目录.xlsx"))
    ws = wb[wb.sheetnames[0]]
    have = {str(ws.cell(row=r, column=1).value or "") for r in range(2, ws.max_row + 1)}
    add = [
        ("craft", "生产玩法总纲", "四个玩法的成长与解锁；machine_item_id 指向机械", "craft.xlsx", "Assets/Resources/Data/craft.json"),
        ("cook", "魔法烹饪配方", "一道菜／一条处理法一行；inputs／seasoning_ids／heat_level／work_need／quality_rules", "cook.xlsx", "Assets/Resources/Data/cook.json"),
        ("proficiency", "熟练度", "一行一档；烹饪 4 档", "proficiency.xlsx", "Assets/Resources/Data/proficiency.json"),
        ("alchemy", "炼金术配方（骨架）", "08 篇不在本轮范围；保留各自字段", "alchemy.xlsx", "Assets/Resources/Data/alchemy.json"),
        ("forge", "锻造配方（骨架）", "09 篇不在本轮范围；保留各自字段", "forge.xlsx", "Assets/Resources/Data/forge.json"),
        ("garden", "魔法植物培育（骨架）", "10 篇不在本轮范围；保留各自字段", "garden.xlsx", "Assets/Resources/Data/garden.json"),
    ]
    for row in add:
        if row[0] not in have:
            ws.append(list(row))
    wb.save(os.path.join(TD, "目录.xlsx"))


def main():
    print("迁移表（幂等）…")
    migrate_item_kind()
    migrate_tag_color()
    migrate_quality()
    migrate_item()
    migrate_item_effect()
    migrate_craft_proficiency()
    migrate_cook()
    migrate_other_recipes()
    migrate_catalog()
    print("完成。接着跑：python Tools/export-tables.py")


if __name__ == "__main__":
    main()
