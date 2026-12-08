#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
一个角色随机出 N 张（默认 3），全部抠图，拼成"N 选 1"对比图。

规矩（2026-12-04 定）：**每个角色随机出 3 张 → 人来选 1 张。**

用法：
  python gen_variants.py --en-name mira --n 3 --size 1024x1536 \
      --zh "<内容zh>" --en "<内容en>"
产出：
  mira-v1.png / mira-v2.png / mira-v3.png        （原图，带 record）
  立绘透明-mira-v1.png …                          （抠图，带 record）
  选图-mira.png                                   （3 张并排 + 种子号，供人选）
"""
import argparse, json, os, random, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = r"G:/AIGame_Proj01/_linkcheck/comfy-out"

ap = argparse.ArgumentParser()
ap.add_argument("--en-name", required=True)
ap.add_argument("--zh", required=True)
ap.add_argument("--en", required=True)
ap.add_argument("--n", type=int, default=3)
ap.add_argument("--size", default="1024x1536")
ap.add_argument("--seed-base", type=int, default=0, help="0=随机")
a = ap.parse_args()

random.seed()
seeds = [a.seed_base + i if a.seed_base else random.randint(100000, 9999999) for i in range(a.n)]
print("=" * 66, flush=True)
print("角色 %s ｜ 出 %d 张 ｜ 种子 %s" % (a.en_name, a.n, seeds), flush=True)
print("=" * 66, flush=True)

tags = []
for i, sd in enumerate(seeds, 1):
    tag = "%s-v%d" % (a.en_name, i)
    print("\n>>> [%d/%d] %s  seed=%d" % (i, a.n, tag, sd), flush=True)
    r = subprocess.run([sys.executable, os.path.join(HERE, "gen.py"),
                        "--zh", a.zh, "--en", a.en, "--size", a.size,
                        "--seed", str(sd), "--tag", tag], cwd=HERE)
    if r.returncode != 0:
        print("   出图失败，跳过", flush=True); continue
    print("--- 抠图 %s" % tag, flush=True)
    r2 = subprocess.run([sys.executable, os.path.join(HERE, "cutout_one.py"), tag], cwd=HERE)
    if r2.returncode != 0:
        print("   抠图失败", flush=True)
    tags.append(tag)

# 写"选图"索引
idx = {"date": time.strftime("%Y-%m-%d %H:%M"), "character_en": a.en_name, "n": a.n,
       "seeds": seeds, "tags": tags, "content_zh": a.zh, "content_en": a.en,
       "rule": "每个角色随机出 3 张、由人选 1 张（2026-12-04 定）"}
with open(os.path.join(OUT, "选图-%s.json" % a.en_name), "w", encoding="utf-8") as f:
    json.dump(idx, f, ensure_ascii=False, indent=1)

# 拼"N 选 1"对比图（用原图，人看得最清楚）
ims = []
for i, tag in enumerate(tags):
    p = os.path.join(OUT, "%s.png" % tag)
    if os.path.exists(p):
        ims.append(("seed %d" % seeds[i], Image.open(p).convert("RGB")))
if ims:
    tw = 400
    th = int(ims[0][1].size[1] * tw / ims[0][1].size[0])
    sheet = Image.new("RGB", (len(ims) * (tw + 8) + 8, th + 34), (20, 20, 24))
    d = ImageDraw.Draw(sheet); f = ImageFont.load_default()
    for i, (lab, im) in enumerate(ims):
        x = 8 + i * (tw + 8)
        sheet.paste(im.resize((tw, th), Image.LANCZOS), (x, 8))
        d.text((x + 4, th + 16), lab, fill=(240, 240, 240), font=f)
    sheet.save(os.path.join(OUT, "选图-%s.png" % a.en_name))
    print("\n选图: %s" % os.path.join(OUT, "选图-%s.png" % a.en_name), flush=True)
print("完成：%s" % a.en_name, flush=True)
