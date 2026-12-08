# AI 出图 · 配方与经验

> **这是什么**：AI 出图链路的**唯一操作手册**——配方、参数、踩过的坑、中文提示词对照。
> 建立 2026-12-04 ｜ 维护者：DSH 出图链路（远程 ComfyUI 那一摊）｜ 关联：[STATUS.md](STATUS.md)（当前状态）· [包体预算.md](包体预算.md)（尺寸与体积）· [架构方案·测试版.md](架构方案·测试版.md)（资源怎么进工程）
>
> **一句话**：**[STATUS.md](STATUS.md) 记「现在什么状态」，本文记「怎么做、为什么这么做、坑在哪」。**

---

## 〇、★ 铁律（用户 2026-12-04 定，不许省）

1. **每次出图，必须同时给出中文提示词**（正向 ＋ 反向）。
   - 用"**直译 ＋ 关键技术词保留英文括注**"的写法（例：`柔和的水粉色调（muted gouache palette）`）。
   - 理由：提示词是**策划可读、可改**的资产；只在脚本里留英文，等于把创作权锁在代码里。
2. **每次出图必须记录**（写进产出的 `*.record.json`，本文只汇总结论）：
   模型 / 文本编码器 / VAE / **LoRA 及强度** / **种子** / 尺寸 / 步数 / CFG / 采样器 / shift / **正向词** / **反向词** / 耗时 / 产出文件名。
3. **要复现一张图 → 提示词和种子缺一不可。**
   **要换一个人 → 只改提示词**（改种子得不到"另一个人"，见 §4.2）。
4. **反向词在 Krea 2 上是死参数**（CFG 1 无引导）——**所有"不要 XX"必须写进正向词**（见 §4.1）。
5. **AI 出图原图不进提交包**（[AGENTS.md](AGENTS.md) 红线 5）。
6. **出图数量由用户明确指定；用户没说数量时，默认出 1 张**（**2026-12-07 修订**，取代 2026-12-04 的"每个角色固定出 3 张"）。
   - 需要多张时由用户报数量（如"出 3 张"），脚本用 `gen_variants.py --n <数量>`。
   - **不让人选种子、不让人看参数**——人只看图（挑种子是出图方的事）。
   - 多张时用**随机种子**，避免"每次都是那几张"。
7. **角色资源名用数据表的 `npc.en_name`**；最终入选那张的资源名要填进 **`npc.art`** 字段（见 §5.5）。
8. **★ 产出必须带时间前缀 ＋ 每次生成必须交"三件套"**（2026-12-07 用户定）
   - **命名**：`YYYYMMDD-HHMM_原文件名`，**时间前缀放最前**（按名排序即时间顺序）。
     重命名脚本：[`_linkcheck/comfy-out/_rename_idempotent.py`](_linkcheck/comfy-out/_rename_idempotent.py)（**幂等**：已有前缀的不重复加）。
   - **清单**：每次生成后**必须给出本次产出的文件表格**，格式硬性要求（2026-12-07 用户定）：
     - **文件名必须做成可点击链接**——用**相对工作目录的路径**（如 `_linkcheck/comfy-out/xxx.png`），**点一下就能打开**；
     - 表格列：**文件名（链接）｜内容说明｜关键参数**；
     - **不放 `.record.json`**（记录照旧生成，只是不进表——2026-12-07 用户定）；
     - **不要写文件大小**（用户明确说不需要）。
   - **记录**：每个产出必须有同名 `.record.json`（含中文提示词，见铁律 2）。

---

## 一、通道与分工（两条通道，别混着记）

| 通道 | 用途 | 为什么 |
|---|---|---|
| **本地 ComfyUI（Krea 2）** | **主力**：立绘、背景、场景、宝物、图标 | 有**种子**、有**工作流**、有 **LoRA**、**无限额度**、可返工 —— 是**生产线** |
| **GPT-image（API）** | **特种**：① 素材本身要带字（海报/招牌） ② 本地反复出不好的"英雄图" | 图形内文字与构图指令遵循更强；但**不暴露种子**、无 LoRA、按张计费 → **不可复现、不可批量** |

> **纪律**：**每张图都要标清是哪个通道出的**（参赛"过程证明"要求）。混着记，证据链会糊。
> **纪律**：GPT 那几张**只能用在"不影响风格统一"的位置**——**不要**拿它去补 15 张立绘里的第 8 张，那一张会和其余 14 张飘开。

