# -*- coding: utf-8 -*-
"""主界面 v6 接入游戏 UI：改 ui_layout / ui_theme / ui_text / item 四张表（幂等，可重跑）。

方案源：策划/主界面组件草图/08-功能按钮与物品方案.md、09-接入游戏UI-交接.md
- ui_layout：现有 key 换到 v6 坐标；新增场景件 key（v6_* / money / repute_num / window_glass / display_frame）
- ui_theme：v6 纯色阶段停用整屏内景图（stage_bg_sprite 留空），新增逐件色键 + 空 sprite 键
- ui_text：新增场景件占位文字、卷轴收纳箱标题/拒收、候客牌等
- item：新增 30499 卷轴收纳箱（固定场景容器：8×6=48，只收 document，拒收 recipe_book）
"""
import os
from copy import copy
import openpyxl

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DT = os.path.join(ROOT, "GameProj", "DataTables")


def copy_style(ws, dst_row, src_row, cols):
    for c in range(1, cols + 1):
        s, d = ws.cell(src_row, c), ws.cell(dst_row, c)
        d.font = copy(s.font); d.border = copy(s.border); d.fill = copy(s.fill)
        d.alignment = copy(s.alignment); d.number_format = s.number_format
        d.protection = copy(s.protection)


def headers(ws):
    return {ws.cell(2, c).value: c for c in range(1, ws.max_column + 1) if ws.cell(2, c).value}


def find_row(ws, col, key):
    for r in range(6, ws.max_row + 1):
        if ws.cell(r, col).value == key:
            return r
    return 0


def upsert(ws, H, key, values, style_src=6):
    r = find_row(ws, H["*key"], key)
    if not r:
        r = ws.max_row + 1
        ws.cell(r, H["*key"], key)
        copy_style(ws, r, style_src, ws.max_column)
    for k, v in values.items():
        if k in H:
            ws.cell(r, H[k], v)
    return r


