#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
入库 ＋ 备份 ＋ **让引擎生成 `.meta`** ＋ **体检**（一条命令到位，别再靠记性）。

为什么加了后两步（本人 2026-12-10："以后都走这个工具咯，不要反复遇到同样的问题"）：
  `.meta` 是**引擎生成的产物**，不能手写／复制 —— 手写 guid（44 字符，本引擎要 56）会让引擎
  **静默忽略**整张图（构建日志只写一句 `does not have a valid GUID ... will be ignored`），
  运行时 `Resources.Load` 返回 null。两次都栽在这上面，所以把"导入 + 体检"缝进入库这一步：
  **忘了 meta 这件事从此不存在。**

  ① Unity 工程：`GameProj/Assets/Resources/Art/<类型>/<名字>.png`   ← 游戏真读这里
  ② ComfyUI 备份：`ComfyUI/资产/<类型>/<名字>.png`                    ← 本人要求的备份
  ③ 叫引擎导入（`ProjectTools.ImportAssets`，实测约 7 秒）→ 自动生成正确的 `.meta`
  ④ 跑 `Tools/check-meta.py` 体检（guid 形态／重复／导入设置／构建日志信号）

用法（在仓库根目录跑）：
  python ComfyUI/脚本/install_asset.py 立绘透明-mira --type Npc_Draw --name mira
  省略 .png 也行；`--no-import` 跳过导入（只想拷文件时用）；`--engine <路径>` 换引擎。

建立 2026-12-08 ｜ 2026-12-10 加"引擎导入 ＋ 体检"两步
"""
import argparse, os, shutil, subprocess, sys

sys.stdout.reconfigure(line_buffering=True)   # 让"①②③④"的顺序在管道里也正确（子进程输出会插进来）

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
STAGE = os.path.join(ROOT, "_linkcheck", "comfy-out")                     # 生成暂存（过程）
PROJ_ART = os.path.join(ROOT, "GameProj", "Assets", "Resources", "Art")    # 工程资源
BACKUP = os.path.join(ROOT, "ComfyUI", "资产")                             # 备份
ENGINE_DEFAULT = "E:/2022.3.61t12/Editor/Tuanjie.exe"

ap = argparse.ArgumentParser()
ap.add_argument("src", help="comfy-out 里的文件名（可省略 .png）")
ap.add_argument("--type", required=True, help="类型目录，必须带类型后缀，如 Npc_Draw")
ap.add_argument("--name", required=True, help="资源名（裸名），如 mira")
ap.add_argument("--no-import", action="store_true", help="跳过「叫引擎导入」这一步（.meta 会还没有）")
ap.add_argument("--engine", default=ENGINE_DEFAULT, help="Tuanjie.exe 路径（默认 %s）" % ENGINE_DEFAULT)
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
meta = dst_proj + ".meta"

print("① 拷入两处")
print("   源文件:", src)
print("   工程  :", dst_proj)
print("   备份  :", dst_bak)
print("   核对  : 两处字节数一致 ——", os.path.getsize(dst_proj) == os.path.getsize(dst_bak),
      "(%d bytes)" % os.path.getsize(dst_proj))
print("   ★ 不要手写 .meta（本工具会走第 ③ 步让引擎自己生成）")

if a.no_import:
    print("\n③ 跳过「叫引擎导入」（--no-import）：**`.meta` 现在还没有**，"
          "出包前记得跑一次\n   python Tools/check-meta.py --fix  （或直接去掉 --no-import 重跑）")
else:
    if not os.path.exists(a.engine):
        print("\n!! 找不到引擎：%s（用 --engine 指定）" % a.engine)
        sys.exit(2)
    try:
        out = subprocess.run(["tasklist"], capture_output=True, text=True, timeout=30).stdout
        if "Tuanjie.exe" in out:
            print("\n!! Tuanjie.exe 正在跑（编辑器开着）——引擎会拒绝导入。请先关掉再重跑。")
            sys.exit(2)
    except Exception:
        pass
    print("\n③ 叫引擎导入（生成 .meta，约 7 秒）")
    log = os.path.join(ROOT, "_linkcheck", "install-import.log")
    rc = subprocess.call([a.engine, "-batchmode", "-nographics", "-quit",
                          "-projectPath", os.path.join(ROOT, "GameProj"),
                          "-executeMethod", "Game.EditorTools.ProjectTools.ImportAssets",
                          "-logFile", log.replace("/", "/")])
    print("   引擎退出码 %d（日志 _linkcheck/install-import.log）" % rc)

print("\n④ 体检（%s）" % ("含 .meta" if not a.no_import else "此时会提示缺 .meta —— 属预期"))
rc = subprocess.call([sys.executable, os.path.join(ROOT, "Tools", "check-meta.py")])
print("   体检退出码 %d（0 = 干净）" % rc)

print("\n下一步：npc.art = %s ／ ui_theme.npc_sprite_prefix = Art/%s，然后 python Tools/export-tables.py"
      % (a.name, a.type))
sys.exit(0 if (rc == 0 or a.no_import) else 1)
