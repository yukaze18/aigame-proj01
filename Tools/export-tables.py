# -*- coding: utf-8 -*-
"""xlsx → JSON（＋C# POCO，＋列元数据）。

照 架构方案 §2 的五段式读表：
  第 1 行 FileName ｜ 第 2 行字段名（* 主键）｜ 第 3 行中文名 ｜ 第 4 行类型 ｜ 第 5 行标记位 ｜ 第 6 行起数据

产出：
  GameProj/Assets/Resources/Data/<表名>.json          运行时要吃的（形状 {"rows":[…]}
  GameProj/Assets/Scripts/Data/Generated/<表名>.cs     强类型 POCO（**自动生成，勿手改**）
  GameProj/DataTables/_列元数据.json                   所有表的列（字段名／中文名／类型／主键）——给工具与排查用

格式错了就**报错退出**（写清 sheet / 行 / 列），不许静默跳过。
数据列里有**公式列**（如 `item.kind_cn`）的：表里保留公式，导出时按 `FORMULA_LOOKUPS` 查回真值。
用法：`python Tools/export-tables.py`　**（或直接双击 `GameProj/DataTables/导表.bat`）**
"""
import json
import os
import re
import sys
from openpyxl import load_workbook

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# 控制台可能是 GBK：固定 stdout 为 UTF-8，否则 print 里的 ✅／中文会抛 UnicodeEncodeError、导出中途断掉（2026-12-10 踩过）
try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")   # ★ 一个表一个 xlsx
CATALOG_NAME = "目录.xlsx"                                  # 目录不导出
OUT_DATA = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Data")
OUT_CS = os.path.join(ROOT, "GameProj", "Assets", "Scripts", "Data", "Generated")
META = os.path.join(TABLE_DIR, "_列元数据.json")             # 列元数据与源表放一起

HEADER_ROWS = 5
KEY_MARKS = {"*": 1, "**": 2, "***": 3}

# ★ **公式列的导出侧解析**（本人 2026-12-12 定）。表 → {本表列: (来源表, 键列, 取值列)}。
#   为什么需要：本导出器用 `load_workbook(..., data_only=True)` 读表，读的是 Excel **缓存值**；
#   而 `item.kind_cn` 在表里是公式（`=IFERROR(VLOOKUP($D6,item_kind!$B:$C,2,FALSE),"")`），
#   这些 xlsx 又是脚本写的、**从没被 Excel 打开保存过** → 缓存值是空的，公式列会读成 None。
#   处理办法（**不手填死值**，那会把"改 kind 中文不跟着变"的坑埋回去）：
#     · xlsx 里**继续保留公式**——人改 `kind` 时中文自动跟着变；
#     · 导出时按 `kind` 去 `item_kind.cn` 查一次，json／cs 拿到中文。
FORMULA_LOOKUPS = {
    "item": {"kind_cn": ("item_kind", "kind", "cn")},
}
TYPE_RE = re.compile(r"^(int|float|string|bool|array|json)(<(?P<elem>int|float|string)>)?$")
CS_TYPE = {"int": "int", "float": "float", "string": "string", "bool": "bool"}


def fail(sheet, row, col, msg):
    raise SystemExit("✗ 格式错误 [%s] 第 %d 行 第 %d 列：%s" % (sheet, row, col, msg))


def parse_scalar(raw, typ, sheet, row, col, field):
    if typ == "int":
        try:
            return int(float(raw))
        except (TypeError, ValueError):
            fail(sheet, row, col, "字段 %s 要 int，实际是 %r" % (field, raw))
    if typ == "float":
        try:
            return float(raw)
        except (TypeError, ValueError):
            fail(sheet, row, col, "字段 %s 要 float，实际是 %r" % (field, raw))
    if typ == "bool":
        s = str(raw).strip().lower()
        if s in ("1", "true", "y", "yes"):
            return True
        if s in ("0", "false", "n", "no", ""):
            return False
        fail(sheet, row, col, "字段 %s 要 bool（0/1），实际是 %r" % (field, raw))
    return "" if raw is None else str(raw).strip()


def parse_cell(raw, typ, elem, sheet, row, col, field):
    if typ == "json":
        # ★ 结构化数组（cook.inputs / quality_rules 等）：单元格写 JSON 文本，导出为真正的数组/对象。
        if raw is None or str(raw).strip() == "":
            return []
        try:
            return json.loads(str(raw))
        except Exception as e:
            fail(sheet, row, col, "字段 %s 要合法 JSON，实际是 %r（%s）" % (field, raw, e))
    if typ == "array":
        if raw is None or str(raw).strip() == "":
            return []
        parts = re.split(r"[,，|；;]", str(raw))
        out = []
        for p in parts:
            p = p.strip()
            if not p:
                continue
            out.append(parse_scalar(p, elem or "string", sheet, row, col, field))
        return out
    if raw is None or str(raw).strip() == "":
        # 空值按类型的零值处理（数字 0、字符串空）
        return 0 if typ == "int" else (0.0 if typ == "float" else (False if typ == "bool" else ""))
    return parse_scalar(raw, typ, sheet, row, col, field)


def pascal(name):
    return "".join(w[:1].upper() + w[1:] for w in re.split(r"[_\-]", name) if w)


def cs_type_of(typ, elem):
    if typ == "json":
        return "JToken"
    if typ == "array":
        return "List<%s>" % CS_TYPE[elem or "string"]
    return CS_TYPE[typ]


def read_sheet(ws):
    """返回 (表名, 表中文名, 列定义, 数据行)"""
    sheet = ws.title
    row1 = [c.value for c in ws[1]]
    first = row1[0] if row1 else None
    m = re.match(r"^\s*FileName\s*[:：]\s*([A-Za-z_][A-Za-z0-9_]*)", str(first or ""))
    if not m:
        fail(sheet, 1, 1, "第 1 行要写成 `FileName: 表名`，实际是 %r" % first)
    name = m.group(1)
    if name != sheet:
        fail(sheet, 1, 1, "第 1 行的表名 %r 与 sheet 名 %r 不一致" % (name, sheet))
    cn_name = ""
    if "｜" in str(first) or "|" in str(first):
        cn_name = re.split(r"[｜|]", str(first), 1)[1].strip()

    fields, cols = [], []
    for idx, cell in enumerate(ws[2]):
        raw = "" if cell.value is None else str(cell.value).strip()
        if raw == "":
            continue                      # 无名列 = 备注列，不导出
        key = 0
        fname = raw
        for mark, lv in KEY_MARKS.items():
            if fname.startswith(mark):
                key = lv
                fname = fname[len(mark):]
                break
        fname = fname.strip()
        if not re.match(r"^[a-z][a-z0-9_]*$", fname):
            fail(sheet, 2, idx + 1, "字段名要是小写英文＋下划线，实际是 %r" % fname)
        cn = str(ws[3][idx].value or "").strip()
        typ_raw = str(ws[4][idx].value or "").strip()
        tm = TYPE_RE.match(typ_raw)
        if not tm:
            fail(sheet, 4, idx + 1, "类型只认 int/float/string/bool/array[<int|float|string>]，实际是 %r" % typ_raw)
        typ = typ_raw.split("<")[0]
        elem = tm.group("elem")
        mark = str(ws[5][idx].value or "").strip().lower()
        if mark not in ("c", "cs", "s"):
            fail(sheet, 5, idx + 1, "标记位要 c / s / cs，实际是 %r" % mark)
        cols.append({"col": idx, "field": fname, "cn": cn, "type": typ, "elem": elem, "key": key})
        fields.append(fname)

    if not any(c["key"] == 1 for c in cols):
        fail(sheet, 2, 1, "没有主键列（第 2 行的字段名前要加 *）")
    if len(set(fields)) != len(fields):
        fail(sheet, 2, 1, "字段名有重复：%s" % fields)

    rows = []
    for r in range(HEADER_ROWS + 1, ws.max_row + 1):
        vals = [ws.cell(row=r, column=c["col"] + 1).value for c in cols]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        obj = {}
        for c, raw in zip(cols, vals):
            obj[c["field"]] = parse_cell(raw, c["type"], c["elem"], sheet, r, c["col"] + 1, c["field"])
        rows.append(obj)

    pks = [c["field"] for c in cols if c["key"] == 1]
    seen = set()
    for i, obj in enumerate(rows):
        v = obj[pks[0]]
        if v in seen:
            fail(sheet, HEADER_ROWS + 1 + i, 1, "主键 %s = %r 重复" % (pks[0], v))
        seen.add(v)
    return name, cn_name, cols, rows