# ---------------- ui_layout ----------------
LAYOUT = {
    # 现有 key → v6 坐标
    "window":        {"cn": "服务窗外框", "x": 636, "y": 8, "w": 657, "h": 530, "desc": "v6 服务窗外框（657×530）；玻璃另用 window_glass"},
    "npc":           {"x": 709, "y": 398, "w": 502, "h": 110, "cols": 18, "rows": 4, "cell": 26, "gap": 2},
    "counter":       {"x": 709, "y": 540, "w": 502, "h": 110, "cols": 18, "rows": 4, "cell": 26, "gap": 2},
    "floor":         {"x": 625, "y": 755, "w": 670, "h": 278, "cols": 24, "rows": 10, "cell": 26, "gap": 2,
                      "desc": "v6 矮柜内主物品栏 24×10（格距仍 26+2，居中放在柜框内）"},
    "display":       {"x": 241, "y": 261, "w": 278, "h": 166, "cols": 10, "rows": 6, "cell": 26, "gap": 2},
    "stat_card":     {"x": 365, "y": 52, "w": 220, "h": 138, "desc": "v6 挂历（状态卡）：第 N 天/日期/距缴费 三行；现金挪到 money"},
    "repute":        {"x": 1322, "y": 245, "w": 65, "h": 65, "desc": "v6 声望绿钮（65×65）"},
    "shop_btn":      {"x": 1380, "y": 95, "w": 140, "h": 80},
    "left_count":    {"x": 1530, "y": 108, "w": 100, "h": 40, "desc": "v6 候客牌（100×40，在营业木牌右侧）"},
    "tp_open":       {"x": 1315, "y": 362, "w": 175, "h": 215, "desc": "v6 立式账本架（翻开 600×764 交易面板）"},
    "sleep":         {"x": 1595, "y": 758, "w": 320, "h": 322, "desc": "v6 睡袋（右下地面）"},
    "trash_btn":     {"x": 386, "y": 714, "w": 144, "h": 286, "desc": "v6 垃圾桶（左台下方）"},
    "signboard":     {"x": 660, "y": 24, "w": 110, "h": 54, "cols": 4, "rows": 2, "cell": 26, "gap": 2,
                      "desc": "v6 招牌位 4×2（窗内左上悬挂）"},
    "desk":          {"x": 400, "y": 540, "w": 1520, "h": 132, "desc": "v6 内侧交易桌（透视台面 bbox）"},
    "btn_leave":     {"x": 1246, "y": 610, "w": 96, "h": 80, "desc": "v6 服务铃热区（96×80，中心 1294,650；视觉 63×50）"},
    "night_entry_btn": {"x": 32, "y": 300, "w": 70, "h": 180, "desc": "v6 门边提灯（夜间入口）"},
    "portrait":      {"x": 665, "y": 51, "w": 582, "h": 459, "desc": "v6 玻璃净空（立绘裁剪框）"},
    "bubble":        {"x": 760, "y": 276, "w": 540, "h": 110, "desc": "v6 台词气泡（外侧桌上方）"},
    "panel":         {"x": 1320, "y": 96, "w": 600, "h": 640,
                      "desc": "v6 交易面板（右置，贴右缘；高度 640 让出服务铃/睡袋，内部块沿用 600 宽）"},
    # 新 key
    "window_glass":  {"cn": "玻璃净空", "x": 665, "y": 51, "w": 582, "h": 459, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 服务窗玻璃层（portrait 与对话点击区用它）", "scene": "shop"},
    "display_frame": {"cn": "展示柜外框", "x": 235, "y": 235, "w": 290, "h": 218, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 展示柜外框（290 宽）", "scene": "shop"},
    "money":         {"cn": "现金数显", "x": 235, "y": 135, "w": 121, "h": 56, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 钱箱/现金牌（独立于状态卡）", "scene": "shop"},
    "repute_num":    {"cn": "声望数显", "x": 1395, "y": 226, "w": 88, "h": 86, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 声望数显（被动显示）", "scene": "shop"},
    "v6_door":       {"cn": "门扇", "x": 8, "y": 20, "w": 102, "h": 1054, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 左侧窄门（场景件；提灯入口另用 night_entry_btn）", "scene": "shop"},
    "v6_outer_table": {"cn": "外侧NPC桌", "x": 640, "y": 392, "w": 640, "h": 128, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                       "desc": "v6 外侧 NPC 桌（玻璃后，长方形 640×128）", "scene": "shop"},
    "v6_cabinet_frame": {"cn": "矮柜外框", "x": 572, "y": 730, "w": 776, "h": 328, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                         "desc": "v6 主物品栏矮柜外框", "scene": "shop"},
    "v6_scrollbox":  {"cn": "卷轴收纳箱", "x": 1558, "y": 447, "w": 156, "h": 143, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 固定场景容器（8×6=48，只收 document）", "scene": "shop"},
    "v6_map_cloth":  {"cn": "旧地图挂布", "x": 1640, "y": 126, "w": 174, "h": 216, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 装饰（不可点）", "scene": "shop"},
    "v6_gramophone": {"cn": "留声机", "x": 1738, "y": 495, "w": 172, "h": 115, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 装饰（不可点）", "scene": "shop"},
    "v6_abacus":     {"cn": "算盘台", "x": 1600, "y": 640, "w": 320, "h": 95, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 场景道具（不可点）", "scene": "shop"},
    "v6_machine":    {"cn": "魔锅/机器", "x": 1393, "y": 700, "w": 142, "h": 290, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 台下机器：点开机械窗（沿用 Machine）", "scene": "shop"},
    "v6_stationery": {"cn": "桌面文具", "x": 1338, "y": 596, "w": 95, "h": 70, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 装饰（不可点）", "scene": "shop"},
}

wb = openpyxl.load_workbook(os.path.join(DT, "ui_layout.xlsx"))
ws = wb[wb.sheetnames[0]]
H = headers(ws)
for key, vals in LAYOUT.items():
    upsert(ws, H, key, vals)
wb.save(os.path.join(DT, "ui_layout.xlsx"))
print("ui_layout done:", len(LAYOUT), "keys")

# ---------------- ui_theme ----------------
THEME_UPDATE = {
    "portrait_clip_y": ("392", "v6：立绘只显示到外侧桌顶 392（portrait 框 665,51,582,459）"),
    "stage_bg_sprite": ("", "v6 纯色阶段停用整屏内景图；场景件逐件换 v6_*_sprite"),
}
THEME_NEW = [
    # (key, cn, kind, value, desc)
    ("window_frame_sprite", "服务窗外框底图", "sprite", "", "v6 换图键（空=用 window_frame 色块）"),
    ("window_glass_bg", "玻璃底色", "color", "#3A4A44", "v6 玻璃净空色块"),
    ("window_glass_sprite", "玻璃底图", "sprite", "", "v6 换图键"),
    ("desk_bg_sprite", "内侧桌底图", "sprite", "", "v6 换图键（空=用 desk_bg 色块）"),
    ("display_frame_bg", "展示柜外框底色", "color", "#4A4036", "v6 展示柜外框色块"),
    ("display_frame_sprite", "展示柜外框底图", "sprite", "", "v6 换图键"),
    ("zone_display_bg", "展示柜格区底色", "color", "#4F6358", "v6 展示柜格区底色"),
    ("zone_display_bg_sprite", "展示柜格区底图", "sprite", "", "v6 换图键"),
    ("zone_signboard_bg", "招牌位底色", "color", "#5A4C3C", "v6 招牌位框底色"),
    ("zone_signboard_bg_sprite", "招牌位底图", "sprite", "", "v6 换图键"),
    ("v6_door_bg", "门扇底色", "color", "#4A3F33", "v6 左侧窄门"),
    ("v6_door_sprite", "门扇底图", "sprite", "", "v6 换图键"),
    ("v6_outer_table_bg", "外侧桌底色", "color", "#5C4F3F", "v6 玻璃后 NPC 桌"),
    ("v6_outer_table_sprite", "外侧桌底图", "sprite", "", "v6 换图键"),
    ("v6_cabinet_frame_bg", "矮柜外框底色", "color", "#5A4E3E", "v6 主物品栏矮柜外框"),
    ("v6_cabinet_frame_sprite", "矮柜外框底图", "sprite", "", "v6 换图键"),
    ("v6_map_cloth_bg", "旧地图挂布底色", "color", "#4A4E3C", "v6 装饰"),
    ("v6_map_cloth_sprite", "旧地图挂布底图", "sprite", "", "v6 换图键"),
    ("v6_gramophone_bg", "留声机底色", "color", "#5C4A36", "v6 装饰"),
    ("v6_gramophone_sprite", "留声机底图", "sprite", "", "v6 换图键"),
    ("v6_abacus_bg", "算盘台底色", "color", "#5A4E3E", "v6 场景道具"),
    ("v6_abacus_sprite", "算盘台底图", "sprite", "", "v6 换图键"),
    ("v6_stationery_bg", "桌面文具底色", "color", "#5A4E3E", "v6 装饰"),
    ("v6_stationery_sprite", "桌面文具底图", "sprite", "", "v6 换图键"),
    ("v6_machine_bg", "机器底色", "color", "#46545A", "v6 台下机器（按钮）"),
    ("v6_machine_sprite", "机器底图", "sprite", "", "v6 换图键"),
    ("v6_scrollbox_bg", "卷轴收纳箱底色", "color", "#6B5A43", "v6 固定场景容器（按钮）"),
    ("v6_scrollbox_sprite", "卷轴收纳箱底图", "sprite", "", "v6 换图键"),
    ("v6_repute_bg", "声望绿钮底色", "color", "#6F9A5E", "v6 绿色圆钮"),
    ("v6_repute_sprite", "声望绿钮底图", "sprite", "", "v6 换图键"),
    ("money_bg", "现金数显底色", "color", "#2E3B36", "v6 钱箱/现金牌"),
    ("money_fg", "现金数显字色", "color", "#B8E08A", "v6 现金数显文字"),
    ("money_sprite", "现金数显底图", "sprite", "", "v6 换图键"),
    ("repute_num_bg", "声望数显底色", "color", "#3C342D", "v6 声望数显"),
    ("repute_num_fg", "声望数显字色", "color", "#F0E8D2", "v6 声望数显文字"),
    ("repute_num_sprite", "声望数显底图", "sprite", "", "v6 换图键"),
    # 9 宫格边距（PixelArtImporter 读：<前缀>_sprite 的图导入时写 spriteBorder；单值=四边同宽，或 左,下,右,上）
    ("panel_bg_border", "面板底图 9 宫格边距", "border", "24", "交易面板/容器窗等纸面；填了 panel_bg_sprite 后生效"),
    ("window_frame_border", "服务窗外框 9 宫格边距", "border", "32", "window_frame_sprite 的图导入时写 spriteBorder"),
    ("display_frame_border", "展示柜外框 9 宫格边距", "border", "24", "display_frame_sprite 的图导入时写 spriteBorder"),
    ("v6_cabinet_frame_border", "矮柜外框 9 宫格边距", "border", "32", "v6_cabinet_frame_sprite 的图导入时写 spriteBorder"),
    ("zone_signboard_bg_border", "招牌位框 9 宫格边距", "border", "16", "zone_signboard_bg_sprite 的图导入时写 spriteBorder"),
]

wb = openpyxl.load_workbook(os.path.join(DT, "ui_theme.xlsx"))
ws = wb[wb.sheetnames[0]]
H = headers(ws)
for key, (val, desc) in THEME_UPDATE.items():
    r = find_row(ws, H["*key"], key)
    if not r:
        print("!! ui_theme 缺 key:", key); continue
    ws.cell(r, H["value"], val)
    if "desc" in H: ws.cell(r, H["desc"], desc)
for row in THEME_NEW:
    r = find_row(ws, H["*key"], row[0])
    if not r:
        r = ws.max_row + 1
        copy_style(ws, r, 6, ws.max_column)
    for k, v in zip(("*key", "cn", "kind", "value", "desc"), row):
        ws.cell(r, H[k], v)
wb.save(os.path.join(DT, "ui_theme.xlsx"))
print("ui_theme done:", len(THEME_NEW), "new keys")

# ---------------- ui_text ----------------
TEXT_NEW = [
    ("v6_door", "门（占位）", "门", "v6 场景件占位文字"),
    ("v6_outer_table", "外侧桌（占位）", "外侧桌", "v6 场景件占位文字"),
    ("v6_inner_table", "内侧桌（占位）", "内侧桌", "v6 场景件占位文字"),
    ("v6_display_frame", "展示柜（占位）", "展示柜", "v6 场景件占位文字"),
    ("v6_cabinet_frame", "矮柜（占位）", "矮柜", "v6 场景件占位文字"),
    ("v6_map_cloth", "旧地图挂布（占位）", "旧地图挂布", "v6 场景件占位文字"),
    ("v6_gramophone", "留声机（占位）", "留声机", "v6 场景件占位文字"),
    ("v6_abacus", "算盘台（占位）", "算盘台", "v6 场景件占位文字"),
    ("v6_stationery", "桌面文具（占位）", "文具", "v6 场景件占位文字"),
    ("v6_machine", "机器按钮", "机器", "v6 台下机器按钮（有机器时显示机器名）"),
    ("v6_machine_none", "没机器提示", "还没有生产机器", "点场景机器但没有机器时飘字"),
    ("v6_scrollbox", "卷轴收纳箱按钮", "卷轴收纳箱", "v6 固定场景容器"),
    ("v6_scrollbox_title_empty", "卷轴收纳箱标题（空）", "卷轴收纳箱（空）", "容器窗空箱标题"),
    ("v6_scrollbox_title", "卷轴收纳箱标题", "卷轴收纳箱 · {0}/{1}", "容器窗有文档时标题"),
    ("v6_scrollbox_reject", "卷轴箱拒收", "这个箱子只收卷轴/文书", "放错时飘字"),
    ("v6_repute_empty", "声望空提示", "还没有势力声望", "声望绿钮 tooltip/飘字"),
    ("v6_repute_tip", "声望提示前缀", "势力声望：", "声望绿钮飘字"),
    ("v6_money_label", "现金标签", "现金", "v6 现金数显标签"),
    ("window_frame", "服务窗（占位）", "服务窗", "v6 场景件占位文字"),
    ("window_glass", "玻璃（占位）", "玻璃", "v6 场景件占位文字"),
    ("left_count_fmt", "候客牌格式", "候客 {0}", "v6 候客牌"),
]
wb = openpyxl.load_workbook(os.path.join(DT, "ui_text.xlsx"))
ws = wb[wb.sheetnames[0]]
H = headers(ws)
for row in TEXT_NEW:
    r = find_row(ws, H["*key"], row[0])
    if not r:
        r = ws.max_row + 1
        copy_style(ws, r, 6, ws.max_column)
    for k, v in zip(("*key", "cn", "text", "desc"), row):
        ws.cell(r, H[k], v)
wb.save(os.path.join(DT, "ui_text.xlsx"))
print("ui_text done:", len(TEXT_NEW), "new keys")

# ---------------- item 30499 卷轴收纳箱 ----------------
wb = openpyxl.load_workbook(os.path.join(DT, "item.xlsx"))
ws = wb[wb.sheetnames[0]]
H = headers(ws)
SCROLL_ID = 30499
if find_row(ws, H["*id"], SCROLL_ID):
    print("· item 30499 已存在，跳过")
else:
    r = ws.max_row + 1
    copy_style(ws, r, 16, ws.max_column)   # 16 = 储藏区（容器行样式）
    vals = {
        "*id": SCROLL_ID, "name": "卷轴收纳箱", "en_name": "scroll_box", "kind": "storage",
        "tags": None, "craft_id": 0, "level": 1, "size": "1x1", "inner_grid": "8x6",
        "slot_kinds": None, "price_sell": 0, "price_buy": 0, "price_fake": 0, "quality_id": 33001,
        "tell_ids": None, "unlock_proficiency_id": 0, "stack": 1, "art": None,
        "desc": "固定场景容器（v6 卷轴收纳箱）：8×6=48 格，只收 document，不收 recipe_book；不占主物品栏",
        "price_base": 0, "shape_holes": None, "container_kind": "scrollbox", "accept_kind": "document",
        "charge_max": 0, "*is_container": 1, "*reject_kind": "recipe_book",
        "liquid_ml": 0, "input_area": None, "output_area": None, "rune_area": None, "energy_kinds": None,
        "work_per_night": 0, "liquid_capacity": 0,
    }
    for k, v in vals.items():
        if k in H: ws.cell(r, H[k], v)
    # kind_cn 是公式列（按 kind 查 item_kind）
    if "kind_cn" in H:
        ws.cell(r, H["kind_cn"], f'=IFERROR(VLOOKUP($D{r},item_kind!$B:$C,2,FALSE),"")')
    wb.save(os.path.join(DT, "item.xlsx"))
    print("+ item 30499 卷轴收纳箱")
