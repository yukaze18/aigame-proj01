# -*- coding: utf-8 -*-
"""把 11 篇（人物与好感度）第 0／1 阶段要用的表结构、字段与「鸦」线样例落到 xlsx。

做四件事（**可重复运行**，按 id 覆盖，不会重复追加）：
  1. npc 表加三列：story（来历）／is_regular（是否常客）／entrance（专属入场），并给 21005 鸦置 is_regular=1；
  2. dialogue 表加一列：effect（这段台词说完时执行的效果串）；追加鸦线对话 17010–17025；
  3. 新建三张表：dialogue_option（对话选项）／affection（好感度档位）／faction（派系）；
  4. global 表加一行：regular_max_per_day（常客回访池每天最多抽几位，默认 1）。

留给人的备注（本人 2026-12-22：效果串／条件串可以写，但要让本人可读）：
  · 每个新行的 `desc` 都写明了它什么时候出现、这两个串各自是什么意思；
  · 效果串／条件串的完整速查表在 `策划/功能文档/11-人物与好感度.md` 的《效果串与条件串（给人看的备注）》一节。

改完表后必须再跑 `python Tools/export-tables.py` 重新生成 JSON 与 C# 类。
"""
import os
import sys

from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

HEADER_ROWS = 5

# ------------------------------------------------------------------ 表头定义（字段, 中文说明, 类型）


def spec(fields):
    return fields


NPC_SPEC = spec([
    ("*id", "人物编号（号段 21）", "int"),
    ("name", "名字／身份", "string"),
    ("en_name", "英文名（资源与日志用）", "string"),
    ("art", "立绘／模型名（现在空 = 用占位立绘）", "string"),
    ("art_variants", "其他形象（声明清单，留空＝只有默认那张）", "array<string>"),
    ("desc", "说明", "string"),
    ("story", "来历（常客可读的一句身世；没有就留空）", "string"),
    ("is_regular", "是否常客：1＝会回来、进「常客回访池」（0／1）", "int"),
    ("entrance", "专属入场：常客上场时台词气泡里的一句（留空＝无）", "string"),
])

DIALOGUE_SPEC = spec([
    ("*id", "编号（号段 17）", "int"),
    ("npc_id", "谁说的（npc.id）", "int"),
    ("kind", "chat 闲聊 / story 剧情 / trade 买卖", "string"),
    ("trigger_cond", "出现条件串（写法见 11 篇《效果串与条件串》；留空＝无条件）", "string"),
    ("priority", "抽取优先级（越大越先）", "int"),
    ("weight", "权重", "int"),
    ("once", "是否只说一次（0/1）", "int"),
    ("next_dialogue_id", "说完跳到哪一段（0＝结束）", "int"),
    ("effect", "这段台词说完时执行的效果串（如 flag+next:21005:2；多个用 ; 分隔；留空＝无）", "string"),
    ("desc", "说明（给人看：这段什么时候播、效果是什么意思）", "string"),
])

DIALOGUE_LINE_SPEC = spec([
    ("*id", "台词编号（号段 19；一句一行）", "int"),
    ("dialogue_id", "属于哪段对话（dialogue.id）", "int"),
    ("order", "这段对话里的第几句（小的在前）", "int"),
    ("speaker", "本行说话人：npc（留空同此，指段头 npc_id）／player（主角）／narrator（旁白）", "string"),
    ("text", "这一句的正文（字符串；中文逗号随便写）", "string"),
    ("desc", "说明（给人看：这句是谁在什么时候说的）", "string"),
])

OPTION_SPEC = spec([
    ("*id", "编号（号段 18）", "int"),
    ("dialogue_id", "属于哪段对话（dialogue.id）", "int"),
    ("order", "选项顺序（小的在上）", "int"),
    ("text", "选项文本（玩家看到的按钮字）", "string"),
    ("cond", "出现条件串（写法见 11 篇；留空＝总出现）", "string"),
    ("effect", "选中时执行的效果串（多个用 ; 分隔；留空＝无）", "string"),
    ("result_event_id", "选完触发哪个事件（暂时留 0；以后接）", "int"),
    ("next_dialogue_id", "选完跳到哪段对话（0＝对话到此结束）", "int"),
    ("once", "是否只能选一次（0/1）", "int"),
    ("desc", "说明（给人看：选了这个会发生什么）", "string"),
])

