# -*- coding: utf-8 -*-
"""建/补 数据表.xlsx（幂等：只补缺失的 sheet、表头与种子行；已存在的数据行一概不动）。

五段式（照 架构方案 §2，与本机 T6 正式配表规范一致）：

  第 1 行  FileName: item ｜ 物品表        ← 英文表名（驱动导出文件名）＋中文表名
  第 2 行  字段名（英文）：* 主键 ｜ ** 二级键 ｜ *** 三级键；留空 = 备注列，不导出
  第 3 行  中文名（给自己看，导出时跳过）
  第 4 行  类型：int / float / string / bool / array<int|float|string>
  第 5 行  标记位：c（客户端）—— 我们一律 c
  第 6 行起 数据

用法：python Tools/init-tables-xlsx.py
"""
import os
import sys
from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")   # ★ 一个表一个 xlsx
CATALOG = os.path.join(TABLE_DIR, "目录.xlsx")               # 检索用的目录
HEADER_ROWS = 5

# ---------------------------------------------------------------- 表定义
# (字段名, 类型, 中文名, 主键标记)   主键标记: "*" / "**" / "***" / ""
TABLES = [
    ("item", "物品表", [
        ("id", "int", "物品编号（号段 30）", "*"),
        ("name", "string", "名称", ""),
        ("en_name", "string", "英文名（给资源与日志用）", ""),
        ("kind", "string", "material/product/treasure/tool/signboard/display/station/certificate/recipe_book/bag/storage", ""),
        ("sub_kind", "string", "细分类（宝物 antique/relic；工具 appraise/produce）", ""),
        ("craft_id", "int", "属于哪个生产玩法 craft.id", ""),
        ("level", "int", "1–4 级", ""),
        ("size", "string", "外轮廓占格：宽x高（如 1x1 / 3x4），可旋转 Q/E", ""),
        ("inner_grid", "string", "容器内网格：宽x高（背包/储藏区用），非容器留空", ""),
        ("slot_kinds", "array", "能放哪些区域：floor/display/signboard/station/counter", ""),
        ("price_sell", "int", "卖出价（四层价的①）", ""),
        ("price_buy", "int", "买入价（四层价的①）", ""),
        ("price_fake", "int", "赝品价（宝物用）", ""),
        ("quality_id", "int", "品质 quality.id", ""),
        ("tell_ids", "array<int>", "这种宝物可能有的破绽 item_tell.id", ""),
        ("unlock_proficiency_id", "int", "哪一档熟练度解锁 proficiency.id", ""),
        ("stack", "int", "堆叠上限", ""),
        ("art", "string", "美术资源名（图标；现在空 = 用色块，正式资源到位后填这里）", ""),
        ("desc", "string", "说明", ""),
    ]),
    ("quality", "品质表", [
        ("id", "int", "编号（号段 33）", "*"),
        ("name", "string", "名称", ""),
        ("en_name", "string", "英文名", ""),
        ("level", "int", "1–4", ""),
        ("multiplier", "float", "价值倍率（属于①基础价格那一层）", ""),
        ("weight", "float", "出现权重", ""),
        ("cond", "string", "出现条件", ""),
    ]),
    ("npc", "人物表", [
        ("id", "int", "人物编号（号段 21）", "*"),
        ("name", "string", "名字／身份", ""),
        ("en_name", "string", "英文名（资源与日志用）", ""),
        ("kind", "string", "customer/service/other", ""),
        ("sub_kind", "string", "mentor/landlord/inspector/regular…", ""),
        ("art", "string", "立绘／模型名（现在空 = 用占位立绘）", ""),
        ("desc", "string", "说明", ""),
    ]),
    # 03 篇：**事件是"一次到访"的单位，NPC 只是演员**（本人 2026-12-09）
    ("event", "事件表（一次到访）", [
        ("id", "int", "事件编号（号段 61）", "*"),
        ("kind", "string", "story/tutorial", ""),
        ("trade_kind", "string", "buy 仅购买 / sell 仅出售 / both 购买+出售 / gift 赠送", ""),
        ("source", "string", "story/feature/random（决定进哪个池）", ""),
        ("name", "string", "名称", ""),
        ("priority", "int", "演出与判定的先后：默认 0、数字越大越靠前、可为负", ""),
        ("weight", "int", "随机占比", ""),
        ("cond_day_min", "int", "出现天数区间·起", ""),
        ("cond_day_max", "int", "出现天数区间·止", ""),
        ("cond_flag", "string", "前置条件（状态字典里的一条；留空＝满足）", ""),
        ("fixed_days", "array<int>", "固定天数出现（cond_flag 满足时这些天固定出现）", ""),
        ("npc_id", "int", "谁演这件事（必填、只有一个）npc.id", ""),
        ("item_ids", "array<int>", "这次带来的货（**可多件**）item.id", ""),
        ("budget", "int", "这次到访的起步预算（动态值）", ""),
        ("want_tags", "array", "期望购买的物品类型（可多项）", ""),
        ("want_item_ids", "array<int>", "点名的物品 item.id（可多项）", ""),
        ("want_kind", "string", "期望购买的**大类**（如 treasure／material；留空＝不限）", ""),
        ("want_sub_kind", "string", "期望购买的**细类**（如 antique／relic；留空＝不限）", ""),
        ("want_rate", "float", "需求倍率（价格 ③ 层，可以为负）", ""),
        ("leave_on_broke", "int", "预算归零时是否立刻离开（0/1）", ""),
        ("cap", "int", "整局里最多演几次（留空＝不限）", ""),
        ("dialogue_arrive", "int", "到来对话 dialogue.id", ""),
        ("dialogue_dealt", "int", "完成 1 次交易后对话 dialogue.id", ""),
        ("dialogue_broke", "int", "预算用完后对话 dialogue.id", ""),
        ("dialogue_leave", "int", "离开时对话 dialogue.id", ""),
        ("desc", "string", "说明", ""),
    ]),
    ("day", "每日构成表", [
        ("id", "int", "编号（号段 62）", "*"),
        ("day_no", "int", "第几天（含第 1 天）——字段名不能叫 day：与生成的类名 Day 同名", ""),
        ("random_min", "int", "随机池抽几件", ""),
        ("random_max", "int", "随机池抽几件（上限）", ""),
        ("attract_min", "int", "吸引池抽几件", ""),
        ("attract_max", "int", "吸引池抽几件（上限）", ""),
        ("force_event_ids", "array<int>", "今天点名必出的事件 event.id", ""),
        ("event_pool_ids", "array<int>", "可抽的事件池 event.id（留空＝表里全部）", ""),
        ("rent_id", "int", "对应房租 rent.id", ""),
    ]),
    ("ui_theme", "界面主题表", [
        ("key", "string", "键名（英文，代码按它取）", "*"),
        ("cn", "string", "中文名", ""),
        ("kind", "string", "值类型：color/px/ratio/font/sprite", ""),
        ("value", "string", "值（color 用 #RRGGBB；px 用整数；sprite 留空 = 先用色块）", ""),
        ("desc", "string", "说明", ""),
    ]),
    ("ui_layout", "界面版式表", [
        ("key", "string", "区域键名（英文；floor/counter/npc/display/panel…）", "*"),
        ("cn", "string", "中文名", ""),
        ("x", "int", "左（1920×1080 基准）", ""),
        ("y", "int", "上", ""),
        ("w", "int", "宽", ""),
        ("h", "int", "高", ""),
        ("cols", "int", "列数（不是格子区就留空）", ""),
        ("rows", "int", "行数", ""),
        ("cell", "int", "单元边长 px", ""),
        ("gap", "int", "格间距 px", ""),
        ("desc", "string", "说明", ""),
    ]),
    ("ui_text", "界面文案表", [
        ("key", "string", "键名（英文）", "*"),
        ("cn", "string", "中文名（写给自己看）", ""),
        ("text", "string", "界面上的原文（要改文案只改这里）", ""),
        ("desc", "string", "说明", ""),
    ]),
]