def write_poco(name, cn_name, cols):
    os.makedirs(OUT_CS, exist_ok=True)
    cls = pascal(name)
    lines = [
        "// <auto-generated> 由 Tools/export-tables.py 生成，勿手改——改表后重跑导出器 </auto-generated>",
        "using System.Collections.Generic;",
        "using Newtonsoft.Json;",
        "using Newtonsoft.Json.Linq;",
        "",
        "namespace Game.Data",
        "{",
        "    /// <summary>%s（%s）</summary>" % (cn_name or cls, name),
        "    public class %s" % cls,
        "    {",
    ]
    for c in cols:
        lines.append("        /// <summary>%s</summary>" % (c["cn"] or c["field"]))
        lines.append('        [JsonProperty("%s")] public %s %s;' % (c["field"], cs_type_of(c["type"], c["elem"]), pascal(c["field"])))
    lines += [
        "    }",
        "",
        "    public class %sTable { public List<%s> rows; }" % (cls, cls),
        "}",
        "",
    ]
    path = os.path.join(OUT_CS, "%s.cs" % name)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    return path


def resolve_formula_columns(sheets):
    """把 `FORMULA_LOOKUPS` 里的公式列按行查回真值（xlsx 里仍是公式，导出结果拿到中文）。"""
    for tname, rules in FORMULA_LOOKUPS.items():
        if tname not in sheets:
            continue
        for col_field, src in rules.items():
            src_name, key_field, val_field = src
            if src_name not in sheets:
                raise SystemExit("✗ %s.%s 要查 %s，但表 %s 不存在（先建 %s.xlsx）"
                                 % (tname, col_field, src_name, src_name, src_name))
            index = {}
            for row in sheets[src_name]["rows"]:
                k = str(row.get(key_field) or "").strip()
                if k:
                    index[k] = row.get(val_field)
            resolved, miss = 0, []
            for row in sheets[tname]["rows"]:
                k = str(row.get(key_field) or "").strip()
                hit = index.get(k)
                if hit is None:
                    miss.append(k or "(空)")
                    row[col_field] = ""
                else:
                    row[col_field] = hit
                    resolved += 1
            print("  ↳ 公式列 %s.%s：按 %s 查 %s.%s → 解出 %d 行%s"
                  % (tname, col_field, key_field, src_name, val_field, resolved,
                     "" if not miss else "；**%d 行没查到**（%s）——补 %s 表的行"
                     % (len(miss), ",".join(sorted(set(miss))), src_name)))


def validate_cook(sheets):
    """07《待补充清单》导出器校验（只要 cook 表存在就查，导表时直接拦住错数据）。
    ① 每条配方 inputs 至少一条液体条目（liquid_ml > 0）；液体份数 1 份＝10 ml。
    ② 正式菜（名称不以「镇魔·」开头）work_need 必须 0；处理法 12 或 24。
    ③ 处理法 inputs 至少含一件法定辅料（霜晶／焰髓／苦艾草／净化盐／万能精华药水）。
    另查引用完整：item / quality / craft / unlock_item 存在；魔物料理至少一件净化调味。
    """
    if "cook" not in sheets:
        return
    items = {int(r["id"]): r for r in sheets.get("item", {}).get("rows", []) if r.get("id")}
    quals = {int(r["id"]) for r in sheets.get("quality", {}).get("rows", []) if r.get("id")}
    crafts = {int(r["id"]) for r in sheets.get("craft", {}).get("rows", []) if r.get("id")}
    aux_ids = {i for i, r in items.items()
               if str(r.get("desc", "")).startswith("镇魔辅料") or str(r.get("desc", "")).startswith("通用镇魔辅料")
               or str(r.get("name", "")) == "万能精华药水"}
    errors = []
    for i, r in enumerate(sheets["cook"]["rows"]):
        row_no = 6 + i
        rid = r.get("id")
        name = str(r.get("name", ""))

        def err(msg):
            errors.append("cook 第 %d 行（id=%s %s）：%s" % (row_no, rid, name, msg))

        ins = r.get("inputs") or []
        if not isinstance(ins, list) or not ins:
            err("inputs 不能为空")
            continue
        has_liquid = False
        has_aux = False
        for ent in ins:
            if not isinstance(ent, dict) or "item_id" not in ent or "count" not in ent:
                err("inputs 条目要写成 {item_id,count}")
                continue
            iid = int(ent["item_id"]); cnt = int(ent["count"])
            if iid not in items:
                err("inputs 引用了不存在的 item.id %s" % iid)
                continue
            if cnt <= 0:
                err("inputs 的 count 必须 > 0（item %s）" % iid)
            if int(items[iid].get("liquid_ml") or 0) > 0:
                has_liquid = True
            if iid in aux_ids:
                has_aux = True
        if not has_liquid:
            err("每条配方 inputs 至少要有一条液体条目（item.liquid_ml > 0）")
        for sid in (r.get("seasoning_ids") or []):
            sid = int(sid)
            if sid not in items:
                err("seasoning_ids 引用了不存在的 item.id %s" % sid)
            elif not str(items[sid].get("name", "")) or "调味" not in str(items[sid].get("desc", "")) and "盐" != str(items[sid].get("name", "")) and "圣水" != str(items[sid].get("name", "")):
                # 只做软检查（不拦自定义调味名）
                pass
        out_id = int(r.get("output_item_id") or 0)
        if out_id not in items:
            err("output_item_id %s 不存在" % out_id)
        wn = int(r.get("work_need") or 0)
        processing = name.startswith("镇魔·")
        if processing:
            if wn not in (12, 24):
                err("处理法 work_need 只能是 12 或 24（实际 %s）" % wn)
            if not has_aux:
                err("处理法 inputs 必须含一件法定辅料（霜晶／焰髓／苦艾草／净化盐／万能精华药水）")
        else:
            if wn != 0:
                err("正式菜 work_need 必须为 0（实际 %s）" % wn)
            # 魔物料理（输出菜带 magic 或输入含 magic 食材）至少一件净化调味（tag 含 magic）
            is_magic = any("magic" in (str(items[x].get("tags", "")) if x in items else "") for x in
                           [out_id] + [int(e.get("item_id", 0)) for e in ins if isinstance(e, dict)])
            if is_magic:
                seas = [int(x) for x in (r.get("seasoning_ids") or [])]
                if not any(s in items and "magic" in str(items[s].get("tags", "")) for s in seas):
                    err("魔物料理的 seasoning_ids 至少含一件净化调味（tag 含 magic）")
        qid = int(r.get("craft_id") or 0)
        if qid not in crafts:
            err("craft_id %s 不存在（先建 craft）" % qid)
        ul = int(r.get("unlock_item_id") or 0)
        if ul and ul not in items:
            err("unlock_item_id %s 不存在" % ul)
        for q in (r.get("quality_rules") or []):
            try:
                qid2 = int(q["quality_id"])
                if qid2 not in quals:
                    err("quality_rules 引用了不存在的 quality_id %s" % qid2)
                if not str(q.get("cond_key", "")).strip():
                    err("quality_rules.cond_key 不能为空")
            except Exception:
                err("quality_rules 条目要写成 {cond_key,quality_id}")
    if errors:
        raise SystemExit("✗ cook 校验未通过（%d 条）：\n  - %s" % (len(errors), "\n  - ".join(errors)))
    print("  ↳ 校验 cook：%d 行通过（液体条目／正式菜立即／处理法夜数／法定辅料／引用）" % len(sheets["cook"]["rows"]))


