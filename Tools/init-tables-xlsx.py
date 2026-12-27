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
import shutil
import sys
from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# 控制台可能是 GBK：固定 stdout 为 UTF-8，否则 print 里的 ✓／中文会抛 UnicodeEncodeError（2026-12-10 踩过）
try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")   # ★ 一个表一个 xlsx
CATALOG = os.path.join(TABLE_DIR, "目录.xlsx")               # 检索用的目录
TEMPLATE_DIR = os.path.join(ROOT, "Tools", "table-templates")  # 当前配表的完整模板快照（新表/新列以这里为准）
HEADER_ROWS = 5

# ---------------------------------------------------------------- 表定义
# (字段名, 类型, 中文名, 主键标记)   主键标记: "*" / "**" / "***" / ""
TABLES = [
    ("item", "物品表", [
        ("id", "int", "物品编号（号段 30）", "*"),
        ("name", "string", "名称", ""),
        ("en_name", "string", "英文名（给资源与日志用）", ""),
        ("kind", "string", "material/product/treasure/tool/signboard/display/station/certificate/recipe_book/bag/storage", ""),
        ("tags", "array", "方括号标签，**可重叠多类**：magic／weapon／armor／medicine／antique／relic（原来单独的 sub_kind 已并进来，本人 2026-12-10）", ""),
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
        ("art", "string", "立绘／模型名（现在空 = 用占位立绘）", ""),
        ("desc", "string", "说明", ""),
    ]),
    # 03 篇：**事件是"一次到访"的单位，NPC 只是演员**（本人 2026-12-09）
    ("event", "事件表（一次到访）", [
        ("id", "int", "事件编号（号段 61）", "*"),
        ("trade_kind", "string", "buy 仅购买 / sell 仅出售 / both 购买+出售 / gift 赠送 / notice 只来说话", ""),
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
        ("reject_tags", "array", "**拒绝**的物品标签（与 want_* 同一套写法；留空＝不拒）", ""),
        ("reject_item_ids", "array<int>", "**拒收**的点名物品 item.id", ""),
        ("reject_kind", "string", "**拒收**的大类（填 item.kind 的值；留空＝不限）", ""),
        ("want_rate", "float", "需求倍率（价格 ③ 层，可以为负）", ""),
        ("leave_on_broke", "int", "预算归零时是否立刻离开（0/1）", ""),
        ("cap", "int", "整局里最多演几次（留空＝不限）", ""),
        ("dialogue_arrive", "int", "到来对话 dialogue.id", ""),
        ("dialogue_dealt", "int", "完成 1 次交易后对话 dialogue.id", ""),
        ("dialogue_broke", "int", "预算用完后对话 dialogue.id", ""),
        ("dialogue_leave", "int", "离开时对话 dialogue.id", ""),
        ("desc", "string", "说明", ""),
    ]),
    # 2026-12-10：**删掉 `day`（逐天一行），换成"店铺等级"**——人数由等级区间决定，不做按天特判
    ("level", "店铺等级表", [
        ("id", "int", "编号（号段 62）", "*"),
        ("level_no", "int", "店铺等级（1、2、3…）——字段名不能叫 level：与生成的类名 Level 同名", ""),
        ("day_from", "int", "**从第几天起**是这个等级（今天 ≤ 天 的最大那一行生效）", ""),
        ("guests_min", "int", "本等级·**随机散客**最少几位", ""),
        ("guests_max", "int", "本等级·随机散客最多几位", ""),
        ("attract_min", "int", "本等级·**吸引客**最少几位（玩家没把招牌/展示经营好就是 0）", ""),
        ("attract_max", "int", "本等级·吸引客最多几位", ""),
        ("budget_bonus", "float", "本等级给来客预算的加成（0.15＝+15%；先留空）", ""),
        ("desc", "string", "说明", ""),
    ]),
    ("global", "全局参数表", [
        ("id", "string", "参数名（如 rent_base）", "*"),
        ("value", "string", "值（统一存字符串，按 type 解析）", ""),
        ("type", "string", "int／float／string", ""),
        ("desc", "string", "说明", ""),
    ]),
    # 2026-12-10：**tag 的颜色**集中配在这张表（面板上 [标签] 用这个色，物品名不用色）
    ("tag_color", "标签颜色表", [
        ("id", "string", "标签名（与 item.tags／event.want_tags 里的值一致）", "*"),
        ("cn", "string", "中文名（面板上显示这个）", ""),
        ("color", "string", "#RRGGBB", ""),
        ("desc", "string", "说明", ""),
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
    # 2026-12-27：**立绘显示覆盖表**——个别立绘的缩放/偏移（按立绘资源名；缺行＝跟全局 ui_theme.portrait_*）
    ("npc_art_layout", "立绘显示覆盖表", [
        ("art", "string", "立绘资源名（与 npc.art / event.npc_art 同名，不带前缀）", "*"),
        ("zoom", "float", "在全局 ui_theme.portrait_zoom 上的倍率（1/空 = 不额外缩放）", ""),
        ("offset_x", "int", "水平偏移（px，1920×1080；正=右；叠加在全局 portrait_offset_x 上）", ""),
        ("offset_y", "int", "垂直偏移（px；正=下；叠加在全局 portrait_offset_y 上）", ""),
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

# (id, name, en_name, kind, tags, craft_id, level, size, inner_grid, slot_kinds, price_sell, price_buy, price_fake, quality_id, tell_ids, unlock, stack, art, desc)
# ⚠️ **item 表的真源是 `item.xlsx`**——它后来手加过 price_base／shape_holes／is_container／accept_kind 等列，生成器只保证"字段名对了"。
SEED_ITEM = [
    (30001, "醒神药水", "potion", "product", "medicine", 0, 2, "1x1", "", "floor,counter,display", 180, 160, 0, 33002, "", 0, 5, "", "柜台上的常备货；药剂商要的就是它这一类"),
    (30002, "旧匕首", "dagger", "tool", "weapon,tool", 0, 1, "1x2", "", "floor,counter,display", 80, 70, 0, 33001, "", 0, 1, "", "占 1×2 格，用来演示长条形状"),
    (30003, "长明灯", "lamp", "treasure", "magic,antique", 0, 3, "2x2", "", "floor,counter,display", 160, 140, 40, 33003, "31001", 0, 1, "", "宝物：会被点名的货"),
    (30004, "兽皮", "hide", "material", "", 0, 1, "2x1", "", "floor,counter,display", 80, 70, 0, 33001, "", 0, 3, "", ""),
    (30005, "银锭", "ingot", "material", "", 0, 2, "2x1", "", "floor,counter,display", 80, 70, 0, 33002, "", 0, 3, "", ""),
    (30006, "宝石", "gem", "treasure", "relic", 0, 4, "2x2", "", "floor,counter,display", 360, 320, 90, 33004, "31001", 0, 1, "", ""),
    (30007, "旅行背包", "backpack", "bag", "", 0, 1, "3x3", "3x3", "floor,display", 240, 240, 0, 33002, "", 0, 1, "", "容器：双击打开内网格"),
]

# (id, name, en_name, art, desc) —— **演员的身份就是名字与立绘**；"这次到访"的属性都在 `event` 上（03 篇）
# 本人 2026-12-10：`kind`／`sub_kind` **删掉**（没人读；等 NPC 篇真要用再加）
SEED_NPC = [
    (21001, "药剂商 · 米拉", "mira", "mira", "首日常客；买「药品」这一类"),
    (21002, "拾荒客", "scavenger", "", "散客；随机池里的那一位"),
]

# (id, trade_kind, source, name, priority, weight, cond_day_min, cond_day_max, cond_flag, fixed_days,
#  npc_id, item_ids, budget, want_tags, want_item_ids, want_kind, want_rate, leave_on_broke, cap,
#  dlg_arrive, dlg_dealt, dlg_broke, dlg_leave, desc)
# 本人 2026-12-10：`kind`（与 `source` 重复）与 `want_sub_kind`（细类并进 `item.tags`）**删掉**
SEED_EVENT = [
    (61001, "buy", "story", "米拉来补货", 90, 0, 1, 2, "", "", 21001, "30002,30003,30004,30001", 400, "medicine", "30003", "", 1.0, 0, 0,
     0, 0, 0, 0, "首日必出：买药品、点名长明灯；**一人带多件**"),
    (61002, "buy", "random", "散客买货", 0, 10, 2, 20, "", "", 21002, "", 260, "medicine", "", "material", 1.0, 0, 0,
     0, 0, 0, 0, "随机池：要「材料」这**一大类**（空手来）——演示 want_kind"),
    (61003, "sell", "random", "拾荒客卖兽皮", 0, 10, 2, 20, "", "", 21002, "30004", 260, "medicine,antique", "", 1.0, 0, 0,
     0, 0, 0, 0, "随机池：他带兽皮来卖；也想要「古物」——`antique` 现在是 tags（细类并进 tags）"),
    (61004, "gift", "story", "米拉送空瓶", 5, 0, 3, 20, "", "", 21001, "30014", 0, "", "", "", 1.0, 0, 0,
     0, 0, 0, 0, "赠送：流程在下一批接"),
]

# 店铺等级：**一行一个等级**（不是一天一行）。今天生效的＝`day_from ≤ 今天` 里最大的那行。
# 首日 4 位靠等级 1 的区间（3 位散客 ＋ 米拉必出），**不是特判**（本人 2026-12-10）
SEED_LEVEL = [
    (62001, 1, 1, 3, 3, 0, 0, "", "首日：米拉必出 ＋ 3 位散客 ＝ 4 位"),
    (62002, 2, 2, 1, 2, 1, 2, "", "第 2 天起：散客 1–2 ＋ 吸引客 1–2"),
    (62003, 3, 8, 3, 5, 3, 5, "", "第 8 天起：合计 6–10 位"),
    (62004, 4, 15, 4, 6, 6, 8, "", "第 15 天起：合计 10–14 位（期望 10–12，上限 15）"),
]

# tag 的颜色：面板上 [标签] 用这个颜色，**物品名不带色**（两种形状就分得开）
SEED_TAGCOLOR = [
    ("medicine", "药品", "#6FAE6F", "面板上显示成绿色的【药品】"),
    ("antique", "古物", "#C9A227", "宝物细类（原 sub_kind，现为 tag）"),
    ("relic", "遗物", "#B07A3B", ""),
    ("magic", "魔法", "#7E6BC4", ""),
    ("weapon", "武器", "#7A93A8", ""),
    ("armor", "护甲", "#9A8C7A", ""),
    ("tool", "工具", "#8C8C6C", ""),
]

# 全局参数：**房租＝常量＋初始＋递增比例**（本人 2026-12-10：不做逐天配）
SEED_GLOBAL = [
    ("run_days", "20", "int", "一局多少天"),
    ("rent_base", "200", "int", "**第 7 天第一次收租**的金额（起点，填表时给）"),
    ("rent_growth", "0.25", "float", "**每次收租在上一次基础上递增的比例**（第 14 天＝base×(1+growth)，第 21 天再乘）"),
    ("rent_period_days", "7", "int", "收租周期：每周的最后一天（周日）来收"),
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
         "event": SEED_EVENT, "level": SEED_LEVEL, "global": SEED_GLOBAL,
         "tag_color": SEED_TAGCOLOR,
         "ui_theme": THEME_ROWS, "ui_layout": LAYOUT_ROWS, "ui_text": TEXT_ROWS}

CATALOG_NOTES = {
    "item": "能放进格子里的都是物品；有形状、占多格、可旋转",
    "quality": "4 档品质的价值倍率（①基础价格那一层）",
    "npc": "演员的身份：名字、立绘——**形态／预算／期望都在 `event` 表**（03 篇）",
    "event": "一次到访的单位：谁演、形态、起步预算、期望与拒绝、带来的货、四段对话挂点（03 篇）",
    "level": "**店铺等级**：一行一个等级，给随机散客与吸引客的人数区间（原来是逐天配的 `day` 表，2026-12-10 换掉）",
    "global": "全局参数：一局天数、房租的起点／递增比例／收租周期",
    "tag_color": "**标签颜色**：面板上 [标签] 用这里的色与中文名（物品名不带色，两者一眼分得开）",
    "ui_theme": "界面主题：颜色／字号／底图名——**换正式美术资源就改这张表**",
    "ui_layout": "界面版式：每个区域的坐标与格子数——**改版先改这张表**",
    "ui_text": "界面文案：飘字与按钮原文——**改文案只改这张表**",
    "npc_art_layout": "个别立绘的缩放/偏移覆盖（按立绘资源名；缺行＝跟全局 ui_theme.portrait_*）",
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
    # 下方 TABLES 是早期种子定义，已落后于 12 月新增的表与列。
    # 用当前配表的模板快照先补齐缺失文件（以及可重建的目录），避免空目录重建出缺表/缺列的旧结构。
    restored = 0
    if os.path.isdir(TEMPLATE_DIR):
        for fn in sorted(os.listdir(TEMPLATE_DIR)):
            if not fn.lower().endswith(".xlsx"):
                continue
            src = os.path.join(TEMPLATE_DIR, fn)
            dst = os.path.join(TABLE_DIR, fn)
            if fn == "目录.xlsx" or not os.path.exists(dst):
                shutil.copy2(src, dst)
                restored += 1
    for name, cn, fields in TABLES:
        ensure_table_file(name, cn, fields)
    if not os.path.exists(CATALOG):
        ensure_catalog()
    print("完成：模板补齐 %d 个文件，当前 %d 张表 ＋ 1 个目录"
          % (restored, len([f for f in os.listdir(TABLE_DIR) if f.lower().endswith(".xlsx")]) - 1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