# ---------------------------------------------------------------- 种子数据
SEED_QUALITY = [
    (33001, "粗糙", "rough", 1, 0.6, 1.0, ""),
    (33002, "普通", "common", 2, 1.0, 1.0, ""),
    (33003, "精良", "fine", 3, 1.5, 1.0, ""),
    (33004, "珍稀", "rare", 4, 2.4, 1.0, ""),
]

# (id, name, en_name, kind, sub_kind, craft_id, level, size, inner_grid, slot_kinds, price_sell, price_buy, price_fake, quality_id, tell_ids, unlock, stack, art, desc)
SEED_ITEM = [
    (30001, "醒神药水", "potion", "product", "", 0, 2, "1x1", "", "floor,counter,display", 180, 160, 0, 33002, "", 0, 5, "", "柜台上的常备货；药剂商要的就是它这一类"),
    (30002, "旧匕首", "dagger", "tool", "", 0, 1, "1x2", "", "floor,counter,display", 80, 70, 0, 33001, "", 0, 1, "", "占 1×2 格，用来演示长条形状"),
    (30003, "长明灯", "lamp", "treasure", "antique", 0, 3, "2x2", "", "floor,counter,display", 160, 140, 40, 33003, "31001", 0, 1, "", "宝物：会被点名的货"),
    (30004, "兽皮", "hide", "material", "", 0, 1, "2x1", "", "floor,counter,display", 80, 70, 0, 33001, "", 0, 3, "", ""),
    (30005, "银锭", "ingot", "material", "", 0, 2, "2x1", "", "floor,counter,display", 80, 70, 0, 33002, "", 0, 3, "", ""),
    (30006, "宝石", "gem", "treasure", "relic", 0, 4, "2x2", "", "floor,counter,display", 360, 320, 90, 33004, "31001", 0, 1, "", ""),
    (30007, "旅行背包", "backpack", "bag", "", 0, 1, "3x3", "3x3", "floor,display", 240, 240, 0, 33002, "", 0, 1, "", "容器：双击打开内网格"),
]