def validate_alchemy(sheets):
    """08 第二版《待补充清单》导出器校验（炼金术）。
    · base_items / aux_items / liquid_items 非空，count ≥ 1；
    · liquid_items 恰含一种基底（id 来自 global.alchemy_base_liquid_ids）；
    · work_need ≥ 12、heat_level 1–4；
    · quality_rules 只用 heat / magic / input_quality / portion 四键；
    · 药水 medicine 且 liquid_ml = 0；失败产物 material 且不进入任何配方；
    · item_effect 的 process 行 from→to 合法，萃取液 liquid_ml = 10。
    """
    if "alchemy" not in sheets:
        return
    items = {int(r["id"]): r for r in sheets.get("item", {}).get("rows", []) if r.get("id")}
    quals = {int(r["id"]) for r in sheets.get("quality", {}).get("rows", []) if r.get("id")}
    crafts = {int(r["id"]) for r in sheets.get("craft", {}).get("rows", []) if r.get("id")}
    globals_ = {str(r.get("id")): r.get("value") for r in sheets.get("global", {}).get("rows", [])}
    base_ids = set()
    for part in str(globals_.get("alchemy_base_liquid_ids", "")).replace("，", ",").split(","):
        part = part.strip()
        if part.isdigit():
            base_ids.add(int(part))
    errors = []
    if not base_ids:
        errors.append("global.alchemy_base_liquid_ids 缺失或为空（三种基底 item.id，逗号分隔）")
    for bid in base_ids:
        d = items.get(bid)
        if d is None:
            errors.append("基底液体 id %s 不存在" % bid)
        elif int(d.get("liquid_ml") or 0) <= 0:
            errors.append("基底液体 id %s 的 liquid_ml 必须 > 0" % bid)

    allowed_keys = {"heat", "magic", "input_quality", "portion"}
    used_ids = set()
    for r in sheets["alchemy"]["rows"]:
        used_ids.add(int(r["id"]))
        for key in ("base_items", "aux_items", "liquid_items"):
            for ent in (r.get(key) or []):
                if isinstance(ent, dict):
                    used_ids.add(int(ent.get("item_id") or 0))

    def err(i, msg):
        errors.append("alchemy 第 %d 行（id=%s）：%s" % (6 + i, sheets["alchemy"]["rows"][i].get("id"), msg))

    def check_group(i, r, field, *, liquid, nonempty=True):
        arr = r.get(field) or []
        if not isinstance(arr, list) or (nonempty and not arr):
            return arr if isinstance(arr, list) else []
        seen = set()
        for ent in arr:
            if not isinstance(ent, dict) or "item_id" not in ent or "count" not in ent:
                errors.append("alchemy 第 %d 行：%s 条目要写成 {item_id,count}" % (6 + i, field))
                continue
            iid = int(ent["item_id"]); cnt = int(ent["count"])
            if iid in seen:
                errors.append("alchemy 第 %d 行：%s 重复引用 item %s" % (6 + i, field, iid))
            seen.add(iid)
            if iid not in items:
                errors.append("alchemy 第 %d 行：%s 引用不存在的 item.id %s" % (6 + i, field, iid))
                continue
            if cnt <= 0:
                errors.append("alchemy 第 %d 行：%s 的 count 必须 > 0（item %s）" % (6 + i, field, iid))
            is_liq = int(items[iid].get("liquid_ml") or 0) > 0
            if liquid and not is_liq:
                errors.append("alchemy 第 %d 行：%s 的 item %s 不是液体（liquid_ml > 0）" % (6 + i, field, iid))
            if not liquid and is_liq:
                errors.append("alchemy 第 %d 行：%s 的 item %s 是液体，液体只能放 liquid_items" % (6 + i, field, iid))
        return arr

    fail_ids = set()
    for i, r in enumerate(sheets["alchemy"]["rows"]):
        base = check_group(i, r, "base_items", liquid=False)
        check_group(i, r, "aux_items", liquid=False)
        liq = check_group(i, r, "liquid_items", liquid=True)
        base_liquid_hits = []
        for ent in liq:
            try:
                iid = int(ent.get("item_id"))
                if iid in base_ids:
                    base_liquid_hits.append(iid)
            except Exception:
                pass
        if len(base_liquid_hits) != 1:
            err(i, "liquid_items 必须包含且只包含一种基底（实际命中 %s）" % base_liquid_hits)
        out_id = int(r.get("output_item_id") or 0)
        od = items.get(out_id)
        if od is None:
            err(i, "output_item_id %s 不存在" % out_id)
        else:
            if od.get("kind") != "medicine":
                err(i, "产出物 %s 必须 kind = medicine（实际 %s）" % (out_id, od.get("kind")))
            if int(od.get("liquid_ml") or 0) != 0:
                err(i, "药水产出物 %s 的 liquid_ml 必须为 0" % out_id)
        if int(r.get("output_count") or 0) < 1:
            err(i, "output_count 必须 ≥ 1")
        wn = int(r.get("work_need") or 0)
        if wn < 12:
            err(i, "work_need 必须 ≥ 12（不设立即完成；实际 %s）" % wn)
        hl = int(r.get("heat_level") or 0)
        if hl < 1 or hl > 4:
            err(i, "heat_level 必须 1–4（实际 %s）" % hl)
        fid = int(r.get("fail_item_id") or 0)
        fd = items.get(fid)
        if fd is None:
            err(i, "fail_item_id %s 不存在" % fid)
        else:
            fail_ids.add(fid)
            if fd.get("kind") != "material":
                err(i, "失败产物 %s 必须 kind = material（实际 %s）" % (fid, fd.get("kind")))
            if fid == out_id:
                err(i, "失败产物不能与药水共用 id %s" % fid)
        cid = int(r.get("craft_id") or 0)
        if cid not in crafts:
            err(i, "craft_id %s 不存在" % cid)
        ul = int(r.get("unlock_item_id") or 0)
        if ul and ul not in items:
            err(i, "unlock_item_id %s 不存在" % ul)
        for q in (r.get("quality_rules") or []):
            if not isinstance(q, dict) or "cond_key" not in q or "quality_id" not in q:
                err(i, "quality_rules 条目要写成 {cond_key,quality_id}")
                continue
            try:
                qid = int(q["quality_id"])
                if qid not in quals:
                    err(i, "quality_rules 引用了不存在的 quality_id %s" % qid)
            except Exception:
                err(i, "quality_rules.quality_id 非法")
            for clause in str(q.get("cond_key", "")).split("&"):
                clause = clause.strip()
                if not clause:
                    continue
                hit = None
                for op in (">=", "<=", "="):
                    pos = clause.find(op)
                    if pos > 0:
                        hit = (clause[:pos].strip(), clause[pos + len(op):].strip())
                        break
                if hit is None or hit[0] not in allowed_keys or not hit[1].lstrip("-").isdigit():
                    err(i, "quality_rules.cond_key 非法：%r（只允许 heat/magic/input_quality/portion）" % clause)
    # 失败产物不得进入任何炼金配方的三组材料
    for i, r in enumerate(sheets["alchemy"]["rows"]):
        for key in ("base_items", "aux_items", "liquid_items"):
            for ent in (r.get(key) or []):
                if isinstance(ent, dict):
                    try:
                        iid = int(ent.get("item_id"))
                    except Exception:
                        continue
                    if iid in fail_ids:
                        errors.append("alchemy 第 %d 行：失败产物 %s 不得进入任何配方材料" % (6 + i, iid))

    # process（研磨／萃取）行
    for e in sheets.get("item_effect", {}).get("rows", []):
        if e.get("use_kind") != "process":
            continue
        tool = items.get(int(e.get("item_id") or 0))
        if tool is None or tool.get("kind") != "tool":
            errors.append("item_effect %s：process 行的 item_id 必须是存在的 tool" % e.get("id"))
        if e.get("effect_type") not in ("grind", "extract"):
            errors.append("item_effect %s：process 行 effect_type 只能是 grind/extract" % e.get("id"))
        params = {}
        for token in str(e.get("effect_params") or "").split(";"):
            if "=" in token:
                k, v = token.split("=", 1)
                params[k.strip()] = v.strip()
        try:
            frm = int(params.get("from", "0")); to = int(params.get("to", "0"))
        except Exception:
            frm = to = 0
        if frm not in items or to not in items:
            errors.append("item_effect %s：process 行 from/to 引用了不存在的 item" % e.get("id"))
            continue
        if items[frm].get("kind") != "material":
            errors.append("item_effect %s：process 行 from=%s 必须 kind = material" % (e.get("id"), frm))
        if params.get("count") != "1" or params.get("keep_quality") != "1":
            errors.append("item_effect %s：process 行必须 count=1;keep_quality=1" % e.get("id"))
        if e.get("effect_type") == "extract":
            if int(items[to].get("liquid_ml") or 0) != 10:
                errors.append("item_effect %s：萃取产物 %s 必须 liquid_ml = 10" % (e.get("id"), to))
        elif e.get("effect_type") == "grind":
            if int(items[to].get("liquid_ml") or 0) != 0:
                errors.append("item_effect %s：研磨产物 %s 必须 liquid_ml = 0" % (e.get("id"), to))

    if errors:
        raise SystemExit("✗ alchemy 校验未通过（%d 条）：\n  - %s" % (len(errors), "\n  - ".join(errors)))
    print("  ↳ 校验 alchemy：%d 行通过（三组材料／单一基底／四键品质／失败产物／process 转换）"
          % len(sheets["alchemy"]["rows"]))


