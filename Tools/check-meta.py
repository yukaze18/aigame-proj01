#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
**`.meta` 体检 ＋ 自动修**（本人 2026-12-10 要求："为什么 meta 总是出问题，可以有一个工具专门处理吗"）。

为什么要这个工具
--------------
**`.meta` 是引擎生成的产物，不是给人写／复制的文件。** 我们卡过的每一次，都是因为"手写或复制 .meta"：
  · 里面的 `guid` 是引擎内部格式 —— 本引擎是 **56 字符**（全项目 49 个 .meta 实测一致，base64 且以 `=` 收尾）；
    我按"32 字节随机 → base64"写出来只有 **44 字符** → 引擎解析不了；
  · 而且它**静默失败**：构建日志只有一句
    `The .meta file ... does not have a valid GUID and its corresponding Asset file will be ignored.`
    → **那张图被整个忽略** → `Resources.Load<Sprite>` 返回 null → 立绘在游戏里不显示。人眼看不出来，极耗时间。

**正确做法**：只把 PNG 丢进 `Assets/Resources/Art/`，什么都别做 —— 引擎导入时会生成 `.meta`，
项目里的 [`Assets/Editor/PixelArtImporter.cs`](../../GameProj/Assets/Editor/PixelArtImporter.cs)
（`AssetPostprocessor`）会自动套 Sprite 单图 / Point 过滤 / 不压缩 / 无 Mipmap / alphaIsTransparency。

用法
----
    python Tools/check-meta.py            # 体检（秒级、只读）：缺 meta / guid 无效 / guid 重复 / 导入设置不符
    python Tools/check-meta.py --fix      # 修：坏 meta 先备份 → 删掉 → 叫引擎重新导入 → 复验
    python Tools/check-meta.py --engine "E:/..../Tuanjie.exe"   # 换引擎路径（默认取本机 2022.3.61t12）
