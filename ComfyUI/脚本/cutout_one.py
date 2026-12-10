#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
抠图 + 质检（可复用，接在 gen.py 后面用）。

★ 2026-12-10 用户定：**柜台合成图 / 透明预览默认不做**——要就自己加 `--previews`。
  （原来默认会出这两张，本人明确"以后都不用合成图了，除非我要求"）
  站位那套参数（--bg / --y0 / --fig / --head）只有加 `--previews` 时才用得上。

用法：
  python cutout_one.py <tag>                 # 只出 立绘透明-<tag>.png ＋ 质检 ＋ 记录
  python cutout_one.py <tag> --previews      # 额外出 合成-柜台-<tag>.png / 透明预览-<tag>.png
  例：python cutout_one.py hero01
       → 读 _linkcheck/comfy-out/hero01.png
"""
import argparse, json, os, sys, time, urllib.request, urllib.parse, uuid
from PIL import Image, ImageDraw

BASE = "http://192.168.1.101:8188"
OUT = r"G:/AIGame_Proj01/_linkcheck/comfy-out"

def j(p, t=180):
    with urllib.request.urlopen(BASE + p, timeout=t) as r:
        return json.loads(r.read())

def post(p, payload, t=180):
    req = urllib.request.Request(BASE + p, data=json.dumps(payload).encode(),
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=t) as r:
        return json.loads(r.read())

def upload(path, name=None):
    b = "----dsh" + uuid.uuid4().hex
    fn = name or os.path.basename(path)
    data = open(path, "rb").read()
    parts = [("--%s\r\nContent-Disposition: form-data; name=\"image\"; filename=\"%s\"\r\n"
              "Content-Type: image/png\r\n\r\n" % (b, fn)).encode() + data + b"\r\n"]
    for k, v in (("overwrite", "true"), ("type", "input"), ("subfolder", "")):
        parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"\r\n\r\n%s\r\n" % (b, k, v)).encode())
    parts.append(("--%s--\r\n" % b).encode())
    req = urllib.request.Request(BASE + "/upload/image", data=b"".join(parts),
                                 headers={"Content-Type": "multipart/form-data; boundary=%s" % b})
    with urllib.request.urlopen(req, timeout=180) as r:
        return json.loads(r.read())

ap = argparse.ArgumentParser()
ap.add_argument("tag")
ap.add_argument("--previews", action="store_true",
                help="额外出「合成-柜台 / 透明预览」两张图。**默认不做**（本人 2026-12-10 定，除非他要求）")
ap.add_argument("--bg", default="20261203-2141_shopbg-01.png")
ap.add_argument("--y0", type=float, default=0.55)
ap.add_argument("--fig", type=float, default=1.06)
ap.add_argument("--head", type=float, default=0.14)
a = ap.parse_args()

src = os.path.join(OUT, "%s.png" % a.tag)
assert os.path.exists(src), "找不到源图: %s" % src

print("=== 1) 上传 + 抠图 ===", flush=True)
print("  ", upload(src), flush=True)
wf = {
    "1": {"class_type": "LoadImage", "inputs": {"image": os.path.basename(src)}},
    "2": {"class_type": "RMBG", "inputs": {"image": ["1", 0], "model": "RMBG-2.0", "background": "Alpha",
                                           "sensitivity": 1.0, "process_res": 1024, "refine_foreground": True,
                                           "mask_blur": 0, "mask_offset": 0, "invert_output": False}},
    "3": {"class_type": "SaveImage", "inputs": {"filename_prefix": "cut_" + a.tag, "images": ["2", 0]}},
}
t0 = time.time()
res = post("/prompt", {"prompt": wf, "client_id": "dsh-cut"})
pid = res.get("prompt_id")
print("  提交:", pid, "| node_errors:", res.get("node_errors"), flush=True)
cut = None
for i in range(240):
    time.sleep(5)
    hist = j("/history/" + pid, 30)
    if pid in hist:
        rec = hist[pid]
        stt = rec.get("status") or {}
        print("  %.0f 秒 | status=%s" % (time.time() - t0, stt.get("status_str")), flush=True)
        if stt.get("status_str") == "error":
            for kind, pl in (stt.get("messages") or []):
                if kind == "execution_error":
                    print("  !!", pl.get("node_type"), pl.get("exception_type"),
                          str(pl.get("exception_message"))[:400], flush=True)
        imgs = [no["images"][0] for no in (rec.get("outputs") or {}).values() if "images" in no]
        if imgs:
            im = imgs[0]
            q = urllib.parse.urlencode({"filename": im["filename"], "subfolder": im.get("subfolder", ""),
                                        "type": im.get("type", "output")})
            body = urllib.request.urlopen(BASE + "/view?" + q, timeout=180).read()
            cut = os.path.join(OUT, "立绘透明-%s.png" % a.tag)
            open(cut, "wb").write(body)
            print("  已下载:", cut, len(body), "bytes", flush=True)
        break
if not cut:
    print("抠图失败", flush=True); sys.exit(2)

print("=== 2) 质检（内部空洞 / alpha） ===", flush=True)
im = Image.open(cut).convert("RGBA")
W, H = im.size
al = im.getchannel("A")
m = al.point(lambda v: 255 if v >= 128 else 0)
opaque = sum(1 for v in m.getdata() if v == 255)
for pt in ((0, 0), (W - 1, 0), (0, H - 1), (W - 1, H - 1)):
    if m.getpixel(pt) == 0:
        ImageDraw.floodfill(m, pt, 128, thresh=0)
for x in range(W):
    for y in (0, H - 1):
        if m.getpixel((x, y)) == 0:
            ImageDraw.floodfill(m, (x, y), 128, thresh=0)
for y in range(H):
    for x in (0, W - 1):
        if m.getpixel((x, y)) == 0:
            ImageDraw.floodfill(m, (x, y), 128, thresh=0)
holes = sum(1 for v in m.getdata() if v == 0)
total = W * H
bbox = al.getbbox()
print("  alpha范围=%s | 不透明 %.1f%% | **内部空洞 %.3f%% (%d 像素)**"
      % (al.getextrema(), opaque * 100.0 / total, holes * 100.0 / total, holes), flush=True)
print("  包围盒:", bbox, "→ 高 %d / 宽 %d" % (bbox[3] - bbox[1], bbox[2] - bbox[0]), flush=True)

print("=== 3) 柜台合成 / 透明预览 ===", flush=True)
comp = prev = None
if a.previews:
    bg = Image.open(os.path.join(OUT, a.bg)).convert("RGBA")
    BW, BH = bg.size
    H2 = int(BH * a.fig)
    W2 = int(im.size[0] * H2 / im.size[1])
    fig = im.resize((W2, H2), Image.LANCZOS)
    canvas = bg.copy()
    canvas.alpha_composite(fig, ((BW - W2) // 2, int(BH * a.head)))
    Y0 = int(BH * a.y0)
    canvas.paste(bg.crop((0, Y0, BW, BH)), (0, Y0))
    comp = os.path.join(OUT, "合成-柜台-%s.png" % a.tag)
    canvas.convert("RGB").save(comp)
    print("  ", comp, canvas.size, flush=True)

    tile = Image.new("RGBA", im.size, (255, 255, 255, 255))
    s = 40
    for y in range(0, H, s):
        for x in range(0, W, s):
            if ((x // s) + (y // s)) % 2:
                tile.paste((200, 200, 206, 255), (x, y, min(x + s, W), min(y + s, H)))
    tile.alpha_composite(im)
    prev = os.path.join(OUT, "透明预览-%s.png" % a.tag)
    tile.convert("RGB").save(prev)
    print("  ", prev, flush=True)
else:
    print("  已跳过（**默认不做合成图**；要就加 --previews）", flush=True)

rec = {"date": time.strftime("%Y-%m-%d %H:%M"), "channel": "local-comfyui", "op": "抠图（背景移除）",
       "node": "RMBG", "model": "RMBG-2.0", "background": "Alpha", "process_res": 1024,
       "refine_foreground": True, "sensitivity": 1.0, "source": "%s.png" % a.tag,
       "output": cut, "alpha_range": list(al.getextrema()),
       "opaque_pct": round(opaque * 100.0 / total, 2), "holes_pct": round(holes * 100.0 / total, 3),
       "bbox": list(bbox), "previews": bool(a.previews)}
if comp:
    rec["composite"] = comp
    rec["composite_params"] = {"bg": a.bg, "fig_scale": a.fig, "head_y": a.head, "occlusion_y0": a.y0}
with open(os.path.join(OUT, "立绘透明-%s.record.json" % a.tag), "w", encoding="utf-8") as f:
    json.dump(rec, f, ensure_ascii=False, indent=1)
print("  记录:", "立绘透明-%s.record.json" % a.tag, flush=True)
