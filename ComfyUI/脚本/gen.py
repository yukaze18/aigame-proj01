#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
统一出图入口 —— 风格一致性的工程保证。

为什么要有这个脚本（而不是每次手搓 workflow）：
  1. 模型 / 采样参数 / 风格尾缀 / LoRA 清单 **全部冻结在这里**，出图不可能"手滑改了参数"
  2. **自动写 record.json**（含中文提示词），不可能忘记记录
  3. 内容和风格**分开传**：你只描述内容，风格尾缀由脚本统一追加 → 立绘和背景天然同风格

用法：
  python gen.py --zh "一位年轻女商人的全身立绘，站在柜台前" \
                --en "full-length character illustration of a young female merchant" \
                --size 1024x1536 --seed 20261203 --tag customer01
"""
import argparse, json, os, sys, time, urllib.request, urllib.parse

BASE = "http://192.168.1.101:8188"
OUT = r"G:/AIGame_Proj01/_linkcheck/comfy-out"

# ============================================================================
# ★ 冻结区：项目期间不要改。要改必须先在本文件顶部记一行"何时改、为什么"
#   （改参数 = 全库画风漂移，必须整批重出，不能只改新图）
# ============================================================================
MODEL = "Krea-2-Turbo-Q4_K_S-4.27bpw.gguf"
CLIP = "qwen3vl_4b_fp8_scaled.safetensors"
CLIP_TYPE = "krea2"
VAE = "qwen_image_vae.safetensors"
STEPS, CFG, SAMPLER, SCHED, SHIFT = 8, 1.0, "euler", "simple", 3.0

# ★ 风格尾缀（唯一一串，只描述"画风"，不描述内容）
STYLE_EN = "painterly Japanese fantasy illustration, muted gouache palette, soft rim light, hand-painted texture"
STYLE_ZH = "手绘日式奇幻插画，柔和的水粉色调（muted gouache palette），柔和的轮廓光（soft rim light），手绘质感"

# ★ 像素段（§5.7 三层配方的第②层，原样照抄，不能省）
PIXEL_EN = (", 16-bit pixel art, retro game sprite, hard pixel edges, no anti-aliasing, "
            "dot-matrix dithering, limited 16-color palette")
PIXEL_ZH = "，16 位像素美术、复古游戏精灵、硬像素边缘、无抗锯齿、点阵抖动、限色 16 色"

# ★ 立绘必须"剪影不贴边"（§5.2）：否则透明 PNG 边缘是直线，合成会露方块切边
MARGIN_EN = ", the whole silhouette stays inside the frame with empty margin around it, nothing touching the image edges"
MARGIN_ZH = "，人物剪影不贴画布边缘、四周留白充足"

# ★ 固定反向词（注意：CFG 1 下它不生效，所有"不要 XX"必须写进正向内容里；这里只为记录完整）
NEG_EN = "lowres, bad anatomy, bad hands, extra fingers, fused fingers, text, watermark, signature, blurry"
NEG_ZH = "低分辨率、糟糕的人体结构、糟糕的手、多余手指、粘连手指、文字、水印、签名、模糊"

# ★ LoRA 白名单：2026-12-08 定稿为 dotmatrix@1.0（立绘标准档，见 §5.8）
LORA = "krea2_dotmatrix.safetensors"
LORA_STRENGTH = 1.0
# 改动历史：
#   2026-12-05  冻结为零 LoRA（风格基准＝纯提示词）
#   2026-12-08  改为 dotmatrix@1.0 ＋ 像素段 ＋ 剪影留白（用户认可的立绘标准；**立绘不做后处理**）
# ★ 装配改动历史（提示词怎么拼，也会改变画风，所以同样记在这里）
#   2026-12-09  新增 `--no-style`：**立绘档不追加风格尾缀**。
#     起因：立绘被判"没有像素感"。根因＝STYLE_EN 里的 painterly / muted gouache palette /
#     hand-painted texture 与像素段**对打**，而像素段排在最后一名，压不住。
#     依据：上一个正式立绘（Npc_Draw/mira.png 的母图 20261207-1923_matrix-s1.0-raw.png）
#     的装配是 `CONTENT + PIXEL`（见 _linkcheck/matrix_sweep.py 第 57 行），**本来就没有尾缀**。
#     默认行为不变 → 背景 / 宝物照旧追加尾缀。
# ============================================================================


def assemble(zh, en, no_style=False):
    """把「内容段」拼成最终正向词。内容段＝唯一变量，其余段一律由本函数追加。

    no_style=True → 立绘标准档：**不追加风格尾缀**（与上一个正式立绘母图一致）。
    默认 False → 背景 / 宝物：追加风格尾缀（保持全项目原来的行为）。
    """
    if no_style:
        return (en.rstrip(" ,") + MARGIN_EN + PIXEL_EN,
                zh.rstrip("，, ") + MARGIN_ZH + PIXEL_ZH)
    return (en.rstrip(" ,") + MARGIN_EN + ", " + STYLE_EN + PIXEL_EN,
            zh.rstrip("，, ") + MARGIN_ZH + "，" + STYLE_ZH + PIXEL_ZH)

def j(p, t=180):
    with urllib.request.urlopen(BASE + p, timeout=t) as r:
        return json.loads(r.read())

def post(p, payload, t=180):
    req = urllib.request.Request(BASE + p, data=json.dumps(payload).encode(),
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=t) as r:
        return json.loads(r.read())

def build(w, h, seed, pos, neg):
    wf = {
        "u": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": MODEL}},
        "c0": {"class_type": "CLIPLoader", "inputs": {"clip_name": CLIP, "type": CLIP_TYPE}},
        "v": {"class_type": "VAELoader", "inputs": {"vae_name": VAE}},
    }
    if LORA:
        wf["l"] = {"class_type": "LoraLoader", "inputs": {"lora_name": LORA, "strength_model": LORA_STRENGTH,
                                                          "strength_clip": LORA_STRENGTH,
                                                          "model": ["u", 0], "clip": ["c0", 0]}}
        m, c = ["l", 0], ["l", 1]
    else:
        m, c = ["u", 0], ["c0", 0]
    wf.update({
        "ms": {"class_type": "ModelSamplingAuraFlow", "inputs": {"shift": SHIFT, "model": m}},
        "pos": {"class_type": "CLIPTextEncode", "inputs": {"text": pos, "clip": c}},
        "neg": {"class_type": "CLIPTextEncode", "inputs": {"text": neg, "clip": c}},
        "lat": {"class_type": "EmptySD3LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "ks": {"class_type": "KSampler", "inputs": {"seed": seed, "steps": STEPS, "cfg": CFG,
               "sampler_name": SAMPLER, "scheduler": SCHED, "denoise": 1.0,
               "model": ["ms", 0], "positive": ["pos", 0], "negative": ["neg", 0], "latent_image": ["lat", 0]}},
        "dec": {"class_type": "VAEDecode", "inputs": {"samples": ["ks", 0], "vae": ["v", 0]}},
        "save": {"class_type": "SaveImage", "inputs": {"filename_prefix": "gen", "images": ["dec", 0]}},
    })
    return wf

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--zh", required=True, help="中文内容描述（不含风格尾缀，脚本会追加）")
    ap.add_argument("--en", required=True, help="英文内容描述（不含风格尾缀，脚本会追加）")
    ap.add_argument("--size", default="1024x1536")
    ap.add_argument("--seed", type=int, default=20261203)
    ap.add_argument("--tag", required=True, help="产出文件名后缀，如 customer01")
    ap.add_argument("--no-style", action="store_true",
                    help="立绘标准档：不追加风格尾缀（与上一个正式立绘母图同装配）；背景/宝物不要加这个开关")
    a = ap.parse_args()

    w, h = (int(x) for x in a.size.lower().split("x"))
    pos_en, pos_zh = assemble(a.zh, a.en, no_style=a.no_style)

    print("=" * 64, flush=True)
    print("中文正向：%s" % pos_zh, flush=True)
    print("英文正向：%s" % pos_en, flush=True)
    print("反向    ：%s" % NEG_EN, flush=True)
    print("-" * 64, flush=True)
    print("模型 %s | %s | %s | %d 步 / CFG %.1f / %s+%s / shift %.1f | %dx%d | seed %d"
          % (MODEL, CLIP, VAE, STEPS, CFG, SAMPLER, SCHED, SHIFT, w, h, a.seed), flush=True)
    print("LoRA  ：%s" % (LORA or "（冻结为零 —— 风格基准不使用 LoRA）"), flush=True)
    print("装配  ：%s" % ("立绘档 —— **不追加风格尾缀**（--no-style）"
                          if a.no_style else "默认 —— 追加风格尾缀"), flush=True)

    t0 = time.time()
    res = post("/prompt", {"prompt": build(w, h, a.seed, pos_en, NEG_EN), "client_id": "dsh-gen"})
    pid = res.get("prompt_id")
    print("已提交:", pid, "| node_errors:", res.get("node_errors"), flush=True)
    img = None
    for i in range(300):
        time.sleep(5)
        hist = j("/history/" + pid, 30)
        if pid in hist:
            rec = hist[pid]
            stt = rec.get("status") or {}
            print("%.0f 秒 | status=%s" % (time.time() - t0, stt.get("status_str")), flush=True)
            if stt.get("status_str") == "error":
                for kind, pl in (stt.get("messages") or []):
                    if kind == "execution_error":
                        print("!!", pl.get("node_type"), pl.get("exception_type"),
                              str(pl.get("exception_message"))[:300], flush=True)
            imgs = [no["images"][0] for no in (rec.get("outputs") or {}).values() if "images" in no]
            img = imgs[0] if imgs else None
            break
        if i % 12 == 11:
            print("...%ds" % ((i + 1) * 5), flush=True)
    if not img:
        print("未取得图片", flush=True); return 2

    q = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img.get("subfolder", ""),
                                "type": img.get("type", "output")})
    body = urllib.request.urlopen(BASE + "/view?" + q, timeout=180).read()
    os.makedirs(OUT, exist_ok=True)
    png = os.path.join(OUT, "%s.png" % a.tag)
    open(png, "wb").write(body)

    recd = {
        "date": time.strftime("%Y-%m-%d %H:%M"),
        "channel": "local-comfyui",
        "model": MODEL, "clip": CLIP, "clip_type": CLIP_TYPE, "vae": VAE,
        "lora": LORA, "lora_strength": LORA_STRENGTH,
        "seed": a.seed, "steps": STEPS, "cfg": CFG, "sampler": "%s/%s" % (SAMPLER, SCHED), "shift": SHIFT,
        "size": "%dx%d" % (w, h),
        "style_suffix_applied": (not a.no_style),
        "assembled_as": ("CONTENT + MARGIN + PIXEL" if a.no_style
                         else "CONTENT + MARGIN + STYLE + PIXEL"),
        "style_suffix_en": STYLE_EN, "style_suffix_zh": STYLE_ZH,
        "content_en": a.en, "content_zh": a.zh,
        "positive_en": pos_en, "positive_zh": pos_zh,
        "negative_en": NEG_EN, "negative_zh": NEG_ZH,
        "output": img["filename"], "local": png, "seconds": round(time.time() - t0),
    }
    with open(os.path.join(OUT, "%s.record.json" % a.tag), "w", encoding="utf-8") as f:
        json.dump(recd, f, ensure_ascii=False, indent=1)
    print("产出: %s (%d bytes)" % (png, len(body)), flush=True)
    print("记录: %s.record.json（含中文提示词）" % a.tag, flush=True)
    print("用时: %.0f 秒" % (time.time() - t0), flush=True)
    return 0

if __name__ == "__main__":
    sys.exit(main())
