# -*- coding: utf-8 -*-
"""12 篇／米拉常客线（2026-12-22）：落表脚本（可重复运行，按 id 覆盖）。

做五件事：
  1. event 表加三列：week_cap（自然周上限）／max_streak_days（最多连来几天）／no_repeat_kind（相邻两次不能同向）；
  2. npc 21001 米拉：is_regular=1 ＋ 专属入场 entrance；
  3. 61001 首日四段对话挂上；追加 61060（买药剂材料）／61061（卖药水）两条常客回访事件；
  4. dialogue 追加 17030–17040（米拉首日＋常客＋闲聊）；
  5. dialogue_line 追加 19040–19066（每行一句，带 speaker）。

改完表后跑：python Tools/export-tables.py
"""
import os
import sys
from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE_DIR = os.path.join(ROOT, "GameProj", "DataTables")
HEADER_ROWS = 5

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass


def headers_of(ws):
    return [str(ws.cell(2, c).value or "").strip() for c in range(1, ws.max_column + 1)]


def read_rows(ws, headers):
    rows = []
    for r in range(HEADER_ROWS + 1, ws.max_row + 1):
        vals = [ws.cell(r, c).value for c in range(1, len(headers) + 1)]
        if all(v is None or str(v).strip() == "" for v in vals):
            continue
        rows.append(dict(zip(headers, vals)))
    return rows


def ensure_col(ws, headers, name, cn, typ):
    if name in headers:
        return headers
    c = len(headers) + 1
    ws.cell(2, c, name)
    ws.cell(3, c, cn)
    ws.cell(4, c, typ)
    ws.cell(5, c, "c")
    ws.cell(2, c).font = Font(bold=True)
    ws.cell(2, c).fill = PatternFill("solid", fgColor="D9E1F2")
    ws.cell(3, c).font = Font(color="808080")
    ws.column_dimensions[ws.cell(1, c).column_letter].width = 24
    headers.append(name)
    return headers


def write_rows(ws, headers, rows):
    if ws.max_row > HEADER_ROWS:
        ws.delete_rows(HEADER_ROWS + 1, ws.max_row - HEADER_ROWS)
    for i, row in enumerate(rows, HEADER_ROWS + 1):
        for c, h in enumerate(headers, 1):
            v = row.get(h)
            ws.cell(i, c, "" if v is None else v)


def upsert(rows, new_rows, key="*id"):
    by = {}
    for i, r in enumerate(rows):
        if r.get(key) is not None:
            by[int(r[key])] = i
    for nr in new_rows:
        k = int(nr[key])
        if k in by:
            rows[by[k]].update(nr)
        else:
            rows.append(nr)
            by[k] = len(rows) - 1


def load(name):
    wb = load_workbook(os.path.join(TABLE_DIR, name + ".xlsx"))
    ws = wb[wb.sheetnames[0]]
    return wb, ws, headers_of(ws)


def save(wb, ws, headers, rows, name):
    write_rows(ws, headers, rows)
    wb.save(os.path.join(TABLE_DIR, name + ".xlsx"))
    print("  ✓ %s.xlsx：%d 列，%d 行" % (name, len(headers), len(rows)))


# ------------------------------------------------------------------ 内容