---

## 二、环境（远程 ComfyUI）

| 项 | 值 |
|---|---|
| 地址 | `http://192.168.1.101:8188`（机器 `NEMO-ZJ0256-202`） |
| ComfyUI | 0.30.2 ｜ RTX 3050 **8GB** ｜ 1561 节点 |
| 模型根目录 | `D:\ComfyUI\ComfyUI-aki-v3.2\ComfyUI\models\` |
| 关键接口 | `POST /prompt`（提交）· `GET /history/{id}`（取结果）· `GET /view?filename=`（下图）· **`POST /upload/image`（把本地图传给 ComfyUI）** · `GET /object_info`（节点与可选值——**判断模型到位没有以它为准**） |
| 硬约束 | **本会话无法写那台机器的文件**（SMB/WinRM/SSH 都不通）→ **凡是要放文件，必须由人手动放** |

---

## 三、Krea 2 配方（2026-12-03 实测可用）

```
UnetLoaderGGUF      Krea-2-Turbo-Q4_K_S-4.27bpw.gguf        （byteshape，6.37GB）
CLIPLoader          qwen3vl_4b_fp8_scaled.safetensors  |  type = krea2    ← 漏了 type 会报错
VAELoader           qwen_image_vae.safetensors
（可选）LoraLoader   krea2_xxx.safetensors  |  strength_model / strength_clip 同时给
ModelSamplingAuraFlow   shift = 3.0
KSampler            8 步 / CFG 1.0 / euler / simple / denoise 1.0
EmptySD3LatentImage 宽高（见 §5）
```

### 尺寸 → 耗时实测（RTX 3050 8GB，含每张重新加载模型）

| 尺寸 | 耗时 | 用途 |
|---|---|---|
| 1024×1024 | 81–100 秒 | 宝物 / 图标 / 试方向 |
| 1024×1536（2:3） | **119 秒** | **客人立绘（推荐）** |
| 1536×864（16:9） | 109 秒 | 整屏 mockup |
| **1920×1080** | **148–176 秒** | **游戏背景（原生分辨率，已验证不 OOM）** |
| 挂 LoRA | **138–243 秒** | 比不挂慢约 40% |

---

## 四、★ 已验证的坑（这一节最值钱，别再踩第二遍）

### 4.1 CFG 1 → 反向词是死参数
Krea 2 Turbo 是**步数蒸馏**模型，用 **CFG 1（无引导）**。
→ **`negative` 里的词完全不生效。** `no ui / no grid / no text` **必须写进正向词**才有效
（2026-12-03 实测：把 `no inventory grid, no ui elements` 放正向，背景图里真的一个格子都没有）。

### 4.2 种子稳定性 → 决定了"怎么造人"
固定提示词换种子（`20261203` vs `777`）：**构图、角色、风格几乎一模一样**（像同一个人换了件衣服）。
- ✅ **同一个人的多变体**（常客、魔族朋友的多个姿势）→ **换种子就够**
- ⚠️ **15 个不同的客人** → **只换种子会得到 15 个双胞胎**，**必须改提示词**（年龄/职业/服装/体型/种族）

### 4.3 风格 LoRA 的强度阈值（不是越大越好）
| LoRA | 实测 |
|---|---|
| `krea2_dotmatrix` | **1.0 几乎无效果；1.6 起效**；效果是"扁平化＋色块化"，**不是像素画** |
| `krea2_retroanime` | 1.2 偏轻、**2.0 甜点**（粗线稿＋平涂＋细节保住）、2.4 过头（发丝糊成块） |
| `krea2_darkbrush` | 强度高时**把环境"洗"成白纸**→ 只适合英雄图，不能当立绘 |
| `krea2_vintagetarot` | 塔罗装饰画风 → **适合宝物/图鉴条目**，不适合立绘 |

### 4.4 GGUF 是分生态的（下模型前必读 README）
- ❌ `gguf-org` / `Abiray` 那类：README 写"给 **gguf-desktop / stable-diffusion.cpp**" → 在 ComfyUI 上**必失败**，且报错很迷惑（文本编码器报 `incompatible with llama.cpp`，主模型报 `Unknown model architecture`）。
- ✅ 要 ComfyUI 能用：README 必须写 **`ComfyUI-GGUF`（city96）或 `ComfyUI`**。
- **文本编码器别用 GGUF**：一律走**官方 safetensors ＋ 标准 `CLIPLoader`**。
- **ComfyUI 内核靠张量名认架构**：Krea 2 是靠权重里有没有 **`txtfusion.projector.weight`** 判断的（`comfy/model_detection.py`）。

### 4.5 那台机器的网络是残缺的
- ❌ 下不了 HuggingFace、连不上 `raw.githubusercontent.com`
- ✅ **`hf-mirror.com` 通**（所有模型都是手动 `curl` 下的）
- → **凡是"节点自动下载模型"的插件（如 RMBG）都会失败**，必须**手动下到它期望的目录**（见 §6）。

### 4.7 「灯光」写进内容段 → 模型会**画一盏灯出来**
2026-12-04 实测：内容段写 `右侧温暖的油灯光`（`warm oil lamp light from the right`）→
**米拉手里举着油灯**、**拾荒客旁边立着一盏油灯**，三个变体全部中招。
模型把「打光描述」当成了「要画的物件」。

| | 写法 |
|---|---|
| ❌ | `warm oil lamp light from the right` —— 容易被理解成"画面里有一盏油灯" |
| ✅ | `warm lighting from the right` / `lit by a warm oil lamp from the right` —— **只描述光** |

> **通病**：凡是「环境要素」（灯、烟、雨、窗）写进内容段，都可能被**实体化**。
> 要实体就明说（"手里拿着一盏灯"），**不要实体就用"光 / 氛围"这类词**。

### 4.8 ★★ 「扁平化」≠「像素」——一次路线漂移（2026-12-07 用户指出）

| LoRA | 它给的是 | 它**不给**的 |
|---|---|---|
| `krea2_dotmatrix`（1.6） | **扁平化 ＋ 色块化 ＋ 硬边**（posterize 的观感） | ❌ **像素网格** |
| `k2-pixel32 / 64 / 128`（1.0） | ✅ **真像素网格**（均匀像素块） | 比例会偏 Q 版，需提示词压 |

**事故经过**：2026-12-04 为贴合用户给的"限色"参考图，我把风格切到 `dotmatrix`，
结果**后续所有立绘都没有像素感**，而**我没有主动说出这个变化**——用户翻立绘时才发现。

**规矩（写死）**
- 做**像素风** → **必须挂 `k2-pixel*`**；`dotmatrix` 只做**扁平插画**。
- **两者不可互相顶替。**
- **每次换 LoRA（= 换画风）必须在交付说明里明说换了什么、代价是什么**，不许默默换。

### 4.9 修正"Q 版比例"的正确配方（与像素感可共存）

```
k2-pixel64@1.0  ＋  内容词里写「成人比例、八头身、身形修长、写实人体、mature figure」
                ＋ 「置于纯白平背景、无场景、无道具」→ RMBG 抠图