# (id, name, en_name, kind, sub_kind, art, desc) —— **"这次到访"的属性都在 `event` 上**（03 篇）
SEED_NPC = [
    (21001, "药剂商 · 米拉", "mira", "customer", "regular", "mira", "首日常客；买「药品」这一类"),
    (21002, "拾荒客", "scavenger", "customer", "random", "", "散客；随机池里的那一位"),
]

# (id, kind, trade_kind, source, name, priority, weight, cond_day_min, cond_day_max, cond_flag, fixed_days,
#  npc_id, item_id, budget, want_tags, want_item_ids, want_rate, leave_on_broke, cap,
#  dlg_arrive, dlg_dealt, dlg_broke, dlg_leave, desc)
SEED_EVENT = [
    (61001, "story", "buy", "story", "米拉来补货", 90, 0, 1, 2, "", "", 21001, "30002,30003,30004,30001", 400, "medicine", "30003", "", "", 1.0, 0, 0,
     0, 0, 0, 0, "首日必出：买药品、点名长明灯；**一人带多件**"),
    (61002, "story", "buy", "random", "散客买货", 0, 10, 2, 20, "", "", 21002, "", 260, "medicine", "", "material", "", 1.0, 0, 0,
     0, 0, 0, 0, "随机池：要「材料」这**一大类**（空手来）——演示 want_kind"),
    (61003, "story", "sell", "random", "拾荒客卖兽皮", 0, 10, 2, 20, "", "", 21002, "30004", 260, "medicine", "", "", "material", 1.0, 0, 0,
     0, 0, 0, 0, "随机池：他带兽皮来卖；想要「材料」这**一细类**——演示 want_sub_kind"),
    (61004, "story", "gift", "story", "米拉送空瓶", 5, 0, 3, 20, "", "", 21001, "30014", 0, "", "", "", "", 1.0, 0, 0,
     0, 0, 0, 0, "赠送：流程在下一批接"),
]

# 20 天各一行：第 1 天只有必出（两个池子的条数都是 0）；第 2 天开池；**第 3 天点名那件赠送**（测赠送流程）
SEED_DAY = [
    (62000 + d, d,
     0 if d in (1, 3) else 1, 0 if d in (1, 3) else 2,     # random_min / random_max
     0, 0,                                                 # attract_min / attract_max（先不开吸引池）
     "61001" if d == 1 else ("61004" if d == 3 else ""),    # force_event_ids（点名必出）
     "" if d in (1, 3) else "61002,61003",                  # event_pool_ids
     "")                                                    # rent_id
    for d in range(1, 21)
]

