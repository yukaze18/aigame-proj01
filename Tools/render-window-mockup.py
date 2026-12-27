# -*- coding: utf-8 -*-
"""主界面服务窗（交易窗）P 立绘预览。
依据：策划/主界面组件草图/08-功能按钮与物品方案.md 的位置数据 +
      ui_layout.json（window 620,4,680,525 / portrait 640,24,640,470 / bubble 760,276,540,110），
基础图：01-主界面组件总图.png（v5）。
产出：_linkcheck/mockup-window-A.png（游戏现状 contain）
      _linkcheck/mockup-window-B.png（放大取上半身：宽撑满 640、头顶贴窗顶）
用法：python Tools/render-window-mockup.py [--char merc_bal] [--out-dir _linkcheck]
"""
import argparse
import importlib.util
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent


def load(path, name):
    spec = importlib.util.spec_from_file_location(name, path)
    m = importlib.util.module_from_spec(spec)
    sys.modules[name] = m
    spec.loader.exec_module(m)
    return m


B = load(ROOT / "Tools" / "_render_component_sketch_v1.py", "component_sketch_v1")
S = load(ROOT / "Tools" / "render-component-sketch.py", "component_sketch_v2")
P, TEXT, MUTED, INK = B.P, B.TEXT, B.MUTED, B.INK
box, grid, text, pill, mix, PAGE_BG = B.box, B.grid, B.text, B.pill, B.mix, B.PAGE_BG

ap = argparse.ArgumentParser()
ap.add_argument("--char", default="merc_bal", help="Npc_Draw 下的资源名（裸名）")
ap.add_argument("--base", default=str(ROOT / "策划" / "主界面组件草图" / "01-主界面组件总图.png"))
ap.add_argument("--out-dir", default=str(ROOT / "_linkcheck"))
a = ap.parse_args()

base = Image.open(a.base).convert("RGB")
wx, wy, ww, wh = B.lrect("window")       # 620, 4, 680, 525
px, py, pw, ph = B.lrect("portrait")     # 640, 24, 640, 470
char = Image.open(ROOT / "GameProj" / "Assets" / "Resources" / "Art" / "Npc_Draw" / (a.char + ".png")).convert("RGBA")


def front_overlays(d, caption):
    """重画盖在立绘前面的东西（与服务窗草图同一套坐标/颜色）。"""
    # NPC 桌（透视桌面 + 前沿 + 18×4 规则格带）
    d.polygon([(700, 392), (1220, 392), (1280, 517), (640, 517)], fill=P["npc_table"])
    d.polygon([(640, 517), (1280, 517), (1274, 527), (646, 527)],
              fill=mix(P["npc_table"], INK, 0.30))
    d.line([(700, 392), (1220, 392)], fill=mix(P["npc_table"], TEXT, 0.24), width=2)
    ngx, ngy, ngc, ngr = S.NPC_GRID
    grid(d, ngx, ngy, ngc, ngr, P["npc_table"], scale=1.0)
    # 玻璃反光斜线
    d.line([(wx + 14, wy + 58), (wx + 106, wy + 148)], fill=mix(P["window"], TEXT, 0.30), width=3)
    d.line([(wx + 70, wy + 20), (wx + 184, wy + 134)], fill=mix(P["window"], TEXT, 0.22), width=2)
    d.line([(wx + 560, wy + 70), (wx + 656, wy + 166)], fill=mix(P["window"], TEXT, 0.24), width=2)
    # 窗底压条
    box(d, wx + 6, 517, ww - 12, 12, mix(P["window"], TEXT, 0.28),
        border=mix(P["window"], TEXT, 0.40), radius=3)
    # 招牌位（窗内左上，4×2）
    sbx, sby, sbw, sbh = S.SIGNBOARD
    d.line([(sbx + 12, 8), (sbx + 12, sby)], fill=mix(TEXT, PAGE_BG, 0.35), width=2)
    d.line([(sbx + sbw - 12, 8), (sbx + sbw - 12, sby)], fill=mix(TEXT, PAGE_BG, 0.35), width=2)
    box(d, sbx, sby, sbw, sbh, P["zone_signboard"], border=mix(P["zone_signboard"], TEXT, 0.32), radius=5)
    grid(d, sbx, sby, 4, 2, P["zone_signboard"], scale=1.0)
    pill(d, sbx + sbw / 2, sby + sbh / 2, [("招牌位 4×2", 10, True, TEXT)], align="center", pad_x=6, pad_y=4)
    # 气泡
    bx, by, bw, bh = S.BUBBLE
    box(d, bx, by, bw, bh, P["bubble"], border=mix(P["bubble"], TEXT, 0.30), radius=8)
    text(d, bx + bw / 2, by + 38, "「对话气泡 540×110」", 15, TEXT, bold=True, anchor="mm")
    text(d, bx + bw / 2, by + 72, "点窗口 / 立绘推进对话 · 文字全部 overlay", 11, MUTED, anchor="mm")
    # 标签
    pill(d, wx + 132, wy + 6, [("ServiceWindowView · window_bg #2E3B36", 11.5, True, TEXT)])
    pill(d, 660, 404, [("NpcTableView · 窗口外侧（玻璃后）· NPC 18×4 · npc_table_bg", 9.5, False, TEXT)])
    text(d, px + pw - 14, py + 12, "立绘位 640×470（portrait_bg）", 13, P["btn_fg"], bold=True, anchor="ra")
    # 变体说明
    pill(d, 1322, 44, [(caption, 13, True, TEXT)], border=mix(B.TAG_BG, B.GOLD, 0.35))


def render(mode, out_name, caption):
    im = base.copy()
    d0 = ImageDraw.Draw(im)
    # 真实立绘在场时游戏会藏掉剪影占位：先把立绘位底板重画干净
    box(d0, px, py, pw, ph, P["portrait"], border=mix(P["portrait"], TEXT, 0.28), radius=6)
    w, h = char.size
    if mode == "contain":
        scale = min(pw / w, ph / h)
        nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
        fig = char.resize((nw, nh), Image.LANCZOS)
        fx, fy = px + (pw - nw) // 2, py + (ph - nh) // 2
    else:  # 宽撑满、头顶贴窗顶
        scale = pw / w
        nw, nh = pw, max(1, round(h * scale))
        fig = char.resize((nw, nh), Image.LANCZOS).crop((0, 0, nw, ph))
        fx, fy = px, py
    # 只把落进立绘位的部分贴上去
    im.paste(fig, (fx, fy), fig)
    d = ImageDraw.Draw(im)
    front_overlays(d, caption)
    out = Path(a.out_dir) / out_name
    im.save(out)
    print("saved", out, im.size, "scale=%.3f fig=%dx%d at (%d,%d)" % (scale, nw, nh, fx, fy))


render("contain", "mockup-window-A.png",
       "A · 现状（preserveAspect contain 640×470 → 实际 313×470 居中，全身入窗）")
render("cover-top", "mockup-window-B.png",
       "B · 若放大：宽撑满 640（高 960），头顶贴窗顶、只露上半身（裁到 470）")