```
> 2026-12-04 实测：只挂像素 LoRA 会出 Q 版；**加上成人比例约束后比例可救回来**（包围盒宽度 800+ → 588）。
> **不要为了救比例而改挂 `dotmatrix`**——那会把像素感一起丢掉（见 §4.8）。

### 4.10 ★★ 网格太细 = 等于没有像素（2026-12-07，用户判定"完全不行"）

"**细节底图 ＋ 我自己的网格**"这条路，**1/2 网格 ＋ 96 色**被判定为**完全没有像素感**。原因很实在：

- **1024 宽下 1/2 网格的像素块只有 2 像素**；缩到游戏内 300–480px 时**块 ≈ 1 个屏幕像素 → 肉眼看不见**。
- 反过来：**像素 LoRA 给了像素感，但砍掉大量细节**（刺绣纹样、耳坠、褶皱全没）。

**→ 硬结论：这是两个互相排斥的目标，目前没有同时满足的档位。**
| 想要 | 代价 |
|---|---|
| **看得出像素** | 网格必须 **≤1/3（推荐 1/4）**，1024 下像素块 **≥4 像素**；细节必然被切 |
| **保住细节** | 网格细到 1/2 以上 → **像素感消失** |

**→ 做法：先二选一（要像素还是要细节），再在选定的那个方向上优化，不要指望一个档位通吃。**

### 4.6 两个"看起来是实时其实不是"的接口
`GET /api/experiment/models` **能给真实物理路径**（据此确认 `unet_gguf`/`clip_gguf` 不是目录，而是"同一批路径＋只看 `.gguf`"的视图），
但**它会滞后**——**判断"文件到位没有"以 `GET /object_info` 的 `unet_name`/`clip_name` 列表为准，或直接 `dir`。**

---

## 五、画风与资产规格

### 5.1 画风决议（2026-12-04）
**风格赛道 = 手绘 gouache（Krea 2 原生调子）**，即全身立绘那两张的路子。
- 已试过并**否决**：平涂赛璐璐动漫风（离参考图差距大，见 §7.3）；SD1.5 直接出（设定跑偏、腿画歪）。
- **场景与立绘必须同一风格**（同一套提示词尾缀）。
- **图里不要画 UI 格子**——**格子由引擎 UI 做**（可交互、可本地化、可改数值）。

### 5.2 资产规格建议
| 资产 | 尺寸 | 底 | 备注 |
|---|---|---|---|
| **客人立绘** | 1024×1536 | **透明 PNG**（RMBG 抠图） | 站在柜台后，上半身为主 |
| **店铺背景** | 1920×1080 | 不透明 | **下半部留空给 UI**，不带格子/文字 |
| 宝物 / 图标 | 1024×1024 | 透明或纯色 | 可用 `vintagetarot` 做"图鉴条目"感 |

> **★ 立绘必须"剪影不贴边"：四周留白 ≥ 5%（2026-12-08 实测踩到）**
> 剪影一旦顶到画布边缘，透明 PNG 的边缘就是一条**直线**，合成到场景里会露出**方块切边**。
> 实例：`2026107` 那张 1.0 raw 的斗篷宽到 **980 / 1024**，合成后左右肩是垂直切边。
> 出图时在内容段写：`the whole silhouette stays inside the frame with empty margin around it, nothing touching the image edges`。

### 5.3 像素风的两层含义（2026-12-03 讨论结论）
- **"画风像像素"**：靠 LoRA（或提示词）出图，**保持高分辨率与色彩**——用户认可的路线。
- **"真像素低分辨率"**：降采样 ＋ 减色板 ＋ 整数倍放大。实测 **1/4·16 色太糊（用户否决）**；**1/2·128 色 ≈ 原图**且带真网格。
- 真像素的**包体优势巨大**（256×384 16 色 ≈ 20–40KB vs 1024×1536 ≈ 1.5MB，差约 50 倍）——**若走像素风，美术预算基本用不掉**。

### 5.4 ★ 风格一致性的保证机制（五层，从强到弱）

**唯一冻结点 = 零 LoRA ＋ 一串铁打的风格尾缀 ＋ 一套冻结参数。三者任一变化 = 全库画风漂移。**

| 层 | 手段 | 说明 |
|---|---|---|
| ① | **冻结风格尾缀** | 立绘 / 背景 / 宝物**共用同一串**（只描述画风，不含内容） |
| ② | **冻结模型与采样参数** | §3 配方整段不动（换量化档、换模型 = 风格漂移） |
| ③ | **冻结 LoRA 清单** | **当前 = 零**。以后要么全上、要么全不上；**禁止单张挂 LoRA** |
| ④ | **风格锚点图 ＋ 拼图回归** | 已批准的立绘/背景作为锚点，每出一张就与锚点并排看（本链路一直在做的对比图就是这个机制） |
| ⑤ | **兜底：批量色彩匹配** | 真飘了就用本地脚本把新图主色调统计对齐锚点图（直方图匹配 / Reinhard 色彩迁移），**不必重出图** |

> **2026-12-04 发现的隐患（已修）**：立绘尾缀用了 `soft rim light`、背景尾缀却用了 `warm lamplight`——**两串不同**。
> 场景需要别的光时，**把"暖光"写进内容段，绝不改尾缀**。

**★ 冻结的风格尾缀（唯一一串，全项目共用）**

- 英文：`painterly Japanese fantasy illustration, muted gouache palette, soft rim light, hand-painted texture`
- 中文：手绘日式奇幻插画，柔和的水粉色调（muted gouache palette），柔和的轮廓光（soft rim light），手绘质感

**★ 工程保证：统一入口脚本 [`_linkcheck/gen.py`](_linkcheck/gen.py)**

**内容与风格分开传**——只描述内容，风格尾缀由脚本统一追加；参数与 LoRA 清单冻结在脚本顶部；**自动写含中文提示词的 `record.json`**。

```bash
python gen.py --zh "<中文内容描述>" --en "<英文内容描述>" --size 1024x1536 --seed 20261203 --tag <名字>
```

→ **不靠人记**：参数改不了（除非改脚本）、记录忘不了、中文提示词自动进 record。

**跨图的"同一个角色"**：换种子即可（§4.2 已验证）；**要换人必须改内容段提示词**。

### 5.5 ★ 角色立绘工作流（一条命令一个人）

```bash
python gen_variants.py --en-name mira --n 3 --size 1024x1536 --zh "<内容zh>" --en "<内容en>"
```

产出：`mira-v1..v3.png`（原图，带 record）＋ `立绘透明-mira-v1..v3.png`（抠图，带 record）
＋ **`选图-mira.png`（3 张并排 ＋ 种子号，给人挑）** ＋ `选图-mira.json`（记下三个种子与内容词）。

**命名规范（硬）**
| 项 | 规则 | 依据 |
|---|---|---|
| **角色资源名** | **`npc.en_name`** → `mira` / `scavenger` | 数据表字段注释："英文名（资源与日志用）" |
| 变体名 | `<en_name>-v1` / `-v2` / `-v3` | 本链路约定 |
| **入选后回填** | **资源名填进 `npc.art`** | 该字段注释："立绘／模型名（现在空 = 用占位立绘）" |
| **★ 正式入库路径** | **`GameProj/Assets/Resources/Art/<类型>/<en_name>.png`**，**目录名必须带类型后缀** | **2026-12-08 用户定**：立绘目录叫 **`Npc_Draw`**，不叫 `Npc` |
| **★ 表里怎么填** | `npc.art = <en_name>`（**裸名**，不带路径）＋ `ui_theme.npc_sprite_prefix = Art/Npc_Draw`（只配一次） | 与 `item.art` 同一套"前缀在主题表、art 存裸名"约定 |
| **改完必做** | `python Tools/export-tables.py` | 生成 JSON ＋ 强类型 POCO |
| 暂存 | `_linkcheck/comfy-out/`（gitignore） | 出图暂存区，不是正式资产 |

> **命名铁律（2026-12-08）**：**目录名 = `<类型>_<用途>`，必须带类型后缀。**
> 已确认：**立绘 → `Npc_Draw`**。以后新增类型（如物品图标、场景图）照同一规则起名。
> 最终解析：`Resources.Load<Sprite>("Art/Npc_Draw/mira")`。

**人物设定从哪来**：`GameProj/DataTables/数据表.xlsx` 的 **`npc` sheet**——
`name`（名字／身份）、`en_name`、`desc`（说明）**就是出图依据，别自己编外貌**。
> 2026-12-04 现状：`21001 药剂商·米拉`（常客·首日第一位客人·要买药品）、`21002 拾荒客`（随机客·只卖货给玩家）。

### 5.6 ★ 「限色／硬边」画风（复刻 2026-12-04 参考图，**R3 命中**）

**是什么**：**第三种画风选项**——**不是像素网格**，而是「**限色 ＋ 硬边色阶 ＋ 细颗粒**」：
颜色只有二三十阶，阴影一块块、没有柔和渐变，靠相邻色块形成边界。

**配方（R3，已命中参考图）**
```
内容词 ＋ 冻结尾缀
  ＋ LoraLoader(krea2_dotmatrix, strength_model=1.6, strength_clip=1.6)   ← 1.6 是它的起效阈值
  ＋ 本地后处理 Image.quantize(colors=48)                                  ← 保持分辨率，不做网格
