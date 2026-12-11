#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
局部重绘（inpaint）—— **只改一处，遮罩外一个像素都不动**。

为什么需要它：
  文生图（gen.py）做不到"基于某张、只改一处"。实测：只改一句提示词（包 / 法杖），
  全画幅就有 22–30% 像素偏移，**连没改的地方（头脸）也跟着变 21%**。
  本工具用「遮罩重绘 + 遮罩合成」解决：遮罩外的像素是**从底图直接复制**的，
  不是靠模型"尽量不改" → 自检会打印「遮罩外最大像素差」，**必须是 0**。

★ 本人是 2026-12-10 明确要求：**遇到"基于某张、只改某处"的需求要主动建议走这条**（效果他认可）。

用法：
  python ComfyUI/脚本/inpaint_one.py --base 20261210-0942_lune-v1.png \
      --box 232,728,470,1118 \
      --zh "<改后的中文内容段>" --en "<改后的英文内容段>" --tag lune-inpaint2

说明：
  · --box x0,y0,x1,y1 是要重画的范围（原图像素）。**先用带刻度的放大图圈准**，再跑。
  · --zh/--en 给**整段内容段**（不是只给改的那句）——与底图那张只差要改的地方，
    这样重画出来的那块才和周围同风格。
  · 参数（模型 / LoRA@1.0 / 8步 / CFG 1.0 / euler+simple / shift 3 / 尺寸）**全部沿用 gen.py 冻结区**；
    种子默认读底图同名 record.json 里的那颗（读不到才用 20261210）。
  · 仍会追加「剪影留白 ＋ 像素段」，**不追加风格尾缀**（与立绘档一致）。

★ 与"立绘不做后处理"的关系：这是那条规矩的**唯一例外**，且**只用于"局部改一处"**；
  新角色从零出图仍然走 gen.py 冻结配方。
