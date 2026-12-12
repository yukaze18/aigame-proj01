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
TYPE_RE = re.compile(r"^(int|float|string|bool|array)(<(?P<elem>int|float|string)>)?$")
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
