# 美术需求 · 草药师·米娅（merc_mia）

> 状态：**可出图**
> 一句话：清瘦安静的草药师，布巾包头、燕麦色亚麻罩衫配浅灰绿短披肩，腰侧一只小药囊和一根木制研杵。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70014 整理为**提案稿**；年龄等「待补」项是出图提案；属性与天赋只决定气质与装备方向，不写进画面。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_mia` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70014` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_mia.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 草药师·米娅](../角色/佣兵名册.md)（§二 4）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：女性，约二十二三岁（提案）；清瘦、肤色白净红润（有血色，不苍白）。
- 发型发色／脸与神态：头发用素色布巾包起（露出鬓边少许深褐发丝）；眼神安静谨慎，微微垂眼像在斟酌剂量。
- 服装（分层＋配色）：燕麦色亚麻罩衫，外罩一件浅灰绿**短披肩**；**不用墨绿披风＋皮围裙**（那是米拉的），也没有玻璃药瓶腰带（那是诺雅的）。整体限色：燕麦米白、浅灰绿、亚麻本色、旧木褐。
- 道具（≤2 件）：① 腰侧一只小布药囊（原设定「一串小药囊」收敛为一只主药囊）；② 一根木制研杵。不画药瓶、坩埚、药柜。
- 可反复用的小动作／姿态：双手在身前轻握研杵；说话前捻起一片叶子先闻一闻的谨慎劲；站姿放松但留神四周。
- 与相近角色的并排区分：与**米拉（21001，开药铺的年轻女店主）**比——米娅没有墨绿披风、没有米白内衫＋皮围裙、不开药铺，是夜里跟队的草药师，更野、更简朴；**两人不是同一人**。与**秘药使·诺雅（70018）**比——米娅温软谨慎，头巾＋亚麻罩衫＋短披肩、药囊＋研杵；诺雅更冷更倦，灰黑短斗篷、腰间一圈玻璃药瓶。与**林语·艾莉（70012）**比——米娅清瘦偏白、头巾＋研杵；艾莉小麦色、小辫＋采集篮＋小铁锅。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）；正面对镜头。
- 年轻女性、清瘦体型、肤色白净红润（不苍白）。
- 包头的素色布巾（布巾上有自然褶皱）。
- 燕麦色亚麻罩衫＋浅灰绿短披肩。
- 腰侧的一只小布药囊。
- 手里的木制研杵。
- 指尖淡淡的草汁痕。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（她是佣兵，不隶属任何势力）。
- 墨绿披风＋皮围裙（米拉造型）、米白内衫＋皮围裙。
- 腰间一圈玻璃药瓶、药瓶腰带（诺雅造型）；背着大药篓、药柜、坩埚。
- 兜帽、高立领、长袍拖地。
- 属性数值、战力数字、天赋徽标、任何文字或符号（属性/天赋只决定气质与装备方向，不画成画面元素）。
- 灯光、月光、油灯、药铺、药草园、森林等任何场景或氛围光。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 道具超过 2 件、腰带挂满小药囊。
- 欧美骨相、写实照片脸、浓妆。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约二十二三岁的年轻女性草药师，清瘦、肤色白净红润（有血色，不苍白），头发用素色布巾包起、鬓边露出少许深褐发丝，正面站立面对镜头，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，穿燕麦色亚麻罩衫，外罩一件浅灰绿短披肩，腰侧挂一只小布药囊和一根木制研杵，双手在身前轻握研杵，指尖沾着淡淡的草汁痕，神情安静谨慎、微微垂眼像在思考，整体限色：燕麦米白、浅灰绿、亚麻本色、旧木褐，成人比例、纤瘦身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a slim young woman herbalist in her early twenties, warm fair skin with healthy rosy cheeks, not pale, not washed-out, hair wrapped in a plain soft cloth headscarf with a few dark brown strands showing at the temples, standing facing the camera straight on, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, wearing an oatmeal linen over-tunic with a pale grey-green short shoulder cape over it, a small cloth medicine pouch and a wooden pestle hanging at her waist, holding the wooden pestle gently in front of her with both hands, fingertips faintly stained with green herb juice, a quiet, careful expression, eyes slightly lowered in thought, a restrained palette of oatmeal white, pale grey-green, natural linen and old wood brown, adult proportions, slim build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120014 --tag merc_mia --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（小药囊＋研杵），没有多余的灯／场景
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 无墨绿披风、无皮围裙、无玻璃药瓶腰带；有包头布巾
- [ ] 与并排角色能一眼分开：和 21001 米拉比——米娅头巾、燕麦色亚麻罩衫＋浅灰绿短披肩、药囊＋研杵，不是墨绿披风＋皮围裙；和 70018 诺雅比——米娅温软、短披肩、研杵，诺雅灰黑短斗篷、玻璃药瓶腰带；和 70012 艾莉比——米娅清瘦偏白、无采集篮
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_mia` → `立绘透明-merc_mia.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_mia`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_mia.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_mia`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