"""
import argparse, json, os, sys, time, uuid, urllib.request, urllib.parse

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen  # 复用冻结区常量

OUT = gen.OUT if hasattr(gen, "OUT") else r"G:/AIGame_Proj01/_linkcheck/comfy-out"


def upload(path, name):
    b = "----dsh" + uuid.uuid4().hex
    data = open(path, "rb").read()
    parts = [("--%s\r\nContent-Disposition: form-data; name=\"image\"; filename=\"%s\"\r\n"
              "Content-Type: image/png\r\n\r\n" % (b, name)).encode() + data + b"\r\n"]
    for k, v in (("overwrite", "true"), ("type", "input"), ("subfolder", "")):
        parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"\r\n\r\n%s\r\n" % (b, k, v)).encode())
    parts.append(("--%s--\r\n" % b).encode())
    req = urllib.request.Request(gen.BASE + "/upload/image", data=b"".join(parts),
                                 headers={"Content-Type": "multipart/form-data; boundary=%s" % b})
    with urllib.request.urlopen(req, timeout=180) as r:
        return json.loads(r.read())


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--base", required=True, help="comfy-out 里的底图文件名（画幅 1024x1536）")
    ap.add_argument("--box", required=True, action="append",
                    help="重画范围 x0,y0,x1,y1（原图像素）；**可重复给多个框，取并集**")
    ap.add_argument("--zh", required=True, help="改后的中文内容段（整段）")
    ap.add_argument("--en", required=True, help="改后的英文内容段（整段）")
    ap.add_argument("--tag", required=True, help="产出名（不带扩展名）")
    ap.add_argument("--seed", type=int, default=None, help="默认读底图同名 record 里的种子")
    ap.add_argument("--grow", type=int, default=6, help="遮罩外扩像素（默认 6）")
    ap.add_argument("--feather", type=int, default=8, help="遮罩羽化像素（默认 8）")
    a = ap.parse_args()

    from PIL import Image
    import numpy as np

    base = os.path.join(OUT, a.base)
    assert os.path.exists(base), "找不到底图: %s" % base
    boxes = [tuple(int(v) for v in b.split(",")) for b in a.box]
    for b in boxes:
        assert len(b) == 4, "框要写成 x0,y0,x1,y1：%r" % (b,)
    x0, y0, x1, y1 = boxes[0]                      # 兼容只给一个框的旧用法
    seed = a.seed
    if seed is None:
        rec = os.path.join(OUT, os.path.splitext(a.base)[0] + ".record.json")
        seed = json.load(open(rec, encoding="utf-8")).get("seed", 20261210) if os.path.exists(rec) else 20261210

    # 遮罩图（白＝重画）
    W, H = Image.open(base).size
    mask = Image.new("RGB", (W, H), (0, 0, 0))
    for (bx0, by0, bx1, by1) in boxes:             # 多个框 → 并集
        for x in range(max(0, bx0), min(W, bx1)):
            for y in range(max(0, by0), min(H, by1)):
                mask.putpixel((x, y), (255, 255, 255))
    mpath = os.path.join(OUT, "_inpaint-mask-%s.png" % a.tag)
    mask.save(mpath)

    pos = a.en.rstrip(" ,") + gen.MARGIN_EN + gen.PIXEL_EN
    print("=" * 74)
    print("底图  : %s (%dx%d)" % (a.base, W, H))
    print("遮罩框: %s ｜ grow %d ｜ feather %d ｜ 种子 %d" % (a.box, a.grow, a.feather, seed))
    print("中文正向: %s" % (a.zh.rstrip("，, ") + gen.MARGIN_ZH + gen.PIXEL_ZH)[:200], "...")
    print("英文正向: %s" % pos[:200], "...")
    print("模型 %s ｜ LoRA %s @ %.1f ｜ %d步/CFG %.1f/%s+%s/shift %.1f ｜ %dx%d（全沿用冻结区）"
          % (gen.MODEL, gen.LORA, gen.LORA_STRENGTH, gen.STEPS, gen.CFG, gen.SAMPLER, gen.SCHED, gen.SHIFT, W, H))
    print("=" * 74, flush=True)

    src_name, msk_name = "_inpaint-src-%s.png" % a.tag, "_inpaint-maskup-%s.png" % a.tag
    print("上传底图:", upload(base, src_name))
    print("上传遮罩:", upload(mpath, msk_name))

    wf = {
        "img": {"class_type": "LoadImage", "inputs": {"image": src_name, "upload": "image"}},
        "msk": {"class_type": "LoadImageMask", "inputs": {"image": msk_name, "channel": "red"}},
        "grow": {"class_type": "GrowMask", "inputs": {"mask": ["msk", 0], "expand": a.grow, "tapered_corners": True}},
        "feat": {"class_type": "FeatherMask", "inputs": {"mask": ["grow", 0], "left": a.feather, "top": a.feather,
                                                         "right": a.feather, "bottom": a.feather}},
        "u": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": gen.MODEL}},
        "c0": {"class_type": "CLIPLoader", "inputs": {"clip_name": gen.CLIP, "type": gen.CLIP_TYPE}},
        "v": {"class_type": "VAELoader", "inputs": {"vae_name": gen.VAE}},
        "l": {"class_type": "LoraLoader", "inputs": {"lora_name": gen.LORA, "strength_model": gen.LORA_STRENGTH,
                                                     "strength_clip": gen.LORA_STRENGTH, "model": ["u", 0], "clip": ["c0", 0]}},
        "ms": {"class_type": "ModelSamplingAuraFlow", "inputs": {"shift": gen.SHIFT, "model": ["l", 0]}},
        "pos": {"class_type": "CLIPTextEncode", "inputs": {"text": pos, "clip": ["l", 1]}},
        "neg": {"class_type": "CLIPTextEncode", "inputs": {"text": gen.NEG_EN, "clip": ["l", 1]}},
        "enc": {"class_type": "VAEEncode", "inputs": {"pixels": ["img", 0], "vae": ["v", 0]}},
        "sm": {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["enc", 0], "mask": ["feat", 0]}},
        "ks": {"class_type": "KSampler", "inputs": {"seed": seed, "steps": gen.STEPS, "cfg": gen.CFG,
               "sampler_name": gen.SAMPLER, "scheduler": gen.SCHED, "denoise": 1.0,
               "model": ["ms", 0], "positive": ["pos", 0], "negative": ["neg", 0], "latent_image": ["sm", 0]}},
        "dec": {"class_type": "VAEDecode", "inputs": {"samples": ["ks", 0], "vae": ["v", 0]}},
        # ★ 关键：遮罩外从底图直接取像素 → "其他一个像素都不动"是数学保证
        "comp": {"class_type": "ImageCompositeMasked", "inputs": {"destination": ["img", 0], "source": ["dec", 0],
                 "x": 0, "y": 0, "resize_source": False, "mask": ["feat", 0]}},
        "save": {"class_type": "SaveImage", "inputs": {"filename_prefix": "inp_" + a.tag, "images": ["comp", 0]}},
    }
    t0 = time.time()
    res = gen.post("/prompt", {"prompt": wf, "client_id": "dsh-inpaint"})
    pid = res.get("prompt_id")
    print("已提交:", pid, "| node_errors:", res.get("node_errors"), flush=True)
    img = None
    for i in range(240):
        time.sleep(5)
        hist = gen.j("/history/" + pid, 30)
        if pid in hist:
            rec = hist[pid]
            stt = rec.get("status") or {}
            print("%.0f 秒 | status=%s" % (time.time() - t0, stt.get("status_str")), flush=True)
            if stt.get("status_str") == "error":
                for kind, pl in (stt.get("messages") or []):
                    if kind == "execution_error":
                        print("!!", pl.get("node_type"), pl.get("exception_type"),
                              str(pl.get("exception_message"))[:400], flush=True)
            imgs = [no["images"][0] for no in (rec.get("outputs") or {}).values() if "images" in no]
            img = imgs[0] if imgs else None
            break
    if not img:
        print("未取得图片"); return 2
    q = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img.get("subfolder", ""),
                                "type": img.get("type", "output")})
    body = urllib.request.urlopen(gen.BASE + "/view?" + q, timeout=180).read()
    png = os.path.join(OUT, a.tag + ".png")
    open(png, "wb").write(body)

    # ---- 自检：遮罩外必须与底图完全相同（留 20px 余量）----
    A = np.asarray(Image.open(base).convert("RGB")).astype(int)
    B = np.asarray(Image.open(png).convert("RGB")).astype(int)
    d = np.abs(A - B).max(axis=2)
    inside = np.zeros(d.shape, bool)
    for (bx0, by0, bx1, by1) in boxes:
        m = a.grow + a.feather + 6
        inside[max(0, by0 - m):by1 + m, max(0, bx0 - m):bx1 + m] = True
    out_max, out_cnt = int(d[~inside].max()), int((d[~inside] > 0).sum())
    print("★ 自检：遮罩外最大像素差 = %d ；遮罩外有差异的像素 = %d  （必须都是 0）" % (out_max, out_cnt))
    print("★ 自检：遮罩内显著差异占比 = %.1f%%" % ((d[inside] > 24).mean() * 100))
    if out_max != 0 or out_cnt != 0:
        print("!! 遮罩外被改动了，**不要用这张**"); return 3

    json.dump({
        "date": time.strftime("%Y-%m-%d %H:%M"), "channel": "local-comfyui",
        "op": "局部重绘（inpaint）：基于底图只改一处，遮罩外保真",
        "base_image": a.base, "seed": seed, "mask_box_xyxy": [x0, y0, x1, y1],
        "grow": a.grow, "feather": a.feather,
        "model": gen.MODEL, "clip": gen.CLIP, "clip_type": gen.CLIP_TYPE, "vae": gen.VAE,
        "lora": gen.LORA, "lora_strength": gen.LORA_STRENGTH,
        "steps": gen.STEPS, "cfg": gen.CFG, "sampler": "%s/%s" % (gen.SAMPLER, gen.SCHED),
        "shift": gen.SHIFT, "size": "%dx%d" % (W, H),
        "workflow": "LoadImage+LoadImageMask→GrowMask→FeatherMask→VAEEncode→SetLatentNoiseMask→"
                    "KSampler(denoise 1.0)→VAEDecode→ImageCompositeMasked(destination=底图)→SaveImage",
        "content_zh": a.zh, "content_en": a.en, "positive_en": pos, "negative_en": gen.NEG_EN,
        "selfcheck_outside_mask_maxdiff": out_max, "selfcheck_outside_mask_changed_px": out_cnt,
        "local": png, "seconds": round(time.time() - t0),
    }, open(os.path.join(OUT, a.tag + ".record.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("产出:", png)
    print("记录:", a.tag + ".record.json")
    return 0


if __name__ == "__main__":
    sys.exit(main())
