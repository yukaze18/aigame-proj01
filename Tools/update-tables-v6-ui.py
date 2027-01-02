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
    "window":        {"cn": "服务窗外框", "x": 619, "y": 8, "w": 674, "h": 530, "desc": "v6 服务窗外框（674×530，对齐 v6_bg_day10 窗框立柱外沿 619..1293）；玻璃另用 window_glass"},
    "npc":           {"x": 705, "y": 397, "w": 502, "h": 110, "cols": 18, "rows": 4, "cell": 26, "gap": 2},
    "counter":       {"x": 705, "y": 556, "w": 502, "h": 110, "cols": 18, "rows": 4, "cell": 26, "gap": 2},
    "floor":         {"x": 625, "y": 736, "w": 670, "h": 278, "cols": 24, "rows": 10, "cell": 26, "gap": 2,
                      "desc": "v6 矮柜内主物品栏 24×10（格距仍 26+2，居中放在柜框 699..1050 内）"},
    "display":       {"x": 241, "y": 261, "w": 278, "h": 166, "cols": 10, "rows": 6, "cell": 26, "gap": 2},
    "stat_card":     {"x": 365, "y": 52, "w": 220, "h": 138, "desc": "v6 挂历（状态卡）：第 N 天/日期/距缴费 三行；现金挪到 money"},
    "repute":        {"x": 1320, "y": 242, "w": 72, "h": 72, "desc": "v6 声望绿钮（72×72，2026-12-30 新徽章 sprite）"},
    "shop_btn":      {"x": 1367, "y": 107, "w": 140, "h": 80, "desc": "2027-01-02 按用户 Unity Inspector 截图调位：1366.6,107.2（表为 int，取整 1367,107）；140×80"},
    "left_count":    {"x": 1530, "y": 2, "w": 144, "h": 96, "desc": "v6 候客牌（144×96，营业木牌右侧、地图挂布上方；新木牌 sprite 3:2）"},
    "tp_open":       {"x": 1315, "y": 512, "w": 175, "h": 64, "desc": "交易详情按钮（2027-01-02 删除立式账本与桌面文具，只保留按钮；位置取原账本下半段）"},
    "sleep":         {"x": 1517, "y": 910, "w": 300, "h": 200, "desc": "v6 睡袋；2027-01-02 按用户 Unity Inspector 截图调位：1517.2,910（x 取整 1517）"},
    "trash_btn":     {"x": 398, "y": 819, "w": 140, "h": 170, "desc": "v6 垃圾桶；2027-01-02 按用户 Unity Inspector 截图调位：398,819.49（y 取整 819）"},
    "signboard":     {"x": 660, "y": 66, "w": 110, "h": 54, "cols": 4, "rows": 2, "cell": 26, "gap": 2,
                      "desc": "v6 招牌位 4×2（窗内左上悬挂木牌低位 y=66；2026-12-28 拍板取低位）"},
    "desk":          {"x": 390, "y": 556, "w": 1530, "h": 143, "desc": "v6 内侧交易桌（透视台面 bbox 390..1920 × 556..699，底接矮柜顶）"},
    "btn_leave":     {"x": 1246, "y": 562, "w": 96, "h": 80, "desc": "v6 服务铃热区；2027-01-02 按用户 Unity Inspector 截图调位：1246,561.6（y 取整 562）"},
    "night_entry_btn": {"x": 26, "y": 290, "w": 84, "h": 150, "desc": "v6 门边提灯（夜间入口；新 sprite 2:3）"},
    "portrait":      {"x": 667, "y": 56, "w": 576, "h": 454, "desc": "v6 玻璃净空（立绘裁剪框，对齐 day10 玻璃洞 667..1243 × 56..510）"},
    "bubble":        {"x": 760, "y": 276, "w": 540, "h": 110, "desc": "v6 台词气泡（外侧桌上方）"},
    "panel":         {"x": 1320, "y": 96, "w": 600, "h": 640,
                      "desc": "v6 交易面板（右置，贴右缘；高度 640 让出服务铃/睡袋，内部块沿用 600 宽）"},
    # 新 key
    "window_glass":  {"cn": "玻璃净空", "x": 667, "y": 56, "w": 576, "h": 454, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 服务窗玻璃层（667..1243 × 56..510；portrait 与对话点击区用它）", "scene": "shop"},
    "display_frame": {"cn": "展示柜外框", "x": 226, "y": 251, "w": 308, "h": 190, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 展示柜外框（对齐 day11 改形搁架外沿 226..534 × 251..441；内侧开口=display 格区 241..519 × 261..427）", "scene": "shop"},
    "money":         {"cn": "现金数显", "x": 235, "y": 135, "w": 121, "h": 56, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 钱箱/现金牌（独立于状态卡）", "scene": "shop"},
    "repute_num":    {"cn": "声望数显", "x": 1395, "y": 226, "w": 88, "h": 86, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 声望数显（被动显示）", "scene": "shop"},
    "v6_door":       {"cn": "门扇", "x": 8, "y": 20, "w": 102, "h": 1054, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 左侧窄门（场景件；提灯入口另用 night_entry_btn）", "scene": "shop"},
    "v6_outer_table": {"cn": "外侧NPC桌", "x": 596, "y": 397, "w": 720, "h": 159, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                       "desc": "v6 外侧 NPC 桌（对齐 day10 外张桌面+围板外沿 596..1316 × 397..556，底接内桌顶 556）", "scene": "shop"},
    "v6_cabinet_frame": {"cn": "矮柜外框", "x": 573, "y": 699, "w": 774, "h": 351, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                         "desc": "v6 主物品栏矮柜外框（对齐 day10 柜体 573..1347 × 699..1050，顶接内桌底 699）", "scene": "shop"},
    "v6_scrollbox":  {"cn": "卷轴收纳箱", "x": 1545, "y": 447, "w": 234, "h": 215, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 固定场景容器（8×6=48，只收 document）；2026-12-30 用户 Play 调位：1545,447，显示 156×143×1.5=234×215", "scene": "shop"},
    "v6_map_cloth":  {"cn": "旧地图挂布", "x": 1532, "y": 98, "w": 285, "h": 354, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 装饰（不可点）；2026-12-30 用户 Play 调位：1532,98，显示 174×216×1.64≈285×354", "scene": "shop"},
    "v6_gramophone": {"cn": "留声机", "x": 1710, "y": 463, "w": 258, "h": 173, "cols": 0, "rows": 0, "cell": 0, "gap": 0,
                      "desc": "v6 装饰（不可点）；2026-12-30 用户 Play 调位：1710,463，显示 172×115×1.5=258×173", "scene": "shop"},
    # 2027-01-02 标题画面改版：左侧木框菜单板 + 右侧整屏商业街背景
    "title_panel":    {"cn": "标题画面面板", "x": 140, "y": 64, "w": 580, "h": 700,
                       "desc": "2027-01-02 标题改版：左侧木框纸板菜单 + LOGO + 英文名，右侧露出 AI 商业街背景"},
    "title_name":     {"cn": "标题游戏LOGO", "x": 180, "y": 96, "w": 500, "h": 286, "desc": "游戏 LOGO 槽位（透明底 1000×600，缺图退回文字标题）"},
    "title_name_en":  {"cn": "标题英文名", "x": 180, "y": 382, "w": 500, "h": 24, "desc": "2027-01-02 英文名：CRESCENT LANE MAGIC SHOP", "scene": "shop"},
    "title_btn_continue": {"x": 220, "y": 420, "w": 420, "h": 64, "desc": "标题画面按钮（左板内，四个按钮竖排；宽度沿用版面断言 420）"},
    "title_btn_new":  {"x": 220, "y": 498, "w": 420, "h": 64, "desc": "标题画面按钮（左板内）"},
    "title_btn_load": {"x": 220, "y": 576, "w": 420, "h": 64, "desc": "标题画面按钮（左板内）"},
    "title_btn_quit": {"x": 220, "y": 654, "w": 420, "h": 64, "desc": "标题画面按钮（左板内）"},
    "sys_menu_panel": {"x": 680, "y": 200, "w": 560, "h": 560, "desc": "2027-01-02 系统菜单改版：木框纸板面板，收紧高度去掉底部大片空白"},
}

wb = openpyxl.load_workbook(os.path.join(DT, "ui_layout.xlsx"))
ws = wb[wb.sheetnames[0]]
H = headers(ws)
for key, vals in LAYOUT.items():
    upsert(ws, H, key, vals)
# 2026-12-28 拍板：20 算盘台、21 机器场景件删除（机器是物品，不做场景独立 UI）
for key in ("v6_abacus", "v6_machine", "v6_stationery"):
    r = find_row(ws, H["*key"], key)
    if r: ws.delete_rows(r, 1)
wb.save(os.path.join(DT, "ui_layout.xlsx"))
print("ui_layout done:", len(LAYOUT), "keys")

# ---------------- ui_theme ----------------
THEME_UPDATE = {
    "portrait_clip_y": ("397", "v6：立绘只显示到外侧桌顶 397（portrait 框 667,56,576,454）"),
    "prop_bedroll": ("Art/UI/ui_icon_sleep", "睡袋功能图标：木框纸板 + 名牌底（2027-01-02 通用 UI 框架）"),
    "prop_lantern": ("Art/UI/ui_icon_lantern", "提灯功能图标：木框纸板 + 名牌底（2027-01-02）"),
    "prop_trash": ("Art/UI/ui_icon_trash", "垃圾桶功能图标：木框纸板 + 名牌底（2027-01-02）"),
    "prop_bell": ("Art/UI/ui_icon_bell", "服务铃功能图标：木框纸板 + 名牌底（2027-01-02）"),
    "prop_plaque": ("Art/Props/v6_plaque", "候客牌底板（2026-12-30 AI 重绘入库）"),
    "money_fg": ("#3A2A1C", "现金数显文字（纸板底上用深墨色，2027-01-02）"),
    "stage_bg_sprite": ("Art/BG/v6_bg_day11", "v6 整屏背景：day10 + 展示柜改形（cand38：搁架纵向压缩/横向略拉，内侧开口=display 格区 241..519×261..427；其余不动；2026-12-30）"),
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
    ("v6_map_cloth_sprite", "旧地图挂布底图", "sprite", "Art/BG/v6_prop_map_cloth", "v6 换图键（2026-12-30 入库 AI 像素图，抠底）"),
    ("v6_gramophone_bg", "留声机底色", "color", "#5C4A36", "v6 装饰"),
    ("v6_gramophone_sprite", "留声机底图", "sprite", "Art/BG/v6_prop_gramophone", "v6 换图键（2026-12-30 入库 AI 像素图，抠底）"),
    ("v6_scrollbox_bg", "卷轴收纳箱底色", "color", "#6B5A43", "v6 固定场景容器（按钮）"),
    ("v6_scrollbox_sprite", "卷轴收纳箱底图", "sprite", "Art/BG/v6_prop_scrollbox", "v6 换图键（2026-12-30 入库 AI 像素图，抠底）"),
    ("v6_repute_bg", "声望绿钮底色", "color", "#6F9A5E", "v6 绿色圆钮"),
    ("v6_repute_sprite", "声望绿钮底图", "sprite", "Art/UI/ui_icon_repute", "声望功能图标：木框纸板 + 徽章（2027-01-02）"),
    ("money_bg", "现金数显底色", "color", "#2E3B36", "v6 钱箱/现金牌"),
    ("money_fg", "现金数显字色", "color", "#3A2A1C", "现金数显文字（2027-01-02 纸板底上用深墨色）"),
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
    ("light_beam_sprite", "光感叠层·窗口暖光束", "sprite", "Art/BG/v6_fx_lightbeam", "方案②：窗口方向暖色光束（渐变 PNG，CounterScreen 只加 Image，不动布局/交互/格子）"),
    ("light_halo_sprite", "光感叠层·窗边暖晕", "sprite", "Art/BG/v6_fx_lighthalo", "方案②：窗边暖晕（渐变 PNG，CounterScreen 只加 Image）"),
    # ---- 2027-01-02 通用 UI 框架（木框纸板 + 木质按钮 + 图标底板）----
    ("title_bg_sprite", "标题画面背景·商业街", "sprite", "Art/BG/title_street",
     "开始游戏标题画面的整屏商业街像素背景（AI 绘制，2027-01-02）"),
    ("title_logo_sprite", "标题游戏 LOGO", "sprite", "Art/UI/title_logo",
     "GPT-image 游戏 LOGO（透明底 1000×600；2027-01-02 定名《新月巷魔法屋》）"),
    ("ui_ink", "通用 UI 深墨字色", "color", "#2E2116", "纸板面板上的主文字色"),
    ("ui_ink_soft", "通用 UI 浅墨字色", "color", "#5B4028", "纸板面板上的次要文字色"),
    ("ui_panel_light_sprite", "通用面板·木框纸板", "sprite", "Art/UI/ui_panel_light", "标题/系统菜单/确认弹窗的浅色纸板 9 宫格面板"),
    ("ui_panel_light_border", "通用面板·木框纸板边距", "border", "40", "9 宫格四边边距（像素）"),
    ("ui_panel_dark_sprite", "通用面板·深木框", "sprite", "Art/UI/ui_panel_dark", "存档槽/深色弹窗的深木框 9 宫格面板"),
    ("ui_panel_dark_border", "通用面板·深木框边距", "border", "40", "9 宫格四边边距（像素）"),
    ("ui_card_wood_sprite", "通用小卡片·木框纸板", "sprite", "Art/UI/ui_card_wood", "现金/人数小幅纸板底（9 宫格，2027-01-02）"),
    ("ui_card_wood_border", "通用小卡片边距", "border", "12", "小卡片 9 宫格边距（像素）"),
    ("ui_button_wood_sprite", "通用按钮·主木质", "sprite", "Art/UI/ui_button_wood", "主按钮（深木牌）9 宫格"),
    ("ui_button_wood_border", "通用按钮·主木质边距", "border", "20,14,20,14", "9 宫格边距：左,下,右,上"),
    ("ui_button_secondary_sprite", "通用按钮·次木质", "sprite", "Art/UI/ui_button_secondary", "次按钮（灰褐木牌）9 宫格"),
    ("ui_button_secondary_border", "通用按钮·次木质边距", "border", "20,14,20,14", "9 宫格边距：左,下,右,上"),
    ("ui_button_danger_sprite", "通用按钮·危险红木", "sprite", "Art/UI/ui_button_danger", "结束营业/退出等危险动作的暗红木牌"),
    ("ui_button_danger_border", "通用按钮·危险红木边距", "border", "20,14,20,14", "9 宫格边距：左,下,右,上"),
    ("ui_button_green_sprite", "通用按钮·营业绿木", "sprite", "Art/UI/ui_button_green", "开业/出发等确认动作的绿木牌"),
    ("ui_button_green_border", "通用按钮·营业绿木边距", "border", "20,14,20,14", "9 宫格边距：左,下、右,上"),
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
for key in ("v6_abacus_bg", "v6_abacus_sprite", "v6_machine_bg", "v6_machine_sprite",
            "v6_stationery_bg", "v6_stationery_sprite"):
    r = find_row(ws, H["*key"], key)
    if r: ws.delete_rows(r, 1)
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
TEXT_UPDATE = {
    "title_name": ("作品名", "新月巷魔法屋", "2027-01-02 正式定名《新月巷魔法屋》"),
    "title_name_en": ("作品英文名", "CRESCENT LANE MAGIC SHOP", "2027-01-02 正式英文名：Crescent Lane Magic Shop"),
}
for key, (cn, text, desc) in TEXT_UPDATE.items():
    r = find_row(ws, H["*key"], key)
    if not r:
        r = ws.max_row + 1
        copy_style(ws, r, 6, ws.max_column)
        ws.cell(r, H["*key"], key)
    ws.cell(r, H["cn"], cn)
    ws.cell(r, H["text"], text)
    if "desc" in H: ws.cell(r, H["desc"], desc)
for key in ("v6_abacus", "v6_machine", "v6_machine_none", "v6_stationery"):
    r = find_row(ws, H["*key"], key)
    if r: ws.delete_rows(r, 1)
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