def validate_forge(sheets):
    """09《锻造》导出器校验（炼金之后同一套写法）。
    · craft_id 固定 110003，5 种胚子与产出装备 tags 一一对应；
    · addon_items 1–3 种、每种 1–3 件，且不同于必需胚子；
    · strike_times ≥ 1、work_need ≥ 12、heat_level 1–4；
    · 失败产物为 material，且不得进入任何锻造配方；
    · quality_rules 只用 heat / magic / input_quality / portion 四键，比较符只用 = / >= / <=；
    · 解锁书存在、kind = recipe_book，并有 craft_id=110003 的 read / unlock_entries 效果；
    · 5 种胚子各至少 3 道不同配方，产出的不同装备至少 3 件并覆盖低（1 级）／中（2–3 级）／高（4 级）。
    """
    if "forge" not in sheets:
        return
    items = {int(r["id"]): r for r in sheets.get("item", {}).get("rows", []) if r.get("id")}
    quals = {int(r["id"]) for r in sheets.get("quality", {}).get("rows", []) if r.get("id")}
    crafts = {int(r["id"]): r for r in sheets.get("craft", {}).get("rows", []) if r.get("id")}
    effects = sheets.get("item_effect", {}).get("rows", [])
    blank_tags = {"剑胚": "weapon", "锤胚": "weapon", "斧胚": "weapon",
                  "魔杖胚": "weapon", "护甲胚": "armor"}
    allowed_keys = {"heat": (1, 4), "magic": (0, 1),
                    "input_quality": (1, 4), "portion": (1, 2)}
    errors = []

    def item_tags(defn):
        raw = defn.get("tags") or []
        if isinstance(raw, list):
            return {str(x).strip() for x in raw if str(x).strip()}
        return {x.strip() for x in str(raw).replace("，", ",").split(",") if x.strip()}

    def has_forge_read(book_id):
        for e in effects:
            if int(e.get("item_id") or 0) != book_id:
                continue
            if e.get("use_kind") != "read" or e.get("effect_type") != "unlock_entries":
                continue
            params = {}
            for token in str(e.get("effect_params") or "").split(";"):
                if "=" in token:
                    k, v = token.split("=", 1)
                    params[k.strip()] = v.strip()
            if params.get("craft_id") == "110003":
                return True
        return False

    # 5 种必需胚子在 item 表里都存在且是材料。
    for name in blank_tags:
        hits = [d for d in items.values() if str(d.get("name", "")) == name]
        if not hits:
            errors.append("item 缺少必需胚子「%s」" % name)
        elif all(d.get("kind") != "material" for d in hits):
            errors.append("必需胚子「%s」必须 kind = material" % name)

    craft = crafts.get(110003)
    if craft is None:
        errors.append("craft 110003（锻造）不存在")
    elif craft.get("rule_table") != "forge":
        errors.append("craft 110003 的 rule_table 必须是 forge（实际 %r）" % craft.get("rule_table"))

    rows = sheets["forge"]["rows"]
    fail_ids = set()
    coverage = {name: {"recipes": 0, "outputs": set(), "levels": set()} for name in blank_tags}
    for i, r in enumerate(rows):
        def err(msg):
            errors.append("forge 第 %d 行（id=%s）：%s" % (6 + i, r.get("id"), msg))

        if int(r.get("craft_id") or 0) != 110003:
            err("craft_id 必须是 110003（实际 %s）" % r.get("craft_id"))
        main_id = int(r.get("main_item_id") or 0)
        main = items.get(main_id)
        expected_tag = None
        if main is None:
            err("main_item_id %s 不存在" % main_id)
        else:
            expected_tag = blank_tags.get(str(main.get("name", "")))
            if expected_tag is None:
                err("main_item_id %s（%s）不是 5 种必需胚子之一" % (main_id, main.get("name")))
            elif main.get("kind") != "material":
                err("必需胚子 %s（%s）必须 kind = material" % (main_id, main.get("name")))

        addons = r.get("addon_items") or []
        addon_ids = set()
        if not isinstance(addons, list) or not addons:
            err("addon_items 不能为空（至少 1 种附加材）")
            addons = []
        elif len(addons) > 3:
            err("addon_items 最多 3 种（实际 %d 种）" % len(addons))
        for ent in addons:
            if not isinstance(ent, dict) or "item_id" not in ent or "count" not in ent:
                err("addon_items 条目要写成 {item_id,count}")
                continue
            try:
                iid = int(ent["item_id"]); cnt = int(ent["count"])
            except Exception:
                err("addon_items 的 item_id/count 必须是整数")
                continue
            if iid in addon_ids:
                err("addon_items 重复引用 item %s" % iid)
            addon_ids.add(iid)
            if iid not in items:
                err("addon_items 引用不存在的 item.id %s" % iid)
            if cnt < 1 or cnt > 3:
                err("addon_items 的每种件数必须 1–3（item %s 实际 %s）" % (iid, cnt))
            if iid == main_id:
                err("必需胚子 %s 不得同时写入 addon_items" % iid)

        out_id = int(r.get("output_item_id") or 0)
        out = items.get(out_id)
        if out is None:
            err("output_item_id %s 不存在" % out_id)
        else:
            if out.get("kind") != "equip":
                err("产出物 %s 必须 kind = equip（实际 %s）" % (out_id, out.get("kind")))
            if expected_tag and expected_tag not in item_tags(out):
                err("产出物 %s 的 tags 必须含 %s 以匹配胚子类别" % (out_id, expected_tag))
        if main is not None and expected_tag and out is not None:
            cov = coverage[str(main.get("name", ""))]
            cov["recipes"] += 1
            cov["outputs"].add(out_id)
            cov["levels"].add(int(out.get("level") or 0))
        if int(r.get("output_count") or 0) < 1:
            err("output_count 必须 ≥ 1")

        if int(r.get("strike_times") or 0) < 1:
            err("strike_times 必须 ≥ 1")
        if int(r.get("work_need") or 0) < 12:
            err("work_need 必须 ≥ 12（实际 %s）" % r.get("work_need"))
        hl = int(r.get("heat_level") or 0)
        if hl < 1 or hl > 4:
            err("heat_level 必须 1–4（实际 %s）" % r.get("heat_level"))
        if int(r.get("visible_from_day") or 0) < 0:
            err("visible_from_day 不得为负数")

        fid = int(r.get("fail_item_id") or 0)
        fd = items.get(fid)
        if fd is None:
            err("fail_item_id %s 不存在" % fid)
        else:
            fail_ids.add(fid)
            if fd.get("kind") != "material":
                err("失败产物 %s 必须 kind = material（实际 %s）" % (fid, fd.get("kind")))
            if fid == out_id:
                err("失败产物不能与产出装备共用 id %s" % fid)

        rules = r.get("quality_rules") or []
        if not isinstance(rules, list) or not rules:
            err("quality_rules 不能为空")
            rules = []
        for q in rules:
            if not isinstance(q, dict) or "cond_key" not in q or "quality_id" not in q:
                err("quality_rules 条目要写成 {cond_key,quality_id}")
                continue
            try:
                qid = int(q["quality_id"])
                if qid not in quals:
                    err("quality_rules 引用了不存在的 quality_id %s" % qid)
            except Exception:
                err("quality_rules.quality_id 非法")
            cond = str(q.get("cond_key", "")).strip()
            if not cond:
                err("quality_rules.cond_key 不能为空")
                continue
            for clause in cond.split("&"):
                clause = clause.strip()
                m = re.match(r"^([a-z_]+)(>=|<=|=)(-?\d+)$", clause)
                if not m or m.group(1) not in allowed_keys:
                    err("quality_rules.cond_key 非法：%r（只允许 heat/magic/input_quality/portion 与 =/>=/<=）" % clause)
                    continue
                key, val = m.group(1), int(m.group(3))
                lo, hi = allowed_keys[key]
                if val < lo or val > hi:
                    err("quality_rules.%s 超出 %d–%d：%s" % (key, lo, hi, val))

        ul = int(r.get("unlock_item_id") or 0)
        if ul:
            book = items.get(ul)
            if book is None:
                err("unlock_item_id %s 不存在" % ul)
            else:
                if book.get("kind") != "recipe_book":
                    err("unlock_item_id %s 必须 kind = recipe_book（实际 %s）" % (ul, book.get("kind")))
                if not has_forge_read(ul):
                    err("解锁书 %s 缺少 craft_id=110003 的 read / unlock_entries 效果" % ul)

    # 装备数量不变式：每个胚子至少有 3 道配方、3 件不同产出，并覆盖低／中／高 3 档。
    for name in blank_tags:
        cov = coverage[name]
        if cov["recipes"] < 3 or len(cov["outputs"]) < 3:
            errors.append("胚子「%s」至少要 3 道不同配方产出 3 件不同装备（实际 %d 道／%d 件）"
                          % (name, cov["recipes"], len(cov["outputs"])))
        levels = cov["levels"]
        if len(levels) < 3 or 1 not in levels or not (levels & {2, 3}) or 4 not in levels:
            errors.append("胚子「%s」必须覆盖低（1 级）／中（2–3 级）／高（4 级）3 个产出等级（实际 %s）"
                          % (name, sorted(levels)))

    # 失败产物不得作为任何锻造配方的必需胚子或附加材。
    for i, r in enumerate(rows):
        used = [int(r.get("main_item_id") or 0)]
        for ent in (r.get("addon_items") or []):
            if isinstance(ent, dict):
                try:
                    used.append(int(ent.get("item_id") or 0))
                except Exception:
                    pass
        for iid in used:
            if iid in fail_ids:
                errors.append("forge 第 %d 行（id=%s）：失败产物 %s 不得进入任何配方材料"
                              % (6 + i, r.get("id"), iid))

    if errors:
        raise SystemExit("✗ forge 校验未通过（%d 条）：\n  - %s" % (len(errors), "\n  - ".join(errors)))
    print("  ↳ 校验 forge：%d 行通过（胚子类别／附加材／火候／失败产物／四键品质／配方书 read／低中高 3 档）"
          % len(rows))