AFFECTION_SPEC = spec([
    ("*id", "编号（号段 22）", "int"),
    ("npc_id", "哪个人物（npc.id）", "int"),
    ("level", "第几档（1 起）", "int"),
    ("need", "需要多少熟识度（达到即触发）", "int"),
    ("effect_type", "这一档给什么（现在只用 line：到了就说 text 这一句）", "string"),
    ("effect_params", "效果参数（现在留空）", "string"),
    ("story_event_id", "解锁的故事事件（暂时留 0；条件串直接写 aff(npc)>=N 也能解锁）", "int"),
    ("text", "到档后他说的一句（接在当次对话后面播，不弹任何数字）", "string"),
    ("desc", "说明（给人看：哪条线里的哪一档）", "string"),
])

FACTION_SPEC = spec([
    ("*id", "派系编号（号段 20）", "int"),
    ("name", "派系名", "string"),
    ("desc", "说明", "string"),
    ("ally_faction_ids", "同盟派系（faction.id，可多；留空＝无）", "array<int>"),
    ("hostile_faction_ids", "敌对派系（faction.id，可多；留空＝无）", "array<int>"),
])

TARGETS = {
    "npc": ("人物表", NPC_SPEC),
    "dialogue": ("对话表（骨架）", DIALOGUE_SPEC),
    "dialogue_line": ("对话台词表（一句一行）", DIALOGUE_LINE_SPEC),
    "dialogue_option": ("对话选项表", OPTION_SPEC),
    "affection": ("好感度档位表", AFFECTION_SPEC),
    "faction": ("派系表", FACTION_SPEC),
}


def open_or_new(name):
    path = os.path.join(TABLE_DIR, name + ".xlsx")
    if os.path.exists(path):
        wb = load_workbook(path)
        ws = wb[wb.sheetnames[0]]
        return wb, ws
    wb = Workbook()
    ws = wb.active
    ws.title = name
    return wb, ws


def field_of(header):
    s = str(header or "").strip()
    while s.startswith("*"):
        s = s[1:]
    return s


def read_rows(ws):
    headers = [field_of(ws.cell(2, c).value) for c in range(1, ws.max_column + 1)]
    rows = []
    for r in range(HEADER_ROWS + 1, ws.max_row + 1):
        vals = [ws.cell(r, c).value for c in range(1, ws.max_column + 1)]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        rows.append(dict(zip(headers, vals)))
    return rows


def rewrite(name, cn, fields, rows):
    """按目标表头整表重写（数据按字段名保留），保证列顺序与表头一致。"""
    path = os.path.join(TABLE_DIR, name + ".xlsx")
    wb = Workbook()
    ws = wb.active
    ws.title = name
    ws.cell(1, 1, "FileName: %s ｜ %s" % (name, cn))
    ws.cell(1, 1).font = Font(bold=True, color="FFFFFF")
    ws.cell(1, 1).fill = PatternFill("solid", fgColor="44546A")
    for c, (f, ccn, t) in enumerate(fields, 1):
        ws.cell(2, c, f if f.startswith("*") else f)
        ws.cell(3, c, ccn)
        ws.cell(4, c, t)
        ws.cell(5, c, "c")
        ws.cell(2, c).font = Font(bold=True)
        ws.cell(2, c).fill = PatternFill("solid", fgColor="D9E1F2")
        ws.cell(3, c).font = Font(color="808080")
        ws.column_dimensions[ws.cell(1, c).column_letter].width = 24
    names = [field_of(f) for f, _c, _t in fields]
    for r in range(HEADER_ROWS + 1, HEADER_ROWS + 1 + len(rows)):
        for c, fn in enumerate(names, 1):
            v = rows[r - HEADER_ROWS - 1].get(fn)
            ws.cell(r, c, "" if v is None else v)
    wb.save(path)
    print("  ✓ %s.xlsx：%d 列，%d 行" % (name, len(fields), len(rows)))


