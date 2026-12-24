# -*- coding: utf-8 -*-
"""2026-12-23 落地 16 篇第二版《派系与声望》表侧（方案 B）。

- `faction` 补 20005 卫兵／市政
- `global` 补 excess_to_fame / faction_ally_min / faction_watch_max
- `npc` 加 faction_effects（json）列；补 33 名势力成员（21018–21050）并给现有人物填势力归属
- 新建 `faction_tier`（号段 24，四势力 × 16 节点；价格节点按方向多行）
- 为节点效果补最小可测内容：事件 61062–61093、对话 17041–17084、台词 19067+、选项 18005–18006
- 补 4 件信物 + 1 件声望试作符（30501–30505）与 reputation 试作效果（31027）

幂等：重复运行结果一致。运行后必须再跑 python Tools/export-tables.py。
"""
import json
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


def ensure_column(ws, field, cn, typ, mark):
    hdr = headers(ws)
    if field in hdr:
        return
    col = ws.max_column + 1
    ws.cell(2, col).value = field
    ws.cell(3, col).value = cn
    ws.cell(4, col).value = typ
    ws.cell(5, col).value = mark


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


def main():
    # ---------- faction / global ----------
    wb, ws = open_sheet("faction")
    set_rows(ws, [
        {"*id": 20004, "name": "街头", "desc": "街面与后巷，穷人的眼睛；声望看“这家店给不给穷人留一口”。",
         "ally_faction_ids": "", "hostile_faction_ids": ""},
        {"*id": 20005, "name": "卫兵／市政", "desc": "巡街、治安、查赃物与市政登记；关系温度见 16 篇。",
         "ally_faction_ids": "", "hostile_faction_ids": ""},
    ], "*id")
    wb.save(os.path.join(DT, "faction.xlsx"))

    wb, ws = open_sheet("global")
    set_rows(ws, [
        {"*id": "excess_to_fame", "value": "0.1", "type": "float", "desc": "卖出超预算金额 → 势力声望的换算比（16 篇；保留小数不取整）"},
        {"*id": "faction_ally_min", "value": "50", "type": "float", "desc": "势力声望“自己人”档下限（16 篇）"},
        {"*id": "faction_watch_max", "value": "-50", "type": "float", "desc": "势力声望“盯着你”档上限（16 篇）"},
    ], "*id")
    wb.save(os.path.join(DT, "global.xlsx"))

    # ---------- npc ----------
    wb, ws = open_sheet("npc")
    ensure_column(ws, "faction_effects", "势力声望影响：{faction_id,delta} 的 JSON 数组（delta 可为小数）", "json", "c")
    existing_effects = {
        21002: [{"faction_id": 20004, "delta": 1}],
        21006: [{"faction_id": 20002, "delta": 1}],
        21007: [{"faction_id": 20001, "delta": 1}],
        21010: [{"faction_id": 20002, "delta": 1}],
        21011: [{"faction_id": 20002, "delta": 1}],
        21013: [{"faction_id": 20003, "delta": 1}],
    }
    hdr = headers(ws)
    id_col = hdr.index("*id") + 1
    for r in range(6, ws.max_row + 1):
        nid = ws.cell(r, id_col).value
        if nid is None:
            continue
        ws.cell(r, hdr.index("faction_effects") + 1).value = json.dumps(
            existing_effects.get(int(nid), []), ensure_ascii=False, separators=(",", ":"))
    new_npcs = [
        (21018, "戴全盔的审判官", "tribunal_inquisitor", "教廷审判官；全盔，话少，按令状办事。", "教廷里负责重案的审判官。", 20001),
        (21019, "年轻的教廷书记", "tribunal_clerk", "教廷书记；抱名录，记名字。", "教廷里抄录名录的年轻书记。", 20001),
        (21020, "街区的告解修士", "tribunal_confessor", "教廷修士；不带圣徽，常蹲街角，话里有话。", "负责街区告解的修士。", 20001),
        (21021, "教廷见习骑士", "tribunal_squire", "教廷见习骑士；照条例传令，腰杆直。", "教廷里跑腿传令的见习骑士。", 20001),
        (21022, "商会的会首", "guild_head", "商会会首；一年露面一两次，只谈大账。", "商会里真正说了算的人。", 20002),
        (21023, "跑街的信童", "guild_messenger", "商会信童；送信、传话、顺路买杂货。", "商会里跑街送信的孩子。", 20002),
        (21024, "验货的女人", "guild_inspector", "商会验货人；翻货单一刻不松手。", "商会里专验货单与成色的女人。", 20002),
        (21025, "老账房", "guild_bookkeeper", "商会老账房；算盘慢，账记得死。", "商会的旧账房。", 20002),
        (21026, "伊莎贝拉家的老管家", "noble_butler", "贵族管家；礼数周全，替小姐传话。", "伊莎贝拉家的老管家。", 20003),
        (21027, "伊莎贝拉的弟弟", "noble_brother", "贵族少爷；爱瞧稀奇旧物。", "伊莎贝拉的弟弟。", 20003),
        (21028, "宫廷来的侍从", "court_attendant", "宫廷侍从；抱单子，卡字眼。", "宫廷派来办事的侍从。", 20003),
        (21029, "巡街卫兵", "guard_patrol", "卫兵；沿街巡逻，例行查问。", "这条街的巡街卫兵。", 20005),
        (21030, "查赃物的治安队长", "guard_captain", "治安队长；问来历，一件一件。", "卫兵队里查赃物的队长。", 20005),
        (21031, "市政厅的记录员", "municipal_clerk", "市政记录员；贴告示、登记门牌。", "市政厅负责记录与告示的人。", 20005),
        (21032, "扫街的差役", "street_sweeper", "市政差役；扫街，顺便听闲话。", "市政厅扫街的差役。", 20005),
        (21033, "刚进城的少女", "nonhuman_girl", "非人者；刚进城，话少，躲着盘查。", "从城外来的非人者少女。", 0),
        (21034, "收尸人", "corpse_collector", "非人者；收尸为生，只说自己捡的。", "巷尾的收尸人。", 0),
        (21035, "旧都来的信使", "old_capital_messenger", "非人者；带旧都的信，等一个不认识的名字。", "从旧都来的信使。", 0),
        (21036, "不摘帽的客人", "hatted_guest", "非人者；从不摘帽，也不看镜子。", "不摘帽的客人。", 0),
        (21037, "巷口的小混混", "street_thug_corner", "街头；收看路钱，嘴上不饶。", "巷口的小混混。", 20004),
        (21038, "看场子的大个子", "street_bouncer", "街头；看场子，话少。", "看场子的大个子。", 20004),
        (21039, "跑腿的小个子", "street_runner", "街头；跑腿传话。", "跑腿的小个子。", 20004),
        (21040, "街面上的小头目", "street_boss", "街头；街面上的小头目，只问一句。", "街面上的小头目。", 20004),
        (21041, "捡剩饭的兄妹", "street_orphan_siblings", "街头；捡剩饭的兄妹，会把好东西先拿来店里。", "捡剩饭的兄妹。", 20004),
        (21042, "扒手学徒", "street_pickpocket", "街头；扒手学徒，手艺还没到。", "扒手学徒。", 20004),
        (21043, "跑腿的孩子", "street_kid_runner", "街头；跑腿的孩子，嘴快。", "跑腿的孩子。", 20004),
        (21044, "断腿的乞丐", "street_beggar_legless", "街头；断腿的乞丐，消息压在碗底。", "断腿的乞丐。", 20004),
        (21045, "醉醺醺的乞丐", "street_beggar_drunk", "街头；醉醺醺的乞丐，醉话里有真消息。", "醉醺醺的乞丐。", 20004),
        (21046, "抱着孩子的乞妇", "street_beggar_mother", "街头；抱着孩子来求药。", "抱着孩子的乞妇。", 20004),
        (21047, "手艺潮的小偷", "street_clumsy_thief", "街头；手艺潮的小偷，最怕卫兵。", "手艺潮的小偷。", 20004),
        (21048, "夜里的女扒手", "street_night_thief", "街头；夜里的女扒手，只谈价钱。", "夜里的女扒手。", 20004),
        (21049, "收旧货的中间人", "street_secondhand_dealer", "街头；收旧货的中间人，半公开、不入账。", "收旧货的中间人。", 20004),
        (21050, "街口的修鞋匠", "street_cobbler", "街头；修鞋匠，认得货，也认得人。", "街口的修鞋匠。", 20004),
    ]
    rows = []
    for nid, name, en, desc, story, fid in new_npcs:
        rows.append({
            "*id": nid, "name": name, "en_name": en, "art": en, "art_variants": "",
            "desc": desc, "story": story, "is_regular": 0, "entrance": "",
            "faction_effects": json.dumps(
                [{"faction_id": fid, "delta": 1}] if fid else [], ensure_ascii=False, separators=(",", ":")),
        })
    set_rows(ws, rows, "*id")
    wb.save(os.path.join(DT, "npc.xlsx"))

    # ---------- items / item_effect ----------
    wb, ws = open_sheet("item")
    item_rows = [
        (30501, "临时赦令", "tribunal_amnesty", "treasure", "relic", "教廷给的一次性信物：可抵一次盘查。"),
        (30502, "会首的招牌", "guild_sign", "treasure", "relic", "商会会首给的铜牌：进货走会里的路。"),
        (30503, "宫廷请柬", "court_invitation", "treasure", "relic", "贵族／宫廷的请柬：上流圈子的入场信物。"),
        (30504, "巡街牌", "guard_patrol_badge", "treasure", "relic", "治安队给的巡街牌：卫兵少问两句。"),
        (30505, "势力声望试作符", "faction_rep_token", "material", "", "TO DO：最小可测物品；使用后教廷势力声望 +5（16 篇 item_effect.reputation）。"),
    ]
    irows = []
    for iid, name, en, kind, tags, desc in item_rows:
        irows.append({
            "*id": iid, "name": name, "en_name": en, "kind": kind, "tags": tags,
            "craft_id": 0, "level": 1, "size": "1x1", "inner_grid": "", "slot_kinds": "floor,counter,display",
            "price_sell": 0, "price_buy": 0, "price_fake": 0, "quality_id": 33001, "tell_ids": "",
            "unlock_proficiency_id": 0, "stack": 0, "art": "", "desc": desc, "price_base": 0,
            "shape_holes": "", "container_kind": "", "accept_kind": "", "charge_max": 0,
            "*is_container": 0, "*reject_kind": "", "liquid_ml": 0, "input_area": "", "output_area": "",
            "rune_area": "", "energy_kinds": "", "work_per_night": 0, "liquid_capacity": 0, "kind_cn": "",
        })
    set_rows(ws, irows, "*id")
    wb.save(os.path.join(DT, "item.xlsx"))

    wb, ws = open_sheet("item_effect")
    set_rows(ws, [{
        "*id": 31027, "item_id": 30505, "use_kind": "use", "target_kind": "",
        "effect_type": "reputation", "effect_params": "faction_id=20001;value=5",
        "cond_kind": "faction_min", "cond_subject": "20001", "cond_value": 0,
        "desc": "16 篇最小可测：使用后教廷势力声望 +5；cond_kind=faction_min 要求教廷声望 ≥ 0。",
    }], "*id")
    wb.save(os.path.join(DT, "item_effect.xlsx"))

    # ---------- 节点内容 ----------
    # 节点： (threshold, kind, name, desc, spec)
    # spec: price -> {"prices":[(side,rate)]}
    #       dialogue -> {"npc":id,"text":...}
    #       option -> {"npc":id,"text":...,"option":...}
    #       event -> {"npc":id,"trade":"notice"/"gift","item":id,"text":...}
    F = [
        (20001, "教廷", [
            (25, "option", "修士的问话", "告解修士问话时新增选项「店里都是老实客人」", {"npc": 21007, "text": "席恩打量着柜台：「最近，店里都是老实客人？」", "option": "店里都是老实客人"}),
            (50, "event", "席恩的提醒", "查店前先透风", {"npc": 21007, "trade": "notice", "text": "席恩压低声音：「明早有人来查。今天当没看见，台面自己收干净。」"}),
            (75, "price", "自己人价", "教廷来客卖出报价 +5%", {"prices": [("sell", 0.05)]}),
            (100, "event", "临时赦令", "教廷代表上门，给一次信物", {"npc": 21018, "trade": "gift", "item": 30501, "text": "审判官放下一张赦令：「一次。下次照章。」"}),
            (125, "dialogue", "别收旧货", "席恩闲聊新增「最近别收来路太旧的货」", {"npc": 21007, "text": "席恩：「最近别收来路太旧的货。」"}),
            (150, "event", "教廷的委托", "辨认圣物／非人者线委托", {"npc": 21007, "trade": "notice", "text": "席恩：「有件旧圣物要认。你比教会的人眼尖。」"}),
            (175, "price", "更深的自家人价", "教廷来客卖出报价再 +5%", {"prices": [("sell", 0.05)]}),
            (200, "event", "大审判官的默许", "稀有委托／高价值信物", {"npc": 21018, "trade": "notice", "text": "审判官：「你的事，上头知道了。有些货，教会不问。」"}),
            (-25, "dialogue", "话少了", "修士问话变直接；席恩不再寒暄", {"npc": 21007, "text": "席恩：「例行。有就答，没有就忙你的。」"}),
            (-50, "event", "带令状查店", "席恩进门清柜面", {"npc": 21007, "trade": "notice", "text": "席恩展开令状：「例行查看。柜面上的，一件件来。」"}),
            (-75, "price", "压价", "教廷来客卖出报价 −5%", {"prices": [("sell", -0.05)]}),
            (-100, "event", "审判官亲自到", "搜柜／点名", {"npc": 21018, "trade": "notice", "text": "审判官清着柜面：「有人报你收了不该收的东西。」"}),
            (-125, "price", "更深的压价", "教廷来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-150, "event", "名录上的名字", "名字被记上，频繁查问", {"npc": 21019, "trade": "notice", "text": "书记翻着名录：「你的名字在这一页。」"}),
            (-175, "price", "更深的压价", "教廷来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-200, "event", "长期盯梢", "每次到访先盘问（不结束游戏）", {"npc": 21007, "trade": "notice", "text": "席恩：「以后每回来，我先看柜面。」"}),
        ]),
        (20002, "商会", [
            (25, "option", "宽两天？", "莉可送账本时新增选项「这周能不能宽两天？」", {"npc": 21006, "text": "干事把账册放下：「这周，账怎么样？」", "option": "这周能不能宽两天？"}),
            (50, "event", "莉可的提醒", "缴费日前提醒／漏一句内情", {"npc": 21010, "trade": "notice", "text": "莉可小声：「这周缴费日前，账上先留够。」"}),
            (75, "price", "合作价", "商会来客卖出 +5%、买入 −5%", {"prices": [("sell", 0.05), ("buy", -0.05)]}),
            (100, "event", "会首愿意见一面", "大客户／进货渠道", {"npc": 21022, "trade": "notice", "text": "会首：「你这家店，账做得干净。坐下谈一笔。」"}),
            (125, "dialogue", "账目消息", "奥兰带来账目消息", {"npc": 21011, "text": "奥兰：「会里最近在核一笔旧账。别问是谁的。」"}),
            (150, "event", "商会的契书", "长期供货／委托", {"npc": 21006, "trade": "notice", "text": "干事：「会里愿意给你一份长期契书。」"}),
            (175, "price", "更深的合作价", "商会来客卖出再 +5%、买入再 −5%", {"prices": [("sell", 0.05), ("buy", -0.05)]}),
            (200, "event", "会首的招牌", "挂名／稀有货渠道（信物）", {"npc": 21022, "trade": "gift", "item": 30502, "text": "会首放下一面小铜牌：「挂这个，进货走会里的路。」"}),
            (-25, "dialogue", "话少了", "干事收账话变少；通融被拒", {"npc": 21006, "text": "干事：「账在哪？这笔怎么说？」"}),
            (-50, "event", "催账", "换人／账册摊开", {"npc": 21006, "trade": "notice", "text": "干事摊开账册：「这周的对账单，一笔一笔念。」"}),
            (-75, "price", "压价", "商会来客卖出 −5%、买入 +5%", {"prices": [("sell", -0.05), ("buy", 0.05)]}),
            (-100, "event", "验货的女人", "查「货单不符」", {"npc": 21024, "trade": "notice", "text": "验货的女人翻着货单：「这批货，单子对不上。」"}),
            (-125, "price", "更深的压价", "商会来客卖出再 −5%、买入再 +5%", {"prices": [("sell", -0.05), ("buy", 0.05)]}),
            (-150, "event", "奥兰对账", "翻账本到底", {"npc": 21011, "trade": "notice", "text": "奥兰：「会里让我把账本翻到底。」"}),
            (-175, "price", "更深的压价", "商会来客卖出再 −5%、买入再 +5%", {"prices": [("sell", -0.05), ("buy", 0.05)]}),
            (-200, "event", "会首上报", "断供／封杀", {"npc": 21022, "trade": "notice", "text": "会首：「会里不再给你供货了。」"}),
        ]),
        (20003, "贵族／宫廷", [
            (25, "dialogue", "多留一会儿", "伊莎贝拉多留一会儿、多聊一句", {"npc": 21013, "text": "伊莎贝拉：「你这店里的旧东西……我多看一会儿。」"}),
            (50, "event", "管家带帖", "介绍客源／新买家", {"npc": 21026, "trade": "notice", "text": "管家递帖：「小姐说，有几位客人想来看看。」"}),
            (75, "price", "贵族价", "贵族来客卖出报价 +5%", {"prices": [("sell", 0.05)]}),
            (100, "event", "宫廷礼单", "专属订单／大客户", {"npc": 21013, "trade": "notice", "text": "伊莎贝拉递来礼单：「这是宫里要的几样东西。」"}),
            (125, "dialogue", "小姐很中意", "管家结账多提一句／新选项", {"npc": 21026, "text": "管家：「小姐很中意。结账时别算错。」"}),
            (150, "event", "贵族的委托", "找一件古董／稀有物", {"npc": 21026, "trade": "notice", "text": "管家：「府上想找一件旧物。」"}),
            (175, "price", "更深的贵族价", "贵族来客卖出报价再 +5%", {"prices": [("sell", 0.05)]}),
            (200, "event", "宫廷请柬", "上流圈子稀有事件／信物", {"npc": 21026, "trade": "gift", "item": 30503, "text": "管家递来请柬：「宫里请你去一趟。」"}),
            (-25, "dialogue", "不再多留", "伊莎贝拉不再多留", {"npc": 21013, "text": "伊莎贝拉：「按价买货，礼数到了就好。」"}),
            (-50, "event", "管家带话", "不再亲自登门", {"npc": 21026, "trade": "notice", "text": "管家转话：「小姐这阵子不便登门。」"}),
            (-75, "price", "压价", "贵族来客卖出报价 −5%", {"prices": [("sell", -0.05)]}),
            (-100, "event", "圈子里的传话", "宫廷侍从卡单子", {"npc": 21028, "trade": "notice", "text": "宫廷侍从：「你的事，圈里都听说了。」"}),
            (-125, "price", "更深的压价", "贵族来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-150, "event", "老管家的冷脸", "大客户不再来", {"npc": 21026, "trade": "notice", "text": "管家：「府上近来不买东西。」"}),
            (-175, "price", "更深的压价", "贵族来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-200, "event", "宫廷封杀", "贵族来客几乎不登门", {"npc": 21028, "trade": "notice", "text": "宫廷侍从：「宫里没有你的单子。」"}),
        ]),
        (20005, "卫兵／市政", [
            (25, "dialogue", "点头少问", "巡街卫兵点头、少问一句", {"npc": 21029, "text": "巡街卫兵：「巡街。没什么事。」"}),
            (50, "event", "查赃前透信", "提前告诉你今晚查什么", {"npc": 21029, "trade": "notice", "text": "巡街卫兵压低声音：「今晚查旧货。你心里有数。」"}),
            (75, "price", "卫兵价", "卫兵／市政来客卖出报价 +5%", {"prices": [("sell", 0.05)]}),
            (100, "event", "巡街牌", "给一块巡街牌（信物）", {"npc": 21030, "trade": "gift", "item": 30504, "text": "治安队长扔来一块牌：「戴着这个，巡街的少问两句。」"}),
            (125, "dialogue", "差役多说一句", "差役多说昨晚的事", {"npc": 21032, "text": "差役：「昨晚巷口，有辆不该来的车。」"}),
            (150, "event", "治安合作", "帮忙处理赃物／查案委托", {"npc": 21030, "trade": "notice", "text": "治安队长：「巷口那件赃物，你帮我看一眼。」"}),
            (175, "price", "更深的卫兵价", "卫兵／市政来客卖出报价再 +5%", {"prices": [("sell", 0.05)]}),
            (200, "event", "治安队的默契", "稀有合作事件／信物", {"npc": 21030, "trade": "notice", "text": "治安队长：「以后这条街的事，先过你。」"}),
            (-25, "dialogue", "话少了", "卫兵话变少", {"npc": 21029, "text": "巡街卫兵：「没什么好问的。」"}),
            (-50, "event", "查得更勤", "巡街卫兵频繁来问", {"npc": 21029, "trade": "notice", "text": "巡街卫兵一天来了两回：「例行查问。」"}),
            (-75, "price", "压价", "卫兵／市政来客卖出报价 −5%", {"prices": [("sell", -0.05)]}),
            (-100, "event", "逐件问来历", "治安队长查柜", {"npc": 21030, "trade": "notice", "text": "治安队长敲着台面：「一件一件说，哪来的。」"}),
            (-125, "price", "更深的压价", "卫兵／市政来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-150, "event", "告示对上了你家", "记录员贴告示", {"npc": 21031, "trade": "notice", "text": "记录员贴下告示：「你家门口的，自己看。」"}),
            (-175, "price", "更深的压价", "卫兵／市政来客卖出报价再 −5%", {"prices": [("sell", -0.05)]}),
            (-200, "event", "重点盯防", "治安队长期盯梢", {"npc": 21030, "trade": "notice", "text": "治安队长：「这条街，以后重点看你这。」"}),
        ]),
        (20004, "街头", [
            (25, "dialogue", "留一口热的", "街坊说这家店肯给穷人留一口", {"npc": 21002, "text": "乞丐老人：「街坊说，你这店肯留一口热的。」"}),
            (50, "event", "断腿乞丐的消息", "断腿乞丐递来一句消息", {"npc": 21044, "trade": "notice", "text": "断腿的乞丐：「昨晚巷口，有个戴全盔的人。」"}),
            (75, "option", "今天这碗算我的", "给乞丐老人留一口热的", {"npc": 21002, "text": "乞丐老人捧着碗：「今天这碗……」", "option": "今天这碗算我的"}),
            (100, "event", "街面的照看", "小头目认你这家店", {"npc": 21040, "trade": "notice", "text": "小头目点头：「这条街，以后有人找你麻烦，先报我。」"}),
            (125, "dialogue", "修鞋匠认货", "修鞋匠认得失主", {"npc": 21050, "text": "修鞋匠头也不抬：「那批货的失主，我认得。」"}),
            (150, "event", "小头目来谈", "街头想把货暂寄店里", {"npc": 21040, "trade": "notice", "text": "小头目：「有批货，想寄你店里两天。」"}),
            (175, "option", "今天免了", "小混混的看路钱", {"npc": 21037, "text": "小混混搓着手：「看路钱……」", "option": "今天免了，替我看好门"}),
            (200, "event", "街坊认你", "这条街的消息先过你", {"npc": 21050, "trade": "notice", "text": "修鞋匠：「这条街认你。往后谁家的消息，先过你。」"}),
            (-25, "dialogue", "碗挪开了", "乞丐老人不再搭话", {"npc": 21002, "text": "乞丐老人把碗往后挪了挪，没说话。"}),
            (-50, "event", "卫兵被引到门口", "小混混故意引来卫兵", {"npc": 21037, "trade": "notice", "text": "小混混故意把卫兵往你门口引。"}),
            (-75, "option", "修鞋匠不认", "修鞋匠把鞋往回收", {"npc": 21050, "text": "修鞋匠把鞋往回收：「你这店，我不认。」", "option": "问问他为什么不认"}),
            (-100, "event", "好货不先给你", "中间人不再把好货先送来", {"npc": 21049, "trade": "notice", "text": "中间人：「好货，以后不先给你了。」"}),
            (-125, "dialogue", "碗底的消息", "断腿乞丐不再递消息", {"npc": 21044, "text": "断腿的乞丐把碗底的消息压住，没递过来。"}),
            (-150, "event", "小头目来问", "小头目问那件东西", {"npc": 21040, "trade": "notice", "text": "小头目：「那件东西，你见过没有？」"}),
            (-175, "option", "绕开你走", "跑腿孩子不再帮你", {"npc": 21043, "text": "跑腿的孩子绕开你走。", "option": "叫住他问一句"}),
            (-200, "event", "街坊不来了", "街头对你凉了", {"npc": 21050, "trade": "notice", "text": "修鞋匠：「街坊不来了。」"}),
        ]),
    ]

    next_event, next_dialogue, next_line, next_option = 61062, 17041, 19067, 18005
    next_tier = 240001
    event_rows, dialogue_rows, line_rows, option_rows, tier_rows = [], [], [], [], []

    def add_dialogue(npc_id, kind, text, desc, priority=0):
        nonlocal next_dialogue, next_line
        did = next_dialogue
        next_dialogue += 1
        dialogue_rows.append({
            "*id": did, "npc_id": npc_id, "kind": kind, "trigger_cond": "", "priority": priority,
            "weight": 0, "once": 0, "next_dialogue_id": 0, "effect": "", "desc": desc,
        })
        line_rows.append({
            "*id": next_line, "dialogue_id": did, "order": 1, "speaker": "npc",
            "text": text, "desc": desc,
        })
        next_line += 1
        return did

    for fid, fname, nodes in F:
        for threshold, kind, name, desc, spec in nodes:
            if kind == "price":
                for side, rate in spec["prices"]:
                    tier_rows.append({
                        "*id": next_tier, "faction_id": fid, "threshold": threshold,
                        "effect_kind": "price", "effect_params": f"side={side};rate={rate}",
                        "name": name, "desc": desc,
                    })
                    next_tier += 1
            elif kind == "dialogue":
                did = add_dialogue(spec["npc"], "chat", spec["text"], f"{fname} {name}：{desc}")
                tier_rows.append({
                    "*id": next_tier, "faction_id": fid, "threshold": threshold,
                    "effect_kind": "dialogue", "effect_params": f"dialogue_id={did}",
                    "name": name, "desc": desc,
                })
                next_tier += 1
            elif kind == "option":
                did = add_dialogue(spec["npc"], "chat", spec["text"], f"{fname} {name}：{desc}", priority=5)
                oid = next_option
                next_option += 1
                option_rows.append({
                    "*id": oid, "dialogue_id": did, "order": 1, "text": spec["option"],
                    "cond": "", "effect": "", "result_event_id": 0, "next_dialogue_id": 0,
                    "once": 0, "desc": f"{fname} {name}：{desc}",
                })
                tier_rows.append({
                    "*id": next_tier, "faction_id": fid, "threshold": threshold,
                    "effect_kind": "option", "effect_params": f"option_id={oid}",
                    "name": name, "desc": desc,
                })
                next_tier += 1
            elif kind == "event":
                eid = next_event
                next_event += 1
                did = add_dialogue(spec["npc"], "story", spec["text"], f"{fname} {name}：{desc}")
                ev = {
                    "*id": eid, "trade_kind": spec["trade"], "source": "story",
                    "name": name, "priority": 0, "weight": 1, "cond_day_min": 0, "cond_day_max": 0,
                    "cond_flag": "", "fixed_days": "", "npc_id": spec["npc"], "npc_art": "",
                    "item_ids": str(spec.get("item", "")) if spec.get("item") else "",
                    "budget": 0, "want_tags": "", "want_item_ids": "", "want_kind": "",
                    "reject_tags": "", "reject_item_ids": "", "reject_kind": "", "want_rate": 0,
                    "display_threshold": 0, "leave_on_broke": 0, "cap": 1,
                    "dialogue_arrive": did, "dialogue_dealt": 0, "dialogue_broke": 0, "dialogue_leave": 0,
                    "desc": f"{fname} {threshold:+d} 节点：{desc}", "week_cap": 0,
                    "max_streak_days": 0, "no_repeat_kind": 0,
                }
                event_rows.append(ev)
                tier_rows.append({
                    "*id": next_tier, "faction_id": fid, "threshold": threshold,
                    "effect_kind": "event", "effect_params": f"event_id={eid}",
                    "name": name, "desc": desc,
                })
                next_tier += 1
            else:
                raise SystemExit("未知节点类型：" + kind)

    wb, ws = open_sheet("event")
    set_rows(ws, event_rows, "*id")
    wb.save(os.path.join(DT, "event.xlsx"))
    wb, ws = open_sheet("dialogue")
    set_rows(ws, dialogue_rows, "*id")
    wb.save(os.path.join(DT, "dialogue.xlsx"))
    wb, ws = open_sheet("dialogue_line")
    set_rows(ws, line_rows, "*id")
    wb.save(os.path.join(DT, "dialogue_line.xlsx"))
    wb, ws = open_sheet("dialogue_option")
    set_rows(ws, option_rows, "*id")
    wb.save(os.path.join(DT, "dialogue_option.xlsx"))

    cols = [
        ("*id", "节点效果 id（号段 24）", "int", "c"),
        ("faction_id", "属于哪个派系（faction.id）", "int", "c"),
        ("threshold", "节点阈值：±25..±200；正负决定生效方向", "int", "c"),
        ("effect_kind", "效果类型：event/dialogue/option/price", "string", "c"),
        ("effect_params", "参数：event_id=…/dialogue_id=…/option_id=…/side=sell|buy;rate=…", "string", "c"),
        ("name", "节点名（内容与日志用，不显示给玩家）", "string", "c"),
        ("desc", "说明", "string", "c"),
    ]
    write_sheet("faction_tier", "FileName: faction_tier ｜ 势力声望节点效果（16 篇）", cols,
                [(r["*id"], r["faction_id"], r["threshold"], r["effect_kind"],
                  r["effect_params"], r["name"], r["desc"]) for r in tier_rows])
    print("faction_tier 行数：", len(tier_rows), "；event", len(event_rows), "；dialogue", len(dialogue_rows),
          "；line", len(line_rows), "；option", len(option_rows))


if __name__ == "__main__":
    main()