NEW_DIALOGUES = [
    {"*id": 17030, "npc_id": 21001, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·首日到来（61001 到来时播）：照顾新店生意、买药品并点名长明灯；台词 19040–19043"},
    {"*id": 17031, "npc_id": 21001, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·首日成交后（61001 每笔成交后）；台词 19044–19045"},
    {"*id": 17032, "npc_id": 21001, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·首日预算用完（61001 预算归零时替代成交后段）；台词 19046–19048"},
    {"*id": 17033, "npc_id": 21001, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·首日离开（61001 离开时）；台词 19049–19050"},
    {"*id": 17034, "npc_id": 21001, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·买药剂材料·到来（61060）；台词 19051–19053"},
    {"*id": 17035, "npc_id": 21001, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·买药剂材料·成交后（61060）；台词 19054–19055"},
    {"*id": 17036, "npc_id": 21001, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·买药剂材料·离开（61060）；台词 19056–19057"},
    {"*id": 17037, "npc_id": 21001, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·卖药水·到来（61061）：带自己做的中低级药水；台词 19058–19060"},
    {"*id": 17038, "npc_id": 21001, "kind": "trade", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·卖药水·成交后（61061）；台词 19061–19062"},
    {"*id": 17039, "npc_id": 21001, "kind": "story", "trigger_cond": "", "priority": 0, "weight": 0,
     "once": 0, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·卖药水·离开（61061）；台词 19063–19064"},
    {"*id": 17040, "npc_id": 21001, "kind": "chat", "trigger_cond": "", "priority": 0, "weight": 10,
     "once": 1, "next_dialogue_id": 0, "effect": "",
     "desc": "米拉·闲聊第一句：台上是米拉、点窗口区域开口时播；只说一次（once=1）；台词 19065–19066"},
]

NEW_LINES = [
    {"*id": 19040, "dialogue_id": 17030, "order": 1, "speaker": "narrator", "text": "隔壁药铺的米拉抱着药篮，在门口先探了探头，才走到柜台前。", "desc": "米拉·首日到来 第 1 句（旁白）"},
    {"*id": 19041, "dialogue_id": 17030, "order": 2, "speaker": "npc", "text": "「那个……老板，我听说你今天开张，就想着过来看看。你这里备了药品吗？」", "desc": "米拉·首日到来 第 2 句"},
    {"*id": 19042, "dialogue_id": 17030, "order": 3, "speaker": "npc", "text": "「我自己也是开药铺的，就在旁边。往后缺什么，我常来你这里补一点，行吗？」", "desc": "米拉·首日到来 第 3 句"},
    {"*id": 19043, "dialogue_id": 17030, "order": 4, "speaker": "npc", "text": "「对了，长明灯你这里也有吗？我铺子里那盏旧了，照着药柜总不够亮。」", "desc": "米拉·首日到来 第 4 句（点名长明灯）"},
    {"*id": 19044, "dialogue_id": 17031, "order": 1, "speaker": "narrator", "text": "她接过药，先低头看了看瓶口，才把钱数出来。", "desc": "米拉·首日成交后 第 1 句（旁白）"},
    {"*id": 19045, "dialogue_id": 17031, "order": 2, "speaker": "npc", "text": "「谢谢你，老板。我按市价给，你别少收……要是不够，我再补。」", "desc": "米拉·首日成交后 第 2 句"},
    {"*id": 19046, "dialogue_id": 17032, "order": 1, "speaker": "narrator", "text": "她把钱袋翻过来看了看，有点不好意思地停住手。", "desc": "米拉·首日预算用完 第 1 句（旁白）"},
    {"*id": 19047, "dialogue_id": 17032, "order": 2, "speaker": "npc", "text": "「啊……我是不是买太多了。你这里还要做生意，我不能再拿了。」", "desc": "米拉·首日预算用完 第 2 句"},
    {"*id": 19048, "dialogue_id": 17032, "order": 3, "speaker": "npc", "text": "「今天先不买了，你忙你的。改天我再来。」", "desc": "米拉·首日预算用完 第 3 句"},
    {"*id": 19049, "dialogue_id": 17033, "order": 1, "speaker": "npc", "text": "「那我先回去了，铺子里还炖着药呢。今天真的谢谢你，老板。」", "desc": "米拉·首日离开 第 1 句"},
    {"*id": 19050, "dialogue_id": 17033, "order": 2, "speaker": "narrator", "text": "她把药篮往怀里拢了拢，出门前还回身轻轻摆了摆手。", "desc": "米拉·首日离开 第 2 句（旁白）"},
    {"*id": 19051, "dialogue_id": 17034, "order": 1, "speaker": "narrator", "text": "米拉抱着药篮过来，先往柜台上的药材看了一眼。", "desc": "米拉·买药剂材料·到来 第 1 句（旁白）"},
    {"*id": 19052, "dialogue_id": 17034, "order": 2, "speaker": "npc", "text": "「老板，今天有能匀给我的药材吗？我那边有几味快用完了……要是你留着有用，就当我没问。」", "desc": "米拉·买药剂材料·到来 第 2 句"},
    {"*id": 19053, "dialogue_id": 17034, "order": 3, "speaker": "npc", "text": "「你按你的价来就好，我不讲价。」", "desc": "米拉·买药剂材料·到来 第 3 句"},
    {"*id": 19054, "dialogue_id": 17035, "order": 1, "speaker": "narrator", "text": "她把药材一样样收进药篮，仔细系好绳结。", "desc": "米拉·买药剂材料·成交后 第 1 句（旁白）"},
    {"*id": 19055, "dialogue_id": 17035, "order": 2, "speaker": "npc", "text": "「这些正好。钱你点一下，别少算了……谢谢你，老板。」", "desc": "米拉·买药剂材料·成交后 第 2 句"},
    {"*id": 19056, "dialogue_id": 17036, "order": 1, "speaker": "npc", "text": "「那我先回去了，铺子里还温着药。改天我再来看看。」", "desc": "米拉·买药剂材料·离开 第 1 句"},
    {"*id": 19057, "dialogue_id": 17036, "order": 2, "speaker": "narrator", "text": "她朝门口走了两步，又回头补了一句「麻烦你了」。", "desc": "米拉·买药剂材料·离开 第 2 句（旁白）"},
    {"*id": 19058, "dialogue_id": 17037, "order": 1, "speaker": "narrator", "text": "米拉把两只药瓶并排放在柜台上，手指还按在瓶塞上没松开。", "desc": "米拉·卖药水·到来 第 1 句（旁白）"},
    {"*id": 19059, "dialogue_id": 17037, "order": 2, "speaker": "npc", "text": "「那个……老板，我多做了一点清创药水和暖身药水。你这里要是用得上，就收下吧；要是嫌占地方，我拿回去就是。」", "desc": "米拉·卖药水·到来 第 2 句"},
    {"*id": 19060, "dialogue_id": 17037, "order": 3, "speaker": "npc", "text": "「都是我自己做的，药材也是正经来的，你放心。」", "desc": "米拉·卖药水·到来 第 3 句"},
    {"*id": 19061, "dialogue_id": 17038, "order": 1, "speaker": "narrator", "text": "她收回手，像是松了口气。", "desc": "米拉·卖药水·成交后 第 1 句（旁白）"},
    {"*id": 19062, "dialogue_id": 17038, "order": 2, "speaker": "npc", "text": "「谢谢你，老板。要是卖不动，你跟我说一声，我拿回去，不让你为难。」", "desc": "米拉·卖药水·成交后 第 2 句"},
    {"*id": 19063, "dialogue_id": 17039, "order": 1, "speaker": "npc", "text": "「那我先走了，不耽误你做生意。那个……下次我再来。」", "desc": "米拉·卖药水·离开 第 1 句"},
    {"*id": 19064, "dialogue_id": 17039, "order": 2, "speaker": "narrator", "text": "她走时把空药篮抱得很稳，脚步很轻。", "desc": "米拉·卖药水·离开 第 2 句（旁白）"},
    {"*id": 19065, "dialogue_id": 17040, "order": 1, "speaker": "npc", "text": "「老板，今天店里忙不忙？我看你一直没歇。」", "desc": "米拉·闲聊 第 1 句"},
    {"*id": 19066, "dialogue_id": 17040, "order": 2, "speaker": "npc", "text": "「我就在旁边，有事你喊我一声就行……当然，不方便就算了。」", "desc": "米拉·闲聊 第 2 句"},
]

NEW_EVENTS = [
    {"*id": 61001, "dialogue_arrive": 17030, "dialogue_dealt": 17031, "dialogue_broke": 17032,
     "dialogue_leave": 17033},
    {"*id": 61060, "trade_kind": "buy", "source": "story", "name": "米拉·来买药剂材料",
     "priority": 10, "weight": 100, "cond_day_min": 1, "cond_day_max": 0, "cond_flag": "",
     "fixed_days": "", "npc_id": 21001, "npc_art": "", "item_ids": "", "budget": 240,
     "want_tags": "", "want_item_ids": "30309,30310,30340,30342,30344,30033,30034,30035",
     "want_kind": "", "reject_tags": "", "reject_item_ids": "", "reject_kind": "",
     "want_rate": 1, "display_threshold": 0, "leave_on_broke": 0, "cap": 0,
     "dialogue_arrive": 17034, "dialogue_dealt": 17035, "dialogue_broke": 0, "dialogue_leave": 17036,
     "week_cap": 5, "max_streak_days": 2, "no_repeat_kind": 1,
     "desc": "米拉常客线·买药剂材料（回访池）：来买月见花／焰铃花等炼金药材；高权重 100；每周上限 5 次、最多连来 2 天、相邻两次不能同向（买卖交替）。"},
    {"*id": 61061, "trade_kind": "sell", "source": "story", "name": "米拉·来卖药水",
     "priority": 10, "weight": 100, "cond_day_min": 1, "cond_day_max": 0, "cond_flag": "",
     "fixed_days": "", "npc_id": 21001, "npc_art": "", "item_ids": "30320,30321", "budget": 160,
     "want_tags": "", "want_item_ids": "", "want_kind": "", "reject_tags": "", "reject_item_ids": "",
     "reject_kind": "", "want_rate": 1, "display_threshold": 0, "leave_on_broke": 0, "cap": 0,
     "dialogue_arrive": 17037, "dialogue_dealt": 17038, "dialogue_broke": 0, "dialogue_leave": 17039,
     "week_cap": 5, "max_streak_days": 2, "no_repeat_kind": 1,
     "desc": "米拉常客线·卖药水（回访池）：带自己做的中低级药水（清创药水／暖身药水）来卖；高权重 100；每周上限 5 次、最多连来 2 天、相邻两次不能同向（买卖交替）。"},
]

NPC_UPDATE = {
    "*id": 21001,
    "is_regular": 1,
    "entrance": "「那个……老板，我过来了，今天方便吗？」",
}


def main():
    # 1) event
    wb, ws, headers = load("event")
    headers = ensure_col(ws, headers, "week_cap", "同一 NPC 每自然周最多被抽中几次（0＝不限）", "int")
    headers = ensure_col(ws, headers, "max_streak_days", "同一 NPC 最多连续来几天（0＝不限）", "int")
    headers = ensure_col(ws, headers, "no_repeat_kind", "1＝同一 NPC 相邻两次到访 trade_kind 不能相同", "int")
    rows = read_rows(ws, headers)
    for r in rows:
        r.setdefault("week_cap", 0)
        r.setdefault("max_streak_days", 0)
        r.setdefault("no_repeat_kind", 0)
    upsert(rows, NEW_EVENTS)
    save(wb, ws, headers, rows, "event")

    # 2) npc
    wb, ws, headers = load("npc")
    rows = read_rows(ws, headers)
    upsert(rows, [NPC_UPDATE])
    save(wb, ws, headers, rows, "npc")

    # 3) dialogue
    wb, ws, headers = load("dialogue")
    rows = read_rows(ws, headers)
    for r in rows:
        r.setdefault("effect", "")
    upsert(rows, NEW_DIALOGUES)
    save(wb, ws, headers, rows, "dialogue")

    # 4) dialogue_line
    wb, ws, headers = load("dialogue_line")
    rows = read_rows(ws, headers)
    upsert(rows, NEW_LINES)
    save(wb, ws, headers, rows, "dialogue_line")

    print("完成。接下来跑：python Tools/export-tables.py")


if __name__ == "__main__":
    main()
