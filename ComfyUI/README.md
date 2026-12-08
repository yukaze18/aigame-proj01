# ComfyUI · 远程出图（**正式工作区**）

> 这是**远程 ComfyUI 出图**的唯一正式目录：**经验、脚本、已入库资产的备份**都在这里。
> 建立 2026-12-08 ｜ 与 [`_linkcheck/`](../_linkcheck/README.md) 的分工见 §五。

---

## 一、这是什么 / 不是什么

- ✅ **正式**：出图配方与经验、生产脚本、**已入工程资产的备份**
- ❌ **不是**：生成过程的暂存区（那在 `_linkcheck/comfy-out/`），也不是 Unity 工程（那在 `GameProj/`）

---

## 二、目录分工

| 目录 | 放什么 |
|---|---|
| **`经验/`** | [AI出图·配方与经验.md](经验/AI出图·配方与经验.md)（通用配方 · 全部坑 · 提示词库）<br>[角色立绘·出图与入库.md](经验/角色立绘·出图与入库.md)（**立绘专用手册，配方已定稿**） |
| **`脚本/`** | `gen.py`（出图，参数冻结）· `cutout_one.py`（抠图＋空洞质检）· `gen_variants.py`（一次多张）· `install_asset.py`（**入库＋备份**） |
| **`资产/`** | **已入工程资产的备份**，按类型分目录（如 `Npc_Draw/mira.png`） |

---

## 三、一条龙（给一个角色）

```bash
# 1) 出图（只给内容；模型/LoRA/采样/像素段/留白全在脚本里冻结）
python ComfyUI/脚本/gen.py --zh "<中文内容>" --en "<英文内容>" --size 1024x1536 --seed 20261208 --tag ash

# 2) 抠图（透明底 + 内部空洞质检，应 ≈0.000%）
python ComfyUI/脚本/cutout_one.py ash

# 3) 入库 + 备份（一条命令同时落两处）
python ComfyUI/脚本/install_asset.py 立绘透明-ash --type Npc_Draw --name ash

# 4) 配表 → 导出 → 提交
python Tools/export-tables.py
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\checkin.ps1 -Message "feat(art): ash 立绘入库"
```

---

## 四、★ 硬规则

1. **正式资产入库工程后，必须在本目录 `资产/` 留一份同名备份** —— `install_asset.py` 会自动做，别手动跳过。
2. **生成过程的暂存一律在 `_linkcheck/comfy-out/`**，不进本目录。
3. **经验文档只在这里改**；其他文档（AGENTS/STATUS/推进计划）**只链接、不复述**，避免两处说法打架。
4. **目录名带类型**：`资产/<类型>_<用途>/`，如立绘 → `Npc_Draw/`（不是 `Npc/`）。

---

## 五、与 `_linkcheck/` 的分工

| | **`ComfyUI/`（这里）** | `_linkcheck/` |
|---|---|---|
| 定位 | **正式工作区** | **探索过程的证明**（历史留档） |
| 内容 | 经验 / 生产脚本 / 资产备份 | 全部试错脚本、过程图、对比拼图 |
| 变动 | 持续更新 | **基本冻结，只读** |

---

*建立 2026-12-08 ｜ 正式资源与经验的唯一入口*