def validate_night15(sheets):
    """15《夜晚行动》第五版：四张表引用／枚举／权重／数量区间校验（只要有表就查）。"""
    names = ("explorer", "expedition_spot", "expedition_event", "expedition_pool", "expedition_strategy")
    if not any(n in sheets for n in names):
        return
    for n in names:
        if n not in sheets:
            raise SystemExit("✗ 夜晚行动四表不齐：缺 %s.xlsx" % n)
    explorers = sheets["explorer"]["rows"]
    spots = sheets["expedition_spot"]["rows"]
    events = sheets["expedition_event"]["rows"]
    pools = sheets["expedition_pool"]["rows"]
    strategies = sheets["expedition_strategy"]["rows"]
    items = {int(r["id"]): r for r in sheets.get("item", {}).get("rows", []) if r.get("id")}
    errors = []

    def err(sheet, idx, rid, msg):
        errors.append("%s 第 %d 行（id=%s）：%s" % (sheet, 6 + idx, rid, msg))

    players = [r for r in explorers if int(r.get("is_player", 0)) == 1]
    mercs = [r for r in explorers if int(r.get("is_player", 0)) == 0]
    if len(players) != 1:
        err("explorer", 0, "-", "is_player=1 的行必须恰好 1 行（实际 %d）" % len(players))
    if len(mercs) != 12:
        err("explorer", 0, "-", "佣兵（is_player=0）必须固定 12 行（实际 %d）" % len(mercs))
    for i, r in enumerate(explorers):
        rid = r.get("id")
        for f in ("atk", "def", "vit", "bonus_cook", "bonus_alchemy", "bonus_forge", "bonus_all", "bag_cols", "bag_rows"):
            if int(r.get(f, 0)) < 0:
                err("explorer", i, rid, "%s 不能为负" % f)
        if int(r.get("is_player", 0)) == 1 and (int(r.get("open_day", -1)) != 0 or int(r.get("hire_price", -1)) != 0):
            err("explorer", i, rid, "玩家行 open_day=0、hire_price=0")
        if int(r.get("is_player", 0)) == 1 and (int(r.get("bag_cols", 0)) < 1 or int(r.get("bag_rows", 0)) < 1):
            err("explorer", i, rid, "玩家行必须给背包基础尺寸（bag_cols>=1、bag_rows>=1，初值 8/4）")
        if int(r.get("is_player", 0)) == 0 and (int(r.get("open_day", 0)) < 1 or int(r.get("hire_price", 0)) <= 0):
            err("explorer", i, rid, "佣兵行 open_day>=1、hire_price>0")
        if not str(r.get("name", "")).strip():
            err("explorer", i, rid, "name 不能为空")
        if str(r.get("talent", "") or "") not in ("", "cook", "alchemy", "forge"):
            err("explorer", i, rid, "talent 只能是 cook/alchemy/forge/留空")
    day1_mercs = [r for r in mercs if int(r.get("open_day", 0)) == 1]
    if len(day1_mercs) != 3 or sorted(str(r.get("talent", "")) for r in day1_mercs) != ["alchemy", "cook", "forge"]:
        err("explorer", 0, "-", "首日（open_day=1）必须恰好 3 名佣兵，且天赋分别为 cook/alchemy/forge")

    spot_ids = {int(r["id"]) for r in spots if r.get("id")}
    for i, r in enumerate(spots):
        rid = r.get("id")
        for f in ("need_power", "unlock_expeditions", "need_atk", "need_def", "need_vit"):
            if int(r.get(f, 0)) < 0:
                err("expedition_spot", i, rid, "%s 不能为负" % f)
        if int(r.get("event_count", 0)) < 1:
            err("expedition_spot", i, rid, "event_count 必须 >= 1")
        if not str(r.get("name", "")).strip():
            err("expedition_spot", i, rid, "name 不能为空")
    if not any(int(r.get("unlock_expeditions", -1)) == 0 and int(r.get("need_power", -1)) == 0
               and int(r.get("need_atk", -1)) == 0 and int(r.get("need_def", -1)) == 0
               and int(r.get("need_vit", -1)) == 0 for r in spots):
        err("expedition_spot", 0, "-", "必须有一行 0/0/0/0/0 的开局地点（72001）")

    ev_ids = set(); spot_weight = {}
    for i, r in enumerate(events):
        rid = r.get("id")
        if rid in ev_ids:
            err("expedition_event", i, rid, "id 重复")
        ev_ids.add(rid)
        sid = int(r.get("spot_id", 0))
        if sid not in spot_ids:
            err("expedition_event", i, rid, "spot_id=%s 不存在" % sid)
        else:
            spot_weight[sid] = spot_weight.get(sid, 0) + int(r.get("weight", 0))
        if str(r.get("kind", "")) not in ("gather", "battle", "explore", "treasure"):
            err("expedition_event", i, rid, "kind 只能是 gather/battle/explore/treasure")
        if str(r.get("rarity", "")) not in ("blue", "purple", "gold"):
            err("expedition_event", i, rid, "rarity 只能是 blue/purple/gold")
        if int(r.get("weight", 0)) <= 0:
            err("expedition_event", i, rid, "weight 必须 > 0")
        if int(r.get("loot_draws", 0)) < 1:
            err("expedition_event", i, rid, "loot_draws 必须 >= 1")
        if not str(r.get("name", "")).strip():
            err("expedition_event", i, rid, "name 不能为空")
    for sid in sorted(spot_ids):
        if spot_weight.get(sid, 0) <= 0:
            err("expedition_event", 0, sid, "地点至少一行事件且权重和 > 0")

    ev_weight = {}
    for i, r in enumerate(pools):
        rid = r.get("id")
        eid = int(r.get("event_id", 0))
        if eid not in ev_ids:
            err("expedition_pool", i, rid, "event_id=%s 不存在" % eid)
        else:
            ev_weight[eid] = ev_weight.get(eid, 0) + int(r.get("weight", 0))
        iid = int(r.get("item_id", 0))
        it = items.get(iid)
        if not it:
            err("expedition_pool", i, rid, "item_id=%s 不存在" % iid)
        elif str(it.get("kind", "")) != "material":
            err("expedition_pool", i, rid, "item_id=%s 的 kind 必须是 material（实际 %s）" % (iid, it.get("kind")))
        if str(r.get("bonus_kind", "")) not in ("cook", "alchemy", "forge", "none"):
            err("expedition_pool", i, rid, "bonus_kind 只能是 cook/alchemy/forge/none")
        if int(r.get("weight", 0)) <= 0:
            err("expedition_pool", i, rid, "weight 必须 > 0")
        if int(r.get("qty_min", 0)) < 1:
            err("expedition_pool", i, rid, "qty_min 必须 >= 1")
        if int(r.get("qty_max", 0)) < int(r.get("qty_min", 0)):
            err("expedition_pool", i, rid, "qty_max 必须 >= qty_min")
    for eid in sorted(ev_ids):
        if ev_weight.get(eid, 0) <= 0:
            err("expedition_pool", 0, eid, "每个事件至少一行产出池且权重和 > 0")

    strat_kinds = {}; strat_talent = {}
    for i, r in enumerate(strategies):
        rid = r.get("id")
        k = str(r.get("kind", ""))
        if k not in ("gather", "battle", "explore", "treasure"):
            err("expedition_strategy", i, rid, "kind 只能是 gather/battle/explore/treasure")
        else:
            strat_kinds[k] = strat_kinds.get(k, 0) + 1
        if int(r.get("action_cost", -1)) < 0:
            err("expedition_strategy", i, rid, "action_cost 不能为负")
        if int(r.get("high_tier_bonus", -1)) < 0:
            err("expedition_strategy", i, rid, "high_tier_bonus 不能为负")
        if not str(r.get("name", "")).strip() or not str(r.get("feedback", "")).strip():
            err("expedition_strategy", i, rid, "name/feedback 不能为空")
        rt = str(r.get("required_talent", "") or ""); gk = str(r.get("grant_kind", "none") or "none")
        gd = int(r.get("grant_draws", 0) or 0)
        if rt not in ("", "cook", "alchemy", "forge"):
            err("expedition_strategy", i, rid, "required_talent 只能是 cook/alchemy/forge/留空")
        if gk not in ("none", "cook", "alchemy", "forge"):
            err("expedition_strategy", i, rid, "grant_kind 只能是 none/cook/alchemy/forge")
        if gd < 0:
            err("expedition_strategy", i, rid, "grant_draws 不能为负")
        if rt:
            if gk != rt or gd < 1:
                err("expedition_strategy", i, rid, "天赋策略必须 grant_kind=required_talent 且 grant_draws>=1")
            strat_talent[(k, rt)] = strat_talent.get((k, rt), 0) + 1
    for k in ("gather", "battle", "explore", "treasure"):
        if strat_kinds.get(k, 0) < 1:
            err("expedition_strategy", 0, "-", "事件类型 %s 至少要有一条策略" % k)
        for t in ("cook", "alchemy", "forge"):
            if strat_talent.get((k, t), 0) < 1:
                err("expedition_strategy", 0, "-", "事件类型 %s 缺少 %s 天赋策略" % (k, t))

    g = {str(r.get("id")): r.get("value") for r in sheets.get("global", {}).get("rows", [])}
    for k in ("expedition_action_points", "expedition_action_per_mercenary", "expedition_action_max",
              "expedition_event_base_cost", "expedition_high_tier_price", "expedition_temp_cols",
              "expedition_candidate_base", "expedition_candidate_per_map",
              "talent_cook_fallback_item", "talent_alchemy_fallback_item", "talent_forge_fallback_item"):
        try:
            v = int(g.get(k, ""))
        except Exception:
            v = 0
        if v <= 0:
            err("global", 0, k, "小队背包参数必须是正整数（当前 %r）" % g.get(k))
    if errors:
        raise SystemExit("✗ 夜晚行动四表校验未通过（%d 条）：\n  - %s" % (len(errors), "\n  - ".join(errors)))
    print("  ↳ 校验 night15：四表通过（explorer %d／spot %d／event %d／pool %d）"
          % (len(explorers), len(spots), len(events), len(pools)))


