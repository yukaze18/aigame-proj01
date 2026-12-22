# 美术需求 · 巷口的小混混（`street_thug_corner`）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：巷口靠门框、嘴里叼草、油滑嘴碎的二十上下小混混；暗色短打＋皮护腕只是占位提案。
> ⚠️ **按设定档：街头视觉语言未定之前不要先画。** 街头还没写进 [《势力设计准则》](../../势力设计准则.md)（§三仍标 ❌ 未定）；**须本人先定视觉语言并写进准则后再出图**。本文件的 `--zh`／`--en` 只是**占位稿**，服装配色全部来自设定档的占位提案；**街头不给统一制服**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_thug_corner` |
| npc_id ／ explorer_id | `21037`（预定，未入表）／ — |
| 归属 | 街头（小混混组） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_thug_corner.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头.md §3.2 巷口的小混混](../势力/街头.md) · [势力设计准则 §三（街头未定）](../../势力设计准则.md) |

## 角色要点（出图时看的）

- **年龄／性别／体型**：二十岁上下的青年男性（设定既有）；中等偏瘦、肩略松垮，不是壮汉。
- **发型发色／脸与神态**：深褐近黑的乱发随意在脑后扎一小撮，几缕碎发垂在脸侧；挑眉、歪着嘴角笑、眼神带着打量（先套近乎的油滑，不狠）。
- **服装（分层＋配色，占位提案）**：暗色旧短打（褪色墨灰／深褐），衣襟不整、扣子少扣一颗；内搭旧麻色粗布衬衣；腰间一段旧绳；小臂上一对暗褐色磨旧皮护腕。限色：暗褐、褪色墨灰、旧麻色，**无任何亮色**。
- **道具（≤2 件）**：嘴里叼的一根草（1 件）。不拿武器。
- **可反复用的小动作／姿态**：肩一斜、重心压在一侧，像随意靠着（**不要画门框／墙**）；歪头、叼着的草换边。
- **与同势力／相近角色的并排区分**：
  - 看场子的大个子（`street_bouncer`）：高一头、站得直、双手抱臂、面无表情；他松垮斜站、带笑。
  - 跑腿的小个子（`street_runner`）：矮小、马尾／袖口利落、手里捏纸片；他更油、更松垮。
  - 街面上的小头目（`street_boss`）：衣料干净、袖口整齐、空手；他衣襟不整。
  - 小刃（`scamp`）：少年、土棕补丁布衣、腰间短削木剑；他成年、暗色短打、叼草、**无木剑**。
  - 老年乞丐（`beggar`）：灰褐兜帽斗篷＋木手杖＋旧兽皮；他**无斗篷、无手杖、无兽皮**。

## 必须画

- 二十岁上下的青年男性，中等偏瘦，肩背松垮、重心偏向一侧的站姿（不靠任何场景物体）。
- 深褐近黑的乱发、脑后随意扎的一小撮、几缕垂脸碎发；挑眉＋歪嘴笑＋打量人的眼神。
- 嘴里叼一根草。
- 暗色旧短打（褪色墨灰／深褐）、少扣一颗扣子的不整衣襟、旧麻色粗布内衬、腰间一段旧绳、一对暗褐色旧皮护腕。
- 全身上下限色在暗褐／褪色墨灰／旧麻色，整体旧而脏、不精致。
- 正面朝镜头；三分之四身，切到膝盖，双腿继续向下出画、底部不收口；日式动漫脸；纯白平背景无场景。

## 不要画

- **不要统一制服**、不要整齐划一、不要队伍感（街头不是组织）；不要徽章、队标、圣徽。
- 不要商会元素：靛蓝、火漆／蜡封、成排铜扣、账簿、黄铜配件。
- 不要教廷元素：骨白长袍、圣带、领口圣徽。
- 不要兜帽斗篷、木手杖、旧兽皮（那是老年乞丐 `beggar` 的识别件）；不要腰间短削木剑（那是小刃 `scamp` 的识别件）。
- 不要武器、纹身、血、伤口；不要金饰、宝石；不要亮色。
- 道具不超过 2 件；不要多余的草堆、门框、街道、店铺、灯。
- 不要全身与靴子（画幅切膝）；不要欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
巷口的小混混：约二十岁上下的青年男性，中等偏瘦、肩背松垮，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深褐近黑的乱发随意在脑后扎着一小撮、几缕碎发垂在脸侧，挑眉、歪着嘴角笑、眼神带着打量，嘴里叼着一根草，肩膀一边高一边低、重心压在一侧，一件暗色旧短打（褪色墨灰与深褐色），衣襟不整、扣子少扣一颗，露出旧麻色粗布内衬，腰间一段旧绳，小臂上一对暗褐色的旧皮护腕，不拿任何武器，整体限色：暗褐、褪色墨灰、旧麻色，没有亮色，油滑但不动手的姿态，成人比例、清瘦青年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a street corner thug, a young man around twenty, lean and loose-shouldered, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, messy dark brown near-black hair tied carelessly in a small tail at the back with a few loose strands beside his face, raised eyebrow, a lopsided smirk, measuring eyes, a single blade of grass held between his teeth, one shoulder higher than the other with his weight shifted to one side, a dark worn short tunic jacket in faded ink grey and deep brown, unevenly fastened with one button left open, an old hemp-coloured rough cloth undershirt showing at the collar, a length of old rope at his waist, a pair of dark brown worn leather wrist bracers, no weapon in his hands, a limited palette of deep brown, faded ink grey and old hemp, no bright colour, sly and idle posture, adult proportions, lean young adult build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_thug_corner --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边；头顶完整在画内
- [ ] 道具只有叼着的草（或明确 ≤2 件），没有武器、没有门框／场景／灯
- [ ] **无统一制服、无徽章**；无商会（靛蓝／蜡封／成排铜扣）与教廷（骨白／圣带／圣徽）元素
- [ ] 无兜帽斗篷／手杖／旧兽皮（不像 `beggar`）；无木剑（不像 `scamp`）
- [ ] 与并排角色能一眼分开：比 `street_bouncer` 矮且松垮带笑；比 `street_runner` 高且成年；比 `street_boss` 衣着乱；比 `scamp` 成年且无木剑；比 `beggar` 无斗篷手杖兽皮
- [ ] ⚠️ 本轮为**暂缓**：以上自检只在本人已把街头视觉语言写进准则、并把占位配色替换为定稿口径后才执行

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_thug_corner`）。
4. ⚠️ 不满足本条闸门请勿执行：**须本人先定街头视觉语言并写进《势力设计准则》**，本文件从「暂缓」改为「可出图」、替换占位配色后，才从第 1 步开始。