def upsert(rows, new_rows):
    by_id = {int(r["*id"] if "*id" in r else r["id"]): i for i, r in enumerate(rows) if r.get("id") is not None}
    for nr in new_rows:
        key = int(nr["id"])
        if key in by_id:
            rows[by_id[key]].update(nr)
        else:
            rows.append(nr)
            by_id[key] = len(rows) - 1


# ------------------------------------------------------------------ 内容：鸦线（第 1 阶段第一口）

NEW_EVENTS = [
    {
        "id": 61050, "trade_kind": "sell", "source": "story", "name": "鸦·第一次来（旧匕首）",
        "priority": 20, "weight": 0, "cond_day_min": 1, "cond_day_max": 0, "cond_flag": "",
        "fixed_days": "5", "npc_id": 21005, "npc_art": "", "item_ids": "30002", "budget": 180,
        "want_tags": "", "want_item_ids": "", "want_kind": "", "reject_tags": "", "reject_item_ids": "",
        "reject_kind": "", "want_rate": 1, "display_threshold": 0, "leave_on_broke": 0, "cap": 1,
        "dialogue_arrive": 17010, "dialogue_dealt": 17011, "dialogue_broke": 0, "dialogue_leave": 17013,
        "desc": "鸦线第 1 回（第 5 天固定）：她来卖一件旧匕首（30002）。离开时由 17013 置旗 `next:21005:2` ＝她下回还会来。",
    },
    {
        "id": 61051, "trade_kind": "buy", "source": "story", "name": "鸦·老样子（醒神药水）",
        "priority": 10, "weight": 10, "cond_day_min": 1, "cond_day_max": 0, "cond_flag": "next:21005:2",
        "fixed_days": "", "npc_id": 21005, "npc_art": "", "item_ids": "", "budget": 160,
        "want_tags": "", "want_item_ids": "30001", "want_kind": "", "reject_tags": "", "reject_item_ids": "",
        "reject_kind": "", "want_rate": 1, "display_threshold": 0, "leave_on_broke": 0, "cap": 0,
        "dialogue_arrive": 17012, "dialogue_dealt": 17017, "dialogue_broke": 0, "dialogue_leave": 17018,
        "desc": "鸦线第 2 回（回访池）：`cond_flag=next:21005:2`；只买「老样子」醒神药水（30001，开局背包里有）。卖出后 17017 → 17014 问她那句「这药，对旧伤有用吗」，并在 17014 说完时把本回旗换成 `next:21005:3`。",
    },
    {
        "id": 61052, "trade_kind": "sell", "source": "story", "name": "鸦·布包里的附魔石",
        "priority": 10, "weight": 10, "cond_day_min": 1, "cond_day_max": 0, "cond_flag": "next:21005:3",
        "fixed_days": "", "npc_id": 21005, "npc_art": "", "item_ids": "30009", "budget": 150,
        "want_tags": "", "want_item_ids": "", "want_kind": "", "reject_tags": "", "reject_item_ids": "",
        "reject_kind": "", "want_rate": 1, "display_threshold": 0, "leave_on_broke": 0, "cap": 1,
        "dialogue_arrive": 17020, "dialogue_dealt": 17021, "dialogue_broke": 0, "dialogue_leave": 17024,
        "desc": "鸦线第 3 回（回访池）：`cond_flag=next:21005:3`；带附魔石（30009）来卖。成交后 17021 按「上次问没问过旧伤」只出现一个选项：问过→18003→17022，没问过→18004→17023。整局只演一次（cap=1）。",
    },
]

