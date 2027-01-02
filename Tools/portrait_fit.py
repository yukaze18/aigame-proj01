# -*- coding: utf-8 -*-
"""立绘统一显示工具：量头 -> 算 zoom/dy -> 渲染 08 服务窗对照图。

子命令：
  python Tools/portrait_fit.py top  a b c            # 自动量头顶（中央 35%–65% 带宽内首个不透明行）
  python Tools/portrait_fit.py sheet a b c out.png   # 带 50px 网格的头肩测量图（4 列）
  python Tools/portrait_fit.py plan  in.csv out.json # csv(art,top,chin,zoom,dy,note) → 计划；zoom/dy 留空则按目标自动算
  python Tools/portrait_fit.py render in.json out.png [ref]  # 按计划渲染 08 服务窗对照图（可选带 heber/lune 参考）
  python Tools/portrait_fit.py measure in.json       # 打印渲染后的头顶/头高/脸宽（检查一致性）

统一口径（与已确认的 8 张一致）：
  - 渲染基准 scale = 0.55（1536 高画布）；s = 0.55 * 1536 * zoom / imgH
  - 立绘顶端 y0 = 84 + dy；头顶目标 y ≈ 96；头高（头顶→下巴）目标 ≈ 155px
  - 目标脸宽（头顶下 45%/65% 处轮廓宽）≈ 135–150px
  - zoom 是乘在全局 portrait_zoom(1.8) 上的倍率；dy 是垂直偏移（正=下）
"""
import csv
import json
import os
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "GameProj/Assets/Resources/Art/Npc_Draw"
SKETCH = ROOT / "策划/主界面组件草图/08-功能按钮与物品方案.png"
GLASS = (665, 51, 1247, 510)
TABLE_Y = 392
SCALE = 0.55
HEAD_TOP_Y = 95
CENTER_X = 956
GLASS_RGB = np.array([43, 56, 60], dtype=np.float32)   # 兜底；实际从底图玻璃区主色动态取
TINT = 0.18
TARGET_TOP = 96.0
TARGET_H = 155.0
BASE_Y0 = HEAD_TOP_Y - 20 * SCALE  # 84


def load_art(name):
    return Image.open(ART / f"{name}.png").convert("RGBA")


def auto_top(name):
    a = np.array(load_art(name))[:, :, 3] > 40
    h, w = a.shape
    band = a[:, int(w * 0.35):int(w * 0.65)]
    ys = np.where(band.any(1))[0]
    return int(ys.min()) if len(ys) else 0


def cmd_top(names):
    for n in names:
        print(f"{n}\timgH={load_art(n).height}\ttop={auto_top(n)}")