"""
import argparse, glob, os, re, shutil, subprocess, sys, time

# 控制台可能是 GBK（checkin.ps1 里就是直接 `python Tools/check-meta.py`）：把 stdout 固定成 UTF-8，
# 否则 print 里的 ✅／中文会让脚本抛 UnicodeEncodeError、**退出码非零**，checkin 就会误报"资源进不了游戏"（2026-12-10 踩过）
try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "GameProj", "Assets")
ART = os.path.join(ASSETS, "Resources", "Art")
BACKUP = os.path.join(ROOT, "_linkcheck", "backup", "meta")
BUILD_LOG = os.path.join(ROOT, "_linkcheck", "build.log")
DEFAULT_ENGINE = "E:/2022.3.61t12/Editor/Tuanjie.exe"

GUID_LEN = 56                                    # 实测：全项目 49 个 .meta 都是 56 字符 base64
GUID_RE = re.compile(r"^[A-Za-z0-9+/]{%d}=$" % (GUID_LEN - 1))
# PixelArtImporter 期望的导入设置（只对 Resources/Art 下的图校验）
# 注意：这里写的是 **.meta 里的序列化字段名**（不是 TextureImporter 的 API 名）——
#       例：API 的 mipmapEnabled 在 meta 里叫 `enableMipMap`（嵌套在 mipmaps: 下）。
EXPECT = {"textureType": "8", "spriteMode": "1", "filterMode": "0",
          "textureCompression": "0", "enableMipMap": "0", "alphaIsTransparency": "1"}


def guid_of(meta_path):
    try:
        for line in open(meta_path, encoding="utf-8", errors="ignore"):
            if line.startswith("guid:"):
                return line.split(":", 1)[1].strip()
    except OSError:
        return None
    return None


def importer_settings(meta_path):
    got = {}
    try:
        txt = open(meta_path, encoding="utf-8", errors="ignore").read()
    except OSError:
        return got
    for k in EXPECT:
        m = re.search(r"^\s*%s:\s*(\S+)\s*$" % re.escape(k), txt, re.M)
        if m:
            got[k] = m.group(1)
    return got


def scan():
    """→ (errors, warns)；errors 里的东西一定会导致"运行时拿不到资源" """
    errors, warns = [], []
    guids = {}
    for meta in glob.glob(os.path.join(ASSETS, "**", "*.meta"), recursive=True):
        g = guid_of(meta)
        rel = os.path.relpath(meta, ROOT).replace("\\", "/")
        if not g:
            errors.append(("meta 里没有 guid 行", rel))
            continue
        if not GUID_RE.match(g):
            errors.append(("guid 形态不对（长度 %d，本引擎要 %d）→ 引擎会**静默忽略**这张资源"
                           % (len(g), GUID_LEN), rel))
        guids.setdefault(g, []).append(rel)

    for g, files in guids.items():
        if len(files) > 1:
            errors.append(("guid 重复（%d 个文件共用）→ 引用会错乱" % len(files), " ｜ ".join(files)))

    # 资源本体与 .meta 的配对
    for path in glob.glob(os.path.join(ASSETS, "**", "*"), recursive=True):
        if os.path.isdir(path) or path.endswith(".meta"):
            continue
        meta = path + ".meta"
        rel = os.path.relpath(path, ROOT).replace("\\", "/")
        in_res = "/Resources/" in rel.replace("\\", "/")
        if not os.path.exists(meta):
            msg = "缺 .meta → 构建时**不会进包**，运行时 Resources.Load 拿不到它（正常情况下引擎导入时会补上）"
            (errors if in_res else warns).append((msg, rel))
            continue
        in_art = os.path.normcase(os.path.abspath(path)).startswith(os.path.normcase(ART))
        if in_art and path.lower().endswith((".png", ".jpg", ".jpeg")):
            got = importer_settings(meta)
            bad = [(k, got.get(k), v) for k, v in EXPECT.items() if got.get(k) != v]
            if bad:
                warns.append(("导入设置与 PixelArtImporter 不符：" +
                              "，".join("%s=%s(应 %s)" % (k, a, b) for k, a, b in bad), rel))

    # 构建日志里的权威信号
    if os.path.exists(BUILD_LOG):
        try:
            txt = open(BUILD_LOG, encoding="utf-8", errors="ignore").read()
            for m in re.finditer(r"The \.meta file (\S+?) does not have a valid GUID", txt):
                errors.append(("构建日志里被引擎判为无效 guid（图被忽略）", m.group(1)))
        except OSError:
            pass

    # 附带：`.ps1` 必须带 BOM（2026-12-10 踩过两次）
    # Windows PowerShell 5.1 靠 BOM 认 UTF-8；BOM 一丢，中文按 ANSI 解，引号被吃掉，
    # 于是报出莫名其妙的语法错（例："The '<' operator is reserved for future use."）。
    # 编辑工具改写文件时**会把 BOM 弄丢**，所以每次改完都要查一遍。
    for p in glob.glob(os.path.join(ROOT, "Tools", "*.ps1")) + glob.glob(os.path.join(ROOT, "*.ps1")):
        try:
            if open(p, "rb").read(3) != b"\xef\xbb\xbf":
                errors.append(("没有 BOM（PS 5.1 会把中文按 ANSI 解 → 报莫名其妙的语法错；补回 EF BB BF 即可）",
                               os.path.relpath(p, ROOT).replace("\\", "/")))
        except OSError:
            pass
    return errors, warns


def report(errors, warns):
    print("=" * 74)
    print("★ .meta 体检　资源根: %s" % os.path.relpath(ASSETS, ROOT).replace("\\", "/"))
    print("=" * 74)
    if errors:
        print("【错误 %d 条】——这些会让**东西静默失效**（资源进不了游戏／收工脚本跑不起来，引擎只淡淡留一句日志）" % len(errors))
        for what, where in errors:
            print("  ✗ %s\n      %s" % (what, where))
    if warns:
        print("【提示 %d 条】——不致命，但建议处理" % len(warns))
        for what, where in warns:
            print("  ! %s\n      %s" % (what, where))
    if not errors and not warns:
        print("  ✅ 干净：每个资源都有 .meta、guid 形态正确且不重复、Art/ 下导入设置符合 PixelArtImporter")
    print("-" * 74)
    if errors:
        has_meta = any("BOM" not in w for w, _ in errors)
        has_bom = any("BOM" in w for w, _ in errors)
        print("修法：")
        if has_meta:
            print("    python Tools/check-meta.py --fix")
            print("      坏 meta：先存证到 _linkcheck/backup/meta/ → 删掉 → 叫引擎重新导入生成 → 复验。")
        if has_bom:
            print("    .ps1 的 BOM：补回首三字节 EF BB BF（编辑工具改写文件时**会把它弄丢**）")
        print("  ★ 记住：**.meta 不要手写、不要从别的文件复制**（guid 是引擎内部格式，写错了图会被静默忽略）。")
    return len(errors)


def engine_running():
    try:
        out = subprocess.run(["tasklist"], capture_output=True, text=True, timeout=30).stdout
    except Exception:
        return False
    return any(n in out for n in ("Tuanjie.exe", "DeepSpacePawnshop.exe", "CrescentLaneMagicShop.exe"))


def fix(engine):
    if engine_running():
        print("!! 检测到 Tuanjie.exe / DeepSpacePawnshop.exe / CrescentLaneMagicShop.exe 正在跑 —— 引擎会拒绝导入。")
        print("   请先关掉编辑器／游戏（这是本人定的规矩：出包/导入被占用时先提醒，不要偷偷换目录再来一次）。")
        return 2
    bad = [m for m in glob.glob(os.path.join(ASSETS, "**", "*.meta"), recursive=True)
           if not GUID_RE.match(guid_of(m) or "")]
    if not bad:
        print("没有形态不对的 .meta，不需要修；下面跑一次体检：")
        return report(*scan())
    os.makedirs(BACKUP, exist_ok=True)
    print("【1/3】备份并删除 %d 个坏 .meta" % len(bad))
    for m in bad:
        rel = os.path.relpath(m, ROOT).replace("\\", "/")
        dst = os.path.join(BACKUP, rel.replace("/", "__") + ".%s.bad" % time.strftime("%Y%m%d-%H%M%S"))
        shutil.copy2(m, dst)
        os.remove(m)
        print("   %s（存证 → %s）" % (rel, os.path.relpath(dst, ROOT).replace("\\", "/")))
    print("       PNG 本体一个都没动 —— 删掉 meta 正是让引擎**重新生成正确 meta** 的办法。")

    print("【2/3】叫引擎重新导入（约 1–3 分钟）")
    log = os.path.join(ROOT, "_linkcheck", "meta-fix.log")
    cmd = [engine, "-batchmode", "-nographics", "-quit",
           "-projectPath", os.path.join(ROOT, "GameProj"),
           "-executeMethod", "Game.EditorTools.ProjectTools.ImportAssets",
           "-logFile", log.replace("/", "/")]
    print("   " + " ".join(cmd))
    t0 = time.time()
    rc = subprocess.call(cmd)
    print("   引擎退出码 %d，用时 %.0f 秒（日志 %s）" % (rc, time.time() - t0, os.path.relpath(log, ROOT)))
    regen = [m for m in glob.glob(os.path.join(ASSETS, "**", "*.meta"), recursive=True)
             if GUID_RE.match(guid_of(m) or "")]
    print("   现在形态正确的 .meta 共 %d 个" % len(regen))

    print("【3/3】复验")
    return report(*scan())


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--fix", action="store_true", help="删掉坏 .meta 并叫引擎重新生成（会存证）")
    ap.add_argument("--engine", default=DEFAULT_ENGINE, help="Tuanjie.exe 路径（默认 %s）" % DEFAULT_ENGINE)
    a = ap.parse_args()
    if a.fix:
        if not os.path.exists(a.engine):
            print("!! 找不到引擎：%s（用 --engine 指定）" % a.engine)
            return 2
        return fix(a.engine)
    return report(*scan())


if __name__ == "__main__":
    sys.exit(main())
