#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
入库 ＋ 备份（一条命令落两处）：

  ① Unity 工程：GameProj/Assets/Resources/Art/<类型>/<名字>.png   ← 游戏真读这里
  ② ComfyUI 备份：ComfyUI/资产/<类型>/<名字>.png                 ← 用户要求的备份

用法（在仓库根目录跑）：
  python ComfyUI/脚本/install_asset.py 立绘透明-mira --type Npc_Draw --name mira
  省略 .png 也行。

建立 2026-12-08
"""
import argparse, os, shutil

ROOT = r"G:/AIGame_Proj01"
STAGE = os.path.join(ROOT, "_linkcheck", "comfy-out")          # 生成暂存（过程）
PROJ_ART = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art")   # 工程资源
BACKUP = os.path.join(ROOT, "ComfyUI", "资产")                  # 备份

ap = argparse.ArgumentParser()
ap.add_argument("src", help="comfy-out 里的文件名（可省略 .png）")
ap.add_argument("--type", required=True, help="类型目录，必须带类型后缀，如 Npc_Draw")
ap.add_argument("--name", required=True, help="资源名（裸名），如 mira")
a = ap.parse_args()

fn = a.src if a.src.lower().endswith(".png") else a.src + ".png"
src = os.path.join(STAGE, fn)
if not os.path.exists(src):
    cands = [f for f in os.listdir(STAGE) if fn in f and f.endswith(".png")]
    raise SystemExit("找不到源文件: %s\n相近的候选:\n  %s" % (src, "\n  ".join(cands[:8]) or "（无）"))

dst_proj = os.path.join(PROJ_ART, a.type, a.name + ".png")
dst_bak = os.path.join(BACKUP, a.type, a.name + ".png")
os.makedirs(os.path.dirname(dst_proj), exist_ok=True)
os.makedirs(os.path.dirname(dst_bak), exist_ok=True)
shutil.copy2(src, dst_proj)
shutil.copy2(src, dst_bak)

print("源文件:", src)
print("工程  :", dst_proj)
print("备份  :", dst_bak)
print("核对  : 两处字节数一致 ——", os.path.getsize(dst_proj) == os.path.getsize(dst_bak),
      "(%d bytes)" % os.path.getsize(dst_proj))
print()
print("下一步：npc.art = %s ／ ui_theme.npc_sprite_prefix = Art/%s，然后 python Tools/export-tables.py"
      % (a.name, a.type))
print()
print("⚠️ **不要手写 .meta**：把 PNG 丢进目录后，编辑器（或出包时的导入阶段）会自动生成；")
print("   Assets/Editor/PixelArtImporter.cs 会给 Resources/Art/ 下的图套好")
print("   Sprite 单图 / Point 过滤 / 不压缩 / 无 Mipmap / alphaIsTransparency。")
print("   2026-12-10 实测：手写 guid（只有 44 字符，本引擎要 56）会被判无效 → 构建日志报")
print("   'does not have a valid GUID ... will be ignored' → Resources.Load 返回 null、立绘不显示。")