```
- 内容词要点：**「昏暗的店内、大面积暗部、暖光只集中在油灯与侧脸」**＋**「主色深藏青与暖棕」**＋**「货架上的青绿／暗红／金色瓶罐作为少量点缀」**
- **关键：暗调与色彩点缀要同时写。** 只写暗 → 货架空瘪（R1 失败）；只写彩 → 太亮太艳（R2 失败）。

**一条量化经验（别再凭感觉调亮度）**
「偏黑」的观感其实是**配色饱和度**问题，不是亮度——实测 **生成图明度均值 63.6 vs 参考图 60.5（几乎相同）**。
→ **要调风格先量明度**（`np.asarray(img).mean()`），眼睛会骗你；真要校正再用 `gain = ref_mean / gen_mean`。

**中文内容词（R3 原文）**
> 一位戴深蓝连帽斗篷（金线镶边）的女商人站在木质柜台前，双手正捧着一件镶金的小器物在端详，身侧挂着红棕色皮质护腕与腰带，身后木货架上摆满玻璃瓶、铜器与小匣子，右侧一盏点燃的油灯，昏暗的店铺内景，大面积暗部，暖光只集中在油灯、柜台和她的侧脸，主色为深藏青与暖棕，货架上的青绿、暗红与金色瓶罐作为少量点缀，正视图，上半身与柜台

### 5.7 ★★ 「像素感」的三层配方（2026-12-07 复刻成功，**别再拆散**）

用户曾质问"为什么 `20261203-1638_pixel-3-24.png` 至今无法复刻"。
答案：**那张图是三层叠加而成的，而我后来每次都缺至少一层。**

| 层 | 具体值 |
|---|---|
| ① **LoRA** | `krea2_dotmatrix`，**strength 1.6**（1.0 无效，1.6 起效） |
| ② **提示词里的像素段** | 内容段 **＋** `, 16-bit pixel art, retro game sprite, hard pixel edges, no anti-aliasing, dot-matrix dithering, limited 16-color palette` |
| ③ **后处理** | 1024×1536 → **降采样 1/3（341×512，LANCZOS）→ 限色 24（MEDIANCUT）→ NEAREST 3 倍放大** |

采样：**8 步 / CFG 1 / euler+simple / shift 3 ／ 1024×1536** ／ seed 20261203

**★ 复现验证（2026-12-07 实测）**：同种子同参数重跑 → **平均绝对差 0.00/255、差异>8 的像素占 0.0%** —— **像素级完全相同**。
→ **这张图 100% 可复现；"复刻不了"纯粹是配方被我改散。**

**★ 使用纪律**
- 要**换角色 / 换场景**时：**只改 ② 里的内容段**，①③ **原样照抄**。
- **不许拆散**：拿了 ① 就一定要带 ②，带了 ①② 就一定要做 ③。
- 只挂 ① 不给像素词 → 只有"扁平化"（§4.8）；①② 齐了但不做 ③ → **像素感会弱到看不见**（§4.10）。
- 复刻脚本：[`_linkcheck/replica_pixel324.py`](_linkcheck/replica_pixel324.py)

### 5.8 ★★ 「美」与「像素」的真实冲突点：**人脸 vs 场景**（2026-12-07 用户结论）

用户对比 3 强度 × 4 色数后判断：**最好看的是 `1.0 强度的 raw`（未后处理）**。原因三条：

1. **后处理三步都在削"美"**：降采样 1/3 丢掉 8/9 信息；限色杀掉渐变（皮肤通透感、布料体积感）；NEAREST 放大把柔和轮廓变方块。
2. **像素化对「场景/器物」友好，对「人脸」不友好**——这解释了"为什么同样 1/3·24，神图好看而立绘变丑"：
   - **场景**的美在**构图、光影、大形状（低频）** → 扛得住像素化；
   - **人脸**的美在**睫毛、唇形、皮肤过渡（高频）** → **正是像素化第一个杀掉的**。
3. **在游戏显示尺寸下网格根本看不见**（硬算）：立绘 1024×1536 在游戏里显示约 480px 高 → 缩放 ≈0.31；**1/3 网格的块 = 3 源像素 × 0.31 ≈ 0.94 屏幕像素** → **看不见像素，只付了"糊"的代价**。

**→ 策略（写死）**

| 资产 | 网格 / 色数 | 强度 | 理由 |
|---|---|---|---|
| **角色立绘** | **不做网格**（或最轻 **1/2·96**） | **1.0** | 美优先；游戏尺寸下网格无意义 |
| **图标 / 宝物** | **1/3～1/4 ＋ 24 色** | 1.0–1.2 | 尺寸小，**必须粗网格才看得见像素** |
| **场景背景** | 1/3 ＋ 24–48 色 | 1.2 | 低频形状扛得住；背景大、网格可见 |

> **一句话：像素风不是不要，而是"用在该用的地方"——立绘负责"美"，图标与背景负责"像素味"。**

---

## 六、抠图（透明底立绘）

- 节点：`RMBG`（`🧪AILab/🧽RMBG`），`background` 选 **`Alpha`** 出**带透明通道**的图。
- **模型落点**：`ComfyUI\models\RMBG\RMBG-2.0\`，**必须这 4 个文件**（源码 `AVAILABLE_MODELS` 原文）：
  `config.json` · `model.safetensors`（843MB）· `birefnet.py` · `BiRefNet_config.py`
- 来源：**`1038lab/RMBG-2.0`**（不是 briaai 原始仓库）→ `https://hf-mirror.com/1038lab/RMBG-2.0/resolve/main/<文件名>`
- **机制**：源码先 `os.path.exists` 判断，**文件齐了就不会联网**；缺一个才去 HF 下载然后失败（§4.5）。
- 备选：`INSPYRENET` 只要 1 个文件；动漫专用还有 `BiRefNet_toonout`。