def cmd_sheet(names, out):
    CROP = (250, 0, 800, 520)
    S = 0.62
    cw, ch = int((CROP[2] - CROP[0]) * S), int((CROP[3] - CROP[1]) * S)
    cols = 4
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGB", (cw * cols, ch * rows), (50, 50, 50))
    for i, n in enumerate(names):
        im = load_art(n).crop(CROP).resize((cw, ch), Image.LANCZOS)
        cell = Image.new("RGB", (cw, ch), (60, 60, 60))
        cell.paste(im, (0, 0), im)
        d = ImageDraw.Draw(cell)
        for y in range(0, 520, 50):
            yy = int(y * S)
            d.line((0, yy, cw, yy), fill=(255, 50, 50), width=1)
            d.text((2, yy + 1), str(y), fill=(255, 255, 0))
        for x in range(250, 800, 100):
            xx = int((x - CROP[0]) * S)
            d.line((xx, 0, xx, ch), fill=(60, 160, 255), width=1)
            d.text((xx + 2, ch - 12), str(x), fill=(255, 255, 0))
        t = auto_top(n)
        d.line((0, int(t * S), cw, int(t * S)), fill=(0, 255, 0), width=1)
        d.rectangle((0, 0, 170, 14), fill=(0, 0, 0))
        d.text((3, 2), f"{n} H={load_art(n).height} top={t}", fill=(0, 255, 0))
        sheet.paste(cell, ((i % cols) * cw, (i // cols) * ch))
    sheet.save(out)
    print("saved", out, sheet.size)


def compute(art, top, chin, zoom=None, dy=None):
    im = load_art(art)
    imgH = im.height
    if not zoom:
        s = TARGET_H / max(1.0, chin - top)
        zoom = s * imgH / (SCALE * 1536)
    zoom = round(float(zoom), 3)
    s = SCALE * 1536 * zoom / imgH
    if dy is None:
        dy = int(round(TARGET_TOP - BASE_Y0 - top * s))
    return zoom, int(dy), s


def cmd_plan(csv_path, out_json):
    plan = {}
    with open(csv_path, encoding="utf-8") as f:
        for row in csv.DictReader(f):
            art = (row.get("art") or "").strip()
            if not art:
                continue
            top = int(float(row["top"])) if row.get("top") else auto_top(art)
            chin = int(float(row["chin"])) if row.get("chin") else top + 280
            zoom = float(row["zoom"]) if row.get("zoom") else None
            dy = int(float(row["dy"])) if row.get("dy") else None
            z, d, s = compute(art, top, chin, zoom, dy)
            plan[art] = {"zoom": z, "dy": d, "top": top, "chin": chin, "note": row.get("note", "")}
            print(f"{art:24s} zoom={z:.3f} dy={d:+4d}  (top={top} chin={chin} h={chin-top})")
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(plan, f, ensure_ascii=False, indent=2)
    print("saved", out_json)


def render_cells(plan, ref=True):
    base = np.array(Image.open(SKETCH).convert("RGB")).astype(np.float32)
    orig = base.copy()
    gx0, gy0, gx1, gy1 = GLASS[0] + 1, GLASS[1] + 1, GLASS[2] - 1, TABLE_Y - 1
    reg0 = orig[gy0:gy1, gx0:gx1]
    # 玻璃底色 = 玻璃区主色（草图改色后不用改脚本）；与底色不同的像素 = 反光线/标注，压回人物上方
    flat = reg0.reshape(-1, 3).astype(np.int32)
    vals, counts = np.unique(flat, axis=0, return_counts=True)
    glass_rgb = vals[counts.argmax()].astype(np.float32)
    line_mask = np.abs(reg0 - glass_rgb).sum(2) > 12
    items = []
    if ref:
        items.append(("heber", {"zoom": 1.0, "dy": 0}))
        items.append(("lune", {"zoom": 1.0, "dy": 0}))
    items += list(plan.items())
    CROP = (630, 0, 1300, 560)
    cells = []
    for name, p in items:
        arr = base.copy()
        im = load_art(name)
        zoom, dy = p["zoom"], p["dy"]
        h = 1536 * SCALE * zoom
        s = h / im.height
        w = im.width * s
        im2 = im.resize((int(round(w)), int(round(h))), Image.LANCZOS)
        px = int(round(CENTER_X - w / 2 + p.get("dx", 0)))
        py = int(round(BASE_Y0 + dy))
        p_arr = np.array(im2).astype(np.float32)
        x0, y0 = max(px, GLASS[0] + 1), max(py, GLASS[1] + 1)
        x1, y1 = min(px + im2.width, GLASS[2] - 1), min(py + im2.height, TABLE_Y - 1)
        if x1 > x0 and y1 > y0:
            crop = p_arr[y0 - py:y1 - py, x0 - px:x1 - px]
            alpha = crop[:, :, 3:4] / 255.0
            rgb = crop[:, :, :3] * (1 - TINT) + glass_rgb * TINT
            arr[y0:y1, x0:x1] = arr[y0:y1, x0:x1] * (1 - alpha) + rgb * alpha
        arr[gy0:gy1, gx0:gx1][line_mask] = orig[gy0:gy1, gx0:gx1][line_mask]
        cell = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).crop(CROP)
        d = ImageDraw.Draw(cell)
        # 目标线：头顶 96 / 下巴 251
        d.line((0, 96, cell.width, 96), fill=(0, 220, 220), width=1)
        d.line((0, 96 + 155, cell.width, 96 + 155), fill=(255, 220, 0), width=1)
        tag = f"{name} z={zoom:.2f} dy={dy:+d}" + (" REF" if name in ("heber", "lune") and ref and p.get("_ref") else "")
        d.rectangle((0, 0, 8 * len(tag) + 12, 24), fill=(0, 0, 0))
        d.text((6, 5), tag, fill=(255, 255, 0))
        cells.append(cell)
    return cells


def cmd_render(plan_json, out, ref=False):
    plan = json.load(open(plan_json, encoding="utf-8"))
    cells = render_cells(plan, ref=ref)
    cols = 4
    cw, ch = cells[0].width, cells[0].height
    sheet = Image.new("RGB", (cw * cols, ch * ((len(cells) + cols - 1) // cols)), (25, 25, 25))
    for i, c in enumerate(cells):
        sheet.paste(c, ((i % cols) * cw, (i // cols) * ch))
    sheet.save(out)
    print("saved", out, sheet.size)


def cmd_measure(plan_json):
    plan = json.load(open(plan_json, encoding="utf-8"))
    print(f"{'art':24s} {'zoom':>5s} {'dy':>4s} {'top_y':>6s} {'head_h':>6s} {'w45':>5s} {'w65':>5s}")
    for art, p in plan.items():
        im = load_art(art)
        a = np.array(im)[:, :, 3] > 40
        h_img, w_img = a.shape
        s = SCALE * 1536 * p["zoom"] / h_img
        top, chin = p["top"], p["chin"]
        top_y = BASE_Y0 + p["dy"] + top * s
        head_h = (chin - top) * s
        ws = []
        for frac in (0.45, 0.65):
            row = int(top + (chin - top) * frac)
            row = max(0, min(h_img - 1, row))
            xs = np.where(a[row])[0]
            ws.append(int((xs.max() - xs.min() + 1) * s) if len(xs) else 0)
        print(f"{art:24s} {p['zoom']:5.2f} {p['dy']:+4d} {top_y:6.1f} {head_h:6.1f} {ws[0]:5d} {ws[1]:5d}")


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return
    cmd, args = sys.argv[1], sys.argv[2:]
    if cmd == "top":
        cmd_top(args)
    elif cmd == "sheet":
        cmd_sheet(args[:-1], args[-1])
    elif cmd == "plan":
        cmd_plan(args[0], args[1])
    elif cmd == "render":
        cmd_render(args[0], args[1], ref=(len(args) > 2 and args[2] == "ref"))
    elif cmd == "measure":
        cmd_measure(args[0])
    else:
        print(__doc__)


if __name__ == "__main__":
    main()