def validate_skill_line(sheets):
    """13 篇《配置表定义》校验：skill_line / proficiency / craft.skill_ids / item_effect.proficiency。"""
    errors = []

    def err(msg):
        errors.append(msg)

    lines = {}
    for r in sheets.get("skill_line", {}).get("rows", []):
        lid = int(r.get("id") or 0)
        if r.get("id") is None or not r.get("name") or not str(r.get("name")).strip():
            err("skill_line %s：name 不能为空" % r.get("id"))
        if int(r.get("max_level") or 0) < 1:
            err("skill_line %s：max_level 必须 ≥ 1" % r.get("id"))
        if r.get("source_kind") == "output" and int(r.get("value_per_exp") or 0) <= 0:
            err("skill_line %s：source_kind=output 时 value_per_exp 必须 > 0" % r.get("id"))
        lines[lid] = r

    items = {int(r.get("id")): r for r in sheets.get("item", {}).get("rows", []) if r.get("id") is not None}
    prof_by_line = {}
    for r in sheets.get("proficiency", {}).get("rows", []):
        lid = int(r.get("line_id") or 0)
        if lid not in lines:
            err("proficiency %s：line_id %s 不存在" % (r.get("id"), r.get("line_id")))
            continue
        prof_by_line.setdefault(lid, []).append(r)
        lv = int(r.get("level") or 0)
        max_lv = int(lines[lid].get("max_level") or 0)
        exp = int(r.get("exp_to_next") or 0)
        if lv < 1 or lv > max_lv:
            err("proficiency %s：level %s 超出 1–%s" % (r.get("id"), lv, max_lv))
        if lv < max_lv:
            if exp <= 0:
                err("proficiency %s（线 %s 第 %s 级）：exp_to_next 必须 > 0" % (r.get("id"), lid, lv))
        else:
            if exp != 0:
                err("proficiency %s（线 %s 最高级）：exp_to_next 必须为 0" % (r.get("id"), lid))

    for lid, line in lines.items():
        max_lv = int(line.get("max_level") or 0)
        rows = prof_by_line.get(lid, [])
        levels = sorted(int(r.get("level") or 0) for r in rows)
        if len(rows) != max_lv or levels != list(range(1, max_lv + 1)):
            err("skill_line %s：proficiency 行数应＝max_level(%s)，level 从 1 连续；实际 %s"
                % (lid, max_lv, levels))

    crafts = {int(r.get("id")): r for r in sheets.get("craft", {}).get("rows", []) if r.get("id") is not None}
    for cid, c in crafts.items():
        for sid in c.get("skill_ids") or []:
            sid = int(sid)
            if sid not in lines:
                err("craft %s：skill_ids 里的 %s 不在 skill_line 表" % (cid, sid))
            elif lines[sid].get("source_kind") != "output":
                err("craft %s：skill_ids 里的 %s 必须 source_kind=output" % (cid, sid))

    for e in sheets.get("item_effect", {}).get("rows", []):
        if e.get("effect_type") != "proficiency":
            continue
        params = {}
        for part in str(e.get("effect_params") or "").split(";"):
            if "=" in part:
                k, v = part.split("=", 1)
                params[k.strip()] = v.strip()
        try:
            lid = int(params.get("line_id", "0"))
            exp = int(params.get("exp", "0"))
        except Exception:
            err("item_effect %s：proficiency 参数必须是 line_id=<id>;exp=<n>" % e.get("id"))
            continue
        if lid not in lines:
            err("item_effect %s：proficiency 的 line_id %s 不在 skill_line 表" % (e.get("id"), lid))
        if exp <= 0:
            err("item_effect %s：proficiency 的 exp 必须 > 0" % e.get("id"))

    if errors:
        raise SystemExit("✗ skill_line／proficiency 校验未通过（%d 条）：\n  - %s"
                         % (len(errors), "\n  - ".join(errors)))
    print("  ↳ 校验 skill_line：成长线 %d 条／档位 %d 行／接线 %d 处"
          % (len(lines), sum(len(v) for v in prof_by_line.values()),
             sum(len(c.get("skill_ids") or []) for c in crafts.values())))