### 6.1 实测成品参数（2026-12-04 跑通）

```
LoadImage（先把图 POST /upload/image 传给 ComfyUI）
  → RMBG(model=RMBG-2.0, background=Alpha, sensitivity=1.0,
         process_res=1024, refine_foreground=True, mask_blur=0, mask_offset=0)
  → SaveImage
```
- **耗时 14 秒/张**（1024×1536）——比出图本身快得多。
- 产出 alpha 范围 `(0,255)`；`不透明 ≈ 38–39%`。

### 6.2 ★ 抠图质检（必做，10 秒）

**"内部空洞"是抠像最常见的隐形毛病**（人物身上出现透明破洞，铺到背景上才看得见）。
做法：把 alpha 二值化 → **从四边泛洪**把"外部透明区"标掉 → **剩下还没被标记的透明像素 = 内部空洞**。

- **判定标准：空洞率必须 ≈ 0.000%**
- 2026-12-04 实测：`立绘透明-01` = **0.000%（0 像素）**、`立绘透明-02` = **0.000%（0 像素）** ✅
- 脚本：[`_linkcheck/cutout_qa.py`](_linkcheck/cutout_qa.py)

### 6.3 合成到柜台背景（验收用，也定义了游戏里的站位）

**遮挡关系不能靠猜——用"贴回来"的办法做**（PIL 就能做，无需遮罩）：
1. 立绘缩放到位（实测 **身高 = 1.06 × 画幅高**，**头顶 y = 0.14 × 画幅高**）
2. 立绘居中贴上背景
3. **把背景"柜台前脸上沿（Y0 = 0.55 × 画幅高）以下"的那条带，从原背景图裁下来再贴回去** → 立绘腰部以下自然被柜台挡住

