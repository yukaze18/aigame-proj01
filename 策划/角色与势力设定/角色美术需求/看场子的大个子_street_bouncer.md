# 美术需求 · 看场子的大个子（`street_bouncer`）

> 状态：**暂缓出图（视觉语言未定）**
> 一句话：站在人身后、双手抱臂、几乎不开口的高大青年；暗色短打＋皮护腕且比小混混穿得还素，只是占位提案。
> ⚠️ **按设定档：街头视觉语言未定之前不要先画。** 街头还没写进 [《势力设计准则》](../../势力设计准则.md)（§三仍标 ❌ 未定）；**须本人先定视觉语言并写进准则后再出图**。本文件的 `--zh`／`--en` 只是**占位稿**，服装配色全部来自设定档的占位提案；**街头不给统一制服**。

## 基本信息

| 项 | 值 |
|---|---|
| resource_name（`--tag` / 入库名） | `street_bouncer` |
| npc_id ／ explorer_id | `21038`（预定，未入表）／ — |
| 归属 | 街头（小混混组） |
| 目标文件 | `GameProj/Assets/Resources/Art/Npc_Draw/street_bouncer.png` |
| 画幅与裁切 | 1024×1536；正面、切到膝盖（三分之四身） |
| 依据 | [街头.md §3.3 看场子的大个子](../势力/街头.md) · [势力设计准则 §三（街头未定）](../../势力设计准则.md) |

## 角色要点（出图时看的）

- **年龄／性别／体型**：二十多岁的青年男性（占位，设定未写年龄）；高大、肩宽、手臂长，站得直，是街头这一组里最高的身量。
- **发型发色／脸与神态**：短硬的黑发、鬓角剪得很短；脸上没什么表情，目光平直、微微垂眼，嘴闭着、不笑。
- **服装（分层＋配色，占位提案）**：暗色短打，**比小混混还素**——褪色墨灰／深褐的粗布短衣，无花纹、无装饰、无补丁花样，袖口磨旧露出手臂；暗褐色旧皮护腕；深褐旧布长裤；腰间一段旧绳。限色：褪色墨灰、深褐、暗褐，无亮色。
- **道具（≤2 件）**：无。**不画武器、不画纹身**（设定硬约束：外形只写高大、暗色短打、皮护腕）。
- **可反复用的小动作／姿态**：双手抱臂站着，双肩平、背挺直；不倚不靠。不采用小混混的斜靠姿态。
- **与同势力／相近角色的并排区分**：
  - 巷口的小混混（`street_thug_corner`）：矮一头、松垮斜站、叼草、带笑；他**站得直、抱臂、无表情、嘴里没东西**。
  - 跑腿的小个子（`street_runner`）：矮小少年、前倾踮脚、捏纸片；他高大静止。
  - 街面上的小头目（`street_boss`）：衣料干净、手不沾灰；他衣着更素、手是粗的。
  - 小刃（`scamp`）：少年、土棕补丁布衣、腰间短削木剑；他成年、高大、无木剑。
  - 老年乞丐（`beggar`）：灰褐兜帽斗篷＋木手杖＋旧兽皮；他无斗篷、无手杖、无兽皮。

## 必须画

- 高大、肩宽、手臂长的青年男性，站得笔直，双肩平、背挺直。
- 短硬的黑发、短鬓角；面无表情、目光平直、不笑、嘴闭着。
- 双手抱臂的静止站姿。
- 暗色粗布短打（褪色墨灰／深褐）、无花纹无装饰、磨旧袖口、暗褐色旧皮护腕、深褐旧布长裤、腰间一段旧绳。
- 全身上下限色在褪色墨灰／深褐／暗褐，穿得比小混混还素。
- 正面朝镜头；三分之四身，切到膝盖，双腿继续向下出画、底部不收口；日式动漫脸；纯白平背景无场景。

## 不要画

- **不要统一制服**、不要整齐划一、不要徽章／队标／圣徽。
- 不要商会元素：靛蓝、火漆／蜡封、成排铜扣、账簿、黄铜配件。
- 不要教廷元素：骨白长袍、圣带、领口圣徽。
- 不要纹身、不要武器（刀／棍／拳套都不行）、不要伤疤与血。
- 不要兜帽斗篷、木手杖、旧兽皮（老年乞丐 `beggar` 的识别件）；不要短削木剑（小刃 `scamp` 的识别件）。
- 不要金饰、宝石、项链、戒指；不要亮色。
- 不要任何道具（双手抱臂，手里不拿东西）；不要灯光、街道、店铺、门框等场景。
- 不要全身与靴子（画幅切膝）；不要欧美骨相；头顶不要出画。

