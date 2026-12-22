# 美术需求 · 跑腿的小个子（`street_runner`）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：十五六岁、比同龄人矮小、嘴甜话密、替混混两边跑腿的少年；暗色旧短打＋捏着皱纸片只是占位提案。
> ⚠️ **按设定档：街头视觉语言未定之前不要先画。** 街头还没写进 [《势力设计准则》](../../势力设计准则.md)（§三仍标 ❌ 未定）；**须本人先定视觉语言并写进准则后再出图**。本文件的 `--zh`／`--en` 只是**占位稿**，服装配色全部来自设定档的占位提案；**街头不给统一制服**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_runner` |
| npc_id ／ explorer_id | `21039`（预定，未入表）／ — |
| 归属 | 街头（替混混跑腿） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_runner.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头.md §3.4 跑腿的小个子](../势力/街头.md) · [势力设计准则 §三（街头未定）](../../势力设计准则.md) |

## 角色要点（出图时看的）

- **年龄／性别／体型**：十五六岁少年男性（设定既有）；比同龄人矮小、瘦而利落、四肢灵活，像个小大人。
- **发型发色／脸与神态**：深褐乱短发、刘海有点长而翘；眼睛灵活、眉眼带笑、嘴微张像抢着说话（机灵、会看眼色、嘴甜）。
- **服装（分层＋配色，占位提案）**：暗色旧短打（褪色墨灰／深褐），袖子卷到小臂、下摆短到利落；旧麻色粗布内衬；腰间旧绳扎紧；一只手的小臂缠着一圈暗褐色旧布／旧皮护腕（新旧混搭：外衫旧、护腕补过）。限色：褪色墨灰、深褐、旧麻色，无亮色。**设定里的「裤腿卷起、鞋底磨薄」因切膝画幅看不到，不写进内容段**（写了会把画幅拉向全身）。
- **道具（≤2 件）**：一张揉皱的小纸片，捏在手里（1 件）。
- **可反复用的小动作／姿态**：微微踮脚、身子前倾、像边跑边说；一手捏皱纸片抬在胸前，另一手在胸前比划。
- **与同势力／相近角色的并排区分**：
  - 跑腿的孩子（`street_kid_runner`）：六七岁、更小更直白、抱着小布包、旧麻色短褂；他是**少年**、暗色短打、捏纸片、嘴甜。
  - 巷口的小混混（`street_thug_corner`）：成年、松垮斜站、叼草；他矮小、前倾、没叼东西。
  - 扒手学徒（`street_pickpocket`）：同样瘦小但十岁上下、眼睛乱扫、捏铜扣；他是十五六岁、眼神对上人、手里是纸片。
  - 小刃（`scamp`）：流浪儿、土棕补丁布衣、腰间短削木剑；他无木剑、不是常客。
  - 老年乞丐（`beggar`）：灰褐兜帽斗篷＋木手杖＋旧兽皮；他无斗篷、无手杖、无兽皮。

## 必须画

- 十五六岁少年男性，比同龄人矮小，瘦而利落。
- 深褐乱短发、略翘的刘海；灵活的眉眼、抢着说话的微张嘴笑。
- 微微踮脚、身体前倾的活络站姿；一只手捏一张揉皱的小纸片，另一只手在胸前比划。
- 暗色旧短打（褪色墨灰／深褐）、卷到小臂的袖子、旧麻色粗布内衬、旧绳束腰、小臂上一圈补过的暗褐护腕。
- 全身上下限色在褪色墨灰／深褐／旧麻色，旧但利落；**不要整齐制服**。
- 正面朝镜头；三分之四身，切到膝盖，双腿继续向下出画、底部不收口；日式动漫脸；纯白平背景无场景。

## 不要画

- **不要统一制服**、不要整齐划一、不要徽章／队标／圣徽。
- 不要商会元素：靛蓝、火漆／蜡封、成排铜扣、账簿、黄铜配件。
- 不要教廷元素：骨白长袍、圣带、领口圣徽。
- 不要兜帽斗篷、木手杖、旧兽皮（老年乞丐 `beggar` 的识别件）；不要腰间短削木剑（小刃 `scamp` 的识别件）。
- 不要武器、纹身、血、伤；不要金饰、宝石；不要亮色。
- 不要画成十岁以下的孩子（那是跑腿的孩子／扒手学徒）；不要成人壮汉身形。
- 道具不超过 2 件（只要那张皱纸片）；不要多余的信袋、账本、灯、街道、店铺、柜台。
- 不要全身与靴子（画幅切膝，内容段不提鞋／脚）；不要欧美骨相。

## ComfyUI 内容段（直接复制）

### --zh
```
跑腿的小个子：十五六岁的少年男性，比同龄人矮小、瘦而利落，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，深褐色的乱短发、刘海有点长而翘，眼睛灵活、眉眼带笑、嘴微张像抢着说话，微微踮脚、身体前倾，一只手捏着一张揉皱的小纸片抬在胸前，另一只手在胸前比划，一件暗色旧短打（褪色墨灰与深褐色），袖子卷到小臂，露出旧麻色粗布内衬，腰间用一段旧绳扎紧，一侧小臂缠着一圈补过的暗褐色旧护腕，不拿武器，整体限色：褪色墨灰、深褐、旧麻色，没有亮色，机灵嘴甜、小大人的神态，成人比例、矮小精瘦的少年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
an errand runner boy, a teenage boy around fifteen or sixteen, shorter than his peers, thin and quick-built, standing and facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, messy dark brown short hair with a slightly long upturned fringe, lively smiling eyes, mouth slightly open as if eager to speak, standing slightly on tiptoe and leaning forward, one hand holding a small crumpled scrap of paper raised near his chest, the other hand gesturing near his chest, a dark worn short tunic jacket in faded ink grey and deep brown, sleeves rolled up to his forearms, an old hemp-coloured rough cloth undershirt showing, a length of old rope cinched at his waist, a patched dark brown cloth wrist wrap on one forearm, no weapon, a limited palette of faded ink grey, deep brown and old hemp, no bright colour, quick-witted and sweet-talking expression, adult proportions, short lean teenage build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_runner --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边；头顶完整在画内
- [ ] 道具只有皱纸片（≤2 件），没有武器、没有灯／场景
- [ ] **无统一制服、无徽章**；无商会（靛蓝／蜡封／成排铜扣）与教廷（骨白／圣带／圣徽）元素
- [ ] 无兜帽斗篷／手杖／旧兽皮（不像 `beggar`）；无木剑（不像 `scamp`）
- [ ] 是十五六岁少年、不是幼童也不是壮汉；与 `street_kid_runner` 比明显更高更年长
- [ ] 与并排角色能一眼分开：比 `street_thug_corner` 矮小且不叼草；比 `street_pickpocket` 年长且手里是纸片不是铜扣
- [ ] ⚠️ 本轮为**暂缓**：以上自检只在本人已把街头视觉语言写进准则、并把占位配色替换为定稿口径后才执行

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_runner`）。
4. ⚠️ 不满足本条闸门请勿执行：**须本人先定街头视觉语言并写进《势力设计准则》**，本文件从「暂缓」改为「可出图」、替换占位配色后，才从第 1 步开始。