NEW_DIALOGUES = [
    {"id": 17010, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 1 回·到来（61050 到来时播）；台词 19007–19008"},
    {"id": 17011, "npc_id": 21005, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 1 回·成交后（没效果，只是她的话）；台词 19009"},
    {"id": 17013, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "flag+next:21005:2",
     "desc": "鸦线第 1 回·离开时：置旗 next:21005:2 ＝ 下回她进常客回访池（61051 的条件）；台词 19010–19011"},
    {"id": 17012, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 2 回·到来（61051）：点明她要的就是 30001 醒神药水（「老样子」）；台词 19012–19013"},
    {"id": 17017, "npc_id": 21005, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 1, "next_dialogue_id": 17014, "effect": "aff:21005+1",
     "desc": "鸦线第 2 回·成交后：熟识度 +1；接着播 17014（她问旧伤）；台词 19014"},
    {"id": 17014, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 1, "next_dialogue_id": 0, "effect": "flag-next:21005:2;flag+next:21005:3",
     "desc": "鸦线第 2 回·问话：说完时撤掉本回旗 next:21005:2、置下一回旗 next:21005:3；后面接选项 18001（问下去）／18002（不多问）；台词 19015"},
    {"id": 17015, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 2 回·选「问下去」后的回答（18001 跳到这里）；台词 19016–19017"},
    {"id": 17016, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 2 回·选「不多问」后的回答（18002 跳到这里；该选项另给熟识度 +1）；台词 19018–19019"},
    {"id": 17018, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 2 回·没卖出就离开：本回旗不动，所以她下次还会来（还是「老样子」）；台词 19020–19021"},
    {"id": 17020, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 3 回·到来（61052）；台词 19022–19023"},
    {"id": 17021, "npc_id": 21005, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 1, "next_dialogue_id": 0, "effect": "aff:21005+1",
     "desc": "鸦线第 3 回·成交后：熟识度 +1；后面按 flag:yax_wound_asked 出选项 18003（问过）或 18004（没问过），两条都 +1 熟识度；台词 19024–19025"},
    {"id": 17022, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 3 回·问过旧伤的那一支（18003 跳到这里）；台词 19026–19027"},
    {"id": 17023, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 3 回·没问过的那一支（18004 跳到这里）；台词 19028–19029"},
    {"id": 17024, "npc_id": 21005, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦线第 3 回·离开时；台词 19030"},
    {"id": 17025, "npc_id": 21005, "kind": "chat", "trigger_cond": "", "priority": 0, "weight": 10,
     "once": 1, "next_dialogue_id": 0, "effect": "",
     "desc": "鸦·闲聊第一句：台上是鸦、点窗口区域开口时播；只说一次（once=1）；台词 19031–19032"},
]

# ★ 2026-12-22 本人定：**对话结构改成每行 1 个**（参考 T6 `task_dialog`：对话组 id ＋ 每行内 1 个 id）。
#   这里把同一段对话的每一句拆成 `dialogue_line.xlsx` 的一行：`id`（号段 19）／`dialogue_id`（组）／`order`／`text`。
#   台词正文是普通字符串——中文逗号、分号、感叹号随便写，不再靠 `|` 拼在一格里。
NEW_LINES = [
    # 旧三条卖家吸引客（17001–17003）
    {"id": 19001, "dialogue_id": 17001, "order": 1, "text": "你店里收 {attract} 吗？", "desc": "17001 第 1 句（材料招牌 61009 卖家吸引客）"},
    {"id": 19002, "dialogue_id": 17001, "order": 2, "text": "我带了 {items} 你看看。", "desc": "17001 第 2 句"},
    {"id": 19003, "dialogue_id": 17002, "order": 1, "text": "你店里收 {attract} 吗？", "desc": "17002 第 1 句（材料招牌·第二条 61012）"},
    {"id": 19004, "dialogue_id": 17002, "order": 2, "text": "我带了 {items} 你看看。", "desc": "17002 第 2 句"},
    {"id": 19005, "dialogue_id": 17003, "order": 1, "text": "你店里收 {attract} 吗？", "desc": "17003 第 1 句（魔法招牌 61010）"},
    {"id": 19006, "dialogue_id": 17003, "order": 2, "text": "我带了 {items} 你看看。", "desc": "17003 第 2 句"},
    # 鸦线
    {"id": 19007, "dialogue_id": 17010, "order": 1, "text": "她推门进来，先扫了一眼柜台。", "desc": "17010 第 1 句（鸦第 1 回到来）"},
    {"id": 19008, "dialogue_id": 17010, "order": 2, "text": "「收旧东西吗？」", "desc": "17010 第 2 句"},
    {"id": 19009, "dialogue_id": 17011, "order": 1, "text": "她点了一下头，没多话。", "desc": "17011 第 1 句（第 1 回成交后）"},
    {"id": 19010, "dialogue_id": 17013, "order": 1, "text": "「下次我还来。」", "desc": "17013 第 1 句（第 1 回离开）"},
    {"id": 19011, "dialogue_id": 17013, "order": 2, "text": "她拉低兜帽，推门走了。", "desc": "17013 第 2 句"},
    {"id": 19012, "dialogue_id": 17012, "order": 1, "text": "她把几枚硬币放在柜台上。", "desc": "17012 第 1 句（第 2 回到来）"},
    {"id": 19013, "dialogue_id": 17012, "order": 2, "text": "「老样子。醒神药水，一瓶。」", "desc": "17012 第 2 句（含中文逗号）"},
    {"id": 19014, "dialogue_id": 17017, "order": 1, "text": "她数出钱，把药瓶推近自己。", "desc": "17017 第 1 句（第 2 回成交后）"},
    {"id": 19015, "dialogue_id": 17014, "order": 1, "text": "「这药，对旧伤有用吗？」", "desc": "17014 第 1 句（问话；后面接 18001／18002）"},
    {"id": 19016, "dialogue_id": 17015, "order": 1, "text": "「……旧伤。」她把袖子往下拉了拉。", "desc": "17015 第 1 句（问下去之后）"},
    {"id": 19017, "dialogue_id": 17015, "order": 2, "text": "「老东西了，不碍事。」", "desc": "17015 第 2 句"},
    {"id": 19018, "dialogue_id": 17016, "order": 1, "text": "她接过药，点了下头。", "desc": "17016 第 1 句（不多问之后）"},
    {"id": 19019, "dialogue_id": 17016, "order": 2, "text": "「……谢了。」声音很轻，像是没打算让你听见。", "desc": "17016 第 2 句"},
    {"id": 19020, "dialogue_id": 17018, "order": 1, "text": "她把硬币一枚一枚收回去。", "desc": "17018 第 1 句（没卖出就离开）"},
    {"id": 19021, "dialogue_id": 17018, "order": 2, "text": "「……等你有了再说。」", "desc": "17018 第 2 句"},
    {"id": 19022, "dialogue_id": 17020, "order": 1, "text": "她把一个布包放在柜台上。", "desc": "17020 第 1 句（第 3 回到来）"},
    {"id": 19023, "dialogue_id": 17020, "order": 2, "text": "「你看看这个。……不是偷的。」", "desc": "17020 第 2 句"},
    {"id": 19024, "dialogue_id": 17021, "order": 1, "text": "她收下钱，却没走。", "desc": "17021 第 1 句（第 3 回成交后）"},
    {"id": 19025, "dialogue_id": 17021, "order": 2, "text": "「你这里，比别处清净。」", "desc": "17021 第 2 句"},
    {"id": 19026, "dialogue_id": 17022, "order": 1, "text": "「伤在左肩。……很多年了。」", "desc": "17022 第 1 句（问过旧伤那一支）"},
    {"id": 19027, "dialogue_id": 17022, "order": 2, "text": "她说完就闭上嘴，像是后悔讲了这一句。", "desc": "17022 第 2 句"},
    {"id": 19028, "dialogue_id": 17023, "order": 1, "text": "「现在不想。」她顿了顿。", "desc": "17023 第 1 句（没问过那一支）"},
    {"id": 19029, "dialogue_id": 17023, "order": 2, "text": "「……以后也许。」", "desc": "17023 第 2 句"},
    {"id": 19030, "dialogue_id": 17024, "order": 1, "text": "「走了。」她掀起兜帽，没再回头。", "desc": "17024 第 1 句（第 3 回离开）"},
    {"id": 19031, "dialogue_id": 17025, "order": 1, "text": "「今天货不多。」", "desc": "17025 第 1 句（鸦闲聊）"},
    {"id": 19032, "dialogue_id": 17025, "order": 2, "text": "「……你也挺忙的。」", "desc": "17025 第 2 句"},
]

# 12 篇《台词与说话人规则》（2026-12-22）：行级说话人。
# 鸦线里没有「」起头的叙述行标旁白，其余默认段头人物。
NARRATION_LINE_IDS = {19007, 19009, 19011, 19012, 19014, 19018, 19020, 19022, 19024, 19027}
for _ln in NEW_LINES:
    _ln.setdefault("speaker", "narrator" if _ln["id"] in NARRATION_LINE_IDS else "npc")

NEW_OPTIONS = [
    {"id": 18001, "dialogue_id": 17014, "order": 1, "text": "问下去：伤在哪儿？", "cond": "",
     "effect": "flag+yax_wound_asked", "result_event_id": 0, "next_dialogue_id": 17015, "once": 1,
     "desc": "鸦线第 2 回：选它＝把「问过旧伤」记下来（置旗 yax_wound_asked），跳 17015；第 3 回的选项 18003 就是靠这个旗子出现。不给熟识度。"},
    {"id": 18002, "dialogue_id": 17014, "order": 2, "text": "不多问，只把药推过去。", "cond": "",
     "effect": "aff:21005+1", "result_event_id": 0, "next_dialogue_id": 17016, "once": 1,
     "desc": "鸦线第 2 回：选它＝不问（不给 yax_wound_asked），但熟识度 +1——鸦更愿意和不多问的人待着。跳 17016。"},
    {"id": 18003, "dialogue_id": 17021, "order": 1, "text": "「你的旧伤，后来还疼吗？」",
     "cond": "flag:yax_wound_asked", "effect": "aff:21005+1", "result_event_id": 0,
     "next_dialogue_id": 17022, "once": 1,
     "desc": "鸦线第 3 回：只在第 2 回问过旧伤时出现（条件 flag:yax_wound_asked）；熟识度 +1，跳 17022。"},
    {"id": 18004, "dialogue_id": 17021, "order": 2, "text": "「上次我没多问。现在你想说吗？」",
     "cond": "!flag:yax_wound_asked", "effect": "aff:21005+1", "result_event_id": 0,
     "next_dialogue_id": 17023, "once": 1,
     "desc": "鸦线第 3 回：只在第 2 回没问过时出现（条件 !flag:yax_wound_asked）；熟识度 +1，跳 17023。"},
]

NEW_AFFECTIONS = [
    {"id": 22001, "npc_id": 21005, "level": 1, "need": 1, "effect_type": "line", "effect_params": "",
     "story_event_id": 0, "text": "她今天没急着走，在柜台边多站了一会儿。",
     "desc": "鸦·第 1 档（熟识度 ≥1）：卖给她「老样子」那瓶药之后，这句会接在当次对话后面播。"},
    {"id": 22002, "npc_id": 21005, "level": 2, "need": 2, "effect_type": "line", "effect_params": "",
     "story_event_id": 0,
     "text": "她把兜帽往后拨了拨，第一次正眼看你。「……你这里，比别处安稳。」",
     "desc": "鸦·第 2 档（熟识度 ≥2）：卖药那次（+1）＋ 问话那次的两条路（各自 +1）＝ 2；到档后这句接在当次对话后面播。"},
    {"id": 22003, "npc_id": 21005, "level": 3, "need": 4, "effect_type": "line", "effect_params": "",
     "story_event_id": 0, "text": "她靠在柜台边，没像从前那样急着走。你大概算她半个自己人了。",
     "desc": "鸦·第 3 档（熟识度 ≥4）：前三回里累计能到 4；暂未挂新故事，先当态度句。"},
]

NEW_FACTIONS = [
    {"id": 20001, "name": "教廷", "desc": "审判者的白与铁；执法机构，查非人者与违禁品（视觉语言见《势力设计准则》§一）",
     "ally_faction_ids": "", "hostile_faction_ids": ""},
    {"id": 20002, "name": "商会", "desc": "松散行会的记账人；每周上门收管理费（视觉语言见《势力设计准则》§二）",
     "ally_faction_ids": "", "hostile_faction_ids": ""},
    {"id": 20003, "name": "贵族／宫廷", "desc": "金与圆的主场；伊莎贝拉是它在店里的第一张脸（视觉语言见《势力设计准则》§五）",
     "ally_faction_ids": "", "hostile_faction_ids": ""},
]

NPC_PATCH = {
    21005: {
        "story": "深蓝短发的女盗贼；话少、只谈价钱。来历不肯多说。",
        "is_regular": 1,
        "entrance": "风铃只响了一声。鸦进门后先扫过台面，才走到柜台前。",
    },
}

GLOBAL_ROW = {
    "id": "regular_max_per_day", "value": "1", "type": "int",
    "desc": "**常客回访池每天最多抽几位**（03 篇《抽取规则》⑤：source=story 且 npc.is_regular=1、有回访旗的子事件）。0＝关闭回访池；默认 1。",
}


def main():
    # 1) npc：加 story / is_regular / entrance
    wb, ws = open_or_new("npc")
    rows = read_rows(ws)
    for r in rows:
        if int(r.get("id") or 0) in NPC_PATCH:
            r.update(NPC_PATCH[int(r["id"])])
        else:
            r.setdefault("story", "")
            r.setdefault("is_regular", 0)
            r.setdefault("entrance", "")
    try:
        rewrite("npc", TARGETS["npc"][0], TARGETS["npc"][1], rows)
    except PermissionError:
        print("  ! npc.xlsx 被占用了（多半是 Excel 开着）——先关掉再跑；本次跳过 npc")

    # 2) dialogue：段头（不再有 lines 列）＋ dialogue_line：每行 1 句台词
    wb, ws = open_or_new("dialogue")
    rows = read_rows(ws)
    for r in rows:
        r.setdefault("effect", "")
        r.pop("lines", None)          # ★ 2026-12-22：台词挪去 dialogue_line，每行 1 句
    upsert(rows, NEW_DIALOGUES)
    rewrite("dialogue", TARGETS["dialogue"][0], TARGETS["dialogue"][1], rows)
    _wb, _ws = open_or_new("dialogue_line")
    line_rows = read_rows(_ws) if os.path.exists(os.path.join(TABLE_DIR, "dialogue_line.xlsx")) else []
    upsert(line_rows, NEW_LINES)
    rewrite("dialogue_line", TARGETS["dialogue_line"][0], TARGETS["dialogue_line"][1], line_rows)

    # 3) event：追加鸦线事件（列沿用原表）
    wb, ws = open_or_new("event")
    old_headers = [field_of(ws.cell(2, c).value) for c in range(1, ws.max_column + 1)]
    rows = read_rows(ws)
    upsert(rows, NEW_EVENTS)
    # 用原表头顺序重写（event 本次不加列，只加行）
    ws.delete_rows(HEADER_ROWS + 1, ws.max_row - HEADER_ROWS + 1)
    for i, r in enumerate(rows):
        for c, h in enumerate(old_headers, 1):
            v = r.get(h)
            ws.cell(HEADER_ROWS + 1 + i, c, "" if v is None else v)
    wb.save(os.path.join(TABLE_DIR, "event.xlsx"))
    print("  ✓ event.xlsx：%d 行（新增 %d 行鸦线事件）" % (len(rows), len(NEW_EVENTS)))

    # 4) 新表：dialogue_option / affection / faction
    for name, new_rows in (("dialogue_option", NEW_OPTIONS), ("affection", NEW_AFFECTIONS), ("faction", NEW_FACTIONS)):
        _wb, _ws = open_or_new(name)
        existing = read_rows(_ws) if os.path.exists(os.path.join(TABLE_DIR, name + ".xlsx")) else []
        upsert(existing, new_rows)
        rewrite(name, TARGETS[name][0], TARGETS[name][1], existing)

    # 5) global：加回访池配额
    wb, ws = open_or_new("global")
    headers = [field_of(ws.cell(2, c).value) for c in range(1, ws.max_column + 1)]
    rows = read_rows(ws)
    if not any(r.get("id") == GLOBAL_ROW["id"] for r in rows):
        rows.append(GLOBAL_ROW)
    else:
        for r in rows:
            if r.get("id") == GLOBAL_ROW["id"]:
                r.update(GLOBAL_ROW)
    ws.delete_rows(HEADER_ROWS + 1, ws.max_row - HEADER_ROWS + 1)
    for i, r in enumerate(rows):
        for c, h in enumerate(headers, 1):
            v = r.get(h)
            ws.cell(HEADER_ROWS + 1 + i, c, "" if v is None else v)
    wb.save(os.path.join(TABLE_DIR, "global.xlsx"))
    print("  ✓ global.xlsx：%d 行（含 regular_max_per_day）" % len(rows))

    print("完成。接下来跑：python Tools/export-tables.py")


if __name__ == "__main__":
    main()