def validate_faction_tier(sheets):
    """16 篇《配置校验》：faction_tier 节点效果与覆盖。"""
    rows = sheets.get("faction_tier", {}).get("rows", [])
    faction_ids = {r.get("id") for r in sheets.get("faction", {}).get("rows", [])}
    event_ids = {r.get("id") for r in sheets.get("event", {}).get("rows", [])}
    dialogue_by_id = {r.get("id"): r for r in sheets.get("dialogue", {}).get("rows", [])}
    option_ids = {r.get("id") for r in sheets.get("dialogue_option", {}).get("rows", [])}
    thresholds = {25, 50, 75, 100, 125, 150, 175, 200,
                  -25, -50, -75, -100, -125, -150, -175, -200}
    kinds = {"event", "dialogue", "option", "price"}
    errors = []
    covered = set()
    seen_text_targets = set()
    seen_price = set()
    for r in rows:
        rid = r.get("id")
        fid = r.get("faction_id")
        th = r.get("threshold")
        kind = r.get("effect_kind")
        if fid not in faction_ids:
            errors.append("faction_tier %s：faction_id %s 不在 faction 表" % (rid, fid))
        if th not in thresholds:
            errors.append("faction_tier %s：threshold %s 不是 ±25..±200 的 25 倍数" % (rid, th))
        if kind not in kinds:
            errors.append("faction_tier %s：effect_kind %r 不在白名单" % (rid, kind))
            continue
        params = {}
        for part in (r.get("effect_params") or "").split(";"):
            if "=" in part:
                k, v = part.split("=", 1)
                params[k.strip()] = v.strip()
        if kind == "event":
            try:
                eid = int(params.get("event_id", "0") or 0)
            except ValueError:
                eid = 0
            if eid not in event_ids:
                errors.append("faction_tier %s：event_id %s 不在 event 表" % (rid, eid))
            if eid in seen_text_targets:
                errors.append("faction_tier %s：event_id %s 重复" % (rid, eid))
            seen_text_targets.add(eid)
        elif kind == "dialogue":
            try:
                did = int(params.get("dialogue_id", "0") or 0)
            except ValueError:
                did = 0
            d = dialogue_by_id.get(did)
            if d is None:
                errors.append("faction_tier %s：dialogue_id %s 不在 dialogue 表" % (rid, did))
            elif d.get("kind") != "chat":
                errors.append("faction_tier %s：dialogue_id %s 不是 kind=chat" % (rid, did))
            if did in seen_text_targets:
                errors.append("faction_tier %s：dialogue_id %s 重复" % (rid, did))
            seen_text_targets.add(did)
        elif kind == "option":
            try:
                oid = int(params.get("option_id", "0") or 0)
            except ValueError:
                oid = 0
            if oid not in option_ids:
                errors.append("faction_tier %s：option_id %s 不在 dialogue_option 表" % (rid, oid))
            if oid in seen_text_targets:
                errors.append("faction_tier %s：option_id %s 重复" % (rid, oid))
            seen_text_targets.add(oid)
        else:
            side = params.get("side")
            try:
                rate = float(params.get("rate", "0"))
            except ValueError:
                rate = 0.0
            if side not in ("sell", "buy"):
                errors.append("faction_tier %s：price 的 side 必须是 sell/buy" % rid)
            if abs(rate) < 1e-9:
                errors.append("faction_tier %s：price 的 rate 不能为 0" % rid)
            key = (fid, th, side)
            if key in seen_price:
                errors.append("faction_tier %s：(%s,%s,%s) 价格行重复" % (rid, fid, th, side))
            seen_price.add(key)
        covered.add((fid, th))
    for fid in sorted(x for x in faction_ids if x is not None):
        for th in sorted(thresholds):
            if (fid, th) not in covered:
                errors.append("faction_tier：派系 %s 的 %+d 节点没有效果行" % (fid, th))
    if errors:
        raise SystemExit("✗ faction_tier 校验未通过（%d 条）：\n  - %s"
                         % (len(errors), "\n  - ".join(errors[:40])))
    print("  ↳ 校验 faction_tier：%d 行／%d 派系 × %d 节点"
          % (len(rows), len({r.get("faction_id") for r in rows}), len(thresholds)))