效果：角色"站在柜台后面"，只露头到胸口——与竞品截图里"客人出现在服务窗中"的观感一致。
> **这三个数是"验收用"的临时值**；正式版站位应随 UI 布局重定，但**遮挡带贴回来这个做法要沿用**。

---

## 七、中文提示词对照表（**以后每张都往这里加**）

> 用法：直接复制"正向/反向"两段即可复现；中文仅供人读、评审与改词。

### 7.1 全身立绘（**当前风格基准**，`krea2-full01.png` / `full02.png`，1024×1536，Krea 2 无 LoRA）

**正向**
> **中文**：一位年轻女商人的全身角色立绘，站直、正面直视镜头，正视图，从头顶到靴子全身可见，双臂自然垂在身侧，双手完整可见，深蓝色连帽斗篷（金边）罩在米白色亚麻束腰衣外，皮带与靴子，右侧温暖的油灯光，远处是昏暗的奇幻当铺内景，脚下无遮挡物，手绘日式奇幻插画，柔和的水粉色调（muted gouache palette），柔和的轮廓光（soft rim light），手绘质感，细致的脸与手，清晰可辨的剪影
>
> **英文（脚本原文）**：
> `full-length character illustration of a young female merchant, standing upright and facing the camera directly, front view, entire body visible from head to boots, arms relaxed at her sides, both hands fully visible, dark blue hooded cloak trimmed with gold over a cream linen tunic, leather belt and boots, warm oil lamp light from the right, dim fantasy pawnshop interior far behind her, nothing blocking her feet, painterly Japanese fantasy illustration, muted gouache palette, soft rim light, hand-painted texture, detailed face and hands, clean readable silhouette`

