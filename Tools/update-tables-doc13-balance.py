# -*- coding: utf-8 -*-
"""2026-12-22 本人定：
1) global.fee_growth 0.25 -> 0.05（每期管理费涨 5%）
2) 锻造收益不高于烹饪/炼金：下调装备产出与锻造材料价格，
   同等级装备净收益 <= 另两条线较低者（含 15% 商店加价，原料按 price_sell）。
幂等：重复运行结果一致。运行后必须再跑 python Tools/export-tables.py。
"""
import openpyxl

DT = "GameProj/DataTables/"

# 产出装备：price_sell 新值（price_buy / price_base 按旧比例缩放）
NEW_SELL = {
    30008: 95,    # 长剑
    30015: 85,    # 皮甲
    30409: 220,   # 银纹战斧
    30410: 220,   # 银纹战锤
    30411: 520,   # 炎晶魔杖
    30412: 1000,  # 龙鳞铠甲
    30426: 210,   # 精钢长剑
    30428: 1000,  # 星陨巨剑
    30423: 85,    # 铁锤
    30429: 950,   # 龙鳞战锤
    30424: 90,    # 铁斧
    30430: 950,   # 星银战斧
    30425: 92,    # 学徒魔杖
    30431: 1000,  # 龙晶魔杖
    30427: 200,   # 精钢胸甲
    # 锻造材料（仅锻造使用或主要服务锻造；附魔石同时降低炼金 3 级成本）
    30004: 15,    # 兽皮
    30006: 120,   # 宝石
    30009: 120,   # 附魔石
    30013: 270,   # 魔法水晶
    30400: 45,    # 剑胚
    30401: 45,    # 锤胚
    30402: 45,    # 斧胚
    30403: 50,    # 魔杖胚
    30404: 35,    # 护甲胚
    30405: 12,    # 铁锭
    30406: 70,    # 精钢锭
    30407: 80,    # 星银锭
    30408: 60,    # 龙鳞
}


def half_up(x):
    return int(x + 0.5) if x >= 0 else -int(-x + 0.5)


def edit_global():
    wb = openpyxl.load_workbook(DT + "global.xlsx")
    ws = wb[wb.sheetnames[0]]
    head = {ws.cell(2, c).value: c for c in range(1, ws.max_column + 1)}
    found = False
    for r in range(6, ws.max_row + 1):
        if ws.cell(r, head["*id"]).value == "fee_growth":
            ws.cell(r, head["value"]).value = "0.05"
            found = True
    if not found:
        raise SystemExit("fee_growth not found")
    wb.save(DT + "global.xlsx")


def edit_item():
    wb = openpyxl.load_workbook(DT + "item.xlsx")
    ws = wb[wb.sheetnames[0]]
    head = {ws.cell(2, c).value: c for c in range(1, ws.max_column + 1)}
    c_id, c_sell = head["*id"], head["price_sell"]
    c_buy, c_base = head["price_buy"], head["price_base"]
    touched = {}
    for r in range(6, ws.max_row + 1):
        iid = ws.cell(r, c_id).value
        if iid not in NEW_SELL:
            continue
        old_sell = ws.cell(r, c_sell).value or 0
        old_buy = ws.cell(r, c_buy).value or 0
        old_base = ws.cell(r, c_base).value or 0
        new_sell = NEW_SELL[iid]
        if old_sell > 0:
            new_buy = half_up(old_buy * new_sell / old_sell)
            new_base = half_up(old_base * new_sell / old_sell)
        else:
            new_buy, new_base = old_buy, old_base
        ws.cell(r, c_sell).value = new_sell
        ws.cell(r, c_buy).value = new_buy
        ws.cell(r, c_base).value = new_base
        touched[iid] = (old_sell, new_sell)
    missing = sorted(set(NEW_SELL) - set(touched))
    if missing:
        raise SystemExit("item rows missing: %s" % missing)
    wb.save(DT + "item.xlsx")
    return touched


if __name__ == "__main__":
    edit_global()
    touched = edit_item()
    print("fee_growth -> 0.05")
    for iid in sorted(touched):
        o, n = touched[iid]
        print(iid, o, "->", n)