## ComfyUI 内容段（直接复制）

### --zh
```
看场子的大个子：二十多岁的青年男性，高大、肩宽、手臂长，站得笔直，正面朝镜头站立，三分之四身取景、画幅切在膝盖：从头顶画到大腿、双腿继续向下出画、底部不收口，短硬的黑发、鬓角剪得很短，脸上没什么表情、目光平直、不笑、嘴闭着，双手抱臂站着，一件暗色粗布短打（褪色墨灰与深褐色），没有任何花纹和装饰、袖口磨旧露出手臂，小臂上一对暗褐色旧皮护腕，深褐旧布长裤，腰间一段旧绳，不拿任何武器、身上没有纹身，整体穿得比旁人还素，限色：褪色墨灰、深褐、暗褐，没有亮色，沉默静止的姿态，成人比例、高大宽肩的青年身形、写实人体，日式动漫脸（东亚五官、大眼睛、小鼻小嘴、柔和下颌线、瘦长脸），动漫式渲染，置于纯白平背景、无场景
```

### --en
```
a tall silent street bouncer, a young man in his mid-twenties, very tall with broad shoulders and long arms, standing perfectly straight, facing the camera straight on, three-quarter length view cropped at his knees, showing from the top of his head down to his thighs, his legs continuing downward out of the frame, no outline closing at the bottom, short cropped black hair with closely trimmed sideburns, a blank expressionless face, level steady eyes, closed mouth, not smiling, standing still with his arms crossed over his chest, a dark plain rough cloth short tunic jacket in faded ink grey and deep brown, completely unadorned with no pattern or trim, worn sleeves pushed back to show his forearms, a pair of dark brown old leather wrist bracers, dark brown worn cloth trousers, a length of old rope at his waist, no weapon, no tattoos, dressed even plainer than the other street men, a limited palette of faded ink grey, deep brown and dark brown, no bright colour, silent and motionless posture, adult proportions, tall broad-shouldered young adult build, realistic anatomy, anime style face with East Asian Japanese features, large expressive eyes, small delicate nose and mouth, soft rounded jawline, slim face, stylized anime rendering, isolated on a plain flat white background, no scenery
```

### 出图命令（固定参数，不要改）
```bash
python ComfyUI/脚本/gen.py --zh "<粘贴上面的 zh>" --en "<粘贴上面的 en>" --size 1024x1536 --seed <自选整数> --tag street_bouncer --no-style
```

## 出图后自检

- [ ] 日式动漫脸（东亚五官、大眼、小鼻小嘴），不是欧美骨相
- [ ] 正面对着镜头；切到膝盖，双腿继续向下出画、底部不收口
- [ ] 剪影四周有留白、不贴边；头顶完整在画内
- [ ] 双手抱臂、无道具、无武器、无纹身、无灯光／场景
- [ ] **无统一制服、无徽章**；无商会（靛蓝／蜡封／成排铜扣）与教廷（骨白／圣带／圣徽）元素
- [ ] 无兜帽斗篷／手杖／旧兽皮（不像 `beggar`）；无木剑（不像 `scamp`）
- [ ] 与并排角色能一眼分开：比 `street_thug_corner` 更高更直、不叼草不笑；比 `street_boss` 衣着更素；比 `street_runner` 高大成年
- [ ] ⚠️ 本轮为**暂缓**：以上自检只在本人已把街头视觉语言写进准则、并把占位配色替换为定稿口径后才执行

## 出图后流程（确认闸门）

1. 出 1 张先给本人看图，**本人点头后**才往下。
2. 抠图 → 入库 → 配表 → `python Tools/export-tables.py`（详见 [角色立绘·出图与入库](../../../ComfyUI/经验/角色立绘·出图与入库.md)）。
3. 配表归属：街头 14 位无名成员**尚未入 `npc.xlsx`**，先只把图入库，配表等「全员入表」任务补行后再填（`npc.art = street_bouncer`）。
4. ⚠️ 不满足本条闸门请勿执行：**须本人先定街头视觉语言并写进《势力设计准则》**，本文件从「暂缓」改为「可出图」、替换占位配色后，才从第 1 步开始。