**反向**
> **中文**：低分辨率、糟糕的人体结构、糟糕的手、多余手指、粘连手指、被裁切、被切断、出画、特写、肖像裁切、半身、文字、水印、签名、模糊、最差质量
>
> **英文**：`lowres, bad anatomy, bad hands, extra fingers, fused fingers, cropped, cut off, out of frame, close-up, portrait crop, half body, text, watermark, signature, blurry, worst quality`

### 7.2 店铺柜台背景（`shopbg-01.png` / `02.png`，1920×1080，无 LoRA）

**正向**
> **中文**：奇幻商店的空场景背景美术，正视图，一条长长的**空**木柜台横贯画面中部，木质货架上摆满古玩、玻璃瓶、铜器与小饰品沿后墙排列，右侧挂着一盏温暖的油灯，一扇拱形木门，木地板，干净的构图并在**画面下方四分之一留出充足空白**，下半部分不放家具，**无角色、无人物、无界面、无 UI 元素、无物品栏网格、无物品槽、无边框、无面板、无按钮、无文字、无字母、无数字、无水印**，手绘日式奇幻插画，柔和的水粉色调，温暖的灯光，手绘质感
>
> **英文**：
> `empty interior background art of a fantasy shop, viewed straight on, a long empty wooden counter running across the middle of the frame, wooden shelves crowded with curiosities, glass bottles, brass vessels and small trinkets along the back wall, a warm oil lamp hanging on the right side, an arched wooden doorway, plank floor, clean composition with generous empty space along the bottom quarter of the frame, no furniture in the lower quarter, no characters, no people, no interface, no ui elements, no inventory grid, no item slots, no frames, no panels, no buttons, no text, no letters, no numbers, no watermark, painterly Japanese fantasy illustration, muted gouache palette, warm lamplight, hand-painted texture`