THEME_ROWS = [
    ("panel_bg", "面板底色", "color", "#E9DCC2", "交易面板纸色"),
    ("panel_bg_sprite", "面板底图", "sprite", "", "填了就用 9 宫格图，不用色块"),
    ("panel_fg", "面板文字色", "color", "#2E2A24", ""),
    ("panel_border", "面板描边", "color", "#B9A884", ""),
    ("mode_bar_bg", "分区条底色", "color", "#3F3B33", "面板顶那条「购买/出售」"),
    ("mode_bar_fg", "分区条文字", "color", "#F2EAD6", ""),
    ("list_bg", "清单底色", "color", "#DED1B4", ""),
    ("list_line", "清单分隔线", "color", "#CFC0A2", ""),
    ("row_off_fg", "不可交易行文字", "color", "#8B8371", "客人不要的货标灰"),
    ("btn_bg", "主按钮底色", "color", "#3F3B33", ""),
    ("btn_fg", "主按钮文字", "color", "#F2EAD6", ""),
    ("btn_dead_bg", "主按钮不可点底色", "color", "#CFC0A2", ""),
    ("btn_open_bg", "开业按钮底色", "color", "#6F9A5E", ""),
    ("btn_close_bg", "结束营业按钮底色", "color", "#9C4A42", ""),
    ("slot_bg", "空格底色", "color", "#2B322C", ""),
    ("slot_line", "空格描边", "color", "#3E4740", ""),
    ("slot_bg_sprite", "空格底图", "sprite", "", "填了就用图（如正式木格贴图）"),
    ("item_bg", "物品占位色", "color", "#7C8C6A", "物品还没图标时的色块底色"),
    ("item_icon_sprite_prefix", "物品图标目录", "sprite", "", "填了之后按 item.art 到该目录找图标"),
    ("item_fg", "物品文字色", "color", "#F0E8D2", ""),
    ("font_size_base", "正文字号", "px", "17", ""),
    ("font_size_small", "小字号", "px", "15", ""),
    ("font_size_name", "客人名字号", "px", "21", ""),
    ("stage_w", "基准宽", "px", "1920", "所有坐标都按这个基准"),
    ("stage_h", "基准高", "px", "1080", ""),
]

LAYOUT_ROWS = [
    ("window", "窗口与立绘", 620, 4, 680, 525, "", "", "", "", "立绘＋名字＋台词气泡"),
    ("npc", "NPC 物品柜台", 709, 418, 472, 106, 18, 4, 26, 2, "18×4"),
    ("counter", "交易柜台", 709, 550, 472, 106, 18, 4, 26, 2, "18×4"),
    ("floor", "店铺主物品栏", 565, 730, 790, 330, 24, 10, 32, 2, "24×10"),
    ("display", "展示柜", 200, 238, 324, 212, 10, 6, 26, 2, "10×6，开业前摆货"),
    ("panel", "交易面板", 1248, 96, 600, 764, "", "", "", "", "右侧纸质面板"),
    ("shop_btn", "开业／结束营业", 1549, 24, 150, 46, "", "", "", "", "右边缘与睡袋对齐"),
    ("left_count", "当前客人", 1711, 24, 76, 46, "", "", "", "", "还差几位没走；开业那一刻＝今日客人（事件数）"),
    ("tp_open", "交易详情按钮", 1637, 878, 150, 40, "", "", "", "", "面板收起时才显示"),
    ("btn_dialog", "对话", 815, 675, 110, 40, "", "", "", "", ""),
    ("btn_leave", "赶走", 937, 675, 110, 40, "", "", "", "", ""),
    ("sleep", "睡袋", 1617, 966, 170, 72, "", "", "", "", "结束一天"),
]

TEXT_ROWS = [
    ("open_shop", "开业", "开业", "营业前那个绿按钮"),
    ("close_shop", "结束营业", "结束营业", "营业中那个红按钮"),
    ("left_count_cap", "当前客人", "客人", "当前客人数量旁的提示：开业那一刻＝今日客人（事件数）"),
    ("mode_buy", "客人在卖", "出售", "分区条：写客人的动作"),
    ("mode_sell", "客人在买", "购买", "分区条：写客人的动作"),
    ("mode_blocked", "不可交易", "不可交易", ""),
    ("mode_none", "无可交易", "无可交易", ""),
    ("mode_closed", "未开业", "未开业", ""),
    ("btn_buy", "购买按钮", "购买", "后面接 N 物品"),
    ("btn_sell", "出售按钮", "出售", "后面接 N 物品"),
    ("label_money", "资金", "你的资金", "买入态的合计口径"),
    ("label_budget", "顾客预算", "顾客预算", "卖出态的合计口径"),
    ("label_total", "总计", "总计", ""),
    ("src_market", "市场与商人", "市场与商人", "卖出态的价格来源条"),
    ("mod_markup", "商店默认加价", "商店默认加价", "价格来源里那条 +15%"),
    ("mod_demand", "客人需求", "客人需求", "价格来源里那条 ③ 层需求倍率（可为负）"),
    ("no_trade", "台面没有可交易的货", "台面上没有可交易的货", ""),
    ("open_hint", "开门提示", "开门后才接待客人", "未开业时清单里的提示"),
    ("cant_afford", "钱不够", "钱不够，买不下这件货", ""),
    ("not_wanted", "客人都不收", "台面上的货客人都不收", ""),
]

SEEDS = {"quality": SEED_QUALITY, "item": SEED_ITEM, "npc": SEED_NPC,
         "event": SEED_EVENT, "day": SEED_DAY,
         "ui_theme": THEME_ROWS, "ui_layout": LAYOUT_ROWS, "ui_text": TEXT_ROWS}