def validate_env(sheets):
    """17 篇《配置校验》：env_state／env_effect／global.env_active_max/env_random_per_day。

    注：17 篇正文写 name「不超过 4 个全角字符」，但同篇《环境状态初版内容》18 条里
    「商会药品特卖／锻造工坊清仓」为 6 字；日格一行 136px、字号 15 可放下 6 字。
    这里以初版内容为准，校验上限取 6（留出余量、避免把合法数据拦下）。
    """
    states = sheets.get("env_state", {}).get("rows", [])
    effects = sheets.get("env_effect", {}).get("rows", [])
    state_by_id = {r.get("id"): r for r in states}
    item_kinds = {r.get("kind") for r in sheets.get("item_kind", {}).get("rows", [])}
    price_values = {0.10, 0.25, 0.50, -0.10, -0.25, -0.50}
    errors = []
    price_covered = set()
    for r in states:
        rid = r.get("id")
        trig = r.get("trigger_kind")
        name = (r.get("name") or "").strip()
        if trig not in ("fixed", "random"):
            errors.append("env_state %s：trigger_kind 只取 fixed/random，实际 %r" % (rid, trig))
        if not name:
            errors.append("env_state %s：name 不能为空" % rid)
        elif len(name) > 6:
            errors.append("env_state %s：name %r 超过 6 个全角字符" % (rid, name))
        if (r.get("start_day") or 0) < 1:
            errors.append("env_state %s：start_day 必须 ≥ 1" % rid)
        if (r.get("duration_days") or 0) < 1:
            errors.append("env_state %s：duration_days 必须 ≥ 1" % rid)
        if trig == "fixed":
            if (r.get("weight") or 0) != 0:
                errors.append("env_state %s：fixed 的 weight 必须为 0" % rid)
            if (r.get("cooldown_days") or 0) != 0:
                errors.append("env_state %s：fixed 的 cooldown_days 必须为 0" % rid)
        elif trig == "random":
            if (r.get("weight") or 0) < 1:
                errors.append("env_state %s：random 的 weight 必须 ≥ 1" % rid)
            if (r.get("cooldown_days") or 0) < 0:
                errors.append("env_state %s：random 的 cooldown_days 必须 ≥ 0" % rid)
    for r in effects:
        rid = r.get("id")
        eid = r.get("env_id")
        kind = r.get("effect_kind")
        target = (r.get("target") or "").strip()
        direction = (r.get("direction") or "").strip()
        value = r.get("value") or 0.0
        if eid not in state_by_id:
            errors.append("env_effect %s：env_id %s 不在 env_state 表" % (rid, eid))
        if kind not in ("price", "weight"):
            errors.append("env_effect %s：effect_kind 只取 price/weight，实际 %r" % (rid, kind))
            continue
        if kind == "price":
            if direction not in ("sell", "buy", "both"):
                errors.append("env_effect %s：price 的 direction 只取 sell/buy/both" % rid)
            if not (target.startswith("item.kind=") or target.startswith("item.tags=")
                    or target.startswith("item.id=")):
                errors.append("env_effect %s：price 的 target 必须是 item.kind=／item.tags=／item.id=" % rid)
            if target.startswith("item.kind=") and target.split("=", 1)[1] not in item_kinds:
                errors.append("env_effect %s：item.kind %r 不在 item_kind 表"
                              % (rid, target.split("=", 1)[1]))
            if abs(value) > 1.0 + 1e-9:
                errors.append("env_effect %s：price 的 value 绝对值不能大于 1" % rid)
            if round(float(value), 2) not in price_values:
                errors.append("env_effect %s：price 的 value %s 不在 ±10%%/±25%%/±50%% 六档"
                              % (rid, value))
            price_covered.add(eid)
        else:
            if direction != "":
                errors.append("env_effect %s：weight 的 direction 必须留空" % rid)
            if not (target.startswith("trade_kind=") or target.startswith("want_kind=")):
                errors.append("env_effect %s：weight 的 target 必须是 trade_kind=／want_kind=" % rid)
            if target.startswith("trade_kind=") and target.split("=", 1)[1] not in ("buy", "sell", "both"):
                errors.append("env_effect %s：trade_kind 只取 buy/sell/both" % rid)
            if target.startswith("want_kind=") and target.split("=", 1)[1] not in item_kinds:
                errors.append("env_effect %s：want_kind %r 不在 item_kind 表"
                              % (rid, target.split("=", 1)[1]))
            if value < 0:
                errors.append("env_effect %s：weight 的 value 不能为负" % rid)
    for rid in state_by_id:
        if rid not in price_covered:
            errors.append("env_state %s：至少要有一条 effect_kind=price 的效果" % rid)
    g = {r.get("id"): r.get("value") for r in sheets.get("global", {}).get("rows", [])}
    try:
        amax = int(float(g.get("env_active_max", "3")))
    except ValueError:
        amax = 0
    if not (1 <= amax <= 4):
        errors.append("global.env_active_max 只允许 1–4，实际 %s" % g.get("env_active_max"))
    try:
        rpd = int(float(g.get("env_random_per_day", "1")))
    except ValueError:
        rpd = -1
    if rpd < 0:
        errors.append("global.env_random_per_day 必须 ≥ 0，实际 %s" % g.get("env_random_per_day"))
    if errors:
        raise SystemExit("✗ env 校验未通过（%d 条）：\n  - %s"
                         % (len(errors), "\n  - ".join(errors[:40])))
    print("  ↳ 校验 env：%d 状态／%d 效果；env_active_max=%d、env_random_per_day=%d"
          % (len(states), len(effects), amax, rpd))


def main():
    if not os.path.isdir(TABLE_DIR):
        raise SystemExit("✗ 找不到表目录 %s（先跑 Tools/init-tables-xlsx.py）" % TABLE_DIR)
    os.makedirs(OUT_DATA, exist_ok=True)
    tables, meta = [], {}
    print("读表：%s（**一个表一个 xlsx**）" % os.path.relpath(TABLE_DIR, ROOT))
    files = sorted(f for f in os.listdir(TABLE_DIR)
                   if f.endswith(".xlsx") and not f.startswith("~$") and f != CATALOG_NAME)
    sheets = {}
    for fname in files:
        path = os.path.join(TABLE_DIR, fname)
        stem = fname[:-5]
        wb = load_workbook(path, data_only=True)
        sheet = stem if stem in wb.sheetnames else wb.sheetnames[0]
        if sheet != stem:
            fail(stem, 1, 1, "文件叫 %s.xlsx，但里面的 sheet 叫 %r——两者要一致" % (stem, sheet))
        name, cn_name, cols, rows = read_sheet(wb[sheet])
        sheets[name] = {"cn": cn_name, "cols": cols, "rows": rows}

    # ★ 先查完公式列再落盘（见文件头 FORMULA_LOOKUPS 的说明：表里是公式，导出侧解析）
    resolve_formula_columns(sheets)
    validate_cook(sheets)
    validate_alchemy(sheets)
    validate_forge(sheets)
    validate_night15(sheets)
    validate_skill_line(sheets)
    validate_faction_tier(sheets)
    validate_env(sheets)

    for name, t in sheets.items():
        cn_name, cols, rows = t["cn"], t["cols"], t["rows"]
        with open(os.path.join(OUT_DATA, name + ".json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump({"rows": rows}, f, ensure_ascii=False, indent=2)
            f.write("\n")
        poco = write_poco(name, cn_name, cols)
        tables.append(name)
        meta[name] = {"cn": cn_name, "columns": cols, "rows": len(rows)}
        print("  ✓ %-10s %-6s %3d 行 → %s.json ＋ %s"
              % (name, cn_name, len(rows), name, os.path.basename(poco)))
    with open(META, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"tables": meta}, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print("共 %d 张表；列元数据 → %s" % (len(tables), os.path.relpath(META, ROOT)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