**反向**：`ui, interface, hud, grid, inventory, item slots, frames, panels, buttons, text, letters, numbers, watermark, signature`（**注意：CFG 1 下无效，真正的约束在正向词里**）

### 7.3 试过但**否决**的方向（留档，别再重复试）

**a) 平涂赛璐璐动漫风（参考图对标，`anime-V1/V2/V3`）**
> 提示词要点：`flat anime character illustration of ... , flat cel shading, crisp black line art, clean thick outlines, two-tone shading, flat color fills, no soft gradients, no airbrush`
> 中文：平涂动漫角色插画……平涂赛璐璐上色、清晰黑色线稿、干净粗轮廓、双色调阴影、平涂色块、无柔和渐变、无喷枪
> **结论**：`retroanime@2.0` 最接近，但**线偏粗、偏暗**，与原参考图（细匀线稿＋高调明亮）**差距仍大** → 用户判定"画风差距太大"，**风格赛道改用手绘 gouache**。

**b) SD1.5（Anything V5）出动漫**：`24 秒/张`很快，但**设定跑偏（齿轮束腰/条纹裙全丢）、腿画歪、线稿发浑** → **否决**。

**c) `darkbrush` 做立绘**：环境被洗白 → **否决**（仅可用于英雄图/海报）。

---

## 八、待办 / 未验证

- [ ] **透明底立绘**：RMBG-2.0 模型待手动下载（§6），下好后跑抠图并**叠到柜台背景上验收**
- [ ] **补齐缺失的 `record.json`**（2026-12-04 自查发现，违反了自己写的铁律第 2 条）：
      `shopbg-01/02`、`krea2-lora-*`（6 张）、`krea2-dm16` / `dm16pix`、`anime-V1/V2/V3` 当时都没写记录
- [ ] **背景那两张用的是旧尾缀**（`warm lamplight`）→ 若要严格一致，用 §5.4 冻结尾缀**重出一版**
- [ ] 未验证：`Krea-2-Pixel-Art`（32/64/128 三档）能否在**生成阶段**就出均匀像素块（省掉后处理）
- [ ] 未验证：`pose / depth / bbox` 三个 **ControlNet-LoRA** 在 ComfyUI 里的正确接法（可能需要专用节点）
- [ ] 未验证：15 个客人的**跨角色风格一致性**（"同一个世界、不同的人"）—— M2/M3 产能命门
- [ ] `krea2_turbo_lora_rank_64_bf16` 是否值得挂（Turbo 适配器，可能与已蒸馏的 Turbo 权重重复）

---

*建立 2026-12-04 ｜ 出图必记、中文必备 ｜ 新增经验请往 §4（坑）与 §7（提示词对照）里加*