CATALOG_NOTES = {
    "item": "能放进格子里的都是物品；有形状、占多格、可旋转",
    "quality": "4 档品质的价值倍率（①基础价格那一层）",
    "npc": "演员的身份：名字、立绘——**形态／预算／期望都在 `event` 表**（03 篇）",
    "event": "一次到访的单位：谁演、形态、起步预算、期望、带来的货、四段对话挂点（03 篇）",
    "day": "每日构成：两个池子各抽几件、点名必出的事件（03 篇）",
    "ui_theme": "界面主题：颜色／字号／底图名——**换正式美术资源就改这张表**",
    "ui_layout": "界面版式：每个区域的坐标与格子数——**改版先改这张表**",
    "ui_text": "界面文案：飘字与按钮原文——**改文案只改这张表**",
}


def header_rows(name, cn, fields):
    row1 = ["FileName: %s ｜ %s" % (name, cn)]
    row2 = [k + f for f, _t, _c, k in fields]
    row3 = [c for _f, _t, c, _k in fields]
    row4 = [t for _f, t, _c, _k in fields]
    row5 = ["c"] * len(fields)
    return row1, row2, row3, row4, row5


def style_header(ws, ncols):
    for c in range(1, ncols + 1):
        ws.cell(row=1, column=c).font = Font(bold=True, color="FFFFFF")
        ws.cell(row=1, column=c).fill = PatternFill("solid", fgColor="44546A")
        ws.cell(row=2, column=c).font = Font(bold=True)
        ws.cell(row=2, column=c).fill = PatternFill("solid", fgColor="D9E1F2")
        ws.cell(row=3, column=c).font = Font(color="808080")
        ws.column_dimensions[ws.cell(row=1, column=c).column_letter].width = 22


def ensure_table_file(name, cn, fields):
    """**一个表一个文件**：缺 `<表名>.xlsx` 就建（含表头 + 种子行）；已存在只检查种子，绝不动数据。"""
    path = os.path.join(TABLE_DIR, name + ".xlsx")
    if not os.path.exists(path):
        wb = Workbook()
        ws = wb.active
        ws.title = name                       # sheet 名＝表名（与第 1 行 FileName 一致）
        for row in header_rows(name, cn, fields):
            ws.append(row)
        style_header(ws, len(fields))
        for row in SEEDS.get(name, []):
            ws.append(list(row))
        wb.save(path)
        print("  + %-10s 新建 %s（%s，%d 列，种子 %d 行）"
              % (name, name + ".xlsx", cn, len(fields), len(SEEDS.get(name, []))))
        return True
    wb = load_workbook(path)
    ws = wb[wb.sheetnames[0]]
    has_data = any(ws.cell(row=r, column=1).value not in (None, "")
                   for r in range(HEADER_ROWS + 1, ws.max_row + 1))
    print("  · %-10s 已存在（%s）%s" % (name, name + ".xlsx", "有数据，不动" if has_data else "空，写种子"))
    if not has_data and SEEDS.get(name):
        for row in SEEDS.get(name, []):
            ws.append(list(row))
        wb.save(path)
    return False


def ensure_catalog():
    """目录是**派生文件**（每次重建，内容是表清单），不含手写数据。"""
    wb = Workbook()
    ws = wb.active
    ws.title = "目录"
    ws.append(["表（英文名）", "表（中文名）", "这个表管什么", "文件", "导出文件"])
    for c in range(1, 6):
        ws.cell(row=1, column=c).font = Font(bold=True, color="FFFFFF")
        ws.cell(row=1, column=c).fill = PatternFill("solid", fgColor="44546A")
        ws.column_dimensions[ws.cell(row=1, column=c).column_letter].width = 28
    for name, cn, _f in TABLES:
        ws.append([name, cn, CATALOG_NOTES.get(name, ""), name + ".xlsx",
                   "Assets/Resources/Data/%s.json" % name])
    wb.save(CATALOG)
    print("  ✓ 目录 → %s" % os.path.relpath(CATALOG, ROOT))


def main():
    os.makedirs(TABLE_DIR, exist_ok=True)
    print("表目录：%s（一个表一个 xlsx）" % os.path.relpath(TABLE_DIR, ROOT))
    for name, cn, fields in TABLES:
        ensure_table_file(name, cn, fields)
    ensure_catalog()
    print("完成：%d 张表 ＋ 1 个目录" % len(TABLES))
    return 0


if __name__ == "__main__":
    sys.exit(main())
