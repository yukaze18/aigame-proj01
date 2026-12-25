# 美术需求 · 林语·艾莉（merc_ellie）

> 状态：**可出图**
> 一句话：林间长大的轻快姑娘，小麦色皮肤、浅褐小辫，土麻短斗篷配藤编采集篮，篮里露出香草、菌子和一只小铁锅。
> 写法：依据 [佣兵名册](../角色/佣兵名册.md) 的「外形（提案）」与 `explorer` 表 70012 整理为**提案稿**；年龄、种族（提案为普通人类、非精灵）等「待补」项是出图提案；属性与天赋只决定气质与装备方向，不写进画面。
> **2026-12-25 统一改口径（第 6 批后）**：补 `Japanese fantasy character design`；服装改西欧中世纪奇幻名词（短罩衫／粗麻内衫／羊毛裤袜与布裹腿／兜帽斗篷），不用短打夹克／衬衫长裤／立领宽袖。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `merc_ellie` |
| npc_id ／ explorer_id | —（非 `npc`）／ `70012` |
| 归属 | 佣兵（独立；`explorer` 表角色，不隶属任何势力） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/merc_ellie.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [佣兵名册 · 林语·艾莉](../角色/佣兵名册.md)（§二 2）；[15-夜晚行动](../../功能文档/15-夜晚行动.md) |

## 角色要点（出图时看的）

- 年龄／性别／体型：女性，约二十出头（提案）；普通人类（提案，**不得画成精灵**、无尖耳）；身形匀称矫健，晒成小麦色。
- 发型发色／脸与神态：浅褐短发，扎成几条小辫；眼神机灵明亮，带着好奇的笑意，轻快但不幼稚。
- 服装（分层＋配色）：土麻色（浅麻褐色，不是绿色）短斗篷、无兜帽（旧布、下摆短），旧布短罩衫，羊毛裤袜与布裹腿；**不用墨绿披风＋皮围裙**（那是米拉的）。整体限色：土麻色、旧布米褐、草木绿、藤编黄褐。
- 道具（≤2 件）：① 背上的藤编采集篮（篮里露出香草、菌子）；② 篮里的一只小铁锅。香草、菌子算篮中内容物，不再外挂别的串袋。
- 可反复用的小动作／姿态：身体微微前倾，一手扶着篮带，另一手轻捏一小枝香草；说话时会想把香草递到人鼻子底下的热乎劲。
- 与相近角色的并排区分：与**草药师·米娅（70014）**比——艾莉是「采与煮」的轻快姑娘，短斗篷＋采集篮＋小铁锅、小麦色；米娅是「配药」的纤瘦草药师，头巾＋罩衫＋短披肩、药囊＋研杵、肤色偏白。与**米拉（21001）**比——艾莉没有墨绿披风、没有皮围裙、不开药铺。

## 必须画

- 日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸）；正面对镜头。
- 年轻女性、匀称矫健的体型、小麦色皮肤；浅褐短发＋小辫。
- 土麻色（浅麻褐色，不是绿色）短斗篷、无兜帽、旧布短罩衫、羊毛裤袜与布裹腿。
- 背上的藤编采集篮（篮口可见香草、菌子）。
- 篮里露出的一只小铁锅。
- 人类耳朵（无尖耳），不画成精灵。
- 三分之四身、切在膝盖，双腿继续向下出画，底部不收口；四周留白。
- 纯白平背景。

## 不要画

- 任何势力制服、纹章、徽记、圣徽、商会标记、贵族纹章、卫兵徽章（她是佣兵，不隶属任何势力）。
- 精灵尖耳、长耳、尖下巴的精灵刻板印象；不要写成／画成精灵。
- 墨绿披风＋皮围裙（米拉造型）、药瓶腰带、玻璃药瓶（诺雅造型）。
- 长袍、兜帽、高立领。
- 属性数值、战力数字、天赋徽标、任何文字或符号（属性/天赋只决定气质与装备方向，不画成画面元素）。
- 灯光、火光、月光、油灯、篝火、树林、林间小屋等任何场景或氛围光。
- 靴子、脚、全身（切到膝盖，内容段不提靴子）。
- 道具超过 2 件、篮子外再挂满东西、背包行李堆。
- 欧美骨相、写实照片脸、过度幼态卖萌。

## ComfyUI 内容段（直接复制）

### --zh
```
西欧中世纪奇幻，约二十出头的年轻人类女性，在林间长大的轻快模样，身形匀称矫健、肤色晒成小麦色，浅褐短发扎成几条小辫，正常人类耳朵、无尖耳，身体像证件照一样完全正对镜头、双肩水平平齐、躯干不侧转、头摆正不歪、直视镜头（标准正面站姿），三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，穿土麻色（浅麻褐色，不是绿色）短斗篷、无兜帽，里面是旧布短罩衫，下身羊毛裤袜与布裹腿，背一只藤编采集篮，篮里露出香草、菌子和一只小铁锅，一只手扶着篮带、另一只手轻捏一小枝香草，身体微微前倾，神情机灵明快、带一点好奇的笑意，整体限色：土麻色、旧布米褐、草木绿、藤编黄褐，成人比例、年轻女性身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），日式奇幻角色设计（Japanese fantasy character design），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
Western European medieval fantasy, a cheerful young human woman in her early twenties, a lively woodswoman, balanced athletic build, deeply sun-tanned wheat-brown skin, not pale, light brown short hair tied into several small braids, normal human ears with no pointed ears, standing in a perfectly frontal, symmetrical straight-on pose like an ID photo, body squarely facing the viewer, both shoulders even and at the same depth, chest square to the camera, head level and straight, looking directly at the camera, not turned, not angled, not in a three-quarter pose, three-quarter length view cropped at her knees, showing from the top of her head down to her thighs, her legs continuing downward out of the frame, no outline closing at the bottom, wearing a light earth-hemp (pale hemp-brown, not green) short cloak with no hood over an old cloth short tunic, wool hose with cloth leg wraps, a woven wicker gathering basket carried on her back, herbs and mushrooms and a small iron pot showing at the top of the basket, one hand holding the basket strap and the other hand lightly pinching a small herb sprig, leaning slightly forward, a bright lively expression, a curious friendly smile, a restrained palette of earth hemp beige, old cloth tan, herbal green and wicker brown, adult proportions, slim athletic build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, Japanese fantasy character design, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed 12120012 --tag merc_ellie --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边
- [ ] 道具不超过 2 件（采集篮＋小铁锅），没有多余的灯／场景
- [ ] 无任何势力制服、徽章、圣徽；不是势力成员
- [ ] 人类耳朵、无尖耳；没有墨绿披风＋皮围裙；没有药瓶腰带
- [ ] 与并排角色能一眼分开：和 70014 米娅比——艾莉短斗篷、采集篮＋小铁锅、小麦色；米娅头巾、罩衫短披肩、药囊＋研杵、肤色偏白；和 21001 米拉比——艾莉不是墨绿披风＋皮围裙
- [ ] 画面里没有属性数值、天赋徽标或任何文字

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图：`python ComfyUI/脚本/cutout_one.py merc_ellie` → `立绘透明-merc_ellie.png`。
3. 入库：`python ComfyUI/脚本/install_asset.py <暂存文件> --type Npc_Draw --name merc_ellie`（正式路径 `GameProj/Assets/Resources/Art/Npc_Draw/merc_ellie.png`）。
4. 配表：`explorer.xlsx` 的 `explorer.art = merc_ellie`（裸名），改完跑 `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
5. 聊天里给本人的交付三件套照手册 §六：带时间前缀的文件名、可点击文件表、中文正／反向提示词。
